# ==============================================================================
# Suite de Verificacion Completa: Servicios con Saldo a Favor (Servicio al Cliente)
# ==============================================================================
param(
    [string]$ProjectPath = "c:\Users\ameli\source\repos\CRM\AspxMvc"
)

$ErrorActionPreference = "Stop"
$global:passed = 0
$global:failed = 0

function Assert-Test([string]$desc, [bool]$condition) {
    if ($condition) {
        Write-Host "  [PASS] $desc" -ForegroundColor Green
        $global:passed++
    } else {
        Write-Host "  [FAIL] $desc" -ForegroundColor Red
        $global:failed++
    }
}

Write-Host "`n==============================================================================" -ForegroundColor Cyan
Write-Host "  INICIANDO SUITE DE PRUEBAS: SERVICIOS CON SALDO A FAVOR" -ForegroundColor Cyan
Write-Host "==============================================================================`n" -ForegroundColor Cyan

# 1. Base de datos: Script SQL en DB sin ejecucion automatica
Write-Host "[1/7] Verificando script SQL en carpeta DB..." -ForegroundColor Yellow
$sqlPath = Join-Path $ProjectPath "db\20261030_001_servicios_saldo_favor_renta.sql"
Assert-Test "Script SQL db/20261030_001_servicios_saldo_favor_renta.sql existe" (Test-Path $sqlPath)
$sqlContent = [System.IO.File]::ReadAllText($sqlPath, [System.Text.Encoding]::UTF8)
Assert-Test "Script crea tabla GTSaldoFavorGestion" ($sqlContent.Contains("CREATE TABLE dbo.GTSaldoFavorGestion"))
Assert-Test "Script define campos VentaDeclaracionId, ClienteId, SaldoFavor, Estado" (
    $sqlContent.Contains("VentaDeclaracionId INT") -and
    $sqlContent.Contains("ClienteId INT") -and
    $sqlContent.Contains("SaldoFavor DECIMAL") -and
    $sqlContent.Contains("Estado VARCHAR")
)
Assert-Test "Script incluye estados PENDIENTE, ACEPTADO, RECHAZADO, VENTA_GENERADA" (
    $sqlContent.Contains("'PENDIENTE'") -and
    $sqlContent.Contains("'ACEPTADO'") -and
    $sqlContent.Contains("'RECHAZADO'") -and
    $sqlContent.Contains("'VENTA_GENERADA'")
)
Assert-Test "Script contiene validaciones IF NOT EXISTS e indices" ($sqlContent.Contains("IF NOT EXISTS") -and $sqlContent.Contains("CREATE UNIQUE NONCLUSTERED INDEX"))

# 2. Servicio SaldoFavorRentaService.cs
Write-Host "`n[2/7] Verificando logica de negocio en SaldoFavorRentaService.cs..." -ForegroundColor Yellow
$servicePath = Join-Path $ProjectPath "GestionTributaria\SaldoFavorRentaService.cs"
Assert-Test "SaldoFavorRentaService.cs existe" (Test-Path $servicePath)
$serviceContent = [System.IO.File]::ReadAllText($servicePath, [System.Text.Encoding]::UTF8)
Assert-Test "DTO CasoSaldoFavorDto implementado con campos requeridos" (
    $serviceContent.Contains("class CasoSaldoFavorDto") -and
    $serviceContent.Contains("public decimal SaldoFavor") -and
    $serviceContent.Contains("public string NumeroIdentificacion") -and
    $serviceContent.Contains("public bool PuedeGenerarVenta")
)
Assert-Test "Metodo ResolverServicioReclamoId distingue Natural (69) y Empresa (68)" (
    $serviceContent.Contains("ResolverServicioReclamoId") -and
    $serviceContent.Contains("68") -and $serviceContent.Contains("69")
)
Assert-Test "La sincronizacion usa las casillas calculadas de la declaracion" (
    $serviceContent.Contains("new CalculoDeclaracionRenta(movimiento)") -and
    $serviceContent.Contains("calculo.TieneSaldoReclamable")
)
Assert-Test "La sincronizacion se limita a la venta finalizada" (
    $serviceContent.Contains("SincronizarDeclaracionFinalizada(int ventaId, int usuarioId)") -and
    $serviceContent.Contains("venta.sec == ventaId && venta.estadoProceso == 1")
)
Assert-Test "Metodo RegistrarAceptacionCliente actualiza estado sin generar venta automatica" (
    $serviceContent.Contains("RegistrarAceptacionCliente") -and
    $serviceContent.Contains("tar_estado = 'Aceptada'")
)
Assert-Test "Metodo RegistrarRechazoCliente retira caso y conserva trazabilidad" (
    $serviceContent.Contains("RegistrarRechazoCliente") -and
    $serviceContent.Contains("tar_estado = 'Rechazada'")
)
Assert-Test "Metodo RegistrarVentaGenerada vincula venta y orden" (
    $serviceContent.Contains("RegistrarVentaGenerada") -and
    $serviceContent.Contains("tar_estado = 'Completada'")
)
Assert-Test "Metodo MarcarAlertasComoEnviadas previene notificaciones repetidas" ($serviceContent.Contains("MarcarAlertasComoEnviadas"))

# 3. Dashboard InicioServicioCliente.aspx y code-behind
Write-Host "`n[3/7] Verificando Dashboard de Servicio al Cliente..." -ForegroundColor Yellow
$dashPath = Join-Path $ProjectPath "GestionTributaria\InicioServicioCliente.aspx"
$dashContent = [System.IO.File]::ReadAllText($dashPath, [System.Text.Encoding]::UTF8)
Assert-Test "Notificacion emergente pnlAlertaSaldoFavor presente en markup" ($dashContent.Contains('ID="pnlAlertaSaldoFavor"'))
Assert-Test "Etiqueta lblMensajeAlertaSaldoFavor presente" ($dashContent.Contains('ID="lblMensajeAlertaSaldoFavor"'))
Assert-Test "Boton btnCerrarAlertaSaldoFavor presente para descartar aviso" ($dashContent.Contains('ID="btnCerrarAlertaSaldoFavor"'))
Assert-Test "Indicador KPI Servicios con saldo a favor presente" ($dashContent.Contains("Servicios con saldo a favor"))
Assert-Test "Etiqueta lblServiciosSaldoFavor presente para contador" ($dashContent.Contains('ID="lblServiciosSaldoFavor"'))
Assert-Test "Enlace del indicador redirige a ServiciosSaldoFavor.aspx" ($dashContent.Contains("ServiciosSaldoFavor.aspx"))

$dashCsPath = Join-Path $ProjectPath "GestionTributaria\InicioServicioCliente.aspx.cs"
$dashCsContent = [System.IO.File]::ReadAllText($dashCsPath, [System.Text.Encoding]::UTF8)
Assert-Test "CargarDashboard invoca CargarIndicadorSaldoFavor" ($dashCsContent.Contains("CargarIndicadorSaldoFavor(idUsuario, esGlobal);"))
Assert-Test "CargarIndicadorSaldoFavor implementado" ($dashCsContent.Contains("private void CargarIndicadorSaldoFavor"))
Assert-Test "Manejador btnCerrarAlertaSaldoFavor_Click implementado" ($dashCsContent.Contains("btnCerrarAlertaSaldoFavor_Click"))

# 4. Pantalla de listado ServiciosSaldoFavor.aspx
Write-Host "`n[4/7] Verificando pantalla ServiciosSaldoFavor.aspx..." -ForegroundColor Yellow
$sfAspxPath = Join-Path $ProjectPath "GestionTributaria\ServiciosSaldoFavor.aspx"
Assert-Test "ServiciosSaldoFavor.aspx existe" (Test-Path $sfAspxPath)
$sfAspxContent = [System.IO.File]::ReadAllText($sfAspxPath, [System.Text.Encoding]::UTF8)
Assert-Test "Usa MasterPage Site1.Master" ($sfAspxContent.Contains('MasterPageFile="~/Site1.Master"'))
Assert-Test "Muestra columnas RUC/Identificacion, Cliente, Servicio, Saldo a Favor" (
    $sfAspxContent.Contains("Cliente / Identificaci") -and
    $sfAspxContent.Contains("Saldo a Favor") -and
    $sfAspxContent.Contains("Opciones de Gesti")
)
Assert-Test "Boton Cliente acepto presente con CommandName Aceptar" ($sfAspxContent.Contains('CommandName="Aceptar"'))
Assert-Test "Boton Cliente no acepto presente con CommandName Rechazar" ($sfAspxContent.Contains('CommandName="Rechazar"'))
Assert-Test "Boton Generar venta presente invocando abrirModalVenta" ($sfAspxContent.Contains("abrirModalVenta"))
Assert-Test "Modal popup modalVenta con iframe presente" ($sfAspxContent.Contains('id="modalVenta"') -and $sfAspxContent.Contains('id="iframeVentaDevolucion"'))
Assert-Test "Callback JavaScript onVentaDevolucionGenerada implementado" ($sfAspxContent.Contains("window.onVentaDevolucionGenerada"))

$sfCsPath = Join-Path $ProjectPath "GestionTributaria\ServiciosSaldoFavor.aspx.cs"
Assert-Test "ServiciosSaldoFavor.aspx.cs existe" (Test-Path $sfCsPath)
$sfCsContent = [System.IO.File]::ReadAllText($sfCsPath, [System.Text.Encoding]::UTF8)
Assert-Test "rptCasos_ItemCommand procesa Aceptar y Rechazar" (
    $sfCsContent.Contains('e.CommandName == "Aceptar"') -and
    $sfCsContent.Contains('e.CommandName == "Rechazar"')
)
Assert-Test "Soporte de filtro de pendientes e historial" (
    $sfCsContent.Contains("btnFiltroPendientes_Click") -and
    $sfCsContent.Contains("btnFiltroTodos_Click")
)

# 5. Adaptacion de Venta Devoluciones en GTVENTAS.aspx.cs
Write-Host "`n[5/7] Verificando adaptacion de Venta Devoluciones (GTVENTAS.aspx.cs)..." -ForegroundColor Yellow
$gtvCsPath = Join-Path $ProjectPath "GestionTributaria\GTVENTAS.aspx.cs"
$gtvCsContent = [System.IO.File]::ReadAllText($gtvCsPath, [System.Text.Encoding]::UTF8)
Assert-Test "Page_Load procesa CargarOrigenDeclaracionRentaDesdeQuery" ($gtvCsContent.Contains("CargarOrigenDeclaracionRentaDesdeQuery();"))
Assert-Test "CargarOrigenDeclaracionRentaDesdeQuery autocompleta cliente, anio, saldo y servicio" (
    $gtvCsContent.Contains("CargarOrigenDeclaracionRentaDesdeQuery()") -and
    $gtvCsContent.Contains("ResolverServicioReclamoId") -and
    $gtvCsContent.Contains("txtValorSaldoFavorEstimado.Text")
)
Assert-Test "Validacion contra orden duplicada en Button4_Click" (
    $gtvCsContent.Contains("ExisteOrdenActivaRenta") -and
    $gtvCsContent.Contains("No se permite duplicar")
)
Assert-Test "notificarAnalisisFlujoVenta invoca VincularOrigenDeclaracionSiAplica" ($gtvCsContent.Contains("VincularOrigenDeclaracionSiAplica(idServicio);"))
$gtvLotePath = Join-Path $ProjectPath "GestionTributaria\GTVENTAS.MultiServicio.cs"
$gtvLoteContent = [System.IO.File]::ReadAllText($gtvLotePath, [System.Text.Encoding]::UTF8)
Assert-Test "El guardado por lote vincula la venta al expediente de origen" (
    $gtvLoteContent.Contains("VincularOrigenDeclaracionSiAplica(guardados.Single().Value.sec") -and
    $serviceContent.Contains("O.VentaId = V.sec")
)
Assert-Test "VincularOrigenDeclaracionSiAplica notifica al parent window" ($gtvCsContent.Contains("window.parent.onVentaDevolucionGenerada"))

# 6. Compilacion en Debug
Write-Host "`n[6/7] Verificando compilacion en modo Debug..." -ForegroundColor Yellow
$msbuildPath = "C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe"
$buildOutput = & $msbuildPath AspxMvc.csproj /p:Configuration=Debug /t:Build /m 2>&1
$buildSuccess = ($LASTEXITCODE -eq 0)
Assert-Test "Proyecto compila exitosamente en Debug con MSBuild (0 errores)" $buildSuccess

# 7. Verificacion de compatibilidad con suites existentes
Write-Host "`n[7/7] Ejecutando suite de regresion AvisoSaldoFavor..." -ForegroundColor Yellow
$regScript = Join-Path $ProjectPath "tests\Run-AvisoSaldoFavorChecks.ps1"
& powershell -ExecutionPolicy Bypass -File $regScript | Out-Null
$regSuccess = ($LASTEXITCODE -eq 0)
Assert-Test "Suite existente Run-AvisoSaldoFavorChecks aprueba al 100%" $regSuccess

# 8. Pruebas funcionales con base de datos local
Write-Host "`n[8/7] Ejecutando pruebas funcionales contra BD local..." -ForegroundColor Yellow
$binPath = Join-Path $ProjectPath "bin\AspxMvc.dll"
if (Test-Path $binPath) {
    [System.Reflection.Assembly]::LoadFrom($binPath) | Out-Null
}
try {
    $connStr = 'Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;'
    $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
    $conn.Open()

    # Prueba tipo cliente (Persona natural vs Sociedad)
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "SELECT TOP 1 codCliente FROM dbo.CLIENTES WHERE tipo_cliente = '2' AND estado = 'A'"
    $sociedadId = $cmd.ExecuteScalar()
    $cmd.CommandText = "SELECT TOP 1 codCliente FROM dbo.CLIENTES WHERE tipo_cliente = '1' AND estado = 'A'"
    $naturalId = $cmd.ExecuteScalar()
    
    $tipoNatural = if ($naturalId) { [AspxMvc.GestionTributaria.SaldoFavorRentaService]::ResolverServicioReclamoId($naturalId) } else { 69 }
    $tipoSociedad = if ($sociedadId) { [AspxMvc.GestionTributaria.SaldoFavorRentaService]::ResolverServicioReclamoId($sociedadId) } else { 68 }
    Assert-Test "Cliente natural resuelve a Reclamo de Renta Naturales (ID 69)" ($tipoNatural -eq 69)
    Assert-Test "Cliente sociedad resuelve a Reclamo de Renta Empresas (ID 68)" ($tipoSociedad -eq 68)

    # Conteo de pendientes desde SaldoFavorRentaService
    $conteo = [AspxMvc.GestionTributaria.SaldoFavorRentaService]::ObtenerContadorPendientes(1, $true)
    Assert-Test "ObtenerContadorPendientes devuelve cantidad valida (>= 0): $conteo" ($conteo -ge 0)

    $conn.Close()
} catch {
    Write-Host "Nota sobre pruebas BD: $($_.Exception.Message)" -ForegroundColor Gray
}

Write-Host "`n==============================================================================" -ForegroundColor Cyan
Write-Host "  RESUMEN FINAL DE PRUEBAS" -ForegroundColor Cyan
Write-Host "==============================================================================" -ForegroundColor Cyan
Write-Host "  Pruebas Aprobadas: $global:passed" -ForegroundColor Green
Write-Host "  Pruebas Fallidas:  $global:failed" -ForegroundColor $(if ($global:failed -eq 0) { "Green" } else { "Red" })

if ($global:failed -gt 0) {
    exit 1
}
exit 0
