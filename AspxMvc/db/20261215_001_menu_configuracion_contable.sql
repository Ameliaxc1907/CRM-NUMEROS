-- ============================================================================
-- Script idempotente (NO EJECUTADO AUTOMATICAMENTE - ejecutar manualmente)
-- Registro del submenú "Configuración Contable" en el módulo CONTABILIDAD
-- Tablas afectadas: dbo.MENU, dbo.PERFILES, dbo.MENUACCESO
-- Perfiles autorizados: 6 y 16 (Contabilidad). Los Administradores obtienen
-- acceso automáticamente vía ObtenerMenuAdministrador() y EsRolContabilidad().
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Validar existencia del menú padre CONTABILIDAD
    DECLARE @PadreContabilidad INT;
    SELECT TOP 1 @PadreContabilidad = id
    FROM dbo.MENU
    WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'CONTABILIDAD'
      AND (padre IS NULL OR ISNULL(padreArbol, 0) = 0)
    ORDER BY id;

    IF @PadreContabilidad IS NULL
    BEGIN
        SELECT TOP 1 @PadreContabilidad = id
        FROM dbo.MENU
        WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'CONTABILIDAD'
        ORDER BY id;
    END;

    IF @PadreContabilidad IS NULL
    BEGIN
        RAISERROR('No se encontró el menú padre CONTABILIDAD en dbo.MENU. Operación abortada sin cambios.', 16, 1);
    END;

    -- 2. Verificar duplicados por URL normalizada (no reutiliza IDs existentes)
    DECLARE @IdConfiguracionContable INT;
    SELECT TOP 1 @IdConfiguracionContable = id
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK)
    WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) LIKE 'gestiontributaria/configuracioncontable.aspx%'
    ORDER BY id;

    IF @IdConfiguracionContable IS NULL
    BEGIN
        -- Obtener identificador seguro sin reutilizar IDs existentes
        SELECT @IdConfiguracionContable = ISNULL(MAX(id), 0) + 1
        FROM dbo.MENU WITH (TABLOCKX);

        INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
        VALUES (
            @IdConfiguracionContable,
            @PadreContabilidad,
            N'CONFIGURACIÓN CONTABLE',
            '~/GestionTributaria/ConfiguracionContable.aspx',
            @PadreContabilidad,
            'CONTA'
        );
    END
    ELSE
    BEGIN
        -- Si ya existe la ruta, asegurar únicamente su relación con el padre y tipo sin duplicar
        UPDATE dbo.MENU
        SET padre = @PadreContabilidad,
            descripcion = N'CONFIGURACIÓN CONTABLE',
            url = '~/GestionTributaria/ConfiguracionContable.aspx',
            padreArbol = @PadreContabilidad,
            tipo = 'CONTA'
        WHERE id = @IdConfiguracionContable;
    END;

    -- 3. Asignar permisos por perfil en dbo.PERFILES (perfiles 6 y 16 = Contabilidad)
    INSERT INTO dbo.PERFILES (idMenu, idPerfil)
    SELECT @IdConfiguracionContable, P.idPerfil
    FROM (VALUES (6), (16)) AS P(idPerfil)
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.PERFILES EP
        WHERE EP.idMenu = @IdConfiguracionContable
          AND EP.idPerfil = P.idPerfil
    );

    -- 4. Asignar permisos individuales en dbo.MENUACCESO a usuarios activos de Contabilidad
    INSERT INTO dbo.MENUACCESO (mac_idMenu, mac_idUser)
    SELECT @IdConfiguracionContable, U.usu_secuencial
    FROM dbo.Usuario U
    WHERE U.tipoUsuario IN (6, 16)
      AND U.usu_estado = 'A'
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.MENUACCESO A
          WHERE A.mac_idMenu = @IdConfiguracionContable
            AND A.mac_idUser = U.usu_secuencial
      );

    -- 5. Validaciones posteriores dentro de la transacción
    IF (SELECT COUNT(*) FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) LIKE 'gestiontributaria/configuracioncontable.aspx%') <> 1
    BEGIN
        RAISERROR('Validación fallida: se detectó duplicidad o ausencia del menú Configuración Contable en dbo.MENU.', 16, 1);
    END;

    COMMIT TRANSACTION;

    -- 6. Consultas de verificación post-ejecución
    SELECT id, padre, descripcion, url, padreArbol, tipo
    FROM dbo.MENU
    WHERE id IN (@PadreContabilidad, @IdConfiguracionContable)
    ORDER BY id;

    SELECT idMenu, idPerfil
    FROM dbo.PERFILES
    WHERE idMenu = @IdConfiguracionContable
    ORDER BY idPerfil;

    SELECT COUNT(*) AS TotalUsuariosContabilidadConAcceso
    FROM dbo.MENUACCESO
    WHERE mac_idMenu = @IdConfiguracionContable;

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrSev INT = ERROR_SEVERITY();
    DECLARE @ErrState INT = ERROR_STATE();
    RAISERROR(@ErrMsg, @ErrSev, @ErrState);
END CATCH;
GO
