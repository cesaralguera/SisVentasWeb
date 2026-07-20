using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DConfiguracionSistema
    {
        public int    IdConfiguracion         { get; set; }
        public int    ItemsPorPagina          { get; set; } = 20;
        public int    MinutosExpiracionSesion { get; set; } = 480;
        public bool   ModoMantenimiento       { get; set; }
        public string RutaRespaldos           { get; set; } = "";
        public int    MaxRespaldosConservar   { get; set; } = 10;

        public DataTable Obtener()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spObtenerConfiguracionSistema", con)
                { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public string Editar(DConfiguracionSistema c)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spEditarConfiguracionSistema", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@items_por_pagina",          SqlDbType.Int)          { Value = c.ItemsPorPagina });
            cmd.Parameters.Add(new SqlParameter("@minutos_expiracion_sesion", SqlDbType.Int)          { Value = c.MinutosExpiracionSesion });
            cmd.Parameters.Add(new SqlParameter("@modo_mantenimiento",        SqlDbType.Bit)          { Value = c.ModoMantenimiento });
            cmd.Parameters.Add(new SqlParameter("@ruta_respaldos",           SqlDbType.NVarChar, 260) { Value = c.RutaRespaldos });
            cmd.Parameters.Add(new SqlParameter("@max_respaldos_conservar",  SqlDbType.Int)          { Value = c.MaxRespaldosConservar });
            try
            {
                return cmd.ExecuteNonQuery() >= 0 ? "OK" : "No se actualizó";
            }
            catch (SqlException ex) when (ex.Number == 50000)
            {
                // RAISERROR sin numero explicito (validacion de rangos del SP) -> mensaje seguro de mostrar
                return ex.Message;
            }
        }

        /// <summary>
        /// Ejecuta BACKUP DATABASE contra la carpeta configurada, registra el
        /// resultado en respaldo_historial y aplica la política de retención.
        /// CommandTimeout en 30 min (no infinito) para que un problema real de
        /// disco/permisos falle con SqlException en vez de colgar la request.
        /// </summary>
        // Un BACKUP DATABASE puede tardar minutos; si el administrador
        // hace doble clic (o abre dos pestañas) mientras uno ya está
        // corriendo, el segundo NO debe arrancar en paralelo -- podría
        // pisar el mismo archivo de destino o saturar el disco. Este
        // semáforo (capacidad 1) hace que el segundo intento falle de
        // inmediato con un mensaje claro en vez de competir por los
        // mismos recursos.
        private static readonly SemaphoreSlim _respaldoLock = new(1, 1);

        public string GenerarRespaldo(string rutaCarpeta, string usuario, out string nombreArchivo)
        {
            if (!_respaldoLock.Wait(0))
            {
                nombreArchivo = "";
                throw new RespaldoEnCursoException();
            }

            try
            {
                // Milisegundos en el nombre para que dos clics casi simultaneos no generen el mismo archivo
                nombreArchivo = $"dbventas_{DateTime.Now:yyyyMMdd_HHmmssfff}.bak";
                var rutaCompleta = Path.Combine(rutaCarpeta, nombreArchivo);

                try
                {
                    using (var con = Conexion.GetConnection())
                    {
                        con.Open();
                        using var cmd = new SqlCommand("spRespaldarBaseDatos", con)
                        {
                            CommandType = CommandType.StoredProcedure,
                            CommandTimeout = 1800
                        };
                        cmd.Parameters.Add(new SqlParameter("@ruta_destino", SqlDbType.NVarChar, 400) { Value = rutaCompleta });
                        cmd.ExecuteNonQuery();
                    }

                    long? tamano = null;
                    try { tamano = new FileInfo(rutaCompleta).Length; } catch { /* la app web puede no tener permiso de lectura aunque SQL Server sí escribió */ }

                    RegistrarRespaldo(nombreArchivo, rutaCompleta, tamano, usuario, exitoso: true, mensajeError: null);
                    AplicarRetencion();
                    return "OK";
                }
                catch (SqlException ex)
                {
                    RegistrarRespaldo(nombreArchivo, rutaCompleta, null, usuario, exitoso: false, mensajeError: ex.Message);
                    throw;
                }
            }
            finally
            {
                _respaldoLock.Release();
            }
        }

        private static void RegistrarRespaldo(string nombreArchivo, string rutaCompleta, long? tamanoBytes,
            string usuario, bool exitoso, string? mensajeError)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spRegistrarRespaldo", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@nombre_archivo",    SqlDbType.NVarChar, 150) { Value = nombreArchivo });
            cmd.Parameters.Add(new SqlParameter("@ruta_completa",     SqlDbType.NVarChar, 400) { Value = rutaCompleta });
            cmd.Parameters.Add(new SqlParameter("@tamano_bytes",      SqlDbType.BigInt)        { Value = (object?)tamanoBytes ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@usuario_generador", SqlDbType.VarChar, 100)  { Value = (object?)usuario ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@exitoso",           SqlDbType.Bit)           { Value = exitoso });
            cmd.Parameters.Add(new SqlParameter("@mensaje_error",     SqlDbType.NVarChar, 400) { Value = (object?)mensajeError ?? DBNull.Value });
            cmd.ExecuteNonQuery();
        }

        // ─────────────────────────────────────────────
        // Política de retención: cada respaldo exitoso ocupa espacio
        // en disco indefinidamente si nadie los borra a mano, así que
        // después de generar uno nuevo se revisan todos los respaldos
        // exitosos ordenados del más reciente al más viejo y se
        // eliminan (archivo físico + registro en el historial) los
        // que sobran más allá de MaxRespaldosConservar. Los respaldos
        // fallidos no cuentan aquí -- se conservan en el historial
        // como registro de auditoría, aunque no ocupen espacio en disco.
        // ─────────────────────────────────────────────
        private void AplicarRetencion()
        {
            var historial = ListarHistorial();
            var maxConservar = MaxRespaldosConservar > 0 ? MaxRespaldosConservar : 10;
            var exitosos = historial.Select("exitoso = 1", "fecha_generado DESC");

            for (int i = maxConservar; i < exitosos.Length; i++)
            {
                var fila = exitosos[i];
                try { File.Delete(fila["ruta_completa"].ToString()!); } catch { /* archivo ya borrado o bloqueado, no debe frenar la retención */ }

                using var con = Conexion.GetConnection(); con.Open();
                using var cmd = new SqlCommand("spEliminarRespaldoHistorial", con)
                    { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.Add(new SqlParameter("@id_respaldo", SqlDbType.Int) { Value = fila["id_respaldo"] });
                cmd.ExecuteNonQuery();
            }
        }

        public DataTable ListarHistorial()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spListarRespaldos", con)
                { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataRow? ObtenerRespaldoPorId(int id)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spObtenerRespaldoPorId", con)
                { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@id_respaldo", SqlDbType.Int) { Value = id });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }
    }

    /// <summary>
    /// Cachea la fila de configuración 30s para no golpear la BD en cada
    /// login/página. Invalidar() se llama justo después de editar con éxito.
    /// </summary>
    public static class ConfiguracionSistemaProvider
    {
        private static DConfiguracionSistema? _cache;
        private static DateTime _expira = DateTime.MinValue;
        private static readonly object _lock = new();

        public static DConfiguracionSistema Obtener()
        {
            lock (_lock)
            {
                if (_cache == null || DateTime.Now > _expira)
                {
                    var dt = new DConfiguracionSistema().Obtener();
                    _cache = dt.Rows.Count > 0 ? Mapear(dt.Rows[0]) : new DConfiguracionSistema();
                    _expira = DateTime.Now.AddSeconds(30);
                }
                return _cache;
            }
        }

        public static void Invalidar()
        {
            lock (_lock) { _expira = DateTime.MinValue; }
        }

        private static DConfiguracionSistema Mapear(DataRow r) => new()
        {
            IdConfiguracion         = Convert.ToInt32(r["id_configuracion"]),
            ItemsPorPagina          = Convert.ToInt32(r["items_por_pagina"]),
            MinutosExpiracionSesion = Convert.ToInt32(r["minutos_expiracion_sesion"]),
            ModoMantenimiento       = Convert.ToBoolean(r["modo_mantenimiento"]),
            RutaRespaldos           = r["ruta_respaldos"].ToString() ?? "",
            MaxRespaldosConservar   = Convert.ToInt32(r["max_respaldos_conservar"])
        };
    }

    public class RespaldoEnCursoException : Exception
    {
        public RespaldoEnCursoException() : base("Ya hay un respaldo en curso. Espere a que termine antes de iniciar otro.") { }
    }
}
