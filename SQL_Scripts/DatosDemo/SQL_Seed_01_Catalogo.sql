-- =============================================
-- SQL_Seed_01_Catalogo.sql
-- Siembra el catalogo base para la demo de presentacion:
-- categorias, presentaciones, proveedores, articulos y clientes.
-- Usa los stored procedures reales del sistema (no INSERT directo)
-- para que el codigo generado y las validaciones sean identicas
-- a las que usaria la app en producccion.
-- =============================================
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

-- ─────────────────────────────────────────────
-- 1. Categorias
-- ─────────────────────────────────────────────
DECLARE @Categorias TABLE (rn INT IDENTITY(1,1), nombre VARCHAR(50), descripcion VARCHAR(256));
INSERT INTO @Categorias (nombre, descripcion) VALUES
('Abarrotes',                     'Granos, harinas, aceites y productos basicos de despensa'),
('Bebidas',                       'Refrescos, jugos y aguas embotelladas'),
('Lacteos y refrigerados',        'Leche, quesos, mantequilla y derivados'),
('Snacks y golosinas',            'Botanas, galletas, dulces y confites'),
('Panaderia',                     'Pan y reposteria de consumo diario'),
('Higiene y cuidado personal',    'Jabon, champu, pasta dental y similares'),
('Limpieza del hogar',            'Detergentes, desinfectantes y articulos de aseo'),
('Bazar y menaje',                'Articulos plasticos y desechables para el hogar'),
('Papeleria y varios',            'Utiles escolares y de oficina'),
('Cuidado infantil',              'Panales, formula y articulos para bebe');

DECLARE @i INT = 1, @max INT, @nombre VARCHAR(50), @desc VARCHAR(256), @newid INT;
SELECT @max = COUNT(*) FROM @Categorias;
WHILE @i <= @max
BEGIN
    SELECT @nombre = nombre, @desc = descripcion FROM @Categorias WHERE rn = @i;
    EXEC spinsertar_categoria @idcategoria = @newid OUTPUT, @nombre = @nombre, @descripcion = @desc;
    SET @i += 1;
END

-- ─────────────────────────────────────────────
-- 2. Presentaciones
-- ─────────────────────────────────────────────
DECLARE @Presentaciones TABLE (rn INT IDENTITY(1,1), nombre VARCHAR(50), descripcion VARCHAR(256));
INSERT INTO @Presentaciones (nombre, descripcion) VALUES
('Unidad', 'Producto individual'),
('Libra',  'Venta por libra'),
('Bolsa',  'Empacado en bolsa'),
('Caja',   'Empacado en caja'),
('Docena', 'Paquete de 12 unidades'),
('Galon',  'Envase de un galon'),
('Litro',  'Envase de un litro'),
('Fardo',  'Paquete grande / fardo');

SET @i = 1;
SELECT @max = COUNT(*) FROM @Presentaciones;
WHILE @i <= @max
BEGIN
    SELECT @nombre = nombre, @desc = descripcion FROM @Presentaciones WHERE rn = @i;
    EXEC spinsertar_presentacion @idpresentacion = @newid OUTPUT, @nombre = @nombre, @descripcion = @desc;
    SET @i += 1;
END

-- ─────────────────────────────────────────────
-- 3. Proveedores (nombres ficticios, formato hondureno)
-- ─────────────────────────────────────────────
DECLARE @Proveedores TABLE (
    rn INT IDENTITY(1,1), razon_social VARCHAR(100), rtn VARCHAR(14),
    telefono VARCHAR(15), direccion VARCHAR(150), contacto VARCHAR(80), email VARCHAR(50)
);
INSERT INTO @Proveedores (razon_social, rtn, telefono, direccion, contacto, email) VALUES
('Distribuidora El Manantial S. de R.L.',      '05019876543211', '2550-1122', 'Col. Rio de Piedras, San Pedro Sula, Cortes',    'Mario Reyes',     'ventas@elmanantial.hn'),
('Comercial San Pedro S.A.',                    '05019876543212', '2550-2233', 'Barrio Guamilito, San Pedro Sula, Cortes',       'Ana Zelaya',      'contacto@comercialsps.hn'),
('Alimentos del Valle S. de R.L.',              '05019876543213', '2550-3344', 'Km 5 Carretera a Chamelecon, San Pedro Sula',    'Roberto Paz',     'pedidos@alimentosdelvalle.hn'),
('Panificadora Dona Rosa',                      '05019876543214', '2550-4455', 'Col. Trejo, San Pedro Sula, Cortes',              'Rosa Martinez',   'panderosa@correo.hn'),
('Higiene Total de Honduras S.A.',              '05019876543215', '2550-5566', 'Zona Libre, San Pedro Sula, Cortes',              'Carlos Funez',    'ventas@higienetotal.hn'),
('Distribuidora La Cosecha S. de R.L.',         '05019876543216', '2550-6677', 'Barrio Los Andes, San Pedro Sula, Cortes',       'Lucia Banegas',   'lacosecha@correo.hn'),
('Quimicos y Limpieza SPS S. de R.L.',          '05019876543217', '2550-7788', 'Col. Satelite, San Pedro Sula, Cortes',          'Jorge Aguilar',   'info@quimicossps.hn'),
('Papeleria y Variedades del Norte',            '05019876543218', '2550-8899', 'Centro, San Pedro Sula, Cortes',                 'Sandra Lopez',    'papeleriadelnorte@correo.hn'),
('Mayoreo Express Honduras S.A.',               '05019876543219', '2550-9900', 'Bulevar del Sur, San Pedro Sula, Cortes',        'Miguel Turcios',  'ventas@mayoreoexpress.hn');

SET @i = 1;
DECLARE @rtn VARCHAR(14), @tel VARCHAR(15), @dir VARCHAR(150), @contacto VARCHAR(80), @email VARCHAR(50);
SELECT @max = COUNT(*) FROM @Proveedores;
WHILE @i <= @max
BEGIN
    SELECT @nombre = razon_social, @rtn = rtn, @tel = telefono, @dir = direccion,
           @contacto = contacto, @email = email
    FROM @Proveedores WHERE rn = @i;
    EXEC spinsertar_proveedor @idproveedor = @newid OUTPUT, @razon_social = @nombre,
         @rtn = @rtn, @tipo_documento = 'RTN', @num_documento = @rtn,
         @contacto = @contacto, @direccion = @dir, @telefono = @tel, @email = @email, @estado = 1;
    SET @i += 1;
END

PRINT '=== Categorias/Presentaciones/Proveedores creados ===';
SELECT COUNT(*) AS categorias FROM categoria;
SELECT COUNT(*) AS presentaciones FROM presentacion;
SELECT idproveedor, razon_social FROM proveedor ORDER BY idproveedor;
