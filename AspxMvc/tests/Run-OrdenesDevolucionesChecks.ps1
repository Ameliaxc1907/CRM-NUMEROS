param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$ordenesRoot = Split-Path $PSScriptRoot -Parent
$ordenesCompiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$ordenesTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_ordenes_checks_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $ordenesTemp | Out-Null
try {
    if (-not $SkipBuild) {
        & 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe' (Join-Path $ordenesRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
        if ($LASTEXITCODE -ne 0) { throw 'La compilación Debug falló.' }
    }
    $ordenesBin = Join-Path $ordenesTemp 'bin'
    New-Item -ItemType Directory -Path $ordenesBin | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $ordenesRoot 'bin') -Filter *.dll | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $ordenesBin }
    $ordenesAssembly = [Reflection.Assembly]::LoadFrom((Join-Path $ordenesRoot 'bin/AspxMvc.dll'))
    $ordenesService = $ordenesAssembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService', $true)
    $ordenesFlags = [Reflection.BindingFlags]'Static,NonPublic'
    $ordenesChecks = 0
    function Invoke-OrdenesRule($nombre, [object[]]$argumentos) {
        try { return $ordenesService.GetMethod($nombre,$ordenesFlags).Invoke($null,$argumentos) }
        catch [Reflection.TargetInvocationException] { throw $_.Exception.InnerException }
    }
    function Assert-OrdenesRule([bool]$resultado, $mensaje) {
        if (-not $resultado) { throw $mensaje }
        $script:ordenesChecks++
    }
    foreach ($condicion in @('1',' 1 ','CONTADO',' contado ')) {
        Assert-OrdenesRule (Invoke-OrdenesRule 'RequierePagoPrevio' @($false,2,$condicion)) 'Contado exige pago previo con el código guardado o la descripción anterior.'
    }
    foreach ($condicion in @('2','3','CREDITO','SIN ANTICIPO','',$null)) {
        Assert-OrdenesRule (-not (Invoke-OrdenesRule 'RequierePagoPrevio' @($false,2,$condicion))) 'Otros servicios conservan crédito y sin anticipo.'
    }
    foreach ($condicion in @('1','2','3','CONTADO','CREDITO','SIN ANTICIPO','',$null)) {
        Assert-OrdenesRule (-not (Invoke-OrdenesRule 'RequierePagoPrevio' @($true,1,$condicion))) 'Grupo 1 no exige pago previo.'
        Assert-OrdenesRule (Invoke-OrdenesRule 'RequierePagoPrevio' @($true,2,$condicion)) 'Grupo 2 requiere pago completo.'
    }
    foreach ($condicion in @('2',' 2 ','CREDITO',' credito ')) {
        foreach ($casoCredito in @(
            @(100,0,$false), @(100,49.99,$false), @(100,50,$true), @(100,75,$true),
            @(115,57.49,$false), @(115,57.50,$true), @(115,115,$true),
            @(0,0,$false), @(0,50,$false), @(-100,50,$false), @(100,-1,$false),
            @(0.01,0,$false), @(0.01,0.01,$true)
        )) {
            $resultadoCredito = Invoke-OrdenesRule 'CumpleAnticipoCredito' @($false,$condicion,[decimal]$casoCredito[0],[decimal]$casoCredito[1])
            Assert-OrdenesRule ($resultadoCredito -eq $casoCredito[2]) 'Crédito: total positivo y anticipo/pago confirmado mínimo del 50 %.'
            Assert-OrdenesRule (Invoke-OrdenesRule 'CumpleAnticipoCredito' @($true,$condicion,[decimal]$casoCredito[0],[decimal]$casoCredito[1])) 'Tercera Edad conserva sus reglas específicas de grupo.'
        }
    }
    foreach ($condicion in @('1','3','CONTADO','SIN ANTICIPO','',$null)) {
        Assert-OrdenesRule (Invoke-OrdenesRule 'CumpleAnticipoCredito' @($false,$condicion,[decimal]100,[decimal]0)) 'El mínimo de crédito no sustituye la validación de contado ni la autorización sin anticipo.'
    }
    foreach ($casoAnticipo in @(
        @('DEVOLUCION IVA TERCERA EDAD',2,57.50,0),
        @('DEVOLUCION IVA TERCERA EDAD',2,20,0),
        @('DEVOLUCION IVA TERCERA EDAD',2,0,0),
        @('DEVOLUCION IVA TERCERA EDAD',1,57.50,57.50),
        @('RECLAMO DE IVA NATURALES',2,57.50,57.50),
        @('FACTURACION ELECTRONICA',2,57.50,57.50)
    )) {
        Assert-OrdenesRule ((Invoke-OrdenesRule 'AnticipoAplicable' @([string]$casoAnticipo[0],[int]$casoAnticipo[1],[decimal]$casoAnticipo[2])) -eq [decimal]$casoAnticipo[3]) 'Solo Grupo 2 Tercera Edad requiere confirmar el anticipo en Cobranza.'
    }
    foreach ($casoSaldo in @(@(100,0,100),@(100,50,50),@(100,75,25),@(100,100,0),@(100,150,0),@(115,57.50,57.50),@(0,0,0))) {
        Assert-OrdenesRule ((Invoke-OrdenesRule 'CalcularSaldoPendiente' @([decimal]$casoSaldo[0],[decimal]$casoSaldo[1])) -eq [decimal]$casoSaldo[2]) 'El saldo descuenta anticipo y pagos una sola vez, sin quedar negativo.'
    }
    foreach ($perfil in @(0,1,2,3,4,5,7,8,10,13,14,99)) {
        foreach ($responsable in @($null,0,18,22)) {
            $esperado = $perfil -in @(1,7,13) -or ($perfil -in @(4,10) -and ($perfil -eq 4 -or -not $responsable -or $responsable -eq 18))
            Assert-OrdenesRule ((Invoke-OrdenesRule 'PuedeGestionarAnalisis' @($perfil,18,$responsable)) -eq $esperado) "Responsabilidad de Análisis: perfil $perfil / asignado $responsable."
        }
        foreach ($area in @('ANALISIS','COMERCIAL','SERVICIO_CLIENTE','COBRANZA')) {
            $esperado = $perfil -in @(1,7,13) -or ($area -eq 'ANALISIS' -and $perfil -in @(4,10)) -or ($area -eq 'COMERCIAL' -and $perfil -in @(2,3)) -or ($area -eq 'SERVICIO_CLIENTE' -and $perfil -in @(5,8)) -or ($area -eq 'COBRANZA' -and $perfil -eq 14)
            Assert-OrdenesRule ((Invoke-OrdenesRule 'PerfilDelArea' @($perfil,$area)) -eq $esperado) "Permiso $perfil / $area."
        }
    }
    Assert-OrdenesRule (-not (Invoke-OrdenesRule 'PuedeGestionarAnalisis' @(1,0,$null))) 'Una identidad inválida no obtiene el permiso global.'
    foreach ($proceso in @(2,6)) {
        Assert-OrdenesRule ((Invoke-OrdenesRule 'ResolverEtapaInicial' @('PROCESAR',$proceso,$null,$true)) -eq 'ORDENES_ACEPTADAS') 'PROCESAR avanza dentro de Analisis a Ordenes Aceptadas, incluido el estado 6 del proceso 1429.'
        Assert-OrdenesRule ((Invoke-OrdenesRule 'ResolverEtapaInicial' @('PROCESAR',$proceso,$null,$false)) -eq 'ORDENES_ACEPTADAS') 'Gestionar conserva el destino de las ordenes PROCESAR.'
        Assert-OrdenesRule ((Invoke-OrdenesRule 'ResolverEtapaInicial' @('PREANALISIS',$proceso,$null,$false)) -eq 'EN_ANALISIS') 'PREANALISIS conserva su bandeja inicial.'
    }
    $rechazosEtapa = @(
        @('PREANALISIS',6,$null,$true), @('PROCESAR',6,'EN_ANALISIS',$true),
        @('PROCESAR',6,'ORDENES_ACEPTADAS',$true), @('PROCESAR',6,'EN_SEGUIMIENTO',$true),
        @('PROCESAR',6,'FINALIZADA',$true), @('CANCELAR',6,$null,$false),
        @('FINALIZADO',6,$null,$false), @('OTRO',6,$null,$false)
    )
    foreach ($proceso in @(0,1,3,7,10,11)) { $rechazosEtapa += ,@('PROCESAR',$proceso,$null,$true) }
    foreach ($caso in $rechazosEtapa) {
        $rechazado = $false
        try { [void](Invoke-OrdenesRule 'ResolverEtapaInicial' $caso) } catch [InvalidOperationException] { $rechazado = $true }
        Assert-OrdenesRule $rechazado 'No avanza una orden ya gestionada, de otro departamento o con un estado no permitido.'
    }
    foreach ($importe in @('3.30','3,30',' 3,30 ')) { Assert-OrdenesRule ((Invoke-OrdenesRule 'Importe' @($importe,$false)) -eq 3.30) 'Importe con coma o punto.' }
    foreach ($caso in @(
        @('7,480.37',[decimal]7480.37), @('7.480,37',[decimal]7480.37),
        @(' 7,480.37 ',[decimal]7480.37), @('1,000.00',[decimal]1000),
        @('1.000,00',[decimal]1000), @('1,234,567.89',[decimal]1234567.89),
        @('1.234.567,89',[decimal]1234567.89), @('9,999,999,999,999,999.99',[decimal]'9999999999999999.99')
    )) {
        Assert-OrdenesRule ((Invoke-OrdenesRule 'Importe' @($caso[0],$false)) -eq $caso[1]) ('El importe copiado de Excel conserva miles y centavos exactos: ' + $caso[0])
    }
    Assert-OrdenesRule ((Invoke-OrdenesRule 'Importe' @('0',$true)) -eq 0) 'Estimación cero válida.'
    foreach ($importe in @('','-1','NaN','1.234','1e3','1; DROP TABLE','10000000000000000',
        '7,48.37','7.48,37','7,480.371','7.480,371','1,23,456.78','1.23.456,78','99,999,999,999,999,999.99')) {
        $rechazado = $false
        try { [void](Invoke-OrdenesRule 'Importe' @($importe,$true)) } catch [InvalidOperationException] { $rechazado = $true }
        Assert-OrdenesRule $rechazado 'Rechazar importe inválido.'
    }
    $rechazado = $false
    try { [void](Invoke-OrdenesRule 'Importe' @('0',$false)) } catch [InvalidOperationException] { $rechazado = $true }
    Assert-OrdenesRule $rechazado 'Valor a cobrar positivo.'
    Write-Output "$ordenesChecks comprobaciones de reglas y validación correctas. Sin conexiones ni escrituras SQL."
    # Compilación de las vistas afectadas en una aplicación aislada, sin Global.asax ni conexiones de BD.
    $ordenesMaster = @'
<%@ Master Language="C#" %>
<html><head runat="server"><asp:ContentPlaceHolder ID="head" runat="server" /></head><body><form runat="server"><asp:ScriptManager runat="server" /><asp:ContentPlaceHolder ID="MainContent" runat="server" /></form></body></html>
'@
    [IO.File]::WriteAllText((Join-Path $ordenesTemp 'Site1.Master'), $ordenesMaster)
    $ordenesConfig = @'
<configuration><system.web><compilation debug="true" targetFramework="4.7.2"/><httpRuntime targetFramework="4.7.2"/><pages><controls><add tagPrefix="telerik" namespace="Telerik.Web.UI" assembly="Telerik.Web.UI"/></controls></pages></system.web></configuration>
'@
    [IO.File]::WriteAllText((Join-Path $ordenesTemp 'Web.config'), $ordenesConfig)
    foreach ($ordenesRelative in @('GestionTributaria/GTVENTAS.aspx','GestionTributaria/VentaElectronicaDatos.ascx','GestionTributaria/ordenesdevoluciones.aspx','GestionTributaria/TramitesAnalisis.aspx','GestionTributaria/OrdenesDevueltas.aspx','GestionTributaria/OrdenesDevolucionesGestion.ascx','GestionTributaria/Seguimiento.aspx','GestionTributaria/Cobranza/GestionCartera.aspx','GestionTributaria/Cobranza/RegistroPago.aspx','Controls/AccionesCobranza.ascx','Controls/PeriodicidadServicioInfo.ascx','Controls/FirmaElectronicaVentaPanel.ascx')) {
        $ordenesTarget = Join-Path $ordenesTemp $ordenesRelative
        [void][IO.Directory]::CreateDirectory((Split-Path $ordenesTarget -Parent))
        Copy-Item -LiteralPath (Join-Path $ordenesRoot $ordenesRelative) -Destination $ordenesTarget
    }
    & (Join-Path $ordenesCompiler 'aspnet_compiler.exe') -v /crm_ordenes_checks -p $ordenesTemp
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de vistas ASP.NET.' }
    Write-Output 'Vistas ASP.NET compiladas correctamente en entorno aislado. No se ejecutó SQL.'
}
finally {
    # El directorio tiene un nombre único y se comprueba su ubicación antes de limpiar.
    $ordenesTempResolved = [IO.Path]::GetFullPath($ordenesTemp)
    $ordenesTempBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (-not $ordenesTempResolved.StartsWith($ordenesTempBase, [StringComparison]::OrdinalIgnoreCase) -or (Split-Path $ordenesTempResolved -Leaf) -notlike 'crm_ordenes_checks_*') { throw 'Ruta temporal inesperada.' }
    Get-ChildItem -LiteralPath $ordenesTemp -File -Recurse | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
    Get-ChildItem -LiteralPath $ordenesTemp -Directory -Recurse | Sort-Object { $_.FullName.Length } -Descending | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
    Remove-Item -LiteralPath $ordenesTemp
}
