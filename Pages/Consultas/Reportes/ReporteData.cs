namespace SisVentasWeb.Pages.Consultas.Reportes
{
    public record ReporteData(string Titulo, string[] Columnas, List<string[]> Filas, string[]? Pie);
}
