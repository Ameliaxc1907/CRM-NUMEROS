# Cliente 360 — Fase 02: modelo de datos y compatibilidad

Fecha: 16 de noviembre de 2026. Estado: **cerrada**.

Contrato: [fase 01](CLIENTE360_FASE_01_CONTRATO_FUNCIONAL.md). Alcance: preparar y probar el modelo en LocalDB temporal. No aplicar cambios a la base real, habilitar capturas nuevas ni iniciar la fase 03.

## 1. Decisión de estructura

Se conserva `Xperticia360Atencion` como fuente del texto, estado, autor, fecha original y adjunto existente. Una extensión **uno a uno**, `Xperticia360Interaccion`, añade únicamente el contexto estructurado de las nuevas conversaciones manuales. Su clave primaria es también la clave foránea de la atención.

Esto evita copiar el historial o reinterpretar comentarios antiguos. Los escritores actuales usan listas de columnas explícitas y no necesitan cambios. No se modifica el modelo EF generado, las pantallas, rutas, configuración, permisos ni el contenido de las tablas existentes.

La presencia de la extensión identifica una conversación estructurada; requiere `TipoAtencion = N'Interacción'` en el registro base. Una atención antigua sin extensión conserva su tipo original y no se transforma en conversación. Las actividades automáticas y los eventos documentales conservan sus fuentes y no reciben una extensión manual artificial.

## 2. Modelo físico de esta entrega

| Dato | Ubicación / tipo | Regla |
|---|---|---|
| Identidad | `AtencionId int` | PK y FK a `Xperticia360Atencion.Id`; una extensión por atención. |
| Propietario histórico | `ClienteId int` | FK a `CLIENTES.codCliente`, positivo, igual al cliente del registro base e inmutable. |
| Venta | `VentaId int NULL` | Positiva si existe; al vincular debe pertenecer al cliente. |
| Contacto | `ContactoId int NULL` | Positivo si existe; al vincular debe estar vigente y pertenecer al cliente. |
| Canal | `Canal varchar(20)` | `WHATSAPP`, `LLAMADA`, `REUNION`, `CORREO`, `VISITA`, `OTRO`. |
| Otro canal | `CanalOtro nvarchar(100) NULL` | Obligatorio y con texto para `OTRO`; nulo en los demás canales. |
| Motivo | `Motivo varchar(40)` | `SEGUIMIENTO_GENERAL`, `COBRANZA`, `SERVICIO_TRAMITE`, `CONSULTA_SOPORTE`, `ENTREGA_INFORMACION`, `DOCUMENTOS`, `RECLAMO`, `OTRO`. |
| Otro motivo | `MotivoOtro nvarchar(200) NULL` | Obligatorio y con texto para `OTRO`; nulo en los demás motivos. |
| Título | `Titulo nvarchar(120)` | Obligatorio, con texto. |
| Resumen | Base: `Comentario nvarchar(2000)` | Único texto principal; obligatorio para la nueva conversación. |
| Resultado / acuerdo | `Acuerdos nvarchar(1000) NULL` | Con texto cuando se informa; obligatorio en `EN_SEGUIMIENTO`. |
| Seguimiento | Base: `Estado` | `EN_SEGUIMIENTO` o `RESUELTO`; independiente de venta y tarea. |
| Autor | Base: `UsuarioId` | Activo al registrar, positivo e inmutable. No se usa el usuario automático cero. |
| Fecha original | Base: `FechaAtencion` | Inmutable en conversaciones estructuradas; adaptación de la captura para lectores antiguos. |
| Fecha de conversación | `FechaConversacionUtc datetimeoffset(3)` | Desplazamiento UTC cero; no posterior al registro. |
| Fecha de registro | `FechaRegistroUtc datetime2(3)` | UTC, predeterminada por SQL con `SYSUTCDATETIME()`, inmutable, no futura. |
| Área de registro | `AreaRegistro nvarchar(120) NULL` | Descripción histórica derivada del área real del autor; nulo si falta. No es otra asignación de área. |
| Identidad de operación | `OperacionId uniqueidentifier` | Obligatoria, única e inmutable. Un reintento no puede insertar otra interacción. |
| Concurrencia | `Version rowversion` | Cambia al modificar la extensión o el contenido base. No representa una fecha. |

No se almacenan proceso, servicio o línea de servicio repetidos: se derivan de la venta autorizada. `VentaId IS NULL` significa conversación general. La futura interfaz debe exigir venta cuando el usuario elija explícitamente ese alcance; no se añade otra bandera que pueda contradecir el identificador.

La estructura tiene quince columnas, seis restricciones `CHECK`, dos FK, una PK, una clave única de operación, un valor predeterminado de fecha y dos triggers. Las validaciones de campos individuales pertenecen a `CHECK`; los triggers comprueban coherencia entre tablas e inmutabilidad.

## 3. Vínculos históricos y cambios de propietario

`GTCLIENTESSERVICIOS.idCliente` puede cambiar por operaciones existentes. Los contactos pueden desactivarse o desaparecer durante una importación. Por eso venta y contacto se conservan como **referencias históricas validadas al vincular**, sin FK que impida su reasignación o eliminación física.

El trigger comprueba, en conjunto para todas las filas, la existencia y pertenencia al insertar o cambiar cada vínculo. Un padre que se reasigna después no cambia el propietario de la conversación y no impide corregir su texto. No se vuelve a validar un vínculo histórico sin cambios como si fuera una selección nueva.

Esta decisión impone un contrato a las fases 03, 05 y 06: antes de mostrar datos actuales de una venta o contacto, volver a comprobar existencia, cliente y permiso. Si ya no corresponde, mostrar el identificador como referencia histórica no disponible, sin revelar nombre, proceso, servicio o ficha del nuevo propietario. No basta con hacer un `JOIN` por identificador. Esta fase prueba la conservación de identificadores; todavía no crea ese lector.

El cliente propietario y la atención sí tienen FK: no se permite eliminar una conversación estructurada, retirar su extensión ni borrar físicamente su cliente. Con la extensión vacía no se añaden restricciones a los clientes existentes. Con nuevas conversaciones, la importación destructiva de `adminUsers.CargaClientes.cs` encontrará este límite y no deberá ejecutarse como mecanismo de sustitución de clientes. Su vaciado actual comparte una transacción y efectúa rollback ante un error; la prueba aislada verifica que este rechazo también restaura ventas/contactos borrados antes del cliente. Antes de habilitar la captura en fase 05 debe comprobarse ese recorrido y comunicar el límite conservando identidades/historial; no se deshabilitarán las FK para permitirlo. La fase 02 no modifica ese importador ni su comportamiento actual sin interacciones nuevas.

## 4. Fechas y escritura del agregado

- Las fechas nuevas son instantes UTC explícitos. Presentarlas en `America/Guayaquil`; en .NET Framework/Windows, usar la zona del sistema equivalente, `SA Pacific Standard Time`, sin cambiar la configuración global del proceso.
- La captura futura obtendrá el instante del servidor y la identidad de la sesión. Escribirá `FechaAtencion` con la hora de presentación de Ecuador para los lectores antiguos y `FechaRegistroUtc` con el instante UTC correspondiente. No confiará en una fecha o autor enviados por el navegador.
- `FechaConversacionUtc` conserva cuándo ocurrió la comunicación, incluso si se registra después. No se permite una conversación futura.
- No se convierten ni actualizan las fechas históricas cuya zona no está documentada.

**Alta:** autorizar y validar; iniciar una transacción; insertar la atención base con columnas explícitas; obtener su identidad; insertar la extensión con la misma identidad y operación; incorporar la auditoría obligatoria que habilite la fase 03; confirmar. Un fallo revierte todo, incluida la atención. Nunca dejar primero una atención confirmada y después intentar la extensión en otra transacción.

**Reintento:** mantener el mismo `OperacionId`. La clave única es la última protección frente a concurrencia; la fase de escritura debe resolver el duplicado consultando la operación autorizada y devolviendo el resultado ya confirmado. Un duplicado no es autorización para devolver información de otro cliente. Dos conversaciones distintas con el mismo texto son válidas si tienen operaciones distintas.

**Corrección futura:** autorizar autor/administración, exigir motivo y versión esperada; actualizar primero la extensión usando `WHERE AtencionId=@id AND Version=@esperada`; exigir una fila afectada; modificar después el contenido base; registrar la corrección y su original en la misma transacción; leer la versión final antes de confirmar. La modificación base también incrementa la versión a través del trigger. No devolver como definitiva la versión obtenida antes de esa segunda modificación. Cero filas significa conflicto, no un guardado correcto.

La base impide reemplazar cliente, autor, tipo, fecha original, operación y fecha de registro de la conversación nueva. Los registros antiguos sin extensión conservan sus contratos anteriores. Una baja posterior del autor no borra su identidad ni impide que administración efectúe una corrección autorizada.

Estas restricciones de integridad **no implementan permisos ni guardan versiones de contenido**. La aplicación aún no utiliza el modelo nuevo. Las fases 03 y 08 deben completar autorización y auditoría antes de exponer escrituras o correcciones; `rowversion` por sí sola no conserva el original.

## 5. Relaciones del alcance completo

Se definen aquí sus contratos; las estructuras específicas se crearán y probarán en la fase que las necesite, conforme al plan. No se crean tablas vacías de funcionalidades todavía no implementadas.

| Relación / dato | Identidad y fuente | Integridad y fase responsable |
|---|---|---|
| Interacción → documento | `AtencionId` + origen permitido + identificador del registro documental. El archivo y metadatos permanecen en el repositorio original. | Par de referencia único por interacción. Validar cliente, venta cuando exista y autorización tanto al vincular como al abrir. Un archivo adjunto antiguo mantiene su identidad actual; no se copia. Fase 07. |
| Interacción → tarea | Relación por `AtencionId` y `Tarea.tar_secuencial`; operación de creación/vinculación única. | `Tarea` conserva estado, creador (`usu_secuencial`), responsable (`usu_asignado`), inicio, fin y alertas. No copiarlos a otra tabla. Validar responsable activo y contexto en servidor. Las fases 09–10 deben proteger el vínculo frente al borrado físico de `Archivo.aspx` antes de habilitarlo. |
| Preferencia → cliente/contacto | Identidad propia, cliente obligatorio, contacto opcional verificado. | Contenido duradero separado de acuerdos; vigencia, confirmación y cambios auditados. Fase 11. |
| Alerta → contexto/origen | Identidad propia, cliente, contexto opcional y referencia al origen. | Prioridad, responsable, resolución y fechas propias; no sustituye a una tarea. La clave de deduplicación automática incluye regla, origen y condición vigente. Fases 12–13. |
| Comunicación externa → línea de tiempo | Origen tipado + clave real de `GTCrmInteracciones` o `ServicioClienteInteracciones`. | Un evento por identidad original, sin copiar mensajes a atenciones. Usar relaciones reales, no buscar coincidencias de texto. Fase 16. |
| Cambio auditable → interacción | Identidad del cambio, atención, operación única, actor, instante UTC, acción y motivo. | Registro de solo adición, en la misma transacción que la acción. Instantáneas anterior/posterior suficientes para reconstruir texto y campos estructurados; versión de formato y control de concurrencia. Alta sin anterior; corrección con ambos y motivo obligatorio. Fase 03 prepara el soporte; fase 08 completa y muestra las correcciones. |

El registro de cambios será la fuente del historial de versiones; no se mantendrán dos copias independientes del original. Los valores anteriores/posteriores se serializarán en la aplicación con un formato versionado; no se introduce una dependencia de funciones JSON de SQL Server. Archivos: solo referencias verificables, nunca contenido binario duplicado en el registro de auditoría.

Cada operación que amplíe relaciones debe ser atómica, identificable y autorizada en el servidor. La relación con tareas puede admitir varias tareas por conversación; una misma pareja no debe duplicarse. No alterar `tar_descripcion`: en `Principal.aspx.cs` se usa como prioridad. Las restricciones futuras a eliminación de tareas requieren comprobar los tres consumidores: `gtToDo.aspx`, `Principal.aspx` y `Archivo.aspx`.

## 6. Migración y recuperación

| Archivo | Función |
|---|---|
| `db/20261116_001_cliente360_interacciones.sql` | Instalación transaccional y repetible. Comprueba dependencias, forma de columnas, restricciones activas/verificadas y validaciones instaladas. Rechaza instalaciones parciales con errores controlados. No rellena ni modifica datos históricos. |
| `db/20261116_002_cliente360_interacciones_verificar.sql` | Solo lectura: base seleccionada, presencia del modelo, columnas, restricciones, claves, triggers y cantidad de interacciones. `PRESENTE` no significa que la interfaz o los permisos nuevos estén implementados. |
| `db/20261116_003_cliente360_interacciones_revertir_vacio.sql` | Retira exclusivamente una extensión vacía y sus triggers. Bloquea la tabla durante la comprobación para impedir una inserción entre la lectura y la retirada. Con datos falla y conserva todo. |

Aplicación futura manual: seleccionar expresamente la base y entorno autorizados, revisar/resguardar la información, comprobar dependencias con el script de solo lectura y catálogos existentes, ejecutar la instalación y repetir la comprobación. No incluirla en `Page_Load`, inicializadores, conexiones de aplicación ni scripts automáticos de arranque.

Errores propios: `51620` dependencias ausentes; `51621` instalación incompatible/incompleta; `51622` vínculo inválido; `51623` identidad protegida; `51624` conversación incoherente; `51626` reversión que perdería datos. SQL conserva sus errores de unicidad/FK/CHECK. Las fases de interfaz deben traducirlos sin exponer SQL ni contenido privado.

Recuperación con datos nuevos: volver a la aplicación anterior conservando la extensión y los datos. No borrar interacciones para poder ejecutar la reversión vacía. La aplicación anterior sigue leyendo y escribiendo las atenciones sin extensión. Tampoco se alteran las tablas o datos de tareas/documentos al revertir esta fase.

## 7. Comprobación reproducible

Desde la raíz del proyecto, en PowerShell con SQL Server LocalDB instalado:

```powershell
.\tests\Run-Cliente360ModeloChecks.ps1
.\tests\Run-Cliente360DocumentosChecks.ps1 -ConModeloFase2
```

El segundo comando requiere el proyecto compilado en `bin` y Visual Studio Community 18, igual que el comprobador documental existente. El primer comando solo utiliza `System.Data.SqlClient` y LocalDB. Ambos crean bases exclusivas y temporales, usan datos ficticios y las eliminan al terminar. No leen la conexión de la base real para ejecutar SQL ni aceptan una conexión remota.

La suite del modelo cubre esquema anterior, dependencias ausentes, migración repetida vacía/con datos, instalación incompleta, restricciones deshabilitadas, reversión vacía y rechazo con datos, conservación exacta del historial, escritores antiguos, unicidad, rollback atómico, catálogos, fechas UTC, vínculos entre clientes, inmutabilidad, concurrencia, lotes de varias filas y referencias históricas tras cambios de propietario.

La compatibilidad con agenda se verifica sobre una tabla ficticia con los nombres/campos del modelo actual: conserva los valores originales y permite actualizar responsable, fecha y estado sin cambiar la prioridad. No equivale a una prueba de interacción visual ni del ciclo completo de tareas, que corresponde a fases 09–10.

La suite documental ejecuta los 31 casos existentes con el nuevo modelo instalado: doce orígenes, 43 registros iniciales, paginación 25/18, pertenencia al cliente, permisos existentes, enlaces protegidos, previsualización, originales 104, idempotencia y reversión de un lote de archivos inválido.

## 8. Cierre

| Criterio | Resultado comprobado |
|---|---|
| Modelo mínimo documentado | Extensión 1:1, sin otra copia del historial, documentos o tareas. |
| Relaciones del alcance completo | Definidas en sección 5; cada ampliación física queda en su fase responsable. |
| Migración y recuperación | 78 comprobaciones del modelo aprobadas en LocalDB temporal, incluida repetición y reversión sin pérdida de información. |
| Compatibilidad documental | 31 comprobaciones existentes aprobadas con el modelo instalado y el ensamblado compilado en esta fase. |
| Compatibilidad de agenda | Datos conservados y actualización SQL de los campos actuales comprobada; sin prueba visual del ciclo de tareas. |
| Compilación | Debug, `VisualStudioVersion=18.0`, `MvcBuildViews=true`: salida 0. Advertencias existentes en fuentes sin modificar. |
| Alcance de fuentes | Las 23 fuentes de aplicación/esquema previo del manifiesto de fase 01 mantienen su hash; solo cambian los dos comprobadores documentales para admitir la variante con migración. |
| Base real | No consultada ni modificada; scripts preparados para revisión y pruebas aisladas. |
| Fases siguientes | No iniciadas. |

Evidencia reproducible y huellas de los entregables: [CLIENTE360_FASE_02_EVIDENCIA.json](CLIENTE360_FASE_02_EVIDENCIA.json). No hay cambios visuales que comprobar en esta fase; el diseño visual corresponde a fase 04. La fase 03 permanece pendiente hasta que el usuario indique continuar.
