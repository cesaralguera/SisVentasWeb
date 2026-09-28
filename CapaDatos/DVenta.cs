using System.Data;
using Microsoft.Data.SqlClient;

namespace SisVentasWeb.CapaDatos
{
    public class DVenta
    {
        public int      Idventa        { get; set; }
        public string   NumeroFactura  { get; set; } = "";
        public int?     Idcliente      { get; set; }
        public int      Idtrabajador   { get; set; }
        public DateTime Fecha          { get; set; }
        public decimal  Subtotal       { get; set; }
        public decimal  Descuento      { get; set; }
        public decimal  IsvPorcentaje  { get; set; }
        public decimal  IsvMonto       { get; set; }
        public decimal  Total          { get; set; }
        public string   TipoPago       { get; set; } = "EFECTIVO";
        public decimal  MontoPagado    { get; set; }
        public string   Observaciones  { get; set; } = "";
        public string   Estado         { get; set; } = "ACTIVA";

        // ═════════════════════════════════════════════
        // Inserta cabecera + lista de detalles en una sola
        // transacción de BD (BeginTransaction/Commit/Rollback):
        // una venta con varios artículos nunca debe quedar a
        // medias (ej. cabecera creada pero el descuento de stock
        // de un artículo falla por falta de existencias). Si
        // cualquier paso lanza excepción -- incluido el RAISERROR
        // de "stock insuficiente" que puede venir del SP FIFO
        // (spinsertar_detalle_venta) -- el catch hace Rollback()
        // antes de relanzar, dejando la BD exactamente como
        // estaba antes de intentar la venta.
        // Devuelve (idventa, numeroFactura) o lanza excepción si el stock es insuficiente.
        // ═════════════════════════════════════════════
        public (int idventa, string numeroFactura) Insertar(DVenta v, List<DDetalleVenta> detalle, int? idCaja = null)
        {
            using var con = Conexion.GetConnection();
            con.Open();
            using var tx = con.BeginTransaction();
            try
            {
                // 1. Cabecera
                using var cmd = new SqlCommand("spinsertar_venta", con, tx)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.Add(new SqlParameter("@idcliente",     SqlDbType.Int)          { Value     = (object?)v.Idcliente ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@idtrabajador",  SqlDbType.Int)          { Value     = v.Idtrabajador });
                cmd.Parameters.Add(new SqlParameter("@subtotal",      SqlDbType.Decimal)      { Value     = v.Subtotal,      Precision = 10, Scale = 2 });
                cmd.Parameters.Add(new SqlParameter("@descuento",     SqlDbType.Decimal)      { Value     = v.Descuento,     Precision = 10, Scale = 2 });
                cmd.Parameters.Add(new SqlParameter("@tipo_pago",     SqlDbType.VarChar, 20)  { Value     = v.TipoPago });
                cmd.Parameters.Add(new SqlParameter("@monto_pagado",  SqlDbType.Decimal)      { Value     = v.MontoPagado,   Precision = 10, Scale = 2 });
                cmd.Parameters.Add(new SqlParameter("@observaciones", SqlDbType.VarChar, 300) { Value     = (object?)v.Observaciones.NullIfEmpty() ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@idventa",       SqlDbType.Int)          { Direction = ParameterDirection.Output });
                cmd.Parameters.Add(new SqlParameter("@numero_factura",SqlDbType.VarChar, 30)  { Direction = ParameterDirection.Output });
                cmd.ExecuteNonQuery();

                var idventa       = (int)cmd.Parameters["@idventa"].Value!;
                var numeroFactura = cmd.Parameters["@numero_factura"].Value?.ToString() ?? "";

                // 2. Detalles (el SP maneja FIFO internamente)
                foreach (var d in detalle)
                {
                    using var cmd2 = new SqlCommand("spinsertar_detalle_venta", con, tx)
                    {
                        CommandType = CommandType.StoredProcedure
                    };
                    cmd2.Parameters.Add(new SqlParameter("@idventa",         SqlDbType.Int)    { Value = idventa });
                    cmd2.Parameters.Add(new SqlParameter("@idarticulo",      SqlDbType.Int)    { Value = d.Idarticulo });
                    cmd2.Parameters.Add(new SqlParameter("@cantidad",        SqlDbType.Decimal){ Value = d.Cantidad, Precision = 10, Scale = 3 });
                    cmd2.Parameters.Add(new SqlParameter("@precio_unitario", SqlDbType.Decimal){ Value = d.PrecioUnitario, Precision = 10, Scale = 2 });
                    cmd2.ExecuteNonQuery();
                }

                // Asociar la venta a la caja abierta
                if (idCaja.HasValue && idCaja.Value > 0)
                {
                    using var cmdCaja = new SqlCommand(
                        "UPDATE venta SET idcaja=@idcaja WHERE idventa=@idventa", con, tx);
                    cmdCaja.Parameters.AddWithValue("@idcaja",  idCaja.Value);
                    cmdCaja.Parameters.AddWithValue("@idventa", idventa);
                    cmdCaja.ExecuteNonQuery();
                }

                tx.Commit();
                return (idventa, numeroFactura);
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public string Anular(int id)
        {
            using var con = Conexion.GetConnection(); con.Open();
            using var cmd = new SqlCommand("spanular_venta", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add(new SqlParameter("@idventa", SqlDbType.Int) { Value = id });
            try   { cmd.ExecuteNonQuery(); return "OK"; }
            catch (SqlException ex) { return ex.Message; }
        }

        public DataTable Mostrar(DateTime? desde = null, DateTime? hasta = null, string? estado = null)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_venta", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add(new SqlParameter("@desde",  SqlDbType.Date) { Value = (object?)desde  ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@hasta",  SqlDbType.Date) { Value = (object?)hasta  ?? DBNull.Value });
            cmd.Parameters.Add(new SqlParameter("@estado", SqlDbType.VarChar, 10) { Value = (object?)estado ?? DBNull.Value });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable MostrarDetalle(int idventa)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spmostrar_detalle_venta", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add(new SqlParameter("@idventa", SqlDbType.Int) { Value = idventa });
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public DataTable StockVenta()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            using var cmd = new SqlCommand("spstock_venta", con)
            {
                CommandType = CommandType.StoredProcedure
            };
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }
    }

    public class DDetalleVenta
    {
        public int     Iddetalle       { get; set; }
        public int     Idventa         { get; set; }
        public int     Idarticulo      { get; set; }
        public decimal Cantidad        { get; set; }
        public decimal PrecioUnitario  { get; set; }
        public decimal SubtotalLinea   { get; set; }
    }
}
