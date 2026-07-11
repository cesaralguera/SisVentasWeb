using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Ventas
{
    [Authorize]
    public class HistorialModel : PageModel
    {
        public DataTable Ventas        { get; set; } = new();
        public DataTable EmpresaInfo   { get; set; } = new();
        public DataTable NumeracionSar { get; set; } = new();

        // Métricas
        public decimal TotalHoy      { get; set; }
        public decimal TotalSemana   { get; set; }
        public decimal TotalGeneral  { get; set; }
        public int     CantidadHoy   { get; set; }

        // Filtros activos (para mantener en la vista)
        public DateTime? FiltroDesde  { get; set; }
        public DateTime? FiltroHasta  { get; set; }
        public string?   FiltroEstado { get; set; }

        public void OnGet(DateTime? desde = null, DateTime? hasta = null, string? estado = null)
        {
            FiltroDesde  = desde;
            FiltroHasta  = hasta;
            FiltroEstado = estado;

            Ventas        = NVenta.Mostrar(desde, hasta, estado);
            EmpresaInfo   = new DEmpresa().Obtener();
            NumeracionSar = GetNumeracionFactura();

            CalcularMetricas();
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

        private void CalcularMetricas()
        {
            // Métricas sobre TODAS las ventas activas (sin importar los filtros)
            var todas = NVenta.Mostrar(estado: "ACTIVA");
            var hoy   = DateTime.Today;
            var lunes  = hoy.AddDays(-(int)hoy.DayOfWeek + (int)DayOfWeek.Monday);

            foreach (DataRow row in todas.Rows)
            {
                var fecha = row["fecha"] != DBNull.Value ? Convert.ToDateTime(row["fecha"]) : DateTime.MinValue;
                var total = row["total"] != DBNull.Value ? Convert.ToDecimal(row["total"]) : 0m;

                TotalGeneral += total;

                if (fecha.Date == hoy)
                {
                    TotalHoy += total;
                    CantidadHoy++;
                }
                if (fecha.Date >= lunes)
                    TotalSemana += total;
            }
        }

        public IActionResult OnPostAnular(int id)
        {
            if (!User.IsInRole("Administrador"))
            {
                TempData["Mensaje"] = "Solo un Administrador puede anular ventas.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            var rpta = NVenta.Anular(id);
            TempData["Mensaje"] = rpta == "OK" ? "Venta anulada. El stock fue restaurado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        // Retorna detalle de una venta como JSON para la vista (AJAX-like via handler)
        public IActionResult OnGetDetalle(int id)
        {
            var dt = NVenta.MostrarDetalle(id);
            var rows = dt.Rows.Cast<DataRow>().Select(r => new {
                codigo         = r["codigo"]?.ToString(),
                nombre_articulo= r["nombre_articulo"]?.ToString(),
                presentacion   = r["presentacion"]?.ToString(),
                cantidad       = r["cantidad"] != DBNull.Value ? Convert.ToInt32(r["cantidad"]) : 0,
                precio_unitario= r["precio_unitario"] != DBNull.Value ? Convert.ToDecimal(r["precio_unitario"]) : 0m,
                subtotal_linea = r["subtotal_linea"]  != DBNull.Value ? Convert.ToDecimal(r["subtotal_linea"])  : 0m
            });
            return new JsonResult(rows);
        }
    }
}
