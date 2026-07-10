-- ============================================================
-- SQL_Consultas_Reportes.sql  (versión corregida)
-- Stored procedures para el módulo de Consultas y Reportes.
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- 1. Ventas por período con filtro de fechas
IF OBJECT_ID('spconsulta_ventas_periodo','P') IS NOT NULL DROP PROC spconsulta_ventas_periodo;
GO
CREATE PROC spconsulta_ventas_periodo
    @desde DATE = NULL,
    @hasta DATE = NULL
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
        v.isv_porcentaje
    FROM venta v
    LEFT  JOIN cliente    c ON c.idcliente   = v.idcliente
    LEFT  JOIN trabajador t ON t.idtrabajador = v.idtrabajador
    WHERE (@desde IS NULL OR CAST(v.fecha AS DATE) >= @desde)
      AND (@hasta IS NULL OR CAST(v.fecha AS DATE) <= @hasta)
    ORDER BY v.fecha DESC
GO

-- 2. Ingresos por período con filtro de fechas
--    (Total calculado desde detalle_ingreso: precio_compra * stock_inicial)
IF OBJECT_ID('spconsulta_ingresos_periodo','P') IS NOT NULL DROP PROC spconsulta_ingresos_periodo;
GO
CREATE PROC spconsulta_ingresos_periodo
    @desde DATE = NULL,
    @hasta DATE = NULL
AS
    SELECT
        i.idingreso,
        ISNULL(p.razon_social, 'Sin proveedor')                    AS Proveedor,
        ISNULL(t.nombre + ' ' + t.apellidos, '')                   AS Trabajador,
        i.fecha,
        i.tipo_comprobante,
        i.serie,
        i.correlativo,
        i.igv                                                       AS Impuesto,
        ISNULL(SUM(di.precio_compra * di.stock_inicial), 0)        AS Total,
        CASE WHEN i.estado = 'Activo' THEN 'Activo' ELSE 'Anulado' END AS estado
    FROM ingreso i
    LEFT JOIN proveedor       p  ON p.idproveedor  = i.idproveedor
    LEFT JOIN trabajador      t  ON t.idtrabajador = i.idtrabajador
    LEFT JOIN detalle_ingreso di ON di.idingreso   = i.idingreso
    WHERE i.estado = 'Activo'
      AND (@desde IS NULL OR CAST(i.fecha AS DATE) >= @desde)
      AND (@hasta IS NULL OR CAST(i.fecha AS DATE) <= @hasta)
    GROUP BY i.idingreso, p.razon_social, t.nombre, t.apellidos,
             i.fecha, i.tipo_comprobante, i.serie, i.correlativo, i.igv, i.estado
    ORDER BY i.fecha DESC
GO

-- 3. Top artículos más vendidos
IF OBJECT_ID('spconsulta_top_articulos','P') IS NOT NULL DROP PROC spconsulta_top_articulos;
GO
CREATE PROC spconsulta_top_articulos
    @desde DATE = NULL,
    @hasta DATE = NULL,
    @top   INT  = 20
AS
    SELECT TOP (@top)
        a.codigo,
        a.nombre                              AS articulo,
        ISNULL(cat.nombre, 'Sin categoría')   AS categoria,
        a.precio_venta,
        SUM(dv.cantidad)                      AS total_unidades,
        SUM(dv.subtotal_linea)                AS total_monto,
        COUNT(DISTINCT dv.idventa)            AS num_ventas
    FROM detalle_venta dv
    JOIN venta     v   ON v.idventa    = dv.idventa
    JOIN articulo  a   ON a.idarticulo = dv.idarticulo
    LEFT JOIN categoria cat ON cat.idcategoria = a.idcategoria
    WHERE (@desde IS NULL OR CAST(v.fecha AS DATE) >= @desde)
      AND (@hasta IS NULL OR CAST(v.fecha AS DATE) <= @hasta)
    GROUP BY a.codigo, a.nombre, cat.nombre, a.precio_venta
    ORDER BY total_unidades DESC
GO

-- 4. Ventas agrupadas por cliente
IF OBJECT_ID('spconsulta_ventas_cliente','P') IS NOT NULL DROP PROC spconsulta_ventas_cliente;
GO
CREATE PROC spconsulta_ventas_cliente
    @desde DATE = NULL,
    @hasta DATE = NULL
AS
    SELECT
        ISNULL(c.codigo, 'CF')                                     AS codigo,
        ISNULL(c.nombre + ' ' + c.apellidos, 'CONSUMIDOR FINAL')   AS cliente,
        ISNULL(c.telefono, '')                                      AS telefono,
        COUNT(v.idventa)                                            AS num_facturas,
        SUM(v.total)                                                AS total_comprado,
        MAX(CAST(v.fecha AS DATE))                                  AS ultima_compra
    FROM venta v
    LEFT JOIN cliente c ON c.idcliente = v.idcliente
    WHERE v.estado = 'ACTIVA'
      AND (@desde IS NULL OR CAST(v.fecha AS DATE) >= @desde)
      AND (@hasta IS NULL OR CAST(v.fecha AS DATE) <= @hasta)
    GROUP BY c.codigo, c.nombre, c.apellidos, c.telefono
    ORDER BY total_comprado DESC
GO

-- 5. Stock crítico — artículos donde stock actual <= stock_minimo
--    El stock se obtiene directamente de detalle_ingreso.stock_actual (ya descontado por ventas)
IF OBJECT_ID('spconsulta_stock_critico','P') IS NOT NULL DROP PROC spconsulta_stock_critico;
GO
CREATE PROC spconsulta_stock_critico
AS
    SELECT
        a.codigo,
        a.nombre                              AS articulo,
        ISNULL(cat.nombre, 'Sin categoría')   AS categoria,
        ISNULL(pres.nombre, '')               AS presentacion,
        a.precio_venta,
        ISNULL(SUM(di.stock_actual), 0)       AS stock_actual,
        ISNULL(a.stock_minimo, 5)             AS stock_minimo,
        CASE
            WHEN ISNULL(SUM(di.stock_actual), 0) = 0 THEN 'Agotado'
            ELSE 'Crítico'
        END AS nivel
    FROM articulo a
    LEFT JOIN categoria     cat  ON cat.idcategoria    = a.idcategoria
    LEFT JOIN presentacion  pres ON pres.idpresentacion = a.idpresentacion
    LEFT JOIN detalle_ingreso di ON di.idarticulo      = a.idarticulo
    WHERE a.estado = 1
    GROUP BY a.codigo, a.nombre, cat.nombre, pres.nombre, a.precio_venta, a.stock_minimo
    HAVING ISNULL(SUM(di.stock_actual), 0) <= ISNULL(a.stock_minimo, 5)
    ORDER BY stock_actual ASC
GO

-- 6. Resumen de ventas por día (auxiliar para futuras mejoras)
IF OBJECT_ID('spconsulta_ventas_diarias','P') IS NOT NULL DROP PROC spconsulta_ventas_diarias;
GO
CREATE PROC spconsulta_ventas_diarias
    @desde DATE = NULL,
    @hasta DATE = NULL
AS
    SELECT
        CAST(v.fecha AS DATE) AS dia,
        COUNT(v.idventa)      AS num_ventas,
        SUM(v.total)          AS total
    FROM venta v
    WHERE v.estado = 'ACTIVA'
      AND (@desde IS NULL OR CAST(v.fecha AS DATE) >= @desde)
      AND (@hasta IS NULL OR CAST(v.fecha AS DATE) <= @hasta)
    GROUP BY CAST(v.fecha AS DATE)
    ORDER BY dia
GO
