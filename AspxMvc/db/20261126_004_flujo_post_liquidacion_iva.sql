-- ============================================================================
-- Script propuesto (NO EJECUTADO AUTOMATICAMENTE - pendiente autorizacion DBA)
-- Flujo post-liquidacion Servicios 66 y 67 (Cobranzas -> Comercial -> Compensacion -> Contabilidad)
-- Idempotente: verifica existencia de tablas, constraints e indices antes de crear.
-- ============================================================================
SET XACT_ABORT ON;

IF OBJECT_ID('dbo.GTLiquidacionIvaFlujo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTLiquidacionIvaFlujo (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTLiquidacionIvaFlujo PRIMARY KEY,
        TramiteId INT NOT NULL,
        OrdenId INT NOT NULL,
        VentaId INT NOT NULL,
        ClienteId INT NOT NULL,
        ServicioId INT NOT NULL CONSTRAINT CK_GTLiqIvaFlujo_Servicio CHECK (ServicioId IN (66, 67)),
        VersionActual INT NOT NULL CONSTRAINT DF_GTLiqIvaFlujo_VersionActual DEFAULT (1),
        EstadoLiquidacion NVARCHAR(40) NOT NULL CONSTRAINT CK_GTLiqIvaFlujo_EstadoLiq CHECK (
            EstadoLiquidacion IN (
                'LIQUIDACION_PREPARADA',
                'PENDIENTE_COMERCIAL',
                'PENDIENTE_ENVIO_CLIENTE',
                'ENVIADA_CLIENTE',
                'CORRECCION_SOLICITADA',
                'EN_CORRECCION_COBRANZAS',
                'LIQUIDACION_CORREGIDA',
                'ACEPTADA_CLIENTE',
                'CRUCE_AUTORIZADO',
                'FINALIZADO'
            )
        ),
        EstadoCompensacion NVARCHAR(40) NOT NULL CONSTRAINT DF_GTLiqIvaFlujo_EstComp DEFAULT ('PENDIENTE_COMPENSACION') CONSTRAINT CK_GTLiqIvaFlujo_EstComp CHECK (
            EstadoCompensacion IN (
                'PENDIENTE_COMPENSACION',
                'COMPENSACION_EN_PROCESO',
                'COMPENSACION_APLICADA',
                'COMPENSACION_ERROR'
            )
        ),
        EstadoContabilidad NVARCHAR(40) NULL CONSTRAINT CK_GTLiqIvaFlujo_EstConta CHECK (
            EstadoContabilidad IS NULL OR EstadoContabilidad IN (
                'PAGO_PENDIENTE',
                'PAGO_EN_REVISION',
                'PAGO_OBSERVADO',
                'PAGO_AUTORIZADO',
                'TRANSFERENCIA_EN_PROCESO',
                'TRANSFERENCIA_FALLIDA',
                'TRANSFERENCIA_REALIZADA'
            )
        ),
        VendedorAsignadoId INT NULL,
        UsuarioRemitenteCobranzaId INT NULL,
        FechaPrimeraRemision DATETIME NULL,
        FechaUltimaRemision DATETIME NULL,
        FechaAceptacionCliente DATETIME NULL,
        UsuarioAceptacionId INT NULL,
        FechaAutorizacionCruce DATETIME NULL,
        UsuarioAutorizaCruceId INT NULL,
        FechaFinalizacion DATETIME NULL,
        UsuarioFinalizacionId INT NULL,
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_GTLiqIvaFlujo_FechaCreacion DEFAULT (GETDATE()),
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_GTLiqIvaFlujo_FechaActualizacion DEFAULT (GETDATE()),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_GTLiqIvaFlujo_TramiteId UNIQUE (TramiteId),
        CONSTRAINT UQ_GTLiqIvaFlujo_OrdenId UNIQUE (OrdenId)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.GTLiquidacionIvaFlujo') AND name = 'IX_GTLiqIvaFlujo_Estados')
    CREATE NONCLUSTERED INDEX IX_GTLiqIvaFlujo_Estados
        ON dbo.GTLiquidacionIvaFlujo (EstadoLiquidacion, EstadoContabilidad, ServicioId)
        INCLUDE (VentaId, ClienteId, VendedorAsignadoId, VersionActual);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.GTLiquidacionIvaFlujo') AND name = 'IX_GTLiqIvaFlujo_Vendedor')
    CREATE NONCLUSTERED INDEX IX_GTLiqIvaFlujo_Vendedor
        ON dbo.GTLiquidacionIvaFlujo (VendedorAsignadoId, EstadoLiquidacion)
        INCLUDE (TramiteId, OrdenId, VentaId, ClienteId, ServicioId);

IF OBJECT_ID('dbo.GTLiquidacionIvaVersion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTLiquidacionIvaVersion (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTLiquidacionIvaVersion PRIMARY KEY,
        FlujoId INT NOT NULL CONSTRAINT FK_GTLiqIvaVer_Flujo FOREIGN KEY REFERENCES dbo.GTLiquidacionIvaFlujo(Id),
        VersionNumero INT NOT NULL CONSTRAINT CK_GTLiqIvaVer_Num CHECK (VersionNumero >= 1),
        EsVigente BIT NOT NULL CONSTRAINT DF_GTLiqIvaVer_Vigente DEFAULT (1),
        EstadoVersion NVARCHAR(30) NOT NULL CONSTRAINT CK_GTLiqIvaVer_Estado CHECK (
            EstadoVersion IN ('VIGENTE', 'ACEPTADA', 'RECHAZADA_CORRECCION', 'OBSOLETA')
        ),
        ValorSolicitadoSri DECIMAL(18,2) NOT NULL,
        ValorAprobadoSri DECIMAL(18,2) NOT NULL,
        ValorNetoSri DECIMAL(18,2) NOT NULL,
        PorcentajeHonorarios DECIMAL(6,2) NOT NULL,
        HonorariosTotales DECIMAL(18,2) NOT NULL,
        DescuentoMonto DECIMAL(18,2) NOT NULL,
        PagosPrevios DECIMAL(18,2) NOT NULL,
        SaldoHonorarioBase DECIMAL(18,2) NOT NULL,
        TotalDeudasCompensar DECIMAL(18,2) NOT NULL,
        ValorNetoTransferir DECIMAL(18,2) NOT NULL CONSTRAINT CK_GTLiqIvaVer_Neto CHECK (ValorNetoTransferir >= 0),
        BancoBeneficiario NVARCHAR(120) NOT NULL,
        TipoCuentaBeneficiario NVARCHAR(30) NOT NULL,
        NumeroCuentaBeneficiario NVARCHAR(60) NOT NULL,
        BeneficiarioTitular NVARCHAR(200) NULL,
        BeneficiarioDocumento NVARCHAR(30) NULL,
        RutaPdf NVARCHAR(400) NULL,
        AtencionPdfId INT NULL,
        HashPdfSha256 NVARCHAR(128) NULL,
        MotivoCorreccion NVARCHAR(1000) NULL,
        AceptadaCliente BIT NOT NULL CONSTRAINT DF_GTLiqIvaVer_Aceptada DEFAULT (0),
        FechaAceptacion DATETIME NULL,
        UsuarioAceptacionId INT NULL,
        AtencionRespaldoAceptacionId INT NULL,
        RutaRespaldoAceptacion NVARCHAR(400) NULL,
        ObservacionAceptacion NVARCHAR(1000) NULL,
        ObservacionCobranza NVARCHAR(1000) NULL,
        UsuarioCreadorId INT NOT NULL,
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_GTLiqIvaVer_FechaCreacion DEFAULT (GETDATE()),
        CONSTRAINT UQ_GTLiqIvaVer_FlujoVersion UNIQUE (FlujoId, VersionNumero)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.GTLiquidacionIvaVersion') AND name = 'UX_GTLiqIvaVer_VigentePorFlujo')
    CREATE UNIQUE NONCLUSTERED INDEX UX_GTLiqIvaVer_VigentePorFlujo
        ON dbo.GTLiquidacionIvaVersion (FlujoId)
        WHERE EsVigente = 1;

IF OBJECT_ID('dbo.GTLiquidacionIvaCompensacionDetalle', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTLiquidacionIvaCompensacionDetalle (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTLiquidacionIvaCompensacionDetalle PRIMARY KEY,
        FlujoId INT NOT NULL CONSTRAINT FK_GTLiqIvaComp_Flujo FOREIGN KEY REFERENCES dbo.GTLiquidacionIvaFlujo(Id),
        VersionNumero INT NOT NULL,
        IdDocumentoCartera INT NOT NULL,
        IdVentaOrigen INT NULL,
        NumeroDocumento NVARCHAR(100) NULL,
        EsDeudaPrincipal BIT NOT NULL CONSTRAINT DF_GTLiqIvaComp_Principal DEFAULT (0),
        SaldoAntes DECIMAL(18,2) NOT NULL,
        MontoAplicado DECIMAL(18,2) NOT NULL CONSTRAINT CK_GTLiqIvaComp_Monto CHECK (MontoAplicado > 0),
        SaldoDespues DECIMAL(18,2) NOT NULL CONSTRAINT CK_GTLiqIvaComp_SaldoDesp CHECK (SaldoDespues >= 0),
        IdCobranzaPago INT NULL,
        IdPagoValidacion INT NULL,
        Estado NVARCHAR(20) NOT NULL CONSTRAINT DF_GTLiqIvaComp_Estado DEFAULT ('APLICADA') CONSTRAINT CK_GTLiqIvaComp_Estado CHECK (
            Estado IN ('PENDIENTE', 'APLICADA', 'REVERTIDA', 'ERROR')
        ),
        MensajeError NVARCHAR(1000) NULL,
        UsuarioAplicacionId INT NULL,
        FechaAplicacion DATETIME NOT NULL CONSTRAINT DF_GTLiqIvaComp_Fecha DEFAULT (GETDATE()),
        CONSTRAINT UQ_GTLiqIvaComp_FlujoVerDoc UNIQUE (FlujoId, VersionNumero, IdDocumentoCartera)
    );
END;

IF OBJECT_ID('dbo.GTLiquidacionIvaInstruccionPago', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTLiquidacionIvaInstruccionPago (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTLiquidacionIvaInstruccionPago PRIMARY KEY,
        FlujoId INT NOT NULL CONSTRAINT FK_GTLiqIvaInst_Flujo FOREIGN KEY REFERENCES dbo.GTLiquidacionIvaFlujo(Id),
        VersionAceptada INT NOT NULL,
        ClienteId INT NOT NULL,
        VentaId INT NOT NULL,
        OrdenId INT NOT NULL,
        TramiteId INT NOT NULL,
        ServicioId INT NOT NULL CONSTRAINT CK_GTLiqIvaInst_Servicio CHECK (ServicioId IN (66, 67)),
        MontoNetoTransferir DECIMAL(18,2) NOT NULL CONSTRAINT CK_GTLiqIvaInst_Monto CHECK (MontoNetoTransferir >= 0),
        BancoDestino NVARCHAR(120) NOT NULL,
        TipoCuentaDestino NVARCHAR(30) NOT NULL,
        NumeroCuentaDestino NVARCHAR(60) NOT NULL,
        BeneficiarioNombre NVARCHAR(200) NOT NULL,
        BeneficiarioRucCedula NVARCHAR(30) NOT NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_GTLiqIvaInst_Estado DEFAULT ('PAGO_PENDIENTE') CONSTRAINT CK_GTLiqIvaInst_Estado CHECK (
            Estado IN (
                'PAGO_PENDIENTE',
                'PAGO_EN_REVISION',
                'PAGO_OBSERVADO',
                'PAGO_AUTORIZADO',
                'TRANSFERENCIA_EN_PROCESO',
                'TRANSFERENCIA_FALLIDA',
                'TRANSFERENCIA_REALIZADA',
                'ANULADA'
            )
        ),
        UsuarioGeneraId INT NOT NULL,
        FechaGeneracion DATETIME NOT NULL CONSTRAINT DF_GTLiqIvaInst_FechaGen DEFAULT (GETDATE()),
        UsuarioRevisaContabilidadId INT NULL,
        FechaRevisionContabilidad DATETIME NULL,
        ObservacionContabilidad NVARCHAR(1000) NULL,
        UsuarioAutorizaPagoId INT NULL,
        FechaAutorizacionPago DATETIME NULL,
        EntidadBancariaPagoCodigo INT NULL,
        ReferenciaTransferencia NVARCHAR(120) NULL,
        FechaTransferencia DATE NULL,
        MontoTransferidoConfirmado DECIMAL(18,2) NULL,
        AtencionComprobantePagoId INT NULL,
        RutaComprobantePago NVARCHAR(400) NULL,
        UsuarioConfirmaTransferenciaId INT NULL,
        FechaConfirmacionTransferencia DATETIME NULL,
        -- Pendiente de parametrizacion contable formal en CONTCONFIGASIENTOS (Regla 7)
        IdAsientoContable INT NULL,
        RowVersion ROWVERSION NOT NULL
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.GTLiquidacionIvaInstruccionPago') AND name = 'UX_GTLiqIvaInst_ActivaPorFlujo')
    CREATE UNIQUE NONCLUSTERED INDEX UX_GTLiqIvaInst_ActivaPorFlujo
        ON dbo.GTLiquidacionIvaInstruccionPago (FlujoId)
        WHERE Estado <> 'ANULADA';

IF OBJECT_ID('dbo.GTLiquidacionIvaIntentoTransferencia', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTLiquidacionIvaIntentoTransferencia (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTLiquidacionIvaIntentoTransferencia PRIMARY KEY,
        InstruccionPagoId INT NOT NULL CONSTRAINT FK_GTLiqIvaIntento_Inst FOREIGN KEY REFERENCES dbo.GTLiquidacionIvaInstruccionPago(Id),
        NumeroIntento INT NOT NULL,
        Resultado NVARCHAR(30) NOT NULL CONSTRAINT CK_GTLiqIvaIntento_Res CHECK (Resultado IN ('EN_PROCESO', 'FALLIDA', 'EXITOSA')),
        EntidadBancariaCodigo INT NULL,
        Referencia NVARCHAR(120) NULL,
        FechaOperacion DATETIME NOT NULL CONSTRAINT DF_GTLiqIvaIntento_Fecha DEFAULT (GETDATE()),
        MontoIntentado DECIMAL(18,2) NOT NULL,
        MotivoFallo NVARCHAR(1000) NULL,
        RutaComprobante NVARCHAR(400) NULL,
        AtencionComprobanteId INT NULL,
        UsuarioId INT NOT NULL
    );
END;

IF OBJECT_ID('dbo.GTLiquidacionIvaHistorial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTLiquidacionIvaHistorial (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTLiquidacionIvaHistorial PRIMARY KEY,
        FlujoId INT NOT NULL CONSTRAINT FK_GTLiqIvaHist_Flujo FOREIGN KEY REFERENCES dbo.GTLiquidacionIvaFlujo(Id),
        VersionNumero INT NULL,
        AreaActor NVARCHAR(30) NOT NULL,
        Accion NVARCHAR(60) NOT NULL,
        EstadoAnterior NVARCHAR(60) NULL,
        EstadoNuevo NVARCHAR(60) NULL,
        Detalle NVARCHAR(2000) NULL,
        UsuarioId INT NOT NULL,
        Fecha DATETIME NOT NULL CONSTRAINT DF_GTLiqIvaHist_Fecha DEFAULT (GETDATE())
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.GTLiquidacionIvaHistorial') AND name = 'IX_GTLiqIvaHist_FlujoFecha')
    CREATE NONCLUSTERED INDEX IX_GTLiqIvaHist_FlujoFecha
        ON dbo.GTLiquidacionIvaHistorial (FlujoId, Fecha DESC);

-- NOTA DE PARAMETRIZACION CONTABLE PENDIENTE (NO EJECUTAR SIN DEFINICION DE CONTABILIDAD):
-- CONTCONFIGASIENTOS no contiene codigoOperacion = 'DEVOLUCION_IVA_PAGO_CLIENTE'.
-- Cuando Contabilidad defina la cuenta puente/pasivo de debito y las reglas por banco (1010103001 / 1010103002),
-- registrar la regla en dbo.CONTCONFIGASIENTOS antes de habilitar contabilizacion automatica en IdAsientoContable.
