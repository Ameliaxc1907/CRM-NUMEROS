param([string]$ProjectPath = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$taskTemp = Join-Path ([IO.Path]::GetTempPath()) ('CodexModelo360_' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($taskTemp)
$taskDb = [IO.Path]::GetFileName($taskTemp)
$localMaster = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=30'
$localDb = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=' + $taskDb + ';Integrated Security=True'
$created = $false
$checks = 0
function Invoke-Sql([string]$sql, [string]$connectionString = $localDb) {
    if (!$connectionString.StartsWith('Data Source=(localdb)\')) { throw 'Solo se permite LocalDB.' }
    $connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $sql
        $command.CommandTimeout = 30
        return $command.ExecuteScalar()
    } finally { $connection.Dispose() }
}
function Assert-Check([bool]$ok, [string]$message) {
    if (!$ok) { throw $message }
    $script:checks++
    Write-Host ('OK: ' + $message)
}
function Assert-Reject([string]$sql, [int[]]$numbers, [string]$message) {
    $rejected = $false
    try { [void](Invoke-Sql $sql) }
    catch {
        $errorSql = $_.Exception
        while ($errorSql -and !($errorSql -is [System.Data.SqlClient.SqlException])) { $errorSql = $errorSql.InnerException }
        if (!$errorSql -or $errorSql.Number -notin $numbers) { throw }
        $rejected = $true
    }
    Assert-Check $rejected $message
}
function New-InteractionSql([string]$metadata = '', [string]$base = '', [string]$operation = ([guid]::NewGuid().ToString())) {
    # Datos ficticios constantes; no se reciben valores de usuarios ni conexiones de la aplicacion.
    if (!$base) { $base = "1,1,GETDATE(),N'Interacción','RESUELTO',N'Resumen de prueba'" }
    if (!$metadata) { $metadata = "1,101,201,'LLAMADA',NULL,'SERVICIO_TRAMITE',NULL,N'Contacto de prueba',NULL,DATEADD(MINUTE,-5,SYSUTCDATETIME()),SYSUTCDATETIME(),N'Comercial'" }
    return @"
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario) VALUES($base);
 DECLARE @id int=CONVERT(int,SCOPE_IDENTITY());
 INSERT dbo.Xperticia360Interaccion(AtencionId,ClienteId,VentaId,ContactoId,Canal,CanalOtro,Motivo,MotivoOtro,Titulo,Acuerdos,FechaConversacionUtc,FechaRegistroUtc,AreaRegistro,OperacionId)
 VALUES(@id,$metadata,'$operation');
 COMMIT;
 SELECT @id;
END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;
"@
}
function Get-LegacySnapshot {
    return Invoke-Sql 'SELECT * FROM dbo.Xperticia360Atencion WHERE Id<=3 ORDER BY Id FOR XML RAW, BINARY BASE64;'
}
try {
    [void](Invoke-Sql ("CREATE DATABASE [$taskDb] ON (NAME=N'$taskDb',FILENAME=N'" + (Join-Path $taskTemp 'test.mdf').Replace("'","''") + "') LOG ON (NAME=N'${taskDb}_log',FILENAME=N'" + (Join-Path $taskTemp 'test.ldf').Replace("'","''") + "');") $localMaster)
    $created = $true
    $migration = [IO.File]::ReadAllText((Join-Path $ProjectPath 'db/20261116_001_cliente360_interacciones.sql'))
    $verification = [IO.File]::ReadAllText((Join-Path $ProjectPath 'db/20261116_002_cliente360_interacciones_verificar.sql'))
    $rollback = [IO.File]::ReadAllText((Join-Path $ProjectPath 'db/20261116_003_cliente360_interacciones_revertir_vacio.sql'))
    Assert-Reject $migration @(51620) 'Faltan dependencias: error controlado y sin instalacion parcial'
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360Interaccion'") -eq 0) 'El fallo inicial no deja tablas nuevas'
    [void](Invoke-Sql @'
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1)); INSERT dbo.CLIENTES VALUES(1,'A'),(2,'A'),(3,'I');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,usu_estado varchar(1)); INSERT dbo.Usuario VALUES(1,'A'),(2,'A'),(3,'I');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int); INSERT dbo.GTCLIENTESSERVICIOS VALUES(101,1),(102,2),(103,1);
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit); INSERT dbo.GTCONTACTOS VALUES(201,1,1),(202,2,1),(203,1,0),(204,1,1);
CREATE TABLE dbo.Tarea(tar_secuencial int IDENTITY PRIMARY KEY,tar_asunto nvarchar(500),tar_descripcion nvarchar(max),tar_inicio datetime,tar_fin datetime,usu_secuencial int,usu_asignado int,tar_alerta_enviada bit,tar_estado nvarchar(20),tar_proxima_alerta datetime);
INSERT dbo.Tarea(tar_asunto,tar_descripcion,usu_secuencial,usu_asignado,tar_estado) VALUES(N'Original',N'ALTA',1,2,'Pendiente');
'@)
    [void](Invoke-Sql ([IO.File]::ReadAllText((Join-Path $ProjectPath 'db/20260805_001_xperticia360_atenciones.sql'))))
    [void](Invoke-Sql @'
INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,TipoAtencion,Estado,Comentario,ArchivoNombre,ArchivoRuta) VALUES
 (1,1,N'Llamada','EN_SEGUIMIENTO',N'Gestion historica','manual.pdf','~/Uploads/Xperticia360/manual.pdf'),
 (1,0,N'Actividad automática','RESUELTO',N'Evento antiguo con usuario cero',NULL,NULL),
 (999,999,N'Historico','ESTADO_ANTIGUO',N'Referencia antigua sin catalogo',NULL,NULL);
'@)
    $legacy = Get-LegacySnapshot
    $agenda = Invoke-Sql 'SELECT * FROM dbo.Tarea FOR XML RAW, BINARY BASE64;'
    Assert-Check ((Invoke-Sql $verification) -eq $taskDb) 'La comprobacion de solo lectura funciona antes de migrar'
    [void](Invoke-Sql $migration)
    Assert-Check ((Get-LegacySnapshot) -eq $legacy) 'Aplicar el modelo conserva exactamente todos los valores historicos'
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.Xperticia360Interaccion')") -eq 15) 'Extension minima de quince columnas sin duplicar comentario o estado'
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion') AND is_disabled=0 AND is_not_trusted=0") -eq 6) 'Seis restricciones comprobadas y activas'
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion') AND is_disabled=0 AND is_not_trusted=0") -eq 2) 'Claves foraneas a la atencion y su cliente'
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM sys.triggers WHERE name IN('TR_Cliente360Interaccion_Validar','TR_Cliente360Atencion_ProtegerOrigen') AND is_disabled=0") -eq 2) 'Validaciones activas en metadata y contenido base'
    [void](Invoke-Sql $migration)
    Assert-Check ((Get-LegacySnapshot) -eq $legacy) 'Repetir la migracion vacia conserva el historial'
    Assert-Check ((Invoke-Sql $verification) -eq $taskDb) 'La comprobacion de solo lectura funciona despues de migrar'
    [void](Invoke-Sql $rollback)
    [void](Invoke-Sql $rollback)
    Assert-Check ((Get-LegacySnapshot) -eq $legacy -and [int](Invoke-Sql "SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360Interaccion'") -eq 0) 'Reversion vacia repetible sin perder gestiones anteriores'
    [void](Invoke-Sql 'CREATE TABLE dbo.Xperticia360Interaccion(AtencionId varchar(20));')
    Assert-Reject $migration @(51621) 'Instalacion parcial incompatible: rechazo controlado'
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM sys.triggers WHERE name LIKE 'TR_Cliente360%'") -eq 0) 'La instalacion parcial no crea validaciones a medias'
    [void](Invoke-Sql 'DROP TABLE dbo.Xperticia360Interaccion;')
    [void](Invoke-Sql $migration)
    [void](Invoke-Sql 'ALTER TABLE dbo.Xperticia360Interaccion NOCHECK CONSTRAINT CK_Xperticia360Interaccion_Canal;')
    Assert-Reject $migration @(51621) 'Una restriccion deshabilitada requiere revision explicita'
    [void](Invoke-Sql 'ALTER TABLE dbo.Xperticia360Interaccion WITH CHECK CHECK CONSTRAINT CK_Xperticia360Interaccion_Canal; DISABLE TRIGGER dbo.TR_Cliente360Interaccion_Validar ON dbo.Xperticia360Interaccion;')
    Assert-Reject $migration @(51621) 'Un trigger deshabilitado requiere revision explicita'
    [void](Invoke-Sql 'ENABLE TRIGGER dbo.TR_Cliente360Interaccion_Validar ON dbo.Xperticia360Interaccion;')
    [void](Invoke-Sql @'
INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,TipoAtencion,Estado,Comentario) VALUES(1,1,'Manual','RESUELTO',N'Manual actual'),(1,0,N'Actividad automática','RESUELTO',N'Original 104');
UPDATE dbo.Xperticia360Atencion SET Comentario=N'Autorizacion actualizada' WHERE UsuarioId=0 AND Id>3;
'@)
    Assert-Check ([int](Invoke-Sql 'SELECT COUNT(*) FROM dbo.Xperticia360Interaccion;') -eq 0) 'Los escritores anteriores siguen funcionando sin generar interacciones ficticias'
    $operation = [guid]::NewGuid().ToString()
    $id = [int](Invoke-Sql (New-InteractionSql -operation $operation))
    Assert-Check ($id -gt 0 -and [int](Invoke-Sql "SELECT COUNT(*) FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id AND VentaId=101 AND ContactoId=201") -eq 1) 'Alta atomica con venta y contacto del mismo cliente'
    $initialVersion = Invoke-Sql "SELECT CONVERT(varchar(18),CONVERT(binary(8),Version),1) FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id"
    [void](Invoke-Sql $migration)
    Assert-Check ((Invoke-Sql "SELECT CONVERT(varchar(18),CONVERT(binary(8),Version),1) FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id") -eq $initialVersion -and (Get-LegacySnapshot) -eq $legacy) 'Repetir con datos nuevos conserva contenido y version'
    $count = [int](Invoke-Sql 'SELECT COUNT(*) FROM dbo.Xperticia360Atencion')
    Assert-Reject (New-InteractionSql -operation $operation) @(2601,2627) 'Una misma operacion no genera dos interacciones'
    Assert-Check ([int](Invoke-Sql 'SELECT COUNT(*) FROM dbo.Xperticia360Atencion') -eq $count) 'Un fallo de metadata revierte tambien la atencion base'
    Assert-Reject "INSERT dbo.Xperticia360Interaccion(AtencionId,ClienteId,Canal,Motivo,Titulo,FechaConversacionUtc,OperacionId) VALUES($id,1,'LLAMADA','SEGUIMIENTO_GENERAL','Duplicado',DATEADD(MINUTE,-1,SYSUTCDATETIME()),NEWID())" @(2601,2627) 'Solo existe una extension por atencion'
    $general = "1,NULL,NULL,'CORREO',NULL,'CONSULTA_SOPORTE',NULL,N'Consulta general',NULL,DATEADD(DAY,-1,SYSUTCDATETIME()),SYSUTCDATETIME(),NULL"
    [void](Invoke-Sql (New-InteractionSql -metadata $general))
    [void](Invoke-Sql (New-InteractionSql -metadata $general))
    # El texto puede repetirse en operaciones distintas, nunca se deduplica por contenido.
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM dbo.Xperticia360Interaccion WHERE VentaId IS NULL AND ContactoId IS NULL") -eq 2) 'Conversaciones generales y textos iguales con operaciones distintas son validos'
    $valid = "1,101,201,'LLAMADA',NULL,'SERVICIO_TRAMITE',NULL,N'Contacto de prueba',NULL,DATEADD(MINUTE,-5,SYSUTCDATETIME()),SYSUTCDATETIME(),N'Comercial'"
    foreach ($case in @(
        @($valid.Replace('1,101,201,','1,102,201,'),51622,'Venta de otro cliente'),
        @($valid.Replace('1,101,201,','1,999,201,'),51622,'Venta inexistente'),
        @($valid.Replace('1,101,201,','1,101,202,'),51622,'Contacto de otro cliente'),
        @($valid.Replace('1,101,201,','1,101,999,'),51622,'Contacto inexistente'),
        @($valid.Replace('1,101,201,','1,101,203,'),51622,'Contacto inactivo'),
        @($valid.Replace('1,101,201,','2,102,202,'),51624,'Cliente de metadata diferente al de la atencion'),
        @($valid.Replace("'LLAMADA'","'INVALIDO'"),547,'Canal fuera del catalogo'),
        @($valid.Replace("'SERVICIO_TRAMITE'","'INVALIDO'"),547,'Motivo fuera del catalogo'),
        @($valid.Replace("'LLAMADA'","'OTRO'"),547,'Canal Otro sin detalle'),
        @($valid.Replace("'SERVICIO_TRAMITE'","'OTRO'"),547,'Motivo Otro sin detalle'),
        @($valid.Replace("'LLAMADA',NULL","'OTRO',N'   '"),547,'Detalle Otro compuesto por espacios'),
        @($valid.Replace("'LLAMADA',NULL","'LLAMADA',N'Sobrante'"),547,'Detalle de Otro sin elegir Otro'),
        @($valid.Replace("N'Contacto de prueba'","N'   '"),547,'Titulo vacio'),
        @($valid.Replace("N'Contacto de prueba',NULL","N'Contacto de prueba',N'   '"),547,'Acuerdos compuestos por espacios'),
        @($valid.Replace("N'Comercial'","N'   '"),547,'Area compuesta por espacios'),
        @($valid.Replace('1,101,201,','1,0,201,'),547,'Identificador de venta cero'),
        @($valid.Replace('DATEADD(MINUTE,-5,SYSUTCDATETIME())',"TODATETIMEOFFSET(DATEADD(MINUTE,-5,SYSUTCDATETIME()),'-05:00')"),547,'Instante con desplazamiento distinto de UTC'),
        @($valid.Replace('DATEADD(MINUTE,-5,SYSUTCDATETIME())','DATEADD(DAY,1,SYSUTCDATETIME())'),547,'Conversacion futura'),
        @($valid.Replace('SYSUTCDATETIME(),N',"DATEADD(DAY,1,SYSUTCDATETIME()),N"),51624,'Registro futuro')
    )) { Assert-Reject (New-InteractionSql -metadata $case[0]) @([int]$case[1]) ($case[2] + ': rechazo y rollback') }
    foreach ($case in @(
        @("1,3,GETDATE(),N'Interacción','RESUELTO',N'Resumen'",'Autor inactivo'),
        @("1,0,GETDATE(),N'Interacción','RESUELTO',N'Resumen'",'Autor automatico'),
        @("1,1,GETDATE(),N'Actividad automática','RESUELTO',N'Resumen'",'Evento automatico como conversacion'),
        @("1,1,GETDATE(),N'Interacción','OTRO',N'Resumen'",'Estado no permitido'),
        @("1,1,GETDATE(),N'Interacción','RESUELTO',N'   '",'Resumen vacio'),
        @("1,1,GETDATE(),N'Interacción','EN_SEGUIMIENTO',N'Resumen'",'Seguimiento sin acuerdo')
    )) { Assert-Reject (New-InteractionSql -base $case[0]) @(51624) ($case[1] + ': rechazo') }
    Assert-Reject (New-InteractionSql -base "3,1,GETDATE(),N'Interacción','RESUELTO',N'Resumen'" -metadata $valid.Replace('1,101,201,','3,NULL,NULL,')) @(51624) 'Cliente inactivo: rechazo'
    [void](Invoke-Sql (New-InteractionSql -base "1,1,GETDATE(),N'Interacción','EN_SEGUIMIENTO',N'Resumen'" -metadata $valid.Replace("N'Contacto de prueba',NULL","N'Contacto de prueba',N'Llamar el lunes'")))
    [void](Invoke-Sql (New-InteractionSql -metadata $valid.Replace("'LLAMADA',NULL,'SERVICIO_TRAMITE',NULL","'OTRO',N'Canal identificado','OTRO',N'Motivo identificado'")))
    Assert-Check ([int](Invoke-Sql 'SELECT COUNT(*) FROM dbo.Xperticia360Interaccion') -eq 5) 'Seguimiento con acuerdo y catalogos Otro detallados aceptados'
    foreach ($change in @('ClienteId=2','UsuarioId=2','FechaAtencion=DATEADD(DAY,1,FechaAtencion)',"TipoAtencion=N'Manual'")) {
        Assert-Reject "UPDATE dbo.Xperticia360Atencion SET $change WHERE Id=$id" @(51623) ('Origen inmutable: ' + $change)
    }
    foreach ($change in @('ClienteId=2','OperacionId=NEWID()','FechaRegistroUtc=DATEADD(SECOND,-1,FechaRegistroUtc)')) {
        Assert-Reject "UPDATE dbo.Xperticia360Interaccion SET $change WHERE AtencionId=$id" @(51623) ('Identidad inmutable: ' + $change)
    }
    Assert-Reject "UPDATE dbo.Xperticia360Atencion SET Comentario=N' ' WHERE Id=$id" @(51624) 'La correccion no puede vaciar el resumen'
    Assert-Reject "UPDATE dbo.Xperticia360Atencion SET Estado='EN_SEGUIMIENTO' WHERE Id=$id" @(51624) 'La correccion no deja seguimiento sin acuerdo'
    [void](Invoke-Sql "UPDATE dbo.Xperticia360Interaccion SET Titulo=N'Titulo corregido' WHERE AtencionId=$id")
    $metadataVersion = Invoke-Sql "SELECT CONVERT(varchar(18),CONVERT(binary(8),Version),1) FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id"
    Assert-Check ($metadataVersion -ne $initialVersion) 'La version cambia al modificar metadata'
    [void](Invoke-Sql "UPDATE dbo.Xperticia360Atencion SET Comentario=N'Resumen corregido' WHERE Id=$id")
    $contentVersion = Invoke-Sql "SELECT CONVERT(varchar(18),CONVERT(binary(8),Version),1) FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id"
    Assert-Check ($contentVersion -ne $metadataVersion) 'La version tambien cambia al modificar contenido base'
    Assert-Check ([int](Invoke-Sql "UPDATE dbo.Xperticia360Interaccion SET Titulo=N'Obsoleto' WHERE AtencionId=$id AND Version=$initialVersion; SELECT @@ROWCOUNT;") -eq 0) 'Una escritura con version anterior no sobreescribe otra correccion'
    Assert-Reject "DELETE dbo.Xperticia360Atencion WHERE Id=$id" @(547) 'No se elimina la atencion de una interaccion'
    Assert-Reject "DELETE dbo.Xperticia360Interaccion WHERE AtencionId=$id" @(51623) 'No se retira la extension para desproteger la atencion'
    Assert-Reject 'DELETE dbo.CLIENTES WHERE codCliente=1' @(547) 'No se elimina fisicamente un cliente con interacciones auditables'
    Assert-Reject 'SET XACT_ABORT ON; BEGIN TRY BEGIN TRANSACTION; DELETE dbo.GTCLIENTESSERVICIOS WHERE sec=101; DELETE dbo.GTCONTACTOS WHERE sec=201; DELETE dbo.CLIENTES WHERE codCliente=1; COMMIT; END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH;' @(547) 'La sustitucion fisica transaccional rechaza eliminar clientes con historial nuevo'
    Assert-Check ([int](Invoke-Sql 'SELECT (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE sec=101)+(SELECT COUNT(*) FROM dbo.GTCONTACTOS WHERE sec=201)') -eq 2) 'El rechazo transaccional restaura tambien ventas y contactos borrados antes del cliente'
    [void](Invoke-Sql 'UPDATE dbo.GTCLIENTESSERVICIOS SET idCliente=2 WHERE sec=101; UPDATE dbo.GTCONTACTOS SET idCliente=2 WHERE sec=201;')
    [void](Invoke-Sql "UPDATE dbo.Xperticia360Interaccion SET Titulo=N'Referencia historica' WHERE AtencionId=$id; UPDATE dbo.Xperticia360Atencion SET Comentario=N'Historia conservada' WHERE Id=$id;")
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id AND ClienteId=1 AND VentaId=101 AND ContactoId=201") -eq 1) 'Reasignar padres no bloquea la venta ni reatribuye la conversacion historica'
    Assert-Reject (New-InteractionSql) @(51622) 'Una nueva conversacion no puede vincular padres ya reasignados'
    [void](Invoke-Sql "DELETE dbo.GTCLIENTESSERVICIOS WHERE sec=101; DELETE dbo.GTCONTACTOS WHERE sec=201; UPDATE dbo.Usuario SET usu_estado='I' WHERE usu_secuencial=1;")
    [void](Invoke-Sql "UPDATE dbo.Xperticia360Atencion SET Comentario=N'Correccion posterior' WHERE Id=$id")
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id AND VentaId=101 AND ContactoId=201") -eq 1) 'Eliminar padres o desactivar al autor conserva identificadores y permite correccion posterior'
    Assert-Reject "UPDATE dbo.Xperticia360Interaccion SET VentaId=999 WHERE AtencionId=$id" @(51622) 'Cambiar un vinculo vuelve a comprobar pertenencia'
    $titleBefore = Invoke-Sql "SELECT Titulo FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id"
    Assert-Reject "UPDATE dbo.Xperticia360Interaccion SET Titulo=N'Lote invalido',VentaId=CASE WHEN AtencionId=$id THEN 999 ELSE VentaId END" @(51622) 'Las validaciones de vinculos comprueban todas las filas del lote'
    Assert-Check ((Invoke-Sql "SELECT Titulo FROM dbo.Xperticia360Interaccion WHERE AtencionId=$id") -eq $titleBefore) 'El lote de metadata invalido revierte tambien los cambios validos'
    Assert-Reject "UPDATE dbo.Xperticia360Atencion SET ClienteId=2 WHERE Id IN(1,$id)" @(51623) 'Una actualizacion mixta invalida se revierte completa'
    Assert-Check ((Get-LegacySnapshot) -eq $legacy) 'El lote fallido mantiene intactos los registros antiguos'
    Assert-Reject $rollback @(51626) 'La reversion con interacciones rechaza la perdida de datos'
    Assert-Check ([int](Invoke-Sql 'SELECT COUNT(*) FROM dbo.Xperticia360Interaccion') -eq 5) 'El rechazo de reversion conserva todas las interacciones'
    Assert-Check ((Invoke-Sql 'SELECT * FROM dbo.Tarea FOR XML RAW, BINARY BASE64;') -eq $agenda) 'La migracion no cambia datos ni prioridad de la agenda'
    [void](Invoke-Sql "UPDATE dbo.Tarea SET usu_asignado=1,tar_fin=GETDATE(),tar_estado='Completada' WHERE tar_secuencial=1;")
    Assert-Check ([int](Invoke-Sql "SELECT COUNT(*) FROM dbo.Tarea WHERE usu_asignado=1 AND tar_estado='Completada' AND tar_descripcion='ALTA'") -eq 1) 'El contrato SQL de responsable, fechas, estado y prioridad sigue operativo'
    Write-Host ('Verificaciones completadas: ' + $checks)
} finally {
    if ($created) { [void](Invoke-Sql "ALTER DATABASE [$taskDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$taskDb];" $localMaster) }
    $resolvedTemp = [IO.Path]::GetFullPath($taskTemp)
    if (!$resolvedTemp.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()),[StringComparison]::OrdinalIgnoreCase) -or ![IO.Path]::GetFileName($resolvedTemp).StartsWith('CodexModelo360_')) { throw 'Ruta temporal inesperada.' }
    Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
}
