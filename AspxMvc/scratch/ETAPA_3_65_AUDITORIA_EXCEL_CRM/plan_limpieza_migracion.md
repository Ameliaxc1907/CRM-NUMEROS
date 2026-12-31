# Plan de Limpieza y Migración Definitiva — SOLO DISEÑO (Etapa 3.65)

> **Estado:** Diseño aprobado para revisión. **NO ejecutado** en esta etapa.

## 1. Clasificación de acciones por entidad

| Entidad | Conservar | Actualizar | Incorporar | Retirar (lógico) | Bloqueado / Decisión |
|---|---|---|---|---|---|
| **Clientes (`Inicio`)** | 2.555 exactos + 10 protegidos con deps + 16 exclusivos CRM | 184 c/diferencias no vacías | 1 solo Excel (validar estado ACTIVO) | 0 | 7 identidad ambigua |
| **Ventas (`Venta`)** | 1.422 exactas + 64 protegidas + 29 CRM protegidas | 139 (`ACTUALIZAR_DESDE_EXCEL`) | Hasta 2.055 con saldo > `$0,01` (requiere homologación servicio) | Evaluar 266 antiguos sin match (no físico) | 6 inconsistentes + 8.285 saldadas excluidas |
| **Pagos (`Pagos`)** | 49 existentes en CLOUD (reconciliar contra Excel) | 0 sin evidencia | 173 pagos (`$15.236,27`) ligados a ventas pendientes | 0 | 187 sin proceso, 54 sin venta, 26 posibles duplicados, 5.719 de ventas saldadas |
| **Trámites (`Tramites`)** | 34 exactos + 8 protegidos + 7 solo CRM | Revisar 527 c/diferencias | 164 solo Excel (validar fase separada) | 0 | 45 sin `tramiteNum` |
| **Notas (`Notas`)** | 8 en `GTBolsaNegociacion` + 13 en `Tramites` | 0 (no alterar contabilidad/liquidaciones) | 23 con saldo pendiente solo en módulo especializado | 0 | 327 históricas solo Excel |

## 2. Secuencia segura propuesta (cuando se autorice ejecución)
1. **Prerrequisitos de código antes de ejecutar en CLOUD:**
   - Ajustar `VerificarPostLote()` para no fallar falsamente por `sec = 4392` ausente en CLOUD (verificar solo si existía antes del lote).
   - Resolver homologación de `2026-457` (`CONTABILIDAD EXTERNA` vs `CONTABILIDAD`), `2026-559` y duplicado `2026-553` (`sec=1852` vs `sec=1856`).
   - Documentar en UI que `Tamaño de lote` solo aplica a `Inicio` (Paso 2).
2. **Paso 0:** Backup `COPY_ONLY` verificado en CLOUD (ver `plan_backup_rollback_cloud.md`).
3. **Paso 1:** Re-subir exactamente el archivo SHA-256 `DBD0F67BCD28A4B5DB57CCD3C84C22D46C0C555D4F421C147B1E37D0D7998431` en `adminUsers.aspx` y ejecutar **1. Validar y previsualizar**.
4. **Paso 2:** Confirmar carga controlada de `Inicio` (solo campos no vacíos, preservando `codCliente` y sin tocar credenciales en reportes).
5. **Paso 3:** Ejecutar reconstrucción selectiva de `Venta` y `Pagos` en transacción única con registro en `MigracionExcelLote` / `MigracionExcelRegistro`.
6. **Paso 4 (fase posterior independiente):** Planificar migración separada y auditada de `Tramites` (164 nuevos / 527 diferencias) y `Notas` (23 pendientes) **sin** mezclarlos con la carga de cartera `Venta`/`Pagos`.
