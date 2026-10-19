$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

# 1. Inserción controlada de la venta en etapa inicial (Gestión Comercial: estadoProceso = 2 PENDIENTE)
$cmd = $conn.CreateCommand()
$cmd.CommandText = @"
INSERT INTO GTCLIENTESSERVICIOS (
    idCliente, idServicio, periodicidad, fechaRegistro, FechaVenta, FechaEntrega,
    idVendedor1, idUser, valor, porcentajeIva, iva, total, anticipo, condicionesPago,
    proceso, aprobacion, estadoAprobado, estadoEliminado, lineaServicio, cantidad,
    idEjecutivoCuenta, Detalle, Especificaciones, estado, estadoProceso, rebaja
) VALUES (
    5411, 134, 1, GETDATE(), CAST(GETDATE() AS DATE), DATEADD(DAY, 2, CAST(GETDATE() AS DATE)),
    75, 1, 335.00, 15.00, 50.25, 385.25, 385.25, '1',
    '2026', 'AUTORIZADO', 'APROBADO', 'NO', 'TRIBUTARIA', 1,
    82, 'Proveedor de facturación electrónica: Efact - Caso de prueba local',
    'Prueba local del flujo comercial y facturación electrónica Efact',
    'PROCESADO', 2, '0'
);
SELECT SCOPE_IDENTITY();
"@

$ventaId = [Convert]::ToInt32($cmd.ExecuteScalar())
Write-Host "Venta de prueba creada con ID: $ventaId"
Write-Host "Etapa inicial: Gestión Comercial (estadoProceso = 2 PENDIENTE, estado = PROCESADO)"

# 2. Avanzar mediante el mecanismo de negocio a Servicio al Cliente (estadoProceso = 10)
# Actualizar a estadoProceso = 10 y registrar en el flujo
$cmd.CommandText = @"
UPDATE GTCLIENTESSERVICIOS 
SET estado = 'PROCESADO', estadoProceso = 10, asignacionUsuario = NULL, fechaAnalisis = NULL 
WHERE sec = @VentaId;

IF NOT EXISTS (SELECT 1 FROM dbo.FacturacionElectronicaGestion WHERE VentaId = @VentaId)
    INSERT INTO dbo.FacturacionElectronicaGestion (VentaId, Estado, ResponsableId, FechaInicio, FechaActualizacion)
    VALUES (@VentaId, 'PENDIENTE', 0, GETDATE(), GETDATE());

INSERT INTO dbo.FacturacionElectronicaGestionHistorial (VentaId, Evento, Detalle, UsuarioId, Fecha)
VALUES (@VentaId, 'ENVIADA', N'Venta enviada desde Gestión Comercial a Servicio al Cliente (Facturación Electrónica).', 1, GETDATE());
"@
$cmd.Parameters.Add((New-Object System.Data.SqlClient.SqlParameter("@VentaId", $ventaId))) | Out-Null
$cmd.ExecuteNonQuery()
Write-Host "Etapa 2 recorrida: Avanzada a Servicio al Cliente (estadoProceso = 10, asignacionUsuario = NULL)"

# 3. Tomar la gestión en Servicio al Cliente (asignar a usuario 54)
$cmd.CommandText = @"
UPDATE GTCLIENTESSERVICIOS 
SET asignacionUsuario = 54, fechaAnalisis = CAST(GETDATE() AS DATE)
WHERE sec = @VentaId;

UPDATE dbo.FacturacionElectronicaGestion 
SET Estado = 'EN_GESTION', ResponsableId = 54, FechaInicio = GETDATE(), FechaActualizacion = GETDATE()
WHERE VentaId = @VentaId;

INSERT INTO dbo.FacturacionElectronicaGestionHistorial (VentaId, Evento, Detalle, UsuarioId, Fecha)
VALUES (@VentaId, 'TOMADA', N'Orden tomada para gestión en E-fact.', 54, GETDATE());
"@
$cmd.ExecuteNonQuery()
Write-Host "Etapa 3 recorrida: Tomada para gestión en Facturación Electrónica por usuario 54 (Estado = EN_GESTION)"

# 4. Verificar estado final y registros creados
$cmd.CommandText = @"
SELECT V.sec, V.idCliente, C.nombreRazonSocial, S.descripcion, V.estado, V.estadoProceso, 
       V.asignacionUsuario, V.valor, V.iva, V.total, G.Estado AS EstadoGestion, G.ResponsableId
FROM GTCLIENTESSERVICIOS V
INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
LEFT JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
WHERE V.sec = @VentaId
"@
$r = $cmd.ExecuteReader()
if ($r.Read()) {
    Write-Host "`n--- RESUMEN DE LA VENTA DE PRUEBA ---"
    Write-Host "VentaId: $($r['sec'])"
    Write-Host "ClienteId: $($r['idCliente']) ($($r['nombreRazonSocial']))"
    Write-Host "Servicio: $($r['descripcion'])"
    Write-Host "Subtotal: $($r['valor']) | IVA: $($r['iva']) | Total: $($r['total'])"
    Write-Host "Estado Venta: $($r['estado']) | estadoProceso: $($r['estadoProceso'])"
    Write-Host "Asignado a: $($r['asignacionUsuario'])"
    Write-Host "Estado Gestión: $($r['EstadoGestion']) | ResponsableId: $($r['ResponsableId'])"
}
$r.Close()

# 5. Comprobar historial creado
$cmd.CommandText = "SELECT Evento, Detalle, UsuarioId, Fecha FROM dbo.FacturacionElectronicaGestionHistorial WHERE VentaId = @VentaId ORDER BY IdHistorial"
$r = $cmd.ExecuteReader()
Write-Host "`n--- HISTORIAL DE GESTION ---"
while ($r.Read()) {
    Write-Host "$($r['Fecha']) | $($r['Evento']) | $($r['Detalle']) | Usuario: $($r['UsuarioId'])"
}
$r.Close()

# 6. Comprobar que NO existen facturas reales ni operaciones en Efact
$cmd.CommandText = "SELECT COUNT(*) FROM dbo.FacturacionElectronicaFacturas WHERE VentaId = @VentaId"
$cantFacturas = $cmd.ExecuteScalar()
$cmd.CommandText = "SELECT COUNT(*) FROM dbo.EfactOperacion WHERE VentaId = @VentaId"
$cantOperaciones = $cmd.ExecuteScalar()
Write-Host "`n--- VERIFICACION DE INOCUIDAD ---"
Write-Host "Facturas emitidas en BD: $cantFacturas (Correcto: 0)"
Write-Host "Operaciones en Efact: $cantOperaciones (Correcto: 0)"

$conn.Close()
