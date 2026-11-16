# Plan de implementación de Cliente 360

Fecha: 13 de noviembre de 2026.

Base funcional: correo de Juan Toledo «IDEAS SOBRE NOTION A NUMEROS ONE - CLIENTES 360», incluido su prototipo de bitácora, alertas, preferencias y registro de interacciones.

Actualización: 16 de noviembre de 2026. **Fases 01 a 04 cerradas; fase 05 pendiente.** Las decisiones están en [fase 01](CLIENTE360_FASE_01_CONTRATO_FUNCIONAL.md), el modelo en [fase 02](CLIENTE360_FASE_02_MODELO_DATOS.md), la autorización/auditoría en [fase 03](CLIENTE360_FASE_03_AUTORIZACION_AUDITORIA.md) y el prototipo visual en [fase 04](CLIENTE360_FASE_04_DISENO_VISUAL.md), con su [evidencia](CLIENTE360_FASE_04_EVIDENCIA.json). El usuario confirmó la comprobación de auditoría en su base; el agente no realizó cambios en ella. No se han iniciado fases posteriores.

## 1. Objetivo y alcance

Convertir Cliente 360 en el lugar donde se consulta el contexto del cliente, se registran conversaciones, se conservan documentos y se da seguimiento a los acuerdos mediante las tareas existentes.

El recorrido que debe quedar completo es:

**Cliente → venta/proceso/servicio cuando corresponda → interacción → documentos y acuerdos → tarea con responsable y fecha → seguimiento → cierre auditable.**

También se podrán registrar conversaciones generales del cliente que no correspondan a una venta. Esos registros no se asignarán artificialmente a una venta.

Se reutilizarán Gestiones, Documentos, el historial automático, las comunicaciones CRM y la agenda de tareas. Se preservarán los flujos de ventas, análisis, devoluciones, liquidaciones y cobranza. La modificación de la carta de autorización y la parte contable quedan fuera de este plan.

### Situación comprobada en el código

- `Xperticia360.aspx` y su código asociado contienen la ficha, navegación, resumen, servicios, gestiones, documentos y algunas alertas.
- `Xperticia360Atencion` contiene registros manuales y automáticos; dispone de cliente, usuario, fecha, tipo, estado, comentario y un adjunto.
- Los tipos actuales mezclan canal y motivo. No hay una relación estructurada general entre cada atención y la venta.
- `Cliente360ActividadService` registra cambios automáticos de distintos módulos.
- `Cliente360DocumentosService` consulta varios repositorios; el visor comprueba la pertenencia del documento y permite su lectura.
- Los nuevos originales 104 se conservan al confirmar su incorporación. No pueden reconstruirse originales históricos que nunca se almacenaron.
- `Tarea` y `gtToDo.aspx` manejan creador, responsable, fechas, estado y alertas de tareas. La entidad revisada no tiene una relación directa con cliente, venta o atención.
- El menú «Pendientes» de Comercial apunta a `InicioCoordinador.aspx`: es una bandeja diferente de la agenda de tareas. La implementación deberá mantener esta distinción.
- Existen comunicaciones en `GTCrmInteracciones` y `ServicioClienteInteracciones`. Se evaluarán sus vínculos reales, sin copiar su contenido a otra bitácora.

## 2. Reglas obligatorias de ejecución

1. Trabajar una sola fase a la vez y seguir el orden del registro de fases.
2. Una fase solo puede cerrarse cuando todos sus criterios obligatorios estén verificados. Compilar no equivale a completar una fase funcional.
3. Si queda un error, una relación de datos sin resolver o una decisión indispensable pendiente, la fase continúa abierta y la siguiente no se inicia.
4. Una limitación solo puede considerarse fuera de alcance si queda documentada y no impide el resultado prometido para esa fase.
5. Si una fase posterior detecta una regresión de una anterior, se corrige antes de continuar y se vuelve a comprobar el comportamiento afectado.
6. Cada entrega informará fase, resultado, archivos, comprobaciones realizadas, evidencia y pendientes reales.
7. Conservar cambios concurrentes. No realizar commits, cambios de rama, despliegues o modificaciones de infraestructura como parte implícita de una fase.
8. Preparar las modificaciones de esquema como scripts revisables. Probarlas en una base temporal; no ejecutarlas silenciosamente en la base real.
9. Usar datos ficticios y servicios de prueba para las comprobaciones que escriban información. Las bases de otras personas no se utilizarán sin autorización explícita.
10. Mantener WebForms, Telerik, postbacks, ViewState, eventos y navegación existentes. Reutilizar lógica y componentes antes de crear otros.
11. Extraer únicamente responsabilidades compartidas necesarias; evitar ampliar indiscriminadamente la página principal o crear capas sin uso concreto.
12. Ejecutar comprobaciones proporcionales. Repetir pruebas amplias cuando haya cambios o riesgos que lo justifiquen.
13. Cada fase que cambie una pantalla incluye su propia comprobación visual y de interacción. La fase 18 revisa la experiencia integrada; no sirve para posponer defectos visuales conocidos de fases anteriores.

### Estados de una fase

| Estado | Significado |
|---|---|
| Pendiente | No ha comenzado su ejecución. |
| En curso | Se trabaja exclusivamente en ella. |
| En verificación | Su implementación está preparada y se están revisando sus criterios. |
| Con impedimento pendiente | Falta resolver una condición necesaria; no se avanza. |
| Cerrada | Alcance obligatorio completo y comprobado, con evidencia registrada. |

Una fase documental se cierra con decisiones y entregables verificables. Una fase de aplicación requiere pruebas del comportamiento real que introduce. No se marcará una validación visual como realizada si solo se revisó código.

## 3. Diseño funcional común

### Conceptos

- **Interacción:** comunicación humana con el cliente o uno de sus contactos.
- **Canal:** WhatsApp, llamada, reunión, correo, visita u otro canal identificado.
- **Motivo:** razón de la conversación, independiente del canal.
- **Área:** equipo al que corresponde el asunto, usando los catálogos existentes que se confirmen en la fase 01.
- **Actividad automática:** cambio realizado por un módulo del sistema; no debe confundirse con una conversación.
- **Evento documental:** incorporación o vinculación de un respaldo; no equivale por sí solo a una interacción humana.
- **Preferencia:** información duradera para atender al cliente o a un contacto.
- **Alerta:** situación que requiere atención, con prioridad y resolución identificables.
- **Tarea:** acción asignada con vencimiento, administrada por el módulo de tareas existente.
- **Documento:** respaldo conservado en su repositorio original, relacionado mediante identificadores verificables.

### Contexto de los registros

- Cliente obligatorio, identificado por su clave real.
- Contacto opcional; si se selecciona, debe pertenecer al cliente.
- Venta opcional para asuntos generales y requerida cuando el usuario indique que la conversación trata una venta concreta.
- Proceso y servicio derivados de la venta seleccionada; no se escribirán como datos independientes que puedan contradecirla.
- Una conversación sobre una venta ya finalizada puede registrarse conservando ese contexto, sin reabrir ni modificar el proceso comercial.
- Autor y fecha de registro determinados por el servidor. La fecha de la conversación se distinguirá de la fecha de captura cuando sea necesario.
- El contenido histórico incompleto se mostrará como histórico o no determinado, sin inventar canal, responsable, venta o servicio.

### Dirección visual

- Conservar la identidad visual y las secciones actuales de Cliente 360.
- Mantener visibles el cliente seleccionado y el contexto de venta cuando exista.
- Organizar Gestiones con la línea de tiempo como contenido principal y un panel de alertas, próximas acciones y preferencias en pantallas amplias.
- En pantallas pequeñas, ordenar esos elementos verticalmente con prioridad clara; los documentos y tablas conservarán espacio suficiente.
- Dar una acción principal visible para registrar una interacción. Las acciones secundarias no competirán visualmente con ella.
- Usar formularios progresivos: los campos de tarea aparecen al solicitar una tarea; los de alerta, al crear una alerta.
- Evitar que buscar, paginar o previsualizar un archivo borre los datos de un formulario que se está escribiendo.
- Contemplar estados vacío, cargando, guardando, completado, sin permiso, sesión vencida, error recuperable y archivo no disponible.
- Permitir teclado, foco visible, etiquetas comprensibles y lectura de errores; no depender solo del color para indicar estados.
- Utilizar datos ficticios en prototipos y mantenerlos fuera de las pantallas operativas.

## 4. Registro de fases

El estado se actualiza únicamente al completar y comprobar los criterios de cada fase.

| Fase | Entrega principal | Depende de | Estado |
|---|---|---|---|
| 01 | Inventario, reglas y escenarios definitivos | Ninguna | Cerrada |
| 02 | Modelo de datos y compatibilidad | 01 | Cerrada |
| 03 | Autorización y auditoría base | 02 | Cerrada |
| 04 | Diseño visual completo y navegación | 03 | Cerrada |
| 05 | Registro estructurado de interacciones | 04 | Pendiente |
| 06 | Línea de tiempo y detalle | 05 | Pendiente |
| 07 | Documentos vinculados a interacciones | 06 | Pendiente |
| 08 | Correcciones e historial de versiones | 07 | Pendiente |
| 09 | Creación y vinculación de tareas | 08 | Pendiente |
| 10 | Seguimiento del ciclo de las tareas | 09 | Pendiente |
| 11 | Preferencias del cliente y contactos | 10 | Pendiente |
| 12 | Alertas manuales | 11 | Pendiente |
| 13 | Alertas automáticas y deduplicación | 12 | Pendiente |
| 14 | Etiquetas, búsqueda y filtros combinados | 13 | Pendiente |
| 15 | Notas enriquecidas y plantillas | 14 | Pendiente |
| 16 | Integración con comunicaciones y otros módulos | 15 | Pendiente |
| 17 | Resumen, indicadores y exportaciones | 16 | Pendiente |
| 18 | Validación visual, accesibilidad y rendimiento | 17 | Pendiente |
| 19 | Pruebas integrales y recuperación | 18 | Pendiente |
| 20 | Piloto, manuales y entrega para publicación | 19 | Pendiente |

## Fase 01. Inventario, reglas y escenarios definitivos

**Objetivo:** dejar claro qué se implementará, qué se reutilizará y cómo se reconocerá que funciona.

**Trabajo**

- Registrar la situación del repositorio y los cambios en curso que deben conservarse.
- Identificar pantallas, servicios, tablas, repositorios documentales, tareas y comunicaciones involucradas.
- Documentar los caminos de lectura y escritura de gestiones manuales y eventos automáticos.
- Verificar dónde existe un vínculo real cliente–venta–proceso–servicio y dónde solo hay texto o referencias incompletas.
- Inventariar permisos actuales y definir las acciones de la nueva función: consultar, registrar, corregir, asignar, resolver, exportar y abrir documentos.
- Resolver la distinción entre la bandeja de coordinación y la agenda de tareas.
- Definir los campos obligatorios, catálogos a reutilizar, límites de contenido y reglas de fechas.
- Definir quién puede corregir una interacción y cómo se preservan los valores anteriores.
- Acordar qué información se considera compartida y qué necesita visibilidad restringida; una ampliación de permisos no se presume.
- Levantar datos de referencia para medir consultas y páginas representativas, sin prometer mejoras de rendimiento no medidas.
- Preparar escenarios de cliente con varias ventas, conversación general, documentación, tareas, alertas y datos históricos.

**Entregables**

- Mapa de integración y fuentes de datos.
- Matriz de acciones y permisos.
- Diccionario funcional de campos y estados.
- Matriz de escenarios y aceptación.
- Lista explícita de decisiones pendientes que realmente impidan implementar.

**Cierre obligatorio:** no queda ambigüedad sobre propiedad de los datos, módulo de tareas, permisos necesarios ni significado de los estados. Esta fase no modifica la aplicación ni datos reales.

**Cierre ejecutado el 16/11/2026:** contrato y casos en `CLIENTE360_FASE_01_CONTRATO_FUNCIONAL.md`; decisiones de lectura compartida, corrección por autor/administración y asignación a responsables activos confirmadas por el usuario. Compilación de referencia y 31 comprobaciones documentales existentes correctas en entorno aislado. Los 34 casos nuevos son criterios para fases futuras, no pruebas de funcionalidades ya implementadas.

## Fase 02. Modelo de datos y compatibilidad

**Objetivo:** conservar relaciones estructuradas sin duplicar el historial ni las tareas.

**Trabajo**

- Elegir la ampliación mínima de las estructuras existentes para canal, motivo, contexto, naturaleza del registro y trazabilidad.
- Definir relaciones explícitas para interacción–venta, interacción–contacto, interacción–documentos e interacción–tareas según el inventario.
- Mantener `Tarea` como fuente del estado, responsable y vencimiento de las tareas; las relaciones nuevas no serán otra lista de tareas.
- Mantener los repositorios originales como fuente de los documentos.
- Separar preferencias permanentes y alertas del texto libre de una conversación.
- Definir la auditoría de cambios: actor, fecha, acción, motivo y valores necesarios para reconstruir la modificación.
- Establecer claves y restricciones que impidan relaciones entre clientes diferentes y duplicaciones de la misma operación.
- Diseñar los campos nuevos de manera compatible con registros antiguos y consumidores existentes.
- Preparar scripts transaccionales y repetibles, validaciones previas y comprobaciones posteriores.
- Definir reversión por etapa. Cuando existan datos nuevos, preferir reversión compatible antes que borrar columnas y perder información.
- Probar instalaciones actualizadas y escenarios de actualización incompleta con mensajes controlados.

**Pruebas:** estructura anterior, aplicación repetida de scripts, claves duplicadas, relación inválida, conservación de registros e interacción con la agenda actual.

El diseño contempla el alcance completo, pero las ampliaciones específicas de tareas, preferencias, alertas o formato enriquecido se incorporan cuando su fase las necesite. No se crean estructuras sin uso inmediato. Cada ampliación posterior deberá cumplir las mismas reglas de compatibilidad y verificación de migraciones.

**Cierre obligatorio:** el modelo está documentado, los scripts funcionan en una base aislada y la aplicación anterior conserva sus contratos. No se aplican cambios de esquema a una base real como efecto de abrir una pantalla.

**Cierre registrado:** extensión 1:1 preparada, 78 comprobaciones del modelo y 31 documentales aprobadas en LocalDB temporal; compilación correcta. Detalle, contratos de vínculos históricos y límites de importación en [fase 02](CLIENTE360_FASE_02_MODELO_DATOS.md).

## Fase 03. Autorización y auditoría base

**Objetivo:** que cada operación compruebe su autorización en el servidor.

**Trabajo**

- Aplicar la matriz de la fase 01 en los límites de lectura y escritura de la nueva función.
- Comprobar usuario activo, acceso al cliente, acción permitida y pertenencia de venta, contacto, tarea y documentos.
- Reutilizar las autorizaciones documentales existentes y evitar reglas contradictorias entre listado y visor.
- Impedir operaciones mediante identificadores alterados, rutas proporcionadas por el navegador o solicitudes fuera del contexto autorizado.
- Hacer que el registro de una interacción y su auditoría obligatoria sean consistentes ante un fallo.
- Conservar la fecha y autor originales al corregir; la identidad del usuario no se tomará de un campo editable.
- Definir qué sucede si cambia el permiso o vence la sesión mientras se consulta o guarda.
- Evitar que errores y registros técnicos expongan contenido privado, claves o rutas físicas.

**Pruebas:** dos clientes, dos usuarios, perfiles permitidos y denegados, usuario inactivo, sesión vencida, URL alterada y permiso revocado.

**Cierre obligatorio:** las comprobaciones negativas impiden leer o modificar registros ajenos. Ocultar botones no se considera una autorización suficiente.

**Cierre registrado:** frontera de servidor y auditoría transaccional implementadas; 78 comprobaciones de seguridad/auditoría y 31 documentales aprobadas en LocalDB temporal, compilación correcta. Las notas se comparten conforme a D01; se rechazan contextos cruzados y correcciones sin facultad. Detalle y límites de integración en [fase 03](CLIENTE360_FASE_03_AUTORIZACION_AUDITORIA.md).

## Fase 04. Diseño visual completo y navegación

**Objetivo:** disponer de un diseño coherente y comprobable antes de ampliar los formularios.

**Trabajo visual**

- Preparar un prototipo revisable con la navegación actual, ficha del cliente, Gestiones, detalle, registro y panel contextual.
- Diseñar la línea de tiempo con canal, motivo, resumen, contexto de venta, autor, fecha y acciones relacionadas.
- Diseñar formularios para registro, corrección, preferencia, alerta y creación de tarea.
- Diseñar estados sin registros, sin resultados, sin permiso, guardando, error, datos históricos y documentos faltantes.
- Definir el comportamiento de ventanas y paneles: apertura, cierre, foco, Escape y conservación de borradores.
- Comprobar espacios, textos largos, nombres de servicio extensos y tablas de documentos.
- Revisar referencias de 1920, 1366, 1024, 768 y 390 píxeles, ajustándolas al contenedor real de la aplicación.
- Mantener controles y eventos de WebForms/Telerik, sin introducir otro sistema de interfaz para esta función.

**Cierre obligatorio:** los recorridos principales se entienden visualmente, no hay botones o campos ambiguos y el prototipo incluye estados de error y teclado. No se presentan datos ficticios como registros reales.

**Cierre registrado:** prototipo local con las siete secciones, cinco formularios, visor de solo lectura y escenarios de error; 76 comprobaciones de interacción aprobadas en navegador y revisión visual a 1920, 1366, 1024, 768 y 390 píxeles. Capturas, recorrido de revisión y contratos de integración WebForms/Telerik en [fase 04](CLIENTE360_FASE_04_DISENO_VISUAL.md). Sin modificaciones del código operativo o SQL de fases anteriores.

## Fase 05. Registro estructurado de interacciones

**Objetivo:** guardar una conversación con su contexto correcto.

**Trabajo funcional**

- Implementar cliente, contacto opcional, canal, motivo, área, resumen, acuerdos y fecha de la conversación según el contrato.
- Permitir seleccionar una venta del cliente y mostrar automáticamente su proceso y servicio.
- Diferenciar conversación general de conversación relativa a una venta.
- Verificar pertenencia y permisos de nuevo al guardar, aunque las opciones ya estuvieran filtradas en pantalla.
- Validar texto vacío, límites, catálogos y fechas; diferenciar una conversación ocurrida de una actividad futura.
- Prevenir duplicaciones por doble clic, postback repetido o resultado de guardado incierto.
- Conservar el contenido del formulario ante errores recuperables.
- Confirmar al usuario qué se guardó y permitir consultar el registro resultante.
- Comprobar y comunicar el límite de la importación que sustituye físicamente clientes: conservar las identidades con interacciones auditables y el rollback del lote; no deshabilitar las restricciones para permitir el borrado.

**Pruebas:** conversación general, dos ventas del mismo cliente, cambio de cliente, contacto ajeno, venta finalizada, doble clic y fallo de persistencia.

**Cierre obligatorio:** una interacción válida se guarda una sola vez, con autor, fecha y relaciones correctas; los casos inválidos no escriben datos.

## Fase 06. Línea de tiempo y detalle

**Objetivo:** consultar el historial sin perderse entre registros automáticos.

**Trabajo**

- Mostrar conversaciones, actividades del sistema y eventos documentales con una clasificación comprensible.
- Distinguir la naturaleza del evento de su módulo de origen: un correo registrado automáticamente puede seguir siendo una conversación real.
- Establecer una vista inicial útil para atención al cliente y mantener disponible la actividad completa.
- Implementar paginación desde la consulta, orden estable por fecha e identificador y una carga acotada.
- Mostrar canal, motivo, autor, área, fecha, venta, proceso, servicio y situación del seguimiento.
- Abrir un detalle de lectura con el contenido completo y sus relaciones.
- Volver del detalle conservando filtros, página y cliente.
- Presentar los registros históricos sin campos nuevos mediante etiquetas claras, sin inventar valores.
- Revalidar cliente y permiso antes de mostrar datos actuales de ventas/contactos históricos; si fueron reasignados o eliminados, conservar la referencia sin revelar datos de otro cliente.

**Pruebas:** historial vacío, extenso y mixto; fechas iguales; contenidos largos; paginación; volver del detalle y cambiar de cliente.

**Cierre obligatorio:** se encuentra una conversación y su contexto sin confundirla con cambios técnicos, manteniendo todo el historial accesible.

## Fase 07. Documentos vinculados a interacciones

**Objetivo:** relacionar los respaldos con la conversación y su venta usando el catálogo existente.

**Trabajo**

- Permitir seleccionar un documento ya registrado y adjuntar uno nuevo conforme a las reglas del repositorio correspondiente.
- Resolver la relación de uno o varios documentos sin romper los adjuntos históricos únicos.
- Conservar cliente, venta cuando corresponda, origen, tipo, nombre original, usuario y fecha de carga.
- Reutilizar un archivo existente mediante su referencia; no crear otra copia por mostrarlo en Gestiones.
- Mantener Documento, Venta, Proceso y Servicio visibles en la sección documental.
- Usar el visor protegido y comprobar la pertenencia al abrir, no solo al generar el enlace.
- Conservar la consulta de solo lectura: no agregar edición ni eliminación de archivos desde Cliente 360.
- Tratar formatos incompatibles con la vista en navegador y archivos ausentes con mensajes claros.
- Comprobar fallo de subida, fallo de base de datos, duplicación y conservación de archivos ya confirmados.

**Cierre obligatorio:** el mismo respaldo se encuentra desde la interacción y desde Documentos, asociado al cliente correcto y sin duplicar el archivo físico.

## Fase 08. Correcciones e historial de versiones

**Objetivo:** permitir corregir información manteniendo la auditoría.

**Trabajo**

- Aplicar quién puede corregir qué registros según la matriz aprobada.
- Conservar original, cambio, motivo, autor y fecha; una corrección no reescribe silenciosamente la historia.
- Distinguir corrección de una nota de una nueva conversación de seguimiento.
- Mantener eventos automáticos y documentos en lectura; sus correcciones corresponden a sus módulos de origen.
- Detectar ediciones simultáneas y evitar que una pestaña antigua sobrescriba una corrección reciente.
- Mostrar la versión actual y permitir consultar versiones anteriores autorizadas.
- Preservar los vínculos originales si existe una corrección de contexto y registrar explícitamente ese cambio.

**Pruebas:** corrección autorizada, denegada, simultánea, intento de alterar autor/fecha y lectura posterior del original.

**Cierre obligatorio:** cada modificación se puede reconstruir y no se pierden notas o relaciones por una edición concurrente.

## Fase 09. Creación y vinculación de tareas

**Objetivo:** convertir un acuerdo en una tarea real de la agenda.

**Trabajo**

- Implementar «Crear tarea» desde una interacción y la opción de vincular una tarea existente autorizada.
- Solicitar asunto, responsable activo, vencimiento y descripción suficiente para ejecutar la acción.
- Conservar las relaciones con cliente, interacción y venta cuando exista.
- Reutilizar o extraer la lógica de tareas estrictamente necesaria para que Cliente 360 y Agenda usen el mismo comportamiento.
- Mostrar dónde se consultará la tarea y un acceso de vuelta a la conversación original.
- Evitar una segunda tarea al repetir la misma operación. Crear una acción distinta requiere una operación explícita nueva.
- Validar el caso de un vencimiento ya pasado: señalarlo claramente y aplicar la regla definida en la fase 01.
- No crear tareas en la bandeja de aprobaciones del coordinador por confusión de nombres.

**Cierre obligatorio:** una tarea creada desde Cliente 360 aparece en la agenda del responsable y conserva un vínculo verificable con su origen.

## Fase 10. Seguimiento del ciclo de las tareas

**Objetivo:** ver el estado real de los compromisos desde ambos módulos.

**Trabajo**

- Mostrar responsable, vencimiento y estado desde la tarea original.
- Reflejar reasignaciones, reprogramaciones, finalizaciones y retiros lógicos realizados en Agenda.
- Mantener los estados compatibles con el módulo existente; calcular el atraso como indicador cuando corresponda.
- Conservar el historial de cambios relevantes y el motivo de reapertura o reprogramación que exija el contrato.
- Mostrar próximas acciones y vencidas con enlaces al registro real.
- Reutilizar el mecanismo de recordatorios existente cuando sea aplicable.
- Evitar envíos duplicados y no generar comunicaciones externas como consecuencia de refrescar Cliente 360.
- Probar fallos y cambios simultáneos de responsable o estado.

**Cierre obligatorio:** un cambio en la tarea se refleja correctamente en Cliente 360 sin mantener un estado paralelo ni duplicar recordatorios.

## Fase 11. Preferencias del cliente y contactos

**Objetivo:** conservar información permanente útil para la atención.

**Trabajo**

- Registrar canales preferidos, horarios y condiciones de contacto acordadas.
- Distinguir preferencias generales del cliente de las de un contacto específico.
- Registrar quién confirmó la preferencia, cuándo y su procedencia.
- Mostrar preferencias vigentes en el panel contextual y ofrecer su mantenimiento solo a usuarios autorizados.
- Conservar cambios y preferencias anteriores; evitar contradicciones activas sin explicación.
- No confundir una preferencia comercial o de contacto con una autorización para modificar procesos, cobros o canales de envío.

**Pruebas:** cliente con varios contactos, preferencia general, cambio de horario, contacto retirado, corrección y usuario sin permiso.

**Cierre obligatorio:** un asesor identifica cómo contactar al cliente y sabe a quién aplica la preferencia y cuándo se confirmó.

## Fase 12. Alertas manuales

**Objetivo:** registrar situaciones importantes con un responsable y una resolución clara.

**Trabajo**

- Crear una alerta desde una interacción o desde el contexto del cliente.
- Solicitar motivo, prioridad, responsable y relación de origen; incluir fecha objetivo cuando la situación lo requiera.
- Distinguir una alerta de una tarea: señalar una situación no debe crear otra acción asignada de forma silenciosa.
- Permitir atender y resolver según permisos, conservando la explicación de resolución.
- Mostrar abiertas, atendidas y resueltas conforme al modelo definido, con indicadores que no dependan solo del color.
- Conservar el historial de resoluciones y reaperturas.

**Cierre obligatorio:** una alerta recorre creación, atención, resolución y consulta histórica con responsabilidad identificable.

## Fase 13. Alertas automáticas y deduplicación

**Objetivo:** mostrar problemas reales del cliente sin repetir avisos ni datos financieros.

**Trabajo**

- Inventariar las alertas actuales de cobro, seguimiento, documentos y trámites.
- Reutilizar sus fuentes y respetar las reglas del proceso, incluido el momento autorizado para gestionar un cobro de devolución.
- Definir una identidad estable por causa y caso para que actualizar la página no cree alertas o tareas adicionales.
- Consultar saldos y estados en el módulo propietario, sin mantener otra contabilidad en Cliente 360.
- Diferenciar alertas calculadas por una condición vigente de alertas manuales con resolución propia.
- Reflejar la desaparición de la causa y conservar el seguimiento que corresponda, sin mostrar falsos pendientes.
- Verificar que cerrar una alerta visual no modifique por sí mismo una venta, un cobro o un trámite.

**Cierre obligatorio:** cada aviso corresponde a una causa real, lleva al módulo correcto y no se multiplica al actualizar o abrir varias pestañas.

## Fase 14. Etiquetas, búsqueda y filtros combinados

**Objetivo:** localizar información útil en historiales extensos.

**Trabajo**

- Incorporar etiquetas con catálogo controlado y permisos de mantenimiento definidos.
- Separar etiquetas de canal, motivo y área; no usar varios campos para representar lo mismo.
- Buscar en el contenido registrado, títulos y metadatos autorizados, incluidos nombres de documentos.
- Combinar fechas, autor, responsable, canal, motivo, área, etiqueta, naturaleza del evento, venta, proceso, servicio y estado según el origen.
- Mostrar filtros activos, permitir limpiarlos y mantenerlos al paginar o volver de un detalle.
- Resolver búsquedas vacías, tildes, textos especiales y resultados inexistentes.
- Mantener las consultas acotadas al cliente y permiso; evitar una consulta por cada resultado.
- Documentar los límites reales de búsqueda: no presentar una búsqueda de metadatos como lectura de archivos cuyo contenido no se indexa.

**Cierre obligatorio:** los filtros combinados devuelven registros correctos, no filtran datos de otros clientes y conservan paginación y contexto.

## Fase 15. Notas enriquecidas y plantillas

**Objetivo:** facilitar registros claros sin convertir el editor en otra fuente de estados y tareas.

**Trabajo**

- Reutilizar un editor compatible si existe y ofrece las capacidades necesarias.
- Permitir formato limitado: títulos, énfasis, listas y tablas sencillas según el diseño validado.
- Mantener separado el formato de los campos estructurados de canal, tarea, alerta y contexto.
- Preparar plantillas para llamada, reunión, seguimiento de devolución y reclamo, sin llenar hechos que el usuario no haya confirmado.
- Conservar una representación de texto útil para búsqueda y exportación.
- Definir límites de texto y formato sin truncar silenciosamente el contenido.
- Validar y sanear el contenido en el servidor; los adjuntos seguirán pasando por Documentos.
- Comprobar pegado desde correo o Word, caracteres especiales y contenido no permitido.

**Cierre obligatorio:** las notas guardan y muestran su formato autorizado, siguen siendo buscables y no ejecutan contenido aportado por el usuario.

## Fase 16. Integración con comunicaciones y otros módulos

**Objetivo:** reunir contexto existente sin duplicar conversaciones ni ejecutar operaciones comerciales.

**Trabajo**

- Revisar los vínculos reales de las comunicaciones CRM y de Servicio al Cliente con cliente, oportunidad y venta.
- Mostrar las comunicaciones que puedan atribuirse con certeza, conservando módulo e identificador de origen.
- Distinguir mensajes reales de cambios administrativos automáticos.
- Evitar que la misma comunicación aparezca varias veces por estar reflejada en más de un historial.
- Ofrecer accesos contextuales desde servicios o ventas hacia las gestiones del cliente cuando corresponda.
- Mantener las reglas de cada módulo; visualizar una comunicación no cambia una venta ni envía mensajes.
- Leer de forma segura contenido y adjuntos existentes, sin cargar contenido remoto innecesario ni ejecutar HTML de correos.
- Mantener los vínculos no determinados como tales; no inferir una venta por coincidencia de nombre o fecha.

**Cierre obligatorio:** una comunicación existente se encuentra en su contexto correcto, con trazabilidad de origen y sin duplicar su almacenamiento.

## Fase 17. Resumen, indicadores y exportaciones

**Objetivo:** que la portada muestre qué está ocurriendo y qué hay que hacer.

**Trabajo**

- Presentar últimas conversaciones, compromisos vigentes o vencidos, alertas abiertas y preferencias relevantes.
- Distinguir conteos de conversaciones, eventos automáticos y documentos para que un cambio técnico no parezca una atención humana.
- Evitar que relaciones con varias ventas o documentos multipliquen el conteo de una misma tarea o interacción.
- Hacer que cada indicador abra su listado con el filtro correspondiente.
- Adaptar los reportes existentes para conservar contexto, autor, fecha y filtros acordados.
- Respetar permisos y datos visibles en las exportaciones; conservar formatos de texto seguros para hojas de cálculo.
- Mostrar fechas y estados coherentes con los módulos de origen.

**Cierre obligatorio:** los indicadores coinciden con sus listados y los reportes contienen los registros autorizados con su contexto correcto.

## Fase 18. Validación visual, accesibilidad y rendimiento

**Objetivo:** verificar la experiencia completa con los datos y funciones ya integrados.

**Trabajo visual**

- Revisar las resoluciones definidas y el contenedor embebido de Comercial.
- Comprobar títulos, espaciados, jerarquía, contraste, iconos, estados y textos extensos.
- Comprobar teclado, foco, apertura y cierre de ventanas, retorno al elemento de origen y mensajes de validación.
- Revisar tablas, formularios, documentos y superposición de ventanas con navegación real.
- Evitar saltos de pantalla, pérdida de filtros o borradores y dobles envíos durante postbacks.

**Trabajo de rendimiento**

- Medir consultas y tiempos con conjuntos representativos, incluido un historial de miles de registros.
- Comprobar paginación real, llamadas repetidas y lecturas innecesarias de archivos.
- Comparar con la referencia de la fase 01 y justificar las mejoras necesarias con mediciones.
- Añadir índices u otras medidas únicamente si el resultado observado lo requiere.

**Cierre obligatorio:** existe evidencia visual y funcional; no hay problemas pendientes que impidan leer, registrar o seguir una interacción. El rendimiento se describe con mediciones reales, no con estimaciones presentadas como pruebas.

## Fase 19. Pruebas integrales y recuperación

**Objetivo:** verificar que las piezas funcionan juntas y que los fallos conservan los datos correctamente.

**Escenarios obligatorios**

1. Registrar WhatsApp sobre una venta, adjuntar un respaldo, crear tarea, completarla desde Agenda y consultar la historia desde Cliente 360.
2. Registrar una conversación general sin venta y verificar que no recibe proceso o servicio de otra operación del cliente.
3. Registrar dos conversaciones de ventas diferentes del mismo cliente y comprobar que sus documentos, tareas y alertas no se cruzan.
4. Intentar acceder a otro cliente, cambiar identificadores, reutilizar un enlace de otro usuario y abrir un documento con sesión vencida.
5. Repetir un guardado, simular doble clic y resolver un resultado de persistencia incierto sin crear duplicados.
6. Corregir una nota desde dos sesiones y verificar detección de conflicto y conservación de versiones.
7. Reasignar, reprogramar, completar y retirar una tarea desde su módulo original y revisar su representación en Cliente 360.
8. Resolver la causa de una alerta automática y comprobar que actualizar la pantalla no la duplica ni deja un saldo inventado.
9. Simular fallos de archivo y de base de datos sin borrar respaldos previamente confirmados.
10. Cargar un original 104, comprobar su huella y relación, y revisar la compatibilidad de la carta de autorización existente.
11. Buscar, paginar, exportar y volver del detalle manteniendo filtros y permisos.
12. Recorrer los flujos protegidos de ventas, devoluciones, análisis y cobranza para comprobar que la nueva función no modifica sus transiciones.

**Cierre obligatorio:** todos los escenarios obligatorios pasan o se corrige el defecto antes de avanzar. Se registra qué se probó realmente y en qué entorno.

## Fase 20. Piloto, manuales y entrega para publicación

**Objetivo:** entregar una función completa, verificable y preparada para su uso.

**Trabajo**

- Ejecutar un piloto controlado con clientes ficticios y perfiles representativos.
- Completar los recorridos de asesor, responsable de tarea y supervisor definidos en la matriz.
- Corregir problemas encontrados en el piloto y repetir las comprobaciones afectadas.
- Preparar un manual breve para registrar, encontrar, corregir y dar seguimiento a una interacción.
- Preparar un manual operativo de actualizaciones, orden de scripts, comprobaciones y recuperación.
- Consolidar evidencias, archivos modificados, contratos conservados, límites y resultados del piloto.
- Preparar la entrega para publicación con requisitos previos y reversión compatible.
- Separar la entrega validada del despliegue real: este último solo se realiza con autorización explícita para el entorno correspondiente.

**Cierre obligatorio:** el piloto termina sin defectos obligatorios abiertos y la entrega es reproducible. El despliegue a un entorno real no se presume autorizado por este plan.

## 5. Plantilla de cierre de cada fase

Completar el siguiente registro antes de cambiar su estado a Cerrada:

| Campo | Contenido requerido |
|---|---|
| Fase y estado | Número, nombre y estado real. |
| Resultado | Qué puede hacer ahora el usuario o qué contrato quedó definido. |
| Alcance completado | Lista de requisitos obligatorios atendidos. |
| Archivos | Fuentes, scripts y documentación afectados. |
| Compatibilidad | Comportamientos existentes comprobados. |
| Verificación funcional | Casos ejecutados y resultados. |
| Verificación visual | Pantallas y estados observados, cuando corresponda. |
| Seguridad y datos | Comprobaciones de permisos y propiedad pertinentes. |
| Evidencia | Resultados o referencias reproducibles. |
| Pendientes obligatorios | Debe quedar vacío para cerrar. |
| Próxima fase | Se menciona únicamente cuando la fase actual está cerrada. |

## 6. Condición de finalización de la implementación

La implementación completa se considera terminada cuando las 20 fases estén cerradas, el flujo integral sea verificable, no haya defectos obligatorios abiertos y existan instrucciones de uso y actualización. Una pantalla terminada, una compilación correcta o una maqueta aprobada por sí solas no cumplen esta condición.
