# Ampliación del flujo existente de órdenes de devoluciones

Implementación: 8 de octubre de 2026. No se ejecutó SQL durante esta ampliación, no se creó otro cliente/venta/orden, ni se hizo add, commit o push. Web.config conserva el cambio local previo del usuario.

## Migración y alcance

Ejecutar manualmente `db/20261008_001_flujo_ordenes_devoluciones.sql` en el entorno donde se despliegue el código. Antes deben existir las estructuras actuales de Órdenes Devoluciones, Historial Devueltas, grupo de Tercera Edad, repositorio de trámites y Cobranza. Para el envío a Seguimiento debe estar instalada su migración vigente, incluido trámite en línea.

El script es incremental: reutiliza `GTORDENESDEVOLUCIONES.ValorRecuperable` y `ValorServicioPropuesto`, y añade exclusivamente `GTOrdenDevolucionGestion` y `GTOrdenDevolucionHistorial`. No actualiza ni reclasifica datos históricos. No ejecuta el procedimiento global de Cartera. No elimina objetos.

La ampliación se limita a ventas con una orden existente en `GTORDENESDEVOLUCIONES` y los servicios que ya admite `OrdenesDevolucionesService.EsServicioDevolucionId`: 60, 61, 66, 67, 68 y 69. Tercera Edad conserva el servicio 61. Una orden previa también puede incorporarse mediante Gestionar sin reclasificar masivamente sus ventas. No se utilizan clientes ficticios como criterios de producción.

## Recorrido por pantallas

1. **Comercial → Venta Devoluciones:** conserva sus seis servicios, registro de venta, botones PREANÁLISIS/PROCESAR, grupos, validaciones y creación idempotente de la orden existente.
2. **Análisis → Órdenes Devoluciones → Gestionar:** PREANÁLISIS pasa a Órdenes en Análisis. PROCESAR abre el popup **Enviar a Cobranza** y va directamente a ese departamento, sin entrar en Órdenes en Análisis. No crea una segunda venta u orden.
3. **Órdenes en Análisis:** se conserva la ruta `TramitesAnalisis.aspx` y la gestión previa de los demás servicios. La sección adicional presenta únicamente las devoluciones en preanálisis. Cliente, proceso, servicio, período, responsable y fecha son automáticos. Análisis escribe el **valor recuperable estimado**, obligatorio; observaciones y archivo PDF/PNG/JPG son opcionales. No hay cálculo externo ni integración nueva con el SRI.
4. **Devolver orden:** Análisis selecciona manualmente Comercial o Servicio al Cliente. El guardado del resultado, etapa, historial y avisos existentes se realiza en la misma transacción. Esta acción comunica un preanálisis completado, sin finalizar ni cancelar la orden. La devolución previa por errores conserva su función.
5. **Comercial / Servicio al Cliente → Órdenes Devueltas:** utiliza un único control de gestión y una bandeja filtrada por departamento y destinatarios del flujo existente. Gestionar muestra la estimación, observaciones, archivos, valores e historial. No se selecciona el departamento automáticamente según el vendedor u oficina.
6. **Respuesta del cliente:** el equipo escribe **valor a cobrar por el servicio**, entendido como total final en USD, y registra ACEPTADA o RECHAZADA, observación y evidencia opcional. Usuario y fecha se guardan automáticamente. RECHAZADA permanece visible y puede pasar a ACEPTADA sobre la misma venta. Cada decisión añade un registro; no borra rechazos ni archivos anteriores.
7. **Aceptación y Cartera:** si corresponde pago previo y el importe coincide con la venta, la aceptación envía a Cobranza dentro de la misma transacción. Si no corresponde anticipo, queda disponible el envío manual a Análisis. También existe Enviar a Cobranza para una propuesta aceptada que quedó pendiente de conciliar.
8. **Cobranzas → Gestión de Cartera:** se reutilizan `CobranzaDocumento`, `CobranzaPago`, los registros/anulaciones de pagos y la actualización existente de EstadoPago. La sección adicional de órdenes permite gestionar el envío manual. La cuenta se vincula a la venta y al cliente; si ya existe una cuenta compatible se reutiliza. Las cuentas duplicadas, de otro cliente o importe incompatible bloquean el envío.
9. **Pago y envío manual:** la confirmación no mueve automáticamente la orden. Enviar a Análisis verifica nuevamente el pago vigente dentro de la transacción. Si exige prepago, requiere total completo registrado, EstadoPago=PAGADA e importe aprobado coincidente. Excluye pagos anulados/eliminados; un pago parcial o no confirmado no habilita el botón. Se respetan las condiciones existentes de los otros servicios.
10. **Análisis → Órdenes Aceptadas:** restaura la asignación de Análisis, reutiliza/crea una sola oportunidad vinculada a la venta en el repositorio existente y permite ingresar número de trámite. **Enviar a Seguimiento** reutiliza la sincronización de `TramitesAnalisis`, verifica observaciones pendientes y guarda usuario, número y fecha en historial. No finaliza.
11. **Seguimiento de Trámites / Worker:** conserva el módulo y worker existentes. Al recibir CONTESTACIÓN se habilita **Finalizar orden**. La acción valida el estado y permiso, y cierra seguimiento, oportunidad, orden y venta conjuntamente. Registrar una fecha de acreditación conserva la etapa de estas órdenes y no las finaliza. No se inventó una consulta al SRI.

Las etapas adicionales quedan separadas de los estados existentes: EN_ANALISIS, PENDIENTE_ACEPTACION, RECHAZADA, ACEPTADA, EN_COBRANZA, ORDENES_ACEPTADAS, EN_SEGUIMIENTO y FINALIZADA. El pago se muestra con el EstadoPago existente. Las rutas anteriores de retorno/cierre no pueden saltarse los controles de una orden incorporada a esta gestión.

## Grupo 1 y Grupo 2

- **Grupo 1:** continúa sin anticipo. El popup de PROCESAR lo remite a Cobranza para su siguiente envío manual, sin crear ni habilitar una cuenta por cobrar antes de la definición de resolución/acreditación. No se cambia la clasificación existente. No se exige pago previo ni se inventa la condición del cobro posterior.
- **Grupo 2:** completa preanálisis, comunicación, honorarios, aceptación, pago total confirmado, envío manual a Análisis, trámite, seguimiento y finalización manual. No se modifica la validación anterior de pago de Tercera Edad.
- **Otros cinco servicios:** no heredan la condición del Grupo 2. Se conservan sus condiciones de pago y controles de contrato existentes. Los nuevos controles y la disponibilidad de Cartera se limitan a órdenes expresamente incorporadas a esta ampliación.

## Bloqueos y definiciones pendientes

- Si el honorario propuesto difiere del total de la venta, la propuesta y decisión pueden guardarse, pero no se genera otro cargo. Hace falta definir/conciliar cómo esa propuesta modifica la obligación ya registrada; no se modifica el precio de la venta ni se inventa su tratamiento de IVA. La interfaz indica que el valor a cobrar es total final.
- Las cuentas incompatibles/duplicadas se revisan antes de enviar a Cartera. Se reutiliza la cuenta existente o se crea una sola. Únicamente para Devolución IVA Tercera Edad Grupo 2 del nuevo flujo, el campo anticipo de la venta no cuenta como pago: el saldo se reduce con pagos válidos registrados y confirmados, conservando las reservas de pagos STAND_BY hasta su aprobación. Grupo 1 y los otros servicios conservan su cálculo anterior. El envío a Análisis y Seguimiento se bloquea sin pago completo confirmado. Si una orden de Grupo 2 avanzó a Órdenes Aceptadas con la validación anterior sin pago real, desde Gestionar puede enviarse manualmente a Cobranza, conservando el historial.
- Sigue pendiente la evidencia/condición que habilita cobro posterior de Grupo 1. No se activa ese cobro por recibir CONTESTACIÓN o finalizar.
- Siguen pendientes periodicidad definitiva, momento de alertas y lista oficial de clientes Grupo 1. No se activan automatizaciones basadas en esas reglas.

## Verificación efectuada sin SQL

- Compilaciones Debug y Release del proyecto.
- `tests/Run-OrdenesDevolucionesChecks.ps1`: 69 comprobaciones ejecutadas sobre métodos compilados de permisos, grupos/condiciones de pago y validación de importes. No son pruebas de persistencia ni de recorrido por pantallas.
- Compilación ASP.NET aislada de las seis vistas/control afectadas, con sus dependencias, sin Global.asax ni cadenas de conexión. Verifica marcado, código en línea, controles y enlaces a eventos.
- Análisis sintáctico de la migración y consultas nuevas con SQL Server ScriptDom; no ejecuta consultas ni valida contra la base.
- Revisión de cambios y `git diff --check`.

## Archivos de esta ampliación

| Archivo | Cambio |
| --- | --- |
| `GestionTributaria/OrdenesDevolucionesGestionService.cs` | Etapas, permisos por área/asignación, importes, aceptación, Cartera, historial y cierre transaccional. |
| `GestionTributaria/OrdenesDevolucionesGestion.ascx` y `.ascx.cs` | Formulario y bandejas reutilizables con modales, archivos e historial. |
| `GestionTributaria/OrdenesDevueltas.aspx` | Bandejas por departamento y Órdenes Aceptadas. |
| `GestionTributaria/ordenesdevoluciones.aspx` y `.aspx.cs` | Columna Gestionar y popup PROCESAR → Cobranza. |
| `GestionTributaria/OrdenesDevolucionesService.cs` | Consulta de etapas, protección de cierre y sincronización de asignaciones. |
| `GestionTributaria/VentasFlujoService.cs` | Reutilización de transferencia/avisos dentro de la transacción de gestión; protección de retornos/cierres anteriores. |
| `GestionTributaria/TramitesAnalisis.aspx` y `.aspx.cs` | Nombre visible, bloque adicional de preanálisis y reutilización de la sincronización a Seguimiento. |
| `GestionTributaria/Seguimiento.aspx` | Cierre manual después de contestación; acreditación sin cierre automático para las órdenes incorporadas. |
| `GestionTributaria/Cobranza/GestionCartera.aspx` | Gestión y envío manual de órdenes dentro de Cartera. |
| `Clases/CobranzaDataAccess.cs` | Disponibilidad limitada a estas órdenes; invalida caché al remitir a Cobranza, conservando los controles existentes. |
| `Site1.Master.cs` | Enlaces adicionales de las bandejas en los grupos de menú existentes. |
| `AspxMvc.csproj` | Inclusión de los nuevos archivos del módulo y script. |
| `db/20261008_001_flujo_ordenes_devoluciones.sql` | Migración para ejecución manual. |
| `tests/Run-OrdenesDevolucionesChecks.ps1` | Comprobaciones sin BD y compilación aislada de vistas. |
| `VALIDACION_IVA_TERCERA_EDAD.md` | Aclara que las 23 pruebas anteriores corresponden al flujo previo. |
| `IMPLEMENTACION_ORDENES_DEVOLUCIONES.md` | Recorrido, límites y pasos de validación pendientes. |

La revisión de alcance confirma que no se editaron autenticación, almacenamiento de contraseñas, sesiones, roles ni los módulos protegidos de otros servicios. Las pruebas integrales de no regresión por pantallas siguen pendientes; esta revisión no sustituye esas pruebas.

## Prueba integral pendiente después de la migración manual

Usar únicamente los casos locales existentes: Grupo 1 cliente 5413 / venta 2118 y Grupo 2 cliente 5414 / venta 2119. No ejecutar el comprobador anterior de 23 casos para validar este nuevo recorrido: ese comprobador ensayaba cambios directos de estado que la ampliación bloquea.

1. Con Análisis asignado, revisar ambas órdenes. Gestionar Grupo 1 (PROCESAR): comprobar popup y llegada directa a Cobranza; no debe crear cargo anticipado. Gestionar Grupo 2 (PREANÁLISIS): comprobar llegada a Órdenes en Análisis.
2. Escribir una estimación en Grupo 2 y guardar. Recargar para confirmar persistencia. Devolver primero a Comercial; comprobar que Servicio al Cliente no lo reciba. En un segundo caso ficticio autorizado probar el destino inverso, sin duplicar la venta existente.
3. Proponer el honorario total de la venta ficticia (USD 57,50), rechazar y luego aceptar con evidencia/observación distintas. Verificar en historial ambas decisiones, fechas, responsables y archivos. Si corresponde anticipo, comprobar una única cuenta en Cartera.
4. Registrar pagos únicamente sobre casos ficticios, desde el mecanismo vigente de Cobranza. Comprobar bloqueo con pago inexistente, parcial, no confirmado y anulado. Confirmar el 100 % y comprobar que no haya traslado automático.
5. Pulsar Enviar a Análisis manualmente. Verificar Órdenes Aceptadas, asignación, conservación de venta/orden y rechazo de envíos repetidos. Grupo 1 debe permitir ese envío sin pago.
6. Registrar número de trámite y enviar a Seguimiento. Verificar vínculo único, fecha/responsable, registro de historial y que no se finalice.
7. Con una contestación real/de prueba autorizada, verificar CONTESTACIÓN. Guardar fecha de acreditación sin cerrar. Finalizar orden manualmente con el perfil operativo y verificar cierre conjunto e historial. No inventar una contestación durante estas pruebas.
8. Repetir las rutas y restricciones con los otros cinco servicios ficticios y cada perfil/asignación. Comprobar que ventas históricas y otros módulos conservan su comportamiento.

Estos pasos de persistencia, pagos, worker, permisos por sesión y no regresión por pantallas **no se ejecutaron**: requieren la migración y escrituras SQL, expresamente prohibidas durante esta ampliación. Las 23 comprobaciones de la auditoría previa no validan estas etapas nuevas. No declarar el flujo integral verificado en base a compilación y pruebas de reglas.
