using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Ingresos
{
    [Authorize]
    public class DetalleModel : PageModel
    {
        public int       Idingreso    { get; set; }
        public DataTable Detalle      { get; set; } = new();
        public DataTable Articulos    { get; set; } = new();
        public decimal   TotalDetalle { get; set; }
        public string    InfoIngreso  { get; set; } = "";

        public void OnGet(int id)
        {
            Idingreso = id;
            Detalle   = NIngreso.MostrarDetalle(id);
            Articulos = GetArticulosConStock();
            InfoIngreso = GetInfoIngreso(id);

            foreach (DataRow row in Detalle.Rows)
                if (row["precio_compra"] != DBNull.Value && row["stock_inicial"] != DBNull.Value)
                    TotalDetalle += Convert.ToDecimal(row["precio_compra"]) * Convert.ToInt32(row["stock_inicial"]);
        }

        // Artículos con su stock actual para el selector
        private static DataTable GetArticulosConStock()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            var sql = @"
                SELECT a.idarticulo, a.nombre,
                    ISNULL(a.precio_compra, 0) AS precio_compra,
                    ISNULL(a.precio_venta,  0) AS precio_venta,
                    ISNULL(SUM(di.stock_actual), 0) AS Cantidad_Stock
                FROM articulo a
                LEFT JOIN detalle_ingreso di ON a.idarticulo = di.idarticulo
                GROUP BY a.idarticulo, a.nombre, a.precio_compra, a.precio_venta
                ORDER BY a.nombre";
            new SqlDataAdapter(new SqlCommand(sql, con)).Fill(dt);
            return dt;
        }

        private static string GetInfoIngreso(int id)
        {
            using var con = Conexion.GetConnection();
            var sql = @"SELECT p.razon_social, i.fecha, i.tipo_comprobante, i.serie, i.correlativo
                        FROM ingreso i
                        INNER JOIN proveedor p ON i.idproveedor = p.idproveedor
                        WHERE i.idingreso = @id";
            using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@id", id);
            con.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return $"{reader["razon_social"]} — {Convert.ToDateTime(reader["fecha"]):dd/MM/yyyy} — {reader["tipo_comprobante"]} {reader["serie"]}-{reader["correlativo"]}";
            return "";
        }

        public IActionResult OnPostAgregarDetalle(int Idingreso, int Idarticulo,
            decimal PrecioCompra, decimal PrecioVenta, int StockInicial,
            DateTime FechaProduccion, DateTime FechaVencimiento)
        {
            try
            {
                var det = new DDetalleIngreso
                {
                    Idingreso        = Idingreso,
                    Idarticulo       = Idarticulo,
                    PrecioCompra     = PrecioCompra,
                    PrecioVenta      = PrecioVenta,
                    StockInicial     = StockInicial,
                    StockActual      = StockInicial,   // stock_actual = stock_inicial al ingresar
                    FechaProduccion  = FechaProduccion,
                    FechaVencimiento = FechaVencimiento
                };
                NIngreso.InsertarDetalle(det);
                TempData["Mensaje"] = $"✓ Artículo agregado. Stock actualizado en inventario.";
                TempData["EsError"] = false;
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error: " + ex.Message;
                TempData["EsError"] = true;
            }
            return RedirectToPage(new { id = Idingreso });
        }
    }
}
