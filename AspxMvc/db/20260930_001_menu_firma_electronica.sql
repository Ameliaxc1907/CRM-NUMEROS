SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @IdPadreServicioCliente INT;
DECLARE @IdFirmaElectronica INT;
DECLARE @SiguienteId INT;

SELECT TOP (1) @IdPadreServicioCliente = id
FROM dbo.MENU
WHERE tipo = 'EXPERTICIA'
  AND descripcion = 'EXPERTICIA AL CLIENTE'
ORDER BY id;

IF @IdPadreServicioCliente IS NULL
    THROW 50001, 'No existe el menú padre EXPERTICIA AL CLIENTE.', 1;

SELECT TOP (1) @IdFirmaElectronica = id
FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK)
WHERE tipo = 'EXPERTICIA'
  AND (
      url = '~/GestionTributaria/firmaelectronica.aspx'
      OR descripcion IN ('FIRMA ELECTRÓNICA', 'FIRMA ELECTRONICA')
  )
ORDER BY id;

IF @IdFirmaElectronica IS NULL
BEGIN
    SELECT @SiguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK);

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (
        @SiguienteId,
        @IdPadreServicioCliente,
        'FIRMA ELECTRÓNICA',
        '~/GestionTributaria/firmaelectronica.aspx',
        @IdPadreServicioCliente,
        'EXPERTICIA'
    );
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre = @IdPadreServicioCliente,
        descripcion = 'FIRMA ELECTRÓNICA',
        url = '~/GestionTributaria/firmaelectronica.aspx',
        padreArbol = @IdPadreServicioCliente,
        tipo = 'EXPERTICIA'
    WHERE id = @IdFirmaElectronica;
END;

COMMIT TRANSACTION;
