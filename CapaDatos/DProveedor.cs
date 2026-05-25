using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DProveedor
    {
        public int    Idproveedor  { get; set; }
        public string RazonSocial  { get; set; } = "";
        public string TipoDocumento{ get; set; } = "";
        public string NumDocumento { get; set; } = "";
        public string Direccion    { get; set; } = "";
        public string Telefono     { get; set; } = "";
        public string Email        { get; set; } = "";

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_proveedor", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }
}
