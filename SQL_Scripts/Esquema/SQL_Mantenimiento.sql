-- =============================================
-- MANTENIMIENTO DEL SISTEMA
-- Ajustes generales de la plataforma (fila unica,
-- igual patron que "empresa") + historial de
-- respaldos de la base de datos.
-- =============================================

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'configuracion_sistema')
CREATE TABLE configuracion_sistema (
    id_configuracion          INT           IDENTITY(1,1) PRIMARY KEY,
    items_por_pagina          INT           NOT NULL DEFAULT 20,
    minutos_expiracion_sesion INT           NOT NULL DEFAULT 480,  -- 8 horas, igual al valor fijo actual de Program.cs
    modo_mantenimiento        BIT           NOT NULL DEFAULT 0,
    ruta_respaldos            NVARCHAR(260) NOT NULL DEFAULT 'C:\RespaldosSIIF',
    max_respaldos_conservar   INT           NOT NULL DEFAULT 10,
    fecha_modificacion        DATETIME      NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM configuracion_sistema)
INSERT INTO configuracion_sistema
    (items_por_pagina, minutos_expiracion_sesion, modo_mantenimiento, ruta_respaldos, max_respaldos_conservar)
VALUES (20, 480, 0, 'C:\RespaldosSIIF', 10);
GO

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'respaldo_historial')
CREATE TABLE respaldo_historial (
    id_respaldo        INT           IDENTITY(1,1) PRIMARY KEY,
    nombre_archivo     NVARCHAR(150) NOT NULL UNIQUE,  -- generado por el sistema, nunca por el cliente
    ruta_completa      NVARCHAR(400) NOT NULL,
    tamano_bytes       BIGINT        NULL,
    fecha_generado     DATETIME      NOT NULL DEFAULT GETDATE(),
    usuario_generador  VARCHAR(100)  NULL,
    exitoso            BIT           NOT NULL DEFAULT 1,
    mensaje_error      NVARCHAR(400) NULL
);
GO

-- =============================================
-- SP: Obtener configuracion (fila unica)
-- =============================================
CREATE OR ALTER PROCEDURE spObtenerConfiguracionSistema
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1
        id_configuracion, items_por_pagina, minutos_expiracion_sesion,
        modo_mantenimiento, ruta_respaldos, max_respaldos_conservar
    FROM configuracion_sistema
    ORDER BY id_configuracion;
END
GO

-- =============================================
-- SP: Editar configuracion (valida rangos razonables)
-- =============================================
CREATE OR ALTER PROCEDURE spEditarConfiguracionSistema
    @items_por_pagina          INT,
    @minutos_expiracion_sesion INT,
    @modo_mantenimiento        BIT,
    @ruta_respaldos            NVARCHAR(260),
    @max_respaldos_conservar   INT
AS
BEGIN
    SET NOCOUNT ON;

    IF @items_por_pagina NOT BETWEEN 5 AND 200
    BEGIN
        RAISERROR('Los items por pagina deben estar entre 5 y 200.', 16, 1);
        RETURN;
    END
    IF @minutos_expiracion_sesion NOT BETWEEN 5 AND 43200
    BEGIN
        RAISERROR('El tiempo de expiracion de sesion debe estar entre 5 minutos y 30 dias.', 16, 1);
        RETURN;
    END
    IF @max_respaldos_conservar NOT BETWEEN 1 AND 100
    BEGIN
        RAISERROR('La cantidad de respaldos a conservar debe estar entre 1 y 100.', 16, 1);
        RETURN;
    END
    IF LEN(LTRIM(RTRIM(@ruta_respaldos))) = 0
    BEGIN
        RAISERROR('La ruta de la carpeta de respaldos es obligatoria.', 16, 1);
        RETURN;
    END

    -- NOCOUNT OFF solo para esta sentencia: asi ExecuteNonQuery() en el
    -- cliente recibe el conteo real de filas (1) en vez de -1, que es lo
    -- que devuelve SqlClient cuando NOCOUNT esta ON durante todo el SP.
    SET NOCOUNT OFF;
    UPDATE TOP (1) configuracion_sistema SET
        items_por_pagina          = @items_por_pagina,
        minutos_expiracion_sesion = @minutos_expiracion_sesion,
        modo_mantenimiento        = @modo_mantenimiento,
        ruta_respaldos            = @ruta_respaldos,
        max_respaldos_conservar   = @max_respaldos_conservar,
        fecha_modificacion        = GETDATE();
END
GO

-- =============================================
-- SP: Respaldo de base de datos
-- CHECKSUM detecta corrupcion de pagina durante el
-- propio backup. INIT sobreescribe el archivo de
-- destino si ya existiera (no aplica en la practica
-- porque el nombre de archivo incluye timestamp).
-- =============================================
CREATE OR ALTER PROCEDURE spRespaldarBaseDatos
    @ruta_destino NVARCHAR(400)
AS
BEGIN
    SET NOCOUNT ON;
    BACKUP DATABASE dbventas
    TO DISK = @ruta_destino
    WITH CHECKSUM, INIT, STATS = 10;
END
GO

-- =============================================
-- SP: Registrar resultado de un respaldo en el historial
-- =============================================
CREATE OR ALTER PROCEDURE spRegistrarRespaldo
    @nombre_archivo    NVARCHAR(150),
    @ruta_completa     NVARCHAR(400),
    @tamano_bytes      BIGINT        = NULL,
    @usuario_generador VARCHAR(100)  = NULL,
    @exitoso           BIT           = 1,
    @mensaje_error     NVARCHAR(400) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO respaldo_historial
        (nombre_archivo, ruta_completa, tamano_bytes, usuario_generador, exitoso, mensaje_error)
    VALUES
        (@nombre_archivo, @ruta_completa, @tamano_bytes, @usuario_generador, @exitoso, @mensaje_error);
END
GO

-- =============================================
-- SP: Listar historial de respaldos (mas reciente primero)
-- =============================================
CREATE OR ALTER PROCEDURE spListarRespaldos
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_respaldo, nombre_archivo, ruta_completa, tamano_bytes,
           fecha_generado, usuario_generador, exitoso, mensaje_error
    FROM   respaldo_historial
    ORDER  BY fecha_generado DESC;
END
GO

-- =============================================
-- SP: Obtener un respaldo puntual por id (para la descarga;
-- el cliente nunca envia ruta/nombre, solo este id)
-- =============================================
CREATE OR ALTER PROCEDURE spObtenerRespaldoPorId
    @id_respaldo INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_respaldo, nombre_archivo, ruta_completa, exitoso
    FROM   respaldo_historial
    WHERE  id_respaldo = @id_respaldo;
END
GO

-- =============================================
-- SP: Eliminar un registro de historial (usado por la
-- politica de retencion en CapaDatos)
-- =============================================
CREATE OR ALTER PROCEDURE spEliminarRespaldoHistorial
    @id_respaldo INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM respaldo_historial WHERE id_respaldo = @id_respaldo;
END
GO
