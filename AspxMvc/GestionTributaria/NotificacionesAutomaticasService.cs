using System;
using System.Collections.Generic;
using System.Linq;

namespace AspxMvc
{
    internal static class NotificacionesAutomaticasService
    {
        internal const string Origen = "AUTO_FLUJO";
        internal const string VentaRegistrada = "VENTA_REGISTRADA";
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

        internal static void NotificarAnalisis(int idVenta, int emisorId, string evento, string accion, bool unica = true)
        {
            if (GestionTributaria.FacturacionElectronicaFlujoService.EsVenta(idVenta)
                || GestionTributaria.RepositorioTramitesService.EsVentaDeTramite(idVenta))
                return;
            NotificarPerfiles(idVenta, emisorId, evento, accion, new[] { 4, 10 }, unica);
        }

        internal static void NotificarFacturacionElectronica(int idVenta, int emisorId)
        {
            string bandeja = ObtenerBandejaElectronica(idVenta);
            NotificarPerfiles(idVenta, emisorId, VentaFacturacionElectronica,
                "Nueva venta disponible en " + bandeja + " de Servicio al Cliente.",
                new[] { 5, 8 }, true);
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
    }
}
