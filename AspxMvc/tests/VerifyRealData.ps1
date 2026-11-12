$connStr = 'Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;'
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

# 1. CLIENTES 5437
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT codCliente, numeroIdentificacion, nombreRazonSocial, direccion, telefonoConvencional, celular, correo, representante, identificacionRep, personaNatural FROM dbo.CLIENTES WHERE codCliente = 5437"
$r = $cmd.ExecuteReader()
Write-Output "=== 1. CLIENTE 5437 ==="
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Output "$($r.GetName($i)): $($r.GetValue($i))"
    }
}
$r.Close()

# 2. GTCLIENTESSERVICIOS 3153
$cmd.CommandText = "SELECT sec, idCliente, idServicio, estado, estadoProceso, proceso, ObligadoContabilidadIva FROM dbo.GTCLIENTESSERVICIOS WHERE sec = 3153"
$r = $cmd.ExecuteReader()
Write-Output "`n=== 2. VENTA 3153 ==="
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Output "$($r.GetName($i)): $($r.GetValue($i))"
    }
}
$r.Close()

# 3. GTORDENESDEVOLUCIONES
$cmd.CommandText = "SELECT * FROM dbo.GTORDENESDEVOLUCIONES WHERE idOrden = 1027"
$r = $cmd.ExecuteReader()
Write-Output "`n=== 3. ORDEN 1027 ==="
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Output "$($r.GetName($i)): $($r.GetValue($i))"
    }
}
$r.Close()

# 4. GTArrastreIvaPeriodo
$cmd.CommandText = "SELECT ordenId, periodo, casilla609, casilla615, casilla617 FROM dbo.GTArrastreIvaPeriodo WHERE ordenId = 1027 ORDER BY periodo"
$r = $cmd.ExecuteReader()
Write-Output "`n=== 4. PERIODOS ARRASTRE ORDEN 1027 ==="
while ($r.Read()) {
    Write-Output "Periodo: $($r['periodo']), C609: $($r['casilla609']), C615: $($r['casilla615']), C617: $($r['casilla617'])"
}
$r.Close()

# 5. GTArrastreIvaComprobante
$cmd.CommandText = "SELECT COUNT(*) as TotalComp, SUM(montoRetenidoIva) as TotalRet, SUM(montoAprobadoIva) as TotalAprob FROM dbo.GTArrastreIvaComprobante WHERE ordenId = 1027"
$r = $cmd.ExecuteReader()
Write-Output "`n=== 5. COMPROBANTES ORDEN 1027 ==="
while ($r.Read()) {
    Write-Output "Total: $($r['TotalComp']), MontoRet: $($r['TotalRet']), TotalAprob: $($r['TotalAprob'])"
}
$r.Close()

$conn.Close()
