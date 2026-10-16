# CRM ↔ Efact — preparación con los contratos disponibles

Revisión e implementación local del 15/10/2026. Se contrastaron los archivos de integración con las solicitudes y ejemplos aportados, especialmente los adjuntos del plan maestro, Fase 1.5 e implementación completa. Los ejemplos sirven para preparar y probar componentes; no acreditan autenticación, catálogos completos ni funcionamiento externo.

## Qué existía y qué se completó

| Área | Ya estaba implementado | Completado en esta revisión | Pendiente real |
|---|---|---|---|
| Registro | JSON existente, lectura de ambos IDs, estados de alta/existente/desconocido/error, reserva durable y duplicados | Se conservó; no hacía falta otro servicio | Autorizar POST y confirmar reconciliación tras timeout. El recorrido actual de Clientes revisa vínculos y no crea usuarios externos |
| Búsqueda | GET por documento exacto, resultados vacíos/múltiples/contradictorios, candidato sin asociación débil | Se conservó; la búsqueda no es un desarrollo pendiente | Cuenta/acceso de prueba y cómo verificar tipo documental, vendedor y ámbito de IDs para vincular un usuario existente |
| Saldo | DTO, cero frente a desconocido, cuenta coincidente, fecha y cantidad de historial | El panel presenta fecha de última recarga y cantidad de registros cuando vienen informados | Acceso API; el esquema de las filas de historial sigue sin documentarse y no se inventó |
| Solicitud de recarga | JSON de documentos/monto/características, correspondencia de plan explícita, purchaseId/idReporte, reserva y no reenvío | Se conservó; no se reconstruyó | Correspondencia autorizada de planes/precios y POST específico |
| Seguimiento de recarga | Estado, aprobación, saldo aplicado, documentos, monto, saldo actual, factura y evidencia | Conserva idReporte opcional; rechaza su tipo/valor inválido; panel muestra documentos, monto y código de factura y detecta reportes contradictorios | Cuenta/compra de prueba y acceso confirmado |
| Creación de firma | Campos permitidos, preparación JSON/Base64 y parser de respuesta con solicitudId/idReporte/importes | Descriptor local con ruta documentada, idUsuario, copia de la operación y huella canónica del cuerpo | Tipos/catálogos, requisitos por solicitante y formatos documentales. `ListaParaEnviar` permanece false y no se reserva ni envía |
| Pago de firma | JSON, origen durable de solicitud, pertenencia al cliente/venta, reserva y prevención de duplicados | Se conservó | Cuenta/solicitud verificadas, acceso y autorización POST |
| Estado del pago | Solicitud/usuario verificados, pago y BackOffice separados, fechas y evidencia | Conserva idReporte opcional y lo contrasta con el registro antes de mostrar o guardar seguimiento | Prueba externa autorizada |
| Uanataca | Estado de proveedor separado de pago y BackOffice | Conserva created y providerStatusText opcionales; el panel muestra el texto del estado | Confirmar permisos y efectos: el ejemplo indica sincronización y contiene created. No asumir que este GET carece de efectos |
| Emisión de factura | JSON de cliente/detalles/formaPago, comprobación de importes CRM, saldo explícito, requestId estable, IDs y estado SRI | Se conservó; no faltaba reconstruir emisión | Consumo documental, otros valores de formaPago, descuentos/redondeos y autorización POST |
| Operaciones guardadas | Repositorio SQL y listado por cliente/venta con permisos | Se separó el listado local de los permisos de API. Puede prepararse sin autenticación externa, manteniendo entorno local, sesión, ambiente, permisos e identidad | Con la configuración actual ausente/desactivada no se habilita automáticamente. No se inspeccionó SQL en esta revisión |

Además, se corrigió la aceptación accidental de un salto de línea final en purchaseId y número de comprobante. Las respuestas incompletas o contradictorias no se convierten en aprobaciones. Los campos opcionales ausentes/null continúan siendo opcionales; un identificador presente e inválido no se acepta como válido.

## Controles que deben permanecer bloqueados

La clasificación anterior mezclaba desarrollo local con activación externa. Registro, búsqueda, saldo, recargas, pagos, estados y emisión tienen componentes locales preparados; la falta de credenciales no impide probarlos con simulaciones. Esto no autoriza su ejecución real.

- Todas las escrituras externas permanecen bloqueadas por la fábrica. La creación de firma conserva además el bloqueo por contrato incompleto.
- Cada consulta externa mantiene su bandera independiente. Habilitar saldo no habilita pagos, Uanataca, compras ni emisión.
- Ver operaciones guardadas deja de depender de las banderas externas; su manejador revalida contexto local, sesión, ambiente, permisos de cliente/venta/modo y vínculo confirmado antes de consultar el repositorio. No hace HTTP.
- Los botones de saldo/estado externo conservan sus permisos propios aunque el listado local esté disponible.
- No se libera una reserva desconocida ni se genera otro requestId para repetir un POST. No se cambia un saldo desconocido por cero ni Uanataca APPROVED por pago aprobado.

## Configuración y conexiones futuras

Se conservan `EfactAmbiente`, la base confirmada y las banderas existentes sin modificar Web.config. El transporte ya recibe HttpClient y los servicios reciben IEfactApiTransporte; el mecanismo de autenticación confirmado podrá incorporarse en ese límite, sin rehacer ventas ni los parsers. Actualmente no se agregó ningún login, token, cookie o cabecera supuestos. Solo se admite la base HTTPS conocida; una URL de otro ambiente requiere confirmación y autorización explícitas.

Las opciones de dominio no confirmadas siguen sin valores inventados. La correspondencia de plan y el consumo documental se reciben explícitamente; el constructor de factura mantiene únicamente el alcance de los ejemplos y de los importes existentes. No se añadieron controles de compra/pago/emisión activos ni adaptadores automáticos desde Venta.

## Información concreta pendiente de Efact

1. URL/ambiente, cuenta y operaciones ficticias autorizadas; autenticación por endpoint, obtención/renovación de credenciales técnicas, permisos y ámbito. El correo/contraseña del aliado no especifica este contrato.
2. Cómo acreditar idVendedor, tipo documental y titularidad en usuarios existentes; ámbito de unicidad/tenant de los identificadores y procedimiento de recuperación tras un POST incierto.
3. Firma: tipos y catálogos de los campos ya conocidos, obligatoriedad por persona/representante, formato de fecha, MIME/tamaños/documentos requeridos. No hace falta volver a solicitar nombres de campos o rutas ya aportados.
4. Si Uanataca estado solo consulta o también sincroniza/crea recursos, qué significa created y qué permisos/efectos tiene.
5. Correspondencia de planes/precios; consumo de documentos por emisión; valores exactos adicionales de formaPago y reglas de descuentos/redondeo.
6. Esquema de cada elemento de historial y consultas de recuperación por requestId/referencia cuando no se recibió purchaseId o solicitudId.

## Verificación realizada

- `Run-EfactIntegracionChecks.ps1`: **308 comprobaciones simuladas aprobadas**: 70 de transporte/panel/acceso, 34 de operaciones, 79 de documentos/facturas y 125 de firma/pagos/evidencias.
- `Run-EfactRegistroClienteChecks.ps1`: **213 comprobaciones aprobadas**.
- Total: **521 comprobaciones simuladas**, 42 más que las 479 anteriores: 9 de documentos, 22 de firma y 11 de panel. Incluyen separación de permisos, preparación sin HTTP, campos opcionales, identificadores inválidos y reportes contradictorios. No son pruebas de API ni de SQL reales.
- Compilación Debug: aprobada.
- Las 35 comprobaciones SQL y 354 de paquetes corresponden a verificaciones anteriores; no se repitieron ni se suman al total actual. No cambió el código ni los ejecutores de paquetes.
- Web.config conserva su hash inicial. No se ejecutó SQL, HTTP real, scripts de instalación, cambios a datos, instalaciones de dependencias ni operaciones Git de escritura. Los cambios se limitaron a la integración Efact, sus pruebas y este informe.

La navegación y las API reales siguen pendientes de validación autorizada. No se declara completada la Fase 1 ni activada producción. Esta revisión deja componentes y datos de respuesta más completos sin reconstruir los procesos existentes.
