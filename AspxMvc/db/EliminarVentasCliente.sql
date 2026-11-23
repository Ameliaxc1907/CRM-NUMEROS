/*
   SQL Server 2012+. Ejecutar en SSMS sobre la base CRM correcta.
   1. Respaldar la base. Ejecutar primero con @Ejecutar = 0 y revisar resultados.
   2. Para borrar definitivamente, cambiar @Ejecutar = 1 y volver a ejecutar.
   Reutilizar cambiando @ClienteId. Incluye cotizaciones y ventas de cualquier estado.

   Elimina ventas y sus descendientes por FK, mas las relaciones sin FK registradas
   abajo. No elimina CLIENTES ni archivos fisicos. Relaciones sin FK adicionales
   deben incorporarse a @Manuales; no se adivinan por nombres de columnas.
   Desactiva temporalmente FK y triggers DML habilitados de las tablas afectadas;
   restaura su estado antes de COMMIT. CHECK/UNIQUE no impiden DELETE y se conservan.
   Una FK originalmente confiable se vuelve a validar; un fallo revierte todo.
   Requiere VIEW DEFINITION, SELECT, DELETE y ALTER sobre las tablas implicadas.
   Ejecutar sin actividad de la aplicacion: toma bloqueos exclusivos de tablas
   durante la transaccion, tambien en vista previa. No usar dentro de otra transaccion.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ClienteId int = 5398;
DECLARE @Ejecutar bit = 0;
DECLARE @Raiz int = OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS', N'U');

IF @@TRANCOUNT <> 0 THROW 51000, 'Ejecute fuera de una transaccion existente.', 1;
IF @ClienteId IS NULL OR @ClienteId <= 0 THROW 51000, 'ClienteId invalido.', 1;
IF @Raiz IS NULL THROW 51000, 'No existe dbo.GTCLIENTESSERVICIOS en esta base.', 1;
IF HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'VIEW DEFINITION') <> 1
    THROW 51000, 'Se necesita VIEW DEFINITION en la base para descubrir todas las FK.', 1;

-- Permitir repetir el lote en la misma sesion despues de un error.
IF OBJECT_ID('tempdb..#EV_Tablas') IS NOT NULL DROP TABLE #EV_Tablas;
IF OBJECT_ID('tempdb..#EV_Relaciones') IS NOT NULL DROP TABLE #EV_Relaciones;

CREATE TABLE #EV_Relaciones (Padre int NOT NULL, Hijo int NOT NULL, Enlace nvarchar(max) NOT NULL);
INSERT #EV_Relaciones
SELECT fk.referenced_object_id, fk.parent_object_id,
    STUFF((SELECT N' AND c.' + QUOTENAME(cc.name) + N' = p.' + QUOTENAME(cp.name)
           FROM sys.foreign_key_columns fc
           JOIN sys.columns cc ON cc.object_id = fc.parent_object_id AND cc.column_id = fc.parent_column_id
           JOIN sys.columns cp ON cp.object_id = fc.referenced_object_id AND cp.column_id = fc.referenced_column_id
           WHERE fc.constraint_object_id = fk.object_id
           ORDER BY fc.constraint_column_id FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 5, N'')
FROM sys.foreign_keys fk;

-- Relaciones logicas verificadas en los scripts del repositorio. Tablas opcionales.
DECLARE @Manuales TABLE (Padre sysname, Hijo sysname, ColumnaPadre sysname, ColumnaHijo sysname, Filtro nvarchar(500));
INSERT @Manuales VALUES
('GTCLIENTESSERVICIOS','GTORDENES','sec','idVenta',NULL),
('GTCLIENTESSERVICIOS','GTANALISISTRAMITES','sec','idVenta',NULL),
('GTCLIENTESSERVICIOS','GTPAGOS','sec','idClienteServicio',NULL),
('GTCLIENTESSERVICIOS','GTPAGOSERVICIOS','sec','idServicio',NULL),
('GTCLIENTESSERVICIOS','GTFLUJOESTADO','sec','idServicioFlujo',NULL),
('GTCLIENTESSERVICIOS','GTSERVICIODEVREQ','sec','idClientesServicios',NULL),
('GTCLIENTESSERVICIOS','GTINICIAL','sec','idServicio',NULL),
('GTCLIENTESSERVICIOS','GTINICIALANIOSANTERIORES','sec','idServicio',NULL),
('GTCLIENTESSERVICIOS','VentaPaqueteFacturacion','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','VentasObservacionesHistorial','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','VentasDevueltasHistorial','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','FacturacionElectronicaGestion','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','FacturacionElectronicaGestionHistorial','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','FacturacionElectronicaFacturas','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','FirmaElectronicaRequisitosTipo','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','ClienteCorreoHistorial','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','EfactOperacion','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','Xperticia360Interaccion','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','Xperticia360InteraccionTarea','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','Xperticia360AlertaManual','sec','VentaId',NULL),
('GTCLIENTESSERVICIOS','CobranzaDocumento','sec','IdOrigen',N'c.OrigenDocumento = ''GTCLIENTESSERVICIOS'' AND c.IdCliente = p.idCliente'),
('CobranzaDocumento','CobranzaPromesaPago','IdDocumentoCartera','IdDocumentoCartera',NULL),
('CobranzaDocumento','CobranzaGestion','IdDocumentoCartera','IdDocumentoCartera',NULL),
('CobranzaDocumento','CobranzaAcuerdoPago','IdDocumentoCartera','IdDocumentoCartera',NULL),
('CobranzaDocumento','CobranzaRecordatorio','IdDocumentoCartera','IdDocumentoCartera',NULL),
('CobranzaDocumento','CobranzaPago','IdDocumentoCartera','IdDocumentoCartera',NULL),
('CobranzaAcuerdoPago','CobranzaAcuerdoPagoCuota','IdAcuerdo','IdAcuerdo',NULL),
('CobranzaPago','CobranzaComprobante','IdPago','IdPago',NULL),
('CobranzaPromesaPago','CobranzaPromesaPago','IdPromesa','IdPromesaAnterior',NULL);

IF EXISTS (SELECT 1 FROM @Manuales m
    WHERE OBJECT_ID(N'dbo.' + QUOTENAME(m.Hijo), 'U') IS NOT NULL
      AND OBJECT_ID(N'dbo.' + QUOTENAME(m.Padre), 'U') IS NOT NULL
      AND (COL_LENGTH(N'dbo.' + QUOTENAME(m.Hijo), m.ColumnaHijo) IS NULL
        OR COL_LENGTH(N'dbo.' + QUOTENAME(m.Padre), m.ColumnaPadre) IS NULL))
    THROW 51000, 'Una relacion manual no coincide con el esquema. Revisar @Manuales.', 1;

INSERT #EV_Relaciones
SELECT OBJECT_ID(N'dbo.' + QUOTENAME(m.Padre)), OBJECT_ID(N'dbo.' + QUOTENAME(m.Hijo)),
    N'c.' + QUOTENAME(m.ColumnaHijo) + N' = p.' + QUOTENAME(m.ColumnaPadre)
    + CASE WHEN m.Filtro IS NULL THEN N'' ELSE N' AND ' + m.Filtro END
FROM @Manuales m
WHERE OBJECT_ID(N'dbo.' + QUOTENAME(m.Padre), 'U') IS NOT NULL
  AND OBJECT_ID(N'dbo.' + QUOTENAME(m.Hijo), 'U') IS NOT NULL;

CREATE TABLE #EV_Tablas (Id int PRIMARY KEY, Nombre nvarchar(517), Columnas nvarchar(max),
    ColumnasC nvarchar(max), ClaveT nvarchar(max), ClaveP nvarchar(max), ClaveC nvarchar(max));
INSERT #EV_Tablas (Id) VALUES (@Raiz);
WHILE 1 = 1
BEGIN
    INSERT #EV_Tablas (Id)
    SELECT DISTINCT r.Hijo FROM #EV_Relaciones r
    JOIN #EV_Tablas p ON p.Id = r.Padre
    WHERE NOT EXISTS (SELECT 1 FROM #EV_Tablas t WHERE t.Id = r.Hijo);
    IF @@ROWCOUNT = 0 BREAK;
END;

-- No permitir que una dependencia arrastre el maestro de clientes.
IF EXISTS (SELECT 1 FROM #EV_Tablas WHERE Id = OBJECT_ID(N'dbo.CLIENTES'))
    THROW 51000, 'El grafo alcanza CLIENTES. Revisar relaciones antes de continuar.', 1;

UPDATE #EV_Tablas SET Nombre = QUOTENAME(OBJECT_SCHEMA_NAME(Id)) + N'.' + QUOTENAME(OBJECT_NAME(Id));
-- Se necesitan PK reales: no borrar por nombres heurísticos ni por filas ambiguas.
IF EXISTS (SELECT 1 FROM #EV_Tablas t WHERE NOT EXISTS
    (SELECT 1 FROM sys.indexes i WHERE i.object_id = t.Id AND i.is_primary_key = 1))
BEGIN
    SELECT Nombre AS TablaSinPK FROM #EV_Tablas t WHERE NOT EXISTS
        (SELECT 1 FROM sys.indexes i WHERE i.object_id = t.Id AND i.is_primary_key = 1);
    THROW 51000, 'Hay tablas dependientes sin PK. No se ha eliminado nada.', 1;
END;

UPDATE t SET Columnas = x.Columnas, ColumnasC = REPLACE(x.Columnas, N'[', N'c.['),
    ClaveT = x.ClaveT, ClaveP = REPLACE(x.ClaveT, N't.', N'p.'),
    ClaveC = REPLACE(x.ClaveT, N't.', N'c.')
FROM #EV_Tablas t
CROSS APPLY (SELECT
    STUFF((SELECT N',' + QUOTENAME(c.name)
           FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
           JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
           WHERE i.object_id=t.Id AND i.is_primary_key=1 AND ic.key_ordinal>0
           ORDER BY ic.key_ordinal FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'),1,1,N'') AS Columnas,
    STUFF((SELECT N' AND t.' + QUOTENAME(c.name) + N' = k.' + QUOTENAME(c.name)
           FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
           JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
           WHERE i.object_id=t.Id AND i.is_primary_key=1 AND ic.key_ordinal>0
           ORDER BY ic.key_ordinal FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'),1,5,N'') AS ClaveT) x;

DECLARE @Sql nvarchar(max) = N'DECLARE @N bigint, @Total bigint;
CREATE TABLE #Resumen (Tabla nvarchar(517), Filas bigint);
';
DECLARE @Id int, @Nombre nvarchar(517), @Cols nvarchar(max), @ColsC nvarchar(max),
    @Clave nvarchar(max), @Temp nvarchar(40), @Paso nvarchar(max) = N'',
    @Borrar nvarchar(max) = N'', @Desactivar nvarchar(max) = N'', @Restaurar nvarchar(max) = N'';

DECLARE tablas CURSOR LOCAL FAST_FORWARD FOR
    SELECT Id, Nombre, Columnas, ColumnasC, ClaveT FROM #EV_Tablas ORDER BY Id;
OPEN tablas;
FETCH NEXT FROM tablas INTO @Id, @Nombre, @Cols, @ColsC, @Clave;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Temp = N'#EV_K' + CONVERT(nvarchar(12), @Id);
    -- UNION impide heredar IDENTITY; un JOIN con una constante puede simplificarse.
    SET @Sql += N'SELECT TOP (0) ' + @ColsC + N' INTO ' + @Temp + N' FROM ' + @Nombre
        + N' c UNION ALL SELECT TOP (0) ' + @ColsC + N' FROM ' + @Nombre + N' c;
IF EXISTS (SELECT 1 FROM tempdb.sys.columns WHERE object_id = OBJECT_ID(N''tempdb..' + @Temp + N''') AND is_identity = 1)
    THROW 51000, ''La tabla temporal de claves conserva IDENTITY. Operacion cancelada.'', 1;
SELECT TOP (1) @N = 1 FROM ' + @Nombre + N' WITH (TABLOCKX, HOLDLOCK);
';
    SET @Borrar += N'DELETE t FROM ' + @Nombre + N' t JOIN ' + @Temp + N' k ON ' + @Clave + N';
IF @@ROWCOUNT <> (SELECT COUNT_BIG(*) FROM ' + @Temp + N') THROW 51000, ''El conteo eliminado no coincide.'', 1;
';
    SET @Paso += N'INSERT #Resumen SELECT N''' + REPLACE(@Nombre,'''','''''') + N''', COUNT_BIG(*) FROM ' + @Temp + N';
';
    FETCH NEXT FROM tablas INTO @Id, @Nombre, @Cols, @ColsC, @Clave;
END;
CLOSE tablas;
DEALLOCATE tablas;

SELECT @Sql += N'INSERT #EV_K' + CONVERT(nvarchar(12), Id) + N' (' + Columnas + N')
SELECT ' + Columnas + N' FROM ' + Nombre + N' WHERE idCliente = @ClienteId;
' FROM #EV_Tablas WHERE Id = @Raiz;

DECLARE @Expandir nvarchar(max) = N'';
SELECT @Expandir = (SELECT N'INSERT #EV_K' + CONVERT(nvarchar(12), h.Id) + N' (' + h.Columnas + N')
SELECT ' + h.ColumnasC + N' FROM ' + h.Nombre + N' c
WHERE EXISTS (SELECT 1 FROM ' + p.Nombre + N' p JOIN #EV_K' + CONVERT(nvarchar(12), p.Id)
    + N' k ON ' + p.ClaveP + N' WHERE ' + r.Enlace + N')
AND NOT EXISTS (SELECT 1 FROM #EV_K' + CONVERT(nvarchar(12), h.Id) + N' k WHERE ' + h.ClaveC + N');
SET @Total += @@ROWCOUNT;
'
FROM #EV_Relaciones r JOIN #EV_Tablas p ON p.Id=r.Padre JOIN #EV_Tablas h ON h.Id=r.Hijo
FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)');

SET @Sql += N'WHILE 1 = 1 BEGIN SET @Total = 0;
' + @Expandir + N'IF @Total = 0 BREAK; END;
' + @Paso + N'SELECT DB_NAME() AS BaseDatos, @ClienteId AS ClienteId, @Ejecutar AS Ejecutar;
SELECT Tabla, Filas FROM #Resumen WHERE Filas > 0 ORDER BY Tabla;
';
SELECT @Sql += N'IF EXISTS (SELECT 1 FROM ' + Nombre + N' t JOIN #EV_K' + CONVERT(nvarchar(12), Id)
    + N' k ON ' + ClaveT + N' WHERE t.idCliente IS NULL OR t.idCliente <> @ClienteId)
THROW 51000, ''Una relacion alcanza ventas de otro cliente. Operacion cancelada.'', 1;
SELECT t.* FROM ' + Nombre + N' t JOIN #EV_K' + CONVERT(nvarchar(12), Id) + N' k ON ' + ClaveT + N';
'
FROM #EV_Tablas WHERE Id=@Raiz;

DECLARE @Interruptores TABLE (Apagar nvarchar(max), Encender nvarchar(max));
INSERT @Interruptores
SELECT N'ALTER TABLE ' + t.Nombre + N' NOCHECK CONSTRAINT ' + QUOTENAME(f.name) + N';
', N'ALTER TABLE ' + t.Nombre
    + CASE WHEN f.is_not_trusted=0 THEN N' WITH CHECK CHECK' ELSE N' CHECK' END
    + N' CONSTRAINT ' + QUOTENAME(f.name) + N';
'
FROM sys.foreign_keys f JOIN #EV_Tablas t ON t.Id=f.parent_object_id
JOIN #EV_Tablas p ON p.Id=f.referenced_object_id WHERE f.is_disabled=0;

INSERT @Interruptores
SELECT N'DISABLE TRIGGER ' + QUOTENAME(OBJECT_SCHEMA_NAME(tr.object_id)) + N'.' + QUOTENAME(tr.name)
    + N' ON ' + t.Nombre + N';
', N'ENABLE TRIGGER ' + QUOTENAME(OBJECT_SCHEMA_NAME(tr.object_id)) + N'.' + QUOTENAME(tr.name)
    + N' ON ' + t.Nombre + N';
'
FROM sys.triggers tr JOIN #EV_Tablas t ON t.Id=tr.parent_id
WHERE tr.is_disabled=0 AND tr.parent_class=1;

SELECT @Desactivar = (SELECT Apagar AS [text()] FROM @Interruptores FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'),
    @Restaurar = (SELECT Encender AS [text()] FROM @Interruptores FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)');

SET @Sql += N'IF @Ejecutar = 1 BEGIN
' + @Desactivar + @Borrar + @Restaurar + N'END;
';

BEGIN TRY
    BEGIN TRANSACTION;
    EXEC sys.sp_executesql @Sql, N'@ClienteId int, @Ejecutar bit', @ClienteId, @Ejecutar;
    IF @Ejecutar = 1
    BEGIN
        COMMIT TRANSACTION;
        PRINT 'Eliminacion confirmada. FK y triggers restaurados a su estado anterior.';
    END
    ELSE
    BEGIN
        ROLLBACK TRANSACTION;
        PRINT 'Vista previa terminada. No se elimino ningun registro. Para eliminar: @Ejecutar = 1.';
    END;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

DROP TABLE #EV_Tablas;
DROP TABLE #EV_Relaciones;
