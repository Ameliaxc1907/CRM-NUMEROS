# Dictamen Final — Etapa 3.65 (Solo Lectura)

**Estado:** `PASS CON OBSERVACIONES PRE-MIGRACIÓN` *(0 escrituras realizadas en LOCAL o CLOUD; 0 credenciales o cuentas bancarias expuestas).*

1. **¿El Excel cargado es el archivo correcto?**
   **Sí.** `BASE_CLIENTES_2026.xlsm` (`9.871.538` bytes, SHA-256 `DBD0F67BCD28A4B5DB57CCD3C84C22D46C0C555D4F421C147B1E37D0D7998431`) coincide en tamaño con `Downloads\BASE CLIENTES 2026.xlsm` y es más reciente que las copias antiguas de `temporales/` (`9.842.581` bytes, SHA-256 `75679A66...`).
2. **¿Cuántos registros reales contiene cada hoja relevante?**
   `Inicio`: **2.747** clientes válidos (`3.973` filas con datos). `Venta`: **11.971** ventas (**2.206** con saldo > `$0,01`). `Pagos`: **6.159** pagos válidos (`$298.469,90`; fila `8395` = totalizador). `Tramites`: **778** registros. `Notas`: **348** registros. `Saldo`: **2.804** clientes (`$63.686,42`). `Bolsa`: **30** negociaciones.
3. **¿Qué significa exactamente el tamaño de lote de 500 en el código?**
   Define el tamaño de cada bloque (`Skip/Take`) con transacción SQL individual **únicamente en Paso 2 (`Inicio`)**. **No trunca a 500** (cubre el 100% de `ops`). **Paso 3 (`Venta`/`Pagos`) ignora ese control** y ejecuta todo en una sola transacción integral.
4. **¿Se comparó el 100% de los registros elegibles?**
   **Sí.** Todos los registros de `Inicio`, `Venta`, `Pagos`, `Tramites` y `Notas` fueron comparados individualmente y exportados en sus respectivos CSV (100% read-only, credenciales y datos bancarios enmascarados).
5. **¿Qué coincide exactamente entre Excel y CRM (CLOUD)?**
   `Inicio`: **2.555** exactos. `Venta`: **1.422** exactas. `Tramites`: **34** exactos. `Notas`: **8** liquidaciones en `GTBolsaNegociacion` y **13** resoluciones en `GTSEGUIMIENTOTRAMITES`. Totalizador `Pagos!8395` cuadra al centavo (`$298.469,90`).
6. **¿Qué diferencias existen?**
   - **Clientes:** 184 c/diferencias menores, 1 solo Excel, 7 identidad ambigua, 16 solo CRM sin deps, 10 protegidos con deps.
   - **Ventas:** 139 actualizar desde Excel, 2.055 pendientes no presentes en CLOUD, 6 inconsistentes, 8.285 saldadas excluidas, 266 antiguos solo CRM. Casos clave verificados: `2026-457` (`$402,49` pagados + `CONTABILIDAD EXTERNA` vs `CONTABILIDAD`), `2026-559` (nombre servicio), `2026-553` (duplicado en CLOUD `sec=1852`/`1856`), `2026-4522` (`$17,25` vs `$23,00`).
   - **Pagos:** diferencia histórica **resuelta al centavo**: `LOCAL Lote #1` = 24 pagos (`$532,96`) − `2026-553 ($41,06)` + `2026-457 ($402,49)` = **`$894,39`** (Etapa 3.62). En Excel hay 173 pagos (`$15.236,27`) de ventas pendientes no insertados aún en CLOUD, 187 sin proceso y 54 sin venta.
   - **Trámites:** 527 c/diferencias, 164 solo Excel, 45 sin `tramiteNum`, 7 solo CRM.
   - **Notas:** 327 históricas solo Excel; 23 con `SaldoFinal > $0,01`.
7. **¿Qué información debe conservarse, actualizarse, incorporarse o retirarse?**
   Conservar protegidos (`60/61/68/69`, `ABONOS=444`, `GTPAGOSERVICIOS=3`, 10 clientes c/deps). Actualizar 184 clientes y 139 ventas tras homologación. Incorporar 2.055 ventas pendientes + sus pagos tras resolver las 6 inconsistencias. Evaluar retiro lógico (no físico) de 266 registros antiguos sin match.
8. **¿Qué dependencias impiden limpiar con seguridad?**
   19 FKs hacia `GTCLIENTESSERVICIOS`, 1 FK hacia `CobranzaDocumento`, `93` servicios protegidos, `13` trámites protegidos y **ausencia de `sec = 4392` en CLOUD** (que haría fallar `VerificarPostLote()`).
9. **¿La base LOCAL está conciliada?**
   Parcialmente: contiene `MigracionExcelLote` #1 (`VERIFICACION_OBSERVADA`, 24 pagos `$532,96` + 124 pagos `$2.478,85` = 148 pagos `MIGRACION_2027` por `$3.011,81`). Sirvió para reconciliar con exactitud la diferencia de `$402,49` / `$41,06`.
10. **¿CLOUD pudo auditarse realmente?**
    **Sí (SOLO LECTURA).** Conectado a `190-204-178-68\SQLEXPRESS` / `db_aab800_numerosacesores` con credenciales existentes de `Web.config` (sin modificaciones ni escrituras). No se declara listo para escritura hasta cumplir los prerrequisitos.
11. **¿Está listo el plan para solicitar autorización de migración definitiva?**
    **Casi listo (condicionado a 3 ajustes previos):** (a) corregir guarda `sec=4392` en `VerificarPostLote()` para CLOUD, (b) definir homologación de `2026-457`, `2026-559` y duplicado `2026-553`, (c) generar y verificar backup `COPY_ONLY` en CLOUD antes de ejecutar.
