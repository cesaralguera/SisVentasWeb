using System.Globalization;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.Pages.Importacion
{
    /// <summary>Conteos de la vista previa.</summary>
    public record ResumenValidacion(int Leidas, int Listas, int ConError, int ConAdvertencia)
    {
        /// <summary>Regla todo o nada: con un solo error no se importa nada.</summary>
        public bool PuedeImportar => ConError == 0 && Listas > 0;
    }

    /// <summary>
    /// Aplica las reglas de negocio a las filas ya leidas del Excel.
    ///
    /// Se ejecuta dos veces: al mostrar la vista previa y otra vez al
    /// confirmar. La segunda no es redundante: las filas viajan entre ambos
    /// pasos en un campo oculto del formulario, que el cliente puede
    /// manipular, y ademas alguien pudo borrar una categoria en el intervalo.
    /// La base de datos es la unica fuente de verdad.
    /// </summary>
    public static class ValidadorInventario
    {
        // Limites reales de las columnas de la base (ver
        // SQL_Importacion_Inventario.sql para la ampliacion de nombre).
        private const int MaxNombre      = 70;
        private const int MaxDescripcion = 200;
        private const int MaxCodbarra    = 50;

        // DECIMAL(10,2) y DECIMAL(10,3): 10 digitos en total.
        private const decimal MaxPrecio   = 99999999.99m;
        private const decimal MaxCantidad = 9999999.999m;

        public static ResumenValidacion Validar(
            List<FilaInventario> filas, CatalogosImportacion catalogos, DateTime fechaIngreso)
        {
            // Se reinician los problemas porque al confirmar llegan filas que
            // ya traen los de la vista previa serializados desde el cliente.
            // Los de parseo no se pueden recalcular (el archivo ya no esta),
            // asi que se conservan solo esos.
            foreach (var f in filas)
                f.Problemas = f.Problemas.Where(EsProblemaDeParseo).ToList();

            var nombresVistos   = new Dictionary<string, int>();
            var codbarrasVistos = new Dictionary<string, int>();

            foreach (var f in filas)
            {
                ValidarNombre(f, catalogos, nombresVistos);
                ValidarDescripcion(f);
                ValidarCatalogo(f, catalogos);
                ValidarCodigoBarras(f, catalogos, codbarrasVistos);
                ValidarPrecios(f);
                ValidarCantidades(f);
                ValidarVencimiento(f, fechaIngreso);
            }

            return new ResumenValidacion(
                Leidas:         filas.Count,
                Listas:         filas.Count(f => !f.TieneError),
                ConError:       filas.Count(f => f.TieneError),
                ConAdvertencia: filas.Count(f => !f.TieneError && f.TieneAdvertencia));
        }

        /// <summary>
        /// Un problema de parseo solo lo puede detectar el lector, con el
        /// archivo en la mano. Al revalidar en la confirmacion hay que
        /// conservarlo; todo lo demas se recalcula contra la base.
        /// </summary>
        private static bool EsProblemaDeParseo(ProblemaFila p)
            => p.Motivo.Contains("no es un numero", StringComparison.OrdinalIgnoreCase)
            || p.Motivo.Contains("no es una fecha", StringComparison.OrdinalIgnoreCase)
            || p.Motivo.Contains("no se entiende", StringComparison.OrdinalIgnoreCase)
            || p.Motivo.Contains("no corresponde a una fecha", StringComparison.OrdinalIgnoreCase);

        private static void ValidarNombre(
            FilaInventario f, CatalogosImportacion catalogos, Dictionary<string, int> vistos)
        {
            if (string.IsNullOrWhiteSpace(f.Nombre))
            {
                f.Agregar("Nombre", "Nombre: esta vacio y es obligatorio.");
                return;
            }

            // Mismo tratamiento que el alta manual en Pages/Articulos.
            f.Nombre = f.Nombre.Trim().ToUpperInvariant();

            if (f.Nombre.Length > MaxNombre)
                f.Agregar("Nombre", $"Nombre: tiene {f.Nombre.Length} caracteres y el maximo es {MaxNombre}.");

            var clave = CatalogosImportacion.Normalizar(f.Nombre);

            if (vistos.TryGetValue(clave, out var filaOriginal))
                f.Agregar("Nombre", $"Nombre: repetido, ya aparece en la fila {filaOriginal} de este mismo archivo.");
            else
                vistos[clave] = f.NumeroFilaExcel;

            if (catalogos.NombresArticulo.Contains(clave))
                f.Agregar("Nombre", $"Nombre: ya existe un articulo llamado \"{f.Nombre}\" en el sistema.");
        }

        private static void ValidarDescripcion(FilaInventario f)
        {
            f.Descripcion = (f.Descripcion ?? "").Trim();
            if (f.Descripcion.Length > MaxDescripcion)
                f.Agregar("Descripcion",
                    $"Descripcion: tiene {f.Descripcion.Length} caracteres y el maximo es {MaxDescripcion}.");
        }

        private static void ValidarCatalogo(FilaInventario f, CatalogosImportacion catalogos)
        {
            f.Idcategoria    = ResolverCatalogo(f, "Categoria",    f.Categoria,    catalogos.Categorias);
            f.Idpresentacion = ResolverCatalogo(f, "Presentacion", f.Presentacion, catalogos.Presentaciones);
        }

        private static int ResolverCatalogo(
            FilaInventario f, string campo, string valor, Dictionary<string, int> catalogo)
        {
            if (string.IsNullOrWhiteSpace(valor))
            {
                f.Agregar(campo, $"{campo}: esta vacia y es obligatoria.");
                return 0;
            }

            var clave = CatalogosImportacion.Normalizar(valor);
            if (catalogo.TryGetValue(clave, out var id)) return id;

            // Sugerir los nombres mas parecidos ahorra el viaje de ir a mirar
            // el catalogo para descubrir que fue un error de tipeo.
            var sugerencias = catalogo.Keys
                .Select(k => (Nombre: k, Distancia: Distancia(clave, k)))
                .Where(x => x.Distancia <= Math.Max(2, clave.Length / 3))
                .OrderBy(x => x.Distancia)
                .Take(3)
                .Select(x => $"\"{x.Nombre}\"")
                .ToList();

            var pista = sugerencias.Count > 0
                ? $" Quisiste decir {string.Join(" o ", sugerencias)}?"
                : $" Da de alta la {campo.ToLowerInvariant()} primero, o corrige el archivo.";

            f.Agregar(campo, $"{campo}: \"{valor.Trim()}\" no existe en el sistema.{pista}");
            return 0;
        }

        private static void ValidarCodigoBarras(
            FilaInventario f, CatalogosImportacion catalogos, Dictionary<string, int> vistos)
        {
            f.CodigoBarras = (f.CodigoBarras ?? "").Trim();
            if (f.CodigoBarras.Length == 0) return;   // opcional: se guardara como NULL

            // Excel convierte un EAN-13 en 7.50123E+12 si la columna no tiene
            // formato Texto. El dato ya se perdio y no hay forma de
            // reconstruirlo, asi que se rechaza con la instruccion concreta.
            if (f.CodigoBarras.Contains("E+", StringComparison.OrdinalIgnoreCase))
            {
                f.Agregar("CodigoBarras",
                    $"CodigoBarras: quedo como \"{f.CodigoBarras}\" (notacion cientifica). " +
                    "En Excel selecciona esa columna, dale formato Texto y vuelve a escribir el codigo completo.");
                return;
            }

            if (f.CodigoBarras.Length > MaxCodbarra)
                f.Agregar("CodigoBarras",
                    $"CodigoBarras: tiene {f.CodigoBarras.Length} caracteres y el maximo es {MaxCodbarra}.");

            // Detectar el duplicado aca es obligatorio: el indice unico
            // filtrado UQ_articulo_codbarra abortaria la transaccion completa
            // con un error 2601 que no le dice nada al usuario.
            if (vistos.TryGetValue(f.CodigoBarras, out var filaOriginal))
                f.Agregar("CodigoBarras",
                    $"CodigoBarras: repetido, ya aparece en la fila {filaOriginal} de este mismo archivo.");
            else
                vistos[f.CodigoBarras] = f.NumeroFilaExcel;

            if (catalogos.CodbarrasArticulo.Contains(f.CodigoBarras))
                f.Agregar("CodigoBarras",
                    $"CodigoBarras: \"{f.CodigoBarras}\" ya esta asignado a otro articulo del sistema.");
        }

        private static void ValidarPrecios(FilaInventario f)
        {
            if (f.PrecioCompra < 0)
                f.Agregar("PrecioCompra", "PrecioCompra: no puede ser negativo.");
            else if (f.PrecioCompra > MaxPrecio)
                f.Agregar("PrecioCompra", $"PrecioCompra: supera el maximo permitido ({Money(MaxPrecio)}).");
            else if (f.PrecioCompra == 0)
                f.Agregar("PrecioCompra",
                    "PrecioCompra: quedo en 0, la utilidad de este articulo saldra inflada en los reportes.",
                    SeveridadFila.Advertencia);

            if (f.PrecioVenta <= 0)
                f.Agregar("PrecioVenta", "PrecioVenta: tiene que ser mayor que 0.");
            else if (f.PrecioVenta > MaxPrecio)
                f.Agregar("PrecioVenta", $"PrecioVenta: supera el maximo permitido ({Money(MaxPrecio)}).");

            // Advertencia y no error: las liquidaciones y promociones por
            // debajo del costo existen, y bloquearlas obligaria a falsear el
            // dato para poder importar.
            if (f.PrecioVenta > 0 && f.PrecioCompra > 0 && f.PrecioVenta < f.PrecioCompra)
                f.Agregar("PrecioVenta",
                    $"PrecioVenta ({Money(f.PrecioVenta)}) es menor que PrecioCompra ({Money(f.PrecioCompra)}): se vendera con perdida.",
                    SeveridadFila.Advertencia);
        }

        private static void ValidarCantidades(FilaInventario f)
        {
            if (f.StockMinimo < 0)
                f.Agregar("StockMinimo", "StockMinimo: no puede ser negativo.");

            if (f.CantidadInicial <= 0)
            {
                f.Agregar("CantidadInicial",
                    "CantidadInicial: tiene que ser mayor que 0. Si el articulo no tiene existencias, " +
                    "no lo incluyas en esta carga y dalo de alta desde el modulo Articulos.");
            }
            else if (f.CantidadInicial > MaxCantidad)
            {
                f.Agregar("CantidadInicial",
                    $"CantidadInicial: supera el maximo permitido ({MaxCantidad.ToString("N3", CultureInfo.InvariantCulture)}).");
            }
            else if (!f.VendidoPorPeso && f.CantidadInicial % 1 != 0)
            {
                f.Agregar("CantidadInicial",
                    $"CantidadInicial: {f.CantidadInicial.ToString("0.###", CultureInfo.InvariantCulture)} tiene decimales, " +
                    "pero el articulo se vende por unidad. Pon un numero entero o marca VendidoPorPeso = Si.");
            }
        }

        private static void ValidarVencimiento(FilaInventario f, DateTime fechaIngreso)
        {
            if (f.FechaVencimiento == default)
            {
                f.FechaVencimiento = fechaIngreso.AddYears(1);
                return;
            }

            if (f.FechaVencimiento.Date < fechaIngreso.Date)
                f.Agregar("FechaVencimiento",
                    $"FechaVencimiento: {f.FechaVencimiento:dd/MM/yyyy} ya paso. El articulo entrara al inventario vencido.",
                    SeveridadFila.Advertencia);
            else if (f.FechaVencimiento > fechaIngreso.AddYears(10))
                f.Agregar("FechaVencimiento",
                    $"FechaVencimiento: {f.FechaVencimiento:dd/MM/yyyy} esta a mas de 10 anios. Revisa que el anio este bien escrito.",
                    SeveridadFila.Advertencia);
        }

        private static string Money(decimal v) => "L " + v.ToString("N2", CultureInfo.InvariantCulture);

        /// <summary>
        /// Distancia de Levenshtein, usada solo para sugerir el nombre de
        /// catalogo mas parecido cuando el usuario escribio mal una categoria
        /// o presentacion. Los catalogos son de decenas de filas, asi que la
        /// implementacion directa alcanza de sobra.
        /// </summary>
        private static int Distancia(string a, string b)
        {
            if (a.Length == 0) return b.Length;
            if (b.Length == 0) return a.Length;

            var anterior = new int[b.Length + 1];
            var actual   = new int[b.Length + 1];

            for (int j = 0; j <= b.Length; j++) anterior[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                actual[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    var costo = a[i - 1] == b[j - 1] ? 0 : 1;
                    actual[j] = Math.Min(Math.Min(actual[j - 1] + 1, anterior[j] + 1), anterior[j - 1] + costo);
                }
                (anterior, actual) = (actual, anterior);
            }

            return anterior[b.Length];
        }
    }
}
