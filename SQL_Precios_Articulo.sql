-- =============================================
-- Agregar PRECIO_COMPRA y PRECIO_VENTA a articulo
-- =============================================
-- NOTA DE ORDEN DE EJECUCION: el ALTER TABLE de abajo (columnas
-- precio_compra/precio_venta), y los SP spmostrar_articulo/
-- spbuscar_articulo_nombre de este archivo, son la version VIGENTE (no
-- superada por ningun script posterior). Solo spinsertar_articulo/
-- speditar_articulo de ESTE archivo quedaron SUPERADOS por
-- SQL_Numeracion.sql, que autogenera el @codigo en vez de recibirlo como
-- parametro de entrada.
-- =============================================

ALTER TABLE articulo
    ADD precio_compra DECIMAL(10,2) NOT NULL DEFAULT 0,
        precio_venta  DECIMAL(10,2) NOT NULL DEFAULT 0;
GO

-- =============================================
-- SP insertar
-- =============================================
ALTER PROCEDURE spinsertar_articulo
    @idarticulo     INT OUTPUT,
    @codigo         VARCHAR(70),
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
    INSERT INTO articulo
        (codigo, nombre, descripcion, imagen, idcategoria, idpresentacion,
         codbarra, precio_compra, precio_venta, stock_minimo, estado)
    VALUES
        (@codigo, @nombre, @descripcion, @imagen, @idcategoria, @idpresentacion,
         @codbarra, @precio_compra, @precio_venta, @stock_minimo, @estado);

    SET @idarticulo = SCOPE_IDENTITY();
END
GO

-- =============================================
-- SP editar
-- =============================================
ALTER PROCEDURE speditar_articulo
    @idarticulo     INT,
    @codigo         VARCHAR(70),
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
        codigo         = @codigo,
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

-- =============================================
-- SP mostrar
-- =============================================
ALTER PROCEDURE spmostrar_articulo
AS
BEGIN
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion,
           codbarra, precio_compra, precio_venta, stock_minimo, estado
    FROM articulo
    ORDER BY nombre;
END
GO

-- =============================================
-- SP buscar por nombre
-- =============================================
ALTER PROCEDURE spbuscar_articulo_nombre
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion,
           codbarra, precio_compra, precio_venta, stock_minimo, estado
    FROM articulo
    WHERE nombre LIKE '%' + @textobuscar + '%'
    ORDER BY nombre;
END
GO
