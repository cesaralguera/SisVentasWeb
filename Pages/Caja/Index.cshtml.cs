using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using System.Security.Claims;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Caja
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable PuntosCaja       { get; set; } = new();
        public DataRow?  CajaAbierta      { get; set; }
        public bool      HayCajaAbierta   { get; set; }
        public DataTable Movimientos      { get; set; } = new();
        public DataTable Historial        { get; set; } = new();

        public decimal VentasAcumuladas   { get; set; }
        public decimal VentasEfectivoAcumuladas { get; set; }
        public decimal IngresosAcumulados { get; set; }
        public decimal EgresosAcumulados  { get; set; }
        public decimal SaldoEstimado      { get; set; }

        // Totales del historial filtrado
        public decimal TotalHistVentas    { get; set; }
        public decimal TotalHistEgresos   { get; set; }
        public decimal TotalHistDiferencia{ get; set; }

        public string Desde     { get; set; } = "";
        public string Hasta     { get; set; } = "";
        public bool   EsAdmin   { get; set; } = false;
        public string MiNombre  { get; set; } = "";

        private int MiId => int.TryParse(User.FindFirst(ClaimTypes.Name)?.Value, out int id) ? id : 0;

        public string? ErrorSetup { get; set; }

        public void OnGet(string desde = "", string hasta = "")
        {
            // Por defecto mostrar el día de hoy si no se envían fechas
            if (string.IsNullOrEmpty(desde) && string.IsNullOrEmpty(hasta))
            {
                desde = DateTime.Today.ToString("yyyy-MM-dd");
                hasta = DateTime.Today.ToString("yyyy-MM-dd");
            }

            Desde   = desde;
            Hasta   = hasta;
            EsAdmin = User.IsInRole("Administrador");
            MiNombre = (User.FindFirst("Nombre")?.Value ?? "") + " " + (User.FindFirst("Apellidos")?.Value ?? "");

            try
            {
                PuntosCaja = NCaja.ListarPuntos();

                var estado = NCaja.EstadoActual();
                HayCajaAbierta = estado.Rows.Count > 0;

                if (HayCajaAbierta)
                {
                    CajaAbierta        = estado.Rows[0];
                    var idCaja         = Convert.ToInt32(CajaAbierta["idcaja"]);
                    VentasAcumuladas   = Convert.ToDecimal(CajaAbierta["ventas_acumuladas"]);
                    VentasEfectivoAcumuladas = Convert.ToDecimal(CajaAbierta["ventas_efectivo_acumuladas"]);
                    IngresosAcumulados = Convert.ToDecimal(CajaAbierta["ingresos_manuales"]);
                    EgresosAcumulados  = Convert.ToDecimal(CajaAbierta["egresos_acumulados"]);
                    SaldoEstimado      = Convert.ToDecimal(CajaAbierta["monto_inicial"])
                                       + VentasEfectivoAcumuladas + IngresosAcumulados - EgresosAcumulados;
                    Movimientos        = NCaja.MovimientosTurno(idCaja);
                }

                DateTime? dtDesde = DateTime.TryParse(desde, out var d) ? d : null;
                DateTime? dtHasta = DateTime.TryParse(hasta, out var h) ? h : null;

                // Cajero solo ve sus propios turnos; admin ve todos
                int? filtroCajero = EsAdmin ? null : MiId;
                Historial = NCaja.Historial(null, dtDesde, dtHasta, filtroCajero);

                foreach (DataRow r in Historial.Rows)
                {
                    if (r["total_ventas"]  != DBNull.Value) TotalHistVentas     += Convert.ToDecimal(r["total_ventas"]);
                    if (r["total_egresos"] != DBNull.Value) TotalHistEgresos    += Convert.ToDecimal(r["total_egresos"]);
                    if (r["diferencia"]    != DBNull.Value) TotalHistDiferencia += Convert.ToDecimal(r["diferencia"]);
                }
            }
            catch (Exception ex) when (ex.Message.Contains("Could not find") || ex.Message.Contains("no encontró"))
            {
                ErrorSetup = "El módulo de caja requiere ejecutar SQL_Caja.sql en la base de datos antes de usarlo.";
            }
        }

        public IActionResult OnPostAbrir(int IdCajaPunto, decimal MontoInicial)
        {
            try
            {
                NCaja.Abrir(IdCajaPunto, MiId, MontoInicial);
                TempData["Mensaje"] = "Caja abierta correctamente.";
                TempData["EsError"] = false;
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = ex.Message.Contains("turno") || ex.Message.Contains("inactiva")
                    ? ex.Message : "Error: " + ex.Message;
                TempData["EsError"] = true;
            }
            return RedirectToPage();
        }

        public IActionResult OnPostCerrar(int IdCaja, decimal MontoContado, string Observaciones)
        {
            try
            {
                var resumen = NCaja.Cerrar(IdCaja, MontoContado, Observaciones ?? "");
                if (resumen.Rows.Count > 0)
                {
                    var r = resumen.Rows[0];
                    TempData["ResumenCierre"] =
                        $"{r["monto_inicial"]}|{r["total_efectivo"]}|{r["total_tarjeta"]}|{r["total_transferencia"]}|{r["total_ingresos"]}|{r["total_egresos"]}|{r["saldo_esperado"]}|{r["monto_contado"]}|{r["diferencia"]}";
                }
                TempData["Mensaje"] = "Caja cerrada. Revisa el resumen del turno.";
                TempData["EsError"] = false;
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error: " + ex.Message;
                TempData["EsError"] = true;
            }
            return RedirectToPage();
        }

        public IActionResult OnPostMovimiento(int IdCaja, string Tipo, string Concepto, decimal Monto)
        {
            var rpta = NCaja.RegistrarMovimiento(new DCajaMovimiento
            {
                Idcaja       = IdCaja,
                Idtrabajador = MiId,
                Tipo         = Tipo,
                Concepto     = Concepto.Trim(),
                Monto        = Monto
            });
            TempData["Mensaje"] = rpta == "OK"
                ? (Tipo == "EGRESO" ? "Egreso registrado." : "Ingreso registrado.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
