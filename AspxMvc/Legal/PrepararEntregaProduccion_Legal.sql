/*
===============================================================================
  Números - Asesoría Legal y Tributaria
  Limpieza pre-entrega de credenciales de prueba/DEV identificadas
  - Respaldo FUERA de la BD de entrega (BD separada: SistemaJuridico_BackupPreEntrega).
  - No clasifica ni elimina cuentas únicamente por su dominio (@gmail, @outlook, etc.).
  - Conserva Zoom (LegalConfigVideo), Notion, IA corporativas y cuentas OAuth válidas.
  - NO ejecutar sin autorización previa.
===============================================================================
*/
SET NOCOUNT ON;

-- 1. RESPALDO PREVIO FUERA DE LA BD DE ENTREGA
IF DB_ID('SistemaJuridico_BackupPreEntrega') IS NULL
    CREATE DATABASE [SistemaJuridico_BackupPreEntrega];
GO

IF OBJECT_ID('dbo.LegalConfigSmtp', 'U') IS NOT NULL
    SELECT *, GETUTCDATE() AS FechaRespaldo
    INTO [SistemaJuridico_BackupPreEntrega].dbo.LegalConfigSmtp_PreEntrega
    FROM dbo.LegalConfigSmtp;

IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
    SELECT *, GETUTCDATE() AS FechaRespaldo
    INTO [SistemaJuridico_BackupPreEntrega].dbo.LegalCuentasOAuth_PreEntrega
    FROM dbo.LegalCuentasOAuth;

IF OBJECT_ID('dbo.LegalConfigSatje', 'U') IS NOT NULL
    SELECT *, GETUTCDATE() AS FechaRespaldo
    INTO [SistemaJuridico_BackupPreEntrega].dbo.LegalConfigSatje_PreEntrega
    FROM dbo.LegalConfigSatje;

IF OBJECT_ID('dbo.LegalConfigVideo', 'U') IS NOT NULL
    SELECT *, GETUTCDATE() AS FechaRespaldo
    INTO [SistemaJuridico_BackupPreEntrega].dbo.LegalConfigVideo_PreEntrega
    FROM dbo.LegalConfigVideo;
GO

-- 2. LIMPIEZA TRANSACCIONAL EN BD DE ENTREGA
BEGIN TRANSACTION;

-- 2a. Correo institucional: limpiar SMTP clásico sin OAuth y solo cuentas de prueba identificadas
IF OBJECT_ID('dbo.LegalConfigSmtp', 'U') IS NOT NULL
BEGIN
    UPDATE dbo.LegalConfigSmtp
    SET Host = '',
        ClaveApp = '',
        CorreoRemitente = CASE
            WHEN LOWER(ISNULL(CorreoRemitente,'')) = 'abgnumber7@gmail.com'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%practica%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%prueba%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%test%'
              OR ISNULL(ProveedorOAuth,'') = ''
            THEN ''
            ELSE CorreoRemitente
        END,
        ProveedorOAuth = CASE
            WHEN LOWER(ISNULL(CorreoRemitente,'')) = 'abgnumber7@gmail.com'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%practica%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%prueba%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%test%'
            THEN NULL
            ELSE ProveedorOAuth
        END,
        AccessTokenCifrado = CASE
            WHEN LOWER(ISNULL(CorreoRemitente,'')) = 'abgnumber7@gmail.com'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%practica%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%prueba%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%test%'
            THEN NULL
            ELSE AccessTokenCifrado
        END,
        RefreshTokenCifrado = CASE
            WHEN LOWER(ISNULL(CorreoRemitente,'')) = 'abgnumber7@gmail.com'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%practica%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%prueba%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%test%'
            THEN NULL
            ELSE RefreshTokenCifrado
        END,
        ExpiraUtc = CASE
            WHEN LOWER(ISNULL(CorreoRemitente,'')) = 'abgnumber7@gmail.com'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%practica%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%prueba%'
              OR LOWER(ISNULL(CorreoRemitente,'')) LIKE '%test%'
            THEN NULL
            ELSE ExpiraUtc
        END,
        FechaActualizacion = GETDATE()
    WHERE ConfigId = 1;
END

-- 2b. Conexiones personales: eliminar solo cuentas de prueba identificadas o tokens sin cifrar
IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
BEGIN
    DELETE FROM dbo.LegalCuentasOAuth
    WHERE LOWER(ISNULL(CorreoVinculado,'')) = 'abgnumber7@gmail.com'
       OR LOWER(ISNULL(CorreoVinculado,'')) LIKE '%practica%'
       OR LOWER(ISNULL(CorreoVinculado,'')) LIKE '%prueba%'
       OR LOWER(ISNULL(CorreoVinculado,'')) LIKE '%test%'
       OR (ISNULL(AccessToken,'') <> '' AND AccessToken NOT LIKE 'ENC:%' AND AccessToken NOT LIKE 'CORP_AES:%');
END

-- 2c. SATJE: limpiar solo si el buzón vinculado/configurado corresponde a una cuenta de prueba identificada
IF OBJECT_ID('dbo.LegalConfigSatje', 'U') IS NOT NULL
BEGIN
    UPDATE dbo.LegalConfigSatje
    SET ProveedorOAuth = NULL,
        CorreoVinculado = NULL,
        AccessTokenCifrado = NULL,
        RefreshTokenCifrado = NULL,
        ExpiraUtc = NULL,
        Activo = 0,
        SyncEnProgreso = 0,
        Reintentos = 0,
        UltimoError = NULL,
        FechaActualizacion = GETDATE()
    WHERE LOWER(ISNULL(CorreoVinculado, ISNULL(CorreoNotificaciones,''))) = 'abgnumber7@gmail.com'
       OR LOWER(ISNULL(CorreoVinculado, ISNULL(CorreoNotificaciones,''))) LIKE '%practica%'
       OR LOWER(ISNULL(CorreoVinculado, ISNULL(CorreoNotificaciones,''))) LIKE '%prueba%'
       OR LOWER(ISNULL(CorreoVinculado, ISNULL(CorreoNotificaciones,''))) LIKE '%test%';
END

-- 2d. Limpiar tablas de respaldo antiguas si existieran dentro de la BD de entrega
IF OBJECT_ID('dbo.Backup_LegalConfigSmtp_PreEntrega', 'U') IS NOT NULL DROP TABLE dbo.Backup_LegalConfigSmtp_PreEntrega;
IF OBJECT_ID('dbo.Backup_LegalCuentasOAuth_PreEntrega', 'U') IS NOT NULL DROP TABLE dbo.Backup_LegalCuentasOAuth_PreEntrega;
IF OBJECT_ID('dbo.Backup_LegalConfigSatje_PreEntrega', 'U') IS NOT NULL DROP TABLE dbo.Backup_LegalConfigSatje_PreEntrega;
IF OBJECT_ID('dbo.Backup_LegalConfigVideo_PreEntrega', 'U') IS NOT NULL DROP TABLE dbo.Backup_LegalConfigVideo_PreEntrega;

-- 2e. Auditoría (Zoom/LegalConfigVideo, Notion e IA corporativas se conservan intactos)
IF OBJECT_ID('dbo.LegalAuditoria', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente)
    VALUES ('ADMINISTRACION', 'LEGAL', 'LIMPIEZA_PRE_ENTREGA', 'LegalConfig', 1,
            'Cuentas de prueba identificadas retiradas; respaldo en SistemaJuridico_BackupPreEntrega.', '127.0.0.1');
END

COMMIT TRANSACTION;
