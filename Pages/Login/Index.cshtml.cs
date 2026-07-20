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

        // ═════════════════════════════════════════════
        // La verificación de credenciales, el conteo de intentos
        // fallidos y el bloqueo por demasiados intentos NO se hacen
        // aquí en C#, sino dentro de NTrabajador.Login (que llama a
        // un stored procedure): la BD es quien decide y devuelve un
        // "Resultado" textual con 4 valores posibles ("OK",
        // "CREDENCIALES", "BLOQUEADO", "DESACTIVADO"). Aquí solo se
        // traduce cada resultado a un mensaje para el usuario y se
        // decide qué hacer -- nunca se revela al usuario CUÁL de los
        // dos datos (usuario o contraseña) fue el que falló, para no
        // facilitarle a un atacante adivinar cuentas válidas.
        // ═════════════════════════════════════════════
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

                // Modo mantenimiento (configurable desde el módulo
                // Mantenimiento): bloquea CUALQUIER inicio de sesión
                // nuevo que no sea de un Administrador, pero no cierra
                // las sesiones que ya estaban abiertas -- así se puede
                // sacar al sistema de línea para el resto del personal
                // sin interrumpir a un administrador que ya está
                // trabajando (ej. mientras se genera un respaldo).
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
                // El tiempo de expiracion de la sesion tambien viene de
                // la configuracion (no de un valor fijo en Program.cs),
                // asi que un cambio en Mantenimiento aplica desde el
                // proximo login, sin reiniciar la aplicacion.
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
