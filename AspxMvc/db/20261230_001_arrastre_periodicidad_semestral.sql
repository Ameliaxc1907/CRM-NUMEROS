-- ====================================================================================================
-- Script: 20261230_001_arrastre_periodicidad_semestral.sql
-- Módulo: Gestión Tributaria -> Venta Devoluciones -> Análisis de Arrastre (Servicios 66 y 67)
-- Descripción: Amplía dbo.GTArrastreIvaPeriodo para soportar declaraciones mensuales y semestrales
--              del Formulario 104 sin generar registros mensuales artificiales ni colisiones.
-- NOTA OBLIGATORIA: ESTE SCRIPT ES PARA REVISIÓN MANUAL. NO EJECUTAR SIN AUTORIZACIÓN EXPRESA.
-- ====================================================================================================

IF OBJECT_ID('dbo.GTArrastreIvaPeriodo', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'Periodicidad') IS NULL
    BEGIN
        ALTER TABLE dbo.GTArrastreIvaPeriodo
            ADD Periodicidad VARCHAR(15) NOT NULL
                CONSTRAINT DF_GTArrastreIvaPeriodo_Periodicidad DEFAULT 'MENSUAL';
    END

    IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'Semestre') IS NULL
    BEGIN
        ALTER TABLE dbo.GTArrastreIvaPeriodo
            ADD Semestre TINYINT NOT NULL
                CONSTRAINT DF_GTArrastreIvaPeriodo_Semestre DEFAULT 0;
    END

    IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'MesInicio') IS NULL
    BEGIN
        ALTER TABLE dbo.GTArrastreIvaPeriodo
            ADD MesInicio TINYINT NULL;
    END

    IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'MesFin') IS NULL
    BEGIN
        ALTER TABLE dbo.GTArrastreIvaPeriodo
            ADD MesFin TINYINT NULL;
    END
END
GO

-- Inicializar registros históricos existentes como mensuales (sin alterar valores tributarios)
IF OBJECT_ID('dbo.GTArrastreIvaPeriodo', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'Periodicidad') IS NOT NULL
BEGIN
    UPDATE dbo.GTArrastreIvaPeriodo
    SET Periodicidad = 'MENSUAL',
        Semestre = 0,
        MesInicio = Mes,
        MesFin = Mes
    WHERE MesInicio IS NULL OR MesFin IS NULL;
END
GO

-- Restricciones de integridad de periodicidad (conservando CK_GTArrastreIvaPeriodo_Mes: Mes BETWEEN 1 AND 12)
-- Para semestral: Mes = 1 (Semestre 1: Ene-Jun) o Mes = 7 (Semestre 2: Jul-Dic)
IF OBJECT_ID('dbo.GTArrastreIvaPeriodo', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTArrastreIvaPeriodo_Periodicidad')
BEGIN
    ALTER TABLE dbo.GTArrastreIvaPeriodo
        ADD CONSTRAINT CK_GTArrastreIvaPeriodo_Periodicidad
            CHECK (Periodicidad IN ('MENSUAL', 'SEMESTRAL'));
END
GO

IF OBJECT_ID('dbo.GTArrastreIvaPeriodo', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTArrastreIvaPeriodo_Semestre')
BEGIN
    ALTER TABLE dbo.GTArrastreIvaPeriodo
        ADD CONSTRAINT CK_GTArrastreIvaPeriodo_Semestre
            CHECK (
                (Periodicidad = 'MENSUAL' AND Semestre = 0)
                OR (Periodicidad = 'SEMESTRAL' AND Semestre IN (1, 2))
            );
END
GO

-- Actualizar índice único de versión vigente para evitar colisión entre Ene/Jul mensual y S1/S2 semestral
IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'UQ_GTArrastreIvaPeriodo_Vigente'
      AND object_id = OBJECT_ID('dbo.GTArrastreIvaPeriodo')
)
BEGIN
    DROP INDEX UQ_GTArrastreIvaPeriodo_Vigente ON dbo.GTArrastreIvaPeriodo;
END
GO

CREATE UNIQUE NONCLUSTERED INDEX UQ_GTArrastreIvaPeriodo_Vigente
ON dbo.GTArrastreIvaPeriodo (OrdenId, Anio, Mes, Periodicidad, Semestre)
WHERE EsVersionVigente = 1;
GO
