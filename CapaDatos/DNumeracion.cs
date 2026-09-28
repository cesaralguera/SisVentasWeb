using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DNumeracion
    {
        public int       IdNumeracion          { get; set; }
        public string    Tipo                  { get; set; } = "";
        public string    Descripcion           { get; set; } = "";
        public int       SiguienteNumero       { get; set; } = 1;
        public int       LongitudNumero        { get; set; } = 6;
        public string    Cai                   { get; set; } = "";
        public string    RangoInicio           { get; set; } = "";
        public string    RangoFin              { get; set; } = "";
        public DateTime? FechaLimiteEmision    { get; set; }
        public string    NumeroEstablecimiento { get; set; } = "";
        public string    NumeroPuntoEmision    { get; set; } = "";
        public string    TipoDocumento         { get; set; } = "";
        public bool      Estado                { get; set; } = true;

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_numeracion", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        // Datos SAR (cai/rango/fecha límite) de un tipo de numeración
        // puntual -- usado al imprimir/reimprimir una venta para saber
        // con cuál numeración se generó (FACTURA fiscal o FACTURA_INTERNA).
        public DataTable ObtenerDatosPorTipo(string tipo)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            var sql = @"SELECT cai, rango_inicio, rango_fin, fecha_limite_emision,
                               numero_establecimiento, numero_punto_emision, tipo_documento
                        FROM numeracion WHERE tipo = @tipo";
            using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add(new SqlParameter("@tipo", SqlDbType.VarChar, 30) { Value = tipo });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public string Editar(DNumeracion n)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_numeracion", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@id_numeracion",          SqlDbType.Int)          { Value = n.IdNumeracion });
            cmd.Parameters.Add(new SqlParameter("@descripcion",            SqlDbType.VarChar, 100) { Value = n.Descripcion });
            cmd.Parameters.Add(new SqlParameter("@siguiente_numero",       SqlDbType.Int)          { Value = n.SiguienteNumero });
            cmd.Parameters.Add(new SqlParameter("@longitud_numero",        SqlDbType.Int)          { Value = n.LongitudNumero });
            cmd.Parameters.Add(new SqlParameter("@cai",                    SqlDbType.NVarChar, 60) { Value = (object?)n.Cai.NullIfEmpty()                   ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@rango_inicio",           SqlDbType.NVarChar, 20) { Value = (object?)n.RangoInicio.NullIfEmpty()            ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@rango_fin",              SqlDbType.NVarChar, 20) { Value = (object?)n.RangoFin.NullIfEmpty()               ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@fecha_limite_emision",   SqlDbType.Date)         { Value = (object?)n.FechaLimiteEmision                   ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@numero_establecimiento", SqlDbType.NChar,    3)  { Value = (object?)n.NumeroEstablecimiento.NullIfEmpty()  ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@numero_punto_emision",   SqlDbType.NChar,    3)  { Value = (object?)n.NumeroPuntoEmision.NullIfEmpty()     ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@tipo_documento",         SqlDbType.NChar,    2)  { Value = (object?)n.TipoDocumento.NullIfEmpty()          ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@estado",                 SqlDbType.Bit)          { Value = n.Estado });
            try
            {
                return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó el registro";
            }
            catch (SqlException ex)
            {
                return ex.Message;
            }
        }
    }

    internal static class StringExtensions
    {
        public static string? NullIfEmpty(this string s) => string.IsNullOrWhiteSpace(s) ? null : s;
    }
}
