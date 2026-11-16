-- Solo lectura. PRESENTE no sustituye las pruebas de permisos o de la futura interfaz.
SET NOCOUNT ON;
SELECT DB_NAME() AS BaseDeDatos,
    CASE WHEN OBJECT_ID('dbo.Xperticia360Interaccion','U') IS NULL THEN 'NO_APLICADA' ELSE 'PRESENTE' END AS ModeloFase02;
SELECT C.name AS Columna,T.name AS Tipo,C.max_length AS LongitudBytes,C.scale AS Escala,C.is_nullable AS AdmiteNulo
FROM sys.columns C JOIN sys.types T ON T.user_type_id=C.user_type_id
WHERE C.object_id=OBJECT_ID('dbo.Xperticia360Interaccion') ORDER BY C.column_id;
SELECT name AS Restriccion,type_desc AS Tipo,is_disabled AS Deshabilitada,is_not_trusted AS SinVerificacion
FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion')
UNION ALL SELECT name,type_desc,is_disabled,is_not_trusted FROM sys.foreign_keys
WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion');
SELECT name AS Clave,type_desc AS Tipo FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360Interaccion');
SELECT name AS Validacion,is_disabled AS Deshabilitada FROM sys.triggers
WHERE name IN('TR_Cliente360Interaccion_Validar','TR_Cliente360Atencion_ProtegerOrigen');
IF OBJECT_ID('dbo.Xperticia360Interaccion','U') IS NOT NULL
    EXEC(N'SELECT COUNT(*) AS InteraccionesEstructuradas FROM dbo.Xperticia360Interaccion;');
