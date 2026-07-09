using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NPresentacion
    {
        public static string    Insertar(DPresentacion p)  => new DPresentacion().Insertar(p);
        public static string    Editar(DPresentacion p)    => new DPresentacion().Editar(p);
        public static string    Eliminar(int id)           => new DPresentacion().Eliminar(id);
        public static DataTable Mostrar()                  => new DPresentacion().Mostrar();
        public static DataTable Buscar(string texto)       => new DPresentacion().Buscar(texto);
    }
}
