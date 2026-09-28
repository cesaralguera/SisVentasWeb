using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Importacion
{
    /// <summary>
    /// Carga masiva de inventario desde Excel.
    ///
    /// Flujo en dos pasos: primero se analiza el archivo y se muestra una
    /// vista previa validada sin tocar la base; recien al confirmar se
    /// escribe, y en una sola transaccion.
    ///
    /// Entre los dos pasos las filas viajan en un campo oculto como JSON,
    /// igual que el CarritoJson del modulo Ingresos. Eso evita estado en
    /// servidor, pero obliga a revalidar todo al confirmar: el JSON lo puede
    /// manipular el cliente, y ademas alguien pudo borrar una categoria en el
    /// intervalo. La base es la unica fuente de verdad.
    /// </summary>
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        private const string TipoContenidoXlsx =
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly ILogger<IndexModel> _logger;

        public IndexModel(ILogger<IndexModel> logger) => _logger = logger;

        // ── Estado de la pantalla ────────────────────────────────────────

        public List<(int Id, string Nombre)> Proveedores { get; private set; } = new();

        /// <summary>Errores que impiden procesar el archivo (no son de una fila puntual).</summary>
        public List<string> ErroresGlobales { get; private set; } = new();

        /// <summary>Encabezados del archivo que no se reconocieron. Informativo.</summary>
        public List<string> ColumnasIgnoradas { get; private set; } = new();

        public List<FilaInventario> Filas { get; private set; } = new();
        public ResumenValidacion?   Resumen { get; private set; }

        /// <summary>Hay vista previa que mostrar (aunque sea toda con errores).</summary>
        public bool HayVistaPrevia => Filas.Count > 0;

        /// <summary>Filas y encabezados serializados para el campo oculto del paso 2.</summary>
        public string FilasJson         { get; private set; } = "";
        public string EncabezadosJson   { get; private set; } = "";

        // Valores del formulario, que se conservan al volver a renderizar.
        [BindProperty] public int      IdProveedor { get; set; }
        [BindProperty] public DateTime Fecha       { get; set; } = DateTime.Today;

        public void OnGet()
        {
            CargarProveedores();
        }

        /// <summary>Descarga la plantilla .xlsx con las hojas de ayuda pobladas desde la base.</summary>
        public IActionResult OnGetDescargarPlantilla()
        {
            try
            {
                var bytes = PlantillaInventario.Generar(NImportacionInventario.CargarCatalogos());
                return File(bytes, TipoContenidoXlsx, $"Plantilla_Inventario_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generando la plantilla de inventario");
                TempData["Mensaje"] = "No se pudo generar la plantilla. Intenta nuevamente.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }
        }

        /// <summary>
        /// Paso 1: lee y valida el archivo. No escribe absolutamente nada en
        /// la base; solo deja la vista previa lista para revisar.
        /// </summary>
        public IActionResult OnPostAnalizar(IFormFile? archivo)
        {
            CargarProveedores();

            if (archivo == null || archivo.Length == 0)
            {
                ErroresGlobales.Add("No seleccionaste ningun archivo.");
                return Page();
            }

            if (archivo.Length > LectorExcelInventario.MaxBytes)
            {
                ErroresGlobales.Add(
                    $"El archivo pesa {archivo.Length / 1024d / 1024d:N1} MB y el maximo es " +
                    $"{LectorExcelInventario.MaxBytes / 1024 / 1024} MB.");
                return Page();
            }

            var extension = Path.GetExtension(archivo.FileName);
            if (!extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                ErroresGlobales.Add(
                    $"El archivo \"{archivo.FileName}\" no es un Excel moderno. Solo se aceptan archivos .xlsx: " +
                    "abrilo en Excel y usa Archivo -> Guardar como -> \"Libro de Excel (*.xlsx)\".");
                return Page();
            }

            if (IdProveedor <= 0)
            {
                ErroresGlobales.Add("Elegi el proveedor del ingreso de apertura antes de subir el archivo.");
                return Page();
            }

            try
            {
                // Se copia a memoria porque ClosedXML necesita un stream con
                // posicionamiento y el de IFormFile no siempre lo permite.
                using var ms = new MemoryStream();
                archivo.CopyTo(ms);
                ms.Position = 0;

                var lectura = LectorExcelInventario.Leer(ms, Fecha);
                ErroresGlobales.AddRange(lectura.ErroresGlobales);
                ColumnasIgnoradas.AddRange(lectura.ColumnasIgnoradas);

                if (!lectura.Ok) return Page();

                Filas   = lectura.Filas;
                Resumen = ValidadorInventario.Validar(Filas, NImportacionInventario.CargarCatalogos(), Fecha);

                FilasJson       = JsonSerializer.Serialize(Filas);
                EncabezadosJson = JsonSerializer.Serialize(lectura.EncabezadosOriginales);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analizando el archivo de inventario {Archivo}", archivo.FileName);
                ErroresGlobales.Add("No se pudo procesar el archivo. Revisa que sea un .xlsx valido y volve a intentar.");
            }

            return Page();
        }

        /// <summary>
        /// Paso 2: revalida contra la base y, si todo esta limpio, importa en
        /// una sola transaccion.
        /// </summary>
        public IActionResult OnPostImportar(string filasJson, string encabezadosJson)
        {
            CargarProveedores();

            var filas = Deserializar(filasJson);
            if (filas == null)
            {
                TempData["Mensaje"] = "Se perdieron los datos de la vista previa. Volve a subir el archivo.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            if (IdProveedor <= 0)
            {
                ErroresGlobales.Add("Elegi el proveedor del ingreso de apertura.");
                RestaurarVistaPrevia(filas, filasJson, encabezadosJson);
                return Page();
            }

            // Revalidacion completa: ni el JSON del cliente ni el resultado de
            // hace un minuto son confiables.
            var catalogos = NImportacionInventario.CargarCatalogos();
            Resumen = ValidadorInventario.Validar(filas, catalogos, Fecha);

            if (!catalogos.Proveedores.Any(p => p.Id == IdProveedor))
            {
                ErroresGlobales.Add("El proveedor seleccionado ya no existe o fue dado de baja. Elegi otro.");
                RestaurarVistaPrevia(filas, filasJson, encabezadosJson);
                return Page();
            }

            if (!Resumen.PuedeImportar)
            {
                ErroresGlobales.Add(
                    "No se importo nada. Hay filas con error, o algo cambio en el sistema desde la vista previa. " +
                    "Revisa el detalle de abajo.");
                RestaurarVistaPrevia(filas, filasJson, encabezadosJson);
                return Page();
            }

            try
            {
                var cabecera = new CabeceraApertura
                {
                    Idtrabajador = IdTrabajadorActual(),
                    Idproveedor  = IdProveedor,
                    Fecha        = Fecha
                };

                var resultado = NImportacionInventario.ImportarLote(filas, cabecera);

                TempData["Mensaje"] =
                    $"Se importaron {resultado.ArticulosCreados} articulos con sus existencias. " +
                    $"Ingreso de apertura {DImportacionInventario.SerieApertura}-{resultado.Correlativo} " +
                    $"(numero {resultado.Idingreso}).";
                TempData["EsError"] = false;
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                // Nunca se expone ex.Message: puede filtrar nombres de objetos
                // de la base. El detalle queda en el log del servidor.
                _logger.LogError(ex, "Error importando el inventario ({Filas} filas)", filas.Count);
                ErroresGlobales.Add(
                    "Ocurrio un error al guardar y no se importo nada: la carga se revirtio completa. " +
                    "Volve a intentar; si sigue fallando, avisa al administrador del sistema.");
                RestaurarVistaPrevia(filas, filasJson, encabezadosJson);
                return Page();
            }
        }

        /// <summary>
        /// Devuelve el archivo del usuario con las columnas ESTADO y ERROR
        /// agregadas, para que corrija sobre su propio archivo.
        /// </summary>
        public IActionResult OnPostDescargarErrores(string filasJson, string encabezadosJson)
        {
            var filas = Deserializar(filasJson);
            if (filas == null)
            {
                TempData["Mensaje"] = "Se perdieron los datos de la vista previa. Volve a subir el archivo.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }

            try
            {
                // Se revalida para que los motivos del Excel coincidan con lo
                // que el usuario esta viendo en pantalla.
                ValidadorInventario.Validar(filas, NImportacionInventario.CargarCatalogos(), Fecha);

                var encabezados = string.IsNullOrWhiteSpace(encabezadosJson)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(encabezadosJson) ?? new List<string>();

                var bytes = PlantillaInventario.GenerarReporteErrores(filas, encabezados);
                return File(bytes, TipoContenidoXlsx, $"Errores_Inventario_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generando el reporte de errores de importacion");
                TempData["Mensaje"] = "No se pudo generar el archivo de errores.";
                TempData["EsError"] = true;
                return RedirectToPage();
            }
        }

        // ── Auxiliares ───────────────────────────────────────────────────

        private void CargarProveedores()
        {
            try
            {
                Proveedores = NImportacionInventario.CargarCatalogos().Proveedores;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cargando los proveedores para la importacion");
                ErroresGlobales.Add("No se pudo leer el catalogo de proveedores. Intenta recargar la pagina.");
            }
        }

        private List<FilaInventario>? Deserializar(string filasJson)
        {
            if (string.IsNullOrWhiteSpace(filasJson)) return null;
            try
            {
                var filas = JsonSerializer.Deserialize<List<FilaInventario>>(filasJson);
                return filas is { Count: > 0 } ? filas : null;
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "JSON de filas invalido al importar inventario");
                return null;
            }
        }

        /// <summary>Repuebla la vista previa tras un intento fallido, sin perder lo cargado.</summary>
        private void RestaurarVistaPrevia(List<FilaInventario> filas, string filasJson, string encabezadosJson)
        {
            Filas           = filas;
            FilasJson       = filasJson;
            EncabezadosJson = encabezadosJson ?? "";
        }

        /// <summary>
        /// El id del trabajador viaja en el claim Name desde el login (mismo
        /// criterio que Pages/Ingresos). El 1 de respaldo replica lo que ya
        /// hace ese modulo para no inventar un comportamiento distinto.
        /// </summary>
        private int IdTrabajadorActual()
            => int.TryParse(User.FindFirst(ClaimTypes.Name)?.Value, out var id) ? id : 1;
    }
}
