# MANUAL DE USUARIO Y GUÍA DE COMPARACIÓN: ANÁLISIS DE ARRASTRE DE IVA
## CRM NÚMEROS vs. MODELO `CADENA DE IVA CONTABILIDAD.xlsm`

> **Módulo:** Gestión Tributaria → Venta Devoluciones → Análisis de Arrastre IVA  
> **Servicios:** ID 66 (Sociedades / Personas Jurídicas) e ID 67 (Personas Naturales)  
> **Normativa de Referencia:** Resolución SRI NAC-DGERCGC18-00000070 reformada por NAC-DGERCGC24-00000016  
> **Versión del Documento:** 1.0 — Noviembre 2026  

---

## ÍNDICE GENERAL

1. [Introducción y Objetivos](#1-introducción-y-objetivos)
2. [Marco Normativo y Reglas de Negocio SRI](#2-marco-normativo-y-reglas-de-negocio-sri)
3. [Arquitectura Comparada: 8 Hojas del Excel vs. 8 Pestañas del CRM](#3-arquitectura-comparada-8-hojas-del-excel-vs-8-pestañas-del-crm)
4. [Matriz de Correspondencia Funcional (Excel vs. CRM)](#4-matriz-de-correspondencia-funcional-excel-vs-crm)
5. [Manual Paso a Paso del Procedimiento](#5-manual-paso-a-paso-del-procedimiento)
   - [Paso A: Preparación y Validación del Trámite](#paso-a-preparación-y-validación-del-trámite)
   - [Paso B: Carga de Información (Ingreso y Levantamiento)](#paso-b-carga-de-información-ingreso-y-levantamiento)
   - [Paso C: Conciliación Tripartita y Análisis Prudencial](#paso-c-conciliación-tripartita-y-análisis-prudencial)
   - [Paso D: Cálculo Real de la Cadena de Arrastre](#paso-d-cálculo-real-de-la-cadena-de-arrastre)
   - [Paso E: Interpretación del Resultado y Liquidación](#paso-e-interpretación-del-resultado-y-liquidación)
6. [Tabla de Comprobación para Trabajo en Paralelo (Celda por Celda)](#6-tabla-de-comprobación-para-trabajo-en-paralelo-celda-por-celda)
7. [Ejemplo Práctico Guiado con el Kit de Pruebas](#7-ejemplo-práctico-guiado-con-el-kit-de-pruebas)
8. [Matriz de Auditoría de Funcionalidades (Estado Real)](#8-matriz-de-auditoría-de-funcionalidades-estado-real)
9. [Guía de Errores Frecuentes y Preguntas Frecuentes](#9-guía-de-errores-frecuentes-y-preguntas-frecuentes)

---

## 1. INTRODUCCIÓN Y OBJETIVOS

El módulo de **Análisis de Arrastre de IVA** del CRM Números tiene como propósito auditar, reconstruir y conciliar mes a mes la cadena del crédito tributario por IVA y las retenciones en la fuente de IVA que le han sido efectuadas al contribuyente. Su meta final es determinar de manera fehaciente el valor legítimo y exigible susceptible de devolución ante el Servicio de Rentas Internas (SRI).

Este manual está diseñado para que los asesores contables y tributarios puedan:
- Operar el sistema en paralelo con el archivo macro de control interno **`CADENA DE IVA CONTABILIDAD.xlsm`**.
- Entender exactamente qué información requiere cada una de las ocho pestañas del CRM.
- Saber en qué hoja del Excel consultar los valores de entrada y cotejar los resultados intermedios y finales.
- Comprender las reglas tributarias de imputación, absorción y caducidad sin ambigüedades.

---

## 2. MARCO NORMATIVO Y REGLAS DE NEGOCIO SRI

### 2.1. Obligación de Llevar Contabilidad (Criterio Selectivo)
Conforme a la **Resolución NAC-DGERCGC18-00000070** (reformada por la **NAC-DGERCGC24-00000016**):

- **Personas Jurídicas / Sociedades (Servicio ID 66):** Están obligadas por ley a llevar contabilidad. Los mayores contables de *Retenciones en la fuente de IVA* (Rubro 1) y *Crédito tributario por retenciones* (Rubro 5, si refleja el saldo reclamado) son **requisitos formales de admisibilidad** exigidos por el SRI.
- **Personas Naturales (Servicio ID 67):**
  - Si el contribuyente **NO está obligado a llevar contabilidad** (según `CLIENTES.oblgConta` o la ficha del cliente), **el SRI no le exige mayores contables**. La carga de mayores en el CRM es **opcional** para fines de conciliación interna del despacho y **no bloquea el trámite ni el cálculo de la cadena**.
  - Si la persona natural supera los límites de la LRTI y **SÍ está obligada a llevar contabilidad**, aplica el mismo estándar probatorio que a sociedades.

### 2.2. Reglas Prudenciales de Auditoría Tributaria
Para evitar impugnaciones o glosas por parte de los auditores del SRI, el cálculo adopta criterios conservadores:
1. **Débito Fiscal (Casilla 499):** Se imputa el valor **MAYOR** entre lo declarado ante el SRI y lo contabilizado en el Mayor de IVA Ventas.  
   $$\text{Débito Auditado} = \max(\text{Declarado 499}, \text{Mayor Ventas})$$
2. **Crédito Adquisiciones (Casilla 564):** Se imputa el valor **MENOR** entre lo declarado y lo respaldado contablemente para no inflar compras.  
   $$\text{Crédito Compras Auditado} = \min(\text{Declarado 564}, \text{Mayor Compras})$$
3. **Retenciones en la Fuente de IVA (Casilla 609):** Se reconoce únicamente el valor **MENOR** comprobado en la triple coincidencia:  
   $$\text{Retención Auditada} = \min(\text{Declarado 609}, \text{Levantamiento Físico/XML}, \text{Mayor Retenciones})$$
4. **Separación de Fondos Tributarios:** El crédito tributario por adquisiciones (Casilla 615 / 605) **no es reembolsable** en este trámite (solo es compensable contra ventas futuras). El saldo a recuperar proviene exclusivamente del fondo de retenciones en la fuente (Casilla 617 / 606).

---

## 3. ARQUITECTURA COMPARADA: 8 HOJAS DEL EXCEL VS. 8 PESTAÑAS DEL CRM

El archivo `CADENA DE IVA CONTABILIDAD.xlsm` organiza la información en 8 hojas de trabajo. El CRM cuenta con 8 pestañas equivalentes que conservan la misma filosofía analítica:

```
EXCEL "CADENA DE IVA CONTABILIDAD.xlsm"       CRM NÚMEROS (AnalisisArrastre.aspx)
┌──────────────────────────────────────┐     ┌──────────────────────────────────────┐
│ 1. Ingreso                           │ ──> │ Pestaña 1: 1. INGRESO                │
│ 2. Diferencias                       │ ──> │ Pestaña 2: 2. DIFERENCIAS            │
│ 3. Analisis aut                      │ ──> │ Pestaña 3: 3. ANÁLISIS AUT.          │
│ 4. Levantamiento                     │ ──> │ Pestaña 4: 4. LEVANTAMIENTO          │
│ 5. Resumen                           │ ──> │ Pestaña 5: 5. RESUMEN                │
│ 6. Tablas                            │ ──> │ Pestaña 6: 6. TABLAS                 │
│ 7. Calculo real                      │ ──> │ Pestaña 7: 7. CÁLCULO REAL           │
│ 8. Dec. Recalculada                  │ ──> │ Pestaña 8: 8. DEC. RECALCULADA       │
└──────────────────────────────────────┘     └──────────────────────────────────────┘
```

### Relación de Dependencia de Datos
En el Excel y en el CRM, el flujo lógico de datos opera de la siguiente manera:
1. **INGRESO (Hoja 1):** Recibe las declaraciones del Formulario 104 y alimenta la matriz de casillas declaradas.
2. **LEVANTAMIENTO (Hoja 4):** Recibe los comprobantes de retención (XML/Excel) y los 5 mayores contables.
3. **ANÁLISIS AUT. (Hoja 3):** Cruza lo declarado con los mayores y los comprobantes aplicando las reglas MAX y MIN.
4. **DEC. RECALCULADA (Hoja 8):** Recalcula las declaraciones mensuales con tarifas y débitos ajustados.
5. **CÁLCULO REAL (Hoja 7):** Ejecuta la cadena de arrastre arrastrando saldos mes a mes y calculando las retenciones a devolver.
6. **DIFERENCIAS (Hoja 2):** Compara lo declarado contra lo recalculado.
7. **TABLAS (Hoja 6):** Presenta la vista cronológica horizontal consolidada.
8. **RESUMEN (Hoja 5):** Consolida los totales definitivos, maduración del Art. 69 y liquidación del reclamo.

---

## 4. MATRIZ DE CORRESPONDENCIA FUNCIONAL (EXCEL VS. CRM)

| Hoja Excel | Pestaña CRM | Información Necesaria | Acción del Usuario | Resultado Esperado | Diferencias y Tolerancias |
|:---|:---|:---|:---|:---|:---|
| **1. Ingreso** | **1. INGRESO** | Período de inicio/fin, Formulario 104 de cada mes (XML o Excel de Cadena). | Seleccionar archivo Form 104 y presionar **"Incorporar al Análisis"**. | Matriz mensual con casillas 411, 419, 482, 499, 510, 564, 601, 602, 605, 606, 609, 615, 617, 620 pobladas. | Ninguna. La extracción mapea exactamente las casillas del Formulario 104. |
| **2. Diferencias** | **2. DIFERENCIAS** | Casillas declaradas (Hoja 1) y casillas recalculadas (Hoja 8 / Hoja 7). | Consultar tabla de variaciones tras ejecutar el cálculo. | Cuadro comparativo con Débito (499), Crédito (564), Retenciones (609) y Saldos (615, 617, 620) resaltando discrepancias en color. | Si no hay ajustes o mayores divergentes, las diferencias son 0.00. |
| **3. Analisis aut** | **3. ANÁLISIS AUT.** | Valores declarados, mayores contables y retenciones físicas/electrónicas. | Revisar comparativa tripartita mes a mes y justificar inconsistencias si las hubiere. | Determinación automática de la base prudencial: $\text{Débito}=\max$, $\text{Compras}=\min$, $\text{Retenciones}=\min$. | Puede haber diferencias de centavos si el mayor contable incluye redondeos por partidas agrupadas. |
| **4. Levantamiento** | **4. LEVANTAMIENTO** | Listado Excel SRI, Comprobantes XML de retención, 5 Mayores Contables en Excel. | Cargar archivos en cada sección: Retenciones SRI, XMLs y Mayores Contables con su rubro. | Cuadro resumen de los 5 mayores (con cuentas identificadas y períodos) y grilla de comprobantes con clave de acceso. | En contribuyentes no obligados a contabilidad, los mayores 1 a 5 se marcan como `OPCIONAL`. |
| **5. Resumen** | **5. RESUMEN** | Resultados consolidados del motor de arrastre y estado de comprobantes. | Visualizar tarjetas KPI y presionar **"Descargar Estructura SRI"** si se requiere anexo. | Total Débito Auditado, Crédito Compras, Retenciones Auditadas, Saldo Final Cadena y Crédito Elegible Art. 69. | Coincide con la fila 85 y tarjeta de liquidación de la Hoja `Resumen` del Excel. |
| **6. Tablas** | **6. TABLAS** | Matriz horizontal cronológica de períodos fiscales. | Consultar la evolución mes a mes de cada casilla tributaria. | Matriz de casillas 499, 564, 601, 602, 605, 606, 609, 615, 617, 620 en orientación temporal continua. | Idéntico a la Hoja `Tablas` del Excel. |
| **7. Calculo real** | **7. CÁLCULO REAL** | Saldos iniciales, débitos/créditos auditados y retenciones efectivas. | Revisar la corrida del arrastre mensual y la fórmula de retenciones analizables a devolver. | Tabla con Saldo Anterior, Imputación, Saldo Próximo Mes y **Retenciones a Devolver** período por período. | Coincide con filas 8 a 16 de `Calculo real`. Tolerancia máxima: $\pm 0.01$ por redondeo. |
| **8. Dec. Recalculada** | **8. DEC. RECALCULADA** | Casillas declaradas y tarifa aplicable (12% o 15% según fecha). | Verificar el recálculo tributario corregido que servirá de soporte ante el SRI. | Matriz con valores recalculados listos para contrastar con la declaración original. | Si la tarifa aplicada es uniforme, coincide con la Hoja `Dec. Recalculada`. |

---

## 5. MANUAL PASO A PASO DEL PROCEDIMIENTO

### PASO A: Preparación y Validación del Trámite
1. Ingrese a **Gestión Tributaria → Venta Devoluciones**.
2. Ubique la venta correspondiente al trámite de devolución de IVA (Servicio 66 o 67).
3. Haga clic en el botón de acción **"Análisis de Arrastre"**.
4. En el encabezado azul del CRM, verifique:
   - **Cliente:** Razón social o nombres y número de RUC/Cédula.
   - **Período Solicitado:** Rango oficial del contrato (ejemplo: `enero 2024 — diciembre 2024`).
   - **Obligación de Llevar Contabilidad:** Verifique si indica *Obligado a llevar contabilidad* o *No obligado a llevar contabilidad*.
5. Verifique que no existan períodos de otros trámites o ventas anteriores mezclados en la vista.

---

### PASO B: Carga de Información (Ingreso y Levantamiento)

#### 1. Cargar las Declaraciones del Formulario 104 (Pestaña 1. INGRESO)
- Vaya a la **Pestaña 1. INGRESO**.
- En el control **"Cargar Declaración 104"**, presione **Examinar / Elegir archivo**.
- Puede cargar:
  - El archivo Excel del libro de trabajo `CADENA DE IVA CONTABILIDAD.xlsm` (hoja `Ingreso`).
  - O los archivos XML oficiales del Formulario 104 descargados del portal del SRI.
- Presione el botón **"Incorporar al Análisis"**.
- **Verificación:** El sistema mostrará un mensaje verde de éxito y poblará la matriz con los 12 meses del año, mostrando las casillas de ventas (411, 419, 499), compras (510, 564) y liquidación (601, 609, 615, 617, 620).

#### 2. Cargar Comprobantes de Retención del SRI (Pestaña 4. LEVANTAMIENTO)
- Vaya a la **Pestaña 4. LEVANTAMIENTO**.
- En la sección **"Importar Listado de Comprobantes SRI (Excel / TXT)"**, seleccione el archivo de reporte de retenciones descargado del SRI (ej. `02_Listado_Retenciones_IVA_PRUEBA.xlsx`).
- Presione **"Cargar Listado SRI"**.
- En la sección **"Importar Comprobantes Electrónicos (XML)"**, puede seleccionar múltiples archivos XML de comprobantes de retención (ej. carpeta `03_XML_Comprobantes_Retencion_PRUEBA/`).
- Presione **"Cargar XMLs"**.
- **Verificación:** La tabla inferior mostrará los comprobantes con su RUC de agente, número de comprobante, fecha de emisión, base imponible y valor retenido de IVA.

#### 3. Cargar Mayores Contables (Pestaña 4. LEVANTAMIENTO)
> **Nota para personas naturales no obligadas a llevar contabilidad:**  
> Si el contribuyente no está obligado a contabilidad, este paso es **opcional**. Puede omitirlo y el sistema continuará utilizando las retenciones y declaraciones oficiales.

Si el contribuyente está obligado a llevar contabilidad:
- Ubique el bloque **"Cargar Mayor Contable (Excel)"**.
- En el menú desplegable **"Rubro de Mayor"**, elija:
  - `-- Detección Automática por Cuenta / Nombre --` (el sistema identificará la cuenta automáticamente).
  - O seleccione explícitamente el rubro correspondiente:
    1. *Retenciones en la Fuente de IVA (Activo)*
    2. *IVA Ventas (Débito Fiscal)*
    3. *IVA Compras (Crédito Adquisiciones)*
    4. *Crédito Tributario Adquisiciones*
    5. *Crédito Tributario Retenciones*
- Si su archivo no contiene encabezados estándar, puede ingresar el código y nombre de la cuenta en los cuadros de texto auxiliares.
- Seleccione el archivo del mayor contable en Excel y presione **"Cargar Mayor"**.
- **Verificación:** 
  - La tabla **"Resumen de los 5 Mayores Contables"** cambiará el estado del rubro a `CARGADO` en verde.
  - Se mostrará el código y nombre real de la cuenta contable identificada (ejemplo: `1.1.03.02 - IVA compras`).
  - Si intentó cargar un archivo con rubro incompatible (ej. subir compras habiendo seleccionado retenciones), el sistema mostrará una alerta roja de incompatibilidad y no alterará los datos.

---

### PASO C: Conciliación Tripartita y Análisis Prudencial
1. Vaya a la **Pestaña 3. ANÁLISIS AUT.**
2. Revise el cruce para cada mes:
   - Columna **Declarado:** Valor de la casilla del Formulario 104.
   - Columna **Mayor Contable:** Valor registrado en la contabilidad.
   - Columna **Físico / SRI:** Valor total de los comprobantes de retención validados.
   - Columna **Criterio Prudencial:** Valor adoptado para el cálculo final.
3. Si un período presenta diferencias materiales que no corresponden a errores del contribuyente sino a partidas conciliatorias (ej. retención emitida el último día del mes y registrada contablemente al mes siguiente), ingrese la justificación técnica en el campo de observaciones y presione **"Registrar Validación Técnica"**.

---

### PASO D: Cálculo Real de la Cadena de Arrastre
1. Vaya a la **Pestaña 7. CÁLCULO REAL**.
2. Esta vista ejecuta de manera idéntica las fórmulas de la hoja `Calculo real` del Excel:
   - **Línea 1 - Débito Auditado:** Base de impuesto a pagar del mes.
   - **Línea 2 - Crédito Compras Auditado:** Crédito fiscal del mes por adquisiciones.
   - **Línea 3 - Impuesto Causado (Casilla 601):** $\max(0, \text{Débito} - \text{Crédito Compras})$.
   - **Línea 4 - Crédito del Mes (Casilla 602):** $\max(0, \text{Crédito Compras} - \text{Débito})$.
   - **Línea 5 - Saldo Mes Anterior:** Se traslada del Saldo para el Próximo Mes del período inmediatamente anterior (en el mes 1 toma el saldo inicial de apertura).
   - **Línea 6 - Retenciones Auditadas:** Retenciones efectivas del mes provenientes de la Hoja 4.
   - **Línea 7 - Saldo Próximo Mes:** Crédito tributario resultante que se arrastra al mes siguiente.
   - **Línea 8 - Retenciones a Devolver (Liquidación):** Aplica la fórmula condicional del SRI para determinar si la retención fue absorbida o queda disponible para devolución.

---

### PASO E: Interpretación del Resultado y Liquidación
1. Vaya a la **Pestaña 5. RESUMEN**.
2. Analice los indicadores clave:
   - **Total Retenciones Auditadas:** Suma de retenciones validadas en el período de la orden.
   - **Saldo Tributario Auditado al Fin de Cadena:** Saldo final de la Casilla 617 al cierre del último mes analizado.
   - **Presunción de los 6 Meses (Art. 69 LRTI):** Indica si el contribuyente ha mantenido saldo continuo a favor durante al menos 6 meses consecutivos, requisito indispensable para la solicitud de devolución.
   - **Crédito Elegible Art. 69:** Valor monetario de los comprobantes que cumplen con la maduración mínima de 6 meses y no están prescritos (menos de 5 años desde el pago).
   - **Valor Potencialmente Recuperable:** Monto sugerido para formular el reclamo formal de devolución ante el SRI.
3. Presione el botón **"Descargar Estructura SRI"** para generar el archivo de detalle exigido por la plataforma del SRI.

---

## 6. TABLA DE COMPROBACIÓN PARA TRABAJO EN PARALELO (CELDA POR CELDA)

Esta tabla permite al asesor tener abierta la hoja Excel `CADENA DE IVA CONTABILIDAD.xlsm` en una pantalla y el CRM en otra, verificando la coincidencia exacta de cada casilla y saldo:

| N° | Concepto Tributario | Celda / Hoja Excel | Campo / Sección CRM | Fórmula / Regla de Cálculo | Coincidencia Esperada | Tolerancia |
|:---:|:---|:---|:---|:---|:---:|:---:|
| **1** | Total Débito Fiscal Declarado (Mes 1) | `Ingreso!E21` o `Tablas!B4` | Pestaña 1: Columna `482/499` | Valor declarado en Formulario 104 | **Exacta** | 0.00 |
| **2** | Total Crédito Compras Declarado (Mes 1) | `Ingreso!E41` o `Tablas!B5` | Pestaña 1: Columna `564` | Valor declarado en Formulario 104 | **Exacta** | 0.00 |
| **3** | Retenciones en la Fuente Declaradas (Mes 1) | `Ingreso!E56` o `Tablas!B8` | Pestaña 1: Columna `609` | Valor declarado en Casilla 609 | **Exacta** | 0.00 |
| **4** | Saldo Retenciones Anterior (Mes 1) | `Ingreso!E53` o `Calculo real!B11` | Pestaña 1: Columna `606` | Saldo inicial manual o declaración anterior | **Exacta** | 0.00 |
| **5** | Saldo Retenciones Próximo Mes Declarado | `Ingreso!E61` o `Tablas!B10` | Pestaña 1: Columna `617` | Casilla 617 declarada por el cliente | **Exacta** | 0.00 |
| **6** | Subtotal a Pagar Declarado | `Ingreso!E60` o `Tablas!B11` | Pestaña 1: Columna `620` | Casilla 620 declarada por el cliente | **Exacta** | 0.00 |
| **7** | Retenciones Físicas / SRI Levantadas | `Levantamiento!D5` | Pestaña 4: Columna `Valor Retenido Total` | Suma de comprobantes válidos del mes | **Exacta** | 0.00 |
| **8** | Mayor de Retenciones en la Fuente | `Levantamiento!E5` | Pestaña 4: Resumen Mayores (Rubro 1) | Saldo / Débitos del mayor contable | **Exacta** | $\pm 0.01$ |
| **9** | Débito Fiscal Auditado | `Calculo real!B8` | Pestaña 7: Columna `Débito Auditado` | $\max(\text{Declarado 499}, \text{Mayor Ventas})$ | **Exacta** | 0.00 |
| **10** | Crédito Compras Auditado | `Calculo real!B9` | Pestaña 7: Columna `Crédito Compras` | $\min(\text{Declarado 564}, \text{Mayor Compras})$ | **Exacta** | 0.00 |
| **11** | Impuesto Causado Auditado (601) | `Calculo real!B10` | Pestaña 7: Columna `Impuesto Causado` | $\max(0, \text{Débito} - \text{Compras})$ | **Exacta** | 0.00 |
| **12** | Crédito del Mes Auditado (602) | `Calculo real!B11` | Pestaña 7: Columna `Crédito Mes` | $\max(0, \text{Compras} - \text{Débito})$ | **Exacta** | 0.00 |
| **13** | Saldo Crédito Tributario Próximo Mes | `Calculo real!B14` | Pestaña 7: Columna `Saldo Próx. Mes (617)` | $\max(0, -\text{ImpCaus} + \text{CredMes} + \text{SaldoAnt} + \text{RetAudit})$ | **Exacta** | $\pm 0.01$ |
| **14** | Retenciones Analizadas a Devolver | `Calculo real!B16` | Pestaña 7: Columna `Retenciones a Devolver` | `=IF((Déb-Comp-SaldoAnt)<0, Ret, IF(Ret-(Déb-Comp-SaldoAnt)>0, Ret-(Déb-Comp-SaldoAnt), 0))` | **Exacta** | $\pm 0.01$ |
| **15** | Total Retenciones del Período | `Resumen!R8` | Pestaña 5: Tarjeta `Total Retenciones Auditadas` | Suma de retenciones auditadas en la cadena | **Exacta** | 0.00 |
| **16** | Saldo Final Auditado de Cadena | `Resumen!R14` | Pestaña 5: Tarjeta `Saldo Auditado Fin Cadena` | Saldo Próx. Mes del último mes del período | **Exacta** | $\pm 0.01$ |
| **17** | Comprobantes con Maduración >= 6 Meses | `Resumen!R30` | Pestaña 5: Tarjeta `Crédito Elegible Art. 69` | Comprobantes con fecha de emisión $\ge 6$ meses | **Exacta** | 0.00 |

---

## 7. EJEMPLO PRÁCTICO GUIADO CON EL KIT DE PRUEBAS

Para este ejercicio práctico se utiliza el kit de pruebas sintético ubicado en:  
`C:\Users\ameli\Desktop\Kit_Completo_Pruebas_Analisis_Arrastre_IVA\`

- **Caso:** Venta #`3148` &middot; Orden #`1022`.
- **Contribuyente:** VERGARA CHICA AMELIA CAROLINA (`1752283042`).
- **Servicio:** 67 (Devolución Retención IVA Personas Naturales).
- **Período a Analizar:** Enero 2024 a Diciembre 2024 (12 períodos mensuales).

### Secuencia de Ejecución Guiada:

#### Paso 1: Carga de Declaraciones 104
1. Diríjase a la **Pestaña 1. INGRESO**.
2. En el botón de archivo seleccione:  
   `01_Formulario104_Cadena_IVA_PRUEBA.xlsx`
3. Presione el botón **"Incorporar al Análisis"**.
4. **Resultado visual en CRM:**
   - Mensaje verde de confirmación: *"Archivo procesado. Se actualizaron los valores declarados de los períodos correspondientes"*.
   - Aparecen los 12 meses (2024-01 a 2024-12).
   - Enero 2024 muestra: Ventas (411: \$10,500.00, 499: \$1,575.00), Compras (510: \$3,100.00, 564: \$465.00), Retenciones (609: \$110.00), Saldo Retenciones (617: \$2,110.00).
5. **Cotejo en Excel:** Abra `CADENA DE IVA CONTABILIDAD.xlsm`, hoja `Ingreso`. Las columnas B a F corresponden exactamente a los valores de la fila de Enero 2024 del CRM.

#### Paso 2: Carga del Listado Digital de Retenciones SRI
1. Pase a la **Pestaña 4. LEVANTAMIENTO**.
2. En la sección *Importar Listado de Comprobantes SRI*, seleccione:  
   `02_Listado_Retenciones_IVA_PRUEBA.xlsx`
3. Presione **"Cargar Listado SRI"**.
4. **Resultado visual en CRM:** Se cargan 3 comprobantes electrónicos de agentes de retención:
   - `COMERCIAL DEMO S.A.` (RUC 1790012345001) por \$45.00 de IVA retenido.
   - `SERVICIOS DEMO CIA. LTDA.` (RUC 1790098765001) por \$52.50 de IVA retenido.
   - `COMERCIAL DEMO S.A.` por \$36.00 de IVA retenido.
5. **Cotejo en Excel:** Hoja `Levantamiento`, columnas C y D.

#### Paso 3: Carga de Mayores Contables y Prueba Negativa
1. En la **Pestaña 4. LEVANTAMIENTO**, ubique el bloque de carga de mayores.
2. **Prueba Negativa de Control (Incompatibilidad):**
   - En el menú desplegable elija: `1. Retenciones en la Fuente de IVA (Activo)`.
   - Seleccione el archivo: `07_Mayor_IVA_Compras_PRUEBA.xlsx`.
   - Presione **"Cargar Mayor"**.
   - **Resultado:** El sistema rechaza la carga con una alerta en rojo:  
     > *"Incompatibilidad de rubro contable: Ha seleccionado '1. Retenciones en la Fuente de IVA (Activo)', pero el contenido del archivo corresponde a '3. IVA Compras (Crédito Adquisiciones)' (Cuenta: 1.1.03.02 - IVA compras)"*.  
     **El sistema protegió los datos y no contaminó el rubro.**
3. **Carga Correcta de los Mayores:**
   - Seleccione la opción `-- Detección Automática por Cuenta / Nombre --` en el menú desplegable.
   - Cargue sucesivamente cada uno de los 5 archivos del kit:
     - `05_Mayor_Retenciones_IVA_PRUEBA.xlsx` $\rightarrow$ Mapeado automáticamente a `RETENCIONES_IVA` (Cuenta: `2.1.01.05 - Retenciones en la fuente de IVA`).
     - `06_Mayor_IVA_Ventas_PRUEBA.xlsx` $\rightarrow$ Mapeado a `IVA_VENTAS` (Cuenta: `2.1.01.01 - IVA ventas`).
     - `07_Mayor_IVA_Compras_PRUEBA.xlsx` $\rightarrow$ Mapeado a `IVA_COMPRAS` (Cuenta: `1.1.03.02 - IVA compras`).
     - `08_Mayor_Credito_Adquisiciones_PRUEBA.xlsx` $\rightarrow$ Mapeado a `CREDITO_ADQUISICIONES` (Cuenta: `1.1.03.03 - Crédito tributario adquisiciones`).
     - `09_Mayor_Credito_Retenciones_PRUEBA.xlsx` $\rightarrow$ Mapeado a `CREDITO_RETENCIONES` (Cuenta: `1.1.03.04 - Crédito tributario retenciones IVA`).
4. **Resultado visual en CRM:** La tabla *Resumen de los 5 Mayores Contables* muestra los 5 rubros con estado `CARGADO` en verde, con sus débitos y saldos correspondientes.

#### Paso 4: Revisión del Cálculo Real y Cotejo Final
1. Vaya a la **Pestaña 7. CÁLCULO REAL**.
2. Revise la corrida mes a mes:
   - Para 2024-01: Débito Auditado \$1,575.00, Crédito Compras \$465.00, Impuesto Causado \$1,110.00.
   - Al cotejar la fila de *Retenciones a Devolver* contra la celda `Calculo real!B16` del Excel, los valores coinciden centavo a centavo.
3. Vaya a la **Pestaña 5. RESUMEN** y compruebe el valor de la tarjeta *Saldo Auditado Fin de Cadena* contra la celda `Resumen!R14` del Excel.

---

## 8. MATRIZ DE AUDITORÍA DE FUNCIONALIDADES (ESTADO REAL)

Esta auditoría describe el estado de implementación de cada capacidad del módulo en el CRM:

| Funcionalidad | Estado Real | Evidencia Técnica | Pendiente / Limitación |
|:---|:---:|:---|:---|
| **Extractor Formulario 104 (Excel Cadena)** | **Comprobada y Operativa** | `ArrastreIvaExtractorService.ExtraerFormularios104DesdeExcel()` procesa 12 períodos del kit. | Ninguno. Mapea todas las casillas del Formulario 104. |
| **Extractor Formulario 104 (XML SRI)** | **Comprobada y Operativa** | `ExtraerFormulario104DesdeXml()` procesa etiquetas oficiales `<formulario>` y `<casillas>`. | Solo aplicable si el archivo XML contiene la estructura estándar del SRI. |
| **Importador Comprobantes SRI (Excel)** | **Comprobada y Operativa** | `ExtraerDesdeExcelSri()` extrae RUC, Razón Social, base, porcentaje y retención. | Requiere que el reporte conserve las columnas estándar de consulta del SRI. |
| **Importador Comprobantes XML (Retención)** | **Comprobada y Operativa** | `ExtraerDesdeXml()` lee esquema SRI versión 1.0.0 y 2.0.0 con clave de acceso de 49 dígitos. | Requiere que el archivo XML esté bien formado según estándar SRI. |
| **Clasificador Inteligente de Mayores** | **Comprobada y Operativa** | `DetectarRubroContable()` identifica los 5 rubros sin defaulting ciego a retenciones. | Los archivos de mayor deben incluir cuenta en cabecera o columnas de movimiento. |
| **Control de Incompatibilidad de Rubros** | **Comprobada y Operativa** | Valida discrepancia entre combo y contenido lanzando advertencia explícita. | Ninguno. Protege contra errores humanos de selección en el desplegable. |
| **Exención de Mayores a No Obligados** | **Comprobada y Operativa** | `AnalisisArrastre.aspx.cs` verifica `oblgConta` y marca mayores como `OPCIONAL`. | Ninguno. Respeta la Resolución NAC-0070/0016. |
| **Persistencia SQL Server de Mayores** | **Comprobada y Operativa** | Tabla `dbo.GTArrastreIvaMayor` con inserción y actualización parametrizada por `OrdenId`. | Requiere conexión activa a base de datos de producción o local. |
| **Motor de Conciliación Tripartita** | **Comprobada y Operativa** | `ArrastreIvaConciliacionService` calcula variaciones y reglas prudenciales MAX/MIN. | Requiere que se hayan cargado al menos Form 104 y comprobantes del período. |
| **Motor de Cadena de Arrastre (Hoja 7)** | **Comprobada y Operativa** | `ArrastreIvaCalculatorService.ProcesarCadena()` replica la fórmula de recuperación del SRI. | Saldo inicial manual de apertura se toma del mes previo o se define en apertura. |
| **Regla de Maduración de 6 Meses (Art. 69)** | **Comprobada y Operativa** | `DiferenciaEnMeses() >= 6` clasifica comprobantes elegibles vs en proceso de maduración. | Requiere fecha de pago efectiva válida en el comprobante. |
| **Alerta de Caducidad de 5 Años** | **Comprobada y Operativa** | `FechaPagoEfectiva.AddYears(5)` marca comprobantes en riesgo de prescripción de cobro. | Alerta informativa; no elimina el comprobante automáticamente. |
| **Exportación de Estructura Digital SRI** | **Comprobada y Operativa** | `btnDescargarEstructura_Click` genera archivo estructurado delimitado por punto y coma. | El archivo descargado debe ser validado en el DIMM/plataforma SRI antes de enviar. |
| **Edición en Línea de Casillas en Matriz** | **Parcial / Lectura** | La matriz muestra todas las casillas calculadas en base a los archivos cargados. | Para modificar un valor declarado se debe recargar la declaración sustitutiva correspondiente. |

---

## 9. GUÍA DE ERRORES FRECUENTES Y PREGUNTAS FRECUENTES

### Error 1: "Incompatibilidad de rubro contable: Ha seleccionado 'Retenciones...' pero el archivo corresponde a 'IVA Compras'"
- **Causa:** El usuario seleccionó un rubro en el menú desplegable que no coincide con las cuentas ni con el contenido del archivo Excel subido.
- **Solución:** Cambie la opción del desplegable al rubro correcto o elija `-- Detección Automática por Cuenta / Nombre --` para que el sistema asigne el rubro por el plan de cuentas.

### Error 2: "El período solicitado para esta orden es X, pero el archivo contiene Y"
- **Causa:** Se subió una declaración o un mayor contable perteneciente a un año o mes fuera del rango de la venta u orden de devolución.
- **Solución:** Verifique en el encabezado azul el rango oficial del trámite (ej. `enero 2024 — diciembre 2024`). Suba únicamente los archivos pertenecientes a ese ejercicio fiscal. Si existen períodos ajenos previos, presione el botón **"Depurar y Excluir Registros Ajenos"** en la Pestaña 2.

### Error 3: "La matriz de la Hoja 1 aparece vacía tras presionar Incorporar al Análisis"
- **Causa:** El archivo Excel cargado no contiene la hoja con el nombre exacto `Ingreso` de la plantilla *Cadena de IVA*, o el XML no corresponde a un Formulario 104 oficial del SRI.
- **Solución:** Asegúrese de subir el libro `CADENA DE IVA CONTABILIDAD.xlsm` original o el archivo XML descargado directamente del SRI con la etiqueta raíz `<formulario>`.

### Error 4: "¿Por qué el valor de retenciones a devolver en la Hoja 7 no es igual al total de retenciones que me emitieron?"
- **Causa:** Principio de absorción tributaria del SRI. Si en un mes el débito fiscal por ventas (Casilla 499) superó al crédito tributario de compras (Casilla 564) y al saldo de crédito de compras anterior (Casilla 605), el fisco compensa automáticamente la diferencia contra las retenciones recibidas (Casilla 609). Solo las retenciones no absorbidas por ventas son legalmente susceptibles de devolución.
- **Fórmula de comprobación en Excel:** Celda `Calculo real!B16`.

### Error 5: "¿Por qué en la Pestaña 5 el Crédito Elegible es menor que el Total de Retenciones?"
- **Causa:** Aplicación estricta del **Artículo 69 de la Ley de Régimen Tributario Interno**:
  1. Las retenciones deben tener al menos **6 meses de maduración** desde el período de origen sin que hayan podido ser compensadas.
  2. Los comprobantes con menos de 6 meses aparecen en el casillero *Crédito en Proceso de Maduración* (no se pierden, pero se reservan para el siguiente reclamo semestral).
  3. Los comprobantes con más de 5 años desde su emisión quedan marcados con *Alerta de Caducidad* por prescripción de la acción de cobro.

---
*Manual elaborado para el equipo contable y de auditoría tributaria de CRM Números.*
