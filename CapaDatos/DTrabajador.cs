using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DTrabajador
    {
        public int      Idtrabajador { get; set; }
        public string   Nombre       { get; set; } = "";
        public string   Apellidos    { get; set; } = "";
        public string   Sexo         { get; set; } = "";
        public DateTime FechaNac     { get; set; }
        public string   NumDocumento { get; set; } = "";
        public string   Direccion    { get; set; } = "";
        public string   Telefono     { get; set; } = "";
        public string   Email        { get; set; } = "";
        public string   Acceso       { get; set; } = "";
        public string   Usuario      { get; set; } = "";
        public string   Password     { get; set; } = "";

        public DataTable Login(DTrabajador t)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("splogin", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@usuario",  SqlDbType.VarChar, 20) { Value = t.Usuario });
            cmd.Parameters.Add(new SqlParameter("@password", SqlDbType.VarChar, 50) { Value = t.Password });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public string Insertar(DTrabajador t)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_trabajador", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idtrabajador",     SqlDbType.Int)          { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@nombre",           SqlDbType.VarChar, 20)  { Value = t.Nombre });
            cmd.Parameters.Add(new SqlParameter("@apellidos",        SqlDbType.VarChar, 40)  { Value = t.Apellidos });
            cmd.Parameters.Add(new SqlParameter("@sexo",             SqlDbType.VarChar, 1)   { Value = t.Sexo });
            cmd.Parameters.Add(new SqlParameter("@fecha_nacimiento", SqlDbType.Date)         { Value = t.FechaNac });
            cmd.Parameters.Add(new SqlParameter("@num_documento",    SqlDbType.VarChar, 8)   { Value = t.NumDocumento });
            cmd.Parameters.Add(new SqlParameter("@direccion",        SqlDbType.VarChar, 100) { Value = t.Direccion });
            cmd.Parameters.Add(new SqlParameter("@telefono",         SqlDbType.VarChar, 10)  { Value = t.Telefono });
            cmd.Parameters.Add(new SqlParameter("@email",            SqlDbType.VarChar, 50)  { Value = t.Email });
            cmd.Parameters.Add(new SqlParameter("@acceso",           SqlDbType.VarChar, 20)  { Value = t.Acceso });
            cmd.Parameters.Add(new SqlParameter("@usuario",          SqlDbType.VarChar, 20)  { Value = t.Usuario });
            cmd.Parameters.Add(new SqlParameter("@password",         SqlDbType.VarChar, 20)  { Value = t.Password });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se insertó el registro";
        }

        public string Editar(DTrabajador t)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_trabajador", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idtrabajador",     SqlDbType.Int)          { Value = t.Idtrabajador });
            cmd.Parameters.Add(new SqlParameter("@nombre",           SqlDbType.VarChar, 20)  { Value = t.Nombre });
            cmd.Parameters.Add(new SqlParameter("@apellidos",        SqlDbType.VarChar, 40)  { Value = t.Apellidos });
            cmd.Parameters.Add(new SqlParameter("@sexo",             SqlDbType.VarChar, 1)   { Value = t.Sexo });
            cmd.Parameters.Add(new SqlParameter("@fecha_nacimiento", SqlDbType.Date)         { Value = t.FechaNac });
            cmd.Parameters.Add(new SqlParameter("@num_documento",    SqlDbType.VarChar, 8)   { Value = t.NumDocumento });
            cmd.Parameters.Add(new SqlParameter("@direccion",        SqlDbType.VarChar, 100) { Value = t.Direccion });
            cmd.Parameters.Add(new SqlParameter("@telefono",         SqlDbType.VarChar, 10)  { Value = t.Telefono });
            cmd.Parameters.Add(new SqlParameter("@email",            SqlDbType.VarChar, 50)  { Value = t.Email });
            cmd.Parameters.Add(new SqlParameter("@acceso",           SqlDbType.VarChar, 20)  { Value = t.Acceso });
            cmd.Parameters.Add(new SqlParameter("@usuario",          SqlDbType.VarChar, 20)  { Value = t.Usuario });
            cmd.Parameters.Add(new SqlParameter("@password",         SqlDbType.VarChar, 20)  { Value = t.Password });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó el registro";
        }

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_trabajador", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idtrabajador", SqlDbType.Int) { Value = id });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se eliminó el registro";
        }

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_trabajador", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable BuscarApellidos(string texto)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spbuscar_trabajador_apellidos", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@textobuscar", SqlDbType.VarChar, 50) { Value = texto });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }
}
