$ErrorActionPreference = "Stop"

$repo = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $repo "bin"

$loaded = @{}
$handler = [System.ResolveEventHandler]{
    param($s, $e)
    $simple = ($e.Name -split ',')[0].Trim()
    if ($loaded.ContainsKey($simple)) { return $loaded[$simple] }
    $p = Join-Path $bin ($simple + ".dll")
    if (Test-Path $p) {
        $asm = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($p))
        $loaded[$simple] = $asm
        return $asm
    }
    return $null
}
[System.AppDomain]::CurrentDomain.add_AssemblyResolve($handler)
foreach ($dll in @("UglyToad.PdfPig.Core.dll", "UglyToad.PdfPig.Tokens.dll", "UglyToad.PdfPig.Fonts.dll", "UglyToad.PdfPig.dll", "DocumentFormat.OpenXml.dll", "EPPlus.dll", "Newtonsoft.Json.dll", "AspxMvc.dll")) {
    $simple = [System.IO.Path]::GetFileNameWithoutExtension($dll)
    $loaded[$simple] = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes((Join-Path $bin $dll)))
}

$script:pass = 0
$script:fail = 0

function Assert-True($cond, $msg) {
    if ($cond) {
        Write-Host "[PASS] $msg" -ForegroundColor Green
        $script:pass++
    } else {
        Write-Host "[FAIL] $msg" -ForegroundColor Red
        $script:fail++
    }
}

function New-TextPdf([string[]]$lines) {
    $builder = New-Object UglyToad.PdfPig.Writer.PdfDocumentBuilder
    $page = $builder.AddPage([UglyToad.PdfPig.Content.PageSize]::A4)
    $font = $builder.AddStandard14Font([UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font]::Helvetica)
    $y = 780.0
    foreach ($line in $lines) {
        $page.AddText($line, 10, (New-Object UglyToad.PdfPig.Core.PdfPoint(40, $y)), $font) | Out-Null
        $y -= 16.0
    }
    return $builder.Build()
}

$tempRoot = Join-Path $env:TEMP ("f107_qa_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null

try {
    $ordenId = 99069
    $origen = [AspxMvc.GestionTributaria.AnalisisDocumentalRentaService]::OrigenOrden

    # 1. Sin relacion de dependencia
    [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarIndicadorDependencia($origen, $ordenId, 2025, $false, $tempRoot)
    $conc0 = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerConciliacionEjercicio($origen, $ordenId, 2025, 0.0, $tempRoot)
    Assert-True (-not $conc0.TieneRelacionDependencia -and $conc0.Alertas.Count -eq 0) "Sin relacion de dependencia ni casillero 846 -> sin alertas ni bloqueo"

    # 2. Un empleador (2025) con PDF sintetico
    $pdfEmp1 = New-TextPdf @(
        "FORMULARIO 107 - COMPROBANTE DE RETENCIONES EN LA FUENTE",
        "EJERCICIO FISCAL: 2025",
        "105 RUC DEL EMPLEADOR: 1790011223001",
        "106 RAZON SOCIAL O APELLIDOS Y NOMBRES: EMPRESA ALPHA S.A.",
        "201 CEDULA O PASAPORTE DEL TRABAJADOR: 1752283042",
        "202 APELLIDOS Y NOMBRES: VERGARA CHICA AMELIA CAROLINA",
        "301 SUELDOS Y SALARIOS: 18500.00",
        "351 APORTE PERSONAL IESS: 1748.25",
        "403 IMPUESTO A LA RENTA CAUSADO: 380.00",
        "407 VALOR DEL IMPUESTO RETENIDO Y ASUMIDO: 400.00"
    )
    $item1 = [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
        $origen, $ordenId, 2025,
        [AspxMvc.GestionTributaria.RentaFormulario107Service]::TipoFormulario107,
        "f107_alpha_2025.pdf", $pdfEmp1, "1752283042", $null, $null, $null, $false,
        1, "QA Tester", $tempRoot, $null)
    Assert-True ($item1.RucEmpleador -eq "1790011223001") "F107 extrae RUC empleador (1790011223001)"
    Assert-True ($item1.RetencionesEfectuadas -eq 400.00) "F107 extrae retenciones efectuadas (400.00)"
    Assert-True ($item1.IngresosGravados -eq 18500.00 -and $item1.AportePersonalIess -eq 1748.25 -and $item1.ImpuestoCausado -eq 380.00) "F107 extrae ingresos, IESS e IR causado"

    # 3. Segundo empleador en el mismo ejercicio 2025
    $pdfEmp2 = New-TextPdf @(
        "FORMULARIO 107 - COMPROBANTE DE RETENCIONES EN LA FUENTE",
        "EJERCICIO FISCAL: 2025",
        "105 RUC: 0998877665001",
        "106 RAZON SOCIAL: CONSULTORA BETA CIA. LTDA.",
        "201 CEDULA: 1752283042",
        "301 SUELDOS Y SALARIOS: 6000.00",
        "351 APORTE PERSONAL IESS: 567.00",
        "403 IMPUESTO A LA RENTA CAUSADO: 120.00",
        "407 VALOR DEL IMPUESTO RETENIDO: 250.00"
    )
    $item2 = [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
        $origen, $ordenId, 2025,
        [AspxMvc.GestionTributaria.RentaFormulario107Service]::TipoFormulario107,
        "f107_beta_2025.pdf", $pdfEmp2, "1752283042", $null, $null, $null, $false,
        1, "QA Tester", $tempRoot, $null)
    $conc2 = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerConciliacionEjercicio($origen, $ordenId, 2025, 650.00, $tempRoot)
    Assert-True ($conc2.CantidadFormularios107 -eq 2 -and $conc2.TotalRetenciones107 -eq 650.00) "Multiples empleadores en 2025 consolidan TotalRetenciones107 = 650.00"
    Assert-True ($conc2.Alertas.Count -eq 0) "Conciliacion exacta contra casillero 846 (650.00) sin alertas"

    # 4. Diferencia contra casillero 846 genera alerta pero no modifica saldo ni suma 846+F107
    $concDif = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerConciliacionEjercicio($origen, $ordenId, 2025, 500.00, $tempRoot)
    Assert-True ($concDif.Alertas.Count -gt 0 -and $concDif.Diferencia846 -eq -150.00) "Diferencia F107 (650) vs casillero 846 (500) genera alerta (-150.00)"

    # 5. Rechazo por anio incorrecto
    $errAnio = $false
    try {
        $pdf2024 = New-TextPdf @(
            "FORMULARIO 107",
            "EJERCICIO FISCAL: 2024",
            "105 RUC: 1790011223001",
            "201 CEDULA: 1752283042",
            "407 RETENCION: 100.00"
        )
        [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
            $origen, $ordenId, 2025,
            [AspxMvc.GestionTributaria.RentaFormulario107Service]::TipoFormulario107,
            "f107_2024.pdf", $pdf2024, "1752283042", $null, $null, $null, $false,
            1, "QA Tester", $tempRoot, $null) | Out-Null
    } catch { $errAnio = $true }
    Assert-True $errAnio "Rechaza F107 cuyo ejercicio fiscal (2024) no coincide con el seleccionado (2025)"

    # 6. Rechazo por contribuyente distinto
    $errContrib = $false
    try {
        $pdfOtro = New-TextPdf @(
            "FORMULARIO 107",
            "EJERCICIO FISCAL: 2025",
            "105 RUC: 1790011223001",
            "201 CEDULA: 0912345678",
            "407 RETENCION: 100.00"
        )
        [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
            $origen, $ordenId, 2025,
            [AspxMvc.GestionTributaria.RentaFormulario107Service]::TipoFormulario107,
            "f107_otro.pdf", $pdfOtro, "1752283042", $null, $null, $null, $false,
            1, "QA Tester", $tempRoot, $null) | Out-Null
    } catch { $errContrib = $true }
    Assert-True $errContrib "Rechaza F107 perteneciente a otro contribuyente (0912345678 vs 1752283042)"

    # 7. Rechazo duplicado sin reemplazar y reemplazo versionado
    $errDup = $false
    try {
        [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
            $origen, $ordenId, 2025,
            [AspxMvc.GestionTributaria.RentaFormulario107Service]::TipoFormulario107,
            "f107_alpha_dup.pdf", $pdfEmp1, "1752283042", $null, $null, $null, $false,
            1, "QA Tester", $tempRoot, $null) | Out-Null
    } catch { $errDup = $true }
    Assert-True $errDup "Rechaza F107 duplicado del mismo empleador si no se marca reemplazo"

    $pdfEmp1v2 = New-TextPdf @(
        "FORMULARIO 107 - COMPROBANTE DE RETENCIONES EN LA FUENTE (V2)",
        "EJERCICIO FISCAL: 2025",
        "105 RUC DEL EMPLEADOR: 1790011223001",
        "106 RAZON SOCIAL O APELLIDOS Y NOMBRES: EMPRESA ALPHA S.A.",
        "201 CEDULA O PASAPORTE DEL TRABAJADOR: 1752283042",
        "301 SUELDOS Y SALARIOS: 18500.00",
        "351 APORTE PERSONAL IESS: 1748.25",
        "403 IMPUESTO A LA RENTA CAUSADO: 380.00",
        "407 VALOR DEL IMPUESTO RETENIDO Y ASUMIDO: 400.00"
    )
    $item1v2 = [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
        $origen, $ordenId, 2025,
        [AspxMvc.GestionTributaria.RentaFormulario107Service]::TipoFormulario107,
        "f107_alpha_v2.pdf", $pdfEmp1v2, "1752283042", $null, $null, $null, $true,
        1, "QA Tester", $tempRoot, $null)
    Assert-True ($item1v2.Version -eq 2) "Reemplazo de F107 genera Version = 2 conservando historial"

    # 8. Cambio de estado OBSERVADO -> VALIDADO sin volver a cargar
    [AspxMvc.GestionTributaria.RentaFormulario107Service]::ActualizarRevisionDocumento(
        $origen, $ordenId, $item1v2.Id, "OBSERVADO", "Revisar firma", $null, 1, "QA Tester", $tempRoot)
    [AspxMvc.GestionTributaria.RentaFormulario107Service]::ActualizarRevisionDocumento(
        $origen, $ordenId, $item1v2.Id, "VALIDADO", "Validado OK", $null, 1, "QA Tester", $tempRoot)
    $storeCheck = [AspxMvc.GestionTributaria.RentaFormulario107Service]::CargarStore($origen, $ordenId, $tempRoot)
    $revisado = $storeCheck.Documentos | Where-Object { $_.Id -eq $item1v2.Id } | Select-Object -First 1
    Assert-True ($revisado.EstadoRevision -eq "VALIDADO" -and $revisado.ObservacionesAnalista -eq "Validado OK") "Transicion OBSERVADO -> VALIDADO sin recargar PDF"

    # 9. RDEP complementario opcional
    $pdfRdep = New-TextPdf @(
        "ANEXO RDEP - RESUMEN DE RETENCIONES",
        "EJERCICIO FISCAL: 2025",
        "CEDULA: 1752283042",
        "RETENCIONES: 650.00"
    )
    $itemRdep = [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
        $origen, $ordenId, 2025,
        [AspxMvc.GestionTributaria.RentaFormulario107Service]::TipoRdepComplementario,
        "rdep_respaldo_2025.pdf", $pdfRdep, "1752283042", "1790011223001", "EMPRESA ALPHA S.A.", 650.00, $false,
        1, "QA Tester", $tempRoot, $null)
    Assert-True ($itemRdep.TipoRespaldo -eq "RDEP_COMPLEMENTARIO") "RDEP complementario opcional almacenado sin afectar F107"

    # 10. Descarga de archivo desde store
    $desc = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerArchivoDocumento($origen, $ordenId, $item1v2.Id, $tempRoot)
    Assert-True ($null -ne $desc -and $desc.Bytes.Length -gt 100) "ObtenerArchivoDocumento recupera bytes del PDF almacenado"

    # 11. Conciliacion en CalcularValidacionesYResumen no duplica retenciones sobre 846
    $matriz = New-Object AspxMvc.GestionTributaria.MatrizAnalisisRentaDto
    $matriz.Periodos.Add(2025) | Out-Null
    $f846 = New-Object AspxMvc.GestionTributaria.FilaMatrizRentaDto
    $f846.Casillero = "846"
    $c846 = New-Object AspxMvc.GestionTributaria.CeldaCasilleroPeriodoDto
    $c846.AnioFiscal = 2025
    $c846.ValorDeclarado = 500.00
    $f846.PorAnio.Add(2025, $c846)
    $matriz.Filas.Add($f846) | Out-Null

    $clasif = New-Object AspxMvc.GestionTributaria.ClasificacionContableNaturalDto
    $clasif.ObligadoContabilidad = $false
    $clasif.MotivoReclamo = "PAGO_EXCESO"
    $docs = New-Object 'System.Collections.Generic.List[AspxMvc.GestionTributaria.DocContableRentaDto]'
    $vals = [AspxMvc.GestionTributaria.RentaNaturalesFlujoService]::CalcularValidacionesYResumen($matriz, $docs, $clasif, $ordenId, $tempRoot)
    Assert-True ($vals.Count -eq 1 -and $vals[0].RetencionesDependencia -eq 500.00 -and $vals[0].RetencionesDeclaradas -eq 500.00) "CalcularValidacionesYResumen conserva casillero 846=500 sin sumar F107=650 encima"
    Assert-True (($vals[0].Alertas | Where-Object { $_ -like "*650.00*" -and $_ -like "*500.00*" }).Count -ge 1) "CalcularValidacionesYResumen incluye alerta de conciliacion F107 vs 846"

    # 12. Persistencia independiente por ejercicio y desmarcar indicador sin borrar archivos previos
    [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarIndicadorDependencia($origen, $ordenId, 2026, $true, $tempRoot)
    [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarIndicadorDependencia($origen, $ordenId, 2025, $false, $tempRoot)
    $storeIndep = [AspxMvc.GestionTributaria.RentaFormulario107Service]::CargarStore($origen, $ordenId, $tempRoot)
    $activos2025 = @($storeIndep.Documentos | Where-Object { $_.EsActivo -and $_.AnioFiscal -eq 2025 })
    $f107Activos2025 = @($activos2025 | Where-Object { $_.TipoRespaldo -eq "FORMULARIO_107" })
    $rdepActivos2025 = @($activos2025 | Where-Object { $_.TipoRespaldo -eq "RDEP_COMPLEMENTARIO" })
    Assert-True ($storeIndep.TieneDependenciaPorAnio[2025] -eq $false -and $storeIndep.TieneDependenciaPorAnio[2026] -eq $true) "Indicador por ejercicio independiente (2025=false, 2026=true)"
    Assert-True ($f107Activos2025.Count -eq 2 -and $rdepActivos2025.Count -eq 1) "Desmarcar indicador en 2025 no elimina los 2 F107 ni el RDEP previo; reemplazo de Alpha no afecta a Beta ni al RDEP"

    # 13. Deteccion automatica previa (F107, RDEP y NO_IDENTIFICADO con extraccion parcial) + Borrador Preview
    $prevF107 = [AspxMvc.GestionTributaria.RentaFormulario107Service]::AnalizarDocumentoPrevio($pdfEmp1, "auto_f107.pdf", "1752283042", 2025, $null)
    Assert-True ($prevF107.EsValido -and $prevF107.TipoDetectado -eq "FORMULARIO_107" -and $prevF107.RetencionesEfectuadas -eq 400.00) "AnalizarDocumentoPrevio identifica automaticamente Formulario 107 y extrae campos"

    $prevRdep = [AspxMvc.GestionTributaria.RentaFormulario107Service]::AnalizarDocumentoPrevio($pdfRdep, "auto_rdep.pdf", "1752283042", 2025, $null)
    Assert-True ($prevRdep.EsValido -and $prevRdep.TipoDetectado -eq "RDEP_COMPLEMENTARIO") "AnalizarDocumentoPrevio identifica automaticamente RDEP complementario"

    $pdfDesconocido = New-TextPdf @(
        "CERTIFICADO CONTABLE GENERICO",
        "SIN MARCADORES SRI",
        "VALORES VARIOS"
    )
    $prevDesc = [AspxMvc.GestionTributaria.RentaFormulario107Service]::AnalizarDocumentoPrevio($pdfDesconocido, "generico.pdf", "1752283042", 2026, $null)
    Assert-True ($prevDesc.EsValido -and $prevDesc.TipoDetectado -eq "NO_IDENTIFICADO") "Documento sin marcadores retorna NO_IDENTIFICADO sin rechazar PDF valido"

    $tok = [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarBorradorPreview($origen, $ordenId, "generico.pdf", $pdfDesconocido, $tempRoot)
    $borr = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerBorradorPreview($origen, $ordenId, $tok, $tempRoot)
    Assert-True ($null -ne $borr -and $borr.NombreArchivo -eq "generico.pdf") "Borrador de vista previa se persiste y recupera por token"

    $guardadoEdit = [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarDocumentoDependencia(
        $origen, $ordenId, 2026, "FORMULARIO_107", $borr.NombreArchivo, $borr.Bytes, "1752283042",
        "1799988877001", "EMPRESA MANUAL S.A.", 320.00, $false, 1, "QA Tester", $tempRoot, $null,
        12000.00, 1134.00, 200.00)
    [AspxMvc.GestionTributaria.RentaFormulario107Service]::EliminarBorradorPreview($origen, $ordenId, $tok, $tempRoot)
    Assert-True ($guardadoEdit.IngresosGravados -eq 12000.00 -and $guardadoEdit.RetencionesEfectuadas -eq 320.00) "Confirmacion desde vista previa persiste valores corregidos manualmente"

    # 14. Estados de conciliacion automatica (COINCIDENTE, DIFERENCIA_DETECTADA, PENDIENTE_REVISION, SIN_INFORMACION)
    $concCoinc = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerConciliacionEjercicio($origen, $ordenId, 2026, 320.00, $tempRoot)
    $concDif26 = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerConciliacionEjercicio($origen, $ordenId, 2026, 200.00, $tempRoot)
    $concSinInfo = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerConciliacionEjercicio($origen, $ordenId, 2023, 0.0, $tempRoot)
    [AspxMvc.GestionTributaria.RentaFormulario107Service]::GuardarIndicadorDependencia($origen, $ordenId, 2024, $true, $tempRoot)
    $concPend = [AspxMvc.GestionTributaria.RentaFormulario107Service]::ObtenerConciliacionEjercicio($origen, $ordenId, 2024, 0.0, $tempRoot)
    Assert-True ($concCoinc.EstadoConciliacion -eq "COINCIDENTE" -and $concDif26.EstadoConciliacion -eq "DIFERENCIA_DETECTADA" -and $concSinInfo.EstadoConciliacion -eq "SIN_INFORMACION" -and $concPend.EstadoConciliacion -eq "PENDIENTE_REVISION") "Estados de conciliacion automaticos exactos (COINCIDENTE, DIFERENCIA_DETECTADA, SIN_INFORMACION, PENDIENTE_REVISION)"
}
finally {
    if (Test-Path $tempRoot) { Remove-Item -Path $tempRoot -Recurse -Force -ErrorAction SilentlyContinue }
}

Write-Host ""
Write-Host ("RESUMEN PRUEBAS FORMULARIO 107 / RDEP: PASS={0}, FAIL={1}" -f $script:pass, $script:fail)
if ($script:fail -gt 0) { exit 1 }
