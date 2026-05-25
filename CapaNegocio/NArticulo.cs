using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NArticulo
    {
        public static string Insertar(DArticulo a)        => new DArticulo().Insertar(a);
        public static string Editar(DArticulo a)          => new DArticulo().Editar(a);
        public static string Eliminar(int id)             => new DArticulo().Eliminar(id);
        public static DataTable Mostrar()                 => new DArticulo().Mostrar();
        public static DataTable BuscarNombre(string txt)  => new DArticulo().BuscarNombre(txt);
        public static DataTable StockArticulos()          => new DArticulo().StockArticulos();
    }
}
