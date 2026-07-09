using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NCaja
    {
        public static int       Abrir(int idCajaPunto, int idTrabajador, decimal montoInicial)
            => new DCajaData().Abrir(idCajaPunto, idTrabajador, montoInicial);

        public static DataTable Cerrar(int idCaja, decimal montoContado, string obs)
            => new DCajaData().Cerrar(idCaja, montoContado, obs);

        public static string    RegistrarMovimiento(DCajaMovimiento m)
            => new DCajaData().RegistrarMovimiento(m);

        public static DataTable EstadoActual(int? idCajaPunto = null)
            => new DCajaData().EstadoActual(idCajaPunto);

        public static DataTable MovimientosTurno(int idCaja)
            => new DCajaData().MovimientosTurno(idCaja);

        public static DataTable Historial(int? idCajaPunto, DateTime? desde, DateTime? hasta, int? idTrabajador = null)
            => new DCajaData().Historial(idCajaPunto, desde, hasta, idTrabajador);

        public static DataTable ListarPuntos()
            => new DCajaData().ListarPuntos();
    }
}
