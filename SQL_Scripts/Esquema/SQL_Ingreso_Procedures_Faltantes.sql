-- ================================================================
-- SQL_Ingreso_Procedures_Faltantes.sql
-- Documenta 4 stored procedures que hoy solo existen en la base de
-- datos real (creados manualmente en SSMS) y no tenian ningun
-- CREATE/ALTER PROCEDURE en el repositorio. Se reconstruyen aqui,
-- inferidos de los parametros/columnas que consume el codigo C#
-- vigente (CapaDatos\DIngreso.cs, CapaDatos\DCliente.cs), para que
-- el esquema se pueda recrear desde cero.
--
-- ADVERTENCIA: es una inferencia razonada, no una lectura directa
-- del SP real en la base de datos de produccion. Antes de ejecutar
-- este script contra esa base, comparar contra sp_helptext de los
-- 4 SPs existentes para confirmar que coincide exactamente.
--
-- Ejecutar completo en SSMS contra dbventas (despues de SQL_Ventas_Fix.sql,
-- SQL_Ingresos_Fix.sql, SQL_Cliente_Mejoras.sql y SQL_Proveedor.sql).
-- ================================================================

-- ─────────────────────────────────────────────
-- 1. spinsertar_ingreso
--    Usado por CapaDatos\DIngreso.cs -> Insertar()
-- ─────────────────────────────────────────────
CREATE OR ALTER PROCEDURE spinsertar_ingreso
    @idingreso        INT           OUTPUT,
    @idtrabajador     INT,
    @idproveedor      INT,
    @fecha            DATE,
    @tipo_comprobante VARCHAR(20),
    @serie            VARCHAR(4),
    @correlativo      VARCHAR(7),
    @igv              DECIMAL(4,2),
    @estado           VARCHAR(7)    = 'Activo'
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO ingreso
        (idtrabajador, idproveedor, fecha, tipo_comprobante, serie, correlativo, igv, estado)
    VALUES
        (@idtrabajador, @idproveedor, @fecha, @tipo_comprobante, @serie, @correlativo, @igv, @estado);

    SET @idingreso = SCOPE_IDENTITY();
END
GO

-- ─────────────────────────────────────────────
-- 2. spmostrar_ingreso
--    Usado por CapaDatos\DIngreso.cs -> Mostrar()
--    Mismas columnas que spconsulta_ingresos_periodo (sin filtro de fecha)
-- ─────────────────────────────────────────────
CREATE OR ALTER PROCEDURE spmostrar_ingreso
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        i.idingreso,
        ISNULL(p.razon_social, 'Sin proveedor')             AS Proveedor,
        ISNULL(t.nombre + ' ' + t.apellidos, '')            AS Trabajador,
        i.fecha,
        i.tipo_comprobante,
        i.serie,
        i.correlativo,
        i.igv                                                AS Impuesto,
        ISNULL(SUM(di.precio_compra * di.stock_inicial), 0) AS Total,
        i.estado
    FROM ingreso i
    LEFT JOIN proveedor       p  ON p.idproveedor  = i.idproveedor
    LEFT JOIN trabajador      t  ON t.idtrabajador = i.idtrabajador
    LEFT JOIN detalle_ingreso di ON di.idingreso   = i.idingreso
    GROUP BY i.idingreso, p.razon_social, t.nombre, t.apellidos,
             i.fecha, i.tipo_comprobante, i.serie, i.correlativo, i.igv, i.estado
    -- i.fecha es la fecha de la factura del proveedor (elegida por el
    -- usuario en un <input type="date">, no un timestamp del sistema),
    -- así que es normal que varios ingresos compartan la misma fecha.
    -- Se agrega idingreso DESC como desempate para que el orden sea
    -- siempre determinístico (el más reciente ingresado primero),
    -- mismo patrón ya usado por el Dashboard para "últimas ventas".
    ORDER BY i.fecha DESC, i.idingreso DESC;
END
GO

-- ─────────────────────────────────────────────
-- 3. speliminar_ingreso
--    Usado por CapaDatos\DIngreso.cs -> Eliminar()
--    Elimina primero las lineas de detalle_ingreso y luego la
--    cabecera. Si alguna linea ya fue consumida por una venta
--    (detalle_venta.iddetalle_ingreso), el DELETE fallara por FK
--    (error 547); DIngreso.Eliminar ya captura la excepcion y
--    devuelve el mensaje al usuario.
-- ─────────────────────────────────────────────
CREATE OR ALTER PROCEDURE speliminar_ingreso
    @idingreso INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM detalle_ingreso WHERE idingreso = @idingreso;
    DELETE FROM ingreso         WHERE idingreso = @idingreso;
END
GO

-- ─────────────────────────────────────────────
-- 4. spbuscar_cliente_apellidos
--    Usado por CapaDatos\DCliente.cs -> BuscarApellidos()
--    Mismas columnas y join que spmostrar_cliente (SQL_Cliente_Mejoras.sql)
-- ─────────────────────────────────────────────
CREATE OR ALTER PROCEDURE spbuscar_cliente_apellidos
    @textobuscar VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.idcliente,
        ISNULL(c.codigo, '')               AS codigo,
        c.nombre,
        c.apellidos,
        c.sexo,
        c.fecha_nacimiento,
        ISNULL(c.tipo_persona, 'Natural')  AS tipo_persona,
        c.tipo_documento,
        c.num_documento,
        ISNULL(c.rtn, '')                  AS rtn,
        ISNULL(c.direccion, '')            AS direccion,
        ISNULL(c.telefono, '')             AS telefono,
        ISNULL(c.email, '')                AS email,
        COUNT(v.idventa)                    AS total_compras,
        ISNULL(SUM(v.total), 0)             AS monto_total
    FROM cliente c
    LEFT JOIN venta v ON c.idcliente = v.idcliente AND v.estado = 'ACTIVA'
    WHERE c.apellidos LIKE '%' + @textobuscar + '%'
       OR c.nombre    LIKE '%' + @textobuscar + '%'
       OR c.codigo    LIKE '%' + @textobuscar + '%'
    GROUP BY c.idcliente, c.codigo, c.nombre, c.apellidos, c.sexo,
             c.fecha_nacimiento, c.tipo_persona, c.tipo_documento,
             c.num_documento, c.rtn, c.direccion, c.telefono, c.email
    ORDER BY c.apellidos, c.nombre;
END
GO

PRINT 'SQL_Ingreso_Procedures_Faltantes.sql ejecutado correctamente.';
