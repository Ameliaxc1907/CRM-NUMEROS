-- Ejecución manual. La aplicación no crea ni modifica la estructura de la base de datos.
-- Una fila por venta (GTCLIENTESSERVICIOS.sec). No se alteran tablas existentes.
CREATE TABLE dbo.GTHERENCIADETALLE
(
    IdClienteServicio INT NOT NULL,
    DatosJson NVARCHAR(MAX) NOT NULL,
    DeclaradoSri BIT NOT NULL CONSTRAINT DF_GTHERENCIADETALLE_Declarado DEFAULT (0),
    FechaDeclaracionSri DATE NULL,
    ComprobanteSri NVARCHAR(500) NULL,
    IdUsuario INT NOT NULL,
    FechaCreacion DATETIME2(0) NOT NULL CONSTRAINT DF_GTHERENCIADETALLE_Creacion DEFAULT (GETDATE()),
    FechaModificacion DATETIME2(0) NOT NULL CONSTRAINT DF_GTHERENCIADETALLE_Modificacion DEFAULT (GETDATE()),
    CONSTRAINT PK_GTHERENCIADETALLE PRIMARY KEY (IdClienteServicio),
    CONSTRAINT CK_GTHERENCIADETALLE_Declaracion CHECK
    (DeclaradoSri = 0 OR (FechaDeclaracionSri IS NOT NULL AND LEN(LTRIM(RTRIM(ComprobanteSri))) > 0 AND ComprobanteSri IS NOT NULL))
);
