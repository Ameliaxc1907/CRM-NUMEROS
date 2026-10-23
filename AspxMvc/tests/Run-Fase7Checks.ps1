param([switch]$SkipBuild, [switch]$StaticOnly, [switch]$CompileOnly, [switch]$RunDynamic)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not $StaticOnly -and -not $SkipBuild) {
    & $msbuild (Join-Path $root 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'Compilacion Debug fallida.' }
}
$liq = Get-Content (Join-Path $root 'GestionTributaria/DevolucionLiquidacionService.cs') -Raw
$dal = Get-Content (Join-Path $root 'Clases/CobranzaDataAccess.cs') -Raw
$ui = Get-Content (Join-Path $root 'GestionTributaria/LiquidacionDevoluciones.aspx.cs') -Raw
$docs = Get-Content (Join-Path $root 'GestionTributaria/LiquidacionDocumentoService.cs') -Raw
$gestion = Get-Content (Join-Path $root 'GestionTributaria/OrdenesDevolucionesGestionService.cs') -Raw
$control = Get-Content (Join-Path $root 'GestionTributaria/OrdenesDevolucionesGestion.ascx.cs') -Raw
$documental = Get-Content (Join-Path $root 'GestionTributaria/DevolucionDocumentalService.cs') -Raw
$res = Get-Content (Join-Path $root 'GestionTributaria/ResolucionDefinitivaService.cs') -Raw
$inicio = $dal.IndexOf('internal int RegistrarPago(')
$fin = $dal.IndexOf('public int ', $inicio + 10)
$core = $dal.Substring($inicio, $fin-$inicio)
$passed = 0
function Check([bool]$ok, [string]$nombre) {
    if (-not $ok) { throw "FALLO ESTATICO: $nombre" }
    $script:passed++
    Write-Output "OK [ESTATICA] $nombre"
}
Check ($liq.Contains('ObtenerResolucionFinanciera(cn, tx') -and $liq.Contains('ExigirVentaHonorarios(cn, tx, fila)')) 'Instantanea y correspondencia con la venta en compuertas'
Check ($liq.Contains('ObtenerIvaVenta(cn, tx, idVenta)') -and $liq.Contains('decimal.Round(baseImponible * porcentajeIva / 100m, 2)')) 'IVA desde venta y redondeo nativo'
Check ($liq.Contains('@subtotal", resolucion.NetoSri-total')) 'Subtotal descuenta base mas IVA'
Check ($liq.Contains('tasaIva.ToString("F2"') -and $liq.Contains('total.ToString("F2"')) 'Huella incluye tasa IVA y total'
Check ($liq.Contains('La liquidación histórica') -and $liq.Contains('fila[columna] == DBNull.Value')) 'Historicos incompletos se bloquean'
Check ($liq.Contains('Base anterior venta:') -and $liq.Contains('Base nueva') -and $liq.Contains('RegistrarEvento(cn, tx, idTramite')) 'Auditoria de base original y nueva dentro de transaccion'
Check ($liq.Contains('Convert.ToString(anterior["Estado"]) != "PENDIENTE"')) 'Edicion restringida al borrador'
Check ($liq.Contains('ValidarClienteDocumentoCartera(idCliente,') -and $liq.Contains('AND IdCliente = @idCliente') -and $core.Contains('AND IdCliente=@IdCliente')) 'Pertenencia en compensacion y actualizaciones nativas'
Check ($liq.Contains('documentos.Add(item.IdDocumentoCartera)') -and $liq.Contains('WITH(UPDLOCK,HOLDLOCK) WHERE LiquidacionId')) 'Duplicados y bloqueo de detalle'
Check ($liq.Contains('deudasOrdenadas.Sort(') -and $liq.Contains('WITH (UPDLOCK, ROWLOCK)')) 'Orden de bloqueo de deudas'
Check ($liq.Contains('RegistrarPago(cn, tx,') -and -not $liq.Contains('INSERT INTO dbo.CobranzaPago')) 'Compensaciones usan pagos nativos, retencion no inserta pagos'
Check ($core.Contains('AplicarPagoACuotas(') -and $core.Contains('RegistrarBitacora(connection, transaction') -and $core.Contains('INSERT INTO dbo.CobranzaGestion')) 'Pago compartido conserva cuotas y auditoria nativas'
Check (-not $core.Contains('.Commit(') -and -not $core.Contains('BeginTransaction(') -and -not $core.Contains('SincronizarDocumentos(')) 'Pago compartido no confirma ni sincroniza fuera del llamador'
Check ($liq.Contains('ConfirmarOperacionFinanciera(tx)') -and $liq.Contains('confirmación financiera es incierta')) 'Mensaje de commit incierto sin reintentos automaticos'
Check ($liq.Contains('ObtenerSaldoCliente(cn, tx') -and $liq.Contains('Existen deudas pendientes del cliente')) 'Cierre sin cartera comprueba deudas bajo bloqueo'
Check ($dal.Contains('VentaConRetencionSql("documento.IdOrigen")') -and $core.Contains('ExigirVentaSinRetencion(')) 'Reserva provisional en listado y entrada de pagos'
foreach ($archivo in @('PagosDistribucion.aspx.cs','PagosDistribucionEdit.aspx.cs')) {
    $legacy = Get-Content (Join-Path $root ("GestionTributaria/"+$archivo)) -Raw
    Check ($legacy.Contains('ExigirVentaSinRetencion(') -and $legacy.Contains('db.Database.BeginTransaction()') -and $legacy.Contains('tx.Commit()')) ("Cobro legacy protegido: "+$archivo)
}
Check ($dal.Contains('ExigirVentaSinRetencion(connection, transaction, venta)')) 'Acuerdo inicial exige venta sin retencion'
Check ($dal.Contains("WHERE liquidacion.Estado='PAGADA' GROUP BY detalle.IdDocumentoCartera") -and $dal.Contains('b.MontoCondonado')) 'Sincronizacion conserva condonaciones ya registradas'
Check ($ui.Contains('ObtenerCarteraLiquidacion(idLiq, idTramite, usuario)') -and $liq.Contains('ObtenerDocumentosPendientesPago(cliente, false, false)')) 'Lectura de gestion sin sincronizacion global'
Check ($gestion.Contains("'ORDENES_ACEPTADAS','EN_SEGUIMIENTO'") -and $control.Contains('LiquidacionDevoluciones.aspx?idTramite=')) 'Acceso a liquidacion desde gestion'
Check ($docs.Contains('PorcentajeIvaHonorarios') -and $docs.Contains('TotalHonorarios') -and $docs.Contains('retención provisional')) 'Hoja diferencia IVA total y retencion provisional'
Check ($res.Contains('GTResolucionFinancieraValidada') -and $res.Contains('ValidarCoincidenciaFinanciera') -and $documental.Contains('resultado.Faltantes.AddRange(erroresArchivo)') -and $gestion.Contains('TieneComprobanteSriValidado(cn, sqlTx, orden.Id)')) 'Se mantienen guardas documentales y financieras anteriores'
Write-Output "FASE7_STATIC_OK: $passed comprobaciones de fuente; no prueba BD, concurrencia ni UI."
if ($StaticOnly) { return }
$testRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$testDir = [IO.Path]::GetFullPath((Join-Path $testRoot ('crm_fase7_'+[Guid]::NewGuid().ToString('N'))))
if (-not $testDir.StartsWith($testRoot,[StringComparison]::OrdinalIgnoreCase)) { throw 'Ruta temporal no valida.' }
[void][IO.Directory]::CreateDirectory($testDir)
try {
    $exe = Join-Path $testDir 'Fase7Checks.exe'
    & $csc /nologo /target:exe /main:Fase7Checks "/out:$exe" "/reference:$(Join-Path $root 'bin/AspxMvc.dll')" /reference:System.Data.dll /reference:System.Web.dll (Join-Path $PSScriptRoot 'Fase5Checks.cs') (Join-Path $PSScriptRoot 'Fase6Checks.cs') (Join-Path $PSScriptRoot 'Fase7Checks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron compilar las suites Fases 5-7.' }
    Write-Output 'FASE7_CHECKS_COMPILE_OK'
    if ($RunDynamic -and -not $CompileOnly) {
        # Requiere entorno aprobado por Seguridad; no cambia ni elude sus controles.
        & $exe $root
        if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas dinamicas locales.' }
    } else { Write-Output 'Pruebas dinamicas NO ejecutadas; requieren ejecutor aprobado por Seguridad.' }
}
finally {
    try { [IO.Directory]::Delete($testDir,$true) }
    catch { Write-Warning ('No se pudo limpiar el directorio temporal: '+$testDir+'. '+$_.Exception.Message) }
}