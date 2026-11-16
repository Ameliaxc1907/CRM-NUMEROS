-- Fase 03. Instalacion MANUAL; nunca desde Page_Load. Requiere la fase 02.
-- No reconstruye ni modifica el historial anterior. Auditoria de las escrituras del nuevo servicio.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID('dbo.Xperticia360Interaccion','U') IS NULL
        OR COL_LENGTH('dbo.Usuario','tipoUsuario') IS NULL
        OR COL_LENGTH('dbo.USUARIOTIPO','sec') IS NULL OR COL_LENGTH('dbo.USUARIOTIPO','idTipoUsuario') IS NULL
        OR COL_LENGTH('dbo.USUARIOTIPO','descripcion') IS NULL OR COL_LENGTH('dbo.USUARIOTIPO','estado') IS NULL
        OR (SELECT COUNT(*) FROM sys.triggers WHERE name IN('TR_Cliente360Interaccion_Validar','TR_Cliente360Atencion_ProtegerOrigen') AND is_disabled=0)<>2
        THROW 51630,'Cliente 360: aplique y verifique primero el modelo de fase 02 y el catalogo de usuarios.',1;

    DECLARE @nueva bit=0;
    IF OBJECT_ID('dbo.Xperticia360InteraccionCambio','U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360InteraccionCambio
        (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Cliente360InteraccionCambio PRIMARY KEY,
            AtencionId int NOT NULL,
            OperacionId uniqueidentifier NOT NULL,
            ActorId int NOT NULL,
            FechaUtc datetime2(3) NOT NULL CONSTRAINT DF_Cliente360InteraccionCambio_Fecha DEFAULT(SYSUTCDATETIME()),
            Accion varchar(20) NOT NULL,
            Motivo nvarchar(1000) NULL,
            FormatoVersion smallint NOT NULL,
            ValoresAntes nvarchar(max) NULL,
            ValoresDespues nvarchar(max) NOT NULL,
            VersionAnterior binary(8) NULL,
            VersionNueva binary(8) NOT NULL,
            CONSTRAINT FK_Cliente360InteraccionCambio_Interaccion FOREIGN KEY(AtencionId) REFERENCES dbo.Xperticia360Interaccion(AtencionId),
            CONSTRAINT FK_Cliente360InteraccionCambio_Actor FOREIGN KEY(ActorId) REFERENCES dbo.Usuario(usu_secuencial),
            CONSTRAINT UQ_Cliente360InteraccionCambio_Operacion UNIQUE(OperacionId),
            CONSTRAINT UQ_Cliente360InteraccionCambio_Version UNIQUE(AtencionId,VersionNueva),
            CONSTRAINT CK_Cliente360InteraccionCambio_Identidad CHECK(ActorId>0 AND FormatoVersion=1 AND OperacionId<>'00000000-0000-0000-0000-000000000000'),
            CONSTRAINT CK_Cliente360InteraccionCambio_Contenido CHECK(LEN(LTRIM(RTRIM(ValoresDespues)))>0 AND DATALENGTH(ValoresDespues)<=131072
                AND (ValoresAntes IS NULL OR (LEN(LTRIM(RTRIM(ValoresAntes)))>0 AND DATALENGTH(ValoresAntes)<=131072))),
            CONSTRAINT CK_Cliente360InteraccionCambio_Accion CHECK(
                (Accion='ALTA' AND ValoresAntes IS NULL AND VersionAnterior IS NULL AND Motivo IS NULL)
                OR (Accion='CORRECCION' AND ValoresAntes IS NOT NULL AND VersionAnterior IS NOT NULL AND VersionAnterior<>VersionNueva
                    AND Motivo IS NOT NULL AND LEN(LTRIM(RTRIM(Motivo)))>0))
        );
        SET @nueva=1;
    END;
    DECLARE @columnas TABLE(Nombre sysname,Tipo int,Longitud smallint,Escala tinyint,Nulo bit);
    INSERT @columnas VALUES
      ('Id',127,8,0,0),('AtencionId',56,4,0,0),('OperacionId',36,16,0,0),('ActorId',56,4,0,0),
      ('FechaUtc',42,7,3,0),('Accion',167,20,0,0),('Motivo',231,2000,0,1),('FormatoVersion',52,2,0,0),
      ('ValoresAntes',231,-1,0,1),('ValoresDespues',231,-1,0,0),('VersionAnterior',173,8,0,1),('VersionNueva',173,8,0,0);
    IF EXISTS(SELECT 1 FROM @columnas E LEFT JOIN sys.columns C
        ON C.object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio') AND C.name=E.Nombre
        WHERE C.column_id IS NULL OR C.system_type_id<>E.Tipo OR C.max_length<>E.Longitud OR C.scale<>E.Escala OR C.is_nullable<>E.Nulo)
        OR COLUMNPROPERTY(OBJECT_ID('dbo.Xperticia360InteraccionCambio'),'Id','IsIdentity')<>1
        OR (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio')
            AND name IN('CK_Cliente360InteraccionCambio_Identidad','CK_Cliente360InteraccionCambio_Contenido','CK_Cliente360InteraccionCambio_Accion') AND is_disabled=0 AND is_not_trusted=0)<>3
        OR (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio')
            AND name IN('FK_Cliente360InteraccionCambio_Interaccion','FK_Cliente360InteraccionCambio_Actor') AND is_disabled=0 AND is_not_trusted=0)<>2
        OR (SELECT COUNT(*) FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio')
            AND name IN('PK_Cliente360InteraccionCambio','UQ_Cliente360InteraccionCambio_Operacion','UQ_Cliente360InteraccionCambio_Version'))<>3
        OR NOT EXISTS(SELECT 1 FROM sys.default_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio') AND name='DF_Cliente360InteraccionCambio_Fecha')
        THROW 51631,'Cliente 360: auditoria incompatible o incompleta. No se modificaron los datos.',1;
    IF @nueva=0 AND NOT EXISTS(SELECT 1 FROM sys.triggers WHERE object_id=OBJECT_ID('dbo.TR_Cliente360InteraccionCambio_Inmutable') AND is_disabled=0)
        THROW 51631,'Cliente 360: falta la proteccion activa de auditoria. Revise la instalacion.',1;
    DECLARE @ddl nvarchar(max)=CASE WHEN OBJECT_ID('dbo.TR_Cliente360InteraccionCambio_Inmutable','TR') IS NULL THEN N'CREATE' ELSE N'ALTER' END
      +N' TRIGGER dbo.TR_Cliente360InteraccionCambio_Inmutable ON dbo.Xperticia360InteraccionCambio AFTER UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM deleted) THROW 51632,''El historial de cambios es inmutable. Registre una nueva correccion.'',1;
END';
    EXEC sys.sp_executesql @ddl;
    COMMIT TRANSACTION;
    PRINT 'Auditoria de Cliente 360 instalada; no se habilitan pantallas ni se migra historial.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
