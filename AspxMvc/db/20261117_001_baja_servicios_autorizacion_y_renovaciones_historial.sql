/* ============================================================================
   CRM NÚMEROS - AUTORIZACIÓN DE BAJAS DE SERVICIOS VENDIDOS Y TRAZABILIDAD DE RENOVACIONES
   Archivo: db/20261117_001_baja_servicios_autorizacion_y_renovaciones_historial.sql
   Propósito: Creación atómica, idempotente y validada de:
              - dbo.BajaServicioAreaCoordinador
              - dbo.BajaServicioSolicitud
              - dbo.BajaServicioHistorial
              - Extensión compatible de dbo.SC_RenovacionHistorial
   Nota: NO ejecutar sin autorización expresa. Todas las operaciones son transaccionales.
   ============================================================================ */

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    /* ------------------------------------------------------------------------
       1. CREACIÓN O VALIDACIÓN ESTRUCTURAL DE TABLAS
       ------------------------------------------------------------------------ */

    -- 1.1 dbo.BajaServicioAreaCoordinador
    IF OBJECT_ID(N'dbo.BajaServicioAreaCoordinador', N'U') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE TABLE dbo.BajaServicioAreaCoordinador (
                IdConfiguracion      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BajaServicioAreaCoordinador PRIMARY KEY,
                AreaCodigo           VARCHAR(50)  NOT NULL,
                AreaNombre           VARCHAR(100) NOT NULL,
                UsuarioCoordinadorId INT          NOT NULL,
                EsPrincipal          BIT          NOT NULL CONSTRAINT DF_BajaAreaCoord_Principal DEFAULT (1),
                Activo               BIT          NOT NULL CONSTRAINT DF_BajaAreaCoord_Activo DEFAULT (1),
                FechaRegistro        DATETIME2(0) NOT NULL CONSTRAINT DF_BajaAreaCoord_Fecha DEFAULT (SYSDATETIME()),
                CONSTRAINT FK_BajaAreaCoord_Usuario
                    FOREIGN KEY (UsuarioCoordinadorId) REFERENCES dbo.Usuario(usu_secuencial)
            );';
    END
    ELSE
    BEGIN
        DECLARE @ColsAreaCoordOk INT = (
            SELECT COUNT(*)
            FROM sys.columns c
            INNER JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador')
              AND (
                  (c.name = N'IdConfiguracion'      AND t.name = N'int'       AND c.is_nullable = 0 AND c.is_identity = 1)
               OR (c.name = N'AreaCodigo'           AND t.name = N'varchar'   AND c.max_length = 50  AND c.is_nullable = 0)
               OR (c.name = N'AreaNombre'           AND t.name = N'varchar'   AND c.max_length = 100 AND c.is_nullable = 0)
               OR (c.name = N'UsuarioCoordinadorId' AND t.name = N'int'       AND c.is_nullable = 0)
               OR (c.name = N'EsPrincipal'          AND t.name = N'bit'       AND c.is_nullable = 0)
               OR (c.name = N'Activo'               AND t.name = N'bit'       AND c.is_nullable = 0)
               OR (c.name = N'FechaRegistro'        AND t.name = N'datetime2' AND c.scale = 0       AND c.is_nullable = 0)
              )
        );
        IF @ColsAreaCoordOk <> 7
           OR NOT EXISTS (
               SELECT 1 FROM sys.foreign_keys
               WHERE parent_object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador')
                 AND referenced_object_id = OBJECT_ID(N'dbo.Usuario')
           )
           OR NOT EXISTS (
               SELECT 1 FROM sys.key_constraints
               WHERE parent_object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador')
                 AND type = N'PK'
           )
            THROW 51001, N'Estructura parcial o incompatible en dbo.BajaServicioAreaCoordinador. Operación abortada.', 1;
    END

    -- 1.2 dbo.BajaServicioSolicitud
    IF OBJECT_ID(N'dbo.BajaServicioSolicitud', N'U') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE TABLE dbo.BajaServicioSolicitud (
                IdSolicitud             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BajaServicioSolicitud PRIMARY KEY,
                VentaId                 INT           NOT NULL,
                ClienteId               INT           NULL,
                ServicioId              INT           NULL,
                Proceso                 VARCHAR(50)   NULL,
                AreaCodigo              VARCHAR(50)   NOT NULL,
                LineaServicio           VARCHAR(50)   NULL,
                Estado                  VARCHAR(25)   NOT NULL CONSTRAINT DF_BajaSol_Estado DEFAULT (''PENDIENTE_APROBACION''),
                UsuarioSolicitanteId    INT           NOT NULL,
                FechaSolicitud          DATETIME2(0)  NOT NULL CONSTRAINT DF_BajaSol_FechaSol DEFAULT (SYSDATETIME()),
                MotivoSolicitud         NVARCHAR(500) NOT NULL,
                CoordinadorAsignadoId   INT           NULL,
                EsAprobacionExcepcional BIT           NOT NULL CONSTRAINT DF_BajaSol_Excepcional DEFAULT (0),
                UsuarioResolucionId     INT           NULL,
                FechaResolucion         DATETIME2(0)  NULL,
                MotivoResolucion        NVARCHAR(500) NULL,
                UsuarioEjecucionId      INT           NULL,
                FechaEjecucion          DATETIME2(0)  NULL,
                OrigenPantalla          VARCHAR(100)  NULL,
                RowVersion              ROWVERSION    NOT NULL,
                CONSTRAINT FK_BajaSol_Venta
                    FOREIGN KEY (VentaId) REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
                CONSTRAINT FK_BajaSol_Cliente
                    FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
                CONSTRAINT FK_BajaSol_Servicio
                    FOREIGN KEY (ServicioId) REFERENCES dbo.GTSERVICIOS(idServicio),
                CONSTRAINT FK_BajaSol_Solicitante
                    FOREIGN KEY (UsuarioSolicitanteId) REFERENCES dbo.Usuario(usu_secuencial),
                CONSTRAINT FK_BajaSol_CoordAsignado
                    FOREIGN KEY (CoordinadorAsignadoId) REFERENCES dbo.Usuario(usu_secuencial),
                CONSTRAINT FK_BajaSol_Resolucion
                    FOREIGN KEY (UsuarioResolucionId) REFERENCES dbo.Usuario(usu_secuencial),
                CONSTRAINT FK_BajaSol_Ejecucion
                    FOREIGN KEY (UsuarioEjecucionId) REFERENCES dbo.Usuario(usu_secuencial)
            );';
    END
    ELSE
    BEGIN
        DECLARE @ColsSolOk INT = (
            SELECT COUNT(*)
            FROM sys.columns c
            INNER JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND (
                  (c.name = N'IdSolicitud'             AND t.name = N'int'       AND c.is_nullable = 0 AND c.is_identity = 1)
               OR (c.name = N'VentaId'                 AND t.name = N'int'       AND c.is_nullable = 0)
               OR (c.name = N'ClienteId'               AND t.name = N'int'       AND c.is_nullable = 1)
               OR (c.name = N'ServicioId'              AND t.name = N'int'       AND c.is_nullable = 1)
               OR (c.name = N'Proceso'                 AND t.name = N'varchar'   AND c.max_length = 50   AND c.is_nullable = 1)
               OR (c.name = N'AreaCodigo'              AND t.name = N'varchar'   AND c.max_length = 50   AND c.is_nullable = 0)
               OR (c.name = N'LineaServicio'           AND t.name = N'varchar'   AND c.max_length = 50   AND c.is_nullable = 1)
               OR (c.name = N'Estado'                  AND t.name = N'varchar'   AND c.max_length = 25   AND c.is_nullable = 0)
               OR (c.name = N'UsuarioSolicitanteId'    AND t.name = N'int'       AND c.is_nullable = 0)
               OR (c.name = N'FechaSolicitud'          AND t.name = N'datetime2' AND c.scale = 0        AND c.is_nullable = 0)
               OR (c.name = N'MotivoSolicitud'         AND t.name = N'nvarchar'  AND c.max_length = 1000 AND c.is_nullable = 0)
               OR (c.name = N'CoordinadorAsignadoId'   AND t.name = N'int'       AND c.is_nullable = 1)
               OR (c.name = N'EsAprobacionExcepcional' AND t.name = N'bit'       AND c.is_nullable = 0)
               OR (c.name = N'UsuarioResolucionId'     AND t.name = N'int'       AND c.is_nullable = 1)
               OR (c.name = N'FechaResolucion'         AND t.name = N'datetime2' AND c.scale = 0        AND c.is_nullable = 1)
               OR (c.name = N'MotivoResolucion'        AND t.name = N'nvarchar'  AND c.max_length = 1000 AND c.is_nullable = 1)
               OR (c.name = N'UsuarioEjecucionId'      AND t.name = N'int'       AND c.is_nullable = 1)
               OR (c.name = N'FechaEjecucion'          AND t.name = N'datetime2' AND c.scale = 0        AND c.is_nullable = 1)
               OR (c.name = N'OrigenPantalla'          AND t.name = N'varchar'   AND c.max_length = 100  AND c.is_nullable = 1)
               OR (c.name = N'RowVersion'              AND t.name = N'timestamp' AND c.is_nullable = 0)
              )
        );
        DECLARE @FkSolOk INT = (
            SELECT COUNT(*)
            FROM sys.foreign_keys
            WHERE parent_object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND name IN (
                  N'FK_BajaSol_Venta', N'FK_BajaSol_Cliente', N'FK_BajaSol_Servicio',
                  N'FK_BajaSol_Solicitante', N'FK_BajaSol_CoordAsignado',
                  N'FK_BajaSol_Resolucion', N'FK_BajaSol_Ejecucion'
              )
        );
        IF @ColsSolOk <> 20 OR @FkSolOk <> 7
           OR NOT EXISTS (
               SELECT 1 FROM sys.key_constraints
               WHERE parent_object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud') AND type = N'PK'
           )
            THROW 51002, N'Estructura parcial o incompatible en dbo.BajaServicioSolicitud. Operación abortada.', 1;
    END

    -- 1.3 dbo.BajaServicioHistorial
    IF OBJECT_ID(N'dbo.BajaServicioHistorial', N'U') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE TABLE dbo.BajaServicioHistorial (
                IdHistorial   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BajaServicioHistorial PRIMARY KEY,
                SolicitudId   INT           NOT NULL,
                EstadoOrigen  VARCHAR(25)   NULL,
                EstadoDestino VARCHAR(25)   NOT NULL,
                Accion        VARCHAR(40)   NOT NULL,
                UsuarioId     INT           NOT NULL,
                Comentario    NVARCHAR(500) NULL,
                FechaRegistro DATETIME2(0)  NOT NULL CONSTRAINT DF_BajaHist_Fecha DEFAULT (SYSDATETIME()),
                CONSTRAINT FK_BajaHist_Solicitud
                    FOREIGN KEY (SolicitudId) REFERENCES dbo.BajaServicioSolicitud(IdSolicitud),
                CONSTRAINT FK_BajaHist_Usuario
                    FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuario(usu_secuencial)
            );';
    END
    ELSE
    BEGIN
        DECLARE @ColsHistOk INT = (
            SELECT COUNT(*)
            FROM sys.columns c
            INNER JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.BajaServicioHistorial')
              AND (
                  (c.name = N'IdHistorial'   AND t.name = N'int'       AND c.is_nullable = 0 AND c.is_identity = 1)
               OR (c.name = N'SolicitudId'   AND t.name = N'int'       AND c.is_nullable = 0)
               OR (c.name = N'EstadoOrigen'  AND t.name = N'varchar'   AND c.max_length = 25   AND c.is_nullable = 1)
               OR (c.name = N'EstadoDestino' AND t.name = N'varchar'   AND c.max_length = 25   AND c.is_nullable = 0)
               OR (c.name = N'Accion'        AND t.name = N'varchar'   AND c.max_length = 40   AND c.is_nullable = 0)
               OR (c.name = N'UsuarioId'     AND t.name = N'int'       AND c.is_nullable = 0)
               OR (c.name = N'Comentario'    AND t.name = N'nvarchar'  AND c.max_length = 1000 AND c.is_nullable = 1)
               OR (c.name = N'FechaRegistro' AND t.name = N'datetime2' AND c.scale = 0        AND c.is_nullable = 0)
              )
        );
        DECLARE @FkHistOk INT = (
            SELECT COUNT(*)
            FROM sys.foreign_keys
            WHERE parent_object_id = OBJECT_ID(N'dbo.BajaServicioHistorial')
              AND name IN (N'FK_BajaHist_Solicitud', N'FK_BajaHist_Usuario')
        );
        IF @ColsHistOk <> 8 OR @FkHistOk <> 2
           OR NOT EXISTS (
               SELECT 1 FROM sys.key_constraints
               WHERE parent_object_id = OBJECT_ID(N'dbo.BajaServicioHistorial') AND type = N'PK'
           )
            THROW 51003, N'Estructura parcial o incompatible en dbo.BajaServicioHistorial. Operación abortada.', 1;
    END

    /* ------------------------------------------------------------------------
       2. VALIDACIÓN Y CREACIÓN DE RESTRICCIONES CHECK EN BajaServicioSolicitud
       ------------------------------------------------------------------------ */

    -- 2.1 CK_BajaSol_Estado
    IF OBJECT_ID(N'dbo.CK_BajaSol_Estado', N'C') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.BajaServicioSolicitud WITH CHECK ADD CONSTRAINT CK_BajaSol_Estado CHECK (
                Estado IN (''PENDIENTE_RESPONSABLE'',''PENDIENTE_APROBACION'',''APROBADA'',''RECHAZADA'',''EJECUTADA'',''CANCELADA'')
            );';
    END
    ELSE
    BEGIN
        IF NOT EXISTS (
            SELECT 1 FROM sys.check_constraints
            WHERE object_id = OBJECT_ID(N'dbo.CK_BajaSol_Estado')
              AND parent_object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND is_disabled = 0 AND is_not_trusted = 0
              AND REPLACE(REPLACE(REPLACE(LOWER(definition), N' ', N''), N'[', N''), N']', N'') =
                  N'(estado=''cancelada''ORestado=''ejecutada''ORestado=''rechazada''ORestado=''aprobada''ORestado=''pendiente_aprobacion''ORestado=''pendiente_responsable'')'
        )
        BEGIN
            -- Si SQL Server conservó IN o reordenó literales, validar que contenga exactamente los 6 estados sin exclusiones
            DECLARE @DefEstado NVARCHAR(MAX) = (
                SELECT REPLACE(REPLACE(REPLACE(LOWER(definition), N' ', N''), N'[', N''), N']', N'')
                FROM sys.check_constraints
                WHERE object_id = OBJECT_ID(N'dbo.CK_BajaSol_Estado')
                  AND parent_object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
                  AND is_disabled = 0 AND is_not_trusted = 0
            );
            IF @DefEstado IS NULL
               OR @DefEstado NOT IN (
                   N'(estado=''cancelada''ORestado=''ejecutada''ORestado=''rechazada''ORestado=''aprobada''ORestado=''pendiente_aprobacion''ORestado=''pendiente_responsable'')',
                   N'(estadoin(''pendiente_responsable'',''pendiente_aprobacion'',''aprobada'',''rechazada'',''ejecutada'',''cancelada''))'
               )
                THROW 51010, N'Conflicto: CK_BajaSol_Estado existe con definición incompatible o deshabilitada.', 1;
        END
    END

    -- 2.2 CK_BajaSol_NoAutoAprobacion
    IF OBJECT_ID(N'dbo.CK_BajaSol_NoAutoAprobacion', N'C') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.BajaServicioSolicitud WITH CHECK ADD CONSTRAINT CK_BajaSol_NoAutoAprobacion CHECK (
                UsuarioResolucionId IS NULL OR UsuarioResolucionId <> UsuarioSolicitanteId
            );';
    END
    ELSE
    BEGIN
        DECLARE @DefNoAuto NVARCHAR(MAX) = (
            SELECT REPLACE(REPLACE(REPLACE(LOWER(definition), N' ', N''), N'[', N''), N']', N'')
            FROM sys.check_constraints
            WHERE object_id = OBJECT_ID(N'dbo.CK_BajaSol_NoAutoAprobacion')
              AND parent_object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND is_disabled = 0 AND is_not_trusted = 0
        );
        IF @DefNoAuto IS NULL
           OR @DefNoAuto <> N'(usuarioresolucionidisnullORusuarioresolucionid<>usuariosolicitanteid)'
            THROW 51011, N'Conflicto: CK_BajaSol_NoAutoAprobacion existe con definición incompatible.', 1;
    END

    -- 2.3 CK_BajaSol_ExcepcionalMotivo
    IF OBJECT_ID(N'dbo.CK_BajaSol_ExcepcionalMotivo', N'C') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.BajaServicioSolicitud WITH CHECK ADD CONSTRAINT CK_BajaSol_ExcepcionalMotivo CHECK (
                EsAprobacionExcepcional = 0
                OR (
                    Estado IN (''APROBADA'',''EJECUTADA'')
                    AND UsuarioResolucionId IS NOT NULL
                    AND FechaResolucion IS NOT NULL
                    AND LEN(LTRIM(RTRIM(ISNULL(MotivoResolucion, N'''')))) > 0
                )
            );';
    END
    ELSE
    BEGIN
        DECLARE @DefExcep NVARCHAR(MAX) = (
            SELECT REPLACE(REPLACE(REPLACE(LOWER(definition), N' ', N''), N'[', N''), N']', N'')
            FROM sys.check_constraints
            WHERE object_id = OBJECT_ID(N'dbo.CK_BajaSol_ExcepcionalMotivo')
              AND parent_object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND is_disabled = 0 AND is_not_trusted = 0
        );
        IF @DefExcep IS NULL
           OR @DefExcep NOT IN (
               N'(esaprobacionexcepcional=(0)OR((estado=''ejecutada''ORestado=''aprobada'')ANDusuarioresolucionidisnotnullANDfecharesolucionisnotnullANDlen(ltrim(rtrim(isnull(motivoresolucion,N''''))))>(0)))',
               N'(esaprobacionexcepcional=0OR(estadoin(''aprobada'',''ejecutada'')ANDusuarioresolucionidisnotnullANDfecharesolucionisnotnullANDlen(ltrim(rtrim(isnull(motivoresolucion,N''''))))>0))'
           )
            THROW 51012, N'Conflicto: CK_BajaSol_ExcepcionalMotivo existe con definición incompatible.', 1;
    END

    -- 2.4 CK_BajaSol_IntegridadEstado (incluye simetría en CANCELADA)
    IF OBJECT_ID(N'dbo.CK_BajaSol_IntegridadEstado', N'C') IS NULL
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.BajaServicioSolicitud WITH CHECK ADD CONSTRAINT CK_BajaSol_IntegridadEstado CHECK (
                (
                    Estado = ''PENDIENTE_RESPONSABLE''
                    AND CoordinadorAsignadoId IS NULL
                    AND EsAprobacionExcepcional = 0
                    AND UsuarioResolucionId IS NULL AND FechaResolucion IS NULL
                    AND UsuarioEjecucionId IS NULL  AND FechaEjecucion IS NULL
                )
                OR (
                    Estado = ''PENDIENTE_APROBACION''
                    AND CoordinadorAsignadoId IS NOT NULL
                    AND EsAprobacionExcepcional = 0
                    AND UsuarioResolucionId IS NULL AND FechaResolucion IS NULL
                    AND UsuarioEjecucionId IS NULL  AND FechaEjecucion IS NULL
                )
                OR (
                    Estado = ''APROBADA''
                    AND (CoordinadorAsignadoId IS NOT NULL OR EsAprobacionExcepcional = 1)
                    AND UsuarioResolucionId IS NOT NULL AND FechaResolucion IS NOT NULL
                    AND UsuarioEjecucionId IS NULL  AND FechaEjecucion IS NULL
                )
                OR (
                    Estado = ''EJECUTADA''
                    AND (CoordinadorAsignadoId IS NOT NULL OR EsAprobacionExcepcional = 1)
                    AND UsuarioResolucionId IS NOT NULL AND FechaResolucion IS NOT NULL
                    AND UsuarioEjecucionId IS NOT NULL  AND FechaEjecucion IS NOT NULL
                )
                OR (
                    Estado = ''RECHAZADA''
                    AND EsAprobacionExcepcional = 0
                    AND UsuarioResolucionId IS NOT NULL AND FechaResolucion IS NOT NULL
                    AND LEN(LTRIM(RTRIM(ISNULL(MotivoResolucion, N'''')))) > 0
                    AND UsuarioEjecucionId IS NULL AND FechaEjecucion IS NULL
                )
                OR (
                    Estado = ''CANCELADA''
                    AND EsAprobacionExcepcional = 0
                    AND (
                        (UsuarioResolucionId IS NULL AND FechaResolucion IS NULL)
                        OR (UsuarioResolucionId IS NOT NULL AND FechaResolucion IS NOT NULL)
                    )
                    AND UsuarioEjecucionId IS NULL AND FechaEjecucion IS NULL
                )
            );';
    END
    ELSE
    BEGIN
        DECLARE @DefInteg NVARCHAR(MAX) = (
            SELECT REPLACE(REPLACE(REPLACE(LOWER(definition), N' ', N''), N'[', N''), N']', N'')
            FROM sys.check_constraints
            WHERE object_id = OBJECT_ID(N'dbo.CK_BajaSol_IntegridadEstado')
              AND parent_object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND is_disabled = 0 AND is_not_trusted = 0
        );
        IF @DefInteg IS NULL
            THROW 51013, N'Conflicto: CK_BajaSol_IntegridadEstado está deshabilitada o no confiable.', 1;
        IF CHARINDEX(N'estado=''cancelada''', @DefInteg) = 0
           OR CHARINDEX(N'(usuarioresolucionidisnullANDfecharesolucionisnullORusuarioresolucionidisnotnullANDfecharesolucionisnotnull)',
                        REPLACE(REPLACE(@DefInteg, N'((', N'('), N'))', N')')) = 0
           AND CHARINDEX(N'usuarioresolucionidisnullANDfecharesolucionisnull', @DefInteg) = 0
            THROW 51014, N'Conflicto: CK_BajaSol_IntegridadEstado existe con definición incompatible.', 1;
    END

    /* ------------------------------------------------------------------------
       3. VALIDACIÓN EXACTA Y CREACIÓN DE ÍNDICES
       ------------------------------------------------------------------------ */

    -- 3.1 UX_BajaAreaCoord_AreaUsuarioActivo
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BajaAreaCoord_AreaUsuarioActivo' AND object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador'))
    BEGIN
        DECLARE @ColsIdx1 NVARCHAR(200) = (
            SELECT STUFF((
                SELECT N',' + c.name + N':' + CAST(ic.key_ordinal AS NVARCHAR(5)) + N':' + CAST(ic.is_descending_key AS NVARCHAR(1)) + N':' + CAST(ic.is_included_column AS NVARCHAR(1))
                FROM sys.indexes i
                INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                WHERE i.object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador')
                  AND i.name = N'UX_BajaAreaCoord_AreaUsuarioActivo'
                ORDER BY ic.key_ordinal, ic.index_column_id
                FOR XML PATH(N''), TYPE
            ).value(N'.', N'NVARCHAR(200)'), 1, 1, N'')
        );
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador')
              AND name = N'UX_BajaAreaCoord_AreaUsuarioActivo'
              AND is_unique = 1 AND has_filter = 1
              AND REPLACE(REPLACE(REPLACE(LOWER(filter_definition), N' ', N''), N'[', N''), N']', N'') IN (N'(activo=(1))', N'(activo=1)')
        ) OR ISNULL(@ColsIdx1, N'') <> N'AreaCodigo:1:0:0,UsuarioCoordinadorId:2:0:0'
            THROW 51020, N'Conflicto: UX_BajaAreaCoord_AreaUsuarioActivo existe con definición incompatible.', 1;
    END
    ELSE
    BEGIN
        DECLARE @DupIdx1 INT = 0;
        EXEC sys.sp_executesql N'
            SELECT @DupOut = CASE WHEN EXISTS (
                SELECT 1 FROM dbo.BajaServicioAreaCoordinador WHERE Activo = 1 GROUP BY AreaCodigo, UsuarioCoordinadorId HAVING COUNT(*) > 1
            ) THEN 1 ELSE 0 END;', N'@DupOut INT OUTPUT', @DupOut = @DupIdx1 OUTPUT;
        IF @DupIdx1 = 1
            THROW 51021, N'Conflicto de datos: duplicados activos en (AreaCodigo, UsuarioCoordinadorId).', 1;

        EXEC sys.sp_executesql N'
            CREATE UNIQUE INDEX UX_BajaAreaCoord_AreaUsuarioActivo
                ON dbo.BajaServicioAreaCoordinador(AreaCodigo, UsuarioCoordinadorId)
                WHERE Activo = 1;';
    END

    -- 3.2 UX_BajaAreaCoord_PrincipalUnico
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BajaAreaCoord_PrincipalUnico' AND object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador'))
    BEGIN
        DECLARE @ColsIdx2 NVARCHAR(200) = (
            SELECT STUFF((
                SELECT N',' + c.name + N':' + CAST(ic.key_ordinal AS NVARCHAR(5)) + N':' + CAST(ic.is_descending_key AS NVARCHAR(1)) + N':' + CAST(ic.is_included_column AS NVARCHAR(1))
                FROM sys.indexes i
                INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                WHERE i.object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador')
                  AND i.name = N'UX_BajaAreaCoord_PrincipalUnico'
                ORDER BY ic.key_ordinal, ic.index_column_id
                FOR XML PATH(N''), TYPE
            ).value(N'.', N'NVARCHAR(200)'), 1, 1, N'')
        );
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.BajaServicioAreaCoordinador')
              AND name = N'UX_BajaAreaCoord_PrincipalUnico'
              AND is_unique = 1 AND has_filter = 1
              AND REPLACE(REPLACE(REPLACE(LOWER(filter_definition), N' ', N''), N'[', N''), N']', N'') IN (
                  N'(activo=(1)ANDesprincipal=(1))', N'(activo=1ANDesprincipal=1)'
              )
        ) OR ISNULL(@ColsIdx2, N'') <> N'AreaCodigo:1:0:0'
            THROW 51022, N'Conflicto: UX_BajaAreaCoord_PrincipalUnico existe con definición incompatible.', 1;
    END
    ELSE
    BEGIN
        DECLARE @DupIdx2 INT = 0;
        EXEC sys.sp_executesql N'
            SELECT @DupOut = CASE WHEN EXISTS (
                SELECT 1 FROM dbo.BajaServicioAreaCoordinador WHERE Activo = 1 AND EsPrincipal = 1 GROUP BY AreaCodigo HAVING COUNT(*) > 1
            ) THEN 1 ELSE 0 END;', N'@DupOut INT OUTPUT', @DupOut = @DupIdx2 OUTPUT;
        IF @DupIdx2 = 1
            THROW 51023, N'Conflicto de datos: existen dos coordinadores principales activos para la misma área.', 1;

        EXEC sys.sp_executesql N'
            CREATE UNIQUE INDEX UX_BajaAreaCoord_PrincipalUnico
                ON dbo.BajaServicioAreaCoordinador(AreaCodigo)
                WHERE Activo = 1 AND EsPrincipal = 1;';
    END

    -- 3.3 UX_BajaSol_VentaActiva
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BajaSol_VentaActiva' AND object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud'))
    BEGIN
        DECLARE @ColsIdx3 NVARCHAR(200) = (
            SELECT STUFF((
                SELECT N',' + c.name + N':' + CAST(ic.key_ordinal AS NVARCHAR(5)) + N':' + CAST(ic.is_descending_key AS NVARCHAR(1)) + N':' + CAST(ic.is_included_column AS NVARCHAR(1))
                FROM sys.indexes i
                INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                WHERE i.object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
                  AND i.name = N'UX_BajaSol_VentaActiva'
                ORDER BY ic.key_ordinal, ic.index_column_id
                FOR XML PATH(N''), TYPE
            ).value(N'.', N'NVARCHAR(200)'), 1, 1, N'')
        );
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND name = N'UX_BajaSol_VentaActiva'
              AND is_unique = 1 AND has_filter = 1
              AND REPLACE(REPLACE(REPLACE(LOWER(filter_definition), N' ', N''), N'[', N''), N']', N'') IN (
                  N'(estado=''aprobada''ORestado=''pendiente_aprobacion''ORestado=''pendiente_responsable'')',
                  N'(estadoin(''pendiente_responsable'',''pendiente_aprobacion'',''aprobada''))'
              )
        ) OR ISNULL(@ColsIdx3, N'') <> N'VentaId:1:0:0'
            THROW 51024, N'Conflicto: UX_BajaSol_VentaActiva existe con definición incompatible.', 1;
    END
    ELSE
    BEGIN
        DECLARE @DupIdx3 INT = 0;
        EXEC sys.sp_executesql N'
            SELECT @DupOut = CASE WHEN EXISTS (
                SELECT 1 FROM dbo.BajaServicioSolicitud WHERE Estado IN (''PENDIENTE_RESPONSABLE'',''PENDIENTE_APROBACION'',''APROBADA'') GROUP BY VentaId HAVING COUNT(*) > 1
            ) THEN 1 ELSE 0 END;', N'@DupOut INT OUTPUT', @DupOut = @DupIdx3 OUTPUT;
        IF @DupIdx3 = 1
            THROW 51025, N'Conflicto de datos: existen solicitudes activas duplicadas por VentaId.', 1;

        EXEC sys.sp_executesql N'
            CREATE UNIQUE INDEX UX_BajaSol_VentaActiva
                ON dbo.BajaServicioSolicitud(VentaId)
                WHERE Estado IN (''PENDIENTE_RESPONSABLE'',''PENDIENTE_APROBACION'',''APROBADA'');';
    END

    -- 3.4 IX_BajaSol_CoordEstado
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BajaSol_CoordEstado' AND object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud'))
    BEGIN
        DECLARE @ColsIdx4 NVARCHAR(300) = (
            SELECT STUFF((
                SELECT N',' + c.name + N':' + CAST(ic.key_ordinal AS NVARCHAR(5)) + N':' + CAST(ic.is_descending_key AS NVARCHAR(1)) + N':' + CAST(ic.is_included_column AS NVARCHAR(1))
                FROM sys.indexes i
                INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                WHERE i.object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
                  AND i.name = N'IX_BajaSol_CoordEstado'
                ORDER BY ic.key_ordinal, ic.index_column_id
                FOR XML PATH(N''), TYPE
            ).value(N'.', N'NVARCHAR(300)'), 1, 1, N'')
        );
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.BajaServicioSolicitud')
              AND name = N'IX_BajaSol_CoordEstado' AND is_unique = 0 AND has_filter = 0
        ) OR ISNULL(@ColsIdx4, N'') <> N'CoordinadorAsignadoId:1:0:0,AreaCodigo:2:0:0,Estado:3:0:0,FechaSolicitud:4:1:0'
            THROW 51026, N'Conflicto: IX_BajaSol_CoordEstado existe con definición incompatible.', 1;
    END
    ELSE
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE INDEX IX_BajaSol_CoordEstado
                ON dbo.BajaServicioSolicitud(CoordinadorAsignadoId, AreaCodigo, Estado, FechaSolicitud DESC);';
    END

    -- 3.5 IX_BajaHist_SolicitudFecha
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BajaHist_SolicitudFecha' AND object_id = OBJECT_ID(N'dbo.BajaServicioHistorial'))
    BEGIN
        DECLARE @ColsIdx5 NVARCHAR(200) = (
            SELECT STUFF((
                SELECT N',' + c.name + N':' + CAST(ic.key_ordinal AS NVARCHAR(5)) + N':' + CAST(ic.is_descending_key AS NVARCHAR(1)) + N':' + CAST(ic.is_included_column AS NVARCHAR(1))
                FROM sys.indexes i
                INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                WHERE i.object_id = OBJECT_ID(N'dbo.BajaServicioHistorial')
                  AND i.name = N'IX_BajaHist_SolicitudFecha'
                ORDER BY ic.key_ordinal, ic.index_column_id
                FOR XML PATH(N''), TYPE
            ).value(N'.', N'NVARCHAR(200)'), 1, 1, N'')
        );
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.BajaServicioHistorial')
              AND name = N'IX_BajaHist_SolicitudFecha' AND is_unique = 0 AND has_filter = 0
        ) OR ISNULL(@ColsIdx5, N'') <> N'SolicitudId:1:0:0,FechaRegistro:2:0:0'
            THROW 51027, N'Conflicto: IX_BajaHist_SolicitudFecha existe con definición incompatible.', 1;
    END
    ELSE
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE INDEX IX_BajaHist_SolicitudFecha
                ON dbo.BajaServicioHistorial(SolicitudId, FechaRegistro ASC);';
    END

    /* ------------------------------------------------------------------------
       4. VALIDACIÓN Y CARGA DE COORDINADORES CONFIRMADOS (SIN LEGAL NI LABORAL)
       ------------------------------------------------------------------------ */
    DECLARE @Confirmados TABLE (
        AreaCodigo           VARCHAR(50)  NOT NULL PRIMARY KEY,
        AreaNombre           VARCHAR(100) NOT NULL,
        UsuarioCoordinadorId INT          NOT NULL
    );

    INSERT INTO @Confirmados (AreaCodigo, AreaNombre, UsuarioCoordinadorId)
    VALUES
        ('TRIBUTARIA', 'Análisis / Tributaria', 79),
        ('CONTABLE',   'Contable',              84),
        ('COMERCIAL',  'Comercial',             75),
        ('OTROS',      'Otros',                 75);

    IF EXISTS (
        SELECT 1
        FROM @Confirmados cf
        LEFT JOIN dbo.Usuario u ON u.usu_secuencial = cf.UsuarioCoordinadorId
        WHERE u.usu_secuencial IS NULL OR ISNULL(u.usu_estado, '') <> 'A'
    )
        THROW 51030, N'Error: uno o más coordinadores confirmados no existen o no tienen usu_estado = A.', 1;

    DECLARE @ConflictoCoord INT = 0;
    EXEC sys.sp_executesql N'
        SELECT @Out = CASE WHEN EXISTS (
            SELECT 1
            FROM dbo.BajaServicioAreaCoordinador c
            WHERE c.Activo = 1 AND c.EsPrincipal = 1
              AND (
                  (c.AreaCodigo = ''TRIBUTARIA'' AND c.UsuarioCoordinadorId <> 79)
               OR (c.AreaCodigo = ''CONTABLE''   AND c.UsuarioCoordinadorId <> 84)
               OR (c.AreaCodigo = ''COMERCIAL''  AND c.UsuarioCoordinadorId <> 75)
               OR (c.AreaCodigo = ''OTROS''      AND c.UsuarioCoordinadorId <> 75)
              )
        ) THEN 1 ELSE 0 END;', N'@Out INT OUTPUT', @Out = @ConflictoCoord OUTPUT;
    IF @ConflictoCoord = 1
        THROW 51031, N'Conflicto: existe un coordinador principal activo diferente al confirmado. No se sobrescribirá.', 1;

    EXEC sys.sp_executesql N'
        INSERT INTO dbo.BajaServicioAreaCoordinador (AreaCodigo, AreaNombre, UsuarioCoordinadorId, EsPrincipal, Activo)
        SELECT v.AreaCodigo, v.AreaNombre, v.UsuarioCoordinadorId, 1, 1
        FROM (VALUES
            (''TRIBUTARIA'', ''Análisis / Tributaria'', 79),
            (''CONTABLE'',   ''Contable'',              84),
            (''COMERCIAL'',  ''Comercial'',             75),
            (''OTROS'',      ''Otros'',                 75)
        ) v (AreaCodigo, AreaNombre, UsuarioCoordinadorId)
        WHERE NOT EXISTS (
            SELECT 1
            FROM dbo.BajaServicioAreaCoordinador c
            WHERE c.AreaCodigo = v.AreaCodigo
              AND c.Activo = 1
              AND c.EsPrincipal = 1
              AND c.UsuarioCoordinadorId = v.UsuarioCoordinadorId
        );';

    /* ------------------------------------------------------------------------
       5. EXTENSIÓN COMPATIBLE DE TRAZABILIDAD EN dbo.SC_RenovacionHistorial
       ------------------------------------------------------------------------ */
    IF OBJECT_ID(N'dbo.SC_RenovacionHistorial', N'U') IS NULL
        THROW 51040, N'No existe dbo.SC_RenovacionHistorial.', 1;

    DECLARE @ColsOrigRenov INT = (
        SELECT COUNT(*)
        FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.SC_RenovacionHistorial')
          AND name IN (N'Id', N'RenovacionId', N'UsuarioId', N'Fecha', N'Accion', N'Detalle')
    );
    IF @ColsOrigRenov <> 6
        THROW 51041, N'Faltan columnas originales esperadas en dbo.SC_RenovacionHistorial.', 1;

    DECLARE @ColsNuevasExistentes INT = (
        SELECT COUNT(*)
        FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.SC_RenovacionHistorial')
          AND name IN (N'SerieId', N'ClienteId', N'ServicioId', N'TipoOperacion', N'EstadoAnterior', N'EstadoNuevo', N'Motivo')
    );

    IF @ColsNuevasExistentes = 0
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.SC_RenovacionHistorial ADD
                SerieId        INT           NULL,
                ClienteId      INT           NULL,
                ServicioId     INT           NULL,
                TipoOperacion  VARCHAR(20)   NULL,
                EstadoAnterior VARCHAR(20)   NULL,
                EstadoNuevo    VARCHAR(20)   NULL,
                Motivo         NVARCHAR(500) NULL;';
    END
    ELSE IF @ColsNuevasExistentes < 7
    BEGIN
        THROW 51042, N'Estructura parcial en dbo.SC_RenovacionHistorial: faltan columnas de trazabilidad.', 1;
    END
    ELSE
    BEGIN
        DECLARE @ColsNuevasValidas INT = (
            SELECT COUNT(*)
            FROM sys.columns c
            INNER JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.SC_RenovacionHistorial')
              AND c.is_nullable = 1
              AND (
                  (c.name = N'SerieId'        AND t.name = N'int')
               OR (c.name = N'ClienteId'      AND t.name = N'int')
               OR (c.name = N'ServicioId'     AND t.name = N'int')
               OR (c.name = N'TipoOperacion'  AND t.name = N'varchar'  AND c.max_length = 20)
               OR (c.name = N'EstadoAnterior' AND t.name = N'varchar'  AND c.max_length = 20)
               OR (c.name = N'EstadoNuevo'    AND t.name = N'varchar'  AND c.max_length = 20)
               OR (c.name = N'Motivo'         AND t.name = N'nvarchar' AND c.max_length = 1000)
              )
        );
        IF @ColsNuevasValidas <> 7
            THROW 51043, N'Columnas de trazabilidad existentes con tipo o nulabilidad incompatible en dbo.SC_RenovacionHistorial.', 1;
    END

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
