SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @PadreExperticia INT;
DECLARE @PadreCobranza INT;
DECLARE @SiguienteId INT;

SELECT TOP (1) @PadreExperticia = id
FROM dbo.MENU
WHERE tipo = 'EXPERTICIA'
  AND UPPER(LTRIM(RTRIM(descripcion))) = 'EXPERTICIA AL CLIENTE';

SELECT TOP (1) @PadreCobranza = id
FROM dbo.MENU
WHERE tipo = 'COBRANZA'
  AND UPPER(LTRIM(RTRIM(descripcion))) IN ('MODULO COBRANZA', 'MODULO DE COBRANZA', 'MÓDULO DE COBRANZA');

IF @PadreExperticia IS NULL OR @PadreCobranza IS NULL
    THROW 50011, 'No se encontraron los menús base de Servicio al Cliente o Cobranza.', 1;

-- Seguimiento Clientes y Atención Cliente comparten la bandeja, pero son accesos independientes.
IF NOT EXISTS (
    SELECT 1
    FROM dbo.MENU
    WHERE tipo = 'EXPERTICIA'
      AND UPPER(LTRIM(RTRIM(descripcion))) IN ('ATENCION CLIENTE', 'ATENCIÓN CLIENTE')
)
BEGIN
    SELECT @SiguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK);

    INSERT dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@SiguienteId, NULL, 'ATENCIÓN CLIENTE', 'GestionTributaria/ServicioClienteCRM.aspx', 0, 'EXPERTICIA');
END;

-- La asignación moderna de pagos pertenece al módulo moderno de Cobranza.
UPDATE dbo.MENU
SET padre = @PadreCobranza,
    padreArbol = @PadreCobranza,
    descripcion = 'ASIGNACIÓN DE PAGOS'
WHERE tipo = 'COBRANZA'
  AND LOWER(REPLACE(LTRIM(RTRIM(url)), '~/','')) = 'gestiontributaria/cobranza/asignacionpagos.aspx';

DECLARE @PerfilesArea TABLE
(
    idPerfil INT NOT NULL PRIMARY KEY,
    area VARCHAR(20) NOT NULL
);

INSERT @PerfilesArea (idPerfil, area)
VALUES
    (2, 'COMERCIAL'),
    (3, 'COMERCIAL'),
    (4, 'ANALISIS'),
    (10, 'ANALISIS'),
    (5, 'EXPERTICIA'),
    (8, 'EXPERTICIA'),
    (14, 'COBRANZA');

DECLARE @MenusArea TABLE
(
    area VARCHAR(20) NOT NULL,
    idMenu INT NOT NULL,
    PRIMARY KEY (area, idMenu)
);

-- Análisis: Flujo, trámites y Cliente 360.
INSERT @MenusArea (area, idMenu)
SELECT 'ANALISIS', M.id
FROM dbo.MENU M
WHERE (M.tipo = 'ANALISIS' AND
       (
           UPPER(LTRIM(RTRIM(M.descripcion))) IN ('ANALISIS', 'ANÁLISIS')
           OR LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) IN
              (
                  'gestiontributaria/principalflujo.aspx',
                  'gestiontributaria/oportunidadtramite.aspx',
                  'gestiontributaria/tramitesanalisis.aspx',
                  'gestiontributaria/seguimiento.aspx'
              )
       ))
   OR LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) = 'gestiontributaria/xperticia360.aspx';

-- Comercial: ventas, clientes, cotizaciones, coordinador, CRM, servicios y Cliente 360.
INSERT @MenusArea (area, idMenu)
SELECT 'COMERCIAL', M.id
FROM dbo.MENU M
WHERE M.tipo = 'COMERCIAL'
  AND
  (
      (ISNULL(LTRIM(RTRIM(M.padre)), '') = '' AND
       UPPER(LTRIM(RTRIM(M.descripcion))) IN
       ('VENTAS', 'CLIENTES', 'COTIZACIONES', 'PENDIENTES COORDINADOR', 'CRM', 'SERVICIOS', 'CLIENTE 360'))
      OR UPPER(LTRIM(RTRIM(M.descripcion))) = 'NUEVA VENTA'
      OR LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) IN
         (
             'gestiontributaria/gtventas.aspx',
             'gestiontributaria/gtventasedicion.aspx',
             'gestiontributaria/ventasconsultas.aspx',
             'gestiontributaria/ventadevoluciones.aspx',
             'mantenimientos/clientes.aspx',
             'gestiontributaria/gtclientesedicion.aspx',
             'gestiontributaria/clientesreporte.aspx',
             'gestiontributaria/gtventas.aspx?modo=cotizacion',
             'gestiontributaria/repositoriocotizaciones.aspx',
             'gestiontributaria/iniciocoordinador.aspx',
             'gestiontributaria/crmprospectos.aspx',
             'gestiontributaria/oportunidades.aspx',
             'gestiontributaria/oportunidades.aspx?vista=crear',
             'mantenimientos/servicioscliente.aspx?op=nuevo',
             'mantenimientos/servicioscliente.aspx?op=consultas',
             'gestiontributaria/xperticia360.aspx'
         )
  );

-- Servicio al Cliente: bandejas operativas, Cliente 360 y Atención Cliente.
INSERT @MenusArea (area, idMenu)
SELECT 'EXPERTICIA', M.id
FROM dbo.MENU M
WHERE (M.tipo = 'EXPERTICIA' AND
       (
           UPPER(LTRIM(RTRIM(M.descripcion))) IN
           ('EXPERTICIA AL CLIENTE', 'DASHBOARD', 'FACTURACIÓN ELECTRÓNICA', 'FACTURACION ELECTRONICA',
            'VENTAS DEVUELTAS', 'SEGUIMIENTO CLIENTES', 'ATENCIÓN CLIENTE', 'ATENCION CLIENTE')
       ))
   OR LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) = 'gestiontributaria/xperticia360.aspx';

-- Cobranza conserva su módulo operativo actual y suma Cliente 360.
INSERT @MenusArea (area, idMenu)
SELECT 'COBRANZA', M.id
FROM dbo.MENU M
WHERE (M.tipo = 'COBRANZA' AND
       (
           M.id = @PadreCobranza
           OR (CONVERT(VARCHAR(20), M.padre) = CONVERT(VARCHAR(20), @PadreCobranza)
               AND LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) <>
                   'gestiontributaria/cobranza/cierredia.aspx')
       ))
   OR LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) = 'gestiontributaria/xperticia360.aspx';

-- Quita cruces históricos entre las cuatro áreas y deja el catálogo exacto por perfil.
DELETE P
FROM dbo.PERFILES P
INNER JOIN @PerfilesArea PA ON PA.idPerfil = P.idPerfil
INNER JOIN dbo.MENU M ON M.id = P.idMenu
WHERE M.tipo IN ('COMERCIAL', 'ANALISIS', 'EXPERTICIA', 'COBRANZA')
   OR LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) = 'gestiontributaria/xperticia360.aspx';

INSERT dbo.PERFILES (idMenu, idPerfil)
SELECT MA.idMenu, PA.idPerfil
FROM @PerfilesArea PA
INNER JOIN @MenusArea MA ON MA.area = PA.area
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.PERFILES P
    WHERE P.idMenu = MA.idMenu
      AND P.idPerfil = PA.idPerfil
);

-- Los permisos individuales prevalecen sobre PERFILES; por eso también se sincronizan
-- los usuarios ya creados para evitar que conserven opciones antiguas.
DELETE A
FROM dbo.MENUACCESO A
INNER JOIN dbo.USUARIO U ON U.usu_secuencial = A.mac_idUser
INNER JOIN @PerfilesArea PA ON PA.idPerfil = U.tipoUsuario
INNER JOIN dbo.MENU M ON M.id = A.mac_idMenu
WHERE M.tipo IN ('COMERCIAL', 'ANALISIS', 'EXPERTICIA', 'COBRANZA')
   OR LOWER(REPLACE(LTRIM(RTRIM(M.url)), '~/','')) = 'gestiontributaria/xperticia360.aspx';

INSERT dbo.MENUACCESO (mac_idMenu, mac_idUser)
SELECT MA.idMenu, U.usu_secuencial
FROM dbo.USUARIO U
INNER JOIN @PerfilesArea PA ON PA.idPerfil = U.tipoUsuario
INNER JOIN @MenusArea MA ON MA.area = PA.area
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.MENUACCESO A
    WHERE A.mac_idMenu = MA.idMenu
      AND A.mac_idUser = U.usu_secuencial
);

COMMIT TRANSACTION;

SELECT PA.area, PA.idPerfil, M.id, M.descripcion, M.url
FROM @PerfilesArea PA
INNER JOIN dbo.PERFILES P ON P.idPerfil = PA.idPerfil
INNER JOIN dbo.MENU M ON M.id = P.idMenu
WHERE EXISTS
(
    SELECT 1
    FROM @MenusArea MA
    WHERE MA.area = PA.area
      AND MA.idMenu = M.id
)
ORDER BY PA.area, PA.idPerfil, M.id;
