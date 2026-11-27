using System;
using System.Collections.Generic;
using System.Linq;

namespace AspxMvc
{
    internal static class NotificacionesAutomaticasService
    {
        internal const string Origen = "AUTO_FLUJO";
        internal const string VentaRegistrada = "VENTA_REGISTRADA";
        internal const string VentaDadaDeBaja = "VENTA_DADA_DE_BAJA";
        internal const string CotizacionRegistrada = "COTIZACION_REGISTRADA";
        internal const string RegistroEditado = "REGISTRO_EDITADO";
        internal const string ContratoAceptado = "CONTRATO_ACEPTADO";
        internal const string CotizacionAceptada = "COTIZACION_ACEPTADA";
        internal const string DevueltaComercial = "DEVUELTA_COMERCIAL";
        internal const string DevueltaServicioCliente = "DEVUELTA_SERVICIO_CLIENTE";
        internal const string DevueltaCobranza = "DEVUELTA_COBRANZA";
        internal const string RetornadaAnalisis = "RETORNADA_ANALISIS";
        internal const string FinalizadaCobroComercial = "FINALIZADA_COBRO_COMERCIAL";
        internal const string TransferidaCobranza = "TRANSFERIDA_COBRANZA";
        internal const string NuevoClienteGanado = "NUEVO_CLIENTE_GANADO";
        internal const string VentaFacturacionElectronica = "VENTA_FACTURACION_ELECTRONICA";
        internal const string OportunidadRentaRegistrada = "OPORTUNIDAD_RENTA_REGISTRADA";
        internal const string BorradorDeclaracionEnviado = "BORRADOR_DECLARACION_ENVIADO";
        internal const string BorradorDeclaracionRespondido = "BORRADOR_RESPUESTA_CLIENTE";
        internal const string LiqIvaRemitida = "LIQ_IVA_REMITIDA";
        internal const string LiqIvaCorregida = "LIQ_IVA_CORREGIDA";
        internal const string LiqIvaDevuelta = "LIQ_IVA_DEVUELTA";
        internal const string LiqIvaAceptada = "LIQ_IVA_ACEPTADA";
        internal const string LiqIvaPagoContabilidad = "LIQ_IVA_PAGO_CONTABILIDAD";
        internal const string LiqIvaPagoObservado = "LIQ_IVA_PAGO_OBSERVADO";
        internal const string LiqIvaFinalizada = "LIQ_IVA_FINALIZADA";

        internal static bool EsAvisoBorradorParaVendedor(string origen, string estado)
        {
            return origen == Origen && estado == BorradorDeclaracionEnviado;
        }

        internal static void NotificarAnalisis(int idVenta, int emisorId, string evento, string accion, bool unica = true)
        {
            if (GestionTributaria.FacturacionElectronicaFlujoService.EsVenta(idVenta)
                || GestionTributaria.RepositorioTramitesService.EsVentaDeTramite(idVenta))
                return;
            NotificarPerfiles(idVenta, emisorId, evento, accion, new[] { 4, 10 }, unica);
        }

        internal static void NotificarBajaAnalisis(System.Data.SqlClient.SqlConnection conexion,
            System.Data.SqlClient.SqlTransaction transaccion,
            GestionTributaria.BajaServicioAutorizacionService.ResumenVentaParaBaja venta,
            int solicitudId, int emisorId)
        {
            NotificarEstadoVentaAnalisis(conexion, transaccion, venta, solicitudId, emisorId,
                VentaDadaDeBaja, "Venta dada de baja", "No continuar con la gestión de esta venta.");
        }

        internal static void NotificarReactivacionAnalisis(System.Data.SqlClient.SqlConnection conexion,
            System.Data.SqlClient.SqlTransaction transaccion,
            GestionTributaria.BajaServicioAutorizacionService.ResumenVentaParaBaja venta,
            int solicitudId, int emisorId)
        {
            NotificarEstadoVentaAnalisis(conexion, transaccion, venta, solicitudId, emisorId,
                "VENTA_REACTIVADA", "Venta reactivada", "La venta vuelve a estar activa.");
        }

        private static void NotificarEstadoVentaAnalisis(System.Data.SqlClient.SqlConnection conexion,
            System.Data.SqlClient.SqlTransaction transaccion,
            GestionTributaria.BajaServicioAutorizacionService.ResumenVentaParaBaja venta,
            int solicitudId, int emisorId, string evento, string accion, string indicacion)
        {
            string mensaje = accion + (solicitudId > 0 ? ". Solicitud de baja #" + solicitudId : string.Empty)
                + ". Proceso: " + (string.IsNullOrWhiteSpace(venta.Proceso) ? venta.VentaId.ToString() : venta.Proceso.Trim())
                + ". Cliente: " + venta.ClienteNombre + ". Servicio: " + venta.ServicioNombre
                + ". " + indicacion;

            // Usar la transacción de la baja: si falla el aviso, tampoco se desactiva la venta.
            using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                INSERT INTO dbo.Mensajes
                    (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, origen, estado, idServicio)
                SELECT @emisor, U.usu_secuencial, @mensaje, GETDATE(), 0, @origen, @evento, @venta
                FROM dbo.Usuario U
                WHERE U.usu_estado = 'A' AND U.tipoUsuario IN (4, 10)", conexion, transaccion))
            {
                cmd.Parameters.AddWithValue("@emisor", emisorId);
                cmd.Parameters.AddWithValue("@mensaje", mensaje);
                cmd.Parameters.AddWithValue("@origen", Origen);
                cmd.Parameters.AddWithValue("@evento", evento);
                cmd.Parameters.AddWithValue("@venta", venta.VentaId);
                cmd.ExecuteNonQuery();
            }
        }

        internal static void NotificarFacturacionElectronica(int idVenta, int emisorId)
        {
            string bandeja = ObtenerBandejaElectronica(idVenta);
            NotificarPerfiles(idVenta, emisorId, VentaFacturacionElectronica,
                "Nueva venta disponible en " + bandeja + " de Servicio al Cliente.",
                new[] { 5, 8 }, true);
        }

        internal static bool NotificarVendedorAsignado(int idVenta, int emisorId, string mensaje)
        {
            if (idVenta <= 0) return false;
            try
            {
                string cadenaConexion = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                using (System.Data.SqlClient.SqlConnection conexion = new System.Data.SqlClient.SqlConnection(cadenaConexion))
                {
                    conexion.Open();
                    using (System.Data.SqlClient.SqlTransaction transaccion = conexion.BeginTransaction(System.Data.IsolationLevel.ReadCommitted))
                    {
                        const string queryVendedor = @"
SELECT TOP (1) U.usu_secuencial
FROM dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK)
LEFT JOIN dbo.VENDEDOR VE ON VE.idUsuario = V.idVendedor1 OR VE.sec = V.idVendedor1
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = ISNULL(VE.idUsuario, V.idVendedor1)
WHERE V.sec = @idVenta AND U.usu_estado = 'A';";

                        object destinatarioObj;
                        using (System.Data.SqlClient.SqlCommand cmdVendedor = new System.Data.SqlClient.SqlCommand(queryVendedor, conexion, transaccion))
                        {
                            cmdVendedor.Parameters.AddWithValue("@idVenta", idVenta);
                            destinatarioObj = cmdVendedor.ExecuteScalar();
                        }

                        if (destinatarioObj == null || destinatarioObj == DBNull.Value)
                        {
                            System.Diagnostics.Trace.TraceInformation("NotificarVendedorAsignado: Venta {0} sin vendedor asignado o inactivo.", idVenta);
                            transaccion.Commit();
                            return false;
                        }

                        int destinatarioId = Convert.ToInt32(destinatarioObj);
                        if (destinatarioId <= 0)
                        {
                            transaccion.Commit();
                            return false;
                        }

                        int remitenteId = emisorId > 0 ? emisorId : ResolverRemitenteId(conexion, transaccion);

                        const string queryIdempotencia = @"
IF NOT EXISTS (
    SELECT 1 FROM dbo.Mensajes WITH (UPDLOCK, HOLDLOCK)
    WHERE idServicio = @idVenta 
      AND DestinatarioID = @destinatarioId 
      AND origen = @origen 
      AND estado = @estado
)
BEGIN
    INSERT INTO dbo.Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, origen, estado, idServicio)
    VALUES (@remitenteId, @destinatarioId, @mensaje, GETDATE(), 0, @origen, @estado, @idVenta);
    SELECT 1;
END
ELSE
BEGIN
    SELECT 0;
END";

                        int insertado = 0;
                        using (System.Data.SqlClient.SqlCommand cmdInsert = new System.Data.SqlClient.SqlCommand(queryIdempotencia, conexion, transaccion))
                        {
                            cmdInsert.Parameters.AddWithValue("@idVenta", idVenta);
                            cmdInsert.Parameters.AddWithValue("@destinatarioId", destinatarioId);
                            cmdInsert.Parameters.AddWithValue("@remitenteId", remitenteId);
                            cmdInsert.Parameters.AddWithValue("@mensaje", string.IsNullOrWhiteSpace(mensaje) ? "Nueva oportunidad de renta registrada." : mensaje.Trim());
                            cmdInsert.Parameters.AddWithValue("@origen", Origen);
                            cmdInsert.Parameters.AddWithValue("@estado", OportunidadRentaRegistrada);
                            object res = cmdInsert.ExecuteScalar();
                            if (res != null && res != DBNull.Value)
                                insertado = Convert.ToInt32(res);
                        }

                        transaccion.Commit();
                        return insertado > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("NotificarVendedorAsignado error en venta {0}: {1}", idVenta, ex);
                return false;
            }
        }

        private static int ResolverRemitenteId(System.Data.SqlClient.SqlConnection conexion, System.Data.SqlClient.SqlTransaction transaccion)
        {
            try
            {
                using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(
                    "SELECT TOP (1) usu_secuencial FROM dbo.Usuario WHERE usu_estado='A' ORDER BY CASE WHEN tipoUsuario=1 THEN 0 ELSE 1 END, usu_secuencial",
                    conexion, transaccion))
                {
                    object obj = cmd.ExecuteScalar();
                    return obj != null && obj != DBNull.Value ? Convert.ToInt32(obj) : 1;
                }
            }
            catch
            {
                return 1;
            }
        }

        internal static void NotificarRegistroEditado(int idVenta, int emisorId)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS registro = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (registro == null)
                    return;
                Datos.GTSERVICIOS servicio = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == registro.idServicio);
                if (GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicio == null ? string.Empty : servicio.descripcion))
                    return;
                if (GestionTributaria.FacturacionElectronicaFlujoService.EsServicio(servicio == null ? string.Empty : servicio.descripcion))
                {
                    string bandeja = NombreBandejaElectronica(servicio == null ? string.Empty : servicio.descripcion);
                    CrearParaPerfiles(db, registro, emisorId, VentaFacturacionElectronica,
                        "Venta de " + bandeja + " actualizada por Comercial.", new[] { 5, 8 }, false);
                    db.SaveChanges();
                    return;
                }

                string tipo = string.Equals((registro.estado ?? string.Empty).Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase)
                    ? "Cotización editada por Comercial."
                    : "Venta editada por Comercial.";
                CrearParaPerfiles(db, registro, emisorId, RegistroEditado, tipo, new[] { 4, 10 }, false);
                db.SaveChanges();
            }
        }

        private static string ObtenerBandejaElectronica(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string servicio = (from venta in db.GTCLIENTESSERVICIOS
                                   join catalogo in db.GTSERVICIOS on venta.idServicio equals catalogo.idServicio
                                   where venta.sec == idVenta
                                   select catalogo.descripcion).FirstOrDefault();
                return NombreBandejaElectronica(servicio);
            }
        }

        private static string NombreBandejaElectronica(string servicio)
        {
            return (servicio ?? string.Empty).IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) >= 0
                ? "Firma Electrónica"
                : "Facturación Electrónica";
        }

        internal static void NotificarContratoAceptado(int idVenta, int emisorId)
        {
            NotificarAnalisis(idVenta, emisorId, ContratoAceptado, "Contrato aceptado por Comercial.");
        }

        internal static void NotificarCotizacionAceptada(int idCotizacion, int emisorId)
        {
            NotificarAnalisis(idCotizacion, emisorId, CotizacionAceptada, "Cotización aceptada por el cliente y convertida a venta.");
        }

        internal static void NotificarNuevoClienteGanado(int clienteId, int oportunidadId, int emisorId)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string cliente = db.CLIENTES.Where(a => a.codCliente == clienteId)
                    .Select(a => a.nombreRazonSocial).FirstOrDefault();
                if (string.IsNullOrWhiteSpace(cliente) || oportunidadId <= 0)
                    return;

                int remitente = ResolverRemitente(db, emisorId);
                List<int> receptores = db.Usuario
                    .Where(a => a.usu_estado == "A")
                    .Select(a => a.usu_secuencial)
                    .ToList();
                foreach (int receptor in receptores.Where(a => a > 0).Distinct())
                {
                    bool existe = db.Mensajes.Any(a => a.idServicio == oportunidadId
                        && a.DestinatarioID == receptor
                        && a.origen == Origen
                        && a.estado == NuevoClienteGanado);
                    if (existe)
                        continue;

                    db.Mensajes.Add(new Datos.Mensajes
                    {
                        RemitenteID = remitente,
                        DestinatarioID = receptor,
                        Mensaje = "¡Nuevo cliente ganado! Cliente: " + cliente.Trim()
                            + ". Oportunidad #" + oportunidadId + ".",
                        FechaEnvio = DateTime.Now,
                        Leido = false,
                        origen = Origen,
                        estado = NuevoClienteGanado,
                        idServicio = oportunidadId
                    });
                }
                db.SaveChanges();
            }
        }

        internal static void RegistrarConFlujo(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTCLIENTESSERVICIOS venta, int emisorId, IEnumerable<int> receptores,
            string evento, string accion, bool unica = true, bool siempre = false, bool soloMensaje = false)
        {
            CrearMensajes(db, venta, emisorId, receptores, evento, accion, unica, siempre, soloMensaje);
        }

        internal static void ProcesarTransferenciasCobranza()
        {
            SolicitudCobranzaService.ProcesarVencimientos();
        }

        private static void NotificarPerfiles(int idVenta, int emisorId, string evento, string accion,
            int[] tiposUsuario, bool unica)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null)
                    return;
                CrearParaPerfiles(db, venta, emisorId, evento, accion, tiposUsuario, unica);
                db.SaveChanges();
            }
        }

        private static void CrearParaPerfiles(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTCLIENTESSERVICIOS venta, int emisorId, string evento, string accion,
            int[] tiposUsuario, bool unica)
        {
            List<int> receptores = db.Usuario
                .Where(a => tiposUsuario.Contains(a.tipoUsuario.Value) && a.usu_estado == "A")
                .Select(a => a.usu_secuencial)
                .ToList();
            CrearMensajes(db, venta, emisorId, receptores, evento, accion, unica);
        }

        private static void CrearMensajes(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTCLIENTESSERVICIOS venta, int emisorId, IEnumerable<int> receptores,
            string evento, string accion, bool unica, bool siempre = false, bool soloMensaje = false)
        {
            int remitente = ResolverRemitente(db, emisorId);
            string contexto = soloMensaje ? string.Empty : ConstruirContexto(db, venta);
            foreach (int receptor in receptores.Where(a => a > 0).Distinct())
            {
                bool existe = !siempre && db.Mensajes.Any(a => a.idServicio == venta.sec
                    && a.DestinatarioID == receptor
                    && a.origen == Origen
                    && a.estado == evento
                    && (unica || !a.Leido));
                if (existe)
                    continue;

                db.Mensajes.Add(new Datos.Mensajes
                {
                    RemitenteID = remitente,
                    DestinatarioID = receptor,
                    Mensaje = soloMensaje ? accion : accion + " " + contexto,
                    FechaEnvio = DateTime.Now,
                    Leido = false,
                    origen = Origen,
                    estado = evento,
                    idServicio = venta.sec
                });
            }
        }

        private static int ResolverRemitente(Datos.DB_9AE444_facturacionAvEntities db, int emisorId)
        {
            if (emisorId > 0 && db.Usuario.Any(a => a.usu_secuencial == emisorId))
                return emisorId;
            int administrador = db.Usuario.Where(a => a.usu_estado == "A" && a.tipoUsuario == 1)
                .OrderBy(a => a.usu_secuencial)
                .Select(a => a.usu_secuencial)
                .FirstOrDefault();
            if (administrador > 0)
                return administrador;
            return db.Usuario.Where(a => a.usu_estado == "A")
                .OrderBy(a => a.usu_secuencial)
                .Select(a => a.usu_secuencial)
                .FirstOrDefault();
        }

        private static string ConstruirContexto(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta)
        {
            string cliente = db.CLIENTES.Where(a => a.codCliente == venta.idCliente)
                .Select(a => a.nombreRazonSocial).FirstOrDefault() ?? "Sin cliente";
            string servicio = db.GTSERVICIOS.Where(a => a.idServicio == venta.idServicio)
                .Select(a => a.descripcion).FirstOrDefault() ?? "Sin servicio";
            string proceso = string.IsNullOrWhiteSpace(venta.proceso) ? venta.sec.ToString() : venta.proceso.Trim();
            return "Proceso: " + proceso + ". Cliente: " + cliente + ". Servicio: " + servicio + ".";
        }

        internal static void NotificarLiquidacionIvaRemitida(int ventaId, int emisorId, int tramiteId, int version, bool esCorreccion)
        {
            string evento = esCorreccion ? LiqIvaCorregida : LiqIvaRemitida;
            string texto = (esCorreccion
                ? "Liquidación IVA corregida v" + version + " remitida a Comercial"
                : "Nueva liquidación IVA v" + version + " remitida a Comercial")
                + " (Trámite #" + tramiteId + ").";
            NotificarVendedorOPerfiles(ventaId, emisorId, evento, texto, new[] { 2, 3 });
        }

        internal static void NotificarLiquidacionIvaDevuelta(int ventaId, int emisorId, int tramiteId, int version, string motivo)
        {
            string texto = "Comercial devolvió liquidación IVA v" + version + " (Trámite #" + tramiteId + "). Motivo: " + (motivo ?? "");
            NotificarPerfilesSilencioso(ventaId, emisorId, LiqIvaDevuelta, texto, new[] { 14 });
        }

        internal static void NotificarLiquidacionIvaAceptada(int ventaId, int emisorId, int tramiteId, int version)
        {
            string texto = "Cliente aceptó liquidación IVA v" + version + " (Trámite #" + tramiteId + ").";
            NotificarPerfilesSilencioso(ventaId, emisorId, LiqIvaAceptada, texto, new[] { 14 });
        }

        internal static void NotificarInstruccionPagoContabilidad(int ventaId, int emisorId, int tramiteId, int instruccionId, decimal montoNeto)
        {
            string texto = string.Format(System.Globalization.CultureInfo.GetCultureInfo("es-EC"),
                "Instrucción de pago #{0} generada por cruce de saldos (Trámite #{1}). Neto a transferir: USD {2:N2}.",
                instruccionId, tramiteId, montoNeto);
            NotificarPerfilesSilencioso(ventaId, emisorId, LiqIvaPagoContabilidad, texto, new[] { 6, 16 });
        }

        internal static void NotificarPagoLiquidacionObservado(int ventaId, int emisorId, int tramiteId, int instruccionId, string observacion)
        {
            string texto = "Contabilidad observó instrucción #" + instruccionId + " (Trámite #" + tramiteId + "): " + (observacion ?? "");
            NotificarVendedorOPerfiles(ventaId, emisorId, LiqIvaPagoObservado, texto, new[] { 2, 3, 14 });
            NotificarPerfilesSilencioso(ventaId, emisorId, LiqIvaPagoObservado, texto, new[] { 14 });
        }

        internal static void NotificarTransferenciaFinalizada(int ventaId, int emisorId, int tramiteId, int instruccionId, string referencia)
        {
            string texto = "Transferencia confirmada por Contabilidad (Instrucción #" + instruccionId + ", Ref. " + referencia + ", Trámite #" + tramiteId + "). Proceso FINALIZADO.";
            NotificarVendedorOPerfiles(ventaId, emisorId, LiqIvaFinalizada, texto, new[] { 2, 3 });
            NotificarPerfilesSilencioso(ventaId, emisorId, LiqIvaFinalizada, texto, new[] { 14 });
        }

        private static void NotificarPerfilesSilencioso(int idVenta, int emisorId, string evento, string accion, int[] tiposUsuario)
        {
            if (idVenta <= 0) return;
            try
            {
                NotificarPerfiles(idVenta, emisorId, evento, accion, tiposUsuario, false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("NotificarPerfilesSilencioso error en venta {0}: {1}", idVenta, ex);
            }
        }

        private static void NotificarVendedorOPerfiles(int idVenta, int emisorId, string evento, string accion, int[] respaldoTipos)
        {
            if (idVenta <= 0) return;
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                    if (venta == null) return;
                    var receptores = new List<int>();
                    if (venta.idVendedor1.HasValue && venta.idVendedor1.Value > 0)
                    {
                        int? usuVendedor = db.VENDEDOR.Where(v => v.sec == venta.idVendedor1.Value || v.idUsuario == venta.idVendedor1.Value)
                            .Select(v => (int?)v.idUsuario).FirstOrDefault();
                        int candidato = usuVendedor ?? venta.idVendedor1.Value;
                        if (db.Usuario.Any(u => u.usu_secuencial == candidato && u.usu_estado == "A"))
                            receptores.Add(candidato);
                    }
                    if (receptores.Count == 0 && venta.idUser.HasValue && venta.idUser.Value > 0
                        && db.Usuario.Any(u => u.usu_secuencial == venta.idUser.Value && u.usu_estado == "A"))
                    {
                        receptores.Add(venta.idUser.Value);
                    }
                    if (receptores.Count > 0)
                        CrearMensajes(db, venta, emisorId, receptores, evento, accion, false);
                    else if (respaldoTipos != null && respaldoTipos.Length > 0)
                        CrearParaPerfiles(db, venta, emisorId, evento, accion, respaldoTipos, false);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("NotificarVendedorOPerfiles error en venta {0}: {1}", idVenta, ex);
            }
        }
    }
}
