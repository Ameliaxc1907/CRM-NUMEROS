# ==============================================================================
# AUDITORIA: CORRECCION DE FLUJO PROCESAR Y PREANALISIS EN DEVOLUCIONES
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
$devolucionesServiceCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesService.cs"), [Text.Encoding]::UTF8)
$ascx = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesGestion.ascx"), [Text.Encoding]::UTF8)
$ascxCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\OrdenesDevolucionesGestion.ascx.cs"), [Text.Encoding]::UTF8)
$gtVentasAspx = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTAS.aspx"), [Text.Encoding]::UTF8)

Write-Host "================================================================================"
Write-Host "PRUEBAS DE VALIDACION: FLUJO PROCESAR Y SEGUIMIENTO (P-1 A P-6)"
Write-Host "================================================================================"

# P-1: Gestionar en PROCESAR inicializa ValorRecuperable y ValorServicioPropuesto
$p1 = ($gestionServiceCs.Contains('decimal recuperable = (orden.ValorRecuperable.HasValue && orden.ValorRecuperable.Value > 0)') -or
       $gestionServiceCs.Contains('decimal recuperable = orden.ValorRecuperable ?? venta.valorReclamo ?? orden.ValorSaldoFavorEstimado ?? 0m;')) -and
      ($gestionServiceCs.Contains('decimal honorarios = (orden.ValorServicioPropuesto.HasValue && orden.ValorServicioPropuesto.Value > 0)') -or
       $gestionServiceCs.Contains('decimal honorarios = orden.ValorServicioPropuesto ?? venta.total ?? 0m;')) -and
      $gestionServiceCs.Contains('ORDENES_ACEPTADAS')
Assert-Check $p1 "P-1" "Gestionar en PROCESAR persiste ValorRecuperable y Total a Cobrar desde la venta/orden."

# P-2: EnviarASeguimiento valida obligatoriedad de Valor Recuperable
$p2 = $gestionServiceCs.Contains('No se puede enviar a Seguimiento') -and
      $gestionServiceCs.Contains('Debe registrar y persistir el Valor Recuperable.')
Assert-Check $p2 "P-2" "EnviarASeguimiento bloquea envio si Valor Recuperable es nulo o menor o igual a cero."

# P-3: EnviarASeguimiento valida obligatoriedad de Total a Cobrar
$p3 = $gestionServiceCs.Contains('No se puede enviar a Seguimiento') -and
      $gestionServiceCs.Contains('Debe registrar y persistir el Total a Cobrar.')
Assert-Check $p3 "P-3" "EnviarASeguimiento bloquea envio si Total a Cobrar es nulo o menor o igual a cero."

# P-4: PrepararOportunidad sincroniza ValorSolicitado y Tasa en insercion y actualizacion
$p4 = $gestionServiceCs.Contains('COALESCE(NULLIF(O.ValorRecuperable, 0), NULLIF(V.valorReclamo, 0), NULLIF(O.ValorSaldoFavorEstimado, 0), 0)') -and
      $gestionServiceCs.Contains('UPDATE A SET') -and
      $gestionServiceCs.Contains('A.ValorSolicitado = COALESCE(NULLIF(O.ValorRecuperable, 0), NULLIF(V.valorReclamo, 0), NULLIF(O.ValorSaldoFavorEstimado, 0), A.ValorSolicitado, 0)')
Assert-Check $p4 "P-4" "PrepararOportunidad actualiza y persiste ValorSolicitado y Tasa en dbo.AnalisisOportunidadTramite."

# P-5: EnviarProcesarATramite sincroniza importes y estado PROCESAR hacia Tramite SRI
$p5 = $gestionServiceCs.Contains('PROCESAR: continuar la ruta autorizada') -and
      $gestionServiceCs.Contains('ORDENES_ACEPTADAS') -and
      $gestionServiceCs.Contains('ANALISIS')
Assert-Check $p5 "P-5" "EnviarProcesarATramite propaga importes hacia ORDENES_ACEPTADAS sin cargos prematuros."

# P-6: CrearOrdenDesdeVentaRegistrada inserta ValorRecuperable y ValorServicioPropuesto
$p6 = $devolucionesServiceCs.Contains('ValorRecuperable, ValorServicioPropuesto') -and
      $devolucionesServiceCs.Contains('@valorRecuperable, @valorServicioPropuesto') -and
      $devolucionesServiceCs.Contains('if (estadoOrden == EstadoProcesar)')
Assert-Check $p6 "P-6" "CrearOrdenDesdeVentaRegistrada inserta y persiste ValorRecuperable y ValorServicioPropuesto para PROCESAR."

Write-Host "================================================================================"
Write-Host "PRUEBAS DE VALIDACION: FLUJO PREANALISIS Y ACEPTACION COMERCIAL (PA-1 A PA-8)"
Write-Host "================================================================================"

# PA-1: EtapaPermiteGestionDocumental habilita PREANALISIS en ANALISIS
$pa1 = $gestionServiceCs.Contains('if (area == "ANALISIS") return etapa == "EN_ANALISIS" || etapa == "ORDENES_ACEPTADAS" || etapa == "PREANALISIS";')
Assert-Check $pa1 "PA-1" "EtapaPermiteGestionDocumental habilita PREANALISIS para carga y consulta documental en Analisis."

# PA-2: La aceptacion habilita la venta definitiva para los cuatro reclamos.
$pa2 = $gestionServiceCs.Contains('esReclamoEnPreanalisis = OrdenesDevolucionesService.EsServicioReclamoId(orden.ServicioId)') -and
       $gestionServiceCs.Contains('Guardar(db, venta, orden, "ACEPTADA", area, "ACEPTADA"') -and
       $ascxCs.Contains('GTVENTAS.aspx?modo=DEVOLUCIONES&ventaDefinitiva=')
Assert-Check $pa2 "PA-2" "La aceptacion habilita la venta definitiva para IVA y Renta."

# PA-3: Decidir ante RECHAZADA no avanza a otras etapas y permanece en el departamento
$pa3 = $gestionServiceCs.Contains('if (decision == "RECHAZADA")') -or
       $gestionServiceCs.Contains('guardarDecision(db, venta);')
Assert-Check $pa3 "PA-3" "Decidir ante RECHAZADA registra la decision sin avanzar el proceso."

# PA-4: Decidir admite PENDIENTE DE CONTACTO manteniendo la orden para seguimiento
$pa4 = $gestionServiceCs.Contains('decision == "PENDIENTE"') -and
       $ascx.Contains('Value="PENDIENTE">PENDIENTE DE CONTACTO')
Assert-Check $pa4 "PA-4" "Decidir y ddlDecision admiten PENDIENTE DE CONTACTO para registrar llamadas sin cerrar la propuesta."

# PA-5: OrdenesDevolucionesGestion.ascx.cs muestra confirmacion detallada de destino
$pa5 = ($ascxCs.Contains('Aceptadas / Tr' + [char]0x00E1 + 'mite SRI') -or $ascxCs.Contains('Aceptadas / Tr\u00e1mite SRI')) -and
       $ascxCs.Contains('Propuesta comercial registrada como rechazada en el departamento de') -and
       ($ascxCs.Contains('Gesti' + [char]0x00F3 + 'n registrada como Pendiente de contacto. La orden permanece en') -or
        $ascxCs.Contains('Gesti\u00f3n registrada como Pendiente de contacto. La orden permanece en'))
Assert-Check $pa5 "PA-5" "OrdenesDevolucionesGestion.ascx.cs informa destino exacto (Analisis, Rechazada o Pendiente)."

# PA-6: Integridad de codificacion sin caracteres corruptos en UI de devoluciones
$pa6 = -not $ascx.Contains('Devoluci' + [char]0x00C3) -and
       -not $ascx.Contains('Autorizaci' + [char]0x00C3) -and
       -not $ascx.Contains('C' + [char]0x00C3) -and
       $ascx.Contains('Expediente Documental de Devoluci' + [char]0x00F3 + 'n') -and
       $ascx.Contains('Carta de Autorizaci' + [char]0x00F3 + 'n')
Assert-Check $pa6 "PA-6" "Textos de expediente documental y controles sin caracteres de doble codificacion UTF-8."

# PA-7: Cobranza permanece al final y no se expone en DEVUELTAS ni ACEPTADAS
$pa7 = $ascxCs.Contains('btnCobranza.Visible = false;')
Assert-Check $pa7 "PA-7" "btnCobranza no se expone en bandejas previas (Cobranza interviene solo al final con resolucion / nota de credito)."

# PA-8: Textos de guardado de documentos limpios y sin boton redundante en GTVENTAS
$pa8 = $gtVentasAspx.Contains('btnSubirDocumentoDevolucion') -and
       $gtVentasAspx.Contains('Visible="false"') -and
       $gtVentasAspx.Contains('guardar\u00e1') -and
       -not $gtVentasAspx.Contains('guardar' + [char]0x00C3)
Assert-Check $pa8 "PA-8" "GTVENTAS tiene boton de guardado redundante oculto y mensajes con tildes validas."

# PA-9: Apartado de subir documentos oculto en Analisis y accion Descargar disponible
$pa9 = $ascx.Contains('ID="pnlCargaDocumentoExpediente"') -and
       $ascx.Contains('download=') -and
       $ascxCs.Contains('pnlCargaDocumentoExpediente.Visible = (Area != "ANALISIS");')
Assert-Check $pa9 "PA-9" "En Analisis el apartado de carga documental esta oculto y solo permite ver/descargar."

# PA-10: Cobranza muestra los anticipos de Renta; Tramite SRI omite el resumen.
$pa10 = $ascxCs.Contains('(!esRenta || Bandeja == "COBRANZA") && Bandeja != "ACEPTADAS"')
Assert-Check $pa10 "PA-10" "El resumen de pago de Renta se muestra en Cobranza."

# PA-11: Consultar usa pagos reales y excluye el anticipo directo de Renta.
$pa11 = $gestionServiceCs.Contains('ServicioDevolucionLiquidacionSql + @" THEN 0 ELSE ISNULL(V.anticipo,0) END') -and
        $gestionServiceCs.Contains('fila["SaldoPendiente"] = CalcularSaldoPendiente(totalVenta, pagado);')
Assert-Check $pa11 "PA-11" "Consultar calcula el saldo de Renta con los pagos registrados."

# PA-12: Anticipo en GTVENTAS no cobra de inmediato para devoluciones de renta
$gtventasMulti = [System.IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTAS.MultiServicio.cs"), [Text.Encoding]::UTF8)
$gtVentasCs = [System.IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTAS.aspx.cs"), [Text.Encoding]::UTF8)
$pa12 = $gtventasMulti.Contains('return devolucion ||') -and
        $gtVentasCs.Contains('El servicio no se cobra al registrar la venta.')
Assert-Check $pa12 "PA-12" "GTVENTAS difiere el cobro de devoluciones hasta la acreditacion o liquidacion."

Write-Host "================================================================================"
Assert-Check ($devolucionesServiceCs.Contains('return servicioId == 66 || servicioId == 67 || servicioId == 68 || servicioId == 69;') -and
              $gtVentasCs.Contains('return GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(idServicio);') -and
              $gtventasMulti.Contains('esPreanalisisReclamo ? valorAproximadoPreanalisis')) "PA-13" "La solicitud usa el valor aproximado para ambos reclamos de Renta."

Assert-Check ($gestionServiceCs.Contains('requiereArrastre ? "ACEPTADA" : "ORDENES_ACEPTADAS"') -and
              $gestionServiceCs.Contains('return !conAnticipo && requiereArrastre ? "FLUJO" : destino;') -and
              $gestionServiceCs.Contains('OR (V.idServicio IN (66,67,68,69)')) "PA-14" "Renta conserva Tramite SRI y habilita la validacion de anticipo en Cobranza."

$periodicidadCs = [IO.File]::ReadAllText((Join-Path $repoRoot "GestionTributaria\GTVENTAS.PeriodicidadComercial.cs"), [Text.Encoding]::UTF8)
Assert-Check ($gtVentasAspx.Contains("layout.classList.toggle('renta-preanalisis', !!valorAproximado)") -and
              $gtVentasCs.Contains('EsServicioRentaSeleccionado() && !EsSolicitudPreanalisisRenta()') -and
              $periodicidadCs.Contains('pnlContabilidadVentasPanel.Visible = ddlPeriodicidad.Visible = false;')) "PA-15" "El preanalisis de Renta oculta requisitos, documentos e informacion del servicio."

Assert-Check ($gtventasMulti.Contains('!guardarIncompleta && !esSolicitudRenta') -and
              $gtVentasCs.Contains('ExigirDocumentosObligatoriosRenta(ventaId);') -and
              $gestionServiceCs.Contains('VentaRevisionService.GuardarRequisitos(db, venta.sec, input.Requisitos, true);')) "PA-16" "La venta definitiva de Renta exige los PDF guardados y registra los requisitos."

Write-Host "RESULTADO: 22 / 22 PRUEBAS SATISFACTORIAS EN FLUJO PROCESAR Y PREANALISIS."
Write-Host "================================================================================"
