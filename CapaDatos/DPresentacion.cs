using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DPresentacion
    {
        public int    Idpresentacion { get; set; }
        public string Nombre         { get; set; } = "";
        public string Descripcion    { get; set; } = "";

        public string Insertar(DPresentacion p)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_presentacion", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idpresentacion", SqlDbType.Int)          { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@nombre",         SqlDbType.VarChar, 50)  { Value = p.Nombre });
            cmd.Parameters.Add(new SqlParameter("@descripcion",    SqlDbType.VarChar, 256) { Value = (object?)p.Descripcion ?? DBNull.Value });
            return cmd.ExecuteNonQuery() >= 0 ? "OK" : "No se insertó";
        }

        public string Editar(DPresentacion p)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_presentacion", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idpresentacion", SqlDbType.Int)          { Value = p.Idpresentacion });
            cmd.Parameters.Add(new SqlParameter("@nombre",         SqlDbType.VarChar, 50)  { Value = p.Nombre });
            cmd.Parameters.Add(new SqlParameter("@descripcion",    SqlDbType.VarChar, 256) { Value = (object?)p.Descripcion ?? DBNull.Value });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó";
        }

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_presentacion", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idpresentacion", SqlDbType.Int) { Value = id });
            try { return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se eliminó"; }
            catch (SqlException ex) when (ex.Number == 547)
            { return "No se puede eliminar: la presentación tiene artículos asociados."; }
        }

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_presentacion", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable Buscar(string texto)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spbuscar_presentacion", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@textobuscar", SqlDbType.VarChar, 50) { Value = texto });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }
}
