-- Fase 1 CRM/Efact. Revisar y ejecutar MANUALMENTE en la base del CRM elegida.
-- No habilita API ni modifica clientes, ventas o configuración.
-- BIGINT conserva los IDs numéricos recibidos; su rango contractual sigue pendiente.
-- No se presume unicidad global, por proveedor, tenant o ambiente de los IDs externos.
-- La única clave local es ClienteId + Proveedor + Ambiente.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF @@TRANCOUNT <> 0
    THROW 51000, 'Ejecute este script fuera de una transacción existente.', 1;
IF OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
    THROW 51001, 'No existe dbo.CLIENTES. Seleccione la base del CRM correcta.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.CLIENTES')
    AND name=N'codCliente' AND TYPE_NAME(user_type_id)=N'int' AND is_nullable=0)
    THROW 51002, 'dbo.CLIENTES.codCliente no tiene el esquema esperado (int NOT NULL).', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.ClienteEfactVinculo') IS NOT NULL
        AND OBJECT_ID(N'dbo.ClienteEfactVinculo', N'U') IS NULL
        THROW 51003, 'ClienteEfactVinculo existe y no es una tabla. No se modificó.', 1;

    IF OBJECT_ID(N'dbo.ClienteEfactVinculo', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ClienteEfactVinculo
        (
            ClienteId int NOT NULL,
            Proveedor nvarchar(32) NOT NULL,
            Ambiente nvarchar(128) NOT NULL,
            TipoDocumento nvarchar(16) NOT NULL,
            Identificacion nvarchar(64) NOT NULL,
            Referencia nvarchar(64) NOT NULL,
            IdUsuarioExterno bigint NULL,
            IdVendedorExterno bigint NULL,
            Estado varchar(48) NOT NULL,
            Mensaje nvarchar(500) NOT NULL,
            HttpStatus int NULL,
            CreadoUtc datetime2(3) NOT NULL,
            ActualizadoUtc datetime2(3) NOT NULL,
            VerificadoUtc datetime2(3) NULL,
            Fuente varchar(24) NOT NULL,
            UsuarioId int NULL,
            Version rowversion NOT NULL,
            CONSTRAINT PK_ClienteEfactVinculo PRIMARY KEY(ClienteId,Proveedor,Ambiente),
            CONSTRAINT FK_ClienteEfactVinculo_CLIENTES FOREIGN KEY(ClienteId)
                REFERENCES dbo.CLIENTES(codCliente),
            CONSTRAINT CK_ClienteEfactVinculo_Estado CHECK(Estado IN (
                'ENVIANDO','REGISTRO_CONFIRMADO','USUARIO_EXISTENTE_PENDIENTE_VERIFICACION',
                'USUARIO_EXISTENTE_VERIFICADO','RESULTADO_DESCONOCIDO','ERROR')),
            CONSTRAINT CK_ClienteEfactVinculo_Identificadores CHECK(
                (IdUsuarioExterno IS NULL OR IdUsuarioExterno>0)
                AND (IdVendedorExterno IS NULL OR IdVendedorExterno>0)),
            CONSTRAINT CK_ClienteEfactVinculo_Confirmacion CHECK(
                (Estado NOT IN ('REGISTRO_CONFIRMADO','USUARIO_EXISTENTE_VERIFICADO')
                    OR (IdUsuarioExterno IS NOT NULL AND IdVendedorExterno IS NOT NULL
                        AND VerificadoUtc IS NOT NULL))),
            CONSTRAINT CK_ClienteEfactVinculo_Http CHECK(HttpStatus IS NULL OR HttpStatus BETWEEN 100 AND 599)
        );
    END;

    DECLARE @Esperado TABLE(Nombre sysname, Tipo sysname, Longitud smallint, EsNulo bit);
    INSERT @Esperado VALUES
        (N'ClienteId',N'int',4,0),(N'Proveedor',N'nvarchar',64,0),(N'Ambiente',N'nvarchar',256,0),
        (N'TipoDocumento',N'nvarchar',32,0),(N'Identificacion',N'nvarchar',128,0),
        (N'Referencia',N'nvarchar',128,0),(N'IdUsuarioExterno',N'bigint',8,1),
        (N'IdVendedorExterno',N'bigint',8,1),(N'Estado',N'varchar',48,0),
        (N'Mensaje',N'nvarchar',1000,0),(N'HttpStatus',N'int',4,1),
        (N'CreadoUtc',N'datetime2',7,0),(N'ActualizadoUtc',N'datetime2',7,0),
        (N'VerificadoUtc',N'datetime2',7,1),(N'Fuente',N'varchar',24,0),
        (N'UsuarioId',N'int',4,1),(N'Version',N'timestamp',8,0);

    IF (SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo'))<>17
        OR EXISTS(SELECT 1 FROM @Esperado E LEFT JOIN sys.columns C
            ON C.object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo') AND C.name=E.Nombre
            WHERE C.column_id IS NULL OR TYPE_NAME(C.user_type_id)<>E.Tipo OR C.max_length<>E.Longitud
                OR C.is_nullable<>E.EsNulo OR C.is_computed=1
                OR (E.Tipo=N'datetime2' AND C.scale<>3))
        THROW 51004, 'ClienteEfactVinculo tiene columnas incompatibles. No se sobrescribió el esquema.', 1;

    IF NOT EXISTS(SELECT 1 FROM sys.indexes I WHERE I.object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo')
        AND I.name=N'PK_ClienteEfactVinculo' AND I.is_primary_key=1 AND I.is_unique=1 AND I.is_disabled=0
        AND (SELECT COUNT(*) FROM sys.index_columns IC WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id)=3
        AND EXISTS(SELECT 1 FROM sys.index_columns IC JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
            WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=1 AND C.name=N'ClienteId')
        AND EXISTS(SELECT 1 FROM sys.index_columns IC JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
            WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=2 AND C.name=N'Proveedor')
        AND EXISTS(SELECT 1 FROM sys.index_columns IC JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
            WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=3 AND C.name=N'Ambiente'))
        THROW 51005, 'La clave local de ClienteEfactVinculo no coincide con la esperada.', 1;

    IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo')
        AND is_unique=1 AND name<>N'PK_ClienteEfactVinculo')
        THROW 51006, 'Existen restricciones únicas adicionales. Revise su ámbito antes de continuar.', 1;

    IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys F JOIN sys.foreign_key_columns FC ON FC.constraint_object_id=F.object_id
        WHERE F.parent_object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo') AND F.name=N'FK_ClienteEfactVinculo_CLIENTES'
            AND F.referenced_object_id=OBJECT_ID(N'dbo.CLIENTES')
            AND COL_NAME(FC.parent_object_id,FC.parent_column_id)=N'ClienteId'
            AND COL_NAME(FC.referenced_object_id,FC.referenced_column_id)=N'codCliente'
            AND F.delete_referential_action=0 AND F.update_referential_action=0
            AND F.is_disabled=0 AND F.is_not_trusted=0)
        THROW 51007, 'La relación con CLIENTES no es la esperada o está deshabilitada.', 1;

    IF (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo')
        AND name IN (N'CK_ClienteEfactVinculo_Estado',N'CK_ClienteEfactVinculo_Identificadores',
            N'CK_ClienteEfactVinculo_Confirmacion',N'CK_ClienteEfactVinculo_Http')
        AND is_disabled=0 AND is_not_trusted=0)<>4
        THROW 51008, 'Faltan validaciones habilitadas y confiables en ClienteEfactVinculo.', 1;

    COMMIT TRANSACTION;
    PRINT 'Esquema Fase 1 Efact verificado. No se enviaron solicitudes externas ni se habilitaron nuevas API.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Reversión: no se automatiza DROP; primero conservar vínculos y referencias de envíos.
-- Pendiente contractual: rango/ámbito de IDs externos, autenticación y recuperación.
