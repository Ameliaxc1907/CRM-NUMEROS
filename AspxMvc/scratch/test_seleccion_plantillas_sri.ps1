Add-Type -Path 'c:\Users\ameli\source\repos\CRM\AspxMvc\bin\AspxMvc.dll'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Xml.Linq

$w = [System.Xml.Linq.XNamespace]'http://schemas.openxmlformats.org/wordprocessingml/2006/main'

Write-Output "================================================================="
Write-Output "EJECUCIÓN DE PRUEBAS DE SELECCIÓN AUTOMÁTICA DE PLANTILLA SRI"
Write-Output "================================================================="

# PRUEBA 1: Servicio 66 - Empresas (siempre plantilla de sociedades)
$ruta66 = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(66, $null)
$ok66 = $ruta66 -like "*Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx" -and (Test-Path $ruta66)
$res1 = if ($ok66) { 'PASS' } else { 'FAIL' }
Write-Output "[TEST 1] Servicio 66 (Empresas): $res1 -> $(Split-Path $ruta66 -Leaf)"

# PRUEBA 2: Servicio 67 - Persona Natural con checkbox marcado (true)
$ruta67_true = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(67, [bool]$true)
$ok67_true = $ruta67_true -like "*Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx" -and (Test-Path $ruta67_true)
$res2 = if ($ok67_true) { 'PASS' } else { 'FAIL' }
Write-Output "[TEST 2] Servicio 67 (Obligado a llevar contabilidad): $res2 -> $(Split-Path $ruta67_true -Leaf)"

# PRUEBA 3: Servicio 67 - Persona Natural con checkbox desmarcado (false)
$ruta67_false = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(67, [bool]$false)
$ok67_false = $ruta67_false -like "*Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx" -and (Test-Path $ruta67_false)
$res3 = if ($ok67_false) { 'PASS' } else { 'FAIL' }
Write-Output "[TEST 3] Servicio 67 (No obligado a llevar contabilidad): $res3 -> $(Split-Path $ruta67_false -Leaf)"

# PRUEBA 4: Servicio 67 - Condición nula o no determinable (null)
$ruta67_null = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::ObtenerRutaPlantillaSolicitud(67, $null)
$ok67_null = ($ruta67_null -eq $null)
$res4 = if ($ok67_null) { 'PASS (Bloqueo Correcto)' } else { 'FAIL' }
Write-Output "[TEST 4] Servicio 67 (Condición contable no determinada / NULL): $res4 -> Resultado: '$ruta67_null'"

# PRUEBA 5: Generación real y validación de campos en DOCX de PN No Obligada
$param = New-Object AspxMvc.GestionTributaria.ArrastreSolicitudParametrosDto
$param.RazonSocial = "BERMUDEZ SANTOS CARLOS ALBERTO"
$param.RucSujetoPasivo = "0912345678001"
$param.NombreRepresentante = "BERMUDEZ SANTOS CARLOS ALBERTO"
$param.CedulaRepresentante = "0912345678"
$param.Ciudad = "Guayaquil"
$param.Parroquia = "Tarqui"
$param.Barrio = "Urdesa"
$param.Sector = "Norte"
$param.CallePrincipal = "Av. Victor Emilio Estrada"
$param.Interseccion = "Las Monjas"
$param.CasaNumero = "415"
$param.Edificio = "Condominio Estrada Piso 2"
$param.ReferenciaUbicacion = "Frente a Banco Bolivariano"
$param.Telefono = "042881122"
$param.Celular = "0987654321"
$param.Email = "carlos.bermudez@test.com"
$param.MontoSolicitado = [decimal]3450.75
$param.MontoSolicitadoLetras = "TRES MIL CUATROCIENTOS CINCUENTA DOLARES CON 75/100"
$param.PeriodoDesdeMes = "Marzo"
$param.PeriodoDesdeAnio = "2024"
$param.PeriodoHastaMes = "Octubre"
$param.PeriodoHastaAnio = "2024"
$param.FormaReintegro = "ACREDITACION_CUENTA"
$param.InstitucionFinanciera = "BANCO PICHINCHA"
$param.NumeroCuenta = "2201994488"
$param.TipoCuenta = "CORRIENTE"
$param.TitularCuenta = "BERMUDEZ SANTOS CARLOS ALBERTO"
$param.IdentificacionTitular = "0912345678"
$param.AsesorAclaracionesNombre = "JUAN ASESOR TRIBUTARIO"
$param.AsesorAclaracionesTelefono = "022554433"
$param.AsesorAclaracionesCelular = "0991122334"
$param.AsesorAclaracionesEmail = "asesor@numeros.com"
$param.ExplicacionNoCompensacion = "Debido a las retenciones del 100% de IVA aplicadas por agentes, no es posible compensar el saldo."

$conTest = New-Object AspxMvc.GestionTributaria.ArrastreConsolidacionDto
$conTest.RazonSocialContribuyente = $param.RazonSocial
$conTest.RucContribuyente = $param.RucSujetoPasivo
$conTest.CreditoElegibleArt69 = $param.MontoSolicitado
$conTest.PeriodoDesde = "03/2024"
$conTest.PeriodoHasta = "10/2024"

$bytesPn = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::GenerarSolicitudDevolucionDocx($conTest, $null, $param, $ruta67_false)
$outPathPn = 'c:\Users\ameli\source\repos\CRM\AspxMvc\scratch\Solicitud_PN_No_Obligada_Generada.docx'
[System.IO.File]::WriteAllBytes($outPathPn, $bytesPn)

# Verificar estructura OpenXML descomprimiendo
$zipPn = [System.IO.Compression.ZipFile]::OpenRead($outPathPn)
$entryPn = $zipPn.GetEntry('word/document.xml')
$srPn = New-Object System.IO.StreamReader($entryPn.Open(), [System.Text.Encoding]::UTF8)
$xmlPn = $srPn.ReadToEnd()
$srPn.Close()
$zipPn.Dispose()

$xdocPn = [System.Xml.Linq.XDocument]::Parse($xmlPn)
$textoDocxPn = $xdocPn.ToString()

$tieneNombre = $textoDocxPn.Contains("BERMUDEZ SANTOS CARLOS ALBERTO")
$tieneCedula = $textoDocxPn.Contains("0912345678")
$tieneCiudad = $textoDocxPn.Contains("Guayaquil")
$tieneBanco = $textoDocxPn.Contains("BANCO PICHINCHA")
$tieneCuenta = $textoDocxPn.Contains("2201994488")
$tieneCalle = $textoDocxPn.Contains("Av. Victor Emilio Estrada")
$tieneAsesor = $textoDocxPn.Contains("JUAN ASESOR TRIBUTARIO")
$tieneExplicacion = $textoDocxPn.Contains("Debido a las retenciones del 100%")

$okPnDocx = $tieneNombre -and $tieneCedula -and $tieneCiudad -and $tieneBanco -and $tieneCuenta -and $tieneCalle -and $tieneAsesor -and $tieneExplicacion
$res5 = if ($okPnDocx) { 'PASS' } else { 'FAIL' }
Write-Output "[TEST 5] DOCX Generado PN No Obligada: $res5"
Write-Output " - Nombre presente: $tieneNombre"
Write-Output " - Cédula presente: $tieneCedula"
Write-Output " - Banco presente: $tieneBanco"
Write-Output " - Cuenta presente: $tieneCuenta"
Write-Output " - Dirección presente: $tieneCalle"
Write-Output " - Asesor presente: $tieneAsesor"
Write-Output " - Explicación presunción presente: $tieneExplicacion"

# PRUEBA 6: Generación real y validación de campos en DOCX de PN Obligada / Sociedades
$bytesObl = [AspxMvc.GestionTributaria.ArrastreIvaExportService]::GenerarSolicitudDevolucionDocx($conTest, $null, $param, $ruta67_true)
$outPathObl = 'c:\Users\ameli\source\repos\CRM\AspxMvc\scratch\Solicitud_PN_Obligada_Generada.docx'
[System.IO.File]::WriteAllBytes($outPathObl, $bytesObl)

$zipObl = [System.IO.Compression.ZipFile]::OpenRead($outPathObl)
$entryObl = $zipObl.GetEntry('word/document.xml')
$srObl = New-Object System.IO.StreamReader($entryObl.Open(), [System.Text.Encoding]::UTF8)
$xmlObl = $srObl.ReadToEnd()
$srObl.Close()
$zipObl.Dispose()

$xdocObl = [System.Xml.Linq.XDocument]::Parse($xmlObl)
$textoDocxObl = $xdocObl.ToString()

$tieneNombreObl = $textoDocxObl.Contains("BERMUDEZ SANTOS CARLOS ALBERTO")
$tieneRucObl = $textoDocxObl.Contains("0912345678001")
$tieneBancoObl = $textoDocxObl.Contains("BANCO PICHINCHA")
$okOblDocx = $tieneNombreObl -and $tieneRucObl -and $tieneBancoObl
$res6 = if ($okOblDocx) { 'PASS' } else { 'FAIL' }
Write-Output "[TEST 6] DOCX Generado PN Obligada / Sociedades: $res6"
Write-Output " - Nombre presente: $tieneNombreObl"
Write-Output " - RUC presente: $tieneRucObl"
Write-Output " - Banco presente: $tieneBancoObl"

# PRUEBA 7: Validar que Word pueda abrir ambos documentos generados
$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $d1 = $word.Documents.Open($outPathPn)
    $pCount1 = $d1.Paragraphs.Count
    $d1.Close()
    
    $d2 = $word.Documents.Open($outPathObl)
    $pCount2 = $d2.Paragraphs.Count
    $d2.Close()
    
    Write-Output "[TEST 7] Integridad en Microsoft Word: PASS (PN No Obligada párrafos: $pCount1 | PN Obligada párrafos: $pCount2)"
} catch {
    Write-Output "[TEST 7] Integridad en Microsoft Word: FAIL ($($_.Exception.Message))"
} finally {
    $word.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($word) | Out-Null
}
