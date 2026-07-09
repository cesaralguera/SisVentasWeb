using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace SisVentasWeb.Pages.Consultas.Reportes
{
    public static class ExportadorPdf
    {
        private const string ColorMorado = "#6c3eef";
        private const string ColorMoradoSuave = "#EDE9FE";

        public static byte[] Generar(ReporteData reporte, string desde, string hasta)
        {
            var periodoTexto = ArmarPeriodoTexto(desde, hasta);

            var documento = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(25);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text(reporte.Titulo).FontSize(16).Bold().FontColor(ColorMorado);
                                c.Item().Text($"{periodoTexto} — Generado: {DateTime.Now:dd/MM/yyyy HH:mm}")
                                    .FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(240).AlignRight().Text("SIIF — Sistema de Información de Inventario y Facturación")
                                .FontSize(8).FontColor(Colors.Grey.Darken1);
                        });
                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor(ColorMorado);
                    });

                    page.Content().PaddingTop(10).Table(tabla =>
                    {
                        tabla.ColumnsDefinition(columnas =>
                        {
                            foreach (var _ in reporte.Columnas)
                                columnas.RelativeColumn();
                        });

                        tabla.Header(header =>
                        {
                            foreach (var col in reporte.Columnas)
                            {
                                header.Cell().Background(ColorMorado).Padding(4)
                                    .Text(col).FontColor(Colors.White).Bold();
                            }
                        });

                        var alterna = false;
                        foreach (var fila in reporte.Filas)
                        {
                            var fondo = alterna ? ColorMoradoSuave : Colors.White.ToString();
                            foreach (var valor in fila)
                                tabla.Cell().Background(fondo).Padding(4).Text(valor);
                            alterna = !alterna;
                        }

                        if (reporte.Pie != null)
                        {
                            foreach (var valor in reporte.Pie)
                                tabla.Cell().Background(ColorMoradoSuave).Padding(4).Text(valor).Bold();
                        }
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text($"Total de registros: {reporte.Filas.Count}").FontSize(8);
                        row.RelativeItem().AlignRight().Text(x =>
                        {
                            x.Span("Página ").FontSize(8);
                            x.CurrentPageNumber().FontSize(8);
                            x.Span(" de ").FontSize(8);
                            x.TotalPages().FontSize(8);
                        });
                    });
                });
            });

            return documento.GeneratePdf();
        }

        private static string ArmarPeriodoTexto(string desde, string hasta)
        {
            if (string.IsNullOrEmpty(desde) && string.IsNullOrEmpty(hasta))
                return "Sin filtro de período";
            var d = string.IsNullOrEmpty(desde) ? "inicio" : desde;
            var h = string.IsNullOrEmpty(hasta) ? "hoy" : hasta;
            return $"Período: {d} al {h}";
        }
    }
}
