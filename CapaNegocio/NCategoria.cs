using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NCategoria
    {
        public static string    Insertar(DCategoria c)      => new DCategoria().Insertar(c);
        public static string    Editar(DCategoria c)        => new DCategoria().Editar(c);
        public static string    Eliminar(int id)            => new DCategoria().Eliminar(id);
        public static DataTable Mostrar()                   => new DCategoria().Mostrar();
        public static DataTable Buscar(string texto)        => new DCategoria().Buscar(texto);
    }
}
