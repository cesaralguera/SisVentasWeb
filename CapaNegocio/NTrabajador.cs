using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NTrabajador
    {
        public static DataTable Login(string usuario, string password)
            => new DTrabajador().Login(new DTrabajador { Usuario = usuario, Password = password });

        public static string Insertar(DTrabajador t) => new DTrabajador().Insertar(t);
        public static string Editar(DTrabajador t)   => new DTrabajador().Editar(t);
        public static string Eliminar(int id)        => new DTrabajador().Eliminar(id);
        public static DataTable Mostrar()            => new DTrabajador().Mostrar();
        public static DataTable BuscarApellidos(string texto) => new DTrabajador().BuscarApellidos(texto);
    }
}
