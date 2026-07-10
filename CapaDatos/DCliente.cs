using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DCliente
    {
        public int      Idcliente     { get; set; }
        public string   Codigo        { get; set; } = "";
        public string   Nombre        { get; set; } = "";
        public string   Apellidos     { get; set; } = "";
        public string   Sexo          { get; set; } = "";
        public DateTime FechaNac      { get; set; }
        public string   TipoPersona   { get; set; } = "Natural";
        public string   TipoDocumento { get; set; } = "";
        public string   NumDocumento  { get; set; } = "";
        public string   Rtn           { get; set; } = "";
        public string   Direccion     { get; set; } = "";
        public string   Telefono      { get; set; } = "";
        public string   Email         { get; set; } = "";

        public string Insertar(DCliente c)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_cliente", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcliente",        SqlDbType.Int)          { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@nombre",           SqlDbType.VarChar, 80)  { Value = c.Nombre });
            cmd.Parameters.Add(new SqlParameter("@apellidos",        SqlDbType.VarChar, 60)  { Value = c.Apellidos });
            cmd.Parameters.Add(new SqlParameter("@sexo",             SqlDbType.VarChar, 1)   { Value = c.Sexo });
            cmd.Parameters.Add(new SqlParameter("@fecha_nacimiento", SqlDbType.Date)         { Value = c.FechaNac });
            cmd.Parameters.Add(new SqlParameter("@tipo_persona",     SqlDbType.VarChar, 10)  { Value = c.TipoPersona });
            cmd.Parameters.Add(new SqlParameter("@tipo_documento",   SqlDbType.VarChar, 25)  { Value = c.TipoDocumento });
            cmd.Parameters.Add(new SqlParameter("@num_documento",    SqlDbType.VarChar, 14)  { Value = c.NumDocumento });
            cmd.Parameters.Add(new SqlParameter("@rtn",              SqlDbType.VarChar, 14)  { Value = (object?)c.Rtn.NullIfEmpty() ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@direccion",        SqlDbType.VarChar, 100) { Value = (object?)c.Direccion.NullIfEmpty() ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@telefono",         SqlDbType.VarChar, 15)  { Value = (object?)c.Telefono.NullIfEmpty() ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@email",            SqlDbType.VarChar, 50)  { Value = (object?)c.Email.NullIfEmpty() ?? DBNull.Value });
            cmd.ExecuteNonQuery();
            return "OK";
        }

        public string Editar(DCliente c)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_cliente", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcliente",        SqlDbType.Int)          { Value = c.Idcliente });
            cmd.Parameters.Add(new SqlParameter("@nombre",           SqlDbType.VarChar, 80)  { Value = c.Nombre });
            cmd.Parameters.Add(new SqlParameter("@apellidos",        SqlDbType.VarChar, 60)  { Value = c.Apellidos });
            cmd.Parameters.Add(new SqlParameter("@sexo",             SqlDbType.VarChar, 1)   { Value = c.Sexo });
            cmd.Parameters.Add(new SqlParameter("@fecha_nacimiento", SqlDbType.Date)         { Value = c.FechaNac });
            cmd.Parameters.Add(new SqlParameter("@tipo_persona",     SqlDbType.VarChar, 10)  { Value = c.TipoPersona });
            cmd.Parameters.Add(new SqlParameter("@tipo_documento",   SqlDbType.VarChar, 25)  { Value = c.TipoDocumento });
            cmd.Parameters.Add(new SqlParameter("@num_documento",    SqlDbType.VarChar, 14)  { Value = c.NumDocumento });
            cmd.Parameters.Add(new SqlParameter("@rtn",              SqlDbType.VarChar, 14)  { Value = (object?)c.Rtn.NullIfEmpty() ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@direccion",        SqlDbType.VarChar, 100) { Value = (object?)c.Direccion.NullIfEmpty() ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@telefono",         SqlDbType.VarChar, 15)  { Value = (object?)c.Telefono.NullIfEmpty() ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@email",            SqlDbType.VarChar, 50)  { Value = (object?)c.Email.NullIfEmpty() ?? DBNull.Value });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó";
        }

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_cliente", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcliente", SqlDbType.Int) { Value = id });
            try { return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se eliminó"; }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return "No se puede eliminar: el cliente tiene ventas registradas.";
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
            new SqlDataAdapter(new SqlCommand("spmostrar_cliente", con) { CommandType = CommandType.StoredProcedure }).Fill(dt);
            return dt;
        }

        public DataTable BuscarApellidos(string texto)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spbuscar_cliente_apellidos", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@textobuscar", SqlDbType.VarChar, 50) { Value = texto });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }

}
