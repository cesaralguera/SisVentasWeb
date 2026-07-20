-- ============================================================
-- SQL_Proveedor.sql
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- 1. Ampliar columnas existentes
ALTER TABLE proveedor ALTER COLUMN razon_social    VARCHAR(100) NOT NULL;
GO
ALTER TABLE proveedor ALTER COLUMN tipo_documento  VARCHAR(25)  NULL;
GO
ALTER TABLE proveedor ALTER COLUMN num_documento   VARCHAR(20)  NULL;
GO
ALTER TABLE proveedor ALTER COLUMN direccion       VARCHAR(150) NULL;
GO
ALTER TABLE proveedor ALTER COLUMN telefono        VARCHAR(15)  NULL;
GO
ALTER TABLE proveedor ALTER COLUMN email           VARCHAR(50)  NULL;
GO

-- 2. Columnas nuevas
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='proveedor' AND COLUMN_NAME='codigo')
    ALTER TABLE proveedor ADD codigo   VARCHAR(10) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='proveedor' AND COLUMN_NAME='rtn')
    ALTER TABLE proveedor ADD rtn      VARCHAR(14) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='proveedor' AND COLUMN_NAME='contacto')
    ALTER TABLE proveedor ADD contacto VARCHAR(80) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='proveedor' AND COLUMN_NAME='estado')
    ALTER TABLE proveedor ADD estado   BIT NOT NULL DEFAULT 1;
GO

-- 3. Seed PROVEEDOR en numeracion
IF NOT EXISTS (SELECT 1 FROM numeracion WHERE tipo = 'PROVEEDOR')
    INSERT INTO numeracion (tipo, descripcion, siguiente_numero, longitud_numero, estado)
    VALUES ('PROVEEDOR', 'Código de proveedor', 1, 6, 1);
GO

-- 4. spinsertar_proveedor — genera código automático
IF OBJECT_ID('spinsertar_proveedor','P') IS NOT NULL DROP PROC spinsertar_proveedor;
GO
CREATE PROC spinsertar_proveedor
    @idproveedor     INT           OUTPUT,
    @razon_social    VARCHAR(100),
    @rtn             VARCHAR(14)   = NULL,
    @tipo_documento  VARCHAR(25)   = NULL,
    @num_documento   VARCHAR(20)   = NULL,
    @contacto        VARCHAR(80)   = NULL,
    @direccion       VARCHAR(150)  = NULL,
    @telefono        VARCHAR(15)   = NULL,
    @email           VARCHAR(50)   = NULL,
    @estado          BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @codigo VARCHAR(10);
    EXEC spgenerarcodigo 'PROVEEDOR', @codigo OUTPUT;

    INSERT INTO proveedor (codigo, razon_social, rtn, tipo_documento, num_documento,
                           contacto, direccion, telefono, email, estado)
    VALUES (@codigo, @razon_social, @rtn, @tipo_documento, @num_documento,
            @contacto, @direccion, @telefono, @email, @estado);

    SET @idproveedor = SCOPE_IDENTITY();
END
GO

-- 5. speditar_proveedor
IF OBJECT_ID('speditar_proveedor','P') IS NOT NULL DROP PROC speditar_proveedor;
GO
CREATE PROC speditar_proveedor
    @idproveedor     INT,
    @razon_social    VARCHAR(100),
    @rtn             VARCHAR(14)   = NULL,
    @tipo_documento  VARCHAR(25)   = NULL,
    @num_documento   VARCHAR(20)   = NULL,
    @contacto        VARCHAR(80)   = NULL,
    @direccion       VARCHAR(150)  = NULL,
    @telefono        VARCHAR(15)   = NULL,
    @email           VARCHAR(50)   = NULL,
    @estado          BIT           = 1
AS
    UPDATE proveedor SET
        razon_social   = @razon_social,
        rtn            = @rtn,
        tipo_documento = @tipo_documento,
        num_documento  = @num_documento,
        contacto       = @contacto,
        direccion      = @direccion,
        telefono       = @telefono,
        email          = @email,
        estado         = @estado
    WHERE idproveedor = @idproveedor
GO

-- 6. speliminar_proveedor
IF OBJECT_ID('speliminar_proveedor','P') IS NOT NULL DROP PROC speliminar_proveedor;
GO
CREATE PROC speliminar_proveedor
    @idproveedor INT
AS
    DELETE FROM proveedor WHERE idproveedor = @idproveedor
GO

-- 7. spmostrar_proveedor — incluye métricas de compras
IF OBJECT_ID('spmostrar_proveedor','P') IS NOT NULL DROP PROC spmostrar_proveedor;
GO
CREATE PROC spmostrar_proveedor
AS
    SELECT
        p.idproveedor,
        ISNULL(p.codigo, '')         AS codigo,
        p.razon_social,
        ISNULL(p.rtn, '')            AS rtn,
        ISNULL(p.tipo_documento, '') AS tipo_documento,
        ISNULL(p.num_documento, '')  AS num_documento,
        ISNULL(p.contacto, '')       AS contacto,
        ISNULL(p.direccion, '')      AS direccion,
        ISNULL(p.telefono, '')       AS telefono,
        ISNULL(p.email, '')          AS email,
        ISNULL(p.estado, 1)          AS estado,
        COUNT(DISTINCT i.idingreso)                        AS total_ingresos,
        ISNULL(SUM(di.precio_compra * di.stock_inicial), 0) AS monto_total
    FROM proveedor p
    LEFT JOIN ingreso       i  ON p.idproveedor = i.idproveedor
    LEFT JOIN detalle_ingreso di ON i.idingreso = di.idingreso
    GROUP BY p.idproveedor, p.codigo, p.razon_social, p.rtn,
             p.tipo_documento, p.num_documento, p.contacto,
             p.direccion, p.telefono, p.email, p.estado
    ORDER BY p.razon_social
GO

-- Verificación
SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'proveedor'
ORDER  BY ORDINAL_POSITION;
