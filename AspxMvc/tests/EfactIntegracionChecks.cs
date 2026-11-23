using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.UI.WebControls;
using AspxMvc.Clases;
using Newtonsoft.Json.Linq;

internal static class EfactIntegracionChecks
{
    private static int checks;
    private static void Check(bool value, string label) { if (!value) throw new Exception(label); checks++; }
    private sealed class Handler : HttpMessageHandler
    {
        internal int Calls;
        internal string Method, Uri, Body, Accept;
        internal Exception Error;
        internal HttpStatusCode Status = HttpStatusCode.OK;
        internal byte[] Content = Encoding.UTF8.GetBytes("{}");
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++; Method = request.Method.Method; Uri = request.RequestUri.OriginalString;
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync();
            Accept = request.Headers.Accept.ToString();
            if (Error != null) throw Error;
            return new HttpResponseMessage(Status) { Content = new ByteArrayContent(Content) };
        }
    }
    private static EfactApiTransporte Transport(HttpClient client, bool reads, bool writes)
    {
        return new EfactApiTransporte(client, new Uri(EfactApiTransporte.BaseExistente), reads, writes);
    }
    private static EfactApiRespuesta Send(IEfactApiTransporte transport, HttpMethod method, string path, JObject body = null)
    {
        return transport.EnviarAsync(method, path, body).GetAwaiter().GetResult();
    }
    private static void TransportChecks()
    {
        var handler = new Handler();
        using (var client = new HttpClient(handler))
        {
            var disabled = Transport(client, false, false);
            Check(Send(disabled, HttpMethod.Get, "/api/documentos/compra?idUsuario=123").ResultadoDesconocido && handler.Calls == 0,
                "Transporte desactivado no consulta HTTP");
            Check(Send(disabled, HttpMethod.Post, "/api/Facturas/emitir", new JObject()).ResultadoDesconocido && handler.Calls == 0,
                "Escritura desactivada no envía HTTP");
            var enabled = Transport(client, true, true);
            foreach (string path in new[] { "https://otro.example/api/documentos/compra", "//otro.example/api/documentos/compra",
                "/api/../privado", "/api/%2e%2e/privado", "/api/documentos/compra#fragmento", "/api/no-documentada" })
                Check(Send(enabled, HttpMethod.Get, path).ResultadoDesconocido && handler.Calls == 0, "Destino no permitido rechazado antes de HTTP");
            Check(Send(enabled, HttpMethod.Delete, "/api/documentos/compra").ResultadoDesconocido && handler.Calls == 0, "Método no documentado rechazado");
            Check(Send(enabled, HttpMethod.Get, "/api/documentos/compra", new JObject()).ResultadoDesconocido && handler.Calls == 0, "GET sin cuerpo");
            Check(Send(enabled, HttpMethod.Post, "/api/Facturas/emitir").ResultadoDesconocido && handler.Calls == 0, "POST requiere JSON");
            var response = Send(enabled, HttpMethod.Get, "/api/documentos/compra?idUsuario=123");
            Check(response.HttpStatus == 200 && !response.ResultadoDesconocido && response.Contenido == "{}", "Respuesta HTTP simulada conservada");
            Check(handler.Method == "GET" && handler.Body == null && handler.Accept.Contains("application/json"), "Método y Accept JSON correctos");
            var body = new JObject { { "solicitudId", 456 } };
            Send(enabled, HttpMethod.Post, "/api/mobile/e-rubrica/solicitudes/pago", body);
            Check(handler.Method == "POST" && JToken.DeepEquals(JObject.Parse(handler.Body), body), "JSON transmitido sin reconstruir ni alterar valores");
            int previous = handler.Calls;
            Check(Send(enabled, HttpMethod.Post, "/api/Facturas/emitir", new JObject { { "grande", new string('x', EfactApiTransporte.MaximoSolicitudBytes) } }).ResultadoDesconocido
                && handler.Calls == previous, "Cota de solicitud antes de HTTP");
            foreach (HttpStatusCode status in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.BadRequest, HttpStatusCode.NotFound })
            {
                handler.Status = status;
                var rejected = Send(enabled, HttpMethod.Get, "/api/documentos/compra?idUsuario=123");
                Check(!rejected.ResultadoDesconocido && rejected.HttpStatus == (int)status, "Rechazo HTTP explícito conservado");
            }
            foreach (HttpStatusCode status in new[] { HttpStatusCode.RequestTimeout, HttpStatusCode.InternalServerError })
            {
                handler.Status = status;
                Check(Send(enabled, HttpMethod.Get, "/api/documentos/compra?idUsuario=123").ResultadoDesconocido, "Timeout/servidor no implica inexistencia ni rechazo definitivo");
            }
            handler.Status = HttpStatusCode.OK;
            handler.Content = new byte[EfactApiTransporte.MaximoRespuestaBytes + 1];
            Check(Send(enabled, HttpMethod.Get, "/api/documentos/compra?idUsuario=123").ResultadoDesconocido, "Respuesta demasiado grande no se procesa");
            handler.Content = new byte[] { 0xff, 0xff };
            Check(Send(enabled, HttpMethod.Get, "/api/documentos/compra?idUsuario=123").ResultadoDesconocido, "UTF8 inválido no confirma una operación");
            foreach (Exception error in new Exception[] { new TaskCanceledException(), new HttpRequestException(), new IOException() })
            {
                handler.Error = error; previous = handler.Calls;
                Check(Send(enabled, HttpMethod.Post, "/api/mobile/e-rubrica/solicitudes/pago", body).ResultadoDesconocido
                    && handler.Calls == previous + 1, "Interrupción conservada sin reintento automático");
            }
        }
        foreach (string url in new[] { "http://efact.numericasoftware.com/", "https://efact.numericasoftware.com.otro.example/",
            "https://usuario:clave@efact.numericasoftware.com/", "https://efact.numericasoftware.com:8443/" })
        {
            bool rejected = false;
            using (var client = new HttpClient(new Handler()))
                try { TransportWithBase(client, url); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "Base ajena, credenciales en URL, HTTP y puerto no permitido bloqueados");
        }
        Check(!EfactApiFabrica.IntegracionHabilitada, "La integracion requiere habilitacion general explicita");
        var operativo = EfactApiFabrica.CrearOperativo();
        Check(!operativo.PermiteLecturas && !operativo.PermiteEscrituras, "La fabrica operativa bloquea toda lectura y escritura por defecto");
        var factory = EfactApiFabrica.CrearSoloLecturaLocal(null);
        Check(!factory.PermiteLecturas && !factory.PermiteEscrituras, "Fábrica local sin autorización permanece desactivada");
    }
    private static void TransportWithBase(HttpClient client, string url) { new EfactApiTransporte(client, new Uri(url), true, true); }
    private static void ProductionReadPolicyChecks()
    {
        var settings = new System.Collections.Generic.Dictionary<string, string>
        {
            { "EfactAmbiente", "PRODUCCION" }, { "EfactApiBaseConfirmada", EfactApiTransporte.BaseExistente },
            { "EfactApiLecturasLocalHabilitadas", "true" }, { "EfactApiLecturasProduccionAutorizadas", "true" },
            { "EfactApiAccesoAnonimoConfirmado", "true" }
        };
        Func<string, string> read = key => settings.ContainsKey(key) ? settings[key] : null;
        Check(EfactApiFabrica.LecturasProduccionAutorizadas(read), "Política simulada exige producción, autorización de lecturas y acceso confirmado");
        foreach (string key in settings.Keys.ToArray())
        {
            string value = settings[key]; settings.Remove(key);
            Check(!EfactApiFabrica.LecturasProduccionAutorizadas(read), "Sin " + key + " no se autorizan lecturas productivas");
            settings[key] = value;
        }
        settings["EfactApiLecturasProduccionAutorizadas"] = "false";
        settings["EfactApiAmbientePruebasConfirmado"] = "true";
        Check(!EfactApiFabrica.LecturasProduccionAutorizadas(read), "Un marcador antiguo de pruebas no autoriza producción");
        settings["EfactApiLecturasProduccionAutorizadas"] = "true";
        settings["EfactApiAccesoAnonimoConfirmado"] = "false";
        Check(!EfactApiFabrica.LecturasProduccionAutorizadas(read), "Rutas desbloqueadas no sustituyen autenticación confirmada");
        settings["EfactApiAccesoAnonimoConfirmado"] = "true";
        settings["EfactAmbiente"] = "PRUEBAS";
        Check(!EfactApiFabrica.LecturasProduccionAutorizadas(read), "La base conocida no se trata como sandbox");
        Check(!EfactApiFabrica.LecturasProduccionAutorizadas(null), "Sin configuración no se autorizan lecturas productivas");
    }
    private sealed class NoReserva : IEfactOperacionRepositorio
    {
        internal int Calls;
        public bool Disponible { get { Calls++; throw new Exception("Una función desactivada no debe acceder a persistencia."); } }
        public EfactOperacionPersistida Consultar(EfactOperacionSolicitud request) { Calls++; throw new Exception("No consultar."); }
        public bool IntentarIniciar(EfactOperacionSolicitud request) { Calls++; throw new Exception("No reservar."); }
        public void Completar(EfactOperacionSolicitud request, EfactOperacionResultado result) { Calls++; throw new Exception("No completar."); }
    }
    private static void IndependentActivationChecks()
    {
        var functions = Enum.GetValues(typeof(EfactFuncion)).Cast<EfactFuncion>().ToArray();
        var none = new EfactActivacionFunciones(key => null, true);
        Check(functions.All(f => !none.Habilitada(f)) && !none.AlgunaLectura, "Todas las funciones quedan desactivadas sin configuración");
        foreach (EfactFuncion selected in functions)
        {
            string flag = EfactActivacionFunciones.Clave(selected);
            var policy = new EfactActivacionFunciones(key => key == flag ? "true" : null, true);
            Check(functions.All(f => policy.Habilitada(f) == (f == selected)), "Activar " + selected + " no activa otra funcionalidad");
        }
        var readsOnly = new EfactActivacionFunciones(key => "true", false);
        Check(functions.All(f => readsOnly.Habilitada(f) == EfactActivacionFunciones.EsLectura(f)), "El bloqueo de escrituras prevalece sobre todos los flags");
        var invalid = new EfactActivacionFunciones(key => "sí", true);
        Check(functions.All(f => !invalid.Habilitada(f)), "Valores de activación inválidos no habilitan funciones");
        var handler = new Handler();
        using (var client = new HttpClient(handler))
        {
            var onlyBalance = new EfactActivacionFunciones(key => key == "EfactSaldoLocalHabilitado" ? "true" : null, true);
            var transport = new EfactApiTransporte(client, new Uri(EfactApiTransporte.BaseExistente), true, true, onlyBalance);
            Check(Send(transport, HttpMethod.Get, "/api/mobile/e-rubrica/solicitudes/456/estado-pago?idUsuario=123").ResultadoDesconocido
                && handler.Calls == 0, "Saldo habilitado no permite consulta de pagos");
            Check(Send(transport, HttpMethod.Post, "/api/Facturas/emitir", new JObject()).ResultadoDesconocido && handler.Calls == 0,
                "Saldo habilitado no permite emisión de facturas");
            var repository = new NoReserva();
            var documents = new EfactDocumentosService(transport, new EfactOperacionCoordinador(repository));
            Check(documents.SolicitarRecargaAsync(null, null).GetAwaiter().GetResult().Estado == "RECHAZADA" && repository.Calls == 0,
                "Compra desactivada no reserva ni consulta SQL");
            Check(documents.EmitirFacturaAsync(null, null).GetAwaiter().GetResult().Estado == "RECHAZADA" && repository.Calls == 0,
                "Emisión desactivada no reserva ni consulta SQL");
            Check(new EfactFirmaService(transport, repository).SolicitarPagoAsync(null, 456, null).GetAwaiter().GetResult().Estado == "RECHAZADA"
                && repository.Calls == 0 && handler.Calls == 0, "Pago desactivado no reserva ni ejecuta otro POST");
            Check(!new EfactFirmaService(transport).ConsultarUanatacaAsync(456).GetAwaiter().GetResult().Disponible && handler.Calls == 0,
                "Consultar saldo no habilita Uanataca");
            Check(Send(transport, HttpMethod.Get, "/api/documentos/compra?idUsuario=123").HttpStatus == 200 && handler.Calls == 1,
                "Solo la lectura de saldo expresamente habilitada llega al handler simulado");
        }
    }
    private sealed class PanelFixture : AspxMvc.Controls.EfactIntegracionPanel
    {
        internal PanelFixture()
        {
            litEstadoEfact = new Literal(); litDetalleEfact = new Literal(); btnSaldoEfact = new Button();
            btnOperacionesEfact = new Button(); btnConsultarEstadoEfact = new Button(); pnlOperacionesEfact = new Panel();
            ddlOperacionEfact = new DropDownList(); imgEvidenciaEfact = new Image(); lnkEvidenciaEfact = new HyperLink();
        }
        internal bool Inactivo { get { return !btnSaldoEfact.Enabled && !btnOperacionesEfact.Enabled && litEstadoEfact.Text.Contains("desactivada"); } }
        internal bool Firma { get { return !btnSaldoEfact.Visible; } }
        internal bool SoloLocal { get { return btnOperacionesEfact.Enabled && !btnSaldoEfact.Enabled && !btnConsultarEstadoEfact.Enabled; } }
        internal bool SoloSaldo { get { return btnOperacionesEfact.Enabled && btnSaldoEfact.Enabled && !btnConsultarEstadoEfact.Enabled; } }
        internal bool SoloEstado { get { return btnOperacionesEfact.Enabled && !btnSaldoEfact.Enabled && btnConsultarEstadoEfact.Enabled; } }
    }
    private static void PreparedPanelChecks()
    {
        var handler = new Handler();
        using (var client = new HttpClient(handler))
        using (var panel = new PanelFixture())
        {
            var disabled = new EfactApiTransporte(client, new Uri(EfactApiTransporte.BaseExistente), false, false);
            panel.PrepararDisponibilidad("DOCUMENTOS", true, disabled);
            Check(panel.SoloLocal, "Operaciones SQL locales no requieren habilitar API ni saldo");
            panel.PrepararDisponibilidad("FIRMA", true, disabled);
            Check(panel.SoloLocal && panel.Firma, "Firma permite revisar SQL local sin habilitar pagos ni Uanataca");
            var balance = new EfactApiTransporte(client, new Uri(EfactApiTransporte.BaseExistente), true, false,
                new EfactActivacionFunciones(key => key == "EfactSaldoLocalHabilitado" ? "true" : null, false));
            panel.PrepararDisponibilidad("DOCUMENTOS", true, balance);
            Check(panel.SoloSaldo, "Saldo autorizado no activa seguimiento externo");
            panel.PrepararDisponibilidad("DOCUMENTOS", false, balance);
            Check(panel.Inactivo, "Sin contexto local se bloquean también los controles con transporte permitido");
            var payment = new EfactApiTransporte(client, new Uri(EfactApiTransporte.BaseExistente), true, false,
                new EfactActivacionFunciones(key => key == "EfactSeguimientoPagoLocalHabilitado" ? "true" : null, false));
            panel.PrepararDisponibilidad("FIRMA", true, payment);
            Check(panel.SoloEstado && panel.Firma && !payment.PermiteFuncion(EfactFuncion.Uanataca), "Consulta de pago no habilita saldo ni sincronización Uanataca");
            Check(handler.Calls == 0, "Preparar controles locales no ejecuta HTTP");
        }
        Check(!EfactApiFabrica.PuedeConsultarPersistenciaLocal(null), "Sin contexto o sesión no se habilita el listado SQL");
        var saldo = new EfactSaldoDocumentosResultado { ConsultaCorrecta = true, SaldoDocumentos = 0,
            FechaUltimaRecarga = new DateTimeOffset(2026, 10, 14, 10, 0, 0, TimeSpan.Zero), CantidadHistorial = 2 };
        string text = AspxMvc.Controls.EfactIntegracionPanel.DescribirSaldo(saldo);
        Check(text.Contains("Sin documentos disponibles") && text.Contains("14/10/2026") && text.Contains("informados: 2"), "Saldo muestra cero, fecha e historial documentados por separado");
        Check(AspxMvc.Controls.EfactIntegracionPanel.DescribirSaldo(new EfactSaldoDocumentosResultado { Mensaje = "Saldo sin confirmar" }) == "Saldo sin confirmar",
            "Saldo desconocido no se presenta como cero");
        text = AspxMvc.Controls.EfactIntegracionPanel.DescribirRecarga(new EfactRecargaResultado { ConsultaCorrecta = true,
            Estado = "Aprobado", Aprobada = true, SaldoAplicado = false, Documentos = 50, MontoTotal = 23m, CodFactura = 456 });
        Check(text.Contains("Documentos: 50") && text.Contains("Monto: 23") && text.Contains("Código factura: 456")
            && text.Contains("Saldo aplicado: No") && text.Contains("Autorizada: Sin confirmar"), "Recarga muestra campos disponibles sin inferir aplicación de saldo ni autorización");
        AspxMvc.Controls.EfactIntegracionPanel.ExigirReporteCoherente(782, 782);
        AspxMvc.Controls.EfactIntegracionPanel.ExigirReporteCoherente(782, null);
        AspxMvc.Controls.EfactIntegracionPanel.ExigirReporteCoherente(null, 782);
        bool rejected = false;
        try { AspxMvc.Controls.EfactIntegracionPanel.ExigirReporteCoherente(782, 999); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "Reporte contradictorio se rechaza antes de mostrar o conservar su estado");
    }
    private static void EvidenceAccessChecks()
    {
        using (var panel = new PanelFixture())
        {
            panel.Preparar(123, "DOCUMENTOS", 23); Check(panel.Visible && panel.Inactivo, "Panel Efact desactivado no consulta SQL ni HTTP");
            panel.Preparar(123, "FIRMA", 23); Check(panel.Firma && panel.Inactivo, "Firma conserva estados separados sin consulta de saldo");
            panel.Preparar(123, "OTRO_PROVEEDOR", 23); Check(!panel.Visible, "Panel no altera servicios de otros proveedores");
        }
        var operation = new EfactOperacionSolicitud { ClienteId = 1, IdUsuario = 123, VentaId = 23, Proveedor = "Efact", Ambiente = "simulado",
            Tipo = "RECARGA_DOCUMENTOS", ClaveOperacion = "23", RequestId = "operacion-estable", HuellaSolicitud = new string('a', 64) };
        string token = AspxMvc.GestionTributaria.EfactEvidenciaDescarga.CrearToken(7, operation);
        Check((int)AspxMvc.GestionTributaria.EfactEvidenciaDescarga.LeerToken(token, 7)["cliente"] == 1, "Descarga identifica operación con token protegido");
        foreach (string candidate in new[] { "invalido", token.Substring(0, token.Length - 3) + "xxx" })
        {
            bool rejected = false;
            try { AspxMvc.GestionTributaria.EfactEvidenciaDescarga.LeerToken(candidate, 7); } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "Descarga rechaza token alterado o inválido");
        }
        bool otherUser = false;
        try { AspxMvc.GestionTributaria.EfactEvidenciaDescarga.LeerToken(token, 8); } catch (InvalidOperationException) { otherUser = true; }
        Check(otherUser, "Token de evidencia no se transfiere a otro usuario CRM");
        var expired = new JObject { { "vence", DateTime.UtcNow.AddMinutes(-1).Ticks } };
        string oldToken = HttpServerUtility.UrlTokenEncode(MachineKey.Protect(Encoding.UTF8.GetBytes(expired.ToString()), "CRM.Efact.Evidencia.v1", "7"));
        bool oldRejected = false;
        try { AspxMvc.GestionTributaria.EfactEvidenciaDescarga.LeerToken(oldToken, 7); } catch (InvalidOperationException) { oldRejected = true; }
        Check(oldRejected, "La descarga rechaza enlaces vencidos");
        var context = new HttpContext(new HttpRequest("", "http://localhost/GestionTributaria/EfactEvidencia.ashx", ""), new HttpResponse(new StringWriter()));
        new AspxMvc.GestionTributaria.EfactEvidenciaDescarga().ProcessRequestAsync(context).GetAwaiter().GetResult();
        Check(context.Response.StatusCode == 403, "Descarga desactivada o sin sesión bloquea antes de SQL y HTTP");
    }
    private static void AuditLinkageChecks()
    {
        // 1. solicitudId de firma no debe persistirse ni enviarse como purchaseId
        var firmaOp = new EfactOperacionSolicitud {
            ClienteId = 1, IdUsuario = 167, VentaId = 23, Proveedor = "Efact", Ambiente = "PRODUCCION",
            Tipo = "FIRMA_SOLICITUD", ClaveOperacion = "23", RequestId = "firma-req-1", HuellaSolicitud = new string('a', 64)
        };
        bool rej1 = false;
        try {
            EfactOperacionValidacion.Resultado(firmaOp, new EfactOperacionResultado {
                Estado = "CONFIRMADA", PurchaseId = "e28c9a421b7e42c6a8ef88ec6c96bacf"
            });
        } catch (InvalidOperationException) { rej1 = true; }
        Check(rej1, "1. solicitudId de firma no debe persistirse ni enviarse como purchaseId");

        // 2. purchaseId de recargas no debe persistirse ni enviarse como solicitudId
        var recargaOp = new EfactOperacionSolicitud {
            ClienteId = 1, IdUsuario = 167, VentaId = 23, Proveedor = "Efact", Ambiente = "PRODUCCION",
            Tipo = "RECARGA_DOCUMENTOS", ClaveOperacion = "23", RequestId = "recarga-req-1", HuellaSolicitud = new string('a', 64)
        };
        bool rej2 = false;
        try {
            EfactOperacionValidacion.Resultado(recargaOp, new EfactOperacionResultado {
                Estado = "CONFIRMADA", SolicitudId = 458
            });
        } catch (InvalidOperationException) { rej2 = true; }
        Check(rej2, "2. purchaseId de recargas no debe persistirse ni enviarse como solicitudId");

        // 3. El panel en modo FIRMA debe rechazar cadenas alfanuméricas tipo GUID / purchaseId
        bool rej3 = false;
        try {
            AspxMvc.Controls.EfactIntegracionPanel.ValidarIdentificadorDirecto("FIRMA", "e28c9a421b7e42c6a8ef88ec6c96bacf");
        } catch (InvalidOperationException) { rej3 = true; }
        Check(rej3, "3. El panel en modo FIRMA debe rechazar cadenas alfanuméricas tipo GUID / purchaseId");

        // 4. El panel en modo DOCUMENTOS debe rechazar identificadores puramente numéricos de firma (solicitudId)
        bool rej4 = false;
        try {
            AspxMvc.Controls.EfactIntegracionPanel.ValidarIdentificadorDirecto("DOCUMENTOS", "458");
        } catch (InvalidOperationException) { rej4 = true; }
        Check(rej4, "4. El panel en modo DOCUMENTOS debe rechazar identificadores puramente numéricos de firma");

        // 5. La consulta directa en ambos modos NO debe crear operaciones en base de datos (repositorio.IntentarIniciar no se invoca)
        var noReserveRepo = new NoReserva();
        var handler = new Handler();
        using (var client = new HttpClient(handler))
        {
            var disabled = Transport(client, false, false);
            var docService = new EfactDocumentosService(disabled);
            var recargaRes = docService.ConsultarRecargaAsync("e28c9a421b7e42c6a8ef88ec6c96bacf", 167).GetAwaiter().GetResult();
            Check(noReserveRepo.Calls == 0 && !recargaRes.ConsultaCorrecta, "5a. Consulta de recarga no reserva en DB");

            var firmaService = new EfactFirmaService(disabled);
            var pagoRes = firmaService.ConsultarPagoAsync(458, 167).GetAwaiter().GetResult();
            var uanatacaRes = firmaService.ConsultarUanatacaAsync(458).GetAwaiter().GetResult();
            Check(noReserveRepo.Calls == 0 && !pagoRes.Disponible && !uanatacaRes.Disponible, "5b. Consulta de firma no reserva en DB");
        }

        // 6. La consulta de recarga debe requerir purchaseId e idUsuario
        using (var client = new HttpClient(handler))
        {
            var transport = Transport(client, true, false);
            var docService = new EfactDocumentosService(transport);
            Check(!docService.ConsultarRecargaAsync(null, 167).GetAwaiter().GetResult().ConsultaCorrecta, "6a. Consulta recarga requiere purchaseId");
            Check(!docService.ConsultarRecargaAsync("e28c9a421b7e42c6a8ef88ec6c96bacf", 0).GetAwaiter().GetResult().ConsultaCorrecta, "6b. Consulta recarga requiere idUsuario");
        }

        // 7. La consulta de pago debe requerir solicitudId (y idUsuario), sin tocar recargas
        using (var client = new HttpClient(handler))
        {
            var transport = Transport(client, true, false);
            var firmaService = new EfactFirmaService(transport);
            Check(!firmaService.ConsultarPagoAsync(0, 167).GetAwaiter().GetResult().Disponible, "7a. Consulta de pago requiere solicitudId > 0");
            Check(!firmaService.ConsultarPagoAsync(458, 0).GetAwaiter().GetResult().Disponible, "7b. Consulta de pago requiere idUsuario > 0");
        }

        // 8. La consulta de Uanataca debe requerir solicitudId, sin tocar recargas
        using (var client = new HttpClient(handler))
        {
            var transport = Transport(client, true, false);
            var firmaService = new EfactFirmaService(transport);
            Check(!firmaService.ConsultarUanatacaAsync(0).GetAwaiter().GetResult().Disponible, "8. Consulta de Uanataca requiere solicitudId > 0");
        }

        // 9. Doble clic o repetición en compra: ClaveOperacion debe ser VentaId
        var recargaOpValida = new EfactOperacionSolicitud {
            ClienteId = 1, IdUsuario = 167, VentaId = 23, Proveedor = "Efact", Ambiente = "PRODUCCION",
            Tipo = "RECARGA_DOCUMENTOS", ClaveOperacion = "23", RequestId = "recarga-crm-23-167", HuellaSolicitud = new string('a', 64)
        };
        EfactOperacionValidacion.Solicitud(recargaOpValida);
        bool rej9 = false;
        try {
            var recargaOpInvalida = new EfactOperacionSolicitud {
                ClienteId = 1, IdUsuario = 167, VentaId = 23, Proveedor = "Efact", Ambiente = "PRODUCCION",
                Tipo = "RECARGA_DOCUMENTOS", ClaveOperacion = "REC-23-" + DateTime.UtcNow.Ticks, RequestId = "req", HuellaSolicitud = new string('a', 64)
            };
            EfactOperacionValidacion.Solicitud(recargaOpInvalida);
        } catch (InvalidOperationException) { rej9 = true; }
        Check(rej9, "9. Clave no canónica de recarga rechazada; se exige ClaveOperacion == VentaId");

        // 10. La emisión de factura debe asociar VentaId, FacturaId y ClienteId sin confundir sus identificadores
        var emisionValida = new EfactOperacionSolicitud {
            ClienteId = 1, IdUsuario = 167, VentaId = 23, FacturaId = 45, Proveedor = "Efact", Ambiente = "PRODUCCION",
            Tipo = "EMISION_FACTURA", ClaveOperacion = "45", RequestId = "factura-crm-23-45", HuellaSolicitud = new string('a', 64)
        };
        EfactOperacionValidacion.Solicitud(emisionValida);
        bool rej10a = false;
        try {
            var emisionSinFactura = new EfactOperacionSolicitud {
                ClienteId = 1, IdUsuario = 167, VentaId = 23, FacturaId = null, Proveedor = "Efact", Ambiente = "PRODUCCION",
                Tipo = "EMISION_FACTURA", ClaveOperacion = "23", RequestId = "factura-crm-23-1", HuellaSolicitud = new string('a', 64)
            };
            EfactOperacionValidacion.Solicitud(emisionSinFactura);
        } catch (InvalidOperationException) { rej10a = true; }
        Check(rej10a, "10a. Emisión de factura requiere FacturaId local y ClaveOperacion == FacturaId");

        bool rej10b = false;
        try {
            EfactOperacionValidacion.Resultado(emisionValida, new EfactOperacionResultado {
                Estado = "CONFIRMADA"
            });
        } catch (InvalidOperationException) { rej10b = true; }
        Check(rej10b, "10b. Resultado de emisión requiere CodFactura externo sin alterar FacturaId");
    }
    public static int Main()
    {
        try
        {
            TransportChecks();
            ProductionReadPolicyChecks();
            IndependentActivationChecks();
            EvidenceAccessChecks();
            PreparedPanelChecks();
            AuditLinkageChecks();
            int transportChecks = checks;
            int operations = EfactOperacionesChecks.Run();
            int documents = EfactDocumentosChecks.Run();
            int signature = EfactFirmaChecks.Run();
            Console.WriteLine("Transporte: " + transportChecks + "; operaciones: " + operations + "; documentos/facturas: " + documents + "; firma/pagos/evidencias: " + signature + ".");
            Console.WriteLine((transportChecks + operations + documents + signature) + " comprobaciones simuladas correctas. Sin SQL ni HTTP real.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
    }
}
