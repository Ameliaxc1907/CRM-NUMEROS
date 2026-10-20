$path = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\VentasFlujoService.cs"
$code = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

$oldBlock = @'
        internal static void PrepararVentaNueva(int idVenta, int idEmisor, string estadoOrdenDevolucion)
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
                            idVenta, idEmisor, estadoOrdenDevolucion);
                    return;
                }

                if (esDevolucion)
                {
                    GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(
                        idVenta, idEmisor, estadoOrdenDevolucion);
                    return;
                }
'@

$newBlock = @'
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

$codeNorm = $code -replace "`r`n", "`n"
$oldBlockNorm = $oldBlock -replace "`r`n", "`n"
$newBlockNorm = $newBlock -replace "`r`n", "`n"

if ($codeNorm.Contains($oldBlockNorm)) {
    $codeNorm = $codeNorm.Replace($oldBlockNorm, $newBlockNorm)
    $final = $codeNorm -replace "`n", "`r`n"
    [System.IO.File]::WriteAllText($path, $final, [System.Text.Encoding]::UTF8)
    Write-Output "VentasFlujoService.cs updated successfully."
} else {
    throw "oldBlock not found in VentasFlujoService.cs"
}
