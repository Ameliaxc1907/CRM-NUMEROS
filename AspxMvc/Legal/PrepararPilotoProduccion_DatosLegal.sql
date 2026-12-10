/*
===============================================================================
  Números - Asesoría Legal y Tributaria (FASE PILOTO PRODUCCIÓN)
  Limpieza EXCLUSIVA de datos operativos de prueba del módulo Legal.
  - Respaldo previo FUERA de la BD de entrega ([SistemaJuridico_BackupPiloto]).
  - CONSERVA: usuarios/permisos CRM, LegalPaises, Legal_FeriadosPais,
    LegalPlantillasTramite, LegalCorresponsalesPais, LegalResponsables,
    LegalPerfilesUsuario, Biblioteca Jurídica y estructura de integraciones
    (LegalConfigSmtp, LegalConfigSatje, LegalConfigVideo, LegalCuentasOAuth,
    LegalTokensAgendaMovil).
  - NO afecta otros módulos del CRM.
  - Modo seguro por defecto: ejecuta en ROLLBACK salvo autorización explícita
    cambiando @AutorizarCommit = 1.
===============================================================================
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @AutorizarCommit BIT = 0; -- Cambiar a 1 únicamente tras autorización explícita de despliegue

-- 1. RESPALDO PREVIO FUERA DE LA BD DE ENTREGA
IF DB_ID('SistemaJuridico_BackupPiloto') IS NULL
    CREATE DATABASE [SistemaJuridico_BackupPiloto];
GO

DECLARE @TablasOperativas TABLE (Orden INT IDENTITY(1,1), Nombre NVARCHAR(128));
INSERT INTO @TablasOperativas (Nombre) VALUES
('Legal_EventoAlertas'),
('Legal_ReunionAcuerdos'),
('Legal_CalendarioEventos'),
('LegalTareaComentarios'),
('LegalTareas'),
('LegalContratoVersiones'),
('LegalContratos'),
('LegalAccionistas'),
('LegalActas'),
('LegalPoderes'),
('LegalSociedades'),
('LegalTramiteActuaciones'),
('LegalTramitesPublicos'),
('LegalObligacionAvisos'),
('LegalMatrizObligaciones'),
('LegalCorreos'),
('LegalDocumentosPendientes'),
('LegalDocumentos'),
('LegalHonorarios'),
('LegalBitacora'),
('Legal_IaAnalisis'),
('LegalNotificacionesSatje'),
('LegalNotificacionesLeidas'),
('LegalReportesGenerados'),
('LegalSeguimientoPais'),
('LegalConsultasBiblioteca'),
('LegalConsultasCriterios'),
('LegalExpedientes'),
('LegalSolicitudes'),
('LegalClientes'),
('LegalContrapartes');

DECLARE @i INT = 1, @max INT = (SELECT MAX(Orden) FROM @TablasOperativas), @t NVARCHAR(128), @sql NVARCHAR(MAX);
WHILE @i <= @max
BEGIN
    SELECT @t = Nombre FROM @TablasOperativas WHERE Orden = @i;
    IF OBJECT_ID('dbo.' + @t, 'U') IS NOT NULL
    BEGIN
        SET @sql = N'IF OBJECT_ID(''[SistemaJuridico_BackupPiloto].dbo.' + @t + N'_PrePiloto'', ''U'') IS NOT NULL DROP TABLE [SistemaJuridico_BackupPiloto].dbo.' + QUOTENAME(@t + N'_PrePiloto') + N'; '
                 + N'SELECT *, GETUTCDATE() AS FechaRespaldo INTO [SistemaJuridico_BackupPiloto].dbo.' + QUOTENAME(@t + N'_PrePiloto') + N' FROM dbo.' + QUOTENAME(@t) + N';';
        EXEC sp_executesql @sql;
    END
    SET @i += 1;
END
GO

-- 2. LIMPIEZA TRANSACCIONAL (RESPETANDO ORDEN DE CLAVES FORÁNEAS)
BEGIN TRANSACTION;

DECLARE @TablasLimpieza TABLE (Orden INT IDENTITY(1,1), Nombre NVARCHAR(128));
INSERT INTO @TablasLimpieza (Nombre) VALUES
('Legal_EventoAlertas'),
('Legal_ReunionAcuerdos'),
('Legal_CalendarioEventos'),
('LegalTareaComentarios'),
('LegalTareas'),
('LegalContratoVersiones'),
('LegalContratos'),
('LegalAccionistas'),
('LegalActas'),
('LegalPoderes'),
('LegalSociedades'),
('LegalTramiteActuaciones'),
('LegalTramitesPublicos'),
('LegalObligacionAvisos'),
('LegalMatrizObligaciones'),
('LegalCorreos'),
('LegalDocumentosPendientes'),
('LegalDocumentos'),
('LegalHonorarios'),
('LegalBitacora'),
('Legal_IaAnalisis'),
('LegalNotificacionesSatje'),
('LegalNotificacionesLeidas'),
('LegalReportesGenerados'),
('LegalSeguimientoPais'),
('LegalConsultasBiblioteca'),
('LegalConsultasCriterios'),
('LegalExpedientes'),
('LegalSolicitudes'),
('LegalClientes'),
('LegalContrapartes');

DECLARE @j INT = 1, @tot INT = (SELECT MAX(Orden) FROM @TablasLimpieza), @tbl NVARCHAR(128), @del NVARCHAR(MAX);
WHILE @j <= @tot
BEGIN
    SELECT @tbl = Nombre FROM @TablasLimpieza WHERE Orden = @j;
    IF OBJECT_ID('dbo.' + @tbl, 'U') IS NOT NULL
    BEGIN
        SET @del = N'DELETE FROM dbo.' + QUOTENAME(@tbl) + N';';
        EXEC sp_executesql @del;
    END
    SET @j += 1;
END

IF OBJECT_ID('dbo.LegalAuditoria', 'U') IS NOT NULL
    INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente)
    VALUES ('ADMINISTRACION', 'LEGAL', 'LIMPIEZA_PILOTO_PROD', 'ModuloLegal', 0,
            'Limpieza de datos operativos de prueba; respaldo en SistemaJuridico_BackupPiloto.', '127.0.0.1');

-- Verificación previa antes de confirmar
SELECT 'LegalExpedientes' AS Tabla, COUNT(*) AS Filas FROM dbo.LegalExpedientes
UNION ALL SELECT 'LegalClientes', COUNT(*) FROM dbo.LegalClientes
UNION ALL SELECT 'LegalContratos', COUNT(*) FROM dbo.LegalContratos
UNION ALL SELECT 'LegalTareas', COUNT(*) FROM dbo.LegalTareas
UNION ALL SELECT 'Legal_CalendarioEventos', COUNT(*) FROM dbo.Legal_CalendarioEventos
UNION ALL SELECT 'LegalPaises (Conservado)', COUNT(*) FROM dbo.LegalPaises
UNION ALL SELECT 'LegalResponsables (Conservado)', COUNT(*) FROM dbo.LegalResponsables;

-- Cambiar manualmente a COMMIT TRANSACTION únicamente cuando exista autorización explícita
ROLLBACK TRANSACTION;
GO
