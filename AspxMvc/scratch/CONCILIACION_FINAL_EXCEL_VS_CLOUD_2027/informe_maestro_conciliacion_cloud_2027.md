# Informe Maestro — Auditoría Integral de Conciliación Excel vs CLOUD (Solo Lectura)

**Fecha:** 31 de diciembre de 2026  
**Entorno verificado (`READ COMMITTED`):** `190-204-178-68\SQLEXPRESS` / `db_aab800_numerosacesores`  
**Modo:** 100% SOLO LECTURA (0 escrituras, 0 credenciales `J–M` ni contraseñas expuestas).

---

## 1. Validación de fuentes
- **Archivo:** `BASE_CLIENTES_2026.xlsm` (`9.871.538` bytes).
- **SHA-256 verificado:** `DBD0F67BCD28A4B5DB57CCD3C84C22D46C0C555D4F421C147B1E37D0D7998431` (**coincidencia exacta 100%** con el archivo cargado anteriormente).
- **Hojas contrastadas:** `Inicio` (2.747 clientes válidos), `Venta` (11.971 filas), `Pagos` (6.159 pagos válidos; fila `8395` totalizador excluido), `Bolsa` (`xl/worksheets/sheet22.xml`, 23 filas 2026) y `Notas` (evidencia cruzada para conflicto `26721`).

## 2. Resultados fila por fila por área

### A. Clientes (`Inicio` vs `dbo.CLIENTES`)
- **Excel:** `2.747` válidos | **CLOUD:** `2.765`
- `COINCIDENCIA EXACTA`: **`2.561`**
- `COINCIDENCIA CON DIFERENCIAS`: **`178`** *(diferencias de `estado` preservado sin sobrescritura automática sobre clientes existentes)*
- `SOLO CLOUD`: **`26`** (`10` protegidos con dependencias + `16` sin dependencias, 0 eliminados)
- `IDENTIDAD AMBIGUA`: **`7`** (omitidas sin forzar)
- `SOLO EXCEL`: **`1`** (`GUERRERO GONZALEZ FRANKLIN AURELIO`, `INACTIVO`, excluido por regla)

### B. Información tributaria y comercial
- **Canales comerciales (`GTCANAL` + `CLIENTES.canal`):** **`2.739 / 2.739`** coincidencias exactas (`MATRIZ=2.216`, `EL BOSQUE=482`, `GRAN PESCA=19`, `CCI=15`, `TLM=6`, `PLAN ORION=1`).
- **Grupos de tercera edad (`GTCLIENTEGRUPOTERCERAEDAD`):** **`131 / 131`** coincidencias exactas (`134` total en CLOUD incluyendo los 3 previos).
- **Tarifas individuales (`CLIENTES`):** **`2.739 / 2.739`** coincidencias exactas.
- **Referidos (`GTReferidoRelacion`):** **`82 / 94`** vinculados inequívocamente (`11` sin cliente referente único + `1` ambiguo/auto-ref; `GTReferidoBeneficio = 0`, 0 beneficios inventados).

### C. Ventas y servicios abiertos (`Venta` vs `GTCLIENTESSERVICIOS` / `CobranzaDocumento`)
- `MIGRADA Y COINCIDENTE`: **`1.828`**
- `ACTUALIZADA Y COINCIDENTE`: **`137`** (`1.828 + 137 = 1.965` exacto contra `CobranzaDocumento MIGRACION_2027_EXCEL`)
- `OMITIDA CORRECTAMENTE POR REGLA`: **`9.997`** (ventas saldadas ≤ `$0,01`, exceso negativo, servicios protegidos `60/61/68/69`, sin homologación exacta)
- `AMBIGUA`: **`6`** (pendiente identidad cliente)
- `DIFERENCIA DE IDENTIDAD/SERVICIO`: **`2`** (`2026-457` y `2026-559`)
- `FALTANTE`: **`1`** (ver detalle en `conciliacion_ventas_servicios_abiertos.csv`)
- **Ventas cerradas sin saldo migradas:** **`0`**.

### D. Cartera, documentos y pagos (`READ COMMITTED`)
- `CobranzaDocumento (MIGRACION_2027_EXCEL, Activo = 1)`: **`1.965`** | Cartera original: **`$55.336,87`**
- `CobranzaPago (MIGRACION_2027)`: **`148`** | Pagos aplicados (en `CobranzaDocumento` y `CobranzaPago`): **`$3.011,81`**
- **Saldo pendiente:** **`$52.325,06`** | **Diferencia:** **`$0,00`**
- `DupDocs = 0` | `DupPagos = 0` | `Sobrepagos = 0` | `DocsHuerfanos = 0` | `PagosHuerfanos = 0`.

### E. Negociaciones Casa de Valores (`Bolsa` vs `dbo.GTBolsaNegociacion`)
- **Evidencia sobre el conflicto `LiquidacionId = 26721`:**
  - En la hoja **`Notas`** del mismo Excel, `Liquidacion = 26721` (`FechaLiquidacion = 2026-04-22`) agrupa exactamente **`28` notas de crédito** cuya suma es **`$37.910,29`**, coincidiendo al centavo con **Fila `No. 10` (`2026-04-21`, `$37.910,29`)**.
  - **Fila `No. 6` (`2026-03-18`, `$39.251,73`)** presenta `26721` fuera de secuencia (entre `26399` y `26545`), confirmando un **error de digitación en el Excel**. Ambas filas permanecen omitidas sin violar `UQ_GTBolsa_LiquidacionId`.

| Conciliación Bolsa (2026) | Filas | Valor Negociado ($) | Valor Acreditado ($) | Comisión ($) |
|---|---:|---:|---:|---:|
| **A. Total Excel (`Bolsa`)** | **23** | **$694.740,63** | **$677.218,75** | **$17.521,88** |
| **B. Persistido en CLOUD (2026, `BORRADOR`)** | **21** | **$617.578,61** | **$601.900,98** | **$15.677,63** |
| **C. Excepciones omitidas (`Liq = 26721`, No. 6 y No. 10)** | **2** | **$77.162,02** | **$75.317,77** | **$1.844,25** |
| **D. Diferencia (`A - B - C`)** | **0** | **$0,00** | **$0,00** | **$0,00** |

- Las 21 filas migradas están en `estadoConfirmacion = 'BORRADOR'` sin disparar confirmaciones, facturas, reembolsos ni pagos NC. Las 22 filas históricas de 2025 permanecen intactas (`total = 43`).

### F. Renovaciones e integridad general (`READ COMMITTED`)
- `SC_Renovacion (PENDIENTE Dic 2026)`: **`719`** | `DupSeriesActivas = 0` | `SC_RenovacionSeleccion = 15` | `SC_RenovacionHistorial = 16.888`.
- `GTCLIENTESSERVICIOS = 3.756` | `ABONOS = 444` | `GTPAGOSERVICIOS = 3` | `CLIENTEPASSWORD = 3.247` (0 credenciales migradas).

---

## 3. Dictamen separado por área

| Área | Clasificación |
|---|---|
| **CLIENTES** | `COINCIDE DENTRO DEL ALCANCE CON EXCEPCIONES JUSTIFICADAS` |
| **INFORMACIÓN TRIBUTARIA / COMERCIAL** | `COINCIDE DENTRO DEL ALCANCE CON EXCEPCIONES JUSTIFICADAS` |
| **VENTAS Y SERVICIOS ABIERTOS** | `COINCIDE DENTRO DEL ALCANCE CON EXCEPCIONES JUSTIFICADAS` |
| **CARTERA, DOCUMENTOS Y PAGOS** | `COINCIDE COMPLETAMENTE` |
| **NEGOCIACIONES CASA DE VALORES** | `PRESENTA DIFERENCIAS PENDIENTES` *(2 filas 2026 omitidas por conflicto `26721` en Excel; 21/23 coinciden exactamente)* |
| **RENOVACIONES** | `COINCIDE COMPLETAMENTE` |
| **INTEGRIDAD GENERAL** | `COINCIDE COMPLETAMENTE` |
