-- =============================================
-- Agregar campo ESTADO a la tabla articulo
-- =============================================
-- NOTA DE ORDEN DE EJECUCION: el ALTER TABLE de abajo (columna 'estado')
-- sigue vigente. Los ALTER PROCEDURE de spinsertar_articulo/speditar_articulo/
-- spmostrar_articulo/spbuscar_articulo_nombre de ESTE archivo quedaron
-- SUPERADOS por versiones posteriores — ver SQL_StockMinimo_Articulo.sql,
-- SQL_Precios_Articulo.sql y SQL_Numeracion.sql para las definiciones
-- vigentes de esos procedimientos (agregan columnas que este archivo no
-- conoce todavia).
-- =============================================

-- 1. Agregar columna estado (1 = Activo, 0 = Inactivo)
ALTER TABLE articulo
    ADD estado BIT NOT NULL DEFAULT 1;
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
    @estado         BIT          = 1
AS
BEGIN
    INSERT INTO articulo (codigo, nombre, descripcion, imagen, idcategoria, idpresentacion, codbarra, estado)
    VALUES (@codigo, @nombre, @descripcion, @imagen, @idcategoria, @idpresentacion, @codbarra, @estado);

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
        estado         = @estado
    WHERE idarticulo = @idarticulo;
END
GO

-- =============================================
-- 4. Actualizar SP de mostrar articulos
--    (si lo tienes, agregar estado al SELECT)
-- =============================================
ALTER PROCEDURE spmostrar_articulo
AS
BEGIN
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion, codbarra, estado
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
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion, codbarra, estado
    FROM articulo
    WHERE nombre LIKE '%' + @textobuscar + '%'
    ORDER BY nombre;
END
GO
