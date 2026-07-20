-- ============================================================
-- SQL_Cliente_Mejoras.sql
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- 1. Ampliar columnas que pueden ser cortas en el esquema original
ALTER TABLE cliente ALTER COLUMN tipo_documento VARCHAR(25)  NULL;
GO
ALTER TABLE cliente ALTER COLUMN num_documento  VARCHAR(14)  NULL;
GO
ALTER TABLE cliente ALTER COLUMN telefono       VARCHAR(15)  NULL;
GO
ALTER TABLE cliente ALTER COLUMN apellidos      VARCHAR(60)  NULL;
GO
ALTER TABLE cliente ALTER COLUMN nombre         VARCHAR(80)  NULL;
GO

-- 2. Columnas nuevas
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='cliente' AND COLUMN_NAME='codigo')
    ALTER TABLE cliente ADD codigo VARCHAR(10) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='cliente' AND COLUMN_NAME='rtn')
    ALTER TABLE cliente ADD rtn VARCHAR(14) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='cliente' AND COLUMN_NAME='tipo_persona')
    ALTER TABLE cliente ADD tipo_persona VARCHAR(10) NOT NULL DEFAULT 'Natural';
GO

-- 3. Seed CLIENTE en numeracion
IF NOT EXISTS (SELECT 1 FROM numeracion WHERE tipo = 'CLIENTE')
    INSERT INTO numeracion (tipo, descripcion, siguiente_numero, longitud_numero, estado)
    VALUES ('CLIENTE', 'Código de cliente', 1, 6, 1);
GO

-- 4. spinsertar_cliente — genera código automático
IF OBJECT_ID('spinsertar_cliente','P') IS NOT NULL DROP PROC spinsertar_cliente;
GO
CREATE PROC spinsertar_cliente
    @idcliente        INT           OUTPUT,
    @nombre           VARCHAR(80),
    @apellidos        VARCHAR(60),
    @sexo             VARCHAR(1),
    @fecha_nacimiento DATE,
    @tipo_persona     VARCHAR(10),
    @tipo_documento   VARCHAR(25),
    @num_documento    VARCHAR(14),
    @rtn              VARCHAR(14)   = NULL,
    @direccion        VARCHAR(100)  = NULL,
    @telefono         VARCHAR(15)   = NULL,
    @email            VARCHAR(50)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @codigo VARCHAR(10);
    EXEC spgenerarcodigo 'CLIENTE', @codigo OUTPUT;

    INSERT INTO cliente
        (codigo, nombre, apellidos, sexo, fecha_nacimiento,
         tipo_persona, tipo_documento, num_documento, rtn,
         direccion, telefono, email)
    VALUES
        (@codigo, @nombre, @apellidos, @sexo, @fecha_nacimiento,
         @tipo_persona, @tipo_documento, @num_documento, @rtn,
         @direccion, @telefono, @email);

    SET @idcliente = SCOPE_IDENTITY();
END
GO

-- 5. speditar_cliente
IF OBJECT_ID('speditar_cliente','P') IS NOT NULL DROP PROC speditar_cliente;
GO
CREATE PROC speditar_cliente
    @idcliente        INT,
    @nombre           VARCHAR(80),
    @apellidos        VARCHAR(60),
    @sexo             VARCHAR(1),
    @fecha_nacimiento DATE,
    @tipo_persona     VARCHAR(10),
    @tipo_documento   VARCHAR(25),
    @num_documento    VARCHAR(14),
    @rtn              VARCHAR(14)  = NULL,
    @direccion        VARCHAR(100) = NULL,
    @telefono         VARCHAR(15)  = NULL,
    @email            VARCHAR(50)  = NULL
AS
    UPDATE cliente SET
        nombre           = @nombre,
        apellidos        = @apellidos,
        sexo             = @sexo,
        fecha_nacimiento = @fecha_nacimiento,
        tipo_persona     = @tipo_persona,
        tipo_documento   = @tipo_documento,
        num_documento    = @num_documento,
        rtn              = @rtn,
        direccion        = @direccion,
        telefono         = @telefono,
        email            = @email
    WHERE idcliente = @idcliente
GO

-- 6. spmostrar_cliente
IF OBJECT_ID('spmostrar_cliente','P') IS NOT NULL DROP PROC spmostrar_cliente;
GO
CREATE PROC spmostrar_cliente
AS
    SELECT
        c.idcliente,
        ISNULL(c.codigo, '')        AS codigo,
        c.nombre,
        c.apellidos,
        c.sexo,
        c.fecha_nacimiento,
        ISNULL(c.tipo_persona, 'Natural') AS tipo_persona,
        c.tipo_documento,
        c.num_documento,
        ISNULL(c.rtn, '')           AS rtn,
        ISNULL(c.direccion, '')     AS direccion,
        ISNULL(c.telefono, '')      AS telefono,
        ISNULL(c.email, '')         AS email,
        COUNT(v.idventa)            AS total_compras,
        ISNULL(SUM(v.total), 0)     AS monto_total
    FROM cliente c
    LEFT JOIN venta v ON c.idcliente = v.idcliente AND v.estado = 'ACTIVA'
    GROUP BY c.idcliente, c.codigo, c.nombre, c.apellidos, c.sexo,
             c.fecha_nacimiento, c.tipo_persona, c.tipo_documento,
             c.num_documento, c.rtn, c.direccion, c.telefono, c.email
    ORDER BY c.apellidos, c.nombre
GO

-- 7. speliminar_cliente
IF OBJECT_ID('speliminar_cliente','P') IS NOT NULL DROP PROC speliminar_cliente;
GO
CREATE PROC speliminar_cliente
    @idcliente INT
AS
    DELETE FROM cliente WHERE idcliente = @idcliente
GO

-- Verificacion final
SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'cliente'
ORDER  BY ORDINAL_POSITION;
