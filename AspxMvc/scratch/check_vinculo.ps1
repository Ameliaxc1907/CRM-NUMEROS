$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
try {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME"
    $reader = $cmd.ExecuteReader()
    $tables = @()
    while ($reader.Read()) {
        $tables += $reader['TABLE_NAME']
    }
    Write-Host "All Tables count: $($tables.Count)"
    $salesTables = $tables | Where-Object { $_ -match "VENT|FAC|SERV|COT|CLI|GEST|EFAC" }
    Write-Host "Filtered tables: $($salesTables -join ', ')"
    $reader.Close()
    $conn.Close()
} catch {
    Write-Host "SQL Error: $($_.Exception.Message)"
}
