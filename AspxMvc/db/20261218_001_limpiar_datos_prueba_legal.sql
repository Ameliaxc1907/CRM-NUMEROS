-- Limpieza de datos de prueba SOLO del módulo Legal.
-- Conserva configuraciones (SMTP, Video, SATJE, Claves, Notion) y catálogos base (Feriados, Países, Responsables).
-- Ejecutar en SQL Server Management Studio sobre la base de datos de producción/pruebas.

BEGIN TRANSACTION;

-- 1. Calendario Legal (hijos -> padre)
IF OBJECT_ID('dbo.Legal_CalendarioEvidencias', 'U') IS NOT NULL DELETE FROM dbo.Legal_CalendarioEvidencias WHERE IdEvento IS NOT NULL;
IF OBJECT_ID('dbo.Legal_EventoAlertas', 'U') IS NOT NULL DELETE FROM dbo.Legal_EventoAlertas WHERE IdEvento IS NOT NULL;
IF OBJECT_ID('dbo.Legal_ReunionAcuerdos', 'U') IS NOT NULL DELETE FROM dbo.Legal_ReunionAcuerdos WHERE IdEvento IS NOT NULL;
IF OBJECT_ID('dbo.Legal_CalendarioEventos', 'U') IS NOT NULL DELETE FROM dbo.Legal_CalendarioEventos WHERE IdEvento IS NOT NULL;

-- 2. Sociedades (hijos -> padre)
IF OBJECT_ID('dbo.LegalAccionistas', 'U') IS NOT NULL DELETE FROM dbo.LegalAccionistas WHERE Id IS NOT NULL;
IF OBJECT_ID('dbo.LegalPoderes', 'U') IS NOT NULL DELETE FROM dbo.LegalPoderes WHERE Id IS NOT NULL;
IF OBJECT_ID('dbo.LegalActas', 'U') IS NOT NULL DELETE FROM dbo.LegalActas WHERE Id IS NOT NULL;
IF OBJECT_ID('dbo.LegalSociedades', 'U') IS NOT NULL DELETE FROM dbo.LegalSociedades WHERE Id IS NOT NULL;

-- 3. Asuntos, Contratos, Tareas, Solicitudes, Clientes y Documentos
IF OBJECT_ID('dbo.LegalDocumentos', 'U') IS NOT NULL DELETE FROM dbo.LegalDocumentos WHERE DocumentoId IS NOT NULL;
IF OBJECT_ID('dbo.LegalBitacora', 'U') IS NOT NULL DELETE FROM dbo.LegalBitacora WHERE BitacoraId IS NOT NULL;
IF OBJECT_ID('dbo.LegalComentarios', 'U') IS NOT NULL DELETE FROM dbo.LegalComentarios WHERE ComentarioId IS NOT NULL;
IF OBJECT_ID('dbo.LegalTareas', 'U') IS NOT NULL DELETE FROM dbo.LegalTareas WHERE TareaId IS NOT NULL;
IF OBJECT_ID('dbo.LegalContratoVersiones', 'U') IS NOT NULL DELETE FROM dbo.LegalContratoVersiones WHERE VersionId IS NOT NULL;
IF OBJECT_ID('dbo.LegalContratos', 'U') IS NOT NULL DELETE FROM dbo.LegalContratos WHERE ContratoId IS NOT NULL;
IF OBJECT_ID('dbo.LegalSolicitudes', 'U') IS NOT NULL DELETE FROM dbo.LegalSolicitudes WHERE SolicitudId IS NOT NULL;
IF OBJECT_ID('dbo.LegalExpedientes', 'U') IS NOT NULL DELETE FROM dbo.LegalExpedientes WHERE ExpedienteId IS NOT NULL;
IF OBJECT_ID('dbo.LegalClientes', 'U') IS NOT NULL DELETE FROM dbo.LegalClientes WHERE ClienteId IS NOT NULL;
IF OBJECT_ID('dbo.LegalContrapartes', 'U') IS NOT NULL DELETE FROM dbo.LegalContrapartes WHERE ContraparteId IS NOT NULL;

-- 4. Chats de Themis IA, Auditoría, Notificaciones y Perfiles de prueba
IF OBJECT_ID('dbo.Legal_IaAnalisis', 'U') IS NOT NULL DELETE FROM dbo.Legal_IaAnalisis WHERE AnalisisId IS NOT NULL;
IF OBJECT_ID('dbo.LegalNotificacionesLeidas', 'U') IS NOT NULL DELETE FROM dbo.LegalNotificacionesLeidas WHERE UsuarioLogin IS NOT NULL;
IF OBJECT_ID('dbo.LegalPerfilesUsuario', 'U') IS NOT NULL DELETE FROM dbo.LegalPerfilesUsuario WHERE UsuarioLogin IS NOT NULL;
IF OBJECT_ID('dbo.LegalAuditoria', 'U') IS NOT NULL DELETE FROM dbo.LegalAuditoria WHERE AuditoriaId IS NOT NULL;
IF OBJECT_ID('dbo.LegalNotionExcluidos', 'U') IS NOT NULL DELETE FROM dbo.LegalNotionExcluidos WHERE NotionPageId IS NOT NULL;

-- 5. Biblioteca Jurídica (hijos -> padre)
IF OBJECT_ID('dbo.LegalBibliotecaAsuntos', 'U') IS NOT NULL DELETE FROM dbo.LegalBibliotecaAsuntos WHERE DocumentoId IS NOT NULL;
IF OBJECT_ID('dbo.LegalBibliotecaVersiones', 'U') IS NOT NULL DELETE FROM dbo.LegalBibliotecaVersiones WHERE DocumentoId IS NOT NULL;
IF OBJECT_ID('dbo.LegalBibliotecaDocumentos', 'U') IS NOT NULL DELETE FROM dbo.LegalBibliotecaDocumentos WHERE DocumentoId IS NOT NULL;
IF OBJECT_ID('dbo.LegalConsultasBiblioteca', 'U') IS NOT NULL DELETE FROM dbo.LegalConsultasBiblioteca WHERE ConsultaId IS NOT NULL;
IF OBJECT_ID('dbo.LegalConsultasCriterios', 'U') IS NOT NULL DELETE FROM dbo.LegalConsultasCriterios WHERE ConsultaId IS NOT NULL;

-- 6. Países y feriados (dejar en 0 para empezar limpio)
IF OBJECT_ID('dbo.Legal_FeriadosPais', 'U') IS NOT NULL DELETE FROM dbo.Legal_FeriadosPais WHERE IdFeriado IS NOT NULL;
IF OBJECT_ID('dbo.LegalPaises', 'U') IS NOT NULL DELETE FROM dbo.LegalPaises WHERE PaisId IS NOT NULL;

COMMIT TRANSACTION;
