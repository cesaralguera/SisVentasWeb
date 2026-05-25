using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NIngreso
    {
        public static int       Insertar(DIngreso i)              => new DIngreso().Insertar(i);
        public static string    Eliminar(int id)                  => new DIngreso().Eliminar(id);
        public static DataTable Mostrar()                         => new DIngreso().Mostrar();
        public static DataTable MostrarDetalle(int idingreso)     => new DIngreso().MostrarDetalle(idingreso);
        public static int       InsertarDetalle(DDetalleIngreso d) => new DDetalleIngreso().Insertar(d);
    }
}
