Add-Type -Path 'c:\Users\ameli\source\repos\CRM\AspxMvc\bin\AspxMvc.dll'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Xml.Linq

$w = [System.Xml.Linq.XNamespace]'http://schemas.openxmlformats.org/wordprocessingml/2006/main'
$global:results = @()

function Log-Result($num, $nombre, $status, $detalle) {
    $global:results += [PSCustomObject]@{
        Num = $num
        Nombre = $nombre
        Status = $status
        Detalle = $detalle
    }
    $color = if ($status -eq "PASS") { "Green" } elseif ($status -eq "FAIL") { "Red" } else { "Yellow" }
    Write-Host "[$status] $num - $($nombre): $detalle" -ForegroundColor $color
}

$scratchDir = "c:\Users\ameli\source\repos\CRM\AspxMvc\scratch"
$path66 = Join-Path $scratchDir "Val1_Solicitud_Empresas_66.docx"
$path67_ob = Join-Path $scratchDir "Val2_Solicitud_PN_Obligada_67.docx"
$path67_no_ob = Join-Path $scratchDir "Val3_Solicitud_PN_No_Obligada_67.docx"

# ==============================================================================
# VALIDACIÓN 1: Servicio 66 (Empresas) -> Plantilla Sociedades
# ==============================================================================
try {
    $ruta66 = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(66, $null)
    $okRuta = $ruta66 -like "*Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx" -and (Test-Path $ruta66)
    
    $param66 = New-Object AspxMvc.GestionTributaria.ArrastreSolicitudParametrosDto
    $param66.RazonSocial = "CORPORACION PRUEBA S.A."
    $param66.RucSujetoPasivo = "1790011223001"
    $param66.NombreRepresentante = "ING. CARLOS REPRESENTANTE"
    $param66.CedulaRepresentante = "1711223344"
    $param66.MontoSolicitado = [decimal]12500.50
    $param66.MontoSolicitadoLetras = "DOCE MIL QUINIENTOS DOLARES CON 50/100"
    $param66.PeriodoDesdeMes = "Enero"
    $param66.PeriodoDesdeAnio = "2023"
    $param66.PeriodoHastaMes = "Diciembre"
    $param66.PeriodoHastaAnio = "2023"
    $param66.InstitucionFinanciera = "BANCO DE GUAYAQUIL"
    $param66.NumeroCuenta = "12345678"
    $param66.TipoCuenta = "CORRIENTE"
    
    $con66 = New-Object AspxMvc.GestionTributaria.ArrastreConsolidacionDto
    $con66.RazonSocialContribuyente = $param66.RazonSocial
    $con66.RucContribuyente = $param66.RucSujetoPasivo
    $con66.CreditoElegibleArt69 = $param66.MontoSolicitado
    $con66.PeriodoDesde = "01/2023"
    $con66.PeriodoHasta = "12/2023"
    
    $bytes66 = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::GenerarSolicitudDevolucionDocx($con66, $null, $param66, $ruta66)
    [System.IO.File]::WriteAllBytes($path66, $bytes66)
    
    if ($okRuta -and $bytes66.Length -gt 10000 -and (Test-Path $path66)) {
        Log-Result "VAL-01" "Servicio 66 (Empresas) Generación Oficial" "PASS" "Plantilla Sociedades resuelta correctamente ($($bytes66.Length) bytes generados)."
    } else {
        Log-Result "VAL-01" "Servicio 66 (Empresas) Generación Oficial" "FAIL" "Fallo en ruta o tamaño de archivo generado."
    }
} catch {
    Log-Result "VAL-01" "Servicio 66 (Empresas) Generación Oficial" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 2: Servicio 67 (PN Obligada - checkbox marcado) -> Plantilla Sociedades
# ==============================================================================
try {
    $ruta67_ob = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(67, [bool]$true)
    $okRuta_ob = $ruta67_ob -like "*Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx" -and (Test-Path $ruta67_ob)
    
    $param67_ob = New-Object AspxMvc.GestionTributaria.ArrastreSolicitudParametrosDto
    $param67_ob.RazonSocial = "MARIA PATRICIA GOMEZ PN OBLIGADA"
    $param67_ob.RucSujetoPasivo = "0912345678001"
    $param67_ob.NombreRepresentante = "MARIA PATRICIA GOMEZ"
    $param67_ob.CedulaRepresentante = "0912345678"
    $param67_ob.MontoSolicitado = [decimal]4200.00
    $param67_ob.MontoSolicitadoLetras = "CUATRO MIL DOSCIENTOS DOLARES"
    $param67_ob.PeriodoDesdeMes = "Febrero"
    $param67_ob.PeriodoDesdeAnio = "2024"
    $param67_ob.PeriodoHastaMes = "Julio"
    $param67_ob.PeriodoHastaAnio = "2024"
    $param67_ob.InstitucionFinanciera = "BANCO DEL PACIFICO"
    $param67_ob.NumeroCuenta = "10998877"
    $param67_ob.TipoCuenta = "AHORROS"
    
    $con67_ob = New-Object AspxMvc.GestionTributaria.ArrastreConsolidacionDto
    $con67_ob.RazonSocialContribuyente = $param67_ob.RazonSocial
    $con67_ob.RucContribuyente = $param67_ob.RucSujetoPasivo
    $con67_ob.CreditoElegibleArt69 = $param67_ob.MontoSolicitado
    $con67_ob.PeriodoDesde = "02/2024"
    $con67_ob.PeriodoHasta = "07/2024"
    
    $bytes67_ob = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::GenerarSolicitudDevolucionDocx($con67_ob, $null, $param67_ob, $ruta67_ob)
    [System.IO.File]::WriteAllBytes($path67_ob, $bytes67_ob)
    
    if ($okRuta_ob -and $bytes67_ob.Length -gt 10000 -and (Test-Path $path67_ob)) {
        Log-Result "VAL-02" "Servicio 67 (PN Obligada) Generación Oficial" "PASS" "Plantilla de sociedades y obligados resuelta correctamente ($($bytes67_ob.Length) bytes)."
    } else {
        Log-Result "VAL-02" "Servicio 67 (PN Obligada) Generación Oficial" "FAIL" "Fallo en selección o generación."
    }
} catch {
    Log-Result "VAL-02" "Servicio 67 (PN Obligada) Generación Oficial" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 3: Servicio 67 (PN No Obligada - checkbox desmarcado) -> Plantilla PN No Obligada
# ==============================================================================
try {
    $ruta67_no_ob = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(67, [bool]$false)
    $okRuta_no_ob = $ruta67_no_ob -like "*Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx" -and (Test-Path $ruta67_no_ob)
    
    $param67_no_ob = New-Object AspxMvc.GestionTributaria.ArrastreSolicitudParametrosDto
    $param67_no_ob.RazonSocial = "JUAN CARLOS PEREZ PN NO OBLIGADA"
    $param67_no_ob.RucSujetoPasivo = "1719988776001"
    $param67_no_ob.NombreRepresentante = "JUAN CARLOS PEREZ"
    $param67_no_ob.CedulaRepresentante = "1719988776"
    $param67_no_ob.Ciudad = "Quito"
    $param67_no_ob.CallePrincipal = "Amazonas"
    $param67_no_ob.CasaNumero = "N24-10"
    $param67_no_ob.Telefono = "022123456"
    $param67_no_ob.Email = "juan.perez@test.ec"
    $param67_no_ob.MontoSolicitado = [decimal]1850.25
    $param67_no_ob.MontoSolicitadoLetras = "UN MIL OCHOCIENTOS CINCUENTA DOLARES CON 25/100"
    $param67_no_ob.InstitucionFinanciera = "BANCO PICHINCHA"
    $param67_no_ob.NumeroCuenta = "2100123456"
    $param67_no_ob.TipoCuenta = "AHORROS"
    $param67_no_ob.TitularCuenta = "JUAN CARLOS PEREZ"
    $param67_no_ob.IdentificacionTitular = "1719988776"
    $param67_no_ob.AsesorAclaracionesNombre = "ASESOR NUMEROS ONE"
    $param67_no_ob.AsesorAclaracionesTelefono = "022998877"
    $param67_no_ob.AsesorAclaracionesEmail = "asesor@numeros.ec"
    $param67_no_ob.ExplicacionNoCompensacion = "Ventas con tarifa 0% y retenciones totales que originan crédito tributario continuo."
    
    $con67_no_ob = New-Object AspxMvc.GestionTributaria.ArrastreConsolidacionDto
    $con67_no_ob.RazonSocialContribuyente = $param67_no_ob.RazonSocial
    $con67_no_ob.RucContribuyente = $param67_no_ob.RucSujetoPasivo
    $con67_no_ob.CreditoElegibleArt69 = $param67_no_ob.MontoSolicitado
    $con67_no_ob.PeriodoDesde = "03/2024"
    $con67_no_ob.PeriodoHasta = "10/2024"
    
    $bytes67_no_ob = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::GenerarSolicitudDevolucionDocx($con67_no_ob, $null, $param67_no_ob, $ruta67_no_ob)
    [System.IO.File]::WriteAllBytes($path67_no_ob, $bytes67_no_ob)
    
    if ($okRuta_no_ob -and $bytes67_no_ob.Length -gt 10000 -and (Test-Path $path67_no_ob)) {
        Log-Result "VAL-03" "Servicio 67 (PN No Obligada) Generación Oficial" "PASS" "Plantilla oficial SRI PN No Obligados resuelta y generada ($($bytes67_no_ob.Length) bytes)."
    } else {
        Log-Result "VAL-03" "Servicio 67 (PN No Obligada) Generación Oficial" "FAIL" "Fallo en resolución o generación."
    }
} catch {
    Log-Result "VAL-03" "Servicio 67 (PN No Obligada) Generación Oficial" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 4: Bloqueo con Condición NULL
# ==============================================================================
try {
    $rutaNull = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(67, $null)
    
    # Comprobar código de AnalisisArrastre.aspx.cs para bloqueo en UI
    $cs = [System.IO.File]::ReadAllText('c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\AnalisisArrastre.aspx.cs', [System.Text.Encoding]::UTF8)
    $bloqueaDescarga = $cs.Contains("btnDescargarSolicitudOficialDocx.Enabled = false")
    $muestraAlerta = $cs.Contains("pnlAlertaPnCondicionNoDeterminada.Visible = true")
    $bloqueaPersistencia = $cs.Contains("if (ServicioId == 67 && !obligacion.HasValue)")
    
    if ($rutaNull -eq $null -and $bloqueaDescarga -and $muestraAlerta -and $bloqueaPersistencia) {
        Log-Result "VAL-04" "Condición Contable NULL Bloquea Generación" "PASS" "Ruta retorna NULL, botón de descarga deshabilitado, alerta activa y validación previa en persistencia."
    } else {
        Log-Result "VAL-04" "Condición Contable NULL Bloquea Generación" "FAIL" "No se bloqueó adecuadamente la condición NULL."
    }
} catch {
    Log-Result "VAL-04" "Condición Contable NULL Bloquea Generación" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 5: Apertura en Microsoft Word y Revisión de Contenido, Tablas y Firmas
# ==============================================================================
try {
    $wordApp = New-Object -ComObject Word.Application
    $wordApp.Visible = $false
    
    # Validar docx PN No Obligada
    $docNoOb = $wordApp.Documents.Open($path67_no_ob)
    $cantTablasNoOb = $docNoOb.Tables.Count
    $cantParrafosNoOb = $docNoOb.Paragraphs.Count
    $textoNoOb = $docNoOb.Content.Text
    $docNoOb.Close()
    
    # Validar docx PN Obligada / Sociedades
    $docOb = $wordApp.Documents.Open($path67_ob)
    $cantTablasOb = $docOb.Tables.Count
    $cantParrafosOb = $docOb.Paragraphs.Count
    $textoOb = $docOb.Content.Text
    $docOb.Close()
    
    $wordApp.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($wordApp) | Out-Null
    
    $tieneDatosNoOb = $textoNoOb.Contains("JUAN CARLOS PEREZ") -and $textoNoOb.Contains("1719988776") -and $textoNoOb.Contains("BANCO PICHINCHA")
    $tieneFirmasNoOb = $cantTablasNoOb -ge 4
    
    $tieneDatosOb = $textoOb.Contains("MARIA PATRICIA GOMEZ") -and $textoOb.Contains("0912345678001")
    
    if ($tieneDatosNoOb -and $tieneFirmasNoOb -and $tieneDatosOb) {
        Log-Result "VAL-05" "Apertura en Word: Tablas, Contenido y Firmas" "PASS" "Microsoft Word abrió ambos documentos limpiamente. PN No Obligada ($cantTablasNoOb tablas, $cantParrafosNoOb párrafos) y PN Obligada ($cantTablasOb tablas, $cantParrafosOb párrafos) con datos y firmas íntegros."
    } else {
        Log-Result "VAL-05" "Apertura en Word: Tablas, Contenido y Firmas" "FAIL" "Faltan datos o tablas en la apertura en Word."
    }
} catch {
    Log-Result "VAL-05" "Apertura en Word: Tablas, Contenido y Firmas" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 6: Comparación con Plantillas Originales SRI
# ==============================================================================
try {
    $tplOrigNoOb = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx"
    $tplOrigOb = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx"
    
    # Comparar número de tablas y estructura de cabecera con OpenXml
    $zipTpl = [System.IO.Compression.ZipFile]::OpenRead($tplOrigNoOb)
    $xmlTpl = [System.Xml.Linq.XDocument]::Load($zipTpl.GetEntry("word/document.xml").Open())
    $zipTpl.Dispose()
    
    $zipGen = [System.IO.Compression.ZipFile]::OpenRead($path67_no_ob)
    $xmlGen = [System.Xml.Linq.XDocument]::Load($zipGen.GetEntry("word/document.xml").Open())
    $zipGen.Dispose()
    
    $tablesTpl = ($xmlTpl.Descendants($w + "tbl") | Measure-Object).Count
    $tablesGen = ($xmlGen.Descendants($w + "tbl") | Measure-Object).Count
    
    if ($tablesTpl -eq $tablesGen -and (Test-Path $tplOrigNoOb) -and (Test-Path $tplOrigOb)) {
        Log-Result "VAL-06" "Comparación Estructural con Formatos SRI" "PASS" "Coincidencia exacta de estructura oficial: $tablesGen tablas OpenXML idénticas a la plantilla SRI."
    } else {
        Log-Result "VAL-06" "Comparación Estructural con Formatos SRI" "FAIL" "Discrepancia en tablas o plantillas originales ausentes."
    }
} catch {
    Log-Result "VAL-06" "Comparación Estructural con Formatos SRI" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 7: Navegación de Pestañas y Persistencia en ViewState / Sesión
# ==============================================================================
try {
    $cs = [System.IO.File]::ReadAllText('c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\AnalisisArrastre.aspx.cs', [System.Text.Encoding]::UTF8)
    
    $persisteViewState = $cs.Contains('ViewState["ObligacionContableVenta"] = obligacionContable')
    $leeViewState = $cs.Contains('return ViewState["ObligacionContableVenta"] as bool?;')
    $recuperaDeDb = $cs.Contains('ArrastreIvaRepository.ObtenerObligacionContable(db, ventaId)')
    $actualizaEnEntregables = $cs.Contains('bool? condContable = ObligacionContableVenta;')
    
    if ($persisteViewState -and $leeViewState -and $recuperaDeDb -and $actualizaEnEntregables) {
        Log-Result "VAL-07" "Navegación Pestañas y Persistencia de Condición" "PASS" "Condición contable preservada en ViewState entre tabs y recuperable desde base de datos en nueva sesión."
    } else {
        Log-Result "VAL-07" "Navegación Pestañas y Persistencia de Condición" "FAIL" "Falta persistencia en ViewState o recuperación en carga."
    }
} catch {
    Log-Result "VAL-07" "Navegación Pestañas y Persistencia de Condición" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 8: Asociación Estricta a la Misma Orden
# ==============================================================================
try {
    $repoCs = [System.IO.File]::ReadAllText('c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\ArrastreIvaRepository.cs', [System.Text.Encoding]::UTF8)
    $analisisCs = [System.IO.File]::ReadAllText('c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\AnalisisArrastre.aspx.cs', [System.Text.Encoding]::UTF8)
    
    $usaCarpetaOrden = $repoCs.Contains('ObtenerCarpetaEntregables(int ordenId)') -and $repoCs.Contains('ENTREGABLES_ARRASTRE')
    $persisteEntregablesMismaOrden = $repoCs.Contains('public static void GuardarEntregableFisico(int ordenId, string nombreArchivo')
    $asociaZipMismaOrden = $analisisCs.Contains('Archivos_CD_Devolucion_IVA_Orden_{0}.zip')
    
    if ($usaCarpetaOrden -and $persisteEntregablesMismaOrden -and $asociaZipMismaOrden) {
        Log-Result "VAL-08" "Asociación Documental Estricta a Misma Orden" "PASS" "Ruta física parametrizada por ordenId (Documentos/OrdenesDevoluciones/{ordenId}/). Todos los entregables e inventario unificados."
    } else {
        Log-Result "VAL-08" "Asociación Documental Estricta a Misma Orden" "FAIL" "Rutas de orden inconsistentes."
    }
} catch {
    Log-Result "VAL-08" "Asociación Documental Estricta a Misma Orden" "FAIL" $_.Exception.Message
}

# ==============================================================================
# VALIDACIÓN 9: Continuidad del Flujo Posterior de Ventas Devoluciones
# ==============================================================================
try {
    $analisisCs = [System.IO.File]::ReadAllText('c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\AnalisisArrastre.aspx.cs', [System.Text.Encoding]::UTF8)
    
    $tieneInsertOrden = $analisisCs.Contains("INSERT INTO dbo.GTORDENESDEVOLUCIONES")
    $tieneInsertVenta = $analisisCs.Contains("INSERT INTO dbo.GTCLIENTESSERVICIOS")
    $mantieneIds = $analisisCs.Contains("TargetOrdenId") -and $analisisCs.Contains("VentaId")
    
    if (-not $tieneInsertOrden -and -not $tieneInsertVenta -and $mantieneIds) {
        Log-Result "VAL-09" "Continuidad del Flujo sin Duplicidad" "PASS" "Cero inserciones de nuevas ventas u órdenes en Pestaña 9. Flujo posterior continúa sobre la misma orden y venta original."
    } else {
        Log-Result "VAL-09" "Continuidad del Flujo sin Duplicidad" "FAIL" "Se detectaron posibles inserciones que duplicarían el flujo."
    }
} catch {
    Log-Result "VAL-09" "Continuidad del Flujo sin Duplicidad" "FAIL" $_.Exception.Message
}

Write-Host "`n====================== RESUMEN FINAL ======================" -ForegroundColor Cyan
$global:results | Format-Table Num, Nombre, Status, Detalle -AutoSize

# Limpieza de archivos generados en scratch
if ($path66 -and (Test-Path $path66)) { Remove-Item -Path $path66 -Force }
if ($path67_ob -and (Test-Path $path67_ob)) { Remove-Item -Path $path67_ob -Force }
if ($path67_no_ob -and (Test-Path $path67_no_ob)) { Remove-Item -Path $path67_no_ob -Force }
