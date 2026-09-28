-- SQL_Login_Lockout.sql
-- Control de bloqueo de usuario por intentos fallidos
-- Ejecutar en SSMS contra dbventas

-- =============================================
-- 1. Columnas de control en trabajador
-- =============================================
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='trabajador' AND COLUMN_NAME='intentos_fallidos')
    ALTER TABLE trabajador ADD intentos_fallidos INT NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='trabajador' AND COLUMN_NAME='bloqueado')
    ALTER TABLE trabajador ADD bloqueado BIT NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='trabajador' AND COLUMN_NAME='fecha_bloqueo')
    ALTER TABLE trabajador ADD fecha_bloqueo DATETIME NULL;
GO

-- =============================================
-- 2. splogin con control de bloqueo
--    Max intentos: 3. Auto-desbloqueo: 5 minutos.
--    Única definición de splogin/spmostrar_trabajador en el esquema
--    (SQL_Trabajador.sql ya no las redefine, ver su comentario).
-- =============================================
IF OBJECT_ID('splogin','P') IS NOT NULL DROP PROC splogin;
GO
CREATE PROC splogin
    @usuario  VARCHAR(30),
    @password VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @max_intentos INT = 3;
    DECLARE @minutos_bloqueo INT = 5;

    DECLARE @idtrabajador   INT;
    DECLARE @bloqueado      BIT;
    DECLARE @fecha_bloqueo  DATETIME;
    DECLARE @intentos       INT;
    DECLARE @pass_db        VARCHAR(100);
    DECLARE @estado         BIT;

    -- Buscar al usuario (sin importar si esta bloqueado)
    SELECT
        @idtrabajador  = idtrabajador,
        @bloqueado     = bloqueado,
        @fecha_bloqueo = fecha_bloqueo,
        @intentos      = intentos_fallidos,
        @pass_db       = password,
        @estado        = estado
    FROM trabajador
    WHERE usuario = @usuario;

    -- Usuario no existe
    IF @idtrabajador IS NULL
    BEGIN
        SELECT 'CREDENCIALES' AS Resultado, NULL AS UsuarioID, NULL AS Nombre,
               NULL AS Apellidos, NULL AS Rol, NULL AS intentos_restantes;
        RETURN;
    END

    -- Cuenta desactivada
    IF @estado = 0
    BEGIN
        SELECT 'DESACTIVADO' AS Resultado, NULL AS UsuarioID, NULL AS Nombre,
               NULL AS Apellidos, NULL AS Rol, NULL AS intentos_restantes;
        RETURN;
    END

    -- Verificar auto-desbloqueo por tiempo
    IF @bloqueado = 1
    BEGIN
        IF DATEADD(MINUTE, @minutos_bloqueo, @fecha_bloqueo) <= GETDATE()
        BEGIN
            -- Se cumple el tiempo, desbloquear automaticamente
            UPDATE trabajador SET bloqueado = 0, intentos_fallidos = 0, fecha_bloqueo = NULL
            WHERE idtrabajador = @idtrabajador;
            SET @bloqueado = 0;
            SET @intentos  = 0;
        END
        ELSE
        BEGIN
            -- Sigue bloqueado, calcular segundos restantes
            DECLARE @segundos_restantes INT =
                DATEDIFF(SECOND, GETDATE(), DATEADD(MINUTE, @minutos_bloqueo, @fecha_bloqueo));
            SELECT 'BLOQUEADO' AS Resultado, NULL AS UsuarioID, NULL AS Nombre,
                   NULL AS Apellidos, NULL AS Rol,
                   @segundos_restantes AS intentos_restantes;
            RETURN;
        END
    END

    -- Verificar credenciales
    IF @pass_db = @password
    BEGIN
        -- Login exitoso: resetear intentos
        UPDATE trabajador SET intentos_fallidos = 0, bloqueado = 0, fecha_bloqueo = NULL
        WHERE idtrabajador = @idtrabajador;

        SELECT 'OK' AS Resultado,
               t.idtrabajador AS UsuarioID,
               t.nombre       AS Nombre,
               t.apellidos    AS Apellidos,
               t.acceso       AS Rol,
               0              AS intentos_restantes
        FROM trabajador t
        WHERE t.idtrabajador = @idtrabajador;
    END
    ELSE
    BEGIN
        -- Credenciales incorrectas: incrementar intentos
        SET @intentos = @intentos + 1;

        IF @intentos >= @max_intentos
        BEGIN
            UPDATE trabajador SET
                intentos_fallidos = @intentos,
                bloqueado         = 1,
                fecha_bloqueo     = GETDATE()
            WHERE idtrabajador = @idtrabajador;

            SELECT 'BLOQUEADO' AS Resultado, NULL AS UsuarioID, NULL AS Nombre,
                   NULL AS Apellidos, NULL AS Rol,
                   60 AS intentos_restantes;
        END
        ELSE
        BEGIN
            UPDATE trabajador SET intentos_fallidos = @intentos
            WHERE idtrabajador = @idtrabajador;

            DECLARE @restantes INT = @max_intentos - @intentos;
            SELECT 'CREDENCIALES' AS Resultado, NULL AS UsuarioID, NULL AS Nombre,
                   NULL AS Apellidos, NULL AS Rol,
                   @restantes AS intentos_restantes;
        END
    END
END
GO

-- =============================================
-- 3. spdesbloquear_trabajador (admin)
-- =============================================
IF OBJECT_ID('spdesbloquear_trabajador','P') IS NOT NULL DROP PROC spdesbloquear_trabajador;
GO
CREATE PROC spdesbloquear_trabajador
    @idtrabajador INT
AS
BEGIN
    UPDATE trabajador SET
        bloqueado         = 0,
        intentos_fallidos = 0,
        fecha_bloqueo     = NULL
    WHERE idtrabajador = @idtrabajador;
END
GO

-- =============================================
-- 4. spmostrar_trabajador — incluir estado de bloqueo
-- =============================================
IF OBJECT_ID('spmostrar_trabajador','P') IS NOT NULL DROP PROC spmostrar_trabajador;
GO
CREATE PROC spmostrar_trabajador
AS
    SELECT
        idtrabajador,
        nombre,
        apellidos,
        sexo,
        fecha_nac   AS fecha_nacimiento,
        num_documento,
        direccion,
        telefono,
        email,
        acceso,
        usuario,
        estado,
        bloqueado,
        intentos_fallidos,
        fecha_bloqueo
    FROM trabajador
    ORDER BY nombre;
GO
