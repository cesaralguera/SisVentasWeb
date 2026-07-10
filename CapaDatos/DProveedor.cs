using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DProveedor
    {
        public int    Idproveedor   { get; set; }
        public string Codigo        { get; set; } = "";
        public string RazonSocial   { get; set; } = "";
        public string Rtn           { get; set; } = "";
        public string TipoDocumento { get; set; } = "";
        public string NumDocumento  { get; set; } = "";
        public string Contacto      { get; set; } = "";
        public string Direccion     { get; set; } = "";
        public string Telefono      { get; set; } = "";
        public string Email         { get; set; } = "";
        public bool   Estado        { get; set; } = true;

        public string Insertar(DProveedor p)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_proveedor", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idproveedor",    SqlDbType.Int)          { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@razon_social",   SqlDbType.VarChar, 100) { Value = p.RazonSocial });
            cmd.Parameters.Add(new SqlParameter("@rtn",            SqlDbType.VarChar, 14)  { Value = (object?)p.Rtn.NullIfEmpty()           ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@tipo_documento", SqlDbType.VarChar, 25)  { Value = (object?)p.TipoDocumento.NullIfEmpty()  ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@num_documento",  SqlDbType.VarChar, 20)  { Value = (object?)p.NumDocumento.NullIfEmpty()   ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@contacto",       SqlDbType.VarChar, 80)  { Value = (object?)p.Contacto.NullIfEmpty()       ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@direccion",      SqlDbType.VarChar, 150) { Value = (object?)p.Direccion.NullIfEmpty()      ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@telefono",       SqlDbType.VarChar, 15)  { Value = (object?)p.Telefono.NullIfEmpty()       ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@email",          SqlDbType.VarChar, 50)  { Value = (object?)p.Email.NullIfEmpty()          ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@estado",         SqlDbType.Bit)          { Value = p.Estado });
            cmd.ExecuteNonQuery();
            return "OK";
        }

        public string Editar(DProveedor p)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_proveedor", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idproveedor",    SqlDbType.Int)          { Value = p.Idproveedor });
            cmd.Parameters.Add(new SqlParameter("@razon_social",   SqlDbType.VarChar, 100) { Value = p.RazonSocial });
            cmd.Parameters.Add(new SqlParameter("@rtn",            SqlDbType.VarChar, 14)  { Value = (object?)p.Rtn.NullIfEmpty()           ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@tipo_documento", SqlDbType.VarChar, 25)  { Value = (object?)p.TipoDocumento.NullIfEmpty()  ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@num_documento",  SqlDbType.VarChar, 20)  { Value = (object?)p.NumDocumento.NullIfEmpty()   ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@contacto",       SqlDbType.VarChar, 80)  { Value = (object?)p.Contacto.NullIfEmpty()       ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@direccion",      SqlDbType.VarChar, 150) { Value = (object?)p.Direccion.NullIfEmpty()      ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@telefono",       SqlDbType.VarChar, 15)  { Value = (object?)p.Telefono.NullIfEmpty()       ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@email",          SqlDbType.VarChar, 50)  { Value = (object?)p.Email.NullIfEmpty()          ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@estado",         SqlDbType.Bit)          { Value = p.Estado });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó";
        }

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_proveedor", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idproveedor", SqlDbType.Int) { Value = id });
            try { return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se eliminó"; }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return "No se puede eliminar: el proveedor tiene ingresos registrados.";
            }
            catch (Exception ex)
            {
                return "Error al eliminar: " + ex.Message;
            }
        }

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            new SqlDataAdapter(new SqlCommand("spmostrar_proveedor", con) { CommandType = CommandType.StoredProcedure }).Fill(dt);
            return dt;
        }
    }
}
