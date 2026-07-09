-- Ampliar columnas de longitud insuficiente en tabla venta
ALTER TABLE venta ALTER COLUMN correlativo      VARCHAR(20) NULL;
GO
ALTER TABLE venta ALTER COLUMN serie            VARCHAR(10) NULL;
GO
ALTER TABLE venta ALTER COLUMN tipo_comprobante VARCHAR(20) NULL;
GO

-- Ajustar longitud_numero a 8 (formato 00000001) si está en 7
UPDATE numeracion
SET    longitud_numero = 8
WHERE  tipo = 'FACTURA' AND longitud_numero < 8;
GO

-- Verificar
SELECT tipo, siguiente_numero, longitud_numero FROM numeracion WHERE tipo = 'FACTURA';
SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'venta'
  AND  COLUMN_NAME IN ('correlativo','serie','tipo_comprobante','numero_factura');
