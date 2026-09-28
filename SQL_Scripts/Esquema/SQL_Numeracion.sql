-- =============================================
-- TABLA DE NUMERACIONES
-- Gestiona correlativos de articulos, facturas y
-- cualquier documento que requiera numeracion SAR
--
-- Contexto (SAR = Servicio de Administracion de Rentas,
-- la autoridad fiscal de Honduras): toda factura debe llevar
-- un CAI (Codigo de Autorizacion de Impresion, el permiso que
-- la SAR le da a la empresa para emitir facturas con cierto
-- rango de numeros) y solo se puede facturar dentro del rango
-- autorizado (rango_inicio/rango_fin) y antes de la
-- fecha_limite_emision; despues de esa fecha el rango vence y
-- hay que tramitar uno nuevo aunque no se hayan usado todos los
-- numeros. El numero de factura completo se arma como
-- establecimiento-punto_emision-tipo_documento-correlativo
-- (ej. 001-001-01-00000001), donde el "tipo" de esta tabla
-- (fila con tipo='FACTURA') es el que guarda ese correlativo y
-- lo va incrementando venta tras venta.
-- =============================================

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'numeracion')
CREATE TABLE numeracion (
    id_numeracion          INT           IDENTITY(1,1) PRIMARY KEY,
    tipo                   VARCHAR(30)   NOT NULL UNIQUE,   -- 'ARTICULO', 'FACTURA', etc.
    descripcion            VARCHAR(100)  NOT NULL,
    siguiente_numero       INT           NOT NULL DEFAULT 1,
    longitud_numero        INT           NOT NULL DEFAULT 6, -- ceros a la izquierda
    -- Campos SAR (solo aplican para documentos fiscales como facturas)
    cai                    NVARCHAR(60)  NULL,              -- XX-XX-XX-XX-XX-XX
    rango_inicio           NVARCHAR(20)  NULL,              -- 001-001-01-00000001
    rango_fin              NVARCHAR(20)  NULL,              -- 001-001-01-00099999
    fecha_limite_emision   DATE          NULL,
    numero_establecimiento NCHAR(3)      NULL,              -- '001'
    numero_punto_emision   NCHAR(3)      NULL,              -- '001'
    tipo_documento         NCHAR(2)      NULL,              -- '01' facturas
    estado                 BIT           NOT NULL DEFAULT 1,
    fecha_modificacion     DATETIME      NULL
);
GO

-- Registro inicial para articulos
IF NOT EXISTS (SELECT 1 FROM numeracion WHERE tipo = 'ARTICULO')
INSERT INTO numeracion (tipo, descripcion, siguiente_numero, longitud_numero, estado)
VALUES ('ARTICULO', 'Código de artículo', 1, 6, 1);

-- Registro inicial para facturas (se configuran datos SAR desde la pantalla)
IF NOT EXISTS (SELECT 1 FROM numeracion WHERE tipo = 'FACTURA')
INSERT INTO numeracion (tipo, descripcion, siguiente_numero, longitud_numero, estado)
VALUES ('FACTURA', 'Numeración de facturas (SAR)', 1, 8, 1);
GO

-- =============================================
-- SP: Generar código (uso interno en otros SPs)
-- =============================================
CREATE OR ALTER PROCEDURE spgenerarcodigo
    @tipo   VARCHAR(30),
    @codigo VARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @siguiente INT;
    DECLARE @longitud  INT;

    -- Actualizar y capturar en una sola operación atómica
    UPDATE numeracion
    SET    @siguiente       = siguiente_numero,
           @longitud        = longitud_numero,
           siguiente_numero = siguiente_numero + 1
    WHERE  tipo   = @tipo
    AND    estado = 1;

    IF @siguiente IS NULL
        RAISERROR('No hay configuración activa de numeración para: %s', 16, 1, @tipo);

    SET @codigo = RIGHT(REPLICATE('0', @longitud) + CAST(@siguiente AS VARCHAR(10)), @longitud);
END
GO

-- =============================================
-- SP: Mostrar numeraciones
-- =============================================
CREATE OR ALTER PROCEDURE spmostrar_numeracion
AS
BEGIN
    SELECT id_numeracion, tipo, descripcion, siguiente_numero, longitud_numero,
           cai, rango_inicio, rango_fin, fecha_limite_emision,
           numero_establecimiento, numero_punto_emision, tipo_documento, estado
    FROM   numeracion
    ORDER  BY tipo;
END
GO

-- =============================================
-- SP: Editar numeracion
-- FIX seguridad: impide retroceder el correlativo
-- (siguiente_numero) respecto al valor almacenado,
-- lo que causaria reutilizar un numero de factura
-- ya emitido.
-- =============================================
CREATE OR ALTER PROCEDURE speditar_numeracion
    @id_numeracion          INT,
    @descripcion            VARCHAR(100),
    @siguiente_numero       INT,
    @longitud_numero        INT,
    @cai                    NVARCHAR(60)  = NULL,
    @rango_inicio           NVARCHAR(20)  = NULL,
    @rango_fin              NVARCHAR(20)  = NULL,
    @fecha_limite_emision   DATE          = NULL,
    @numero_establecimiento NCHAR(3)      = NULL,
    @numero_punto_emision   NCHAR(3)      = NULL,
    @tipo_documento         NCHAR(2)      = NULL,
    @estado                 BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @siguiente_numero_actual INT;

    SELECT @siguiente_numero_actual = siguiente_numero
    FROM   numeracion
    WHERE  id_numeracion = @id_numeracion;

    IF @siguiente_numero_actual IS NULL
    BEGIN
        RAISERROR('La numeración indicada no existe.', 16, 1);
        RETURN;
    END

    -- Un administrador puede editar esta pantalla para corregir datos
    -- (CAI, rango, fechas), pero NUNCA para retroceder el correlativo:
    -- si ya se emitieron facturas con los numeros 1 al 50, bajar el
    -- "siguiente numero" a 30 haria que la proxima venta reutilice un
    -- numero de factura que la SAR ya considera emitido -- dos
    -- facturas legales distintas con el mismo numero es una
    -- irregularidad fiscal grave. Por eso se valida y se rechaza antes
    -- de tocar la tabla.
    IF @siguiente_numero < @siguiente_numero_actual
    BEGIN
        RAISERROR('El siguiente número (%d) no puede ser menor al correlativo actual (%d).', 16, 1,
                   @siguiente_numero, @siguiente_numero_actual);
        RETURN;
    END

    -- NOCOUNT OFF solo para esta sentencia: asi ExecuteNonQuery() en el
    -- cliente recibe el conteo real de filas (1) en vez de -1. Si se
    -- quitara NOCOUNT ON desde el inicio del SP, el SELECT de validacion
    -- de arriba tambien generaria conteo y el total ya no seria 1.
    SET NOCOUNT OFF;
    UPDATE numeracion SET
        descripcion            = @descripcion,
        siguiente_numero       = @siguiente_numero,
        longitud_numero        = @longitud_numero,
        cai                    = @cai,
        rango_inicio           = @rango_inicio,
        rango_fin              = @rango_fin,
        fecha_limite_emision   = @fecha_limite_emision,
        numero_establecimiento = @numero_establecimiento,
        numero_punto_emision   = @numero_punto_emision,
        tipo_documento         = @tipo_documento,
        estado                 = @estado,
        fecha_modificacion     = GETDATE()
    WHERE id_numeracion = @id_numeracion;
END
GO

-- =============================================
-- Actualizar spinsertar_articulo
-- El codigo ahora lo genera el sistema
-- QUOTED_IDENTIFIER ON es obligatorio: la tabla articulo tiene
-- el indice unico filtrado UQ_articulo_codbarra (WHERE codbarra
-- IS NOT NULL), que SQL Server exige para poder escribir en ella.
-- =============================================
-- SUPERADO por SQL_Venta_Por_Peso.sql (agrega @vendido_por_peso a
-- spinsertar_articulo y speditar_articulo).
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE spinsertar_articulo
    @idarticulo     INT          OUTPUT,
    @codigo         VARCHAR(20)  OUTPUT,   -- devuelve el codigo generado
    @nombre         VARCHAR(70),
    @descripcion    VARCHAR(200) = NULL,
    @imagen         IMAGE        = NULL,
    @idcategoria    INT,
    @idpresentacion INT,
    @codbarra       NVARCHAR(50) = NULL,
    @precio_compra  DECIMAL(10,2) = 0,
    @precio_venta   DECIMAL(10,2) = 0,
    @stock_minimo   INT           = 5,
    @estado         BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;

    -- Generar codigo automaticamente
    EXEC spgenerarcodigo @tipo = 'ARTICULO', @codigo = @codigo OUTPUT;

    INSERT INTO articulo
        (codigo, nombre, descripcion, imagen, idcategoria, idpresentacion,
         codbarra, precio_compra, precio_venta, stock_minimo, estado)
    VALUES
        (@codigo, @nombre, @descripcion, @imagen, @idcategoria, @idpresentacion,
         @codbarra, @precio_compra, @precio_venta, @stock_minimo, @estado);

    SET @idarticulo = SCOPE_IDENTITY();
END
GO

-- =============================================
-- Actualizar speditar_articulo
-- El codigo NO cambia al editar
-- QUOTED_IDENTIFIER ON obligatorio, mismo motivo que arriba.
-- =============================================
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE speditar_articulo
    @idarticulo     INT,
    @nombre         VARCHAR(70),
    @descripcion    VARCHAR(200)  = NULL,
    @imagen         IMAGE         = NULL,
    @idcategoria    INT,
    @idpresentacion INT,
    @codbarra       NVARCHAR(50)  = NULL,
    @precio_compra  DECIMAL(10,2) = 0,
    @precio_venta   DECIMAL(10,2) = 0,
    @stock_minimo   INT           = 5,
    @estado         BIT           = 1
AS
BEGIN
    UPDATE articulo SET
        nombre         = @nombre,
        descripcion    = @descripcion,
        imagen         = CASE WHEN @imagen IS NOT NULL THEN @imagen ELSE imagen END,
        idcategoria    = @idcategoria,
        idpresentacion = @idpresentacion,
        codbarra       = @codbarra,
        precio_compra  = @precio_compra,
        precio_venta   = @precio_venta,
        stock_minimo   = @stock_minimo,
        estado         = @estado
    WHERE idarticulo = @idarticulo;
END
GO
