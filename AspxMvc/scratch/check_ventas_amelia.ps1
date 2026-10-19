$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
try {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = @"
SELECT V.sec, V.idCliente, V.idServicio, S.descripcion AS Servicio, V.estado, V.estadoProceso, 
       EP.descripcion AS DescEstadoProceso, V.fechaVenta, V.fechaRegistro, V.total, V.Detalle, V.idUser
FROM GTCLIENTESSERVICIOS V
LEFT JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
LEFT JOIN GTESTADOPROCESO EP ON EP.idEstadoProc = V.estadoProceso
WHERE V.idCliente = 5411
ORDER BY V.sec DESC
"@
    $reader = $cmd.ExecuteReader()
    $count = 0
    while ($reader.Read()) {
        $count++
        Write-Host "Venta sec=$($reader['sec']), Servicio=$($reader['Servicio']), Estado=$($reader['estado']), EstadoProc=$($reader['estadoProceso']) ($($reader['DescEstadoProceso'])), Fecha=$($reader['fechaVenta']), Total=$($reader['total']), Detalle=$($reader['Detalle'])"
    }
    if ($count -eq 0) {
        Write-Host "No sales found for codCliente 5411."
    }
    $reader.Close()
    $conn.Close()
} catch {
    Write-Host "SQL Error: $($_.Exception.Message)"
}
