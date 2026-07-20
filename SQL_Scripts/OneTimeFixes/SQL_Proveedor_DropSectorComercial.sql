-- =============================================
-- Elimina la columna huerfana proveedor.sector_comercial:
-- existia NOT NULL sin default en la BD real, pero nunca
-- estuvo referenciada en ningun script SQL, clase C# ni
-- formulario del repo (cambio manual aislado, nunca
-- conectado a la app). Rompia toda alta de proveedor con
-- "Cannot insert the value NULL into column 'sector_comercial'".
-- =============================================
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_NAME = 'proveedor' AND COLUMN_NAME = 'sector_comercial')
    ALTER TABLE proveedor DROP COLUMN sector_comercial;
GO
