using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DEmpresa
    {
        public int      Idempresa       { get; set; }
        public string   RazonSocial     { get; set; } = "";
        public string   NombreComercial { get; set; } = "";
        public string   Rtn             { get; set; } = "";
        public string   Direccion       { get; set; } = "";
        public string   Telefono        { get; set; } = "";
        public string   Email           { get; set; } = "";
        public string   SitioWeb        { get; set; } = "";
        public string   RegimenFiscal   { get; set; } = "Formal";
        public decimal  Isv             { get; set; } = 15;
        public byte[]?  Logo            { get; set; }

        public DataTable Obtener()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spObtenerEmpresa", con)
                { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public string Insertar(DEmpresa e)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spInsertarEmpresa", con)
                { CommandType = CommandType.StoredProcedure };
            AgregarParametros(cmd, e);
            return cmd.ExecuteNonQuery() >= 0 ? "OK" : "No se insertó";
        }

        public string Editar(DEmpresa e)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spEditarEmpresa", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idempresa", SqlDbType.Int) { Value = e.Idempresa });
            AgregarParametros(cmd, e);
            return cmd.ExecuteNonQuery() >= 0 ? "OK" : "No se actualizó";
        }

        // Toggle independiente del formulario general de empresa: decide si
        // las ventas nuevas usan la numeración fiscal CAI o la numeración
        // interna sin CAI (ver módulo Numeraciones). Es una sola fila, así
        // que un UPDATE sin WHERE alcanza (mismo patrón que el resto de
        // "tabla de una fila" del proyecto, ej. configuracion_sistema).
        public string ActualizarUsarNumeracionFiscal(bool usarFiscal)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("UPDATE empresa SET usar_numeracion_fiscal = @v", con);
            cmd.Parameters.Add(new SqlParameter("@v", SqlDbType.Bit) { Value = usarFiscal });
            return cmd.ExecuteNonQuery() >= 0 ? "OK" : "No se actualizó";
        }

        private static void AgregarParametros(SqlCommand cmd, DEmpresa e)
        {
            cmd.Parameters.Add(new SqlParameter("@razon_social",    SqlDbType.VarChar, 150) { Value = e.RazonSocial });
            cmd.Parameters.Add(new SqlParameter("@nombre_comercial", SqlDbType.VarChar, 100) { Value = (object?)e.NombreComercial ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@rtn",             SqlDbType.VarChar, 14)  { Value = e.Rtn });
            cmd.Parameters.Add(new SqlParameter("@direccion",       SqlDbType.VarChar, 200) { Value = e.Direccion });
            cmd.Parameters.Add(new SqlParameter("@telefono",        SqlDbType.VarChar, 20)  { Value = (object?)e.Telefono ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@email",           SqlDbType.VarChar, 100) { Value = (object?)e.Email ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@sitio_web",       SqlDbType.VarChar, 100) { Value = (object?)e.SitioWeb ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@regimen_fiscal",  SqlDbType.VarChar, 20)  { Value = e.RegimenFiscal });
            cmd.Parameters.Add(new SqlParameter("@isv",             SqlDbType.Decimal)      { Value = e.Isv, Precision = 5, Scale = 2 });
            cmd.Parameters.Add(new SqlParameter("@logo",            SqlDbType.Image)        { Value = (object?)e.Logo ?? DBNull.Value });
        }
    }

    public class DEmpresaSocio
    {
        public int      Idsocio       { get; set; }
        public int      Idempresa     { get; set; }
        public string   Nombre        { get; set; } = "";
        public string   RtnPersonal   { get; set; } = "";
        public string   Cargo         { get; set; } = "";
        public decimal  Participacion { get; set; }

        public DataTable Mostrar(int idempresa)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spMostrarSocios", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idempresa", SqlDbType.Int) { Value = idempresa });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public string Insertar(DEmpresaSocio s)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spInsertarSocio", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idempresa",     SqlDbType.Int)          { Value = s.Idempresa });
            cmd.Parameters.Add(new SqlParameter("@nombre",        SqlDbType.VarChar, 100) { Value = s.Nombre });
            cmd.Parameters.Add(new SqlParameter("@rtn_personal",  SqlDbType.VarChar, 14)  { Value = (object?)s.RtnPersonal ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@cargo",         SqlDbType.VarChar, 50)  { Value = s.Cargo });
            cmd.Parameters.Add(new SqlParameter("@participacion", SqlDbType.Decimal)      { Value = s.Participacion, Precision = 5, Scale = 2 });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se insertó";
        }

        public string Eliminar(int idsocio)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spEliminarSocio", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idsocio", SqlDbType.Int) { Value = idsocio });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se eliminó";
        }
    }
}
