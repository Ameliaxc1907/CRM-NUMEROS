# Plan de Backup, Rollback y Ejecución CLOUD Futura (Etapa 3.65)

> **Estado:** Solo diseño. No se ejecutó backup, escritura ni modificación de `Web.config`.

## 1. Checklist obligatorio previo a cualquier ejecución en CLOUD
1. Confirmar destino exacto: `@@SERVERNAME = 190-204-178-68\SQLEXPRESS`, `DB_NAME() = db_aab800_numerosacesores`.
2. Verificar SHA-256 del Excel fuente: `DBD0F67BCD28A4B5DB57CCD3C84C22D4F421C147B1E37D0D7998431`.
3. Generar backup **`COPY_ONLY`** completo con `CHECKSUM` antes de iniciar ventana de mantenimiento y verificar `RESTORE VERIFYONLY`.
4. Confirmar disponibilidad de espacio, ventana de mantenimiento sin usuarios concurrentes y responsable de autorización.
5. Revalidar conteos base (`CLIENTES=2.765`, `GTCLIENTESSERVICIOS=1.928`, `CobranzaDocumento=1.780`, `CobranzaPago=49`, `ABONOS=444`, `GTPAGOSERVICIOS=3`, `Servicios 60/61/68/69 = 93`).

## 2. Plan de rollback
- **Rollback inmediato (automático):** Paso 3 corre en **una transacción SQL única** (`ReadCommitted`); ante cualquier excepción se ejecuta `tx.Rollback()`.
- **Rollback por lote (Paso 2):** En `Inicio`, si falla un bloque posterior, los bloques previos ya confirmados requieren restauración del backup `COPY_ONLY` o reversión dirigida por `codCliente`.
- **Rollback post-confirmación:** Si una verificación posterior detecta inconsistencias, restaurar backup `COPY_ONLY` en base alterna, validar integridad referencial y realizar conmutación controlada o reversión mediante `MigracionExcelRegistro` (`IdLoteUltimo`).

## 3. Verificaciones post-ejecución
- `ABONOS = 444`, `GTPAGOSERVICIOS = 3`, servicios `60/61/68/69` intactos.
- Cero duplicados en `CobranzaDocumento` (`MIGRACION_2027_EXCEL`) y `CobranzaPago` (`MIGRACION_2027`).
- Cero sobrepagos (`SaldoPendiente >= 0`).
- `MigracionExcelLote.EstadoLote = COMPLETADO` y `VerificacionOk = 1`.
