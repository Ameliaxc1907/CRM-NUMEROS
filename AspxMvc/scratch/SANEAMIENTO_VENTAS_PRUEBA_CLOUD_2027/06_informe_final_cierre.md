# Informe de Cierre — Saneamiento de Ventas de Prueba Antiguas en CLOUD

**ESTADO FINAL: `CERRADO CON EXCEPCIONES`**  

## A. Destino verificado
- **Servidor:** `190-204-178-68\SQLEXPRESS` (`SQLEXPRESS`)
- **Base de datos:** `db_aab800_numerosacesores`
- **Usuario / permisos:** `numericasoft` (`sysadmin = 1`, `db_owner = 1`)
- **Fecha/hora servidor inicio:** `2026-12-31 07:50:54`

## B. Inventario
- **Candidatos conocidos `PRUEBA_BAJA` (`SEC 3158–3164`):** **`0` filas en CLOUD** (solo existían en la base de ensayo).
- **Búsqueda amplia (`%PRUEBA%`, `%QA%`, `%TEST%`, `%DEMO%`):** **`14`** coincidencias totales:
  - **`2`** falsos positivos legítimos (`sec = 2060` typo `DELCAQRQACAION` y `sec = 5453` apellido `TESTAMARCK`, ambos `MIGRACION_2027_EXCEL`) → **CONSERVADOS**.
  - **`7`** ventas de prueba confirmadas en servicios **no protegidos** (`2240`, `2241`, `3315`, `3318`, `3319`, `3334`, `3335`) → **RETIRADAS LÓGICAMENTE**.
  - **`5`** ventas con texto `prueba` en servicios **protegidos (`60/68/69`)** (`2198`, `2284`, `2285`, `2303`, `3316`, 4 con `GTORDENESDEVOLUCIONES`) → **NO TOCADAS POR PROTECCIÓN OBLIGATORIA**.
  - **`4`** filas ambiguas con texto aleatorio (`2092`, `2108`, `2109`, `2110`) sin etiqueta de prueba → **NO TOCADAS**.

## C–D. Cambios ejecutados y respaldo
- **Respaldo previo verificado (`COPY_ONLY` + `CHECKSUM`):** `db_aab800_numerosacesores_PRE_SANEAMIENTO_PRUEBAS_20261231_105202.bak` (`backup_set_id = 3315`, `109.301.760` bytes, `RESTORE VERIFYONLY` = PASS).
- **Script ejecutado:** `02_script_saneamiento_7_pruebas_cloud.sql` (transacción única con `UPDLOCK, HOLDLOCK` y validación exacta de `@@ROWCOUNT = 7`):
  - `dbo.GTCLIENTESSERVICIOS`: **7 filas** retiradas lógicamente (`estado = 'ELIMINADO', estadoEliminado = 'SI'`), `0` `DELETE` físicos, `0` FKs rotas, historial `GTVentaHistorial` conservado.
  - `dbo.CobranzaDocumento`: **1 documento activo de prueba** (`sec = 3315`, `$37,50`) inactivado lógicamente (`Activo = 0, EstadoCobranza = 'ANULADO_PRUEBA'`).

## E. Validaciones posteriores (`READ COMMITTED`)
- `SieteRetiradasOK = 7` | `DocsPruebaActivosRestantes = 0`.
- `GTCLIENTESSERVICIOS`: `3.756` total (`3.751` activos → **`3.744` activos**, `-7` exacto).
- **Integridad protegida 100% intacta:** `Prot60_61_68_69 = 93` | `CobranzaDocumento (MIGRACION_2027_EXCEL) = 1.965` (`Saldo = $52.325,06`) | `CobranzaPago (MIGRACION_2027) = 148` | `ABONOS = 444` | `GTPAGOSERVICIOS = 3` | `SC_Renovacion (Dic 2026) = 719` | `GTBolsaNegociacion = 44`.

## F. Excepciones pendientes que explican `CERRADO CON EXCEPCIONES`
1. **5 ventas de prueba en servicios protegidos `60/68/69` (`sec = 2198, 2284, 2285, 2303, 3316`):** requieren autorización expresa para intervenir sobre servicios protegidos y sus `GTORDENESDEVOLUCIONES` asociadas.
2. **4 registros ambiguos (`sec = 2092, 2108, 2109, 2110`):** sin etiqueta explícita de prueba.
