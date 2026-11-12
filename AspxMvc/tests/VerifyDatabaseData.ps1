$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

# 1. Check Cliente 5437
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT idCliente, ruc, nombre, direccion, telefono, celular, correo, representante, identificacionRep, personaNatural FROM dbo.CLIENTES WHERE idCliente = 5437"
$r = $cmd.ExecuteReader()
Write-Output "=== CLIENTE 5437 ==="
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Output "$($r.GetName($i)): $($r.GetValue($i))"
    }
}
$r.Close()

# 2. Check Venta 3153
$cmd.CommandText = "SELECT idVenta, idCliente, idServicio, estado, estadoProceso, proceso, obligadoContabilidadIva, bancoDevolucion, tipoCuentaDevolucion, numeroCuentaDevolucion FROM dbo.GTCLIENTESSERVICIOS WHERE idVenta = 3153"
$r = $cmd.ExecuteReader()
Write-Output "`n=== VENTA 3153 ==="
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Output "$($r.GetName($i)): $($r.GetValue($i))"
    }
}
$r.Close()

# 3. Check Orden 1027
$cmd.CommandText = "SELECT idOrden, idVenta, idCliente, estado, servicio, fechaInicio, fechaFin FROM dbo.GTORDENDEVOLUCIONES WHERE idOrden = 1027"
$r = $cmd.ExecuteReader()
Write-Output "`n=== ORDEN 1027 ==="
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Output "$($r.GetName($i)): $($r.GetValue($i))"
    }
}
$r.Close()

# 4. Check F104 periods for Orden 1027
$cmd.CommandText = "SELECT ordenId, periodo, casilla609, casilla615, casilla617 FROM dbo.GT_ARRASTRE_F104 WHERE ordenId = 1027 ORDER BY periodo"
$r = $cmd.ExecuteReader()
Write-Output "`n=== PERIODOS F104 ORDEN 1027 ==="
while ($r.Read()) {
    Write-Output "Periodo: $($r['periodo']), C609: $($r['casilla609']), C615: $($r['casilla615']), C617: $($r['casilla617'])"
}
$r.Close()

# 5. Check Comprobantes for Orden 1027
$cmd.CommandText = "SELECT COUNT(*) as TotalComp, SUM(montoRetenido) as TotalRet FROM dbo.GT_ARRASTRE_COMPROBANTES WHERE ordenId = 1027"
$r = $cmd.ExecuteReader()
Write-Output "`n=== COMPROBANTES ORDEN 1027 ==="
while ($r.Read()) {
    Write-Output "Total: $($r['TotalComp']), MontoRet: $($r['TotalRet'])"
}
$r.Close()

$conn.Close()
