SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.VentaPaqueteFacturacion','U') IS NULL
BEGIN
    CREATE TABLE dbo.VentaPaqueteFacturacion(
        VentaId INT NOT NULL PRIMARY KEY,
        NombrePdf NVARCHAR(260) NULL,
        DocumentoPdf VARBINARY(MAX) NULL,
        PuntoEmision NVARCHAR(30) NOT NULL DEFAULT '',
        PuntoEstablecimiento NVARCHAR(30) NOT NULL DEFAULT '',
        Secuencia NVARCHAR(50) NOT NULL DEFAULT '',
        FirmaElectronica BIT NOT NULL DEFAULT 0,
        Clave BIT NOT NULL DEFAULT 0,
        ActualizadoPor INT NOT NULL,
        FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
    );
END;
IF OBJECT_ID('dbo.VentasObservacionesHistorial','U') IS NULL
BEGIN
    CREATE TABLE dbo.VentasObservacionesHistorial(
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        VentaId INT NOT NULL,
        Fecha DATETIME2(3) NOT NULL DEFAULT GETDATE(),
        Movimiento VARCHAR(12) NOT NULL CHECK (Movimiento='OBSERVACION'),
        AreaOrigen NVARCHAR(50) NOT NULL,
        AreaDestino NVARCHAR(50) NOT NULL,
        Motivo NVARCHAR(MAX) NOT NULL,
        UsuarioId INT NOT NULL,
        UsuarioNombre NVARCHAR(200) NOT NULL,
        PerfilNombre NVARCHAR(200) NOT NULL,
        Proceso NVARCHAR(200) NOT NULL,
        Cliente NVARCHAR(500) NOT NULL,
        Servicio NVARCHAR(500) NOT NULL
    );
    CREATE INDEX IX_VentasObservacionesHistorial_Venta ON dbo.VentasObservacionesHistorial(VentaId,Fecha DESC,Id DESC);
END;
INSERT dbo.VentasObservacionesHistorial(VentaId,Movimiento,AreaOrigen,AreaDestino,Motivo,UsuarioId,UsuarioNombre,PerfilNombre,Proceso,Cliente,Servicio)
SELECT V.sec,'OBSERVACION',N'Servicio al Cliente',N'Servicio al Cliente',
    N'Observación previa incorporada al historial: '+V.Observacion,0,N'Registro anterior',N'',
    ISNULL(V.proceso,''),ISNULL(C.nombreRazonSocial,''),ISNULL(S.descripcion,'')
FROM GTCLIENTESSERVICIOS V INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
LEFT JOIN CLIENTES C ON C.codCliente=V.idCliente
WHERE S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA','PAQUETE DE FACTURACION','FIRMA ELECTRONICA')
    AND NULLIF(LTRIM(RTRIM(V.Observacion)),'') IS NOT NULL
    AND NOT EXISTS(SELECT 1 FROM dbo.VentasObservacionesHistorial H WHERE H.VentaId=V.sec);
COMMIT;
