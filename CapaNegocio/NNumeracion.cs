using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NNumeracion
    {
        public static DataTable Mostrar()             => new DNumeracion().Mostrar();
        public static string    Editar(DNumeracion n) => new DNumeracion().Editar(n);
        public static DataTable ObtenerDatosPorTipo(string tipo) => new DNumeracion().ObtenerDatosPorTipo(tipo);
    }
}
