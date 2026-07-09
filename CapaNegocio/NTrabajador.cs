using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NTrabajador
    {
        // El hash se aplica aquí (capa de negocio) antes de llegar a la BD.
        // La capa de datos solo maneja strings ya hasheados.

        public static DataTable Login(string usuario, string password)
        {
            var hash = Seguridad.HashPassword(password);
            return new DTrabajador().Login(new DTrabajador { Usuario = usuario, Password = hash });
        }

        public static string Insertar(DTrabajador t)
        {
            // Contraseña siempre obligatoria en alta (validado en la página)
            t.Password = Seguridad.HashPassword(t.Password);
            return new DTrabajador().Insertar(t);
        }

        public static string Editar(DTrabajador t)
        {
            // Si el admin no ingresó nueva contraseña, se envía vacío → SP conserva la actual
            if (!string.IsNullOrWhiteSpace(t.Password))
                t.Password = Seguridad.HashPassword(t.Password);
            return new DTrabajador().Editar(t);
        }

        public static string Eliminar(int id)        => new DTrabajador().Eliminar(id);
        public static DataTable Mostrar()            => new DTrabajador().Mostrar();
        public static DataTable BuscarApellidos(string texto) => new DTrabajador().BuscarApellidos(texto);
        public static string Desbloquear(int id)     => new DTrabajador().Desbloquear(id);
    }
}
