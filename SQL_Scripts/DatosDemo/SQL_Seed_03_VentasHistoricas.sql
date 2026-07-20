-- =============================================
-- SQL_Seed_03_VentasHistoricas.sql
-- Genera ~18 dias de historial de ventas y turnos de caja
-- de muestra (terminando ayer, dejando hoy libre para la
-- venta en vivo de la demo). Requiere que
-- SQL_Seed_02_ArticulosIngresosClientes.sql ya se haya
-- ejecutado (necesita articulos con stock).
-- =============================================
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @Articulos TABLE (rn INT IDENTITY(1,1), idarticulo INT, precio_venta DECIMAL(10,2));
INSERT INTO @Articulos (idarticulo, precio_venta)
SELECT idarticulo, precio_venta FROM articulo WHERE estado = 1;

DECLARE @Clientes TABLE (rn INT IDENTITY(1,1), idcliente INT);
INSERT INTO @Clientes (idcliente) SELECT idcliente FROM cliente;

DECLARE @totalArticulos INT, @totalClientes INT;
SELECT @totalArticulos = COUNT(*) FROM @Articulos;
SELECT @totalClientes  = COUNT(*) FROM @Clientes;

DECLARE @dia INT = 18;
DECLARE @idcajero INT = 2007; -- HELEN.ALGUERA (Cajero)
DECLARE @totalVentasGeneradas INT = 0;

WHILE @dia >= 1
BEGIN
    DECLARE @fecha_dia DATE = DATEADD(DAY, -@dia, CAST(GETDATE() AS DATE));
    DECLARE @idcaja_dia INT;

    EXEC spcaja_abrir @idcaja_punto = 1, @idtrabajador = @idcajero,
         @monto_inicial = 500.00, @idcaja = @idcaja_dia OUTPUT;

    DECLARE @numVentas INT = 5 + CAST(RAND(CHECKSUM(NEWID())) * 6 AS INT); -- 5 a 10
    DECLARE @v INT = 1;

    WHILE @v <= @numVentas
    BEGIN
        BEGIN TRY
            DECLARE @idcliente_v INT = NULL;
            IF RAND(CHECKSUM(NEWID())) < 0.4
                SELECT @idcliente_v = idcliente FROM @Clientes WHERE rn = 1 + CAST(RAND(CHECKSUM(NEWID())) * @totalClientes AS INT);

            DECLARE @rp FLOAT = RAND(CHECKSUM(NEWID()));
            DECLARE @tipo_pago_v VARCHAR(20) = CASE
                WHEN @rp < 0.70 THEN 'EFECTIVO'
                WHEN @rp < 0.90 THEN 'TARJETA'
                ELSE 'TRANSFERENCIA' END;

            -- Armar de 1 a 4 lineas aleatorias
            DECLARE @Lineas TABLE (idarticulo INT, cantidad INT, precio_unitario DECIMAL(10,2));
            DELETE FROM @Lineas;
            DECLARE @numLineas INT = 1 + CAST(RAND(CHECKSUM(NEWID())) * 4 AS INT); -- 1 a 4
            DECLARE @l INT = 1;
            WHILE @l <= @numLineas
            BEGIN
                DECLARE @ridx INT = 1 + CAST(RAND(CHECKSUM(NEWID())) * @totalArticulos AS INT);
                DECLARE @a_id INT, @a_precio DECIMAL(10,2);
                SELECT @a_id = idarticulo, @a_precio = precio_venta FROM @Articulos WHERE rn = @ridx;
                DECLARE @cant INT = 1 + CAST(RAND(CHECKSUM(NEWID())) * 3 AS INT); -- 1 a 3
                INSERT INTO @Lineas (idarticulo, cantidad, precio_unitario) VALUES (@a_id, @cant, @a_precio);
                SET @l += 1;
            END

            DECLARE @subtotal_v DECIMAL(10,2);
            SELECT @subtotal_v = SUM(cantidad * precio_unitario) FROM @Lineas;

            DECLARE @isv_pct_v DECIMAL(5,2) = 15;
            SELECT TOP 1 @isv_pct_v = ISNULL(isv, 15) FROM empresa;
            DECLARE @total_v DECIMAL(10,2) = @subtotal_v + (@subtotal_v * @isv_pct_v / 100);
            DECLARE @monto_pagado_v DECIMAL(10,2) = CASE
                WHEN @tipo_pago_v = 'EFECTIVO' THEN CEILING(@total_v / 5.0) * 5.0
                ELSE @total_v END;

            BEGIN TRANSACTION;

            DECLARE @idventa_v INT, @factura_v VARCHAR(30);
            EXEC spinsertar_venta
                 @idcliente = @idcliente_v, @idtrabajador = @idcajero, @subtotal = @subtotal_v,
                 @descuento = 0, @tipo_pago = @tipo_pago_v, @monto_pagado = @monto_pagado_v,
                 @observaciones = NULL, @idventa = @idventa_v OUTPUT, @numero_factura = @factura_v OUTPUT;

            DECLARE lin_cur CURSOR LOCAL FAST_FORWARD FOR SELECT idarticulo, cantidad, precio_unitario FROM @Lineas;
            DECLARE @lart INT, @lcant INT, @lprecio DECIMAL(10,2);
            OPEN lin_cur;
            FETCH NEXT FROM lin_cur INTO @lart, @lcant, @lprecio;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                EXEC spinsertar_detalle_venta @idventa = @idventa_v, @idarticulo = @lart,
                     @cantidad = @lcant, @precio_unitario = @lprecio;
                FETCH NEXT FROM lin_cur INTO @lart, @lcant, @lprecio;
            END
            CLOSE lin_cur; DEALLOCATE lin_cur;

            -- Hora aleatoria del dia (8:00 a 20:00) + asignar a la caja del dia
            DECLARE @minutosAleatorios INT = CAST(RAND(CHECKSUM(NEWID())) * 720 AS INT); -- 0-720 min desde las 8:00
            DECLARE @fecha_venta DATETIME = DATEADD(MINUTE, @minutosAleatorios, DATEADD(HOUR, 8, CAST(@fecha_dia AS DATETIME)));
            UPDATE venta SET idcaja = @idcaja_dia, fecha = @fecha_venta WHERE idventa = @idventa_v;

            COMMIT TRANSACTION;
            SET @totalVentasGeneradas += 1;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Stock insuficiente u otro error puntual: se omite esta venta y se sigue.
        END CATCH

        SET @v += 1;
    END

    -- Cierre de caja cuadrado exacto (solo ventas en efectivo cuentan como dinero fisico)
    DECLARE @efectivo_dia DECIMAL(10,2);
    SELECT @efectivo_dia = ISNULL(SUM(total), 0) FROM venta
    WHERE idcaja = @idcaja_dia AND estado = 'ACTIVA' AND tipo_pago = 'EFECTIVO';
    DECLARE @monto_contado_dia DECIMAL(10,2) = 500.00 + @efectivo_dia;

    EXEC spcaja_cerrar @idcaja = @idcaja_dia, @monto_contado = @monto_contado_dia, @observaciones = NULL;

    UPDATE caja SET
        fecha_apertura = DATEADD(MINUTE, 45, DATEADD(HOUR, 7, CAST(@fecha_dia AS DATETIME))),
        fecha_cierre   = DATEADD(HOUR, 20, CAST(@fecha_dia AS DATETIME))
    WHERE idcaja = @idcaja_dia;

    SET @dia -= 1;
END

PRINT '=== Resultado ===';
SELECT @totalVentasGeneradas AS ventas_generadas;
SELECT COUNT(*) AS total_ventas FROM venta;
SELECT COUNT(*) AS total_caja_turnos FROM caja;
SELECT MIN(fecha) AS fecha_min, MAX(fecha) AS fecha_max FROM venta;
SELECT SUM(total) AS ventas_totales_periodo FROM venta WHERE estado = 'ACTIVA';
