# Efact, fase 1: preparación local y límites de activación

## Alcance

Se conserva la construcción del JSON y el POST de registro existentes. Esta fase prepara la clasificación de respuestas, la vinculación persistente y la prevención de un segundo POST cuando el resultado anterior sea desconocido. No incorpora compras, pagos, emisión de facturas ni consultas externas nuevas.

Los IDs del CRM y los de Efact pertenecen a sistemas distintos. `CLIENTES.idVendedor` no se utiliza como `idVendedor` externo. Los resultados de búsqueda que no incluyen vendedor no permiten inventarlo.

## Respuestas de registro e identidad

- Registro confirmado: HTTP exitoso, `success` booleano verdadero y ambos IDs como enteros JSON positivos representables en `Int64`.
- Usuario existente: `already_registered` identifica una cuenta existente; no equivale a un alta nueva. Los IDs sin identidad suficiente quedan pendientes de verificación.
- Usuario existente verificado: documento completo y tipo explícitos coincidentes, junto con una respuesta aceptable y los IDs válidos.
- Resultado desconocido: timeout, desconexión, HTTP ambiguo o respuesta exitosa vacía/incompleta. Requiere revisión o reconciliación antes de otro POST.
- Error: rechazo explícito o HTTP de rechazo. No se convierte en cuenta confirmada.

El comparador de la búsqueda futura diferencia respuesta vacía, incompleta, única, ambigua y contradictoria. Conserva el documento como texto y sus ceros iniciales; no equipara cédula y RUC. Nombre, teléfono o correo por sí solos no autorizan una vinculación. El comparador puro no consulta la API ni prueba el ámbito de los IDs.

## Instalación manual y activación

La migración `20261015_001_vinculo_cliente_efact.sql` debe revisarse y ejecutarse manualmente en la misma base local del CRM. No ejecutar scripts de otros módulos para instalar esta integración. No contiene una restricción de unicidad por ID externo: su ámbito global, por empresa o por ambiente sigue sin confirmar.

La activación local queda deshabilitada por defecto. El adaptador exige `EfactRegistroLocalHabilitado=true`, `EfactAmbiente` declarado, `EfactRegistroEndpointConfirmado` idéntico al endpoint de registro existente, petición local, servidor SQL local y usuario CRM autenticado; la presencia de una tabla por sí sola no habilita envíos. No se agrega ningún valor a `Web.config` como parte de esta entrega. La habilitación queda para una intervención manual posterior a confirmar acceso, ambiente y contrato con Efact. No habilitar en producción ni asignar un ambiente inventado para superar las comprobaciones.

El transporte conserva la URL remota fija de registro existente. Una base y una petición locales NO convierten esa API en un entorno de pruebas. La confirmación del destino debe corresponder a un ambiente verificado por Efact; esta entrega no implementa cambio de endpoint ni declara la URL actual como sandbox.

Hasta aplicar y comprobar la migración, los ensayos de persistencia son simulaciones en memoria. No acreditan guardado/recarga, concurrencia o recuperación en SQL Server. La migración instalada y una prueba real autorizada constituyen hitos separados.

La reserva durable debe persistirse antes de HTTP y completarse después, sin mantener una transacción SQL durante la petición. Otro formulario, sesión o instancia no puede reclamar de nuevo el mismo vínculo reservado. Una reserva sin resultado final se conserva como incierta; no se libera automáticamente para repetir el POST después de un reinicio.

## Validación de la estructura instalada, 15/10/2026

Mediante consultas de solo lectura se verificó la base local `db_aab800_numerosacesores`: ambas conexiones del CRM apuntan a `localhost`. Coinciden las 17 columnas, sus tipos, longitudes y nulabilidad, los tres `datetime2(3)`, `rowversion`, la PK compuesta, la FK confiable sin cascadas y los cuatro CHECK habilitados y confiables. No hay triggers en clientes ni vínculos. El repositorio compilado devuelve `Disponible=true` y una consulta de clave inexistente devuelve `null`.

No existen vínculos guardados. Hay tres clientes con credenciales Efact previas y sin vínculo; requieren reconciliación con Efact antes de habilitar sus registros. No se enviaron registros ni se modificaron estos clientes.

El repositorio contrasta el documento completo con `CLIENTES.numeroIdentificacion` antes de reservar, al recuperar y al completar. Una diferencia detiene la asociación; una reserva cuya identidad cambió permanece bloqueada para revisión. Esto no acredita la titularidad real de un identificador externo, que necesita un contrato verificable de Efact.

Se corrigió únicamente el adaptador Efact para que, con la integración desactivada, continúe el guardado normal del CRM e informe que no hubo envío. No se considera una confirmación externa ni se reutiliza una confirmación antigua de Session.

Las pruebas SQL con escrituras requieren autorización adicional: como máximo dos clientes ficticios y diez vínculos, identificados por IDs exactos y un GUID. La limpieza debe verificar esos marcadores en una transacción, eliminar primero los vínculos y después los clientes, y comprobar que las filas previas permanecen intactas. Los contadores IDENTITY/rowversion pueden avanzar y no se restablecen. No se ejecuta de nuevo la migración ni se utiliza transporte HTTP en estas pruebas.

El ejecutor `tests/Run-EfactPersistenciaSqlChecks.ps1 -SoloCompilar` ya compila sin abrir conexiones SQL. El modo `-AutorizarEscrituras` exige autorización humana previa; solo acepta `localhost`, la base verificada y la misma máquina. Los casos previstos crean ocho vínculos y comprueban recuperación desde otro proceso sin Session, duplicados, concurrencia, estados existentes, respuestas incompletas, rechazo HTTP/timeout simulados, identidad equivocada y reserva interrumpida. Si la limpieza no puede garantizarse, conserva un manifiesto temporal de recuperación e informa el fallo. El cotejo posterior usa conteos y checksum agregado; no equivale a una auditoría criptográfica de todos los datos.

Con autorización expresa se ejecutó este modo el 15/10/2026: **39 comprobaciones SQL reales aprobadas**, con dos clientes ficticios y ocho vínculos, sin HTTP. Se recuperaron ambos IDs desde conexiones nuevas y un proceso independiente, se obtuvo una sola invocación simulada en la carrera concurrente y se conservaron las reservas inciertas sin reenvío. La limpieza confirmó cero residuos y coincidencia de los conteos/checksums agregados anteriores; los artefactos temporales se eliminaron. Esto acredita persistencia local, no un registro externo real ni la titularidad externa de los IDs ficticios.

Una comprobación independiente posterior, solo con SELECT, confirmó cero clientes ficticios, cero vínculos y cero ambientes SQLTEST; ambas conexiones siguen siendo locales y los envíos permanecen desactivados. `Web.config` conserva el mismo hash anterior a esta validación y no se realizaron operaciones Git de escritura.

## Contratos de pagos recibidos; implementación posterior

La búsqueda acotada en `Clases`, `Mantenimientos`, `GestionTributaria` y `db` no encontró consumidores equivalentes de los siguientes endpoints. Los `solicitudId` de Cobranza son internos y no corresponden a la firma de Efact.

### Seguimiento de recargas

```http
GET /api/documentos/recargas/{purchaseId}?idUsuario={idUsuario}
```

El contrato aportado indica aprobación, saldo aplicado, documentos, saldo actual, factura, autorización e imagen Base64. No se aportaron los nombres exactos y tipos de todas las propiedades, incluido el de la imagen. No deducirlos ni deserializarlos como un contrato confirmado.

Posteriormente, `purchaseId` se conservaría en la operación de recarga, relacionada con el vínculo Efact y, cuando corresponda, con la venta. El estado del envío, aprobación comercial, aplicación del saldo y autorización de factura son hechos diferentes. Una consulta fallida no equivale a rechazo o saldo cero.

### Pago de firma

```http
POST /api/mobile/e-rubrica/solicitudes/pago
Content-Type: application/json

{"solicitudId":456}
```

Solo están confirmados el método, ruta y cuerpo anteriores. No está confirmado si el endpoint solicita, registra o ejecuta un pago; no se inventa ese efecto económico, la autenticación ni la respuesta.

```http
GET /api/mobile/e-rubrica/solicitudes/{solicitudId}/estado-pago?idUsuario={idUsuario}
```

Posteriormente, `solicitudId` se conservaría en la operación de firma y el resultado de pago en su historial, con fecha de consulta, código/estado externo y respuesta relevante saneada. El identificador de solicitud de firma no se reutilizaría como el de una recarga o una gestión interna de Cobranza. La aprobación externa no crea por sí sola pagos, anticipos o cancelaciones en el CRM.

Para estas operaciones se propondría persistencia específica en una fase posterior, tras conocer tipos, estados y garantías de recuperación. No se crean tablas de pagos/recargas en esta fase. La imagen Base64 no se vuelca en logs; su almacenamiento privado, límites y retención requieren un diseño documental posterior.

## Información necesaria de Efact

1. Base y ambiente reales de pruebas, autenticación, cabeceras y ámbito de autorización de cada API.
2. Alcance y tipo/rango de los IDs: global, por tenant/empresa o por ambiente. Reglas que permitan definir su unicidad sin asociar clientes de empresas distintas.
3. Registro: ejemplos completos de alta, `already_registered`, rechazos y errores; códigos HTTP y correspondencia de sus IDs con documento/tipo de la solicitud.
4. Búsqueda: soporte de documento exacto, paginación, consistencia tras un registro, significado de lista vacía y cómo recuperar `idVendedor` y tipo de identificación verificables.
5. Idempotencia y recuperación: cómo reconciliar un POST de resultado desconocido; garantías frente a solicitudes repetidas y concurrentes. No se asumirá que un error o timeout significa que no se creó la cuenta.
6. Recargas: JSON completo con nombres/tipos, estados, fechas, factura/autorización y formato/MIME/límites de la imagen Base64; frecuencia y límites de consulta.
7. Firma: efecto exacto de `/solicitudes/pago`, respuestas y errores, transiciones del estado de pago, validación de titularidad de `solicitudId`, idempotencia y recuperación después de timeout.

## Verificación

Las pruebas locales de `Run-EfactRegistroClienteChecks.ps1 -CompileMarkup` aprobaron 165 comprobaciones con `HttpMessageHandler` simulado y repositorio en memoria; no envían tráfico externo ni SQL. Cubren parsing de IDs y estados, saneamiento de logs, identidad, reservas concurrentes y continuidad entre coordinadores sin Session. La compilación ASPX aislada comprueba el markup sin ejecutar el flujo de alta. Debug compila correctamente. Se conserva la advertencia previa de dependencia `System.Net.Http`.

La suite previa de paquetes de facturación no logra compilar su ejecutor aislado: falta su dependencia `AspxMvc.Datos.DB_9AE444_facturacionAvEntities` (CS0234). No se modificaron sus archivos ni los servicios protegidos; este fallo impide declarar aprobada esa regresión.

La estructura y la persistencia SQL local ya fueron verificadas. La fase 1 continúa abierta: faltan la reconciliación de las cuentas previas, el contrato externo confirmado y las operaciones de vinculación/pruebas externas autorizadas. La interfaz se compiló y su continuación con Efact desactivado se probó mediante un contexto simulado; no se realizó un alta o edición completa desde el navegador.
