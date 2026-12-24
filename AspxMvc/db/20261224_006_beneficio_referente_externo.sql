-- ============================================================================
-- SCRIPT 6: SOPORTE DE BENEFICIO POTENCIAL 5% PARA REFERENTES EXTERNOS
-- Uso: PENDIENTE DE AUTORIZACION - NO EJECUTADO POR EL ASISTENTE.
-- Regla comercial:
--   - CLIENTE: puede recibir y consumir beneficio (DESCUENTO | CREDITO_SALDO).
--   - EXTERNO: genera beneficio potencial ('PENDIENTE_ACREDITACION'), SIN
--              crearse en CLIENTES y bloqueado para consumo hasta aprobar pago.
--   - ASESOR:  NO elegible para beneficio economico del 5%.
-- ============================================================================

IF COL_LENGTH('dbo.GTReferidoBeneficio', 'TipoReferente') IS NULL
BEGIN
    ALTER TABLE dbo.GTReferidoBeneficio
        ADD TipoReferente VARCHAR(20) NOT NULL
            CONSTRAINT DF_GTReferidoBeneficio_TipoReferente DEFAULT ('CLIENTE');
END
GO

IF COL_LENGTH('dbo.GTReferidoBeneficio', 'ReferenteExternoId') IS NULL
BEGIN
    ALTER TABLE dbo.GTReferidoBeneficio
        ADD ReferenteExternoId INT NULL;

    ALTER TABLE dbo.GTReferidoBeneficio
        ADD CONSTRAINT FK_GTReferidoBeneficio_RefeExt
        FOREIGN KEY (ReferenteExternoId) REFERENCES dbo.GTReferidoExterno(Id);
END
GO

-- Permitir ClienteReferenteId NULL cuando TipoReferente = 'EXTERNO'
ALTER TABLE dbo.GTReferidoBeneficio
    ALTER COLUMN ClienteReferenteId INT NULL;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTReferidoBeneficio_NoAutoReferido')
    ALTER TABLE dbo.GTReferidoBeneficio DROP CONSTRAINT CK_GTReferidoBeneficio_NoAutoReferido;
GO

ALTER TABLE dbo.GTReferidoBeneficio
    ADD CONSTRAINT CK_GTReferidoBeneficio_TipoRefe CHECK (
        (TipoReferente = 'CLIENTE' AND ClienteReferenteId IS NOT NULL AND ReferenteExternoId IS NULL AND ClienteReferenteId <> ClienteReferidoId) OR
        (TipoReferente = 'EXTERNO' AND ReferenteExternoId IS NOT NULL AND ClienteReferenteId IS NULL)
    );
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTReferidoBeneficio_Estado')
    ALTER TABLE dbo.GTReferidoBeneficio DROP CONSTRAINT CK_GTReferidoBeneficio_Estado;
GO

ALTER TABLE dbo.GTReferidoBeneficio
    ADD CONSTRAINT CK_GTReferidoBeneficio_Estado CHECK (
        Estado IN ('PENDIENTE_ELECCION', 'PENDIENTE_ACREDITACION', 'VIGENTE', 'CONSUMIDO', 'CADUCADO', 'ANULADO')
    );
GO
