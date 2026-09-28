# Organización de scripts SQL

Reorganizado el 2026-07-19 para separar qué scripts son necesarios para reconstruir el esquema de la base de datos desde cero, de los que ya cumplieron su propósito una sola vez.

## `Esquema/`
Scripts que definen tablas, columnas y stored procedures. **Necesarios para reconstruir `dbventas` desde cero, en este orden** (por dependencias entre tablas y por SPs que quedan redefinidos por un script posterior):

1. `SQL_Trabajador.sql` → luego `SQL_Login_Lockout.sql`. `SQL_Trabajador.sql` ya **no** define `splogin` ni `spmostrar_trabajador` (antes los duplicaba sin bloqueo por intentos fallidos, y si se corrían en orden alfabético normal `Login_Lockout` quedaba antes que `Trabajador` y el bloqueo se perdía silenciosamente). Ahora `SQL_Login_Lockout.sql` es la única fuente de verdad para esos dos procedimientos — sigue siendo obligatorio ejecutarlo después de `SQL_Trabajador.sql` (crea columnas sobre la tabla que este último deja lista), pero el orden entre ambos ya no puede romper el control de bloqueo.
2. `SQL_Empresa.sql` → luego `SQL_Empresa_Fix.sql` (quita los campos SAR que se movieron a Numeración).
3. `SQL_Proveedor.sql`
4. `SQL_Cliente_Mejoras.sql`
5. `SQL_Almacen_Mejoras.sql`, `SQL_Estado_Articulo.sql`, `SQL_Precios_Articulo.sql`, `SQL_StockMinimo_Articulo.sql` (cada uno agrega una columna real a `articulo`; solo algunos de sus SPs siguen vigentes — ver nota de cada archivo).
6. `SQL_Numeracion.sql` (versión vigente de `spinsertar_articulo`/`speditar_articulo`, con código autogenerado).
7. **`SQL_Ventas.sql` → luego `SQL_Ventas_Fix.sql`.** Importante: pese a que `SQL_Ventas.sql` dice en su encabezado "SUPERADO, NO EJECUTAR", en realidad contiene los `CREATE TABLE venta`/`CREATE TABLE detalle_venta` originales — `SQL_Ventas_Fix.sql` asume que esas tablas ya existen y solo les agrega columnas (`ALTER TABLE ... ADD`). Si se reconstruye desde cero saltando `SQL_Ventas.sql`, `SQL_Ventas_Fix.sql` falla. Solo las *stored procedures* de `SQL_Ventas.sql` están superadas, no sus `CREATE TABLE`. (Pendiente: corregir ese encabezado para que no sea engañoso.)
8. `SQL_Venta_Fix2.sql`, `SQL_Venta_Fix3.sql` (ajustes de columnas sobre `venta`).
9. `SQL_Numeracion_Alternativa.sql` — agrega la numeración interna sin CAI (tipo `FACTURA_INTERNA`) y el toggle `empresa.usar_numeracion_fiscal`; redefine `spinsertar_venta`/`spmostrar_venta` de `SQL_Ventas_Fix.sql` (que quedan superados, ver banner en cada uno). Requiere `SQL_Numeracion.sql` (paso 6) y `SQL_Venta_Fix3.sql` ya aplicados.
10. `SQL_Venta_Fecha_Fix.sql` — cambia `venta.fecha` de `DATE` a `DATETIME2(0)` (antes se perdía la hora de cada venta) y redefine `spmostrar_venta` una vez más (corrige el filtro `@hasta` para que siga incluyendo todo ese día). Ejecutar después de `SQL_Numeracion_Alternativa.sql`.
11. `SQL_Ingresos_Fix.sql`, `SQL_Ingreso_Procedures_Faltantes.sql`
12. `SQL_Venta_Por_Peso.sql` — agrega `articulo.vendido_por_peso` (venta por libras), amplía `detalle_venta.cantidad` y `detalle_ingreso.stock_inicial/stock_actual` de `INT` a `DECIMAL(10,3)`, y redefine `spinsertar_articulo`/`speditar_articulo` (`SQL_Numeracion.sql`), `spinsertar_detalle_venta`/`spstock_venta` (`SQL_Ventas_Fix.sql`) y `spinsertar_detalle_ingreso` (`SQL_Ingresos_Fix.sql`), que quedan superados (ver banner en cada uno). También documenta por primera vez `spmostrar_articulo`/`spbuscar_articulo_nombre`/`spstock_articulos` (solo existían en la BD real). Ejecutar después de `SQL_Ingresos_Fix.sql`.
13. `SQL_Consultas_Reportes.sql` → `SQL_Consultas_Mejoras.sql`
14. `SQL_Caja.sql`
15. `SQL_Mantenimiento.sql`
16. `SQL_Importacion_Inventario.sql` — soporte de la carga masiva de inventario desde Excel (`Pages/Importacion`). No crea ni redefine ningún stored procedure: la importación reutiliza `spinsertar_articulo`, `spinsertar_ingreso` y `spinsertar_detalle_ingreso` dentro de una sola transacción. Hace tres cosas: amplía `articulo.nombre` de `VARCHAR(50)` a `VARCHAR(70)` (corrige un truncamiento silencioso preexistente — los SPs y el C# ya mandaban 70), siembra el proveedor `INVENTARIO INICIAL` y crea el índice no único `IX_articulo_nombre` para abaratar la detección de duplicados. Ejecutar después de `SQL_Venta_Por_Peso.sql`.

## `OneTimeFixes/`
Ya se aplicaron contra la base real y no aportan nada a una reconstrucción desde cero (el código C# actual ya asume el estado final que estos scripts dejaron). Se conservan solo como registro histórico:

- `SQL_Fix_Login.sql`
- `SQL_Password_Hash.sql`
- `SQL_Fix_QuotedIdentifier.sql`
- `SQL_Proveedor_DropSectorComercial.sql`

## `DatosDemo/`
Scripts para poblar la base con catálogo y ventas de muestra para la presentación (no son parte del esquema). Ejecutar en orden `00` → `01` → `02` → `03` contra una base ya limpia con el esquema completo aplicado.
