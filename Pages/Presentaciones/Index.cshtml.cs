using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Presentaciones
{
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        public DataTable Presentaciones { get; set; } = new();

        public void OnGet() => Presentaciones = NPresentacion.Mostrar();

        public IActionResult OnPostGuardar(int Idpresentacion, string Nombre, string Descripcion)
        {
            var p = new DPresentacion
            {
                Idpresentacion = Idpresentacion,
                Nombre         = Nombre.Trim().ToUpper(),
                Descripcion    = Descripcion
            };
            var rpta = Idpresentacion == 0 ? NPresentacion.Insertar(p) : NPresentacion.Editar(p);
            TempData["Mensaje"] = rpta == "OK"
                ? (Idpresentacion == 0 ? "Presentación creada correctamente." : "Presentación actualizada correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NPresentacion.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Presentación eliminada." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
