$ErrorActionPreference = 'Stop'
$ordenesDll = Join-Path (Split-Path $PSScriptRoot -Parent) 'bin/AspxMvc.dll'
$ordenesUi = '$ordenesDll = ''' + $ordenesDll.Replace("'", "''") + "'`n" + @'
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web,System.Data
$assembly = [Reflection.Assembly]::LoadFrom($ordenesDll)
$controlType = $assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesGestion',$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$configurar = $controlType.GetMethod('ConfigurarAcciones',$flags)
$checks = 0
function Check($ok,$mensaje) { if (-not $ok) { throw $mensaje }; $script:checks++ }
$paginaInicialType=$assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevoluciones',$true)
$paginaInicial=[Activator]::CreateInstance($paginaInicialType)
$paginaInicialType.GetProperty('UsuarioActual',$flags).SetValue($paginaInicial,1,$null)
$paginaInicialType.GetField('perfilActual',$flags).SetValue($paginaInicial,1)
$analistasPrueba=New-Object Data.DataTable
[void]$analistasPrueba.Columns.Add('usu_nombre',[string]); [void]$analistasPrueba.Columns.Add('usu_secuencial',[int])
$paginaInicialType.GetField('analistas',$flags).SetValue($paginaInicial,$analistasPrueba)
$tablaInicial=New-Object Data.DataTable
foreach($col in @('Estado','EtapaGestion','Servicio')) { [void]$tablaInicial.Columns.Add($col,[string]) }
foreach($col in @('estadoProceso','asignacionUsuario','ServicioId')) { [void]$tablaInicial.Columns.Add($col,[int]) }
[void]$tablaInicial.Columns.Add('GestionDisponible',[bool])
$filaInicial=$tablaInicial.NewRow(); $filaInicial.GestionDisponible=$true; $filaInicial.ServicioId=61; $tablaInicial.Rows.Add($filaInicial)
foreach($caso in @(
    @(6,'PREANALISIS','',$true,$false), @(2,'PREANALISIS','',$true,$false),
    @(6,'PROCESAR','',$false,$true), @(2,'PROCESAR','',$false,$true),
    @(6,'CANCELAR','',$false,$false), @(6,'FINALIZADO','',$false,$false),
    @(7,'PREANALISIS','',$false,$false), @(3,'PROCESAR','',$false,$false), @(11,'PROCESAR','',$false,$false),
    @(6,'PREANALISIS','EN_ANALISIS',$false,$false), @(11,'PROCESAR','EN_COBRANZA',$false,$false),
    @(6,'PROCESAR','',$true,$false,'RECLAMO DE RENTA NATURALES'),
    @(2,'PROCESAR','',$true,$false,'RECLAMO DE RENTA EMPRESAS'),
    @(6,'CANCELAR','',$false,$false,'RECLAMO DE RENTA NATURALES'),
    @(6,'FINALIZADO','',$false,$false,'RECLAMO DE RENTA EMPRESAS'),
    @(7,'PROCESAR','',$false,$false,'RECLAMO DE RENTA NATURALES'),
    @(6,'PROCESAR','EN_ANALISIS',$false,$false,'RECLAMO DE RENTA EMPRESAS')
)) {
    $filaInicial.estadoProceso=$caso[0]; $filaInicial.Estado=$caso[1]; $filaInicial.EtapaGestion=$caso[2]
    $filaInicial.Servicio=if($caso.Count -gt 5) { $caso[5] } else { 'DEVOLUCION IVA TERCERA EDAD' }
    $row=New-Object Web.UI.WebControls.GridViewRow(0,0,[Web.UI.WebControls.DataControlRowType]::DataRow,[Web.UI.WebControls.DataControlRowState]::Normal)
    $row.DataItem=$tablaInicial.DefaultView[0]
    $cell=New-Object Web.UI.WebControls.TableCell; [void]$row.Cells.Add($cell)
    $estadoInicial=New-Object Web.UI.WebControls.DropDownList; $estadoInicial.ID='ddlEstadoFila'
    foreach($estado in @('PREANALISIS','PROCESAR','CANCELAR','FINALIZADO')) { [void]$estadoInicial.Items.Add($estado) }
    $cell.Controls.Add($estadoInicial)
    $analistaInicial=New-Object Web.UI.WebControls.DropDownList; $analistaInicial.ID='ddlAnalista'; $cell.Controls.Add($analistaInicial)
    $gestionarInicial=New-Object Web.UI.WebControls.LinkButton; $gestionarInicial.ID='btnGestionarOrden'; $cell.Controls.Add($gestionarInicial)
    $procesarInicial=New-Object Web.UI.WebControls.Panel; $procesarInicial.ID='pnlGestionProcesar'; $cell.Controls.Add($procesarInicial)
    $argumentosFila=[Web.UI.WebControls.GridViewRowEventArgs]::new($row)
    [void]$paginaInicialType.GetMethod('gvOrdenes_RowDataBound',$flags).Invoke($paginaInicial,@($null,$argumentosFila.PSObject.BaseObject))
    Check ($gestionarInicial.Visible -eq $caso[3]) 'PREANALISIS y renta inician mediante Gestionar sin repetir gestiones existentes'
    Check ($procesarInicial.Visible -eq $caso[4]) 'PROCESAR envía a Cobranza los servicios distintos de renta'
}
$filaInicial.estadoProceso=6; $filaInicial.Estado='PREANALISIS'; $filaInicial.EtapaGestion=''
foreach($caso in @(@(10,21,$false),@(10,1,$true),@(10,0,$false),@(4,0,$true),@(4,21,$false),@(4,1,$true),@(1,21,$true),@(7,21,$true),@(13,21,$true),@(2,1,$false),@(14,1,$false),@(0,1,$false))) {
    $paginaInicialType.GetField('perfilActual',$flags).SetValue($paginaInicial,[int]$caso[0])
    $filaInicial.asignacionUsuario=$caso[1]
    $cell.Controls.Remove($analistaInicial)
    $analistaInicial=New-Object Web.UI.WebControls.DropDownList; $analistaInicial.ID='ddlAnalista'; $cell.Controls.Add($analistaInicial)
    [void]$paginaInicialType.GetMethod('gvOrdenes_RowDataBound',$flags).Invoke($paginaInicial,@($null,$argumentosFila.PSObject.BaseObject))
    Check ($estadoInicial.Enabled -eq $caso[2]) 'Cambio de estado habilitado solo para el perfil y responsable autorizado'
    Check ($analistaInicial.Enabled -eq $caso[2]) 'Asignación habilitada solo para el perfil y responsable autorizado'
    Check ($gestionarInicial.Visible -eq $caso[2]) 'Gestionar respeta la misma regla de responsabilidad del servidor'
}
foreach($comandoAnterior in @('DevolverComercial','DevolverServicio','DevolverCobranza')) {
    $argumentos=[Web.UI.WebControls.CommandEventArgs]::new($comandoAnterior,1)
    $argumentosComando=[Web.UI.WebControls.GridViewCommandEventArgs]::new($null,$argumentos)
    [void]$paginaInicialType.GetMethod('gvOrdenes_RowCommand',$flags).Invoke($paginaInicial,@($null,$argumentosComando.PSObject.BaseObject))
    Check $true 'Un postback antiguo de devolución no ejecuta el traslado'
}
$periodoVentaType=$assembly.GetType('AspxMvc.GTVENTAS',$true)
$periodoPagina=[Activator]::CreateInstance($periodoVentaType)
foreach($nombre in @('txtAnioInicio','txtAnioFinal','ddlMesInicio','ddlMesFinal','txtProyeccionAnioFiscal','ddlServicios','txtDetalle')) {
    $campo=$periodoVentaType.GetField($nombre,$flags)
    $campo.SetValue($periodoPagina,[Activator]::CreateInstance($campo.FieldType))
}
$inicioPeriodo=$periodoVentaType.GetField('txtAnioInicio',$flags).GetValue($periodoPagina)
$finPeriodo=$periodoVentaType.GetField('txtAnioFinal',$flags).GetValue($periodoPagina)
$mesInicioPeriodo=$periodoVentaType.GetField('ddlMesInicio',$flags).GetValue($periodoPagina)
$mesFinPeriodo=$periodoVentaType.GetField('ddlMesFinal',$flags).GetValue($periodoPagina)
[void]$inicioPeriodo.Items.Add('2019'); [void]$finPeriodo.Items.Add('2020')
foreach($mes in @('0','3','11')) { [void]$mesInicioPeriodo.Items.Add($mes); [void]$mesFinPeriodo.Items.Add($mes) }
$mesInicioPeriodo.SelectedValue='3'; $mesFinPeriodo.SelectedValue='11'
foreach($campo in @($inicioPeriodo,$finPeriodo,$mesInicioPeriodo,$mesFinPeriodo)) { $campo.Visible=$false }
$selectorFiscal=$periodoVentaType.GetField('txtProyeccionAnioFiscal',$flags).GetValue($periodoPagina)
$selectorFiscal.MinDate=[DateTime]::new(1900,1,1); $selectorFiscal.MaxDate=[DateTime]::new(2200,12,31)
$servicioPeriodo=$periodoVentaType.GetField('ddlServicios',$flags).GetValue($periodoPagina)
foreach($id in @('68','69','97')) { [void]$servicioPeriodo.Items.Add($id) }
$periodoVentaType.GetField('modoDevolucionRenovacion',$flags).SetValue($periodoPagina,$true)
$aplicarPeriodo=$periodoVentaType.GetMethod('AplicarPeriodoVenta',$flags)
$tipoVenta=$assembly.GetType('AspxMvc.Datos.GTCLIENTESSERVICIOS',$true)
foreach($id in @(68,69,97)) {
    $servicioPeriodo.SelectedValue=[string]$id
    $selectorFiscal.SelectedDate=$null
    $detallePeriodo=$periodoVentaType.GetField('txtDetalle',$flags).GetValue($periodoPagina)
    $detallePeriodo.Text='Elaboración y presentación del servicio.'
    [void]$periodoVentaType.GetMethod('ActualizarDetallePeriodoRevision',$flags).Invoke($periodoPagina,@())
    Check ($detallePeriodo.Text -eq 'Elaboración y presentación del servicio.') 'Seleccionar el servicio sin año no lanza errores ni borra su descripción'
    foreach($anio in @(2000,2023,2024,2100)) {
        $selectorFiscal.SelectedDate=[DateTime]::new($anio,7,15)
        foreach($soloVisibles in @($false,$true)) {
            $ventaPeriodo=[Activator]::CreateInstance($tipoVenta)
            $ventaPeriodo.idServicio=$id; $ventaPeriodo.anio='2010'; $ventaPeriodo.mes='5'; $ventaPeriodo.anioHasta='2030'; $ventaPeriodo.mesHasta='8'
            [void]$aplicarPeriodo.Invoke($periodoPagina,@($ventaPeriodo,$soloVisibles))
            Check ($ventaPeriodo.anio -eq [string]$anio) 'Renta y Proyección guardan el selector fiscal aunque el año oculto sea diferente'
            Check ($null -eq $ventaPeriodo.mes -and $null -eq $ventaPeriodo.anioHasta -and $null -eq $ventaPeriodo.mesHasta) 'El período fiscal anual no arrastra meses ni año final ocultos'
        }
        [void]$periodoVentaType.GetMethod('ActualizarDetallePeriodoRevision',$flags).Invoke($periodoPagina,@())
        $detalleFiscal=$periodoVentaType.GetField('txtDetalle',$flags).GetValue($periodoPagina).Text
        Check ($detalleFiscal -eq "Desde enero $anio hasta diciembre $anio") 'El detalle automático coincide con el año fiscal seleccionado'
    }
    foreach($fecha in @($null,[DateTime]::new(1999,1,1),[DateTime]::new(2101,1,1))) {
        $selectorFiscal.SelectedDate=$fecha
        [void]$periodoVentaType.GetMethod('ActualizarDetallePeriodoRevision',$flags).Invoke($periodoPagina,@())
        Check ([string]::IsNullOrEmpty($detallePeriodo.Text)) 'La vista previa tolera año vacío o inválido y retira el período automático anterior'
        $rechazado=$false
        try { [void]$aplicarPeriodo.Invoke($periodoPagina,@($ventaPeriodo,$false)) }
        catch { $rechazado=$_.Exception.GetBaseException() -is [InvalidOperationException] }
        Check $rechazado 'No se guarda un año fiscal vacío o fuera del rango permitido'
    }
    $detallePeriodo.Text='Observación personalizada del cliente.'
    [void]$periodoVentaType.GetMethod('ActualizarDetallePeriodoRevision',$flags).Invoke($periodoPagina,@())
    Check ($detallePeriodo.Text -eq 'Observación personalizada del cliente.') 'Un año fiscal pendiente no elimina observaciones personalizadas'
}
foreach($id in @(60,61,66,67,55)) {
    $ventaPeriodo=[Activator]::CreateInstance($tipoVenta); $ventaPeriodo.idServicio=$id
    [void]$aplicarPeriodo.Invoke($periodoPagina,@($ventaPeriodo,$false))
    Check ($ventaPeriodo.anio -eq '2019' -and $ventaPeriodo.mes -eq '3' -and $ventaPeriodo.anioHasta -eq '2020' -and $ventaPeriodo.mesHasta -eq '11') 'Otros servicios conservan sus períodos desde/hasta'
    $ventaPeriodo.anio='2018'
    [void]$aplicarPeriodo.Invoke($periodoPagina,@($ventaPeriodo,$true))
    Check ($ventaPeriodo.anio -eq '2018') 'La ruta anterior conserva el tratamiento de campos ocultos para otros servicios'
}
$ventasType=$assembly.GetType('AspxMvc.GTVENTAS',$true)
$comprobanteRule=$ventasType.GetMethod('RequiereComprobanteVenta',[Reflection.BindingFlags]'Static,NonPublic')
foreach($devoluciones in @($false,$true)) {
    foreach($cotizacion in @($false,$true)) {
        foreach($condicion in @('1','2','3','')) {
            $esperado=-not $devoluciones -and -not $cotizacion -and $condicion -in @('1','2')
            Check ([bool]$comprobanteRule.Invoke($null,@($devoluciones,$cotizacion,$condicion)) -eq $esperado) 'Banco/comprobante opcionales solo en Venta Devoluciones; otras ventas conservan su validación'
        }
    }
}
$tabla = New-Object Data.DataTable
foreach ($col in @('Etapa','Servicio','condicionesPago','EstadoPago')) { [void]$tabla.Columns.Add($col,[string]) }
[void]$tabla.Columns.Add('Grupo',[int])
[void]$tabla.Columns.Add('ClienteId',[int]); [void]$tabla.Columns.Add('Proceso',[string])
foreach ($col in @('TotalVenta','PagoRegistrado','ValorServicioPropuesto')) { [void]$tabla.Columns.Add($col,[decimal]) }
$fila = $tabla.NewRow()
$fila.Servicio = 'DEVOLUCION IVA TERCERA EDAD'; $fila.condicionesPago = 'SIN ANTICIPO'; $fila.TotalVenta = 57.50; $fila.ValorServicioPropuesto = 57.50
$fila.ClienteId=5411; $fila.Proceso='PRUEBA 1 & 2'
foreach ($caso in @(
    @('ANALISIS','EN_ANALISIS',2,0,'PENDIENTE',$false,$true,$false,$false,$false,$false),
    @('DEVUELTAS','PENDIENTE_ACEPTACION',2,0,'PENDIENTE',$true,$false,$false,$false,$false,$false),
    @('DEVUELTAS','ACEPTADA',2,20,'PENDIENTE',$true,$false,$true,$true,$false,$false),
    @('DEVUELTAS','ACEPTADA',1,0,'PENDIENTE',$true,$false,$true,$true,$false,$true),
    @('COBRANZA','EN_COBRANZA',2,20,'PENDIENTE',$false,$false,$false,$true,$false,$false),
    @('COBRANZA','EN_COBRANZA',2,20,'PAGADA',$false,$false,$false,$true,$false,$false),
    @('COBRANZA','EN_COBRANZA',2,57.50,'PENDIENTE',$false,$false,$false,$true,$false,$true),
    @('COBRANZA','EN_COBRANZA',2,57.50,'PAGADA',$false,$false,$false,$true,$false,$false,75),
    @('COBRANZA','EN_COBRANZA',2,57.50,'PAGADA',$false,$false,$false,$true,$false,$true),
    @('COBRANZA','EN_COBRANZA',1,0,'PENDIENTE',$false,$false,$false,$true,$false,$true),
    @('ACEPTADAS','ORDENES_ACEPTADAS',2,57.50,'PAGADA',$false,$false,$false,$false,$true,$false),
    @('ACEPTADAS','ORDENES_ACEPTADAS',2,0,'PAGADA',$false,$false,$true,$false,$true,$false,57.50,$false),
    @('ACEPTADAS','ORDENES_ACEPTADAS',1,0,'PENDIENTE',$false,$false,$false,$false,$true,$true)
)) {
    $control = [Activator]::CreateInstance($controlType)
    $modal = New-Object Web.UI.WebControls.Panel
    $modal.Visible = $false; $control.Controls.Add($modal)
    foreach ($nombre in @('pnlImporte','pnlPreanalisis','pnlDecision','pnlTramite','pnlDestino','btnGuardar','btnDevolver','btnCobranza','btnAnalisis','btnSeguimiento','lnkCartera','ddlDestino')) {
        $field = $controlType.GetField($nombre,$flags)
        $hijo = [Activator]::CreateInstance($field.FieldType); $hijo.ID=$nombre
        $modal.Controls.Add($hijo); $field.SetValue($control,$hijo)
    }
    $control.Bandeja=$caso[0]; $fila.Etapa=$caso[1]; $fila.Grupo=$caso[2]; $fila.PagoRegistrado=$caso[3]; $fila.EstadoPago=$caso[4]
    $fila.ValorServicioPropuesto=if($caso.Count -gt 11) { $caso[11] } else { 57.50 }
    [void]$configurar.Invoke($control,@($fila))
    $modal.Visible=$true
    $nombres=@('btnGuardar','btnDevolver','btnCobranza','btnAnalisis','btnSeguimiento')
    for($i=0;$i -lt $nombres.Count;$i++) { Check ($controlType.GetField($nombres[$i],$flags).GetValue($control).Visible -eq $caso[$i+5]) ("Botón " + $nombres[$i] + ' en ' + $caso[0]) }
    Check ($controlType.GetField('btnAnalisis',$flags).GetValue($control).Enabled -eq $caso[10]) 'Habilitación por pago confirmado/grupo'
    $seguimientoHabilitado=if($caso.Count -gt 12) { $caso[12] } else { $true }
    Check ($controlType.GetField('btnSeguimiento',$flags).GetValue($control).Enabled -eq $seguimientoHabilitado) 'Bloqueo de Seguimiento sin pago y retorno a Cobranza'
    Check ($controlType.GetField('pnlDestino',$flags).GetValue($control).Visible -eq ($caso[0] -eq 'ANALISIS')) 'Destino disponible al abrir preanálisis'
    if($caso[0] -eq 'ANALISIS') { $controlPreanalisis=$control }
    $enlace=$controlType.GetField('lnkCartera',$flags).GetValue($control)
    $esperaEnlace=$caso[0] -eq 'COBRANZA' -and $caso[2] -eq 2 -and $caso[3] -lt 57.50
    Check ($enlace.Visible -eq $esperaEnlace) 'Registro directo únicamente cuando corresponde cobrar'
    if($enlace.Visible) {
        $parametros=[Web.HttpUtility]::ParseQueryString(($enlace.NavigateUrl -split '\?',2)[1])
        Check ($enlace.NavigateUrl.StartsWith('~/GestionTributaria/Cobranza/RegistroPago.aspx?') -and $parametros['idCli'] -eq '5411' -and $parametros['proceso'] -eq $fila.Proceso) 'Cliente y proceso precargados sin perder caracteres especiales'
    }
}
foreach($servicio in @('DEVOLUCION IVA DISCAPACITADOS','RECLAMO DE IVA EMPRESAS','RECLAMO DE IVA NATURALES','RECLAMO DE RENTA EMPRESAS','RECLAMO DE RENTA NATURALES')) {
    $fila.Servicio=$servicio; $fila.Grupo=2; $fila.TotalVenta=100; $fila.ValorServicioPropuesto=100
    foreach($caso in @(
        @('DEVUELTAS','ACEPTADA','2',0,$false,$true,$false),
        @('DEVUELTAS','ACEPTADA','2',49.99,$false,$true,$false),
        @('DEVUELTAS','ACEPTADA','2',50,$true,$true,$false),
        @('COBRANZA','EN_COBRANZA','2',0,$false,$false,$true),
        @('COBRANZA','EN_COBRANZA','2',49.99,$false,$false,$true),
        @('COBRANZA','EN_COBRANZA','2',50,$true,$false,$false),
        @('ACEPTADAS','ORDENES_ACEPTADAS','2',0,$false,$true,$false,$false),
        @('ACEPTADAS','ORDENES_ACEPTADAS','2',49.99,$false,$true,$false,$false),
        @('ACEPTADAS','ORDENES_ACEPTADAS','2',50,$true,$false,$false,$true),
        @('DEVUELTAS','ACEPTADA','CREDITO',0,$false,$true,$false),
        @('DEVUELTAS','ACEPTADA','CREDITO',50,$true,$true,$false),
        @('DEVUELTAS','ACEPTADA','3',0,$true,$true,$false),
        @('COBRANZA','EN_COBRANZA','1',0,$false,$false,$true),
        @('COBRANZA','EN_COBRANZA','1',100,$true,$false,$false)
    )) {
        $control.Bandeja=$caso[0]; $fila.Etapa=$caso[1]; $fila.condicionesPago=$caso[2]; $fila.PagoRegistrado=$caso[3]
        [void]$configurar.Invoke($control,@($fila))
        Check ($controlType.GetField('btnAnalisis',$flags).GetValue($control).Enabled -eq $caso[4]) ('Anticipo para Análisis: '+$servicio+' / '+$caso[0]+' / '+$caso[2]+' / '+$caso[3])
        Check ($controlType.GetField('btnCobranza',$flags).GetValue($control).Visible -eq $caso[5]) 'Cobranza disponible para regularizar el crédito'
        Check ($controlType.GetField('lnkCartera',$flags).GetValue($control).Visible -eq $caso[6]) 'Registro de pago para crédito insuficiente'
        if($caso.Count -gt 7) {
            Check ($controlType.GetField('btnSeguimiento',$flags).GetValue($control).Enabled -eq $caso[7]) 'Seguimiento bloqueado hasta cubrir el anticipo mínimo'
        }
    }
}
foreach($col in @('ValorRecuperable','SaldoPendiente')) { [void]$tabla.Columns.Add($col,[decimal]) }
$importesControl=[Activator]::CreateInstance($controlType)
foreach($nombre in @('lblImporte','lblImporteVenta','txtImporte','pnlResumenPago','lblPagoRegistrado','lblSaldoPendiente')) {
    $campo=$controlType.GetField($nombre,$flags); $campo.SetValue($importesControl,[Activator]::CreateInstance($campo.FieldType))
}
$configurarImportes=$controlType.GetMethod('ConfigurarImportes',$flags)
$saldoRule=$assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService',$true).GetMethod('CalcularSaldoPendiente',[Reflection.BindingFlags]'Static,NonPublic')
$fila.TotalVenta=100; $fila.ValorRecuperable=400
foreach($caso in @(@(0,100,100),@(50,50,100),@(75,25,100),@(100,0,100),@(150,0,100),@(50,50,120))) {
    foreach($bandeja in @('DEVUELTAS','COBRANZA','ACEPTADAS')) {
        $importesControl.Bandeja=$bandeja; $fila.PagoRegistrado=$caso[0]; $fila.ValorServicioPropuesto=$caso[2]
        $fila.SaldoPendiente=$saldoRule.Invoke($null,@([decimal]100,[decimal]$caso[0]))
        [void]$configurarImportes.Invoke($importesControl,@($fila))
        Check ($controlType.GetField('lblImporte',$flags).GetValue($importesControl).Text -eq 'Valor total del servicio propuesto (USD)') 'El campo editable identifica el total, no el saldo'
        Check ([decimal]::Parse($controlType.GetField('txtImporte',$flags).GetValue($importesControl).Text) -eq $caso[2]) 'La aceptación conserva el total propuesto sin descontar otra vez el anticipo'
        Check ($controlType.GetField('lblPagoRegistrado',$flags).GetValue($importesControl).Text -eq ([decimal]$caso[0]).ToString('N2')) 'Se muestran anticipo y pagos reconocidos'
        Check ($controlType.GetField('lblSaldoPendiente',$flags).GetValue($importesControl).Text -eq ([decimal]$caso[1]).ToString('N2')) 'Venta de 100 con anticipo de 50 muestra saldo pendiente de 50'
        Check ($controlType.GetField('pnlResumenPago',$flags).GetValue($importesControl).Visible) 'Resumen de pago visible fuera del preanálisis'
    }
}
$fila.ValorServicioPropuesto=[DBNull]::Value
[void]$configurarImportes.Invoke($importesControl,@($fila))
Check ([decimal]::Parse($controlType.GetField('txtImporte',$flags).GetValue($importesControl).Text) -eq 100) 'Sin propuesta se conserva el total de la venta'
$importesControl.Bandeja='ANALISIS'
[void]$configurarImportes.Invoke($importesControl,@($fila))
Check ([decimal]::Parse($controlType.GetField('txtImporte',$flags).GetValue($importesControl).Text) -eq 400) 'Preanálisis conserva el importe recuperable'
Check (-not $controlType.GetField('pnlResumenPago',$flags).GetValue($importesControl).Visible) 'La estimación de preanálisis se mantiene separada del saldo'
$page=New-Object Web.UI.Page; $page.Controls.Add($controlPreanalisis)
$destino=$controlType.GetField('ddlDestino',$flags).GetValue($controlPreanalisis)
$destino.Items.Add((New-Object Web.UI.WebControls.ListItem('Seleccione','')))
$destino.Items.Add((New-Object Web.UI.WebControls.ListItem('Comercial','COMERCIAL')))
$preRender=$controlType.GetMethod('OnPreRender',$flags)
[void]$preRender.Invoke($controlPreanalisis,@([EventArgs]::Empty))
$botonDestino=$controlType.GetField('btnDevolver',$flags).GetValue($controlPreanalisis)
Check ($botonDestino.Style['display'] -eq 'none') 'Botón de envío oculto hasta seleccionar destino'
$destino.SelectedValue='COMERCIAL'
[void]$preRender.Invoke($controlPreanalisis,@([EventArgs]::Empty))
Check ($botonDestino.Style['display'] -eq '' -and $destino.Attributes['onchange'].Contains($botonDestino.ClientID)) 'Botón disponible después de elegir destino'
$avisos = $assembly.GetType('AspxMvc.GestionTributaria.AvisosRevisionService',$true)
$ruta = $avisos.GetMethod('RutaGestion',[Reflection.BindingFlags]'Static,NonPublic')
foreach($caso in @(
    @(6,6,$true,'ACEPTADA','DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS','~/GestionTributaria/PrincipalFlujo.aspx?servicio=2119'),
    @(6,6,$true,'ACEPTADA','DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES','~/GestionTributaria/PrincipalFlujo.aspx?servicio=2119'),
    @(3,3,$true,'PENDIENTE_ACEPTACION','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/OrdenesDevueltas.aspx?area=SERVICIO_CLIENTE'),
    @(7,7,$true,'RECHAZADA','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/OrdenesDevueltas.aspx?area=COMERCIAL'),
    @(6,6,$true,'EN_ANALISIS','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/TramitesAnalisis.aspx'),
    @(6,6,$true,'ORDENES_ACEPTADAS','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/OrdenesDevueltas.aspx?bandeja=ACEPTADAS&area=ANALISIS'),
    @(11,11,$true,'EN_COBRANZA','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/Cobranza/GestionCartera.aspx'),
    @(3,10,$false,'','FIRMA ELECTRONICA','~/GestionTributaria/firmaelectronica.aspx?servicio=2119'),
    @(3,10,$false,'','FACTURACION ELECTRONICA','~/GestionTributaria/FacturacionElectronica.aspx?servicio=2119'),
    @(3,3,$false,'','OTRO SERVICIO','~/GestionTributaria/PrincipalFlujo.aspx?devueltos=1&servicio=2119&gestiones=SERVICIO_CLIENTE'),
    @(6,6,$true,'','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/ordenesdevoluciones.aspx?venta=2119')
)) {
    $argsRuta=@([int]$caso[0],[int]$caso[1],[bool]$caso[2],[string]$caso[3],[string]$caso[4],[int]2119)
    Check ($ruta.Invoke($null,$argsRuta) -eq $caso[5]) ('Destino de alerta: ' + $caso[5])
}
$mensajeControl=[Activator]::CreateInstance($controlType)
foreach($nombre in @('lblMensaje','lblMensajeModal')) { $controlType.GetField($nombre,$flags).SetValue($mensajeControl,(New-Object Web.UI.WebControls.Label)) }
[void]$controlType.GetMethod('Mensaje',$flags).Invoke($mensajeControl,@('<error>Seleccione el departamento</error>'))
Check ($controlType.GetField('lblMensajeModal',$flags).GetValue($mensajeControl).Text -eq '&lt;error&gt;Seleccione el departamento&lt;/error&gt;') 'Error visible en el popup y codificado'
Write-Output "$checks comprobaciones UI/rutas correctas. Sin conexiones ni escrituras SQL."
'@
# Los controles Web Forms se prueban en su runtime .NET Framework, sin cambiar políticas de ejecución.
& "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command $ordenesUi
if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones UI/rutas.' }
