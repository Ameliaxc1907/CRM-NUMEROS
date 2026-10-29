# Solo tablas/procedimiento temporales de la conexion. No cambia ventas reales ni llama al SRI.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Add-Type -AssemblyName System.Web
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $root 'bin\AspxMvc.dll'))
$service = $assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesService', $true)
$rule = $service.GetMethod('EsServicioReclamoId', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($id in @(60,61,66,67,68,69,97,98,55)) {
    if ([bool]$rule.Invoke($null, @([int]$id)) -ne ($id -in @(66,67,68,69))) {
        throw "La opcion de negociacion no respeta los cuatro reclamos: $id."
    }
}
$page = $assembly.GetType('AspxMvc.GTVENTAS', $true)
$checkbox = $page.GetField('chkNegociacionConNumeros', [Reflection.BindingFlags]'Instance,NonPublic')
if ($checkbox.FieldType -ne [System.Web.UI.HtmlControls.HtmlInputCheckBox]) {
    throw 'La nueva opcion debe usar un checkbox HTML estandar.'
}
$notesSource = [IO.File]::ReadAllText((Join-Path $root 'GestionTributaria\NotasNegociacionesService.cs'))
$notesFilter = [regex]::Match($notesSource, '(?s)private const string FiltroRutaNegociacionSql = @"(?<sql>.*?)";').Groups['sql'].Value
if ([string]::IsNullOrWhiteSpace($notesFilter)) { throw 'No se encontro el filtro real de Notas y Negociaciones.' }
$config = [xml][IO.File]::ReadAllText((Join-Path $root 'Web.config'))
$node = $config.SelectSingleNode('/configuration/connectionStrings/add[@name="DB_9AE444_facturacionAvConnectionString"]')
$builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($node.GetAttribute('connectionString'))
$builder['Data Source'] = 'tcp:' + $builder.DataSource
$builder['Connect Timeout'] = 15
$cn = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
try {
    $cn.Open()
    $cn.ChangeDatabase('tempdb')
    $cmd = $cn.CreateCommand()
    $cmd.CommandTimeout = 30
    $cmd.CommandText = @'
CREATE TABLE #GTCLIENTESSERVICIOS(sec INT PRIMARY KEY,idServicio INT,NegociacionConNumeros BIT NULL,
 estadoEliminado VARCHAR(10),estado VARCHAR(50),estadoProceso INT,FechaFinalizacionAnalisis DATETIME);
CREATE TABLE #AnalisisOportunidadTramite(Id INT PRIMARY KEY,VentaId INT,Estado VARCHAR(40),FechaActualizacion DATETIME);
CREATE TABLE #GTSEGUIMIENTOTRAMITES(sec INT PRIMARY KEY,idOportunidad INT,activo BIT,fechaAcreditacionFinal DATETIME,
 nroContestacion NVARCHAR(100),pdfContestacion NVARCHAR(100),resolucionValidada BIT,estadoCrm VARCHAR(30),fechaActualizacion DATETIME);
CREATE TABLE #GTORDENESDEVOLUCIONES(Id INT PRIMARY KEY,VentaId INT,Estado VARCHAR(25),ActualizadoPor INT,CreadoPor INT,
 ValorRecuperable DECIMAL(18,2),ValorServicioPropuesto DECIMAL(18,2),FechaActualizacion DATETIME);
CREATE TABLE #GTOrdenDevolucionGestion(OrdenId INT PRIMARY KEY,Etapa VARCHAR(25),UsuarioActualiza INT,Departamento VARCHAR(20),
 Aceptacion VARCHAR(10),FechaActualizacion DATETIME);
CREATE TABLE #GTOrdenDevolucionHistorial(OrdenId INT,Etapa VARCHAR(25),Departamento VARCHAR(20),Aceptacion VARCHAR(10),
 ValorRecuperable DECIMAL(18,2),ValorServicioPropuesto DECIMAL(18,2),Observaciones NVARCHAR(2000),UsuarioId INT);
CREATE TABLE #GTSEGUIMIENTOTRAMITESLOG(idSeguimiento INT,tipo VARCHAR(40),estadoAnterior VARCHAR(100),estadoNuevo VARCHAR(100),mensaje NVARCHAR(1500));
'@
    [void]$cmd.ExecuteNonQuery()
    $migration = [IO.File]::ReadAllText((Join-Path $root 'db\20261029_002_cierre_manual_reclamos.sql'))
    $procedure = $migration.Substring($migration.IndexOf('CREATE OR ALTER PROCEDURE'))
    $procedure = $procedure.Replace('CREATE OR ALTER PROCEDURE dbo.GTResolverRutaReclamo', 'CREATE PROCEDURE #ResolverRuta')
    foreach ($table in @('GTCLIENTESSERVICIOS','AnalisisOportunidadTramite','GTSEGUIMIENTOTRAMITESLOG',
        'GTSEGUIMIENTOTRAMITES','GTORDENESDEVOLUCIONES','GTOrdenDevolucionGestion','GTOrdenDevolucionHistorial')) {
        $procedure = $procedure.Replace('dbo.' + $table, '#' + $table)
    }
    $cmd.CommandText = [regex]::Replace($procedure, '(?im)^GO\s*$', '')
    [void]$cmd.ExecuteNonQuery()
    $checks = @'
-- Ocho casos: ambas elecciones, los dos legados/no aplicables, providencia sin resolucion y orden cancelada.
INSERT #GTCLIENTESSERVICIOS(sec,idServicio,NegociacionConNumeros,estadoEliminado,estado,estadoProceso)
VALUES (1,66,0,'NO','PROCESADO',6),(2,67,1,'NO','PROCESADO',6),(3,68,NULL,'NO','PROCESADO',6),
 (4,61,0,'NO','PROCESADO',6),(5,69,1,'NO','PROCESADO',6),(6,69,0,'NO','PROCESADO',6),
 (7,69,0,'NO','PROCESADO',6),(8,68,0,'NO','PROCESADO',6);
INSERT #AnalisisOportunidadTramite(Id,VentaId,Estado) SELECT sec,sec,'EN_SEGUIMIENTO' FROM #GTCLIENTESSERVICIOS;
INSERT #GTORDENESDEVOLUCIONES(Id,VentaId,Estado,CreadoPor,ValorRecuperable,ValorServicioPropuesto)
 SELECT sec,sec,CASE WHEN sec=6 THEN 'CANCELAR' ELSE 'PROCESAR' END,54,1000,100 FROM #GTCLIENTESSERVICIOS;
INSERT #GTOrdenDevolucionGestion(OrdenId,Etapa,Departamento,Aceptacion,UsuarioActualiza)
 SELECT sec,'EN_SEGUIMIENTO','ANALISIS','ACEPTADA',54 FROM #GTCLIENTESSERVICIOS;
INSERT #GTSEGUIMIENTOTRAMITES(sec,idOportunidad,activo,nroContestacion,resolucionValidada,estadoCrm)
 SELECT sec,sec,1,CASE WHEN sec=5 THEN NULL ELSE 'RES-001' END,0,
 CASE WHEN sec=5 THEN 'PROVIDENCIA' ELSE 'CONTESTACION' END FROM #GTCLIENTESSERVICIOS;
INSERT #GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,estadoNuevo,mensaje)
VALUES(2,'ENDOSO_SRI','ENDOSO-VERIFICADO','Evidencia del worker');
EXEC #ResolverRuta 1;
IF NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITES WHERE sec=1 AND estadoCrm='CONTESTACION' AND activo=1)
 THROW 51390,'Sin negociacion: debe esperar la confirmacion manual en Seguimiento.',1;
IF NOT EXISTS(SELECT 1 FROM #GTORDENESDEVOLUCIONES WHERE Id=1 AND Estado='PROCESAR')
 OR NOT EXISTS(SELECT 1 FROM #GTCLIENTESSERVICIOS WHERE sec=1 AND estadoProceso=6 AND FechaFinalizacionAnalisis IS NULL)
 OR NOT EXISTS(SELECT 1 FROM #GTOrdenDevolucionGestion WHERE OrdenId=1 AND Etapa='EN_SEGUIMIENTO')
 THROW 51390,'Recibir la contestacion cerro anticipadamente la venta o su orden.',1;
EXEC #ResolverRuta 2;
IF NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITES WHERE sec=2 AND estadoCrm='EN_NEGOCIACION' AND activo=1)
 OR NOT EXISTS(SELECT 1 FROM #GTOrdenDevolucionGestion WHERE OrdenId=2 AND Etapa='EN_NEGOCIACION')
 THROW 51390,'Con negociacion: no se traslado a su bandeja.',1;
IF NOT EXISTS(SELECT 1 FROM #GTORDENESDEVOLUCIONES WHERE Id=2 AND Estado='PROCESAR')
 THROW 51390,'Se cerro la orden antes de completar negociacion.',1;
EXEC #ResolverRuta 1;
EXEC #ResolverRuta 2;
UPDATE #GTSEGUIMIENTOTRAMITES SET estadoCrm='CONTESTACION' WHERE sec=2;
EXEC #ResolverRuta 2;
IF (SELECT COUNT(*) FROM #GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento IN (1,2) AND tipo='RUTA_RECLAMO')<>1
 OR NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITES WHERE sec=2 AND estadoCrm='EN_NEGOCIACION')
 THROW 51390,'Reintentar la ruta duplico auditoria o perdio la etapa.',1;
EXEC #ResolverRuta @SeguimientoId=1,@UsuarioId=54,@FinalizarSinNegociacion=1;
IF NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITES WHERE sec=1 AND estadoCrm='FINALIZADO' AND activo=0)
 OR NOT EXISTS(SELECT 1 FROM #GTORDENESDEVOLUCIONES WHERE Id=1 AND Estado='FINALIZADO')
 OR NOT EXISTS(SELECT 1 FROM #GTCLIENTESSERVICIOS WHERE sec=1 AND estadoProceso=1)
 OR NOT EXISTS(SELECT 1 FROM #GTOrdenDevolucionGestion WHERE OrdenId=1 AND Etapa='FINALIZADA')
 THROW 51390,'La confirmacion manual no cerro todas las entidades.',1;
EXEC #ResolverRuta 1;
IF (SELECT COUNT(*) FROM #GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=1)<>1
 THROW 51390,'La revision posterior repitio el cierre manual.',1;
EXEC #ResolverRuta 3;
EXEC #ResolverRuta 4;
EXEC #ResolverRuta 5;
EXEC #ResolverRuta 6;
IF EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento IN (3,4,5,6))
 THROW 51390,'Se altero un legado, servicio excluido, providencia o cancelacion.',1;
BEGIN TRANSACTION;
UPDATE #GTSEGUIMIENTOTRAMITES SET nroContestacion='RES-TEMPORAL' WHERE sec=5;
EXEC #ResolverRuta 5;
ROLLBACK;
IF NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITES WHERE sec=5 AND estadoCrm='PROVIDENCIA' AND nroContestacion IS NULL)
 OR EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=5)
 THROW 51390,'La ruta no respeta la transaccion del llamador.',1;
-- Una resolucion manual validada tambien activa la ruta, sin depender de un PDF.
UPDATE #GTSEGUIMIENTOTRAMITES SET nroContestacion=NULL,resolucionValidada=1 WHERE sec=7;
EXEC #ResolverRuta 7;
IF NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITES WHERE sec=7 AND activo=1)
 THROW 51390,'Registrar una resolucion no debe finalizar el reclamo automaticamente.',1;
-- El PDF de contestacion es evidencia suficiente, incluso si todavia no se extrajo su numero.
UPDATE #GTSEGUIMIENTOTRAMITES SET nroContestacion=NULL,pdfContestacion='resolucion.pdf' WHERE sec=8;
EXEC #ResolverRuta 8;
IF NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITES WHERE sec=8 AND activo=1)
 THROW 51390,'La contestacion PDF no debe finalizar el reclamo automaticamente.',1;
BEGIN TRY
 EXEC #ResolverRuta @SeguimientoId=5,@UsuarioId=54,@FinalizarSinNegociacion=1;
 THROW 51390,'Se permitio cerrar sin contestacion.',1;
END TRY
BEGIN CATCH
 IF ERROR_NUMBER()<>51290 THROW;
END CATCH;
BEGIN TRY
 EXEC #ResolverRuta @SeguimientoId=7,@FinalizarSinNegociacion=1;
 THROW 51390,'Se permitio cerrar sin usuario.',1;
END TRY
BEGIN CATCH
 IF ERROR_NUMBER()<>51290 THROW;
END CATCH;
EXEC #ResolverRuta @SeguimientoId=7,@UsuarioId=54,@FinalizarSinNegociacion=1;
EXEC #ResolverRuta @SeguimientoId=8,@UsuarioId=54,@FinalizarSinNegociacion=1;
-- El cierre administrativo acreditado sincroniza las tres entidades de la ruta nueva.
UPDATE #GTSEGUIMIENTOTRAMITES SET fechaAcreditacionFinal=GETDATE(),estadoCrm='FINALIZADO',activo=0 WHERE sec=2;
EXEC #ResolverRuta @SeguimientoId=2,@UsuarioId=54,@CerrarNegociacion=1;
IF NOT EXISTS(SELECT 1 FROM #GTORDENESDEVOLUCIONES WHERE Id=2 AND Estado='FINALIZADO')
 OR NOT EXISTS(SELECT 1 FROM #GTCLIENTESSERVICIOS WHERE sec=2 AND estadoProceso=1)
 OR NOT EXISTS(SELECT 1 FROM #GTOrdenDevolucionGestion WHERE OrdenId=2 AND Etapa='FINALIZADA')
 THROW 51390,'El cierre de negociacion no sincronizo venta/orden/bandeja.',1;
IF (SELECT COUNT(*) FROM #GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=2 AND tipo='RUTA_RECLAMO')<>2
 THROW 51390,'Falta auditoria del cierre de negociacion.',1;
IF NOT EXISTS(SELECT 1 FROM #GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=2 AND tipo='ENDOSO_SRI' AND estadoNuevo='ENDOSO-VERIFICADO')
 THROW 51390,'La transicion altero el endoso obtenido por el worker.',1;
IF (SELECT COUNT(*) FROM #GTSEGUIMIENTOTRAMITES g JOIN #GTCLIENTESSERVICIOS v ON v.sec=g.idOportunidad WHERE __FILTRO_NOTAS__)<>2
 THROW 51390,'Notas incluye una ruta sin negociacion, una providencia o excluye el legado.',1;
SELECT 'Rutas SQL correctas: la contestacion mantiene activo el reclamo, cierre solo con confirmacion manual, negociacion conservada, permisos, legados, reintentos y rollback.';
'@
    $cmd.CommandText = $checks.Replace('__FILTRO_NOTAS__', $notesFilter)
    Write-Output $cmd.ExecuteScalar()
} finally { $cn.Dispose() }
