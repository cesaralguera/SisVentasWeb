USE [dbventas]
GO

-- =============================================
-- Tabla: empresa (solo un registro)
-- =============================================
CREATE TABLE [dbo].[empresa](
    [idempresa]           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [razon_social]        VARCHAR(150) NOT NULL,
    [nombre_comercial]    VARCHAR(100) NULL,
    [rtn]                 VARCHAR(14)  NOT NULL,
    [cai]                 VARCHAR(50)  NULL,
    [rango_desde]         VARCHAR(20)  NULL,
    [rango_hasta]         VARCHAR(20)  NULL,
    [fecha_limite_emision]DATE         NULL,
    [direccion]           VARCHAR(200) NOT NULL,
    [telefono]            VARCHAR(20)  NULL,
    [email]               VARCHAR(100) NULL,
    [sitio_web]           VARCHAR(100) NULL,
    [regimen_fiscal]      VARCHAR(20)  NULL,  -- 'Formal' o 'Simplificado'
    [isv]                 DECIMAL(5,2) NOT NULL DEFAULT(15.00),
    [logo]                IMAGE        NULL,
    [fecha_registro]      DATETIME     NOT NULL DEFAULT(GETDATE())
)
GO

-- =============================================
-- Tabla: empresa_socio
-- =============================================
CREATE TABLE [dbo].[empresa_socio](
    [idsocio]       INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [idempresa]     INT NOT NULL REFERENCES empresa(idempresa),
    [nombre]        VARCHAR(100) NOT NULL,
    [rtn_personal]  VARCHAR(14)  NULL,
    [cargo]         VARCHAR(50)  NOT NULL,  -- Gerente, Propietario, Socio
    [participacion] DECIMAL(5,2) NULL,      -- % participacion
    [activo]        BIT          NOT NULL DEFAULT(1)
)
GO

-- =============================================
-- SP: obtener empresa
-- =============================================
CREATE PROC [dbo].[spObtenerEmpresa]
AS
    SELECT TOP 1 * FROM empresa ORDER BY idempresa
GO

-- =============================================
-- SP: insertar empresa
-- =============================================
CREATE PROC [dbo].[spInsertarEmpresa]
    @razon_social         VARCHAR(150),
    @nombre_comercial     VARCHAR(100),
    @rtn                  VARCHAR(14),
    @cai                  VARCHAR(50),
    @rango_desde          VARCHAR(20),
    @rango_hasta          VARCHAR(20),
    @fecha_limite_emision DATE,
    @direccion            VARCHAR(200),
    @telefono             VARCHAR(20),
    @email                VARCHAR(100),
    @sitio_web            VARCHAR(100),
    @regimen_fiscal       VARCHAR(20),
    @isv                  DECIMAL(5,2),
    @logo                 IMAGE
AS
    -- Solo permite UNA empresa
    IF NOT EXISTS (SELECT 1 FROM empresa)
    BEGIN
        INSERT INTO empresa (razon_social, nombre_comercial, rtn, cai,
            rango_desde, rango_hasta, fecha_limite_emision, direccion,
            telefono, email, sitio_web, regimen_fiscal, isv, logo)
        VALUES (@razon_social, @nombre_comercial, @rtn, @cai,
            @rango_desde, @rango_hasta, @fecha_limite_emision, @direccion,
            @telefono, @email, @sitio_web, @regimen_fiscal, @isv, @logo)
    END
GO

-- =============================================
-- SP: editar empresa
-- =============================================
CREATE PROC [dbo].[spEditarEmpresa]
    @idempresa            INT,
    @razon_social         VARCHAR(150),
    @nombre_comercial     VARCHAR(100),
    @rtn                  VARCHAR(14),
    @cai                  VARCHAR(50),
    @rango_desde          VARCHAR(20),
    @rango_hasta          VARCHAR(20),
    @fecha_limite_emision DATE,
    @direccion            VARCHAR(200),
    @telefono             VARCHAR(20),
    @email                VARCHAR(100),
    @sitio_web            VARCHAR(100),
    @regimen_fiscal       VARCHAR(20),
    @isv                  DECIMAL(5,2),
    @logo                 IMAGE
AS
    UPDATE empresa SET
        razon_social         = @razon_social,
        nombre_comercial     = @nombre_comercial,
        rtn                  = @rtn,
        cai                  = @cai,
        rango_desde          = @rango_desde,
        rango_hasta          = @rango_hasta,
        fecha_limite_emision = @fecha_limite_emision,
        direccion            = @direccion,
        telefono             = @telefono,
        email                = @email,
        sitio_web            = @sitio_web,
        regimen_fiscal       = @regimen_fiscal,
        isv                  = @isv,
        logo                 = CASE WHEN @logo IS NULL THEN logo ELSE @logo END
    WHERE idempresa = @idempresa
GO

-- =============================================
-- SP: socios
-- =============================================
CREATE PROC [dbo].[spMostrarSocios]
    @idempresa INT
AS
    SELECT * FROM empresa_socio
    WHERE idempresa = @idempresa AND activo = 1
    ORDER BY idsocio
GO

CREATE PROC [dbo].[spInsertarSocio]
    @idempresa     INT,
    @nombre        VARCHAR(100),
    @rtn_personal  VARCHAR(14),
    @cargo         VARCHAR(50),
    @participacion DECIMAL(5,2)
AS
    INSERT INTO empresa_socio (idempresa, nombre, rtn_personal, cargo, participacion)
    VALUES (@idempresa, @nombre, @rtn_personal, @cargo, @participacion)
GO

CREATE PROC [dbo].[spEliminarSocio]
    @idsocio INT
AS
    UPDATE empresa_socio SET activo = 0 WHERE idsocio = @idsocio
GO
