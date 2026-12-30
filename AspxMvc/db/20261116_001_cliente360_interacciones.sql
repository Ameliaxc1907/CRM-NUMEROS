-- Fase 02. Aplicacion manual y revisable; no ejecutar desde Page_Load.
-- Extension 1:1 de la atencion existente. No migra ni interpreta comentarios historicos.
-- Requiere los scripts base de Xperticia360Atencion y los catalogos actuales.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @requeridas TABLE(Tabla sysname, Columna sysname);
    INSERT @requeridas VALUES
      ('Xperticia360Atencion','Id'),('Xperticia360Atencion','ClienteId'),('Xperticia360Atencion','UsuarioId'),
      ('Xperticia360Atencion','FechaAtencion'),('Xperticia360Atencion','TipoAtencion'),
      ('Xperticia360Atencion','Estado'),('Xperticia360Atencion','Comentario'),
      ('CLIENTES','codCliente'),('CLIENTES','estado'),('Usuario','usu_secuencial'),('Usuario','usu_estado'),
      ('GTCLIENTESSERVICIOS','sec'),('GTCLIENTESSERVICIOS','idCliente'),
      ('GTCONTACTOS','sec'),('GTCONTACTOS','idCliente'),('GTCONTACTOS','estado');
    IF EXISTS(SELECT 1 FROM @requeridas WHERE COL_LENGTH('dbo.'+Tabla,Columna) IS NULL)
        THROW 51620,'Cliente 360: faltan tablas o columnas base. Revise las dependencias antes de aplicar la fase 02.',1;

    DECLARE @nueva bit=0;
    IF OBJECT_ID('dbo.Xperticia360Interaccion','U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360Interaccion
        (
            AtencionId int NOT NULL CONSTRAINT PK_Xperticia360Interaccion PRIMARY KEY,
            ClienteId int NOT NULL,
            VentaId int NULL,
            ContactoId int NULL,
            Canal varchar(20) NOT NULL,
            CanalOtro nvarchar(100) NULL,
            Motivo varchar(40) NOT NULL,
            MotivoOtro nvarchar(200) NULL,
            Titulo nvarchar(120) NOT NULL,
            Acuerdos nvarchar(1000) NULL,
            FechaConversacionUtc datetimeoffset(3) NOT NULL,
            FechaRegistroUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360Interaccion_Fecha DEFAULT(SYSUTCDATETIME()),
            AreaRegistro nvarchar(120) NULL,
            OperacionId uniqueidentifier NOT NULL,
            Version rowversion NOT NULL,
            CONSTRAINT UQ_Xperticia360Interaccion_Operacion UNIQUE(OperacionId),
            CONSTRAINT FK_Xperticia360Interaccion_Atencion FOREIGN KEY(AtencionId) REFERENCES dbo.Xperticia360Atencion(Id),
            CONSTRAINT FK_Xperticia360Interaccion_Cliente FOREIGN KEY(ClienteId) REFERENCES dbo.CLIENTES(codCliente),
            CONSTRAINT CK_Xperticia360Interaccion_Ids CHECK(ClienteId>0 AND (VentaId IS NULL OR VentaId>0) AND (ContactoId IS NULL OR ContactoId>0)),
            CONSTRAINT CK_Xperticia360Interaccion_Canal CHECK(Canal IN('WHATSAPP','LLAMADA','REUNION','CORREO','VISITA','OTRO')),
            CONSTRAINT CK_Xperticia360Interaccion_Motivo CHECK(Motivo IN('SEGUIMIENTO_GENERAL','COBRANZA','SERVICIO_TRAMITE','CONSULTA_SOPORTE','ENTREGA_INFORMACION','DOCUMENTOS','RECLAMO','OTRO')),
            CONSTRAINT CK_Xperticia360Interaccion_Otros CHECK(
                ((Canal='OTRO' AND CanalOtro IS NOT NULL AND LEN(LTRIM(RTRIM(CanalOtro)))>0) OR (Canal<>'OTRO' AND CanalOtro IS NULL))
                AND ((Motivo='OTRO' AND MotivoOtro IS NOT NULL AND LEN(LTRIM(RTRIM(MotivoOtro)))>0) OR (Motivo<>'OTRO' AND MotivoOtro IS NULL))),
            CONSTRAINT CK_Xperticia360Interaccion_Textos CHECK(LEN(LTRIM(RTRIM(Titulo)))>0
                AND (Acuerdos IS NULL OR LEN(LTRIM(RTRIM(Acuerdos)))>0)
                AND (AreaRegistro IS NULL OR LEN(LTRIM(RTRIM(AreaRegistro)))>0)),
            CONSTRAINT CK_Xperticia360Interaccion_Fechas CHECK(DATEPART(TZOFFSET,FechaConversacionUtc)=0
                AND CONVERT(datetime2(3),FechaConversacionUtc)<=FechaRegistroUtc)
        );
        SET @nueva=1;
    END;

    -- Rechazar instalaciones parciales o incompatibles; no reparar ni borrar datos en silencio.
    DECLARE @columnas TABLE(Nombre sysname,Tipo int,Longitud smallint,Escala tinyint,Nulo bit);
    INSERT @columnas VALUES
      ('AtencionId',56,4,0,0),('ClienteId',56,4,0,0),('VentaId',56,4,0,1),('ContactoId',56,4,0,1),
      ('Canal',167,20,0,0),('CanalOtro',231,200,0,1),('Motivo',167,40,0,0),('MotivoOtro',231,400,0,1),
      ('Titulo',231,240,0,0),('Acuerdos',231,2000,0,1),('FechaConversacionUtc',43,9,3,0),
      ('FechaRegistroUtc',42,7,3,0),('AreaRegistro',231,240,0,1),('OperacionId',36,16,0,0),('Version',189,8,0,0);
    IF EXISTS(SELECT 1 FROM @columnas E LEFT JOIN sys.columns C
        ON C.object_id=OBJECT_ID('dbo.Xperticia360Interaccion') AND C.name=E.Nombre
        WHERE C.column_id IS NULL OR C.system_type_id<>E.Tipo OR C.max_length<>E.Longitud OR C.scale<>E.Escala OR C.is_nullable<>E.Nulo)
        THROW 51621,'Cliente 360: la extension existente tiene una estructura incompatible o incompleta. No se modifico el historial.',1;
    IF (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion')
        AND name IN('CK_Xperticia360Interaccion_Ids','CK_Xperticia360Interaccion_Canal','CK_Xperticia360Interaccion_Motivo',
          'CK_Xperticia360Interaccion_Otros','CK_Xperticia360Interaccion_Textos','CK_Xperticia360Interaccion_Fechas')
        AND is_disabled=0 AND is_not_trusted=0)<>6
        OR (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion')
          AND name IN('FK_Xperticia360Interaccion_Atencion','FK_Xperticia360Interaccion_Cliente') AND is_disabled=0 AND is_not_trusted=0)<>2
        OR NOT EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion') AND name='PK_Xperticia360Interaccion' AND type='PK')
        OR NOT EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion') AND name='UQ_Xperticia360Interaccion_Operacion' AND type='UQ')
        OR NOT EXISTS(SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion') AND name='DF_Xperticia360Interaccion_Fecha')
        THROW 51621,'Cliente 360: faltan restricciones de integridad vigentes. Revise la instalacion parcial antes de continuar.',1;
    IF @nueva=0 AND (NOT EXISTS(SELECT 1 FROM sys.triggers WHERE object_id=OBJECT_ID('dbo.TR_Cliente360Interaccion_Validar') AND is_disabled=0)
        OR NOT EXISTS(SELECT 1 FROM sys.triggers WHERE object_id=OBJECT_ID('dbo.TR_Cliente360Atencion_ProtegerOrigen') AND is_disabled=0))
        THROW 51621,'Cliente 360: faltan validaciones activas de la extension existente. Requiere revision, no una reparacion automatica.',1;

    DECLARE @ddl nvarchar(max);
    SET @ddl=CASE WHEN OBJECT_ID('dbo.TR_Cliente360Interaccion_Validar','TR') IS NULL THEN N'CREATE' ELSE N'ALTER' END+N' TRIGGER dbo.TR_Cliente360Interaccion_Validar
ON dbo.Xperticia360Interaccion AFTER INSERT,UPDATE,DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS(SELECT 1 FROM deleted D LEFT JOIN inserted I ON I.AtencionId=D.AtencionId WHERE I.AtencionId IS NULL)
        THROW 51623,''No se permite retirar la identidad de una interaccion registrada.'',1;
    IF EXISTS(SELECT 1 FROM inserted I JOIN deleted D ON D.AtencionId=I.AtencionId
        WHERE I.ClienteId<>D.ClienteId OR I.OperacionId<>D.OperacionId OR I.FechaRegistroUtc<>D.FechaRegistroUtc)
        THROW 51623,''Cliente, operacion y fecha de registro son inmutables.'',1;
    IF EXISTS(SELECT 1 FROM inserted I JOIN dbo.Xperticia360Atencion A ON A.Id=I.AtencionId
        WHERE A.ClienteId<>I.ClienteId OR A.UsuarioId<=0 OR A.TipoAtencion<>N''Interacci''+NCHAR(243)+N''n''
          OR A.Estado NOT IN(''EN_SEGUIMIENTO'',''RESUELTO'') OR LEN(LTRIM(RTRIM(A.Comentario)))=0
          OR (A.Estado=''EN_SEGUIMIENTO'' AND I.Acuerdos IS NULL))
        THROW 51624,''La atencion no corresponde a una interaccion manual valida o falta el acuerdo de seguimiento.'',1;
    IF EXISTS(SELECT 1 FROM inserted I LEFT JOIN deleted D ON D.AtencionId=I.AtencionId
        JOIN dbo.Xperticia360Atencion A ON A.Id=I.AtencionId
        LEFT JOIN dbo.Usuario U ON U.usu_secuencial=A.UsuarioId AND U.usu_estado=''A''
        LEFT JOIN dbo.CLIENTES C ON C.codCliente=I.ClienteId AND C.estado=''A''
        WHERE D.AtencionId IS NULL AND (U.usu_secuencial IS NULL OR C.codCliente IS NULL
          OR I.FechaRegistroUtc>CONVERT(datetime2(3),SYSUTCDATETIME())))
        THROW 51624,''La nueva interaccion requiere autor y cliente activos y una fecha de registro del servidor.'',1;
    -- Propiedad al vincular. Una reasignacion posterior del padre conserva la referencia historica;
    -- los lectores deben revalidar el acceso antes de mostrar datos actuales de la venta/contacto.
    IF EXISTS(SELECT 1 FROM inserted I LEFT JOIN deleted D ON D.AtencionId=I.AtencionId
        LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=I.VentaId AND V.idCliente=I.ClienteId
        WHERE I.VentaId IS NOT NULL AND (D.AtencionId IS NULL OR ISNULL(D.VentaId,0)<>I.VentaId) AND V.sec IS NULL)
        THROW 51622,''La venta no existe o no pertenece al cliente de la interaccion.'',1;
    IF EXISTS(SELECT 1 FROM inserted I LEFT JOIN deleted D ON D.AtencionId=I.AtencionId
        LEFT JOIN dbo.GTCONTACTOS C ON C.sec=I.ContactoId AND C.idCliente=I.ClienteId AND C.estado=1
        WHERE I.ContactoId IS NOT NULL AND (D.AtencionId IS NULL OR ISNULL(D.ContactoId,0)<>I.ContactoId) AND C.sec IS NULL)
        THROW 51622,''El contacto no existe, no esta vigente o pertenece a otro cliente.'',1;
END';
    EXEC sys.sp_executesql @ddl;

    SET @ddl=CASE WHEN OBJECT_ID('dbo.TR_Cliente360Atencion_ProtegerOrigen','TR') IS NULL THEN N'CREATE' ELSE N'ALTER' END+N' TRIGGER dbo.TR_Cliente360Atencion_ProtegerOrigen
ON dbo.Xperticia360Atencion AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS(SELECT 1 FROM inserted I JOIN deleted D ON D.Id=I.Id
        JOIN dbo.Xperticia360Interaccion M ON M.AtencionId=I.Id
        WHERE I.ClienteId<>D.ClienteId OR I.UsuarioId<>D.UsuarioId OR I.FechaAtencion<>D.FechaAtencion
          OR I.TipoAtencion<>D.TipoAtencion)
        THROW 51623,''El cliente, autor, tipo y fecha originales de la interaccion no se pueden reemplazar.'',1;
    IF EXISTS(SELECT 1 FROM inserted I JOIN dbo.Xperticia360Interaccion M ON M.AtencionId=I.Id
        WHERE I.Estado NOT IN(''EN_SEGUIMIENTO'',''RESUELTO'') OR LEN(LTRIM(RTRIM(I.Comentario)))=0
          OR (I.Estado=''EN_SEGUIMIENTO'' AND M.Acuerdos IS NULL))
        THROW 51624,''Estado, resumen o acuerdo de seguimiento no valido para la interaccion.'',1;
    -- Cualquier escritura del contenido base invalida tambien la version del agregado.
    UPDATE M SET AreaRegistro=M.AreaRegistro FROM dbo.Xperticia360Interaccion M JOIN inserted I ON I.Id=M.AtencionId;
END';
    EXEC sys.sp_executesql @ddl;

    COMMIT TRANSACTION;
    PRINT 'Cliente 360 fase 02 preparada: historial conservado; autorizacion e interfaces se implementan en fases posteriores.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
