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
        public DataTable Numeraciones { get; set; } = new();

        public void OnGet() => Numeraciones = NNumeracion.Mostrar();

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
