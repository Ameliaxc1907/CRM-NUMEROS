# Suite de Pruebas: Persistencia y Aislamiento de Documentos ante Actualizacion de Precios (GTVENTAS y GTVENTASEDICION)
$ErrorActionPreference = 'Stop'

Write-Host "================================================================================"
Write-Host "VERIFICACION: PRESERVACION Y RESTRICCION EXCLUSIVA DE DOCUMENTOS EN RENTA"
Write-Host "================================================================================"

$gtVentasAspx = Get-Content -Raw "GestionTributaria\GTVENTAS.aspx"
$gtVentasCs = Get-Content -Raw "GestionTributaria\GTVENTAS.aspx.cs"
$edicionAspx = Get-Content -Raw "GestionTributaria\GTVENTASEDICION.aspx"
$edicionCs = Get-Content -Raw "GestionTributaria\GTVENTASEDICION.aspx.cs"
$odsCs = Get-Content -Raw "GestionTributaria\OrdenesDevolucionesService.cs"

$testsPassed = 0
$totalTests = 14

function Assert-Check($id, $desc, $condition) {
    if ($condition) {
        Write-Host "OK: [$id] $desc" -ForegroundColor Green
        $script:testsPassed++
    } else {
        Write-Host "FAIL: [$id] $desc" -ForegroundColor Red
    }
}

# 1. GTVENTAS.aspx PageRequestManager hook
Assert-Check "DP-1" "GTVENTAS.aspx preserva nodos de documentos pendientes en PageRequestManager pageLoading." `
    ($gtVentasAspx.Contains("prm.add_pageLoading(function () {") -and $gtVentasAspx.Contains("window.preservarDocumentosDevolucionPendientes();"))

# 2. GTVENTAS.aspx PageRequestManager restoration
Assert-Check "DP-2" "GTVENTAS.aspx restaura nodos de documentos pendientes en PageRequestManager pageLoaded." `
    ($gtVentasAspx.Contains("prm.add_pageLoaded(function () {") -and $gtVentasAspx.Contains("window.restaurarDocumentosDevolucionPendientes();"))

# 3. GTVENTAS.aspx PostBackTriggers for saving
Assert-Check "DP-3" "GTVENTAS.aspx configura PostBackTrigger en Button2, Button4 y btnSubirDocumentoDevolucion." `
    ($gtVentasAspx.Contains('<asp:PostBackTrigger ControlID="Button2" />') -and `
     $gtVentasAspx.Contains('<asp:PostBackTrigger ControlID="Button4" />') -and `
     $gtVentasAspx.Contains('<asp:PostBackTrigger ControlID="btnSubirDocumentoDevolucion" />'))

# 4. GTVENTAS.aspx renderReclamoRentaLayout restoration hook
Assert-Check "DP-4" "renderReclamoRentaLayout invoca restaurarDocumentosDevolucionPendientes al reposicionar paneles." `
    ($gtVentasAspx.Contains("if (window.restaurarDocumentosDevolucionPendientes) {") -and `
     $gtVentasAspx.Contains("window.restaurarDocumentosDevolucionPendientes();"))

# 5. GTVENTASEDICION.aspx PageRequestManager hooks
Assert-Check "DP-5" "GTVENTASEDICION.aspx implementa preservacion y restauracion de documentos pendientes en PageRequestManager." `
    ($edicionAspx.Contains("window.preservarDocumentosDevolucionPendientes = function") -and `
     $edicionAspx.Contains("window.restaurarDocumentosDevolucionPendientes = function"))

# 6. GTVENTAS.aspx.cs re-binds on PostBack
Assert-Check "DP-6" "GTVENTAS.aspx.cs re-enlaza expediente en Page_Load durante PostBack." `
    ($gtVentasCs -match 'else\s*\{\s*CargarExpedienteDevolucionSiAplica\(\);')

# 7. GTVENTAS.aspx.cs re-binds on calculoTotal (price/tasa change)
Assert-Check "DP-7" "GTVENTAS.aspx.cs re-enlaza expediente en calculoTotal al recalcular precio o tasa." `
    ($gtVentasCs -match 'ActualizarResumenValorOportunidad\(\);\s*CargarExpedienteDevolucionSiAplica\(\);')

# 8. GTVENTAS.aspx.cs restricts visibility in cargaCamposRequisitos exclusively to Renta
Assert-Check "DP-8" "GTVENTAS.aspx.cs restringe visibilidad de panel de documentos exclusivamente a Reclamo de Renta." `
    ($gtVentasCs.Contains("bool esRentaDocs = EsServicioRentaSeleccionado();") -and `
     $gtVentasCs.Contains("if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = esRentaDocs;"))

# 9. GTVENTASEDICION.aspx.cs re-binds on PostBack
Assert-Check "DP-9" "GTVENTASEDICION.aspx.cs re-enlaza expediente en Page_Load durante PostBack." `
    ($edicionCs -match 'else\s*\{\s*CargarExpedienteDevolucionSiAplica\(\);')

# 10. GTVENTASEDICION.aspx.cs re-binds on calculoTotal
Assert-Check "DP-10" "GTVENTASEDICION.aspx.cs re-enlaza expediente en calculoTotal al cambiar importes." `
    ($edicionCs -match 'AplicarCondicionPagoEdicion\(total\);\s*lblSaldo\.Text\s*=\s*decimal\.Round\(total\s*-\s*anticipo,\s*2\)\.ToString\(\);\s*CargarExpedienteDevolucionSiAplica\(\);')

# 11. GTVENTASEDICION.aspx.cs restricts visibility in cargaCamposRequisitos exclusively to Renta
Assert-Check "DP-11" "GTVENTASEDICION.aspx.cs restringe visibilidad de documentos exclusivamente a Reclamo de Renta." `
    ($edicionCs.Contains("if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = EsServicioRentaSeleccionadoEdicion();"))

# 12. GTVENTAS.aspx.cs AplicarModoVenta condition
Assert-Check "DP-12" "GTVENTAS.aspx.cs condiciona visibilidad inicial de documentos en Modo Devoluciones a EsServicioRentaSeleccionado()." `
    ($gtVentasCs.Contains("if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = EsServicioRentaSeleccionado();"))

# 13. JS checks esServicioRentaActivo before caching/restoring
Assert-Check "DP-13" "Scripts JS de GTVENTAS y GTVENTASEDICION validan esServicioRentaActivo antes de cachear o restaurar inputs." `
    ($gtVentasAspx.Contains("function esServicioRentaActivo()") -and `
     $edicionAspx.Contains("function esServicioRentaActivo()"))

# 14. Binary validation of OrdenesDevolucionesService predicates
$binPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\bin\AspxMvc.dll"
$asm = [System.Reflection.Assembly]::LoadFrom($binPath)
$odsType = $asm.GetType("AspxMvc.GestionTributaria.OrdenesDevolucionesService")

$esRentaNat = $odsType.GetMethod("EsServicioRentaPorDescripcion", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @("RECLAMO DE RENTA NATURALES"))
$esRentaEmp = $odsType.GetMethod("EsServicioRentaPorDescripcion", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @("RECLAMO DE RENTA EMPRESAS"))
$esIvaTercera = $odsType.GetMethod("EsServicioRentaPorDescripcion", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @("DEVOLUCION IVA TERCERA EDAD"))
$esIvaDiscap = $odsType.GetMethod("EsServicioRentaPorDescripcion", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @("DEVOLUCION IVA DISCAPACITADOS"))
$esIvaNat = $odsType.GetMethod("EsServicioRentaPorDescripcion", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @("RECLAMO DE IVA NATURALES"))

$id68 = $odsType.GetMethod("EsServicioRentaId", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @([int]68))
$id69 = $odsType.GetMethod("EsServicioRentaId", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @([int]69))
$id97 = $odsType.GetMethod("EsServicioRentaId", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @([int]97))
$id98 = $odsType.GetMethod("EsServicioRentaId", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @([int]98))
$id60 = $odsType.GetMethod("EsServicioRentaId", [Reflection.BindingFlags]'Static,NonPublic,Public').Invoke($null, @([int]60))

$predicadosOk = ($esRentaNat -and $esRentaEmp -and -not $esIvaTercera -and -not $esIvaDiscap -and -not $esIvaNat -and $id68 -and $id69 -and $id97 -and $id98 -and -not $id60)

Assert-Check "DP-14" "OrdenesDevolucionesService clasifica estrictamente Renta Naturales/Empresas (IDs 68, 69, 97, 98) y excluye IVA devoluciones." $predicadosOk

Write-Host "================================================================================"
Write-Host "RESULTADO: $testsPassed / $totalTests PRUEBAS SATISFACTORIAS."
Write-Host "================================================================================"

if ($testsPassed -ne $totalTests) {
    exit 1
}
