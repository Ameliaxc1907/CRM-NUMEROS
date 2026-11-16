-- Solo lectura; presencia del esquema no equivale a autorizacion de una sesion.
SET NOCOUNT ON;
SELECT DB_NAME() AS BaseDeDatos,CASE WHEN OBJECT_ID('dbo.Xperticia360InteraccionCambio','U') IS NULL THEN 'NO_APLICADA' ELSE 'PRESENTE' END AS AuditoriaFase03;
SELECT C.name AS Columna,T.name AS Tipo,C.max_length,C.scale,C.is_nullable
FROM sys.columns C JOIN sys.types T ON T.user_type_id=C.user_type_id
WHERE C.object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio') ORDER BY C.column_id;
SELECT name,is_disabled,is_not_trusted FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio')
UNION ALL SELECT name,is_disabled,is_not_trusted FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio');
SELECT name,type_desc FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID('dbo.Xperticia360InteraccionCambio');
SELECT name,is_disabled FROM sys.triggers WHERE object_id=OBJECT_ID('dbo.TR_Cliente360InteraccionCambio_Inmutable');
IF OBJECT_ID('dbo.Xperticia360InteraccionCambio','U') IS NOT NULL
    EXEC(N'SELECT Accion,COUNT_BIG(*) AS Registros FROM dbo.Xperticia360InteraccionCambio GROUP BY Accion;');
