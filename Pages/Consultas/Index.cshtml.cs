using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;
using SisVentasWeb.Pages.Consultas.Reportes;

namespace SisVentasWeb.Pages.Consultas
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable Stock        { get; set; } = new();
        public DataTable Ingresos     { get; set; } = new();
        public DataTable Ventas       { get; set; } = new();
        public DataTable TopArticulos { get; set; } = new();
        public DataTable PorCliente   { get; set; } = new();
        public DataTable StockCritico { get; set; } = new();
        public DataTable CajaHistorial{ get; set; } = new();

        public decimal TotalCajaVentas     { get; set; }
        public decimal TotalCajaEgresos    { get; set; }
        public decimal TotalCajaDiferencia { get; set; }

        public decimal TotalIngresos { get; set; }
        public decimal TotalVentas   { get; set; }
        public decimal TotalTopMonto { get; set; }
        public decimal TotalTopUnid  { get; set; }

        // Precios de articulos (consulta disponible para todos los roles)
        public DataTable Precios     { get; set; } = new();

        // Control de acceso por rol
        public bool EsAdmin          { get; set; }
        public int  MiIdTrabajador   { get; set; }
        public bool VerStock         { get; set; }  // solo Administrador
        public bool VerIngresos      { get; set; }  // solo Administrador
        public bool VerStockCritico  { get; set; }  // solo Administrador
        public bool VerPorCliente    { get; set; }  // solo Administrador

        public string Desde    { get; set; } = "";
        public string Hasta    { get; set; } = "";
        public string TabActiva{ get; set; } = "ventas";

        public void OnGet(string tab = "", string desde = "", string hasta = "")
        {
            EsAdmin = User.IsInRole("Administrador");
            MiIdTrabajador = int.TryParse(User.FindFirst(ClaimTypes.Name)?.Value, out int id) ? id : 0;

            VerStock        = EsAdmin;
            VerIngresos     = EsAdmin;
            VerStockCritico = EsAdmin;
            VerPorCliente   = EsAdmin;

            // Tab por defecto según rol
            if (string.IsNullOrEmpty(tab))
                tab = EsAdmin ? "stock" : "ventas";

            // Si el Cajero intenta acceder a una tab que no le corresponde, redirigir a ventas
            if (!EsAdmin && (tab == "stock" || tab == "ingresos" || tab == "stockcrit" || tab == "clientes"))
                tab = "ventas";

            TabActiva = tab;
            Desde     = desde;
            Hasta     = hasta;

            DateTime? dtDesde = DateTime.TryParse(desde, out var d) ? d : null;
            DateTime? dtHasta = DateTime.TryParse(hasta, out var h) ? h : null;

            // Cajero solo ve sus propias ventas y top articulos de sus ventas
            int? filtroCajero = EsAdmin ? null : MiIdTrabajador;

            // Precios disponible para todos los roles
            Precios = NVenta.StockVenta();

            // Stock general solo para Administrador
            if (EsAdmin) Stock = NArticulo.StockArticulos();

            // Ventas filtradas por cajero si aplica
            Ventas = EjecutarSPFechaConCajero("spconsulta_ventas_periodo", dtDesde, dtHasta, filtroCajero);
            foreach (DataRow r in Ventas.Rows)
                if (r["total"] != DBNull.Value) TotalVentas += Convert.ToDecimal(r["total"]);

            // Top artículos filtrado por cajero si aplica
            TopArticulos = EjecutarSPFechaConCajero("spconsulta_top_articulos", dtDesde, dtHasta, filtroCajero);
            foreach (DataRow r in TopArticulos.Rows)
            {
                if (r["total_monto"]    != DBNull.Value) TotalTopMonto += Convert.ToDecimal(r["total_monto"]);
                if (r["total_unidades"] != DBNull.Value) TotalTopUnid  += Convert.ToDecimal(r["total_unidades"]);
            }

            // Datos solo para Administrador
            if (EsAdmin)
            {
                StockCritico = EjecutarSP("spconsulta_stock_critico");
                Ingresos     = EjecutarSPFecha("spconsulta_ingresos_periodo", dtDesde, dtHasta);
                PorCliente   = EjecutarSPFecha("spconsulta_ventas_cliente",   dtDesde, dtHasta);

                foreach (DataRow r in Ingresos.Rows)
                    if (r["Total"] != DBNull.Value) TotalIngresos += Convert.ToDecimal(r["Total"]);
            }

            // Caja: cajero solo ve sus propios turnos
            try
            {
                CajaHistorial = NCaja.Historial(null, dtDesde, dtHasta, filtroCajero);
                foreach (DataRow r in CajaHistorial.Rows)
                {
                    if (r["total_ventas"]  != DBNull.Value) TotalCajaVentas    += Convert.ToDecimal(r["total_ventas"]);
                    if (r["total_egresos"] != DBNull.Value) TotalCajaEgresos   += Convert.ToDecimal(r["total_egresos"]);
                    if (r["diferencia"]    != DBNull.Value) TotalCajaDiferencia+= Convert.ToDecimal(r["diferencia"]);
                }
            }
            catch { /* caja no configurada aun */ }
        }

        public IActionResult OnGetExportarExcel(string tab, string desde, string hasta)
        {
            OnGet(tab, desde, hasta);
            var reporte = ReportesConsulta.Construir(TabActiva, this);
            var bytes = ExportadorExcel.Generar(reporte, Desde, Hasta);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"{TabActiva}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
        }

        public IActionResult OnGetExportarPdf(string tab, string desde, string hasta)
        {
            OnGet(tab, desde, hasta);
            var reporte = ReportesConsulta.Construir(TabActiva, this);
            var bytes = ExportadorPdf.Generar(reporte, Desde, Hasta);
            return File(bytes, "application/pdf", $"{TabActiva}_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
        }

        private static DataTable EjecutarSP(string sp)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand(sp, con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        private static DataTable EjecutarSPFecha(string sp, DateTime? desde, DateTime? hasta)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand(sp, con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@desde", SqlDbType.Date) { Value = (object?)desde ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@hasta", SqlDbType.Date) { Value = (object?)hasta ?? DBNull.Value });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        private static DataTable EjecutarSPFechaConCajero(string sp, DateTime? desde, DateTime? hasta, int? idTrabajador)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand(sp, con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@desde",        SqlDbType.Date) { Value = (object?)desde        ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@hasta",        SqlDbType.Date) { Value = (object?)hasta        ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@idtrabajador", SqlDbType.Int)  { Value = (object?)idTrabajador ?? DBNull.Value });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }
}
