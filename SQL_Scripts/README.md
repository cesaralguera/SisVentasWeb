# Organización de scripts SQL

Reorganizado el 2026-07-19 para separar qué scripts son necesarios para reconstruir el esquema de la base de datos desde cero, de los que ya cumplieron su propósito una sola vez.

## `Esquema/`
Scripts que definen tablas, columnas y stored procedures. **Necesarios para reconstruir `dbventas` desde cero, en este orden** (por dependencias entre tablas y por SPs que quedan redefinidos por un script posterior):

1. `SQL_Trabajador.sql` → luego `SQL_Login_Lockout.sql` (este último redefine `splogin`/`spmostrar_trabajador` con bloqueo por intentos fallidos — si se corren en orden alfabético normal, `Login_Lockout` queda **antes** que `Trabajador` y el bloqueo se pierde).
2. `SQL_Empresa.sql` → luego `SQL_Empresa_Fix.sql` (quita los campos SAR que se movieron a Numeración).
3. `SQL_Proveedor.sql`
4. `SQL_Cliente_Mejoras.sql`
5. `SQL_Almacen_Mejoras.sql`, `SQL_Estado_Articulo.sql`, `SQL_Precios_Articulo.sql`, `SQL_StockMinimo_Articulo.sql` (cada uno agrega una columna real a `articulo`; solo algunos de sus SPs siguen vigentes — ver nota de cada archivo).
6. `SQL_Numeracion.sql` (versión vigente de `spinsertar_articulo`/`speditar_articulo`, con código autogenerado).
7. **`SQL_Ventas.sql` → luego `SQL_Ventas_Fix.sql`.** Importante: pese a que `SQL_Ventas.sql` dice en su encabezado "SUPERADO, NO EJECUTAR", en realidad contiene los `CREATE TABLE venta`/`CREATE TABLE detalle_venta` originales — `SQL_Ventas_Fix.sql` asume que esas tablas ya existen y solo les agrega columnas (`ALTER TABLE ... ADD`). Si se reconstruye desde cero saltando `SQL_Ventas.sql`, `SQL_Ventas_Fix.sql` falla. Solo las *stored procedures* de `SQL_Ventas.sql` están superadas, no sus `CREATE TABLE`. (Pendiente: corregir ese encabezado para que no sea engañoso.)
8. `SQL_Venta_Fix2.sql`, `SQL_Venta_Fix3.sql` (ajustes de columnas sobre `venta`).
9. `SQL_Ingresos_Fix.sql`, `SQL_Ingreso_Procedures_Faltantes.sql`
10. `SQL_Consultas_Reportes.sql` → `SQL_Consultas_Mejoras.sql`
11. `SQL_Caja.sql`
12. `SQL_Mantenimiento.sql`

## `OneTimeFixes/`
Ya se aplicaron contra la base real y no aportan nada a una reconstrucción desde cero (el código C# actual ya asume el estado final que estos scripts dejaron). Se conservan solo como registro histórico:

- `SQL_Fix_Login.sql`
- `SQL_Password_Hash.sql`
- `SQL_Fix_QuotedIdentifier.sql`
- `SQL_Proveedor_DropSectorComercial.sql`

## `DatosDemo/`
Scripts para poblar la base con catálogo y ventas de muestra para la presentación (no son parte del esquema). Ejecutar en orden `00` → `01` → `02` → `03` contra una base ya limpia con el esquema completo aplicado.
