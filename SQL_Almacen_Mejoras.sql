-- =============================================
-- MEJORAS MÓDULO ALMACÉN
-- Categorías y Presentaciones con conteo de artículos
-- =============================================

-- 1. spmostrar_categoria — incluye total de articulos (activos + inactivos:
--    la FK que bloquea el DELETE no distingue por estado, asi que el conteo
--    tampoco debe hacerlo, o el boton "Eliminar" queda habilitado con
--    categorias que en realidad fallaran por 547 al borrar).
CREATE OR ALTER PROCEDURE spmostrar_categoria
AS
BEGIN
    SELECT
        c.idcategoria,
        c.nombre,
        c.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM categoria c
    LEFT JOIN articulo a ON c.idcategoria = a.idcategoria
    GROUP BY c.idcategoria, c.nombre, c.descripcion
    ORDER BY c.nombre;
END
GO

-- 2. spmostrar_presentacion — incluye total de articulos (activos + inactivos)
CREATE OR ALTER PROCEDURE spmostrar_presentacion
AS
BEGIN
    SELECT
        p.idpresentacion,
        p.nombre,
        p.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM presentacion p
    LEFT JOIN articulo a ON p.idpresentacion = a.idpresentacion
    GROUP BY p.idpresentacion, p.nombre, p.descripcion
    ORDER BY p.nombre;
END
GO

-- 3. spbuscar_presentacion (nuevo, faltaba)
CREATE OR ALTER PROCEDURE spbuscar_presentacion
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT
        p.idpresentacion,
        p.nombre,
        p.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM presentacion p
    LEFT JOIN articulo a ON p.idpresentacion = a.idpresentacion
    WHERE p.nombre LIKE '%' + @textobuscar + '%'
    GROUP BY p.idpresentacion, p.nombre, p.descripcion
    ORDER BY p.nombre;
END
GO

-- 4. spbuscar_categoria — agregar conteo también
CREATE OR ALTER PROCEDURE spbuscar_categoria
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT
        c.idcategoria,
        c.nombre,
        c.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM categoria c
    LEFT JOIN articulo a ON c.idcategoria = a.idcategoria
    WHERE c.nombre LIKE '%' + @textobuscar + '%'
    GROUP BY c.idcategoria, c.nombre, c.descripcion
    ORDER BY c.nombre;
END
GO
