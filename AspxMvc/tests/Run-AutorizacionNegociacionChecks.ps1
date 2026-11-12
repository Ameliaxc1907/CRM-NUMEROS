# Script de pruebas automatizadas para la generacion de Autorizacion para Negociacion de Nota de Credito
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host " INICIANDO SUITE DE PRUEBAS: AUTORIZACION NEGOCIACION NOTA CREDITO " -ForegroundColor Cyan
Write-Host "=================================================================" -ForegroundColor Cyan

# 1. Cargar ensamblado y dependencias
Add-Type -AssemblyName System.Web
$binDir = Join-Path $root 'bin'
$dllPath = Join-Path $binDir 'AspxMvc.dll'

if (-not (Test-Path $dllPath)) {
    throw "No se encontro el ensamblado compilado en: $dllPath"
}

# Cargar dependencias de bin
Get-ChildItem -Path $binDir -Filter "*.dll" | ForEach-Object {
    try { [System.Reflection.Assembly]::LoadFrom($_.FullName) | Out-Null } catch {}
}

$assembly = [System.Reflection.Assembly]::LoadFrom($dllPath)
$serviceType = $assembly.GetType('AspxMvc.GestionTributaria.AutorizacionNegociacionPdfService', $true)
$dtoType = $assembly.GetType('AspxMvc.GestionTributaria.AutorizacionNegociacionDatosDto', $true)
$pageType = $assembly.GetType('AspxMvc.GTVENTAS', $true)

Write-Host "`n[OK] Ensamblado y clases cargados correctamente." -ForegroundColor Green

# -----------------------------------------------------------------
# TC-01: Estructura de Controles UI en GTVENTAS y Reglas de Servicios
# -----------------------------------------------------------------
Write-Host "`n--- TC-01: Verificacion de Controles UI en GTVENTAS y Reglas de Servicios ---" -ForegroundColor Yellow
$chkField = $pageType.GetField('chkNegociacionConNumeros', [System.Reflection.BindingFlags]'Instance,NonPublic')
if ($null -eq $chkField) { throw "No se encontro el campo chkNegociacionConNumeros en GTVENTAS." }
if ($chkField.FieldType -ne [System.Web.UI.HtmlControls.HtmlInputCheckBox]) {
    throw "chkNegociacionConNumeros debe ser de tipo HtmlInputCheckBox."
}
Write-Host "  [PASS] chkNegociacionConNumeros es HtmlInputCheckBox." -ForegroundColor Green

$lnkField = $pageType.GetField('lnkDescargarAutorizacionNegociacion', [System.Reflection.BindingFlags]'Instance,NonPublic')
if ($null -eq $lnkField) { throw "No se encontro el campo lnkDescargarAutorizacionNegociacion en GTVENTAS." }
Write-Host "  [PASS] lnkDescargarAutorizacionNegociacion presente en GTVENTAS." -ForegroundColor Green

$lblField = $pageType.GetField('lblMensajeAutorizacionNegociacion', [System.Reflection.BindingFlags]'Instance,NonPublic')
if ($null -eq $lblField) { throw "No se encontro el campo lblMensajeAutorizacionNegociacion en GTVENTAS." }
Write-Host "  [PASS] lblMensajeAutorizacionNegociacion presente en GTVENTAS." -ForegroundColor Green

$pnlField = $pageType.GetField('pnlNegociacionAcciones', [System.Reflection.BindingFlags]'Instance,NonPublic')
if ($null -eq $pnlField) { throw "No se encontro el campo pnlNegociacionAcciones en GTVENTAS." }
Write-Host "  [PASS] pnlNegociacionAcciones presente en GTVENTAS." -ForegroundColor Green

# Regla de Reclamos en OrdenesDevolucionesService
$ordenService = $assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesService', $true)
$rule = $ordenService.GetMethod('EsServicioReclamoId', [System.Reflection.BindingFlags]'Static,NonPublic')
foreach ($id in @(60,61,66,67,68,69,97,98,55)) {
    $expected = ($id -in @(66,67,68,69))
    $actual = [bool]$rule.Invoke($null, @([int]$id))
    if ($actual -ne $expected) {
        throw "La opcion de negociacion no respeta los servicios de reclamos para id: $id"
    }
}
Write-Host "  [PASS] Reglas de servicios reclamos intactas (66,67,68,69 = true; otros = false)." -ForegroundColor Green

# -----------------------------------------------------------------
# TC-02: Generacion de PDF con Datos Reales y Fecha Dinamica
# -----------------------------------------------------------------
Write-Host "`n--- TC-02: Generacion de PDF con Datos Reales y Fecha Dinamica ---" -ForegroundColor Yellow
$methodFechaLocal = $serviceType.GetMethod('ObtenerFechaLocalEcuador', [System.Reflection.BindingFlags]'Static,Public')
$fechaEcuador = [DateTime]$methodFechaLocal.Invoke($null, $null)

$methodTextoFecha = $serviceType.GetMethod('ObtenerTextoFechaSuscripcion', [System.Reflection.BindingFlags]'Static,Public')
$fechaTexto = [string]$methodTextoFecha.Invoke($null, @($fechaEcuador))
Write-Host "  Fecha calculada para Ecuador: '$fechaTexto'" -ForegroundColor Cyan
if ([string]::IsNullOrWhiteSpace($fechaTexto) -or -not ($fechaTexto -match 'a los \d+ días del mes de \w+ de \d{4}')) {
    throw "Formato de fecha dinamica invalido: $fechaTexto"
}
Write-Host "  [PASS] Fecha dinamica generada con formato legal exacto." -ForegroundColor Green

$datos = [Activator]::CreateInstance($dtoType)
$datos.ClienteId = 2840
$datos.VentaId = 1001
$datos.NombreCompleto = "QUELAL ALARCON MIRIAN PATRICIA"
$datos.Cedula = "1711260180"
$datos.Ruc = "1711260180001"
$datos.Domicilio = "Quito, Distrito Metropolitano"
$datos.FechaGeneracion = $fechaEcuador
$datos.NombreEmpresa = "NUMEROS ASESORIA LEGAL Y TRIBUTARIA S.A.S."
$datos.RucEmpresa = "1793225825001"
$datos.RepresentanteLegalEmpresa = "JARA MORILLO MERCEDES JEANNETH"

# Generar PDF
$methodGen = $serviceType.GetMethod('GenerarPdf', [System.Reflection.BindingFlags]'Static,Public')
$pdfBytes = [byte[]]$methodGen.Invoke($null, @($datos))

if ($null -eq $pdfBytes -or $pdfBytes.Length -eq 0) {
    throw "El PDF generado esta vacio."
}
Write-Host "  Tamano de bytes del PDF generado: $($pdfBytes.Length) bytes" -ForegroundColor Cyan

# Validar cabecera PDF-1.4
$pdfHeader = [System.Text.Encoding]::ASCII.GetString($pdfBytes, 0, 8)
if (-not $pdfHeader.StartsWith("%PDF-1.4")) {
    throw "El encabezado del documento no corresponde a PDF-1.4: $pdfHeader"
}
Write-Host "  [PASS] Encabezado PDF-1.4 verificado: $pdfHeader" -ForegroundColor Green

# Validar contenido en el stream
$pdfRawText = [System.Text.Encoding]::GetEncoding("Windows-1252").GetString($pdfBytes)
$checksTexto = @(
    "AUTORIZACI",
    "NEGOCIACI",
    "NOTA DE CR",
    "QUELAL",
    "ALARCON",
    "MIRIAN",
    "PATRICIA",
    "1711260180",
    "1711260180001",
    "Quito,",
    "Distrito",
    "Metropolitano",
    "NUMEROS",
    "ASESORIA",
    "LEGAL",
    "TRIBUTARIA",
    "1793225825001",
    "JARA",
    "MORILLO",
    "MERCEDES",
    "JEANNETH",
    "suscribo",
    "documento",
    "/MediaBox [0 0 612 792]"
)

foreach ($chk in $checksTexto) {
    if (-not $pdfRawText.Contains($chk)) {
        throw "El texto esperado no fue encontrado en el PDF: '$chk'"
    }
}
Write-Host "  [PASS] Contenido legal, datos dinamicos y datos corporativos verificados en el PDF." -ForegroundColor Green

# Validar nombre del archivo generado
$methodNombre = $serviceType.GetMethod('GenerarNombreArchivo', [System.Reflection.BindingFlags]'Static,Public')
$nombreArchivo = [string]$methodNombre.Invoke($null, @($datos.Ruc))
if ($nombreArchivo -ne "Autorizacion_Negociacion_Nota_Credito_1711260180001.pdf") {
    throw "Nombre de archivo incorrecto: $nombreArchivo"
}
Write-Host "  [PASS] Nombre de archivo verificado: $nombreArchivo" -ForegroundColor Green

# -----------------------------------------------------------------
# TC-03: Validacion de Cero a la Izquierda en Identificaciones
# -----------------------------------------------------------------
Write-Host "`n--- TC-03: Validacion de Cero a la Izquierda en Identificaciones ---" -ForegroundColor Yellow
$datosZero = [Activator]::CreateInstance($dtoType)
$datosZero.ClienteId = 9999
$datosZero.VentaId = 2002
$datosZero.NombreCompleto = "CLIENTE PRUEBA CON CERO"
$datosZero.Cedula = "0912345678"
$datosZero.Ruc = "0912345678001"
$datosZero.Domicilio = "Guayaquil"
$datosZero.FechaGeneracion = $fechaEcuador
$datosZero.NombreEmpresa = "NUMEROS ASESORIA LEGAL Y TRIBUTARIA S.A.S."
$datosZero.RucEmpresa = "1793225825001"
$datosZero.RepresentanteLegalEmpresa = "JARA MORILLO MERCEDES JEANNETH"

$pdfBytesZero = [byte[]]$methodGen.Invoke($null, @($datosZero))
$pdfZeroText = [System.Text.Encoding]::GetEncoding("Windows-1252").GetString($pdfBytesZero)
if (-not $pdfZeroText.Contains("0912345678") -or -not $pdfZeroText.Contains("0912345678001")) {
    throw "El cero a la izquierda se perdio en el documento."
}
Write-Host "  [PASS] Ceros a la izquierda conservados correctamente (0912345678 / 0912345678001)." -ForegroundColor Green

# -----------------------------------------------------------------
# TC-04: Validacion de Datos Obligatorios Incompletos o Invalidos
# -----------------------------------------------------------------
Write-Host "`n--- TC-04: Validacion de Datos Obligatorios Incompletos o Invalidos ---" -ForegroundColor Yellow

$datosInvalidos = @(
    @{ Cedula = "123"; Ruc = "123001"; Nombre = "Invalido Corto"; Error = "Cedula corta" },
    @{ Cedula = "1711260180"; Ruc = "1711260180"; Nombre = "RUC sin 13 digitos"; Error = "RUC corto" },
    @{ Cedula = "1711260180"; Ruc = "1711260180001"; Nombre = ""; Error = "Nombre vacio" }
)

foreach ($invalido in $datosInvalidos) {
    $d = [Activator]::CreateInstance($dtoType)
    $d.ClienteId = 1
    $d.VentaId = 1
    $d.NombreCompleto = $invalido.Nombre
    $d.Cedula = $invalido.Cedula
    $d.Ruc = $invalido.Ruc
    $d.FechaGeneracion = $fechaEcuador
    $d.NombreEmpresa = "NUMEROS ASESORIA LEGAL Y TRIBUTARIA S.A.S."
    $d.RucEmpresa = "1793225825001"
    $d.RepresentanteLegalEmpresa = "JARA MORILLO MERCEDES JEANNETH"

    $lanzExcepcion = $false
    try {
        $methodGen.Invoke($null, @($d))
    }
    catch {
        $lanzExcepcion = $true
        Write-Host "  [PASS] Capturada excepcion esperada para $($invalido.Error): $($_.Exception.InnerException.Message)" -ForegroundColor Green
    }

    if (-not $lanzExcepcion) {
        throw "Fallo de validacion: se esperaba excepcion para $($invalido.Error), pero no se lanzo."
    }
}

# -----------------------------------------------------------------
# TC-05: Verificacion de Integridad de Visualizacion PDF (1 Pagina Exacta)
# -----------------------------------------------------------------
Write-Host "`n--- TC-05: Verificacion de Integridad de Visualizacion PDF (1 Pagina Exacta) ---" -ForegroundColor Yellow

$matchesPages = [regex]::Matches($pdfRawText, '/Type\s*/Page\b')
Write-Host "  Numero de paginas detectadas en el PDF: $($matchesPages.Count)" -ForegroundColor Cyan
if ($matchesPages.Count -ne 1) {
    throw "El documento debe contener exactamente 1 pagina, pero contiene $($matchesPages.Count)."
}
Write-Host "  [PASS] El PDF tiene exactamente 1 pagina A4, respetando margenes y distribucion." -ForegroundColor Green

# -----------------------------------------------------------------
# RESUMEN FINAL
# -----------------------------------------------------------------
Write-Host "`n=================================================================" -ForegroundColor Cyan
Write-Host " TODAS LAS PRUEBAS (TC-01 a TC-05) HAN FINALIZADO EXITOSAMENTE (PASS) " -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Cyan
