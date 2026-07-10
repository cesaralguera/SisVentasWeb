-- ================================================================
-- SQL_Consultas_Mejoras.sql
-- Ejecutar en SSMS contra dbventas.
--
-- 1. Agrega columna idcaja a venta si no existe.
-- 2. Actualiza SPs de consultas con filtro @idtrabajador
--    para soporte de rol Cajero.
-- 3. Crea SP spdashboard_kpis para los KPIs del dia.
-- ================================================================

-- 1. Columna idcaja en venta (por si no se aplico antes)
IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'venta' AND COLUMN_NAME = 'idcaja'
)
BEGIN
    ALTER TABLE venta ADD idcaja INT NULL;
    PRINT 'Columna idcaja agregada a venta.';
END
ELSE
    PRINT 'Columna idcaja ya existe en venta.';
GO

-- 2. spconsulta_ventas_periodo con filtro por cajero
IF OBJECT_ID('spconsulta_ventas_periodo','P') IS NOT NULL DROP PROC spconsulta_ventas_periodo;
GO
CREATE PROC spconsulta_ventas_periodo
    @desde        DATE = NULL,
    @hasta        DATE = NULL,
    @idtrabajador INT  = NULL
AS
    SELECT
        v.idventa,
        v.numero_factura,
        ISNULL(c.nombre + ' ' + c.apellidos, 'CONSUMIDOR FINAL') AS nombre_cliente,
        ISNULL(t.nombre + ' ' + t.apellidos, '')                  AS nombre_cajero,
        v.fecha,
        v.subtotal,
        v.isv_monto                                               AS monto_isv,
        v.total,
        v.isv_porcentaje,
        v.tipo_pago,
        v.estado
    FROM venta v
    LEFT JOIN cliente    c ON c.idcliente    = v.idcliente
    LEFT JOIN trabajador t ON t.idtrabajador = v.idtrabajador
    WHERE v.estado = 'ACTIVA'
      AND (@desde IS NULL OR CAST(v.fecha AS DATE) >= @desde)
      AND (@hasta IS NULL OR CAST(v.fecha AS DATE) <= @hasta)
      AND (@idtrabajador IS NULL OR v.idtrabajador = @idtrabajador)
    ORDER BY v.fecha DESC;
GO

-- 3. spconsulta_top_articulos con filtro por cajero
IF OBJECT_ID('spconsulta_top_articulos','P') IS NOT NULL DROP PROC spconsulta_top_articulos;
GO
CREATE PROC spconsulta_top_articulos
    @desde        DATE = NULL,
    @hasta        DATE = NULL,
    @top          INT  = 20,
    @idtrabajador INT  = NULL
AS
    SELECT TOP (@top)
        a.codigo,
        a.nombre                            AS articulo,
        ISNULL(cat.nombre, 'Sin categoria') AS categoria,
        a.precio_venta,
        SUM(dv.cantidad)                    AS total_unidades,
        SUM(dv.subtotal_linea)              AS total_monto,
        COUNT(DISTINCT dv.idventa)          AS num_ventas
    FROM detalle_venta dv
    JOIN venta    v   ON v.idventa    = dv.idventa
    JOIN articulo a   ON a.idarticulo = dv.idarticulo
    LEFT JOIN categoria cat ON cat.idcategoria = a.idcategoria
    WHERE v.estado = 'ACTIVA'
      AND (@desde IS NULL OR CAST(v.fecha AS DATE) >= @desde)
      AND (@hasta IS NULL OR CAST(v.fecha AS DATE) <= @hasta)
      AND (@idtrabajador IS NULL OR v.idtrabajador = @idtrabajador)
    GROUP BY a.codigo, a.nombre, cat.nombre, a.precio_venta
    ORDER BY total_unidades DESC;
GO

-- 4. spdashboard_kpis: metricas del dia actual y ayer
IF OBJECT_ID('spdashboard_kpis','P') IS NOT NULL DROP PROC spdashboard_kpis;
GO
CREATE PROC spdashboard_kpis
AS
BEGIN
    DECLARE @hoy  DATE = CAST(GETDATE() AS DATE);
    DECLARE @ayer DATE = CAST(DATEADD(DAY, -1, GETDATE()) AS DATE);

    SELECT
        -- Ventas de hoy
        (SELECT COUNT(*)     FROM venta WHERE CAST(fecha AS DATE) = @hoy  AND estado = 'ACTIVA') AS ventas_hoy,
        ISNULL((SELECT SUM(total)     FROM venta WHERE CAST(fecha AS DATE) = @hoy  AND estado = 'ACTIVA'), 0) AS monto_hoy,
        ISNULL((SELECT SUM(isv_monto) FROM venta WHERE CAST(fecha AS DATE) = @hoy  AND estado = 'ACTIVA'), 0) AS isv_hoy,
        -- Ventas de ayer (para comparacion)
        (SELECT COUNT(*)     FROM venta WHERE CAST(fecha AS DATE) = @ayer AND estado = 'ACTIVA') AS ventas_ayer,
        ISNULL((SELECT SUM(total)     FROM venta WHERE CAST(fecha AS DATE) = @ayer AND estado = 'ACTIVA'), 0) AS monto_ayer,
        -- Articulos con stock critico
        (
            SELECT COUNT(*) FROM (
                SELECT a.idarticulo
                FROM articulo a
                LEFT JOIN detalle_ingreso di ON di.idarticulo = a.idarticulo
                WHERE a.estado = 1
                GROUP BY a.idarticulo, a.stock_minimo
                HAVING ISNULL(SUM(di.stock_actual), 0) <= ISNULL(a.stock_minimo, 5)
            ) x
        ) AS stock_critico_count;
END
GO

PRINT 'SQL_Consultas_Mejoras.sql ejecutado correctamente.';
