-- EJECUCIÓN MANUAL ÚNICAMENTE. No se ejecuta desde la aplicación.
-- Tratamiento especial de salud IESS para jornada parcial sin otra relación
-- a tiempo completo. La base mínima ocupacional la confirma el asesor por trabajador.
-- Fuente: Resolución IESS C.D.322, artículo 8:
-- https://www.iess.gob.ec/documents/10162/33703/C.D.%20322
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.NominaParametroVigente', N'U') IS NULL
        THROW 51040, N'Falta NominaParametroVigente.', 1;
    IF EXISTS (SELECT 1 FROM dbo.NominaParametroVigente WHERE Clave='IESS_SALUD_PARCIAL'
               AND Regimen='PRIVADO_CT' AND Ambito='GENERAL' AND Desde='20260101')
        THROW 51041, N'Ya existe el parámetro de salud parcial 2026; revise su vigencia.', 1;
    INSERT dbo.NominaParametroVigente
        (Clave,TipoValor,ValorDecimal,Regimen,Ambito,Desde,Hasta,Fuente,Version)
    VALUES ('IESS_SALUD_PARCIAL','DECIMAL',0.04410000,'PRIVADO_CT','GENERAL',
            '20260101','20270101',
            N'Resolución IESS C.D.322 art. 8, salud jornada parcial: https://www.iess.gob.ec/documents/10162/33703/C.D.%20322',
            '2026-01');
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
