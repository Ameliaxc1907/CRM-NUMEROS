-- CRM/Efact: operaciones externas durables. REVISAR Y EJECUTAR MANUALMENTE.
-- No habilita HTTP ni altera clientes, ventas, facturas, pagos o vínculos existentes.
-- RequestId tiene unicidad LOCAL por cliente/proveedor/ambiente/tipo.
-- No se presume unicidad global ni alcance de los identificadores externos.
-- No se guardan JSON, contraseñas, Base64, documentos ni tokens de checkout.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF @@TRANCOUNT<>0 THROW 51100,'Ejecute el script fuera de una transacción existente.',1;
IF OBJECT_ID(N'dbo.ClienteEfactVinculo',N'U') IS NULL
 THROW 51101,'Primero debe instalar y verificar manualmente el script 20261015_001_vinculo_cliente_efact.sql.',1;

BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.EfactOperacion') IS NOT NULL AND OBJECT_ID(N'dbo.EfactOperacion',N'U') IS NULL
  THROW 51102,'EfactOperacion existe y no es una tabla. No se modificó.',1;
 IF OBJECT_ID(N'dbo.EfactOperacion',N'U') IS NULL
 BEGIN
  CREATE TABLE dbo.EfactOperacion
  (
   ClienteId int NOT NULL,
   Proveedor nvarchar(32) NOT NULL,
   Ambiente nvarchar(128) NOT NULL,
   Tipo varchar(32) NOT NULL,
   ClaveOperacion nvarchar(128) NOT NULL,
   RequestId nvarchar(64) NOT NULL,
   HuellaSolicitud varchar(64) NOT NULL,
   IdUsuarioExterno bigint NOT NULL,
   VentaId int NULL,
   FacturaId int NULL,
   Estado varchar(24) NOT NULL,
   PurchaseId nvarchar(128) NULL,
   IdReporte bigint NULL,
   SolicitudId bigint NULL,
   CodFactura bigint NULL,
   ClienteExternoId bigint NULL,
   NumeroComprobante nvarchar(32) NULL,
   EstadoPago nvarchar(64) NULL,
   EstadoBackOffice nvarchar(64) NULL,
   EstadoFirma nvarchar(64) NULL,
   EstadoSRI nvarchar(64) NULL,
   EstadoExterno nvarchar(64) NULL,
   Aprobada bit NULL,
   SaldoAplicado bit NULL,
   FacturaAutorizada bit NULL,
   PagoAprobado bit NULL,
   HttpStatus int NULL,
   Mensaje nvarchar(500) NOT NULL,
   CreadoUtc datetime2(3) NOT NULL,
   ActualizadoUtc datetime2(3) NOT NULL,
   UltimaConsultaUtc datetime2(3) NULL,
   UsuarioId int NULL,
   Version rowversion NOT NULL,
   CONSTRAINT PK_EfactOperacion PRIMARY KEY(ClienteId,Proveedor,Ambiente,Tipo,ClaveOperacion),
   CONSTRAINT FK_EfactOperacion_Vinculo FOREIGN KEY(ClienteId,Proveedor,Ambiente)
    REFERENCES dbo.ClienteEfactVinculo(ClienteId,Proveedor,Ambiente),
   CONSTRAINT CK_EfactOperacion_Estado CHECK(Estado IN('ENVIANDO','CONFIRMADA','PENDIENTE','RECHAZADA','RESULTADO_DESCONOCIDO')),
   CONSTRAINT CK_EfactOperacion_Tipo CHECK(Tipo IN('RECARGA_DOCUMENTOS','EMISION_FACTURA','FIRMA_SOLICITUD','FIRMA_PAGO')),
   CONSTRAINT CK_EfactOperacion_Ids CHECK(IdUsuarioExterno>0
    AND(VentaId IS NULL OR VentaId>0) AND(FacturaId IS NULL OR FacturaId>0)
    AND(IdReporte IS NULL OR IdReporte>0) AND(SolicitudId IS NULL OR SolicitudId>0)
    AND(CodFactura IS NULL OR CodFactura>0) AND(ClienteExternoId IS NULL OR ClienteExternoId>0)),
   CONSTRAINT CK_EfactOperacion_Http CHECK(HttpStatus IS NULL OR HttpStatus BETWEEN 100 AND 599),
   CONSTRAINT CK_EfactOperacion_Huella CHECK(LEN(HuellaSolicitud)=64
    AND HuellaSolicitud COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9a-fA-F]%')
  );
  CREATE UNIQUE INDEX UX_EfactOperacion_RequestIdLocal
   ON dbo.EfactOperacion(ClienteId,Proveedor,Ambiente,Tipo,RequestId);
 END;

 DECLARE @Esperado TABLE(Nombre sysname,Tipo sysname,Longitud smallint,EsNulo bit);
 INSERT @Esperado VALUES
  (N'ClienteId',N'int',4,0),(N'Proveedor',N'nvarchar',64,0),(N'Ambiente',N'nvarchar',256,0),
  (N'Tipo',N'varchar',32,0),(N'ClaveOperacion',N'nvarchar',256,0),(N'RequestId',N'nvarchar',128,0),
  (N'HuellaSolicitud',N'varchar',64,0),(N'IdUsuarioExterno',N'bigint',8,0),
  (N'VentaId',N'int',4,1),(N'FacturaId',N'int',4,1),(N'Estado',N'varchar',24,0),
  (N'PurchaseId',N'nvarchar',256,1),(N'IdReporte',N'bigint',8,1),(N'SolicitudId',N'bigint',8,1),
  (N'CodFactura',N'bigint',8,1),(N'ClienteExternoId',N'bigint',8,1),(N'NumeroComprobante',N'nvarchar',64,1),
  (N'EstadoPago',N'nvarchar',128,1),(N'EstadoBackOffice',N'nvarchar',128,1),
  (N'EstadoFirma',N'nvarchar',128,1),(N'EstadoSRI',N'nvarchar',128,1),(N'EstadoExterno',N'nvarchar',128,1),
  (N'Aprobada',N'bit',1,1),(N'SaldoAplicado',N'bit',1,1),(N'FacturaAutorizada',N'bit',1,1),(N'PagoAprobado',N'bit',1,1),
  (N'HttpStatus',N'int',4,1),(N'Mensaje',N'nvarchar',1000,0),
  (N'CreadoUtc',N'datetime2',7,0),(N'ActualizadoUtc',N'datetime2',7,0),(N'UltimaConsultaUtc',N'datetime2',7,1),(N'UsuarioId',N'int',4,1),(N'Version',N'timestamp',8,0);
 IF (SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion'))<>33
  OR EXISTS(SELECT 1 FROM @Esperado E LEFT JOIN sys.columns C ON C.object_id=OBJECT_ID(N'dbo.EfactOperacion') AND C.name=E.Nombre
   WHERE C.column_id IS NULL OR TYPE_NAME(C.user_type_id)<>E.Tipo OR C.max_length<>E.Longitud OR C.is_nullable<>E.EsNulo
    OR C.is_computed=1 OR(E.Tipo=N'datetime2' AND C.scale<>3))
  THROW 51103,'EfactOperacion tiene columnas incompatibles. No se sobrescribió el esquema.',1;

 DECLARE @Claves TABLE(Indice sysname,Orden int,Columna sysname);
 INSERT @Claves VALUES
  (N'PK_EfactOperacion',1,N'ClienteId'),(N'PK_EfactOperacion',2,N'Proveedor'),(N'PK_EfactOperacion',3,N'Ambiente'),
  (N'PK_EfactOperacion',4,N'Tipo'),(N'PK_EfactOperacion',5,N'ClaveOperacion'),
  (N'UX_EfactOperacion_RequestIdLocal',1,N'ClienteId'),(N'UX_EfactOperacion_RequestIdLocal',2,N'Proveedor'),
  (N'UX_EfactOperacion_RequestIdLocal',3,N'Ambiente'),(N'UX_EfactOperacion_RequestIdLocal',4,N'Tipo'),(N'UX_EfactOperacion_RequestIdLocal',5,N'RequestId');
 IF EXISTS(SELECT 1 FROM @Claves E LEFT JOIN sys.indexes I ON I.object_id=OBJECT_ID(N'dbo.EfactOperacion') AND I.name=E.Indice
  LEFT JOIN sys.index_columns IC ON IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=E.Orden
  LEFT JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
  WHERE I.index_id IS NULL OR I.is_unique<>1 OR I.is_disabled=1 OR I.has_filter=1 OR C.name IS NULL OR C.name<>E.Columna
   OR(E.Indice=N'PK_EfactOperacion' AND I.is_primary_key<>1)
   OR(SELECT COUNT(*) FROM sys.index_columns K WHERE K.object_id=I.object_id AND K.index_id=I.index_id)<>5)
  OR EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion') AND is_unique=1
   AND name NOT IN(N'PK_EfactOperacion',N'UX_EfactOperacion_RequestIdLocal'))
  THROW 51104,'La unicidad local de EfactOperacion no coincide con el diseño. No se asumió unicidad externa.',1;

 IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys F WHERE F.parent_object_id=OBJECT_ID(N'dbo.EfactOperacion')
  AND F.name=N'FK_EfactOperacion_Vinculo' AND F.referenced_object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo')
  AND F.is_disabled=0 AND F.is_not_trusted=0 AND F.delete_referential_action=0 AND F.update_referential_action=0
  AND(SELECT COUNT(*) FROM sys.foreign_key_columns FC WHERE FC.constraint_object_id=F.object_id)=3
  AND NOT EXISTS(SELECT 1 FROM sys.foreign_key_columns FC WHERE FC.constraint_object_id=F.object_id
   AND(COL_NAME(FC.parent_object_id,FC.parent_column_id)<>COL_NAME(FC.referenced_object_id,FC.referenced_column_id)
    OR COL_NAME(FC.parent_object_id,FC.parent_column_id) NOT IN(N'ClienteId',N'Proveedor',N'Ambiente'))))
  THROW 51105,'La relación con el vínculo Efact no coincide con el diseño.',1;

 IF(SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.EfactOperacion')
  AND name IN(N'CK_EfactOperacion_Estado',N'CK_EfactOperacion_Tipo',N'CK_EfactOperacion_Ids',N'CK_EfactOperacion_Http',N'CK_EfactOperacion_Huella')
  AND is_disabled=0 AND is_not_trusted=0)<>5
  THROW 51106,'Faltan restricciones habilitadas y confiables de operaciones Efact.',1;

 COMMIT TRANSACTION;
 PRINT 'Estructura de operaciones Efact instalada/verificada. Las llamadas externas continúan desactivadas.';
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

-- Reversión manual: no se ofrece DROP automático. Conservar y reconciliar primero
-- los intentos ENVIANDO/RESULTADO_DESCONOCIDO y sus identificadores externos.
