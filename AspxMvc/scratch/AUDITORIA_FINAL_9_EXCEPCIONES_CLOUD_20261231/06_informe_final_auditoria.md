# Informe Final — Auditoría de las 9 Excepciones en CLOUD (Solo Lectura)

**Entorno:** `190-204-178-68\SQLEXPRESS` / `db_aab800_numerosacesores` | **Escrituras ejecutadas:** `0`

## Tabla resumen de los 9 registros

| SEC | Servicio | Clasificación | Evidencia | Relaciones críticas | Recomendación |
|---:|---|---|---|---|---|
| **2198** | 69 — Reclamo Renta Nat. | `PRUEBA CONFIRMADA` / `PROTEGIDO` | `Detalle='prueba'`, Admin(54), `$172,50`, 0 pagos | Servicio protegido 69 (0 docs/órdenes) | Conservar hasta autorización expresa |
| **2284** | 69 — Reclamo Renta Nat. | `PRUEBA CONFIRMADA` / `PROTEGIDO` | `Detalle='prueba preanalisis completa'`, Admin(54), 0 pagos | Servicio 69, Orden `#52` (3 docs exp), Doc `#1987` (inact.), Serie `2081` | Conservar; retiro solo con autorización y plan sobre Orden `#52` |
| **2285** | 68 — Reclamo Renta Emp. | `PRUEBA CONFIRMADA` / `PROTEGIDO` | `Detalle='prueba servicio renta preanalisis iva'`, `$0,00`, Admin(54) | Servicio 68, Orden `#53` (`PREANALISIS`) | Conservar hasta autorización expresa |
| **2303** | 69 — Reclamo Renta Nat. | `PRUEBA CONFIRMADA` / `PROTEGIDO` | `Detalle='prueba retenciones'`, `$0,00`, Admin(54) | Servicio 69, Orden `#67`, `GTVentaPeriodoFiscal=1` | Conservar hasta autorización expresa |
| **3316** | 60 — Dev. IVA Discap. | `PRUEBA CONFIRMADA` / `PROTEGIDO` | `Detalle='PRUEBA PAGO GLOBAL 5398-5412 2026-12-11'`, Admin(54), 0 pagos | Servicio 60, **Doc `#1998` activo (`$20,00`)**, Orden `#72` | Conservar; única prueba que suma `$20,00` en cartera no-migrada (requiere autorización) |
| **2092** | 57 — Declaración IVA | `REGISTRO AMBIGUO` | `Detalle='WDNAIKSDFA'`, `Espec='ADKMAKM'`, Admin(54), 0 docs/pagos | Serie `571` (inactiva) | Solicitar confirmación humana antes de retirar |
| **2108** | 51 — Anexo Gastos Pers. | `REGISTRO AMBIGUO` | `proceso='12345'`, `Detalle='AFAF'`, Admin(54), 0 docs/pagos | Serie `52` (activa, 0 pend.) | Solicitar confirmación humana |
| **2109** | 53 — Anexo Rel. Dep. | `REGISTRO AMBIGUO` | `proceso='123456'`, `Detalle='AFAFAF'`, Admin(54), 0 pagos | Doc `#1958` (inact.), **Serie `53` (1 pend. Dic 2026)** | Solicitar confirmación humana (afecta 1 renovación pendiente) |
| **2110** | 97 — Proyección Gastos | `REGISTRO AMBIGUO` | `proceso='123456'`, `Detalle='fafaf'`, Admin(54), 0 pagos | Doc `#1957` (inact.), **Serie `54` (1 pend. Dic 2026)**, `GTPROYECCIONGASTOS=1` | Solicitar confirmación humana (afecta renovación y proyección) |

## Respuestas concretas obligatorias
1. **¿Cuántos registros son pruebas confirmadas?** **`5`** (`2198, 2284, 2285, 2303, 3316`), todos en servicios protegidos.
2. **¿Cuántos registros son legítimos?** **`0`** confirmados como legítimos en este grupo de 9.
3. **¿Cuántos continúan siendo ambiguos?** **`4`** (`2092, 2108, 2109, 2110`), con fuertes indicios de prueba manual (`Admin Admin`), pero sin etiqueta explícita.
4. **¿Cuántos están protegidos?** **`5`** (`2198, 2284, 2285, 2303, 3316` — servicios `60, 68, 69`).
5. **¿Existen pagos, saldos o documentos asociados?** **`0` pagos** en los 9 casos. Existen `4` `CobranzaDocumento` (`1957`, `1958`, `1987` **inactivos**, y **`1998` de `sec = 3316` ACTIVO con saldo `$20,00`**).
6. **¿Existen relaciones con órdenes de devolución?** **Sí, en `4` registros:** `sec = 2284` (Orden `#52`, 3 docs expediente), `sec = 2285` (Orden `#53`), `sec = 2303` (Orden `#67`) y `sec = 3316` (Orden `#72`).
7. **¿Existe algún riesgo para la migración 2027?** **No.** Ninguno de los 9 pertenece a `MIGRACION_2027_EXCEL` (`EnLedgerMig = 0`), por lo que la cartera migrada (`1.965` docs, `$52.325,06`), pagos (`148`), clientes y negociaciones (`44`) están 100% aislados e intactos.
8. **¿Existe alguna inconsistencia que requiera intervención?** Dos puntos puntuales para decisión administrativa (no urgentes ni bloqueantes): (a) `sec = 3316` mantiene un documento activo de prueba de **`$20,00`** (`IdDocumentoCartera = 1998`, fuera de migración 2027), y (b) `sec = 2109` y `2110` generan **2 renovaciones pendientes** en Dic 2026 (series `53` y `54`). Ninguna se intervino durante esta auditoría.
