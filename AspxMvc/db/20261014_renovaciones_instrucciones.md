# Renovaciones: instalación manual de Consultar y Gestionar

No se ha ejecutado SQL. Aplicar primero en la base local de pruebas y respaldar la base antes de ejecutar los scripts.

## Orden de ejecución

Seleccionar la misma base que utiliza el CRM y ejecutar cada archivo completo, uno por uno. No requieren modo SQLCMD. Si uno devuelve un error, detenerse y corregirlo antes de continuar.

1. `20261014_001_renovaciones.sql`: crea las tablas base, incluida `dbo.SC_Renovacion`. Es el requisito del 004; no basta con tener el menú creado.
2. `20261014_002_menu_renovaciones.sql`: registra el padre RENOVACIONES y los primeros permisos.
3. `20261014_003_submenus_renovaciones.sql`: completa las categorías cuyos permisos conservará el 005.
4. `20261014_004_seleccion_renovaciones.sql`: crea la selección persistente por usuario y su clave foránea a `dbo.SC_Renovacion(Id)`. Los borradores, fechas y responsables siguen en las tablas existentes.
5. `20261014_005_menu_renovaciones_consulta_gestion.sql`: conserva el padre RENOVACIONES, agrega CONSULTAR y GESTIONAR, respalda los registros afectados y retira las seis rutas anteriores de la navegación cambiando su tipo a RENOLD.

Si 001, 002 y 003 ya se aplicaron correctamente en esa base, comenzar por 004. Después de aplicar 005, **no volver a ejecutar 002/003**, porque son los menús de la estructura anterior. El archivo `20261014_005_menu_renovaciones_revertir.sql` NO forma parte de la instalación.

Volver a iniciar sesión para refrescar el menú. Aplicar primero en local y repetir este orden en la nube una vez validado; la aplicación utiliza su conexión existente.

## Error de clave foránea del 004

`SC_RenovacionSeleccion` depende de `dbo.SC_Renovacion`, creada por 001. El 004 actualizado comprueba esa tabla antes de compilar la creación de la clave foránea y muestra el nombre de la base si falta. Conserva la relación y la validación de integridad; no crea selecciones huérfanas.

La siguiente consulta es solo de diagnóstico, para ejecutarla manualmente en la misma ventana:

```sql
SELECT DB_NAME() AS BaseActual,
       OBJECT_ID('dbo.SC_RenovacionSerie','U') AS TablaSerie,
       OBJECT_ID('dbo.SC_Renovacion','U') AS TablaRenovacion,
       OBJECT_ID('dbo.SC_RenovacionHistorial','U') AS TablaHistorial,
       OBJECT_ID('dbo.SC_RenovacionControl','U') AS TablaControl,
       OBJECT_ID('dbo.SC_RenovacionSeleccion','U') AS TablaSeleccion;
```

Si `TablaRenovacion` es NULL, aplicar 001 en esa base y después repetir 004. No eliminar tablas existentes. Si no es NULL y únicamente persiste un aviso en la lista del editor, actualizar la conexión o la caché de IntelliSense y revisar el resultado de ejecución en Mensajes. El 004 actualizado difiere la compilación de las referencias entre archivos para evitar ese aviso anticipado.

004, 005 y la reversión incluyen TRY/CATCH con rollback ante errores durante su transacción. Si encuentran una transacción anterior abierta o respaldos con estructura incompatible, se detienen antes de cambiar datos. No ejecutar la reversión para intentar reparar una instalación incompleta.

## Permisos y dependencias

`MENU.padre` y `padreArbol` enlazan los hijos con RENOVACIONES. `MENUACCESO.mac_idmenu/mac_idUser` concede acceso por usuario; cuando existen asignaciones personales, estas prevalecen sobre `PERFILES.idMenu/idPerfil`. Se mantiene esta prioridad y la excepción de administrador ya existente.

Los dos accesos nuevos heredan exclusivamente asignaciones del padre y de sus seis hijos anteriores. Los registros anteriores y sus permisos se conservan como ámbito de servicios: tener CONSULTAR o GESTIONAR no concede acceso a categorías antes no autorizadas. No se modifican asignaciones de otros menús.

El script identifica el padre por su ruta exacta `GestionTributaria/Renovaciones.aspx` y tipo EXPERTICIA; identifica los hijos por ese padre y las seis rutas de categoría exactas. No supone IDs fijos. Si encuentra padres o rutas duplicadas, aborta la transacción.

## Verificación manual

Cada script termina con consultas de comprobación. Revisar los IDs resultantes de MENU y las asignaciones de MENUACCESO/PERFILES para los dos hijos activos. La consulta de rutas duplicadas debe devolver cero filas.

```sql
-- Solo lectura: selección guardada, sin recuperar credenciales ni JSON de clientes.
SELECT UsuarioId,RenovacionId,Seleccionada,FechaModificacion
FROM dbo.SC_RenovacionSeleccion ORDER BY UsuarioId,RenovacionId;
SELECT MenuId,TipoAnterior,Nuevo,PadreAnterior,ArbolAnterior
FROM dbo.SC_RenovacionMenuCambio ORDER BY MenuId;
SELECT MenuId,Origen,ActorId FROM dbo.SC_RenovacionMenuPermiso ORDER BY MenuId,Origen,ActorId;
```

Probar con un usuario de acceso personal y otro de perfil: Consultar debe mostrar solo historial; Gestionar debe conservar selección tras recarga, filtros, paginación y reapertura. Guardar un formulario incompleto sin aceptación, reabrirlo y comprobar sus datos. Seleccionar una renovación aceptada y otra incompleta: la revisión debe indicar el motivo de la segunda; confirmar debe generar solo la primera. Verificar que la no seleccionada y la venta original permanecen iguales. Repetir para venta normal y ambas devoluciones; comprobar inactivación, historial y alerta del mes.

## Reversión manual opcional

`20261014_005_menu_renovaciones_revertir.sql` no es un paso de instalación. Revisar antes el respaldo y las asignaciones añadidas: restaura los campos anteriores del menú y retira solo los permisos que agregó 005; los nuevos menús quedan inactivos, conservando sus IDs. Coordinar con la restauración de la versión anterior de la aplicación para volver a mostrar los seis submenús.

No borrar `SC_RenovacionSeleccion`: conservarla permite revertir la aplicación sin perder selecciones. No se borran ventas, clientes, borradores ni historial. Tras una reversión no reutilizar los respaldos como una nueva migración si hubo cambios administrativos posteriores; revisarlos primero.
