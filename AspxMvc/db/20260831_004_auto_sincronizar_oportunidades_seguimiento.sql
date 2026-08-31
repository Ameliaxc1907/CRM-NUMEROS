SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Sincroniza automáticamente Crear Oportunidad -> Seguimiento de Trámites.
No modifica OportunidadTramite.aspx ni su code-behind.

Requisitos previos:
  20260831_001_seguimiento_tramites.sql
  20260831_003_vincular_oportunidades_seguimiento.sql

Comportamiento:
- Al guardar/actualizar una oportunidad con NumeroTramite y ValorSolicitado,
  se llama al procedimiento de sincronización.
- El procedimiento ya evita duplicados por idOportunidad y por número de trámite activo.
- Si la estructura de Seguimiento aún no está instalada, el guardado de la oportunidad
  continúa normalmente y el trigger no hace nada.
- Al instalar este script se sincronizan también oportunidades completas que hayan
  quedado pendientes antes de crear el trigger.
*/

IF OBJECT_ID(N'dbo.trg_AnalisisOportunidadTramite_Seguimiento', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_AnalisisOportunidadTramite_Seguimiento;
GO

EXEC(N'
CREATE TRIGGER dbo.trg_AnalisisOportunidadTramite_Seguimiento
ON dbo.AnalisisOportunidadTramite
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- No interferir con Crear Oportunidad si Seguimiento todavía no está instalado.
    IF OBJECT_ID(N''dbo.GTSEGUIMIENTOTRAMITES'', N''U'') IS NULL
       OR OBJECT_ID(N''dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades'', N''P'') IS NULL
        RETURN;

    -- Solo sincronizar si este INSERT/UPDATE dejó al menos una oportunidad lista.
    IF NOT EXISTS
    (
        SELECT 1
        FROM inserted i
        WHERE i.Estado = ''ACTIVA''
          AND NULLIF(LTRIM(RTRIM(i.NumeroTramite)), '''') IS NOT NULL
          AND i.ValorSolicitado IS NOT NULL
          AND i.ValorSolicitado >= 0
    )
        RETURN;

    EXEC dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades;
END
');
GO

-- Recupera automáticamente oportunidades completas guardadas antes de instalar el trigger.
IF OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITES', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades', N'P') IS NOT NULL
BEGIN
    EXEC dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades;
END
GO
