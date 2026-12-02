-- Historial de cambios de estado de ventas (GTCLIENTESSERVICIOS)
IF OBJECT_ID('dbo.GTVentaHistorial','U') IS NULL
BEGIN
    CREATE TABLE dbo.GTVentaHistorial (
        Id INT IDENTITY(1,1) NOT NULL,
        VentaId INT NOT NULL,
        EstadoAnterior VARCHAR(50) NULL,
        EstadoNuevo VARCHAR(50) NOT NULL,
        UsuarioId INT NULL,
        Area VARCHAR(30) NULL,
        Detalle NVARCHAR(500) NULL,
        Fecha DATETIME NOT NULL CONSTRAINT DF_GTVentaHistorial_Fecha DEFAULT (GETDATE()),
        CONSTRAINT PK_GTVentaHistorial PRIMARY KEY (Id),
        CONSTRAINT FK_GTVentaHistorial_Venta FOREIGN KEY (VentaId) REFERENCES dbo.GTCLIENTESSERVICIOS(sec)
    );
    CREATE NONCLUSTERED INDEX IX_GTVentaHistorial_VentaId ON dbo.GTVentaHistorial (VentaId, Fecha DESC);
END
GO