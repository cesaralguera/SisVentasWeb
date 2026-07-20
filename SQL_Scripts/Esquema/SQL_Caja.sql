-- SQL_Caja.sql
-- Modulo de Apertura y Cierre de Caja
-- Soporta multiples cajas fisicas. Hoy opera con Caja 1.
-- Ejecutar completo en SSMS contra dbventas.

-- =============================================
-- 0. Tabla maestra de cajas fisicas
-- =============================================
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'caja_punto')
CREATE TABLE caja_punto (
    idcaja_punto  INT          NOT NULL IDENTITY(1,1) PRIMARY KEY,
    nombre        VARCHAR(50)  NOT NULL,
    descripcion   VARCHAR(100) NULL,
    activo        BIT          NOT NULL DEFAULT 1
);
GO

IF NOT EXISTS (SELECT 1 FROM caja_punto)
    INSERT INTO caja_punto (nombre, descripcion) VALUES ('Caja 1', 'Caja principal');
GO

-- =============================================
-- 1. Tabla caja (cabecera del turno)
-- =============================================
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'caja')
CREATE TABLE caja (
    idcaja           INT           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    idcaja_punto     INT           NOT NULL DEFAULT 1 REFERENCES caja_punto(idcaja_punto),
    idtrabajador     INT           NOT NULL REFERENCES trabajador(idtrabajador),
    fecha_apertura   DATETIME      NOT NULL DEFAULT GETDATE(),
    monto_inicial    DECIMAL(10,2) NOT NULL DEFAULT 0,
    fecha_cierre     DATETIME      NULL,
    monto_contado    DECIMAL(10,2) NULL,
    total_ventas     DECIMAL(10,2) NOT NULL DEFAULT 0,
    total_ingresos_m DECIMAL(10,2) NOT NULL DEFAULT 0,
    total_egresos    DECIMAL(10,2) NOT NULL DEFAULT 0,
    saldo_esperado   DECIMAL(10,2) NULL,
    diferencia       DECIMAL(10,2) NULL,
    observaciones    VARCHAR(300)  NULL,
    estado           VARCHAR(10)   NOT NULL DEFAULT 'ABIERTA'
        CONSTRAINT chk_caja_estado CHECK (estado IN ('ABIERTA','CERRADA'))
);
GO

-- Agregar idcaja_punto si la tabla ya existia sin esa columna
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='caja' AND COLUMN_NAME='idcaja_punto')
    ALTER TABLE caja ADD idcaja_punto INT NOT NULL DEFAULT 1
        REFERENCES caja_punto(idcaja_punto);
GO

-- Desglose de ventas por forma de pago (para el cierre de caja)
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='caja' AND COLUMN_NAME='total_efectivo')
    ALTER TABLE caja ADD total_efectivo DECIMAL(10,2) NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='caja' AND COLUMN_NAME='total_tarjeta')
    ALTER TABLE caja ADD total_tarjeta DECIMAL(10,2) NOT NULL DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='caja' AND COLUMN_NAME='total_transferencia')
    ALTER TABLE caja ADD total_transferencia DECIMAL(10,2) NOT NULL DEFAULT 0;
GO

-- =============================================
-- 2. Tabla caja_movimiento (egresos e ingresos)
-- =============================================
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'caja_movimiento')
CREATE TABLE caja_movimiento (
    idmovimiento  INT           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    idcaja        INT           NOT NULL REFERENCES caja(idcaja),
    idtrabajador  INT           NOT NULL REFERENCES trabajador(idtrabajador),
    tipo          VARCHAR(10)   NOT NULL
        CONSTRAINT chk_mov_tipo CHECK (tipo IN ('EGRESO','INGRESO')),
    concepto      VARCHAR(200)  NOT NULL,
    monto         DECIMAL(10,2) NOT NULL,
    fecha         DATETIME      NOT NULL DEFAULT GETDATE()
);
GO

-- =============================================
-- 3. Columna idcaja en venta (trazabilidad)
-- =============================================
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME='venta' AND COLUMN_NAME='idcaja')
    ALTER TABLE venta ADD idcaja INT NULL REFERENCES caja(idcaja);
GO

-- =============================================
-- 4. spcaja_abrir
-- =============================================
IF OBJECT_ID('spcaja_abrir','P') IS NOT NULL DROP PROC spcaja_abrir;
GO
CREATE PROC spcaja_abrir
    @idcaja_punto  INT,
    @idtrabajador  INT,
    @monto_inicial DECIMAL(10,2),
    @idcaja        INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM caja_punto WHERE idcaja_punto = @idcaja_punto AND activo = 1)
    BEGIN
        RAISERROR('La caja seleccionada no existe o esta inactiva.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM caja WHERE idcaja_punto = @idcaja_punto AND estado = 'ABIERTA')
    BEGIN
        RAISERROR('Esta caja ya tiene un turno abierto. Debe cerrarlo primero.', 16, 1);
        RETURN;
    END

    INSERT INTO caja (idcaja_punto, idtrabajador, monto_inicial, estado)
    VALUES (@idcaja_punto, @idtrabajador, @monto_inicial, 'ABIERTA');

    SET @idcaja = SCOPE_IDENTITY();
END
GO

-- =============================================
-- 5. spcaja_cerrar
-- =============================================
IF OBJECT_ID('spcaja_cerrar','P') IS NOT NULL DROP PROC spcaja_cerrar;
GO
CREATE PROC spcaja_cerrar
    @idcaja        INT,
    @monto_contado DECIMAL(10,2),
    @observaciones VARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM caja WHERE idcaja = @idcaja AND estado = 'ABIERTA')
    BEGIN
        RAISERROR('La caja no existe o ya esta cerrada.', 16, 1);
        RETURN;
    END

    -- ═════════════════════════════════════════════
    -- Cierre de caja = arqueo: se compara el dinero que
    -- FÍSICAMENTE debería haber en la caja (calculado a partir
    -- de lo que el sistema registró durante el turno) contra
    -- lo que el cajero contó a mano (@monto_contado), y la
    -- diferencia entre ambos es lo que delata faltantes o
    -- sobrantes. Por eso el desglose por forma de pago importa:
    -- una venta con tarjeta o transferencia SÍ es una venta real,
    -- pero ese dinero nunca pasó físicamente por la caja, así que
    -- no debe sumarse al saldo esperado en efectivo (ver más abajo).
    -- Todos estos totales quedan grabados en la fila de "caja" como
    -- una fotografía fija del cierre, para poder auditar cada turno
    -- después sin tener que recalcular a partir de las ventas.
    -- ═════════════════════════════════════════════
    DECLARE @total_ventas        DECIMAL(10,2) = 0;
    DECLARE @total_efectivo      DECIMAL(10,2) = 0;
    DECLARE @total_tarjeta       DECIMAL(10,2) = 0;
    DECLARE @total_transferencia DECIMAL(10,2) = 0;
    DECLARE @total_ingresos_m    DECIMAL(10,2) = 0;
    DECLARE @total_egresos       DECIMAL(10,2) = 0;
    DECLARE @monto_inicial       DECIMAL(10,2);

    -- Total de ventas (todas las formas de pago, solo informativo)
    SELECT @total_ventas = ISNULL(SUM(total), 0)
    FROM venta WHERE idcaja = @idcaja AND estado = 'ACTIVA';

    -- Desglose por forma de pago: solo EFECTIVO representa dinero fisico en caja
    SELECT @total_efectivo = ISNULL(SUM(total), 0)
    FROM venta WHERE idcaja = @idcaja AND estado = 'ACTIVA' AND tipo_pago = 'EFECTIVO';

    SELECT @total_tarjeta = ISNULL(SUM(total), 0)
    FROM venta WHERE idcaja = @idcaja AND estado = 'ACTIVA' AND tipo_pago = 'TARJETA';

    SELECT @total_transferencia = ISNULL(SUM(total), 0)
    FROM venta WHERE idcaja = @idcaja AND estado = 'ACTIVA' AND tipo_pago = 'TRANSFERENCIA';

    SELECT @total_ingresos_m = ISNULL(SUM(monto), 0)
    FROM caja_movimiento WHERE idcaja = @idcaja AND tipo = 'INGRESO';

    SELECT @total_egresos = ISNULL(SUM(monto), 0)
    FROM caja_movimiento WHERE idcaja = @idcaja AND tipo = 'EGRESO';

    SELECT @monto_inicial = monto_inicial FROM caja WHERE idcaja = @idcaja;

    -- El saldo esperado en efectivo SOLO considera ventas pagadas en efectivo;
    -- las ventas con tarjeta/transferencia no representan dinero fisico en caja.
    DECLARE @saldo_esperado DECIMAL(10,2) =
        @monto_inicial + @total_efectivo + @total_ingresos_m - @total_egresos;

    DECLARE @diferencia DECIMAL(10,2) = @monto_contado - @saldo_esperado;

    UPDATE caja SET
        fecha_cierre        = GETDATE(),
        monto_contado       = @monto_contado,
        total_ventas        = @total_ventas,
        total_efectivo      = @total_efectivo,
        total_tarjeta       = @total_tarjeta,
        total_transferencia = @total_transferencia,
        total_ingresos_m    = @total_ingresos_m,
        total_egresos       = @total_egresos,
        saldo_esperado      = @saldo_esperado,
        diferencia          = @diferencia,
        observaciones       = @observaciones,
        estado              = 'CERRADA'
    WHERE idcaja = @idcaja;

    SELECT
        @monto_inicial        AS monto_inicial,
        @total_ventas         AS total_ventas,
        @total_efectivo       AS total_efectivo,
        @total_tarjeta        AS total_tarjeta,
        @total_transferencia  AS total_transferencia,
        @total_ingresos_m     AS total_ingresos,
        @total_egresos        AS total_egresos,
        @saldo_esperado       AS saldo_esperado,
        @monto_contado        AS monto_contado,
        @diferencia           AS diferencia;
END
GO

-- =============================================
-- 6. spcaja_movimiento
-- =============================================
IF OBJECT_ID('spcaja_movimiento','P') IS NOT NULL DROP PROC spcaja_movimiento;
GO
CREATE PROC spcaja_movimiento
    @idcaja       INT,
    @idtrabajador INT,
    @tipo         VARCHAR(10),
    @concepto     VARCHAR(200),
    @monto        DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM caja WHERE idcaja = @idcaja AND estado = 'ABIERTA')
    BEGIN
        RAISERROR('No hay caja abierta para registrar el movimiento.', 16, 1);
        RETURN;
    END

    IF @monto <= 0
    BEGIN
        RAISERROR('El monto debe ser mayor a cero.', 16, 1);
        RETURN;
    END

    INSERT INTO caja_movimiento (idcaja, idtrabajador, tipo, concepto, monto)
    VALUES (@idcaja, @idtrabajador, @tipo, @concepto, @monto);
END
GO

-- =============================================
-- 7. spcaja_estado_actual
-- =============================================
IF OBJECT_ID('spcaja_estado_actual','P') IS NOT NULL DROP PROC spcaja_estado_actual;
GO
CREATE PROC spcaja_estado_actual
    @idcaja_punto INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        c.idcaja,
        c.idcaja_punto,
        cp.nombre                                                            AS nombre_caja,
        c.idtrabajador,
        t.nombre + ' ' + t.apellidos                                         AS cajero,
        c.fecha_apertura,
        c.monto_inicial,
        ISNULL(SUM(CASE WHEN v.estado = 'ACTIVA' THEN v.total ELSE 0 END), 0) AS ventas_acumuladas,
        ISNULL(SUM(CASE WHEN v.estado = 'ACTIVA' AND v.tipo_pago = 'EFECTIVO'
                         THEN v.total ELSE 0 END), 0)                        AS ventas_efectivo_acumuladas,
        ISNULL((SELECT SUM(monto) FROM caja_movimiento
                WHERE idcaja = c.idcaja AND tipo = 'INGRESO'), 0)            AS ingresos_manuales,
        ISNULL((SELECT SUM(monto) FROM caja_movimiento
                WHERE idcaja = c.idcaja AND tipo = 'EGRESO'),  0)            AS egresos_acumulados,
        c.estado
    FROM caja c
    JOIN caja_punto  cp ON cp.idcaja_punto = c.idcaja_punto
    JOIN trabajador   t ON t.idtrabajador  = c.idtrabajador
    LEFT JOIN venta   v ON v.idcaja        = c.idcaja
    WHERE c.estado = 'ABIERTA'
      AND (@idcaja_punto IS NULL OR c.idcaja_punto = @idcaja_punto)
    GROUP BY c.idcaja, c.idcaja_punto, cp.nombre, c.idtrabajador,
             t.nombre, t.apellidos, c.fecha_apertura, c.monto_inicial, c.estado;
END
GO

-- =============================================
-- 8. spcaja_movimientos_turno
-- =============================================
IF OBJECT_ID('spcaja_movimientos_turno','P') IS NOT NULL DROP PROC spcaja_movimientos_turno;
GO
CREATE PROC spcaja_movimientos_turno
    @idcaja INT
AS
    SELECT
        m.idmovimiento,
        m.tipo,
        m.concepto,
        m.monto,
        m.fecha,
        t.nombre + ' ' + t.apellidos AS registrado_por
    FROM caja_movimiento m
    JOIN trabajador t ON t.idtrabajador = m.idtrabajador
    WHERE m.idcaja = @idcaja
    ORDER BY m.fecha DESC
GO

-- =============================================
-- 9. spcaja_historial
-- =============================================
IF OBJECT_ID('spcaja_historial','P') IS NOT NULL DROP PROC spcaja_historial;
GO
CREATE PROC spcaja_historial
    @idcaja_punto  INT  = NULL,
    @desde         DATE = NULL,
    @hasta         DATE = NULL,
    @idtrabajador  INT  = NULL
AS
    SELECT
        c.idcaja,
        c.idtrabajador,
        cp.nombre                    AS nombre_caja,
        t.nombre + ' ' + t.apellidos AS cajero,
        c.fecha_apertura,
        c.fecha_cierre,
        c.monto_inicial,
        c.total_ventas,
        c.total_ingresos_m,
        c.total_egresos,
        c.saldo_esperado,
        c.monto_contado,
        c.diferencia,
        c.observaciones,
        c.estado
    FROM caja c
    JOIN caja_punto cp ON cp.idcaja_punto = c.idcaja_punto
    JOIN trabajador  t ON t.idtrabajador  = c.idtrabajador
    WHERE (@idcaja_punto IS NULL OR c.idcaja_punto = @idcaja_punto)
      AND (@desde        IS NULL OR CAST(c.fecha_apertura AS DATE) >= @desde)
      AND (@hasta        IS NULL OR CAST(c.fecha_apertura AS DATE) <= @hasta)
      AND (@idtrabajador IS NULL OR c.idtrabajador = @idtrabajador)
    ORDER BY c.fecha_apertura DESC
GO

-- =============================================
-- 10. spcaja_listar_puntos
-- =============================================
IF OBJECT_ID('spcaja_listar_puntos','P') IS NOT NULL DROP PROC spcaja_listar_puntos;
GO
CREATE PROC spcaja_listar_puntos
AS
    SELECT
        cp.idcaja_punto,
        cp.nombre,
        cp.descripcion,
        CASE WHEN EXISTS (SELECT 1 FROM caja c
                          WHERE c.idcaja_punto = cp.idcaja_punto AND c.estado = 'ABIERTA')
             THEN 1 ELSE 0 END AS tiene_turno_abierto
    FROM caja_punto cp
    WHERE cp.activo = 1
    ORDER BY cp.idcaja_punto
GO
