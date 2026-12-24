-- ============================================================================
-- SCRIPT 4: GESTION NORMALIZADA DE REFERIDOS (CLIENTE / ASESOR / EXTERNO)
-- Uso: Ejecutar manualmente en LOCAL (no ejecutado por el asistente).
-- Reglas:
--   - Un referido externo NO se inserta en dbo.CLIENTES.
--   - Un asesor se vincula a dbo.VENDEDOR(sec), NO se crea en CLIENTES.
--   - Un cliente existente se vincula a dbo.CLIENTES(codCliente).
--   - Diferencia explicitamente Referente (quien recomienda) de Referido.
--   - Permite vincular un referido externo cuando luego se crea como cliente.
-- ============================================================================

IF OBJECT_ID('dbo.GTReferidoExterno', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTReferidoExterno (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTReferidoExterno PRIMARY KEY,
        NombreCompleto VARCHAR(200) NOT NULL,
        Identificacion VARCHAR(20) NULL,
        Telefono VARCHAR(50) NULL,
        Correo VARCHAR(150) NULL,
        Parentesco VARCHAR(60) NULL,
        Observacion VARCHAR(500) NULL,
        ClienteVinculadoId INT NULL,
        FechaVinculacion DATETIME NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_GTReferidoExterno_Estado DEFAULT ('ACTIVO'),
            -- 'ACTIVO' | 'VINCULADO' | 'INACTIVO'
        UsuarioRegistroId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTReferidoExterno_FechaReg DEFAULT (GETDATE()),
        UsuarioVinculacionId INT NULL,

        CONSTRAINT FK_GTReferidoExterno_ClienteVinculado FOREIGN KEY (ClienteVinculadoId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT CK_GTReferidoExterno_Estado CHECK (Estado IN ('ACTIVO', 'VINCULADO', 'INACTIVO'))
    );

    CREATE UNIQUE INDEX UX_GTReferidoExterno_Identificacion
        ON dbo.GTReferidoExterno(Identificacion)
        WHERE Identificacion IS NOT NULL AND Identificacion <> '';

    CREATE INDEX IX_GTReferidoExterno_ClienteVinculado ON dbo.GTReferidoExterno(ClienteVinculadoId);
END
GO

IF OBJECT_ID('dbo.GTReferidoRelacion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTReferidoRelacion (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTReferidoRelacion PRIMARY KEY,
        ClienteId INT NOT NULL, -- Cliente titular de la ficha donde se registra
        TipoReferente VARCHAR(20) NOT NULL, -- 'CLIENTE' | 'ASESOR'
        ReferenteClienteId INT NULL,
        ReferenteVendedorId INT NULL,
        TipoReferido VARCHAR(20) NOT NULL, -- 'CLIENTE' | 'ASESOR' | 'EXTERNO'
        ReferidoClienteId INT NULL,
        ReferidoVendedorId INT NULL,
        ReferidoExternoId INT NULL,
        Parentesco VARCHAR(60) NULL,
        Observacion VARCHAR(500) NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_GTReferidoRelacion_Estado DEFAULT ('ACTIVO'),
            -- 'ACTIVO' | 'VINCULADO' | 'INACTIVO'
        UsuarioRegistroId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTReferidoRelacion_FechaReg DEFAULT (GETDATE()),

        CONSTRAINT FK_GTReferidoRelacion_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_GTReferidoRelacion_RefeCli FOREIGN KEY (ReferenteClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_GTReferidoRelacion_RefeVend FOREIGN KEY (ReferenteVendedorId) REFERENCES dbo.VENDEDOR(sec),
        CONSTRAINT FK_GTReferidoRelacion_RefdCli FOREIGN KEY (ReferidoClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_GTReferidoRelacion_RefdVend FOREIGN KEY (ReferidoVendedorId) REFERENCES dbo.VENDEDOR(sec),
        CONSTRAINT FK_GTReferidoRelacion_RefdExt FOREIGN KEY (ReferidoExternoId) REFERENCES dbo.GTReferidoExterno(Id),

        CONSTRAINT CK_GTReferidoRelacion_TipoRefe CHECK (
            (TipoReferente = 'CLIENTE' AND ReferenteClienteId IS NOT NULL AND ReferenteVendedorId IS NULL) OR
            (TipoReferente = 'ASESOR'  AND ReferenteVendedorId IS NOT NULL AND ReferenteClienteId IS NULL)
        ),
        CONSTRAINT CK_GTReferidoRelacion_TipoRefd CHECK (
            (TipoReferido = 'CLIENTE' AND ReferidoClienteId IS NOT NULL AND ReferidoVendedorId IS NULL AND ReferidoExternoId IS NULL) OR
            (TipoReferido = 'ASESOR'  AND ReferidoVendedorId IS NOT NULL AND ReferidoClienteId IS NULL AND ReferidoExternoId IS NULL) OR
            (TipoReferido = 'EXTERNO' AND ReferidoExternoId IS NOT NULL AND ReferidoClienteId IS NULL AND ReferidoVendedorId IS NULL)
        ),
        CONSTRAINT CK_GTReferidoRelacion_NoAutoRef CHECK (
            NOT (TipoReferente = 'CLIENTE' AND TipoReferido = 'CLIENTE' AND ReferenteClienteId = ReferidoClienteId) AND
            NOT (TipoReferente = 'ASESOR'  AND TipoReferido = 'ASESOR'  AND ReferenteVendedorId = ReferidoVendedorId)
        ),
        CONSTRAINT CK_GTReferidoRelacion_Estado CHECK (Estado IN ('ACTIVO', 'VINCULADO', 'INACTIVO'))
    );

    CREATE UNIQUE INDEX UX_GTReferidoRelacion_RefeCli_RefdCli
        ON dbo.GTReferidoRelacion(ReferenteClienteId, ReferidoClienteId)
        WHERE TipoReferente = 'CLIENTE' AND TipoReferido = 'CLIENTE';

    CREATE UNIQUE INDEX UX_GTReferidoRelacion_RefeCli_RefdVend
        ON dbo.GTReferidoRelacion(ReferenteClienteId, ReferidoVendedorId)
        WHERE TipoReferente = 'CLIENTE' AND TipoReferido = 'ASESOR';

    CREATE UNIQUE INDEX UX_GTReferidoRelacion_RefeCli_RefdExt
        ON dbo.GTReferidoRelacion(ReferenteClienteId, ReferidoExternoId)
        WHERE TipoReferente = 'CLIENTE' AND TipoReferido = 'EXTERNO';

    CREATE INDEX IX_GTReferidoRelacion_ClienteId ON dbo.GTReferidoRelacion(ClienteId);
END
GO
