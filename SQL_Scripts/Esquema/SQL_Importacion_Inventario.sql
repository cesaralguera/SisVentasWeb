-- ============================================================
-- SQL_Importacion_Inventario.sql
-- Soporte de base de datos para el módulo "Carga masiva de
-- inventario" (Pages/Importacion): importar artículos y sus
-- existencias iniciales desde un archivo .xlsx.
--
-- NO crea ni redefine ningún stored procedure: la importación
-- reutiliza tal cual spinsertar_articulo, spinsertar_ingreso y
-- spinsertar_detalle_ingreso, ejecutándolos dentro de una sola
-- transacción de cliente.
--
-- Ejecutar DESPUÉS de SQL_Venta_Por_Peso.sql.
-- Idempotente: se puede volver a ejecutar sin efectos.
-- ============================================================

-- QUOTED_IDENTIFIER ON es obligatorio para cualquier DDL sobre articulo:
-- la tabla tiene el índice único filtrado UQ_articulo_codbarra (mismo
-- motivo documentado en SQL_Fix_QuotedIdentifier.sql).
SET QUOTED_IDENTIFIER ON;
GO

-- ─────────────────────────────────────────────
-- 1. Ampliar articulo.nombre de VARCHAR(50) a VARCHAR(70)
--
--    Corrige un desajuste preexistente, anterior a este módulo:
--    spinsertar_articulo/speditar_articulo declaran @nombre
--    VARCHAR(70) y DArticulo.cs manda SqlDbType.VarChar con
--    tamaño 70, pero la columna real siempre fue VARCHAR(50).
--    Resultado: un nombre de 51 a 70 caracteres se truncaba en
--    silencio al guardar, sin error ni aviso. Se amplía la
--    columna (en vez de recortar el SP) porque nombres largos de
--    producto son legítimos: "DETERGENTE EN POLVO ARIEL DOBLE
--    PODER 5000 GR" ya roza el límite.
--
--    Ampliar un VARCHAR nunca pierde datos ni requiere reescribir
--    la tabla (es un cambio de metadatos), pero el índice
--    IX_articulo_nombre del paso 3 se crea después, a propósito.
-- ─────────────────────────────────────────────
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_NAME = 'articulo'
             AND COLUMN_NAME = 'nombre'
             AND CHARACTER_MAXIMUM_LENGTH < 70)
BEGIN
    ALTER TABLE articulo ALTER COLUMN nombre VARCHAR(70) NOT NULL;
    PRINT 'articulo.nombre ampliado a VARCHAR(70).';
END
ELSE
    PRINT 'articulo.nombre ya admite 70 caracteres o mas, sin cambios.';
GO

-- ─────────────────────────────────────────────
-- 2. Proveedor "INVENTARIO INICIAL"
--
--    Todo ingreso exige un idproveedor (FK a proveedor), pero la
--    mercadería que ya estaba en los estantes el día que arranca
--    el sistema no siempre tiene un proveedor identificable. Esta
--    fila da una opción honesta para el combo de la pantalla de
--    importación, en vez de forzar a atribuirle la carga completa
--    a un proveedor real que no la surtió.
--
--    Se inserta con spinsertar_proveedor y no con un INSERT
--    directo para que el código lo genere spgenerarcodigo, igual
--    que cualquier proveedor dado de alta desde la aplicación
--    (un INSERT a mano dejaría codigo NULL y rompería la
--    convención del catálogo).
-- ─────────────────────────────────────────────
IF NOT EXISTS (SELECT 1 FROM proveedor WHERE razon_social = 'INVENTARIO INICIAL')
BEGIN
    DECLARE @idprov INT;
    EXEC spinsertar_proveedor
        @idproveedor  = @idprov OUTPUT,
        @razon_social = 'INVENTARIO INICIAL',
        @contacto     = 'Carga inicial del sistema',
        @direccion    = 'Existencias en tienda al momento de la puesta en marcha',
        @estado       = 1;
    PRINT 'Proveedor INVENTARIO INICIAL creado.';
END
ELSE
    PRINT 'Proveedor INVENTARIO INICIAL ya existe, sin cambios.';
GO

-- ─────────────────────────────────────────────
-- 3. Índice IX_articulo_nombre (NO único)
--
--    La importación rechaza filas cuyo artículo ya exista, y para
--    eso compara el nombre de cada fila del Excel contra todo el
--    catálogo. Sin índice eso es un scan por archivo importado.
--
--    No es UNIQUE a propósito: el catálogo actual podría tener
--    nombres repetidos legítimos (mismo producto en distinta
--    presentación) y un índice único fallaría al crearse o
--    bloquearía altas válidas desde el CRUD normal. El control de
--    duplicados de la importación es de aplicación, no de esquema.
--
--    De paso acelera el ORDER BY nombre de spmostrar_articulo.
-- ─────────────────────────────────────────────
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'IX_articulo_nombre'
                 AND object_id = OBJECT_ID('articulo'))
BEGIN
    CREATE INDEX IX_articulo_nombre ON articulo(nombre);
    PRINT 'Indice IX_articulo_nombre creado.';
END
ELSE
    PRINT 'Indice IX_articulo_nombre ya existe, sin cambios.';
GO

-- ── Verificación ─────────────────────────────────────────────
SELECT 'articulo.nombre' AS objeto,
       CONCAT(DATA_TYPE, '(', CHARACTER_MAXIMUM_LENGTH, ')') AS estado
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'articulo' AND COLUMN_NAME = 'nombre'
UNION ALL
SELECT 'proveedor INVENTARIO INICIAL',
       CONCAT('idproveedor = ', CAST(idproveedor AS VARCHAR(10)), ', codigo = ', codigo)
FROM   proveedor WHERE razon_social = 'INVENTARIO INICIAL'
UNION ALL
SELECT 'IX_articulo_nombre',
       CASE WHEN EXISTS (SELECT 1 FROM sys.indexes
                         WHERE name = 'IX_articulo_nombre'
                           AND object_id = OBJECT_ID('articulo'))
            THEN 'creado' ELSE 'FALTA' END;
GO
