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
        public string Codbarra       { get; set; } = "";
        public string TextoBuscar    { get; set; } = "";

        public string Insertar(DArticulo a)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_articulo", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idarticulo",     SqlDbType.Int)          { Direction = ParameterDirection.Output });
            cmd.Parameters.Add(new SqlParameter("@codigo",         SqlDbType.VarChar, 70)  { Value = a.Codigo });
            cmd.Parameters.Add(new SqlParameter("@nombre",         SqlDbType.VarChar, 70)  { Value = a.Nombre });
            cmd.Parameters.Add(new SqlParameter("@descripcion",    SqlDbType.VarChar, 200) { Value = (object?)a.Descripcion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@imagen",         SqlDbType.Image)        { Value = a.Imagen.Length > 0 ? a.Imagen : DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@idcategoria",    SqlDbType.Int)          { Value = a.Idcategoria });
            cmd.Parameters.Add(new SqlParameter("@idpresentacion", SqlDbType.Int)          { Value = a.Idpresentacion });
            cmd.Parameters.Add(new SqlParameter("@codbarra",       SqlDbType.NVarChar, 50) { Value = (object?)a.Codbarra ?? DBNull.Value });
            return cmd.ExecuteNonQuery() >= 0 ? "OK" : "No se insertó el registro";
        }

        public string Editar(DArticulo a)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speditar_articulo", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idarticulo",     SqlDbType.Int)          { Value = a.Idarticulo });
            cmd.Parameters.Add(new SqlParameter("@codigo",         SqlDbType.VarChar, 70)  { Value = a.Codigo });
            cmd.Parameters.Add(new SqlParameter("@nombre",         SqlDbType.VarChar, 70)  { Value = a.Nombre });
            cmd.Parameters.Add(new SqlParameter("@descripcion",    SqlDbType.VarChar, 200) { Value = (object?)a.Descripcion ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@imagen",         SqlDbType.Image)        { Value = a.Imagen.Length > 0 ? a.Imagen : DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@idcategoria",    SqlDbType.Int)          { Value = a.Idcategoria });
            cmd.Parameters.Add(new SqlParameter("@idpresentacion", SqlDbType.Int)          { Value = a.Idpresentacion });
            cmd.Parameters.Add(new SqlParameter("@codbarra",       SqlDbType.NVarChar, 50) { Value = (object?)a.Codbarra ?? DBNull.Value });
            return cmd.ExecuteNonQuery() == 1 ? "OK" : "No se actualizó el registro";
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
