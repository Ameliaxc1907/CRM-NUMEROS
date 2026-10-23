# Validación manual de Fases 5 y 6

Estas comprobaciones no fueron ejecutadas por Codex. Utilizar un entorno autorizado de pruebas, con respaldos y datos de prueba identificables. No cambiar controles del antivirus ni ejecutar el worker o servicios SRI como parte de estas comprobaciones.

## Preparación por el DBA

1. Confirmar las migraciones anteriores: expediente, comprobante SRI, resolución definitiva y liquidación comercial.
2. Revisar y ejecutar manualmente `20261023_004_resolucion_financiera_documentos_liquidacion.sql`. Crea dos tablas y cinco columnas anulables en liquidación. No completa datos anteriores.
3. Ejecutar `20261023_003_verificar_fase5_resolucion.sql` y revisar todos los resultados, tipos, defaults y FK. Los resultados `FALTANTE` o `REVISAR` impiden dar por preparada la estructura.
4. Confirmar que el proceso web pueda crear y leer `App_Data/LiquidacionesDevolucion`. Su contenido no debe exponerse como archivos públicos. Conservar los respaldos documentales con los de la BD.
5. Revisar con seguridad los bloqueos previos de `AuthorizationManager` y del ejecutable de pruebas. Usar un ejecutor aprobado con las protecciones activas. `Run-Fase5Checks.ps1` y `Run-Fase6Checks.ps1` admiten `-CompileOnly`; compilar no significa ejecutar sus pruebas.

## Recorrido con datos nuevos

| Caso | Resultado esperado |
|---|---|
| Usuario sin rol de Análisis/Administración, inactivo o sin identidad | Rechazo en servicio y descarga; sin cambios |
| Expediente sin F701 o carta validados; documento de otra orden | Permanecen los bloqueos de Fases 1-4 |
| Presentación sin número o comprobante PDF | Se mantiene el bloqueo de Fase 4 |
| Primera resolución manual válida | Fila operativa, instantánea tipada y bitácora en una transacción |
| Regrabar resolución validada, o con liquidación asociada | Rechazo; no cambia la instantánea |
| Resolución histórica sin instantánea | Bloqueo y revisión manual; nunca se genera una instantánea a partir de datos actuales |
| Diferencia operativa de contestación, fecha, capital, total, compensación, neto o modalidad | Bloqueo del avance; la instantánea no se modifica |
| IDs cruzados de trámite, orden o venta | Rechazo del guardado |
| Cambiar porcentaje sin pulsar Calcular y guardar | El servicio recalcula; exige justificación si el honorario final difiere |
| Importes con coma/punto, más de dos decimales, valores negativos y porcentaje fuera de rango | Lectura coherente o rechazo explícito; sin redondeo monetario silencioso |
| NCD con código pero sin evidencia revisada | No emite hoja ni acepta |
| Evidencia de endoso PDF y confirmación humana | Guarda archivo privado, hash, usuario y fecha; después permite emitir hoja |
| Emitir hoja | Archiva HTML imprimible con liquidación, resolución, valores, referencia financiera, usuario y fecha |
| Aceptar sin PDF, sin revisión humana o sin hoja vigente | Rechazo; permanece PENDIENTE |
| Cambiar el borrador después de emitir hoja | Invalida referencias vigentes; conserva archivos anteriores y exige nueva emisión/revisión |
| Firma referida a otra liquidación, hoja anterior o valores anteriores | Rechazo |
| PDF firmado y revisado de la hoja vigente | Respaldo, vínculo y transición PENDIENTE a ACEPTADA en una transacción |
| Intentar aceptar de nuevo una liquidación PAGADA/ANULADA/ACEPTADA | Rechazo |
| Alterar/eliminar físicamente un respaldo de prueba | Descarga y avance rechazan la falta o el hash distinto |
| Cartera, factura, cierre o finalización sin respaldo completo | Bloqueo en backend, sin movimiento financiero |
| Fallo controlado de SQL durante guardado documental | Rollback y limpieza del archivo nuevo si no se intentó Commit |
| Resultado incierto de Commit | Conservar archivo; revisar manualmente BD y repositorio antes de limpiar |

Las diferencias operativas y los fallos SQL deben simularse solo bajo control humano en la BD de pruebas; no se adjunta un script que modifique datos. Verificar la hoja en pantalla e impresión, el PDF firmado y los enlaces autenticados. Las pruebas puras y estáticas no demuestran este recorrido.

## Decisiones pendientes

- Confirmar el porcentaje pactado y su aprobación comercial. La sugerencia viene de la venta; no se toma el 15 % de la semilla global como una tarifa aprobada.
- Confirmar la presentación final de la hoja y la evidencia válida de firma/endoso. La verificación implementada es humana; no certifica firmas electrónicas ni consulta entidades externas.
- Las correcciones de resoluciones históricas o diferencias operativas requieren un procedimiento aprobado. No hay reparación, relleno ni revalidación automática.

## Correcciones previas a Fase 7: pruebas adicionales pendientes

La suite `Fase6Checks.cs` incorpora pruebas locales de pertenencia de cliente, creación exclusiva paralela, limpieza ante fallo simulado de inserción y archivos ausentes/alterados. Estas pruebas de componentes no sustituyen las siguientes pruebas de integración. No ejecutar contra datos reales ni sin autorización para crear y modificar el conjunto sintético de pruebas.

Verificación local de estas correcciones: compilación Debug correcta, compilación de las suites Fases 5-6 correcta, 24 comprobaciones estáticas y `git diff --check` satisfactorios. El intento normal de ejecutar `Run-Fase6Checks.ps1 -SkipBuild` volvió a bloquearse por la detección de antivirus sobre `Fase6Checks.exe`, reportada durante la limpieza del runner. No produjo resultados dinámicos válidos; no se intentó otra vía de ejecución. No se ejecutaron SQL, BD ni interfaz.

| Caso en el entorno autorizado | Resultado esperado |
|---|---|
| Liquidación aceptada del cliente A y deuda de A | Compensación conserva cálculos y respaldos existentes |
| Misma liquidación y deuda de B, incluida una lista mixta A/B | Rechazo de la operación completa; ningún pago, saldo ni detalle confirmado |
| Dos solicitudes simultáneas para la misma liquidación | Una confirma; la otra vuelve a comprobar aceptación/estado y se rechaza; sin doble aplicación |
| Dos liquidaciones del mismo cliente sobre la misma deuda | La segunda lee el saldo ya confirmado bajo bloqueo; nunca se supera el saldo disponible |
| Intento concurrente de cambiar el propietario de una deuda | La fila bloqueada no cambia durante la compensación; una deuda ajena siempre se rechaza |
| Cargas simultáneas del mismo tipo y nombre | Archivos distintos; la restricción de BD decide el registro admitido; el rechazo limpia únicamente su archivo nuevo |
| Fallo controlado de INSERT documental antes del Commit | Rollback; limpieza del archivo nuevo; conservación de todos los respaldos anteriores |
| Commit documental con resultado incierto | Conservación del archivo nuevo y revisión manual; nunca borrar un respaldo posiblemente confirmado |
| F701/carta con archivo ausente, alterado, sin hash o ruta de otra orden | No habilita firma, validación ni pase a Análisis/Seguimiento; no se cambian estados automáticamente |
| Comprobante SRI no íntegro | Bloqueo del pase a Seguimiento dentro de su transacción |
| Reemplazo de comprobante SRI y fallo posterior de envío | Se conserva la compensación de Fase 4 y el respaldo histórico anterior |

Para simular ausencia o alteración, usar únicamente copias sintéticas y conservar su original fuera de la ruta del ensayo. La solución no cambia el esquema ni repara documentos históricos. Los cambios externos en el sistema de archivos y SQL no constituyen una transacción distribuida; siguen siendo necesarios los permisos de almacenamiento y los respaldos.

## Archivos de esta entrega

| Archivos | Motivo |
|---|---|
| `GestionTributaria/ResolucionDefinitivaService.cs`, `Seguimiento.aspx` | Registro protegido e instantánea financiera; bloqueo compartido para la modalidad provisional y el registro completo |
| `GestionTributaria/DevolucionLiquidacionService.cs` | Cálculo en servidor, correspondencia de IDs, auditoría y guardas de aceptación en las rutas existentes |
| `GestionTributaria/LiquidacionDevoluciones.aspx`, `.aspx.cs`, `.aspx.designer.cs` | Borrador, evidencia de endoso, hoja emitida y aceptación firmada |
| `GestionTributaria/LiquidacionDocumentoService.cs`, `LiquidacionDocumento.ashx`, `.ashx.cs`, `AspxMvc.csproj` | Archivo privado, hash, vínculos documentales y descarga autenticada |
| `GestionTributaria/OrdenesDevolucionesGestionService.cs` | Exigir la misma aceptación y respaldos antes de finalizar |
| `tests/Fase5Checks.cs`, `Fase6Checks.cs`, `Run-Fase5Checks.ps1`, `Run-Fase6Checks.ps1` | Reglas puras, regresiones estáticas y opción de solo compilar |
| Scripts `20261023_003`, `20261023_004`, esta guía e `informe_implementacion.md` | Modelo autorizado, verificador y evidencia con sus límites |
# Validación adicional de la integración provisional de Fase 7

No sustituye las pruebas previas ni autoriza crear/modificar registros. Usar únicamente la instancia/base local, URL, usuarios y fixtures que QA autorice; mantener worker y servicios externos aislados. No reutilizar datos de producción. No cambiar Web.config ni permisos para resolver la conexión.

1. El responsable de BD revisa y ejecuta manualmente el script 006 de IVA autorizado, si falta; el agente no lo ejecutó. Ejecutar el verificador 007 de solo lectura y conservar sus resultados. No volver a aplicar las migraciones anteriores. Una liquidación histórica con IVA nulo debe bloquearse para revisión, sin relleno automático.
2. Desde Órdenes Aceptadas, abrir una orden en Seguimiento con resolución financiera validada. Revisar el enlace a liquidación y correspondencia cliente–orden–venta–trámite. Probar usuario no autorizado y un identificador cruzado; deben rechazarse sin persistencia.
3. En un borrador sintético sin pagos previos, editar base con justificación. Verificar IVA de la venta (sin fijar una tasa de prueba como regla), redondeo, total, neto SRI intacto y subtotal neto menos total. Comparar venta, liquidación y bitácora. Emitir hoja y verificar desglose/huella. Cambiar base debe invalidar hoja/firma/endoso vigentes; una versión anterior no puede habilitar aceptación.
4. Registrar endoso revisado con evidencia cuando corresponda y firma de la hoja vigente. Después de aceptar, la base no debe editarse. Verificar ausencia de nuevos CobranzaPago por la sola retención y conservación del saldo contable real. La propia venta debe desaparecer del listado de cobro disponible; un intento directo por ID, distribución legacy o acuerdo inicial debe rechazarse con mensaje de retención provisional.
5. Con otra deuda del mismo cliente: compensar una parte y verificar un único pago nativo, cuotas, gestión, bitácora, detalle, neto y saldo remanente; el total consultado/remanente comprende todas las deudas disponibles del cliente, no solo las seleccionadas. Confirmar que la sincronización normal no revive condonaciones ya registradas. La condonación conserva el cálculo preexistente: también reduce el neto del cliente; obtener confirmación comercial antes de usarla realmente.
6. Probar deuda ajena, lista mixta, duplicados y dos solicitudes concurrentes (misma liquidación y liquidaciones distintas sobre la misma deuda). Rechazo o rollback sin aplicaciones parciales; no sobrepago ni repetición. Conservar resultados SQL antes/después en SSMS y mensajes de gestión. Estas pruebas necesitan autorización expresa para registros sintéticos y concurrencia.
7. Probar archivos ausentes, alterados o cruzados, divergencia operativa frente a instantánea, firma de hoja anterior y liquidación con venta alterada: deben bloquear el avance. Alterar archivos o simular fallos requiere autorización adicional y una copia restaurable del entorno. Ante Commit incierto, detenerse y revisar evidencia; no reintentar ni limpiar a ciegas.
8. Cierre sin cartera: rechazar mientras existan otras deudas disponibles; permitir cuando solo quede la venta reservada o no haya deudas, sin fabricar pagos para honorarios. Registrar factura externa por el total firmado: mismo registro es idempotente; datos diferentes deben bloquear sobrescritura. Mantener la leyenda provisional aun en estado operativo PAGADA.

Para comprobaciones de fuente: `tests/Run-Fase7Checks.ps1 -StaticOnly`. Para compilar suites sin ejecutarlas: `-SkipBuild -CompileOnly` después de Debug. `-RunDynamic` requiere el ejecutor aprobado por Seguridad y ejecuta funciones en memoria y archivos temporales de las suites 5–7; no sustituye BD/UI. No usar carga alternativa de assemblies para sortear el antivirus. Restauración de fixtures/archivos solo por QA con resultado transaccional confirmado y procedimiento autorizado; conservar documentos históricos.

