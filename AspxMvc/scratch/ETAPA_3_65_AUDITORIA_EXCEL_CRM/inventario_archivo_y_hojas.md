# Inventario del Archivo Fuente y Estructura de Hojas (Etapa 3.65)

## 1. Identidad del archivo auditado
- **Archivo cargado:** `BASE_CLIENTES_2026.xlsm` (`media_1798726983283_21e9b14a.xlsm`)
- **Tamaño:** `9.871.538` bytes (`76.406.151` bytes descomprimidos, `105` entradas OpenXML)
- **SHA-256:** `DBD0F67BCD28A4B5DB57CCD3C84C22D46C0C555D4F421C147B1E37D0D7998431`
- **Macros / ActiveX:** `HasVBA=True`, `HasActiveX=True` (**no ejecutados**; lectura 100% OpenXML streaming de solo lectura).
- **Verificación de versión vs copias en servidor:**
  - `C:\Users\ameli\Downloads\BASE CLIENTES 2026.xlsm` coincide en tamaño exacto (`9.871.538` bytes, modificado `2026-12-31 09:09:55`). No se calculó hash porque el archivo está abierto en Excel.
  - Las copias antiguas en `temporales/` (`clientes_*.xlsm`, `29-30/12/2026`) pesan `9.842.581` bytes con SHA-256 `75679A66ECEAC0961F34924047AC1C803C9E0E9B65E51C5B7DCD5DB1441D29C3` → **versión anterior distinta**.
  - **Conclusión:** el archivo auditado corresponde a la versión más reciente cargada por la usuaria.

## 2. Clasificación de las 22 hojas

| Hoja | Estado | Filas c/datos | Última fila | Clasificación | Papel real |
|---|---|---:|---:|---|---|
| `Inicio` | veryHidden | 3.973 | 3.974 | `ORIGEN_DE_DATOS` | 2.747 clientes válidos; cols J–M = credenciales (no expuestas). |
| `Venta` | veryHidden | 11.973 | 11.974 | `ORIGEN_DE_DATOS` | 11.971 ventas de datos (2.206 con saldo > `$0,01`). |
| `Pagos` | veryHidden | 7.749 | 8.395 | `ORIGEN_DE_DATOS` | 6.159 pagos válidos (`$298.469,90`); fila `8395` es totalizador (`$298.469,90`). |
| `Tramites` | veryHidden | 1.087 | 1.087 | `ORIGEN_DE_DATOS` | 778 trámites SRI/IESS comparables con `dbo.GTSEGUIMIENTOTRAMITES`. |
| `Notas` | veryHidden | 417 | 417 | `ORIGEN_DE_DATOS` | 348 registros de NC/resoluciones/liquidaciones; cols de cuenta bancaria/correo enmascaradas. |
| `Saldo` | veryHidden | 2.816 | 2.817 | `CONCILIACION` | Control consolidado por cliente (2.804 clientes, suma `$63.686,42`). |
| `Bolsa` | veryHidden | 31 | 31 | `FUENTE_AUXILIAR` | Negociaciones casa de valores (30 filas; `dbo.GTBolsaNegociacion` tiene 22 en CLOUD). |
| `Cobranza` | veryHidden | 3 | 3 | `CONCILIACION` | Plantilla dinámica de consulta por cliente. |
| `Lista` | veryHidden | 144 | 144 | `FUENTE_AUXILIAR` | Catálogos de formas de pago, servicios, líneas, canales. |
| `Numeros` | visible | 1 | 23 | `FUENTE_AUXILIAR` | Año fiscal de referencia (2026). |
| `Aux Vtas` | hidden | 32 | 47 | `FUENTE_AUXILIAR` | Auxiliar de % comisiones (contiene `#REF!`). |
| `Diario` | veryHidden | 11.766 | 15.447 | `HISTORICO` | Libro diario contable bancario histórico. |
| `Novedad` | veryHidden | 314 | 314 | `HISTORICO` | Bitácora histórica de novedades/descuentos. |
| `Comisiones`, `V&P`, `C.Individual`, `Estado_Cta`, `EEFF`, `B. Comp`, `Presup.Global`, `Reportes` | veryHidden | — | — | `REPORTE` | Reportes y saldos derivados; no son origen independiente. |
| `Legal` | hidden | 5 | 5 | `FUERA_DE_ALCANCE` | 4 casos judiciales del módulo Legal independiente. |

> **Nota sobre `Inicio`:** `DimensionDeclarada` es `A1:BB1048551` por formato residual de Excel, pero las filas reales con datos terminan en la fila `3.974`.
