using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DArticulo
    {
        public int    Idarticulo     { get; set; }
        public string Codigo         { get; set; } = "";
        public string Nombre         { get; set; } = "";
        public string Descripcion    { get; set; } = "";
        public byte[] Imagen         { get; set; } = Array.Empty<byte>();
        public int    Idcategoria    { get; set; }
        public int    Idpresentacion { get; set; }
        public string  Codbarra      { get; set; } = "";
        public decimal PrecioCompra  { get; set; } = 0;
        public decimal PrecioVenta   { get; set; } = 0;
        public int     StockMinimo   { get; set; } = 5;
        public bool    Estado        { get; set; } = true;
        public bool    VendidoPorPeso { get; set; } = false;
        public string TextoBuscar    { get; set; } = "";

        // Arma el comando de spinsertar_articulo con sus 13 parametros.
        // Lo comparten Insertar (que abre su propia conexion) e
        // InsertarEnTransaccion (que corre dentro de la transaccion de la
        // carga masiva), para que la lista de parametros exista una sola vez
        // y las dos rutas no puedan divergir al agregar una columna nueva.
        private static SqlCommand ConstruirCmdInsertar(DArticulo a, SqlConnection con, SqlTransaction? tx)
        {
            var cmd = new SqlCommand("spinsertar_articulo", con, tx) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idarticulo",     SqlDbType.Int)           { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@codigo",         SqlDbType.VarChar, 20)   { Direction = ParameterDirection.Output }); // generado por el sistema
            cmd.Parameters.Add(new SqlParameter("@nombre",         SqlDbType.VarChar, 70)   { Value = a.Nombre });
            cmd.Parameters.Add(new SqlParameter("@descripcion",    SqlDbType.VarChar, 200)  { Value = (object?)a.Descripcion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@imagen",         SqlDbType.Image)         { Value = a.Imagen.Length > 0 ? a.Imagen : DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@idcategoria",    SqlDbType.Int)           { Value = a.Idcategoria });
            cmd.Parameters.Add(new SqlParameter("@idpresentacion", SqlDbType.Int)           { Value = a.Idpresentacion });
            cmd.Parameters.Add(new SqlParameter("@codbarra",       SqlDbType.NVarChar, 50)  { Value = CodbarraODbNull(a.Codbarra) });
            cmd.Parameters.Add(new SqlParameter("@precio_compra",  SqlDbType.Decimal)       { Value = a.PrecioCompra, Precision = 10, Scale = 2 });
            cmd.Parameters.Add(new SqlParameter("@precio_venta",   SqlDbType.Decimal)       { Value = a.PrecioVenta,  Precision = 10, Scale = 2 });
            cmd.Parameters.Add(new SqlParameter("@stock_minimo",   SqlDbType.Int)           { Value = a.StockMinimo });
            cmd.Parameters.Add(new SqlParameter("@estado",         SqlDbType.Bit)           { Value = a.Estado });
            cmd.Parameters.Add(new SqlParameter("@vendido_por_peso", SqlDbType.Bit)         { Value = a.VendidoPorPeso });
            return cmd;
        }

        // El indice unico UQ_articulo_codbarra esta filtrado por
        // "WHERE codbarra IS NOT NULL", asi que NULL se puede repetir pero la
        // cadena vacia NO: el segundo articulo sin codigo de barras chocaria
        // con error 2601. Los formularios web nunca lo notaron porque el
        // enlace de modelo de ASP.NET convierte "" en null solo; la carga
        // masiva si manda "" al no tener ese enlace de por medio.
        private static object CodbarraODbNull(string? codbarra)
            => string.IsNullOrWhiteSpace(codbarra) ? DBNull.Value : codbarra.Trim();

        public string Insertar(DArticulo a)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = ConstruirCmdInsertar(a, con, null);
            try
            {
                cmd.ExecuteNonQuery();
                a.Codigo = cmd.Parameters["@codigo"].Value?.ToString() ?? "";
                return "OK";
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return "No se puede guardar: la categoría o presentación seleccionada ya no existe.";
            }
        }

        // Version transaccional usada por la carga masiva de inventario
        // (DImportacionInventario): inserta el articulo dentro de la
        // transaccion del importador y devuelve el idarticulo generado, que
        // el llamador necesita para crear la linea de detalle_ingreso.
        //
        // A diferencia de Insertar, NO captura el error 547 ni ningun otro:
        // dentro de una transaccion la excepcion tiene que subir para que el
        // importador haga rollback. Tragarsela y devolver un texto de error
        // dejaria la carga a medias, con articulos creados sin existencias.
        // Por eso son dos metodos con nombres distintos y no una sobrecarga:
        // confundirlos tiene que ser imposible.
        public int InsertarEnTransaccion(DArticulo a, SqlConnection con, SqlTransaction tx)
        {
            using var cmd = ConstruirCmdInsertar(a, con, tx);
            cmd.CommandTimeout = 120;
            cmd.ExecuteNonQuery();
            a.Codigo = cmd.Parameters["@codigo"].Value?.ToString() ?? "";
            return Convert.ToInt32(cmd.Parameters["@idarticulo"].Value);
        }

        public string Editar(DArticulo a)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_articulo", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idarticulo",     SqlDbType.Int)          { Value = a.Idarticulo });
            cmd.Parameters.Add(new SqlParameter("@nombre",         SqlDbType.VarChar, 70)  { Value = a.Nombre });
            cmd.Parameters.Add(new SqlParameter("@descripcion",    SqlDbType.VarChar, 200) { Value = (object?)a.Descripcion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@imagen",         SqlDbType.Image)        { Value = a.Imagen.Length > 0 ? a.Imagen : DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@idcategoria",    SqlDbType.Int)          { Value = a.Idcategoria });
            cmd.Parameters.Add(new SqlParameter("@idpresentacion", SqlDbType.Int)          { Value = a.Idpresentacion });
            cmd.Parameters.Add(new SqlParameter("@codbarra",       SqlDbType.NVarChar, 50)  { Value = CodbarraODbNull(a.Codbarra) });
            cmd.Parameters.Add(new SqlParameter("@precio_compra",  SqlDbType.Decimal)       { Value = a.PrecioCompra, Precision = 10, Scale = 2 });
            cmd.Parameters.Add(new SqlParameter("@precio_venta",   SqlDbType.Decimal)       { Value = a.PrecioVenta,  Precision = 10, Scale = 2 });
            cmd.Parameters.Add(new SqlParameter("@stock_minimo",   SqlDbType.Int)           { Value = a.StockMinimo });
            cmd.Parameters.Add(new SqlParameter("@estado",         SqlDbType.Bit)           { Value = a.Estado });
            cmd.Parameters.Add(new SqlParameter("@vendido_por_peso", SqlDbType.Bit)         { Value = a.VendidoPorPeso });
            try
            {
                return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó el registro";
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return "No se puede guardar: la categoría o presentación seleccionada ya no existe.";
            }
        }

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_articulo", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idarticulo", SqlDbType.Int) { Value = id });
            try { return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se eliminó el registro"; }
            catch (SqlException ex) when (ex.Number == 547)
            { return "No se puede eliminar: el artículo tiene movimientos registrados."; }
        }

        public DataTable Mostrar()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_articulo", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable BuscarNombre(string texto)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spbuscar_articulo_nombre", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@textobuscar", SqlDbType.VarChar, 50) { Value = texto });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable StockArticulos()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spstock_articulos", con) { CommandType = CommandType.StoredProcedure };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }
}
