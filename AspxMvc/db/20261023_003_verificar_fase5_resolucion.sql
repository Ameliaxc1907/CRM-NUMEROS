-- Solo lectura. Ejecutar manualmente en la base del CRM, con visibilidad de metadatos.
-- No certifica datos historicos, permisos efectivos, archivos ni recorrido funcional.
SET NOCOUNT ON;

SELECT 'FASE4_COMPROBANTE_SRI' AS Componente,
 CASE WHEN EXISTS (SELECT 1 FROM sys.check_constraints
   WHERE parent_object_id=OBJECT_ID('dbo.GTExpedienteDevolucionDocumento')
     AND name='CK_GTExpediente_TipoDoc' AND definition LIKE '%COMPROBANTE_SRI%'
     AND is_disabled=0 AND is_not_trusted=0)
 THEN 'DISPONIBLE' ELSE 'REVISAR_MIGRACION_20261023_001' END AS Estado;

;WITH Requisitos AS
(
 SELECT * FROM (VALUES
 ('GTSEGUIMIENTOTRAMITES','sec','int',0,0,0,1,0),
 ('GTSEGUIMIENTOTRAMITES','idOportunidad','int',0,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITES','activo','bit',0,0,0,1,0),
 ('GTSEGUIMIENTOTRAMITES','resolucionValidada','bit',0,0,0,1,0),
 ('GTSEGUIMIENTOTRAMITES','formaPagoManual','bit',0,0,0,1,0),
 ('GTSEGUIMIENTOTRAMITES','estadoCrm','nvarchar',24,0,0,1,0),
 ('GTSEGUIMIENTOTRAMITES','estadoSri','nvarchar',24,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITES','nroContestacion','nvarchar',200,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITES','fechaContestacion','datetime',0,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITES','fechaResolucionFirme','datetime',0,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITES','valorAprobado','decimal',0,18,2,0,0),
 ('GTSEGUIMIENTOTRAMITES','valorAprobadoIntereses','decimal',0,18,2,0,0),
 ('GTSEGUIMIENTOTRAMITES','valorDeudaCompensada','decimal',0,18,2,0,0),
 ('GTSEGUIMIENTOTRAMITES','valorDevolucionCompensada','decimal',0,18,2,0,0),
 ('GTSEGUIMIENTOTRAMITES','formaPago','nvarchar',100,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITES','numeroNotaCredito','nvarchar',200,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITESLOG','idSeguimiento','int',0,0,0,1,0),
 ('GTSEGUIMIENTOTRAMITESLOG','fecha','datetime',0,0,0,1,1),
 ('GTSEGUIMIENTOTRAMITESLOG','tipo','nvarchar',80,0,0,1,0),
 ('GTSEGUIMIENTOTRAMITESLOG','mensaje','nvarchar',3000,0,0,0,0),
 ('GTSEGUIMIENTOTRAMITESLOG','detalleTecnico','nvarchar',-1,0,0,0,0),
 ('GTResolucionFinancieraValidada','Id','int',0,0,0,1,0),
 ('GTResolucionFinancieraValidada','TramiteId','int',0,0,0,1,0),
 ('GTResolucionFinancieraValidada','OrdenId','int',0,0,0,0,0),
 ('GTResolucionFinancieraValidada','VentaId','int',0,0,0,0,0),
 ('GTResolucionFinancieraValidada','NumeroResolucion','nvarchar',200,0,0,1,0),
 ('GTResolucionFinancieraValidada','FechaResolucion','datetime',0,0,0,1,0),
 ('GTResolucionFinancieraValidada','Capital','decimal',0,18,2,1,0),
 ('GTResolucionFinancieraValidada','TotalConIntereses','decimal',0,18,2,1,0),
 ('GTResolucionFinancieraValidada','CompensacionSri','decimal',0,18,2,1,0),
 ('GTResolucionFinancieraValidada','NetoSri','decimal',0,18,2,1,0),
 ('GTResolucionFinancieraValidada','FormaPago','nvarchar',100,0,0,1,0),
 ('GTResolucionFinancieraValidada','NumeroNotaCredito','nvarchar',200,0,0,0,0),
 ('GTResolucionFinancieraValidada','UsuarioValido','int',0,0,0,1,0),
 ('GTResolucionFinancieraValidada','FechaValidacion','datetime',0,0,0,1,1),
 ('GTLiquidacionDevolucion','Id','int',0,0,0,1,0),
 ('GTLiquidacionDevolucion','OrdenId','int',0,0,0,1,0),
 ('GTLiquidacionDevolucion','TramiteId','int',0,0,0,1,0),
 ('GTLiquidacionDevolucion','VentaId','int',0,0,0,1,0),
 ('GTLiquidacionDevolucion','NumeroResolucionSRI','varchar',100,0,0,1,0),
 ('GTLiquidacionDevolucion','FechaResolucionSRI','datetime',0,0,0,1,0),
 ('GTLiquidacionDevolucion','ValorCapitalAprobado','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','ValorInteresesAprobado','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','ValorCompensacionOficioSRI','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','ValorNetoDevueltoSRI','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','ModalidadDevolucion','varchar',50,0,0,1,0),
 ('GTLiquidacionDevolucion','NumeroNotaCredito','varchar',100,0,0,0,0),
 ('GTLiquidacionDevolucion','CodigoEndoso','varchar',100,0,0,0,0),
 ('GTLiquidacionDevolucion','BaseCalculoHonorarios','varchar',30,0,0,1,0),
 ('GTLiquidacionDevolucion','PorcentajePactado','decimal',0,5,2,1,0),
 ('GTLiquidacionDevolucion','ValorDescuentoFinanciero','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','ValorHonorariosCalculado','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','ValorHonorariosFinal','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','DiferenciaHonorarios','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','MotivoAjusteHonorarios','varchar',500,0,0,0,0),
 ('GTLiquidacionDevolucion','SubtotalCliente','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','ValorNetoTransferirCliente','decimal',0,18,2,1,0),
 ('GTLiquidacionDevolucion','Estado','varchar',30,0,0,1,0),
 ('GTLiquidacionDevolucion','AceptadaPorCliente','bit',0,0,0,1,0),
 ('GTLiquidacionDevolucion','FechaAceptacionCliente','datetime',0,0,0,0,0),
 ('GTLiquidacionDevolucion','UsuarioRegistro','int',0,0,0,1,0),
 ('GTLiquidacionDevolucion','FechaRegistro','datetime',0,0,0,1,0),
 ('GTLiquidacionDevolucion','UsuarioModificacion','int',0,0,0,0,0),
 ('GTLiquidacionDevolucion','FechaModificacion','datetime',0,0,0,0,0),
 ('GTLiquidacionDevolucion','ResolucionValidadaId','int',0,0,0,0,0),
 ('GTLiquidacionDevolucion','HuellaFinanciera','char',64,0,0,0,0),
 ('GTLiquidacionDevolucion','HojaLiquidacionDocumentoId','int',0,0,0,0,0),
 ('GTLiquidacionDevolucion','AceptacionFirmadaDocumentoId','int',0,0,0,0,0),
 ('GTLiquidacionDevolucion','EvidenciaEndosoDocumentoId','int',0,0,0,0,0),
 ('GTLiquidacionDevolucion','FechaVerificacionEndoso','datetime',0,0,0,0,0),
 ('GTLiquidacionDevolucion','UsuarioVerificoEndoso','int',0,0,0,0,0),
 ('GTLiquidacionDevolucion','UsuarioModificoHonorarios','int',0,0,0,0,0),
 ('GTLiquidacionDevolucion','FechaModificacionHonorarios','datetime',0,0,0,0,0),
 ('GTLiquidacionDevolucionDocumento','Id','int',0,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','LiquidacionId','int',0,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','TipoDocumento','varchar',30,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','DocumentoHojaId','int',0,0,0,0,0),
 ('GTLiquidacionDevolucionDocumento','NombreArchivo','nvarchar',510,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','RutaArchivo','nvarchar',1000,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','HashSha256','char',64,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','HuellaFinanciera','char',64,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','UsuarioRegistro','int',0,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','FechaRegistro','datetime',0,0,0,1,1),
 ('GTLiquidacionDevolucionDocumento','UsuarioValida','int',0,0,0,1,0),
 ('GTLiquidacionDevolucionDocumento','FechaValidacion','datetime',0,0,0,1,1)
 ) r(Tabla,Columna,Tipo,LongitudMinima,PrecisionRequerida,EscalaRequerida,NoNulo,RequiereDefault)
)
SELECT r.Tabla,r.Columna,r.Tipo AS TipoEsperado,t.name AS TipoActual,
 c.max_length AS LongitudBytes,c.precision AS PrecisionActual,c.scale AS EscalaActual,
 CASE WHEN c.object_id IS NULL THEN 'FALTANTE'
      WHEN t.name<>r.Tipo OR (r.LongitudMinima=-1 AND c.max_length<>-1)
        OR (r.LongitudMinima>0 AND c.max_length<>-1 AND c.max_length<r.LongitudMinima)
        OR (r.Tipo='char' AND c.max_length<>r.LongitudMinima)
        OR (r.PrecisionRequerida>0 AND (c.precision<>r.PrecisionRequerida OR c.scale<>r.EscalaRequerida))
        OR (r.NoNulo=1 AND c.is_nullable=1)
        OR (r.RequiereDefault=1 AND c.default_object_id=0) THEN 'REVISAR'
      ELSE 'DISPONIBLE' END AS Estado
FROM Requisitos r
LEFT JOIN sys.columns c ON c.object_id=OBJECT_ID('dbo.'+r.Tabla) AND c.name=r.Columna
LEFT JOIN sys.types t ON t.user_type_id=c.user_type_id
ORDER BY r.Tabla,r.Columna;

SELECT f.Nombre,
 CASE WHEN k.object_id IS NOT NULL AND k.is_disabled=0 AND k.is_not_trusted=0
 THEN 'DISPONIBLE' ELSE 'REVISAR' END AS Estado
FROM (VALUES ('FK_GTLiquidacion_ResolucionValidada'),('FK_GTLiquidacion_Hoja'),
 ('FK_GTLiquidacion_AceptacionFirmada'),('FK_GTLiquidacion_Endoso'),('FK_GTLiquidacionDocumento_Hoja')) f(Nombre)
LEFT JOIN sys.foreign_keys k ON k.name=f.Nombre;

SELECT r.Tabla,r.Nombre,
 CASE WHEN c.object_id IS NOT NULL AND c.is_disabled=0 AND c.is_not_trusted=0
 THEN 'DISPONIBLE' ELSE 'REVISAR' END AS Estado
FROM (VALUES
 ('GTResolucionFinancieraValidada','CK_GTResolucionFinanciera_Montos'),
 ('GTResolucionFinancieraValidada','CK_GTResolucionFinanciera_Modalidad'),
 ('GTResolucionFinancieraValidada','CK_GTResolucionFinanciera_Ncd'),
 ('GTLiquidacionDevolucionDocumento','CK_GTLiquidacionDocumento_Tipo'),
 ('GTLiquidacionDevolucionDocumento','CK_GTLiquidacionDocumento_Hoja')
 ) r(Tabla,Nombre)
LEFT JOIN sys.check_constraints c ON c.parent_object_id=OBJECT_ID('dbo.'+r.Tabla) AND c.name=r.Nombre;

SELECT 'RESOLUCION_UNICA_POR_TRAMITE' AS Componente,
 CASE WHEN EXISTS
 (
   SELECT 1 FROM sys.indexes i
   WHERE i.object_id=OBJECT_ID('dbo.GTResolucionFinancieraValidada')
     AND i.is_unique=1 AND i.is_disabled=0 AND i.has_filter=0
     AND (SELECT COUNT(*) FROM sys.index_columns ic WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal>0)=1
     AND EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
                 WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal=1 AND c.name='TramiteId')
 ) THEN 'DISPONIBLE' ELSE 'REVISAR' END AS Estado;
