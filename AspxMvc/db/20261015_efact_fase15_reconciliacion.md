# Fase 1.5 — conciliación de clientes Efact anteriores

Fecha: 15/10/2026. Inspección de la base local mediante SELECT de metadatos e indicadores sanitizados. No se realizaron escrituras SQL, llamadas HTTP ni cambios de configuración. No se reprodujeron las pruebas de persistencia anteriores.

## Estado local confirmado

- La conexión SQL normal y la conexión EF apuntan al mismo SQL `localhost` y a `db_aab800_numerosacesores`.
- `ClienteEfactVinculo` contiene **0 registros**; no hay vínculos anteriores que sobrescribir.
- Los envíos locales continúan desactivados. No están declarados el ambiente externo ni el endpoint confirmado.
- Se localizaron tres clientes con la institución exacta `FACTURADOR | Sistema de facturacion: Efact` en `CLIENTEPASSWORD`.

## Casos

| Cliente CRM (`codCliente`) | Identificación local | Antecedente Efact | Identificadores externos verificables | Conflicto detectado | Acción |
|---|---|---|---|---|---|
| 5411 | Tipo 05 / CÉDULA; documento presente, 10 dígitos; sin duplicados del documento completo en CLIENTES | Una credencial con usuario y contraseña presentes; además existe una referencia textual previa de gestión Efact | No hallados | No hay duplicado local del documento ni usuario de credencial compartido; falta comprobar la cuenta externa | Consultar por identificación completa en el ambiente y con el acceso confirmados; contrastar identidad; obtener el vendedor externo por una fuente confirmada; no registrar otra cuenta ni convertir la referencia textual en un ID |
| 5415 | Tipo 05 / CÉDULA; documento presente, 10 dígitos; sin duplicados del documento completo en CLIENTES | Una credencial con usuario y contraseña presentes; sin referencia textual previa en gestión Efact | No hallados | No hay duplicado local del documento ni usuario de credencial compartido; falta comprobar la cuenta externa | Mismo procedimiento de consulta y comprobación; no tratar una búsqueda vacía o fallida como autorización para crear una cuenta |
| 5416 | Tipo 05 / CÉDULA; documento presente, 10 dígitos; sin duplicados del documento completo en CLIENTES | Una credencial con usuario y contraseña presentes; sin referencia textual previa en gestión Efact | No hallados | No hay duplicado local del documento ni usuario de credencial compartido; falta comprobar la cuenta externa | Mismo procedimiento de consulta y comprobación; mantener pendiente mientras no exista correspondencia verificable |

Las identificaciones cumplen el formato que comprueba actualmente el formulario CRM para cédula: dígitos y longitud 10. Esto no certifica dígito verificador, vigencia, titularidad ni correspondencia con una cuenta Efact. No se incluyen nombres, documentos, correos, usuarios ni contraseñas en este reporte.

## Alcance de la búsqueda local de identificadores

Se inspeccionaron metadatos de estructuras y columnas relacionadas con Efact y nombres explícitos de identificadores externos. La estructura verificable de usuario/vendedor externo es `ClienteEfactVinculo`, actualmente vacía. No se encontraron otros IDs externos estructurados y verificables para estos casos.

`FacturacionElectronicaGestion.ReferenciaEfact` existe y tiene contenido relacionado con el cliente 5411. El consumidor actual lo recibe como referencia textual al finalizar la gestión. No acredita por sí mismo `idUsuario` ni `idVendedor`; no se leyó ni reinterpretó su contenido. Los identificadores internos de clientes, usuarios, vendedores, facturas o solicitudes tampoco se consideran IDs Efact.

Las credenciales anteriores son un antecedente, no una prueba de identidad externa. Se comprobaron únicamente su existencia y la ausencia de usuario compartido entre clientes; no se copiaron sus valores.

## Procedimiento pendiente de autorización

1. Confirmar ambiente, acceso y endpoint de búsqueda antes de cualquier solicitud real.
2. Leer la identificación completa del cliente autorizado y buscarla, sin escribir ni enviar un registro nuevo.
3. Exigir una respuesta válida con `idUsuario` positivo y documento exactamente coincidente. Detenerse ante varios candidatos, contradicciones, respuesta incompleta o identidad que no pueda verificarse.
4. La búsqueda documentada no devuelve `idVendedor` ni tipo de documento. No inventarlos ni declarar el vínculo completo sin una fuente o un procedimiento de verificación confirmado.
5. Revisar con el usuario cualquier propuesta de asociación concreta antes de modificar estos clientes o crear su vínculo. No sobrescribir asociaciones ni reutilizar referencias/credenciales como IDs.
6. Una operación anterior de resultado desconocido exige reconciliación; no repetir automáticamente el POST.

**Resultado:** ninguno de los tres clientes puede declararse vinculado con la evidencia local disponible. Sus datos permanecen intactos y las llamadas externas siguen desactivadas.

## Configuración HTTP y estado de endpoints

| Componente | Evidencia y límite |
|---|---|
| Base existente | `https://efact.numericasoftware.com/`. Coincide con el acceso interactivo de Efact y la constante de registro. No está acreditada como sandbox. |
| Registro existente | `POST /api/register`, JSON UTF-8 y `Accept: application/json`; transporte y validación existentes conservados. Los ensayos anteriores fueron simulados, no verifican disponibilidad real. |
| Autenticación de registro | No se configura Authorization, Bearer, API key, login previo, credenciales Windows ni certificado cliente. La contraseña del JSON corresponde a la cuenta que se crea. El handler existente conserva su comportamiento predeterminado de cookies; no acredita autorización para la API administrativa. |
| Búsqueda documentada | `GET /api/usuarios-admin/buscar-id?valor={identificacion}`. Preparada sobre la base existente, con el documento completo codificado, sin cuerpo ni credenciales del cliente. El destino de pruebas, autenticación y permisos administrativos aún no están confirmados. |
| Transporte de búsqueda | Cliente HTTP separado, sin cookies, sin redirecciones y con timeout de 30 segundos. No toma una posible sesión de cookies de otro registro. Validación HTTPS predeterminada de plataforma; no se desactiva. |
| Certificado/permisos remotos | No comprobados mediante conexión real: no se ha identificado un ambiente de pruebas autorizado. La sesión y los permisos del CRM no equivalen a autorización en Efact. |
| Local/publicado | Los settings habilitantes están ausentes en la configuración local. Los transforms Debug/Release y el perfil FileSystem no configuran Efact; el repositorio no permite inspeccionar el `Web.config` efectivo del servidor publicado. |

No se añadieron endpoints de pagos, compras, firmas ni emisión. Los contratos de la fase anterior permanecen documentados para una etapa posterior.

## Comportamiento preparado en Fase 1.5

1. La revisión consulta primero el vínculo existente. Un vínculo confirmado y documentalmente coherente se reutiliza; un intento pendiente, erróneo o desconocido bloquea otro POST.
2. Sin vínculo y con búsqueda desactivada, se informa el bloqueo sin HTTP ni reservas SQL.
3. La búsqueda exige lista JSON, un solo candidato, `idUsuario` entero positivo e identificación textual exactamente coincidente. No vincula por nombres, correo, teléfono ni prefijos. Varios candidatos, incluso duplicados idénticos, requieren revisión.
4. Una coincidencia exacta recupera únicamente el ID documentado y queda pendiente. La respuesta documentada no acredita tipo documental, `idVendedor` ni ámbito de autorización. Incluso una respuesta enriquecida no confirma una asociación automáticamente.
5. Lista vacía, respuesta incompleta, error y timeout no acreditan inexistencia de la cuenta. No disparan un alta ni escriben en SQL.
6. El botón existente «Revisar registro Efact» usa esta revisión. Con configuración desactivada no consulta HTTP ni copia contraseñas. Al habilitar posteriormente la preparación local, el adaptador de guardado también revisa primero; en esta fase no invoca el POST. El método de registro y su JSON se conservan para una activación posterior autorizada.

La búsqueda real está desactivada por defecto. Además de ambiente declarado, sesión y petición locales y SQL local, requiere los tres marcadores explícitos `EfactBusquedaLocalHabilitada`, `EfactBusquedaEndpointConfirmado` y `EfactBusquedaAnonimaConfirmada`. No se agregaron a `Web.config`. El último marcador solo sería válido si Efact confirma expresamente acceso anónimo autorizado para pruebas; no sustituye autenticación. Si la API exige token u otro mecanismo, debe implementarse su contrato antes de habilitarla. Los marcadores no habilitan escrituras ni confirman la titularidad de una cuenta.

## Condiciones para continuar

- Confirmar si la base existente corresponde a pruebas o proporcionar la base exacta autorizada; no deducirlo de que la API esté publicada.
- Confirmar el acceso autorizado a `buscar-id`: autenticación, cabeceras, permisos y ámbito de empresa/vendedor/ambiente. No se necesita volver a solicitar las rutas ya documentadas.
- Acordar cómo verificar el tipo documental, la titularidad y `idVendedor`, ausentes en el contrato de búsqueda; confirmar tipos/rangos y ámbito de unicidad de IDs.
- Confirmar consistencia/paginación y significado de una búsqueda vacía, además de recuperación e idempotencia después de timeout, antes de autorizar nuevos registros.
- Revisar las propuestas de vínculo de los tres históricos y autorizar por separado cualquier escritura. Esta entrega no incluye una operación manual que omita controles para forzar asociaciones.
- Ejecutar las pruebas externas autorizadas de lectura; después autorizar expresamente las primeras operaciones de registro/vinculación.

**Fase 2 operativa: pendiente.** La persistencia validada previamente se conserva, sin repetir sus 39 pruebas SQL ni alterar estructura/datos. La preparación de búsqueda no completa la reconciliación ni habilita llamadas externas.

## Verificación de esta entrega

- Debug: compilación correcta. Se mantuvo compatibilidad con el compilador antiguo del ejecutor de pruebas.
- `Run-EfactRegistroClienteChecks.ps1 -CompileMarkup`: **213 comprobaciones aprobadas**, incluidas las 165 previas y 48 nuevas. HTTP y persistencia de estas pruebas son simulados; no usan la conexión CRM.
- `Clientes.aspx`: compilación aislada correcta; se conserva la advertencia previa sobre `System.Net.Http`.
- Pruebas nuevas: vínculo existente antes de GET, cliente sin vínculo, consulta exacta, lista vacía/múltiple, JSON inválido, IDs ausentes o inválidos, documento/tipo contradictorio, respuesta enriquecida no confirmada, HTTP rechazado, timeout, pérdida de contexto y consulta concurrente sin reserva, actualización ni POST. Se comprobó codificación de query y ausencia de cuerpo/credenciales en GET.
- Los tres clientes históricos se revisaron mediante SELECT; no se usaron como datos de pruebas de registro ni se consultaron contra Efact.
- El guardado normal con Efact desactivado se verificó mediante contexto de formulario simulado. No se ejecutó un alta/edición completa desde el navegador.
- La concurrencia nueva usa dos solicitudes/hilos simulados. No se ejecutaron dos procesos del sistema operativo simultáneos contra SQL/Efact; ese ensayo queda pendiente. Se conserva la evidencia anterior de persistencia SQL real y recuperación desde un proceso independiente, sin repetirla ni confundirla con concurrencia entre procesos.
- Los seis settings de registro/búsqueda/ambiente están ausentes. `Web.config` conserva el hash SHA256 previo `842529079C9742C701EAB37533A1BC0E6ABA521CECACD43DBE621E37E5ECBD98`.
- No se añadieron paquetes, scripts SQL ni cambios a módulos protegidos. No se realizaron escrituras SQL, HTTP real ni operaciones Git de escritura en esta fase.
