-- ============================================================
-- SQL_Trabajador.sql
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- 0. Agregar fecha_nacimiento si no existe
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='trabajador' AND COLUMN_NAME='fecha_nacimiento')
    ALTER TABLE trabajador ADD fecha_nacimiento DATE NULL;
GO

-- 1. Ampliar columnas existentes
ALTER TABLE trabajador ALTER COLUMN nombre           VARCHAR(60)  NOT NULL;
GO
ALTER TABLE trabajador ALTER COLUMN apellidos        VARCHAR(60)  NOT NULL;
GO
ALTER TABLE trabajador ALTER COLUMN num_documento    VARCHAR(20)  NULL;
GO
ALTER TABLE trabajador ALTER COLUMN telefono         VARCHAR(15)  NULL;
GO
ALTER TABLE trabajador ALTER COLUMN email            VARCHAR(50)  NULL;
GO
ALTER TABLE trabajador ALTER COLUMN direccion        VARCHAR(150) NULL;
GO
ALTER TABLE trabajador ALTER COLUMN acceso           VARCHAR(20)  NOT NULL;
GO
ALTER TABLE trabajador ALTER COLUMN usuario          VARCHAR(30)  NOT NULL;
GO
ALTER TABLE trabajador ALTER COLUMN password         VARCHAR(100) NOT NULL;
GO

-- 2. Columna estado (activo/inactivo)
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='trabajador' AND COLUMN_NAME='estado')
    ALTER TABLE trabajador ADD estado BIT NOT NULL DEFAULT 1;
GO

-- 3. splogin — verifica credenciales y devuelve datos del trabajador
IF OBJECT_ID('splogin','P') IS NOT NULL DROP PROC splogin;
GO
CREATE PROC splogin
    @usuario  VARCHAR(30),
    @password VARCHAR(100)
AS
    SELECT
        t.idtrabajador  AS UsuarioID,
        t.nombre        AS Nombre,
        t.apellidos     AS Apellidos,
        t.acceso        AS Rol
    FROM trabajador t
    WHERE t.usuario  = @usuario
      AND t.password = @password
      AND t.estado   = 1          -- solo trabajadores activos pueden ingresar
GO

-- 4. spinsertar_trabajador
IF OBJECT_ID('spinsertar_trabajador','P') IS NOT NULL DROP PROC spinsertar_trabajador;
GO
CREATE PROC spinsertar_trabajador
    @idtrabajador     INT           OUTPUT,
    @nombre           VARCHAR(60),
    @apellidos        VARCHAR(60),
    @sexo             VARCHAR(1),
    @fecha_nacimiento DATE,
    @num_documento    VARCHAR(20)   = NULL,
    @direccion        VARCHAR(150)  = NULL,
    @telefono         VARCHAR(15)   = NULL,
    @email            VARCHAR(50)   = NULL,
    @acceso           VARCHAR(20),
    @usuario          VARCHAR(30),
    @password         VARCHAR(100),
    @estado           BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    -- Validar que el nombre de usuario no exista
    IF EXISTS (SELECT 1 FROM trabajador WHERE usuario = @usuario)
    BEGIN
        RAISERROR('El nombre de usuario ya está en uso.', 16, 1);
        RETURN;
    END

    INSERT INTO trabajador
        (nombre, apellidos, sexo, fecha_nacimiento, num_documento,
         direccion, telefono, email, acceso, usuario, password, estado)
    VALUES
        (@nombre, @apellidos, @sexo, @fecha_nacimiento, @num_documento,
         @direccion, @telefono, @email, @acceso, @usuario, @password, @estado);

    SET @idtrabajador = SCOPE_IDENTITY();
END
GO

-- 5. speditar_trabajador — password opcional (si viene vacío no se actualiza)
IF OBJECT_ID('speditar_trabajador','P') IS NOT NULL DROP PROC speditar_trabajador;
GO
CREATE PROC speditar_trabajador
    @idtrabajador     INT,
    @nombre           VARCHAR(60),
    @apellidos        VARCHAR(60),
    @sexo             VARCHAR(1),
    @fecha_nacimiento DATE,
    @num_documento    VARCHAR(20)   = NULL,
    @direccion        VARCHAR(150)  = NULL,
    @telefono         VARCHAR(15)   = NULL,
    @email            VARCHAR(50)   = NULL,
    @acceso           VARCHAR(20),
    @usuario          VARCHAR(30),
    @password         VARCHAR(100)  = NULL,   -- NULL = no cambiar contraseña
    @estado           BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    -- Validar usuario único (excluyendo el mismo trabajador)
    IF EXISTS (SELECT 1 FROM trabajador WHERE usuario = @usuario AND idtrabajador <> @idtrabajador)
    BEGIN
        RAISERROR('El nombre de usuario ya está en uso por otro trabajador.', 16, 1);
        RETURN;
    END

    UPDATE trabajador SET
        nombre           = @nombre,
        apellidos        = @apellidos,
        sexo             = @sexo,
        fecha_nacimiento = @fecha_nacimiento,
        num_documento    = @num_documento,
        direccion        = @direccion,
        telefono         = @telefono,
        email            = @email,
        acceso           = @acceso,
        usuario          = @usuario,
        password         = CASE WHEN @password IS NULL OR @password = '' THEN password ELSE @password END,
        estado           = @estado
    WHERE idtrabajador = @idtrabajador
END
GO

-- 6. speliminar_trabajador
IF OBJECT_ID('speliminar_trabajador','P') IS NOT NULL DROP PROC speliminar_trabajador;
GO
CREATE PROC speliminar_trabajador
    @idtrabajador INT
AS
    DELETE FROM trabajador WHERE idtrabajador = @idtrabajador
GO

-- 7. spmostrar_trabajador
IF OBJECT_ID('spmostrar_trabajador','P') IS NOT NULL DROP PROC spmostrar_trabajador;
GO
CREATE PROC spmostrar_trabajador
AS
    SELECT
        idtrabajador,
        nombre,
        apellidos,
        ISNULL(sexo, '')           AS sexo,
        fecha_nacimiento,
        ISNULL(num_documento, '')  AS num_documento,
        ISNULL(direccion, '')      AS direccion,
        ISNULL(telefono, '')       AS telefono,
        ISNULL(email, '')          AS email,
        acceso,
        usuario,
        ISNULL(estado, 1)          AS estado
    FROM trabajador
    ORDER BY apellidos, nombre
GO

-- Verificación
SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'trabajador'
ORDER  BY ORDINAL_POSITION;
