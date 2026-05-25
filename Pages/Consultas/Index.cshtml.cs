using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Consultas
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable Stock         { get; set; } = new();
        public DataTable Ingresos      { get; set; } = new();
        public DataTable Ventas        { get; set; } = new();
        public decimal   TotalIngresos { get; set; }
        public decimal   TotalVentas   { get; set; }

        public void OnGet()
        {
            Stock    = NArticulo.StockArticulos();
            Ingresos = NIngreso.Mostrar();
            Ventas   = GetVentas();

            foreach (DataRow row in Ingresos.Rows)
                if (row["Total"] != DBNull.Value)
                    TotalIngresos += Convert.ToDecimal(row["Total"]);

            foreach (DataRow row in Ventas.Rows)
                if (row["Total"] != DBNull.Value)
                    TotalVentas += Convert.ToDecimal(row["Total"]);
        }

        private static DataTable GetVentas()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_venta", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }
}
