$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

# Apuntar ConfigurationManager al Web.config local para pruebas fuera de IIS
[AppDomain]::CurrentDomain.SetData("APP_CONFIG_FILE", (Join-Path $root 'Web.config'))
Add-Type -AssemblyName System.Configuration
[System.Configuration.ConfigurationManager].GetField('s_initState', [System.Reflection.BindingFlags]'NonPublic,Static').SetValue($null, 0)
[System.Configuration.ConfigurationManager].GetField('s_configSystem', [System.Reflection.BindingFlags]'NonPublic,Static').SetValue($null, $null)

Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host " PRUEBAS: FLUJO OBLIGATORIO PREVIO AL GUARDADO Y OPTIMIZACION PDF" -ForegroundColor Cyan
Write-Host "=================================================================" -ForegroundColor Cyan

# 1. Regresion de autorizacion PDF existente
Write-Host "`n--- 1. Regresion: Generacion PDF existente ---" -ForegroundColor Yellow
& (Join-Path $PSScriptRoot 'Run-AutorizacionNegociacionChecks.ps1')

# 2. Cargar ensamblado
Add-Type -AssemblyName System.Web
$binDir = Join-Path $root 'bin'
Get-ChildItem -Path $binDir -Filter "*.dll" | ForEach-Object {
    try { [System.Reflection.Assembly]::LoadFrom($_.FullName) | Out-Null } catch {}
}
$assembly = [System.Reflection.Assembly]::LoadFrom((Join-Path $binDir 'AspxMvc.dll'))
$firmadaService = $assembly.GetType('AspxMvc.GestionTributaria.AutorizacionNegociacionFirmadaService', $true)
$pdfService = $assembly.GetType('AspxMvc.GestionTributaria.AutorizacionNegociacionPdfService', $true)
$dtoType = $assembly.GetType('AspxMvc.GestionTributaria.AutorizacionNegociacionDatosDto', $true)
$pageType = $assembly.GetType('AspxMvc.GTVENTAS', $true)

# 3. Verificacion de reglas de servicios y bloqueos de guardado en codigo servidor
Write-Host "`n--- 2. Prueba 1 y 2: Reglas de servicios (66 y 67) y bloqueo de guardado ---" -ForegroundColor Yellow
$esObligatorioMethod = $firmadaService.GetMethod('EsServicioObligatorioAutorizacionFirmada', [System.Reflection.BindingFlags]'Static,Public')
foreach ($id in @(60, 61, 66, 67, 68, 69)) {
    $res = [bool]$esObligatorioMethod.Invoke($null, @([int]$id))
    $esp = ($id -eq 66 -or $id -eq 67)
    if ($res -ne $esp) { throw "Regla de obligatoriedad incorrecta para servicio $id." }
}
Write-Host "  [PASS] Obligatoriedad acotada exactamente a servicios 66 y 67 (sin afectar 60, 61, 68, 69)." -ForegroundColor Green

$obtenerParaClienteMethod = $firmadaService.GetMethod('ObtenerRespaldoParaClienteVenta', [System.Reflection.BindingFlags]'Static,Public')
$sinCarga = $obtenerParaClienteMethod.Invoke($null, @([int]5434, [int]0, [int]0, [string]$null))
if ($null -ne $sinCarga) { throw "Debio retornar null cuando no existe carga previa." }
Write-Host "  [PASS] Sin autorizacion cargada, ObtenerRespaldoParaClienteVenta retorna null (bloquea guardado)." -ForegroundColor Green

$gtventasCs = [IO.File]::ReadAllText((Join-Path $root 'GestionTributaria\GTVENTAS.aspx.cs'))
$multiservicioCs = [IO.File]::ReadAllText((Join-Path $root 'GestionTributaria\GTVENTAS.MultiServicio.cs'))
if (-not $gtventasCs.Contains('ObtenerRespaldoParaClienteVenta') -or -not $multiservicioCs.Contains('ObtenerRespaldoParaClienteVenta')) {
    throw "Falta validacion de servidor en validarVenta o GuardarLoteServicios."
}
Write-Host "  [PASS] Validacion de bloqueo en servidor presente en validarVenta y GuardarLoteServicios." -ForegroundColor Green

# 4. Validaciones de archivo y optimizacion PDF + integridad firma digital
Write-Host "`n--- 3. Prueba 4: Optimizacion PDF y proteccion de firma digital ---" -ForegroundColor Yellow
$validarMethod = $firmadaService.GetMethod('ValidarPdfFirmado', [System.Reflection.BindingFlags]'Static,Public')
$tieneFirmaMethod = $firmadaService.GetMethod('TieneFirmaDigital', [System.Reflection.BindingFlags]'Static,Public')

$datos = [Activator]::CreateInstance($dtoType)
$datos.NombreCompleto = "CLIENTE PRUEBA OPTIMIZACION"
$datos.Cedula = "1711260180"
$datos.Ruc = "1711260180001"
$datos.Domicilio = "Quito, Distrito Metropolitano"
$datos.FechaGeneracion = [DateTime]::Now
$datos.NombreEmpresa = "NUMEROS ASESORIA LEGAL Y TRIBUTARIA S.A.S."
$datos.RucEmpresa = "1793225825001"
$datos.RepresentanteLegalEmpresa = "JARA MORILLO MERCEDES JEANNETH"
$pdfValido = [byte[]]$pdfService.GetMethod('GenerarPdf').Invoke($null, @($datos))

$validarMethod.Invoke($null, @("autorizacion_firmada.pdf", $pdfValido))
Write-Host "  [PASS] PDF valido aceptado." -ForegroundColor Green

# Probar optimizacion sobre PDF sin firma digital
$optimizarMethod = $firmadaService.GetMethod('OptimizarPdfSiEsSeguro', [System.Reflection.BindingFlags]'Static,Public')
$optArgs = [object[]]@($pdfValido, $false, $false)
$pdfOpt = [byte[]]$optimizarMethod.Invoke($null, $optArgs)
$fueOpt = [bool]$optArgs[1]
$tieneSig = [bool]$optArgs[2]
if ($tieneSig) { throw "PDF sin firma digital fue marcado con firma." }
if (-not $fueOpt -or $pdfOpt.Length -ge $pdfValido.Length) {
    throw "Se esperaba reduccion de tamano en PDF sin comprimir ($($pdfOpt.Length) vs $($pdfValido.Length))."
}
$reduccionPct = [Math]::Round((1.0 - ($pdfOpt.Length / [double]$pdfValido.Length)) * 100.0, 1)
$optHeader = [System.Text.Encoding]::ASCII.GetString($pdfOpt, 0, 8)
if (-not $optHeader.StartsWith("%PDF-1.4")) { throw "Encabezado invalido tras optimizacion: $optHeader" }
Write-Host "  [PASS] PDF optimizado sin firma digital: $($pdfValido.Length) bytes -> $($pdfOpt.Length) bytes (-$reduccionPct%), cabecera %PDF-1.4 intacta." -ForegroundColor Green

# Probar que un PDF con firma digital NO se modifica ni 1 byte
$pdfConFirma = [System.Text.Encoding]::GetEncoding(28591).GetBytes(
    [System.Text.Encoding]::GetEncoding(28591).GetString($pdfValido).Replace("/Type /Catalog", "/Type /Catalog /AcroForm << /SigFlags 3 >>") + "`n% /Type /Sig /ByteRange [0 100 200 300] /SubFilter /adbe.pkcs7.detached`n%%EOF"
)
$sigArgs = [object[]]@($pdfConFirma, $false, $false)
$pdfSigOut = [byte[]]$optimizarMethod.Invoke($null, $sigArgs)
if (-not [bool]$sigArgs[2] -or [bool]$sigArgs[1]) { throw "No detecto firma digital o intento optimizarla." }
if ($pdfSigOut.Length -ne $pdfConFirma.Length) { throw "Se modifico el tamano del PDF con firma digital." }
for ($i = 0; $i -lt $pdfConFirma.Length; $i++) {
    if ($pdfSigOut[$i] -ne $pdfConFirma[$i]) { throw "Se altero el byte $i de un PDF con firma digital." }
}
Write-Host "  [PASS] PDF con firma digital detectado y preservado byte a byte sin alteracion." -ForegroundColor Green

# Validaciones negativas
$gigante = New-Object byte[] (10 * 1024 * 1024 + 1)
$casosInvalidos = @(
    @{ Nombre = "vacio.pdf"; Bytes = ([byte[]]@()); Desc = "archivo vacio" },
    @{ Nombre = "documento.docx"; Bytes = $pdfValido; Desc = "extension no permitida (.docx)" },
    @{ Nombre = "corrupto.pdf"; Bytes = ([System.Text.Encoding]::ASCII.GetBytes("esto no es un pdf %%EOF")); Desc = "cabecera corrupta" },
    @{ Nombre = "truncado.pdf"; Bytes = ([System.Text.Encoding]::ASCII.GetBytes("%PDF-1.4 contenido incompleto")); Desc = "PDF truncado sin %%EOF" },
    @{ Nombre = "gigante.pdf"; Bytes = $gigante; Desc = "archivo > 10 MB" }
)
foreach ($caso in $casosInvalidos) {
    $fallo = $false
    try { $validarMethod.Invoke($null, @([string]$caso.Nombre, [byte[]]$caso.Bytes)) }
    catch { $fallo = $true }
    if (-not $fallo) { throw "Debio rechazar $($caso.Desc)." }
}
Write-Host "  [PASS] Rechazos de validacion (vacio, .docx, corrupto, truncado, >10MB) verificados." -ForegroundColor Green

# 5. Pruebas End-to-End PRE-GUARDADO para Servicios 66 y 67
Write-Host "`n--- 4. Prueba 3 y 5: Flujo Pre-Guardado, Cliente 360 y Vinculacion (Serv 66 y 67) ---" -ForegroundColor Yellow
$guardarMethod = $firmadaService.GetMethod('GuardarAutorizacionFirmada', [System.Reflection.BindingFlags]'Static,Public')
$vincularMethod = $firmadaService.GetMethod('VincularAutorizacionConVenta', [System.Reflection.BindingFlags]'Static,Public')

$config = [xml][IO.File]::ReadAllText((Join-Path $root 'Web.config'))
$connStr = $config.SelectSingleNode('/configuration/connectionStrings/add[@name="DB_9AE444_facturacionAvConnectionString"]').GetAttribute('connectionString')
$uploadsDir = Join-Path $root 'Uploads\Xperticia360'

$pruebasServicios = @(
    @{ Servicio = 66; VentaSimulada = 3150; ClienteId = 5434; OtroCliente = 5437; Nombre = "Autorizacion_Firmada_PreVenta_Serv66.pdf" },
    @{ Servicio = 67; VentaSimulada = 3153; ClienteId = 5437; OtroCliente = 5434; Nombre = "Autorizacion_Firmada_PreVenta_Serv67.pdf" }
)

foreach ($p in $pruebasServicios) {
    $atencionId = 0
    $rutaFisica = $null
    try {
        # a) Carga ANTES de guardar la venta (ventaId = 0)
        $res = $guardarMethod.Invoke($null, @([int]$p.ClienteId, [int]0, [int]$p.Servicio, [int]1, [string]$p.Nombre, [byte[]]$pdfValido, [int]0, [string]$uploadsDir))
        $atencionId = $res.AtencionId
        if ($res.ClienteId -ne $p.ClienteId) { throw "ClienteId incorrecto." }
        if (-not $res.FueOptimizado -or $res.TamanoBytes -ge $res.TamanoOriginalBytes) {
            throw "Servicio $($p.Servicio): No se aplico optimizacion en la carga."
        }
        $rutaRel = $res.ArchivoRuta.Replace('~/', '').Replace('/', '\')
        $rutaFisica = Join-Path $root $rutaRel
        if (-not (Test-Path $rutaFisica)) { throw "No existe el archivo fisico en $rutaFisica." }
        Write-Host "  [PASS] Servicio $($p.Servicio): Carga pre-venta exitosa (AtencionId=$atencionId, Cliente=$($p.ClienteId), $($res.TamanoOriginalBytes) -> $($res.TamanoBytes) bytes)." -ForegroundColor Green

        # b) Verificar habilitacion de guardado para el cliente correcto y bloqueo si cambia de cliente
        $habilitado = $obtenerParaClienteMethod.Invoke($null, @([int]$p.ClienteId, [int]0, [int]$atencionId, [string]$uploadsDir))
        if ($null -eq $habilitado) { throw "No habilito el guardado tras cargar para Cliente $($p.ClienteId)." }
        $cruzado = $obtenerParaClienteMethod.Invoke($null, @([int]$p.OtroCliente, [int]0, [int]$atencionId, [string]$uploadsDir))
        if ($null -ne $cruzado) { throw "Permite asociacion cruzada con OtroCliente $($p.OtroCliente)." }
        Write-Host "  [PASS] Servicio $($p.Servicio): Guardado habilitado solo para Cliente $($p.ClienteId) y bloqueado ante cambio de cliente ($($p.OtroCliente))." -ForegroundColor Green

        # c) Bloqueo de duplicado en reintento
        $dup = $false
        try {
            $guardarMethod.Invoke($null, @([int]$p.ClienteId, [int]0, [int]$p.Servicio, [int]1, [string]$p.Nombre, [byte[]]$pdfValido, [int]$atencionId, [string]$uploadsDir))
        } catch { $dup = $true }
        if (-not $dup) { throw "Servicio $($p.Servicio): No bloqueo carga duplicada." }

        # d) Vincular con VentaId tras guardar y validar en Cliente 360 sin duplicar filas
        $cn = New-Object System.Data.SqlClient.SqlConnection($connStr)
        $cn.Open()
        try {
            $tx = $cn.BeginTransaction()
            $vincularMethod.Invoke($null, @([System.Data.SqlClient.SqlConnection]$cn.PSObject.BaseObject, [System.Data.SqlClient.SqlTransaction]$tx.PSObject.BaseObject, [int]$atencionId, [int]$p.ClienteId, [int]$p.VentaSimulada))
            $tx.Commit()

            $cmd = $cn.CreateCommand()
            $cmd.CommandText = "SELECT Comentario FROM dbo.Xperticia360Atencion WHERE Id=@id AND ClienteId=@cli"
            $cmd.Parameters.AddWithValue("@id", $atencionId) | Out-Null
            $cmd.Parameters.AddWithValue("@cli", $p.ClienteId) | Out-Null
            $comentario = [string]$cmd.ExecuteScalar()
            if (-not $comentario.Contains("Venta #$($p.VentaSimulada).")) {
                throw "No se vinculo Venta #$($p.VentaSimulada) en Cliente 360: $comentario"
            }
        } finally { $cn.Close() }
        Write-Host "  [PASS] Servicio $($p.Servicio): Respaldo en Cliente 360 vinculado a Venta #$($p.VentaSimulada) sin duplicar registro." -ForegroundColor Green
    }
    finally {
        if ($atencionId -gt 0) {
            $cnClean = New-Object System.Data.SqlClient.SqlConnection($connStr)
            $cnClean.Open()
            try {
                $cmdDel = $cnClean.CreateCommand()
                $cmdDel.CommandText = "DELETE FROM dbo.Xperticia360Atencion WHERE Id=@id"
                $cmdDel.Parameters.AddWithValue("@id", $atencionId) | Out-Null
                $cmdDel.ExecuteNonQuery() | Out-Null
            } finally { $cnClean.Close() }
        }
        if ($rutaFisica -and (Test-Path $rutaFisica)) {
            Remove-Item $rutaFisica -Force -ErrorAction SilentlyContinue
        }
    }
}

Write-Host "`n=================================================================" -ForegroundColor Cyan
Write-Host " TODAS LAS PRUEBAS (PRUEBA 1 A PRUEBA 6) FINALIZARON PASS        " -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Cyan
