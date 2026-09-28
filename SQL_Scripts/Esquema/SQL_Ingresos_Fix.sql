-- SQL_Ingresos_Fix.sql
-- Corrige el modulo de Ingresos / detalle_ingreso
-- Ejecutar en SSMS contra dbventas

-- =============================================
-- 1. Columnas faltantes en detalle_ingreso
-- =============================================
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='detalle_ingreso' AND COLUMN_NAME='precio_venta')
    ALTER TABLE detalle_ingreso ADD precio_venta DECIMAL(10,2) NOT NULL DEFAULT 0;
GO

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='detalle_ingreso' AND COLUMN_NAME='fecha_produccion')
    ALTER TABLE detalle_ingreso ADD fecha_produccion DATE NULL;
GO

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='detalle_ingreso' AND COLUMN_NAME='fecha_vencimiento')
    ALTER TABLE detalle_ingreso ADD fecha_vencimiento DATE NULL;
GO

-- =============================================
-- 2. spinsertar_detalle_ingreso
--    Recreado con OUTPUT correcto y actualizacion
--    de precios de referencia en articulo.
--    QUOTED_IDENTIFIER ON es obligatorio: actualiza articulo,
--    que tiene el indice unico filtrado UQ_articulo_codbarra.
--    SUPERADO por SQL_Venta_Por_Peso.sql (stock_inicial/stock_actual
--    pasan de INT a DECIMAL para soportar lotes en libras).
-- =============================================
IF OBJECT_ID('spinsertar_detalle_ingreso','P') IS NOT NULL DROP PROC spinsertar_detalle_ingreso;
GO
SET QUOTED_IDENTIFIER ON;
GO
CREATE PROC spinsertar_detalle_ingreso
    @iddetalle_ingreso INT     OUTPUT,
    @idingreso         INT,
    @idarticulo        INT,
    @precio_compra     MONEY,
    @precio_venta      MONEY,
    @stock_inicial     INT,
    @stock_actual      INT,
    @fecha_produccion  DATE,
    @fecha_vencimiento DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    INSERT INTO detalle_ingreso
        (idingreso, idarticulo, precio_compra, precio_venta,
         stock_inicial, stock_actual, fecha_produccion, fecha_vencimiento)
    VALUES
        (@idingreso, @idarticulo, @precio_compra, @precio_venta,
         @stock_inicial, @stock_actual, @fecha_produccion, @fecha_vencimiento);

    SET @iddetalle_ingreso = SCOPE_IDENTITY();

    -- ─────────────────────────────────────────────
    -- Cada lote de ingreso guarda su propio precio_compra/
    -- precio_venta histórico (para que el costo de una venta
    -- FIFO ya realizada nunca cambie retroactivamente), pero
    -- además se actualiza el precio "de catálogo" en articulo:
    -- es el valor que se muestra por defecto al vender o al
    -- registrar el próximo ingreso, reflejando siempre el
    -- costo/precio más reciente que se pagó/cobró por el
    -- artículo, sin tener que ir a revisar el último ingreso.
    -- ─────────────────────────────────────────────
    -- Actualizar precios de referencia en el catalogo de articulos
    UPDATE articulo SET
        precio_compra = @precio_compra,
        precio_venta  = @precio_venta
    WHERE idarticulo = @idarticulo;

    COMMIT TRANSACTION;
END
GO

-- =============================================
-- 3. spmostrar_detalle_ingreso
--    Corregido: busca por idingreso, no por texto
-- =============================================
IF OBJECT_ID('spmostrar_detalle_ingreso','P') IS NOT NULL DROP PROC spmostrar_detalle_ingreso;
GO
CREATE PROC spmostrar_detalle_ingreso
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT
        di.iddetalle_ingreso,
        a.nombre            AS Articulo,
        di.precio_compra,
        di.precio_venta,
        di.stock_inicial,
        di.stock_actual,
        di.fecha_produccion,
        di.fecha_vencimiento
    FROM detalle_ingreso di
    INNER JOIN articulo a ON a.idarticulo = di.idarticulo
    WHERE di.idingreso = CAST(@textobuscar AS INT)
    ORDER BY di.iddetalle_ingreso;
END
GO
