using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DCliente
    {
        public int      Idcliente     { get; set; }
        public string   Nombre        { get; set; } = "";
        public string   Apellidos     { get; set; } = "";
        public string   Sexo          { get; set; } = "";
        public DateTime FechaNac      { get; set; }
        public string   TipoDocumento { get; set; } = "";
        public string   NumDocumento  { get; set; } = "";
        public string   Direccion     { get; set; } = "";
        public string   Telefono      { get; set; } = "";
        public string   Email         { get; set; } = "";

        public string Insertar(DCliente c)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_cliente", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcliente",        SqlDbType.Int)          { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@nombre",           SqlDbType.VarChar, 50)  { Value = c.Nombre });
            cmd.Parameters.Add(new SqlParameter("@apellidos",        SqlDbType.VarChar, 40)  { Value = c.Apellidos });
            cmd.Parameters.Add(new SqlParameter("@sexo",             SqlDbType.VarChar, 1)   { Value = c.Sexo });
            cmd.Parameters.Add(new SqlParameter("@fecha_nacimiento", SqlDbType.Date)         { Value = c.FechaNac });
            cmd.Parameters.Add(new SqlParameter("@tipo_documento",   SqlDbType.VarChar, 20)  { Value = c.TipoDocumento });
            cmd.Parameters.Add(new SqlParameter("@num_documento",    SqlDbType.VarChar, 11)  { Value = c.NumDocumento });
            cmd.Parameters.Add(new SqlParameter("@direccion",        SqlDbType.VarChar, 100) { Value = (object?)c.Direccion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@telefono",         SqlDbType.VarChar, 10)  { Value = (object?)c.Telefono ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@email",            SqlDbType.VarChar, 50)  { Value = (object?)c.Email ?? DBNull.Value });
            return cmd.ExecuteNonQuery() >= 0 ? "OK" : "No se insertó";
        }

        public string Editar(DCliente c)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_cliente", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcliente",        SqlDbType.Int)          { Value = c.Idcliente });
            cmd.Parameters.Add(new SqlParameter("@nombre",           SqlDbType.VarChar, 50)  { Value = c.Nombre });
            cmd.Parameters.Add(new SqlParameter("@apellidos",        SqlDbType.VarChar, 40)  { Value = c.Apellidos });
            cmd.Parameters.Add(new SqlParameter("@sexo",             SqlDbType.VarChar, 1)   { Value = c.Sexo });
            cmd.Parameters.Add(new SqlParameter("@fecha_nacimiento", SqlDbType.Date)         { Value = c.FechaNac });
            cmd.Parameters.Add(new SqlParameter("@tipo_documento",   SqlDbType.VarChar, 20)  { Value = c.TipoDocumento });
            cmd.Parameters.Add(new SqlParameter("@num_documento",    SqlDbType.VarChar, 11)  { Value = c.NumDocumento });
            cmd.Parameters.Add(new SqlParameter("@direccion",        SqlDbType.VarChar, 100) { Value = (object?)c.Direccion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@telefono",         SqlDbType.VarChar, 10)  { Value = (object?)c.Telefono ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@email",            SqlDbType.VarChar, 50)  { Value = (object?)c.Email ?? DBNull.Value });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó";
        }

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_cliente", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcliente", SqlDbType.Int) { Value = id });
            try { return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se eliminó"; }
            catch { return "No se puede eliminar: el cliente tiene ventas registradas."; }
        }

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_cliente", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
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
