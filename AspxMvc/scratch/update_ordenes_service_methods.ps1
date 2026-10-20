$path = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\OrdenesDevolucionesService.cs"
$code = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)

# -------------------------------------------------------------
# Replace CrearOrden overloads
# -------------------------------------------------------------
$oldCrearOrden = @'
        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, out string numeroCotizacionGenerado)
        {
            return CrearOrden(clienteId, servicioId, proceso, numeroCotizacion, detalle, especificaciones,
                fechaDesde, fechaHasta, fechaEntrega, estadoOrden, usuarioId, 0m, 0m, 0m, 0m, 0m, null, out numeroCotizacionGenerado);
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, decimal valorReclamo, decimal tasa, decimal valor, decimal iva, decimal total,
            string anioFiscal, out string numeroCotizacionGenerado)
        {
            numeroCotizacionGenerado = string.Empty;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es válido.");
            if (fechaDesde.Date > fechaHasta.Date)
                throw new InvalidOperationException("La fecha desde no puede ser posterior a la fecha hasta.");
            if (fechaEntrega.Date < DateTime.Today)
                throw new InvalidOperationException("La fecha de entrega no puede ser anterior a la fecha de venta.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        DataTable cliente = Consultar(conexion, transaccion, @"
SELECT TOP (1) codCliente,idVendedor,idEjecutivoCuenta
FROM CLIENTES WITH (UPDLOCK,HOLDLOCK)
WHERE codCliente=@cliente AND estado='A';", new SqlParameter("@cliente", clienteId));
                        if (cliente.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un cliente activo.");

                        DataTable servicio = Consultar(conexion, transaccion, @"
SELECT TOP (1) idServicio,descripcion
FROM GTSERVICIOS
WHERE idServicio=@servicio AND UPPER(LTRIM(RTRIM(descripcion))) IN (
    'DEVOLUCION IVA DISCAPACITADOS','DEVOLUCION IVA TERCERA EDAD',
    'RECLAMO DE IVA EMPRESAS','RECLAMO DE IVA NATURALES',
    'RECLAMO DE RENTA EMPRESAS','RECLAMO DE RENTA NATURALES');",
                            new SqlParameter("@servicio", servicioId));
                        if (servicio.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un servicio de devolución válido.");

                        proceso = (proceso ?? string.Empty).Trim();
                        if (proceso.Length == 0)
                            throw new InvalidOperationException("Ingrese el número del proceso.");

                        int repetidos = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTCLIENTESSERVICIOS WITH (UPDLOCK,HOLDLOCK) WHERE proceso=@proceso AND ISNULL(estadoEliminado,'NO')<>'SI'",
                            new SqlParameter("@proceso", proceso)), CultureInfo.InvariantCulture);
                        if (repetidos > 0)
                            throw new InvalidOperationException("Ya existe una venta con ese número de proceso.");

                        int vendedor = cliente.Rows[0]["idVendedor"] == DBNull.Value ? 0 : Convert.ToInt32(cliente.Rows[0]["idVendedor"]);
                        object ejecutivo = cliente.Rows[0]["idEjecutivoCuenta"] == DBNull.Value
                            ? (object)DBNull.Value : cliente.Rows[0]["idEjecutivoCuenta"];
                        string nombreServicio = Convert.ToString(servicio.Rows[0]["descripcion"]);
                        DateTime hoy = DateTime.Today;

                        using (SqlCommand comando = new SqlCommand(@"
INSERT INTO GTCLIENTESSERVICIOS
    (idCliente,idServicio,NumCotizacion,fechaRegistro,idVendedor1,FechaVenta,Detalle,
     Especificaciones,FechaEntrega,valor,iva,total,proceso,anticipo,aprobacion,
     estadoProceso,asignacionUsuario,idUser,estadoAprobado,rebaja,anio,mes,
     estado,porcentajeIva,anioHasta,mesHasta,idEjecutivoCuenta,lineaServicio,
     vendido,cantidad,ContratoFirmado,EstadoPago,estadoEliminado,TasaDevolucion,valorReclamo)
OUTPUT INSERTED.sec
VALUES
    (@cliente,@servicio,@cotizacion,@registro,@vendedor,@venta,@detalle,
     @especificaciones,@entrega,@valor,@iva,@total,@proceso,0,'NO REQUIERE APROBACION',
     6,NULL,@usuario,'APROBADO','0',@anio,@mes,
     'PROCESADO',15,@anioHasta,@mesHasta,@ejecutivo,'TRIBUTARIA',
     0,1,0,'PENDIENTE','NO',@tasa,@valorReclamo);", conexion, transaccion))
                        {
                            comando.Parameters.AddWithValue("@cliente", clienteId);
                            comando.Parameters.AddWithValue("@servicio", servicioId);
                            comando.Parameters.AddWithValue("@cotizacion", string.IsNullOrWhiteSpace(numeroCotizacion) ? (object)DBNull.Value : numeroCotizacion.Trim());
                            comando.Parameters.AddWithValue("@registro", DateTime.Now);
                            comando.Parameters.AddWithValue("@vendedor", vendedor > 0 ? (object)vendedor : DBNull.Value);
                            comando.Parameters.AddWithValue("@venta", hoy);
                            comando.Parameters.AddWithValue("@detalle", string.IsNullOrWhiteSpace(detalle) ? nombreServicio : detalle.Trim());
                            comando.Parameters.AddWithValue("@especificaciones", (especificaciones ?? string.Empty).Trim());
                            comando.Parameters.AddWithValue("@entrega", fechaEntrega.Date);
                            comando.Parameters.AddWithValue("@valor", valor);
                            comando.Parameters.AddWithValue("@iva", iva);
                            comando.Parameters.AddWithValue("@total", total);
                            comando.Parameters.AddWithValue("@proceso", proceso);
                            comando.Parameters.AddWithValue("@usuario", usuarioId);
                            if (!string.IsNullOrWhiteSpace(anioFiscal))
                            {
                                comando.Parameters.AddWithValue("@anio", anioFiscal.Trim());
                                comando.Parameters.AddWithValue("@mes", DBNull.Value);
                                comando.Parameters.AddWithValue("@anioHasta", DBNull.Value);
                                comando.Parameters.AddWithValue("@mesHasta", DBNull.Value);
                            }
                            else
                            {
                                comando.Parameters.AddWithValue("@anio", fechaDesde.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mes", NombreMes(fechaDesde.Month));
                                comando.Parameters.AddWithValue("@anioHasta", fechaHasta.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mesHasta", NombreMes(fechaHasta.Month));
                            }
                            comando.Parameters.AddWithValue("@ejecutivo", ejecutivo);
                            comando.Parameters.AddWithValue("@tasa", tasa > 0 ? (object)tasa : DBNull.Value);
                            comando.Parameters.AddWithValue("@valorReclamo", valorReclamo > 0 ? (object)valorReclamo : DBNull.Value);
                            int ventaId = Convert.ToInt32(comando.ExecuteScalar(), CultureInfo.InvariantCulture);

                            numeroCotizacionGenerado = string.IsNullOrWhiteSpace(numeroCotizacion)
                                ? "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture)
                                : numeroCotizacion.Trim();

                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion=@cotizacion WHERE sec=@venta",
                                new SqlParameter("@cotizacion", numeroCotizacionGenerado), new SqlParameter("@venta", ventaId));
                            Ejecutar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId,Estado,FechaDesde,FechaHasta,FechaCreacion,CreadoPor,FechaActualizacion,ActualizadoPor)
VALUES (@venta,@estado,@desde,@hasta,GETDATE(),@usuario,GETDATE(),@usuario);",
                                new SqlParameter("@venta", ventaId), new SqlParameter("@estado", estadoOrden),
                                new SqlParameter("@desde", fechaDesde.Date), new SqlParameter("@hasta", fechaHasta.Date),
                                new SqlParameter("@usuario", usuarioId));

                            transaccion.Commit();
                            return ventaId;
                        }
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }
'@

$newCrearOrden = @'
        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, out string numeroCotizacionGenerado)
        {
            return CrearOrden(clienteId, servicioId, proceso, numeroCotizacion, detalle, especificaciones,
                fechaDesde, fechaHasta, fechaEntrega, estadoOrden, usuarioId, 0m, 0m, 0m, 0m, 0m, null, null, null, out numeroCotizacionGenerado);
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, decimal valorReclamo, decimal tasa, decimal valor, decimal iva, decimal total,
            string anioFiscal, out string numeroCotizacionGenerado)
        {
            return CrearOrden(clienteId, servicioId, proceso, numeroCotizacion, detalle, especificaciones,
                fechaDesde, fechaHasta, fechaEntrega, estadoOrden, usuarioId, valorReclamo, tasa, valor, iva, total,
                anioFiscal, null, null, out numeroCotizacionGenerado);
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, decimal valorReclamo, decimal tasa, decimal valor, decimal iva, decimal total,
            string anioFiscal, decimal? valorSaldoFavorEstimado, int? ordenOrigenId, out string numeroCotizacionGenerado)
        {
            numeroCotizacionGenerado = string.Empty;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es válido.");
            if (fechaDesde.Date > fechaHasta.Date)
                throw new InvalidOperationException("La fecha desde no puede ser posterior a la fecha hasta.");
            if (fechaEntrega.Date < DateTime.Today)
                throw new InvalidOperationException("La fecha de entrega no puede ser anterior a la fecha de venta.");
            if (valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value <= 0)
                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        DataTable cliente = Consultar(conexion, transaccion, @"
SELECT TOP (1) codCliente,idVendedor,idEjecutivoCuenta
FROM CLIENTES WITH (UPDLOCK,HOLDLOCK)
WHERE codCliente=@cliente AND estado='A';", new SqlParameter("@cliente", clienteId));
                        if (cliente.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un cliente activo.");

                        DataTable servicio = Consultar(conexion, transaccion, @"
SELECT TOP (1) idServicio,descripcion
FROM GTSERVICIOS
WHERE idServicio=@servicio AND UPPER(LTRIM(RTRIM(descripcion))) IN (
    'DEVOLUCION IVA DISCAPACITADOS','DEVOLUCION IVA TERCERA EDAD',
    'RECLAMO DE IVA EMPRESAS','RECLAMO DE IVA NATURALES',
    'RECLAMO DE RENTA EMPRESAS','RECLAMO DE RENTA NATURALES');",
                            new SqlParameter("@servicio", servicioId));
                        if (servicio.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un servicio de devolución válido.");

                        string nombreServicio = Convert.ToString(servicio.Rows[0]["descripcion"]);
                        bool esRenta = EsServicioRentaPorDescripcion(nombreServicio);
                        if (esRenta || valorSaldoFavorEstimado.HasValue)
                        {
                            if (!esRenta)
                                throw new InvalidOperationException("El servicio seleccionado no corresponde a un servicio autorizado de devolución de renta (RECLAMO DE RENTA NATURALES o RECLAMO DE RENTA EMPRESAS).");
                            if (valorSaldoFavorEstimado == null || valorSaldoFavorEstimado.Value <= 0)
                                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");

                            string anioCalculado = !string.IsNullOrWhiteSpace(anioFiscal) ? anioFiscal.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture);
                            ValidarOrdenNoDuplicada(conexion, transaccion, clienteId, servicioId, anioCalculado);
                        }

                        if (ordenOrigenId.HasValue && ordenOrigenId.Value > 0)
                        {
                            object ordenOrigenObj = Escalar(conexion, transaccion, @"
SELECT TOP (1) ISNULL(G.Etapa, O.Estado)
FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (UPDLOCK, HOLDLOCK) ON G.OrdenId = O.Id
WHERE O.Id = @ordenOrigenId;", new SqlParameter("@ordenOrigenId", ordenOrigenId.Value));
                            string estadoOrigen = ordenOrigenObj != null ? Convert.ToString(ordenOrigenObj).Trim().ToUpperInvariant() : string.Empty;
                            if (estadoOrigen != "FINALIZADO" && estadoOrigen != "FINALIZADA")
                                throw new InvalidOperationException("La orden de origen para reliquidación debe encontrarse en estado FINALIZADO.");
                        }

                        proceso = (proceso ?? string.Empty).Trim();
                        if (proceso.Length == 0)
                            throw new InvalidOperationException("Ingrese el número del proceso.");

                        int repetidos = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTCLIENTESSERVICIOS WITH (UPDLOCK,HOLDLOCK) WHERE proceso=@proceso AND ISNULL(estadoEliminado,'NO')<>'SI'",
                            new SqlParameter("@proceso", proceso)), CultureInfo.InvariantCulture);
                        if (repetidos > 0)
                            throw new InvalidOperationException("Ya existe una venta con ese número de proceso.");

                        int vendedor = cliente.Rows[0]["idVendedor"] == DBNull.Value ? 0 : Convert.ToInt32(cliente.Rows[0]["idVendedor"]);
                        object ejecutivo = cliente.Rows[0]["idEjecutivoCuenta"] == DBNull.Value
                            ? (object)DBNull.Value : cliente.Rows[0]["idEjecutivoCuenta"];
                        DateTime hoy = DateTime.Today;

                        using (SqlCommand comando = new SqlCommand(@"
INSERT INTO GTCLIENTESSERVICIOS
    (idCliente,idServicio,NumCotizacion,fechaRegistro,idVendedor1,FechaVenta,Detalle,
     Especificaciones,FechaEntrega,valor,iva,total,proceso,anticipo,aprobacion,
     estadoProceso,asignacionUsuario,idUser,estadoAprobado,rebaja,anio,mes,
     estado,porcentajeIva,anioHasta,mesHasta,idEjecutivoCuenta,lineaServicio,
     vendido,cantidad,ContratoFirmado,EstadoPago,estadoEliminado,TasaDevolucion,valorReclamo)
OUTPUT INSERTED.sec
VALUES
    (@cliente,@servicio,@cotizacion,@registro,@vendedor,@venta,@detalle,
     @especificaciones,@entrega,@valor,@iva,@total,@proceso,0,'NO REQUIERE APROBACION',
     6,NULL,@usuario,'APROBADO','0',@anio,@mes,
     'PROCESADO',15,@anioHasta,@mesHasta,@ejecutivo,'TRIBUTARIA',
     0,1,0,'PENDIENTE','NO',@tasa,@valorReclamo);", conexion, transaccion))
                        {
                            comando.Parameters.AddWithValue("@cliente", clienteId);
                            comando.Parameters.AddWithValue("@servicio", servicioId);
                            comando.Parameters.AddWithValue("@cotizacion", string.IsNullOrWhiteSpace(numeroCotizacion) ? (object)DBNull.Value : numeroCotizacion.Trim());
                            comando.Parameters.AddWithValue("@registro", DateTime.Now);
                            comando.Parameters.AddWithValue("@vendedor", vendedor > 0 ? (object)vendedor : DBNull.Value);
                            comando.Parameters.AddWithValue("@venta", hoy);
                            comando.Parameters.AddWithValue("@detalle", string.IsNullOrWhiteSpace(detalle) ? nombreServicio : detalle.Trim());
                            comando.Parameters.AddWithValue("@especificaciones", (especificaciones ?? string.Empty).Trim());
                            comando.Parameters.AddWithValue("@entrega", fechaEntrega.Date);
                            comando.Parameters.AddWithValue("@valor", valor);
                            comando.Parameters.AddWithValue("@iva", iva);
                            comando.Parameters.AddWithValue("@total", total);
                            comando.Parameters.AddWithValue("@proceso", proceso);
                            comando.Parameters.AddWithValue("@usuario", usuarioId);
                            if (!string.IsNullOrWhiteSpace(anioFiscal))
                            {
                                comando.Parameters.AddWithValue("@anio", anioFiscal.Trim());
                                comando.Parameters.AddWithValue("@mes", DBNull.Value);
                                comando.Parameters.AddWithValue("@anioHasta", DBNull.Value);
                                comando.Parameters.AddWithValue("@mesHasta", DBNull.Value);
                            }
                            else
                            {
                                comando.Parameters.AddWithValue("@anio", fechaDesde.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mes", NombreMes(fechaDesde.Month));
                                comando.Parameters.AddWithValue("@anioHasta", fechaHasta.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mesHasta", NombreMes(fechaHasta.Month));
                            }
                            comando.Parameters.AddWithValue("@ejecutivo", ejecutivo);
                            comando.Parameters.AddWithValue("@tasa", tasa > 0 ? (object)tasa : DBNull.Value);
                            comando.Parameters.AddWithValue("@valorReclamo", valorReclamo > 0 ? (object)valorReclamo : DBNull.Value);
                            int ventaId = Convert.ToInt32(comando.ExecuteScalar(), CultureInfo.InvariantCulture);

                            numeroCotizacionGenerado = string.IsNullOrWhiteSpace(numeroCotizacion)
                                ? "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture)
                                : numeroCotizacion.Trim();

                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion=@cotizacion WHERE sec=@venta",
                                new SqlParameter("@cotizacion", numeroCotizacionGenerado), new SqlParameter("@venta", ventaId));

                            int ordenId = Convert.ToInt32(Escalar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId,Estado,FechaDesde,FechaHasta,FechaCreacion,CreadoPor,FechaActualizacion,ActualizadoPor,ValorSaldoFavorEstimado,OrdenOrigenId)
OUTPUT INSERTED.Id
VALUES (@venta,@estado,@desde,@hasta,GETDATE(),@usuario,GETDATE(),@usuario,@valorSaldoFavorEstimado,@ordenOrigenId);",
                                new SqlParameter("@venta", ventaId), new SqlParameter("@estado", estadoOrden),
                                new SqlParameter("@desde", fechaDesde.Date), new SqlParameter("@hasta", fechaHasta.Date),
                                new SqlParameter("@usuario", usuarioId),
                                new SqlParameter("@valorSaldoFavorEstimado", valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value),
                                new SqlParameter("@ordenOrigenId", ordenOrigenId.HasValue && ordenOrigenId.Value > 0 ? (object)ordenOrigenId.Value : DBNull.Value)), CultureInfo.InvariantCulture);

                            string obsHistorial = "Creación de orden comercial. Servicio: " + nombreServicio + ". Ejercicio: " + (!string.IsNullOrWhiteSpace(anioFiscal) ? anioFiscal.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture))
                                + (valorSaldoFavorEstimado.HasValue ? ". Saldo Estimado c869: $" + valorSaldoFavorEstimado.Value.ToString("N2", CultureInfo.InvariantCulture) : "")
                                + (ordenOrigenId.HasValue ? ". Reliquidación de Orden Origen #" + ordenOrigenId.Value : "");

                            Ejecutar(conexion, transaccion, @"
IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.GTOrdenDevolucionHistorial
        (OrdenId, Etapa, Departamento, Aceptacion, ValorRecuperable, ValorServicioPropuesto, Observaciones, Evidencia, UsuarioId)
    VALUES
        (@ordenId, @estado, 'COMERCIAL', 'REGISTRADA', @valorSaldoFavorEstimado, NULL, @observaciones, NULL, @usuario);
END",
                                new SqlParameter("@ordenId", ordenId), new SqlParameter("@estado", estadoOrden),
                                new SqlParameter("@valorSaldoFavorEstimado", valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value),
                                new SqlParameter("@observaciones", obsHistorial), new SqlParameter("@usuario", usuarioId));

                            transaccion.Commit();

                            if (esRenta)
                            {
                                try
                                {
                                    NotificacionesAutomaticasService.NotificarVendedorAsignado(ventaId, usuarioId,
                                        "Nueva orden de devolución de renta registrada para el proceso " + proceso + ".");
                                }
                                catch (Exception exNotif)
                                {
                                    System.Diagnostics.Trace.TraceWarning("Notificación al vendedor falló para venta {0}: {1}", ventaId, exNotif);
                                }
                            }

                            return ventaId;
                        }
                    }
                    catch (SqlException ex) when (ex.Number == 51301)
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw new InvalidOperationException("Operación rechazada por el motor de base de datos: Ya existe una orden activa para este cliente, servicio y ejercicio fiscal.", ex);
                    }
                    catch
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw;
                    }
                }
            }
        }
'@

# Normalize line endings
$codeNormalized = $code -replace "`r`n", "`n"
$oldCrearOrdenNorm = $oldCrearOrden -replace "`r`n", "`n"
$newCrearOrdenNorm = $newCrearOrden -replace "`r`n", "`n"

if ($codeNormalized.Contains($oldCrearOrdenNorm)) {
    $codeNormalized = $codeNormalized.Replace($oldCrearOrdenNorm, $newCrearOrdenNorm)
    Write-Output "CrearOrden replaced successfully."
} else {
    Write-Error "Could not find oldCrearOrden block."
}

# -------------------------------------------------------------
# Replace CrearOrdenDesdeVentaRegistrada
# -------------------------------------------------------------
$oldCrearDesde = @'
        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId)
        {
            return CrearOrdenDesdeVentaRegistrada(ventaId, usuarioId, null);
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId, string estadoOrden)
        {
            if (ventaId <= 0) return false;
            if (string.IsNullOrEmpty(estadoOrden)) estadoOrden = EstadoPreanalisis;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es válido.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        DataTable venta = Consultar(conexion, transaccion, @"
SELECT TOP (1) sec, idCliente, idServicio, NumCotizacion, anio, mes, anioHasta, mesHasta,
       valorReclamo, TasaDevolucion, valor, iva, total, estado, estadoProceso,condicionesPago,aprobacion,
       ISNULL(EsVentaDevoluciones,0) AS EsVentaDevoluciones
FROM GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK)
WHERE sec = @venta AND ISNULL(estadoEliminado, 'NO') <> 'SI';",
                            new SqlParameter("@venta", ventaId));

                        if (venta.Rows.Count == 0)
                            return false;

                        int idServicio = venta.Rows[0]["idServicio"] == DBNull.Value ? 0 : Convert.ToInt32(venta.Rows[0]["idServicio"]);
                        if (!EsServicioDevolucionId(idServicio) || !Convert.ToBoolean(venta.Rows[0]["EsVentaDevoluciones"]))
                            return false;

                        bool pendienteCoordinador = Convert.ToString(venta.Rows[0]["condicionesPago"]).Trim() == "3"
                            && !Convert.ToString(venta.Rows[0]["aprobacion"]).Trim().StartsWith("AUTORIZADO", StringComparison.OrdinalIgnoreCase);
                        const string activarVentaSql = @"UPDATE GTCLIENTESSERVICIOS
                            SET estadoProceso=6,estado='PROCESADO',
                                estadoAprobado=CASE WHEN estado='COORDINADORC' THEN 'PENDIENTE' ELSE estadoAprobado END
                            WHERE sec=@venta;";

                        if (estadoOrden == EstadoProcesar)
                            ExigirPagoTerceraEdadGrupo2(conexion, transaccion, ventaId);

                        int yaExiste = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTORDENESDEVOLUCIONES WITH (UPDLOCK, HOLDLOCK) WHERE VentaId = @venta;",
                            new SqlParameter("@venta", ventaId)), CultureInfo.InvariantCulture);

                        if (yaExiste > 0)
                        {
                            if (!pendienteCoordinador && string.Equals(Convert.ToString(venta.Rows[0]["estado"]), "COORDINADORC", StringComparison.OrdinalIgnoreCase))
                                Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));
                            transaccion.Commit();
                            return true;
                        }

                        DateTime hoy = DateTime.Today;
                        DateTime fechaDesde = new DateTime(hoy.Year, 1, 1);
                        DateTime fechaHasta = hoy;

                        string anio = Convert.ToString(venta.Rows[0]["anio"]);
                        string mes = Convert.ToString(venta.Rows[0]["mes"]);
                        string anioHasta = Convert.ToString(venta.Rows[0]["anioHasta"]);
                        string mesHasta = Convert.ToString(venta.Rows[0]["mesHasta"]);

                        int aDesde, aHasta;
                        if (int.TryParse(anio, out aDesde) && aDesde >= 2000 && aDesde <= 2100)
                        {
                            int mDesde = NumeroMes(mes);
                            fechaDesde = new DateTime(aDesde, mDesde > 0 ? mDesde : 1, 1);
                        }

                        if (int.TryParse(anioHasta, out aHasta) && aHasta >= 2000 && aHasta <= 2100)
                        {
                            int mHasta = NumeroMes(mesHasta);
                            int mesH = mHasta > 0 ? mHasta : 12;
                            fechaHasta = new DateTime(aHasta, mesH, DateTime.DaysInMonth(aHasta, mesH));
                        }
                        else if (int.TryParse(anio, out aDesde) && aDesde >= 2000 && aDesde <= 2100)
                        {
                            int mDesde = NumeroMes(mes);
                            if (mDesde > 0)
                                fechaHasta = new DateTime(aDesde, mDesde, DateTime.DaysInMonth(aDesde, mDesde));
                            else
                                fechaHasta = new DateTime(aDesde, 12, 31);
                        }

                        if (fechaDesde > fechaHasta)
                        {
                            fechaHasta = fechaDesde;
                        }

                        string cotizacion = Convert.ToString(venta.Rows[0]["NumCotizacion"]);
                        if (string.IsNullOrWhiteSpace(cotizacion))
                        {
                            cotizacion = "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture);
                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion = @cotizacion WHERE sec = @venta;",
                                new SqlParameter("@cotizacion", cotizacion), new SqlParameter("@venta", ventaId));
                        }

                        Ejecutar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId, Estado, FechaDesde, FechaHasta, FechaCreacion, CreadoPor, FechaActualizacion, ActualizadoPor)
VALUES (@venta, @estado, @desde, @hasta, GETDATE(), @usuario, GETDATE(), @usuario);",
                            new SqlParameter("@venta", ventaId),
                            new SqlParameter("@estado", estadoOrden),
                            new SqlParameter("@desde", fechaDesde.Date),
                            new SqlParameter("@hasta", fechaHasta.Date),
                            new SqlParameter("@usuario", usuarioId));

                        // Conserva PREANALISIS/PROCESAR mientras Coordinador decide; aún no entra a Análisis.
                        if (!pendienteCoordinador)
                            Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));

                        transaccion.Commit();
                        return true;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }
'@

$newCrearDesde = @'
        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId)
        {
            return CrearOrdenDesdeVentaRegistrada(ventaId, usuarioId, null, null, null);
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId, string estadoOrden)
        {
            return CrearOrdenDesdeVentaRegistrada(ventaId, usuarioId, estadoOrden, null, null);
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId, string estadoOrden,
            decimal? valorSaldoFavorEstimado, int? ordenOrigenId = null)
        {
            if (ventaId <= 0) return false;
            if (string.IsNullOrEmpty(estadoOrden)) estadoOrden = EstadoPreanalisis;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es válido.");
            if (valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value <= 0)
                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        DataTable venta = Consultar(conexion, transaccion, @"
SELECT TOP (1) sec, idCliente, idServicio, NumCotizacion, anio, mes, anioHasta, mesHasta,
       valorReclamo, TasaDevolucion, valor, iva, total, estado, estadoProceso,condicionesPago,aprobacion,
       ISNULL(EsVentaDevoluciones,0) AS EsVentaDevoluciones
FROM GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK)
WHERE sec = @venta AND ISNULL(estadoEliminado, 'NO') <> 'SI';",
                            new SqlParameter("@venta", ventaId));

                        if (venta.Rows.Count == 0)
                            return false;

                        int idServicio = venta.Rows[0]["idServicio"] == DBNull.Value ? 0 : Convert.ToInt32(venta.Rows[0]["idServicio"]);
                        if (!EsServicioDevolucionId(idServicio) || !Convert.ToBoolean(venta.Rows[0]["EsVentaDevoluciones"]))
                            return false;

                        object descObj = Escalar(conexion, transaccion, "SELECT descripcion FROM GTSERVICIOS WHERE idServicio = @servicio", new SqlParameter("@servicio", idServicio));
                        string nombreServicio = Convert.ToString(descObj);
                        bool esRenta = EsServicioRentaPorDescripcion(nombreServicio);

                        string anio = Convert.ToString(venta.Rows[0]["anio"]);
                        string mes = Convert.ToString(venta.Rows[0]["mes"]);
                        string anioHasta = Convert.ToString(venta.Rows[0]["anioHasta"]);
                        string mesHasta = Convert.ToString(venta.Rows[0]["mesHasta"]);

                        DateTime hoy = DateTime.Today;
                        DateTime fechaDesde = new DateTime(hoy.Year, 1, 1);
                        DateTime fechaHasta = hoy;

                        int aDesde, aHasta;
                        if (int.TryParse(anio, out aDesde) && aDesde >= 2000 && aDesde <= 2100)
                        {
                            int mDesde = NumeroMes(mes);
                            fechaDesde = new DateTime(aDesde, mDesde > 0 ? mDesde : 1, 1);
                        }

                        if (int.TryParse(anioHasta, out aHasta) && aHasta >= 2000 && aHasta <= 2100)
                        {
                            int mHasta = NumeroMes(mesHasta);
                            int mesH = mHasta > 0 ? mHasta : 12;
                            fechaHasta = new DateTime(aHasta, mesH, DateTime.DaysInMonth(aHasta, mesH));
                        }
                        else if (int.TryParse(anio, out aDesde) && aDesde >= 2000 && aDesde <= 2100)
                        {
                            int mDesde = NumeroMes(mes);
                            if (mDesde > 0)
                                fechaHasta = new DateTime(aDesde, mDesde, DateTime.DaysInMonth(aDesde, mDesde));
                            else
                                fechaHasta = new DateTime(aDesde, 12, 31);
                        }

                        if (fechaDesde > fechaHasta)
                        {
                            fechaHasta = fechaDesde;
                        }

                        if (esRenta || valorSaldoFavorEstimado.HasValue)
                        {
                            if (!esRenta)
                                throw new InvalidOperationException("El servicio seleccionado no corresponde a un servicio autorizado de devolución de renta (RECLAMO DE RENTA NATURALES o RECLAMO DE RENTA EMPRESAS).");
                            if (valorSaldoFavorEstimado == null || valorSaldoFavorEstimado.Value <= 0)
                                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");

                            string anioCalculado = !string.IsNullOrWhiteSpace(anio) ? anio.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture);
                            ValidarOrdenNoDuplicada(conexion, transaccion, Convert.ToInt32(venta.Rows[0]["idCliente"]), idServicio, anioCalculado);
                        }

                        if (ordenOrigenId.HasValue && ordenOrigenId.Value > 0)
                        {
                            object ordenOrigenObj = Escalar(conexion, transaccion, @"
SELECT TOP (1) ISNULL(G.Etapa, O.Estado)
FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (UPDLOCK, HOLDLOCK) ON G.OrdenId = O.Id
WHERE O.Id = @ordenOrigenId;", new SqlParameter("@ordenOrigenId", ordenOrigenId.Value));
                            string estadoOrigen = ordenOrigenObj != null ? Convert.ToString(ordenOrigenObj).Trim().ToUpperInvariant() : string.Empty;
                            if (estadoOrigen != "FINALIZADO" && estadoOrigen != "FINALIZADA")
                                throw new InvalidOperationException("La orden de origen para reliquidación debe encontrarse en estado FINALIZADO.");
                        }

                        bool pendienteCoordinador = Convert.ToString(venta.Rows[0]["condicionesPago"]).Trim() == "3"
                            && !Convert.ToString(venta.Rows[0]["aprobacion"]).Trim().StartsWith("AUTORIZADO", StringComparison.OrdinalIgnoreCase);
                        const string activarVentaSql = @"UPDATE GTCLIENTESSERVICIOS
                            SET estadoProceso=6,estado='PROCESADO',
                                estadoAprobado=CASE WHEN estado='COORDINADORC' THEN 'PENDIENTE' ELSE estadoAprobado END
                            WHERE sec=@venta;";

                        if (estadoOrden == EstadoProcesar)
                            ExigirPagoTerceraEdadGrupo2(conexion, transaccion, ventaId);

                        int yaExiste = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTORDENESDEVOLUCIONES WITH (UPDLOCK, HOLDLOCK) WHERE VentaId = @venta;",
                            new SqlParameter("@venta", ventaId)), CultureInfo.InvariantCulture);

                        if (yaExiste > 0)
                        {
                            if (!pendienteCoordinador && string.Equals(Convert.ToString(venta.Rows[0]["estado"]), "COORDINADORC", StringComparison.OrdinalIgnoreCase))
                                Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));
                            transaccion.Commit();
                            return true;
                        }

                        string cotizacion = Convert.ToString(venta.Rows[0]["NumCotizacion"]);
                        if (string.IsNullOrWhiteSpace(cotizacion))
                        {
                            cotizacion = "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture);
                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion = @cotizacion WHERE sec = @venta;",
                                new SqlParameter("@cotizacion", cotizacion), new SqlParameter("@venta", ventaId));
                        }

                        int ordenId = Convert.ToInt32(Escalar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId, Estado, FechaDesde, FechaHasta, FechaCreacion, CreadoPor, FechaActualizacion, ActualizadoPor, ValorSaldoFavorEstimado, OrdenOrigenId)
OUTPUT INSERTED.Id
VALUES (@venta, @estado, @desde, @hasta, GETDATE(), @usuario, GETDATE(), @usuario, @valorSaldoFavorEstimado, @ordenOrigenId);",
                            new SqlParameter("@venta", ventaId),
                            new SqlParameter("@estado", estadoOrden),
                            new SqlParameter("@desde", fechaDesde.Date),
                            new SqlParameter("@hasta", fechaHasta.Date),
                            new SqlParameter("@usuario", usuarioId),
                            new SqlParameter("@valorSaldoFavorEstimado", valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value),
                            new SqlParameter("@ordenOrigenId", ordenOrigenId.HasValue && ordenOrigenId.Value > 0 ? (object)ordenOrigenId.Value : DBNull.Value)), CultureInfo.InvariantCulture);

                        string obsHistorial = "Creación de orden comercial. Servicio: " + nombreServicio + ". Ejercicio: " + (!string.IsNullOrWhiteSpace(anio) ? anio.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture))
                            + (valorSaldoFavorEstimado.HasValue ? ". Saldo Estimado c869: $" + valorSaldoFavorEstimado.Value.ToString("N2", CultureInfo.InvariantCulture) : "")
                            + (ordenOrigenId.HasValue ? ". Reliquidación de Orden Origen #" + ordenOrigenId.Value : "");

                        Ejecutar(conexion, transaccion, @"
IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.GTOrdenDevolucionHistorial
        (OrdenId, Etapa, Departamento, Aceptacion, ValorRecuperable, ValorServicioPropuesto, Observaciones, Evidencia, UsuarioId)
    VALUES
        (@ordenId, @estado, 'COMERCIAL', 'REGISTRADA', @valorSaldoFavorEstimado, NULL, @observaciones, NULL, @usuario);
END",
                            new SqlParameter("@ordenId", ordenId), new SqlParameter("@estado", estadoOrden),
                            new SqlParameter("@valorSaldoFavorEstimado", valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value),
                            new SqlParameter("@observaciones", obsHistorial), new SqlParameter("@usuario", usuarioId));

                        // Conserva PREANALISIS/PROCESAR mientras Coordinador decide; aún no entra a Análisis.
                        if (!pendienteCoordinador)
                            Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));

                        transaccion.Commit();

                        if (esRenta)
                        {
                            try
                            {
                                NotificacionesAutomaticasService.NotificarVendedorAsignado(ventaId, usuarioId,
                                    "Nueva orden de devolución de renta registrada para la venta #" + ventaId + ".");
                            }
                            catch (Exception exNotif)
                            {
                                System.Diagnostics.Trace.TraceWarning("Notificación al vendedor falló para venta {0}: {1}", ventaId, exNotif);
                            }
                        }

                        return true;
                    }
                    catch (SqlException ex) when (ex.Number == 51301)
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw new InvalidOperationException("Operación rechazada por el motor de base de datos: Ya existe una orden activa para este cliente, servicio y ejercicio fiscal.", ex);
                    }
                    catch
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw;
                    }
                }
            }
        }
'@

$oldCrearDesdeNorm = $oldCrearDesde -replace "`r`n", "`n"
$newCrearDesdeNorm = $newCrearDesde -replace "`r`n", "`n"

if ($codeNormalized.Contains($oldCrearDesdeNorm)) {
    $codeNormalized = $codeNormalized.Replace($oldCrearDesdeNorm, $newCrearDesdeNorm)
    Write-Output "CrearOrdenDesdeVentaRegistrada replaced successfully."
} else {
    Write-Error "Could not find oldCrearDesde block."
}

# CadenaConexion safe getter
$oldCadena = "        private static string CadenaConexion`n        {`n            get { return ConfigurationManager.ConnectionStrings[`"DB_9AE444_facturacionAvConnectionString`"].ConnectionString; }`n        }"
$newCadena = "        private static string CadenaConexion`n        {`n            get`n            {`n                var conn = ConfigurationManager.ConnectionStrings[`"DB_9AE444_facturacionAvConnectionString`"];`n                return conn != null ? conn.ConnectionString : string.Empty;`n            }`n        }"
$codeNormalized = $codeNormalized.Replace($oldCadena, $newCadena)

$codeFinal = $codeNormalized -replace "`n", "`r`n"
[System.IO.File]::WriteAllText($path, $codeFinal, [System.Text.Encoding]::UTF8)
Write-Output "OrdenesDevolucionesService.cs updated successfully."
