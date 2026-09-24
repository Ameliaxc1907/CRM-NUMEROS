-- PENDIENTE DE REVISIÓN Y EJECUCIÓN MANUAL. La aplicación NO ejecuta este archivo.
-- Motivo: la configuración inicial no distingue si un trabajador a jornada parcial
-- también trabaja a tiempo completo con otro empleador, ni conserva la base mínima
-- ocupacional para el tratamiento especial de salud IESS. Tampoco fecha novedades
-- cuando cambian sueldo/jornada dentro de un mismo mes.
-- Fuente IESS: https://www.iess.gob.ec/documents/10162/33703/C.D.%20322
-- Fuente IESS: https://www.iess.gob.ec/web/empleador/obligaciones

SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.NominaConfiguracionEmpleado', N'U') IS NULL
       OR OBJECT_ID(N'dbo.NominaNovedad', N'U') IS NULL
        THROW 51030, N'Faltan las tablas de Nómina creadas manualmente.', 1;

    IF COL_LENGTH('dbo.NominaConfiguracionEmpleado','OtroEmpleadorTiempoCompleto') IS NULL
        ALTER TABLE dbo.NominaConfiguracionEmpleado ADD OtroEmpleadorTiempoCompleto BIT NULL;
    IF COL_LENGTH('dbo.NominaConfiguracionEmpleado','BaseMinimaIessOcupacional') IS NULL
        ALTER TABLE dbo.NominaConfiguracionEmpleado ADD BaseMinimaIessOcupacional DECIMAL(19,4) NULL;
    IF COL_LENGTH('dbo.NominaNovedad','FechaAplicacion') IS NULL
        ALTER TABLE dbo.NominaNovedad ADD FechaAplicacion DATE NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_NominaConfiguracionEmpleado_BaseMinIess')
        ALTER TABLE dbo.NominaConfiguracionEmpleado ADD CONSTRAINT CK_NominaConfiguracionEmpleado_BaseMinIess
            CHECK (BaseMinimaIessOcupacional IS NULL OR BaseMinimaIessOcupacional > 0);
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
