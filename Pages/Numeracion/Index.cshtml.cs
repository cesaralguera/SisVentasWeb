using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Numeracion
{
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        public DataTable Numeraciones        { get; set; } = new();
        public bool      UsarNumeracionFiscal { get; set; } = true;

        public void OnGet()
        {
            Numeraciones = NNumeracion.Mostrar();

            var emp = new DEmpresa().Obtener();
            if (emp.Rows.Count > 0 && emp.Rows[0]["usar_numeracion_fiscal"] != DBNull.Value)
                UsarNumeracionFiscal = Convert.ToBoolean(emp.Rows[0]["usar_numeracion_fiscal"]);
        }

        public IActionResult OnPostToggleFiscal(bool usarFiscal)
        {
            var rpta = new DEmpresa().ActualizarUsarNumeracionFiscal(usarFiscal);
            TempData["Mensaje"] = rpta == "OK"
                ? (usarFiscal
                    ? "Las ventas nuevas usarán la numeración fiscal CAI."
                    : "Las ventas nuevas usarán la numeración interna (sin CAI, RECIBO).")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostGuardar(
            int      IdNumeracion,
            string   Descripcion,
            int      SiguienteNumero,
            int      LongitudNumero,
            string?  Cai,
            string?  RangoInicio,
            string?  RangoFin,
            string?  FechaLimiteEmision,
            string?  NumeroEstablecimiento,
            string?  NumeroPuntoEmision,
            string?  TipoDocumento,
            bool     Estado = true)
        {
            var n = new DNumeracion
            {
                IdNumeracion          = IdNumeracion,
                Descripcion           = Descripcion,
                SiguienteNumero       = SiguienteNumero < 1 ? 1 : SiguienteNumero,
                LongitudNumero        = LongitudNumero  < 1 ? 1 : LongitudNumero,
                Cai                   = Cai                   ?? "",
                RangoInicio           = RangoInicio           ?? "",
                RangoFin              = RangoFin              ?? "",
                FechaLimiteEmision    = DateTime.TryParse(FechaLimiteEmision, out var fle) ? fle : null,
                NumeroEstablecimiento = NumeroEstablecimiento ?? "",
                NumeroPuntoEmision    = NumeroPuntoEmision    ?? "",
                TipoDocumento         = TipoDocumento         ?? "",
                Estado                = Estado
            };

            var rpta = NNumeracion.Editar(n);
            TempData["Mensaje"] = rpta == "OK" ? "Numeración actualizada correctamente." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
