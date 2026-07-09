-- ================================================================
-- SQL_Password_Hash.sql
-- EJECUTAR EN SSMS ANTES DE REINICIAR LA APP.
--
-- Convierte contraseñas en texto plano a SHA-256 hex uppercase
-- (64 chars) — mismo resultado que C# SHA256.HashData(UTF8(pwd)).
--
-- Para ASCII puro (a-z, A-Z, 0-9, simbolos basicos) el hash de
-- SQL Server HASHBYTES('SHA2_256', CONVERT(VARBINARY,...)) es
-- identico al hash de C# UTF-8.
-- ================================================================

-- 1. Ver estado actual
SELECT idtrabajador, nombre, usuario,
       LEN(password) AS largo,
       CASE WHEN LEN(RTRIM(password)) = 64
                 AND RTRIM(password) NOT LIKE '%[^0-9A-Fa-f]%' COLLATE Latin1_General_BIN
            THEN 'YA HASHEADO'
            ELSE 'TEXTO PLANO  <-- se actualizara'
       END AS estado
FROM trabajador
ORDER BY idtrabajador;
GO

-- 2. Hashear las que aun esten en texto plano
UPDATE trabajador
SET    password = UPPER(CONVERT(VARCHAR(128),
                    HASHBYTES('SHA2_256', CONVERT(VARBINARY(100), RTRIM(LTRIM(password)))),
                 2))
WHERE  LEN(RTRIM(LTRIM(password))) <> 64
    OR RTRIM(password) LIKE '%[^0-9A-Fa-f]%' COLLATE Latin1_General_BIN;
GO

-- 3. Desbloquear TODAS las cuentas (por si quedaron bloqueadas
--    durante los intentos fallidos del cambio de hash)
UPDATE trabajador
SET    bloqueado         = 0,
       intentos_fallidos = 0,
       fecha_bloqueo     = NULL;
GO

-- 4. Confirmar resultado final
SELECT idtrabajador, nombre, usuario,
       LEN(password) AS largo_hash,
       acceso,
       estado,
       bloqueado,
       intentos_fallidos
FROM trabajador
ORDER BY idtrabajador;
GO

PRINT '✓ Migracion completada. Puede reiniciar la aplicacion y hacer login.';
GO
