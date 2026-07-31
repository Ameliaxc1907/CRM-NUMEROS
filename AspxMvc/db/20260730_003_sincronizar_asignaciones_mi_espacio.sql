/*
    Mi Espacio - sincronización de asignaciones

    Materializa como PENDIENTE cada acción activa que requiere seguimiento.
    Es idempotente: no modifica estados existentes ni duplica registros.
*/

IF OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.MiEspacio_Progreso', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.Usuario', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.MiEspacio_Progreso
    (
        ContenidoId,
        UsuarioId,
        Estado,
        FechaActualizacion
    )
    SELECT DISTINCT
        C.IdContenido,
        U.usu_secuencial,
        'PENDIENTE',
        GETDATE()
    FROM dbo.MiEspacio_Contenido C
    INNER JOIN dbo.Usuario U
        ON C.UsuarioId = U.usu_secuencial
        OR
        (
            C.UsuarioId IS NULL
            AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
        )
    LEFT JOIN dbo.Administrativo_FichaPersonal F
        ON F.UsuarioId = U.usu_secuencial
    WHERE C.Activo = 1
      AND ISNULL(C.TipoSeguimiento, 'NINGUNO') <> 'NINGUNO'
      AND
      (
          C.UsuarioId = U.usu_secuencial
          OR NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
          OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
      )
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.MiEspacio_Progreso P
          WHERE P.ContenidoId = C.IdContenido
            AND P.UsuarioId = U.usu_secuencial
      );
END;
GO
