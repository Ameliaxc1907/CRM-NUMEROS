# ==============================================================================
# AUDITORIA ESTATICA DE CORRECCION DEL FLUJO DEVOLUCION DE RENTA SRI
# Pruebas de secuencia comercial: Venta, Expediente, Tramite SRI, NC, Liquidacion y Cobranza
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

Write-Host "================================================================================"
Write-Host "AUDITORIA DE SECUENCIA COMERCIAL: PRUEBAS C-1 A C-10"
Write-Host "================================================================================"

$repoRoot = (Resolve-Path "$PSScriptRoot\..").Path
$gtventasAspx = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTAS.aspx"), [Text.Encoding]::UTF8)
$gtventasCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTAS.aspx.cs"), [Text.Encoding]::UTF8)
$gtventasEdicionAspx = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTASEDICION.aspx"), [Text.Encoding]::UTF8)
$gtventasEdicionCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTASEDICION.aspx.cs"), [Text.Encoding]::UTF8)
$gestionServiceCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesGestionService.cs"), [Text.Encoding]::UTF8)
$ascxCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesGestion.ascx.cs"), [Text.Encoding]::UTF8)
$ordenesAspx = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\ordenesdevoluciones.aspx"), [Text.Encoding]::UTF8)
$ordenesCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\ordenesdevoluciones.aspx.cs"), [Text.Encoding]::UTF8)
$principalFlujoCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\PrincipalFlujoDev.aspx.cs"), [Text.Encoding]::UTF8)

# C-1: Pantalla de venta solicita documentos y campo nuevo para subir archivos
$c1 = $gtventasAspx.Contains('ID="pnlDocumentosDevolucion"') -and
      $gtventasAspx.Contains('ID="ddlTipoDocumentoDevolucion"') -and
      ($gtventasAspx.Contains('agregarDocumentoDevolucion') -or $gtventasAspx.Contains('fuArchivoDevolucion')) -and
      $gtventasCs.Contains('GuardarDocumentoDevolucionSiExiste')
Assert-Check $c1 "C-1" "La pantalla de venta (GTVENTAS.aspx) solicita los documentos con campo nuevo de carga y conexion a SubirDocumento."

# C-2: Pantalla de edicion de venta permite subir y listar documentos del expediente
$c2 = $gtventasEdicionAspx.Contains('ID="pnlDocumentosDevolucion"') -and
      ($gtventasEdicionAspx.Contains('agregarDocumentoDevolucion') -or $gtventasEdicionAspx.Contains('fuArchivoDevolucion')) -and
      $gtventasEdicionAspx.Contains('ID="btnSubirDocumentoDevolucion"') -and
      $gtventasEdicionAspx.Contains('ID="gvDocumentosDevolucion"') -and
      $gtventasEdicionCs.Contains('btnSubirDocumentoDevolucion_Click')
Assert-Check $c2 "C-2" "La pantalla de edicion (GTVENTASEDICION.aspx) incluye panel de carga, boton y grilla de expediente."

# C-3: Venta permanece en borrador/pendiente y no cerrada al generarse
$c3 = $gtventasCs.Contains('c.vendido = false;') -and
      $gtventasCs.Contains('c.estadoProceso = 2;') -and
      $gestionServiceCs.Contains('EsVentaDefinitiva')
Assert-Check $c3 "C-3" "La venta se genera en borrador/pendiente (vendido = false) sin cerrarse como definitiva al registrarse."

# C-4: Cobranza desvinculada de la solicitud de documentos iniciales
$c4 = $ascxCs.Contains('return bandeja == "ANALISIS" || bandeja == "ACEPTADAS";') -and
      -not $ascxCs.Contains('bandeja == "COBRANZA" || bandeja == "ACEPTADAS"') -and
      $gestionServiceCs.Contains('if (area == "COBRANZA") return false;')
Assert-Check $c4 "C-4" "Cobranza queda excluida de la gestion del expediente documental (no solicita documentos iniciales)."

# C-5: Pase a tramite SRI no envia prematuramente a Cobranza
$c5 = $ordenesAspx.Contains('Ingresar a Tr&aacute;mite SRI') -and
      $ordenesCs.Contains('EnviarProcesarATramite') -and
      -not $ordenesCs.Contains('EnviarProcesarACobranza')
Assert-Check $c5 "C-5" "El procesamiento de la orden PROCESAR envia a Tramite SRI y no prematuramente a Cobranza."

# C-6: PROCESAR avanza localmente a ORDENES_ACEPTADAS sin transferirse otra vez a ANALISIS
$inicioGestionRegistrada = $gestionServiceCs.IndexOf('private static void GestionarOrdenRegistrada(')
$finGestionRegistrada = $gestionServiceCs.IndexOf('internal static void EnviarProcesarATramite(', $inicioGestionRegistrada)
$gestionRegistrada = $gestionServiceCs.Substring($inicioGestionRegistrada, $finGestionRegistrada - $inicioGestionRegistrada)
$c6 = $gestionServiceCs.Contains('internal static void EnviarProcesarATramite') -and
      $gestionServiceCs.Contains('GestionarOrdenRegistrada(ventaId, usuario, true);') -and
      $gestionRegistrada.Contains('ResolverEtapaInicial(') -and $gestionRegistrada.Contains('Autorizar(db, venta, usuario, "ANALISIS")') -and
      -not $gestionRegistrada.Contains('Transferir(') -and $gestionRegistrada.Contains('if (soloProcesar)') -and
      $gestionRegistrada.Contains('ExigirCondicionesPago(db, venta, orden);') -and
      $gestionRegistrada.Contains('PrepararCartera(') -and $gestionRegistrada.Contains('PrepararOportunidad(') -and
      $gestionRegistrada.Contains('valorRecuperable, valorServicio, observacion, null, usuario);')
Assert-Check $c6 "C-6" "PROCESAR avanza localmente a Ordenes Aceptadas y conserva condiciones de pago, cartera, oportunidad e importes."

# C-7: Ingreso del numero de tramite SRI no esta bloqueado por Cobranza ni ExigirCondicionesPago
$c7 = -not ($gestionServiceCs -match 'ExigirEtapa\(orden, "ORDENES_ACEPTADAS"\);\s*ExigirCondicionesPago') -and
      $ascxCs.Contains('btnSeguimiento.Enabled = true;')
Assert-Check $c7 "C-7" "El ingreso de tramite SRI y pase a seguimiento no exige pago previo de Cobranza."

# C-8: Venta no se considera definitiva sin resolucion favorable y nota de credito
$c8 = $gestionServiceCs.Contains('public static bool EsVentaDefinitiva(int ventaId)') -and
      $gestionServiceCs.Contains('if (formaPago == "NOTA DE CREDITO")') -and
      $gestionServiceCs.Contains('return numeroNotaCredito.Length >= 3;')
Assert-Check $c8 "C-8" "La regla de venta definitiva verifica estrictamente resolucion valida y nota de credito registrada."

# C-9: PrincipalFlujoDev no cierra ventas de renta sin resolucion
$c9 = $principalFlujoCs.Contains('if (tipo == "RENTA")') -and
      $principalFlujoCs.Contains('return fechaResolucion != null;')
Assert-Check $c9 "C-9" "PrincipalFlujoDev no actualiza ventas de renta como vendido=true sin fecha de resolucion."

# C-10: Cobranza y condiciones de pago preservadas al final en finalizacion
$c10 = $gestionServiceCs.Contains('ValidarRequisitosFinalizacion(seguimiento);') -and
       $gestionServiceCs.Contains('FinalizarInterno(seguimiento, usuario);') -and
       $gestionServiceCs -match 'ExigirCondicionesPago\(db, venta, orden\);\s*db\.Database\.ExecuteSqlCommand\(@"UPDATE dbo\.GTSEGUIMIENTOTRAMITES SET estadoCrm=''FINALIZADO'''
Assert-Check $c10 "C-10" "Cobranza y exigencia de condiciones de pago se mantienen al final previo al cierre coordinado."

Write-Host "================================================================================"
Write-Host "RESULTADO: 10 / 10 PRUEBAS SATISFACTORIAS EN SECUENCIA COMERCIAL DEVOLUCIONES."
Write-Host "================================================================================"
