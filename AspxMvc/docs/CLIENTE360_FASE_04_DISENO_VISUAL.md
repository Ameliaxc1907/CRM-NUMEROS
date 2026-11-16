# Cliente 360 — Fase 04: diseño visual y navegación

Fecha: 16 de noviembre de 2026. Estado: **cerrada**. Fase 05 pendiente.

Entregables: [prototipo interactivo](prototipos/cliente360-fase04/index.html), [comprobaciones del navegador](prototipos/cliente360-fase04/evidencia/comprobaciones-ui.json), [evidencia y huellas](CLIENTE360_FASE_04_EVIDENCIA.json).

La comprobación de auditoría de fase 03 fue confirmada por el usuario mediante su captura: modelo presente, restricciones habilitadas/verificadas y trigger activo. Esta fase no se conectó a esa base ni ejecutó SQL.

## 1. Qué se entrega y cómo abrirlo

Un prototipo navegable, con datos ficticios, para revisar el diseño completo antes de conectar el nuevo formulario al servicio. Solo utiliza HTML, CSS y JavaScript locales. No instala dependencias, utiliza servicios externos, envía mensajes o modifica la aplicación operativa.

Mientras esté activo el servidor de revisión: **http://127.0.0.1:8740/**.

Para volver a abrirlo, ejecutar desde la raíz del proyecto y dejar esa consola abierta:

```powershell
python -m http.server 8740 --bind 127.0.0.1 --directory docs/prototipos/cliente360-fase04
```

Después, abrir la dirección indicada. El servidor queda limitado al equipo local y a la carpeta del prototipo. Los cambios simulados y los borradores desaparecen al recargar o cerrar la pestaña. No debe publicarse esta carpeta como una pantalla operativa.

La franja superior identifica el prototipo y permite cambiar **Escenario**, **Perfil simulado** y, en la ficha, **Cliente de demostración**. Esos controles sirven para la revisión del diseño; no son selectores de permisos del producto.

## 2. Jerarquía de la pantalla

1. Identidad de Números One y contexto de Comercial, respetando la familia visual actual.
2. Título Cliente 360 y una acción principal: **Nueva interacción**; cambia a **Retomar interacción** cuando corresponde.
3. Cliente e identificación visibles, estado y contacto. Los formularios repiten el cliente para evitar confusiones al trabajar sobre otra ventana.
4. Las siete secciones actuales: Resumen, Datos generales, Cotizaciones, Servicios y trámites, Pagos y cobranzas, Gestiones y Documentos.
5. En Gestiones: historial principal y panel contextual de próximas acciones, alertas y preferencias. Los tres conceptos tienen títulos y acciones propias.

La propuesta usa fondos claros, azul institucional, borde suave y texto oscuro. El estado se expresa con palabras, no únicamente por colores. No se añaden imágenes decorativas, fuentes remotas o una biblioteca de componentes nueva.

Las secciones de cotizaciones/pagos conservan su lugar y muestran un ejemplo de consulta o un vacío explícito; no simulan la contratación ni alteran el cobro. La carta de autorización y la parte contable continúan fuera del alcance de este diseño.

## 3. Gestiones: lectura y contexto

Cada conversación presenta canal, estado de seguimiento, autor, procedencia, fecha, motivo, título, resumen, venta, proceso, servicio y accesos a sus documentos/tareas.

**Venta, proceso y servicio son datos diferenciados.** La conversación general se identifica como «sin venta vinculada». No se asigna por defecto a la última venta.

El historial abre en **Conversaciones**. Se puede cambiar a **Actividad completa** o **Eventos documentales**. Las actividades del sistema, los respaldos y las gestiones históricas tienen su propia identificación; no se presentan automáticamente como llamadas o WhatsApp.

La búsqueda combina texto, venta/proceso y motivo. Se muestra el número de resultados y una acción para limpiar los filtros. El detalle y el visor no borran filtros o cliente, y devuelven el foco al elemento que los abrió. La paginación está diseñada para 25 registros; en la muestra pequeña las páginas inexistentes permanecen deshabilitadas. La consulta real paginada corresponde a fase 06.

El acceso «2 documentos» de una conversación abre únicamente sus referencias, no atribuye todos los documentos del cliente a esa nota. El visor puede abrirse sobre el detalle y, al cerrarlo, conserva debajo la conversación y el foco en su documento.

Las referencias a tareas derivan su situación de la colección de tareas simulada. Completar una tarea cambia su referencia y la retira de próximas acciones, sin cerrar por sí solo la interacción. Esto representa la futura lectura de `Tarea`, no una segunda fuente operativa.

## 4. Formularios diseñados

| Formulario | Contenido y recorrido |
|---|---|
| Interacción | Contexto general/venta, contacto opcional, fecha/hora, canal, motivo, título, resumen, acuerdos y seguimiento. Venta muestra proceso/servicio derivados. «Otro» revela el detalle requerido. La tarea aparece progresivamente al solicitarla. Los documentos son referencias del cliente. |
| Corrección | Mismo contexto y contenido, aviso de autor/fecha original, motivo obligatorio e historial de consulta. Los documentos existentes permanecen de solo lectura. Un conflicto conserva el texto y exige revisar la versión vigente. |
| Tarea | Interacción de origen, asunto, responsable activo, inicio, vencimiento y prioridad. Una fecha pasada muestra advertencia y conserva la fecha real. No se permite terminar antes del inicio. |
| Alerta | Título, explicación, prioridad, responsable, fecha objetivo y venta opcionales. Resolver una alerta manual exige explicación y facultad sobre ella. Una alerta automática permite consultar su causa; no se resuelve manualmente desde el prototipo. |
| Preferencia | Cliente/contacto, canal, días y franja horaria, condiciones, fecha y procedencia de la confirmación. Requiere confirmar que el cliente indicó la preferencia. Se presenta separada de los acuerdos de una conversación. |

Los límites visibles siguen el contrato: título 120, resumen 2.000, acuerdos/motivo de corrección/explicación de alerta 1.000, asunto de tarea 500 y condiciones de preferencia 500. Los campos largos muestran contador. Los errores identifican los campos y reciben el foco en un resumen de validación.

Los controles **Simular guardado** y el aviso de demostración evitan confundir la muestra con persistencia real. Al simular una confirmación aparecen los estados guardando, éxito o error. Durante guardando se bloquean nuevas confirmaciones y el cierre accidental.

## 5. Borradores, ventanas y teclado

- Los borradores pertenecen al **usuario simulado, cliente y tipo de operación**. Cambiar de cliente o de perfil no mezcla textos.
- Cerrar con X, Escape o «Guardar borrador y cerrar» conserva lo escrito en esta pestaña. Abrir/cerrar sin cambios no crea un borrador vacío.
- «Descartar borrador» solicita una decisión explícita. «Seguir editando» conserva el formulario.
- Un fallo de consulta conserva filtros; uno de guardado conserva el contenido. Sesión vencida, permiso revocado y conflicto tienen mensajes separados y no muestran un éxito falso.
- La ventana mantiene el foco de Tab/Shift+Tab dentro de sus controles. El cierre devuelve el foco al origen, incluso si el panel se volvió a dibujar.
- Las pestañas admiten flechas izquierda/derecha y Home/End, con selección y foco sincronizados. La pestaña activa se mantiene visible en la navegación horizontal móvil.
- Enter en la búsqueda no confirma el formulario de registro. El fondo de las ventanas es inerte; no se cierra al pulsarlo accidentalmente.

La conservación de borradores implementada aquí es exclusivamente una simulación en memoria. En la integración se debe decidir y comprobar el comportamiento dentro del ciclo de postback/sesión autorizado; no se habilita almacenamiento persistente del contenido del cliente en el navegador por este prototipo.

## 6. Documentos y auditoría visual

Se conservan las ocho columnas: Documento, Venta, Proceso, Servicio, Origen/registro, Fecha/registrado por, Estado y Consulta. Un documento general mantiene «Sin venta vinculada» y «No corresponde» en proceso, sin inventar servicio.

La tabla admite desplazamiento horizontal propio y foco de teclado. La página completa no se ensancha. El único acceso documental es **Previsualizar**; no hay edición o eliminación.

Un archivo ausente mantiene su registro y explica cómo solicitar la revisión al área de origen. La hoja representada en el visor es un documento ficticio, identificado como tal; no es un formulario 104 ni una carta real del cliente.

Los permisos visuales siguen D01–D03: un lector ve notas compartidas; solo autor/administración dispone de corrección; una tarea ajena muestra seguimiento sin facultad de edición. Estos controles de muestra no sustituyen la autorización de servidor ya implementada en fase 03.

## 7. Adaptación al contenedor real

Los cambios de distribución del contenido se basan en el ancho de `.workspace`, no únicamente en el monitor. En la integración, el iframe de Comercial y `Site1.Master` reducen el ancho disponible: se debe usar el ancho efectivo de la ficha para elegir columnas.

| Ventana comprobada | Contenedor medido | Historial y contexto |
|---|---:|---|
| 1920 × 1080 | 1500 px | Dos columnas: 1185 / 295 px. |
| 1366 × 900 | 1067 px | Dos columnas: 752 / 295 px. |
| 1024 × 900 | 895 px | Dos columnas: 620 / 260 px; navegación lateral compacta. |
| 768 × 1024 | 639 px | Historial completo arriba, paneles contextuales debajo. |
| 390 × 844 | 343 px | Una columna, ventanas a pantalla completa y pie de acciones visible. |

Las mediciones excluyen el espacio de la barra vertical de desplazamiento. Se comprobaron nombres de servicio extensos, título de 120 caracteres sin espacios, resumen largo, tabla documental y formulario móvil, sin desbordamiento horizontal de la página.

Capturas: [1920](prototipos/cliente360-fase04/evidencia/gestiones-1920.jpg), [1366](prototipos/cliente360-fase04/evidencia/gestiones-1366.jpg), [1024](prototipos/cliente360-fase04/evidencia/gestiones-1024.jpg), [768](prototipos/cliente360-fase04/evidencia/gestiones-768.jpg), [390](prototipos/cliente360-fase04/evidencia/gestiones-390.jpg), [formulario móvil](prototipos/cliente360-fase04/evidencia/formulario-390.jpg), [tarea](prototipos/cliente360-fase04/evidencia/formulario-tarea.jpg), [alerta](prototipos/cliente360-fase04/evidencia/formulario-alerta.jpg), [preferencia](prototipos/cliente360-fase04/evidencia/formulario-preferencia.jpg), [corrección](prototipos/cliente360-fase04/evidencia/formulario-correccion.jpg), [fallo de guardado](prototipos/cliente360-fase04/evidencia/error-guardado.jpg), [documentos en móvil](prototipos/cliente360-fase04/evidencia/documentos-390.jpg) y [archivo ausente](prototipos/cliente360-fase04/evidencia/documento-no-disponible.jpg).

## 8. Integración prevista con WebForms/Telerik

El prototipo es un artefacto de diseño, no una sustitución de la infraestructura del sitio. No se importan sus datos o su lógica de simulación a producción.

| Elemento actual | Contrato para las fases de integración |
|---|---|
| `txtBusquedaCliente` | Conservar `RadComboBox`, carga bajo demanda, IDs y eventos. Seleccionar un cliente debe preservar su contexto y gestionar el borrador correctamente. |
| `txtComentario`, `ddlEstado`, `btnGuardar` | Reutilizar el resumen y seguimiento compatibles; conectar un único guardado al servicio de fase 03, con validaciones de servidor. No copiar el SQL del prototipo ni mantener escritores alternativos. |
| `ddlTipoAtencion` | Conservar la lectura histórica. No confundir ese campo antiguo con los nuevos canal/motivo separados. |
| `fuAdjunto` | Mantener su contrato hasta implementar referencias/cargas en fase 07, con límites del repositorio y de la petición completa. |
| `x360Modal`, `cerrarDetalleAtencion` | Adaptar el detalle manteniendo sus consumidores y comprobando foco, Escape, ciclo de postback y actualización parcial. |
| `x360DocumentoModal`, visor e iframe actuales | Conservar el handler autorizado, sus enlaces protegidos y lectura del original; no convertir el visor simulado en repositorio documental. |
| Agenda, alertas y preferencias | Conectar solo en sus fases responsables. Las acciones todavía no implementadas no deben aparecer operativas en la aplicación real. |

La fase 05 incluirá comprobación visual y del ciclo WebForms real al conectar el registro. La fase 18 revisará la experiencia integrada y accesibilidad completa; no sustituye estas comprobaciones visuales de fase 04.

## 9. Cómo comprobar esta fase

1. Abrir el prototipo. Confirmar la franja «PROTOTIPO · FASE 4» y recorrer las siete secciones.
2. En Gestiones, buscar «Confirmación», abrir el detalle y cerrarlo con Escape. Deben mantenerse la búsqueda y el foco.
3. Abrir Nueva interacción. Elegir «Relacionado con una venta» y cambiar de venta: proceso y servicio deben actualizarse juntos.
4. Escribir un título, cerrar con Escape y retomar. Cambiar de cliente/perfil: no debe aparecer el borrador de otro contexto.
5. Seleccionar «Error al guardar», completar el formulario y simular el guardado. El mensaje debe conservar los datos. Repetir con sesión vencida o permiso revocado al guardar.
6. Con Luis, comprobar que no puede corregir la nota de Ana y sí la suya. Con administración, comprobar ambas. Con «Conflicto al corregir», el texto no debe sobrescribirse.
7. Abrir los formularios de tarea, alerta y preferencia. Probar campos obligatorios y una tarea vencida; su fecha no debe cambiar automáticamente.
8. Abrir Documentos y previsualizar. Cerrar debe devolver al contexto anterior. «Documento no disponible» debe mostrar el problema sin borrar el registro.
9. Recorrer pestañas con flechas/Home/End y ventanas con Tab/Shift+Tab/Escape. En móvil, comprobar que solo se desplaza horizontalmente la tabla o las pestañas, no toda la página.
10. Recargar para retirar todos los cambios ficticios y volver a la muestra inicial.

## 10. Cierre y límites de la evidencia

**76 comprobaciones de interacción aprobadas en el navegador**, cinco anchos inspeccionados y capturas guardadas; sin errores JavaScript observados. Se corrigieron durante la revisión el ciclo de Tab, la restauración del foco, la visibilidad de la pestaña activa y la conservación del contexto documental.

Esta evidencia corresponde al prototipo local. No constituye una prueba de persistencia, envío, permisos reales o rendimiento de la aplicación WebForms. Las fuentes de aplicación, scripts SQL y comprobadores de fase 03 permanecen sin cambios. No se repitieron compilaciones o pruebas SQL que esta fase documental no modifica.

El diseño queda revisable y la fase 04 cerrada. La fase 05 no se inicia en esta entrega; cualquier ajuste de diseño solicitado deberá quedar resuelto antes de conectar la captura.
