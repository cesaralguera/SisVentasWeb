-- =============================================
-- ADVERTENCIA — SCRIPT SUPERADO, NO EJECUTAR EN BASES NUEVAS
-- =============================================
-- Esta version de SQL_Ventas.sql (tabla detalle_venta con columnas
-- precio_unitario/subtotal_linea) quedo reemplazada por SQL_Ventas_Fix.sql,
-- que usa precio_venta/descuento/subtotal_linea y es la UNICA version
-- compatible con el codigo C# vigente (CapaDatos\DVenta.cs, spinsertar_venta,
-- spinsertar_detalle_venta, spanular_venta, spmostrar_venta, etc).
--
-- Se conserva este archivo solo como referencia historica del diseño
-- original. Para crear el esquema de Ventas desde cero, ejecutar
-- SQL_Ventas_Fix.sql en su lugar — NO ejecutar este archivo.
-- =============================================

-- =============================================
-- MÓDULO DE VENTAS — SisVentasWeb
-- Ejecutar en orden completo contra dbventas
-- =============================================

-- ─────────────────────────────────────────────
-- 1. TABLA venta
-- ─────────────────────────────────────────────
CREATE TABLE venta (
    idventa          INT           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    numero_factura   VARCHAR(30)   NOT NULL,
    idcliente        INT           NULL  REFERENCES cliente(idcliente),
    idtrabajador     INT           NOT NULL REFERENCES trabajador(idtrabajador),
    fecha            DATETIME      NOT NULL DEFAULT GETDATE(),
    subtotal         DECIMAL(10,2) NOT NULL DEFAULT 0,
    descuento        DECIMAL(10,2) NOT NULL DEFAULT 0,
    isv_porcentaje   DECIMAL(5,2)  NOT NULL DEFAULT 15,
    isv_monto        DECIMAL(10,2) NOT NULL DEFAULT 0,
    total            DECIMAL(10,2) NOT NULL DEFAULT 0,
    tipo_pago        VARCHAR(20)   NOT NULL DEFAULT 'EFECTIVO',
    monto_pagado     DECIMAL(10,2) NOT NULL DEFAULT 0,
    observaciones    VARCHAR(300)  NULL,
    estado           VARCHAR(10)   NOT NULL DEFAULT 'ACTIVA'
        CONSTRAINT chk_venta_estado CHECK (estado IN ('ACTIVA','ANULADA'))
);
GO

-- ─────────────────────────────────────────────
-- 2. TABLA detalle_venta
--    iddetalle_ingreso: batch FIFO consumido
--    (puede ser >1 fila por artículo si abarca varios lotes)
-- ─────────────────────────────────────────────
CREATE TABLE detalle_venta (
    iddetalle_venta   INT           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    idventa           INT           NOT NULL REFERENCES venta(idventa),
    idarticulo        INT           NOT NULL REFERENCES articulo(idarticulo),
    iddetalle_ingreso INT           NULL     REFERENCES detalle_ingreso(iddetalle_ingreso),
    cantidad          INT           NOT NULL,
    precio_unitario   DECIMAL(10,2) NOT NULL,
    subtotal_linea    DECIMAL(10,2) NOT NULL
);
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
--    Genera número correlativo (SAR si está configurado),
--    lee ISV de empresa, inserta cabecera.
-- ─────────────────────────────────────────────
CREATE PROCEDURE spinsertar_venta
    @idcliente     INT           = NULL,
    @idtrabajador  INT,
    @subtotal      DECIMAL(10,2),
    @descuento     DECIMAL(10,2) = 0,
    @tipo_pago     VARCHAR(20)   = 'EFECTIVO',
    @monto_pagado  DECIMAL(10,2) = 0,
    @observaciones VARCHAR(300)  = NULL,
    @idventa       INT           OUTPUT,
    @numero_factura VARCHAR(30)  OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- Generar correlativo
    DECLARE @correlativo VARCHAR(20);
    EXEC spgenerarcodigo 'FACTURA', @correlativo OUTPUT;

    -- Componer número SAR si hay campos configurados
    DECLARE @nro_est VARCHAR(5), @nro_pto VARCHAR(5), @tipo_doc VARCHAR(5);
    SELECT @nro_est  = numero_establecimiento,
           @nro_pto  = numero_punto_emision,
           @tipo_doc = tipo_documento
    FROM numeracion WHERE tipo = 'FACTURA';

    SET @numero_factura = CASE
        WHEN @nro_est IS NOT NULL AND @nro_pto IS NOT NULL AND @tipo_doc IS NOT NULL
        THEN @nro_est + '-' + @nro_pto + '-' + @tipo_doc + '-' + @correlativo
        ELSE @correlativo
    END;

    -- Leer ISV de empresa (default 15)
    DECLARE @isv_pct DECIMAL(5,2) = 15;
    SELECT TOP 1 @isv_pct = ISNULL(isv, 15) FROM empresa;

    DECLARE @neto      DECIMAL(10,2) = @subtotal - @descuento;
    DECLARE @isv_monto DECIMAL(10,2) = @neto * @isv_pct / 100;
    DECLARE @total     DECIMAL(10,2) = @neto + @isv_monto;

    INSERT INTO venta (numero_factura, idcliente, idtrabajador, fecha,
                       subtotal, descuento, isv_porcentaje, isv_monto, total,
                       tipo_pago, monto_pagado, observaciones, estado)
    VALUES (@numero_factura, @idcliente, @idtrabajador, GETDATE(),
            @subtotal, @descuento, @isv_pct, @isv_monto, @total,
            @tipo_pago, @monto_pagado, @observaciones, 'ACTIVA');

    SET @idventa = SCOPE_IDENTITY();
END
GO

-- ─────────────────────────────────────────────
-- 5. spinsertar_detalle_venta
--    Descuenta stock FIFO (lote más antiguo primero).
--    Inserta 1 fila en detalle_venta por cada lote consumido.
--    Lanza error si stock insuficiente (rollback en C#).
-- ─────────────────────────────────────────────
CREATE PROCEDURE spinsertar_detalle_venta
    @idventa         INT,
    @idarticulo      INT,
    @cantidad        INT,
    @precio_unitario DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @restante            INT = @cantidad;
    DECLARE @iddetalle_ingreso   INT;
    DECLARE @stock_disponible    INT;
    DECLARE @usar                INT;

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT iddetalle_ingreso, stock_actual
        FROM   detalle_ingreso
        WHERE  idarticulo = @idarticulo AND stock_actual > 0
        ORDER  BY iddetalle_ingreso ASC;   -- FIFO por orden de ingreso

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
               (idventa, idarticulo, iddetalle_ingreso, cantidad, precio_unitario, subtotal_linea)
        VALUES (@idventa, @idarticulo, @iddetalle_ingreso, @usar, @precio_unitario, @usar * @precio_unitario);

        SET @restante = @restante - @usar;
        FETCH NEXT FROM cur INTO @iddetalle_ingreso, @stock_disponible;
    END;

    CLOSE cur; DEALLOCATE cur;

    IF @restante > 0
        RAISERROR('Stock insuficiente para el artículo con id %d. Faltan %d unidades.',
                  16, 1, @idarticulo, @restante);
END
GO

-- ─────────────────────────────────────────────
-- 6. spanular_venta
--    Marca como ANULADA y restaura stock en cada lote.
-- ─────────────────────────────────────────────
CREATE PROCEDURE spanular_venta
    @idventa INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM venta WHERE idventa = @idventa AND estado = 'ACTIVA')
    BEGIN
        RAISERROR('La venta no existe o ya está anulada.', 16, 1);
        RETURN;
    END;

    -- Restaurar stock en cada lote afectado
    UPDATE di
    SET    di.stock_actual = di.stock_actual + dv.cantidad
    FROM   detalle_ingreso di
    INNER  JOIN detalle_venta dv ON di.iddetalle_ingreso = dv.iddetalle_ingreso
    WHERE  dv.idventa = @idventa;

    UPDATE venta SET estado = 'ANULADA' WHERE idventa = @idventa;
END
GO

-- ─────────────────────────────────────────────
-- 7. spmostrar_venta  (con filtros opcionales)
-- ─────────────────────────────────────────────
CREATE PROCEDURE spmostrar_venta
    @desde  DATE = NULL,
    @hasta  DATE = NULL,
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
        ISNULL(c.nombre + ' ' + c.apellidos, 'Consumidor Final') AS nombre_cliente,
        t.nombre + ' ' + t.apellidos                             AS nombre_cajero,
        (SELECT COUNT(DISTINCT dv2.idarticulo)
         FROM detalle_venta dv2 WHERE dv2.idventa = v.idventa)   AS total_items
    FROM  venta v
    LEFT  JOIN cliente    c ON v.idcliente    = c.idcliente
    INNER JOIN trabajador t ON v.idtrabajador = t.idtrabajador
    WHERE (@desde  IS NULL OR CAST(v.fecha AS DATE) >= @desde)
      AND (@hasta  IS NULL OR CAST(v.fecha AS DATE) <= @hasta)
      AND (@estado IS NULL OR v.estado = @estado)
    ORDER BY v.fecha DESC;
END
GO

-- ─────────────────────────────────────────────
-- 8. spmostrar_detalle_venta
--    Agrega las filas de un mismo artículo (multi-lote)
-- ─────────────────────────────────────────────
CREATE PROCEDURE spmostrar_detalle_venta
    @idventa INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        dv.idarticulo,
        a.codigo,
        a.nombre        AS nombre_articulo,
        p.nombre        AS presentacion,
        SUM(dv.cantidad)          AS cantidad,
        dv.precio_unitario,
        SUM(dv.subtotal_linea)    AS subtotal_linea
    FROM   detalle_venta dv
    INNER  JOIN articulo    a ON dv.idarticulo      = a.idarticulo
    INNER  JOIN presentacion p ON a.idpresentacion  = p.idpresentacion
    WHERE  dv.idventa = @idventa
    GROUP  BY dv.idarticulo, a.codigo, a.nombre, p.nombre, dv.precio_unitario
    ORDER  BY a.nombre;
END
GO

-- ─────────────────────────────────────────────
-- 9. spstock_venta  — artículos activos para POS
-- ─────────────────────────────────────────────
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
        c.nombre                          AS categoria,
        p.nombre                          AS presentacion,
        ISNULL(SUM(di.stock_actual), 0)   AS stock_disponible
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
