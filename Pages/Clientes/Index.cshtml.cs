using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Clientes
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable Clientes     { get; set; } = new();
        public int       TotalNatural { get; set; }
        public int       TotalJuridica{ get; set; }
        public decimal   MontoTotal   { get; set; }

        public void OnGet()
        {
            Clientes = NCliente.Mostrar();
            foreach (DataRow r in Clientes.Rows)
            {
                if (r["tipo_persona"].ToString() == "Juridica") TotalJuridica++;
                else TotalNatural++;
                if (r["monto_total"] != DBNull.Value)
                    MontoTotal += Convert.ToDecimal(r["monto_total"]);
            }
        }

        public IActionResult OnPostGuardar(int Idcliente, string Nombre, string Apellidos,
            string Sexo, DateTime FechaNac, string TipoPersona, string TipoDocumento,
            string NumDocumento, string Rtn, string Direccion, string Telefono, string Email)
        {
            var c = new DCliente
            {
                Idcliente     = Idcliente,
                Nombre        = Nombre.Trim().ToUpper(),
                Apellidos     = Apellidos?.Trim().ToUpper() ?? "",
                Sexo          = Sexo,
                FechaNac      = FechaNac,
                TipoPersona   = TipoPersona,
                TipoDocumento = TipoDocumento,
                NumDocumento  = NumDocumento.Trim(),
                Rtn           = Rtn?.Trim() ?? "",
                Direccion     = Direccion?.Trim() ?? "",
                Telefono      = Telefono?.Trim() ?? "",
                Email         = Email?.Trim() ?? ""
            };
            var rpta = Idcliente == 0 ? NCliente.Insertar(c) : NCliente.Editar(c);
            TempData["Mensaje"] = rpta == "OK"
                ? (Idcliente == 0 ? "Cliente creado correctamente." : "Cliente actualizado correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NCliente.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Cliente eliminado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
