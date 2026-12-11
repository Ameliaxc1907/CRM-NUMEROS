-- ============================================================================
-- Script manual: Retirar submenú "FIRMA ELECTRÓNICA" de Servicio al Cliente.
-- NO elimina filas históricas de GTSERVICIOS, GTCLIENTESSERVICIOS, GTORDENES
-- ni VentaPaqueteFacturacion.
-- NO modifica Facturación Electrónica.
-- Revisar la consulta previa antes de ejecutar.
-- ============================================================================

-- 1. Vista previa de registros a retirar
SELECT M.id, M.padre, M.descripcion, M.url, M.tipo
FROM dbo.MENU M
WHERE M.tipo = 'EXPERTICIA'
  AND (
      LOWER(LTRIM(RTRIM(ISNULL(M.url, '')))) LIKE '%firmaelectronica.aspx%'
      OR UPPER(LTRIM(RTRIM(ISNULL(M.descripcion, '')))) IN (N'FIRMA ELECTRÓNICA', N'FIRMA ELECTRONICA')
  );
GO

SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @IdsMenu TABLE (id INT PRIMARY KEY);

    INSERT INTO @IdsMenu (id)
    SELECT M.id
    FROM dbo.MENU M WITH (UPDLOCK, HOLDLOCK)
    WHERE M.tipo = 'EXPERTICIA'
      AND (
          LOWER(LTRIM(RTRIM(ISNULL(M.url, '')))) LIKE '%firmaelectronica.aspx%'
          OR UPPER(LTRIM(RTRIM(ISNULL(M.descripcion, '')))) IN (N'FIRMA ELECTRÓNICA', N'FIRMA ELECTRONICA')
      );

    -- Protección: nunca debe incluir Facturación Electrónica
    IF EXISTS (
        SELECT 1
        FROM dbo.MENU M
        INNER JOIN @IdsMenu I ON I.id = M.id
        WHERE LOWER(LTRIM(RTRIM(ISNULL(M.url, '')))) LIKE '%facturacionelectronica.aspx%'
    )
        THROW 52001, 'Operación abortada: se detectó coincidencia con Facturación Electrónica.', 1;

    -- Retirar permisos asociados en PERFILES y MENUACCESO si existen
    IF OBJECT_ID(N'dbo.PERFILES', N'U') IS NOT NULL
    BEGIN
        DELETE P
        FROM dbo.PERFILES P
        INNER JOIN @IdsMenu I ON I.id = P.idMenu;
    END;

    IF OBJECT_ID(N'dbo.MENUACCESO', N'U') IS NOT NULL
    BEGIN
        DELETE A
        FROM dbo.MENUACCESO A
        INNER JOIN @IdsMenu I ON I.id = A.mac_idmenu;
    END;

    -- Retirar el ítem de menú
    DELETE M
    FROM dbo.MENU M
    INNER JOIN @IdsMenu I ON I.id = M.id;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- 2. Verificación posterior: no debe devolver filas de Firma Electrónica y sí mantener Facturación Electrónica
SELECT M.id, M.padre, M.descripcion, M.url, M.tipo
FROM dbo.MENU M
WHERE M.tipo = 'EXPERTICIA'
ORDER BY M.padre, M.id;
GO

-- 3. Reversión (si se requiere restaurar el submenú en el futuro):
-- Re-ejecutar db/20260930_001_menu_firma_electronica.sql y reasignar perfiles en dbo.PERFILES.
