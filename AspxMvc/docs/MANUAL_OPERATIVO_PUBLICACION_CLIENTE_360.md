# Manual operativo de actualización y entrega — Cliente 360

## 1. Requisitos previos y advertencia de despliegue
- Este documento prepara la entrega reproducible del módulo **Cliente 360** (Fases 01–20).
- **El despliegue a un entorno productivo o QA no se ejecuta automáticamente** y requiere autorización explícita del responsable del entorno.
- Realizar respaldo completo de la base de datos destino antes de aplicar scripts.

## 2. Orden oficial de scripts SQL (`db/`)
Todos los scripts son idempotentes y deben ejecutarse en SSMS en el siguiente orden:

| Orden | Script principal | Verificación | Reversión segura (si está vacío) |
|---|---|---|---|
| 1 | `20261116_001_cliente360_interacciones.sql` | `20261116_002_cliente360_interacciones_verificar.sql` | `20261116_003_cliente360_interacciones_revertir_vacio.sql` |
| 2 | `20261116_004_cliente360_auditoria.sql` | `20261116_005_cliente360_auditoria_verificar.sql` | `20261116_006_cliente360_auditoria_revertir_vacio.sql` |
| 3 | `20261116_007_cliente360_interaccion_documentos.sql` | `20261116_008_cliente360_interaccion_documentos_verificar.sql` | `20261116_009_cliente360_interaccion_documentos_revertir_vacio.sql` |
| 4 | `20261116_010_cliente360_interaccion_tareas.sql` | `20261116_011_cliente360_interaccion_tareas_verificar.sql` | `20261116_012_cliente360_interaccion_tareas_revertir_vacio.sql` |
| 5 | `20261116_013_cliente360_tarea_cambios.sql` | `20261116_014_cliente360_tarea_cambios_verificar.sql` | `20261116_015_cliente360_tarea_cambios_revertir_vacio.sql` |
| 6 | `20261116_016_cliente360_preferencias.sql` | `20261116_017_cliente360_preferencias_verificar.sql` | `20261116_018_cliente360_preferencias_revertir_vacio.sql` |
| 7 | `20261116_019_cliente360_alertas_manuales.sql` | `20261116_020_cliente360_alertas_manuales_verificar.sql` | `20261116_021_cliente360_alertas_manuales_revertir_vacio.sql` |
| 8 | `20261116_022_cliente360_etiquetas.sql` | `20261116_023_cliente360_etiquetas_verificar.sql` | `20261116_024_cliente360_etiquetas_revertir_vacio.sql` |
| 9 | `20261116_025_cliente360_notas_enriquecidas.sql` | `20261116_026_cliente360_notas_enriquecidas_verificar.sql` | `20261116_027_cliente360_notas_enriquecidas_revertir_vacio.sql` |

*(Nota: si `dbo.ServicioClienteInteracciones` no posee la columna `EstadoGeneral` en algún entorno antiguo, verificar/agregar `EstadoGeneral VARCHAR(50) NULL`).*

## 3. Compilación y verificación automatizada
1. Compilar solución con validación de vistas ASPX:
   ```powershell
   & "C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe" AspxMvc.csproj /t:Build /p:Configuration=Release /p:MvcBuildViews=true /v:minimal
   ```
2. Ejecutar pruebas automatizadas sobre LocalDB aislado (`tests/Run-Cliente360Fase09Checks.ps1` .. `Run-Cliente360Fase20PilotoChecks.ps1`).

## 4. Contratos conservados y límites conocidos
- **Aislamiento comercial:** visualizar comunicaciones CRM o de Servicio al Cliente en Cliente 360 es de solo lectura; no altera etapas ni dispara envíos.
- **Búsqueda:** busca sobre metadatos, títulos, acuerdos, contenido en texto plano (`Comentario`) y nombres de archivos vinculados; no indexa texto interno de PDFs/Word adjuntos.
- **Límites de notas enriquecidas:** 2.000 caracteres de texto plano y 12.000 caracteres de HTML saneado (rechazo explícito sin truncamiento silencioso).
- **Seguridad en exportación:** los valores que inician con `=`, `+`, `-`, `@`, tab o CR se neutralizan con `'` en Excel.
