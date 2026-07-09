using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NProveedor
    {
        public static string    Insertar(DProveedor p) => new DProveedor().Insertar(p);
        public static string    Editar(DProveedor p)   => new DProveedor().Editar(p);
        public static string    Eliminar(int id)       => new DProveedor().Eliminar(id);
        public static DataTable Mostrar()              => new DProveedor().Mostrar();
    }
}
