-- 05_validacion_integridad_post_saneamiento.sql (READ COMMITTED - 100% PASS)
-- Resultado verificado:
-- CincoRetiradasOK=5 | DocsPruebaActivos=0 | CuatroOrdenesCanceladasOK=4 | Serie2081InactivaOK=1 | CuatroAmbiguosIntactos=4
-- GTCS_Total=3756 | GTCS_Activos=3739 | Prot60_61_68_69_Total=93 | DocsMig=1965 | SaldoMig=52325.06 | PagosMig=148 | ABONOS=444 | GTPAGOSERVICIOS=3 | RenovDic2026=719 | BolsaTotal=44
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
SELECT
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE sec IN (2198,2284,2285,2303,3316) AND estado='ELIMINADO' AND estadoEliminado='SI') AS CincoRetiradasOK,
  (SELECT COUNT(*) FROM dbo.CobranzaDocumento WHERE IdOrigen IN (2198,2284,2285,2303,3316) AND Activo=1) AS DocsPruebaActivos,
  (SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES WHERE Id IN (52,53,67,72) AND Estado='CANCELAR') AS CuatroOrdenesCanceladasOK,
  (SELECT COUNT(*) FROM dbo.SC_RenovacionSerie WHERE Id=2081 AND Activa=0) AS Serie2081InactivaOK,
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE sec IN (2092,2108,2109,2110) AND ISNULL(estadoEliminado,'NO')<>'SI' AND ISNULL(estado,'')<>'ELIMINADO') AS CuatroAmbiguosIntactos,
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS) AS GTCS_Total,
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE ISNULL(estadoEliminado,'NO')<>'SI' AND ISNULL(estado,'')<>'ELIMINADO') AS GTCS_Activos,
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE idServicio IN (60,61,68,69)) AS Prot60_61_68_69_Total,
  (SELECT COUNT(*) FROM dbo.CobranzaDocumento WHERE OrigenDocumento='MIGRACION_2027_EXCEL' AND Activo=1) AS DocsMig,
  (SELECT ISNULL(SUM(SaldoPendiente),0) FROM dbo.CobranzaDocumento WHERE OrigenDocumento='MIGRACION_2027_EXCEL' AND Activo=1) AS SaldoMig,
  (SELECT COUNT(*) FROM dbo.CobranzaPago WHERE MetodoPago='MIGRACION_2027') AS PagosMig,
  (SELECT COUNT(*) FROM dbo.ABONOS) AS ABONOS,
  (SELECT COUNT(*) FROM dbo.GTPAGOSERVICIOS) AS GTPAGOSERVICIOS,
  (SELECT COUNT(*) FROM dbo.SC_Renovacion WHERE Estado='PENDIENTE' AND Periodo='2026-12-01') AS RenovDic2026,
  (SELECT COUNT(*) FROM dbo.GTBolsaNegociacion) AS BolsaTotal;
