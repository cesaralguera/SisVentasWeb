using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Ingresos
{
    [Authorize]
    public class DetalleModel : PageModel
    {
        public int       Idingreso    { get; set; }
        public DataTable Detalle      { get; set; } = new();
        public decimal   TotalDetalle { get; set; }
        public string    InfoIngreso  { get; set; } = "";

        public void OnGet(int id)
        {
            Idingreso   = id;
            Detalle     = NIngreso.MostrarDetalle(id);
            InfoIngreso = GetInfoIngreso(id);

            foreach (DataRow row in Detalle.Rows)
                if (row["precio_compra"] != DBNull.Value && row["stock_inicial"] != DBNull.Value)
                    TotalDetalle += Convert.ToDecimal(row["precio_compra"]) * Convert.ToDecimal(row["stock_inicial"]);
        }

        private static string GetInfoIngreso(int id)
        {
            using var con = Conexion.GetConnection();
            var sql = @"SELECT p.razon_social, i.fecha, i.tipo_comprobante, i.serie, i.correlativo
                        FROM ingreso i
                        INNER JOIN proveedor p ON i.idproveedor = p.idproveedor
                        WHERE i.idingreso = @id";
            using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@id", id);
            con.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return $"{reader["razon_social"]} — {Convert.ToDateTime(reader["fecha"]):dd/MM/yyyy} — {reader["tipo_comprobante"]} {reader["serie"]}-{reader["correlativo"]}";
            return "";
        }
    }
}
