-- ============================================================================
-- SCRIPT 2: MODULO DE REFERIDOS Y BENEFICIO DEL 5% SIN IVA
-- Reglas:
--   - Beneficio = 5% de GTCLIENTESSERVICIOS.valor (base antes de IVA)
--   - Vigencia de 1 anio (365 dias / DATEADD(YEAR, 1, FechaGeneracion))
--   - Modalidad A: DESCUENTO (en contratacion/renovacion de servicios)
--   - Modalidad B: CREDITO_SALDO (saldo a favor para otro servicio)
--   - Integridad: 1 beneficio por venta (UQ VentaOrigenId), sin auto-referido,
--     control de saldo disponible, caducidad y trazabilidad de consumos.
-- Uso: Ejecutar manualmente primero en LOCAL.
-- ============================================================================

IF OBJECT_ID('dbo.GTReferidoBeneficio', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTReferidoBeneficio (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTReferidoBeneficio PRIMARY KEY,
        ClienteReferenteId INT NOT NULL,
        ClienteReferidoId INT NOT NULL,
        VentaOrigenId INT NOT NULL,
        FechaGeneracion DATE NOT NULL,
        BaseSinIva DECIMAL(18,2) NOT NULL,
        PorcentajeAplicado DECIMAL(5,2) NOT NULL CONSTRAINT DF_GTReferidoBeneficio_Porcentaje DEFAULT (5.00),
        MontoGenerado DECIMAL(18,2) NOT NULL,
        FechaVencimiento DATE NOT NULL,
        ModalidadElegida VARCHAR(20) NULL, -- NULL hasta eleccion | 'DESCUENTO' | 'CREDITO_SALDO'
        MontoConsumido DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTReferidoBeneficio_Consumido DEFAULT (0.00),
        SaldoDisponible AS (CONVERT(DECIMAL(18,2), MontoGenerado - MontoConsumido)) PERSISTED,
        Estado VARCHAR(25) NOT NULL CONSTRAINT DF_GTReferidoBeneficio_Estado DEFAULT ('PENDIENTE_ELECCION'),
            -- 'PENDIENTE_ELECCION' | 'VIGENTE' | 'CONSUMIDO' | 'CADUCADO' | 'ANULADO'
        Observacion VARCHAR(500) NULL,
        MotivoAnulacion VARCHAR(300) NULL,
        UsuarioRegistroId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTReferidoBeneficio_FechaReg DEFAULT (GETDATE()),
        UsuarioActualizacionId INT NULL,
        FechaActualizacion DATETIME NULL,

        CONSTRAINT FK_GTReferidoBeneficio_Referente FOREIGN KEY (ClienteReferenteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_GTReferidoBeneficio_Referido FOREIGN KEY (ClienteReferidoId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_GTReferidoBeneficio_VentaOrigen FOREIGN KEY (VentaOrigenId) REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        CONSTRAINT UQ_GTReferidoBeneficio_VentaOrigen UNIQUE (VentaOrigenId),
        CONSTRAINT CK_GTReferidoBeneficio_NoAutoReferido CHECK (ClienteReferenteId <> ClienteReferidoId),
        CONSTRAINT CK_GTReferidoBeneficio_Montos CHECK (BaseSinIva > 0 AND PorcentajeAplicado > 0 AND MontoGenerado > 0 AND MontoConsumido >= 0 AND MontoConsumido <= MontoGenerado),
        CONSTRAINT CK_GTReferidoBeneficio_Modalidad CHECK (ModalidadElegida IS NULL OR ModalidadElegida IN ('DESCUENTO', 'CREDITO_SALDO')),
        CONSTRAINT CK_GTReferidoBeneficio_Estado CHECK (Estado IN ('PENDIENTE_ELECCION', 'VIGENTE', 'CONSUMIDO', 'CADUCADO', 'ANULADO'))
    );

    CREATE INDEX IX_GTReferidoBeneficio_Referente ON dbo.GTReferidoBeneficio(ClienteReferenteId, Estado, FechaVencimiento);
    CREATE INDEX IX_GTReferidoBeneficio_Referido ON dbo.GTReferidoBeneficio(ClienteReferidoId);
END
GO

IF OBJECT_ID('dbo.GTReferidoBeneficioConsumo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTReferidoBeneficioConsumo (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTReferidoBeneficioConsumo PRIMARY KEY,
        BeneficioId INT NOT NULL,
        VentaAplicadaId INT NULL,
        ServicioId INT NULL,
        ModalidadAplicada VARCHAR(20) NOT NULL, -- 'DESCUENTO' | 'CREDITO_SALDO'
        MontoAplicado DECIMAL(18,2) NOT NULL,
        FechaAplicacion DATETIME NOT NULL CONSTRAINT DF_GTReferidoBeneficioConsumo_Fecha DEFAULT (GETDATE()),
        UsuarioId INT NULL,
        Observacion VARCHAR(500) NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_GTReferidoBeneficioConsumo_Estado DEFAULT ('APLICADO'), -- 'APLICADO' | 'REVERSADO'

        CONSTRAINT FK_GTReferidoConsumo_Beneficio FOREIGN KEY (BeneficioId) REFERENCES dbo.GTReferidoBeneficio(Id),
        CONSTRAINT FK_GTReferidoConsumo_Venta FOREIGN KEY (VentaAplicadaId) REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        CONSTRAINT FK_GTReferidoConsumo_Servicio FOREIGN KEY (ServicioId) REFERENCES dbo.GTSERVICIOS(idServicio),
        CONSTRAINT CK_GTReferidoConsumo_Monto CHECK (MontoAplicado > 0),
        CONSTRAINT CK_GTReferidoConsumo_Modalidad CHECK (ModalidadAplicada IN ('DESCUENTO', 'CREDITO_SALDO')),
        CONSTRAINT CK_GTReferidoConsumo_Estado CHECK (Estado IN ('APLICADO', 'REVERSADO'))
    );

    CREATE INDEX IX_GTReferidoConsumo_Beneficio ON dbo.GTReferidoBeneficioConsumo(BeneficioId, Estado);
END
GO
