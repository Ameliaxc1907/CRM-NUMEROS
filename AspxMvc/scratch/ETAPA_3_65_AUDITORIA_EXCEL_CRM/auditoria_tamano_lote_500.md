# Auditoría del Tamaño de Lote (`500 registros`) en `adminUsers.aspx` (Etapa 3.65)

## 1. Evidencia exacta en código
- **Control UI:** `ddlTamanoLoteCarga` en `PaginasUsuarios/adminUsers.aspx` (líneas 247–251), valores: `100`, `250`, `500`.
- **Único consumidor:** `btnConfirmarCargaClientes_Click` → `EjecutarCargaClientesPorLotes(hfTokenCargaClientes.Value, tamLote)` en `PaginasUsuarios/adminUsers.CargaClientes.cs` (línea ~1474).
- **Motor Paso 3 (`ReconstruccionSelectiva2027Service`):** `btnConfirmarReconstruccion2027_Click` **NO lee ni utiliza `ddlTamanoLoteCarga`**. Ejecuta Ventas, Documentos, Pagos, Credenciales y Retiro Operativo en **UNA sola transacción SQL**.

## 2. Respuestas concretas a las 10 preguntas de auditoría

1. **¿Qué significa seleccionar 500 registros?** Tamaño máximo de cada *slice* (`ops.Skip(i).Take(500)`) en la importación de clientes (`Inicio`).
2. **¿Limita el total o solo cada bloque?** **Solo el tamaño de cada bloque.** El bucle `for (int i = 0; i < ops.Count; i += tamanoLote)` cubre el **100%** de `ops`.
3. **¿Qué entidades cuenta?** **Únicamente clientes (`UPDATE`/`INSERT` en `dbo.CLIENTES`)** de la hoja `Inicio`. No cuenta ventas, pagos, trámites ni notas.
4. **¿Procesa cada hoja por separado o en conjunto?** Paso 2 procesa solo `Inicio` en bloques de 500. Paso 3 procesa `Inicio` (credenciales J–M), `Venta` y `Pagos` en una sola transacción integral.
5. **¿En memoria, páginas, bloques SQL o transacciones?** La lista `ops` se deserializa completa desde `plan_*.json` en memoria y se recorre por bloques en C# con un `SqlCommand` por operación.
6. **¿Cada bloque confirma su propia transacción o existe una transacción integral?**
   - **Paso 2 (`Inicio`):** **una transacción `ReadCommitted` por cada bloque** (commit individual).
   - **Paso 3 (`ReconstruccionSelectiva2027Service`):** **una sola transacción integral** (todo o nada).
7. **¿Qué ocurre si falla el bloque 2, 3 o posterior?** En Paso 2: el bloque fallido hace `Rollback()`, **los bloques anteriores quedan confirmados (`COMMIT`)**, se marca `plan.EjecucionParcial = true` y el `finally` elimina el token de `Session`.
8. **¿Se puede reanudar sin duplicar ni perder registros?** No hay checkpoint por bloque en Paso 2; si falla, se debe volver a previsualizar (la idempotencia por `numeroIdentificacion` evita duplicados al regenerar el plan, pero no reanuda el mismo token).
9. **¿El ledger registra el avance por bloque?** **No en Paso 2** (`EjecutarCargaClientesPorLotes` no escribe en `MigracionExcelLote`). Solo **Paso 3** escribe cabecera y propiedades en `MigracionExcelLote` / `MigracionExcelRegistro` (en CLOUD hoy tienen **0 filas**).
10. **¿Cambiar 100/250/500 altera el resultado funcional o solo rendimiento?** Solo rendimiento y granularidad de rollback en Paso 2. No altera el conjunto final de clientes procesados cuando no hay errores.

## 3. Ejemplo con conteos reales del Excel actual (`BASE_CLIENTES_2026.xlsm`)
- Clientes elegibles a `UPDATE`/`INSERT` en `Inicio` (según diferencia actual vs CLOUD): `184 con diferencias + 1 solo en Excel (si ACTIVO) = ~185 operaciones`.
  - Con lote = `500` → **1 bloque** (`185` ops, cobertura 100%).
  - Con lote = `100` → **2 bloques** (`100 + 85 = 185` ops, cobertura 100%).
- Si se procesaran los **2.747 clientes válidos**:
  - Con lote = `500` → **6 bloques** (`500 + 500 + 500 + 500 + 500 + 247 = 2.747` ops, cobertura 100%).
- **Conclusión:** el tamaño de lote `500` **NO trunca ni omite registros**; sin embargo, para transacciones parciales en Paso 2 se recomienda documentar en UI que el control aplica solo a `Inicio` y, para ejecuciones masivas futuras, preferir transacción única o staging + ledger por bloque.
