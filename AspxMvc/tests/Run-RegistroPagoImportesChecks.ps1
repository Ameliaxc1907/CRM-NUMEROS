$ErrorActionPreference = 'Stop'
$pagoDll = Join-Path (Split-Path $PSScriptRoot -Parent) 'bin/AspxMvc.dll'
$pagoChecks = '$pagoDll = ''' + $pagoDll.Replace("'", "''") + "'`n" + @'
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web
$assembly = [Reflection.Assembly]::LoadFrom($pagoDll)
$pagina = $assembly.GetType('AspxMvc.GestionTributaria.Cobranza.RegistroPago',$true)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$parse = $pagina.GetMethod('TryLeerMonto',$flags)
$leer = $pagina.GetMethod('LeerDecimal',$flags)
$cultureInicial = [Threading.Thread]::CurrentThread.CurrentCulture
$checks = 0
try {
    foreach ($cultura in @('es-EC','es-ES','en-US')) {
        [Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::GetCultureInfo($cultura)
        foreach ($caso in @(@('57.5',57.50),@('57.50',57.50),@('57,50',57.50),@('37.50',37.50),@('37,50',37.50),@('20',20),@(' 37,50 ',37.50))) {
            $argumentos = [object[]]@([string]$caso[0],[decimal]0)
            if (-not $parse.Invoke($null,$argumentos) -or $argumentos[1] -ne [decimal]$caso[1]) { throw "Importe incorrecto: $($caso[0]) / $cultura" }
            $checks++
        }
        foreach ($texto in @('','abc','1,000.00','1.000,00','1e3','$57.50')) {
            $argumentos = [object[]]@($texto,[decimal]0)
            if ($parse.Invoke($null,$argumentos)) { throw "No se debe aceptar: $texto" }
            $checks++
        }
        foreach ($valor in @([decimal]37.50,'37.50','37,50')) {
            if ($leer.Invoke($null,[object[]]@($valor)) -ne [decimal]37.50) { throw "Lectura incorrecta de pago global/saldo: $cultura" }
            $checks++
        }
    }
    Write-Output "$checks comprobaciones de importes correctas. Sin conexiones ni escrituras SQL."
}
finally { [Threading.Thread]::CurrentThread.CurrentCulture = $cultureInicial }
'@
& "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command $pagoChecks
if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones de importes.' }
