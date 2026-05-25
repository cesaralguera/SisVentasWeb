using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Dashboard
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public int       TotalArticulos { get; set; }
        public int       TotalClientes  { get; set; }
        public int       TotalVentas    { get; set; }
        public int       TotalIngresos  { get; set; }
        public DataTable Stock          { get; set; } = new();
        public DataTable UltimasVentas  { get; set; } = new();

        public void OnGet()
        {
            Stock         = NArticulo.StockArticulos();
            UltimasVentas = GetUltimasVentas();
            TotalArticulos = ContarTabla("articulo");
            TotalClientes  = ContarTabla("cliente");
            TotalVentas    = ContarTabla("venta");
            TotalIngresos  = ContarTabla("ingreso");
        }

        private static int ContarTabla(string tabla)
        {
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand($"SELECT COUNT(*) FROM {tabla}", con);
            con.Open();
            return (int)(cmd.ExecuteScalar() ?? 0);
        }

        private static DataTable GetUltimasVentas()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_venta", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }
}
