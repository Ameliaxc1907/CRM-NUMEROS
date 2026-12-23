$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $repo 'bin'

$loaded = @{}
$handler = [System.ResolveEventHandler]{
    param($s, $e)
    $simple = ($e.Name -split ',')[0].Trim()
    if ($loaded.ContainsKey($simple)) { return $loaded[$simple] }
    $p = Join-Path $bin ($simple + '.dll')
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
    $loaded[$simple] = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes((Join-Path $bin $dll)))
}

$pass = 0; $fail = 0
function Assert-True($cond, $msg) {
    if ($cond) { Write-Host "[PASS] $msg" -ForegroundColor Green; $script:pass++ }
    else { Write-Host "[FAIL] $msg" -ForegroundColor Red; $script:fail++ }
}

function New-RetencionXml([string]$sujetoId, [string]$fecha, [string]$aut, [string]$numDoc, [string]$codigoImp, [string]$base, [string]$pct, [string]$val) {
    return @"
<?xml version="1.0" encoding="UTF-8"?>
<autorizacion>
  <estado>AUTORIZADO</estado>
  <numeroAutorizacion>$aut</numeroAutorizacion>
  <comprobante><![CDATA[<?xml version="1.0" encoding="UTF-8"?>
  <comprobanteRetencion id="comprobante" version="1.0.0">
    <infoTributaria><ruc>1790011223001</ruc><estab>001</estab><ptoEmi>001</ptoEmi><secuencial>$numDoc</secuencial></infoTributaria>
    <infoCompRetencion>
      <fechaEmision>$fecha</fechaEmision>
      <identificacionSujetoRetenido>$sujetoId</identificacionSujetoRetenido>
    </infoCompRetencion>
    <impuestos>
      <impuesto>
        <codigo>$codigoImp</codigo>
        <codigoRetencion>312</codigoRetencion>
        <baseImponible>$base</baseImponible>
        <porcentajeRetener>$pct</porcentajeRetener>
        <valorRetenido>$val</valorRetenido>
      </impuesto>
      <impuesto>
        <codigo>2</codigo>
        <codigoRetencion>9</codigoRetencion>
        <baseImponible>100.00</baseImponible>
        <porcentajeRetener>30.00</porcentajeRetener>
        <valorRetenido>30.00</valorRetenido>
      </impuesto>
    </impuestos>
  </comprobanteRetencion>]]></comprobante>
</autorizacion>
"@
}

$tempRoot = Join-Path $env:TEMP ('ret69_qa_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null

try {
    $ced = '1752283042'
    $ruc = '1752283042001'
    $aut2025 = '1503202507179001122300120010010000001011234567811'
    $aut2026 = '2002202607179001122300120010010000002021234567812'
    $autIva  = '2102202507179001122300120010010000003031234567813'
    $autOtro = '2202202507179001122300120010010000004041234567814'

    # 1. Filtrado exclusivo <codigo>1</codigo> (Renta) y exclusion de IVA (<codigo>2</codigo>)
    $xml2025 = New-RetencionXml $ced '15/03/2025' $aut2025 '000000101' '1' '1000.00' '2.00' '20.00'
    $filas2025 = [AspxMvc.GestionTributaria.RentaDocumentosGeneracionService]::ExtraerRetencionesRentaDesdeXmlContenido($xml2025, $aut2025, $ruc, 2025)
    Assert-True ($filas2025.Count -eq 1 -and $filas2025[0].ValorRetenido -eq 20.00) "Extrae exclusivamente retencion Renta (<codigo>1</codigo>) y excluye IVA (<codigo>2</codigo>) aun con cedula vs RUC"

    # 2. Exclusivo IVA no genera lineas de Renta
    $xmlSoloIva = New-RetencionXml $ruc '21/02/2025' $autIva '000000303' '2' '500.00' '70.00' '350.00'
    $filasIva = [AspxMvc.GestionTributaria.RentaDocumentosGeneracionService]::ExtraerRetencionesRentaDesdeXmlContenido($xmlSoloIva, $autIva, $ced, 2025)
    Assert-True ($filasIva.Count -eq 0) "Excluye comprobantes que solo contienen retencion de IVA (<codigo>2</codigo>)"

    # 3. Rechaza XML de otro contribuyente
    $xmlOtro = New-RetencionXml '0912345678001' '22/02/2025' $autOtro '000000404' '1' '500.00' '2.00' '10.00'
    $filasOtro = [AspxMvc.GestionTributaria.RentaDocumentosGeneracionService]::ExtraerRetencionesRentaDesdeXmlContenido($xmlOtro, $autOtro, $ced, 2025)
    Assert-True ($filasOtro.Count -eq 0) "Rechaza comprobantes pertenecientes a otro contribuyente"

    # 4. Distribucion por ejercicio fiscal + deduplicacion en SriRecibidos/{ced} y SriRecibidos/{ruc}
    $dirCed = Join-Path $tempRoot ("App_Data\SriRecibidos\" + $ced)
    $dirRuc = Join-Path $tempRoot ("App_Data\SriRecibidos\" + $ruc)
    New-Item -ItemType Directory -Path $dirCed -Force | Out-Null
    New-Item -ItemType Directory -Path $dirRuc -Force | Out-Null

    [System.IO.File]::WriteAllText((Join-Path $dirCed "$aut2025.xml"), $xml2025)
    [System.IO.File]::WriteAllText((Join-Path $dirRuc "$aut2025.xml"), $xml2025) # Duplicado intencional en segunda carpeta
    $xml2026 = New-RetencionXml $ruc '20/02/2026' $aut2026 '000000202' '1' '2000.00' '1.75' '35.00'
    [System.IO.File]::WriteAllText((Join-Path $dirRuc "$aut2026.xml"), $xml2026)

    $est2025 = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ObtenerEstadoEjercicio(99169, 99169, 0, $ced, 2025, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $tempRoot)
    $est2026 = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ObtenerEstadoEjercicio(99169, 99169, 0, $ced, 2026, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $tempRoot)
    $est2024 = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ObtenerEstadoEjercicio(99169, 99169, 0, $ced, 2024, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $tempRoot)

    Assert-True ($est2025.CantidadComprobantes -eq 1 -and $est2025.TotalRetenciones -eq 20.00) "Ejercicio 2025 recupera 1 comprobante sin duplicar ($ 20.00)"
    Assert-True ($est2026.CantidadComprobantes -eq 1 -and $est2026.TotalRetenciones -eq 35.00) "Ejercicio 2026 recupera su propio comprobante ($ 35.00) sin mezclarse con 2025"
    Assert-True ($est2024.CantidadComprobantes -eq 0 -and (-not $est2024.PuedeConfirmar)) "Ejercicio sin comprobantes (2024) reporta 0 y PuedeConfirmar=false"

    # 5. Confirmacion por ejercicio + huella + Excel consolidado
    $ctx = New-Object AspxMvc.GestionTributaria.ContextoOrdenRentaFlujoDto
    $ctx.OrdenId = 99169; $ctx.VentaId = 99169; $ctx.ClienteId = 0; $ctx.ServicioId = 69; $ctx.Ruc = $ced; $ctx.RazonSocial = 'PRUEBA NATURAL'
    $conf25 = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ConfirmarRetencionesEjercicio($ctx, 2025, 54, 'Admin Admin', $tempRoot)
    $est2025Post = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ObtenerEstadoEjercicio(99169, 99169, 0, $ced, 2025, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $tempRoot)
    Assert-True ($conf25.TotalRetenciones -eq 20.00 -and $est2025Post.ConfirmacionVigente) "ConfirmarRetencionesEjercicio persiste huella y marca ConfirmacionVigente=true"

    $dictExcel = New-Object 'System.Collections.Generic.Dictionary[int, System.Collections.Generic.List[AspxMvc.GestionTributaria.ComprobanteRetencionRentaDto]]'
    $dictExcel.Add(2025, [AspxMvc.GestionTributaria.RentaDocumentosGeneracionService]::ObtenerRetencionesRentaPorEjercicio($ced, $tempRoot, 2025))
    $dictExcel.Add(2026, [AspxMvc.GestionTributaria.RentaDocumentosGeneracionService]::ObtenerRetencionesRentaPorEjercicio($ced, $tempRoot, 2026))
    $decl = New-Object 'System.Collections.Generic.Dictionary[int, Nullable[decimal]]'
    $decl.Add(2025, [Nullable[decimal]]20.00)
    $decl.Add(2026, [Nullable[decimal]]35.00)
    $tplSrc = Join-Path $repo 'baseFormato\3. Detalle comprobantes.xlsx'
    $tplDstDir = Join-Path $tempRoot 'baseFormato'
    New-Item -ItemType Directory -Path $tplDstDir -Force | Out-Null
    Copy-Item -Path $tplSrc -Destination (Join-Path $tplDstDir '3. Detalle comprobantes.xlsx') -Force

    $tGen = $loaded['AspxMvc'].GetType('AspxMvc.GestionTributaria.RentaDocumentosGeneracionService')
    $miExcel = $tGen.GetMethods([System.Reflection.BindingFlags]'Static, Public, NonPublic') |
        Where-Object { $_.Name -eq 'GenerarDetalleRetencionesOrdenExcelBytes' -and $_.GetParameters().Count -eq 6 } |
        Select-Object -First 1
    $argsExcel = New-Object 'object[]' 6
    $argsExcel[0] = 'PRUEBA NATURAL'
    $argsExcel[1] = [string]$ced
    $argsExcel[2] = $dictExcel.psobject.BaseObject
    $argsExcel[3] = $decl.psobject.BaseObject
    $argsExcel[4] = [string]$tempRoot
    $argsExcel[5] = $null
    $xlsxBytes = $miExcel.Invoke($null, $argsExcel)
    Assert-True ($xlsxBytes.Length -gt 1000 -and $xlsxBytes[0] -eq 0x50 -and $xlsxBytes[1] -eq 0x4B) "GenerarDetalleRetencionesOrdenExcelBytes genera XLSX valido con hojas por ejercicio"

    # 6. Manejo de error controlado con identificacion invalida en IniciarConsultaSri
    $ctxInv = New-Object AspxMvc.GestionTributaria.ContextoOrdenRentaFlujoDto
    $ctxInv.OrdenId = 99169; $ctxInv.ClienteId = 0; $ctxInv.ServicioId = 69; $ctxInv.Ruc = '123'; $ctxInv.Periodos.Add(2025) | Out-Null
    $errInv = $false
    try {
        [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::IniciarConsultaSri($ctxInv, $tempRoot)
    } catch { $errInv = $true }
    Assert-True $errInv "IniciarConsultaSri rechaza identificacion invalida con excepcion controlada"

    # 7. LimpiarRetencionesOrden limpia la orden (0 comprobantes en vista, incluyendo mixtos IVA) sin borrar cache SriRecibidos ni afectar IVA
    $autMix = '0101202507179001122300110010010000009991234567819'
    $xmlMixtoIva = New-RetencionXml $ced '13/04/2025' $autMix '000000304' '1' '400.00' '2.00' '8.00'
    [System.IO.File]::WriteAllText((Join-Path $dirCed "$autMix.xml"), $xmlMixtoIva)
    $impJsonDir = Join-Path $tempRoot "Documentos\OrdenesDevoluciones\99169\RETENCIONES"
    New-Item -ItemType Directory -Path $impJsonDir -Force | Out-Null
    [System.IO.File]::WriteAllText((Join-Path $impJsonDir "importadas_s69_2025.json"), "[]")

    $ctxLimp = New-Object AspxMvc.GestionTributaria.ContextoOrdenRentaFlujoDto
    $ctxLimp.OrdenId = 99169; $ctxLimp.VentaId = 99169; $ctxLimp.ClienteId = 0; $ctxLimp.ServicioId = 69; $ctxLimp.Ruc = $ced
    $ctxLimp.Periodos.Add(2025) | Out-Null
    $ctxLimp.Periodos.Add(2026) | Out-Null

    $resLimp = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::LimpiarRetencionesOrden($ctxLimp, $tempRoot)
    $est25Limp = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ObtenerEstadoEjercicio(99169, 99169, 0, $ced, 2025, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $tempRoot, 69)
    $est26Limp = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ObtenerEstadoEjercicio(99169, 99169, 0, $ced, 2026, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $tempRoot, 69)
    $existeMixto = Test-Path (Join-Path $dirCed "$autMix.xml")
    $existeImp = Test-Path (Join-Path $impJsonDir "importadas_s69_2025.json")
    Assert-True ($est25Limp.CantidadComprobantes -eq 0 -and $est26Limp.CantidadComprobantes -eq 0 -and $resLimp.ArchivosImportadosEliminados -eq 1 -and $resLimp.ConfirmacionesEliminadas -eq 1 -and $existeMixto -and (-not $existeImp)) "LimpiarRetencionesOrden deja 0 comprobantes en la orden (incluidos mixtos IVA) sin borrar XMLs compartidos"

    [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::RegistrarConsultaExtraccion(99169, 2025, $tempRoot)
    $est25Re = [AspxMvc.GestionTributaria.RentaRetencionesRevisionService]::ObtenerEstadoEjercicio(99169, 99169, 0, $ced, 2025, (New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'), $tempRoot, 69)
    Assert-True ($est25Re.CantidadComprobantes -eq 2) "Nueva consulta SRI (RegistrarConsultaExtraccion) reactiva carga de comprobantes tras limpieza"
}
finally {
    if (Test-Path $tempRoot) { Remove-Item -Path $tempRoot -Recurse -Force -ErrorAction SilentlyContinue }
}

Write-Host ""
Write-Host ("RESUMEN PRUEBAS RETENCIONES NATURALES (69): PASS={0}, FAIL={1}" -f $pass, $fail)
if ($fail -gt 0) { exit 1 }
