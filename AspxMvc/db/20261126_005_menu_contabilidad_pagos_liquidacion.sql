-- ============================================================================
-- Script idempotente (NO ejecutado automaticamente - aplicar con autorizacion DBA)
-- Alta/correccion de menu CONTABILIDAD y opcion PAGOS LIQUIDACIONES IVA (Servicios 66 y 67)
-- Incluye registro de permisos en dbo.MENUACCESO y dbo.PERFILES para roles Contabilidad (6 y 16)
-- ============================================================================
SET XACT_ABORT ON;
BEGIN TRAN;

DECLARE @PadreContabilidad INT;
SELECT TOP 1 @PadreContabilidad = id
FROM dbo.MENU
WHERE UPPER(LTRIM(RTRIM(descripcion))) = 'CONTABILIDAD'
ORDER BY id;

IF @PadreContabilidad IS NULL
BEGIN
    SET @PadreContabilidad = (SELECT ISNULL(MAX(id), 0) + 1 FROM dbo.MENU);
    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@PadreContabilidad, NULL, 'CONTABILIDAD', '', 0, 'CONTA');
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre = NULL,
        padreArbol = 0,
        tipo = 'CONTA'
    WHERE id = @PadreContabilidad
      AND (padre IS NOT NULL OR ISNULL(padreArbol, -1) <> 0 OR UPPER(ISNULL(tipo, '')) <> 'CONTA');
END;

-- Opciones base de Contabilidad si aun no existen en dbo.MENU
IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) = 'gestiontributaria/asientoscontables.aspx')
BEGIN
    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES ((SELECT ISNULL(MAX(id), 0) + 1 FROM dbo.MENU), @PadreContabilidad, 'ASIENTOS CONTABLES', '~/GestionTributaria/AsientosContables.aspx', @PadreContabilidad, 'CONTA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) = 'gestiontributaria/configuracionasientos.aspx')
BEGIN
    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES ((SELECT ISNULL(MAX(id), 0) + 1 FROM dbo.MENU), @PadreContabilidad, 'ASIENTOS AUTOMATICOS', '~/GestionTributaria/ConfiguracionAsientos.aspx', @PadreContabilidad, 'CONTA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) = 'gestiontributaria/reportescontables.aspx')
BEGIN
    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES ((SELECT ISNULL(MAX(id), 0) + 1 FROM dbo.MENU), @PadreContabilidad, 'REPORTES CONTABLES', '~/GestionTributaria/ReportesContables.aspx', @PadreContabilidad, 'CONTA');
END;

-- Opcion PAGO LIQUIDACIONES
DECLARE @IdPagosLiquidaciones INT;
SELECT TOP 1 @IdPagosLiquidaciones = id
FROM dbo.MENU
WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) LIKE 'gestiontributaria/contabilidadpagosliquidaciones.aspx%'
ORDER BY id;

IF @IdPagosLiquidaciones IS NULL
BEGIN
    SET @IdPagosLiquidaciones = (SELECT ISNULL(MAX(id), 0) + 1 FROM dbo.MENU);
    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (
        @IdPagosLiquidaciones,
        @PadreContabilidad,
        'PAGO LIQUIDACIONES',
        '~/GestionTributaria/ContabilidadPagosLiquidaciones.aspx',
        @PadreContabilidad,
        'CONTA'
    );
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre = @PadreContabilidad,
        descripcion = 'PAGO LIQUIDACIONES',
        url = '~/GestionTributaria/ContabilidadPagosLiquidaciones.aspx',
        padreArbol = @PadreContabilidad,
        tipo = 'CONTA'
    WHERE id = @IdPagosLiquidaciones;
END;

-- Permisos por perfil (6 y 16 = Contabilidad) para las opciones contables
INSERT INTO dbo.PERFILES (idMenu, idPerfil)
SELECT M.id, P.idPerfil
FROM dbo.MENU M
CROSS JOIN (VALUES (6), (16)) AS P(idPerfil)
WHERE (M.id = @PadreContabilidad OR M.padre = @PadreContabilidad OR M.id = @IdPagosLiquidaciones)
  AND NOT EXISTS (
      SELECT 1 FROM dbo.PERFILES EP WHERE EP.idMenu = M.id AND EP.idPerfil = P.idPerfil
  );

-- Permisos individuales en dbo.MENUACCESO para usuarios activos de Contabilidad (tipoUsuario IN (6, 16))
INSERT INTO dbo.MENUACCESO (mac_idMenu, mac_idUser)
SELECT M.id, U.usu_secuencial
FROM dbo.MENU M
INNER JOIN dbo.Usuario U ON U.tipoUsuario IN (6, 16) AND U.usu_estado = 'A'
WHERE (M.id = @PadreContabilidad OR M.padre = @PadreContabilidad OR M.id = @IdPagosLiquidaciones)
  AND NOT EXISTS (
      SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idMenu = M.id AND A.mac_idUser = U.usu_secuencial
  );

COMMIT TRAN;
