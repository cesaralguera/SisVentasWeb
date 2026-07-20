-- =============================================
-- Recrea con QUOTED_IDENTIFIER ON los 3 procedimientos que
-- escriben en la tabla articulo (spinsertar_articulo,
-- speditar_articulo, spinsertar_detalle_ingreso).
--
-- Causa raiz: la tabla articulo tiene el indice unico filtrado
-- UQ_articulo_codbarra (WHERE codbarra IS NOT NULL), que SQL
-- Server exige correr con QUOTED_IDENTIFIER ON. Estos 3 SPs
-- quedaron creados con QUOTED_IDENTIFIER OFF (confirmado con
-- sys.sql_modules.uses_quoted_identifier = 0), y CREATE OR ALTER
-- por si solo NO corrige ese flag en un objeto ya existente
-- -- hay que recrearlos con el SET correcto antes del CREATE.
--
-- Cuerpo identico al vigente en SQL_Numeracion.sql (articulo)
-- y SQL_Ingresos_Fix.sql (detalle_ingreso); este script solo
-- se usa para aplicar el fix una sola vez contra la BD real.
-- =============================================

SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE spinsertar_articulo
    @idarticulo     INT          OUTPUT,
    @codigo         VARCHAR(20)  OUTPUT,
    @nombre         VARCHAR(70),
    @descripcion    VARCHAR(200) = NULL,
    @imagen         IMAGE        = NULL,
    @idcategoria    INT,
    @idpresentacion INT,
    @codbarra       NVARCHAR(50) = NULL,
    @precio_compra  DECIMAL(10,2) = 0,
    @precio_venta   DECIMAL(10,2) = 0,
    @stock_minimo   INT           = 5,
    @estado         BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;

    EXEC spgenerarcodigo @tipo = 'ARTICULO', @codigo = @codigo OUTPUT;

    INSERT INTO articulo
        (codigo, nombre, descripcion, imagen, idcategoria, idpresentacion,
         codbarra, precio_compra, precio_venta, stock_minimo, estado)
    VALUES
        (@codigo, @nombre, @descripcion, @imagen, @idcategoria, @idpresentacion,
         @codbarra, @precio_compra, @precio_venta, @stock_minimo, @estado);

    SET @idarticulo = SCOPE_IDENTITY();
END
GO

SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE speditar_articulo
    @idarticulo     INT,
    @nombre         VARCHAR(70),
    @descripcion    VARCHAR(200)  = NULL,
    @imagen         IMAGE         = NULL,
    @idcategoria    INT,
    @idpresentacion INT,
    @codbarra       NVARCHAR(50)  = NULL,
    @precio_compra  DECIMAL(10,2) = 0,
    @precio_venta   DECIMAL(10,2) = 0,
    @stock_minimo   INT           = 5,
    @estado         BIT           = 1
AS
BEGIN
    UPDATE articulo SET
        nombre         = @nombre,
        descripcion    = @descripcion,
        imagen         = CASE WHEN @imagen IS NOT NULL THEN @imagen ELSE imagen END,
        idcategoria    = @idcategoria,
        idpresentacion = @idpresentacion,
        codbarra       = @codbarra,
        precio_compra  = @precio_compra,
        precio_venta   = @precio_venta,
        stock_minimo   = @stock_minimo,
        estado         = @estado
    WHERE idarticulo = @idarticulo;
END
GO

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

    -- Actualizar precios de referencia en el catalogo de articulos
    UPDATE articulo SET
        precio_compra = @precio_compra,
        precio_venta  = @precio_venta
    WHERE idarticulo = @idarticulo;

    COMMIT TRANSACTION;
END
GO

-- Verificacion: los 3 deben quedar en 1
SELECT o.name AS procedimiento, m.uses_quoted_identifier
FROM sys.sql_modules m
JOIN sys.objects o ON o.object_id = m.object_id
WHERE o.name IN ('spinsertar_articulo','speditar_articulo','spinsertar_detalle_ingreso');
GO
