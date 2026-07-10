-- =============================================
-- Agregar campo STOCK_MINIMO a la tabla articulo
-- =============================================
-- NOTA DE ORDEN DE EJECUCION: el ALTER TABLE de abajo (columna
-- 'stock_minimo') sigue vigente. Los ALTER PROCEDURE de spinsertar_articulo/
-- speditar_articulo/spmostrar_articulo/spbuscar_articulo_nombre de ESTE
-- archivo quedaron SUPERADOS — ver SQL_Precios_Articulo.sql (mostrar/buscar,
-- version vigente) y SQL_Numeracion.sql (insertar/editar, con @codigo
-- autogenerado por el sistema en vez de recibirse como parametro).
-- =============================================

-- 1. Agregar columna (default 5 para todos los registros existentes)
ALTER TABLE articulo
    ADD stock_minimo INT NOT NULL DEFAULT 5;
GO

-- =============================================
-- 2. Actualizar SP de insertar articulo
-- =============================================
ALTER PROCEDURE spinsertar_articulo
    @idarticulo     INT OUTPUT,
    @codigo         VARCHAR(70),
    @nombre         VARCHAR(70),
    @descripcion    VARCHAR(200) = NULL,
    @imagen         IMAGE        = NULL,
    @idcategoria    INT,
    @idpresentacion INT,
    @codbarra       NVARCHAR(50) = NULL,
    @stock_minimo   INT          = 5,
    @estado         BIT          = 1
AS
BEGIN
    INSERT INTO articulo (codigo, nombre, descripcion, imagen, idcategoria, idpresentacion, codbarra, stock_minimo, estado)
    VALUES (@codigo, @nombre, @descripcion, @imagen, @idcategoria, @idpresentacion, @codbarra, @stock_minimo, @estado);

    SET @idarticulo = SCOPE_IDENTITY();
END
GO

-- =============================================
-- 3. Actualizar SP de editar articulo
-- =============================================
ALTER PROCEDURE speditar_articulo
    @idarticulo     INT,
    @codigo         VARCHAR(70),
    @nombre         VARCHAR(70),
    @descripcion    VARCHAR(200) = NULL,
    @imagen         IMAGE        = NULL,
    @idcategoria    INT,
    @idpresentacion INT,
    @codbarra       NVARCHAR(50) = NULL,
    @stock_minimo   INT          = 5,
    @estado         BIT          = 1
AS
BEGIN
    UPDATE articulo
    SET
        codigo         = @codigo,
        nombre         = @nombre,
        descripcion    = @descripcion,
        imagen         = CASE WHEN @imagen IS NOT NULL THEN @imagen ELSE imagen END,
        idcategoria    = @idcategoria,
        idpresentacion = @idpresentacion,
        codbarra       = @codbarra,
        stock_minimo   = @stock_minimo,
        estado         = @estado
    WHERE idarticulo = @idarticulo;
END
GO

-- =============================================
-- 4. Actualizar SP de mostrar articulos
-- =============================================
ALTER PROCEDURE spmostrar_articulo
AS
BEGIN
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion,
           codbarra, stock_minimo, estado
    FROM articulo
    ORDER BY nombre;
END
GO

-- =============================================
-- 5. Actualizar SP de buscar articulo por nombre
-- =============================================
ALTER PROCEDURE spbuscar_articulo_nombre
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion,
           codbarra, stock_minimo, estado
    FROM articulo
    WHERE nombre LIKE '%' + @textobuscar + '%'
    ORDER BY nombre;
END
GO
