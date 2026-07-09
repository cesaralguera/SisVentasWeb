using System.Data;
using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NVenta
    {
        public static (int idventa, string numeroFactura) Insertar(DVenta v, List<DDetalleVenta> detalle, int? idCaja = null)
            => new DVenta().Insertar(v, detalle, idCaja);

        public static string Anular(int id)
            => new DVenta().Anular(id);

        public static DataTable Mostrar(DateTime? desde = null, DateTime? hasta = null, string? estado = null)
            => new DVenta().Mostrar(desde, hasta, estado);

        public static DataTable MostrarDetalle(int idventa)
            => new DVenta().MostrarDetalle(idventa);

        public static DataTable StockVenta()
            => new DVenta().StockVenta();
    }
}
