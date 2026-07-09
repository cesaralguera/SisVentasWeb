using ClosedXML.Excel;

namespace SisVentasWeb.Pages.Consultas.Reportes
{
    public static class ExportadorExcel
    {
        public static byte[] Generar(ReporteData reporte, string desde, string hasta)
        {
            using var wb = new XLWorkbook();
            var hojaNombre = SanearNombreHoja(reporte.Titulo);
            var ws = wb.Worksheets.Add(hojaNombre);

            int fila = 1;
            int numColumnas = reporte.Columnas.Length;

            ws.Cell(fila, 1).Value = reporte.Titulo;
            ws.Range(fila, 1, fila, numColumnas).Merge();
            ws.Cell(fila, 1).Style.Font.Bold = true;
            ws.Cell(fila, 1).Style.Font.FontSize = 14;
            ws.Cell(fila, 1).Style.Font.FontColor = XLColor.FromHtml("#6c3eef");
            fila++;

            var periodoTexto = ArmarPeriodoTexto(desde, hasta);
            ws.Cell(fila, 1).Value = $"{periodoTexto} — Generado: {DateTime.Now:dd/MM/yyyy HH:mm}";
            ws.Range(fila, 1, fila, numColumnas).Merge();
            ws.Cell(fila, 1).Style.Font.FontSize = 9;
            ws.Cell(fila, 1).Style.Font.FontColor = XLColor.Gray;
            fila++;
            fila++; // fila en blanco

            var filaEncabezados = fila;
            for (int c = 0; c < numColumnas; c++)
            {
                var celda = ws.Cell(filaEncabezados, c + 1);
                celda.Value = reporte.Columnas[c];
                celda.Style.Font.Bold = true;
                celda.Style.Font.FontColor = XLColor.White;
                celda.Style.Fill.BackgroundColor = XLColor.FromHtml("#6c3eef");
            }
            fila++;

            foreach (var filaDatos in reporte.Filas)
            {
                for (int c = 0; c < filaDatos.Length; c++)
                    ws.Cell(fila, c + 1).Value = filaDatos[c];
                fila++;
            }

            if (reporte.Pie != null)
            {
                for (int c = 0; c < reporte.Pie.Length; c++)
                {
                    var celda = ws.Cell(fila, c + 1);
                    celda.Value = reporte.Pie[c];
                    celda.Style.Font.Bold = true;
                    celda.Style.Fill.BackgroundColor = XLColor.FromHtml("#EDE9FE");
                }
                fila++;
            }

            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static string ArmarPeriodoTexto(string desde, string hasta)
        {
            if (string.IsNullOrEmpty(desde) && string.IsNullOrEmpty(hasta))
                return "Sin filtro de período";
            var d = string.IsNullOrEmpty(desde) ? "inicio" : desde;
            var h = string.IsNullOrEmpty(hasta) ? "hoy" : hasta;
            return $"Período: {d} al {h}";
        }

        private static string SanearNombreHoja(string titulo)
        {
            var invalidos = new[] { '\\', '/', '?', '*', '[', ']', ':' };
            var nombre = new string(titulo.Where(ch => !invalidos.Contains(ch)).ToArray());
            return nombre.Length > 31 ? nombre[..31] : nombre;
        }
    }
}
