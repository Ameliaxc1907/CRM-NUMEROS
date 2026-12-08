-- Columnas para sincronización bidireccional de Calendario con Google Calendar y Microsoft 365
IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'GoogleEventId') IS NULL
    ALTER TABLE dbo.Legal_CalendarioEventos ADD GoogleEventId NVARCHAR(180) NULL;
GO
IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'OutlookEventId') IS NULL
    ALTER TABLE dbo.Legal_CalendarioEventos ADD OutlookEventId NVARCHAR(180) NULL;
GO
