using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public static class Conexion
    {
        private static IConfiguration? _config;

        public static void Inicializar(IConfiguration config) => _config = config;

        public static string Cn =>
            _config?.GetConnectionString("dbventas")
            ?? throw new InvalidOperationException("Cadena de conexión no configurada.");

        public static SqlConnection GetConnection() => new SqlConnection(Cn);
    }
}
