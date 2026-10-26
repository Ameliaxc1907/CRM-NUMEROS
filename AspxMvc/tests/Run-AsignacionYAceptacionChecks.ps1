# ==============================================================================
# AUDITORIA ESTATICA: ASIGNACION OBLIGATORIA Y MENSAJE DE CONFIRMACION DE DESTINO
# ==============================================================================
$ErrorActionPreference = "Stop"

function Assert-Check($condition, $code, $desc) {
    if ($condition) {
        Write-Host "OK: [$code] $desc" -ForegroundColor Green
    } else {
        Write-Host "FAIL: [$code] $desc" -ForegroundColor Red
        throw "La verificacion [$code] fallo: $desc"
    }
}

$repoRoot = (Resolve-Path "$PSScriptRoot\..").Path
$gestionServiceCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesGestionService.cs"), [Text.Encoding]::UTF8)
$ordenesServiceCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesService.cs"), [Text.Encoding]::UTF8)
$ascxCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesGestion.ascx.cs"), [Text.Encoding]::UTF8)
$ordenesAspx = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\ordenesdevoluciones.aspx"), [Text.Encoding]::UTF8)
$ordenesCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\ordenesdevoluciones.aspx.cs"), [Text.Encoding]::UTF8)

Write-Host "================================================================================"
Write-Host "PRUEBAS DE VALIDACION: ASIGNACION OBLIGATORIA (A-1 A A-5)"
Write-Host "================================================================================"

# A-1: Gestionar exige asignacion de usuario no nula ni cero
$a1 = $gestionServiceCs.Contains('if (!venta.asignacionUsuario.HasValue || venta.asignacionUsuario.Value <= 0)') -and
      $gestionServiceCs.Contains('Es obligatorio seleccionar a alguien en asignación antes de gestionar la orden.')
Assert-Check $a1 "A-1" "OrdenesDevolucionesGestionService.Gestionar bloquea ventas sin asignacion obligatoria."

# A-2: EnviarProcesarATramite exige asignacion de usuario antes de transferir
$a2 = $gestionServiceCs.Contains('Es obligatorio seleccionar a alguien en asignación antes de ingresar a trámite SRI.')
Assert-Check $a2 "A-2" "OrdenesDevolucionesGestionService.EnviarProcesarATramite bloquea envio a tramite sin asignacion."

# A-3: OrdenesDevolucionesService.Asignar rechaza analistaId nulo o menor o igual a cero
$a3 = $ordenesServiceCs.Contains('if (!analistaId.HasValue || analistaId.Value <= 0)') -and
      $ordenesServiceCs.Contains('throw new InvalidOperationException("Es obligatorio seleccionar a alguien en asignación.");')
Assert-Check $a3 "A-3" "OrdenesDevolucionesService.Asignar no permite desasignar ni guardar asignacion vacia."

# A-4: ActualizarEstado bloquea pase a PROCESAR si no existe asignacion
$a4 = $ordenesServiceCs.Contains('Es obligatorio seleccionar a alguien en asignación antes de pasar la orden a PROCESAR.')
Assert-Check $a4 "A-4" "OrdenesDevolucionesService.ActualizarEstado valida asignacion previa antes del estado PROCESAR."

# A-5: ordenesdevoluciones.aspx y codebehind validan asignacion y muestran mensaje en UI
$a5 = $ordenesAspx.Contains('.od-select.od-select-required') -and
      $ordenesCs.Contains('analista.CssClass = "od-select od-select-required"') -and
      $ordenesCs.Contains('Es obligatorio seleccionar a alguien en asignación.') -and
      $ordenesCs.Contains('Es obligatorio seleccionar a alguien en asignación antes de gestionar la orden.') -and
      $ordenesCs.Contains('Es obligatorio seleccionar a alguien en asignación antes de ingresar a trámite SRI.')
Assert-Check $a5 "A-5" "ordenesdevoluciones.aspx resalta visualmente y valida asignacion requerida en todos los eventos de interfaz."

Write-Host "================================================================================"
Write-Host "PRUEBAS DE VALIDACION: CONFIRMACION DE DESTINO EN ORDEN ACEPTADA (B-1 A B-4)"
Write-Host "================================================================================"

# B-1: Decidir retorna departamento de destino
$b1 = $gestionServiceCs.Contains('internal static string Decidir') -and
      $gestionServiceCs.Contains('return "COBRANZA";') -and
      $gestionServiceCs.Contains('return area;')
Assert-Check $b1 "B-1" "OrdenesDevolucionesGestionService.Decidir retorna departamento de destino tras decision."

# B-2: OrdenesDevolucionesGestion.ascx.cs informa destino tras marcar como ACEPTADA en Comercial/Servicio Cliente
$b2 = $ascxCs.Contains('Orden marcada como aceptada. La venta se dirigió al departamento de Cobranza') -and
      $ascxCs.Contains('Orden marcada como aceptada. La venta se encuentra en')
Assert-Check $b2 "B-2" "OrdenesDevolucionesGestion.ascx.cs muestra mensaje detallando si la venta se dirigio a Cobranza o permanece en Comercial/Servicio Cliente."

# B-3: Botones de envio en OrdenesDevolucionesGestion.ascx.cs informan destino
$b3 = $ascxCs.Contains('Orden aceptada enviada correctamente al departamento de Cobranza.') -and
      $ascxCs.Contains('Orden aceptada enviada correctamente al departamento de Análisis (Trámite SRI / Órdenes Aceptadas).') -and
      $ascxCs.Contains('Trámite registrado correctamente. La venta se dirigió al departamento de Seguimiento de Trámites SRI.')
Assert-Check $b3 "B-3" "OrdenesDevolucionesGestion.ascx.cs confirma destino hacia Cobranza, Analisis y Seguimiento SRI."

# B-4: ordenesdevoluciones.aspx.cs informa destino al aceptar y enviar a Tramite SRI
$b4 = $ordenesCs.Contains('Orden marcada como aceptada. La venta se dirigió al departamento de Análisis (Trámite SRI / Órdenes Aceptadas).') -and
      $ordenesCs.Contains('Session["od_mensaje"] = msgAceptada')
Assert-Check $b4 "B-4" "ordenesdevoluciones.aspx.cs notifica confirmacion de envio hacia Analisis (Tramite SRI / Ordenes Aceptadas)."

Write-Host "================================================================================"
Write-Host "RESULTADO: 9 / 9 PRUEBAS SATISFACTORIAS EN ASIGNACION Y CONFIRMACION DE DESTINO."
Write-Host "================================================================================"