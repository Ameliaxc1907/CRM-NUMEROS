# ApiTramites

Solución para consultar automáticamente estados de trámites en el portal público del SRI.

La solución mantiene separados dos componentes:

- `ApiTramites/`: proyecto Blazor existente.
- `ApiTramites.Worker.csproj`: ejecutable .NET 8 encargado de las consultas automáticas.

## Rama de desarrollo

`develop/sri-tramites-excel`

## Flujo actual

1. Lee el Excel real `data/Copia_Tramites.xlsx`.
2. Consulta los trámites SRI mediante Playwright/Chromium.
3. Normaliza estados comunes y trata `REVISION` como `PROVIDENCIA`/gestión manual.
4. Conserva `Hoja1` y escribe seguimiento en `Estados SRI`.
5. La consulta pública de documentos puede probarse de forma aislada antes de integrar credenciales del SRI.

## Preparación

Ejecutar desde la raíz del repositorio, donde existe `ApiTramites.Worker.csproj`:

```powershell
git checkout develop/sri-tramites-excel
git pull origin develop/sri-tramites-excel
dotnet restore .\ApiTramites.Worker.csproj
dotnet build .\ApiTramites.Worker.csproj
powershell.exe -ExecutionPolicy Bypass -File .\bin\Debug\net8.0\playwright.ps1 install chromium
```

## Consulta normal de trámites

```powershell
dotnet run --project .\ApiTramites.Worker.csproj
```

La configuración está en `appsettings.json`. Durante pruebas puede mantenerse `Headless=false`.

## Prueba pública de una providencia/documento

El SRI dispone de una consulta pública de documentos que recibe `Número Documento` y `Número Identificación` y expone una vista previa del documento.

Para probar una providencia conocida sin guardar datos sensibles en GitHub:

```powershell
$env:SRI_IDENTIFICACION_DOCUMENTO="RUC_O_CEDULA_DEL_CLIENTE"
dotnet run --project .\ApiTramites.Worker.csproj -- --probar-documento NUMERO_DE_PROVIDENCIA
```

Ejemplo:

```powershell
$env:SRI_IDENTIFICACION_DOCUMENTO="1790012345001"
dotnet run --project .\ApiTramites.Worker.csproj -- --probar-documento 917012024PREV0001168
```

Si la descarga es directa, el PDF se guarda en:

`bin/Debug/net8.0/data/Providencias/`

La identificación se toma únicamente de la variable de entorno de la sesión actual y no se registra en logs ni en el repositorio.

## Automatización diaria a las 09:10

La ejecución automática se registra en el Programador de tareas de Windows para correr todos los días a las 09:10. El instalador publica el lanzador junto al Worker y crea la tarea para la cuenta `SYSTEM`:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\CrmWorker\Install-ScheduledTask.ps1 -WebRoot "C:\ruta\del\sitio\publicado"
```

La ejecución programada no aplica filtros de cliente ni de página: procesa todos los registros activos y no finalizados de `GTSEGUIMIENTOTRAMITES` que tengan número de trámite. Los registros de ejecución se guardan en `App_Data\CrmWorkerLogs` dentro del sitio publicado.

## Siguiente fase

Una vez estable con Excel, se sustituirá la fuente temporal por SQL Server del CRM. Los PDFs de providencias se podrán almacenar fuera de la base y registrar en SQL su ruta/metadata para mostrar un icono de PDF directamente en el CRM.
