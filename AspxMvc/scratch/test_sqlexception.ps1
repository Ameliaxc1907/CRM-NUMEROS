$sqlErrorType = [System.Data.SqlClient.SqlError]
$sqlErrorCollType = [System.Data.SqlClient.SqlErrorCollection]
$sqlExType = [System.Data.SqlClient.SqlException]

$errorCtor = $sqlErrorType.GetConstructors([Reflection.BindingFlags]'NonPublic,Instance') | Where-Object { $_.GetParameters().Length -eq 7 }
$sqlError = $errorCtor.Invoke(@([int]51301, [byte]1, [byte]16, 'SRV', 'Error de trigger de duplicados', 'TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo', 1))

$collCtor = $sqlErrorCollType.GetConstructors([Reflection.BindingFlags]'NonPublic,Instance')[0]
$coll = $collCtor.Invoke(@())
$addMethod = $sqlErrorCollType.GetMethod('Add', [Reflection.BindingFlags]'NonPublic,Instance')
$addMethod.Invoke($coll, @($sqlError))

$exMethod = $sqlExType.GetMethod('CreateException', [Reflection.BindingFlags]'Static,NonPublic', $null, @($sqlErrorCollType, [string]), $null)
$sqlEx = $exMethod.Invoke($null, @($coll, '11.0.0'))

Write-Output ("SqlException Number: " + $sqlEx.Number)
Write-Output ("SqlException Message: " + $sqlEx.Message)
