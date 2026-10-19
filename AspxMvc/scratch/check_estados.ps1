$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
try {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "SELECT idEstadoProc, descripcion FROM GTESTADOPROCESO ORDER BY idEstadoProc"
    $reader = $cmd.ExecuteReader()
    while ($reader.Read()) {
        Write-Host "Estado $($reader['idEstadoProc']): $($reader['descripcion'])"
    }
    $reader.Close()
    $conn.Close()
} catch {
    Write-Host "SQL Error: $($_.Exception.Message)"
}
