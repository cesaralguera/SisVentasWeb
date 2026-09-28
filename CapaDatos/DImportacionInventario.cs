using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    /// <summary>Gravedad de un problema detectado en una fila del Excel.</summary>
    public enum SeveridadFila
    {
        /// <summary>Bloquea la importacion completa (regla todo o nada).</summary>
        Error,
        /// <summary>Solo informa; la fila se importa igual.</summary>
        Advertencia
    }

    /// <summary>Un problema concreto de una fila: que campo y por que.</summary>
    public record ProblemaFila(string Campo, string Motivo, SeveridadFila Severidad);

    /// <summary>
    /// Una fila del Excel de inventario, ya leida y tipada.
    /// Viaja de la vista previa a la confirmacion serializada como JSON en un
    /// campo oculto (mismo patron que el CarritoJson del modulo Ingresos), asi
    /// que todas sus propiedades tienen que ser publicas y con setter.
    /// </summary>
    public class FilaInventario
    {
        /// <summary>Numero de fila tal como se ve en Excel, para que el usuario la encuentre.</summary>
        public int NumeroFilaExcel { get; set; }

        public string   Nombre           { get; set; } = "";
        public string   Descripcion      { get; set; } = "";
        public string   Categoria        { get; set; } = "";
        public string   Presentacion     { get; set; } = "";
        public string   CodigoBarras     { get; set; } = "";
        public decimal  PrecioCompra     { get; set; }
        public decimal  PrecioVenta      { get; set; }
        public int      StockMinimo      { get; set; } = 5;
        public bool     VendidoPorPeso   { get; set; }
        public decimal  CantidadInicial  { get; set; }
        public DateTime FechaVencimiento { get; set; }

        /// <summary>Ids resueltos contra el catalogo durante la validacion.</summary>
        public int Idcategoria    { get; set; }
        public int Idpresentacion { get; set; }

        /// <summary>Id del articulo creado. Solo se llena durante la importacion.</summary>
        public int Idarticulo { get; set; }

        public List<ProblemaFila> Problemas { get; set; } = new();

        /// <summary>
        /// Valor textual original de cada columna del archivo subido, tal como
        /// venia. Sirve para regenerar el Excel de errores con las mismas
        /// columnas que el usuario mando, en vez de con las columnas oficiales.
        /// </summary>
        public Dictionary<string, string> Crudo { get; set; } = new();

        public bool TieneError       => Problemas.Any(p => p.Severidad == SeveridadFila.Error);
        public bool TieneAdvertencia => Problemas.Any(p => p.Severidad == SeveridadFila.Advertencia);

        public void Agregar(string campo, string motivo, SeveridadFila severidad = SeveridadFila.Error)
            => Problemas.Add(new ProblemaFila(campo, motivo, severidad));

        /// <summary>Todos los motivos en una sola linea, para la tabla y el Excel de errores.</summary>
        public string MotivosTexto => string.Join(" | ", Problemas.Select(p => p.Motivo));
    }

    /// <summary>Datos de la cabecera del ingreso de apertura que crea la importacion.</summary>
    public class CabeceraApertura
    {
        public int      Idtrabajador { get; set; }
        public int      Idproveedor  { get; set; }
        public DateTime Fecha        { get; set; } = DateTime.Today;
    }

    /// <summary>Resultado de una importacion que llego a ejecutarse.</summary>
    public record ResultadoImportacion(int Idingreso, string Correlativo, int ArticulosCreados);

    /// <summary>
    /// Catalogos y claves existentes, cargados una sola vez por validacion.
    /// Las claves de los diccionarios estan normalizadas (sin tildes, sin
    /// mayusculas, sin espacios de sobra) para que "lacteos" encuentre
    /// "LACTEOS" y el usuario no tenga que escribir el nombre exacto.
    /// </summary>
    public class CatalogosImportacion
    {
        public Dictionary<string, int>       Categorias        { get; init; } = new();
        public Dictionary<string, int>       Presentaciones    { get; init; } = new();
        public List<(int Id, string Nombre)> Proveedores       { get; init; } = new();
        public HashSet<string>               NombresArticulo   { get; init; } = new();
        public HashSet<string>               CodbarrasArticulo { get; init; } = new();

        /// <summary>
        /// Normalizacion compartida por catalogos y encabezados: quita tildes,
        /// pasa a minusculas y colapsa los espacios. Es lo que permite que
        /// "Lacteos ", "LACTEOS" y "lacteos" se consideren el mismo valor.
        /// </summary>
        public static string Normalizar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";

            var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (var c in descompuesto)
            {
                // Descartar los diacriticos que FormD separo de su letra base.
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            // Colapsar espacios internos: "COCA  COLA" queda igual que "COCA COLA".
            var partes = sb.ToString()
                           .Normalize(NormalizationForm.FormC)
                           .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", partes);
        }
    }

    /// <summary>
    /// Acceso a datos de la carga masiva de inventario.
    ///
    /// No define ningun stored procedure propio: reutiliza spinsertar_articulo,
    /// spinsertar_ingreso y spinsertar_detalle_ingreso, los mismos que usan el
    /// CRUD de Articulos y el modulo Ingresos, ejecutandolos dentro de una sola
    /// transaccion de cliente para que la carga sea todo o nada.
    /// </summary>
    public class DImportacionInventario
    {
        /// <summary>Tipo de comprobante de los ingresos que genera la importacion (18 caracteres, cabe en VARCHAR(20)).</summary>
        public const string TipoComprobanteApertura = "INVENTARIO INICIAL";

        /// <summary>Serie reservada para los ingresos de apertura (VARCHAR(4)).</summary>
        public const string SerieApertura = "INV";

        /// <summary>
        /// Trae en una sola conexion todo lo que la validacion necesita
        /// consultar: los catalogos contra los que se resuelven las filas y las
        /// claves ya ocupadas contra las que se detectan duplicados.
        /// </summary>
        public CatalogosImportacion CargarCatalogos()
        {
            var categorias        = new Dictionary<string, int>();
            var presentaciones    = new Dictionary<string, int>();
            var proveedores       = new List<(int, string)>();
            var nombresArticulo   = new HashSet<string>();
            var codbarrasArticulo = new HashSet<string>();

            using var con = Conexion.GetConnection();
            con.Open();

            using (var cmd = new SqlCommand("SELECT idcategoria, nombre FROM categoria", con))
            using (var rd = cmd.ExecuteReader())
                while (rd.Read())
                    categorias[CatalogosImportacion.Normalizar(rd.GetString(1))] = rd.GetInt32(0);

            using (var cmd = new SqlCommand("SELECT idpresentacion, nombre FROM presentacion", con))
            using (var rd = cmd.ExecuteReader())
                while (rd.Read())
                    presentaciones[CatalogosImportacion.Normalizar(rd.GetString(1))] = rd.GetInt32(0);

            // Solo proveedores activos: no tiene sentido ofrecer en el combo uno
            // dado de baja para atribuirle el inventario de apertura.
            using (var cmd = new SqlCommand(
                "SELECT idproveedor, razon_social FROM proveedor WHERE estado = 1 ORDER BY razon_social", con))
            using (var rd = cmd.ExecuteReader())
                while (rd.Read())
                    proveedores.Add((rd.GetInt32(0), rd.GetString(1)));

            using (var cmd = new SqlCommand("SELECT nombre FROM articulo", con))
            using (var rd = cmd.ExecuteReader())
                while (rd.Read())
                    nombresArticulo.Add(CatalogosImportacion.Normalizar(rd.GetString(0)));

            // El codigo de barras se compara tal cual (sin quitar tildes ni bajar
            // a minusculas): es un identificador, no un nombre. Solo se descartan
            // los NULL, que el indice unico filtrado si permite repetir.
            using (var cmd = new SqlCommand("SELECT codbarra FROM articulo WHERE codbarra IS NOT NULL", con))
            using (var rd = cmd.ExecuteReader())
                while (rd.Read())
                {
                    var cb = rd.GetString(0).Trim();
                    if (cb.Length > 0) codbarrasArticulo.Add(cb);
                }

            return new CatalogosImportacion
            {
                Categorias        = categorias,
                Presentaciones    = presentaciones,
                Proveedores       = proveedores,
                NombresArticulo   = nombresArticulo,
                CodbarrasArticulo = codbarrasArticulo
            };
        }

        /// <summary>
        /// Crea todos los articulos y el ingreso de apertura con sus lineas,
        /// dentro de UNA sola transaccion. Si algo falla no queda ni un articulo
        /// creado: la excepcion se propaga al llamador tras el rollback.
        ///
        /// Las filas que llegan aca ya estan validadas y con Idcategoria e
        /// Idpresentacion resueltos; este metodo no valida reglas de negocio.
        /// </summary>
        public ResultadoImportacion ImportarLote(List<FilaInventario> filas, CabeceraApertura cab)
        {
            if (filas.Count == 0)
                throw new InvalidOperationException("No hay filas para importar.");

            using var con = Conexion.GetConnection();
            con.Open();
            using var tx = con.BeginTransaction();
            try
            {
                var correlativo = SiguienteCorrelativo(con, tx);

                // 1. Los articulos primero: la linea de detalle_ingreso necesita
                //    el idarticulo, y el codigo lo genera spinsertar_articulo.
                var dArticulo = new DArticulo();
                foreach (var f in filas)
                {
                    var a = new DArticulo
                    {
                        Nombre         = f.Nombre,
                        Descripcion    = f.Descripcion,
                        Idcategoria    = f.Idcategoria,
                        Idpresentacion = f.Idpresentacion,
                        Codbarra       = f.CodigoBarras,
                        PrecioCompra   = f.PrecioCompra,
                        PrecioVenta    = f.PrecioVenta,
                        StockMinimo    = f.StockMinimo,
                        Estado         = true,
                        VendidoPorPeso = f.VendidoPorPeso
                    };
                    f.Idarticulo = dArticulo.InsertarEnTransaccion(a, con, tx);
                }

                // 2. La cabecera del ingreso de apertura.
                var ingreso = new DIngreso
                {
                    Idtrabajador    = cab.Idtrabajador,
                    Idproveedor     = cab.Idproveedor,
                    Fecha           = cab.Fecha,
                    TipoComprobante = TipoComprobanteApertura,
                    Serie           = SerieApertura,
                    Correlativo     = correlativo,
                    // Un levantamiento de inventario no es una compra con ISV
                    // acreditable: no hay factura de proveedor detras.
                    Igv             = 0m,
                    // Critico: spstock_articulos y los reportes filtran
                    // ingreso.estado <> 'ANULADO'. Cualquier otro valor dejaria
                    // el stock recien cargado invisible en todo el sistema.
                    Estado          = "Activo"
                };
                var idingreso = DIngreso.InsertarCabecera(ingreso, con, tx);

                // 3. Una linea de detalle_ingreso por articulo. Es lo que
                //    realmente crea existencias: el stock sale siempre de
                //    SUM(detalle_ingreso.stock_actual), no de una columna de
                //    articulo. Este SP ademas sincroniza los precios del
                //    catalogo con los del lote.
                foreach (var f in filas)
                {
                    var d = new DDetalleIngreso
                    {
                        Idarticulo   = f.Idarticulo,
                        PrecioCompra = f.PrecioCompra,
                        PrecioVenta  = f.PrecioVenta,
                        // Lote nuevo: nada se ha vendido todavia, asi que el
                        // stock actual arranca igual al inicial.
                        StockInicial = f.CantidadInicial,
                        StockActual  = f.CantidadInicial,
                        // Ambas columnas son NOT NULL en la base. La fecha de
                        // produccion no se pide en el Excel (nadie la sabe para
                        // mercaderia que ya estaba en estanteria), asi que se
                        // usa la del levantamiento.
                        FechaProduccion  = cab.Fecha,
                        FechaVencimiento = f.FechaVencimiento
                    };
                    DIngreso.InsertarDetalle(d, idingreso, con, tx);
                }

                tx.Commit();
                return new ResultadoImportacion(idingreso, correlativo, filas.Count);
            }
            catch
            {
                // spinsertar_detalle_ingreso usa SET XACT_ABORT ON: un error ahi
                // puede dejar la transaccion ya deshecha por SQL Server antes de
                // llegar aqui, por lo que el Rollback explicito se protege
                // aparte (mismo patron que DIngreso.InsertarCompleto).
                try { tx.Rollback(); } catch { /* la transaccion ya fue revertida */ }
                throw;
            }
        }

        /// <summary>
        /// Siguiente correlativo de la serie INV, calculado dentro de la misma
        /// transaccion. No hay restriccion UNIQUE sobre (serie, correlativo), asi
        /// que esto no es un control de integridad: es solo para que el usuario
        /// distinga una carga de otra en el listado de Ingresos.
        /// TRY_CAST protege contra correlativos no numericos preexistentes.
        /// </summary>
        private static string SiguienteCorrelativo(SqlConnection con, SqlTransaction tx)
        {
            using var cmd = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(correlativo AS INT)), 0) FROM ingreso WHERE serie = @serie", con, tx);
            cmd.Parameters.Add(new SqlParameter("@serie", SqlDbType.VarChar, 4) { Value = SerieApertura });
            var ultimo = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
            return (ultimo + 1).ToString("D7", CultureInfo.InvariantCulture);
        }
    }
}
