using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Dashboard
{
    [Authorize]
    public class IndexModel : PageModel
    {
        // Contadores históricos
        public int TotalArticulos { get; set; }
        public int TotalClientes  { get; set; }
        public int TotalVentas    { get; set; }
        public int TotalIngresos  { get; set; }

        // KPIs del día
        public int     VentasHoy         { get; set; }
        public decimal MontoHoy          { get; set; }
        public decimal IsvHoy            { get; set; }
        public int     VentasAyer        { get; set; }
        public decimal MontoAyer         { get; set; }
        public int     StockCriticoCount { get; set; }

        public DataTable Stock         { get; set; } = new();
        public DataTable UltimasVentas { get; set; } = new();

        public void OnGet()
        {
            Stock         = NArticulo.StockArticulos();
            UltimasVentas = GetUltimasVentas();

            TotalArticulos = ContarTabla("articulo");
            TotalClientes  = ContarTabla("cliente");
            TotalVentas    = ContarTabla("venta");
            TotalIngresos  = ContarTabla("ingreso");

            CargarKpisDia();
        }

        private static int ContarTabla(string tabla)
        {
            // Whitelist para evitar inyeccion SQL
            var permitidas = new HashSet<string> { "articulo", "cliente", "venta", "ingreso" };
            if (!permitidas.Contains(tabla)) return 0;

            // Ventas anuladas e ingresos anulados no deben contar como movimientos
            // reales, igual que en spdashboard_kpis (estado='ACTIVA'/'Activo').
            var where = tabla switch
            {
                "venta"   => " WHERE estado = 'ACTIVA'",
                "ingreso" => " WHERE estado = 'Activo'",
                _         => ""
            };

            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand($"SELECT COUNT(*) FROM {tabla}{where}", con);
            con.Open();
            return (int)(cmd.ExecuteScalar() ?? 0);
        }

        private void CargarKpisDia()
        {
            try
            {
                using var con = Conexion.GetConnection();
                using var cmd = new SqlCommand("spdashboard_kpis", con)
                {
                    CommandType = CommandType.StoredProcedure
                };
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                if (dt.Rows.Count > 0)
                {
                    var r = dt.Rows[0];
                    VentasHoy         = Convert.ToInt32(r["ventas_hoy"]);
                    MontoHoy          = Convert.ToDecimal(r["monto_hoy"]);
                    IsvHoy            = Convert.ToDecimal(r["isv_hoy"]);
                    VentasAyer        = Convert.ToInt32(r["ventas_ayer"]);
                    MontoAyer         = Convert.ToDecimal(r["monto_ayer"]);
                    StockCriticoCount = Convert.ToInt32(r["stock_critico_count"]);
                }
            }
            catch { /* SP no creado aun, ignorar */ }
        }

        private static DataTable GetUltimasVentas()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            // TOP 10 ultimas ventas activas
            var sql = @"SELECT TOP 10
                            v.idventa,
                            v.numero_factura,
                            ISNULL(c.nombre + ' ' + c.apellidos, 'CONSUMIDOR FINAL') AS nombre_cliente,
                            ISNULL(t.nombre + ' ' + t.apellidos, '')                  AS cajero,
                            v.fecha,
                            v.total,
                            v.tipo_pago,
                            v.estado
                        FROM venta v
                        LEFT JOIN cliente    c ON c.idcliente    = v.idcliente
                        LEFT JOIN trabajador t ON t.idtrabajador = v.idtrabajador
                        ORDER BY v.idventa DESC";
            new SqlDataAdapter(new SqlCommand(sql, con)).Fill(dt);
            return dt;
        }
    }
}
