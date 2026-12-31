# Informe Final — Saneamiento Definitivo de las 5 Ventas de Prueba en CLOUD

**ESTADO FINAL: `EXITOSO Y VERIFICADO`**  
**Entorno:** `190-204-178-68\SQLEXPRESS` / `db_aab800_numerosacesores` (`numericasoft`)  
**Respaldo previo verificado (`COPY_ONLY` + `CHECKSUM`):** `db_aab800_numerosacesores_PRE_SANEAMIENTO_5PRUEBAS_20261231_113952.bak` (`backup_set_id = 3316`, `109.367.296` bytes, `RESTORE VERIFYONLY` = PASS).  
**Código, configuración, SPs, triggers y estructura de BD:** **0 modificaciones.**

---

## 1. Detalle por cada SEC intervenido (transacción única, `COMMIT OK`)

| SEC | Servicio | Registro principal (`GTCLIENTESSERVICIOS`) | `CobranzaDocumento` | `GTORDENESDEVOLUCIONES` | Auxiliares | Filas modificadas | Método / Validación |
|---:|---|---|---|---|---|---:|---|
| **2198** | 69 | `estado='ELIMINADO', estadoEliminado='SI'` | Ninguno | Ninguna | Ninguno | **1** | Retiro lógico nativo — OK |
| **2284** | 69 | `estado='ELIMINADO', estadoEliminado='SI'` | `#1987` ya estaba inactivo (`Activo=0`) | Orden `#52` → `Estado='CANCELAR'` *(3 docs exp. e historial conservados)* | `SC_RenovacionSerie #2081` → `Activa=0` | **3** | Retiro lógico + cancelación nativa — OK |
| **2285** | 68 | `estado='ELIMINADO', estadoEliminado='SI'` | Ninguno | Orden `#53` → `Estado='CANCELAR'` *(historial conservado)* | Ninguno | **2** | Retiro lógico + cancelación nativa — OK |
| **2303** | 69 | `estado='ELIMINADO', estadoEliminado='SI'` | Ninguno | Orden `#67` → `Estado='CANCELAR'` *(historial conservado)* | `GTVentaPeriodoFiscal` conservado para trazabilidad | **2** | Retiro lógico + cancelación nativa — OK |
| **3316** | 60 | `estado='ELIMINADO', estadoEliminado='SI'` | **`#1998` (`$20,00`, 0 pagos)** → `Activo=0, EstadoCobranza='ANULADO_PRUEBA'` | Orden `#72` → `Estado='CANCELAR'` *(historial conservado)* | Ninguno | **3** | Retiro lógico + inactivación doc + cancelación nativa — OK |

**Total filas modificadas:** **`11`** (`5` ventas + `1` documento + `4` órdenes + `1` serie de renovación). **0 `DELETE` físicos, 0 FKs rotas, 0 excepciones.**

## 2. Validación de integridad posterior (`READ COMMITTED`)
- `CincoRetiradasOK = 5` | `DocsPruebaActivos = 0` | `CuatroOrdenesCanceladasOK = 4` | `Serie2081InactivaOK = 1`.
- **Registros ambiguos excluidos (`2092, 2108, 2109, 2110`):** **`4 / 4` intactos**.
- **Migración 2027 y módulos protegidos intactos:**
  - `GTCLIENTESSERVICIOS`: `3.756` total (`3.744` → **`3.739`** activos, `-5` exacto) | `Prot60_61_68_69_Total = 93`
  - `CobranzaDocumento (MIGRACION_2027_EXCEL, Activo = 1)`: **`1.965`** | Saldo: **`$52.325,06`**
  - `CobranzaPago (MIGRACION_2027)`: **`148`**
  - `ABONOS`: **`444`** | `GTPAGOSERVICIOS`: **`3`**
  - `SC_Renovacion (Dic 2026)`: **`719`** | `GTBolsaNegociacion`: **`44`**
