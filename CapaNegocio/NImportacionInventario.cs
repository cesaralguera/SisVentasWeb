using SisVentasWeb.CapaDatos;

namespace SisVentasWeb.CapaNegocio
{
    public class NImportacionInventario
    {
        public static CatalogosImportacion CargarCatalogos()
            => new DImportacionInventario().CargarCatalogos();

        // Crea los articulos y el ingreso de apertura con sus lineas en una
        // sola transaccion. Lanza excepcion (tras el rollback) si algo falla.
        public static ResultadoImportacion ImportarLote(List<FilaInventario> filas, CabeceraApertura cab)
            => new DImportacionInventario().ImportarLote(filas, cab);
    }
}
