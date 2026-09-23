SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @IdPadreServicioCliente INT;
DECLARE @IdFacturacionElectronica INT;
DECLARE @SiguienteId INT;

SELECT TOP (1) @IdPadreServicioCliente = id
FROM dbo.MENU
WHERE tipo = 'EXPERTICIA'
  AND descripcion = 'EXPERTICIA AL CLIENTE'
ORDER BY id;

IF @IdPadreServicioCliente IS NULL
    THROW 50001, 'No existe el menú padre EXPERTICIA AL CLIENTE.', 1;

SELECT TOP (1) @IdFacturacionElectronica = id
FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK)
WHERE tipo = 'EXPERTICIA'
  AND (
      url = '~/GestionTributaria/FacturacionElectronica.aspx'
      OR descripcion IN ('FACTURACIÓN ELECTRÓNICA', 'FACTURACION ELECTRONICA')
  )
ORDER BY id;

IF @IdFacturacionElectronica IS NULL
BEGIN
    SELECT @SiguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK);

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (
        @SiguienteId,
        @IdPadreServicioCliente,
        'FACTURACIÓN ELECTRÓNICA',
        '~/GestionTributaria/FacturacionElectronica.aspx',
        @IdPadreServicioCliente,
        'EXPERTICIA'
    );
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre = @IdPadreServicioCliente,
        descripcion = 'FACTURACIÓN ELECTRÓNICA',
        url = '~/GestionTributaria/FacturacionElectronica.aspx',
        padreArbol = @IdPadreServicioCliente,
        tipo = 'EXPERTICIA'
    WHERE id = @IdFacturacionElectronica;
END;

COMMIT TRANSACTION;
