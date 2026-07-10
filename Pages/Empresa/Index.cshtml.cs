using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.Pages.Empresa
{
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        public DataRow   Empresa      { get; set; } = null!;
        public DataTable Socios       { get; set; } = new();
        public bool      TieneEmpresa { get; set; }

        public void OnGet()
        {
            var dt = new DEmpresa().Obtener();
            TieneEmpresa = dt.Rows.Count > 0;
            if (TieneEmpresa)
            {
                Empresa = dt.Rows[0];
                Socios  = new DEmpresaSocio().Mostrar(Convert.ToInt32(Empresa["idempresa"]));
            }
        }

        public async Task<IActionResult> OnPostGuardarAsync(
            int Idempresa, string RazonSocial, string NombreComercial,
            string Rtn, string Direccion, string Telefono,
            string Email, string SitioWeb, string RegimenFiscal, decimal Isv,
            IFormFile? LogoFile)
        {
            byte[]? logo = null;
            if (LogoFile != null && LogoFile.Length > 0)
            {
                using var ms = new MemoryStream();
                await LogoFile.CopyToAsync(ms);
                logo = ms.ToArray();
            }

            var emp = new DEmpresa
            {
                Idempresa       = Idempresa,
                RazonSocial     = RazonSocial.Trim().ToUpper(),
                NombreComercial = NombreComercial?.Trim() ?? "",
                Rtn             = Rtn.Trim(),
                Direccion       = Direccion.Trim(),
                Telefono        = Telefono?.Trim() ?? "",
                Email           = Email?.Trim() ?? "",
                SitioWeb        = SitioWeb?.Trim() ?? "",
                RegimenFiscal   = RegimenFiscal,
                Isv             = Isv,
                Logo            = logo
            };

            var rpta = Idempresa == 0
                ? new DEmpresa().Insertar(emp)
                : new DEmpresa().Editar(emp);

            TempData["Mensaje"] = rpta == "OK"
                ? (Idempresa == 0 ? "Empresa registrada correctamente." : "Datos actualizados correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostAgregarSocio(int IdempresaSocio, string NombreSocio,
            string RtnPersonal, string Cargo, decimal Participacion)
        {
            var s = new DEmpresaSocio
            {
                Idempresa     = IdempresaSocio,
                Nombre        = NombreSocio.Trim().ToUpper(),
                RtnPersonal   = RtnPersonal?.Trim() ?? "",
                Cargo         = Cargo,
                Participacion = Participacion
            };
            var rpta = s.Insertar(s);
            TempData["Mensaje"] = rpta == "OK" ? "Socio agregado correctamente." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminarSocio(int idsocio)
        {
            var rpta = new DEmpresaSocio().Eliminar(idsocio);
            TempData["Mensaje"] = rpta == "OK" ? "Socio eliminado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
