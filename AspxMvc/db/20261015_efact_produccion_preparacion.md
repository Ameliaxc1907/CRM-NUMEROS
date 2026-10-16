# CRM ↔ Efact: preparación de pruebas en producción

Revisión del 15/10/2026. Este informe actualiza las conclusiones de ambiente de los informes anteriores: `https://efact.numericasoftware.com/` es producción y no existe un sandbox independiente confirmado. SQL sigue limitado a `localhost/db_aab800_numerosacesores`. El usuario confirmó mantener clientes y ventas de prueba en SQL local y aprobar cada compra antes de enviarla a Efact.

## Consultas HTTP reales

Las dos peticiones iniciales se realizaron sin identificadores ni datos personales. La tercera se ejecutó después con la identificación del cliente de prueba y autorización específica. Todas usaron `Accept: application/json`, sin credenciales, cookies ni redirecciones. No se usó la respuesta de la página principal como validación de API.

| Endpoint | HTTP | JSON válido | Autenticación | Contrato | Bloqueo |
|---|---|---|---|---|---|
| `GET /api/usuarios-admin/buscar-id` sin `valor` | 404 | No | No determinada; no hubo desafío de autenticación | Búsqueda funcional sin verificar | Confirmar ruta desplegada, requisitos de acceso y nueva API de reconciliación |
| `GET /api/documentos/compra` sin `idUsuario` | 404 | No | No determinada; no hubo desafío de autenticación | Saldo funcional sin verificar | Confirmar ruta desplegada y acceso autorizado para el usuario de prueba |
| `GET /api/usuarios-admin/buscar-id?valor={identificacion}` del cliente de prueba autorizado | 404 | Sí, objeto y no lista | No determinada; no hubo desafío de autenticación | No se obtuvo la lista de usuarios prevista ni una identidad verificada | Efact debe explicar el 404 para esta consulta y confirmar recuperación de la cuenta existente |
| `GET /api/documentos/recargas/{purchaseId}?idUsuario={idUsuario}` | No enviado | Sin verificar | Pendiente | Preparado localmente | Faltan usuario y compra externos verificados |
| `GET /api/mobile/e-rubrica/solicitudes/{solicitudId}/estado-pago?idUsuario={idUsuario}` | No enviado | Sin verificar | Pendiente | Preparado localmente | Faltan usuario y solicitud externos verificados |
| `GET /api/e-rubrica/uanataca/solicitudes/{solicitudId}/estado` | No enviado | Sin verificar | Pendiente | Preparado localmente | Sus efectos de sincronización/creación siguen sin confirmar |

Los dos primeros 404 sustituyen la observación histórica 400/401 para esas peticiones sin parámetros. Después de la actualización de la ficha y de la autorización explícita del usuario para enviar solo su identificación a esa ruta, se realizó un único GET con el parámetro documentado. El 404 con JSON no acredita inexistencia del usuario, acceso anónimo a datos ni una compra realizada. No se probaron variantes de rutas, un login supuesto ni identificadores inventados. No hubo POST externos ni se envió contraseña o correo en ese GET.

## Implementación existente y estado

| Función | Implementación comprobada en código | Estado de prueba externa |
|---|---|---|
| Registro | JSON existente sin `idVendedor` como parámetro; parser conserva ambos IDs; reserva durable, estados separados y no reenvío tras resultado incierto | Desactivado. No se intentó registrar otra vez una cuenta que el usuario informa existente |
| Búsqueda/reconciliación | GET documentado, comparación documental y tratamiento de cero/múltiples/contradicciones | Sin vinculación automática; nueva API pendiente y ruta actual con 404 sin parámetros |
| Saldo | Identidad externa coincidente; diferencia entre cero y desconocido | Desactivado; sin consulta funcional autorizada con ID verificado |
| Compra documental | Cuatro campos JSON, correspondencia de plan explícita, reserva y clave estable por venta, purchaseId/idReporte y bloqueo de duplicados | Preparación local ampliada; compra concreta aún incompleta |
| Seguimiento de recarga | Compra/cuenta/reporte contrastados; aprobación, saldo aplicado y autorización de factura independientes | Desactivado; faltan IDs verificables |
| Firma electrónica | JSON/campos y Base64 existentes; descriptor local; parser de solicitud e identificadores | Creación bloqueada: faltan matriz de obligatoriedad por persona/representante, tipos, catálogos y documentos |
| Pago de firma | JSON de solicitudId, origen durable, pertenencia y reserva | Desactivado; requiere solicitud verificada y aprobación específica |
| Estado de pago | Cuenta/solicitud/reporte contrastados; pago y BackOffice separados | Desactivado; falta solicitud autorizada |
| Uanataca | Parser separado de pago; created/providerStatusText opcionales | Bloqueado hasta confirmar efectos. No se consultó |
| Facturación | JSON y requestId estables; importes CRM contrastados; saldo y consumo explícitos | Sin emisión real; faltan reglas externas pendientes |
| Panel local | Clientes conserva su flujo; panel de saldo/operaciones/estado conectado a VER VENTA de Facturación/Firma para el proveedor/modo correspondiente | Inspección de código y compilación de marcado; no se certifica navegación visual real |

No se reconstruyeron formularios, repositorios ni servicios. No se cambió la lógica general de ventas, precios, IVA, descuentos, requisitos de firma o registro normal de clientes.

## Cambios de esta continuación

1. `Clases/EfactDocumentosService.cs`: `PrepararRecarga` reutiliza los constructores y validaciones existentes. Devuelve ruta documentada con idUsuario, cuerpo JSON, copia de la operación y huella. No hace SQL ni HTTP y no crea referencias nuevas. `ListaParaEnviar` permanece false: un descriptor no acredita vínculo, autenticación ni aprobación. El servicio de envío reutiliza esa preparación y conserva sus barreras previas.
2. `Clases/EfactApiTransporte.cs`: la política de consulta reconoce expresamente producción. Una antigua confirmación de ambiente de pruebas ya no autoriza esta base. Conserva permisos por función, contexto/sesión local y la prohibición absoluta de escrituras en la fábrica.
3. `Mantenimientos/Clientes.Efact.cs`: la búsqueda utiliza también la política de lecturas productivas, además de sus comprobaciones propias. No se cambia el guardado normal ni se activa reconciliación.
4. Pruebas: preparación sin identidad/referencia/venta válida, copia estable, contenido alterado, ausencia de vendedor en JSON de compra, rechazo HTTP 404 y autorización de lecturas productivas incompleta.

Configuración futura, **no aplicada**: la política exige `EfactAmbiente=PRODUCCION`, base exacta en `EfactApiBaseConfirmada`, `EfactApiLecturasLocalHabilitadas=true`, `EfactApiLecturasProduccionAutorizadas=true` y `EfactApiAccesoAnonimoConfirmado=true`, además de la bandera de cada función y sus permisos. Este último marcador solo puede utilizarse tras una confirmación real de acceso anónimo; «API desbloqueada» y disponer de correo/contraseña no bastan. Si Efact exige autenticación, primero se integrará su mecanismo documentado. No se debe poner ese marcador en true como sustituto de autenticación. No se modificó Web.config ni se habilitó ninguna función.

`idVendedor` no se añadió a ninguna solicitud. Su manejo interno por Efact no confirma que pueda faltar en una respuesta exitosa: se mantiene el contrato de respuesta y la integridad SQL existentes hasta aclarar ese punto. No se modifica el esquema para admitir vínculos incompletos ni se inventa un vendedor.

## Compra de prueba solicitada

Se siguió la última indicación del usuario de utilizar la cuenta de prueba inicialmente solicitada, tras revisar la alternativa local. No se guardaron credenciales en código, archivos ni este informe.

Comprobaciones SQL exclusivamente SELECT:

- La búsqueda inicial por nombre encontró dos candidatos; el nombre solo no determina cuál debe utilizarse. No tenían vínculos Efact guardados.
- La alternativa indicada después tuvo una coincidencia local única, activa, sin vínculo ni ventas; no se seleccionó automáticamente como titular externo.
- La consulta inicial del correo en los campos de correo personal/oficina no encontró coincidencias. La revisión posterior de las tablas utilizadas por el formulario, `GTEMAILPARAM` y `CLIENTEPASSWORD`, sí identificó un único cliente activo compatible: CRM 5411. Coinciden tanto el correo adicional activo como el nombre de usuario Efact; no se leyó la contraseña. La identidad local queda identificada, pero no la cuenta externa.
- El cliente 5411 tiene nueve ventas locales no eliminadas, entre ellas la venta 2112 de paquete Efact, estado PROCESADO y total CRM USD 11,50. La revisión del detalle no permitió confirmar la cantidad documental con el formato esperado. No tiene vínculos ni operaciones Efact guardadas. La ausencia de operaciones en este ledger no demuestra que una venta histórica no haya sido atendida manualmente en Efact: no se debe volver a comprar por ella sin conciliación.
- No se consultó directamente el SQL de nube, no se copió una ficha de allí y no se insertaron/editaron clientes, credenciales, vínculos o ventas.

| Dato para revisar antes del POST | Estado |
|---|---|
| Cliente local de prueba | Identificado de forma única: CRM 5411. No se creó otro cliente |
| idUsuario Efact y titularidad | Pendientes; no se deducen del correo ni de la contraseña |
| Venta local de paquete | Existe 2112, PROCESADO, USD 11,50; se conservó. No se creó otra ni se autorizó repetir su compra externa |
| Paquete/documentos/monto | Importe local observado USD 11,50; cantidad y correspondencia externa sin confirmar. No se eligió una compra concreta |
| esIlimitado/esPermanente | Pendientes de confirmar para el paquete concreto; no se eligieron valores para una compra real |
| Precio/IVA/descuentos/condiciones | Pendiente correspondencia autorizada del paquete CRM con Efact |
| Autenticación/permisos | Contrato pendiente; las credenciales de usuario no son un token de API |
| Aprobación del POST concreto | No solicitada todavía: falta una operación completa para revisar |

La futura compra utilizará `POST /api/documentos/solicitud-recarga-backoffice?idUsuario={idUsuario}` y exclusivamente el JSON documentado: documentos, montoTotal, esIlimitado, esPermanente. No se confeccionó un cuerpo con valores ficticios para este usuario. Antes del envío se presentarán cliente, identificador, venta, paquete, cantidad, importe y posibles efectos: solicitud pendiente, eventual aprobación y aplicación de saldo, generación/autorización de factura y cualquier cobro que Efact deba confirmar. Una aprobación no autoriza otro intento tras timeout. La reserva durable debe conservar el resultado incierto.

## Verificación ejecutada

- Debug: aprobado después de los ajustes.
- `tests/Run-EfactIntegracionChecks.ps1 -CompileMarkup`: 331 comprobaciones simuladas aprobadas (81 transporte/panel/acceso, 34 operaciones, 91 documentos/facturas, 125 firma/pagos/evidencias). Clientes, Facturación, Firma y panel Efact compilaron en copia temporal, sin ejecutar sus procesos.
- `tests/Run-EfactRegistroClienteChecks.ps1`: 213 comprobaciones aprobadas, sin SQL ni HTTP real. Total Efact de esta ejecución: **544 simuladas**, 23 adicionales a las 521 anteriores.
- `tests/Run-PaqueteFacturacionChecks.ps1 -SkipBuild`: **354 comprobaciones aisladas aprobadas** en es-EC/en-US. No son pruebas de compra externa.
- SQL real: solo lecturas locales para identificar candidatos, vínculo, usuario/correo adicional, ventas y ledger. No se repitieron las 35 pruebas históricas de persistencia ni los scripts 001/002/003.
- HTTP real: dos GET iniciales sin identificadores y, tras autorización específica, un único GET de búsqueda con la identificación local del cliente de prueba. Ninguna función de negocio queda acreditada como probada con API real. Los 544/354 resultados automatizados pertenecen a la ejecución de implementación precedente; no se volvieron a ejecutar al actualizar este informe.
- `git diff --check`: aprobado. Sin add, commit, push, publicación, instalación ni SQL de escritura.
- Web.config conserva SHA256 `842529079C9742C701EAB37533A1BC0E6ABA521CECACD43DBE621E37E5ECBD98`. Los cambios preexistentes en módulos ajenos se conservaron.

## Información mínima pendiente

1. Cliente: la ficha local 5411 ya está identificada; falta idUsuario confirmado por Efact y correspondencia documental. No crear otra cuenta Efact para descubrir si existe ni deducir el vínculo del correo/contraseña. Conciliar la venta histórica antes de decidir la operación de prueba.
2. API: causa de los 404, rutas desplegadas exactas y acceso por endpoint. Si hay autenticación, contrato de obtención/renovación y cabecera/cookie requerida; no compartir secretos en reportes.
3. Usuarios existentes: nueva API pendiente, campos verificables, tipo documental, ámbito de cuenta/tenant, alcance de los IDs y si idVendedor siempre viene en registro/respuesta. Que sea interno no lo convierte en parámetro necesario de salida del CRM.
4. Compra: paquete elegido, documentos, precio y condiciones aprobadas; correspondencia CRM/Efact, IVA/descuentos y efectos sobre saldo, factura y cobros.
5. Recuperación: consulta por referencia/requestId tras timeout cuando no se recibió purchaseId/solicitudId; alcance de idempotencia y procedimiento de conciliación. No probar repetidamente un POST.
6. Firma/Uanataca: campos/documentos obligatorios por tipo de solicitante y efectos de la consulta del proveedor.
7. Facturación: consumo documental, valores adicionales de formaPago, descuentos y redondeos; no cambiar los importes CRM para acomodarlos al ejemplo.

La integración queda preparada localmente y desactivada. La venta de prueba, el vínculo y la compra reales siguen pendientes de los datos y verificaciones indicados. No se declara completada la Fase 1 ni habilitada producción.
