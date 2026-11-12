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

# 3. GTORDENESDEVOLUCIONES 1027
$cmd.CommandText = "SELECT Id, VentaId, Estado, FechaDesde, FechaHasta, ValorRecuperable, ValorSaldoFavorEstimado FROM dbo.GTORDENESDEVOLUCIONES WHERE Id = 1027"
$r = $cmd.ExecuteReader()
Write-Output "`n=== 3. ORDEN 1027 ==="
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Output "$($r.GetName($i)): $($r.GetValue($i))"
    }
}
$r.Close()

# 4. GTArrastreIvaPeriodo
$cmd.CommandText = "SELECT OrdenId, Anio, Mes, Dec609, Dec615, Dec617, EsVersionVigente FROM dbo.GTArrastreIvaPeriodo WHERE OrdenId = 1027 ORDER BY Anio, Mes"
$r = $cmd.ExecuteReader()
Write-Output "`n=== 4. PERIODOS ARRASTRE ORDEN 1027 ==="
$c609Total = 0
while ($r.Read()) {
    Write-Output "Anio: $($r['Anio']), Mes: $($r['Mes']), C609: $($r['Dec609']), C615: $($r['Dec615']), C617: $($r['Dec617']), Vigente: $($r['EsVersionVigente'])"
    $c609Total += [decimal]$r['Dec609']
}
Write-Output "Total Casilla 609: $c609Total"
$r.Close()

# 5. GTArrastreIvaComprobante
$cmd.CommandText = "SELECT COUNT(*) as TotalComp, SUM(ValorRetenidoTotal) as TotalRet, EstadoAuditoria FROM dbo.GTArrastreIvaComprobante WHERE OrdenId = 1027 GROUP BY EstadoAuditoria"
$r = $cmd.ExecuteReader()
Write-Output "`n=== 5. COMPROBANTES ORDEN 1027 ==="
while ($r.Read()) {
    Write-Output "Estado: $($r['EstadoAuditoria']), Cantidad: $($r['TotalComp']), TotalRet: $($r['TotalRet'])"
}
$r.Close()

$conn.Close()
