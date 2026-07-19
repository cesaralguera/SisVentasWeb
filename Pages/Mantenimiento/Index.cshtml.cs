using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.Pages.Mantenimiento
{
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        public IndexModel(ILogger<IndexModel> logger) => _logger = logger;

        public DataRow   Configuracion { get; set; } = null!;
        public DataTable Historial     { get; set; } = new();

        public void OnGet()
        {
            var dt = new DConfiguracionSistema().Obtener();
            Configuracion = dt.Rows[0]; // el seed de SQL_Mantenimiento.sql garantiza siempre 1 fila
            Historial = new DConfiguracionSistema().ListarHistorial();
        }

        public IActionResult OnPostGuardarAjustes(int ItemsPorPagina, int MinutosExpiracionSesion,
            bool ModoMantenimiento, string RutaRespaldos, int MaxRespaldosConservar)
        {
            RutaRespaldos = (RutaRespaldos ?? "").Trim();

            if (!Path.IsPathRooted(RutaRespaldos))
            {
                TempData["Mensaje"] = "La ruta de respaldos debe ser una ruta absoluta (ej. C:\\Respaldos).";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            var cfg = new DConfiguracionSistema
            {
                ItemsPorPagina          = ItemsPorPagina,
                MinutosExpiracionSesion = MinutosExpiracionSesion,
                ModoMantenimiento       = ModoMantenimiento,
                RutaRespaldos           = RutaRespaldos,
                MaxRespaldosConservar   = MaxRespaldosConservar
            };

            string rpta;
            try
            {
                rpta = new DConfiguracionSistema().Editar(cfg);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error guardando ajustes de configuracion del sistema");
                TempData["Mensaje"] = "No se pudieron guardar los ajustes. Intente nuevamente o contacte al administrador.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            if (rpta != "OK")
            {
                // Mensaje de validacion del SP (rangos invalidos, ruta vacia) -> seguro de mostrar tal cual
                TempData["Mensaje"] = rpta;
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            ConfiguracionSistemaProvider.Invalidar();

            try
            {
                Directory.CreateDirectory(RutaRespaldos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo acceder/crear la carpeta de respaldos {Ruta}", RutaRespaldos);
                TempData["Mensaje"] = "Ajustes guardados, pero no se pudo acceder o crear la carpeta de respaldos indicada. Verifique la ruta y los permisos antes de generar un respaldo.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            TempData["Mensaje"] = "Ajustes guardados correctamente.";
            TempData["EsError"] = false;
            return RedirectToPage();
        }

        public IActionResult OnPostGenerarRespaldo()
        {
            var cfg = ConfiguracionSistemaProvider.Obtener();
            var usuario = User.FindFirst("Nombre")?.Value ?? User.Identity?.Name ?? "desconocido";

            try
            {
                var rpta = new DConfiguracionSistema().GenerarRespaldo(cfg.RutaRespaldos, usuario, out var nombre);
                TempData["Mensaje"] = rpta == "OK"
                    ? $"Respaldo generado correctamente: {nombre}"
                    : rpta;
                TempData["EsError"] = rpta != "OK";
            }
            catch (RespaldoEnCursoException ex)
            {
                TempData["Mensaje"] = ex.Message;
                TempData["EsError"] = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generando respaldo de base de datos hacia {Ruta}", cfg.RutaRespaldos);
                TempData["Mensaje"] = "No se pudo generar el respaldo. Verifique la ruta configurada, el espacio en disco y los permisos, o contacte al administrador del sistema.";
                TempData["EsError"] = true;
            }
            return RedirectToPage();
        }

        public IActionResult OnGetDescargar(int id)
        {
            var fila = new DConfiguracionSistema().ObtenerRespaldoPorId(id);
            if (fila == null || fila["exitoso"] == DBNull.Value || !Convert.ToBoolean(fila["exitoso"]))
            {
                TempData["Mensaje"] = "El respaldo solicitado no existe.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            var ruta   = fila["ruta_completa"].ToString()!;
            var nombre = fila["nombre_archivo"].ToString()!;

            if (!System.IO.File.Exists(ruta))
            {
                TempData["Mensaje"] = "El archivo ya no existe en el servidor.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            return PhysicalFile(ruta, "application/octet-stream", nombre);
        }
    }
}
