IF OBJECT_ID('dbo.CobranzaBitacoraDiaria', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaBitacoraDiaria
    (
        IdCierreDia INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        FechaCierre DATE NOT NULL,
        ResponsableCobranzaId INT NULL,
        UsuarioCierre INT NULL,
        TotalPagos INT NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_TotalPagos DEFAULT (0),
        MontoRecuperado DECIMAL(18,2) NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_Monto DEFAULT (0),
        PromesasCreadas INT NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_Promesas DEFAULT (0),
        PromesasIncumplidas INT NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_PromesasInc DEFAULT (0),
        GestionesRealizadas INT NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_Gestiones DEFAULT (0),
        ClientesContactados INT NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_Clientes DEFAULT (0),
        PendientesManana INT NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_Pendientes DEFAULT (0),
        Observacion NVARCHAR(500) NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_CobranzaBitacoraDiaria_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaBitacoraDiaria_FechaResponsable' AND object_id = OBJECT_ID('dbo.CobranzaBitacoraDiaria'))
BEGIN
    CREATE INDEX IX_CobranzaBitacoraDiaria_FechaResponsable
        ON dbo.CobranzaBitacoraDiaria (FechaCierre DESC, ResponsableCobranzaId, FechaRegistro DESC);
END;
GO

DECLARE @idPadreCobranza INT;
DECLARE @siguienteId INT;

SELECT @idPadreCobranza = id
FROM dbo.MENU
WHERE tipo = 'COBRANZA'
  AND descripcion = 'Modulo Cobranza';

IF @idPadreCobranza IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Cierre del dia' AND url = '~/GestionTributaria/Cobranza/CierreDia.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Cierre del dia', '~/GestionTributaria/Cobranza/CierreDia.aspx', @idPadreCobranza, 'COBRANZA');
END;
GO
