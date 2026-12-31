# Auditoría de Integridad, Protecciones y Dependencias (Etapa 3.65)

## 1. Estado de conexión y conteos por entorno (solo lectura)

| Tabla / Control | LOCAL (`db_aab800_numerosacesores`) | LOCAL (`ensayo_2027`) | CLOUD (`190-204-178-68\SQLEXPRESS`) |
|---|---:|---:|---:|
| `dbo.CLIENTES` | 2.780 | 2.780 | **2.765** |
| `dbo.GTCLIENTESSERVICIOS` | 3.670 | 3.669 | **1.928** |
| `dbo.GTSERVICIOS` | 54 | 54 | **53** |
| `dbo.CobranzaDocumento` | 3.679 | 3.530 | **1.780** (`14` activos, `1.766` inactivos) |
| `dbo.CobranzaPago` | 156 | 157 | **49** (`0` `MIGRACION_2027`) |
| `dbo.ABONOS` | 444 | 444 | **444** |
| `dbo.GTPAGOSERVICIOS` | 3 | 3 | **3** |
| `dbo.CLIENTEPASSWORD` | 3.344 | 3.246 | **3.247** |
| `dbo.MigracionExcelLote` | 1 (`VERIFICACION_OBSERVADA`) | *(no existe)* | **0** |
| `dbo.MigracionExcelRegistro` | *(verificado en lote #1)* | *(no existe)* | **0** |

> **Acceso CLOUD:** Se verificó **acceso de solo lectura exitoso** usando la cadena configurada en `Web.config` (sin modificarla ni exponer credenciales). No se ejecutó ninguna escritura.

## 2. Verificación de protecciones obligatorias en CLOUD
- **Servicios protegidos `60, 61, 68, 69`:** `93` registros en `GTCLIENTESSERVICIOS` y `13` en `GTSEGUIMIENTOTRAMITES` → **intactos**.
- **`sec = 4392`:** **0 registros en CLOUD** ⚠️. *(Riesgo crítico: `VerificarPostLote()` en `ReconstruccionSelectiva2027Service.cs` exige `sec4392 == 1`; en CLOUD marcaría `VERIFICACION_OBSERVADA`.)*
- **`dbo.ABONOS`:** `444` registros → **intactos**.
- **`dbo.GTPAGOSERVICIOS`:** `3` registros → **intactos**.
- **Tablas nuevas de control de notas (`GTNotaCreditoNegociacion`, `GTNotaCreditoSri`, `GTLiquidacionDevolucion`):** `0` filas en CLOUD; `GTBolsaNegociacion` tiene `22` filas.
- **Nota de esquema:** `dbo.GTNotaCreditoSri` y `dbo.MigracionExcelLote` no existen en LOCAL `ensayo_2027` (sí en CLOUD).

## 3. Dependencias referenciales que impiden borrado físico directo
- `sys.foreign_keys` hacia `dbo.GTCLIENTESSERVICIOS`: **19 FKs**.
- `sys.foreign_keys` hacia `dbo.CobranzaDocumento`: **1 FK**.
- **266 registros** en `GTCLIENTESSERVICIOS` en CLOUD no coinciden por `proceso + idCliente` con el Excel actual (solo 6 vencidos no protegidos), y **10 clientes** exclusivos del CRM tienen dependencias activas (`Serv/Docs/Pagos/Tram`).
- **Conclusión:** no ejecutar `DELETE` físico masivo. Cualquier retiro futuro debe ser lógico o coordinado con dependencias y respaldo `COPY_ONLY`.
