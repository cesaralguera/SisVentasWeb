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

        public int Insertar(DIngreso i)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_ingreso", con) { CommandType = CommandType.StoredProcedure };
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

        public string Eliminar(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("speliminar_ingreso", con) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add(new SqlParameter("@idingreso", SqlDbType.Int) { Value = id });
            try { cmd.ExecuteNonQuery(); return "OK"; }
            catch (Exception ex) { return ex.Message; }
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
        public int      StockInicial      { get; set; }
        public int      StockActual       { get; set; }
        public DateTime FechaProduccion   { get; set; }
        public DateTime FechaVencimiento  { get; set; }

        public int Insertar(DDetalleIngreso d)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spinsertar_detalle_ingreso", con) { CommandType = CommandType.StoredProcedure };
            var outId = new SqlParameter("@iddetalle_ingreso", SqlDbType.Int) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(outId);
            cmd.Parameters.Add(new SqlParameter("@idingreso",         SqlDbType.Int)   { Value = d.Idingreso });
            cmd.Parameters.Add(new SqlParameter("@idarticulo",        SqlDbType.Int)   { Value = d.Idarticulo });
            cmd.Parameters.Add(new SqlParameter("@precio_compra",     SqlDbType.Money) { Value = d.PrecioCompra });
            cmd.Parameters.Add(new SqlParameter("@precio_venta",      SqlDbType.Money) { Value = d.PrecioVenta });
            cmd.Parameters.Add(new SqlParameter("@stock_inicial",     SqlDbType.Int)   { Value = d.StockInicial });
            cmd.Parameters.Add(new SqlParameter("@stock_actual",      SqlDbType.Int)   { Value = d.StockActual });
            cmd.Parameters.Add(new SqlParameter("@fecha_produccion",  SqlDbType.Date)  { Value = d.FechaProduccion });
            cmd.Parameters.Add(new SqlParameter("@fecha_vencimiento", SqlDbType.Date)  { Value = d.FechaVencimiento });
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outId.Value);
        }
    }
}
