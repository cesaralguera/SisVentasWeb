using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using System.Text.Json;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Ventas
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable ArticulosStock  { get; set; } = new();
        public DataTable Clientes        { get; set; } = new();
        public decimal   IsvPorcentaje   { get; set; } = 15;
        public bool      CajaAbierta     { get; set; } = false;
        public int       IdCajaActual    { get; set; } = 0;
        public string    NombreCaja      { get; set; } = "";
        public string    CajeroCaja      { get; set; } = "";
        public string    AperturaCaja    { get; set; } = "";

        // Datos de la última venta registrada (para mostrar modal de impresión)
        public int?      VentaImpresionId     { get; set; }
        public string?   VentaImpresionNumero { get; set; }
        public DataTable VentaImpresionDetalle { get; set; } = new();
        public DataTable VentaImpresionHeader  { get; set; } = new();
        public DataTable EmpresaInfo           { get; set; } = new();
        public DataTable NumeracionSar         { get; set; } = new();

        public void OnGet()
        {
            CargarDatos();

            // Si venimos de un POST exitoso, cargamos datos para impresión
            if (TempData["VentaId"] is int vid)
            {
                VentaImpresionId      = vid;
                VentaImpresionNumero  = TempData["VentaNumero"] as string;
                VentaImpresionDetalle = NVenta.MostrarDetalle(vid);
                VentaImpresionHeader  = NVenta.Mostrar();
                EmpresaInfo           = new DEmpresa().Obtener();
                NumeracionSar         = GetNumeracionFactura();
            }
        }

        private void CargarDatos()
        {
            ArticulosStock = NVenta.StockVenta();
            Clientes       = NCliente.Mostrar();
            var emp = new DEmpresa().Obtener();
            EmpresaInfo = emp;
            if (emp.Rows.Count > 0 && emp.Rows[0]["isv"] != DBNull.Value)
                IsvPorcentaje = Convert.ToDecimal(emp.Rows[0]["isv"]);

            try
            {
                var estado = NCaja.EstadoActual();
                CajaAbierta = estado.Rows.Count > 0;
                if (CajaAbierta)
                {
                    var r        = estado.Rows[0];
                    IdCajaActual = Convert.ToInt32(r["idcaja"]);
                    NombreCaja   = r["nombre_caja"].ToString() ?? "";
                    CajeroCaja   = r["cajero"].ToString() ?? "";
                    AperturaCaja = Convert.ToDateTime(r["fecha_apertura"]).ToString("dd/MM/yyyy HH:mm");
                }
            }
            catch { CajaAbierta = false; }
        }

        public IActionResult OnPostGuardar(
            string  CarritoJson,
            int?    Idcliente,
            string  TipoPago      = "EFECTIVO",
            decimal MontoPagado   = 0,
            decimal Descuento     = 0,
            string? Observaciones = null)
        {
            // Deserializar carrito
            List<CarritoItem>? items;
            try { items = JsonSerializer.Deserialize<List<CarritoItem>>(CarritoJson); }
            catch { items = null; }

            if (items == null || items.Count == 0)
            {
                TempData["Mensaje"] = "El carrito está vacío.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            // ─────────────────────────────────────────────
            // No se puede vender sin una caja abierta: toda venta
            // debe quedar asociada a un turno de caja para que el
            // arqueo (efectivo/tarjeta/transferencia) al cerrar
            // cuadre con lo realmente vendido en ese turno.
            // ─────────────────────────────────────────────
            // Validar caja abierta antes de registrar la venta
            int idCaja = 0;
            try
            {
                var estado = NCaja.EstadoActual();
                if (estado.Rows.Count == 0)
                {
                    TempData["Mensaje"] = "No hay una caja abierta. Debe abrir la caja antes de registrar ventas.";
                    TempData["EsError"] = true;
                    return RedirectToPage();
                }
                idCaja = Convert.ToInt32(estado.Rows[0]["idcaja"]);
            }
            catch
            {
                TempData["Mensaje"] = "No se pudo verificar el estado de la caja. Contacte al administrador.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            // Obtener idtrabajador desde claims (ClaimTypes.Name = UsuarioID = idtrabajador)
            var idtrabClaim = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
            if (!int.TryParse(idtrabClaim, out int idtrabajador))
            {
                TempData["Mensaje"] = "No se pudo identificar al cajero. Verifique la sesión.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            // ─────────────────────────────────────────────
            // El carrito se arma y calcula en JavaScript en el
            // navegador del cajero, así que el precio que llega en
            // el POST no es confiable por sí solo (se podría editar
            // con las herramientas de desarrollador del navegador
            // antes de enviar el formulario). Por eso se vuelve a
            // consultar el precio real de cada artículo en la BD y
            // se compara contra lo enviado; si no coincide (más allá
            // de un centavo de tolerancia por redondeo), se rechaza
            // la venta completa en vez de confiar en el precio del
            // cliente.
            // ─────────────────────────────────────────────
            // Validar precios contra la base de datos para evitar manipulación desde el cliente
            var stockActual = NVenta.StockVenta();
            var preciosDb   = new Dictionary<int, decimal>();
            foreach (System.Data.DataRow sr in stockActual.Rows)
                preciosDb[Convert.ToInt32(sr["idarticulo"])] = Convert.ToDecimal(sr["precio_venta"]);

            foreach (var item in items)
            {
                if (!preciosDb.TryGetValue(item.Idarticulo, out decimal precioReal))
                {
                    TempData["Mensaje"] = $"El artículo #{item.Idarticulo} no está disponible.";
                    TempData["EsError"] = true;
                    return RedirectToPage();
                }
                if (Math.Abs(item.Precio - precioReal) > 0.01m)
                {
                    TempData["Mensaje"] = $"Precio inválido para '{item.Nombre}'. Recargue la página e intente de nuevo.";
                    TempData["EsError"] = true;
                    return RedirectToPage();
                }
            }

            decimal subtotal = items.Sum(i => i.Cantidad * i.Precio);

            decimal descuentoValido = Descuento < 0 ? 0 : Descuento;
            if (descuentoValido > subtotal) descuentoValido = subtotal; // evita neto negativo por manipulacion del cliente

            var venta = new DVenta
            {
                Idcliente     = Idcliente,
                Idtrabajador  = idtrabajador,
                Subtotal      = subtotal,
                Descuento     = descuentoValido,
                TipoPago      = TipoPago,
                MontoPagado   = MontoPagado,
                Observaciones = Observaciones ?? ""
            };

            var detalle = items.Select(i => new DDetalleVenta
            {
                Idarticulo     = i.Idarticulo,
                Cantidad       = i.Cantidad,
                PrecioUnitario = i.Precio
            }).ToList();

            try
            {
                var (idventa, numeroFactura) = NVenta.Insertar(venta, detalle, idCaja > 0 ? idCaja : null);
                TempData["VentaId"]     = idventa;
                TempData["VentaNumero"] = numeroFactura;
                TempData["Mensaje"]     = $"Venta registrada. Factura: {numeroFactura}";
                TempData["EsError"]     = false;
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = $"Error al registrar la venta: {ex.Message}";
                TempData["EsError"] = true;
            }

            return RedirectToPage();
        }

        private static DataTable GetNumeracionFactura()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            var sql = @"SELECT cai, rango_inicio, rango_fin, fecha_limite_emision,
                               numero_establecimiento, numero_punto_emision, tipo_documento
                        FROM numeracion WHERE tipo = 'FACTURA'";
            new Microsoft.Data.SqlClient.SqlDataAdapter(
                new Microsoft.Data.SqlClient.SqlCommand(sql, con)).Fill(dt);
            return dt;
        }

        // Clase interna para deserialización del carrito
        private record CarritoItem(int Idarticulo, string Nombre, int Cantidad, decimal Precio);
    }
}
