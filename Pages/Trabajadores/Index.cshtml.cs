using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using System.Security.Claims;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Trabajadores
{
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        public DataTable Trabajadores    { get; set; } = new();
        public int       TotalAdmins     { get; set; }
        public int       TotalCajeros    { get; set; }
        public int       TotalActivos    { get; set; }

        public void OnGet()
        {
            Trabajadores = NTrabajador.Mostrar();
            foreach (DataRow r in Trabajadores.Rows)
            {
                if (r["acceso"].ToString() == "Administrador") TotalAdmins++;
                else TotalCajeros++;
                if (r["estado"] != DBNull.Value && Convert.ToBoolean(r["estado"])) TotalActivos++;
            }
        }

        public IActionResult OnPostGuardar(int Idtrabajador, string Nombre, string Apellidos,
            string Sexo, DateTime FechaNac, string NumDocumento, string Direccion,
            string Telefono, string Email, string Acceso, string Usuario,
            string? Password, bool Estado)
        {
            // No puede cambiar su propio rol ni desactivarse a sí mismo
            var miId = int.TryParse(User.FindFirst(ClaimTypes.Name)?.Value, out int id) ? id : 0;
            if (Idtrabajador != 0 && Idtrabajador == miId)
            {
                // Preserve rol and estado from current session
                Acceso = User.FindFirst(ClaimTypes.Role)?.Value ?? Acceso;
                Estado = true;
            }

            // Nueva alta: contraseña obligatoria
            if (Idtrabajador == 0 && string.IsNullOrWhiteSpace(Password))
            {
                TempData["Mensaje"] = "Debe ingresar una contraseña para el nuevo trabajador.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            var t = new DTrabajador
            {
                Idtrabajador = Idtrabajador,
                Nombre       = Nombre.Trim().ToUpper(),
                Apellidos    = Apellidos.Trim().ToUpper(),
                Sexo         = Sexo,
                FechaNac     = FechaNac,
                NumDocumento = NumDocumento?.Trim() ?? "",
                Direccion    = Direccion?.Trim() ?? "",
                Telefono     = Telefono?.Trim() ?? "",
                Email        = Email?.Trim() ?? "",
                Acceso       = Acceso,
                Usuario      = Usuario.Trim().ToLower(),
                Password     = Password?.Trim() ?? "",
                Estado       = Estado
            };

            string rpta;
            try
            {
                rpta = Idtrabajador == 0 ? NTrabajador.Insertar(t) : NTrabajador.Editar(t);
            }
            catch (Exception ex)
            {
                rpta = ex.Message.Contains("ya está en uso") ? ex.Message : "Error: " + ex.Message;
            }

            TempData["Mensaje"] = rpta == "OK"
                ? (Idtrabajador == 0 ? "Trabajador creado correctamente." : "Trabajador actualizado correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var miId = int.TryParse(User.FindFirst(ClaimTypes.Name)?.Value, out int me) ? me : 0;
            if (id == miId)
            {
                TempData["Mensaje"] = "No puedes eliminar tu propia cuenta.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }
            var rpta = NTrabajador.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Trabajador eliminado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostDesbloquear(int id)
        {
            var rpta = NTrabajador.Desbloquear(id);
            TempData["Mensaje"] = rpta == "OK" ? "Usuario desbloqueado correctamente." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
