# Trazabilidad y Relaciones de los 9 Registros Pendientes (CLOUD, Solo Lectura)

- **Pagos (`CobranzaPago`), Liquidaciones (`GTLiquidacionDevolucion`), Resoluciones (`GTResolucionFinancieraValidada`), `MigracionExcelRegistro`:** **`0` registros** en los 9 casos.
- **Documentos de cobranza (`CobranzaDocumento`):**
  - `sec = 2109`: `IdDocumentoCartera = 1958` (`Activo = False`, `COBRADO_TOTAL`, `$23,00`, `0` pagos).
  - `sec = 2110`: `IdDocumentoCartera = 1957` (`Activo = False`, `COBRADO_TOTAL`, `$9,20`, `0` pagos).
  - `sec = 2284`: `IdDocumentoCartera = 1987` (`Activo = False`, `PENDIENTE`, `$40,20`, `0` pagos).
  - `sec = 3316`: **`IdDocumentoCartera = 1998` (`Activo = True`, `PENDIENTE`, `Saldo = $20,00`, `0` pagos)** — único documento activo en cobranza.
- **Órdenes de devolución (`GTORDENESDEVOLUCIONES`):**
  - `sec = 2284` → Orden `#52` (`PROCESAR`, `ValorRecuperable = $349,55`, `1` gestión, `8` eventos historial, **`3` documentos expediente**).
  - `sec = 2285` → Orden `#53` (`PREANALISIS`, `ValorRecuperable = $17.081,53`, `1` gestión, `4` eventos historial).
  - `sec = 2303` → Orden `#67` (`PREANALISIS`, `1` gestión, `2` eventos historial) + `1` `GTVentaPeriodoFiscal`.
  - `sec = 3316` → Orden `#72` (`PROCESAR`, `ValorServicioPropuesto = $20,00`, `1` gestión, `1` evento historial).
- **Renovaciones (`SC_RenovacionSerie` / `SC_Renovacion`):**
  - `sec = 2092` → Serie `571` (`Activa = False`, `0` pendientes).
  - `sec = 2108` → Serie `52` (`Activa = True`, `0` pendientes).
  - `sec = 2109` → Serie `53` (`Activa = True`, **`1` pendiente Dic 2026**).
  - `sec = 2110` → Serie `54` (`Activa = True`, **`1` pendiente Dic 2026**) + **`1` registro en `GTPROYECCIONGASTOS`**.
  - `sec = 2284` → Serie `2081` (`Activa = True`, `0` pendientes).
