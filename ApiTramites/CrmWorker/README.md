# Worker CRM - Seguimiento de Trámites

Este Worker reutiliza la lógica probada de `ApiTramites` pero trabaja directamente contra SQL Server del CRM. No consume una API propia ni usa Excel/JSON de credenciales.

## Flujo

El Worker consulta primero el estado público de los trámites activos de `GTSEGUIMIENTOTRAMITES`. La búsqueda autenticada de documentos se inicia cuando el SRI responde `NOTIFICADO`.

- `tramiteEnLinea = 0`: usa `SriProvidenciaRobustaService` para providencias y resoluciones, incluidas las devoluciones de IVA. Si no obtiene documentos electrónicos, consulta el Historial y las notificaciones físicas con la misma sesión.
- `tramiteEnLinea = 1`: usa `SriHistorialTramitesService` -> Trámites / Historial de mis trámites.
- Las rutas de respaldo no cambian el canal `tramiteEnLinea`. Cada PDF se valida contra el número del trámite antes de guardarlo.
- El número de resolución/providencia se lee desde la columna `Número de Documento`. Las direcciones de oficina con nombres y guiones no se utilizan como identificadores; sin un encabezado reconocido solo se admite un código numérico SRI completo.
- Las credenciales se obtienen por `idCliente` desde `CLIENTEPASSWORD`.
- Cada trámite se procesa en un `try/catch` independiente; un fallo no detiene el lote.
- Los PDFs se guardan por defecto en `AspxMvc/Documentos/SeguimientoTramites` y SQL conserva la ruta web.
- Una revisión con documentos pendientes o errores no muestra el aviso de finalización correcta. Los fallos de búsqueda quedan registrados para su revisión.
- La liquidación también se extrae del PDF de la resolución: tabla de compensación/neto o importes explícitos del apartado RESUELVE. Se comprueba la pertenencia al trámite y que total menos compensación sea igual al neto. Los ceros requieren evidencia explícita.
- Una resolución bancaria completa aporta los importes reconocidos y la forma de pago sin consultar módulos de notas de crédito. La fecha de resolución no se guarda como fecha de emisión o acreditación efectiva.
- La fecha de acreditación se completa según la forma de pago confirmada: para `BANCO`, se usa la lupa `Visualizar Acreditación` en Historial de mis trámites, con estado `Acreditada`, fecha válida, monto positivo y una fila única con trámite y resolución exactos; para `NOTA DE CREDITO`, se usa la emisión real identificada en el buzón por el trámite y la resolución. No se usan fechas de resolución, endoso ni candidatos aproximados del estado de cuenta. Ambas rutas llenan `fechaAcreditacionFinal` únicamente cuando está vacía, conservan la evidencia en `GTSEGUIMIENTOTRAMITESLOG` y registran `ACREDITACION_AUTOMATICA` al completar la fecha; los datos insuficientes quedan como `ACREDITACION_PENDIENTE`. También se completa la fecha de notas con importes ya validados. El guardado no cierra órdenes, no cambia la negociación ni sustituye fechas existentes. La acreditación de una nota corresponde a recibir el saldo electrónico; el pago posterior de su negociación se gestiona por separado. Seguimiento y Liquidaciones no consideran la fecha por sí sola como un cierre; guardar un borrador conserva la etapa y `Guardar y Cerrar` mantiene la fecha de acreditación ya obtenida.
- Para notas de crédito se conservan el buzón y el estado de cuenta y se completa la búsqueda de compensaciones. Solo se combinan fuentes con importes coincidentes. Las resoluciones financieras ya validadas y la forma de pago fijada manualmente se conservan.
- El endoso automático requiere una emisión identificada por trámite/resolución en el buzón, saldo inicial cero, importe exacto y como siguiente movimiento un endoso total que deje cero, sin empates de fecha/hora. Se recorren todas las páginas y se comprueba en la lupa el nuevo beneficiario. La similitud entre códigos no se utiliza. Emisiones acumuladas, endosos parciales, otros movimientos y consultas incompletas quedan pendientes.
- La evidencia se guarda en `GTSEGUIMIENTOTRAMITESLOG`: `ENDOSO_SRI` contiene el código en `estadoNuevo`, la emisión en `estadoAnterior` y el detalle en JSON en `detalleTecnico`; `ENDOSO_PENDIENTE` explica por qué no se asignó. No crea liquidaciones ni sustituye códigos manuales. También consulta endosos de notas de crédito cuya resolución ya está validada, sin modificar sus importes. No incluye trámites cerrados o inactivos.
- Las migraciones `AspxMvc/db/20261029_001_negociacion_con_numeros.sql` y `AspxMvc/db/20261029_002_cierre_manual_reclamos.sql` deben estar aplicadas antes de usar esta versión. Para ventas nuevas de los reclamos 66–69, `NegociacionConNumeros=0` conserva el trámite activo en CONTESTACION y habilita Finalizar orden con confirmación humana, sin enviarlo a Notas y Negociaciones. La consulta de importes, forma de pago, emisión y endoso se realiza independientemente de esa elección. El worker nunca solicita el parámetro de cierre manual. Con valor 1, al terminar la revisión se aplica `GTResolverRutaReclamo`: la orden entra a `EN_NEGOCIACION` y aparece en Notas y Negociaciones. El worker sigue pudiendo completar endosos pendientes mientras el trámite siga activo; nunca inventa un código. Los valores NULL conservan el comportamiento anterior. La transición es idempotente y también se aplica al registrar la resolución manualmente. Recompilar este proyecto actualiza la ejecución local con `dotnet run`; las instalaciones que usan `App_Data/CrmWorker` requieren desplegar su publicación actualizada.
- El único beneficiario admitido es NÚMEROS ASESORÍA LEGAL Y TRIBUTARIA S.A.S. (`1793225825001`). La búsqueda exige coincidencia exacta; cualquier otro destinatario queda pendiente y no se asigna automáticamente. Este filtro no puede cambiarse mediante variables de entorno.
- Notas y Negociaciones usa el último endoso confirmado como respaldo de su columna `Cód. Endoso` y del formulario Gestionar. Comprueba trámite, resolución y beneficiario contra la evidencia guardada; los códigos manuales conservan prioridad. El código automático no se muestra en Seguimiento ni en su bitácora visible. No requiere nuevas columnas de base de datos.

## 1. Base de datos

Ejecutar una sola vez:

`AspxMvc/db/20260902_005_tramite_en_linea.sql`

Esto agrega:

- `AnalisisOportunidadTramite.TramiteEnLinea`
- `GTSEGUIMIENTOTRAMITES.tramiteEnLinea`

Los registros previos quedan con valor `0` (trámite normal).

## 2. Compilar

Desde la raíz del repositorio:

```powershell
dotnet restore .\ApiTramites\CrmWorker\ApiTramites.CrmWorker.csproj
dotnet build .\ApiTramites\CrmWorker\ApiTramites.CrmWorker.csproj
powershell.exe -ExecutionPolicy Bypass -File .\ApiTramites\CrmWorker\bin\Debug\net8.0\playwright.ps1 install chrome
```

## 3. Configurar conexión sin guardar secretos

En la misma consola:

```powershell
$env:CRM_CONNECTION_STRING="Server=...;Database=...;User Id=...;Password=...;TrustServerCertificate=True;"
```

Opcionales:

```powershell
$env:CRM_SEGUIMIENTO_DOCUMENTOS="C:\ruta\AspxMvc\Documentos\SeguimientoTramites"
$env:CRM_CHROME_PROFILE_ROOT="C:\ruta\perfiles-sri-crm"
```

## 4. Ejecutar

```powershell
dotnet run --project .\ApiTramites\CrmWorker\ApiTramites.CrmWorker.csproj
```

Solo procesará trámites cuyo `estadoSri` sea `NOTIFICADO`.

## Publicar junto al sitio web

El servidor publicado no ejecuta el proyecto fuente mediante `dotnet run`. Genere una publicación de Windows autosuficiente desde la raíz del repositorio:

```powershell
dotnet publish .\ApiTramites\CrmWorker\ApiTramites.CrmWorker.csproj -c Release -r win-x64 --self-contained true -o C:\Users\eaber\Desktop\PublicadoUltimo\App_Data\CrmWorker
$env:PLAYWRIGHT_BROWSERS_PATH="C:\Users\eaber\Desktop\PublicadoUltimo\App_Data\CrmWorker\pw-browsers"
powershell.exe -ExecutionPolicy Bypass -File C:\Users\eaber\Desktop\PublicadoUltimo\App_Data\CrmWorker\playwright.ps1 install chromium
Copy-Item -LiteralPath "C:\Program Files\Google\Chrome\Application" -Destination "C:\Users\eaber\Desktop\PublicadoUltimo\App_Data\CrmWorker\google-chrome" -Recurse -Force
```

Después de publicar el sitio web, suba con FileZilla la carpeta completa:

`PublicadoUltimo\App_Data\CrmWorker` → `App_Data/CrmWorker`

Debe incluir `ApiTramites.CrmWorker.exe`, `ApiTramites.CrmWorker.dll`, `appsettings.json`, todas las DLL generadas y la carpeta `pw-browsers`. `google-chrome` se conserva como respaldo opcional. No suba únicamente el `.exe` ni la carpeta con el código fuente.

En el servidor también se requiere:

- Permiso de ejecución sobre `App_Data/CrmWorker`.
- Permiso de escritura sobre `App_Data/CrmWorkerData`, `App_Data/CrmWorkerFinalizacion.json` y `Documentos/SeguimientoTramites`.
- En IIS, `Load User Profile = True` para el grupo de aplicaciones.

En IIS, el Worker usa primero el Chromium de `pw-browsers` con agente de usuario normal de Chrome y sin las marcas de automatización que interfieren con la autenticación del SRI. `google-chrome` queda como respaldo para instalaciones sin Chromium. El modo headless real se activa automáticamente porque IIS no dispone de escritorio interactivo.

La aplicación usa primero el ejecutable publicado. Si no existe, en desarrollo local conserva el recorrido anterior mediante `dotnet run`.

## Prueba recomendada

1. Ejecutar la migración SQL.
2. Crear/usar una oportunidad y marcar **Trámite en línea** si corresponde.
3. Ingresar número de trámite y valor solicitado; pulsar **Guardar datos**.
4. Confirmar en SQL que `GTSEGUIMIENTOTRAMITES.tramiteEnLinea` conserva el valor.
5. Para la prueba controlada, usar un registro cuyo `estadoSri` ya esté `NOTIFICADO`.
6. Ejecutar el Worker.
7. Revisar `GTSEGUIMIENTOTRAMITES`, `GTSEGUIMIENTOTRAMITESLOG` y la carpeta de PDFs.

## Ejecución automática

Para registrar la ejecución diaria a las 09:10 en el servidor, abra PowerShell como administrador y ejecute:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install-ScheduledTask.ps1 -WebRoot "C:\ruta\del\sitio\publicado"
```

La tarea se ejecuta como `SYSTEM`, inicia aunque se haya omitido la hora por un reinicio, evita ejecuciones simultáneas y vuelve a intentar hasta dos veces si falla. No envía `CRM_CLIENTE_FILTRO` ni `CRM_TRAMITES_PAGINA`, por lo que procesa todos los trámites activos y no finalizados con número de trámite. El lanzador lee la conexión desde `Web.config` sin guardarla en la tarea y escribe sus registros en `App_Data\CrmWorkerLogs`.

En una estación local sin PowerShell elevado se puede agregar `-CurrentUser`. En ese modo la tarea se ejecuta automáticamente cuando ese usuario mantiene una sesión de Windows iniciada.
