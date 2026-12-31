# Informe Maestro — Auditoría Final de Migración Tributaria CRM NÚMEROS 2027 (CLOUD, Solo Lectura)

> **Alcance:** Exclusivamente auditoría, validación y documentación. **Cero** `INSERT`, `UPDATE`, `DELETE`, `TRUNCATE`, `ALTER`, migraciones, depuraciones ni cambios de código o `Web.config`. Credenciales (`J–M`) y datos sensibles nunca expuestos.

## 1. Estado de conexión a CLOUD
- **Estado:** `CORRECTO` — Conexión de **solo lectura** establecida usando la cadena existente en `Web.config` (sin exponer credenciales).
- **Servidor:** `190-204-178-68\SQLEXPRESS` | **Usuario:** `numericasoft`.

## 2. Confirmación de la base de datos auditada
- **Base de datos CLOUD:** `db_aab800_numerosacesores`.
- **Archivo fuente:** `BASE_CLIENTES_2026.xlsm` (`9.871.538` bytes, SHA-256 `DBD0F67BCD28A4B5DB57CCD3C84C22D46C0C555D4F421C147B1E37D0D7998431`).
- **Hallazgo de nombre/conteo (`REQUIERE VALIDACIÓN MANUAL`):** el archivo real **no** tiene una hoja llamada `Hoja1`; la hoja maestro se llama **`Inicio`** (`veryHidden`), encabezados fila `3`, datos desde fila `4`, columnas `A–BB` (54), y contiene **2.747** filas válidas (1 más que las 2.746 referenciadas en el requerimiento anterior).

## 3–7. Universo de clientes Excel vs CLOUD (`dbo.CLIENTES`)
| Métrica | Cantidad | Clasificación |
|---|---:|---|
| Total clientes válidos Excel (`Inicio`) | **2.747** | `CORRECTO` (`2.516` ACTIVO, `226` INACTIVO, **`4` `ACTVO`** typo, `1` vacío) |
| Total clientes CLOUD (`dbo.CLIENTES`) | **2.765** | `CORRECTO` (`2.441` A, `324` I, `2` sin ID) |
| Coincidencias exactas (ID + campos) | **2.555** | `CORRECTO` |
| Coincidencias con diferencias menores | **184** | `INCOMPLETO` / `REQUIERE HOMOLOGACIÓN` |
| Solo en Excel | **1** | `REQUIERE VALIDACIÓN MANUAL` |
| Identidad ambigua / sin ID / múltiple | **7** | `REQUIERE VALIDACIÓN MANUAL` |
| Exclusivos de CRM sin dependencias | **16** | `REQUIERE VALIDACIÓN MANUAL` (no eliminar automáticamente) |
| Exclusivos de CRM **protegidos** (c/deps) | **10** | `CORRECTO` (preservar obligatoriamente) |

> **Comparación vs revisión LOCAL anterior (`2.640` / `102` / `39`):** las cifras anteriores sobre LOCAL ya quedaron superadas por la auditoría directa sobre CLOUD (`2.555` exactos + `184` con diferencias = **`2.739` coincidencias** por ID, `1` solo Excel, `26` exclusivos CRM = `16 + 10`).

## 8. Matriz de correspondencia de las 54 columnas (`Inicio!A:BB`)

| # | Col | Encabezado Excel | No vacías | Destino SQL Server (`dbo.`) | Estado / Clasificación | Notas |
|---:|---|---|---:|---|---|---|
| 1 | A | `COD` | 2.747 | `CLIENTES.codigo` (ref. Excel; no sobrescribe PK `codCliente`) | `CORRECTO` | Preservar `codCliente` real. |
| 2 | B | `NOMBRE CLIENTE` | 2.747 | `CLIENTES.nombreRazonSocial` | `CORRECTO` | Directo. |
| 3 | C | `CATEGORIA` | 2.747 | `CLIENTES.categoriaComercial` | `CORRECTO` | Valores A/B/C/D. |
| 4 | D | `VENTA GLOBAL` | 2.747 | *(fórmula derivada)* | `SIN CORRESPONDENCIA` | No migrar; se recalcula desde ventas. |
| 5 | E | `PROMEDIO MENSUAL` | 2.747 | *(fórmula derivada)* | `SIN CORRESPONDENCIA` | No migrar. |
| 6 | F | `TARIFA DE GRUPO` | 250 | *(sin columna directa)* | `SIN CORRESPONDENCIA` | Indicador SI/NO. |
| 7 | G | `TIPO` | 2.746 | `CLIENTES.tipo_cliente` / `personaNatural` | `CORRECTO` | Requiere transformación (1/2, S/N). |
| 8 | H | `ESTADO` | 2.746 | `CLIENTES.estado` | `REQUIERE HOMOLOGACIÓN` | 4 filas con typo **`ACTVO`**, 1 vacía. |
| 9 | I | `CEDULA/ RUC` | 2.743 | `CLIENTES.numeroIdentificacion` / `tipoIdentificacion` | `CORRECTO` | 7 casos múltiples/sin ID válido. |
| 10 | J | `SRI` | 2.504 | `CLIENTEPASSWORD` *(sensible)* | `RIESGO CRÍTICO` | **Excluida de migración de auditoría; no expuesta.** |
| 11 | K | `IESS` | 165 | `CLIENTEPASSWORD` *(sensible)* | `RIESGO CRÍTICO` | **Excluida; no expuesta.** |
| 12 | L | `MUNICIPIO` | 203 | `CLIENTEPASSWORD` *(sensible)* | `RIESGO CRÍTICO` | **Excluida; no expuesta.** |
| 13 | M | `MINISTERIO TRABAJO` | 76 | `CLIENTEPASSWORD` *(sensible)* | `RIESGO CRÍTICO` | **Excluida; no expuesta.** |
| 14 | N | `OTROS` | 385 | *(sin destino)* | `SIN CORRESPONDENCIA` | Texto libre sensible; excluido. |
| 15 | O | `FECHA DECLARACION SRI` | 2.741 | `CLIENTES.fechaDeclaracionSRI` | `CORRECTO` | Directo (varchar 5). |
| 16 | P | `FECHA DECLARACION MUNICIPIO` | 2.740 | `CLIENTES.fechaDeclaracionMun` | `CORRECTO` | Directo (varchar 5). |
| 17 | Q | `GRUPO O EMPRESA` | 1.129 | `CLIENTES.grupo` | `CORRECTO` | Directo. |
| 18 | R | `REPRESENTANTE LEGAL /APODERADO` | 38 | `CLIENTES.representante` | `CORRECTO` | Directo (en algunos casos incluye cédula en texto). |
| 19 | S | `RELACIONADO CON` | 638 | `CLIENTES.contactoEmpresa` / *(sin FK)* | `INCOMPLETO` | Texto libre sin relación normalizada. |
| 20 | T | `DIRECCIÓN` | 2.629 | `CLIENTES.direccion` | `CORRECTO` | Directo (max 500). |
| 21 | U | `TELEFONO` | 2.577 | `CLIENTES.telefonoConvencional` | `CORRECTO` | Truncar/separar múltiples si > 50 chars. |
| 22 | V | `CORREO ELECTRONICO` | 2.402 | `CLIENTES.correo` | `CORRECTO` | Normalizar saltos de línea. |
| 23 | W | `ACTIVIDAD ECONOMICA PRINCIPAL` | 789 | `CLIENTES.actividadContribuyente` | `CORRECTO` | Directo. |
| 24 | X | `PERIODICIDAD DEL MANEJO` | 2.746 | `CLIENTES.periodicidad` / `GTCLIENTEPERIODSERV` | `REQUIERE HOMOLOGACIÓN` | Catálogo texto → `idPeriodicidad`. |
| 25 | Y | `NOMINA` | 16 | `GTCLIENTEPERIODSERV` / `CLIENTES.nomina` | `INCOMPLETO` | Solo 301 clientes tienen filas en `GTCLIENTEPERIODSERV`. |
| 26 | Z | `IVA MENSUAL` | 209 | `GTCLIENTEPERIODSERV` / `CLIENTES.DevolucionIva1` | `INCOMPLETO` | Homologar servicio/periodicidad. |
| 27 | AA | `IVA SEMESTRAL` | 185 | `GTCLIENTEPERIODSERV` / `CLIENTES.DevolucionIva2` | `INCOMPLETO` | Homologar servicio/periodicidad. |
| 28 | AB | `REPORTE DE INGRESOS` | 30 | `GTCLIENTEPERIODSERV` / `CLIENTES.reporteIngresosEgresos` | `INCOMPLETO` | Homologar. |
| 29 | AC | `MANEJO CONTABLE` | 22 | `GTCLIENTEPERIODSERV` / `CLIENTES.Contabilidad` | `INCOMPLETO` | Homologar. |
| 30 | AD | `PERIODICIDAD DEVOLUCIONES` | 253 | `GTCLIENTEPERIODSERV.idPeriodicidad` | `REQUIERE HOMOLOGACIÓN` | Verificar contra `GTIVAPERIODICIDAD`. |
| 31 | AE | `DISCAPACIDAD` | 30 | `CLIENTES.discapacidad` | `CORRECTO` | Marca SI/NO. |
| 32 | AF | `TERCERA EDAD` | 359 | `CLIENTES.terceraEdad` | `CORRECTO` | CLOUD tiene `350` con SI. |
| 33 | AG | `GRUPO 1-2` | 131 | `GTCLIENTEGRUPOTERCERAEDAD.Grupo` | `INCOMPLETO` | **Tabla SÍ existe en CLOUD** (`ClienteId`, `Grupo`, `FechaAsignacion`, `AsignadoPor`), pero solo tiene **3 registros** vs **131** en Excel (`126` grupo 2, `5` grupo 1). |
| 34 | AH | `NOMINA` (tarifa) | 18 | `CLIENTES.tarifaNomina` | `CORRECTO` | CLOUD tiene `484` no nulos. |
| 35 | AI | `IVA MENSUAL` (tarifa) | 349 | `CLIENTES.tarifaDevIva1` | `CORRECTO` | CLOUD tiene `646` no nulos. |
| 36 | AJ | `IVA SEMESTRAL` (tarifa) | 185 | `CLIENTES.tarifaDevIva2` | `CORRECTO` | CLOUD tiene `629` no nulos. |
| 37 | AK | `REPORTE DE INGRESOS` (tarifa) | 27 | `CLIENTES.tarifaReporte` | `CORRECTO` | CLOUD tiene `493` no nulos. |
| 38 | AL | `MANEJO CONTABLE` (tarifa) | 25 | `CLIENTES.tarifaConta` | `CORRECTO` | CLOUD tiene `486` no nulos. |
| 39 | AM | `OTRO` (tarifa) | 8 | **Sin destino** | `SIN CORRESPONDENCIA` | 8 casos no importables sin definir campo/servicio. |
| 40 | AN | `ESTADO` | 3 | *(duplicado parcial de H)* | `SIN CORRESPONDENCIA` | Solo 3 filas llenas; no sobrescribir `estado`. |
| 41 | AO | `CANAL DE VENTA` | 2.747 | `CLIENTES.canal` → `GTCANAL.idCanal` | `RIESGO CRÍTICO` | Faltan 5 de 6 canales históricos en `GTCANAL`. |
| 42 | AP | `FECHA INGRESO COMO CLIENTE` | 1.663 | `CLIENTES.fechaIngreso` | `CORRECTO` | Directo (fecha serial Excel). |
| 43 | AQ | `CAUSA DE INACTIVIDAD` | 40 | `CLIENTES.causaInactividad` (int) | `REQUIERE HOMOLOGACIÓN` | Texto libre → ID de catálogo. |
| 44 | AR | `GESTION DE DEVOLUCION IVA/ TEMPORALIDAD` | 3 | *(sin columna directa)* | `SIN CORRESPONDENCIA` | Solo 3 filas. |
| 45 | AS | `VENDEDOR` | 2.745 | `CLIENTES.vendedor` / `idVendedor` | `REQUIERE HOMOLOGACIÓN` | Texto → usuario vendedor. |
| 46 | AT | `REFERIDO` | 94 | `CLIENTES.referido` / `GTReferidoRelacion` | `INCOMPLETO` | CLOUD `CLIENTES.referido=0`, `GTReferidoRelacion=0`. |
| 47 | AU | `FECHA DE CADUCIDAD DE REFERIDO` | 1.284 | `CLIENTES.fechaCaducidadReferido` / `GTReferidoRelacion.FechaCaducidadRelacion` | `INCOMPLETO` | CLOUD tiene `0` registros poblados. |
| 48 | AV | `OBSERVACION GENERAL` | 359 | `CLIENTES.observaciones` | `CORRECTO` | Directo. |
| 49 | AW | `EJECUTIVO DE CUENTA` | 20 | `CLIENTES.idEjecutivoCuenta` | `REQUIERE HOMOLOGACIÓN` | Nombre → ID usuario. |
| 50 | AX | `ESTADO REFERIDO` | 2.520 | `GTReferidoRelacion.Estado` / `GTReferidoBeneficio.Estado` | `INCOMPLETO` | Valores mayoritarios `caducado`. |
| 51 | AY | `CATEGORIA CLIENTE` | 1 | *(sin destino claro)* | `SIN CORRESPONDENCIA` | Solo 1 fila (`Semestral`). |
| 52 | AZ | *(sin encabezado)* | 0 | *(vacía)* | `SIN CORRESPONDENCIA` | Columna sin uso. |
| 53 | BA | `MES INGRESO` | 2.747 | `CLIENTES.mesIngreso` | `INCOMPLETO` | `1.084` numéricos; resto valor relleno `0`. |
| 54 | BB | `AÑO INGRESO` | 2.747 | `CLIENTES.anioIngreso` | `INCOMPLETO` | Filas sin `AP` traen año ficticio `1900`. |

## 9. Campos sin destino confirmado
`D`, `E`, `F`, `N`, **`AM` (`OTRO`, 8 filas)**, `AN`, `AR`, `AY`, `AZ`.

## 10–13. Servicios recurrentes, tarifas y tercera edad
- **`dbo.GTCLIENTEPERIODSERV` (CLOUD):** `861` filas, `301` clientes distintos, `43` servicios distintos. **No posee columna de tarifa**; las 5 tarifas individuales residen en `dbo.CLIENTES` (`tarifaNomina`, `tarifaDevIva1`, `tarifaDevIva2`, `tarifaReporte`, `tarifaConta`).
- **Tercera edad (`AF–AG`):** `dbo.GTCLIENTEGRUPOTERCERAEDAD` **sí existe en CLOUD**, pero solo contiene **3 filas** (grupo 2: `4848`, `5160`, `5398`) frente a **131** filas en Excel (`126` grupo 2, `5` grupo 1) → `INCOMPLETO`.

## 14. Canales comerciales (`AO` vs `dbo.GTCANAL`)
- **`GTCANAL` en CLOUD (6 filas activas):** `2=REFERIDO`, `3=PAGINA WEB`, `4=REDES SOCIALES`, `5=MAIL`, `7=OTROS`, `8=MATRIZ`.
- **Excel (`AO`):** `MATRIZ` (`2.224`), `EL BOSQUE` (`482`), `GRAN PESCA` (`19`), `CCI` (`15`), `TLM` (`6`), `PLAN ORION` (`1`).
- **Estado (`RIESGO CRÍTICO`):** **5 canales históricos no existen en `GTCANAL`** (`EL BOSQUE`, `GRAN PESCA`, `CCI`, `TLM`, `PLAN ORION`). Además, en `dbo.CLIENTES.canal` hay `2.196` `NULL` y `171` con texto literal `'Seleccione Canal'`.

## 15. Referidos y beneficios (`AT–AY`)
- **Estructuras en CLOUD (todas existen y están vacías = `0` filas):**
  - `dbo.GTReferidoRelacion` (soporta `TipoReferente`, `ReferenteClienteId`, `ReferenteVendedorId`, `ReferenteExternoId`, `FechaIngresoRelacion`, `FechaCaducidadRelacion`, `Estado`).
  - `dbo.GTReferidoBeneficio` (soporta `PorcentajeAplicado`, `MontoGenerado`, `FechaVencimiento`, `SaldoDisponible`, `TipoReferente`).
  - `dbo.GTReferidoBeneficioConsumo` y `dbo.GTReferidoExterno`.
- **Conclusión (`INCOMPLETO`):** el esquema **sí** soporta la regla del **5%** exclusivo para clientes referidores y vigencia anual, pero **no** tiene datos migrados desde Excel (`AT`: 94 referentes, `AU`: 1.284 fechas caducidad). No asignar beneficios automáticamente.

## 16–18. Saldos, conservación histórica y exclusiones
- **Correspondencia:** `Saldo` (`CONCILIACION`, `$63.686,42`), `Venta` (`2.206` con saldo > `$0,01`), `Pagos` (`6.159` pagos, totalizador `8395` = `$298.469,90`), `Cobranza` (`CobranzaDocumento`: `14` activos, `1.766` inactivos; `CobranzaPago`: `49`).
- **Conservar:** `CLIENTES`, ventas/servicios con saldo pendiente > `$0,01`, sus pagos, `ABONOS` (`444`), `GTPAGOSERVICIOS` (`3`), servicios protegidos `60/61/68/69` (`93`), trámites protegidos (`13`), historial tributario y catálogos.
- **No migrar:** credenciales `J–M`, columna `N`, ventas/servicios cerrados con saldo ≤ `$0,01` (`8.285` en Excel), hojas derivadas/reportes y `Legal` (módulo independiente).

## 19–21. Riesgos, homologaciones y recomendaciones técnicas
- **`RIESGO CRÍTICO`:** `sec = 4392` no existe en CLOUD (bloquea `VerificarPostLote()` en `ReconstruccionSelectiva2027Service.cs`).
- **`RIESGO CRÍTICO`:** 5 canales históricos ausentes en `dbo.GTCANAL`.
- **`REQUIERE HOMOLOGACIÓN`:** 4 estados `ACTVO`, causas de inactividad (`AQ`), vendedores (`AS`), ejecutivos (`AW`), periodicidades (`X`/`AD`), y descripciones pendientes (`2026-457`, `2026-559`, duplicado `2026-553`).
- **Viabilidad técnica `.xlsm` sin macros/ActiveX:** **`CORRECTO`**. `adminUsers.CargaClientes.cs` ya procesa `.xlsm` en streaming OpenXML (`DocumentFormat.OpenXml` + `ZipFile`) sin ejecutar VBA ni ActiveX, con validación SHA-256 y anti-ZIP-bomb. Solo debe documentarse en UI que el selector `Tamaño de lote` aplica únicamente a `Inicio` (Paso 2).

## 22. Dictamen de preparación para migración 2027
**NO APTO PARA EJECUCIÓN INMEDIATA (`BLOQUEADO POR PRERREQUISITOS`).** CLOUD fue auditada exitosamente en modo solo lectura. Antes de autorizar la migración definitiva se requiere: (1) backup `COPY_ONLY` verificado en CLOUD, (2) definir canales históricos en `GTCANAL` (activos vs históricos), (3) ajustar validación `sec=4392` en `VerificarPostLote()`, (4) resolver homologación de `AM`, `ACTVO`, `2026-457`, `2026-559` y `2026-553`, y (5) decidir alcance de migración para `GTCLIENTEGRUPOTERCERAEDAD` (131 vs 3) y `GTReferidoRelacion` (0 en CLOUD).
