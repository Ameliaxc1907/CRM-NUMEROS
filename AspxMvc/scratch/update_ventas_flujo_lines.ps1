$path = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\VentasFlujoService.cs"
$lines = [System.IO.File]::ReadAllLines($path, [System.Text.Encoding]::UTF8)

if (-not $lines[45].Contains("internal static void PrepararVentaNueva(int idVenta, int idEmisor, string estadoOrdenDevolucion)")) {
    throw "Line 46 marker mismatch: $($lines[45])"
}
if (-not $lines[77].Contains("}")) {
    throw "Line 78 marker mismatch: $($lines[77])"
}

$replacement = @'
        internal static void PrepararVentaNueva(int idVenta, int idEmisor, string estadoOrdenDevolucion)
        {
            PrepararVentaNueva(idVenta, idEmisor, estadoOrdenDevolucion, null, null);
        }

        internal static void PrepararVentaNueva(int idVenta, int idEmisor, string estadoOrdenDevolucion,
            decimal? valorSaldoFavorEstimado, int? ordenOrigenId = null)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || EsCotizacion(venta))
                    return;
                bool esDevolucion = GestionTributaria.VentaRevisionService.Obtener(idVenta).EsVentaDevoluciones;
                bool requiereAprobacionCoordinador = EsCondicionSinAnticipo(venta);
                if (requiereAprobacionCoordinador)
                {
                    venta.anticipo = 0m;
                    venta.estado = "COORDINADORC";
                    venta.estadoAprobado = EstadoIncompleta;
                    venta.aprobacion = "PENDIENTE COORDINADOR COMERCIAL";
                    string cliente = db.CLIENTES.Where(a => a.codCliente == venta.idCliente)
                        .Select(a => a.nombreRazonSocial).FirstOrDefault() ?? "Cliente";
                    CrearNotificaciones(db, venta.sec, idEmisor, ObtenerCoordinadoresComerciales(db),
                        "Venta sin anticipo pendiente de aprobación, cliente: " + cliente,
                        "VENTAS", null, null);
                    db.SaveChanges();
                    if (esDevolucion)
                        GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(
                            idVenta, idEmisor, estadoOrdenDevolucion, valorSaldoFavorEstimado, ordenOrigenId);
                    return;
                }

                if (esDevolucion)
                {
                    GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(
                        idVenta, idEmisor, estadoOrdenDevolucion, valorSaldoFavorEstimado, ordenOrigenId);
                    return;
                }
'@

$repLines = $replacement -split "`r?`n"
$newLines = New-Object System.Collections.Generic.List[string]

for ($i = 0; $i -lt 45; $i++) { $newLines.Add($lines[$i]) }
foreach ($l in $repLines) { $newLines.Add($l) }
for ($i = 78; $i -lt $lines.Length; $i++) { $newLines.Add($lines[$i]) }

[System.IO.File]::WriteAllLines($path, $newLines.ToArray(), [System.Text.Encoding]::UTF8)
Write-Output "VentasFlujoService.cs successfully updated."
