# PLAN TÉCNICO DE IMPLEMENTACIÓN: FLUJO DE SALDOS A FAVOR DE RENTA, TRÁMITES SRI Y LIQUIDACIÓN COMERCIAL

> **Estado**: BORRADOR DE PLANIFICACIÓN TÉCNICA — PENDIENTE DE REVISIÓN Y AUTORIZACIÓN (NO APROBADO PARA IMPLEMENTACIÓN)  
> **Propósito**: Plan ordenado por fases para reestructurar el ciclo de recuperación de saldos a favor de renta sin alterar código, bases de datos ni módulos protegidos existentes.  

---

## 1. CLASIFICACIÓN EPISTÉMICA DEL PROYECTO

### 1.1. Hechos Comprobados en el Código Existente
1. **Módulo de Declaración de Renta**: [`DeclaracionRenta.aspx`](file:///c:/Users/ameli/source/repos/CRM/AspxMvc/GestionTributaria/DeclaracionRenta.aspx) calcula en su ciclo de vida la casilla 868 (impuesto causado) y la casilla 869 (saldo a favor del contribuyente) a partir de `dbo.GTINICIAL`, agregaciones de IVA/retenciones y la clase `Clases.valida`. No posee persistencia directa de la casilla 869 en una tabla relacional independiente.
2. **Relación Ventas – Órdenes**: La tabla `dbo.GTORDENESDEVOLUCIONES` se relaciona en proporción 1:1 con `dbo.GTCLIENTESSERVICIOS` mediante la columna `VentaId = GTCLIENTESSERVICIOS.sec`. Toda orden nace de una venta de servicios de devolución (servicios 60, 61, 66, 67, 68 o 69).
3. **Mecanismo Contable de Cartera**: `dbo.CobranzaDocumento` registra las deudas por venta (`OrigenDocumento = 'GTCLIENTESSERVICIOS'`, `IdOrigen = venta.sec`). `CobranzaDataAccess.AplicarDisponibilidadOrdenesDevoluciones()` activa documentos de cobranza cuando la orden pasa a `Etapa = 'EN_COBRANZA'` y `Aceptacion = 'ACEPTADA'`.
4. **Automatización SRI en Segundo Plano**: No existe un archivo compilado `ApiTramites.CrmWorker.exe`. El procesamiento asíncrono se realiza mediante el manejador [`GestionTributaria/WorkerFinalizacion.ashx`](file:///c:/Users/ameli/source/repos/CRM/AspxMvc/GestionTributaria/WorkerFinalizacion.ashx), coordinado con el archivo de estado [`App_Data/CrmWorkerFinalizacion.json`](file:///c:/Users/ameli/source/repos/CRM/AspxMvc/App_Data/CrmWorkerFinalizacion.json), scripts SQL de lotes secuenciales (`db/20260904_008_preparar_lotes_worker.sql`) y la caché de comprobantes XML en disco en `App_Data/SriRecibidos/{RUC}/` (`SriComprobantesXmlCache.cs`).
5. **Diferenciación de Trámites SRI**: En `TramitesAnalisis.aspx` y `dbo.GTSEGUIMIENTOTRAMITES`, la columna booleana `tramiteEnLinea` separa los trámites por canal. Los campos `valorAprobado`, `valorAprobadoIntereses`, `valorDeudaCompensada` y `valorDevolucionCompensada` coexisten en `GTSEGUIMIENTOTRAMITES`.

### 1.2. Requisitos Confirmados por el Negocio
1. **Reutilización Estricta de la Declaración de Renta**: No se creará una vista paralela (queda descartada la página `AnalisisSaldoFavor.aspx`). No se duplicarán fórmulas de cálculo ni se modificarán los módulos de Renta o IVA.
2. **Preservación de la Automatización SRI**: Mantener el seguimiento automatizado y distinguir claramente la presentación inicial (que requiere radicación manual en portal o ventanilla SRI) del seguimiento posterior (automatizado por el CRM).
3. **Expediente Inicial vs. Documentación Posterior**: Separación física y lógica entre los documentos iniciales de gestión (Formulario 701 y Carta de Autorización) y los documentos comerciales posteriores (Resolución SRI, Liquidación Comercial, Endoso de NCD y recibos de pago).
4. **Carga y Validación Humana de Firmas**: La carta inicial no se genera dinámicamente; se cargará el PDF firmado. La validación la ejecuta manualmente el asesor en visor web (`PENDIENTE_FIRMA` $\to$ `FIRMADO` $\to$ `VALIDADO` / `RECHAZADO`).
5. **No Duplicación de Ventas ni Movimientos**: La liquidación se aplica sobre la venta del expediente ya existente en `GTCLIENTESSERVICIOS`, sin crear nuevas ventas redundantes. Las deudas de cartera se descuentan únicamente tras la aceptación formal del cliente.

### 1.3. Supuestos y Reglas Pendientes de Confirmación
1. **Plantilla Oficial de la Carta de Autorización**: El texto definitivo, cláusulas legales y diseño corporativo están pendientes de entrega por la dirección del negocio.
2. **Tabla de Porcentajes de Honorarios**: Pendiente confirmar si se aplicará un porcentaje fijo escalonado o si el valor precalculado será 100% editable por el asesor con justificación obligatoria.
3. **Políticas de Descuento de Cartera**: Pendiente validar si el descuento sobre deudas pendientes en `CobranzaDocumento` cubre únicamente capital o si incluye intereses y recargos comerciales.
4. **Facturación de Honorarios**: Pendiente confirmar si se integrará el servicio automático de emisión electrónica con la API de Efact o si la factura se gestionará por el procedimiento administrativo estándar de cobranzas.
5. **Requisitos Bancarios**: Pendiente validar qué entidades bancarias exigen certificación física original vs. estado de cuenta digital para la acreditación por parte del SRI.

---

## 2. MAPEO RELACIONAL EXISTENTE: VENTAS, EXPEDIENTES Y COBRANZAS

Para evitar la duplicación de ventas y asientos contables, el flujo propuesto se ancla en el modelo ya existente:

```mermaid
graph LR
    subgraph Venta_Original [Venta del Servicio de Devolución]
        V["dbo.GTCLIENTESSERVICIOS<br/>(sec = VentaId, idServicio = 68/69)"]
        CD["dbo.CobranzaDocumento<br/>(IdOrigen = VentaId, SaldoPendiente)"]
        V --> CD
    end

    subgraph Expediente_Devolucion [Gestión Operativa de la Orden]
        O["dbo.GTORDENESDEVOLUCIONES<br/>(Id, VentaId, Estado)"]
        G["dbo.GTOrdenDevolucionGestion<br/>(OrdenId, Etapa, Aceptacion)"]
        O --> G
        V --> O
    end

    subgraph Cartera_Previa [Deudas Previas del Cliente]
        CD_OLD["dbo.CobranzaDocumento<br/>(Deudas anteriores del cliente)"]
        CP["dbo.CobranzaPago<br/>(Amortización post-aceptación)"]
        CD_OLD --> CP
    end

    subgraph Liquidacion_Comercial [Fase Financiera Final]
        LIQ["dbo.GTLiquidacionDevolucion<br/>(OrdenId, Honorarios, Neto)"]
        DET["dbo.GTLiquidacionDevolucionDetalleDeuda<br/>(Amortización individual)"]
        LIQ --> DET
        DET --> CP
    end
```

- **Regla Anti-Duplicación**: No se inserta una nueva fila en `GTCLIENTESSERVICIOS` al momento de liquidar. Se actualiza el monto de honorarios definitivo en la venta original de la orden (`VentaId`), regularizando su saldo correspondiente en `CobranzaDocumento`.

---

## 3. DIFERENCIACIÓN CONCEPTUAL DE MONTOS FINANCIEROS Y TRIBUTARIOS

| Concepto | Origen / Entidad | Definición y Tratamiento Contable | ¿Afecta Honorarios? |
| :--- | :--- | :--- | :---: |
| **Saldo Analizado** | Casilla 869 de `DeclaracionRenta.aspx` | Saldo a favor estimado según el cálculo de la declaración de renta anual. Base de prospección comercial. | No |
| **Monto Solicitado** | Formulario 701 / Solicitud formal | Valor monetario efectivamente reclamado en el trámite radicado ante el SRI. | No |
| **Monto Aprobado (`valorAprobado`)** | Resolución Definitiva SRI | Capital principal que la autoridad tributaria reconoce y ordena devolver. | **Sí** (Base de cálculo) |
| **Total con Intereses (`valorAprobadoIntereses`)** | Resolución Definitiva SRI | Contrato existente: capital más intereses. Los intereses aislados se obtienen restando `valorAprobado`; no se vuelve a sumar el capital a este campo. | **Sí** (Incluidos en la base) |
| **Compensación de Oficio (`valorDeudaCompensada`)** | Resolución Definitiva SRI | Retención legal que el SRI ejecuta para cobrar deudas tributarias firmes del cliente con el Fisco. | No es deuda Números |
| **Valor Devuelto Líquido (`valorDevolucionCompensada`)** | Resolución Definitiva SRI | Monto neto final que el SRI entrega tras deducir sus compensaciones tributarias de oficio. | Base neta efectiva |
| **Valor Acreditado** | Depósito bancario | Fondos transferidos a la cuenta del contribuyente (cuando la modalidad es Acreditación Bancaria). | Forma de pago |
| **Nota de Crédito (NCD)** | Depósito bursátil / DECEVALE | Título valor desmaterializado emitido cuando la devolución no es en efectivo. Requiere endoso. | Título negociable |

> [!WARNING]
> Un requerimiento informativo, una providencia de descargos o una extracción temporal en cero **no representan una resolución desfavorable**. Representan actos administrativos de sustanciación que requieren gestión técnica del analista.

---

## 4. ANÁLISIS NORMATIVO DEL FORMULARIO 701

- **Naturaleza en el CRM**: Se mantiene como un **requisito documental interno** obligatorio definido por las políticas de control y auditoría de Números Software.
- **Verificación Normativa ante el SRI**:
  - Para trámites **en línea** (portal SRI en Línea), el contribuyente firma una solicitud electrónica nativa generada por el sistema web del SRI. No obstante, el Formulario 701 físico o en borrador sirve de respaldo preliminar y checklist de retenciones.
  - Para trámites **presenciales** (Secretaría / Ventanilla SRI), la entrega del Formulario 701 foliado continúa siendo exigida en dependencias donde no opera la recepción electrónica simplificada.

---

## 5. PLAN TÉCNICO ORDENADO POR FASES

```mermaid
flowchart TD
    F1["Fase 1: Detección Saldo a Favor y Notificación Comercial<br/>(Reutilización Declaración de Renta)"] --> F2["Fase 2: Aceptación Inicial y Expediente Documental<br/>(F701 y Carta PDF - Separación Documental)"]
    F2 --> F3["Fase 3: Validación Obligatoria y Traslado a Análisis<br/>(Compuerta Bloqueante Manual)"]
    F3 --> F4["Fase 4: Presentación SRI (Manual) y Seguimiento (Automático)<br/>(En Línea / Presencial)"]
    F4 --> F5["Fase 5: Registro de Resolución y Diferenciación de Saldos<br/>(Capital, Intereses, Compensación SRI)"]
    F5 --> F6["Fase 6: Liquidación Comercial Financiera y Aceptación Cliente<br/>(Honorarios Editables Auditados)"]
    F6 --> F7["Fase 7: Aplicación de Cartera Post-Aceptación y Facturación<br/>(Proceso Contable Cobranzas Existente)"]
    F7 --> F8["Fase 8: Finalización y Cierre de la Orden<br/>(Compuerta No Invasiva)"]
```

### Fase 1: Detección del Saldo a Favor y Notificación Comercial
- **Objetivo**: Aprovechar el análisis ya generado en la vista de Declaración de Renta para identificar contribuyentes con casilla 869 $> 0.00$ y transferir la oportunidad al equipo comercial.
- **Alcance Técnico**:
  - No crear páginas nuevas de análisis ni duplicar código tributario.
  - Reutilizar los registros generados al procesar declaraciones en `dbo.GTINICIAL`.
  - Notificar al vendedor asignado para iniciar el contacto con el cliente.
- **Archivos Afectados**: `GestionTributaria/DeclaracionRenta.aspx.cs` (solo lectura de variables de sesión), `GestionTributaria/PrincipalFlujo.aspx.cs`.
- **Tablas**: `dbo.GTINICIAL`, `dbo.CLIENTES`, `dbo.GTCLIENTESSERVICIOS`, `dbo.GTORDENESDEVOLUCIONES`.
- **Validaciones**: Casilla 869 $> 0.00$; no generar órdenes duplicadas para el mismo cliente y ejercicio fiscal.
- **Riesgos**: Intentar leer valores de controles de servidor fuera del ciclo de vida de la página.

### Fase 2: Aceptación Inicial y Carga de Expediente Documental
- **Objetivo**: Registrar la decisión comercial del cliente y habilitar el repositorio para los documentos iniciales obligatorios.
- **Alcance Técnico**:
  - Registrar formalmente la aceptación o rechazo del cliente (`Etapa = 'DOCUMENTACION_PENDIENTE'` o `'CLIENTE_RECHAZO'`).
  - Separar los documentos iniciales de los comerciales.
  - Habilitar la carga del Formulario 701 y de la Carta de Autorización en PDF (plantilla provista a futuro por el negocio, sin generación automática inicial).
- **Archivos Afectados**: `GestionTributaria/OrdenesDevolucionesGestion.ascx`, `GestionTributaria/OrdenesDevolucionesGestionService.cs`.
- **Tablas**: `dbo.GTORDENESDEVOLUCIONES`, `dbo.GTOrdenDevolucionGestion`, nueva tabla de expediente `dbo.GTExpedienteDevolucionDocumento`.
- **Validaciones**: Formato PDF estricto; peso máximo 10MB; clasificación tipificada (`F701`, `CARTA_AUTORIZACION`).

### Fase 3: Validación Documental Obligatoria y Pase a Análisis
- **Objetivo**: Asegurar que ningún expediente avance al área técnica sin contar con los documentos iniciales revisados y validados por el asesor.
- **Alcance Técnico**:
  - Interfaz de previsualización en visor embebido para el asesor.
  - Marcado manual: `PENDIENTE_FIRMA` $\to$ `FIRMADO` $\to$ `VALIDADO` / `RECHAZADO` (con motivo obligatorio).
  - Compuerta en `OrdenesDevolucionesGestionService.EnviarAAnalisis()`: bloqueo estricto si F701 o Carta no tienen estado `VALIDADO`.
- **Archivos Afectados**: `GestionTributaria/OrdenesDevolucionesGestionService.cs`, `GestionTributaria/OrdenesDevolucionesGestion.ascx`.
- **Tablas**: `dbo.GTExpedienteDevolucionDocumento`, `dbo.GTOrdenDevolucionHistorial`.
- **Validaciones**: Estado booleano de validación; bloqueo de interfaz con mensaje explicativo al usuario.

### Fase 4: Presentación SRI (Manual) y Seguimiento (Automático)
- **Objetivo**: Formalizar el trámite ante el SRI distinguiendo el ingreso manual inicial del monitoreo automatizado posterior.
- **Alcance Técnico**:
  - **Presentación Inicial**: Intervención manual del analista (ingreso en portal SRI en línea o entrega de documentos físicos en Secretaría).
  - Captura obligatoria de datos: `tramiteEnLinea` (Sí/No), número oficial de trámite y comprobante/fe de presentación.
  - **Seguimiento Automatizado**: Integración con el motor de seguimiento existente en `Seguimiento.aspx` y `WorkerFinalizacion.ashx` utilizando la caché XML en `App_Data/SriRecibidos/{RUC}/`.
- **Archivos Afectados**: `GestionTributaria/TramitesAnalisis.aspx.cs`, `GestionTributaria/Seguimiento.aspx.cs`.
- **Tablas**: `dbo.AnalisisOportunidadTramite`, `dbo.GTSEGUIMIENTOTRAMITES`, `dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA`.
- **Validaciones**: Número de trámite obligatorio y no repetido; comprobante de radicación adjunto.

### Fase 5: Registro de Resolución SRI y Diferenciación de Saldos
- **Objetivo**: Capturar los resultados finales de la resolución firme sin confundir los conceptos tributarios ni providencias preventivas.
- **Alcance Técnico**:
  - Distinguir requerimientos de información (providencias) de la resolución definitiva.
  - Distinguir capital, intereses, compensación de oficio y líquido devuelto. Preservar el contrato existente: `valorAprobado` guarda capital y `valorAprobadoIntereses` guarda capital más intereses; los intereses aislados son la diferencia. `valorDeudaCompensada` guarda compensación de oficio del SRI y `valorDevolucionCompensada`, el líquido informado por el SRI.
  - Registrar la modalidad de pago resuelta por el SRI: Acreditación Bancaria vs. Nota de Crédito Desmaterializada (NCD).
- **Archivos Afectados**: `GestionTributaria/Seguimiento.aspx` (código servidor embebido) y `GestionTributaria/ResolucionDefinitivaService.cs`.
- **Tablas**: `dbo.GTSEGUIMIENTOTRAMITES`.
- **Validaciones**: Total Aprobado = Capital + Intereses; la compensación de oficio no puede superar el monto aprobado.
- **Compatibilidad**: Se conserva el neto informado por el SRI aunque difiera de total menos compensación; la diferencia queda en bitácora, sin presentarla como una justificación aprobada. La resolución y su bitácora se guardan en una misma transacción y requieren los permisos existentes de Análisis/Administración.
- **Protección financiera**: El registro manual no se regraba después de validar ni con una liquidación existente. La resolución y su instantánea tipada en `GTResolucionFinancieraValidada` se insertan en la misma transacción. No se generan instantáneas históricas. `detalleTecnico` se conserva como texto de auditoría: no ofrece un contrato financiero ni relación documental con liquidación.
- **Worker**: Puede seguir cambiando importes o contestación operativos, pero no conoce ni escribe la instantánea financiera. Liquidación usa exclusivamente esta instantánea y bloquea cualquier diferencia con Seguimiento bajo bloqueo transaccional. La divergencia exige revisión humana; no se restaura ni revalida automáticamente. Compilación y verificaciones estáticas no sustituyen integración con BD.

### Fase 6: Liquidación Comercial Financiera y Aceptación del Cliente
- **Objetivo**: Estructurar la propuesta de liquidación para el cliente con honorarios transparentes y auditables.
- **Alcance Técnico**:
  - Autocompletar el honorario según la tarifa comercial base pactada.
  - Permitir ajuste/edición manual del honorario por el asesor, registrando auditoría estricta (valor calculado, valor final, diferencia, usuario, fecha y justificación).
  - Si la devolución es en NCD, exigir el registro y verificación del código de endoso antes de someter a liquidación.
  - Emitir la hoja de liquidación y recabar la aceptación firmada del cliente (`AceptadaPorCliente = 1`).
- **Archivos Afectados**: Nueva vista `GestionTributaria/LiquidacionDevoluciones.aspx`, nuevo servicio `GestionTributaria/DevolucionLiquidacionService.cs`.
- **Tablas**: Nueva tabla `dbo.GTLiquidacionDevolucion`.
- **Validaciones**: No avanzar a cobranzas si `AceptadaPorCliente == false`; justificación obligatoria si se modifica el honorario.
- **Implementación acotada autorizada**: `GTLiquidacionDevolucionDocumento` guarda la hoja, la aceptación firmada y la evidencia de endoso. Las referencias compuestas aseguran que los documentos pertenecen a la misma liquidación. Una huella de los valores financieros vincula cada documento al borrador vigente; los cambios invalidan sus referencias sin borrar respaldos anteriores. La aceptación también identifica la hoja específica que fue firmada.
- **Hoja y revisión humana**: Se archiva una hoja HTML imprimible, con datos de la instantánea, honorarios, motivo, usuario, fecha y referencia financiera. El asesor carga el PDF firmado y confirma su correspondencia con la hoja vigente; no se firma electrónicamente ni se verifica una firma criptográfica. En NCD se exige PDF de evidencia, confirmación humana, usuario y fecha de verificación antes de emitir la hoja.
- **Guardas de servicio**: El servidor deriva y comprueba trámite, orden, venta y modalidad, recalcula honorarios y valida permisos activos. Solo un borrador `PENDIENTE` con hoja, firma y endoso cuando corresponda puede pasar a `ACEPTADA`. Las rutas existentes de cartera, factura, cierre y finalización exigen estos respaldos dentro de sus transacciones; no se alteran sus cálculos contables.
- **Tarifa**: La sugerencia procede de `GTCLIENTESSERVICIOS.TasaDevolucion` de la venta vinculada; sigue siendo editable y requiere confirmación comercial. Sin tasa retorna cero para ingreso manual. No se utiliza el 15 % de la semilla global como aprobación de tarifa. No se define una escala comercial ni una comisión bursátil nueva.
- **Aplicación manual**: Revisar y ejecutar `db/20261023_004_resolucion_financiera_documentos_liquidacion.sql`; después ejecutar el verificador de solo lectura `20261023_003_verificar_fase5_resolucion.sql`. Las referencias históricas permanecen nulas y bloquean el avance hasta revisión. Los archivos se guardan en `App_Data/LiquidacionesDevolucion` y se sirven mediante un handler autenticado, con comprobación de propietario y hash. Un resultado incierto de Commit conserva el archivo para revisión; puede quedar un archivo huérfano.
- **Evidencia local (2026-10-23)**: Compilación Debug correcta y compilación de las suites `Fase5Checks.cs` y `Fase6Checks.cs` correcta, sin lanzar sus ejecutables. Pasaron 32 comprobaciones estáticas independientes, sintaxis de los runners, correspondencia de eventos del markup y `git diff --check` (solo aviso de normalización CRLF). El bloque servidor de Seguimiento también compiló de forma aislada; esto no equivale a precompilación ASP.NET completa ni recorrido de interfaz.
- **Pruebas pendientes**: No se ejecutaron SQL, BD, persistencia de archivos, pruebas dinámicas ni interfaz. Se conservan los bloqueos de seguridad previos (`AuthorizationManager` y detección del ejecutable de pruebas); la alternativa es un ejecutor aprobado con las protecciones activas. La precompilación ASP.NET completa anterior tampoco fue satisfactoria por acceso denegado a `AjaxControlToolkit`. Fases 1-4 conservadas por inspección estática; Fases 5-6 implementadas, pendientes de aplicar y verificar el modelo e integrar en un entorno autorizado. Matriz y pasos: `db/20261023_005_validacion_manual_fases5_6.md`.

### Fase 7: Aplicación de Deudas de Cartera Post-Aceptación y Facturación
- **Objetivo**: Aplicar las deudas pendientes del cliente contra el saldo neto de la liquidación utilizando el proceso contable existente, sin duplicar ventas.
- **Alcance Técnico**:
  - Consultar las deudas activas del cliente en `dbo.CobranzaDocumento`.
  - Aplicar la compensación financiera:
    $$\text{MontoAplicado} = \min(\text{SaldoPendienteDeuda}, \text{SubtotalLiquidacionAceptado})$$
  - Registrar amortizaciones individuales mediante `CobranzaDataAccess` / `CobranzaPago`.
  - Si la deuda supera el subtotal disponible, el saldo remanente permanece activo en cartera normal.
  - Actualizar la venta existente en `dbo.GTCLIENTESSERVICIOS` con el valor final de honorarios e IVA devengado.
- **Archivos Afectados**: `GestionTributaria/DevolucionLiquidacionService.cs`, `Clases/CobranzaDataAccess.cs`.
- **Tablas**: `dbo.CobranzaDocumento`, `dbo.CobranzaPago`, `dbo.GTLiquidacionDevolucionDetalleDeuda`, `dbo.GTCLIENTESSERVICIOS`.
- **Validaciones**: Ejecución exclusiva post-aceptación; suma de amortizaciones menor o igual al subtotal aprobado; no alterar documentos de terceros.

#### Integración funcional provisional — 23/10/2026
- **Estado**: código integrado, pendiente de validación funcional local. No habilitado para producción ni integrado con contabilidad.
- **Honorarios aprobados para este cambio**: `ValorHonorariosFinal` representa la base imponible editable del borrador. El IVA usa `GTCLIENTESSERVICIOS.porcentajeIva` y el redondeo decimal de GTVENTAS; no se fija ninguna tasa nueva. `SubtotalCliente = NetoSRI - TotalHonorarios` y `TotalHonorarios = BaseFinal + IVA`. La huella y la hoja congelan base, porcentaje de IVA, IVA y total. Una edición invalida los respaldos anteriores; deben emitirse y aceptarse nuevamente.
- **Venta existente**: se actualizan base, IVA y total dentro de la transacción del borrador, junto con el saldo y estado nativos. La bitácora conserva valores anteriores de la venta, base anterior del borrador, valores nuevos, usuario, fecha y justificación. No se crean ventas. No se modifican importes de liquidaciones aceptadas o pagadas.
- **Retención provisional**: al aceptar con firma, el total de honorarios ya descontado del neto reserva la venta. La consulta nativa de documentos disponibles omite esa obligación y los ingresos de pagos, distribución legacy y acuerdos iniciales rechazan cobrarla nuevamente. El saldo contable y `EstadoPago` de la venta se conservan calculados con movimientos reales: la retención no inserta `CobranzaPago` ni constituye pago o asiento. Se muestra como provisional en la gestión y en la hoja. La futura conciliación contable y liberación de esta reserva requieren un procedimiento aprobado; no se simulan ahora.
- **Pagos anteriores**: si existen anticipos aplicables o pagos reales de la venta, el flujo se bloquea para conciliación manual antes de retener. No se inventa una retención parcial ni se reversan pagos. Las liquidaciones históricas sin desglose de IVA quedan bloqueadas, sin completar datos automáticamente.
- **Compensaciones**: las demás deudas del cliente usan el núcleo existente de `CobranzaDataAccess.RegistrarPago` en la misma transacción de la liquidación, conservando cuotas, gestión y bitácoras. Se comprueba propietario bajo bloqueo y se filtran las actualizaciones por cliente. Listas mixtas o duplicadas provocan rollback completo; las deudas se bloquean en orden estable. La propia venta de honorarios y otras ventas reservadas no pueden compensarse otra vez.
- **Saldos**: la consulta al entrar en liquidación no dispara sincronizaciones globales. El total de cartera consultado y su remanente incluyen todas las deudas activas disponibles del cliente, excluyendo las ventas reservadas por retención. La sincronización posterior conserva las condonaciones ya asentadas. Se mantiene la regla preexistente de restar tanto aplicación como condonación del neto a transferir; su tratamiento comercial/contable definitivo debe confirmarse, sin reinterpretarlo en esta fase.
- **Factura y cierre**: se registra la factura externa por el total aceptado con IVA; un reintento idéntico no duplica movimientos y una factura diferente no sobrescribe la existente. El cierre sin cartera verifica ausencia de deuda disponible en su transacción. `PAGADA` conserva su significado operativo existente y no demuestra una transferencia bancaria ni conciliación contable de la retención.
- **Gestión**: Órdenes Aceptadas conserva las órdenes `EN_SEGUIMIENTO` y enlaza su trámite resuelto con la pantalla existente de liquidación. Se ocultan las acciones de presentación inicial que ya no corresponden a esa etapa. Se conservan permisos y comprobaciones de resolución, documentos, endoso y firma.
- **Confirmación incierta**: se informa que deben revisarse liquidación, pagos y bitácora antes de reintentar; no se realizan restauraciones ni compensaciones automáticas.
- **Archivos de esta integración**: `DevolucionLiquidacionService.cs`, `LiquidacionDocumentoService.cs`, `LiquidacionDevoluciones.aspx` y su code-behind/designer; `OrdenesDevolucionesGestionService.cs`, `OrdenesDevolucionesGestion.ascx` y su code-behind; `Clases/CobranzaDataAccess.cs`, `VentasFlujoService.cs`, `PagosDistribucion.aspx.cs`, `PagosDistribucionEdit.aspx.cs`; `tests/Fase6Checks.cs`, `tests/Fase7Checks.cs`, `tests/Run-Fase7Checks.ps1`; scripts 006/007 y esta documentación/guía. Las extracciones del núcleo de pago y SQL de saldos evitan duplicar reglas entre compensación y cobro nativo.
- **Preparado, sin ejecutar**: `db/20261023_006_liquidacion_iva_honorarios.sql` añade exclusivamente las tres columnas anulables autorizadas. `db/20261023_007_verificar_fase7.sql` consulta únicamente metadatos. No reaplicar migraciones anteriores; revisar cada script en la base de pruebas autorizada.
- **Evidencia ejecutada**: compilación Debug correcta, 24 comprobaciones de fuente de Fase 7 satisfactorias y suites Fases 5–7 compiladas con `-SkipBuild -CompileOnly`. Esto no equivale a ejecución dinámica. No se ejecutaron SQL, migraciones, recorridos de interfaz ni pruebas de concurrencia con BD. No se reintentó el ejecutable bloqueado previamente por antivirus ni se eludieron controles. Seguridad debe proporcionar el ejecutor aprobado. El acceso local, URL e identificadores/operaciones de prueba siguen pendientes de confirmación.

### Fase 8: Finalización y Cierre de la Orden
- **Objetivo**: Concluir el expediente operativo en el CRM garantizando que no existan inconsistencias abiertas.
- **Alcance Técnico**:
  - Implementar una compuerta previa de validación no invasiva (`ValidarRequisitosParaFinalizar`) que proteja el método existente `OrdenesDevolucionesGestionService.Finalizar()`.
  - Confirmar que la resolución esté registrada, la liquidación aceptada, los pagos de cartera asentados y la factura de honorarios generada.
  - Cerrar el estado del proceso en `dbo.GTORDENESDEVOLUCIONES` y `dbo.GTCLIENTESSERVICIOS`.
- **Archivos Afectados**: `GestionTributaria/OrdenesDevolucionesGestionService.cs`.
- **Tablas**: `dbo.GTORDENESDEVOLUCIONES`, `dbo.GTCLIENTESSERVICIOS`.
- **Validaciones**: Verificación de checklist integral previo al cierre definitivo.

---

## 6. MATRIZ DE IMPACTO Y DEPENDENCIAS POR COMPONENTE

| Componente | Tipo | Clasificación | Archivos Relacionados | Tablas Afectadas | Dependencias |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Declaración Renta** | Vista / Code-Behind | **Existente (Intacto)** | `DeclaracionRenta.aspx`, `DeclaracionRenta.aspx.cs` | `GTINICIAL` (Solo lectura) | No tiene dependencias nuevas. |
| **Bandeja Devoluciones** | Vista / ASCX | **Existente (Adaptar)** | `ordenesdevoluciones.aspx`, `OrdenesDevolucionesGestion.ascx` | `GTORDENESDEVOLUCIONES`, `GTOrdenDevolucionGestion` | Servicio de gestión de órdenes. |
| **Expediente Documental** | Servicio / Modelo | **Nuevo (Desacoplado)**| `DevolucionDocumentalService.cs` | `GTExpedienteDevolucionDocumento` | Sistema de archivos en servidor. |
| **Trámites y Seguimiento** | Vistas / Worker | **Existente (Reutilizar)**| `TramitesAnalisis.aspx`, `Seguimiento.aspx`, `WorkerFinalizacion.ashx` | `GTSEGUIMIENTOTRAMITES`, `AnalisisOportunidadTramite` | Caché XML SRI en `App_Data`. |
| **Liquidación Comercial** | Vista / Servicio | **Nuevo (Desacoplado)**| `LiquidacionDevoluciones.aspx`, `DevolucionLiquidacionService.cs` | `GTLiquidacionDevolucion`, `GTLiquidacionDevolucionDetalleDeuda` | Módulo de Cobranzas existente. |
| **Cartera y Cobranzas** | DAL / Modelo | **Existente (Reutilizar)**| `CobranzaDataAccess.cs` | `CobranzaDocumento`, `CobranzaPago` | Procedimientos contables nativos. |

---

## 7. RIESGOS TÉCNICOS Y MEDIDAS DE MITIGACIÓN

| Riesgo Técnico Identificado | Nivel de Impacto | Medida de Mitigación Propuesta |
| :--- | :---: | :--- |
| **Duplicación de ventas comerciales al liquidar** | **Alto** | Reutilizar la venta original asociada a la orden (`GTCLIENTESSERVICIOS.sec = VentaId`), actualizando sus valores sin insertar nuevos registros de venta. |
| **Deducción de cartera no autorizada** | **Crítico** | Bloquear la invocación de amortizaciones de `CobranzaDocumento` hasta que el campo `AceptadaPorCliente` sea estrictamente igual a `true`. |
| **Confusión entre providencias y resoluciones SRI** | **Alto** | Interfaces y validaciones diferenciadas en `Seguimiento.aspx`: las providencias habilitan descargos técnicos; solo la resolución definitiva habilita la liquidación comercial. |
| **Inconsistencias por endoso de títulos valores** | **Medio** | Si la modalidad es Nota de Crédito Desmaterializada, bloquear la aprobación de la liquidación hasta verificar el código bursátil de endoso. |
| **Interrupción de métodos productivos existentes** | **Alto** | Aplicar compuertas de pre-validación desacopladas en lugar de modificar la lógica interna de métodos críticos como `Finalizar()`. |

---

## 8. PREGUNTAS PENDIENTES DE RESPUESTA POR EL NEGOCIO

1. **Formato Oficial de la Carta de Autorización**: ¿Cuándo se entregará la plantilla institucional y qué campos variables obligatorios debe contemplar?
2. **Tabla Definitiva de Honorarios**: ¿Cuál es la escala comercial oficial de porcentajes sobre saldos recuperados de impuesto a la renta?
3. **Criterio de Condonación en Cartera**: Al aplicar el saldo a favor a deudas en cobranza, ¿se cobrarán intereses por mora comercial o se aplicará condonación automática sobre recargos?
4. **Mecanismo de Facturación de Honorarios**: ¿Se requiere la integración directa con el servicio Efact para emitir la factura electrónica de honorarios o se gestionará mediante el circuito regular de facturación manual?
5. **Vigencia del Formulario 701**: ¿Desea el negocio mantener el Formulario 701 como requisito interno universal o flexibilizarlo cuando el trámite sea 100% digital a través del portal del SRI?


---

## 9. ESTADO REAL Y CONTINUACIÓN SEGURA DE FASES 7 Y 8 (OCTUBRE 2026)

### 9.1. Estado Verificado de Fase 7
- **Esquema de Base de Datos**: Confirmada la ejecución por el usuario de las migraciones `db/20261023_006_liquidacion_iva_honorarios.sql` (columnas `PorcentajeIvaHonorarios`, `ValorIvaHonorarios`, `TotalHonorarios`) y `db/20261026_001_liquidacion_factura_externa.sql` (`NumeroFacturaHonorarios`, `FechaFacturaHonorarios`, `MontoFacturaHonorarios`).
- **Lógica de Servicio (`DevolucionLiquidacionService.cs`)**:
  - Base imponible editable con auditoría y justificación obligatoria (`GuardarLiquidacion`).
  - IVA calculado en servidor con `porcentajeIva` de la venta y redondeo nativo de GTVENTAS (`CalcularIvaHonorarios`).
  - Huella financiera de integridad y congelamiento de valores en hoja HTML (`CalcularHuella`, `CrearHoja`).
  - Retención provisional de honorarios con bloqueo de cobro legacy (`ExigirVentaSinRetencion`, `VentaConRetencionSql`).
  - Compensaciones atómicas con bloqueo ordenado y uso de pagos nativos (`AplicarCompensacionCartera`).
  - Registro de factura externa con validación de total y rechazo de fechas futuras (`RegistrarFacturaHonorarios`).
- **Pruebas Estáticas**: `Run-Fase7Checks.ps1 -StaticOnly` completó **24 / 24 comprobaciones satisfactorias**.
- **Condición**: Fase 7 está implementada en código y aplicada en base de pruebas, pero permanece como **implementación pendiente de validación dinámica funcional** (no cerrada ni lista para producción sin pruebas dinámicas controladas).

### 9.2. Estado Verificado de Fase 8
- **Estructura Existente**:
  - `OrdenesDevolucionesGestionService.ValidarRequisitosFinalizacion(int seguimiento)`: verifica `resolucionValidada == 1`, estado `CONTESTACION`, existencia de liquidación y estado `ACEPTADA` o `PAGADA`.
  - `OrdenesDevolucionesGestionService.FinalizarConValidacion(int seguimiento, int usuario)`: compuerta previa que invoca `ValidarRequisitosFinalizacion` y `FinalizarInterno`.
  - Método legacy `Finalizar` marcado con `[Obsolete(error: true)]`.
  - `Seguimiento.aspx`: `gvTramites_RowCommand` invoca `FinalizarConValidacion` y captura excepciones.
- **Pruebas Estáticas**: `Run-Fase8Checks.ps1 -SkipBuild` completó **7 / 7 comprobaciones satisfactorias**.
- **Brecha Detectada**: La compuerta actual **NO valida la existencia ni registro de la factura de honorarios** (`NumeroFacturaHonorarios`), ni en backend (`ValidarRequisitosFinalizacion`) ni en UI (`Seguimiento.aspx` fila 1033).
- **Condición**: Estructura de compuerta existente, pero **bloqueada funcionalmente** a la espera de confirmación de las reglas de negocio sobre facturación.

### 9.3. Defectos Técnicos Demostrables e Investigaciones

#### A. Acceso a Respaldos Documentales en `LiquidacionDocumento.ashx`
- **Comportamiento en Código**: `ObtenerArchivo(documento, liquidacion, usuario)` valida sesión activa, comprueba `ExigirUsuario` (usuario activo con rol Análisis o Admin), correspondencia `LiquidacionId` e integridad SHA-256.
- **Hallazgo**: No comprueba si el usuario está asignado a la orden (`V.asignacionUsuario = @usuario`).
- **Evaluación de Política**: Toda la pantalla `LiquidacionDevoluciones.aspx` y los métodos de `DevolucionLiquidacionService` operan con la misma política: autorización por rol (Análisis / Admin) sin filtro de asignación individual. Modificar únicamente el handler crearía discrepancias funcionales si la política corporativa autoriza la supervisión general en Análisis.
- **Acción**: Se documenta la situación y se solicita decisión de Seguridad/Negocio entre:
  - *Opción 1*: Mantener política por rol (Análisis perfiles 4, 10 y Admins 1, 7, 13).
  - *Opción 2*: Exigir asignación individual a la orden para analistas (perfil 10), con excepciones para supervisores/administradores (perfiles 1, 4, 7, 13).

#### B. Reservas de Cartera en `CobranzaPagoValidacion` con Estado `STAND_BY`
- **Comportamiento en Código**:
  - `ExigirVentaSinCobros` (L235) solo comprueba `GTPAGOSERVICIOS` y `CobranzaPago`. No consulta `CobranzaPagoValidacion` en `STAND_BY`.
  - `AplicarCompensacionCartera` (L756) valida contra `CobranzaDocumento.SaldoPendiente` puro, sin descontar reservas `STAND_BY` (a diferencia de `CobranzaDataAccess.ObtenerDocumentosPendientesCliente` que calcula saldo disponible = `SaldoPendiente - StandBy`).
- **Riesgo Demostrado**:
  1. Si un pago sobre la venta de honorarios está en `STAND_BY`, el sistema permite retener honorarios en liquidación; al aprobarse el pago pendiente se produce duplicidad de cobro.
  2. Si una deuda a compensar tiene un pago en `STAND_BY` de $60 sobre un saldo de $100, la liquidación compensa $100. Al aprobarse el pago en Stand By, la deuda se cobra por $160, generando saldo negativo e inconsistencia contable.
- **Acción**: Comportamiento preservado intacto. Se solicita confirmación funcional para integrar el filtro de `STAND_BY` en ambas rutinas.

#### C. Ubicación Exacta para Validación de Factura en Fase 8
- **Backend (Validación)**: `OrdenesDevolucionesGestionService.ValidarRequisitosFinalizacion` (L587-609). Se debe incorporar la consulta de `NumeroFacturaHonorarios` y `TotalHonorarios`.
- **Backend (Cierre)**: `OrdenesDevolucionesGestionService.FinalizarInterno` (L636-640), dentro de la transacción de cierre.
- **Interfaz (UI)**: `GestionTributaria/Seguimiento.aspx` (L1033), en la visibilidad y tooltip de `btnFinalizarOrden`.

### 9.4. Decisiones Pendientes de Confirmación
1. **Factura con Total Cero**: ¿La factura externa es obligatoria para finalizar cuando `TotalHonorarios = 0` (ej. liquidación sin honorarios o condonada)?
2. **Liquidaciones Históricas**: ¿Cómo deben tratarse liquidaciones previas sin factura registrada para su cierre?
3. **Acceso Documental**: ¿La descarga de respaldos en `LiquidacionDocumento.ashx` debe restringirse por asignación de orden o mantenerse por rol institucional?
4. **Reservas Stand By**: ¿Se autoriza que `ExigirVentaSinCobros` y `AplicarCompensacionCartera` reconozcan y bloqueen deudas con reservas `STAND_BY`?

### 9.5. Próximos Pasos Seguros
1. Recibir confirmación explícita del negocio sobre las 4 decisiones pendientes.
2. Implementar la validación de factura en `ValidarRequisitosFinalizacion`, `FinalizarInterno` y `Seguimiento.aspx`.
3. Incorporar la validación de reservas `STAND_BY` en `DevolucionLiquidacionService`.
4. Extender las suites de pruebas de Fase 7 y Fase 8 para validación estática y dinámica autorizada.


## 10. Implementación y Cierre Técnico de Fase 8 (Octubre 2026)

### 10.1. Decisiones de Negocio Aplicadas
1. **Acceso Documental por Rol Institucional (Decisión 1)**: Confirmada la política de autorización por área/rol (perfiles de Análisis 4, 10 y Administración 1, 7, 13) en `LiquidacionDocumentoService.ObtenerArchivo` y `LiquidacionDocumento.ashx`. No se exige asignación individual del usuario a la orden (`asignacionUsuario`), garantizando acceso operativo al equipo autorizado y conservando la validación estricta de hash SHA-256 y correspondencia `LiquidacionId`.
2. **Exención de Factura con Honorarios Cero (Decisión 2)**: Implementado en `OrdenesDevolucionesGestionService.RequiereFacturaHonorarios`: cuando `TotalHonorarios <= 0.00m`, la factura de honorarios no es requerida y no bloquea el cierre.
3. **Tratamiento de Liquidaciones Históricas (Decisión 3)**: Las liquidaciones creadas con anterioridad a la migración de factura externa (`FechaCorte = 2026-10-26`) o sin `TotalHonorarios` registrado se consideran históricas; `RequiereFacturaHonorarios` devuelve `false`, impidiendo bloqueos indebidos sin inventar datos ni facturas ficticias.
4. **Protección contra Cierres Duplicados y Trámites Inactivos**: `ValidarRequisitosFinalizacion` y `Seguimiento.aspx` verifican que `activo == 1` y `estadoCrm != 'FINALIZADO'`.
5. **Reservas `CobranzaPagoValidacion` en `STAND_BY`**: El comportamiento existente en `ExigirVentaSinCobros` y `AplicarCompensacionCartera` se mantuvo intacto sin modificaciones por suposición, documentando el estado para definición formal de Negocio/DBA.

### 10.2. Componentes Modificados
- [`GestionTributaria/OrdenesDevolucionesGestionService.cs`](file:///c:/Users/ameli/source/repos/CRM/AspxMvc/GestionTributaria/OrdenesDevolucionesGestionService.cs):
  - Incorporación del método `RequiereFacturaHonorarios(totalHonorarios, fechaRegistro, fechaAceptacion, estado)`.
  - En `ValidarRequisitosFinalizacion`: consulta de `TotalHonorarios`, `NumeroFacturaHonorarios`, `FechaRegistro`, `FechaAceptacionCliente` en `dbo.GTLiquidacionDevolucion`. Guard de factura obligatoria para liquidaciones vigentes con honorarios. Guard de trámite activo.
  - En `FinalizarInterno`: captura de la fila obtenida por `ExigirAceptacionValida` bajo bloqueo transaccional (`UPDLOCK, HOLDLOCK`) y revalidación de factura previa a asentar el cierre de orden y trámite.
- [`GestionTributaria/Seguimiento.aspx`](file:///c:/Users/ameli/source/repos/CRM/AspxMvc/GestionTributaria/Seguimiento.aspx):
  - Consulta en `CargarGrid()` ampliada con `NumeroFacturaHonorarios`, `TotalHonorarios`, `FechaRegistroLiq` y `FechaAceptacionLiq`.
  - Helpers de presentación y control: `PuedeFinalizarOrden`, `ToolTipFinalizarOrden` y `EstadoFacturaLiquidacion`.
  - Columna de grilla actualizada: visibilidad y tooltip dinámicos condicionados a la factura, y etiqueta visible con estado ("Factura: [número]", "Factura pendiente" o "Sin honorarios") en estilo sobrio institucional.
- [`tests/Run-Fase8Checks.ps1`](file:///c:/Users/ameli/source/repos/CRM/AspxMvc/tests/Run-Fase8Checks.ps1):
  - Extensión a 10 pruebas automatizadas: T-8.1 a T-8.7 existentes + T-8.8 (factura condicional por reglas de negocio), T-8.9 (bloqueo de duplicados e inactivos) y T-8.10 (acceso documental institucional en ASHX).

### 10.3. Matriz de Resultados de Pruebas
| Suite de Pruebas | Alcance | Resultado |
| :--- | :--- | :--- |
| MSBuild Debug (`AspxMvc.csproj`) | Compilación completa de la solución | **0 errores, 0 advertencias** |
| `Run-Fase7Checks.ps1 -StaticOnly` | Validación estática completa de Fase 7 | **24 / 24 aprobadas (100 %)** |
| `Run-Fase8Checks.ps1` | Validación completa de compuertas y reglas de Fase 8 | **10 / 10 aprobadas (100 %)** |
| `git diff --check` | Integridad de formato y espacios en blanco | **0 observaciones** |

---

## 11. Correccion de la Secuencia Comercial de Devolucion de Renta SRI

### 11.1. Diagnostico y Causas Raiz Identificadas
1. **Presencia de documentos iniciales en Cobranza**:
   - En `Cobranza/GestionCartera.aspx`, el control `OrdenesDevolucionesGestion.ascx` se invocaba con `Bandeja="COBRANZA"` y `Area="COBRANZA"`.
   - En `OrdenesDevolucionesGestion.ascx.cs`, el metodo `PuedeGestionarExpedienteRenta(string bandeja)` devolvia `true` para `bandeja == "COBRANZA"`, habilitando la carga y visualizacion de documentos del expediente en la bandeja de cobranzas.
   - La pantalla de ventas (`GTVENTAS.aspx` y `GTVENTASEDICION.aspx`) carecia de interfaz para adjuntar y revisar los documentos requeridos del expediente al momento de procesar la venta.
2. **Desvio prematuro hacia Cobranza antes del ingreso de numero de tramite SRI**:
   - Al pulsar "Procesar" en `ordenesdevoluciones.aspx`, el modal invocaba `OrdenesDevolucionesGestionService.EnviarProcesarACobranza`, el cual ejecutaba `PrepararCartera(db, venta, usuario)` asignando a la orden `Etapa = "EN_COBRANZA"` y creando registros de deuda en cartera sin haberse obtenido aun resolucion ni nota de credito.
   - Adicionalmente, el metodo `EnviarASeguimiento` invocaba `ExigirCondicionesPago(db, venta, orden)`, impidiendo ingresar el tramite SRI y continuar el seguimiento si no existia pago completo o acuerdo asentado en cobranza.

### 11.2. Implementacion de la Secuencia Comercial de 6 Etapas

#### Etapa 1: Procesamiento de la Devolucion y Venta en Borrador
- La venta se genera en `GTCLIENTESSERVICIOS` permaneciendo estrictamente en estado borrador / pendiente (`vendido = false`, `estadoProceso = 2` o `6`, `EstadoPago = 'PENDIENTE'`). No se cierra ni se finaliza comercialmente.

#### Etapa 2: Venta y Documentos
- **`GTVENTAS.aspx` y `GTVENTAS.aspx.cs`**:
  - Incorporado panel institucional `pnlDocumentosDevolucion` visible automaticamente cuando se selecciona o procesa un servicio de devolucion de renta (`EsModoDevoluciones() || EsServicioDevolucionSeleccionado()`).
  - Selector de tipos de documento acorde a normativa (`F701`, `CARTA_AUTORIZACION`, `CEDULA_PAPELETA`, `CERT_BANCARIA`, `ANEXO_SUSTENTO`) y control de subida `fuArchivoDevolucion`.
  - En `grabaVenta`: integracion con `GuardarDocumentoDevolucionSiExiste(ventaId)` para cargar el expediente inicial via `DevolucionDocumentalService.SubirDocumento`.
- **`GTVENTASEDICION.aspx` y `GTVENTASEDICION.aspx.cs`**:
  - Incorporado panel `pnlDocumentosDevolucion` con selector, subida directa (`btnSubirDocumentoDevolucion_Click`) y grilla de documentos cargados (`gvDocumentosDevolucion`).
  - `CargarExpedienteDevolucionEdicion(idVenta)`: consulta y renderiza los documentos vigentes del expediente vinculado a la venta.
- **`OrdenesDevolucionesGestionService.cs` y `OrdenesDevolucionesGestion.ascx.cs`**:
  - `PuedeGestionarExpedienteRenta`: restringido a `bandeja == "ANALISIS" || bandeja == "ACEPTADAS"`. Cobranza ya no gestiona ni solicita documentos del expediente.
  - `PuedeGestionarDocumento` y `EtapaPermiteGestionDocumental`: permiten carga sin area restrictiva durante la creacion inicial por asesores comerciales o administradores.

#### Etapa 3: Ingreso del Tramite SRI sin Bloqueo de Cobranza
- **`ordenesdevoluciones.aspx` y `ordenesdevoluciones.aspx.cs`**:
  - En `pnlGestionProcesar`: etiqueta y boton ajustados a "Ingresar a Tramite SRI" (`btnEnviarProcesar`).
  - `btnEnviarProcesar_Click`: invoca `EnviarProcesarATramite(ventaId, usuario)` y redirige a la pestana de tramites aceptados (`tab=aceptadas&venta={id}`).
- **`OrdenesDevolucionesGestionService.cs`**:
  - Implementado `EnviarProcesarATramite(int ventaId, int usuario)`: transiciona la orden a `ORDENES_ACEPTADAS` con etapa `ANALISIS` sin llamar a `PrepararCartera`.
  - `EnviarASeguimiento(int ventaId, int usuario)`: desvinculado de `ExigirCondicionesPago`. Permite ingresar numero de tramite (`tramiteNum`) y continuar seguimiento sin exigir pagos de cobranza.
  - `OrdenesDevolucionesGestion.ascx.cs`: boton `btnSeguimiento` habilitado (`Enabled = true`) para permitir el pase a seguimiento sin bloqueos previos.

#### Etapa 4: Resolucion y Nota de Credito como Requisito de Venta Definitiva
- **`OrdenesDevolucionesGestionService.EsVentaDefinitiva(int ventaId)`**:
  - Implementada regla de validacion: una venta de devolucion de renta solo es definitiva si cuenta con numero de tramite registrado, fecha de resolucion favorable no nula y numero de nota de credito asentado.
- **`PrincipalFlujoDev.aspx.cs`**:
  - En `debeActualizarVenta`: para tramites de tipo `RENTA`, se requiere explicitamente `fechaResolucion != null` para marcar la venta, impidiendo cierres automaticos prematuros.

#### Etapa 5: Liquidacion Comercial
- La liquidacion comercial permanece en su etapa posterior a la resolucion: base imponible justificada, calculo de honorarios, IVA, retenciones, compensaciones transaccionales y respaldos firmados (acta de aceptacion y endoso). No bloquea las etapas de procesamiento ni seguimiento SRI.

#### Etapa 6: Cobranza al Final
- La cobranza y exigencia de pagos/conciliacion financiera quedan reservadas para el cierre final (`FinalizarInterno` / Fase 8), tras cumplirse las etapas anteriores y la resolucion favorable con nota de credito.

### 11.3. Matriz de Archivos Modificados
| Archivo | Modificacion |
| :--- | :--- |
| `GestionTributaria/GTVENTAS.aspx` | Panel institucional para subir documentos del expediente de devolucion al crear la venta. |
| `GestionTributaria/GTVENTAS.aspx.cs` | Guardado de documentos iniciales mediante `DevolucionDocumentalService.SubirDocumento`. |
| `GestionTributaria/GTVENTAS.aspx.designer.cs` | Declaracion de controles WebForms `pnlDocumentosDevolucion`, `ddlTipoDocumentoDevolucion`, `fuArchivoDevolucion`. |
| `GestionTributaria/GTVENTASEDICION.aspx` | Panel de gestion y grilla de documentos del expediente en la edicion de venta. |
| `GestionTributaria/GTVENTASEDICION.aspx.cs` | Carga de expediente y subida directa de respaldos en edicion de venta. |
| `GestionTributaria/GTVENTASEDICION.aspx.designer.cs` | Declaracion de controles WebForms para gestion documental en edicion. |
| `GestionTributaria/OrdenesDevolucionesGestion.ascx.cs` | Eliminacion de `"COBRANZA"` de `PuedeGestionarExpedienteRenta` y habilitacion de `btnSeguimiento`. |
| `GestionTributaria/OrdenesDevolucionesGestionService.cs` | `EnviarProcesarATramite`, desvinculacion de `ExigirCondicionesPago` en seguimiento, `EsVentaDefinitiva`. |
| `GestionTributaria/ordenesdevoluciones.aspx` | Modal ajustado de "Enviar a Cobranza" a "Ingresar a Tramite SRI". |
| `GestionTributaria/ordenesdevoluciones.aspx.cs` | Invocacion de `EnviarProcesarATramite` y redireccion a pestana `aceptadas`. |
| `GestionTributaria/PrincipalFlujoDev.aspx.cs` | Validacion de `fechaResolucion` en `debeActualizarVenta` para tramites RENTA. |
| `tests/Run-FlujoDevolucionSecuenciaChecks.ps1` | Suite automatizada de 10 pruebas para verificar la secuencia comercial de 6 etapas. |

### 11.4. Matriz de Verificacion y Pruebas
| Verificacion | Tipo | Resultado |
| :--- | :--- | :--- |
| MSBuild Debug (`AspxMvc.csproj`) | Compilacion de solucion | **0 errores, 0 advertencias** |
| `Run-FlujoDevolucionSecuenciaChecks.ps1` | Pruebas de secuencia comercial (C-1 a C-10) | **10 / 10 aprobadas (100 %)** |
| `Run-DevolucionDocumentalChecks.ps1` | Pruebas de seguridad e integridad documental | **27 / 27 aprobadas (100 %)** |
| `Run-Fase4Checks.ps1` | Pruebas de seguimiento SRI y estados | **8 / 8 aprobadas (100 %)** |
| `Run-Fase7Checks.ps1 -StaticOnly` | Pruebas de liquidacion, IVA y retenciones | **24 / 24 aprobadas (100 %)** |
| `Run-Fase8Checks.ps1` | Pruebas de compuerta final y facturacion | **10 / 10 aprobadas (100 %)** |
| `git diff --check` | Formato y espacios en blanco | **0 observaciones** |

> [!IMPORTANT]
> **Estado de Pruebas Dinamicas**: Todas las validaciones ejecutadas son estaticas y de compilacion sobre el codigo fuente. No se ejecutaron pruebas dinamicas contra base de datos real, migraciones ni workers en segundo plano, en estricto cumplimiento de las reglas del proyecto.