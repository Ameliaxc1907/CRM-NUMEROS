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
    Assert-OrdenesRule (-not (Invoke-OrdenesRule 'RequierePagoPrevio' @($true,1,'CONTADO'))) 'Grupo 1 conserva crédito.'
    foreach ($condicion in @('CONTADO','CREDITO','SIN ANTICIPO','')) {
        Assert-OrdenesRule (Invoke-OrdenesRule 'RequierePagoPrevio' @($true,2,$condicion)) 'Grupo 2 requiere pago completo.'
    }
    Assert-OrdenesRule (Invoke-OrdenesRule 'RequierePagoPrevio' @($false,2,'CONTADO')) 'Otros servicios: contado.'
    Assert-OrdenesRule (-not (Invoke-OrdenesRule 'RequierePagoPrevio' @($false,2,'CREDITO'))) 'Otros servicios conservan crédito.'
    Assert-OrdenesRule (-not (Invoke-OrdenesRule 'RequierePagoPrevio' @($false,2,'SIN ANTICIPO'))) 'No imponer Grupo 2 a otros servicios.'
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
    foreach ($perfil in @(0,1,2,3,4,5,7,8,10,13,14,99)) {
        foreach ($area in @('ANALISIS','COMERCIAL','SERVICIO_CLIENTE','COBRANZA')) {
            $esperado = $perfil -in @(1,7,13) -or ($area -eq 'ANALISIS' -and $perfil -in @(4,10)) -or ($area -eq 'COMERCIAL' -and $perfil -in @(2,3)) -or ($area -eq 'SERVICIO_CLIENTE' -and $perfil -in @(5,8)) -or ($area -eq 'COBRANZA' -and $perfil -eq 14)
            Assert-OrdenesRule ((Invoke-OrdenesRule 'PerfilDelArea' @($perfil,$area)) -eq $esperado) "Permiso $perfil / $area."
        }
    }
    foreach ($importe in @('3.30','3,30',' 3,30 ')) { Assert-OrdenesRule ((Invoke-OrdenesRule 'Importe' @($importe,$false)) -eq 3.30) 'Importe con coma o punto.' }
    Assert-OrdenesRule ((Invoke-OrdenesRule 'Importe' @('0',$true)) -eq 0) 'Estimación cero válida.'
    foreach ($importe in @('','-1','NaN','1.234','1,000.00','1e3','1; DROP TABLE','10000000000000000')) {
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
    foreach ($ordenesRelative in @('GestionTributaria/GTVENTAS.aspx','GestionTributaria/ordenesdevoluciones.aspx','GestionTributaria/TramitesAnalisis.aspx','GestionTributaria/OrdenesDevueltas.aspx','GestionTributaria/OrdenesDevolucionesGestion.ascx','GestionTributaria/Seguimiento.aspx','GestionTributaria/Cobranza/GestionCartera.aspx','GestionTributaria/Cobranza/RegistroPago.aspx','Controls/AccionesCobranza.ascx','Controls/PeriodicidadServicioInfo.ascx')) {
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
