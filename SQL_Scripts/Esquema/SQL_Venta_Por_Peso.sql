-- ============================================================
-- SQL_Venta_Por_Peso.sql
-- Tema 3/3: soporte para artículos vendidos por peso (libras) --
-- repollo, cebolla, carnes, etc. -- en vez de por unidad entera.
-- Unidad soportada: solo LIBRA (decisión del usuario, no se pidió
-- soporte para kilogramos ni unidades configurables).
--
-- Ejecutar DESPUÉS de SQL_Venta_Fecha_Fix.sql, SQL_Numeracion.sql
-- y SQL_Ingresos_Fix.sql (redefine SPs de esos 2 últimos).
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- ─────────────────────────────────────────────
-- 1. Flag en articulo: 1 = se vende por peso (libras, cantidad
--    decimal); 0 (default) = por unidad entera, comportamiento
--    de siempre.
-- ─────────────────────────────────────────────
-- QUOTED_IDENTIFIER ON es obligatorio: articulo tiene el índice único
-- filtrado UQ_articulo_codbarra, que exige este SET para cualquier DDL
-- sobre la tabla (mismo motivo documentado en SQL_Fix_QuotedIdentifier.sql).
SET QUOTED_IDENTIFIER ON;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='articulo' AND COLUMN_NAME='vendido_por_peso')
    ALTER TABLE articulo ADD vendido_por_peso BIT NOT NULL DEFAULT 0;
GO

-- ─────────────────────────────────────────────
-- 2. Ampliar a DECIMAL(10,3) las columnas de cantidad/stock que
--    hoy son INT -- 3 decimales alcanza para 0.001 lb, más
--    precisión de la que da cualquier báscula de tienda real.
--    Los artículos que NO se venden por peso siguen guardando
--    números enteros exactos (1, 2, 3...), representables sin
--    pérdida en DECIMAL igual que en INT -- cero impacto en ellos.
-- ─────────────────────────────────────────────
ALTER TABLE detalle_venta   ALTER COLUMN cantidad      DECIMAL(10,3) NOT NULL;
GO
ALTER TABLE detalle_ingreso ALTER COLUMN stock_inicial DECIMAL(10,3) NOT NULL;
GO
ALTER TABLE detalle_ingreso ALTER COLUMN stock_actual  DECIMAL(10,3) NOT NULL;
GO

-- ─────────────────────────────────────────────
-- 3. spinsertar_articulo / speditar_articulo
--    (superan la versión de SQL_Numeracion.sql -- agregan @vendido_por_peso)
-- ─────────────────────────────────────────────
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE spinsertar_articulo
    @idarticulo       INT          OUTPUT,
    @codigo           VARCHAR(20)  OUTPUT,
    @nombre           VARCHAR(70),
    @descripcion      VARCHAR(200) = NULL,
    @imagen           IMAGE        = NULL,
    @idcategoria      INT,
    @idpresentacion   INT,
    @codbarra         NVARCHAR(50) = NULL,
    @precio_compra    DECIMAL(10,2) = 0,
    @precio_venta     DECIMAL(10,2) = 0,
    @stock_minimo     INT           = 5,
    @estado           BIT           = 1,
    @vendido_por_peso BIT           = 0
AS
BEGIN
    SET NOCOUNT ON;

    -- Generar codigo automaticamente
    EXEC spgenerarcodigo @tipo = 'ARTICULO', @codigo = @codigo OUTPUT;

    INSERT INTO articulo
        (codigo, nombre, descripcion, imagen, idcategoria, idpresentacion,
         codbarra, precio_compra, precio_venta, stock_minimo, estado, vendido_por_peso)
    VALUES
        (@codigo, @nombre, @descripcion, @imagen, @idcategoria, @idpresentacion,
         @codbarra, @precio_compra, @precio_venta, @stock_minimo, @estado, @vendido_por_peso);

    SET @idarticulo = SCOPE_IDENTITY();
END
GO

SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE speditar_articulo
    @idarticulo       INT,
    @nombre           VARCHAR(70),
    @descripcion      VARCHAR(200)  = NULL,
    @imagen           IMAGE         = NULL,
    @idcategoria      INT,
    @idpresentacion   INT,
    @codbarra         NVARCHAR(50)  = NULL,
    @precio_compra    DECIMAL(10,2) = 0,
    @precio_venta     DECIMAL(10,2) = 0,
    @stock_minimo     INT           = 5,
    @estado           BIT           = 1,
    @vendido_por_peso BIT           = 0
AS
BEGIN
    UPDATE articulo SET
        nombre           = @nombre,
        descripcion      = @descripcion,
        imagen           = CASE WHEN @imagen IS NOT NULL THEN @imagen ELSE imagen END,
        idcategoria      = @idcategoria,
        idpresentacion   = @idpresentacion,
        codbarra         = @codbarra,
        precio_compra    = @precio_compra,
        precio_venta     = @precio_venta,
        stock_minimo     = @stock_minimo,
        estado           = @estado,
        vendido_por_peso = @vendido_por_peso
    WHERE idarticulo = @idarticulo;
END
GO

-- ─────────────────────────────────────────────
-- 4. spmostrar_articulo / spbuscar_articulo_nombre / spstock_articulos
--    Documentados aquí por primera vez -- igual que otros SPs de este
--    proyecto, solo existían en la BD real, nunca en el repo (texto
--    real obtenido con sp_helptext antes de tocar nada). Se agrega
--    vendido_por_peso a los primeros 2; spstock_articulos no necesita
--    cambios de columnas (sus SUM funcionan igual con DECIMAL que con
--    INT), se documenta igual para que el módulo quede completo.
-- ─────────────────────────────────────────────
IF OBJECT_ID('spmostrar_articulo','P') IS NOT NULL DROP PROC spmostrar_articulo;
GO
CREATE PROCEDURE spmostrar_articulo
AS
BEGIN
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion,
           codbarra, precio_compra, precio_venta, stock_minimo, estado, vendido_por_peso
    FROM articulo
    ORDER BY nombre;
END
GO

IF OBJECT_ID('spbuscar_articulo_nombre','P') IS NOT NULL DROP PROC spbuscar_articulo_nombre;
GO
CREATE PROCEDURE spbuscar_articulo_nombre
    @textobuscar VARCHAR(50)
AS
BEGIN
    SELECT idarticulo, codigo, nombre, descripcion, idcategoria, idpresentacion,
           codbarra, precio_compra, precio_venta, stock_minimo, estado, vendido_por_peso
    FROM articulo
    WHERE nombre LIKE '%' + @textobuscar + '%'
    ORDER BY nombre;
END
GO

IF OBJECT_ID('spstock_articulos','P') IS NOT NULL DROP PROC spstock_articulos;
GO
CREATE PROC spstock_articulos
AS
SELECT dbo.articulo.codigo, dbo.articulo.nombre,
dbo.categoria.nombre AS Categoria,
sum(dbo.detalle_ingreso.stock_inicial) as Cantidad_Ingreso,
sum(dbo.detalle_ingreso.stock_actual) as Cantidad_Stock,
(sum(dbo.detalle_ingreso.stock_inicial)-
sum(dbo.detalle_ingreso.stock_actual)) as Cantidad_Venta
FROM dbo.articulo INNER JOIN dbo.categoria
ON dbo.articulo.idcategoria = dbo.categoria.idcategoria
INNER JOIN dbo.detalle_ingreso
ON dbo.articulo.idarticulo = dbo.detalle_ingreso.idarticulo
INNER JOIN dbo.ingreso
ON dbo.detalle_ingreso.idingreso = dbo.ingreso.idingreso
where ingreso.estado<>'ANULADO'
group by dbo.articulo.codigo, dbo.articulo.nombre,
dbo.categoria.nombre
GO

-- ─────────────────────────────────────────────
-- 5. spstock_venta (supera la versión de SQL_Ventas_Fix.sql) --
--    agrega vendido_por_peso para que el catálogo del punto de
--    venta sepa qué artículo pedir en libras en vez de unidades.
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
        a.vendido_por_peso,
        c.nombre                        AS categoria,
        p.nombre                        AS presentacion,
        ISNULL(SUM(di.stock_actual), 0) AS stock_disponible
    FROM  articulo a
    INNER JOIN categoria    c  ON a.idcategoria    = c.idcategoria
    INNER JOIN presentacion p  ON a.idpresentacion = p.idpresentacion
    LEFT  JOIN detalle_ingreso di ON a.idarticulo  = di.idarticulo
    WHERE a.estado = 1
    GROUP BY a.idarticulo, a.codigo, a.nombre, a.descripcion,
             a.codbarra, a.precio_venta, a.vendido_por_peso, c.nombre, p.nombre
    ORDER BY a.nombre;
END
GO

-- ─────────────────────────────────────────────
-- 6. spinsertar_detalle_venta (FIFO) -- supera SQL_Ventas_Fix.sql.
--    Único cambio real: los parámetros de cantidad pasan de INT a
--    DECIMAL(10,3). El algoritmo FIFO en sí no cambia (no depende
--    de que los números sean enteros, solo resta); se ajusta el
--    RAISERROR porque %d no acepta un DECIMAL como argumento.
-- ─────────────────────────────────────────────
IF OBJECT_ID('spinsertar_detalle_venta','P') IS NOT NULL DROP PROCEDURE spinsertar_detalle_venta;
GO
CREATE PROCEDURE spinsertar_detalle_venta
    @idventa         INT,
    @idarticulo      INT,
    @cantidad        DECIMAL(10,3),
    @precio_unitario DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @restante          DECIMAL(10,3) = @cantidad;
    DECLARE @iddetalle_ingreso INT;
    DECLARE @stock_disponible  DECIMAL(10,3);
    DECLARE @usar              DECIMAL(10,3);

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

    IF @restante > 0
    BEGIN
        DECLARE @restanteTxt VARCHAR(20) = CAST(@restante AS VARCHAR(20));
        RAISERROR('Stock insuficiente para el artículo id %d. Faltan %s unidades.',
                  16, 1, @idarticulo, @restanteTxt);
    END
END
GO

-- ─────────────────────────────────────────────
-- 7. spinsertar_detalle_ingreso -- supera SQL_Ingresos_Fix.sql.
--    Único cambio real: @stock_inicial/@stock_actual pasan de INT
--    a DECIMAL(10,3) (para poder recibir lotes en libras).
-- ─────────────────────────────────────────────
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
    @stock_inicial     DECIMAL(10,3),
    @stock_actual      DECIMAL(10,3),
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

-- ── Verificación ─────────────────────────────────────────────
SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, NUMERIC_PRECISION, NUMERIC_SCALE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE (TABLE_NAME='detalle_venta' AND COLUMN_NAME='cantidad')
   OR (TABLE_NAME='detalle_ingreso' AND COLUMN_NAME IN ('stock_inicial','stock_actual'))
   OR (TABLE_NAME='articulo' AND COLUMN_NAME='vendido_por_peso');
