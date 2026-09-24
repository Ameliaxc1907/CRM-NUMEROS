SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @PadreId INT;
DECLARE @MenuId INT;
DECLARE @Url VARCHAR(150) = '~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE';

SELECT TOP (1) @PadreId = id
FROM dbo.MENU
WHERE tipo = 'EXPERTICIA'
  AND UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'EXPERTICIA AL CLIENTE'
ORDER BY id;

IF @PadreId IS NULL
    THROW 50001, 'No se encontro el menu padre EXPERTICIA AL CLIENTE.', 1;

SELECT TOP (1) @MenuId = id
FROM dbo.MENU
WHERE tipo = 'EXPERTICIA'
  AND (
        UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'VENTAS DEVUELTAS'
        OR UPPER(LTRIM(RTRIM(ISNULL(url, '')))) = UPPER(@Url)
      )
ORDER BY id;

IF @MenuId IS NULL
BEGIN
    SELECT @MenuId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK);

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@MenuId, @PadreId, 'VENTAS DEVUELTAS', @Url, @PadreId, 'EXPERTICIA');
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre = @PadreId,
        descripcion = 'VENTAS DEVUELTAS',
        url = @Url,
        padreArbol = @PadreId,
        tipo = 'EXPERTICIA'
    WHERE id = @MenuId;
END;

COMMIT TRANSACTION;

SELECT id, padre, descripcion, url, padreArbol, tipo
FROM dbo.MENU
WHERE id = @MenuId;
