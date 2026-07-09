-- Fix login: activar todos los trabajadores existentes
UPDATE trabajador SET estado = 1 WHERE estado IS NULL;
GO

-- Verificar usuario cesar
SELECT idtrabajador, nombre, apellidos, usuario, password, acceso, estado
FROM trabajador
WHERE usuario = 'cesar';
GO
