-- ============================================================
-- SQL_Venta_Fecha_Fix.sql
-- Corrige un bug real encontrado el 2026-08-01: venta.fecha era
-- tipo DATE (sin hora). Como spinsertar_venta guarda GETDATE(),
-- SQL Server truncaba la hora al insertar -- todas las ventas de
-- un mismo dia calendario quedaban con el mismo valor de fecha, y
-- pasaban 2 cosas malas:
--   1. Historial.cshtml ya intenta mostrar "HH:mm" por venta, pero
--      siempre mostraba 00:00 porque el dato nunca se guardo.
--   2. ORDER BY fecha DESC en spmostrar_venta no puede distinguir
--      el orden real entre ventas del mismo dia -- el "empate" lo
--      resuelve el motor sin garantia, asi que el Historial podia
--      mostrar una venta vieja antes que una recien hecha.
--
-- Ejecutar DESPUES de SQL_Numeracion_Alternativa.sql (redefine
-- spmostrar_venta otra vez, que aqui queda superado).
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- 1. Cambiar el tipo de columna. Las ventas ya existentes se
--    quedan con hora 00:00:00 (la hora real nunca se guardo, no
--    se puede recuperar) -- las ventas nuevas si guardan la hora
--    real desde este momento en adelante.
ALTER TABLE venta ALTER COLUMN fecha DATETIME2(0) NOT NULL;
GO

-- 2. spmostrar_venta (supera la versión de SQL_Numeracion_Alternativa.sql)
--    Unico cambio real: el filtro "@hasta" ya no puede comparar
--    "v.fecha <= @hasta" porque @hasta es DATE (medianoche) y
--    v.fecha ahora sí trae hora -- eso excluiria todas las ventas
--    del dia "hasta" hechas despues de medianoche. Se corrige
--    comparando contra el inicio del dia SIGUIENTE.
IF OBJECT_ID('spmostrar_venta','P') IS NOT NULL DROP PROCEDURE spmostrar_venta;
GO
CREATE PROCEDURE spmostrar_venta
    @desde  DATE        = NULL,
    @hasta  DATE        = NULL,
    @estado VARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        v.idventa,
        v.numero_factura,
        v.tipo_comprobante,
        v.fecha,
        v.subtotal,
        v.descuento,
        v.isv_porcentaje,
        v.isv_monto,
        v.total,
        v.tipo_pago,
        v.monto_pagado,
        v.observaciones,
        v.estado,
        ISNULL(c.nombre + ' ' + c.apellidos, 'Consumidor Final')  AS nombre_cliente,
        t.nombre + ' ' + t.apellidos                              AS nombre_cajero,
        (SELECT COUNT(DISTINCT dv2.idarticulo)
         FROM   detalle_venta dv2
         WHERE  dv2.idventa = v.idventa)                          AS total_items
    FROM  venta v
    LEFT  JOIN cliente    c ON v.idcliente    = c.idcliente
    INNER JOIN trabajador t ON v.idtrabajador = t.idtrabajador
    WHERE (@desde  IS NULL OR v.fecha >= @desde)
      AND (@hasta  IS NULL OR v.fecha <  DATEADD(DAY, 1, @hasta))
      AND (@estado IS NULL OR v.estado = @estado)
    ORDER BY v.fecha DESC;
END
GO

-- ── Verificación ─────────────────────────────────────────────
SELECT DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='fecha';
