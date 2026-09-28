-- ============================================================
-- SQL_Numeracion_Alternativa.sql
-- Agrega un segundo tipo de numeración (FACTURA_INTERNA) para que
-- el negocio pueda vender sin usar la numeración fiscal CAI de la
-- SAR -- por ejemplo mientras aún no está listo para facturación
-- fiscal, o para no "gastar" correlativos del rango autorizado en
-- ventas de prueba/demo. El toggle "usar_numeracion_fiscal" en
-- "empresa" decide cuál de las dos numeraciones usa spinsertar_venta.
--
-- Ejecutar DESPUÉS de SQL_Venta_Fix3.sql (redefine spinsertar_venta
-- y spmostrar_venta, que aquí quedan superados) y de SQL_Numeracion.sql
-- (requiere spgenerarcodigo). Ver SQL_Scripts/README.md.
-- Ejecutar completo en SSMS contra dbventas.
-- ============================================================

-- 1. Toggle en empresa: 1 = usar numeración fiscal CAI (comportamiento
--    histórico, default), 0 = usar la numeración interna sin CAI.
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='empresa' AND COLUMN_NAME='usar_numeracion_fiscal')
    ALTER TABLE empresa ADD usar_numeracion_fiscal BIT NOT NULL DEFAULT 1;
GO

-- 2. Seed de la numeración interna. Nunca se le configuran campos
--    SAR (cai/rango/fecha límite) -- la UI de este tipo ni siquiera
--    los expone -- así que el número resultante es siempre un
--    correlativo simple, sin apariencia de documento fiscal.
-- Nota: "Numeracion" sin tilde a propósito -- sqlcmd en esta máquina
-- reinterpreta acentos UTF-8 del archivo como 2 bytes (mojibake) al
-- insertar en una columna VARCHAR no-Unicode; se evita el caracter
-- para que el script sea reproducible igual en cualquier equipo.
IF NOT EXISTS (SELECT 1 FROM numeracion WHERE tipo = 'FACTURA_INTERNA')
    INSERT INTO numeracion (tipo, descripcion, siguiente_numero, longitud_numero)
    VALUES ('FACTURA_INTERNA', 'Numeracion interna (recibo, sin CAI)', 1, 6);
GO

-- ─────────────────────────────────────────────
-- 3. spinsertar_venta (supera la versión de SQL_Ventas_Fix.sql)
--    Decide el tipo de numeración según empresa.usar_numeracion_fiscal
--    y lo graba en venta.tipo_comprobante -- así, al reimprimir,
--    cada venta muestra FACTURA (con CAI) o RECIBO según cuál
--    numeración se usó en el momento en que se generó, sin importar
--    si el interruptor se cambia después.
-- ─────────────────────────────────────────────
IF OBJECT_ID('spinsertar_venta','P') IS NOT NULL DROP PROCEDURE spinsertar_venta;
GO
CREATE PROCEDURE spinsertar_venta
    @idcliente        INT           = NULL,
    @idtrabajador     INT,
    @subtotal         DECIMAL(10,2),
    @descuento        DECIMAL(10,2) = 0,
    @tipo_pago        VARCHAR(20)   = 'EFECTIVO',
    @monto_pagado     DECIMAL(10,2) = 0,
    @observaciones    VARCHAR(300)  = NULL,
    @idventa          INT           OUTPUT,
    @numero_factura   VARCHAR(30)   OUTPUT,
    @tipo_comprobante VARCHAR(20)   = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- ¿Esta empresa está usando la numeración fiscal CAI, o la
    -- numeración interna (sin CAI, para no gastar el rango SAR)?
    DECLARE @usar_fiscal BIT = 1;
    SELECT TOP 1 @usar_fiscal = usar_numeracion_fiscal FROM empresa;
    SET @tipo_comprobante = CASE WHEN @usar_fiscal = 1 THEN 'FACTURA' ELSE 'FACTURA_INTERNA' END;

    -- Generar correlativo (mismo mecanismo centralizado de siempre,
    -- solo que ahora contra el tipo de numeración que corresponda)
    DECLARE @correlativo VARCHAR(20);
    EXEC spgenerarcodigo @tipo_comprobante, @correlativo OUTPUT;

    -- El formato EEE-PPP-TT-NNNNNNNN exigido por la SAR solo aplica
    -- a la numeración fiscal; la interna siempre es un correlativo
    -- simple, para no aparentar ser un documento fiscal.
    DECLARE @nro_est VARCHAR(5), @nro_pto VARCHAR(5), @tipo_doc VARCHAR(5);
    IF @usar_fiscal = 1
        SELECT @nro_est  = numero_establecimiento,
               @nro_pto  = numero_punto_emision,
               @tipo_doc = tipo_documento
        FROM   numeracion WHERE tipo = 'FACTURA';

    SET @numero_factura = CASE
        WHEN @usar_fiscal = 1 AND @nro_est IS NOT NULL AND @nro_pto IS NOT NULL AND @tipo_doc IS NOT NULL
        THEN @nro_est + '-' + @nro_pto + '-' + @tipo_doc + '-' + @correlativo
        ELSE @correlativo
    END;

    -- ISV desde empresa (default 15)
    DECLARE @isv_pct DECIMAL(5,2) = 15;
    SELECT TOP 1 @isv_pct = ISNULL(isv, 15) FROM empresa;

    DECLARE @neto      DECIMAL(10,2) = @subtotal - @descuento;
    DECLARE @isv_monto DECIMAL(10,2) = @neto * @isv_pct / 100;
    DECLARE @total     DECIMAL(10,2) = @neto + @isv_monto;

    INSERT INTO venta
        (numero_factura, idcliente, idtrabajador, fecha,
         subtotal, descuento, isv_porcentaje, isv_monto, total,
         tipo_pago, monto_pagado, observaciones, estado,
         tipo_comprobante, serie, correlativo, igv)
    VALUES
        (@numero_factura, @idcliente, @idtrabajador, GETDATE(),
         @subtotal, @descuento, @isv_pct, @isv_monto, @total,
         @tipo_pago, @monto_pagado, @observaciones, 'ACTIVA',
         @tipo_comprobante, '', @correlativo, @isv_monto);

    SET @idventa = SCOPE_IDENTITY();
END
GO

-- ─────────────────────────────────────────────
-- 4. spmostrar_venta (supera la versión de SQL_Ventas_Fix.sql)
--    Ahora expone tipo_comprobante para que la UI sepa, venta por
--    venta, si reimprimir como FACTURA (con CAI) o como RECIBO.
--    SUPERADO a su vez por SQL_Venta_Fecha_Fix.sql (corrige el
--    filtro @hasta una vez que venta.fecha pasa a tener hora).
-- ─────────────────────────────────────────────
IF OBJECT_ID('spmostrar_venta','P') IS NOT NULL DROP PROCEDURE spmostrar_venta;
GO
CREATE PROCEDURE spmostrar_venta
    @desde  DATE        = NULL,
    @hasta  DATE        = NULL,
    @estado VARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        v.idventa,
        v.numero_factura,
        v.tipo_comprobante,
        v.fecha,
        v.subtotal,
        v.descuento,
        v.isv_porcentaje,
        v.isv_monto,
        v.total,
        v.tipo_pago,
        v.monto_pagado,
        v.observaciones,
        v.estado,
        ISNULL(c.nombre + ' ' + c.apellidos, 'Consumidor Final')  AS nombre_cliente,
        t.nombre + ' ' + t.apellidos                              AS nombre_cajero,
        (SELECT COUNT(DISTINCT dv2.idarticulo)
         FROM   detalle_venta dv2
         WHERE  dv2.idventa = v.idventa)                          AS total_items
    FROM  venta v
    LEFT  JOIN cliente    c ON v.idcliente    = c.idcliente
    INNER JOIN trabajador t ON v.idtrabajador = t.idtrabajador
    WHERE (@desde  IS NULL OR v.fecha >= @desde)
      AND (@hasta  IS NULL OR v.fecha <= @hasta)
      AND (@estado IS NULL OR v.estado = @estado)
    ORDER BY v.fecha DESC;
END
GO

-- ── Verificación ─────────────────────────────────────────────
SELECT tipo, descripcion, siguiente_numero, longitud_numero, estado
FROM   numeracion WHERE tipo IN ('FACTURA','FACTURA_INTERNA');
SELECT usar_numeracion_fiscal FROM empresa;
