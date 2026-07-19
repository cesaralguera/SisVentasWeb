using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Login
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(ILogger<IndexModel> logger)
        {
            _logger = logger;
        }

        public string Error { get; set; } = "";
        private int _intentos => HttpContext.Session.GetInt32("intentos") ?? 0;

        public IActionResult OnGet()
        {
            // Si ya hay sesion activa, ir directo al Dashboard
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToPage("/Dashboard/Index");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string usuario, string password)
        {
            try
            {
                var datos = NTrabajador.Login(usuario, password);

                if (datos == null || datos.Rows.Count == 0)
                {
                    Error = "Usuario o contraseña incorrectos.";
                    return Page();
                }

                var fila      = datos.Rows[0];
                var resultado = fila["Resultado"]?.ToString() ?? "";

                if (resultado == "BLOQUEADO")
                {
                    var seg = fila["intentos_restantes"] != DBNull.Value
                              ? Convert.ToInt32(fila["intentos_restantes"]) : 60;
                    Error = seg > 0
                        ? $"Cuenta bloqueada. Se desbloqueará automáticamente en {seg} segundos."
                        : "Cuenta bloqueada. Contacte al administrador.";
                    return Page();
                }

                if (resultado == "DESACTIVADO")
                {
                    Error = "Esta cuenta está desactivada. Contacte al administrador.";
                    return Page();
                }

                if (resultado == "CREDENCIALES")
                {
                    var restantes = fila["intentos_restantes"] != DBNull.Value
                                    ? Convert.ToInt32(fila["intentos_restantes"]) : 0;
                    Error = restantes > 0
                        ? $"Usuario o contraseña incorrectos. Te quedan {restantes} intento(s) antes del bloqueo."
                        : "Usuario o contraseña incorrectos.";
                    return Page();
                }

                // resultado == "OK"
                var rol = fila["Rol"].ToString()!;
                var cfg = ConfiguracionSistemaProvider.Obtener();

                if (cfg.ModoMantenimiento && rol != "Administrador")
                {
                    Error = "El sistema está en mantenimiento. Intente más tarde o contacte al administrador.";
                    return Page();
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name,  fila["UsuarioID"].ToString()!),
                    new Claim("Nombre",         fila["Nombre"].ToString()!),
                    new Claim("Apellidos",      fila["Apellidos"].ToString()!),
                    new Claim("Acceso",         rol),
                    new Claim(ClaimTypes.Role,  rol),
                };

                var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);
                var props = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc   = DateTimeOffset.UtcNow.AddMinutes(cfg.MinutosExpiracionSesion)
                };
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
                HttpContext.Session.Remove("intentos");

                return RedirectToPage("/Dashboard/Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar el inicio de sesión para el usuario {Usuario}", usuario);
                Error = "No se pudo iniciar sesión. Intente nuevamente en unos minutos o contacte al administrador del sistema.";
                return Page();
            }
        }
    }
}
