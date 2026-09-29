SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @OrdenesDevoluciones INT;

SELECT TOP (1) @OrdenesDevoluciones = id
FROM dbo.MENU
WHERE tipo = 'ANALISIS'
  AND LOWER(REPLACE(LTRIM(RTRIM(url)), '~/','')) = 'gestiontributaria/ordenesdevoluciones.aspx';

IF @OrdenesDevoluciones IS NULL
    THROW 50012, 'No se encontró el menú Órdenes Devoluciones.', 1;

-- Órdenes Devoluciones forma parte del menú normal de los perfiles de Análisis.
INSERT dbo.PERFILES (idMenu, idPerfil)
SELECT @OrdenesDevoluciones, P.idPerfil
FROM (VALUES (4), (10)) P(idPerfil)
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.PERFILES X
    WHERE X.idMenu = @OrdenesDevoluciones
      AND X.idPerfil = P.idPerfil
);

INSERT dbo.MENUACCESO (mac_idMenu, mac_idUser)
SELECT @OrdenesDevoluciones, U.usu_secuencial
FROM dbo.USUARIO U
WHERE U.tipoUsuario IN (4, 10)
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.MENUACCESO A
      WHERE A.mac_idMenu = @OrdenesDevoluciones
        AND A.mac_idUser = U.usu_secuencial
  );

-- Seguimiento Clientes apuntaba a la misma pantalla que Atención Cliente.
DELETE A
FROM dbo.MENUACCESO A
INNER JOIN dbo.MENU M ON M.id = A.mac_idMenu
WHERE M.tipo = 'EXPERTICIA'
  AND UPPER(LTRIM(RTRIM(M.descripcion))) = 'SEGUIMIENTO CLIENTES';

DELETE P
FROM dbo.PERFILES P
INNER JOIN dbo.MENU M ON M.id = P.idMenu
WHERE M.tipo = 'EXPERTICIA'
  AND UPPER(LTRIM(RTRIM(M.descripcion))) = 'SEGUIMIENTO CLIENTES';

DELETE FROM dbo.MENU
WHERE tipo = 'EXPERTICIA'
  AND UPPER(LTRIM(RTRIM(descripcion))) = 'SEGUIMIENTO CLIENTES';

COMMIT TRANSACTION;

SELECT id, padre, descripcion, url, tipo
FROM dbo.MENU
WHERE id = @OrdenesDevoluciones
   OR UPPER(LTRIM(RTRIM(descripcion))) IN ('ATENCION CLIENTE', 'ATENCIÓN CLIENTE');
