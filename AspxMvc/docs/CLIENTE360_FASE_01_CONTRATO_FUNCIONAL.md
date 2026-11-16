# Cliente 360 — Fase 01: inventario y contrato funcional

Fecha de ejecución: 16 de noviembre de 2026.

Estado: **Cerrada**. Entrega documental; no implementa pantallas ni estructuras de fases posteriores.

Base: revisión `3376652`, rama `master`, repositorio limpio al comenzar. La evidencia reproducible y las huellas de las fuentes están en `CLIENTE360_FASE_01_EVIDENCIA.json`.

## 1. Resultado y límites de esta fase

Quedan definidos el inventario, la propiedad de cada dato, las decisiones de acceso, los campos funcionales, los estados, los límites, los recorridos y los escenarios de aceptación.

Se revisaron fuentes, entidades y scripts versionados. Se comprobó la compilación y se ejecutaron las pruebas documentales existentes exclusivamente en LocalDB temporal. No se consultó una base real para determinar usuarios, clientes, permisos desplegados o columnas instaladas.

Este contrato define comportamiento. La fase 02 decidirá su representación física mínima y sus migraciones; la fase 03 implementará los controles de acceso. Las funcionalidades futuras que se enumeran aquí todavía no se presentan como implementadas.

Se preservan los flujos de ventas, devoluciones, análisis, cobranza y liquidaciones. La carta de autorización se consume como documento existente; su generación no se rediseña. La parte contable sigue fuera del alcance.

## 2. Decisiones confirmadas por el usuario

| ID | Decisión confirmada el 16/11/2026 | Consecuencia |
|---|---|---|
| D01 | Las nuevas notas son compartidas entre quienes ya tienen acceso a Cliente 360. | No introducir notas privadas o restricciones por área en esta implementación. No conceder acceso nuevo al módulo. |
| D02 | Una interacción manual puede corregirla su autor y administración; se conserva el original, motivo, autor y fecha de corrección. | Otro lector no puede modificar el contenido original. Las correcciones son versiones auditables. |
| D03 | Cualquier usuario con acceso a Cliente 360 puede asignar una tarea a un responsable activo. | La selección admite responsables activos de otras áreas. El permiso para asignar no permite consultar o modificar cualquier tarea ajena. |

Administración se identificará mediante la autorización central existente `Clases.AccesoAdministrador`, que reconoce al administrador de tipo 1. Para una mutación se comprobará además el usuario activo en el servidor. No se equiparan automáticamente los perfiles 7 o 13 con administración por aparecer en otras reglas documentales o de áreas.

Los permisos actuales de cada documento se conservan. Leer una nota compartida no habilita a abrir todos los archivos mencionados en ella.

No quedan preguntas de negocio indispensables pendientes de respuesta para iniciar la fase 02. Las reglas operativas conservadoras del resto del contrato se establecen para concretar las tres decisiones confirmadas y los requisitos ya solicitados.

## 3. Inventario de pantallas, servicios y fuentes

| Elemento | Fuente principal | Situación comprobada / responsabilidad |
|---|---|---|
| Ficha y navegación | `GestionTributaria/Xperticia360.aspx` | Resumen, datos generales, cotizaciones, servicios, pagos, gestiones y documentos. Conservar navegación y contexto del cliente. |
| Gestiones manuales | `GestionTributaria/Xperticia360.aspx.cs` | Guarda en `Xperticia360Atencion`; actualmente mezcla canal y motivo y admite un adjunto. |
| Historial de gestiones | `ObtenerAtenciones` y `CargarAtenciones`, en el mismo código | Filtro por tipo; dos consultas de historial por carga, sin paginación SQL. Después limita a cuatro los eventos del resumen. |
| Actividad automática | `Cliente360ActividadService.cs`, `.Entidades.cs` y `.SqlLegacy.cs` | Registra hitos de módulos; mantener sus orígenes y evitar contarlos todos como atención humana. |
| Integración con EF | `Datos/ClienteNombreNormalization.cs` | Intercepta guardados para registrar actividad. Es un punto compartido que no debe duplicarse con otra bitácora. |
| Documentos | `Cliente360DocumentosService.cs` | Consulta un catálogo de doce fuentes, con paginación de 25, proceso y servicio derivados de la venta. |
| Visor | `Cliente360Documento.ashx.cs` | Lectura por enlace protegido y usuario; revalida pertenencia. Conservar ausencia de edición y eliminación. |
| Originales 104 | `ArrastreIvaFuentesDocumentales.cs` y `AnalisisArrastre.aspx.cs` | Conserva los nuevos originales confirmados, con huella y referencia de venta en la atención documental. |
| Autorización firmada | `AutorizacionNegociacionFirmadaService.cs` | El vínculo histórico con venta se registra en el comentario mediante un formato conocido. Consumirlo sin modificar su generación. |
| Agenda | `GestionTributaria/gtToDo.aspx` y su código | Lee y modifica `Tarea`; tiene estados y responsables. Será un punto de integración. |
| Tareas de inicio | `Principal.aspx.cs` | Otra interfaz sobre `Tarea`; usa `tar_descripcion` para prioridad. Debe incluirse en la compatibilidad. |
| Agenda antigua | `GestionTributaria/Archivo.aspx.cs` | Otra ruta de escritura sobre `Tarea`; contiene borrado físico. Su alcance deberá quedar controlado para tareas vinculadas. |
| Indicadores de tareas | `Controllers/HomeController.cs` | Consume la misma tabla; la consulta revisada excluye estados finalizados, pero no `Eliminado`. Revisar al integrar métricas. |
| Tareas de procesos | `OrdenesDevolucionesService.cs` y `SaldoFavorRentaService.cs` | También crean tareas o actualizan sus indicadores de alerta. Preservar su origen y sus reglas al integrar el nuevo recorrido. |
| Pendientes de Comercial | `Site1.Master.cs`, `ConfigurarPendientesComercial` | Navega a `InicioCoordinador.aspx`; no es la agenda de tareas del compromiso con el cliente. |
| Comunicaciones comerciales | `CrmComunicaciones.cs`, `GTCrmInteracciones`, `ComercialOportunidad` | La interacción remite a una oportunidad; el cliente se obtiene de ella. La venta solo se atribuye si existe un vínculo comprobable. |
| Comunicaciones de servicio | `CrmComunicaciones.cs`, `ServicioClienteInteracciones`, `ServicioClienteSeguimiento` | Mismo criterio: preservar identificador y módulo de origen, no copiar mensajes a otra tabla. |
| Clientes y contactos | `Datos/CLIENTES.cs`, `Datos/GTCONTACTOS.cs` | `GTCONTACTOS.sec` e `idCliente` permiten comprobar pertenencia; su estado permite ofrecer contactos vigentes. |
| Venta, proceso y servicio | `GTCLIENTESSERVICIOS`, `GTSERVICIOS`, `GTSERVICIOSLINEA` | La venta pertenece a un cliente; proceso y servicio se leen de esa relación. La línea del servicio ya tiene catálogo. |
| Usuarios y áreas | `Usuario`, `USUARIOTIPO`, `Administrativo_FichaPersonal` | Usuario activo y tipo son verificables. El área personal y el tipo de usuario no se confundirán con la línea del servicio. |
| Administración | `Clases/AccesoAdministrador.cs` | Fuente de la condición de administrador para corregir notas ajenas. |
| Esquema histórico | `db/20260805_001_xperticia360_atenciones.sql`, `db/20260805_002_xperticia360_estado.sql` | Cliente, autor, fecha, tipo, estado, comentario de 2.000 caracteres y metadatos de un adjunto. No contiene una relación general estructurada con venta o tarea. |

### Documentos incluidos en el catálogo actual

1. Adjuntos de gestiones de Cliente 360, incluida la autorización y los nuevos originales 104.
2. Expedientes de devoluciones.
3. Evidencias de gestiones de devolución.
4. Contratos firmados.
5. Comprobantes de cobranza.
6. Respaldos de validación de pagos.
7. Adjuntos de comunicaciones comerciales.
8. Adjuntos de Servicio al Cliente.
9. Documentos de liquidación, sujetos a su autorización original.
10. Evidencias de servicios electrónicos.
11. PDF de requisitos de paquete de facturación, sin incluir claves o archivos de firma.
12. Entregables conservados del análisis de arrastre.

Que un documento pertenezca al cliente no significa que tenga una venta relacionada. Un vínculo ausente se mostrará como tal; no se completará con la última venta del cliente.

## 4. Flujos de lectura y escritura

### Situación actual

- Gestión manual: selección de cliente → validación de tipo y comentario → guardado de archivo si existe → inserción de atención → recarga del cliente.
- Actividad automática: guardado de entidad o comando conocido → resolución del cliente → evento automático. Algunas rutas usan registro de mejor esfuerzo; no asumir que constituyen la auditoría transaccional obligatoria de una corrección nueva.
- Documentos: fuente original → relación de cliente/venta → catálogo paginado → enlace por usuario → nueva comprobación al abrir → lectura.
- Tareas: varias interfaces escriben en `Tarea`. El estado leído debe seguir siendo el de esa tabla.
- CRM: correo o WhatsApp registrado por el módulo existente → interacción de origen → oportunidad/seguimiento → cliente.

### Contrato de la nueva función

```mermaid
flowchart LR
    C[Cliente] --> I[Interacción]
    V[Venta del mismo cliente] --> I
    I --> D[Referencias a documentos]
    I --> T[Tarea existente o nueva en Agenda]
    I --> A[Alerta vinculada]
    T --> H[Seguimiento e historial]
    A --> H
```

La relación con venta es opcional para asuntos generales. El resto de los enlaces siempre se valida en el servidor. Ver, buscar o resolver una nota no ejecuta cambios en el flujo comercial, financiero o tributario.

## 5. Propiedad y relaciones

| Dato | Fuente de verdad | Regla |
|---|---|---|
| Identidad del cliente | `CLIENTES.codCliente` | Obligatoria. El cliente de un registro guardado no cambia mediante una edición ordinaria. |
| Contacto | `GTCONTACTOS.sec` | Debe pertenecer al cliente; ofrecer solo contactos vigentes para nuevos registros. Conservar la referencia histórica a uno retirado. |
| Venta | `GTCLIENTESSERVICIOS.sec` | Debe pertenecer al cliente. No inferirla por asunto, nombre, fecha o un importe coincidente. |
| Proceso y servicio actuales | Venta y catálogo de servicios | Solo lectura; no son entradas independientes del formulario. |
| Contenido de la interacción | Atención y ampliación mínima a diseñar | La fase 02 determinará la extensión física; no crear otra copia independiente del mismo historial. |
| Documentos | Repositorio que ya conserva el archivo | Vincular por identificador de origen. No editar ni borrar desde Cliente 360. |
| Tarea | `Tarea.tar_secuencial` | Responsable, fechas y estado se consultan en la tarea real. La relación no almacena una segunda copia operativa de esos datos. |
| Preferencia | Versiones de la preferencia confirmada | Separada de los eventos de conversación y con cliente/contacto definido. |
| Alerta automática | Condición en su módulo de origen | Cliente 360 no mantiene otro saldo ni modifica la operación al ocultar o resolver un aviso. |
| Autoría | Usuario autenticado activo | Nunca se toma de un campo editable del navegador. |

Se conservarán los identificadores y el contexto necesario en la auditoría de cada cambio. La auditoría histórica no sustituye los datos operativos actuales ni permite editarlos por separado.

## 6. Diccionario funcional de interacciones

Estos son límites funcionales de la nueva función, no una instrucción para crear ahora todas las columnas.

| Campo | Obligatorio | Regla |
|---|---|---|
| Cliente | Sí | Contexto seleccionado, activo y accesible al registrar. |
| Alcance | Sí | General del cliente o relacionado con una venta. |
| Venta | Condicional | Obligatoria cuando el alcance sea una venta; selección del cliente actual. |
| Proceso | Derivado | Mostrar el de la venta o «Sin proceso registrado»; sin venta, «Sin venta vinculada». |
| Servicio | Derivado | Mostrar el de la venta; no elegir uno diferente de forma independiente. |
| Contacto | No | Referencia al contacto vigente del cliente; no duplicar su ficha en la nota. |
| Canal | Sí | Uno de los canales definidos en este contrato. |
| Detalle de canal Otro | Condicional | De 1 a 100 caracteres cuando se elige Otro. |
| Motivo | Sí | Catálogo funcional inicial definido debajo. |
| Detalle de motivo Otro | Condicional | De 1 a 200 caracteres. |
| Título | Sí | De 1 a 120 caracteres, sin contenido compuesto solo por espacios. |
| Resumen | Sí | De 1 a 2.000 caracteres de texto; conservar compatibilidad con el comentario actual. |
| Acuerdos / resultado | Condicional | Hasta 1.000 caracteres; obligatorio si se declara seguimiento o se crea una acción. |
| Fecha de conversación | Sí | Fecha y hora reales; por defecto el momento de captura. No registrar como ocurrida una conversación futura. |
| Fecha de registro | Sí, servidor | Inmutable. Distinguirla de una conversación capturada posteriormente. |
| Autor | Sí, servidor | Usuario real activo. No sustituir una sesión inválida por el usuario 1. |
| Área de registro | Derivada | Procedencia del usuario según las fuentes actuales; si falta, mostrar «Sin área registrada». |
| Línea de servicio | Derivada | Catálogo de la venta; no se confunde con el área del autor. |
| Estado de seguimiento | Sí | `EN_SEGUIMIENTO` o `RESUELTO`. No se usa como estado de la tarea o de la venta. |
| Documentos | No | Hasta diez referencias por interacción en la nueva interfaz; cada archivo mantiene límites y permisos de su repositorio. |
| Origen e identificador de origen | Sí, sistema | Diferenciar captura manual, mensaje de otro módulo, evento automático y evento documental. |
| Identidad de operación | Sí, sistema | Repetir una misma solicitud no crea otra interacción o tarea. Una conversación distinta puede tener legítimamente el mismo texto. |
| Versión | Sí, sistema | Permite detectar que otra persona corrigió el registro antes de guardar. |

### Canales iniciales

WhatsApp, llamada, reunión, correo electrónico, visita y otro. El sistema podrá registrar manualmente una conversación que ocurrió por esos canales; seleccionar WhatsApp o correo no envía un mensaje ni conecta por sí mismo con un proveedor externo.

### Motivos iniciales

1. Seguimiento general.
2. Seguimiento de cobranza.
3. Revisión o seguimiento de servicio/trámite.
4. Consulta o soporte.
5. Reporte o entrega de información.
6. Recepción o revisión de documentos.
7. Reclamo o inconformidad.
8. Otro.

El catálogo inicial es común y controlado. No se crea un motivo libre diferente por cada error de escritura. Los tipos históricos, como «Línea Tributaria», conservan su texto original; no se reasignan automáticamente a un canal que no quedó registrado.

### Fechas y límites

- Presentación de fechas nuevas en `America/Guayaquil`; mantener identificada la zona de la fecha de conversación.
- Definir en la fase 02 una representación inequívoca del instante nuevo y su adaptación a lectores existentes. No convertir masivamente las horas históricas suponiendo una zona que no está documentada.
- Una tarea puede quedar vencida al registrar un compromiso anterior: se permite con advertencia clara, siempre que su fin no preceda a su inicio. No cambiar la fecha real para ocultar el atraso.
- Las nuevas cargas respetan las extensiones, tamaño y validación del repositorio correspondiente. La configuración actual limita la petición a 10.240 KB; un lote debe considerar también el contenido y el encabezado de la solicitud. No prometer 10 MB por cada adjunto ni ampliar la configuración del servidor.
- Las referencias a documentos ya existentes no vuelven a cargar el archivo en cada consulta.
- Paginación inicial: 25 registros para línea de tiempo y documentos. Las exportaciones tendrán su propio límite explícito y no reutilizarán una carga ilimitada de la pantalla.

## 7. Estados y comportamiento

| Objeto | Estados / situación | Comportamiento acordado |
|---|---|---|
| Interacción manual | `EN_SEGUIMIENTO`, `RESUELTO` | Se elige según si existe una acción pendiente. El cierre manual corresponde al autor o administración. |
| Actividad automática | Estado de origen | Consulta de lectura. No se convierte en conversación porque tenga un comentario. |
| Evento documental | Estado del documento | Consulta de lectura y referencia al repositorio; no equivale a una llamada o reunión. |
| Tarea | `Pendiente`, `En Proceso`, `Completada`; `Eliminado` para retiro lógico existente | Conservar los valores actuales. Un estado histórico `Finalizado` se representa como terminado sin reescribirlo. |
| Tarea vencida | Indicador calculado | No es otro estado persistido. `Eliminado` significa retirada en origen, no completada. |
| Alerta manual nueva | Abierta, en atención, resuelta | Valores funcionales cuya persistencia se decide en su fase; conservar responsable, resolución y reaperturas. |
| Alerta automática | Causa vigente o causa resuelta | Se deriva del módulo propietario; no modifica por sí misma el seguimiento comercial. |
| Preferencia | Vigente, sustituida o retirada | Conservar versión y procedencia. No se mezcla con el estado de una conversación. |

Una interacción informativa puede crearse resuelta y sin tarea. Una interacción en seguimiento requiere explicar el acuerdo o siguiente acción. Al estar disponible la integración de tareas, no se podrá cerrar una interacción dejando tareas vinculadas activas sin resolver. Completar una tarea no modificará por sí mismo el texto ni cerrará la venta.

La retirada de una tarea vinculada debe dejar su procedencia y motivo. No se debe borrar físicamente la tarea y perder la historia de su relación. La ruta antigua que hoy permite ese borrado es una condición obligatoria de compatibilidad de las fases 09–10.

## 8. Matriz de acciones y permisos

Todos los «Sí» suponen sesión válida, usuario activo, acceso actual al módulo y pertenencia del objeto al contexto consultado.

| Acción nueva | Usuario con acceso | Autor de la interacción | Responsable de la tarea/alerta | Administración |
|---|---|---|---|---|
| Leer notas compartidas del cliente | Sí | Sí | Sí, con acceso al módulo | Sí |
| Registrar una interacción | Sí | Sí | Sí, con acceso al módulo | Sí |
| Corregir el contenido de una interacción ajena | No | Sí, si es suya | No por el solo hecho de ser responsable | Sí |
| Consultar versiones autorizadas | Sí | Sí | Sí, con acceso al módulo | Sí |
| Cambiar el cliente de una nota mediante edición ordinaria | No | No | No | No; requiere un procedimiento específico fuera de la edición ordinaria |
| Crear una tarea y asignarla a otra persona activa | Sí | Sí | Sí, con acceso al módulo | Sí |
| Ver el seguimiento básico de una tarea vinculada a una nota compartida | Sí | Sí | Sí, con acceso al módulo | Sí |
| Vincular una tarea existente | Solo si tiene acceso legítimo a esa tarea | Mismo criterio | Mismo criterio | Sí, dentro del contexto validado |
| Modificar una tarea vinculada | Solo si es su creador, responsable o administración | No automáticamente | Sí, sobre su tarea | Sí |
| Cerrar seguimiento de la interacción | No sobre la de otro autor | Sí, sin tareas activas sin resolver | No automáticamente | Sí |
| Crear una alerta manual | Sí | Sí | Sí, con acceso al módulo | Sí |
| Atender/resolver una alerta manual | Solo si es su creador o responsable | Solo si cumple esa condición | Sí | Sí |
| Registrar una preferencia confirmada o su nueva versión | Sí, dejando evidencia de la confirmación | Sí | Sí, con acceso al módulo | Sí |
| Corregir una versión anterior de preferencia | Su autor | Su autor | No automáticamente | Sí |
| Administrar catálogo de etiquetas | No | No | No | Sí |
| Abrir/exportar documentos | Permiso del repositorio original | Mismo criterio | Mismo criterio | Permiso aplicable al repositorio; no eludir sus comprobaciones |
| Editar/borrar documentos desde Cliente 360 | No | No | No | No |
| Borrar eventos automáticos o versiones para ocultar historia | No | No | No | No |

Las reglas de modificación de tareas se aplican al nuevo recorrido vinculado y a los puntos de integración que necesariamente lo gestionen. No se concede acceso global a agendas ajenas. La implementación comprobará las autorizaciones en cada operación y no inferirá un permiso por la visibilidad de un botón o por recibir un ID desde el navegador.

## 9. Contratos de tarea, alerta y preferencia

### Tarea vinculada

- Una interacción puede relacionarse con varias acciones reales, cada una con su propio ID de tarea. Repetir la creación de la misma acción no genera otra.
- Asunto obligatorio de hasta 500 caracteres, conforme al modelo actual de `Tarea`; responsable activo obligatorio; inicio y vencimiento obligatorios, con fin no anterior al inicio.
- Asignación inicial permitida a cualquier responsable activo, según D03. Un responsable inactivo no puede recibir asignaciones nuevas, pero su autoría e historial no se borran.
- Creador, responsable, fechas y estado siguen perteneciendo a `Tarea`. El contexto extenso se consulta a través de la interacción de origen.
- No guardar el resumen de la conversación en `tar_descripcion` sin resolver su uso actual como prioridad en `Principal.aspx.cs`. La fase 02 debe preservar ese consumidor y diseñar la representación mínima que corresponda; la fase 09 verificará ambas interfaces.
- La prioridad existente de Agenda no se reutiliza como prioridad de una alerta. Cada concepto conserva su significado.
- Los recordatorios de tareas se conservan en el módulo propietario. No se enviarán correos o WhatsApp como efecto de abrir Cliente 360.

### Alerta manual

- Cliente y motivo obligatorios; venta e interacción cuando correspondan.
- Título de hasta 120 caracteres, explicación de hasta 1.000, prioridad baja/media/alta y responsable activo; por defecto, el creador.
- Fecha objetivo opcional; si existe y ya venció, mostrarlo sin modificar el dato.
- Al resolver, explicación obligatoria de hasta 1.000 caracteres y sello del servidor.
- Una alerta no crea una tarea automáticamente: el usuario solicita esa acción explícitamente y queda vinculada.
- Las alertas automáticas tendrán una identidad estable de causa y objeto. No se crearán de nuevo al refrescar.

### Preferencia permanente

- Se define para el cliente o para un contacto perteneciente a él; no se atribuye a todos los contactos por defecto.
- Puede incluir canal preferido, días/franja horaria y condiciones de atención de hasta 500 caracteres. Debe registrar al menos una preferencia concreta.
- Autor, momento de registro, fecha de confirmación y procedencia o interacción que la sustenta son identificables.
- Una confirmación nueva crea una versión vigente y conserva la anterior; corregir lo ya registrado conserva el historial conforme a D02.
- No equivale a consentimiento para cambiar cobros, trámites, permisos o envíos externos.

## 10. Contrato visual que desarrollará la fase 04

- Mantener las siete secciones actuales y la identidad de Números One.
- Mantener visibles cliente e identificación; cuando se trabaje una venta, mostrar ID, proceso y servicio diferenciados.
- En Gestiones, dar prioridad a conversaciones y compromisos; permitir incluir actividad automática y eventos documentales con filtros claros.
- En escritorio, línea de tiempo principal y panel contextual para próximas acciones, alertas y preferencias. En pantallas pequeñas, disposición vertical.
- Formulario progresivo: pedir datos de venta, tarea o alerta cuando la acción seleccionada los requiera. No mostrar controles de fases todavía no implementadas como si funcionaran.
- Diferenciar error de validación, falta de autorización, sesión vencida, falta de archivo y fallo de persistencia. No limpiar lo escrito por un error recuperable.
- Abrir y cerrar detalle/visor conservando cliente, página, filtros y foco. Una búsqueda con Enter no debe enviar accidentalmente el formulario de registro.
- Conservar las columnas Documento, Venta, Proceso, Servicio, Origen, Fecha/usuario, Estado y Consulta. Los documentos siguen sin acciones de edición o borrado.
- Estados de diseño obligatorios: vacío, cargando, guardando, guardado, error, sin resultados, histórico incompleto y registro corregido.
- Validación posterior a 1920, 1366, 1024, 768 y 390 píxeles. Esta fase documental no presenta esa revisión visual como ejecutada.

## 11. Hallazgos técnicos y fase responsable

Son requisitos de implementación ya identificados, no preguntas pendientes de este inventario. Cada fase indicada deberá resolver su parte antes de cerrarse.

| ID | Hallazgo comprobado | Decisión / condición de implementación | Fase |
|---|---|---|---|
| H01 | La página comprueba sesión, pero no define una matriz uniforme de acciones. Las escrituras de tareas contienen sustituciones de usuario ausente por 1. | No reutilizar ese comportamiento en la nueva función. Comprobar usuario real activo y autorización en servidor. | 03, 09 |
| H02 | La gestión manual no tiene vínculo general estructurado con venta/contacto/tarea. Algunos documentos reconocen un formato de comentario. | Añadir relaciones verificables mínimas; conservar lectura histórica. No migrar relaciones mediante conjeturas. | 02, 07, 16 |
| H03 | Dos interfaces de Agenda y una ruta antigua modifican `Tarea`. | Inventariar y cubrir sus escrituras relevantes; no mantener un estado paralelo en Cliente 360. | 09–10 |
| H04 | `Archivo.aspx.cs` contiene `DELETE FROM Tarea`. | Impedir que el recorrido de una tarea vinculada pierda físicamente su auditoría; preservar compatibilidad y mostrar retiros lógicos. | 09–10 |
| H05 | `Principal.aspx.cs` usa `tar_descripcion` como prioridad; otros creadores pueden usarlo como texto. | No sobrescribirlo con conversaciones. Diseñar adaptación compatible y probar consumidores. | 02, 09–10 |
| H06 | El indicador revisado de Home no excluye `Eliminado`. | Comprobar conteos al integrar las tareas vinculadas; una tarea retirada no debe quedar como compromiso activo. | 10, 17 |
| H07 | El historial de Cliente 360 carga toda la colección dos veces. | Paginación en consulta, filtros acotados y resumen sin descargar toda la historia. | 06, 14, 18 |
| H08 | El registro automático incluye rutas de mejor esfuerzo. | La auditoría obligatoria de nuevas correcciones no depende de un registro que pueda fallar silenciosamente. | 03, 08 |
| H09 | Las alertas actuales se calculan al cargar la ficha; hay reglas de antigüedad de 8 y 3 días y contratos desactivados explícitamente. | Conservar procedencia. No activar reglas deshabilitadas ni alterar plazos comerciales silenciosamente. | 12–13 |
| H10 | El adjunto manual actual es único y la configuración HTTP limita el tamaño total. | Incorporar varias referencias sin romper las anteriores y validar el total real de la petición. | 02, 07 |
| H11 | El código y los scripts versionados no prueban el esquema ni los permisos de una instalación real. | Verificar precondiciones con scripts antes de cualquier aplicación autorizada; no conectarse a otra base por defecto. | 02, 20 |
| H12 | Existen comunicaciones con error de envío y mensajes de distintos orígenes. | Un error de proveedor no se contará como conversación entregada. Mostrar estado y módulo de origen sin reenviar. | 16–17 |

## 12. Escenarios de aceptación de la nueva implementación

**Estado de todos los casos de esta sección: definidos, aún no ejecutados como funcionalidad nueva.** Se ejecutarán en las fases indicadas con datos ficticios. No se confunden con las 31 comprobaciones actuales de Documentos.

Datos lógicos: cliente A con ventas A1/A2 y contactos A; cliente B con venta B1 y contactos B; usuarios U1/U2 con acceso, administrador ADM y usuario inactivo UI.

| Caso | Acción / condición | Resultado exigido | Fase |
|---|---|---|---|
| C01 | Registrar conversación general del cliente A. | No se inventa venta, proceso ni servicio. | 05–06 |
| C02 | Registrar WhatsApp sobre A1. | Canal y motivo separados; proceso y servicio corresponden a A1. | 05–06 |
| C03 | Intentar seleccionar B1 mientras el cliente es A. | Rechazo en servidor; ninguna escritura. | 03, 05 |
| C04 | Seleccionar un contacto de B en A. | Rechazo; no reutilizar solo su nombre. | 03, 05 |
| C05 | Usar una venta finalizada de A como contexto de consulta. | Se registra la conversación sin reabrir la venta. | 05, 19 |
| C06 | U2 consulta una nota compartida de U1. | Lectura permitida si conserva acceso a Cliente 360. | 03, 06 |
| C07 | U2 corrige el texto de U1 sin ser administrador. | Denegado; el original queda intacto. | 03, 08 |
| C08 | U1 o ADM corrige con motivo. | Se conserva original y versión, actor y fecha. | 08 |
| C09 | Dos pestañas corrigen la misma versión. | Conflicto explícito; no sobrescribir silenciosamente. | 08 |
| C10 | Doble clic o repetición de la misma solicitud de guardado. | Una operación lógica; una respuesta coherente con su resultado real. | 05, 09 |
| C11 | Guardar resumen vacío, más de 2.000 caracteres o fecha futura de conversación. | Validación clara y conservación del formulario. | 05 |
| C12 | U1 asigna tarea de A1 a U2 activo de otra área. | Tarea real en Agenda, con vínculo y responsable correctos. | 09 |
| C13 | Asignar a UI o vincular una tarea privada ajena. | Rechazo; no ampliar permisos de Agenda. | 03, 09 |
| C14 | Asignar una segunda acción explícita de la misma conversación. | Segundo ID de tarea legítimo; no es repetición accidental de la primera. | 09 |
| C15 | U2 reprograma o completa su tarea desde la interfaz original. | Cliente 360 refleja los valores reales y preserva la trazabilidad. | 10 |
| C16 | Retirar tarea vinculada desde una ruta antigua. | No desaparece su historia ni se representa como completada. | 09–10 |
| C17 | Cerrar interacción dejando una tarea vinculada activa. | Explicación de la acción pendiente; no cierre incoherente. | 10 |
| C18 | Adjuntar/vincular documento y abrirlo desde ambos lugares. | Mismo respaldo y cliente; sin copia física por cada vista. | 07 |
| C19 | U2 lee nota de A pero carece del permiso documental original. | Puede leer la nota, no el archivo protegido. | 03, 07 |
| C20 | Cambiar token, usuario o contexto en enlace documental. | Denegación; no revelar ruta física ni contenido ajeno. | 03, 07 |
| C21 | Fallo de guardado de nota con un archivo ya existente. | El archivo confirmado no se elimina ni se modifica. | 07, 19 |
| C22 | Actualizar preferencia de un contacto A. | No se atribuye a todos los contactos; se conserva confirmación e historia. | 11 |
| C23 | Crear, atender y resolver alerta manual. | Responsable, cambios y motivo de resolución identificables. | 12 |
| C24 | Refrescar repetidamente una alerta automática. | Una causa reconocible; no generar tareas o notificaciones duplicadas. | 13 |
| C25 | Resolver la causa en el módulo propietario. | Se actualiza el aviso; no se altera un saldo desde una nota. | 13 |
| C26 | Buscar y combinar venta, canal, fechas y estado. | Resultados autorizados, paginados y conservados al volver del detalle. | 14 |
| C27 | Pegar formato o contenido activo en una nota. | Formato permitido conservado; contenido ejecutable no se ejecuta. | 15 |
| C28 | Consultar correo/WhatsApp de CRM con envío fallido. | Mostrar su estado real y no contarlo como comunicación entregada. | 16 |
| C29 | Leer un registro antiguo sin canal ni venta. | Mantener texto original y etiquetas de datos no registrados. | 06, 16 |
| C30 | Indicador con varias tareas y archivos vinculados a una sola nota. | Contar identidades reales, sin multiplicarlas por las relaciones. | 17 |
| C31 | Sesión vence mientras se escribe; ocurre un error recuperable. | No guardar como usuario 1 ni dar éxito falso; conservar contenido cuando el contexto lo permita. | 03, 05, 19 |
| C32 | Teclado, visor, pantallas pequeñas y filtros/borrador activos. | Foco correcto, lectura utilizable y sin pérdida accidental de trabajo. | 04 y cada fase visual, 18 |
| C33 | Historial representativo de 1.000 y 10.000 eventos de prueba. | Página acotada y consultas medidas, sin una lectura por cada fila. | 06, 18 |
| C34 | Corregir o marcar una nota relacionada con una devolución. | No cambia su fase de análisis, cobro, liquidación ni trámite SRI. | 19 |

## 13. Línea base y comprobaciones realmente realizadas

| Comprobación | Resultado observado |
|---|---|
| Estado inicial de Git | Limpio; revisión `3376652`, rama `master`. |
| Compilación de referencia | Debug, VisualStudioVersion 18.0 y MvcBuildViews=true; salida 0. |
| Suite existente | `tests/Run-Cliente360DocumentosChecks.ps1`; salida 0. |
| Cobertura observada de esa suite | 31 verificaciones; fixture de 43 registros documentales, doce orígenes y dos clientes; páginas de 25 y 18. |
| Tiempo de la suite completa | 9,11 segundos medidos, incluidos preparación, compilación del comprobador y limpieza. No es latencia de pantalla ni de consulta. |
| Aislamiento | Base temporal exclusiva de LocalDB y archivos temporales; limpieza gestionada por el ejecutor. |
| Comprobaciones documentales relevantes | Propiedad cliente/venta, permisos, token por usuario, rutas, vista sin modificar originales, huella 104, deduplicación y reversión de lote fallido. |
| Historial actual | Dos consultas completas por `CargarAtenciones`; sin paginación SQL. Hallazgo estático, no medición de latencia. |
| Catálogo documental actual | Página de 25 y consulta por identidad al abrir; tres comandos principales por consulta: acceso, metadatos y datos. Hallazgo estático. |
| Pruebas visuales de la interfaz futura | No realizadas: corresponden a la fase 04 y fases que incorporen pantallas. |
| Latencia de una instalación real | No medida; no se inventa una referencia. La base reproducible de esta fase es el fixture documentado y las fuentes con huella. Las cargas de C33 y la validación integrada se medirán en sus fases. |

Para repetir la referencia técnica, desde la carpeta del proyecto y con las herramientas disponibles:

```powershell
& 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/MSBuild.exe' AspxMvc.csproj /t:Build /p:Configuration=Debug /p:VisualStudioVersion=18.0 /p:MvcBuildViews=true /v:quiet /nologo /clp:ErrorsOnly
& tests/Run-Cliente360DocumentosChecks.ps1
```

El segundo comando crea y elimina exclusivamente una base temporal de LocalDB. No necesita la conexión del CRM real. Un resultado de esta suite no demuestra todavía que estén implementadas las futuras interacciones, correcciones o tareas vinculadas.

## 14. Cómo comprobar esta fase como usuario

1. Leer la sección 2 y verificar que las tres decisiones coinciden con las respuestas entregadas.
2. Leer la matriz de la sección 8: U2 puede leer una nota compartida de U1, pero no corregirla; su autor y administración sí, dejando historia. Los archivos mantienen su permiso propio.
3. Seguir C01 y C02: una conversación general no recibe una venta inventada; una conversación sobre A1 obtiene proceso y servicio de A1.
4. Seguir C12 a C16: se puede asignar a otro usuario activo y el pendiente es una tarea real de Agenda, no una aprobación del coordinador ni otra lista independiente.
5. Revisar C18 a C21: el documento mantiene su identidad y no ofrece edición o eliminación desde Cliente 360.
6. Abrir la evidencia y comprobar que distingue pruebas actuales de casos futuros y de mediciones que no se han realizado.
7. Revisar el plan general: fase 01 cerrada y fase 02 pendiente. No debe haber archivos de migración o pantallas nuevas creados como parte de esta fase.

Esta fase se comprueba revisando contratos y evidencia. No debe esperarse todavía un nuevo formulario en la aplicación.

## 15. Registro de cierre

| Criterio obligatorio de fase 01 | Estado / evidencia |
|---|---|
| Base del repositorio y conservación de cambios | Cumplido: sección 1 y evidencia con huellas de fuentes. |
| Mapa de integración, pantallas y fuentes | Cumplido: secciones 3 y 4. |
| Propiedad cliente–venta–proceso–servicio | Cumplido: sección 5 y C01–C05. |
| Permisos y decisiones indispensables | Cumplido: respuestas del usuario y secciones 2 y 8. |
| Campos, catálogos, límites, fechas y estados | Cumplido: secciones 6, 7 y 9. |
| Correcciones y preservación de originales | Cumplido como contrato: D02, sección 8 y C07–C09. Implementación en fase 08. |
| Distinción entre coordinación y Agenda | Cumplido: inventario y contrato de tarea. |
| Escenarios y referencia verificable | Cumplido: 34 casos definidos y 31 comprobaciones documentales actuales ejecutadas. |
| Comunicación visual y comprobación por el usuario | Cumplido para una fase documental: secciones 10 y 14. No se declara un prototipo implementado. |
| Preguntas indispensables pendientes | Ninguna. |
| Inicio de fases posteriores | No realizado. Fase 02 sigue pendiente. |

Resultado: **fase 01 cerrada**. La implementación de modelo de datos comenzará únicamente al trabajar la fase 02.
