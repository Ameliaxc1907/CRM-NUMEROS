$dllPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\bin\AspxMvc.dll'
$asm = [System.Reflection.Assembly]::LoadFrom($dllPath)
Write-Host "Assembly loaded: $($asm.FullName)"

# 1. Test ConvertirNumeroALetras
$exportType = $asm.GetType('AspxMvc.GestionTributaria.ArrastreIvaExportService')
$methodLetras = $exportType.GetMethod('ConvertirNumeroALetras', [System.Reflection.BindingFlags]'Public,Static')
$letras1 = $methodLetras.Invoke($null, @([decimal]1250.75))
Write-Host "1250.75 en letras: $letras1"
if ($letras1 -notlike "*MIL DOSCIENTOS CINCUENTA DÓLARES CON 75/100*") {
    throw "Fallo en ConvertirNumeroALetras"
}

# 2. Test CalcularMd5
$methodMd5 = $exportType.GetMethod('CalcularMd5', [System.Reflection.BindingFlags]'Public,Static')
$testBytes = [System.Text.Encoding]::UTF8.GetBytes("Prueba MD5 Contenido")
$hashMd5 = $methodMd5.Invoke($null, [object[]]@(,$testBytes))
Write-Host "MD5 hash prueba: $hashMd5 (Length: $($hashMd5.Length))"
if ($hashMd5.Length -ne 32) {
    throw "Hash MD5 debe tener exactamente 32 caracteres hexadecimales"
}

# 3. Test GenerarDeclaraciones104Csv
$method104 = $exportType.GetMethod('GenerarDeclaraciones104Csv', [System.Reflection.BindingFlags]'Public,Static')
$csvBytes = $method104.Invoke($null, @([int]0, [int]0))
Write-Host "Declaraciones 104 CSV bytes: $($csvBytes.Length)"
if ($csvBytes.Length -lt 20) {
    throw "CSV vacio o invalido"
}

# 4. Test GenerarMayoresContablesExcel
$methodMayores = $exportType.GetMethod('GenerarMayoresContablesExcel', [System.Reflection.BindingFlags]'Public,Static')
$xlsxBytes = $methodMayores.Invoke($null, @([int]0, [int]0))
Write-Host "Mayores Contables Excel bytes: $($xlsxBytes.Length)"
if ($xlsxBytes.Length -lt 500) {
    throw "Excel de Mayores Contables vacio o invalido"
}

# 5. Test DTOs
$modelDtoType = $asm.GetType('AspxMvc.GestionTributaria.ArrastreCartaCdParametrosDto')
$dtoInstance = [Activator]::CreateInstance($modelDtoType)
$dtoInstance.Ciudad = "Guayaquil"
$dtoInstance.MarcaCd = "Maxell"
$dtoInstance.TipoCd = "CD-R"
$dtoInstance.SerieCd = "140924 9999"
Write-Host "DTO Carta CD instanciado correctamente: Marca=$($dtoInstance.MarcaMedio), Serie=$($dtoInstance.SerieMedio)"

# 6. Test GenerarSolicitudDevolucionDocx y GenerarCartaCdDocx
$typesSol = [Type[]]@([int], [int], $asm.GetType('AspxMvc.GestionTributaria.ArrastreSolicitudParametrosDto'), [string], [bool])
$methodSol = $exportType.GetMethod('GenerarSolicitudDevolucionDocx', $typesSol)
$solParamType = $asm.GetType('AspxMvc.GestionTributaria.ArrastreSolicitudParametrosDto')
$solParam = [Activator]::CreateInstance($solParamType)
$solParam.RucSujetoPasivo = '0992345678001'
$solParam.RazonSocial = 'IMPORTADORA EJEMPLO S.A.'
$solParam.MontoSolicitado = [decimal]4520.50
$solParam.InstitucionFinanciera = 'BANCO BOLIVARIANO'
$solParam.NumeroCuenta = '0011223344'
$solParam.TipoCuenta = 'CORRIENTE'
$solParam.Ciudad = 'Guayaquil'

$tplSol = 'c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx'
$solBytes = $methodSol.Invoke($null, @([int]0, [int]0, $solParam, $tplSol, $true))
Write-Host "Solicitud DOCX generada exitosamente. Bytes: $($solBytes.Length)"
if ($solBytes.Length -lt 20000) { throw "Solicitud DOCX generada es muy corta" }

$typesCarta = [Type[]]@([int], [int], $asm.GetType('AspxMvc.GestionTributaria.ArrastreCartaCdParametrosDto'), [string], [bool])
$methodCarta = $exportType.GetMethod('GenerarCartaCdDocx', $typesCarta)
$cartaParamType = $asm.GetType('AspxMvc.GestionTributaria.ArrastreCartaCdParametrosDto')
$cartaParam = [Activator]::CreateInstance($cartaParamType)
$cartaParam.RucSujetoPasivo = '0992345678001'
$cartaParam.RazonSocial = 'IMPORTADORA EJEMPLO S.A.'
$cartaParam.Ciudad = 'Guayaquil'
$cartaParam.MarcaCd = 'Sony'
$cartaParam.TipoCd = 'CD-R'
$cartaParam.SerieCd = '98765 4321'

$tplCarta = 'c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Carta_CD_SRI.docx'
$cartaBytes = $methodCarta.Invoke($null, @([int]0, [int]0, $cartaParam, $tplCarta, $true))
Write-Host "Carta CD DOCX generada exitosamente. Bytes: $($cartaBytes.Length)"
if ($cartaBytes.Length -lt 10000) { throw "Carta CD DOCX generada es muy corta" }

Write-Host "=== TODAS LAS PRUEBAS AUTOMATIZADAS DE REFLEXION COMPLETADAS CON EXITO ==="
