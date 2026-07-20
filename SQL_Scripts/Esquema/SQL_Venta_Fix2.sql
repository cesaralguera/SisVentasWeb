-- Permite NULL en idcliente (venta a Consumidor Final sin cliente registrado)
ALTER TABLE venta ALTER COLUMN idcliente INT NULL;
GO

-- Verificar
SELECT COLUMN_NAME, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'venta' AND COLUMN_NAME = 'idcliente';
