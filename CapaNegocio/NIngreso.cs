using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NIngreso
    {
        public static string    Eliminar(int id)                  => new DIngreso().Eliminar(id);
        public static DataTable Mostrar()                         => new DIngreso().Mostrar();
        public static DataTable MostrarDetalle(int idingreso)     => new DIngreso().MostrarDetalle(idingreso);

        // Inserta cabecera + todas las lineas de un ingreso en una sola transaccion.
        public static int InsertarCompleto(DIngreso i, List<DDetalleIngreso> detalles)
            => new DIngreso().InsertarCompleto(i, detalles);
    }
}
