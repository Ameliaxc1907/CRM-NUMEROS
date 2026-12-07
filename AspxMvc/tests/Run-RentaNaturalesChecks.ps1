$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$binDir = Join-Path $raiz 'bin'

$loaded = @{}
$handler = [System.ResolveEventHandler]{
    param($sender, $args)
    $simple = ($args.Name -split ',')[0].Trim()
    if ($loaded.ContainsKey($simple)) { return $loaded[$simple] }
    $p = Join-Path $binDir ($simple + '.dll')
    if (Test-Path $p) {
        $asm = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($p))
        $loaded[$simple] = $asm
        return $asm
    }
    return $null
}
[System.AppDomain]::CurrentDomain.add_AssemblyResolve($handler)
foreach ($dll in @('DocumentFormat.OpenXml.dll', 'EPPlus.dll', 'Newtonsoft.Json.dll', 'AspxMvc.dll')) {
    $simple = [System.IO.Path]::GetFileNameWithoutExtension($dll)
    $loaded[$simple] = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes((Join-Path $binDir $dll)))
}

$passed = 0
$failed = 0
function Assert-True($cond, $msg) {
    if ($cond) {
        Write-Host "[PASS] $msg" -ForegroundColor Green
        $script:passed++
    } else {
        Write-Host "[FAIL] $msg" -ForegroundColor Red
        $script:failed++
    }
}

# 1. Catálogo de Casilleros Personas Naturales vs Sociedades
$catNat2024 = [AspxMvc.GestionTributaria.RentaCasilleroCatalogo]::ObtenerCatalogo([AspxMvc.GestionTributaria.TipoContribuyenteRenta]::PersonaNatural, 2024)
$catNat2020 = [AspxMvc.GestionTributaria.RentaCasilleroCatalogo]::ObtenerCatalogo([AspxMvc.GestionTributaria.TipoContribuyenteRenta]::PersonaNatural, 2020)
$catSoc2024 = [AspxMvc.GestionTributaria.RentaCasilleroCatalogo]::ObtenerCatalogo([AspxMvc.GestionTributaria.TipoContribuyenteRenta]::Sociedad, 2024)

Assert-True (@($catNat2024 | Where-Object { $_.Casillero -eq '828' }).Count -eq 1) 'Catalogo PN 2024 incluye casillero 828 (Rebaja gastos personales)'
Assert-True (@($catNat2024 | Where-Object { $_.Casillero -eq '063' }).Count -eq 1) 'Catalogo PN 2024 incluye casillero 063 (RIMPE)'
Assert-True (@($catNat2024 | Where-Object { $_.Casillero -eq '839' }).Count -eq 1) 'Catalogo PN 2024 incluye casillero 839 (Impuesto causado)'
Assert-True (@($catNat2024 | Where-Object { $_.Casillero -eq '845' }).Count -eq 1) 'Catalogo PN 2024 incluye casillero 845 (Retenciones fuente)'
Assert-True (@($catNat2024 | Where-Object { $_.Casillero -eq '846' }).Count -eq 1) 'Catalogo PN 2024 incluye casillero 846 (Retenciones RDEP)'
Assert-True (@($catNat2024 | Where-Object { $_.Casillero -eq '870' }).Count -eq 0) 'Catalogo PN 2024 NO incluye casillero 870 exclusivo de Sociedades'
Assert-True (@($catSoc2024 | Where-Object { $_.Casillero -eq '870' }).Count -eq 1) 'Regresion: Catalogo Sociedades 2024 conserva casillero 870'
Assert-True (@($catNat2020 | Where-Object { $_.Casillero -eq '844' }).Count -eq 1) 'Catalogo PN 2020 conserva casillero editable 844'

# 2. Clasificación Contable RALRTI Art. 37
$cNoOblig = New-Object AspxMvc.GestionTributaria.ClasificacionContableNaturalDto
$cNoOblig.CapitalPropio = 50000
$cNoOblig.IngresosBrutosAnuales = 120000
$cNoOblig.CostosGastosAnuales = 80000
[AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::EvaluarObligatoriedadRLRTI($cNoOblig)
Assert-True (-not $cNoOblig.SugeridoObligadoRLRTI) 'RALRTI Art.37: No supera umbrales -> No obligado'

$cObligCap = New-Object AspxMvc.GestionTributaria.ClasificacionContableNaturalDto
$cObligCap.CapitalPropio = 185000
[AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::EvaluarObligatoriedadRLRTI($cObligCap)
Assert-True $cObligCap.SugeridoObligadoRLRTI 'RALRTI Art.37: Capital > 180,000 -> Obligado'

$cObligIng = New-Object AspxMvc.GestionTributaria.ClasificacionContableNaturalDto
$cObligIng.IngresosBrutosAnuales = 310000
[AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::EvaluarObligatoriedadRLRTI($cObligIng)
Assert-True $cObligIng.SugeridoObligadoRLRTI 'RALRTI Art.37: Ingresos > 300,000 -> Obligado'

$cObligGas = New-Object AspxMvc.GestionTributaria.ClasificacionContableNaturalDto
$cObligGas.CostosGastosAnuales = 250000
[AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::EvaluarObligatoriedadRLRTI($cObligGas)
Assert-True $cObligGas.SugeridoObligadoRLRTI 'RALRTI Art.37: Costos/Gastos > 240,000 -> Obligado'

# 3. Catálogo Documental Dinámico (No Obligado vs Obligado)
$docsNoOblig = [AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::ObtenerCatalogoTributario($false)
$docsOblig = [AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::ObtenerCatalogoTributario($true)
Assert-True (($docsNoOblig | Where-Object { $_.Codigo -eq 'MAYOR_RETENCIONES_IR' }).Count -eq 0) 'No Obligado NO solicita Libro Mayor de retenciones'
Assert-True (($docsNoOblig | Where-Object { $_.Codigo -eq 'ESTADO_SITUACION' }).Count -eq 0) 'No Obligado NO solicita Estado de Situacion Financiera'
Assert-True (($docsOblig | Where-Object { $_.Codigo -eq 'MAYOR_RETENCIONES_IR' }).Count -eq 1) 'Obligado SI habilita Libro Mayor de retenciones'
Assert-True (($docsOblig | Where-Object { $_.Codigo -eq 'ESTADO_SITUACION' }).Count -eq 1) 'Obligado SI habilita Estado de Situacion Financiera'

# 4. Cálculo Tributario: Rebaja GP (828) + Retenciones (845+846) + RIMPE (063) + Sin Saldo
$matriz = New-Object AspxMvc.GestionTributaria.MatrizAnalisisRentaDto
$matriz.TipoContribuyente = [AspxMvc.GestionTributaria.TipoContribuyenteRenta]::PersonaNatural
$matriz.Periodos.Add(2024)

function Add-Fila($m, $cas, $anio, $val) {
    $f = New-Object AspxMvc.GestionTributaria.FilaMatrizRentaDto
    $f.Casillero = $cas
    $c = New-Object AspxMvc.GestionTributaria.CeldaCasilleroPeriodoDto
    $c.AnioFiscal = $anio
    $c.ValorDeclarado = [decimal]$val
    $f.PorAnio.Add($anio, $c)
    $m.Filas.Add($f)
}

# Caso A: IR causado 100, Rebaja GP 300 -> IR neto = 0 (NO -200!). Retenciones 845=120, 846=80 -> Saldo a favor = 200
Add-Fila $matriz '839' 2024 100
Add-Fila $matriz '828' 2024 300
Add-Fila $matriz '845' 2024 120
Add-Fila $matriz '846' 2024 80
$docsList = New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'
$clasif = New-Object AspxMvc.GestionTributaria.ClasificacionContableNaturalDto
$clasif.ObligadoContabilidad = $false
$clasif.MotivoReclamo = 'PAGO_EXCESO'
$vals = [AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::CalcularValidacionesYResumen($matriz, $docsList, $clasif)
Assert-True ($vals[0].ImpuestoCausadoNeto -eq 0) 'Rebaja GP (828) reduce IR causado hasta 0 sin generar valor negativo'
Assert-True ($vals[0].ValorPotencialReclamable -eq 200) 'Saldo reclamable = 200 (120+80), no 400'
Assert-True ($vals[0].TipoSaldoResultado -eq 'PAGO_EXCESO') 'Tipo resultado clasificado como PAGO_EXCESO'

# Caso B: Sin saldo reclamable (IR causado 500, retenciones 300 -> 0 reclamable)
$matrizSinSaldo = New-Object AspxMvc.GestionTributaria.MatrizAnalisisRentaDto
$matrizSinSaldo.TipoContribuyente = [AspxMvc.GestionTributaria.TipoContribuyenteRenta]::PersonaNatural
$matrizSinSaldo.Periodos.Add(2024)
Add-Fila $matrizSinSaldo '839' 2024 500
Add-Fila $matrizSinSaldo '845' 2024 300
$valsB = [AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::CalcularValidacionesYResumen($matrizSinSaldo, $docsList, $clasif)
Assert-True ($valsB[0].ValorPotencialReclamable -eq 0) 'Sin saldo a favor -> ValorPotencialReclamable = 0'
Assert-True ($valsB[0].TipoSaldoResultado -eq 'SIN_SALDO_RECLAMABLE') 'Sin saldo a favor -> SIN_SALDO_RECLAMABLE'

# 5. Generación real de Word y Excel para Personas Naturales
$datosCert = New-Object AspxMvc.GestionTributaria.DatosCertificadoRentaDto
$datosCert.RazonSocial = 'JUAN PEREZ GOMEZ'
$datosCert.Ruc = '1710499623001'
$datosCert.Ciudad = 'Quito'
$bytesCert = [AspxMvc.GestionTributaria.RentaNaturalesDocumentosService]::GenerarCertificadoDocumentacionWordBytes($datosCert)
Assert-True ($bytesCert.Length -gt 1000 -and $bytesCert[0] -eq 0x50 -and $bytesCert[1] -eq 0x4B) 'Certificado Word PN generado como DOCX valido'

$contribExp = New-Object AspxMvc.GestionTributaria.DatosContribuyenteExpedienteDto
$contribExp.RazonSocial = 'JUAN PEREZ GOMEZ'
$contribExp.Ruc = '1710499623001'
$contribExp.Ciudad = 'Quito'
$anexos = New-Object 'System.Collections.Generic.List[string]'
$anexos.Add('Declaracion F102A 2024')
$bytesSol = [AspxMvc.GestionTributaria.RentaNaturalesDocumentosService]::GenerarSolicitudDevolucionWordBytes(
    $contribExp, $clasif, $vals[0], 2024, 200, '1710499623', 'juan@correo.ec', 'Av. Amazonas', $anexos)
Assert-True ($bytesSol.Length -gt 1500 -and $bytesSol[0] -eq 0x50 -and $bytesSol[1] -eq 0x4B) 'Solicitud Devolucion Word PN generada como DOCX valido'

$bytesCarta = [AspxMvc.GestionTributaria.RentaNaturalesDocumentosService]::GenerarCartaCdWordBytes($contribExp, '1710499623')
Assert-True ($bytesCarta.Length -gt 1000 -and $bytesCarta[0] -eq 0x50 -and $bytesCarta[1] -eq 0x4B) 'Carta CD Word PN generada como DOCX valido'

$itemsMd5 = New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.ItemIntegridadExpedienteDto]'
$it1 = New-Object AspxMvc.GestionTributaria.ItemIntegridadExpedienteDto
$it1.NombreDocumento = 'Declaracion F102A'
$it1.AnioFiscal = 2024
$it1.NombreArchivoSri = 'Declaracion F102A 2024.pdf'
$it1.TamanoBytes = 12345
$it1.Md5Calculado = 'd41d8cd98f00b204e9800998ecf8427e'
$it1.EstadoIntegridad = 'VALIDADO'
$it1.IncluibleEnPaquete = $true
$itemsMd5.Add($it1)
$bytesExcel = [AspxMvc.GestionTributaria.RentaNaturalesDocumentosService]::GenerarListadoMd5ExcelBytes($contribExp, $itemsMd5)
Assert-True ($bytesExcel.Length -gt 1500 -and $bytesExcel[0] -eq 0x50 -and $bytesExcel[1] -eq 0x4B) 'Listado MD5 Excel PN generado como XLSX valido'

$nombreLimpio = [AspxMvc.GestionTributaria.RentaNaturalesDocumentosService]::FormatearNombreSri('ESCRITO_INICIAL_RENTA', 2024, 'doc.docx')
Assert-True (-not $nombreLimpio.Contains('_')) "Nombre archivo SRI sin guiones bajos: $nombreLimpio"

Write-Host "`nRESUMEN PRUEBAS PERSONAS NATURALES: PASS=$passed, FAIL=$failed"
if ($failed -gt 0) { exit 1 }
