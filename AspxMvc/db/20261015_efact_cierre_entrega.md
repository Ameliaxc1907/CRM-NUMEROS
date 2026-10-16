# CRM ↔ Efact — cierre técnico para la entrega del 16/10/2026

Comprobación del 15/10/2026. Esta continuación no ejecutó SQL, scripts de instalación ni POST externos. No modificó Web.config, código productivo, datos reales ni Git mediante operaciones de escritura.

## API verificadas realmente

Base usada: `https://efact.numericasoftware.com/`. Las peticiones finales utilizaron `Accept: application/json`, sin parámetros, identificadores, cookies, credenciales ni redirecciones. Los cuerpos se analizaron en memoria y no se incorporaron al informe. No se consultó una cuenta ni una operación externa.

| Endpoint | Código HTTP | JSON válido | Requiere autenticación | Coincide con el contrato | Bloqueo concreto |
|---|---|---|---|---|---|
| `GET /api/usuarios-admin/buscar-id` sin `valor` | 400 | Sí | No determinado para una consulta válida; un 400 no acredita acceso anónimo a datos | Solo se observó rechazo de entrada; respuesta de búsqueda no evaluada | Falta cuenta/ambiente de prueba autorizado y valor permitido; faltan campos de identidad verificables para vincular |
| `GET /api/documentos/compra` sin `idUsuario` | 401 | No; cuerpo vacío | Exige acceso autorizado; mecanismo no confirmado | No se obtuvo el contrato de saldo | Confirmar autenticación y cuenta de prueba; no marcar acceso anónimo como confirmado |
| `GET /api/documentos/recargas/{purchaseId}?idUsuario={idUsuario}` | No enviado | Sin verificar | Sin verificar | Sin verificar | Requiere cuenta y purchaseId de prueba autorizados; no se sustituyeron por IDs inventados |
| `GET /api/mobile/e-rubrica/solicitudes/{solicitudId}/estado-pago?idUsuario={idUsuario}` | No enviado | Sin verificar | Sin verificar | Sin verificar | Requiere cuenta y solicitud de prueba autorizadas |
| `GET /api/e-rubrica/uanataca/solicitudes/{solicitudId}/estado` | No enviado | Sin verificar | Sin verificar | Sin verificar | Requiere solicitud autorizada y confirmación del acceso aplicable |

El correo y la contraseña del aliado mencionados por el usuario no confirman un ambiente de pruebas ni el mecanismo de autenticación API. No se solicitaron ni utilizaron esas credenciales. No se inventó un endpoint de login, un token ni una cabecera. La conectividad HTTPS previamente comprobada tampoco sustituye estos contratos.

**Ninguna función de negocio está acreditada todavía como probada con API real.** Las respuestas 400/401 sí son pruebas HTTP reales de las rutas indicadas, pero no verifican una búsqueda, saldo, compra, pago o factura correctos.

## Clasificación final

Las clasificaciones son estrictas: estar implementada y probada localmente no equivale a estar autorizada para consultar cuentas externas. No hay funciones actualmente activas ni funciones clasificadas como «Probada con API real».

| Función | Clasificación | Evidencia disponible y mínimo pendiente |
|---|---|---|
| Registro | Bloqueada por contrato | IDs/estados y persistencia validados localmente; faltan identidad externa verificable y recuperación tras resultado incierto. POST no autorizado |
| Búsqueda | Bloqueada por contrato | Ruta real responde 400 JSON sin valor; búsqueda funcional pendiente. Confirmar idVendedor/tipo/titularidad verificables para vincular |
| Saldo | Bloqueada por contrato | Ruta real devuelve 401 vacío. Confirmar autenticación, ambiente y cuenta de prueba |
| Compra documental | Bloqueada por contrato | Reserva/duplicados probados; falta correspondencia autorizada de plan/precio y autorización POST |
| Seguimiento de recarga | Pendiente de autorización | Código y contrato preparados para GET; faltan cuenta/purchaseId de prueba y acceso confirmado |
| Creación de firma | Bloqueada por contrato | Envío bloqueado deliberadamente; faltan tipos/catálogos y documentos obligatorios por solicitante |
| Pago de firma | Pendiente de autorización | Origen, reserva e IDs probados localmente; falta solicitud/cuenta de prueba, acceso y autorización POST específica |
| Seguimiento de pago | Pendiente de autorización | Estados separados probados en simulación; faltan solicitud/cuenta de prueba y acceso confirmado |
| Uanataca | Pendiente de autorización | Parser preparado; faltan solicitud de prueba y permiso confirmado. APPROVED no confirma pago |
| Emisión de factura | Bloqueada por contrato | Persistencia/requestId probados; faltan consumo documental, descuentos/redondeos y valores adicionales de formaPago; POST no autorizado |

## CS0234: causa y corrección aislada

Se reprodujo en `tests/Run-PaqueteFacturacionChecks.ps1`: el extractor incluía métodos SQL de `FacturacionElectronicaFlujoService` que no pertenecían a la prueba aislada. El ejecutor generado no contiene el modelo EF; el CRM sí lo contiene en `Datos/Model1.Context.cs` y lo incluye en el proyecto.

Se limitó la extracción a las constantes y funciones puras utilizadas por las pruebas, incluyendo `DetalleVisible`. Se declararon seis controles WebForms simulados que el test ya inicializaba. La aserción del detalle Efact se ajustó al formato productivo existente `recarga efact {documentos}`, conservando las comprobaciones independientes de precio, subtotal, IVA y total y el formato de los demás proveedores.

Resultado: **354 comprobaciones aprobadas**, con culturas es-EC y en-US. No se modificaron GTVENTAS, el servicio productivo, precios, impuestos ni paquetes. No se instalaron dependencias. El proyecto CRM compiló **Debug, exit 0**. El CS0234 era del ejecutor y ya no bloquea la entrega; este resultado no acredita todos los recorridos de ejecución del CRM.

## Pantallas y comprobación manual

El navegador automatizable falló antes de abrir el CRM por una limitación del entorno. No se declara aprobada una prueba visual. Procedimiento completo: `20261015_efact_pruebas_navegador.md`.

1. Abrir el CRM local autenticado y Clientes → Consultar clientes; consultar y cerrar sin guardar.
2. Solo en una copia aislada autorizada: crear un cliente ficticio, editarlo, consultarlo y reabrir la sesión. Debe continuar el flujo normal y aparecer el aviso de Efact desactivado, sin afirmar un registro externo confirmado.
3. Abrir Facturación y Firma desde sus menús. Usar VER VENTA con permiso de consulta; evitar Tomar, Gestionar y `?servicio=`, que pueden modificar asignaciones.
4. Comprobar panel Efact desactivado, botones de consulta deshabilitados y estados externos sin confirmar; no presentar un saldo desconocido como cero ni un pago desconocido como rechazado. Abrir/cerrar Información del cliente sin guardar.
5. En DevTools → Network, filtrar el dominio Efact: no debe haber peticiones externas del navegador. Esto no certifica las llamadas realizadas desde el servidor; los controles de transporte y pruebas simuladas cubren ese límite sin activar trazas sensibles.
6. Error HTTP, timeout e indicador Consultando… en una consulta real quedan pendientes hasta autorizar una cuenta y un GET concretos. No activar funciones ni provocar escrituras para comprobarlos.

## Conservación y controles

Se verificaron las diez banderas independientes como falsas. La fábrica conserva todas las escrituras externas bloqueadas, independientemente de las banderas. Permanecen los controles locales y de sesión, identidad exacta, reservas durables, claves/requestId estables y prohibición de reenvío automático después de timeout o resultado desconocido. No se habilitó ninguna función ni se cambió esa lógica en esta continuación.

Las **479 comprobaciones simuladas y 35 SQL reales** son la evidencia de la validación anterior; no se repitieron ni se sumaron a las 354 del ejecutor corregido. La persistencia de 33 columnas y la limpieza ya estaban verificadas. En esta continuación no se ejecutó ninguna consulta SQL.

Web.config conserva el SHA256 inicial `842529079C9742C701EAB37533A1BC0E6ABA521CECACD43DBE621E37E5ECBD98`; se preservaron todos los cambios preexistentes. `git diff --check` aprobado. Los archivos temporales del ejecutor corregido se limpiaron.

## Acciones mínimas para activar

1. Solicitar a Efact confirmación de si esta base es producción o pruebas, una cuenta/operaciones ficticias autorizadas y sus IDs utilizables. El aliado debe tener permiso explícito para esas consultas.
2. Solicitar el contrato de autenticación por endpoint: mecanismo, ruta/método de obtención si aplica, cabecera o cookie requerida, caducidad/renovación y permisos/ámbito de la cuenta. El 401 de saldo impide asumir que esa API es pública. No compartir secretos en informes.
3. Si requiere autenticación, integrar únicamente el mecanismo confirmado mediante el manejo de secretos existente, con autorización posterior. Después autorizar y probar un GET concreto con cuenta de prueba, comprobando identidad y contenido JSON, no solo HTTP.
4. Habilitar solo la bandera de esa consulta y sus precondiciones documentadas. Mantener las demás desactivadas. Registro, compra, pago y emisión necesitan además autorización POST específica, contrato aplicable cerrado y reconciliación tras timeout confirmada; conservar sus reservas inciertas.
5. Completar las comprobaciones manuales y cerrar los contratos pendientes de la tabla. Para cada POST, utilizar una operación de prueba controlada y comprobar su persistencia/reconciliación antes de otra operación.
6. Tras aprobar esas pruebas, autorizar una promoción por función. El código actual está restringido al entorno local y bloquea las escrituras; pasar a producción requiere una habilitación deliberada posterior. No basta cambiar banderas ni reutilizar la cuenta del aliado sin contrato.

**Entrega disponible:** código local compilado, persistencia previamente validada, pruebas corregidas, barreras de seguridad y procedimiento de validación. **Activación de producción pendiente:** autenticación/cuenta autorizada, pruebas funcionales externas, pruebas visuales y contratos indicados. No se declara completada la validación funcional externa.
