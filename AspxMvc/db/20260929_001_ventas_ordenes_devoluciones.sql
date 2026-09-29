SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.GTORDENESDEVOLUCIONES', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTORDENESDEVOLUCIONES
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTORDENESDEVOLUCIONES PRIMARY KEY,
        VentaId INT NOT NULL,
        Estado VARCHAR(20) NOT NULL,
        FechaDesde DATE NOT NULL,
        FechaHasta DATE NOT NULL,
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_GTORDENESDEVOLUCIONES_FechaCreacion DEFAULT(GETDATE()),
        CreadoPor INT NOT NULL,
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_GTORDENESDEVOLUCIONES_FechaActualizacion DEFAULT(GETDATE()),
        ActualizadoPor INT NOT NULL,
        CONSTRAINT UQ_GTORDENESDEVOLUCIONES_Venta UNIQUE (VentaId),
        CONSTRAINT FK_GTORDENESDEVOLUCIONES_Venta FOREIGN KEY (VentaId) REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        CONSTRAINT CK_GTORDENESDEVOLUCIONES_Estado CHECK (Estado IN ('PREANALISIS','PROCESAR','CANCELAR','FINALIZADO')),
        CONSTRAINT CK_GTORDENESDEVOLUCIONES_Periodo CHECK (FechaDesde <= FechaHasta)
    );

    CREATE INDEX IX_GTORDENESDEVOLUCIONES_Estado
        ON dbo.GTORDENESDEVOLUCIONES (Estado, FechaCreacion DESC);
END;

DECLARE @PadreVentas INT;
DECLARE @PadreAnalisis INT;
DECLARE @MenuVenta INT;
DECLARE @MenuOrdenes INT;

SELECT TOP (1) @PadreVentas=id
FROM dbo.MENU
WHERE tipo='COMERCIAL' AND UPPER(LTRIM(RTRIM(descripcion)))='VENTAS'
ORDER BY id;

SELECT TOP (1) @PadreAnalisis=id
FROM dbo.MENU
WHERE tipo='ANALISIS' AND UPPER(LTRIM(RTRIM(descripcion))) IN ('ANALISIS','ANÁLISIS')
ORDER BY id;

IF @PadreVentas IS NULL
    THROW 50001, 'No se encontró el menú padre VENTAS de Comercial.', 1;
IF @PadreAnalisis IS NULL
    THROW 50002, 'No se encontró el menú padre ANÁLISIS.', 1;

SELECT TOP (1) @MenuVenta=id
FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK)
WHERE UPPER(LTRIM(RTRIM(descripcion)))='VENTA DEVOLUCIONES'
   OR LOWER(LTRIM(RTRIM(url))) IN ('gestiontributaria/ventadevoluciones.aspx','~/gestiontributaria/ventadevoluciones.aspx');

IF @MenuVenta IS NULL
BEGIN
    SELECT @MenuVenta=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT INTO dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@MenuVenta,@PadreVentas,'VENTA DEVOLUCIONES','GestionTributaria/ventadevoluciones.aspx',@PadreVentas,'COMERCIAL');
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre=@PadreVentas,descripcion='VENTA DEVOLUCIONES',url='GestionTributaria/ventadevoluciones.aspx',padreArbol=@PadreVentas,tipo='COMERCIAL'
    WHERE id=@MenuVenta;
END;

SELECT TOP (1) @MenuOrdenes=id
FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK)
WHERE UPPER(LTRIM(RTRIM(descripcion)))='ORDENES DEVOLUCIONES'
   OR LOWER(LTRIM(RTRIM(url))) IN ('gestiontributaria/ordenesdevoluciones.aspx','~/gestiontributaria/ordenesdevoluciones.aspx');

IF @MenuOrdenes IS NULL
BEGIN
    SELECT @MenuOrdenes=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT INTO dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@MenuOrdenes,@PadreAnalisis,'ORDENES DEVOLUCIONES','GestionTributaria/ordenesdevoluciones.aspx',@PadreAnalisis,'ANALISIS');
END
ELSE
BEGIN
    UPDATE dbo.MENU
    SET padre=@PadreAnalisis,descripcion='ORDENES DEVOLUCIONES',url='GestionTributaria/ordenesdevoluciones.aspx',padreArbol=@PadreAnalisis,tipo='ANALISIS'
    WHERE id=@MenuOrdenes;
END;

COMMIT TRANSACTION;

SELECT id,padre,descripcion,url,padreArbol,tipo
FROM dbo.MENU
WHERE id IN (@MenuVenta,@MenuOrdenes)
ORDER BY id;
