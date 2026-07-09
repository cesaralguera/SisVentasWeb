-- =============================================
-- MEJORAS MÓDULO ALMACÉN
-- Categorías y Presentaciones con conteo de artículos
-- =============================================

-- 1. spmostrar_categoria — incluye total de artículos activos
ALTER PROCEDURE spmostrar_categoria
AS
BEGIN
    SELECT
        c.idcategoria,
        c.nombre,
        c.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM categoria c
    LEFT JOIN articulo a ON c.idcategoria = a.idcategoria AND a.estado = 1
    GROUP BY c.idcategoria, c.nombre, c.descripcion
    ORDER BY c.nombre;
END
GO

-- 2. spmostrar_presentacion — incluye total de artículos activos
ALTER PROCEDURE spmostrar_presentacion
AS
BEGIN
    SELECT
        p.idpresentacion,
        p.nombre,
        p.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM presentacion p
    LEFT JOIN articulo a ON p.idpresentacion = a.idpresentacion AND a.estado = 1
    GROUP BY p.idpresentacion, p.nombre, p.descripcion
    ORDER BY p.nombre;
END
GO

-- 3. spbuscar_presentacion (nuevo, faltaba)
CREATE PROCEDURE spbuscar_presentacion
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT
        p.idpresentacion,
        p.nombre,
        p.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM presentacion p
    LEFT JOIN articulo a ON p.idpresentacion = a.idpresentacion AND a.estado = 1
    WHERE p.nombre LIKE '%' + @textobuscar + '%'
    GROUP BY p.idpresentacion, p.nombre, p.descripcion
    ORDER BY p.nombre;
END
GO

-- 4. spbuscar_categoria — agregar conteo también
ALTER PROCEDURE spbuscar_categoria
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT
        c.idcategoria,
        c.nombre,
        c.descripcion,
        COUNT(a.idarticulo) AS total_articulos
    FROM categoria c
    LEFT JOIN articulo a ON c.idcategoria = a.idcategoria AND a.estado = 1
    WHERE c.nombre LIKE '%' + @textobuscar + '%'
    GROUP BY c.idcategoria, c.nombre, c.descripcion
    ORDER BY c.nombre;
END
GO
