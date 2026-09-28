using ClosedXML.Excel;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.Pages.Importacion
{
    /// <summary>
    /// Genera los dos .xlsx del modulo: la plantilla vacia que el usuario
    /// descarga para llenar, y el archivo de errores que devuelve su propio
    /// archivo con el motivo de rechazo de cada fila.
    ///
    /// Reutiliza la paleta del tema que ya usa ExportadorExcel (Consultas).
    /// </summary>
    public static class PlantillaInventario
    {
        private const string ColorEncabezado = "#6c3eef";
        private const string ColorSuave      = "#EDE9FE";
        private const string ColorError      = "#FEF2F2";
        private const string ColorAdvertencia = "#FFFBEB";

        private const string HojaDatos = "Articulos";

        /// <summary>Hasta que fila se preparan formatos y desplegables.</summary>
        private const int FilasPreparadas = LectorExcelInventario.MaxFilas;

        private static readonly (string Titulo, string Ayuda)[] Columnas =
        {
            ("Nombre",           "Obligatorio. Maximo 70 caracteres. Se guarda en MAYUSCULAS."),
            ("Descripcion",      "Opcional. Maximo 200 caracteres."),
            ("Categoria",        "Obligatorio. Elegir de la lista (hoja Categorias)."),
            ("Presentacion",     "Obligatorio. Elegir de la lista (hoja Presentaciones)."),
            ("CodigoBarras",     "Opcional. Columna con formato TEXTO, no la cambies a numero."),
            ("PrecioCompra",     "Obligatorio. Costo unitario. Usa punto decimal: 28.50"),
            ("PrecioVenta",      "Obligatorio. Precio al publico. Usa punto decimal: 35.00"),
            ("StockMinimo",      "Opcional. Numero entero. Si lo dejas vacio se usa 5."),
            ("VendidoPorPeso",   "Opcional. Si / No. Si es Si, la cantidad va en libras."),
            ("CantidadInicial",  "Obligatorio. Existencias actuales. Entero, salvo venta por peso."),
            ("FechaVencimiento", "Opcional. dd/mm/aaaa. Si lo dejas vacio se usa hoy + 1 anio.")
        };

        // Indices 1-based, en el mismo orden del arreglo de arriba.
        private const int ColCategoria    = 3;
        private const int ColPresentacion = 4;
        private const int ColCodigoBarras = 5;
        private const int ColPorPeso      = 9;
        private const int ColVencimiento  = 11;

        public static byte[] Generar(CatalogosImportacion catalogos)
        {
            using var wb = new XLWorkbook();

            var ws = wb.Worksheets.Add(HojaDatos);
            EscribirEncabezados(ws);
            EscribirFilaEjemplo(ws, catalogos);
            AplicarFormatosDeColumna(ws);

            var hojaCategorias     = AgregarHojaLista(wb, "Categorias",     "Categorias registradas",     catalogos.Categorias.Count);
            var hojaPresentaciones = AgregarHojaLista(wb, "Presentaciones", "Presentaciones registradas", catalogos.Presentaciones.Count);

            LlenarLista(wb.Worksheet("Categorias"),     ObtenerNombres(catalogos.Categorias));
            LlenarLista(wb.Worksheet("Presentaciones"), ObtenerNombres(catalogos.Presentaciones));

            AplicarDesplegables(ws, hojaCategorias, hojaPresentaciones);
            AgregarHojaInstrucciones(wb);

            ws.SheetView.FreezeRows(1);
            ws.Columns().AdjustToContents();
            ws.Column(ColCodigoBarras).Width = 18;   // AdjustToContents la deja muy angosta si esta vacia

            // La hoja de datos tiene que ser la primera que ve el usuario.
            wb.Worksheet(HojaDatos).SetTabActive();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static void EscribirEncabezados(IXLWorksheet ws)
        {
            for (int c = 0; c < Columnas.Length; c++)
            {
                var celda = ws.Cell(1, c + 1);
                celda.Value = Columnas[c].Titulo;
                celda.Style.Font.Bold = true;
                celda.Style.Font.FontColor = XLColor.White;
                celda.Style.Fill.BackgroundColor = XLColor.FromHtml(ColorEncabezado);
                celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                // El comentario deja la ayuda a mano sin gastar una fila.
                celda.CreateComment().AddText(Columnas[c].Ayuda);
            }
        }

        /// <summary>
        /// Fila de ejemplo con el centinela "(BORRAR ...)" en el nombre.
        /// El lector ignora toda fila que empiece asi: sin ese centinela, el
        /// ejemplo se importaria como un articulo mas en la primera prueba.
        /// </summary>
        private static void EscribirFilaEjemplo(IXLWorksheet ws, CatalogosImportacion catalogos)
        {
            var categoria    = ObtenerNombres(catalogos.Categorias).FirstOrDefault()     ?? "ABARROTES";
            var presentacion = ObtenerNombres(catalogos.Presentaciones).FirstOrDefault() ?? "UNIDAD";

            ws.Cell(2, 1).Value  = LectorExcelInventario.PrefijoFilaEjemplo + " ESTA FILA DE EJEMPLO) ACEITE ISSIMA 800 ML";
            ws.Cell(2, 2).Value  = "Botella plastica de 800 mililitros";
            ws.Cell(2, 3).Value  = categoria;
            ws.Cell(2, 4).Value  = presentacion;
            ws.Cell(2, 5).Value  = "7501234567890";
            ws.Cell(2, 6).Value  = 28.50;
            ws.Cell(2, 7).Value  = 35.00;
            ws.Cell(2, 8).Value  = 6;
            ws.Cell(2, 9).Value  = "No";
            ws.Cell(2, 10).Value = 24;
            ws.Cell(2, 11).Value = DateTime.Today.AddYears(1);

            var fila = ws.Range(2, 1, 2, Columnas.Length);
            fila.Style.Font.Italic = true;
            fila.Style.Font.FontColor = XLColor.Gray;
            fila.Style.Fill.BackgroundColor = XLColor.FromHtml(ColorSuave);
        }

        private static void AplicarFormatosDeColumna(IXLWorksheet ws)
        {
            // Sin formato Texto, Excel convierte un EAN-13 en 7.50123E+12 y el
            // codigo de barras se pierde sin aviso. Es el fallo silencioso mas
            // caro de toda la carga, por eso se fuerza el formato aca.
            ws.Range(2, ColCodigoBarras, FilasPreparadas, ColCodigoBarras)
              .Style.NumberFormat.Format = "@";

            ws.Range(2, ColVencimiento, FilasPreparadas, ColVencimiento)
              .Style.DateFormat.Format = "dd/mm/yyyy";

            ws.Range(2, 6, FilasPreparadas, 7).Style.NumberFormat.Format = "#,##0.00";
        }

        /// <summary>Desplegables contra las hojas de ayuda: evitan de raiz los errores de tipeo.</summary>
        private static void AplicarDesplegables(IXLWorksheet ws, int nCategorias, int nPresentaciones)
        {
            if (nCategorias > 0)
                ws.Range(2, ColCategoria, FilasPreparadas, ColCategoria)
                  .CreateDataValidation()
                  .List(ws.Workbook.Worksheet("Categorias").Range(2, 1, nCategorias + 1, 1), true);

            if (nPresentaciones > 0)
                ws.Range(2, ColPresentacion, FilasPreparadas, ColPresentacion)
                  .CreateDataValidation()
                  .List(ws.Workbook.Worksheet("Presentaciones").Range(2, 1, nPresentaciones + 1, 1), true);

            var siNo = ws.Range(2, ColPorPeso, FilasPreparadas, ColPorPeso).CreateDataValidation();
            siNo.List("\"Si,No\"", true);
        }

        private static int AgregarHojaLista(XLWorkbook wb, string nombreHoja, string titulo, int cantidad)
        {
            var ws = wb.Worksheets.Add(nombreHoja);
            ws.Cell(1, 1).Value = titulo;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontColor = XLColor.White;
            ws.Cell(1, 1).Style.Fill.BackgroundColor = XLColor.FromHtml(ColorEncabezado);
            return cantidad;
        }

        private static void LlenarLista(IXLWorksheet ws, List<string> valores)
        {
            for (int i = 0; i < valores.Count; i++)
                ws.Cell(i + 2, 1).Value = valores[i];
            ws.Columns().AdjustToContents();
        }

        private static void AgregarHojaInstrucciones(XLWorkbook wb)
        {
            var ws = wb.Worksheets.Add("Instrucciones");
            var lineas = new List<(string Texto, bool Destacado)>
            {
                ("Carga masiva de inventario - SIIF", true),
                ("", false),
                ($"Llena la hoja \"{HojaDatos}\" y subela desde Almacen > Carga masiva.", false),
                ("Borra la fila de ejemplo (la que dice BORRAR) antes de subir el archivo; si la dejas, se ignora sola.", false),
                ("", false),
                ("IMPORTANTE - CODIGO DE BARRAS", true),
                ("La columna CodigoBarras ya viene con formato Texto. No la cambies a numero:", false),
                ("Excel convierte un codigo como 7501234567890 en 7.50123E+12 y el dato se pierde para siempre.", false),
                ("Si pegas datos desde otra lista, pega con \"Pegado especial > Valores\" o revisa que los codigos", false),
                ("se vean completos despues de pegar.", false),
                ("", false),
                ("QUE HACE ESTA CARGA", true),
                ("Da de alta cada articulo Y le carga sus existencias iniciales, en un solo ingreso de apertura.", false),
                ("El stock queda disponible para vender de inmediato.", false),
                ("Es solo para articulos NUEVOS: si un articulo ya existe en el sistema, esa fila se rechaza.", false),
                ("", false),
                ("REGLAS", true),
                ("Todo o nada: si una sola fila tiene error, no se importa ninguna. Se te muestra que corregir.", false),
                ("Categoria y Presentacion tienen que existir en el sistema (usa los desplegables).", false),
                ("Los decimales se escriben con punto: 28.50", false),
                ("Las fechas se escriben dd/mm/aaaa: 15/03/2027", false),
                ($"Maximo {LectorExcelInventario.MaxFilas} filas y 5 MB por archivo.", false),
                ("Solo se aceptan archivos .xlsx (no .xls ni .csv).", false),
                ("", false),
                ("ANTES DE IMPORTAR", true),
                ("Hazlo cuando nadie este facturando: la carga bloquea brevemente el correlativo de codigos.", false),
                ("Genera un respaldo desde Mantenimiento: una importacion no se puede deshacer una vez que", false),
                ("los articulos tengan ventas.", false)
            };

            for (int i = 0; i < lineas.Count; i++)
            {
                var celda = ws.Cell(i + 1, 1);
                celda.Value = lineas[i].Texto;
                if (lineas[i].Destacado)
                {
                    celda.Style.Font.Bold = true;
                    celda.Style.Font.FontColor = XLColor.FromHtml(ColorEncabezado);
                }
            }
            ws.Column(1).Width = 110;
        }

        private static List<string> ObtenerNombres(Dictionary<string, int> catalogo)
            => catalogo.Keys.Select(k => k.ToUpperInvariant()).OrderBy(k => k, StringComparer.Ordinal).ToList();

        /// <summary>
        /// Devuelve el archivo del usuario con dos columnas agregadas al final,
        /// ESTADO y ERROR. Se usan sus encabezados originales (guardados en
        /// FilaInventario.Crudo) y no los de la plantilla, para que pueda
        /// corregir sobre el mismo archivo que ya conoce y volver a subirlo.
        /// </summary>
        public static byte[] GenerarReporteErrores(List<FilaInventario> filas, List<string> encabezadosOriginales)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add(HojaDatos);

            // Si por lo que sea no hay encabezados originales (por ejemplo, un
            // archivo que fallo antes de leerlos), se cae a los de la plantilla.
            var encabezados = encabezadosOriginales.Count > 0
                ? encabezadosOriginales
                : Columnas.Select(c => c.Titulo).ToList();

            for (int c = 0; c < encabezados.Count; c++)
                EstilarEncabezado(ws.Cell(1, c + 1), encabezados[c]);

            var colEstado = encabezados.Count + 1;
            var colError  = encabezados.Count + 2;
            EstilarEncabezado(ws.Cell(1, colEstado), "ESTADO");
            EstilarEncabezado(ws.Cell(1, colError),  "ERROR");

            int fila = 2;
            foreach (var f in filas)
            {
                for (int c = 0; c < encabezados.Count; c++)
                {
                    // Todo como texto: es una copia para corregir, no un
                    // archivo para calcular, y asi los codigos de barras no se
                    // vuelven a convertir en notacion cientifica.
                    var celda = ws.Cell(fila, c + 1);
                    celda.Style.NumberFormat.Format = "@";
                    celda.Value = f.Crudo.TryGetValue(encabezados[c], out var v) ? v : "";
                }

                ws.Cell(fila, colEstado).Value = f.TieneError ? "ERROR"
                                               : f.TieneAdvertencia ? "ADVERTENCIA"
                                               : "OK";
                ws.Cell(fila, colError).Value = f.MotivosTexto;

                if (f.TieneError)
                    ws.Range(fila, 1, fila, colError).Style.Fill.BackgroundColor = XLColor.FromHtml(ColorError);
                else if (f.TieneAdvertencia)
                    ws.Range(fila, 1, fila, colError).Style.Fill.BackgroundColor = XLColor.FromHtml(ColorAdvertencia);

                fila++;
            }

            ws.SheetView.FreezeRows(1);
            ws.Columns().AdjustToContents();
            // AdjustToContents deja la columna de motivos larguisima.
            ws.Column(colError).Width = 80;
            ws.Column(colError).Style.Alignment.WrapText = true;

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static void EstilarEncabezado(IXLCell celda, string texto)
        {
            celda.Value = texto;
            celda.Style.Font.Bold = true;
            celda.Style.Font.FontColor = XLColor.White;
            celda.Style.Fill.BackgroundColor = XLColor.FromHtml(ColorEncabezado);
        }
    }
}
