using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Categorias
{
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        public DataTable Categorias { get; set; } = new();

        public void OnGet() => Categorias = NCategoria.Mostrar();

        public IActionResult OnPostGuardar(int Idcategoria, string Nombre, string Descripcion)
        {
            var cat = new DCategoria { Idcategoria = Idcategoria, Nombre = Nombre.Trim().ToUpper(), Descripcion = Descripcion };
            var rpta = Idcategoria == 0 ? NCategoria.Insertar(cat) : NCategoria.Editar(cat);
            TempData["Mensaje"] = rpta == "OK"
                ? (Idcategoria == 0 ? "Categoría creada correctamente." : "Categoría actualizada correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NCategoria.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Categoría eliminada." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
