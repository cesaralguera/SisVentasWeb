-- =============================================
-- SQL_Seed_02_ArticulosIngresosClientes.sql
-- Siembra 52 articulos (repartidos en las 10 categorias),
-- un ingreso de stock inicial por proveedor (via los SPs reales,
-- respetando FIFO/transacciones), y clientes de muestra.
-- Requiere que SQL_Seed_01_Catalogo.sql ya se haya ejecutado.
-- =============================================
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

-- ─────────────────────────────────────────────
-- 1. Definicion de los 52 articulos
-- ─────────────────────────────────────────────
DECLARE @Items TABLE (
    rn INT IDENTITY(1,1),
    nombre           VARCHAR(70),
    categoria_nombre VARCHAR(50),
    presentacion_nom VARCHAR(50),
    proveedor_nombre VARCHAR(100),
    precio_compra    DECIMAL(10,2),
    precio_venta     DECIMAL(10,2),
    stock_inicial    INT
);
INSERT INTO @Items (nombre, categoria_nombre, presentacion_nom, proveedor_nombre, precio_compra, precio_venta, stock_inicial) VALUES
-- Abarrotes -> Distribuidora El Manantial S. de R.L.
('Arroz blanco',            'Abarrotes', 'Libra', 'Distribuidora El Manantial S. de R.L.',  8.00, 11.50, 120),
('Frijol rojo',              'Abarrotes', 'Libra', 'Distribuidora El Manantial S. de R.L.', 12.00, 16.50, 120),
('Azucar blanca',            'Abarrotes', 'Libra', 'Distribuidora El Manantial S. de R.L.',  7.50, 10.50, 100),
('Sal refinada',             'Abarrotes', 'Bolsa',  'Distribuidora El Manantial S. de R.L.',  4.00,  6.00,  90),
('Aceite vegetal',           'Abarrotes', 'Litro', 'Distribuidora El Manantial S. de R.L.', 38.00, 48.00,  80),
('Harina de maiz',           'Abarrotes', 'Libra', 'Distribuidora El Manantial S. de R.L.',  9.00, 12.50, 100),
('Cafe molido',              'Abarrotes', 'Bolsa',  'Distribuidora El Manantial S. de R.L.', 35.00, 45.00,  70),
('Pasta espagueti',          'Abarrotes', 'Unidad', 'Distribuidora El Manantial S. de R.L.', 14.00, 19.00,  90),
('Consome de pollo',         'Abarrotes', 'Unidad', 'Distribuidora El Manantial S. de R.L.',  5.00,  7.50, 100),
('Manteca vegetal',          'Abarrotes', 'Unidad', 'Distribuidora El Manantial S. de R.L.', 22.00, 29.00,  70),
-- Bebidas y Snacks -> Distribuidora La Cosecha S. de R.L.
('Refresco de cola 2 litros','Bebidas',   'Unidad', 'Distribuidora La Cosecha S. de R.L.',   22.00, 30.00,  70),
('Agua purificada',          'Bebidas',   'Unidad', 'Distribuidora La Cosecha S. de R.L.',    8.00, 12.00,  90),
('Jugo de naranja',          'Bebidas',   'Unidad', 'Distribuidora La Cosecha S. de R.L.',   14.00, 19.00,  60),
('Bebida energetica',        'Bebidas',   'Unidad', 'Distribuidora La Cosecha S. de R.L.',   20.00, 28.00,  50),
('Te helado',                'Bebidas',   'Unidad', 'Distribuidora La Cosecha S. de R.L.',   13.00, 18.00,  50),
('Papas fritas',             'Snacks y golosinas', 'Bolsa',  'Distribuidora La Cosecha S. de R.L.', 12.00, 18.00,  70),
('Galletas de vainilla',     'Snacks y golosinas', 'Bolsa',  'Distribuidora La Cosecha S. de R.L.',  8.00, 12.00,  80),
('Chocolate con leche',      'Snacks y golosinas', 'Unidad', 'Distribuidora La Cosecha S. de R.L.', 10.00, 15.00,  70),
('Confites surtidos',        'Snacks y golosinas', 'Bolsa',  'Distribuidora La Cosecha S. de R.L.', 15.00, 22.00,  60),
('Palomitas de maiz',        'Snacks y golosinas', 'Unidad', 'Distribuidora La Cosecha S. de R.L.',  9.00, 14.00,  60),
-- Lacteos -> Alimentos del Valle S. de R.L.
('Leche entera',             'Lacteos y refrigerados', 'Litro', 'Alimentos del Valle S. de R.L.', 24.00, 32.00, 60),
('Queso fresco',              'Lacteos y refrigerados', 'Libra', 'Alimentos del Valle S. de R.L.', 45.00, 58.00, 40),
('Mantequilla',                'Lacteos y refrigerados', 'Unidad','Alimentos del Valle S. de R.L.', 30.00, 40.00, 35),
('Yogurt natural',             'Lacteos y refrigerados', 'Unidad','Alimentos del Valle S. de R.L.', 18.00, 25.00, 45),
('Crema agria',                'Lacteos y refrigerados', 'Unidad','Alimentos del Valle S. de R.L.', 28.00, 37.00, 30),
-- Panaderia -> Panificadora Dona Rosa
('Pan de molde',              'Panaderia', 'Unidad', 'Panificadora Dona Rosa', 28.00, 38.00, 30),
('Pan dulce',                  'Panaderia', 'Docena', 'Panificadora Dona Rosa', 30.00, 45.00, 25),
('Reposteria surtida',         'Panaderia', 'Unidad', 'Panificadora Dona Rosa',  6.00, 10.00, 40),
('Rosquillas',                 'Panaderia', 'Bolsa',  'Panificadora Dona Rosa', 20.00, 28.00, 25),
-- Higiene -> Higiene Total de Honduras S.A.
('Jabon de bano',              'Higiene y cuidado personal', 'Unidad', 'Higiene Total de Honduras S.A.', 10.00, 15.00, 60),
('Champu',                     'Higiene y cuidado personal', 'Unidad', 'Higiene Total de Honduras S.A.', 35.00, 48.00, 45),
('Pasta dental',               'Higiene y cuidado personal', 'Unidad', 'Higiene Total de Honduras S.A.', 22.00, 32.00, 50),
('Papel higienico',            'Higiene y cuidado personal', 'Fardo',  'Higiene Total de Honduras S.A.', 40.00, 55.00, 40),
('Desodorante',                'Higiene y cuidado personal', 'Unidad', 'Higiene Total de Honduras S.A.', 38.00, 52.00, 40),
-- Limpieza -> Quimicos y Limpieza SPS S. de R.L.
('Detergente en polvo',        'Limpieza del hogar', 'Bolsa',  'Quimicos y Limpieza SPS S. de R.L.', 45.00, 62.00, 45),
('Cloro',                      'Limpieza del hogar', 'Galon',  'Quimicos y Limpieza SPS S. de R.L.', 30.00, 42.00, 40),
('Jabon para trastes',         'Limpieza del hogar', 'Unidad', 'Quimicos y Limpieza SPS S. de R.L.', 20.00, 28.00, 45),
('Suavizante de telas',        'Limpieza del hogar', 'Litro',  'Quimicos y Limpieza SPS S. de R.L.', 35.00, 48.00, 35),
('Desinfectante multiusos',    'Limpieza del hogar', 'Litro',  'Quimicos y Limpieza SPS S. de R.L.', 40.00, 55.00, 35),
-- Bazar y menaje -> Comercial San Pedro S.A.
('Vasos plasticos',            'Bazar y menaje', 'Docena', 'Comercial San Pedro S.A.', 15.00, 25.00, 60),
('Platos desechables',         'Bazar y menaje', 'Docena', 'Comercial San Pedro S.A.', 18.00, 28.00, 60),
('Cubiertos plasticos',        'Bazar y menaje', 'Docena', 'Comercial San Pedro S.A.', 12.00, 20.00, 60),
('Bolsas para basura',         'Bazar y menaje', 'Fardo',  'Comercial San Pedro S.A.', 25.00, 38.00, 40),
('Velas',                      'Bazar y menaje', 'Caja',   'Comercial San Pedro S.A.', 20.00, 32.00, 35),
-- Papeleria -> Papeleria y Variedades del Norte
('Cuaderno universitario',     'Papeleria y varios', 'Unidad', 'Papeleria y Variedades del Norte', 12.00, 20.00, 35),
('Lapiceros',                  'Papeleria y varios', 'Docena', 'Papeleria y Variedades del Norte', 15.00, 25.00, 35),
('Marcadores',                 'Papeleria y varios', 'Caja',   'Papeleria y Variedades del Norte', 30.00, 45.00, 25),
('Cinta adhesiva',             'Papeleria y varios', 'Unidad', 'Papeleria y Variedades del Norte', 10.00, 16.00, 30),
-- Cuidado infantil -> Mayoreo Express Honduras S.A.
('Panales desechables',        'Cuidado infantil', 'Fardo', 'Mayoreo Express Honduras S.A.', 120.00, 155.00, 25),
('Toallitas humedas',          'Cuidado infantil', 'Bolsa', 'Mayoreo Express Honduras S.A.',  25.00,  36.00, 25),
('Formula infantil',           'Cuidado infantil', 'Caja',  'Mayoreo Express Honduras S.A.', 180.00, 225.00, 20),
('Talco para bebe',            'Cuidado infantil', 'Unidad','Mayoreo Express Honduras S.A.',  22.00,  32.00, 25);

-- ─────────────────────────────────────────────
-- 2. Crear articulos, guardando el idarticulo resultante
-- ─────────────────────────────────────────────
DECLARE @ArticulosCreados TABLE (
    rn INT, idarticulo INT, proveedor_nombre VARCHAR(100),
    precio_compra DECIMAL(10,2), precio_venta DECIMAL(10,2), stock_inicial INT
);

DECLARE @i INT = 1, @max INT;
DECLARE @nombre VARCHAR(70), @cat VARCHAR(50), @pres VARCHAR(50), @prov VARCHAR(100);
DECLARE @pc DECIMAL(10,2), @pv DECIMAL(10,2), @stock INT;
DECLARE @idcat INT, @idpres INT, @idart INT, @codigo VARCHAR(20);

SELECT @max = COUNT(*) FROM @Items;
WHILE @i <= @max
BEGIN
    SELECT @nombre = nombre, @cat = categoria_nombre, @pres = presentacion_nom,
           @prov = proveedor_nombre, @pc = precio_compra, @pv = precio_venta, @stock = stock_inicial
    FROM @Items WHERE rn = @i;

    SELECT @idcat  = idcategoria    FROM categoria    WHERE nombre = @cat;
    SELECT @idpres = idpresentacion FROM presentacion WHERE nombre = @pres;

    EXEC spinsertar_articulo
         @idarticulo = @idart OUTPUT, @codigo = @codigo OUTPUT,
         @nombre = @nombre, @idcategoria = @idcat, @idpresentacion = @idpres,
         @precio_compra = @pc, @precio_venta = @pv, @stock_minimo = 10, @estado = 1;

    INSERT INTO @ArticulosCreados (rn, idarticulo, proveedor_nombre, precio_compra, precio_venta, stock_inicial)
    VALUES (@i, @idart, @prov, @pc, @pv, @stock);

    SET @i += 1;
END

-- ─────────────────────────────────────────────
-- 3. Un ingreso por proveedor con todos sus articulos
--    (stock inicial), fechado ~25 dias antes de hoy.
-- ─────────────────────────────────────────────
DECLARE @Proveedores TABLE (rn INT IDENTITY(1,1), nombre VARCHAR(100));
INSERT INTO @Proveedores (nombre) SELECT DISTINCT proveedor_nombre FROM @ArticulosCreados;

DECLARE @idtrabajador_recibe INT = 2003; -- CESAR (Administrador), quien recibe la mercaderia
DECLARE @fecha_ingreso DATE = DATEADD(DAY, -25, CAST(GETDATE() AS DATE));

SET @i = 1;
SELECT @max = COUNT(*) FROM @Proveedores;
DECLARE @idprov INT, @idingreso INT, @serie VARCHAR(4) = 'A';
DECLARE @correlativo VARCHAR(7);

WHILE @i <= @max
BEGIN
    SELECT @prov = nombre FROM @Proveedores WHERE rn = @i;
    SELECT @idprov = idproveedor FROM proveedor WHERE razon_social = @prov;
    SET @correlativo = RIGHT('0000000' + CAST(@i AS VARCHAR(7)), 7);

    EXEC spinsertar_ingreso
         @idingreso = @idingreso OUTPUT, @idtrabajador = @idtrabajador_recibe,
         @idproveedor = @idprov, @fecha = @fecha_ingreso, @tipo_comprobante = 'FACTURA',
         @serie = @serie, @correlativo = @correlativo, @igv = 15.00, @estado = 'Activo';

    -- Detalle: todos los articulos de este proveedor
    DECLARE det_cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT idarticulo, precio_compra, precio_venta, stock_inicial
        FROM @ArticulosCreados WHERE proveedor_nombre = @prov;
    DECLARE @dart INT, @dpc DECIMAL(10,2), @dpv DECIMAL(10,2), @dstock INT, @diddet INT;
    DECLARE @fecha_venc DATE = DATEADD(DAY, 200, @fecha_ingreso);
    OPEN det_cur;
    FETCH NEXT FROM det_cur INTO @dart, @dpc, @dpv, @dstock;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC spinsertar_detalle_ingreso
             @iddetalle_ingreso = @diddet OUTPUT, @idingreso = @idingreso, @idarticulo = @dart,
             @precio_compra = @dpc, @precio_venta = @dpv,
             @stock_inicial = @dstock, @stock_actual = @dstock,
             @fecha_produccion = @fecha_ingreso,
             @fecha_vencimiento = @fecha_venc;
        FETCH NEXT FROM det_cur INTO @dart, @dpc, @dpv, @dstock;
    END
    CLOSE det_cur; DEALLOCATE det_cur;

    SET @i += 1;
END

-- ─────────────────────────────────────────────
-- 4. Clientes de muestra
-- ─────────────────────────────────────────────
DECLARE @Clientes TABLE (
    rn INT IDENTITY(1,1), nombre VARCHAR(80), apellidos VARCHAR(60), sexo VARCHAR(1),
    tipo_documento VARCHAR(25), num_documento VARCHAR(14), telefono VARCHAR(15), direccion VARCHAR(100)
);
INSERT INTO @Clientes (nombre, apellidos, sexo, tipo_documento, num_documento, telefono, direccion) VALUES
('Maria',   'Fernandez', 'F', 'DNI', '0501199012345', '9988-1122', 'Col. Rio de Piedras, San Pedro Sula'),
('Jose',    'Rodriguez', 'M', 'DNI', '0501198854321', '9988-2233', 'Barrio Guamilito, San Pedro Sula'),
('Ana',     'Martinez',  'F', 'DNI', '0501199234567', '9988-3344', 'Col. Trejo, San Pedro Sula'),
('Luis',    'Hernandez', 'M', 'DNI', '0501198765432', '9988-4455', 'Col. Satelite, San Pedro Sula'),
('Karla',   'Gomez',     'F', 'DNI', '0501199345678', '9988-5566', 'Barrio Los Andes, San Pedro Sula'),
('Wilson',  'Castro',    'M', 'DNI', '0501198976543', '9988-6677', 'Bulevar del Sur, San Pedro Sula'),
('Yesenia', 'Padilla',   'F', 'DNI', '0501199456789', '9988-7788', 'Col. Rivera Hernandez, San Pedro Sula');

SET @i = 1;
DECLARE @apell VARCHAR(60), @sexo VARCHAR(1), @tipodoc VARCHAR(25), @numdoc VARCHAR(14), @tel2 VARCHAR(15), @dir2 VARCHAR(100), @idcli INT;
SELECT @max = COUNT(*) FROM @Clientes;
WHILE @i <= @max
BEGIN
    SELECT @nombre = nombre, @apell = apellidos, @sexo = sexo, @tipodoc = tipo_documento,
           @numdoc = num_documento, @tel2 = telefono, @dir2 = direccion
    FROM @Clientes WHERE rn = @i;

    EXEC spinsertar_cliente
         @idcliente = @idcli OUTPUT, @nombre = @nombre, @apellidos = @apell, @sexo = @sexo,
         @fecha_nacimiento = '1990-01-01', @tipo_persona = 'Natural',
         @tipo_documento = @tipodoc, @num_documento = @numdoc,
         @telefono = @tel2, @direccion = @dir2;

    SET @i += 1;
END

PRINT '=== Resultado ===';
SELECT COUNT(*) AS articulos_creados FROM articulo;
SELECT COUNT(*) AS ingresos_creados FROM ingreso;
SELECT COUNT(*) AS lotes_stock FROM detalle_ingreso;
SELECT SUM(stock_actual) AS unidades_totales_en_stock FROM detalle_ingreso;
SELECT COUNT(*) AS clientes_creados FROM cliente;
