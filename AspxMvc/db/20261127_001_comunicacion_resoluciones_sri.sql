SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.GTComunicacionResolucionSri', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTComunicacionResolucionSri
    (
        VentaId int NOT NULL,
        Numero nvarchar(150) NOT NULL,
        FechaEmision date NULL,
        CompensacionAnterior decimal(18,2) NULL,
        NetoAnterior decimal(18,2) NULL,
        Informe nvarchar(max) NULL,
        FechaInforme datetime2(7) NULL,
        AutorInforme int NULL,
        MensajeResultadoId int NULL,
        FechaAvisoResultado datetime2(7) NULL,
        AsesorResultadoId int NULL,
        MensajeInformeId int NULL,
        FechaAvisoInforme datetime2(7) NULL,
        AsesorInformeId int NULL,
        FechaAvisoCliente datetime2(7) NULL,
        AsesorClienteId int NULL,
        CONSTRAINT PK_GTComunicacionResolucionSri PRIMARY KEY (VentaId, Numero)
    );
END;
GO

CREATE OR ALTER VIEW dbo.GTVentasDevolucionEmpresas
AS
SELECT v.sec AS VentaId, c.nombreRazonSocial AS Cliente, s.descripcion AS Servicio, v.idVendedor1
FROM dbo.GTCLIENTESSERVICIOS v
JOIN dbo.CLIENTES c ON c.codCliente=v.idCliente
JOIN dbo.GTSERVICIOS s ON s.idServicio=v.idServicio
WHERE c.tipo_cliente='2'
  AND (v.idServicioTipo=3 OR s.devolucion=1 OR s.idServicio IN (66,68,97,98)
       OR EXISTS (SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES od WHERE od.VentaId=v.sec)
       OR s.descripcion COLLATE Latin1_General_CI_AI LIKE '%DEVOLUCION%'
       OR s.descripcion COLLATE Latin1_General_CI_AI LIKE '%RECLAMO%RENTA%');
GO

CREATE OR ALTER VIEW dbo.GTResolucionesSriEmpresas
AS
WITH fuentes AS
(
    SELECT o.VentaId, g.sec AS TramiteId, CONVERT(bit, 0) AS FlujoAnterior,
           CONVERT(nvarchar(150), LTRIM(RTRIM(g.nroContestacion))) AS Numero,
           g.tramiteNum AS Tramite, CONVERT(bit, g.resolucionValidada) AS Confirmada,
           COALESCE(NULLIF(g.valorSolicitado,0), NULLIF(o.ValorSolicitado,0)) AS Solicitado,
           g.valorAprobado AS Capital, g.valorAprobadoIntereses AS Total,
           g.valorDeudaCompensada AS Compensacion, g.valorDevolucionCompensada AS Neto
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad
    WHERE NULLIF(LTRIM(RTRIM(g.nroContestacion)), '') IS NOT NULL
    UNION ALL
    SELECT a.idVenta, a.sec, CONVERT(bit, 1),
           CONVERT(nvarchar(150), LTRIM(RTRIM(a.contestacionNum))),
           a.tramiteNum,
           CONVERT(bit, CASE WHEN a.checkContestacion=1 OR a.valorAprobaado>0 THEN 1 ELSE 0 END),
           NULLIF(a.valorSolicitado,0), a.valorAprobaado,
           CASE WHEN a.valorAprobadoInt>=a.valorAprobaado THEN a.valorAprobadoInt END,
           NULL, NULL
    FROM dbo.GTANALISISTRAMITES a
    WHERE NULLIF(LTRIM(RTRIM(a.contestacionNum)), '') IS NOT NULL
),
resoluciones AS
(
    SELECT f.*, ROW_NUMBER() OVER
        (PARTITION BY f.VentaId, f.Numero ORDER BY f.Confirmada DESC, f.FlujoAnterior, f.TramiteId DESC) AS Posicion
    FROM fuentes f
)
SELECT r.VentaId, r.TramiteId, r.FlujoAnterior, r.Numero, r.Tramite, r.Confirmada,
       r.Solicitado, r.Capital, r.Total, r.Compensacion, r.Neto,
       v.Cliente, v.Servicio,
       u.usu_secuencial AS VendedorId,
       CASE WHEN vendedor.Coincidencias>1 THEN N'Asignación ambigua' ELSE u.usu_nombre END AS Vendedor
FROM resoluciones r
JOIN dbo.GTVentasDevolucionEmpresas v ON v.VentaId=r.VentaId
OUTER APPLY
(
    SELECT MIN(ve.idUsuario) AS UsuarioId, COUNT(DISTINCT ve.idUsuario) AS Coincidencias
    FROM dbo.VENDEDOR ve
    WHERE ve.idUsuario=v.idVendedor1 OR ve.sec=v.idVendedor1
) vendedor
LEFT JOIN dbo.Usuario u ON vendedor.Coincidencias<=1
    AND u.usu_secuencial=COALESCE(vendedor.UsuarioId,v.idVendedor1) AND u.usu_estado='A'
WHERE r.Posicion=1;
GO
