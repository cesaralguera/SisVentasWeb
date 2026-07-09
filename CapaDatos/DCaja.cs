using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DCajaMovimiento
    {
        public int      Idcaja       { get; set; }
        public int      Idtrabajador { get; set; }
        public string   Tipo         { get; set; } = "";
        public string   Concepto     { get; set; } = "";
        public decimal  Monto        { get; set; }
    }

    public class DCajaData
    {
        public int Abrir(int idCajaPunto, int idTrabajador, decimal montoInicial)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spcaja_abrir", con) { CommandType = CommandType.StoredProcedure };
            var outId = new SqlParameter("@idcaja", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(new SqlParameter("@idcaja_punto",  SqlDbType.Int)   { Value = idCajaPunto });
            cmd.Parameters.Add(new SqlParameter("@idtrabajador",  SqlDbType.Int)   { Value = idTrabajador });
            cmd.Parameters.Add(new SqlParameter("@monto_inicial", SqlDbType.Money) { Value = montoInicial });
            cmd.Parameters.Add(outId);
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outId.Value);
        }

        public DataTable Cerrar(int idCaja, decimal montoContado, string observaciones)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spcaja_cerrar", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcaja",        SqlDbType.Int)          { Value = idCaja });
            cmd.Parameters.Add(new SqlParameter("@monto_contado", SqlDbType.Money)        { Value = montoContado });
            cmd.Parameters.Add(new SqlParameter("@observaciones", SqlDbType.VarChar, 300) { Value = (object?)observaciones.NullIfEmpty() ?? DBNull.Value });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public string RegistrarMovimiento(DCajaMovimiento m)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spcaja_movimiento", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcaja",       SqlDbType.Int)          { Value = m.Idcaja });
            cmd.Parameters.Add(new SqlParameter("@idtrabajador", SqlDbType.Int)          { Value = m.Idtrabajador });
            cmd.Parameters.Add(new SqlParameter("@tipo",         SqlDbType.VarChar, 10)  { Value = m.Tipo });
            cmd.Parameters.Add(new SqlParameter("@concepto",     SqlDbType.VarChar, 200) { Value = m.Concepto });
            cmd.Parameters.Add(new SqlParameter("@monto",        SqlDbType.Money)        { Value = m.Monto });
            try { cmd.ExecuteNonQuery(); return "OK"; }
            catch (Exception ex) { return ex.Message; }
        }

        // NULL = todas las cajas; N = solo esa caja física
        public DataTable EstadoActual(int? idCajaPunto = null)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spcaja_estado_actual", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcaja_punto", SqlDbType.Int) { Value = (object?)idCajaPunto ?? DBNull.Value });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable MovimientosTurno(int idCaja)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spcaja_movimientos_turno", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcaja", SqlDbType.Int) { Value = idCaja });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable Historial(int? idCajaPunto, DateTime? desde, DateTime? hasta, int? idTrabajador = null)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spcaja_historial", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idcaja_punto",  SqlDbType.Int)  { Value = (object?)idCajaPunto  ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@desde",         SqlDbType.Date) { Value = (object?)desde        ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@hasta",         SqlDbType.Date) { Value = (object?)hasta        ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@idtrabajador",  SqlDbType.Int)  { Value = (object?)idTrabajador ?? DBNull.Value });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable ListarPuntos()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            new SqlDataAdapter(new SqlCommand("spcaja_listar_puntos", con) { CommandType = CommandType.StoredProcedure }).Fill(dt);
            return dt;
        }
    }
}
