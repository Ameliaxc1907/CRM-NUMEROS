# Cliente 360 — Fase 03: autorización y auditoría base

Fecha: 16 de noviembre de 2026. Estado: **cerrada**.

Referencias: [contrato funcional](CLIENTE360_FASE_01_CONTRATO_FUNCIONAL.md), [modelo de fase 02](CLIENTE360_FASE_02_MODELO_DATOS.md), [evidencia de esta entrega](CLIENTE360_FASE_03_EVIDENCIA.json).

## 1. Alcance entregado

Se implementa y prueba la frontera de servidor de las nuevas conversaciones: consultar, registrar, corregir y leer cambios. Se reutiliza el catálogo documental existente y se integra la validación de sesión/contexto en su visor real. No se habilitan formularios nuevos, WebMethods, rutas o endpoints de escritura. La captura visual corresponde a fase 05 y la interfaz de correcciones/versiones a fase 08.

El servicio permite probar escrituras reales sobre el modelo de fase 02, sin recurrir a inserciones que eludan sus permisos o auditoría. Las nuevas pantallas deberán utilizar este servicio; no duplicar su SQL en el código de los botones. La gestión manual antigua y los eventos automáticos conservan su comportamiento y no se transforman retroactivamente en conversaciones nuevas.

## 2. Autorización aplicada

La revisión encontró acceso común a Cliente 360: `SidebarOrden.ObtenerMenus` incluye el menú para todos los perfiles y `CompletarCliente360` lo incorpora a la navegación; el buscador ofrece clientes activos. No existe una asignación de clientes por usuario para las notas de este módulo. Conforme a D01, **las notas se comparten entre usuarios internos activos sobre clientes activos**. No se inventan permisos por vendedor o área ni se conceden accesos a agendas/documentos ajenos.

| Operación | Comprobación en servidor |
|---|---|
| Cualquier llamada nueva | Sesión con `userName` y `userId` positivo; usuario existente y activo en SQL; cliente existente y activo. |
| Leer conversación / cambios | Coincidencia de `ClienteId` y `AtencionId` tanto en atención como en extensión. Un lector autorizado puede leer una nota de otro autor. |
| Registrar | Autor obtenido exclusivamente de la sesión validada; venta/contacto, si se seleccionan, pertenecen al cliente; contacto vigente. |
| Corregir / cerrar seguimiento | Autor original o administración real. Versión esperada y motivo obligatorio de hasta 1.000 caracteres. No modificar el propietario ni la identidad original. |
| Administración | `AccesoAdministrador.TipoUsuarioAdministrador` (tipo 1), comprobado contra `Usuario.tipoUsuario` actual. No se confía en `Session["tipouser"]`; perfiles 7 y 13 no adquieren esta facultad. |
| Reintentar operación | Misma identidad, actor, acción y contexto; una corrección también exige la misma atención y conservar la autorización actual. Una operación de otro usuario/cliente no revela su resultado. |
| Seleccionar responsable futuro | Responsable existente y activo, incluso de otra área, según D03. No crea una tarea. |
| Acceder a tarea existente | Creador, responsable o administración, además de sesión y cliente válidos. No concede acceso a toda Agenda. |
| Abrir documento | Sesión/contexto y consulta del repositorio original, igual que el listado. Solo origen e identificador; no se acepta una ruta del navegador. |

`Cliente360Autorizacion.Ejecutar` concentra conexión, transacción, sesión, usuario activo, cliente y errores SQL. Los servicios usan esa frontera común en lugar de abrir variantes de la misma política. Las comprobaciones de usuario/cliente y las lecturas vinculadas conservan sus bloqueos hasta finalizar la transacción; una revocación posterior se aplica a la siguiente operación. Las escrituras y su auditoría comparten conexión y transacción serializable.

Los límites de Agenda de esta fase verifican el acceso legítimo a la tarea y al responsable; todavía no existe una relación tarea–cliente–interacción. Las fases 09–10 deberán añadir y validar esa pertenencia al vincular, y controlar las rutas antiguas de escritura/eliminación. No hay una operación en esta fase que adjunte una tarea a un cliente sin esa relación. Las reglas específicas de alertas/preferencias se aplicarán cuando existan esas funciones.

## 3. Sesión, revocaciones y respuestas

- Sesión ausente/incompleta: rechazo antes de abrir SQL, sin sustituir el autor por 1 o cero. El handler documental devuelve HTTP 401 antes de interpretar el enlace.
- Usuario inactivo, cliente inactivo o administración retirada en SQL: rechazo aunque la sesión conserve los valores previos. Los cambios no se confirman.
- Nota inexistente, cliente alterado o acción sin permiso: mismo mensaje de disponibilidad/permiso, sin confirmar si existe un registro en otro contexto.
- Versión obsoleta: conflicto explícito, sin sobrescribir; la interfaz futura debe permitir recargar y revisar el contenido, sin reintentar sobre la versión nueva automáticamente.
- Error de SQL/auditoría: rollback y mensaje seguro. Se conserva su clasificación para que el visor devuelva HTTP 503, sin confundirlo con una denegación HTTP 403. La traza incluye únicamente el número de error, sin SQL, comentarios, instantáneas, rutas ni excepciones internas con contenido privado.
- El DTO de entrada no contiene autor, propietario, área, fecha de registro o rutas. Los límites de texto se verifican antes de parametrizar para evitar truncamiento silencioso. Los códigos se normalizan y las restricciones de SQL mantienen el catálogo permitido.

La integración futura del formulario deberá conservar el borrador visible ante estos rechazos, pedir autenticación cuando corresponda y volver a validar al guardar. Esta fase no añade persistencia de borradores ni presume que una sesión antigua mantiene un permiso revocado. Los controles HTTP/antifalsificación y el ciclo WebForms del nuevo formulario deben comprobarse al conectarlo en sus fases; no existe ahora un endpoint nuevo de escritura expuesto.

## 4. Auditoría y concurrencia

Se incorpora `dbo.Xperticia360InteraccionCambio`, con doce columnas:

| Campos | Finalidad |
|---|---|
| `Id`, `AtencionId` | Identidad del cambio y FK a la conversación estructurada. |
| `OperacionId` | Operación única, distinta de una deduplicación por texto. |
| `ActorId`, `FechaUtc` | Usuario real que ejecutó el cambio y sello UTC de SQL. El actor referencia al usuario original, sin cambiarlo por quien consulta. |
| `Accion`, `Motivo` | `ALTA` o `CORRECCION`; motivo obligatorio en correcciones. |
| `FormatoVersion` | Versión 1 del formato de instantánea. |
| `ValoresAntes`, `ValoresDespues` | JSON serializado por .NET; anterior nulo en alta, ambos obligatorios en corrección. Máximo 65.536 caracteres Unicode por instantánea. No requiere funciones JSON de SQL Server. |
| `VersionAnterior`, `VersionNueva` | Versiones binarias del agregado antes/después; la nueva se lee al concluir todas sus escrituras. |

Las instantáneas conservan los campos de la atención y su extensión, no los archivos ni las fichas actuales de terceros. Las fechas se serializan en formato ISO; los campos identificados como UTC conservan esa semántica, y `FechaAtencion` conserva su hora local de compatibilidad. Las versiones binarias se representan en Base64 dentro de la instantánea.

Las restricciones protegen identificadores, formato, contenido, acción, operación única y pareja atención/versión. Un trigger rechaza `UPDATE` y `DELETE` ordinarios del historial. No se afirma protección frente a una persona con facultad administrativa de alterar el esquema SQL.

**Alta:** insertar atención y extensión, leer la versión final y escribir la auditoría, todo antes de confirmar. Si falla la auditoría, desaparecen también atención y extensión. El área conserva la descripción vigente de `USUARIOTIPO` del perfil al registrar (hasta 120 caracteres); si no hay descripción vigente queda nula. No se presenta como una asignación independiente de departamento.

**Corrección:** leer y bloquear la conversación del contexto autorizado, comprobar autor/administración, actualizar la extensión con la versión esperada, actualizar el comentario/estado y registrar instantáneas y motivo. Se conservan autor, fecha original, propietario, fecha de registro y operación del alta. Al resolver un seguimiento y retirar su acuerdo, el servicio mantiene el acuerdo durante el cambio de estado y lo retira después, dentro de la misma transacción, respetando las dos validaciones de fase 02. Solo se audita el resultado completo confirmado.

**Reintento:** la identidad estable de operación se busca con bloqueos y una clave única. Una confirmación simultánea o repetida devuelve la conversación ya confirmada, sin volver a aplicar la acción ni generar otra auditoría. Puede devolver el estado actual si hubo correcciones posteriores; no significa que se aplicó de nuevo el contenido del reintento. La futura interfaz debe generar una operación nueva para una intención distinta.

El historial se consulta con la misma autorización de la nota y paginación SQL de 25 cambios por ID descendente. Este registro será la fuente de las versiones de fase 08; no se crea una segunda tabla que copie el original.

## 5. Referencias históricas y documentos

Se mantiene el contrato de fase 02: una venta/contacto reasignados posteriormente conservan su identificador histórico; no se exige volver a seleccionarlos para corregir el texto. Cambiar el vínculo sí vuelve a comprobar pertenencia y vigencia.

La lectura de esta fase devuelve los identificadores históricos, sin consultar proceso, servicio o nombre actual de un padre reasignado. La fase 06 deberá resolver y mostrar esos datos únicamente tras validar su propietario actual. Los documentos siempre vuelven a pasar por la consulta del repositorio original: una referencia histórica de la nota no autoriza abrir documentos del nuevo propietario.

El visor real `Cliente360Documento.ashx` usa la autorización compartida y el catálogo existente. Se mantienen el enlace protegido por usuario, validación de rutas, fuentes documentales y reglas de liquidaciones. No se añaden acciones para editar o borrar archivos. La comprobación del handler de esta fase es automática sobre HTTP 401 y llamadas de servidor; no se presenta como una prueba visual del navegador.

## 6. Scripts manuales y recuperación

| Archivo | Uso |
|---|---|
  | `db/20261116_004_cliente360_auditoria.sql` | Instalar después de verificar fase 02. Comprueba catálogos, estructura, restricciones y protección activa; transaccional y repetible. No rellena auditorías antiguas. |
| `db/20261116_005_cliente360_auditoria_verificar.sql` | Solo lectura: base seleccionada, columnas, restricciones, claves, trigger y recuentos por acción. |
| `db/20261116_006_cliente360_auditoria_revertir_vacio.sql` | Después de retirar el código nuevo, retira únicamente una auditoría vacía. Con datos rechaza la operación y conserva el historial. |

Errores SQL propios: `51630` faltan dependencias; `51631` instalación incompatible/incompleta; `51632` intento de modificar historial; `51633` reversión con datos. Se mantienen los errores estándar de integridad y se traducen en la frontera de aplicación.

Si hay auditoría, volver al código anterior conservando esquema y datos. Para retirar ambos esquemas vacíos, retirar primero fase 03 y después fase 02 por su dependencia FK. No deshabilitar protecciones ni borrar datos para forzar una reversión. Las migraciones no se ejecutan al abrir pantallas. **No se ha consultado ni modificado la base real.**

## 7. Verificación y cierre

Desde la raíz del proyecto, después de compilar Debug con Visual Studio Community 18 y LocalDB instalado:

```powershell
.\tests\Run-Cliente360SeguridadChecks.ps1
.\tests\Run-Cliente360DocumentosChecks.ps1 -ConModeloFase2
```

Los comprobadores crean y eliminan sus propias bases temporales, con datos ficticios y conexión exclusiva a LocalDB. No utilizan la conexión real del sitio para sus operaciones SQL.

| Criterio | Resultado |
|---|---|
| Autorización y auditoría | 78 comprobaciones aprobadas: dos clientes, autor/lector/administración, perfiles 7/13, inactivos, sesión incompleta, revocación, identificadores/URL alterados, tareas y documentos. |
| Atomicidad y original | Fallos reales inyectados en auditoría revierten alta y corrección, incluidos comentario y versión; motivo, actor y valores anteriores/posteriores conservados. |
| Reintentos/concurrencia | Una operación repetida o dos confirmaciones simultáneas producen una interacción y una auditoría. |
| Migración/recuperación | Dependencias ausentes, instalación parcial, protección deshabilitada, repetición vacía/con datos, reversión vacía y rechazo con auditoría comprobados. |
| Compatibilidad documental | Los 31 casos anteriores aprobados con el ensamblado de esta fase y el modelo de fase 02. |
| Compilación | Debug, `VisualStudioVersion=18.0`, `MvcBuildViews=true`: salida 0; advertencias en fuentes existentes sin modificar. |
| Revisión | Diff revisado; cambios previos de fase 02 conservados, sin cambios en sus scripts, modelo o comprobadores. |
| Interfaz nueva | No habilitada. Diseño visual de fase 04 pendiente; captura y correcciones visuales en sus fases correspondientes. |

La fase 03 se cierra por el comportamiento comprobado de servidor. La fase 04 no se inicia en esta entrega.
