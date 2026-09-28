using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Ingresos
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable Ingresos      { get; set; } = new();
        public DataTable Proveedores   { get; set; } = new();
        public DataTable Articulos     { get; set; } = new();
        public decimal   TotalGeneral  { get; set; }
        public decimal   TotalUnidades { get; set; }

        public void OnGet()
        {
            Ingresos    = NIngreso.Mostrar();
            Proveedores = new DProveedor().Mostrar();
            Articulos   = GetArticulosConStock();

            foreach (DataRow row in Ingresos.Rows)
                if (row["Total"] != DBNull.Value)
                    TotalGeneral += Convert.ToDecimal(row["Total"]);

            // Total unidades ingresadas (mezcla unidades enteras y libras
            // de artículos por peso, mismo criterio ya usado antes de
            // este cambio -- suma bruta, sin distinguir unidad).
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("SELECT ISNULL(SUM(stock_inicial),0) FROM detalle_ingreso", con);
            con.Open();
            TotalUnidades = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
        }

        // Artículos con su stock actual para el selector del carrito
        private static DataTable GetArticulosConStock()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            var sql = @"
                SELECT a.idarticulo, a.nombre, a.vendido_por_peso,
                    ISNULL(a.precio_compra, 0) AS precio_compra,
                    ISNULL(a.precio_venta,  0) AS precio_venta,
                    ISNULL(SUM(di.stock_actual), 0) AS Cantidad_Stock
                FROM articulo a
                LEFT JOIN detalle_ingreso di ON a.idarticulo = di.idarticulo
                GROUP BY a.idarticulo, a.nombre, a.vendido_por_peso, a.precio_compra, a.precio_venta
                ORDER BY a.nombre";
            new SqlDataAdapter(new SqlCommand(sql, con)).Fill(dt);
            return dt;
        }

        // ═════════════════════════════════════════════
        // Registra un ingreso (compra a proveedor) completo de una
        // sola vez: el usuario arma en el navegador, con JavaScript
        // y sin recargar la página, la lista completa de artículos
        // que trae la compra (mismo patrón que el carrito de
        // Ventas), y todo se envía en un único POST como JSON
        // (CarritoJson). Esto reemplazó un diseño anterior donde se
        // creaba la cabecera del ingreso y se agregaba cada artículo
        // por separado con recarga de página en cada paso — más
        // lento para el usuario y con riesgo de dejar un ingreso a
        // medias si el flujo se interrumpía. Aquí, en cambio,
        // NIngreso.InsertarCompleto guarda cabecera + todas las
        // líneas dentro de una sola transacción de BD.
        // ═════════════════════════════════════════════
        public IActionResult OnPostGuardarCompleto(
            string   CarritoJson,
            int      Idproveedor,
            DateTime Fecha,
            string   TipoComprobante,
            string   Serie,
            string   Correlativo,
            decimal  Igv,
            string   Estado)
        {
            List<CarritoItem>? items;
            try { items = JsonSerializer.Deserialize<List<CarritoItem>>(CarritoJson); }
            catch { items = null; }

            if (items == null || items.Count == 0)
            {
                TempData["Mensaje"] = "Debes agregar al menos un artículo al ingreso.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            var idTrabajador = int.TryParse(User.FindFirst(
                System.Security.Claims.ClaimTypes.Name)?.Value, out int id) ? id : 1;

            var ingreso = new DIngreso
            {
                Idtrabajador    = idTrabajador,
                Idproveedor     = Idproveedor,
                Fecha           = Fecha,
                TipoComprobante = TipoComprobante,
                Serie           = Serie.ToUpper(),
                Correlativo     = Correlativo,
                Igv             = Igv,
                Estado          = Estado
            };

            var detalles = items.Select(it => new DDetalleIngreso
            {
                Idarticulo        = it.Idarticulo,
                PrecioCompra      = it.PrecioCompra,
                PrecioVenta       = it.PrecioVenta,
                StockInicial      = it.Cantidad,
                StockActual       = it.Cantidad,
                FechaProduccion   = it.FechaProduccion,
                FechaVencimiento  = it.FechaVencimiento
            }).ToList();

            try
            {
                var newId = NIngreso.InsertarCompleto(ingreso, detalles);
                TempData["Mensaje"] = $"Ingreso #{newId} registrado con {detalles.Count} artículo(s). Stock actualizado.";
                TempData["EsError"] = false;
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error al registrar el ingreso: " + ex.Message;
                TempData["EsError"] = true;
            }
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NIngreso.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Ingreso eliminado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        // Clase interna para deserialización del carrito
        private record CarritoItem(int Idarticulo, string Nombre, decimal PrecioCompra, decimal PrecioVenta,
            decimal Cantidad, DateTime FechaProduccion, DateTime FechaVencimiento);
    }
}
