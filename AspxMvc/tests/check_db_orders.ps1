Add-Type -AssemblyName System.Data
$connStr = "Data Source=JJARA;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT Id, VentaId, Estado, ValorRecuperable FROM GTORDENESDEVOLUCIONES WHERE Id IN (1025, 1027)"
$reader = $cmd.ExecuteReader()
while ($reader.Read()) {
    Write-Host "Orden: $($reader['Id']) | VentaId: $($reader['VentaId']) | Estado: $($reader['Estado']) | Valor: $($reader['ValorRecuperable'])"
}
$reader.Close()
$conn.Close()
