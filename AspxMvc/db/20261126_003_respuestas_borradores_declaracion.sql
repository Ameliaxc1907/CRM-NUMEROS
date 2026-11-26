IF OBJECT_ID('dbo.VentaDeclaracionRespuesta', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.VentaDeclaracionRespuesta
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_VentaDeclaracionRespuesta PRIMARY KEY,
        BorradorId int NOT NULL CONSTRAINT FK_VentaDeclaracionRespuesta_Borrador REFERENCES dbo.VentaDeclaracionBorrador(Id),
        Estado varchar(32) NOT NULL,
        Motivo nvarchar(1000) NULL,
        FechaPrevista date NULL,
        AutorId int NOT NULL,
        FechaUtc datetime2(0) NOT NULL CONSTRAINT DF_VentaDeclaracionRespuesta_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_VentaDeclaracionRespuesta_Estado UNIQUE (BorradorId, Estado),
        CONSTRAINT CK_VentaDeclaracionRespuesta_Estado CHECK (Estado IN ('EN_CORRECCION', 'APLAZADA', 'AUTORIZADA'))
    );
END;
