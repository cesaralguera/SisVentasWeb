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
    public class IndexModel : PageModel
    {
        public DataTable Ingresos      { get; set; } = new();
        public DataTable Proveedores   { get; set; } = new();
        public decimal   TotalGeneral  { get; set; }
        public int       TotalUnidades { get; set; }

        public void OnGet()
        {
            Ingresos    = NIngreso.Mostrar();
            Proveedores = new DProveedor().Mostrar();

            foreach (DataRow row in Ingresos.Rows)
                if (row["Total"] != DBNull.Value)
                    TotalGeneral += Convert.ToDecimal(row["Total"]);

            // Total unidades ingresadas
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("SELECT ISNULL(SUM(stock_inicial),0) FROM detalle_ingreso", con);
            con.Open();
            TotalUnidades = (int)(cmd.ExecuteScalar() ?? 0);
        }

        public IActionResult OnPostGuardar(int Idproveedor, DateTime Fecha, string TipoComprobante,
            string Serie, string Correlativo, decimal Igv, string Estado)
        {
            // Obtener idtrabajador del usuario logueado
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
            try
            {
                var newId = NIngreso.Insertar(ingreso);
                TempData["Mensaje"] = "Ingreso registrado. Ahora agrega los artículos.";
                TempData["EsError"] = false;
                return RedirectToPage("Detalle", new { id = newId });
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error: " + ex.Message;
                TempData["EsError"] = true;
                return RedirectToPage();
            }
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NIngreso.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Ingreso eliminado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
