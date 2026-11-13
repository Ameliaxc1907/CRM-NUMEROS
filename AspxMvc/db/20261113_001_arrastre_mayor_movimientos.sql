-- ====================================================================================================
-- Script: 20261113_001_arrastre_mayor_movimientos.sql
-- Módulo: Gestión Tributaria -> Venta Devoluciones -> Análisis de Arrastre (Hoja 4.2 Mayores Contables)
-- Descripción: Tabla de detalle de movimientos de mayores contables para soportar carga acumulativa
--              multiarchivo, persistencia por asiento y control de duplicados/revisiones (Servicios 66 y 67).
-- ====================================================================================================

IF OBJECT_ID('dbo.GTArrastreIvaMayorMovimiento', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTArrastreIvaMayorMovimiento (
        Id INT IDENTITY(1,1) NOT NULL,
        OrdenId INT NOT NULL,
        Anio INT NOT NULL,
        Mes INT NOT NULL,
        TipoMayor VARCHAR(40) NOT NULL,
        CodigoCuenta VARCHAR(50) NOT NULL,
        NombreCuenta VARCHAR(150) NOT NULL,
        FechaMovimiento DATE NOT NULL,
        Asiento VARCHAR(60) NULL,
        Referencia VARCHAR(80) NULL,
        Descripcion NVARCHAR(400) NULL,
        Debito DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTArrastreIvaMayorMov_Deb DEFAULT 0,
        Credito DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTArrastreIvaMayorMov_Cred DEFAULT 0,
        SaldoPosterior DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTArrastreIvaMayorMov_Saldo DEFAULT 0,
        Clasificacion VARCHAR(40) NOT NULL,
        IncluidoEnRetencionesIva BIT NOT NULL CONSTRAINT DF_GTArrastreIvaMayorMov_InclRet DEFAULT 0,
        Motivo NVARCHAR(400) NULL,
        EstadoRevision VARCHAR(30) NOT NULL CONSTRAINT DF_GTArrastreIvaMayorMov_Est DEFAULT 'VALIDO',
        ArchivoOrigen VARCHAR(250) NOT NULL,
        HashMovimiento VARCHAR(64) NOT NULL,
        FechaCarga DATETIME NOT NULL CONSTRAINT DF_GTArrastreIvaMayorMov_Fec DEFAULT GETDATE(),
        UsuarioCarga INT NOT NULL,

        CONSTRAINT PK_GTArrastreIvaMayorMovimiento PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GTArrastreIvaMayorMovimiento_Orden FOREIGN KEY (OrdenId)
            REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT FK_GTArrastreIvaMayorMovimiento_Usuario FOREIGN KEY (UsuarioCarga)
            REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_GTArrastreIvaMayorMovimiento_Mes CHECK (Mes BETWEEN 1 AND 12)
    );

    CREATE NONCLUSTERED INDEX IX_GTArrastreIvaMayorMovimiento_OrdenCuentaMes
        ON dbo.GTArrastreIvaMayorMovimiento (OrdenId, CodigoCuenta, Anio, Mes);

    CREATE NONCLUSTERED INDEX IX_GTArrastreIvaMayorMovimiento_Hash
        ON dbo.GTArrastreIvaMayorMovimiento (OrdenId, CodigoCuenta, HashMovimiento);
END
GO
