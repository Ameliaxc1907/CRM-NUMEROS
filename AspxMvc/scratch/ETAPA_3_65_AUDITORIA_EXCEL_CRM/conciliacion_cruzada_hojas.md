# Conciliación Cruzada Entre Hojas y Contra CRM (Etapa 3.65)

## 1. Resumen cuantitativo cruzado (CLOUD `db_aab800_numerosacesores`, solo lectura)

| Relación | Excel | CRM CLOUD | Hallazgo / Diferencia explicada |
|---|---:|---:|---|
| `Inicio` ↔ `dbo.CLIENTES` | 2.747 válidos | 2.765 | 2.555 exactos, 184 c/diferencias menores, 1 solo Excel (activo/excluido según estado), 7 identidad ambigua, 16 solo CRM sin deps, 10 protegidos con deps. |
| `Venta` ↔ `GTCLIENTESSERVICIOS` | 11.971 total (2.206 saldo > `$0,01`) | 1.928 | 1.422 coincidencia exacta, 139 actualizar desde Excel, 2.055 insertar (pendientes no presentes en CLOUD), 64 protegidos, 6 inconsistentes, 8.285 excluidas por saldo ≤ `$0,01`. |
| `Pagos` ↔ `CobranzaPago` | 6.159 pagos (`$298.469,90`) | 49 (`$7.551,14`) | Totalizador fila `8395` cuadra exacto (`$298.469,90`). 5.719 pagos corresponden a ventas saldadas (excluidas por regla). 173 pagos (`$15.236,27`) pertenecen a ventas pendientes aún no migradas en CLOUD. |
| `Tramites` ↔ `GTSEGUIMIENTOTRAMITES` | 778 trámites | 572 | 34 exactos, 527 c/diferencias de importe/estado, 8 protegidos, 164 solo Excel, 45 sin `tramiteNum`, 7 solo CRM. |
| `Notas` ↔ `GTBolsaNegociacion` / `Tramites` | 348 notas (`$749.415,65`) | 22 bolsa / 0 `GTNotaCreditoNegociacion` | 8 en `GTBolsaNegociacion`, 13 en `GTSEGUIMIENTOTRAMITES`, 327 históricas solo Excel; 23 con `SaldoFinal > $0,01`. |
| `Saldo` ↔ `Venta` ↔ CLOUD | `Saldo`: `$63.686,42` (2.804 clientes) | Docs activos saldo > `$0,01`: `$12.347,02` | `Venta` saldo > `$0,01` suma `$93.334,11` bruto; la diferencia frente a `Saldo` (`$63.686,42`) responde a pagos sin proceso/sin venta (`$7.659,81`), anticipos/créditos negativos y fórmulas de `Saldo` acotadas. |

## 2. Investigación definitiva: 24 pagos de Etapa 3.62 (`$894,39`) vs Etapa 3.64 (`$532,96`)

Evidencia verificada en **LOCAL `db_aab800_numerosacesores`** (`MigracionExcelLote` #1, fecha `2026-12-30`):
- **Total insertado en Lote #1:** **24 pagos = `$532,96`** (todos `MetodoPago='MIGRACION_2027'`, incluyendo `2026-553` por **`$41,06`**).
- **Conciliación exacta al centavo:**
  - `Etapa 3.64 ($532,96) - 2026-553 ($41,06) + 2026-457 ($402,49) = $894,39 (Etapa 3.62)`
  - Diferencia neta: `+$402,49 - $41,06 = +$361,43` (`24 - 1 + 1 = 24 pagos`).
  - **Causa raíz:** en Etapa 3.62 se incluyó el pago de `2026-457` (CONTA RS S.A.S., `$744,63 - $342,14 = $402,49`), pero en Etapa 3.64 `2026-457` quedó bloqueado por no coincidir el nombre de servicio (`CONTABILIDAD EXTERNA` vs `CONTABILIDAD`), mientras se agregó `2026-553` (`$41,06`). **No existe pérdida ni duplicación oculta.**

## 3. Casos heredados verificados contra el Excel actual

| Proceso | Excel (`Venta`) | CLOUD CRM | Diagnóstico |
|---|---|---|---|
| `2026-457` | R1852, cod 2289, CONTA RS S.A.S., `CONTABILIDAD EXTERNA`, Total `$744,63`, Saldo `$342,14`, `2026-01-22` | `sec=234`, `idCli=4773`, `idServ=88` (`CONTABILIDAD`), Total `$744,62`, Pag `$0,00`, Saldo `$744,62`, `orig=GTCLIENTESSERVICIOS` | Diferencia de 1 centavo en total + `$402,49` pagado en Excel + nombre servicio distinto. Requiere homologación explícita. |
| `2026-559` | R1962, cod 1469, GARCIA NARVAEZ SYLVANA PATRICIA, `ASISTENCIA LEGAL`, Total `$460,00`, Saldo `$460,00`, `2026-01-30` | `sec=577`, `idCli=3964`, `idServ=91` (`ASESORIA LEGAL EMPRESARIAL`), Total `$460,00`, Saldo `$460,00` | Mismo cliente, monto y fecha; nombre servicio distinto (`ASISTENCIA LEGAL` vs `ASESORIA LEGAL EMPRESARIAL`). |
| `2026-553` | R1956, cod 1848, OLIVO CARRION SERGIO RICARDO, `DECLARACION IVA`, Total `$58,65`, Saldo `$17,59`, `2026-01-30` | **Duplicado en CLOUD**: `sec=1852` (sin doc/origen) y `sec=1856` (`orig=GTCLIENTESSERVICIOS`, Saldo `$58,65`) | Duplicado interno en CRM + pago de `$41,06` faltante en CLOUD. |
| `2026-4522` | R6008, cod 2188, PASQUEL QUILOANGO STALIN JAVIER, `DECLARACION IVA`, Total `$17,25`, Saldo `$17,25`, `2026-09-01` | `sec=2057`, `idCli=4674`, `idServ=57`, Total `$23,00`, Saldo `$0,00`, `orig=''` | Mismo cliente/fecha, pero importe distinto (`$23,00` CRM vs `$17,25` Excel) y sin documento activo. |

## 4. Hallazgos de integridad en pagos
- **187 pagos sin proceso** (`$5.742,54`) y **54 pagos sin venta asociada** (`$1.917,27`) en Excel → no deben asociarse automáticamente ni inventar vínculos.
- **26 pagos posibles duplicados** (`$338,76`) por coincidencia de `proceso + fecha + monto`.
- **0 pagos `MIGRACION_2027`** en CLOUD (mientras LOCAL tiene 148 por `$3.011,81`: 124 del `2026-12-29` = `$2.478,85` + 24 del `2026-12-30` = `$532,96`).
