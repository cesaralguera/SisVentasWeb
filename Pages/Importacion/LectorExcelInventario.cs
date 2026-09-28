using System.Globalization;
using ClosedXML.Excel;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.Pages.Importacion
{
    /// <summary>Lo que devuelve el lector: o filas, o un motivo por el que no se pudo leer nada.</summary>
    public class ResultadoLectura
    {
        /// <summary>Problemas que impiden siquiera empezar a leer filas (hoja ilegible, columna faltante...).</summary>
        public List<string> ErroresGlobales { get; } = new();

        /// <summary>Encabezados del archivo que no se reconocieron. Solo informativo.</summary>
        public List<string> ColumnasIgnoradas { get; } = new();

        /// <summary>Encabezados originales, en su orden, para regenerar el Excel de errores igual al subido.</summary>
        public List<string> EncabezadosOriginales { get; } = new();

        public List<FilaInventario> Filas { get; } = new();

        public bool Ok => ErroresGlobales.Count == 0;
    }

    /// <summary>
    /// Lee un .xlsx de inventario y lo convierte en filas tipadas.
    ///
    /// Es deliberadamente tolerante: el usuario puede subir la plantilla
    /// oficial o una lista propia del negocio, con las columnas en otro orden,
    /// con otros nombres y con un titulo encima de la tabla. Lo que no puede
    /// faltar son los datos obligatorios.
    ///
    /// Ojo con la cultura: Program.cs fija el proceso en en-US, asi que
    /// DateTime.Parse("15/03/2026") revienta y decimal.Parse("1,50") da 150.
    /// Todo el parseo de esta clase es explicito con InvariantCulture y nunca
    /// depende de la cultura del proceso.
    /// </summary>
    public static class LectorExcelInventario
    {
        public const int MaxFilas       = 2000;
        public const long MaxBytes      = 5 * 1024 * 1024;
        private const int MaxFilasBusquedaEncabezado = 15;
        private const int MinColumnasReconocidas     = 3;

        /// <summary>Marca de la fila de ejemplo de la plantilla. Se ignora al leer.</summary>
        public const string PrefijoFilaEjemplo = "(BORRAR";

        // Campos logicos. La clave del diccionario de sinonimos ya viene
        // normalizada (sin tildes, minusculas, sin espacios ni signos).
        private const string CNombre       = "Nombre";
        private const string CDescripcion  = "Descripcion";
        private const string CCategoria    = "Categoria";
        private const string CPresentacion = "Presentacion";
        private const string CCodigoBarras = "CodigoBarras";
        private const string CPrecioCompra = "PrecioCompra";
        private const string CPrecioVenta  = "PrecioVenta";
        private const string CStockMinimo  = "StockMinimo";
        private const string CPorPeso      = "VendidoPorPeso";
        private const string CCantidad     = "CantidadInicial";
        private const string CVencimiento  = "FechaVencimiento";

        /// <summary>Columnas sin las cuales no se puede dar de alta un articulo con existencias.</summary>
        private static readonly string[] Obligatorias =
            { CNombre, CCategoria, CPresentacion, CPrecioCompra, CPrecioVenta, CCantidad };

        /// <summary>
        /// Sinonimos aceptados por campo, ya normalizados. Cubren la plantilla
        /// oficial y las formas en que un negocio suele nombrar sus columnas.
        /// </summary>
        private static readonly Dictionary<string, string> Sinonimos = new()
        {
            ["nombre"] = CNombre, ["producto"] = CNombre, ["articulo"] = CNombre,
            ["nombrearticulo"] = CNombre, ["nombreproducto"] = CNombre,
            ["descripciondelarticulo"] = CNombre, ["item"] = CNombre, ["descripciondelproducto"] = CNombre,

            ["descripcion"] = CDescripcion, ["detalle"] = CDescripcion,
            ["observacion"] = CDescripcion, ["observaciones"] = CDescripcion, ["nota"] = CDescripcion,

            ["categoria"] = CCategoria, ["rubro"] = CCategoria, ["familia"] = CCategoria,
            ["linea"] = CCategoria, ["grupo"] = CCategoria, ["seccion"] = CCategoria,

            ["presentacion"] = CPresentacion, ["unidad"] = CPresentacion, ["um"] = CPresentacion,
            ["unidaddemedida"] = CPresentacion, ["unidadmedida"] = CPresentacion, ["medida"] = CPresentacion,
            ["empaque"] = CPresentacion,

            ["codigobarras"] = CCodigoBarras, ["codigodebarras"] = CCodigoBarras,
            ["codbarra"] = CCodigoBarras, ["codigobarra"] = CCodigoBarras, ["barcode"] = CCodigoBarras,
            ["ean"] = CCodigoBarras, ["upc"] = CCodigoBarras, ["barras"] = CCodigoBarras,

            ["preciocompra"] = CPrecioCompra, ["preciodecompra"] = CPrecioCompra, ["costo"] = CPrecioCompra,
            ["costounitario"] = CPrecioCompra, ["preciocosto"] = CPrecioCompra, ["compra"] = CPrecioCompra,

            ["precioventa"] = CPrecioVenta, ["preciodeventa"] = CPrecioVenta, ["precio"] = CPrecioVenta,
            ["pvp"] = CPrecioVenta, ["precioventapublico"] = CPrecioVenta, ["venta"] = CPrecioVenta,
            ["preciopublico"] = CPrecioVenta,

            ["stockminimo"] = CStockMinimo, ["minimo"] = CStockMinimo, ["min"] = CStockMinimo,
            ["existenciaminima"] = CStockMinimo, ["puntoreorden"] = CStockMinimo,

            ["vendidoporpeso"] = CPorPeso, ["porpeso"] = CPorPeso, ["sevendeporpeso"] = CPorPeso,
            ["porlibra"] = CPorPeso, ["peso"] = CPorPeso, ["granel"] = CPorPeso, ["libras"] = CPorPeso,

            ["cantidadinicial"] = CCantidad, ["cantidad"] = CCantidad, ["existencia"] = CCantidad,
            ["existencias"] = CCantidad, ["stock"] = CCantidad, ["stockinicial"] = CCantidad,
            ["inventarioinicial"] = CCantidad, ["cant"] = CCantidad, ["saldo"] = CCantidad,

            ["fechavencimiento"] = CVencimiento, ["vencimiento"] = CVencimiento, ["vence"] = CVencimiento,
            ["caducidad"] = CVencimiento, ["fechacaducidad"] = CVencimiento, ["fechavence"] = CVencimiento,
            ["exp"] = CVencimiento
        };

        /// <summary>Formatos de fecha aceptados en celdas de texto, en orden de preferencia.</summary>
        private static readonly string[] FormatosFecha =
            { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "dd/MM/yy", "yyyy/MM/dd" };

        private static readonly string[] ValoresSi = { "si", "s", "yes", "y", "1", "true", "verdadero", "x", "peso", "libra", "libras" };
        private static readonly string[] ValoresNo = { "no", "n", "0", "false", "falso", "unidad", "" };

        /// <summary>
        /// Lee el archivo y devuelve las filas tipadas. No valida reglas de
        /// negocio (eso es de ValidadorInventario): aqui solo se resuelve el
        /// formato, y los problemas que se marcan son de parseo.
        /// </summary>
        public static ResultadoLectura Leer(Stream archivo, DateTime fechaIngreso)
        {
            var res = new ResultadoLectura();

            XLWorkbook wb;
            try
            {
                wb = new XLWorkbook(archivo);
            }
            catch (Exception)
            {
                // ClosedXML no lee .xls (formato binario de Excel 97-2003) ni
                // .csv, y este es el error que el usuario va a encontrar mas
                // seguido, asi que el mensaje dice exactamente que hacer.
                res.ErroresGlobales.Add(
                    "No se pudo abrir el archivo. Tiene que ser un Excel moderno (.xlsx). " +
                    "Si tu archivo es .xls o .csv, abrilo en Excel y usa Archivo -> Guardar como -> " +
                    "\"Libro de Excel (*.xlsx)\".");
                return res;
            }

            using (wb)
            {
                var ws = ElegirHoja(wb);
                if (ws == null)
                {
                    res.ErroresGlobales.Add("El archivo no tiene ninguna hoja con datos.");
                    return res;
                }

                var filaEncabezado = BuscarFilaEncabezado(ws, out var mapa, out var encabezados, out var duplicadas);
                if (filaEncabezado == 0)
                {
                    res.ErroresGlobales.Add(
                        $"No se encontro la fila de encabezados en la hoja \"{ws.Name}\". " +
                        $"Se revisaron las primeras {MaxFilasBusquedaEncabezado} filas buscando al menos " +
                        $"{MinColumnasReconocidas} columnas conocidas (Nombre, Categoria, Presentacion, " +
                        "Precio compra, Precio venta, Cantidad). Descarga la plantilla y usa sus encabezados.");
                    return res;
                }

                foreach (var dup in duplicadas)
                {
                    res.ErroresGlobales.Add(
                        $"Hay mas de una columna que significa \"{dup.Key}\": {string.Join(" y ", dup.Value.Select(h => $"\"{h}\""))}. " +
                        "Deja solo una y vuelve a subir el archivo.");
                }

                res.EncabezadosOriginales.AddRange(encabezados.Values);
                res.ColumnasIgnoradas.AddRange(
                    encabezados.Where(e => !mapa.ContainsValue(e.Key)).Select(e => e.Value));

                var faltantes = Obligatorias.Where(c => !mapa.ContainsKey(c)).ToList();
                if (faltantes.Count > 0)
                {
                    var reconocidas = mapa.Keys.OrderBy(k => k).ToList();
                    res.ErroresGlobales.Add(
                        $"Faltan columnas obligatorias: {string.Join(", ", faltantes)}. " +
                        $"En la hoja \"{ws.Name}\", fila {filaEncabezado}, se reconocieron: " +
                        $"{(reconocidas.Count > 0 ? string.Join(", ", reconocidas) : "ninguna")}.");
                }

                if (!res.Ok) return res;

                LeerFilas(ws, filaEncabezado, mapa, encabezados, fechaIngreso, res);
            }

            if (res.Filas.Count == 0 && res.Ok)
                res.ErroresGlobales.Add("El archivo no tiene ninguna fila de datos debajo de los encabezados.");

            if (res.Filas.Count > MaxFilas)
                res.ErroresGlobales.Add(
                    $"El archivo tiene {res.Filas.Count} filas y el maximo por carga es {MaxFilas}. " +
                    "Dividilo en varios archivos e importalos uno por uno.");

            return res;
        }

        /// <summary>
        /// La hoja llamada "Articulos", o la primera con contenido. Nunca las
        /// hojas de ayuda de la plantilla, que solo tienen listas de referencia.
        /// </summary>
        private static IXLWorksheet? ElegirHoja(XLWorkbook wb)
        {
            var ayuda = new[] { "categorias", "presentaciones", "proveedores", "instrucciones" };

            var preferida = wb.Worksheets.FirstOrDefault(
                w => CatalogosImportacion.Normalizar(w.Name) == "articulos");
            if (preferida != null) return preferida;

            return wb.Worksheets.FirstOrDefault(
                w => !ayuda.Contains(CatalogosImportacion.Normalizar(w.Name)) && w.LastRowUsed() != null)
                ?? wb.Worksheets.FirstOrDefault();
        }

        /// <summary>
        /// Busca la fila de encabezados en las primeras filas de la hoja, para
        /// tolerar archivos del negocio que traen un titulo o un membrete
        /// encima de la tabla. Se queda con la primera fila donde al menos
        /// MinColumnasReconocidas celdas mapeen a un campo conocido.
        /// </summary>
        private static int BuscarFilaEncabezado(
            IXLWorksheet ws,
            out Dictionary<string, int> mapa,
            out Dictionary<int, string> encabezados,
            out Dictionary<string, List<string>> duplicadas)
        {
            mapa        = new Dictionary<string, int>();
            encabezados = new Dictionary<int, string>();
            duplicadas  = new Dictionary<string, List<string>>();

            var ultimaFila = ws.LastRowUsed()?.RowNumber() ?? 0;
            var ultimaCol  = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            if (ultimaFila == 0 || ultimaCol == 0) return 0;

            var tope = Math.Min(MaxFilasBusquedaEncabezado, ultimaFila);
            for (int fila = 1; fila <= tope; fila++)
            {
                var candidatoMapa   = new Dictionary<string, int>();
                var candidatoEnc    = new Dictionary<int, string>();
                var candidatoDup    = new Dictionary<string, List<string>>();

                for (int col = 1; col <= ultimaCol; col++)
                {
                    var textoOriginal = ws.Cell(fila, col).GetFormattedString().Trim();
                    if (textoOriginal.Length == 0) continue;
                    candidatoEnc[col] = textoOriginal;

                    var clave = NormalizarEncabezado(textoOriginal);
                    if (!Sinonimos.TryGetValue(clave, out var campo)) continue;

                    if (candidatoMapa.ContainsKey(campo))
                    {
                        // Dos columnas distintas que significan lo mismo: no se
                        // adivina cual gana, se le pide al usuario que decida.
                        if (!candidatoDup.ContainsKey(campo))
                            candidatoDup[campo] = new List<string> { candidatoEnc[candidatoMapa[campo]] };
                        candidatoDup[campo].Add(textoOriginal);
                    }
                    else
                    {
                        candidatoMapa[campo] = col;
                    }
                }

                if (candidatoMapa.Count >= MinColumnasReconocidas)
                {
                    mapa        = candidatoMapa;
                    encabezados = candidatoEnc;
                    duplicadas  = candidatoDup;
                    return fila;
                }
            }

            return 0;
        }

        private static void LeerFilas(
            IXLWorksheet ws,
            int filaEncabezado,
            Dictionary<string, int> mapa,
            Dictionary<int, string> encabezados,
            DateTime fechaIngreso,
            ResultadoLectura res)
        {
            var ultimaFila = ws.LastRowUsed()?.RowNumber() ?? filaEncabezado;
            var vencimientoPorDefecto = fechaIngreso.AddYears(1);

            for (int nf = filaEncabezado + 1; nf <= ultimaFila; nf++)
            {
                // Se guardan todas las celdas en crudo antes de parsear nada:
                // el Excel de errores se regenera con las columnas originales
                // del usuario, no con las de la plantilla oficial.
                var crudo = new Dictionary<string, string>();
                foreach (var (col, titulo) in encabezados)
                    crudo[titulo] = ws.Cell(nf, col).GetFormattedString().Trim();

                if (crudo.Values.All(string.IsNullOrWhiteSpace)) continue;

                var nombre = Texto(ws, nf, mapa, CNombre);

                // Fila de ejemplo de la plantilla: se ignora en silencio, o el
                // usuario importaria un articulo llamado "(BORRAR ESTA FILA...)".
                if (nombre.StartsWith(PrefijoFilaEjemplo, StringComparison.OrdinalIgnoreCase)) continue;

                var f = new FilaInventario
                {
                    NumeroFilaExcel = nf,
                    Crudo           = crudo,
                    Nombre          = nombre,
                    Descripcion     = Texto(ws, nf, mapa, CDescripcion),
                    Categoria       = Texto(ws, nf, mapa, CCategoria),
                    Presentacion    = Texto(ws, nf, mapa, CPresentacion),
                    CodigoBarras    = LeerCodigoBarras(ws, nf, mapa)
                };

                f.PrecioCompra    = LeerDecimal(ws, nf, mapa, CPrecioCompra, f, obligatorio: true);
                f.PrecioVenta     = LeerDecimal(ws, nf, mapa, CPrecioVenta,  f, obligatorio: true);
                f.CantidadInicial = LeerDecimal(ws, nf, mapa, CCantidad,     f, obligatorio: true);
                f.StockMinimo     = LeerEntero(ws, nf, mapa, CStockMinimo, f, porDefecto: 5);
                f.VendidoPorPeso  = LeerBool(ws, nf, mapa, CPorPeso, f);
                f.FechaVencimiento = LeerFecha(ws, nf, mapa, CVencimiento, f, vencimientoPorDefecto);

                res.Filas.Add(f);
            }
        }

        // ── Lectura de celdas ────────────────────────────────────────────

        private static IXLCell? Celda(IXLWorksheet ws, int fila, Dictionary<string, int> mapa, string campo)
            => mapa.TryGetValue(campo, out var col) ? ws.Cell(fila, col) : null;

        private static string Texto(IXLWorksheet ws, int fila, Dictionary<string, int> mapa, string campo)
            => Celda(ws, fila, mapa, campo)?.GetFormattedString().Trim() ?? "";

        /// <summary>
        /// El codigo de barras necesita trato especial: si Excel lo guardo como
        /// numero, GetFormattedString puede devolver "7.50123E+12" y el codigo
        /// queda destruido. Cuando la celda es numerica se formatea sin notacion
        /// cientifica; la deteccion del caso ya perdido la hace el validador.
        /// </summary>
        private static string LeerCodigoBarras(IXLWorksheet ws, int fila, Dictionary<string, int> mapa)
        {
            var celda = Celda(ws, fila, mapa, CCodigoBarras);
            if (celda == null || celda.IsEmpty()) return "";

            if (celda.DataType == XLDataType.Number && celda.TryGetValue<double>(out var d))
                return d.ToString("0", CultureInfo.InvariantCulture);

            return celda.GetFormattedString().Trim();
        }

        private static decimal LeerDecimal(
            IXLWorksheet ws, int fila, Dictionary<string, int> mapa, string campo,
            FilaInventario f, bool obligatorio)
        {
            var celda = Celda(ws, fila, mapa, campo);
            if (celda == null || celda.IsEmpty() || celda.GetFormattedString().Trim().Length == 0)
            {
                if (obligatorio) f.Agregar(campo, $"{campo}: falta el valor, es obligatorio.");
                return 0m;
            }

            // Solo se confia en el valor tipado cuando la celda ES numerica.
            // Si es texto, TryGetValue<double> lo convierte con la cultura del
            // proceso (en-US), y ahi "1,50" se vuelve 150 porque toma la coma
            // como separador de miles. El parser propio es el unico que
            // resuelve bien coma contra punto.
            if (celda.DataType == XLDataType.Number && celda.TryGetValue<double>(out var numero))
                return (decimal)numero;

            var texto = celda.GetFormattedString();
            if (TryParsearDecimal(texto, out var valor)) return valor;

            f.Agregar(campo, $"{campo}: \"{texto.Trim()}\" no es un numero valido.");
            return 0m;
        }

        private static int LeerEntero(
            IXLWorksheet ws, int fila, Dictionary<string, int> mapa, string campo,
            FilaInventario f, int porDefecto)
        {
            var celda = Celda(ws, fila, mapa, campo);
            if (celda == null || celda.IsEmpty() || celda.GetFormattedString().Trim().Length == 0)
                return porDefecto;

            // Mismo cuidado que en LeerDecimal: el valor tipado solo vale si
            // la celda es numerica de verdad.
            if (celda.DataType == XLDataType.Number && celda.TryGetValue<double>(out var numero))
            {
                if (Math.Abs(numero % 1) > 0.0000001)
                {
                    f.Agregar(campo, $"{campo}: {numero.ToString(CultureInfo.InvariantCulture)} tiene decimales y debe ser un numero entero.");
                    return porDefecto;
                }
                return (int)Math.Round(numero);
            }

            var texto = celda.GetFormattedString();
            if (TryParsearDecimal(texto, out var valor) && valor % 1 == 0)
                return (int)valor;

            f.Agregar(campo, $"{campo}: \"{texto.Trim()}\" no es un numero entero valido.");
            return porDefecto;
        }

        private static bool LeerBool(IXLWorksheet ws, int fila, Dictionary<string, int> mapa, string campo, FilaInventario f)
        {
            var celda = Celda(ws, fila, mapa, campo);
            if (celda == null || celda.IsEmpty()) return false;

            if (celda.DataType == XLDataType.Boolean && celda.TryGetValue<bool>(out var b))
                return b;

            var texto = CatalogosImportacion.Normalizar(celda.GetFormattedString());
            if (ValoresSi.Contains(texto)) return true;
            if (ValoresNo.Contains(texto)) return false;

            f.Agregar(campo, $"{campo}: \"{celda.GetFormattedString().Trim()}\" no se entiende. Escribe Si o No.");
            return false;
        }

        private static DateTime LeerFecha(
            IXLWorksheet ws, int fila, Dictionary<string, int> mapa, string campo,
            FilaInventario f, DateTime porDefecto)
        {
            var celda = Celda(ws, fila, mapa, campo);
            if (celda == null || celda.IsEmpty() || celda.GetFormattedString().Trim().Length == 0)
                return porDefecto;

            if (celda.DataType == XLDataType.DateTime && celda.TryGetValue<DateTime>(out var fecha))
                return fecha;

            // Numero suelto: es un serial de Excel (dias desde 1899-12-30).
            if (celda.DataType == XLDataType.Number && celda.TryGetValue<double>(out var serial))
            {
                try { return DateTime.FromOADate(serial); }
                catch (ArgumentException)
                {
                    f.Agregar(campo, $"{campo}: el valor {serial.ToString(CultureInfo.InvariantCulture)} no corresponde a una fecha.");
                    return porDefecto;
                }
            }

            var texto = celda.GetFormattedString().Trim();
            if (DateTime.TryParseExact(texto, FormatosFecha, CultureInfo.InvariantCulture,
                                       DateTimeStyles.None, out var parseada))
                return parseada;

            f.Agregar(campo, $"{campo}: \"{texto}\" no es una fecha valida. Usa el formato dd/mm/aaaa.");
            return porDefecto;
        }

        // ── Utilidades de parseo ─────────────────────────────────────────

        /// <summary>
        /// Encabezado a clave de busqueda: sin tildes, sin mayusculas, sin
        /// espacios ni signos, y sin el sufijo de moneda que la gente agrega
        /// ("Precio de Venta (L)" queda "precioventa").
        /// </summary>
        internal static string NormalizarEncabezado(string texto)
        {
            var sinTildes = CatalogosImportacion.Normalizar(texto);

            foreach (var sufijo in new[] { "(l)", "(lps)", "(hnl)", "(l.)", "(lempiras)", "($)" })
                if (sinTildes.EndsWith(sufijo, StringComparison.Ordinal))
                    sinTildes = sinTildes[..^sufijo.Length];

            return new string(sinTildes.Where(char.IsLetterOrDigit).ToArray());
        }

        /// <summary>
        /// Parsea un numero escrito a mano, sin depender de la cultura del
        /// proceso (que Program.cs fija en en-US). Acepta simbolo de moneda y
        /// resuelve coma contra punto por la posicion del ultimo separador:
        /// en "1.234,56" la coma es decimal; en "1,234.56" lo es el punto.
        /// </summary>
        internal static bool TryParsearDecimal(string texto, out decimal valor)
        {
            valor = 0m;
            if (string.IsNullOrWhiteSpace(texto)) return false;

            var limpio = texto.Trim()
                              .Replace(" ", "")   // espacio duro que pega Excel
                              .Replace(" ", "")
                              .Replace("$", "");

            foreach (var simbolo in new[] { "LPS.", "LPS", "L.", "HNL" })
                if (limpio.StartsWith(simbolo, StringComparison.OrdinalIgnoreCase))
                    limpio = limpio[simbolo.Length..];

            // "L" suelto al inicio, pero solo si lo que sigue no es una letra
            // (para no mutilar un texto que simplemente empieza con L).
            if (limpio.Length > 1 && (limpio[0] == 'L' || limpio[0] == 'l') && !char.IsLetter(limpio[1]))
                limpio = limpio[1..];

            if (limpio.Length == 0) return false;

            var ultimaComa  = limpio.LastIndexOf(',');
            var ultimoPunto = limpio.LastIndexOf('.');

            if (ultimaComa >= 0 && ultimoPunto >= 0)
            {
                // Estan los dos: el que va mas a la derecha es el decimal y el
                // otro es separador de miles, que se descarta.
                if (ultimaComa > ultimoPunto)
                    limpio = limpio.Replace(".", "").Replace(',', '.');
                else
                    limpio = limpio.Replace(",", "");
            }
            else if (ultimaComa >= 0)
            {
                // Solo comas. Si hay una sola y deja 1-2 digitos a la derecha es
                // decimal ("1,50"); si no, son separadores de miles ("1,234").
                var decimales = limpio.Length - ultimaComa - 1;
                var cuantas   = limpio.Count(c => c == ',');
                limpio = (cuantas == 1 && decimales is >= 1 and <= 2)
                    ? limpio.Replace(',', '.')
                    : limpio.Replace(",", "");
            }

            return decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, out valor);
        }
    }
}
