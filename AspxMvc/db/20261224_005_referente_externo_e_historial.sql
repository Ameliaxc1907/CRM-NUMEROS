-- ============================================================================
-- SCRIPT 5: SOPORTE DE REFERENTE EXTERNO E HISTORIAL DE FECHAS EN GTReferidoRelacion
-- Uso: PENDIENTE DE AUTORIZACION - NO EJECUTADO POR EL ASISTENTE.
-- Reutiliza dbo.GTReferidoExterno y dbo.GTReferidoRelacion (cero tablas nuevas).
-- ============================================================================

-- 1. Agregar ReferenteExternoId y fechas historicas por relacion
IF COL_LENGTH('dbo.GTReferidoRelacion', 'ReferenteExternoId') IS NULL
BEGIN
    ALTER TABLE dbo.GTReferidoRelacion
        ADD ReferenteExternoId INT NULL;

    ALTER TABLE dbo.GTReferidoRelacion
        ADD CONSTRAINT FK_GTReferidoRelacion_RefeExt
        FOREIGN KEY (ReferenteExternoId) REFERENCES dbo.GTReferidoExterno(Id);
END
GO

IF COL_LENGTH('dbo.GTReferidoRelacion', 'FechaIngresoRelacion') IS NULL
BEGIN
    ALTER TABLE dbo.GTReferidoRelacion
        ADD FechaIngresoRelacion DATE NULL;
END
GO

IF COL_LENGTH('dbo.GTReferidoRelacion', 'FechaCaducidadRelacion') IS NULL
BEGIN
    ALTER TABLE dbo.GTReferidoRelacion
        ADD FechaCaducidadRelacion DATE NULL;
END
GO

-- 2. Actualizar CHECK de TipoReferente para admitir 'EXTERNO'
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTReferidoRelacion_TipoRefe')
    ALTER TABLE dbo.GTReferidoRelacion DROP CONSTRAINT CK_GTReferidoRelacion_TipoRefe;
GO

ALTER TABLE dbo.GTReferidoRelacion
    ADD CONSTRAINT CK_GTReferidoRelacion_TipoRefe CHECK (
        (TipoReferente = 'CLIENTE' AND ReferenteClienteId IS NOT NULL AND ReferenteVendedorId IS NULL AND ReferenteExternoId IS NULL) OR
        (TipoReferente = 'ASESOR'  AND ReferenteVendedorId IS NOT NULL AND ReferenteClienteId IS NULL AND ReferenteExternoId IS NULL) OR
        (TipoReferente = 'EXTERNO' AND ReferenteExternoId IS NOT NULL AND ReferenteClienteId IS NULL AND ReferenteVendedorId IS NULL)
    );
GO

-- 3. Actualizar CHECK anti-autorreferencia para cubrir EXTERNO == EXTERNO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTReferidoRelacion_NoAutoRef')
    ALTER TABLE dbo.GTReferidoRelacion DROP CONSTRAINT CK_GTReferidoRelacion_NoAutoRef;
GO

ALTER TABLE dbo.GTReferidoRelacion
    ADD CONSTRAINT CK_GTReferidoRelacion_NoAutoRef CHECK (
        NOT (TipoReferente = 'CLIENTE' AND TipoReferido = 'CLIENTE' AND ReferenteClienteId = ReferidoClienteId) AND
        NOT (TipoReferente = 'ASESOR'  AND TipoReferido = 'ASESOR'  AND ReferenteVendedorId = ReferidoVendedorId) AND
        NOT (TipoReferente = 'EXTERNO' AND TipoReferido = 'EXTERNO' AND ReferenteExternoId = ReferidoExternoId)
    );
GO

-- 4. Indices unicos filtrados para referentes externos (sin funciones en WHERE)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_GTReferidoRelacion_RefeExt_RefdCli' AND object_id = OBJECT_ID('dbo.GTReferidoRelacion'))
BEGIN
    CREATE UNIQUE INDEX UX_GTReferidoRelacion_RefeExt_RefdCli
        ON dbo.GTReferidoRelacion(ReferenteExternoId, ReferidoClienteId)
        WHERE TipoReferente = 'EXTERNO' AND TipoReferido = 'CLIENTE';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_GTReferidoRelacion_RefeExt_RefdExt' AND object_id = OBJECT_ID('dbo.GTReferidoRelacion'))
BEGIN
    CREATE UNIQUE INDEX UX_GTReferidoRelacion_RefeExt_RefdExt
        ON dbo.GTReferidoRelacion(ReferenteExternoId, ReferidoExternoId)
        WHERE TipoReferente = 'EXTERNO' AND TipoReferido = 'EXTERNO';
END
GO
