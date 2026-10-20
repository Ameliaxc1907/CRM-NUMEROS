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
| **Intereses Aprobados (`valorAprobadoIntereses`)** | Resolución Definitiva SRI | Intereses generados por mora tributaria del Estado a favor del contribuyente (Art. 47 LRTI). | **Sí** (Suma a la base) |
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
  - Desglosar en campos separados: `valorAprobado` (capital), `valorAprobadoIntereses` (intereses), `valorDeudaCompensada` (compensación de oficio del SRI) y `valorDevolucionCompensada` (líquido devuelto).
  - Registrar la modalidad de pago resuelta por el SRI: Acreditación Bancaria vs. Nota de Crédito Desmaterializada (NCD).
- **Archivos Afectados**: `GestionTributaria/Seguimiento.aspx.cs`.
- **Tablas**: `dbo.GTSEGUIMIENTOTRAMITES`.
- **Validaciones**: Total Aprobado = Capital + Intereses; la compensación de oficio no puede superar el monto aprobado.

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
