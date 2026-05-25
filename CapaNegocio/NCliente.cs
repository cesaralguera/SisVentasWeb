using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NCliente
    {
        public static string    Insertar(DCliente c)               => new DCliente().Insertar(c);
        public static string    Editar(DCliente c)                 => new DCliente().Editar(c);
        public static string    Eliminar(int id)                   => new DCliente().Eliminar(id);
        public static DataTable Mostrar()                          => new DCliente().Mostrar();
        public static DataTable BuscarApellidos(string texto)      => new DCliente().BuscarApellidos(texto);
    }
}
