-- Reportes Gerenciales y de Clientes (Área Legal)
-- Crea vistas consolidadas y tabla de historial de reportes en SistemaJuridicoLocal

IF OBJECT_ID('dbo.LegalReportesGenerados', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegalReportesGenerados (
        ReporteId INT IDENTITY(1,1) PRIMARY KEY,
        TipoReporte NVARCHAR(60) NOT NULL,
        FiltroAmbito NVARCHAR(30) NULL,
        FiltroPais NVARCHAR(80) NULL,
        FiltroPeriodo NVARCHAR(40) NULL,
        ClienteId INT NULL,
        ExpedienteId INT NULL,
        UsuarioGenera NVARCHAR(120) NOT NULL,
        FechaGeneracion DATETIME NOT NULL CONSTRAINT DF_LegalRepGen_Fecha DEFAULT (DATEADD(HOUR, -5, GETUTCDATE()))
    );
END
GO

IF OBJECT_ID('dbo.vw_LegalReporteCargaAbogada', 'V') IS NOT NULL
    DROP VIEW dbo.vw_LegalReporteCargaAbogada;
GO
CREATE VIEW dbo.vw_LegalReporteCargaAbogada AS
SELECT
    r.ResponsableId,
    r.Nombre AS Abogada,
    ISNULL(r.Cargo, '') AS Cargo,
    (SELECT COUNT(*) FROM dbo.LegalExpedientes e
     WHERE LTRIM(RTRIM(ISNULL(e.AbogadaResponsable,''))) = LTRIM(RTRIM(r.Nombre))
       AND UPPER(ISNULL(e.Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO')) AS AsuntosActivos,
    (SELECT COUNT(*) FROM dbo.LegalTareas t
     WHERE LTRIM(RTRIM(ISNULL(t.Responsable,''))) = LTRIM(RTRIM(r.Nombre))
       AND UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA')) AS TareasPendientes,
    (SELECT COUNT(*) FROM dbo.LegalTareas t
     WHERE LTRIM(RTRIM(ISNULL(t.Responsable,''))) = LTRIM(RTRIM(r.Nombre))
       AND UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA')
       AND t.FechaLimite IS NOT NULL AND CAST(t.FechaLimite AS DATE) < CAST(DATEADD(HOUR,-5,GETUTCDATE()) AS DATE)) AS TareasVencidas,
    (SELECT COUNT(*) FROM dbo.LegalTareas t
     WHERE LTRIM(RTRIM(ISNULL(t.Responsable,''))) = LTRIM(RTRIM(r.Nombre))
       AND UPPER(ISNULL(t.Estado,'')) LIKE '%REVIS%') AS TareasEnRevision,
    (SELECT COUNT(*) FROM dbo.LegalContratos c
     WHERE LTRIM(RTRIM(ISNULL(c.AbogadaResponsable,''))) = LTRIM(RTRIM(r.Nombre))
       AND UPPER(ISNULL(c.EtapaActual,'')) NOT IN ('ARCHIVO','FIRMADO')) AS ContratosEnCurso
FROM dbo.LegalResponsables r
WHERE ISNULL(r.Activo, 1) = 1;
GO

IF OBJECT_ID('dbo.vw_LegalReporteVencimientos', 'V') IS NOT NULL
    DROP VIEW dbo.vw_LegalReporteVencimientos;
GO
CREATE VIEW dbo.vw_LegalReporteVencimientos AS
SELECT
    'Contrato' AS Tipo,
    c.CodigoContrato AS Codigo,
    c.Titulo AS Descripcion,
    ISNULL(c.Pais, 'Ecuador') AS Pais,
    ISNULL(c.AbogadaResponsable, '') AS Responsable,
    c.FechaVencimiento AS FechaVencimiento,
    DATEDIFF(DAY, CAST(DATEADD(HOUR,-5,GETUTCDATE()) AS DATE), CAST(c.FechaVencimiento AS DATE)) AS DiasRestantes,
    ISNULL(c.EtapaActual, '') AS Estado
FROM dbo.LegalContratos c
WHERE c.FechaVencimiento IS NOT NULL

UNION ALL

SELECT
    'Poder / Nombramiento' AS Tipo,
    ISNULL(s.Codigo, '') AS Codigo,
    p.Apoderado + ' (' + ISNULL(p.CargoTipoPoder, p.TipoInstrumento) + ')' AS Descripcion,
    ISNULL(s.Pais, 'Ecuador') AS Pais,
    ISNULL(s.RepresentanteLegal, '') AS Responsable,
    p.FechaVencimiento AS FechaVencimiento,
    DATEDIFF(DAY, CAST(DATEADD(HOUR,-5,GETUTCDATE()) AS DATE), CAST(p.FechaVencimiento AS DATE)) AS DiasRestantes,
    ISNULL(p.Estado, '') AS Estado
FROM dbo.LegalPoderes p
INNER JOIN dbo.LegalSociedades s ON s.Id = p.SociedadId
WHERE p.FechaVencimiento IS NOT NULL
  AND UPPER(ISNULL(p.Estado,'')) NOT IN ('REVOCADO','ANULADO')

UNION ALL

SELECT
    'Obligación' AS Tipo,
    ISNULL(o.Materia, '') AS Codigo,
    o.TituloObligacion AS Descripcion,
    ISNULL(o.Pais, 'Ecuador') AS Pais,
    ISNULL(o.ProfesionalLocal, '') AS Responsable,
    o.FechaVencimiento AS FechaVencimiento,
    DATEDIFF(DAY, CAST(DATEADD(HOUR,-5,GETUTCDATE()) AS DATE), CAST(o.FechaVencimiento AS DATE)) AS DiasRestantes,
    ISNULL(o.Estado, '') AS Estado
FROM dbo.LegalMatrizObligaciones o
WHERE o.FechaVencimiento IS NOT NULL
  AND UPPER(ISNULL(o.Estado,'')) NOT IN ('CUMPLIDA','CERRADA')

UNION ALL

SELECT
    'Calendario (' + ISNULL(ev.TipoActuacion,'EVENTO') + ')' AS Tipo,
    ISNULL(ev.CodigoExpediente, '') AS Codigo,
    ev.Titulo AS Descripcion,
    ISNULL(ev.CodigoPais, 'EC') AS Pais,
    ISNULL(r.Nombre, '') AS Responsable,
    ev.FechaEvento AS FechaVencimiento,
    DATEDIFF(DAY, CAST(DATEADD(HOUR,-5,GETUTCDATE()) AS DATE), CAST(ev.FechaEvento AS DATE)) AS DiasRestantes,
    ISNULL(ev.EstadoEvento, 'PENDIENTE') AS Estado
FROM dbo.Legal_CalendarioEventos ev
LEFT JOIN dbo.LegalResponsables r ON r.ResponsableId = ev.IdResponsableTitular
WHERE ev.FechaEvento IS NOT NULL
  AND UPPER(ISNULL(ev.EstadoEvento,'')) NOT IN ('CUMPLIDO','CANCELADO');
GO
