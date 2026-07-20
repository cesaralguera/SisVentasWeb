-- =============================================
-- SQL_Seed_00_Cleanup.sql
-- Script de UNA SOLA VEZ para preparar la BD de demo de la
-- presentacion: borra catalogo y transacciones de PRUEBA
-- (nunca datos reales del negocio) en orden seguro por FK.
-- NO toca: trabajador (cuentas reales), empresa, numeracion,
-- configuracion_sistema, respaldo_historial, caja_punto.
-- Ejecutar solo con respaldo previo confirmado.
-- =============================================
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DELETE FROM detalle_venta;
DELETE FROM caja_movimiento;
DELETE FROM venta;
DELETE FROM detalle_ingreso;
DELETE FROM ingreso;
DELETE FROM caja;
DELETE FROM articulo;
DELETE FROM cliente;
DELETE FROM proveedor;
DELETE FROM categoria;
DELETE FROM presentacion;

-- Cuentas de prueba QA creadas para la ronda de testing anterior,
-- ya sin ninguna referencia (sus ventas/ingresos/cajas se acaban
-- de borrar arriba) -- se eliminan para no mostrarlas en Trabajadores
-- durante la presentacion.
DELETE FROM trabajador WHERE usuario IN ('QA_ADMIN_TEST','QA_CAJERO_TEST');

PRINT '=== Verificacion post-limpieza (todo debe ser 0) ===';
SELECT
    (SELECT COUNT(*) FROM detalle_venta)   AS detalle_venta,
    (SELECT COUNT(*) FROM venta)           AS venta,
    (SELECT COUNT(*) FROM detalle_ingreso) AS detalle_ingreso,
    (SELECT COUNT(*) FROM ingreso)         AS ingreso,
    (SELECT COUNT(*) FROM caja)            AS caja,
    (SELECT COUNT(*) FROM articulo)        AS articulo,
    (SELECT COUNT(*) FROM cliente)         AS cliente,
    (SELECT COUNT(*) FROM proveedor)       AS proveedor,
    (SELECT COUNT(*) FROM categoria)       AS categoria,
    (SELECT COUNT(*) FROM presentacion)    AS presentacion;

PRINT '=== Trabajadores restantes (deben ser solo las cuentas reales) ===';
SELECT idtrabajador, usuario, acceso FROM trabajador;
