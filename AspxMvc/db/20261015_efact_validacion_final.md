# CRM ↔ Efact — validación final y activación controlada

Fecha de trabajo: 15/10/2026 (America/Guayaquil). Objetivo de entrega: 16/10/2026.

## Hallazgo SQL y corrección manual

La inspección real, exclusivamente de lectura, encontró que la instalación de `dbo.EfactOperacion` tenía 32 columnas y no incluía `UltimaConsultaUtc`. El repositorio entregado espera 33 columnas y respondió `Disponible=false`, bloqueando operaciones antes de HTTP. PK, índice único local, FK al vínculo y cinco restricciones estaban habilitados y coincidían con el código; no había triggers en las tablas involucradas.

Se preparó `20261015_003_operaciones_efact_ultima_consulta.sql`, que solo añade `UltimaConsultaUtc datetime2(3) NULL` si falta y valida sus propiedades. No se volvió a ejecutar 001/002 ni se ejecutó el 003 desde Codex. El usuario confirmó su ejecución manual. La lectura posterior verificó las 33 columnas, la columna exacta `datetime2(3) NULL` y `EfactOperacionRepositorio.Disponible=true` contra la base y máquina locales.

Las dos conexiones se comprobaron contra `localhost/db_aab800_numerosacesores` y la máquina local. La base contiene clientes reales, por lo que cualquier escritura de prueba requiere autorización concreta, filas ficticias identificadas y limpieza verificable; no se considera una base físicamente aislada por el hecho de ser local.

## Tabla de funcionalidades

| Funcionalidad | Implementación | Pruebas locales | HTTP real funcional | Bloqueo actual | Acción necesaria para habilitar |
|---|---|---|---|---|---|
| Registro | Existente conservada; adaptador aislado | Simulaciones de IDs, estados, duplicados y timeout | No | Identidad, ambiente/acceso y recuperación de resultado incierto sin confirmar | Reconciliar cuentas y aprobar prueba POST específica; no activar globalmente |
| Búsqueda | Preparada, solo lectura | Exacta, vacía, múltiple, contradictoria e incompleta | No | No hay cuenta de prueba autorizada; falta idVendedor/tipo verificables | Confirmar acceso por endpoint y cuenta de prueba; activar solo búsqueda |
| Saldo documental | Implementada, solo lectura | Saldo cero, identidad, respuesta incompleta y errores | No | Cuenta vinculada y acceso API no confirmados | Autorizar cuenta de prueba y activar exclusivamente saldo |
| Compra de documentos | Implementada con reserva durable | Simulación de JSON/precio/plan; SQL real de purchaseId, concurrencia y no reenvío aprobado | No | No autorizada; correspondencia de plan/precio externa pendiente | Confirmar plan y autorizar POST concreto; escritura sigue bloqueada |
| Seguimiento de recargas | Implementado | IDs, aprobación/saldo/factura separados y evidencia | No | Falta purchaseId de prueba autorizado | Autorizar compra de prueba existente y activar solo seguimiento |
| Creación de firma | Preparación y parser; envío bloqueado | Allowlist, documentos y respuestas | No | Faltan tipos/catálogos y matriz documental por solicitante | Completar contrato antes de habilitar una creación |
| Pago de firma | Implementado con origen y reserva | Propietario, solicitudId, enlace, timeout y duplicados | No | Solicitud de prueba verificada y autorización POST ausentes | Confirmar origen durable y efecto del endpoint; autorizar prueba específica |
| Seguimiento de pago | Implementado, solo lectura | Estado/pago/BackOffice independientes | No | Falta solicitud/cuenta de prueba con acceso confirmado | Activar solo esta consulta tras autorización |
| Estado Uanataca | Implementado, solo lectura | APPROVED nunca implica pago | No | Acceso anónimo afirmado, no verificado; falta solicitud de prueba | Confirmar permiso y solicitud autorizada; habilitar solo Uanataca |
| Emisión de facturas | Implementada para contrato limitado | Simulación de saldo/requestId/timeout/SRI; SQL real de codfactura y pertenencia aprobado | No | No autorizada; consumo documental, descuentos/redondeos y formaPago adicionales pendientes | Validar cuenta/contrato y autorizar una emisión concreta; sin botón externo activo |

Todos los componentes siguen desactivados por defecto. Simulación aprobada no equivale a funcionamiento externo verificado. La consulta de un estado no ejecuta compras, pagos, firmas, registros ni facturas.

## Conectividad real verificada

Ver `20261015_efact_conectividad_validacion.md`: DNS y TCP 443 correctos, TLS 1.3 y certificado aceptado con validación de confianza y nombre predeterminadas. HEAD a la raíz devolvió 405; GET a la raíz devolvió 200 con `text/html`, sin redirecciones ni cookies.

Esto solo acredita conectividad HTTPS. No se consultó ninguna ruta `/api/`, no se enviaron IDs ni cuentas y no se hizo POST. No hay respuesta funcional JSON real, ambiente de pruebas identificado ni autenticación/permisos acreditados. No se interpreta la ausencia de autenticación en el código como prueba de acceso público.

## Controles independientes de activación

Los controles se prepararon en código; no se añadieron settings a Web.config.

| Funcionalidad | Flag independiente |
|---|---|
| Registro | `EfactRegistroLocalHabilitado` |
| Búsqueda | `EfactBusquedaLocalHabilitada` |
| Saldo | `EfactSaldoLocalHabilitado` |
| Compra | `EfactCompraDocumentosLocalHabilitada` |
| Seguimiento de recarga | `EfactSeguimientoRecargaLocalHabilitado` |
| Creación de firma | `EfactCreacionFirmaLocalHabilitada` |
| Pago de firma | `EfactPagoFirmaLocalHabilitado` |
| Seguimiento de pago | `EfactSeguimientoPagoLocalHabilitado` |
| Uanataca | `EfactUanatacaLocalHabilitada` |
| Emisión | `EfactEmisionFacturaLocalHabilitada` |

Un flag ausente o inválido equivale a desactivado. Habilitar una función no habilita las demás. El transporte decide por método/ruta y los servicios comprueban el permiso antes de acceder a persistencia o reservar un POST. El panel solo habilita sus consultas correspondientes; pago y Uanataca no se consultan juntos si solo se autorizó uno.

Los flags no sustituyen condiciones de acceso, contrato o identidad. La fábrica de la interfaz mantiene **todas las escrituras reales bloqueadas**, incluso con flags de escritura verdaderos. Registro/búsqueda conservan además las comprobaciones y límites de sus adaptadores anteriores.

## Navegador y comprobación manual

La herramienta devolvió inventario de navegadores vacío y `Browser is not available: iab`. No se cargó el CRM y no se declara aprobado ningún recorrido visual. Ver `20261015_efact_pruebas_navegador.md` para la lista reproducible.

Prueba manual mínima: abrir Clientes sin guardar; revisar Facturación y Firma únicamente mediante VER VENTA/perfil de consulta; comprobar el panel desactivado; no pulsar Tomar, Gestionar, Guardar o Finalizar. Alta ficticia completa, saldo, seguimiento, errores e indicadores con API real requieren un entorno y datos de prueba autorizados. La URL `?servicio=` puede tomar una gestión; no se usa como acceso de solo lectura.

## Clientes históricos y contratos pendientes

Los clientes 5411, 5415 y 5416 siguen sin vínculo confirmado. La inspección actual de lectura no los modificó. El reporte previo conserva la evidencia de documentos únicos/formato válido y credenciales existentes; la referencia del 5411 no acredita un ID externo. No se consultaron contra Efact ni se copiaron credenciales a tablas nuevas.

Pendientes externos concretos: ambiente/cuenta de prueba y acceso por endpoint; obtención verificable de idVendedor/tipo/titularidad y ámbito de IDs; recuperación después de timeout sin ID; tipos/catálogos y documentos de firma; correspondencia de planes/precios; consumo documental por factura; valores adicionales de formaPago y semántica de descuentos/redondeos. No se solicitan nuevamente rutas o ejemplos ya aportados.

## Secuencia de activación posterior

1. Corrección 003 confirmada mediante lectura y persistencia SQL real ficticia aprobada con limpieza completa. No repetir scripts instalados.
2. Proporcionar cuenta/operación de prueba expresamente autorizada e identificar el ambiente y permiso de la única API a probar. Sin esos datos no se consultan IDs inventados o clientes históricos reales.
3. Si Efact confirma acceso anónimo para esa API de pruebas, configurar manualmente las precondiciones existentes de ambiente/base/localidad y su flag específico; si requiere autenticación, implementar primero el contrato confirmado. No eludirla ni usar la contraseña de una cuenta como token. Para las consultas del panel, las precondiciones son `EfactAmbiente`, `EfactApiBaseConfirmada` con la base HTTPS verificada, `EfactApiAmbientePruebasConfirmado`, `EfactApiAccesoAnonimoConfirmado` y `EfactApiLecturasLocalHabilitadas`, más únicamente la bandera de esa consulta. La fábrica exige además petición local, sesión válida y conexión local. Para búsqueda desde Clientes se conservan `EfactBusquedaAnonimaConfirmada` y `EfactBusquedaEndpointConfirmado`, además de su bandera y ambiente. Para registro se conserva `EfactRegistroEndpointConfirmado`; su habilitación no sustituye la reconciliación ni autoriza un POST. Ninguno de estos settings se modificó en esta entrega.
4. Mantener desactivadas las demás funciones. Validar HTTP y contenido completo antes de acreditar el resultado. Las pruebas GET son independientes de cualquier autorización POST.
5. Antes de cualquier escritura externa: identidad/vínculo completo, SQL probado, contrato aplicable cerrado y autorización específica. La fábrica necesita una intervención posterior deliberada para permitir esa operación; instalar SQL o activar un flag no basta.
6. Si el resultado es desconocido, conservar la reserva y reconciliar mediante un mecanismo confirmado. No borrar la reserva ni regenerar requestId para reenviar.

## Evidencia final

### Persistencia SQL real autorizada

El usuario autorizó explícitamente crear y limpiar un máximo de 17 filas ficticias en `localhost/db_aab800_numerosacesores`. Se ejecutó una vez `tests/Run-EfactOperacionesSqlChecks.ps1 -AutorizarEscrituras`, con resultado **exit 0 y 35 comprobaciones aprobadas**. No se ejecutaron scripts de instalación ni HTTP.

El flujo creó dos clientes ficticios, dos vínculos, dos ventas ficticias con `estadoEliminado='SI'`, `vendido=0`, sin servicio ni fecha de venta, una factura local ficticia y ocho operaciones: 15 filas en total. Los clientes y ventas de prueba nunca se asociaron a clientes reales. El ambiente y marcadores incorporaron un GUID nuevo.

Se comprobaron persistencia y recuperación de `purchaseId`, `idReporte`, `solicitudId`, `codfactura` e `idUsuario`; recuperación desde otro proceso sin Session; rechazo de venta/factura de otro cliente; requestId y contenido coherentes; duplicados; carrera entre dos procesos con un único envío **simulado**; timeout, HTTP de error y respuesta incompleta; reserva interrumpida que impide reenviar; referencia ajena; seguimiento que distingue aprobación de saldo aplicado y conserva el resultado inicial.

La limpieza se ejecutó en transacción después de validar IDs/GUID, marcadores y dependencias, incluidas cascadas. Resultado: **cero residuos en las cinco tablas y conteos/checksums agregados iguales antes y después**. Los contadores IDENTITY/rowversion pueden haber avanzado y no se restablecieron. Los archivos temporales del ejecutor se retiraron tras el éxito.

Una lectura independiente posterior confirmó las 33 columnas y el repositorio disponible; cero vínculos y operaciones; cero marcadores ficticios en clientes, ventas y facturas; cero ambientes de prueba en vínculos/operaciones y retirada de la carpeta temporal. Confirmó también los tres clientes históricos presentes y sin vínculos. Esta comprobación posterior no realizó escrituras ni HTTP.

El modo de recuperación `-AutorizarEscrituras -RecuperarManifiesto <ruta>` quedó compilado y revisado estáticamente: únicamente limpia el inventario validado, bloquea procesos originales activos y reconstruye mediante SELECT si hubo COMMIT. No fue necesario ejecutarlo; no se presenta como una prueba de caída aprobada. Los 12 bloques SQL del ejecutor se validaron además con ScriptDom, sin ejecución.

Las 39 comprobaciones SQL anteriores del vínculo pertenecen a la validación previa; no se repitieron ni se suman a las 35 actuales.

### Compilación y simulaciones

- Compilación Debug del proyecto: **aprobada**, incluida la última corrección del mensaje de activación del panel.
- `tests/Run-EfactRegistroClienteChecks.ps1`: **213 comprobaciones simuladas aprobadas**.
- `tests/Run-EfactIntegracionChecks.ps1 -CompileMarkup`: **266 comprobaciones simuladas aprobadas**, incluyendo 20 nuevas sobre aislamiento de funciones, desactivación y ausencia de reservas/HTTP cuando no hay permiso.
- Total actual: **479 comprobaciones simuladas**, separado de las 35 de SQL real. Los errores HTTP y timeouts se inyectaron; no son pruebas de fallos reales del proveedor.
- Compilación aislada de Clientes, Facturación, Firma, panel, historial y handler: aprobada. No ejecuta Page_Load ni acredita navegación o guardado mediante navegador.
- La batería de paquetes tuvo un bloqueo previo `AspxMvc.Datos.DB_9AE444_facturacionAvEntities` (CS0234) en su ejecutor aislado. Se resolvió posteriormente sin modificar código productivo: 354 comprobaciones aprobadas y compilación Debug correcta. Ver `20261015_efact_cierre_entrega.md`; no se declara una regresión global de todos los módulos.

### Conservación y alcance de entrega

Se verificaron las diez banderas como falsas. `Web.config` conserva su SHA256 inicial `842529079C9742C701EAB37533A1BC0E6ABA521CECACD43DBE621E37E5ECBD98`; sus cambios preexistentes no fueron editados. No se realizaron operaciones Git de escritura ni se modificaron reglas de negocio u otros servicios. `git diff --check` aprobado; los avisos de conversión LF/CRLF corresponden a archivos preexistentes.

Para el 16/10/2026 puede entregarse el código local compilado, la persistencia comprobada, las protecciones contra duplicados/resultados inciertos y los controles independientes desactivados. Las API funcionales y los recorridos visuales siguen pendientes. Esta entrega no acredita una activación externa ni declara completada la Fase 1.

## Archivos de esta continuación

- `Clases/EfactApiTransporte.cs`: controles independientes por función y ruta.
- `Clases/EfactDocumentosService.cs` y `Clases/EfactFirmaService.cs`: autorización de la función antes de consultas o reservas.
- `Controls/EfactIntegracionPanel.ascx.cs`: disponibilidad y consultas separadas por función.
- `tests/EfactIntegracionChecks.cs`: 20 comprobaciones nuevas de activación y ausencia de efectos.
- `tests/EfactOperacionesSqlChecks.cs` y `tests/Run-EfactOperacionesSqlChecks.ps1`: prueba SQL ficticia autorizada y recuperación restringida.
- `db/20261015_003_operaciones_efact_ultima_consulta.sql`: ajuste incremental revisado y ejecutado manualmente por el usuario.
- `db/20261015_efact_conectividad_validacion.md`, `db/20261015_efact_pruebas_navegador.md` y este informe: evidencia y pasos pendientes.

Los demás archivos que ya aparecían modificados o sin seguimiento en Git al inicio corresponden al trabajo preexistente y se conservaron.
