# Validación local — Devolución IVA Tercera Edad

> Este documento registra la auditoría anterior y sus 23 pruebas sobre el flujo previo. La ampliación posterior, su migración manual y las pruebas todavía pendientes se describen en `IMPLEMENTACION_ORDENES_DEVOLUCIONES.md`. El envío después del pago ahora es manual; no se debe usar este informe anterior como validación del nuevo flujo integral.

Revisión: 8 de octubre de 2026. Base utilizada: `localhost / db_aab800_numerosacesores`.

## Resultado de la revisión

**El flujo completo solicitado todavía no está implementado.** Las pruebas confirman la clasificación, creación de órdenes, bloqueo por pago de Grupo 2 y cambios manuales de estado. No confirman una automatización integral ni una venta/pago realizados mediante el navegador.

La preparación añadió únicamente clientes, periodicidades, ventas y órdenes ficticias. No cambió lógica de la aplicación, usuarios, permisos ni datos de clientes reales. Los pagos simulados de la validación se eliminaron al terminar.

## Casos preparados

| Dato | Grupo 1 | Grupo 2 |
|---|---|---|
| Cliente | PRUEBA LOCAL IVA TERCERA EDAD GRUPO 1 20261008 | PRUEBA LOCAL IVA TERCERA EDAD GRUPO 2 20261008 |
| ID cliente | 5413 | 5414 |
| Proceso | PRUEBA-IVA-G1-20261008 | PRUEBA-IVA-G2-20261008 |
| ID venta | 2118 | 2119 |
| ID orden | 3 | 4 |
| Estado de la orden | PROCESAR | PREANALISIS |
| Pago | PENDIENTE, sin pagos | PENDIENTE, sin pagos |
| Vendedor | Vendedor comercial existente | OFICINA |
| Periodicidad | MENSUAL | MENSUAL |
| Período inicial | Agosto 2026 | Agosto 2026 |
| Siguiente período calculado en octubre | Septiembre 2026 | Septiembre 2026 |
| Honorario ficticio sin IVA | USD 50.00 | USD 50.00 |
| IVA / total ficticio | USD 7.50 / USD 57.50 | USD 7.50 / USD 57.50 |
| Valor solicitado ficticio | USD 500.00 | USD 750.00 |

Los importes son ejemplos de prueba. **Valor solicitado no equivale a resultado del preanálisis**. Los campos de resultado existentes en BD no tienen actualmente una acción de captura/envío en la pantalla.

## Flujo requerido desde la venta

### Grupo 2

1. Registrar el servicio, cliente, vendedor o condición de oficina, periodicidad y período inicial.
2. En el mes que corresponda, generar una alerta para Análisis y la gestión de preanálisis.
3. Análisis determina el valor recuperable y el precio del servicio, y envía esos dos valores al vendedor; para clientes de oficina, a Servicio al Cliente.
4. Vendedor/Servicio al Cliente confirma la aceptación y gestiona el pago.
5. Cobranzas confirma el pago del servicio.
6. El sistema habilita/carga la orden para procesamiento.
7. Análisis gestiona el trámite y finaliza el período.

### Grupo 1

1. Registrar el servicio, cliente clasificado como Grupo 1, periodicidad y período inicial.
2. Al corresponder el período, generar automáticamente la orden de trabajo y enviarla a procesamiento.
3. Gestionar el trámite y registrar la resolución/acreditación.
4. Cobrar el servicio después de ese evento, sin exigir pago anticipado.

## Cómo comprobar lo disponible ahora

### Desde Venta Devoluciones

La pantalla corresponde a `GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES`, accesible mediante Venta Devoluciones.

1. Seleccionar uno de los clientes ficticios anteriores. Ya están clasificados: no hay un selector de grupo en esta venta. Los clientes nuevos del servicio se registran como Grupo 2; no se reclasificaron clientes reales como Grupo 1.
2. Elegir **DEVOLUCION IVA TERCERA EDAD**, completar fechas, período, periodicidad y los requisitos del formulario.
3. Para ensayar sin pago anticipado, seleccionar **SIN ANTICIPO**. Las condiciones de contado/crédito conservan su validación general de banco y comprobante; no se implementó una excepción automática de condiciones por grupo.
4. Usar un número de proceso nuevo, distinto de los dos procesos ya creados. Por ejemplo, añadir `-VENTA` al identificador del grupo. Esto registra una venta adicional de prueba y evita duplicados.
5. Grupo 1: usar **PROCESAR**. Grupo 2: usar **PREANALISIS**. Intentar PROCESAR directamente para Grupo 2 debe mostrar el bloqueo de preanálisis/pago confirmado.
6. Revisar el proceso en **Análisis → Órdenes Devoluciones**. Las órdenes se excluyen expresamente de la bandeja general **Análisis → Flujo**.

Los casos iniciales 2118/2119 fueron insertados por el script, no por esta interfaz. La comprobación completa del formulario queda para la prueba manual del usuario.

### Grupo 1 ya preparado

1. En Órdenes Devoluciones, buscar `PRUEBA-IVA-G1-20261008`.
2. Debe aparecer en PROCESAR aunque el pago esté pendiente.
3. Asignar el responsable y gestionar el trámite.
4. El cambio a FINALIZADO actualiza el estado de la venta y la fecha de finalización sin requerir pago previo.
5. La implementación actual permite ese cambio de estado sin comprobar específicamente una resolución/acreditación. No debe confundirse FINALIZADO con una validación documental de esos eventos.
6. Cobranzas conserva sus reglas generales de disponibilidad, solicitud comercial aceptada/acuerdo de pago y contratos; no existe una condición específica de cobro por resolución/acreditación de Grupo 1.

### Grupo 2 ya preparado

1. Buscar `PRUEBA-IVA-G2-20261008` en Órdenes Devoluciones. Debe aparecer en PREANALISIS.
2. Intentar cambiar a PROCESAR sin pago: debe rechazarse y conservar PREANALISIS.
3. El popup **Devolver** permite enviar una observación a Comercial o Servicio al Cliente. Para este caso de OFICINA, seleccionar Servicio al Cliente. Se pueden comunicar importes en el texto, pero esto **no constituye una captura estructurada ni un envío específico de resultados de preanálisis**.
4. Un pago parcial, un importe completo sin EstadoPago=PAGADA, o un pago anulado no deben habilitar PROCESAR.
5. Con pago total registrado y EstadoPago=PAGADA, el cambio manual a PROCESAR sí se permite.
6. Confirmar el pago no cambia automáticamente PREANALISIS a PROCESAR. Debe hacerse manualmente desde la orden.
7. El módulo de Cobranzas actual no contempla específicamente el cobro previo de este grupo: la disponibilidad de las ventas depende de finalización/solicitud aceptada o acuerdo de pago. Esta integración debe completarse para validar el ciclo normal por pantallas, sin simulaciones SQL.

### Periodicidad

En `GestionTributaria/Renovacion.aspx` existe detección de renovaciones pendientes y una acción **Generar** manual. Se comprobó que agosto + periodicidad mensual produce septiembre como período pendiente en octubre.

Esta pantalla no distingue los grupos ni genera automáticamente su alerta/orden de devolución. El registro de renovación tampoco conecta con la creación de órdenes de este flujo. No debe utilizarse como prueba de automatización ya terminada.

## Comprobaciones ejecutadas

Ejecutor: `tests/Run-IvaTerceraEdadLocalChecks.ps1`. Resultado: **23 comprobaciones locales aprobadas**, además de compilación del proyecto.

Se invocaron los métodos reales de clasificación, creación de órdenes, consulta de bandeja, cambio de estados, actualización de EstadoPago y cálculo de período de renovación.

Se simularon pagos sobre una cartera temporal únicamente de la venta ficticia 2119. No se invocó RegistrarPago de la interfaz, porque ejecuta una sincronización general de cartera que también actualiza otros documentos locales. Los pagos/documento temporales se eliminaron y ambos casos quedaron en sus estados iniciales para la revisión manual.

El ejecutor rechaza conexiones fuera de localhost y rechaza casos con estados modificados o pagos previos para proteger las pruebas manuales del usuario. El script de datos es `db/pruebas_iva_tercera_edad_local.sql`, con comprobación de servidor/base y sin reclasificar clientes reales.

## Pendientes para cumplir el flujo completo

1. Generación automática por periodicidad, con alerta/preanálisis para Grupo 2 y orden directa para Grupo 1; control de períodos ya generados para evitar duplicados.
2. Captura y envío de los valores recuperable y del servicio, con destinatario vendedor/Servicio al Cliente según corresponda.
3. Integración del prepago de Grupo 2 con Cobranzas y carga automática de la orden después de confirmar el pago.
4. Registro/validación de resolución o acreditación y habilitación del cobro posterior para Grupo 1.
5. Comprobación integral por pantallas, perfiles y renovación, una vez implementados esos puntos.

## Referencias de código revisadas

- `GestionTributaria/GTVENTAS.MultiServicio.cs`: registro de ventas, conservación del grupo existente, clasificación de nuevos clientes como Grupo 2 y rechazo de PROCESAR directo para Grupo 2.
- `GestionTributaria/OrdenesDevolucionesService.cs`: creación de órdenes, consulta, cambios manuales de estado y comprobación de pago total de Grupo 2.
- `GestionTributaria/VentasFlujoService.cs`: enrutamiento de la venta de devolución y actualización de EstadoPago.
- `GestionTributaria/ordenesdevoluciones.aspx`: estados y popup Devolver, sin campos de resultado de preanálisis.
- `GestionTributaria/PrincipalFlujo.aspx.cs`: exclusión de ventas que ya tienen una orden de devolución.
- `GestionTributaria/Renovacion.aspx.cs`: detección por periodicidad y generación manual de renovación.
- `Clases/CobranzaDataAccess.cs`: disponibilidad de cartera, registro de pagos y actualización del estado de pago.
