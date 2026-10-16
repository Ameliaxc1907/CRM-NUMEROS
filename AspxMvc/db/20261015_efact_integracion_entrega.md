# CRM ↔ Efact: entrega consolidada del 15/10/2026

## Alcance y estado

Se conservaron el registro/búsqueda existentes y los procesos CRM. Se añadieron servicios aislados de saldo, recargas, seguimiento, firma/pago y emisión; una reserva persistente por operación; y consultas en las pantallas existentes. No se ejecutó SQL, ni siquiera consultas de lectura, durante esta entrega. No se realizaron solicitudes HTTP reales, cambios a Web.config, instalaciones de paquetes ni operaciones Git de escritura.

| Funcionalidad | Clasificación | Evidencia y límite |
|---|---|---|
| Registro/búsqueda | Implementada pero pendiente de prueba externa | Se conservan los componentes y las 213 comprobaciones simuladas. Búsqueda no vincula sin identidad/tipo/vendedor verificables y nunca autoriza alta a partir de lista vacía. El adaptador actual sigue en revisión; no invoca POST reales. |
| Saldo documental | Implementada pero pendiente de prueba externa | GET, identidad estricta, saldo cero diferente de error, fecha/historial y aviso de PAQUETE DE FACTURACION; sin descuentos locales de documentos. |
| Compra de paquetes | Implementada pero pendiente de prueba externa y SQL | Builder, POST aislado, purchaseId, reserva, huella y reapertura sin segundo POST; exige correspondencia explícita del plan y precio vigente, no inventa precios. |
| Seguimiento de recarga | Implementada pero pendiente de prueba externa y SQL | Compra pendiente, aprobada, saldo aplicado, saldo actual y factura autorizada son datos independientes. IDs contradictorios o respuesta incompleta no confirman. |
| Solicitud de firma | Bloqueada por contrato | Allowlist de campos aportados, preparación de JSON/documentos y parser de respuesta implementados. El envío permanece bloqueado: faltan tipos/catálogos, obligatoriedad por solicitante y formatos/tamaños documentales. No se completa información por suposición. |
| Solicitud de pago de firma | Implementada pero pendiente de prueba externa y SQL | Requiere solicitud de firma durable del mismo cliente, cuenta y venta; reserva previa al POST, solicitudId exacto, URL HTTPS de checkout validada. No abre enlaces ni efectúa pagos automáticamente. |
| Estado de pago/BackOffice/Uanataca | Implementada pero pendiente de prueba externa | GETs y estados separados; APPROVED de Uanataca no modifica pago ni Cobranzas. La afirmación de acceso anónimo del proveedor sigue sin prueba real. |
| Emisión de factura | Implementada pero pendiente de prueba externa y SQL | JSON, detalles, saldo previo, clave canónica por factura, requestId/huella estables y distinción guardada/autorizada/desconocida. Solo formaPago=efectivo del ejemplo; otros valores, descuento distinto de cero, redondeos ambiguos y consumo documental sin confirmar se bloquean. |
| Persistencia de operaciones | Implementada pero pendiente de instalación y prueba SQL real | Script 002 manual, 33 columnas, PK/índice local/FK al vínculo, estados independientes, consulta posterior y reservas conservadas tras incertidumbre. Pruebas nuevas en memoria; no sustituyen SQL real. |
| Panel y evidencias | Implementada y verificada localmente mediante compilación y simulaciones | Solo consultas; sin botones de compra/pago/emisión. Saldo y estados por cliente/venta, contexto firmado y permisos actuales. PNG/JPEG con vista previa; SVG solo descarga protegida, nunca HTML inline. Prueba interactiva completa en navegador pendiente. |

Ninguna funcionalidad nueva se declara operativa contra Efact real. No hay funcionalidades externas de escritura activadas. La creación completa de firma y el mapeo definitivo de los demás medios de pago siguen pendientes de desarrollo una vez recibido el contrato faltante.

## Rutas implementadas

Base reutilizada del código: `https://efact.numericasoftware.com/`. Es un destino existente, no un sandbox acreditado.

| Método | Ruta | Estado de validación |
|---|---|---|
| POST | `/api/register` | Existente, conservada y simulada; sin prueba real en estas entregas. |
| GET | `/api/usuarios-admin/buscar-id?valor={valor}` | Contrato aportado, validación simulada, desactivada. |
| GET | `/api/documentos/compra?idUsuario={idUsuario}` | Contrato aportado, pruebas simuladas. |
| POST | `/api/documentos/solicitud-recarga-backoffice?idUsuario={idUsuario}` | Contrato aportado, pruebas simuladas; nunca envío real. |
| GET | `/api/documentos/recargas/{purchaseId}?idUsuario={idUsuario}` | Contrato aportado, pruebas simuladas. |
| POST | `/api/mobile/e-rubrica/solicitudes/transferencia-numeros-one?idUsuario={idUsuario}` | Ruta aportada y parser/preparación probados; POST bloqueado por contrato incompleto. |
| POST | `/api/mobile/e-rubrica/solicitudes/pago` | Contrato aportado, pruebas simuladas con reserva y origen verificado. |
| GET | `/api/mobile/e-rubrica/solicitudes/{solicitudId}/estado-pago?idUsuario={idUsuario}` | Contrato aportado, pruebas simuladas. |
| GET | `/api/e-rubrica/uanataca/solicitudes/{solicitudId}/estado` | Contrato aportado, pruebas simuladas; anonimato sin verificar. |
| POST | `/api/Facturas/emitir` | Contrato aportado, pruebas simuladas; sin emisión real. |

Verificar una ruta en el código y sus simulaciones no acredita disponibilidad, certificado, autenticación, permisos o efectos reales del servidor externo.

## Seguridad y consistencia

- El transporte nuevo acepta únicamente la base HTTPS existente y rutas/métodos documentados. No sigue redirecciones ni comparte cookies; timeout total de 30 segundos, UTF-8 estricto y cotas locales de 8 MiB por solicitud/4 MiB por respuesta. No registra URL con documento, cuerpos, contraseñas, tokens ni Base64.
- La fábrica utilizada por la interfaz mantiene escrituras desactivadas incluso si se agregan settings. Sin todos los requisitos de lectura local confirmados, tampoco consulta HTTP ni reservas SQL.
- Cada operación debe pertenecer a un vínculo Efact confirmado y vigente, al cliente y a su venta/factura local. La clave lógica es estable por venta para recarga, por factura local para emisión y por solicitud de firma para pago; otra clave/requestId no permite duplicar esas operaciones. La recarga única por venta es una guarda local de esta nueva API, no una modificación de las reglas de Venta ni una afirmación sobre cardinalidad externa.
- La reserva se confirma en SQL antes del POST y no mantiene una transacción durante HTTP. RequestId, hash SHA256 canónico y cuenta no cambian al reabrir. ENVIANDO, error, pendiente o resultado desconocido no permiten un nuevo POST automático. No se inventa idempotencia del servidor Efact.
- El ledger guarda IDs y campos escalares; no guarda el JSON original, biometría, Base64, contraseñas ni URLs de checkout. Estas URL pueden contener tokens y son efímeras: su recuperación después de cerrar el proceso requiere un contrato adicional.
- El seguimiento actualiza solo últimos estados/indicadores observados y fechas; conserva IDs, requestId, hash y estado original del POST. `EstadoFirma`, `EstadoPago`, `EstadoBackOffice` y `EstadoExterno` (Uanataca para firma) son independientes. No son movimientos financieros del CRM ni un historial completo de transiciones. El orden/monotonicidad del estado externo no se presume.
- Panel y descarga se limitan a la venta abierta; revalidan cliente, vínculo, usuario activo, roles de consulta actuales y servicio. El token de descarga está protegido con MachineKey, vinculado al usuario y vence en diez minutos. Se vuelve a consultar la evidencia, sin usar Session/ViewState como almacenamiento de documentos. SVG se sirve como attachment/octet-stream con nosniff y CSP; PNG/JPEG tienen límites de tamaño y dimensiones antes de decodificar.
- Las cotas de evidencia (1 MiB y 4096 px por dimensión) y de transporte son defensivas locales; no se presentan como límites publicados por Efact.

## Persistencia e instalación manual

1. `20261015_001_vinculo_cliente_efact.sql` **ya fue instalado y validado en la fase anterior; no volver a ejecutarlo para esta entrega**. Sus 39 pruebas SQL previas usaron datos ficticios y Efact simulado. No se repitieron.
2. Revisar `20261015_002_operaciones_efact.sql` y ejecutarlo manualmente en la base local autorizada. Es incremental/idempotente, crea solo EfactOperacion si falta y rechaza estructura incompatible. No modifica las tablas o datos existentes. Sus IDs externos no tienen unicidad global inventada.
3. Verificar la instalación mediante lecturas autorizadas y ejecutar posteriormente pruebas SQL reales con datos ficticios y limpieza aprobada. Nada de esto se ejecutó automáticamente. El repositorio deshabilita operaciones cuando la estructura no está instalada o no coincide.
4. El antiguo harness SQL se adaptó para aceptar únicamente la FK esperada del ledger; su limpieza aborta si encuentra operaciones dependientes y no las borra. La adaptación solo se compiló/analizó offline; su ejecución real queda pendiente.

El esquema existente se inspeccionó desde modelos y scripts del repositorio: las estructuras previas de facturación/gestión no ofrecen la reserva por requestId/huella ni los estados externos requeridos. Por eso se añadió el ledger separado. No se afirma haber vuelto a inspeccionar el esquema instalado en esta entrega.

## Clientes históricos

Se conserva el reporte `20261015_efact_fase15_reconciliacion.md` como procedimiento interno de revisión de 5411, 5415 y 5416. Su última verificación encontró documentos únicos con formato válido y credenciales previas, sin IDs externos verificables; el texto de referencia del 5411 no es un ID. No se leyeron de nuevo ni se modificaron sus datos en esta entrega.

No registrar nuevas cuentas para resolver estos antecedentes. Confirmar identidad completa, vendedor y ámbito externo; presentar cada propuesta de asociación concreta y obtener autorización antes de cualquier escritura. Nombre/correo/credenciales no sustituyen esa verificación.

## Activación posterior: condiciones exactas

1. Instalar/revisar manualmente 002 y aprobar pruebas SQL reales del ledger, incluida concurrencia entre procesos y recuperación tras cierre.
2. Identificar un ambiente de pruebas autorizado, certificado y permisos por endpoint. El código no configura autenticación de API. La contraseña de registro no es autenticación. Si se requiere token/cabecera, implementar el mecanismo confirmado antes de habilitar tráfico; no inventarlo ni reutilizar credenciales de clientes.
3. Reconciliar los tres históricos y confirmar el ámbito de idUsuario/idVendedor. Resolver tipos/catálogos/documentos de firma, mapping de planes/precios, consumo documental, medios de pago, descuentos/redondeos y consultas de recuperación de escrituras ambiguas.
4. Autorizar primero pruebas externas de lectura. Solo si Efact confirma expresamente el acceso anónimo a las rutas probadas, un responsable puede configurar fuera de esta entrega: `EfactAmbiente` con el ambiente real, `EfactApiBaseConfirmada` con la base existente confirmada, y los booleanos `EfactApiLecturasLocalHabilitadas`, `EfactApiAmbientePruebasConfirmado`, `EfactApiAccesoAnonimoConfirmado`. La fábrica también exige sesión/petición/SQL locales. Ninguno de estos settings fue agregado. Un sandbox con otra base necesita ajuste explícito y revisado de la allowlist; no se admite por un valor arbitrario de configuración.
5. La búsqueda de clientes conserva sus requisitos separados de la Fase 1.5. No es necesario habilitar el registro global para verificar componentes aislados.
6. Autorizar por separado cada primera compra/firma/pago/emisión con datos ficticios y efectos conocidos. Las escrituras no se habilitan agregando settings: requieren una intervención explícita posterior en la fábrica, controles por operación y conexión segura al formulario revisado. Esta entrega no crea botones de escritura externos.
7. Después de un timeout no repetir POST por intuición. Usar seguimiento por purchaseId/solicitudId si se conservaron. La recuperación de un intento sin ID, especialmente emisión por requestId, sigue pendiente de contrato; el intento permanece bloqueado.

## Archivos de esta entrega

- `Clases/EfactApiTransporte.cs`: transporte, fábrica desactivada y autorización de consulta por venta.
- `Clases/EfactOperacionRepositorio.cs`: reserva, persistencia, idempotencia y seguimiento.
- `Clases/EfactDocumentosService.cs`: saldo/recargas/emisión.
- `Clases/EfactFirmaService.cs`, `Clases/EfactEvidenciaValidacion.cs`: firma/pago/proveedor y documentos.
- `Controls/EfactIntegracionPanel.ascx` y `.ascx.cs`: consultas en las pantallas actuales.
- `GestionTributaria/EfactEvidencia.ashx` y `.ashx.cs`: descarga protegida y efímera.
- `GestionTributaria/FacturacionElectronica.aspx`, `.aspx.cs`, `firmaelectronica.aspx`, `.aspx.cs`: únicamente inclusión/contexto del panel y soporte async.
- `AspxMvc.csproj`: inclusión de los archivos y referencia framework System.Drawing; sin NuGet nuevo.
- `db/20261015_002_operaciones_efact.sql` y este informe.
- `tests/EfactIntegracionChecks.cs`, `EfactOperacionesChecks.cs`, `EfactDocumentosChecks.cs`, `EfactFirmaChecks.cs`, `Run-EfactIntegracionChecks.ps1`: simulaciones y compilación aislada.
- `tests/EfactPersistenciaSqlChecks.cs`: compatibilidad defensiva con la FK nueva, sin ejecución SQL.

## Verificación

- Debug: **correcto**, incluyendo panel, handler y servicios nuevos.
- `Run-EfactIntegracionChecks.ps1 -CompileMarkup`: **246 comprobaciones simuladas correctas**: 39 de transporte/acceso/panel, 34 de operaciones/persistencia en memoria, 70 de documentos/recargas/facturas y 103 de firma/pago/evidencias.
- `Run-EfactRegistroClienteChecks.ps1`: **213 comprobaciones correctas** de registro, búsqueda y continuidad de Clientes. Total de las dos suites: **459**. No se suman las 39 pruebas SQL de la fase anterior, que no se repitieron.
- Clientes.aspx, FacturacionElectronica.aspx, firmaelectronica.aspx, panel ASCX, historial y handler: compilación aislada correcta sin ejecutar Page_Load ni procesos CRM. Se conserva la advertencia previa de dependencia System.Net.Http.
- Script 002, consultas del repositorio, SQL dinámico parametrizado de factura, autorización de descarga y preflight/limpieza adaptados: análisis sintáctico offline ScriptDom sin errores. El harness SQL adaptado también compila sin abrir conexión.
- `git status` y `git diff` revisados; `git diff --check` sin errores. Los archivos protegidos de Venta, Análisis, Cobranzas, Renovaciones y Nómina no tienen cambios nuevos.
- Web.config conserva el SHA256 previo `842529079C9742C701EAB37533A1BC0E6ABA521CECACD43DBE621E37E5ECBD98`. La modificación que ya figuraba en Git es preexistente y se respetó.
- **API real: ninguna prueba. SQL real en esta entrega: ninguna consulta/escritura.** No se tocó información de clientes históricos ni se crearon compras, firmas, pagos o facturas reales.
- Pendientes funcionales: navegador autenticado completo; SQL real del ledger instalado; dos procesos independientes concurrentes sobre esa persistencia; pruebas externas autorizadas y recuperación documentada tras resultado desconocido.

La suite previa de paquetes conserva la limitación de dependencia ausente en su ejecutor. No se modificó para ocultar ese fallo. No se declara aprobada una regresión completa de todos los módulos ni una prueba funcional real desde navegador/API/SQL.
