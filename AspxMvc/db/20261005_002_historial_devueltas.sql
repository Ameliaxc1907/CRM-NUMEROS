SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.VentasDevueltasHistorial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.VentasDevueltasHistorial (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VentasDevueltasHistorial PRIMARY KEY,
        VentaId int NOT NULL,
        Fecha datetime2(3) NOT NULL CONSTRAINT DF_VentasDevueltasHistorial_Fecha DEFAULT GETDATE(),
        Movimiento varchar(12) NOT NULL,
        AreaOrigen nvarchar(50) NOT NULL,
        AreaDestino nvarchar(50) NOT NULL,
        Motivo nvarchar(max) NOT NULL,
        UsuarioId int NOT NULL,
        UsuarioNombre nvarchar(200) NOT NULL,
        PerfilNombre nvarchar(200) NOT NULL,
        Proceso nvarchar(200) NOT NULL,
        Cliente nvarchar(500) NOT NULL,
        Servicio nvarchar(500) NOT NULL,
        CONSTRAINT CK_VentasDevueltasHistorial_Movimiento CHECK (Movimiento IN ('DEVOLUCION','RETORNO')),
        CONSTRAINT CK_VentasDevueltasHistorial_Motivo CHECK (LEN(LTRIM(RTRIM(Motivo))) > 0)
    );
    CREATE INDEX IX_VentasDevueltasHistorial_Fecha ON dbo.VentasDevueltasHistorial (Fecha DESC, Id DESC);
    CREATE INDEX IX_VentasDevueltasHistorial_Venta ON dbo.VentasDevueltasHistorial (VentaId, Id DESC);
END;

DECLARE @Padre int, @Menu int;
SELECT TOP (1) @Padre=id FROM dbo.MENU
WHERE tipo='EXPERTICIA' AND UPPER(LTRIM(RTRIM(descripcion))) IN ('EXPERTICIA AL CLIENTE','EXPERTICIA AI CLIENTE','SERVICIO AL CLIENTE')
ORDER BY id;
IF @Padre IS NULL THROW 50001, 'No se encontró el menú Servicio al Cliente.', 1;

SELECT TOP (1) @Menu=id FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK)
WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/historialdevueltas.aspx';
IF @Menu IS NULL
BEGIN
    SELECT @Menu=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@Menu,@Padre,'HISTORIAL DEVUELTAS','~/GestionTributaria/HistorialDevueltas.aspx',@Padre,'EXPERTICIA');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.PERFILES WHERE idPerfil=1 AND idMenu=@Menu)
    INSERT dbo.PERFILES (idMenu,idPerfil) VALUES (@Menu,1);

COMMIT TRANSACTION;
