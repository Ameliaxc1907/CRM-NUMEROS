IF OBJECT_ID('dbo.VentaDeclaracionBorrador', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.VentaDeclaracionBorrador
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_VentaDeclaracionBorrador PRIMARY KEY,
        VentaId int NOT NULL CONSTRAINT FK_VentaDeclaracionBorrador_Venta REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        Periodo int NOT NULL,
        Version int NOT NULL,
        Contenido varbinary(max) NOT NULL,
        AutorId int NOT NULL,
        FechaUtc datetime2(0) NOT NULL CONSTRAINT DF_VentaDeclaracionBorrador_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_VentaDeclaracionBorrador_Version UNIQUE (VentaId, Periodo, Version)
    );
END;
