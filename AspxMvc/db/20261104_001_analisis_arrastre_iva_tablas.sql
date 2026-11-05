-- ====================================================================================================
-- Script: 20261104_001_analisis_arrastre_iva_tablas.sql
-- Módulo: Gestión Tributaria -> Venta Devoluciones -> Análisis de Arrastre (Servicios 66 y 67)
-- Descripción: Creación de tablas de soporte para el análisis de arrastre de IVA y trazabilidad de retenciones.
-- NOTA OBLIGATORIA: ESTE SCRIPT ES PARA REVISIÓN MANUAL Y CONTROL DE CAMBIOS. NO EJECUTAR DIRECTAMENTE.
-- ====================================================================================================

-- 1. TABLA: GTArrastreIvaPeriodo (Matriz Mensual de Cadena de Arrastre con Versionamiento)
IF OBJECT_ID('dbo.GTArrastreIvaPeriodo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTArrastreIvaPeriodo (
        Id INT IDENTITY(1,1) NOT NULL,
        OrdenId INT NOT NULL,
        Anio INT NOT NULL,
        Mes INT NOT NULL,
        NumeroPeriodoSecuencia INT NOT NULL,
        
        -- Control de Versionamiento y Declaraciones Sustitutivas
        NumeroVersion INT NOT NULL DEFAULT 1,
        EsVersionVigente BIT NOT NULL DEFAULT 1,
        TipoDeclaracion VARCHAR(20) NOT NULL DEFAULT 'ORIGINAL', -- 'ORIGINAL', 'SUSTITUTIVA'
        NumeroFormularioSRI VARCHAR(30) NULL,
        NumeroFormularioSustituye VARCHAR(30) NULL,
        FechaPresentacionSRI DATETIME NULL,
        
        -- Casillas Oficiales Formulario 104 Declaradas
        Dec411 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Ventas gravadas tarifa diferente de cero
        Dec419 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Total ventas y otras operaciones
        Dec482 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Total impuesto generado
        Dec499 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Total impuesto a liquidar en este mes
        Dec510 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Adquisiciones tarifa diferente de cero con derecho
        Dec519 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Total adquisiciones y pagos
        Dec563 DECIMAL(7,4) NOT NULL DEFAULT 1.0000, -- Factor de proporcionalidad
        Dec564 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Crédito tributario aplicable
        Dec601 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Impuesto causado
        Dec602 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Crédito tributario aplicable del mes (compras > ventas)
        Dec605 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Saldo crédito tributario mes anterior por adquisiciones
        Dec606 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Saldo crédito tributario mes anterior por retenciones
        Dec609 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Retenciones en la fuente de IVA que le han sido efectuadas
        Dec613 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- (+) Ajuste por IVA devuelto e IVA rechazado
        Dec615 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Saldo crédito tributario próximo mes por adquisiciones
        Dec617 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Saldo crédito tributario próximo mes por retenciones
        Dec620 DECIMAL(18,2) NOT NULL DEFAULT 0,  -- Subtotal a pagar
        
        -- Mayores Contables Auditados (Empresas y PN Obligadas a Llevar Contabilidad)
        MayorDebitoVentas DECIMAL(18,2) NULL,
        MayorCreditoCompras DECIMAL(18,2) NULL,
        MayorRetenciones DECIMAL(18,2) NULL,
        FisicoRetenciones DECIMAL(18,2) NOT NULL DEFAULT 0, -- Sumatoria de comprobantes físicos/electrónicos validados
        
        -- Recalculado con Criterio Prudencial de Asesoría (Desacoplado de la Declaración Legal)
        BaseDebitoAjustado DECIMAL(18,2) NOT NULL DEFAULT 0,
        BaseCreditoAjustado DECIMAL(18,2) NOT NULL DEFAULT 0,
        ImpuestoCausadoAjustado DECIMAL(18,2) NOT NULL DEFAULT 0,
        CreditoMesAjustado DECIMAL(18,2) NOT NULL DEFAULT 0,
        SaldoProxAdquisicionesAjustado DECIMAL(18,2) NOT NULL DEFAULT 0,
        SaldoProxRetencionesAjustado DECIMAL(18,2) NOT NULL DEFAULT 0,
        SubtotalPagarAjustado DECIMAL(18,2) NOT NULL DEFAULT 0,
        
        AjusteLevantamiento DECIMAL(18,2) NOT NULL DEFAULT 0,
        ObservacionesAuditoria NVARCHAR(500) NULL,
        UsuarioModifica INT NOT NULL,
        FechaModificacion DATETIME NOT NULL DEFAULT GETDATE(),

        CONSTRAINT PK_GTArrastreIvaPeriodo PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GTArrastreIvaPeriodo_Orden FOREIGN KEY (OrdenId) 
            REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT FK_GTArrastreIvaPeriodo_Usuario FOREIGN KEY (UsuarioModifica) 
            REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_GTArrastreIvaPeriodo_Mes CHECK (Mes BETWEEN 1 AND 12)
    );

    CREATE UNIQUE NONCLUSTERED INDEX UQ_GTArrastreIvaPeriodo_Vigente 
    ON dbo.GTArrastreIvaPeriodo (OrdenId, Anio, Mes) 
    WHERE EsVersionVigente = 1;

    CREATE NONCLUSTERED INDEX IX_GTArrastreIvaPeriodo_Historial 
    ON dbo.GTArrastreIvaPeriodo (OrdenId, Anio, Mes, NumeroVersion);
END
GO

-- 2. TABLA: GTArrastreIvaComprobante (Maestro de Comprobantes de Retención del Trámite)
IF OBJECT_ID('dbo.GTArrastreIvaComprobante', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTArrastreIvaComprobante (
        Id INT IDENTITY(1,1) NOT NULL,
        OrdenId INT NOT NULL,
        ExpedienteDocumentoId INT NULL,
        
        -- Datos del Emisor y Documento Sustento
        RucEmisor VARCHAR(13) NOT NULL,
        RazonSocialEmisor VARCHAR(200) NOT NULL,
        TipoComprobanteRetenido VARCHAR(2) NOT NULL,              -- 01: Factura, 04: Nota de Crédito
        EstablecimientoFactura CHAR(3) NOT NULL,
        PuntoEmisionFactura CHAR(3) NOT NULL,
        SecuencialFactura CHAR(9) NOT NULL,
        FechaEmisionFactura DATE NOT NULL,
        
        -- Datos de la Retención
        EsElectronico BIT NOT NULL DEFAULT 1,
        ClaveAccesoSRI VARCHAR(49) NULL,                          -- 49 dígitos exactos
        NumeroAutorizacionFisica VARCHAR(37) NULL,                -- 10 o 37 dígitos físico
        EstablecimientoRetencion CHAR(3) NOT NULL,
        PuntoEmisionRetencion CHAR(3) NOT NULL,
        SecuencialRetencion CHAR(9) NOT NULL,
        FechaEmisionRetencion DATE NOT NULL,
        FechaPagoEfectiva DATE NOT NULL,                          -- Punto de inicio legal Art. 69 LRTI
        
        -- Importes Faciales
        BaseImponible DECIMAL(18,2) NOT NULL,
        PorcentajeRetencion DECIMAL(5,2) NOT NULL,
        ValorRetenidoTotal DECIMAL(18,2) NOT NULL,
        
        -- Balances de Ciclo de Vida Documental
        ValorCompensado DECIMAL(18,2) NOT NULL DEFAULT 0,
        ValorReservado DECIMAL(18,2) NOT NULL DEFAULT 0,
        ValorSolicitado DECIMAL(18,2) NOT NULL DEFAULT 0,
        ValorDevuelto DECIMAL(18,2) NOT NULL DEFAULT 0,
        ValorRechazado DECIMAL(18,2) NOT NULL DEFAULT 0,
        ValorDisponible AS (ValorRetenidoTotal - ValorCompensado - ValorReservado - ValorSolicitado - ValorDevuelto - ValorRechazado) PERSISTED,
        
        -- Control y Estado
        PeriodoFiscalAnio INT NOT NULL,
        PeriodoFiscalMes INT NOT NULL,
        EstadoAuditoria VARCHAR(30) NOT NULL DEFAULT 'REGISTRADO',
        -- 'REGISTRADO', 'VALIDADO', 'COMPENSADO', 'RESERVADO_CRM', 'SOLICITADO_SRI', 
        -- 'DEVUELTO_TOTAL', 'DEVUELTO_PARCIAL', 'GLOSADO_DEFINITIVO', 'ANULADO'
        
        AlertaCaducidad5Anios BIT NOT NULL DEFAULT 0,
        HashSha256Documento VARCHAR(64) NULL,
        UsuarioCarga INT NOT NULL,
        FechaCarga DATETIME NOT NULL DEFAULT GETDATE(),

        CONSTRAINT PK_GTArrastreIvaComprobante PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GTArrastreIvaComprobante_Orden FOREIGN KEY (OrdenId) 
            REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT FK_GTArrastreIvaComprobante_Doc FOREIGN KEY (ExpedienteDocumentoId) 
            REFERENCES dbo.GTExpedienteDevolucionDocumento(Id),
        CONSTRAINT FK_GTArrastreIvaComprobante_Usuario FOREIGN KEY (UsuarioCarga) 
            REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_GTArrastreIvaComprobante_Porcentaje CHECK (PorcentajeRetencion >= 0 AND PorcentajeRetencion <= 100),
        CONSTRAINT CK_GTArrastreIvaComprobante_Saldos CHECK (
            ValorCompensado >= 0 AND ValorReservado >= 0 AND ValorSolicitado >= 0 AND 
            ValorDevuelto >= 0 AND ValorRechazado >= 0 AND
            (ValorCompensado + ValorReservado + ValorSolicitado + ValorDevuelto + ValorRechazado) <= ValorRetenidoTotal AND
            (ValorDevuelto + ValorRechazado) <= ValorSolicitado
        )
    );

    -- Índice único global anti-duplicados para comprobantes electrónicos
    CREATE UNIQUE NONCLUSTERED INDEX UQ_GTArrastreIvaComprobante_ElectronicoGlobal
    ON dbo.GTArrastreIvaComprobante (ClaveAccesoSRI)
    WHERE ClaveAccesoSRI IS NOT NULL AND EstadoAuditoria <> 'ANULADO' AND EstadoAuditoria <> 'DESCARTADO';

    -- Índice único global anti-duplicados para comprobantes físicos
    CREATE UNIQUE NONCLUSTERED INDEX UQ_GTArrastreIvaComprobante_FisicoGlobal
    ON dbo.GTArrastreIvaComprobante (RucEmisor, EstablecimientoRetencion, PuntoEmisionRetencion, SecuencialRetencion, NumeroAutorizacionFisica)
    WHERE NumeroAutorizacionFisica IS NOT NULL AND EstadoAuditoria <> 'ANULADO' AND EstadoAuditoria <> 'DESCARTADO';
END
GO

-- 3. TABLA: GTArrastreIvaMovimientoComprobante (Libro de Auditoría Temporal Inmutable)
IF OBJECT_ID('dbo.GTArrastreIvaMovimientoComprobante', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTArrastreIvaMovimientoComprobante (
        Id INT IDENTITY(1,1) NOT NULL,
        ComprobanteId INT NOT NULL,
        OrdenId INT NOT NULL,
        FechaMovimiento DATETIME NOT NULL DEFAULT GETDATE(),
        UsuarioId INT NOT NULL,
        
        TipoMovimiento VARCHAR(30) NOT NULL,
        -- 'INGRESO_ORIGINAL', 'COMPENSACION_DEBITO', 'RESERVA_ORDEN', 'SOLICITUD_SRI', 
        -- 'DEVOLUCION_EFECTIVA', 'GLOSA_RECHAZO', 'DESISTIMIENTO_RESERVA', 'LIBERACION_ANULACION'
        
        MontoMovimiento DECIMAL(18,2) NOT NULL,
        SaldoDisponibleResultante DECIMAL(18,2) NOT NULL,
        EstadoAnterior VARCHAR(30) NOT NULL,
        EstadoNuevo VARCHAR(30) NOT NULL,
        
        TipoDocumentoSustento VARCHAR(30) NOT NULL,
        NumeroDocumentoSustento VARCHAR(100) NOT NULL,
        ExpedienteDocumentoId INT NULL,
        Observaciones VARCHAR(500) NULL,

        CONSTRAINT PK_GTArrastreIvaMovimientoComprobante PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GTArrastreIvaMov_Comprobante FOREIGN KEY (ComprobanteId) 
            REFERENCES dbo.GTArrastreIvaComprobante(Id),
        CONSTRAINT FK_GTArrastreIvaMov_Orden FOREIGN KEY (OrdenId) 
            REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT FK_GTArrastreIvaMov_Usuario FOREIGN KEY (UsuarioId) 
            REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_GTArrastreIvaMov_Montos CHECK (MontoMovimiento >= 0 AND SaldoDisponibleResultante >= 0)
    );

    CREATE NONCLUSTERED INDEX IX_GTArrastreIvaMov_Comprobante 
    ON dbo.GTArrastreIvaMovimientoComprobante (ComprobanteId, FechaMovimiento);
END
GO
