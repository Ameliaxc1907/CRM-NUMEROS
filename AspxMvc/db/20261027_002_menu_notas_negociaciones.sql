-- ==============================================================================================
-- REGISTRO DE MENÚ Y PERMISOS: NOTAS Y NEGOCIACIONES (NIVEL RAÍZ, COMO CLIENTE 360)
-- Fecha: 2026-10-27
-- Propósito: Registrar la opción 'NOTAS Y NEGOCIACIONES' como menú principal (padre = NULL),
--            con acceso EXCLUSIVO al perfil Administrador (idPerfil = 1, tipoUsuario = 1).
-- Idempotente: Si el menú ya existe o estaba como submenú, lo promueve a menú raíz.
-- ==============================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @MenuId INT;
DECLARE @Url VARCHAR(200) = '~/GestionTributaria/NotasNegociaciones.aspx';
DECLARE @Descripcion NVARCHAR(80) = N'NOTAS Y NEGOCIACIONES';

-- 1. Buscar si la opción ya existe por URL o Descripción
SELECT TOP (1) @MenuId = id
FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK)
WHERE (
      LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) = 'gestiontributaria/notasnegociaciones.aspx'
      OR UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = UPPER(@Descripcion)
  )
ORDER BY id;

-- 2. Crear o actualizar como menú principal/raíz (padre = NULL, padreArbol = 0)
IF @MenuId IS NULL
BEGIN
    SELECT @MenuId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK);

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@MenuId, NULL, @Descripcion, @Url, 0, 'ANALISIS');
    
    PRINT 'Menú raíz creado con ID: ' + CAST(@MenuId AS VARCHAR(10));
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre = NULL,
        descripcion = @Descripcion,
        url = @Url,
        padreArbol = 0,
        tipo = 'ANALISIS'
    WHERE id = @MenuId;
    
    PRINT 'Menú promovido a raíz con ID: ' + CAST(@MenuId AS VARCHAR(10));
END;

-- 3. Asignar permiso al perfil ADMINISTRADOR (idPerfil = 1)
INSERT INTO dbo.PERFILES (idMenu, idPerfil)
SELECT @MenuId, 1
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.PERFILES WHERE idMenu = @MenuId AND idPerfil = 1
);

-- 4. Revocar permisos de cualquier otro perfil (exclusivo Administrador)
DELETE FROM dbo.PERFILES
WHERE idMenu = @MenuId AND idPerfil <> 1;

-- 5. Asignar acceso en MENUACCESO para usuarios Administradores activos (tipoUsuario = 1)
INSERT INTO dbo.MENUACCESO (mac_idUser, mac_idmenu)
SELECT U.usu_secuencial, @MenuId
FROM dbo.Usuario U
WHERE U.tipoUsuario = 1 
  AND U.usu_estado = 'A'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.MENUACCESO A 
      WHERE A.mac_idUser = U.usu_secuencial AND A.mac_idmenu = @MenuId
  );

-- 6. Revocar MENUACCESO para cualquier usuario que no sea Administrador
DELETE A
FROM dbo.MENUACCESO A
INNER JOIN dbo.Usuario U ON U.usu_secuencial = A.mac_idUser
WHERE A.mac_idmenu = @MenuId AND U.tipoUsuario <> 1;

COMMIT TRANSACTION;

-- Verificación final
SELECT id, padre, descripcion, url, padreArbol, tipo 
FROM dbo.MENU 
WHERE id = @MenuId;

SELECT P.idMenu, P.idPerfil 
FROM dbo.PERFILES P 
WHERE P.idMenu = @MenuId;

SELECT COUNT(*) AS AdminsConAccesoDirecto 
FROM dbo.MENUACCESO 
WHERE mac_idmenu = @MenuId;
