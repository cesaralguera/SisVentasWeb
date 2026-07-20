-- ============================================================
-- SQL_Empresa_Fix.sql
-- Recrea spInsertarEmpresa y spEditarEmpresa sin los campos
-- SAR (cai, rango_desde, rango_hasta, fecha_limite_emision).
-- Esos datos se gestionan en el módulo de Numeraciones.
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- ── spInsertarEmpresa ────────────────────────────────────────
IF OBJECT_ID('spInsertarEmpresa','P') IS NOT NULL DROP PROC spInsertarEmpresa;
GO
CREATE PROC [dbo].[spInsertarEmpresa]
    @razon_social     VARCHAR(150),
    @nombre_comercial VARCHAR(100),
    @rtn              VARCHAR(14),
    @direccion        VARCHAR(200),
    @telefono         VARCHAR(20),
    @email            VARCHAR(100),
    @sitio_web        VARCHAR(100),
    @regimen_fiscal   VARCHAR(20),
    @isv              DECIMAL(5,2),
    @logo             IMAGE
AS
    -- Solo permite UNA empresa
    IF NOT EXISTS (SELECT 1 FROM empresa)
        INSERT INTO empresa
            (razon_social, nombre_comercial, rtn,
             direccion, telefono, email, sitio_web,
             regimen_fiscal, isv, logo)
        VALUES
            (@razon_social, @nombre_comercial, @rtn,
             @direccion, @telefono, @email, @sitio_web,
             @regimen_fiscal, @isv, @logo)
GO

-- ── spEditarEmpresa ──────────────────────────────────────────
IF OBJECT_ID('spEditarEmpresa','P') IS NOT NULL DROP PROC spEditarEmpresa;
GO
CREATE PROC [dbo].[spEditarEmpresa]
    @idempresa        INT,
    @razon_social     VARCHAR(150),
    @nombre_comercial VARCHAR(100),
    @rtn              VARCHAR(14),
    @direccion        VARCHAR(200),
    @telefono         VARCHAR(20),
    @email            VARCHAR(100),
    @sitio_web        VARCHAR(100),
    @regimen_fiscal   VARCHAR(20),
    @isv              DECIMAL(5,2),
    @logo             IMAGE
AS
    UPDATE empresa SET
        razon_social     = @razon_social,
        nombre_comercial = @nombre_comercial,
        rtn              = @rtn,
        direccion        = @direccion,
        telefono         = @telefono,
        email            = @email,
        sitio_web        = @sitio_web,
        regimen_fiscal   = @regimen_fiscal,
        isv              = @isv,
        -- Solo actualiza el logo si se subió uno nuevo
        logo             = CASE WHEN @logo IS NULL THEN logo ELSE @logo END
    WHERE idempresa = @idempresa
GO

-- ── Verificación ─────────────────────────────────────────────
SELECT name, modify_date FROM sys.objects
WHERE name IN ('spInsertarEmpresa','spEditarEmpresa')
ORDER BY name;
