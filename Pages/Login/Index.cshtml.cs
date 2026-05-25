using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Login
{
    public class IndexModel : PageModel
    {
        public string Error { get; set; } = "";
        private int _intentos => HttpContext.Session.GetInt32("intentos") ?? 0;

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync(string usuario, string password)
        {
            if (_intentos >= 3)
            {
                Error = "Usuario bloqueado por demasiados intentos. Reinicia el navegador.";
                return Page();
            }

            try
            {
                var datos = NTrabajador.Login(usuario, password);
                if (datos == null || datos.Rows.Count == 0)
                {
                    HttpContext.Session.SetInt32("intentos", _intentos + 1);
                    Error = $"Usuario o contraseña incorrectos. Intento {_intentos + 1}/3";
                    return Page();
                }

                var fila = datos.Rows[0];
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name,              fila["UsuarioID"].ToString()!),
                    new Claim("Nombre",                     fila["Nombre"].ToString()!),
                    new Claim("Apellidos",                  fila["Apellidos"].ToString()!),
                    new Claim("Acceso",                     fila["Rol"].ToString()!),
                    new Claim(ClaimTypes.Role,              fila["Rol"].ToString()!),
                };

                var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
                HttpContext.Session.Remove("intentos");

                return RedirectToPage("/Dashboard/Index");
            }
            catch (Exception ex)
            {
                Error = "Error al conectar: " + ex.Message;
                return Page();
            }
        }
    }
}
