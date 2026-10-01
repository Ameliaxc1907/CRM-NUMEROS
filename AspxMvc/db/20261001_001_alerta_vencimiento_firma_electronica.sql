SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.FacturacionElectronicaGestion', 'FechaAlerta') IS NULL
BEGIN
    ALTER TABLE dbo.FacturacionElectronicaGestion
        ADD FechaAlerta DATE NULL;
END;

UPDATE G
   SET FechaAlerta = DATEADD(DAY, -7, G.FechaVencimiento)
FROM dbo.FacturacionElectronicaGestion G
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = G.VentaId
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FIRMA ELECTRONICA'
  AND G.FechaVencimiento IS NOT NULL
  AND (G.FechaAlerta IS NULL
       OR G.FechaAlerta <> CONVERT(DATE, DATEADD(DAY, -7, G.FechaVencimiento)));

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.FacturacionElectronicaGestion')
      AND name = 'IX_FacturacionElectronicaGestion_FechaAlerta'
)
BEGIN
    CREATE INDEX IX_FacturacionElectronicaGestion_FechaAlerta
        ON dbo.FacturacionElectronicaGestion (FechaAlerta, Estado)
        INCLUDE (VentaId, FechaVencimiento);
END;

COMMIT TRANSACTION;
