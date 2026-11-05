-- ====================================================================================================
-- Script: 20261104_002_mayores_conciliacion_arrastre_iva.sql
-- Módulo: Gestión Tributaria -> Venta Devoluciones -> Análisis de Arrastre (Servicios 66 y 67)
-- Descripción: Tablas de soporte para la carga de los 5 mayores contables y conciliación contable integral
--              conforme a la Res. NAC-DGERCGC18-00000070 reformada por NAC-DGERCGC24-00000016.
-- NOTA OBLIGATORIA: ESTE SCRIPT ES PARA REVISIÓN MANUAL Y CONTROL DE CAMBIOS. NO EJECUTAR DIRECTAMENTE.
-- ====================================================================================================

-- 1. TABLA: GTArrastreIvaMayor (Cuentas y Mayores Contables Auditados por Período)
IF OBJECT_ID('dbo.GTArrastreIvaMayor', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTArrastreIvaMayor (
        Id INT IDENTITY(1,1) NOT NULL,
        OrdenId INT NOT NULL,
        Anio INT NOT NULL,
        Mes INT NOT NULL,
        TipoMayor VARCHAR(40) NOT NULL,
        -- 'RETENCIONES_IVA', 'IVA_VENTAS', 'IVA_COMPRAS', 'CREDITO_ADQUISICIONES', 'CREDITO_RETENCIONES'
        CodigoCuenta VARCHAR(50) NOT NULL,
        NombreCuenta VARCHAR(150) NOT NULL,
        SaldoInicial DECIMAL(18,2) NOT NULL DEFAULT 0,
        Debitos DECIMAL(18,2) NOT NULL DEFAULT 0,
        Creditos DECIMAL(18,2) NOT NULL DEFAULT 0,
        SaldoFinal DECIMAL(18,2) NOT NULL DEFAULT 0,
        ArchivoOrigen VARCHAR(250) NULL,
        FechaCarga DATETIME NOT NULL DEFAULT GETDATE(),
        UsuarioCarga INT NOT NULL,

        CONSTRAINT PK_GTArrastreIvaMayor PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GTArrastreIvaMayor_Orden FOREIGN KEY (OrdenId) 
            REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT FK_GTArrastreIvaMayor_Usuario FOREIGN KEY (UsuarioCarga) 
            REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_GTArrastreIvaMayor_Mes CHECK (Mes BETWEEN 1 AND 12)
    );

    CREATE NONCLUSTERED INDEX IX_GTArrastreIvaMayor_Busqueda 
    ON dbo.GTArrastreIvaMayor (OrdenId, Anio, Mes, TipoMayor);
END
GO

-- 2. TABLA: GTArrastreIvaConciliacion (Resultados y Justificación de Diferencias por Período y Rubro)
IF OBJECT_ID('dbo.GTArrastreIvaConciliacion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTArrastreIvaConciliacion (
        Id INT IDENTITY(1,1) NOT NULL,
        OrdenId INT NOT NULL,
        Anio INT NOT NULL,
        Mes INT NOT NULL,
        Rubro VARCHAR(40) NOT NULL,
        -- 'RETENCIONES_IVA', 'IVA_VENTAS', 'IVA_COMPRAS', 'CREDITO_ADQUISICIONES', 'CREDITO_RETENCIONES'
        ValorDeclarado DECIMAL(18,2) NOT NULL DEFAULT 0,
        ValorLevantadoSri DECIMAL(18,2) NOT NULL DEFAULT 0,
        ValorMayor DECIMAL(18,2) NOT NULL DEFAULT 0,
        DiferenciaDeclaradoVsMayor DECIMAL(18,2) NOT NULL DEFAULT 0,
        DiferenciaDeclaradoVsLevantado DECIMAL(18,2) NOT NULL DEFAULT 0,
        DiferenciaLevantadoVsMayor DECIMAL(18,2) NOT NULL DEFAULT 0,
        EstadoConciliacion VARCHAR(30) NOT NULL DEFAULT 'PENDIENTE', -- 'CONCILIADO', 'CON_DIFERENCIAS', 'PENDIENTE'
        ObservacionesJustificacion NVARCHAR(1000) NULL,
        EsJustificado BIT NOT NULL DEFAULT 0,
        ValidadoPorAsesor BIT NOT NULL DEFAULT 0,
        FechaValidacion DATETIME NULL,
        UsuarioValidaId INT NULL,
        FechaModificacion DATETIME NOT NULL DEFAULT GETDATE(),

        CONSTRAINT PK_GTArrastreIvaConciliacion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GTArrastreIvaConciliacion_Orden FOREIGN KEY (OrdenId) 
            REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT FK_GTArrastreIvaConciliacion_Usuario FOREIGN KEY (UsuarioValidaId) 
            REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_GTArrastreIvaConciliacion_Mes CHECK (Mes BETWEEN 1 AND 12)
    );

    CREATE UNIQUE NONCLUSTERED INDEX UQ_GTArrastreIvaConciliacion_PeriodoRubro 
    ON dbo.GTArrastreIvaConciliacion (OrdenId, Anio, Mes, Rubro);
END
GO
