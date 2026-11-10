# ==============================================================================
# Suite de Verificacion: Alerta a Servicio al Cliente y Aceptacion Comercial de Renta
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

Write-Host "Iniciando verificacion de Alerta a Servicio al Cliente y Aceptacion de Reclamo..." -ForegroundColor Cyan

# 1. Markup de DeclaracionRentaSinMaster.aspx
$aspxPath = Join-Path $ProjectPath "GestionTributaria\DeclaracionRentaSinMaster.aspx"
$aspxContent = [System.IO.File]::ReadAllText($aspxPath, [System.Text.Encoding]::UTF8)

Assert-Test "Modal pnlAvisoSaldoFavor existe en aspx" ($aspxContent.Contains('ID="pnlAvisoSaldoFavor"'))
Assert-Test "Titulo institucional Gestion de Reclamo - Servicio al Cliente presente" ($aspxContent.Contains('Gesti&oacute;n de Reclamo - Servicio al Cliente'))
Assert-Test "Etiqueta para monto saldo a favor c869 existe" ($aspxContent.Contains('ID="lblMontoSaldoFavor"'))
Assert-Test "Campos de contexto de la llamada existen (Cliente, RUC, Anio, Responsable, Estado)" (
    $aspxContent.Contains('ID="lblInfoCliente"') -and
    $aspxContent.Contains('ID="lblInfoRuc"') -and
    $aspxContent.Contains('ID="lblInfoAnio"') -and
    $aspxContent.Contains('ID="lblInfoResponsable"') -and
    $aspxContent.Contains('ID="lblInfoEstadoTarea"')
)
Assert-Test "Campo de observaciones de llamada txtObservacionesLlamada existe" ($aspxContent.Contains('ID="txtObservacionesLlamada"'))
Assert-Test "Boton Cliente acepta existe con OnClick" ($aspxContent.Contains('ID="btnClienteAcepta"') -and $aspxContent.Contains('OnClick="btnClienteAcepta_Click"'))
Assert-Test "Boton Cliente rechaza existe con OnClick" ($aspxContent.Contains('ID="btnClienteRechaza"') -and $aspxContent.Contains('OnClick="btnClienteRechaza_Click"'))
Assert-Test "Boton Pendiente de contacto existe con OnClick" ($aspxContent.Contains('ID="btnPendienteContacto"') -and $aspxContent.Contains('OnClick="btnPendienteContacto_Click"'))
Assert-Test "Panel resultado de rechazo existe" ($aspxContent.Contains('ID="pnlAvisoResultadoRechazo"'))
Assert-Test "Panel resultado de error/permisos existe" ($aspxContent.Contains('ID="pnlAvisoResultadoError"'))
Assert-Test "Panel resultado exitoso existe" ($aspxContent.Contains('ID="pnlAvisoResultadoExito"'))
Assert-Test "Panel para reclamo existente existe" ($aspxContent.Contains('ID="pnlAvisoReclamoExistente"'))
Assert-Test "Enlace a edicion de venta existe con target _top" ($aspxContent.Contains('ID="lnkIrEdicionVenta"') -and $aspxContent.Contains('Target="_top"'))
Assert-Test "Enlace a orden de devolucion existe con target _top" ($aspxContent.Contains('ID="lnkIrOrdenDevolucion"') -and $aspxContent.Contains('Target="_top"'))
Assert-Test "Boton Cerrar modal existe con OnClick" ($aspxContent.Contains('ID="btnCerrarModal"') -and $aspxContent.Contains('OnClick="btnCerrarModal_Click"'))

# 2. Designer de DeclaracionRentaSinMaster.aspx.designer.cs
$designerPath = Join-Path $ProjectPath "GestionTributaria\DeclaracionRentaSinMaster.aspx.designer.cs"
$designerContent = [System.IO.File]::ReadAllText($designerPath, [System.Text.Encoding]::UTF8)

Assert-Test "Designer contiene pnlAvisoSaldoFavor" ($designerContent.Contains('pnlAvisoSaldoFavor;'))
Assert-Test "Designer contiene lblInfoCliente, lblInfoRuc, lblInfoResponsable" (
    $designerContent.Contains('lblInfoCliente;') -and
    $designerContent.Contains('lblInfoRuc;') -and
    $designerContent.Contains('lblInfoResponsable;')
)
Assert-Test "Designer contiene btnClienteAcepta, btnClienteRechaza, btnPendienteContacto" (
    $designerContent.Contains('btnClienteAcepta;') -and
    $designerContent.Contains('btnClienteRechaza;') -and
    $designerContent.Contains('btnPendienteContacto;')
)
Assert-Test "Designer contiene txtObservacionesLlamada" ($designerContent.Contains('txtObservacionesLlamada;'))
Assert-Test "Designer contiene lnkIrEdicionVenta y lnkIrOrdenDevolucion" (
    $designerContent.Contains('lnkIrEdicionVenta;') -and
    $designerContent.Contains('lnkIrOrdenDevolucion;')
)

# 3. Code-behind DeclaracionRentaSinMaster.aspx.cs
$csPath = Join-Path $ProjectPath "GestionTributaria\DeclaracionRentaSinMaster.aspx.cs"
$csContent = [System.IO.File]::ReadAllText($csPath, [System.Text.Encoding]::GetEncoding(1252))

Assert-Test "Page_Load invoca VerificarAvisoSaldoFavor solo en no PostBack" ($csContent.Contains('if (!IsPostBack)') -and $csContent.Contains('VerificarAvisoSaldoFavor();'))
$calculoPath = Join-Path $ProjectPath "GestionTributaria\CalculoDeclaracionRenta.cs"
$calculoContent = [System.IO.File]::ReadAllText($calculoPath, [System.Text.Encoding]::GetEncoding(1252))
Assert-Test "Validacion estricta de saldo a favor (c869 > 0, c868 == 0, c902 == 0)" (
    $csContent.Contains('CalculoDeclaracionRenta.EsSaldoReclamable(saldoFavor, impuestoCausado, impuestoPagar)') -and
    $calculoContent.Contains('saldoFavor > 0m && impuestoLiquidado == 0m && impuestoPagar == 0m')
)
Assert-Test "VerificarAvisoSaldoFavor invoca ObtenerOCrearAlertaServicioCliente" ($csContent.Contains('OrdenesDevolucionesService.ObtenerOCrearAlertaServicioCliente'))
Assert-Test "Manejo de estado Rechazada muestra aviso y bloquea generacion de venta" ($csContent.Contains('estadoDecision == "Rechazada"') -and $csContent.Contains('btnClienteAcepta.Visible = false;'))
Assert-Test "Manejo de estado CON_ORDEN_ACTIVA redirige a orden existente" ($csContent.Contains('estadoDecision == "CON_ORDEN_ACTIVA"'))
Assert-Test "ValidarPermisoServicioCliente restringe roles no autorizados" ($csContent.Contains('ValidarPermisoServicioCliente') -and $csContent.Contains('tipoUsuario == 5 || tipoUsuario == 8'))
Assert-Test "btnClienteAcepta_Click registra aceptacion y redirige a edicion de venta" (
    $csContent.Contains('btnClienteAcepta_Click') -and
    $csContent.Contains('"ACEPTA"') -and
    $csContent.Contains('GTVENTASEDICION.aspx?idVenta=')
)
Assert-Test "btnClienteRechaza_Click registra rechazo sin generar venta ni orden" (
    $csContent.Contains('btnClienteRechaza_Click') -and
    $csContent.Contains('"RECHAZA"') -and
    $csContent.Contains('pnlAvisoResultadoRechazo.Visible = true;')
)
Assert-Test "btnPendienteContacto_Click registra estado pendiente para seguimiento" (
    $csContent.Contains('btnPendienteContacto_Click') -and
    $csContent.Contains('"PENDIENTE_CONTACTO"')
)

# 4. Metodos en OrdenesDevolucionesService.cs
$servicePath = Join-Path $ProjectPath "GestionTributaria\OrdenesDevolucionesService.cs"
$serviceContent = [System.IO.File]::ReadAllText($servicePath, [System.Text.Encoding]::UTF8)

Assert-Test "ExisteOrdenActivaRenta implementado en servicio" ($serviceContent.Contains('ExisteOrdenActivaRenta(int clienteId, string anioFiscal,'))
Assert-Test "ObtenerOCrearAlertaServicioCliente implementado en servicio" ($serviceContent.Contains('ObtenerOCrearAlertaServicioCliente('))
Assert-Test "Alerta busca primero idEjecutivoCuenta del cliente o usuarios tipo 5/8" ($serviceContent.Contains('C.idEjecutivoCuenta') -and $serviceContent.Contains('tipoUsuario IN (5, 8)'))
Assert-Test "Inserta tarea en dbo.Tarea con estado Pendiente y contexto delimitado" ($serviceContent.Contains('INSERT INTO dbo.Tarea') -and $serviceContent.Contains('[RENTA_SALDO_FAVOR | Cliente:'))
Assert-Test "Inserta alerta en dbo.Mensajes con origen AUTO_FLUJO y estado ALERTA_SALDO_FAVOR_RENTA" ($serviceContent.Contains('INSERT INTO dbo.Mensajes') -and $serviceContent.Contains('ALERTA_SALDO_FAVOR_RENTA'))
Assert-Test "Registra actividad en Cliente360ActividadService" ($serviceContent.Contains('Cliente360ActividadService.Registrar'))
Assert-Test "RegistrarDecisionLlamadaServicioCliente implementado en servicio" ($serviceContent.Contains('RegistrarDecisionLlamadaServicioCliente('))
Assert-Test "Manejo decision RECHAZA actualiza Tarea a Rechazada sin venta ni orden" ($serviceContent.Contains("decision == ""RECHAZA""") -and $serviceContent.Contains("tar_estado = 'Rechazada'"))
Assert-Test "Manejo decision PENDIENTE_CONTACTO mantiene Tarea en Pendiente para seguimiento" ($serviceContent.Contains("decision == ""PENDIENTE_CONTACTO""") -and $serviceContent.Contains("tar_estado = 'Pendiente'"))
Assert-Test "Manejo decision ACEPTA invoca IniciarReclamoDesdeDeclaracion y actualiza Tarea a Completada" ($serviceContent.Contains("decision == ""ACEPTA""") -and $serviceContent.Contains("tar_estado = 'Completada'") -and $serviceContent.Contains("IniciarReclamoDesdeDeclaracion"))
Assert-Test "Distingue entre persona natural y empresa (tipo_cliente == '2')" ($serviceContent.Contains('if (cli != null && cli.tipo_cliente == "2")') -and $serviceContent.Contains('targetServicioNombre = "RECLAMO DE RENTA EMPRESAS";'))
Assert-Test "Crea orden en estado PROCESAR y venta pendiente/borrador sin cobranza prematura" ($serviceContent.Contains('estadoOrden: EstadoProcesar,') -and $serviceContent.Contains('valorSaldoFavorEstimado: saldoFavor,'))

# 5. Soporte de parametro idVenta en GTVENTASEDICION.aspx.cs
$gtventasEdicionPath = Join-Path $ProjectPath "GestionTributaria\GTVENTASEDICION.aspx.cs"
$gtventasEdicionContent = [System.IO.File]::ReadAllText($gtventasEdicionPath, [System.Text.Encoding]::UTF8)
Assert-Test "GTVENTASEDICION.aspx.cs procesa idVenta por QueryString en carga inicial" ($gtventasEdicionContent.Contains('Request.QueryString["idVenta"]') -and $gtventasEdicionContent.Contains('cargaServicio(idVentaParam);'))

Write-Host "`nResumen de Verificaciones:" -ForegroundColor Cyan
Write-Host "  Aprobadas: $global:passed" -ForegroundColor Green
Write-Host "  Fallidas:  $global:failed" -ForegroundColor $(if ($global:failed -eq 0) { "Green" } else { "Red" })

if ($global:failed -gt 0) {
    exit 1
}
exit 0
