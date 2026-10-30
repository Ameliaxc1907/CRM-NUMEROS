-- Ruta elegida al crear los cuatro reclamos. NULL conserva el flujo de ventas anteriores.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS','NegociacionConNumeros') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD NegociacionConNumeros BIT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.GTCLIENTESSERVICIOS')
    AND name='NegociacionConNumeros' AND system_type_id=TYPE_ID('bit') AND is_nullable=1)
    THROW 51290,'La columna de negociacion existente no tiene el tipo BIT NULL esperado.',1;
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.GTOrdenDevolucionGestion')
    AND name='CK_GTOrdenDevolucionGestion_Etapa')
    ALTER TABLE dbo.GTOrdenDevolucionGestion DROP CONSTRAINT CK_GTOrdenDevolucionGestion_Etapa;
ALTER TABLE dbo.GTOrdenDevolucionGestion WITH CHECK ADD CONSTRAINT CK_GTOrdenDevolucionGestion_Etapa
    CHECK (Etapa IN ('PREANALISIS','EN_ANALISIS','PENDIENTE_ACEPTACION','RECHAZADA','ACEPTADA',
        'EN_COBRANZA','ORDENES_ACEPTADAS','EN_SEGUIMIENTO','EN_NEGOCIACION','FINALIZADA'));
COMMIT;
GO

CREATE OR ALTER PROCEDURE dbo.GTResolverRutaReclamo
    @SeguimientoId INT,
    @UsuarioId INT = NULL,
    @CerrarNegociacion BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @negociacion BIT, @venta INT, @orden INT, @etapa VARCHAR(25), @activo BIT,
            @acreditacion DATETIME, @usuario INT, @departamento VARCHAR(20), @aceptacion VARCHAR(10),
            @recuperable DECIMAL(18,2), @honorarios DECIMAL(18,2);

        SELECT @negociacion=v.NegociacionConNumeros,@venta=v.sec,@orden=o.Id,@etapa=gd.Etapa,
            @activo=g.activo,@acreditacion=g.fechaAcreditacionFinal,
            @usuario=COALESCE(@UsuarioId,gd.UsuarioActualiza,o.ActualizadoPor,o.CreadoPor),
            @departamento=gd.Departamento,@aceptacion=gd.Aceptacion,
            @recuperable=o.ValorRecuperable,@honorarios=o.ValorServicioPropuesto
        FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (UPDLOCK,HOLDLOCK)
        JOIN dbo.AnalisisOportunidadTramite a ON a.Id=g.idOportunidad
        JOIN dbo.GTCLIENTESSERVICIOS v WITH (UPDLOCK,HOLDLOCK) ON v.sec=a.VentaId
        JOIN dbo.GTORDENESDEVOLUCIONES o WITH (UPDLOCK,HOLDLOCK) ON o.VentaId=v.sec
        JOIN dbo.GTOrdenDevolucionGestion gd WITH (UPDLOCK,HOLDLOCK) ON gd.OrdenId=o.Id
        WHERE g.sec=@SeguimientoId AND v.idServicio IN (66,67,68,69)
          AND v.NegociacionConNumeros IS NOT NULL
          AND ISNULL(v.estadoEliminado,'NO')<>'SI' AND ISNULL(v.estado,'') NOT IN ('ELIMINADO','COTIZACION')
          AND o.Estado NOT IN ('CANCELAR','FINALIZADO')
          AND gd.Etapa IN ('EN_SEGUIMIENTO','EN_NEGOCIACION')
          AND (NULLIF(LTRIM(RTRIM(g.nroContestacion)),'') IS NOT NULL
              OR NULLIF(LTRIM(RTRIM(g.pdfContestacion)),'') IS NOT NULL OR g.resolucionValidada=1);

        IF @negociacion IS NULL OR (@activo=0 AND @CerrarNegociacion=0)
        BEGIN
            COMMIT;
            RETURN;
        END;
        IF @CerrarNegociacion=1 AND (@negociacion<>1 OR @acreditacion IS NULL)
            THROW 51290,'La negociacion requiere su fecha de acreditacion para cerrar.',1;

        IF @negociacion=1 AND @CerrarNegociacion=0
        BEGIN
            UPDATE dbo.GTSEGUIMIENTOTRAMITES SET estadoCrm='EN_NEGOCIACION',fechaActualizacion=GETDATE()
            WHERE sec=@SeguimientoId;
            IF @etapa='EN_NEGOCIACION'
            BEGIN
                COMMIT;
                RETURN;
            END;
            UPDATE dbo.GTOrdenDevolucionGestion SET Etapa='EN_NEGOCIACION',FechaActualizacion=GETDATE(),UsuarioActualiza=@usuario
            WHERE OrdenId=@orden;
        END
        ELSE
        BEGIN
            UPDATE dbo.GTSEGUIMIENTOTRAMITES SET estadoCrm='FINALIZADO',activo=0,fechaActualizacion=GETDATE()
            WHERE sec=@SeguimientoId;
            UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='FINALIZADO',ActualizadoPor=@usuario,FechaActualizacion=GETDATE()
            WHERE Id=@orden;
            UPDATE dbo.GTOrdenDevolucionGestion SET Etapa='FINALIZADA',UsuarioActualiza=@usuario,FechaActualizacion=GETDATE()
            WHERE OrdenId=@orden;
            UPDATE dbo.GTCLIENTESSERVICIOS SET estadoProceso=1,estado='ORDEN_DEVOLUCION_FINALIZADA',FechaFinalizacionAnalisis=GETDATE()
            WHERE sec=@venta;
            UPDATE dbo.AnalisisOportunidadTramite SET Estado='GESTIONADO',FechaActualizacion=GETDATE() WHERE VentaId=@venta;
        END;

        DECLARE @nuevaEtapa VARCHAR(25)=CASE WHEN @negociacion=1 AND @CerrarNegociacion=0 THEN 'EN_NEGOCIACION' ELSE 'FINALIZADA' END;
        DECLARE @mensaje NVARCHAR(1500)=CASE WHEN @nuevaEtapa='EN_NEGOCIACION'
            THEN N'Contestacion recibida: continua automaticamente en Notas y Negociaciones. El endoso SRI se conserva en su evidencia del worker.'
            WHEN @negociacion=0 THEN N'Contestacion recibida: reclamo finalizado sin negociacion con Numeros.'
            ELSE N'Negociacion acreditada: venta, orden y tramite finalizados.' END;
        INSERT dbo.GTOrdenDevolucionHistorial(OrdenId,Etapa,Departamento,Aceptacion,ValorRecuperable,ValorServicioPropuesto,Observaciones,UsuarioId)
        VALUES(@orden,@nuevaEtapa,@departamento,@aceptacion,@recuperable,@honorarios,@mensaje,@usuario);
        INSERT dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,estadoAnterior,estadoNuevo,mensaje)
        VALUES(@SeguimientoId,'RUTA_RECLAMO',@etapa,@nuevaEtapa,@mensaje);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT>0 ROLLBACK;
        THROW;
    END CATCH;
END;
GO
