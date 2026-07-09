using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Proveedores
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable Proveedores   { get; set; } = new();
        public int       TotalActivos  { get; set; }
        public int       TotalIngresos { get; set; }
        public decimal   MontoTotal    { get; set; }

        public void OnGet()
        {
            Proveedores = NProveedor.Mostrar();
            foreach (DataRow r in Proveedores.Rows)
            {
                if (r["estado"] != DBNull.Value && Convert.ToBoolean(r["estado"]))
                    TotalActivos++;
                if (r["total_ingresos"] != DBNull.Value)
                    TotalIngresos += Convert.ToInt32(r["total_ingresos"]);
                if (r["monto_total"] != DBNull.Value)
                    MontoTotal += Convert.ToDecimal(r["monto_total"]);
            }
        }

        public IActionResult OnPostGuardar(int Idproveedor, string RazonSocial, string Rtn,
            string TipoDocumento, string NumDocumento, string Contacto,
            string Direccion, string Telefono, string Email, bool Estado)
        {
            var p = new DProveedor
            {
                Idproveedor   = Idproveedor,
                RazonSocial   = RazonSocial.Trim().ToUpper(),
                Rtn           = Rtn?.Trim() ?? "",
                TipoDocumento = TipoDocumento?.Trim() ?? "",
                NumDocumento  = NumDocumento?.Trim() ?? "",
                Contacto      = Contacto?.Trim().ToUpper() ?? "",
                Direccion     = Direccion?.Trim() ?? "",
                Telefono      = Telefono?.Trim() ?? "",
                Email         = Email?.Trim() ?? "",
                Estado        = Estado
            };
            var rpta = Idproveedor == 0 ? NProveedor.Insertar(p) : NProveedor.Editar(p);
            TempData["Mensaje"] = rpta == "OK"
                ? (Idproveedor == 0 ? "Proveedor creado correctamente." : "Proveedor actualizado correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NProveedor.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Proveedor eliminado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
