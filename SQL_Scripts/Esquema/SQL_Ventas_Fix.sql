-- =============================================
-- SQL_Ventas_Fix.sql
-- Adapta las tablas existentes (venta, detalle_venta)
-- y crea/recrea todos los SPs del módulo de ventas.
-- Ejecutar completo en SSMS contra dbventas.
-- =============================================

-- ─────────────────────────────────────────────
-- 1. AGREGAR columnas faltantes a venta
-- ─────────────────────────────────────────────
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='numero_factura')
    ALTER TABLE venta ADD numero_factura VARCHAR(30) NOT NULL DEFAULT '';
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='subtotal')
    ALTER TABLE venta ADD subtotal DECIMAL(10,2) NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='descuento')
    ALTER TABLE venta ADD descuento DECIMAL(10,2) NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='isv_porcentaje')
    ALTER TABLE venta ADD isv_porcentaje DECIMAL(5,2) NOT NULL DEFAULT 15;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='isv_monto')
    ALTER TABLE venta ADD isv_monto DECIMAL(10,2) NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='total')
    ALTER TABLE venta ADD total DECIMAL(10,2) NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='tipo_pago')
    ALTER TABLE venta ADD tipo_pago VARCHAR(20) NOT NULL DEFAULT 'EFECTIVO';
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='monto_pagado')
    ALTER TABLE venta ADD monto_pagado DECIMAL(10,2) NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='observaciones')
    ALTER TABLE venta ADD observaciones VARCHAR(300) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='venta' AND COLUMN_NAME='estado')
    ALTER TABLE venta ADD estado VARCHAR(10) NOT NULL DEFAULT 'ACTIVA';
GO

-- ─────────────────────────────────────────────
-- 2. AGREGAR columnas faltantes a detalle_venta
--    idarticulo: puede derivarse de detalle_ingreso,
--    pero lo almacenamos directo para rendimiento.
--    precio_venta ya existe (= precio_unitario).
-- ─────────────────────────────────────────────
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='detalle_venta' AND COLUMN_NAME='idarticulo')
    ALTER TABLE detalle_venta ADD idarticulo INT NULL REFERENCES articulo(idarticulo);
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='detalle_venta' AND COLUMN_NAME='subtotal_linea')
    ALTER TABLE detalle_venta ADD subtotal_linea DECIMAL(10,2) NOT NULL DEFAULT 0;
GO

-- ─────────────────────────────────────────────
-- 3. Seed FACTURA en numeracion (si no existe)
-- ─────────────────────────────────────────────
IF NOT EXISTS (SELECT 1 FROM numeracion WHERE tipo = 'FACTURA')
    INSERT INTO numeracion (tipo, descripcion, siguiente_numero, longitud_numero)
    VALUES ('FACTURA', 'Numeración de facturas SAR', 1, 8);
GO

-- ─────────────────────────────────────────────
-- 4. spinsertar_venta
--    SUPERADO por SQL_Numeracion_Alternativa.sql (agrega el soporte
--    de numeración interna sin CAI) -- se deja aquí porque este
--    script sigue siendo necesario para reconstruir el esquema
--    desde cero (ver SQL_Scripts/README.md).
-- ─────────────────────────────────────────────
IF OBJECT_ID('spinsertar_venta','P') IS NOT NULL DROP PROCEDURE spinsertar_venta;
GO
CREATE PROCEDURE spinsertar_venta
    @idcliente      INT           = NULL,
    @idtrabajador   INT,
    @subtotal       DECIMAL(10,2),
    @descuento      DECIMAL(10,2) = 0,
    @tipo_pago      VARCHAR(20)   = 'EFECTIVO',
    @monto_pagado   DECIMAL(10,2) = 0,
    @observaciones  VARCHAR(300)  = NULL,
    @idventa        INT           OUTPUT,
    @numero_factura VARCHAR(30)   OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- ─────────────────────────────────────────────
    -- Numeración fiscal (SAR Honduras): el correlativo
    -- se genera de forma centralizada (spgenerarcodigo) para
    -- que nunca se repita entre ventas concurrentes. Si la
    -- empresa ya configuró establecimiento/punto de emisión/
    -- tipo de documento en la tabla "numeracion", se arma el
    -- número completo con el formato exigido por la SAR
    -- (EEE-PPP-TT-NNNNNNNN); si no, se usa solo el correlativo
    -- como respaldo para no bloquear la venta.
    -- ─────────────────────────────────────────────
    -- Generar correlativo
    DECLARE @correlativo VARCHAR(20);
    EXEC spgenerarcodigo 'FACTURA', @correlativo OUTPUT;

    -- Componer número SAR si hay campos configurados
    DECLARE @nro_est VARCHAR(5), @nro_pto VARCHAR(5), @tipo_doc VARCHAR(5);
    SELECT @nro_est  = numero_establecimiento,
           @nro_pto  = numero_punto_emision,
           @tipo_doc = tipo_documento
    FROM   numeracion WHERE tipo = 'FACTURA';

    SET @numero_factura = CASE
        WHEN @nro_est IS NOT NULL AND @nro_pto IS NOT NULL AND @tipo_doc IS NOT NULL
        THEN @nro_est + '-' + @nro_pto + '-' + @tipo_doc + '-' + @correlativo
        ELSE @correlativo
    END;

    -- ─────────────────────────────────────────────
    -- Cálculo del total: el ISV (impuesto sobre ventas
    -- de Honduras) se toma de la configuración de la empresa
    -- en vez de hardcodearlo, porque la tasa puede cambiar por
    -- ley o variar entre régimen fiscal formal/simplificado.
    -- @descuento llega aquí ya como MONTO en lempiras (no
    -- porcentaje) — la conversión de % a monto ya se hizo en
    -- el cliente antes de enviar el POST.
    -- ─────────────────────────────────────────────
    -- ISV desde empresa (default 15)
    DECLARE @isv_pct DECIMAL(5,2) = 15;
    SELECT TOP 1 @isv_pct = ISNULL(isv, 15) FROM empresa;

    DECLARE @neto      DECIMAL(10,2) = @subtotal - @descuento;
    DECLARE @isv_monto DECIMAL(10,2) = @neto * @isv_pct / 100;
    DECLARE @total     DECIMAL(10,2) = @neto + @isv_monto;

    INSERT INTO venta
        (numero_factura, idcliente, idtrabajador, fecha,
         subtotal, descuento, isv_porcentaje, isv_monto, total,
         tipo_pago, monto_pagado, observaciones, estado,
         tipo_comprobante, serie, correlativo, igv)
    VALUES
        (@numero_factura, @idcliente, @idtrabajador, GETDATE(),
         @subtotal, @descuento, @isv_pct, @isv_monto, @total,
         @tipo_pago, @monto_pagado, @observaciones, 'ACTIVA',
         'FAC', '', @correlativo, @isv_monto);   -- mantiene columnas antiguas compatibles

    SET @idventa = SCOPE_IDENTITY();
END
GO

-- ─────────────────────────────────────────────
-- 5. spinsertar_detalle_venta  (FIFO)
--    Usa columna precio_venta (nombre original).
--    Almacena idarticulo directamente.
--    SUPERADO por SQL_Venta_Por_Peso.sql (cantidad pasa de INT a
--    DECIMAL para soportar ventas por peso/libras).
-- ─────────────────────────────────────────────
IF OBJECT_ID('spinsertar_detalle_venta','P') IS NOT NULL DROP PROCEDURE spinsertar_detalle_venta;
GO
CREATE PROCEDURE spinsertar_detalle_venta
    @idventa         INT,
    @idarticulo      INT,
    @cantidad        INT,
    @precio_unitario DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @restante          INT = @cantidad;
    DECLARE @iddetalle_ingreso INT;
    DECLARE @stock_disponible  INT;
    DECLARE @usar              INT;

    -- ═════════════════════════════════════════════
    -- Descuento de stock por método FIFO (First In, First
    -- Out): cada venta puede consumir unidades de VARIOS
    -- lotes de ingreso distintos del mismo artículo, siempre
    -- empezando por el lote más antiguo (ORDER BY
    -- iddetalle_ingreso ASC). Esto es lo que permite que el
    -- costo real de cada venta se calcule correctamente
    -- cuando el mismo artículo se compró en momentos distintos
    -- a precios de compra diferentes. El cursor recorre lote
    -- por lote, tomando de cada uno lo que tenga disponible
    -- hasta completar la cantidad pedida (@usar = mínimo entre
    -- lo que falta y lo que queda en el lote actual), y crea
    -- una fila de detalle_venta por cada lote tocado.
    -- ═════════════════════════════════════════════
    -- FIFO: lote más antiguo primero
    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT iddetalle_ingreso, stock_actual
        FROM   detalle_ingreso
        WHERE  idarticulo = @idarticulo AND stock_actual > 0
        ORDER  BY iddetalle_ingreso ASC;

    OPEN cur;
    FETCH NEXT FROM cur INTO @iddetalle_ingreso, @stock_disponible;

    WHILE @@FETCH_STATUS = 0 AND @restante > 0
    BEGIN
        SET @usar = CASE WHEN @stock_disponible >= @restante
                         THEN @restante ELSE @stock_disponible END;

        UPDATE detalle_ingreso
        SET    stock_actual = stock_actual - @usar
        WHERE  iddetalle_ingreso = @iddetalle_ingreso;

        INSERT INTO detalle_venta
               (idventa, idarticulo, iddetalle_ingreso, cantidad,
                precio_venta, descuento, subtotal_linea)
        VALUES (@idventa, @idarticulo, @iddetalle_ingreso, @usar,
                @precio_unitario, 0, @usar * @precio_unitario);

        SET @restante = @restante - @usar;
        FETCH NEXT FROM cur INTO @iddetalle_ingreso, @stock_disponible;
    END;

    CLOSE cur; DEALLOCATE cur;

    -- Si se recorrieron todos los lotes disponibles y aún falta
    -- cantidad por cubrir, no hay stock real suficiente: se
    -- aborta la venta de este artículo con RAISERROR (el
    -- llamador, spinsertar_venta/DVenta.cs, corre todo dentro
    -- de una transacción que revierte si esto falla).
    IF @restante > 0
        RAISERROR('Stock insuficiente para el artículo id %d. Faltan %d unidades.',
                  16, 1, @idarticulo, @restante);
END
GO

-- ─────────────────────────────────────────────
-- 6. spanular_venta
-- ─────────────────────────────────────────────
IF OBJECT_ID('spanular_venta','P') IS NOT NULL DROP PROCEDURE spanular_venta;
GO
CREATE PROCEDURE spanular_venta
    @idventa INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM venta WHERE idventa = @idventa AND estado = 'ACTIVA')
    BEGIN
        RAISERROR('La venta no existe o ya está anulada.', 16, 1);
        RETURN;
    END;

    BEGIN TRANSACTION;

    -- Restaurar stock en cada lote consumido
    UPDATE di
    SET    di.stock_actual = di.stock_actual + dv.cantidad
    FROM   detalle_ingreso di
    INNER  JOIN detalle_venta dv ON di.iddetalle_ingreso = dv.iddetalle_ingreso
    WHERE  dv.idventa = @idventa;

    UPDATE venta SET estado = 'ANULADA' WHERE idventa = @idventa;

    COMMIT TRANSACTION;
END
GO

-- ─────────────────────────────────────────────
-- 7. spmostrar_venta
--    SUPERADO por SQL_Numeracion_Alternativa.sql (agrega la columna
--    tipo_comprobante al SELECT) -- se deja aquí por la misma razón
--    que spinsertar_venta arriba.
-- ─────────────────────────────────────────────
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
      AND (@hasta  IS NULL OR v.fecha <= @hasta)
      AND (@estado IS NULL OR v.estado = @estado)
    ORDER BY v.fecha DESC;
END
GO

-- ─────────────────────────────────────────────
-- 8. spmostrar_detalle_venta
--    Alias precio_venta → precio_unitario
--    para compatibilidad con el código C#.
-- ─────────────────────────────────────────────
IF OBJECT_ID('spmostrar_detalle_venta','P') IS NOT NULL DROP PROCEDURE spmostrar_detalle_venta;
GO
CREATE PROCEDURE spmostrar_detalle_venta
    @idventa INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        dv.idarticulo,
        a.codigo,
        a.nombre                        AS nombre_articulo,
        p.nombre                        AS presentacion,
        SUM(dv.cantidad)                AS cantidad,
        dv.precio_venta                 AS precio_unitario,
        SUM(dv.subtotal_linea)          AS subtotal_linea
    FROM   detalle_venta dv
    INNER  JOIN articulo     a ON dv.idarticulo      = a.idarticulo
    INNER  JOIN presentacion p ON a.idpresentacion   = p.idpresentacion
    WHERE  dv.idventa = @idventa
    GROUP  BY dv.idarticulo, a.codigo, a.nombre, p.nombre, dv.precio_venta
    ORDER  BY a.nombre;
END
GO

-- ─────────────────────────────────────────────
-- 9. spstock_venta  — artículos activos para POS
--    SUPERADO por SQL_Venta_Por_Peso.sql (agrega vendido_por_peso).
-- ─────────────────────────────────────────────
IF OBJECT_ID('spstock_venta','P') IS NOT NULL DROP PROCEDURE spstock_venta;
GO
CREATE PROCEDURE spstock_venta
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        a.idarticulo,
        a.codigo,
        a.nombre,
        a.descripcion,
        a.codbarra,
        a.precio_venta,
        c.nombre                        AS categoria,
        p.nombre                        AS presentacion,
        ISNULL(SUM(di.stock_actual), 0) AS stock_disponible
    FROM  articulo a
    INNER JOIN categoria    c  ON a.idcategoria    = c.idcategoria
    INNER JOIN presentacion p  ON a.idpresentacion = p.idpresentacion
    LEFT  JOIN detalle_ingreso di ON a.idarticulo  = di.idarticulo
    WHERE a.estado = 1
    GROUP BY a.idarticulo, a.codigo, a.nombre, a.descripcion,
             a.codbarra, a.precio_venta, c.nombre, p.nombre
    ORDER BY a.nombre;
END
GO

-- ─────────────────────────────────────────────
-- Verificación final
-- ─────────────────────────────────────────────
SELECT 'venta' AS tabla, COLUMN_NAME, DATA_TYPE
FROM   INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'venta'
UNION ALL
SELECT 'detalle_venta', COLUMN_NAME, DATA_TYPE
FROM   INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'detalle_venta'
ORDER  BY tabla, COLUMN_NAME;
