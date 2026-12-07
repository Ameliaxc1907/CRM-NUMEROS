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

# === 1. REGRESIÓN SERVICIO 68: CATÁLOGO SOCIEDADES F101 ===
$catSoc = [AspxMvc.GestionTributaria.RentaCasilleroCatalogo]::ObtenerCatalogo([AspxMvc.GestionTributaria.TipoContribuyenteRenta]::Sociedad, 2024)
Assert-True (@($catSoc | Where-Object { $_.Casillero -eq '828' }).Count -eq 0) '68 Regresion: F101 Sociedades NO contiene casillero 828 de PN'
Assert-True (@($catSoc | Where-Object { $_.Casillero -eq '850' -and $_.Descripcion -eq 'Total impuesto causado' }).Count -eq 1) '68 Regresion: F101 Sociedades conserva 850 Total impuesto causado'
Assert-True (@($catSoc | Where-Object { $_.Casillero -eq '870' }).Count -eq 1) '68 Regresion: F101 Sociedades conserva 870 Saldo a favor contribuyente'

# === 2. REGRESIÓN SERVICIO 68: EXTRACTOR CASILLEROS SOCIEDADES VS NATURALES ===
$extType = [AspxMvc.GestionTributaria.RentaDeclaracionPdfExtractorService]
$miExt = $extType.GetMethod('ExtraerCasilleros', [System.Reflection.BindingFlags]'NonPublic,Static')

$paginasF101 = New-Object 'System.Collections.Generic.List[string]'
$paginasF101.Add(@"
1021 - DECLARACIÓN DE IMPUESTO A LA RENTA SOCIEDADES
Saldo utilidad gravable 849 50,000.00
Total impuesto causado 850 12,500.00
(-) Retenciones en la fuente que le realizaron en el ejercicio fiscal 857 18,000.00
(-) Crédito tributario de años anteriores 861 1,500.00
Saldo a favor contribuyente 870 7,000.00
"@)
$resF101 = New-Object AspxMvc.GestionTributaria.ResultadoExtraccionDeclaracionRenta
$resF101.TipoFormulario = '101 / 1021 (Sociedades)'
$miExt.Invoke($null, [object[]]@($paginasF101.psobject.BaseObject, 2024, $resF101.psobject.BaseObject, [AspxMvc.GestionTributaria.TipoContribuyenteRenta]::Sociedad))
$c850 = $resF101.Casilleros | Where-Object { $_.Casillero -eq '850' } | Select-Object -First 1
$c857 = $resF101.Casilleros | Where-Object { $_.Casillero -eq '857' } | Select-Object -First 1
$c870 = $resF101.Casilleros | Where-Object { $_.Casillero -eq '870' } | Select-Object -First 1
Assert-True ($c850.ValorDeclarado -eq 12500) '68 Regresion Extractor: F101 casillero 850 = 12500.00'
Assert-True ($c857.ValorDeclarado -eq 18000) '68 Regresion Extractor: F101 casillero 857 = 18000.00'
Assert-True ($c870.ValorDeclarado -eq 7000) '68 Regresion Extractor: F101 casillero 870 = 7000.00'

$paginasF102A = New-Object 'System.Collections.Generic.List[string]'
$paginasF102A.Add(@"
FORMULARIO 102A - NO OBLIGADOS A LLEVAR CONTABILIDAD
Base imponible gravada 832 25,000.00
(-) Rebaja por gastos personales 828 966.26
Impuesto a la Renta causado 839 1,200.00
(-) Retenciones en la fuente que le realizaron en el ejercicio fiscal 845 1,500.00
(-) Retenciones en relación de dependencia 846 400.00
Saldo a favor del contribuyente 869 1,666.26
"@)
$resF102A = New-Object AspxMvc.GestionTributaria.ResultadoExtraccionDeclaracionRenta
$resF102A.TipoFormulario = '102A (Personas Naturales No Obligadas)'
$miExt.Invoke($null, [object[]]@($paginasF102A.psobject.BaseObject, 2024, $resF102A.psobject.BaseObject, [AspxMvc.GestionTributaria.TipoContribuyenteRenta]::PersonaNatural))
$c828 = $resF102A.Casilleros | Where-Object { $_.Casillero -eq '828' } | Select-Object -First 1
$c839 = $resF102A.Casilleros | Where-Object { $_.Casillero -eq '839' } | Select-Object -First 1
$c845 = $resF102A.Casilleros | Where-Object { $_.Casillero -eq '845' } | Select-Object -First 1
$c846 = $resF102A.Casilleros | Where-Object { $_.Casillero -eq '846' } | Select-Object -First 1
Assert-True ($c828.ValorDeclarado -eq 966.26) '69 Extractor: F102A casillero 828 = 966.26'
Assert-True ($c839.ValorDeclarado -eq 1200) '69 Extractor: F102A casillero 839 = 1200.00'
Assert-True ($c845.ValorDeclarado -eq 1500) '69 Extractor: F102A casillero 845 = 1500.00'
Assert-True ($c846.ValorDeclarado -eq 400) '69 Extractor: F102A casillero 846 = 400.00'

# === 3. REGRESIÓN SERVICIO 68: CÁLCULO RESUMEN SOCIEDADES Y VALIDACIÓN CONTABLE ===
function Add-Fila($m, $cas, $anio, $val) {
    $f = New-Object AspxMvc.GestionTributaria.FilaMatrizRentaDto
    $f.Casillero = $cas
    $c = New-Object AspxMvc.GestionTributaria.CeldaCasilleroPeriodoDto
    $c.AnioFiscal = $anio
    $c.ValorDeclarado = [decimal]$val
    $f.PorAnio.Add($anio, $c)
    $m.Filas.Add($f)
}

$mSoc = New-Object AspxMvc.GestionTributaria.MatrizAnalisisRentaDto
$mSoc.TipoContribuyente = [AspxMvc.GestionTributaria.TipoContribuyenteRenta]::Sociedad
$mSoc.ServicioId = 68
$mSoc.Periodos.Add(2024)
Add-Fila $mSoc '850' 2024 1000
Add-Fila $mSoc '857' 2024 1500
Add-Fila $mSoc '861' 2024 200
Add-Fila $mSoc '870' 2024 700

$miCalcRes = ([AspxMvc.GestionTributaria.AnalisisDocumentalRentaService]).GetMethod('CalcularResumenes', [System.Reflection.BindingFlags]'NonPublic,Static')
$miCalcRes.Invoke($null, [object[]]@($mSoc.psobject.BaseObject))
$rSoc = $mSoc.ResumenPorAnio[2024]
Assert-True ($rSoc.ImpuestoCausadoAjustado -eq 1000 -and $rSoc.RetencionesAjustado -eq 1500 -and $rSoc.CreditoAniosAntAjustado -eq 200 -and $rSoc.SaldoFavorCalculado -eq 700) '68 Regresion CalcularResumenes: Sociedades = 700.00 exacto'

$docsSoc = New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'
$dMay = New-Object AspxMvc.GestionTributaria.DocContableRentaDto; $dMay.AnioFiscal = 2024; $dMay.CodigoTipo = 'MAYOR_RETENCIONES_IR'; $dMay.EstadoRevision = 'VALIDADO'; $dMay.MontoSustentado = 1500
$dComp = New-Object AspxMvc.GestionTributaria.DocContableRentaDto; $dComp.AnioFiscal = 2024; $dComp.CodigoTipo = 'COMPROBANTES_RETENCION'; $dComp.EstadoRevision = 'VALIDADO'; $dComp.MontoSustentado = 1500
$dAnt = New-Object AspxMvc.GestionTributaria.DocContableRentaDto; $dAnt.AnioFiscal = 2024; $dAnt.CodigoTipo = 'MAYOR_CREDITO_ANT'; $dAnt.EstadoRevision = 'VALIDADO'; $dAnt.MontoSustentado = 200
$docsSoc.Add($dMay); $docsSoc.Add($dComp); $docsSoc.Add($dAnt)
$regsSoc = New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.RegistroContableRentaDto]'
$valsSoc = [AspxMvc.GestionTributaria.RentaEmpresasFlujoService]::CalcularValidacionesYResumen($mSoc, $docsSoc, $regsSoc)
Assert-True ($valsSoc[0].RetencionesSustentadas -eq 1500 -and $valsSoc[0].TotalCreditosSustentados -eq 1700 -and $valsSoc[0].SaldoFavorVerificado -eq 700) '68 Regresion RentaEmpresasFlujoService: validacion contable intacta (700.00)'

# === 4. REGRESIÓN SERVICIO 68: INFORME DIAGNÓSTICO WORD SOCIEDADES ===
$modelo68 = New-Object AspxMvc.GestionTributaria.InformeDiagnosticoModeloDto
$modelo68.ServicioId = 68
$modelo68.Servicio = 'RECLAMO DE RENTA EMPRESAS'
$modelo68.RazonSocial = 'EMPRESA PRUEBA S.A.'
$modelo68.Ruc = '1792594170001'
$modelo68.Matriz = $mSoc
$modelo68.FilasCuadro1.AddRange($mSoc.Filas)
$bytesWord68 = [AspxMvc.GestionTributaria.RentaInformeDiagnosticoWordService]::GenerarDocxBytes($modelo68)
Assert-True ($bytesWord68.Length -gt 5000 -and $bytesWord68[0] -eq 0x50 -and $bytesWord68[1] -eq 0x4B) '68 Regresion Informe Diagnostico Word Sociedades genera DOCX valido'

# === 5. VALIDACIÓN ADICIONAL SERVICIO 69: PAGO INDEBIDO + RIMPE + OBLIGADO ===
$mNatRimpe = New-Object AspxMvc.GestionTributaria.MatrizAnalisisRentaDto
$mNatRimpe.TipoContribuyente = [AspxMvc.GestionTributaria.TipoContribuyenteRenta]::PersonaNatural
$mNatRimpe.ServicioId = 69
$mNatRimpe.Periodos.Add(2024)
Add-Fila $mNatRimpe '839' 2024 0
Add-Fila $mNatRimpe '063' 2024 450
Add-Fila $mNatRimpe '845' 2024 900
Add-Fila $mNatRimpe '852' 2024 100
$miCalcRes.Invoke($null, [object[]]@($mNatRimpe.psobject.BaseObject))
$rNatRimpe = $mNatRimpe.ResumenPorAnio[2024]
Assert-True ($rNatRimpe.ImpuestoCausadoAjustado -eq 350 -and $rNatRimpe.SaldoFavorCalculado -eq 550) '69 CalcularResumenes RIMPE (063=450) - Exo (852=100) vs Ret (845=900) = 550.00'

$clasifIndeb = New-Object AspxMvc.GestionTributaria.ClasificacionContableNaturalDto
$clasifIndeb.ObligadoContabilidad = $true
$clasifIndeb.MotivoReclamo = 'PAGO_INDEBIDO'
$valsIndeb = [AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::CalcularValidacionesYResumen($mNatRimpe, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $clasifIndeb)
Assert-True ($valsIndeb[0].TipoSaldoResultado -eq 'PAGO_INDEBIDO' -and $valsIndeb[0].ValorPotencialReclamable -eq 550) '69 Pago Indebido + Obligado clasifica PAGO_INDEBIDO y alerta mayor contable'

Write-Host "`nRESUMEN AUDITORIA 68/69: PASS=$passed, FAIL=$failed"
if ($failed -gt 0) { exit 1 }
