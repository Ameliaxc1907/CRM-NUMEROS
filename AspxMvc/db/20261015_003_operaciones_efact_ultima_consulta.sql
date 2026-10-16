-- Ejecutar MANUALMENTE solo en la base local revisada, después de aprobar este ajuste.
-- Completa la versión instalada de 002 sin repetirla ni modificar datos de clientes.
-- Único cambio: UltimaConsultaUtc datetime2(3) NULL, sin valor predeterminado.
-- No habilita llamadas HTTP ni modifica estados, identificadores u operaciones existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF @@TRANCOUNT<>0
 THROW 51120,'Ejecute este ajuste fuera de una transacción existente.',1;
IF DB_NAME()<>N'db_aab800_numerosacesores'
 THROW 51121,'La base seleccionada no coincide con la base local revisada. No se modificó el esquema.',1;

BEGIN TRY
 BEGIN TRANSACTION;

 IF OBJECT_ID(N'dbo.EfactOperacion',N'U') IS NULL
  THROW 51122,'dbo.EfactOperacion no existe como tabla. No vuelva a ejecutar 002 sin revisar primero su instalación.',1;

 DECLARE @Existe bit=CASE WHEN EXISTS(SELECT 1 FROM sys.columns
  WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion') AND name=N'UltimaConsultaUtc') THEN 1 ELSE 0 END;

 IF (SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion'))<>32+CONVERT(int,@Existe)
  OR EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion')
   AND name NOT IN(N'ClienteId',N'Proveedor',N'Ambiente',N'Tipo',N'ClaveOperacion',N'RequestId',N'HuellaSolicitud',
    N'IdUsuarioExterno',N'VentaId',N'FacturaId',N'Estado',N'PurchaseId',N'IdReporte',N'SolicitudId',N'CodFactura',
    N'ClienteExternoId',N'NumeroComprobante',N'EstadoPago',N'EstadoBackOffice',N'EstadoFirma',N'EstadoSRI',
    N'EstadoExterno',N'Aprobada',N'SaldoAplicado',N'FacturaAutorizada',N'PagoAprobado',N'HttpStatus',N'Mensaje',
    N'CreadoUtc',N'ActualizadoUtc',N'UsuarioId',N'Version',N'UltimaConsultaUtc'))
  THROW 51123,'La tabla contiene una cantidad o conjunto de columnas inesperado. Revise el esquema antes de modificarlo.',1;

 IF @Existe=0
  ALTER TABLE dbo.EfactOperacion ADD UltimaConsultaUtc datetime2(3) NULL;

 IF NOT EXISTS(SELECT 1 FROM sys.columns C WHERE C.object_id=OBJECT_ID(N'dbo.EfactOperacion')
  AND C.name=N'UltimaConsultaUtc' AND TYPE_NAME(C.user_type_id)=N'datetime2'
  AND C.max_length=7 AND C.scale=3 AND C.is_nullable=1
  AND C.is_computed=0 AND C.is_identity=0 AND C.is_sparse=0 AND C.default_object_id=0)
  THROW 51124,'UltimaConsultaUtc tiene propiedades incompatibles. No se alteró la columna existente.',1;

 COMMIT TRANSACTION;
 PRINT 'UltimaConsultaUtc compatible con el repositorio Efact. Los envíos externos continúan desactivados.';
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
