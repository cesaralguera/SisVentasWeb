using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DIngreso
    {
        public int      Idingreso        { get; set; }
        public int      Idtrabajador     { get; set; }
        public int      Idproveedor      { get; set; }
        public DateTime Fecha            { get; set; }
        public string   TipoComprobante  { get; set; } = "";
        public string   Serie            { get; set; } = "";
        public string   Correlativo      { get; set; } = "";
        public decimal  Igv              { get; set; }
        public string   Estado           { get; set; } = "";

        // Inserta la cabecera del ingreso dentro de una transaccion ya abierta
        // y devuelve el idingreso generado. Lo usan InsertarCompleto (flujo
        // normal del modulo Ingresos) y DImportacionInventario (carga masiva),
        // para que la lista de parametros de spinsertar_ingreso viva en un
        // solo lugar en vez de estar copiada en dos archivos.
        internal static int InsertarCabecera(DIngreso i, SqlConnection con, SqlTransaction tx)
        {
            using var cmd = new SqlCommand("spinsertar_ingreso", con, tx) { CommandType = CommandType.StoredProcedure, CommandTimeout = 120 };
            var outId = new SqlParameter("@idingreso", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(outId);
            cmd.Parameters.Add(new SqlParameter("@idtrabajador",     SqlDbType.Int)          { Value = i.Idtrabajador });
            cmd.Parameters.Add(new SqlParameter("@idproveedor",      SqlDbType.Int)          { Value = i.Idproveedor });
            cmd.Parameters.Add(new SqlParameter("@fecha",            SqlDbType.Date)         { Value = i.Fecha });
            cmd.Parameters.Add(new SqlParameter("@tipo_comprobante", SqlDbType.VarChar, 20)  { Value = i.TipoComprobante });
            cmd.Parameters.Add(new SqlParameter("@serie",            SqlDbType.VarChar, 4)   { Value = i.Serie });
            cmd.Parameters.Add(new SqlParameter("@correlativo",      SqlDbType.VarChar, 7)   { Value = i.Correlativo });
            cmd.Parameters.Add(new SqlParameter("@igv",              SqlDbType.Decimal)      { Value = i.Igv, Precision = 4, Scale = 2 });
            cmd.Parameters.Add(new SqlParameter("@estado",           SqlDbType.VarChar, 7)   { Value = i.Estado });
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outId.Value);
        }

        // Inserta una linea de detalle dentro de una transaccion ya abierta.
        // Mismo motivo que InsertarCabecera: un solo lugar para los 9
        // parametros de spinsertar_detalle_ingreso.
        internal static void InsertarDetalle(DDetalleIngreso d, int idingreso, SqlConnection con, SqlTransaction tx)
        {
            using var cmd = new SqlCommand("spinsertar_detalle_ingreso", con, tx) { CommandType = CommandType.StoredProcedure, CommandTimeout = 120 };
            cmd.Parameters.Add(new SqlParameter("@iddetalle_ingreso", SqlDbType.Int)   { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@idingreso",         SqlDbType.Int)   { Value = idingreso });
            cmd.Parameters.Add(new SqlParameter("@idarticulo",        SqlDbType.Int)   { Value = d.Idarticulo });
            cmd.Parameters.Add(new SqlParameter("@precio_compra",     SqlDbType.Money) { Value = d.PrecioCompra });
            cmd.Parameters.Add(new SqlParameter("@precio_venta",      SqlDbType.Money) { Value = d.PrecioVenta });
            cmd.Parameters.Add(new SqlParameter("@stock_inicial",     SqlDbType.Decimal) { Value = d.StockInicial, Precision = 10, Scale = 3 });
            cmd.Parameters.Add(new SqlParameter("@stock_actual",      SqlDbType.Decimal) { Value = d.StockActual,  Precision = 10, Scale = 3 });
            cmd.Parameters.Add(new SqlParameter("@fecha_produccion",  SqlDbType.Date)  { Value = d.FechaProduccion });
            cmd.Parameters.Add(new SqlParameter("@fecha_vencimiento", SqlDbType.Date)  { Value = d.FechaVencimiento });
            cmd.ExecuteNonQuery();
        }

        // Inserta cabecera + lista de detalles en una sola transaccion.
        // Devuelve el idingreso, o lanza excepcion (con rollback) si algo falla.
        public int InsertarCompleto(DIngreso i, List<DDetalleIngreso> detalles)
        {
            using var con = Conexion.GetConnection();
            con.Open();
            using var tx = con.BeginTransaction();
            try
            {
                var idingreso = InsertarCabecera(i, con, tx);

                foreach (var d in detalles)
                    InsertarDetalle(d, idingreso, con, tx);

                tx.Commit();
                return idingreso;
            }
            catch
            {
                // spinsertar_detalle_ingreso usa SET XACT_ABORT ON: un error ahi
                // puede dejar la transaccion ya deshecha por SQL Server antes de
                // llegar aqui, por lo que el Rollback explicito se protege aparte.
                try { tx.Rollback(); } catch { /* la transaccion ya fue revertida */ }
                throw;
            }
        }

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_ingreso", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idingreso", SqlDbType.Int) { Value = id });
            try { cmd.ExecuteNonQuery(); return "OK"; }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return "No se puede eliminar: el ingreso tiene ventas registradas que ya consumieron su stock.";
            }
            catch (Exception)
            {
                return "No se pudo eliminar el ingreso. Intente nuevamente.";
            }
        }

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_ingreso", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable MostrarDetalle(int idingreso)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_detalle_ingreso", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@textobuscar", SqlDbType.VarChar, 50) { Value = idingreso.ToString() });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }

    public class DDetalleIngreso
    {
        public int      Iddetalle_ingreso { get; set; }
        public int      Idingreso         { get; set; }
        public int      Idarticulo        { get; set; }
        public decimal  PrecioCompra      { get; set; }
        public decimal  PrecioVenta       { get; set; }
        public decimal  StockInicial      { get; set; }
        public decimal  StockActual       { get; set; }
        public DateTime FechaProduccion   { get; set; }
        public DateTime FechaVencimiento  { get; set; }
    }
}
