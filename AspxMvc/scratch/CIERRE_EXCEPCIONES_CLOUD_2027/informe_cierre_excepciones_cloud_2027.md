# Informe de Cierre de Excepciones Pendientes — CLOUD 2027

**CLASIFICACIÓN FINAL: `CERRADA CON EXCEPCIONES QUE REQUIEREN CONFIRMACIÓN HUMANA`**  
**Entorno:** `190-204-178-68\SQLEXPRESS` / `db_aab800_numerosacesores`  
**Fecha:** 31 de diciembre de 2026  

## 1. Respaldo previo verificado
- **Archivo:** `C:\Program Files\Microsoft SQL Server\MSSQL17.SQLEXPRESS\MSSQL\Backup\db_aab800_numerosacesores_PRE_EXCEPCIONES_20261231_104051.bak`
- **Verificación:** `COPY_ONLY` + `CHECKSUM`, `backup_set_id = 3314`, tamaño `109.301.760` bytes, **`RESTORE VERIFYONLY WITH CHECKSUM` = PASS**.

## 2. Única escritura ejecutada (100% respaldada por evidencia inequívoca)
- **Registro:** Negociación Casa de Valores — **Fila Excel `No. 10`** (`2026-04-21`, `LiquidacionId = '26721'`).
- **Evidencia independiente:** Hoja `Notas` del libro oficial (`28` NC del `2026-04-22` con `Liquidacion = 26721` suman exactamente **`$37.910,29`**).
- **SQL ejecutado (transacción `Serializable`, idempotente):**
  ```sql
  INSERT INTO dbo.GTBolsaNegociacion
      (FechaNegociacion, LiquidacionId, ValorNegociado, ValorAcreditado, TasaNegociada, Comision, TasaAplicable, UsuarioRegistro, estadoConfirmacion)
  VALUES
      ('2026-04-21', '26721', 37910.29, 36902.01, 0.973404, 1008.28, 0.026596, 1, 'BORRADOR');
  ```
- **Resultado persistido (`READ COMMITTED`):** `NewId = 47`, `estadoConfirmacion = 'BORRADOR'`, `0` efectos contables/financieros disparados.

## 3. Conciliación final de Negociaciones Casa de Valores (`2026`)
| Concepto | Filas | Valor Negociado ($) | Valor Acreditado ($) | Comisión ($) |
|---|---:|---:|---:|---:|
| **Persistido en CLOUD (2026)** | **22** | **$655.488,90** | **$638.802,99** | **$16.685,91** |
| **Pendiente confirmación humana (Fila `No. 6`, `18/03/2026`)** | **1** | **$39.251,73** | **$38.415,76** | **$835,97** |
| **Total Excel (`Bolsa`)** | **23** | **$694.740,63** | **$677.218,75** | **$17.521,88** |
| **Diferencia** | **0** | **$0,00** | **$0,00** | **$0,00** |

> **Evidencia Fila `No. 6`:** En la hoja `Notas`, las 2 NC del `20/03/2026` que suman exactamente `$39.251,73` tienen la columna `Liquidacion` vacía, y `Bolsa!G8` muestra `26721` por error de digitación. Requiere confirmación oficial de Tesorería / Casa de Valores antes de insertar.

## 4. Excepciones mantenidas sin forzar (confirmación humana / exclusión por regla)
- **Clientes:** `178/178` diferencias son únicamente de `estado` preservado (regla vigente); `7` identidades ambiguas y `1` `INACTIVO` exclusivo Excel conservados sin forzar; `26` exclusivos CLOUD intactos.
- **Referidos (`82/94`):** `12` omitidos (asesores `ECEDENO`/`MVACA`, externos sin ID o nombres sin coincidencia exacta; `GTReferidoBeneficio = 0`).
- **Ventas/servicios:** `2026-457` y `2026-559` (homologación de servicio), `2026-3128` (`CodExcel 2942` ausente en `Inicio`, solo coincidencia por nombre) y `6` ambiguas mantenidas sin forzar.

## 5. Protección de áreas cerradas (`READ COMMITTED`)
`GTCLIENTESSERVICIOS = 3.756` | `CobranzaDocumento (MIGRACION_2027_EXCEL) = 1.965` (`$55.336,87`) | `CobranzaPago (MIGRACION_2027) = 148` (`$3.011,81`) | `Saldo = $52.325,06` (`dif $0,00`) | `ABONOS = 444` | `GTPAGOSERVICIOS = 3` | `CLIENTEPASSWORD = 3.247` | `SC_Renovacion (Dic 2026) = 719` | `GTBolsaNegociacion = 44` (`Dup = 0`).

## 6. Dictamen final por área
- **CLIENTES:** `CERRADA Y CONCILIADA DENTRO DEL ALCANCE` (exclusiones y 7 ambiguos documentados).
- **INFORMACIÓN TRIBUTARIA / COMERCIAL:** `CERRADA Y CONCILIADA DENTRO DEL ALCANCE` (canales 2.739/2.739, tercera edad 131/131, tarifas 2.739/2.739; 12 referidos pendientes de confirmación).
- **VENTAS Y SERVICIOS ABIERTOS:** `CERRADA CON EXCEPCIONES QUE REQUIEREN CONFIRMACIÓN HUMANA` (`2026-457`, `2026-559`, `2026-3128` y 6 ambiguas).
- **CARTERA, DOCUMENTOS Y PAGOS:** `CERRADA Y CONCILIADA DENTRO DEL ALCANCE` (`$0,00` diferencia).
- **NEGOCIACIONES CASA DE VALORES:** `CERRADA CON EXCEPCIONES QUE REQUIEREN CONFIRMACIÓN HUMANA` (`22/23` exactas en CLOUD; solo falta `LiquidacionId` oficial de Fila `No. 6`).
- **RENOVACIONES E INTEGRIDAD GENERAL:** `CERRADA Y CONCILIADA DENTRO DEL ALCANCE`.
