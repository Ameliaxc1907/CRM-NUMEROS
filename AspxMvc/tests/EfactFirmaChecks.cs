using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AspxMvc.Clases;
using Newtonsoft.Json.Linq;

public static class EfactFirmaChecks
{
    private static int checks;
    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException("Firma Efact: " + label);
        checks++;
    }
    private static EfactApiRespuesta Response(string json, int status = 200)
    {
        return new EfactApiRespuesta { HttpStatus = status, Contenido = json, ResultadoDesconocido = false };
    }
    private const string Pago = "{\"solicitudId\":458,\"status\":\"PENDIENTE_PAGO\",\"paymentUrl\":\"https://pagomedios.com/checkout/prueba\",\"checkoutUrl\":\"https://pagomedios.com/checkout/prueba\"}";
    private const string EstadoPago = "{\"solicitudId\":458,\"idUsuario\":123,\"idReporte\":782,\"estado\":\"PENDIENTE\",\"pagoAprobado\":false,\"estadoBackOffice\":\"pendiente\",\"fechaSolicitud\":\"2026-10-14T10:30:00\",\"fechaPago\":null}";
    private const string Firma = "{\"solicitudId\":458,\"idReporte\":782,\"idUsuario\":123,\"status\":\"TRANSFERENCIA_REGISTRADA\",\"subtotal\":35.00,\"iva\":5.25,\"total\":40.25}";
    private const string Proveedor = "{\"success\":true,\"created\":false,\"statusCode\":200,\"providerStatus\":\"APPROVED\",\"providerStatusText\":\"APROBADO\"}";

    private sealed class Transport : IEfactApiTransporte
    {
        internal bool Read = true, Write = true;
        internal int Calls;
        internal string Path;
        internal HttpMethod Method;
        internal JObject Body;
        internal Func<Task<EfactApiRespuesta>> Reply;
        public bool PermiteLecturas { get { return Read; } }
        public bool PermiteEscrituras { get { return Write; } }
        public Task<EfactApiRespuesta> EnviarAsync(HttpMethod method, string path, JObject body)
        {
            Interlocked.Increment(ref Calls); Method = method; Path = path; Body = body == null ? null : (JObject)body.DeepClone();
            return Reply == null ? Task.FromResult(Response(Pago)) : Reply();
        }
    }
    private sealed class Repository : IEfactOperacionRepositorio
    {
        internal readonly Dictionary<string, EfactOperacionPersistida> Rows = new Dictionary<string, EfactOperacionPersistida>();
        internal int Reads, Reserves, Completes;
        internal bool FailComplete;
        public bool Disponible { get { return true; } }
        private static string Key(EfactOperacionSolicitud value) { return value.ClienteId + ":" + value.Tipo + ":" + value.ClaveOperacion; }
        public EfactOperacionPersistida Consultar(EfactOperacionSolicitud request)
        {
            lock (Rows) { Reads++; EfactOperacionPersistida row; return Rows.TryGetValue(Key(request), out row) ? row : null; }
        }
        public bool IntentarIniciar(EfactOperacionSolicitud request)
        {
            lock (Rows)
            {
                Reserves++; if (Rows.ContainsKey(Key(request))) return false;
                Rows.Add(Key(request), new EfactOperacionPersistida { Solicitud = EfactOperacionValidacion.Copiar(request),
                    Resultado = new EfactOperacionResultado { Estado = "RESULTADO_DESCONOCIDO" } }); return true;
            }
        }
        public void Completar(EfactOperacionSolicitud request, EfactOperacionResultado result)
        {
            lock (Rows)
            {
                Completes++; if (FailComplete) throw new InvalidOperationException("Fallo ficticio de persistencia.");
                Rows[Key(request)].Resultado = result;
            }
        }
        internal EfactOperacionSolicitud Source()
        {
            var request = Operation("FIRMA_SOLICITUD", "venta-firma", new JObject { { "solIdentificacion", "FICTICIO" } });
            Rows[Key(request)] = new EfactOperacionPersistida { Solicitud = EfactOperacionValidacion.Copiar(request),
                Resultado = new EfactOperacionResultado { Estado = "PENDIENTE", SolicitudId = 458, IdUsuario = 123, IdReporte = 782 } };
            return request;
        }
    }
    private static EfactOperacionSolicitud Operation(string type, string key, JObject body)
    {
        return new EfactOperacionSolicitud { ClienteId = 99, IdUsuario = 123, VentaId = 77, Proveedor = "Efact", Ambiente = "SIMULADO",
            Tipo = type, ClaveOperacion = key, RequestId = "simulado-" + type + "-" + key, HuellaSolicitud = EfactOperacionValidacion.Huella(body) };
    }
    private static EfactOperacionSolicitud Payment() { return Operation("FIRMA_PAGO", "458", new JObject { { "solicitudId", 458 } }); }
    private static string Svg(string xml) { return "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)); }

    public static int Run()
    {
        checks = 0;
        Preparation(); Parsing(); Payments(); Queries(); Evidence();
        return checks;
    }
    private static void Preparation()
    {
        var data = new JObject { { "solTipoPersona", "NATURAL" }, { "solIdentificacion", "FICTICIO" },
            { "solNombres", "PRUEBA" }, { "cedulaFrontalBase64", "AQID" } };
        var prepared = EfactFirmaService.PrepararSolicitud(data);
        Check(prepared.Preparada && !prepared.ListaParaEnviar, "Solicitud preparada permanece bloqueada por contrato incompleto");
        Check(JToken.DeepEquals(data, prepared.Cuerpo), "Constructor conserva solo los campos entregados sin inventarlos");
        data["solNombres"] = "OTRO"; Check((string)prepared.Cuerpo["solNombres"] == "PRUEBA", "Preparación independiente del objeto original");
        Check(!EfactFirmaService.PrepararSolicitud(null).Preparada, "Datos nulos rechazados");
        Check(!EfactFirmaService.PrepararSolicitud(new JObject { { "campoInventado", "valor" } }).Preparada, "Campo no documentado rechazado");
        Check(!EfactFirmaService.PrepararSolicitud(new JObject { { "solNombres", new JArray(1) } }).Preparada, "Estructura no documentada rechazada");
        Check(!EfactFirmaService.PrepararSolicitud(new JObject { { "cedulaFrontalBase64", "secreto-no-base64" } }).Preparada, "Documento inválido no pasa preparación");
        var company = new JObject { { "solCompanyName", "EMPRESA FICTICIA" }, { "solIdentificationManager", "FICTICIO" } };
        Check(EfactFirmaService.PrepararSolicitud(company).Preparada && !EfactFirmaService.PrepararSolicitud(company).ListaParaEnviar,
            "Empresa/representante no inventan obligatoriedad ni habilitan envío");
        var transport = new Transport(); var repository = new Repository();
        var result = new EfactFirmaService(transport, repository).CrearSolicitudAsync(Payment(), data).GetAwaiter().GetResult();
        Check(result.Estado == "RECHAZADA" && transport.Calls == 0 && repository.Reserves == 0, "Creación de firma no envía ni reserva con contrato incompleto");
        var operation = Operation("FIRMA_SOLICITUD", "firma-local", data);
        var descriptor = EfactFirmaService.PrepararSolicitud(operation, data);
        Check(descriptor.Preparada && !descriptor.ListaParaEnviar && descriptor.Ruta == EfactFirmaService.RutaSolicitud + "?idUsuario=123",
            "Descriptor local utiliza la ruta documentada y la cuenta de la operación, sin habilitar envío");
        Check(descriptor.Operacion.IdUsuario == operation.IdUsuario && descriptor.Operacion.RequestId == operation.RequestId
            && descriptor.Operacion.HuellaSolicitud == EfactOperacionValidacion.Huella(descriptor.Cuerpo), "Descriptor conserva identificadores y huella canónica del JSON");
        operation.IdUsuario = 999; data["solNombres"] = "CAMBIADO";
        Check(descriptor.Operacion.IdUsuario == 123 && (string)descriptor.Cuerpo["solNombres"] == "OTRO", "Descriptor no cambia al mutar los datos de origen");
        Check(!EfactFirmaService.PrepararSolicitud(null, data).Preparada, "Descriptor sin operación no acredita identidad local");
        Check(!EfactFirmaService.PrepararSolicitud(Payment(), data).Preparada, "Operación de pago no prepara una solicitud de firma");
        operation = Operation("FIRMA_SOLICITUD", "firma-local", data); operation.HuellaSolicitud = new string('a', 64);
        Check(!EfactFirmaService.PrepararSolicitud(operation, data).Preparada, "Otra huella no prepara el JSON de firma");
        operation = Operation("FIRMA_SOLICITUD", "firma-local", data); operation.IdUsuario = 0;
        Check(!EfactFirmaService.PrepararSolicitud(operation, data).Preparada, "Descriptor rechaza identificador externo inválido");
        operation = Operation("FIRMA_SOLICITUD", "firma-local", data);
        result = new EfactFirmaService(transport, repository).CrearSolicitudAsync(operation, data).GetAwaiter().GetResult();
        Check(result.Estado == "RECHAZADA" && transport.Calls == 0 && repository.Reads == 0 && repository.Reserves == 0,
            "Preparación local válida sigue sin consultar SQL, reservar ni enviar HTTP");
    }
    private static void Parsing()
    {
        var signature = EfactFirmaService.InterpretarSolicitudFirma(Response(Firma), 123);
        Check(signature.Estado == "PENDIENTE" && signature.SolicitudId == 458 && signature.IdReporte == 782 && signature.IdUsuario == 123, "Respuesta de transferencia conserva IDs y estado pendiente");
        Check(!signature.PagoAprobado.HasValue && signature.EstadoBackOffice == null, "Transferencia registrada no acredita pago ni BackOffice");
        Check(EfactFirmaService.InterpretarSolicitudFirma(Response(Firma), 999).Estado == "RESULTADO_DESCONOCIDO", "Otra cuenta no se vincula a la firma");
        Check(EfactFirmaService.InterpretarSolicitudFirma(Response(Firma.Replace("40.25", "40.26")), 123).Estado == "RESULTADO_DESCONOCIDO", "Importes inconsistentes no se aceptan");
        foreach (string json in new[] { "", "{}", "[]", "null", "no-json", Firma + "{}" })
            Check(EfactFirmaService.InterpretarSolicitudFirma(Response(json), 123).Estado == "RESULTADO_DESCONOCIDO", "Respuesta de firma vacía/incompleta/ilegible");
        foreach (int http in new[] { 400, 401, 403, 404, 409 })
            Check(EfactFirmaService.InterpretarSolicitudFirma(Response(Firma, http), 123).Estado == "RECHAZADA", "HTTP de rechazo no confirma firma");
        foreach (int http in new[] { 0, 408, 500, 503 })
            Check(EfactFirmaService.InterpretarSolicitudFirma(Response(Firma, http), 123).Estado == "RESULTADO_DESCONOCIDO", "HTTP incierto conserva resultado desconocido");
        var payment = EfactFirmaService.InterpretarSolicitudPago(Response(Pago), 458);
        Check(payment.Estado == "PENDIENTE" && !payment.PagoAprobado.HasValue && payment.PaymentUrl != null, "Checkout no es un pago efectuado");
        Check(EfactFirmaService.InterpretarSolicitudPago(Response(Pago), 999).Estado == "RESULTADO_DESCONOCIDO", "Otra solicitud no recibe el pago");
        Check(EfactFirmaService.InterpretarSolicitudPago(Response(Pago.Replace("{", "{\"success\":false,")), 458).Estado == "RESULTADO_DESCONOCIDO", "success falso no acredita identificadores de pago");
        Check(EfactFirmaService.InterpretarSolicitudPago(Response(Pago.Replace("\"solicitudId\":458", "\"solicitudId\":999,\"solicitudId\":458")), 458).Estado == "RESULTADO_DESCONOCIDO", "IDs duplicados y contradictorios no se sobrescriben al leer JSON");
        foreach (string url in new[] { "http://pagomedios.com/checkout/x", "https://malicioso.com/checkout/x", "https://pagomedios.com.ejemplo.com/checkout/x",
            "https://sub.pagomedios.com/checkout/x", "https://usuario@pagomedios.com/checkout/x", "https://pagomedios.com:8443/checkout/x",
            "https://pagomedios.com/checkout/x#fragmento", "https://pagomedios.com/otro/x", "https://pagomedios.com/checkout/", " https://pagomedios.com/checkout/x", "javascript:alert(1)" })
            Check(!EfactFirmaService.EnlacePagoSeguro(url), "Enlace de pago no permitido rechazado");
        Check(EfactFirmaService.EnlacePagoSeguro("https://pagomedios.com/checkout/ficticio?token=NO_REAL"), "Host HTTPS exacto y checkout permitido");
        Check(EfactFirmaService.InterpretarSolicitudPago(Response(Pago.Replace("pagomedios.com", "evil.example")), 458).Estado == "RESULTADO_DESCONOCIDO", "Respuesta con enlace inseguro no se ofrece");
        Check(EfactFirmaService.InterpretarSolicitudPago(new EfactApiRespuesta { HttpStatus = 200, Contenido = Pago }, 458).Estado == "RESULTADO_DESCONOCIDO", "Respuesta marcada desconocida no se confirma");
    }
    private static void Payments()
    {
        var off = new Transport { Write = false }; var offRepository = new Repository();
        var offResult = new EfactFirmaService(off, offRepository).SolicitarPagoAsync(Payment(), 458, offRepository.Source()).GetAwaiter().GetResult();
        Check(offResult.Estado == "RECHAZADA" && off.Calls == 0 && offRepository.Reads == 0 && offRepository.Reserves == 0, "Gate off no hace SQL ni HTTP de pago");
        var transport = new Transport(); var repository = new Repository(); var source = repository.Source();
        var service = new EfactFirmaService(transport, repository); var operation = Payment();
        Check(service.SolicitarPagoAsync(operation, 458).GetAwaiter().GetResult().Estado == "RECHAZADA" && transport.Calls == 0, "Sin origen durable no se paga");
        var result = service.SolicitarPagoAsync(operation, 458, source).GetAwaiter().GetResult();
        Check(result.Estado == "PENDIENTE" && repository.Reserves == 1 && repository.Completes == 1, "Pago usa reserva durable simulada antes del POST");
        Check(transport.Method == HttpMethod.Post && transport.Path == EfactFirmaService.RutaPago
            && transport.Body.Properties().Count() == 1 && (long)transport.Body["solicitudId"] == 458, "JSON de pago solo contiene solicitudId");
        service.SolicitarPagoAsync(operation, 458, source).GetAwaiter().GetResult();
        Check(transport.Calls == 1, "Doble clic no repite solicitud de pago");
        var otherSource = EfactOperacionValidacion.Copiar(source); otherSource.ClienteId++;
        Check(service.SolicitarPagoAsync(operation, 458, otherSource).GetAwaiter().GetResult().Estado == "RECHAZADA" && transport.Calls == 1, "Origen de otro cliente bloqueado");
        var wrong = Payment(); wrong.HuellaSolicitud = new string('a', 64);
        Check(service.SolicitarPagoAsync(wrong, 458, source).GetAwaiter().GetResult().Estado == "RECHAZADA" && transport.Calls == 1, "Huella de otro JSON bloqueada");
        foreach (bool timeout in new[] { true, false })
        {
            var repo = new Repository(); var origin = repo.Source();
            var tr = new Transport { Reply = () => { if (timeout) throw new TaskCanceledException("Ficticio, sin red."); return Task.FromResult(Response("{}")); } };
            var current = new EfactFirmaService(tr, repo);
            Check(current.SolicitarPagoAsync(Payment(), 458, origin).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO", "Timeout/incompleto no confirma pago");
            current.SolicitarPagoAsync(Payment(), 458, origin).GetAwaiter().GetResult();
            Check(tr.Calls == 1, "Timeout/incompleto conserva reserva y evita reenvío");
        }
        var failed = new Repository { FailComplete = true }; var failedSource = failed.Source(); var failedTransport = new Transport();
        var failedService = new EfactFirmaService(failedTransport, failed);
        Check(failedService.SolicitarPagoAsync(Payment(), 458, failedSource).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO", "Fallo de persistencia no confirma pago");
        failedService.SolicitarPagoAsync(Payment(), 458, failedSource).GetAwaiter().GetResult();
        Check(failedTransport.Calls == 1, "Reserva sin resultado impide repetir pago");
        var concurrentRepository = new Repository(); var concurrentSource = concurrentRepository.Source();
        var gate = new TaskCompletionSource<EfactApiRespuesta>(); var concurrentTransport = new Transport { Reply = () => gate.Task };
        var concurrentService = new EfactFirmaService(concurrentTransport, concurrentRepository);
        var a = Task.Run(() => concurrentService.SolicitarPagoAsync(Payment(), 458, concurrentSource));
        var b = Task.Run(() => concurrentService.SolicitarPagoAsync(Payment(), 458, concurrentSource));
        bool reached = SpinWait.SpinUntil(() => Volatile.Read(ref concurrentTransport.Calls) == 1, TimeSpan.FromSeconds(3));
        gate.SetResult(Response(Pago));
        Check(Task.WaitAll(new Task[] { a, b }, TimeSpan.FromSeconds(5)) && reached && concurrentTransport.Calls == 1, "Dos solicitudes concurrentes permiten un único POST simulado");
    }
    private static void Queries()
    {
        var pending = EfactFirmaService.InterpretarEstadoPago(Response(EstadoPago), 458, 123);
        Check(pending.Disponible && pending.PagoAprobado == false && pending.EstadoBackOffice == "pendiente", "Pago y BackOffice mantienen sus estados propios");
        Check(pending.IdReporte == 782, "Seguimiento conserva idReporte documentado sin derivarlo de solicitudId");
        var withoutReport = JObject.Parse(EstadoPago); withoutReport.Remove("idReporte");
        Check(EfactFirmaService.InterpretarEstadoPago(Response(withoutReport.ToString()), 458, 123).Disponible,
            "idReporte ausente no invalida una consulta de pago verificable");
        withoutReport["idReporte"] = JValue.CreateNull();
        Check(EfactFirmaService.InterpretarEstadoPago(Response(withoutReport.ToString()), 458, 123).Disponible
            && !EfactFirmaService.InterpretarEstadoPago(Response(withoutReport.ToString()), 458, 123).IdReporte.HasValue,
            "idReporte nulo no inventa un identificador");
        foreach (JToken invalid in new JToken[] { new JValue(0), new JValue(-1), new JValue("782"), new JObject(), new JValue(1.5) })
        {
            withoutReport["idReporte"] = invalid;
            Check(!EfactFirmaService.InterpretarEstadoPago(Response(withoutReport.ToString()), 458, 123).Disponible,
                "idReporte presente pero no verificable no se convierte ni se descarta silenciosamente");
        }
        Check(pending.FechaSolicitud == "2026-10-14T10:30:00" && pending.FechaPago == null, "Fechas documentadas se preservan sin inventar zona");
        var approved = EfactFirmaService.InterpretarEstadoPago(Response(EstadoPago.Replace("false", "true")), 458, 123);
        Check(approved.PagoAprobado == true && approved.EstadoBackOffice == "pendiente", "Pago aprobado no cambia BackOffice por deducción");
        Check(!EfactFirmaService.InterpretarEstadoPago(Response(EstadoPago), 458, 999).Disponible, "Estado de otra cuenta rechazado");
        Check(!EfactFirmaService.InterpretarEstadoPago(Response(EstadoPago), 999, 123).Disponible, "Estado de otra solicitud rechazado");
        Check(!EfactFirmaService.InterpretarEstadoPago(Response(EstadoPago.Replace("{", "{\"success\":false,").Replace("false,\"estadoBackOffice", "true,\"estadoBackOffice")), 458, 123).Disponible, "success falso no acredita pagoAprobado verdadero");
        Check(!EfactFirmaService.InterpretarEstadoPago(Response(EstadoPago.Replace("\"pagoAprobado\":false", "\"pagoAprobado\":\"false\"")), 458, 123).Disponible, "Booleano textual no acredita pago");
        var provider = EfactFirmaService.InterpretarUanataca(Response(Proveedor), 458);
        Check(provider.Disponible && provider.ProviderStatus == "APPROVED", "Estado Uanataca documentado interpretado");
        Check(provider.Created == false && provider.ProviderStatusText == "APROBADO", "Uanataca conserva created y texto del estado documentados");
        Check(provider.PagoAprobado == null && provider.EstadoBackOffice == null && provider.Estado == null, "APPROVED nunca marca pago, BackOffice ni solicitud");
        var withoutDescription = JObject.Parse(Proveedor); withoutDescription.Remove("created"); withoutDescription.Remove("providerStatusText");
        var minimal = EfactFirmaService.InterpretarUanataca(Response(withoutDescription.ToString()), 458);
        Check(minimal.Disponible && minimal.Created == null && minimal.ProviderStatusText == null, "Campos complementarios ausentes no se vuelven obligatorios");
        withoutDescription["created"] = JValue.CreateNull(); withoutDescription["providerStatusText"] = JValue.CreateNull();
        Check(EfactFirmaService.InterpretarUanataca(Response(withoutDescription.ToString()), 458).Disponible, "Campos complementarios nulos permanecen sin confirmar");
        withoutDescription["created"] = true; withoutDescription["providerStatusText"] = "APROBADO";
        var created = EfactFirmaService.InterpretarUanataca(Response(withoutDescription.ToString()), 458);
        Check(created.Disponible && created.Created == true && created.PagoAprobado == null && created.EstadoBackOffice == null,
            "created verdadero tampoco acredita pago ni BackOffice");
        withoutDescription["created"] = "false";
        Check(!EfactFirmaService.InterpretarUanataca(Response(withoutDescription.ToString()), 458).Disponible, "created textual no se convierte a booleano");
        withoutDescription["created"] = false; withoutDescription["providerStatusText"] = new JObject();
        Check(!EfactFirmaService.InterpretarUanataca(Response(withoutDescription.ToString()), 458).Disponible, "Texto de estado con estructura contradictoria se rechaza");
        Check(!EfactFirmaService.InterpretarUanataca(Response(Proveedor.Replace("\"success\":true", "\"success\":false")), 458).Disponible, "Proveedor sin éxito no confirma estado");
        var off = new Transport { Read = false }; var offService = new EfactFirmaService(off);
        Check(!offService.ConsultarPagoAsync(458, 123).GetAwaiter().GetResult().Disponible
            && !offService.ConsultarUanatacaAsync(458).GetAwaiter().GetResult().Disponible && off.Calls == 0, "Consultas off no envían HTTP");
        var transport = new Transport { Reply = () => Task.FromResult(Response(EstadoPago)) }; var service = new EfactFirmaService(transport);
        Check(service.ConsultarPagoAsync(458, 123).GetAwaiter().GetResult().Disponible && transport.Method == HttpMethod.Get
            && transport.Path == "/api/mobile/e-rubrica/solicitudes/458/estado-pago?idUsuario=123" && transport.Body == null, "Ruta GET de pago exacta sin cuerpo");
        transport.Reply = () => Task.FromResult(Response(Proveedor));
        Check(service.ConsultarUanatacaAsync(458).GetAwaiter().GetResult().Disponible
            && transport.Path == "/api/e-rubrica/uanataca/solicitudes/458/estado", "Ruta GET Uanataca exacta");
        int previous = transport.Calls;
        Check(!service.ConsultarPagoAsync(0, 123).GetAwaiter().GetResult().Disponible && transport.Calls == previous, "IDs inválidos no salen a transporte");
        transport.Reply = () => { throw new TaskCanceledException("Ficticio"); };
        Check(!service.ConsultarPagoAsync(458, 123).GetAwaiter().GetResult().Disponible, "Timeout de consulta no cambia pago");
        transport.Reply = () => { throw new HttpRequestException("Ficticio"); };
        Check(!service.ConsultarUanatacaAsync(458).GetAwaiter().GetResult().Disponible, "Error de conexión no cambia proveedor");
    }
    private static void Evidence()
    {
        var safe = EfactEvidenciaValidacion.ValidarImagen(Svg("<svg xmlns='http://www.w3.org/2000/svg' width='1' height='1'><rect width='1' height='1' fill='#000'/></svg>"));
        Check(safe.Valida && !safe.PermiteVistaPrevia && safe.Extension == ".svg", "SVG permitido solo como descarga, nunca HTML inline");
        foreach (string xml in new[] { "<!DOCTYPE svg [<!ENTITY x SYSTEM 'file:///x'>]><svg xmlns='http://www.w3.org/2000/svg'>&x;</svg>",
            "<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>",
            "<svg xmlns='http://www.w3.org/2000/svg' onload='alert(1)'/>",
            "<svg xmlns='http://www.w3.org/2000/svg'><foreignObject/></svg>",
            "<svg xmlns='http://www.w3.org/2000/svg'><image href='https://example.com/x'/></svg>",
            "<svg xmlns='http://www.w3.org/2000/svg' style='fill:url(https://example.com)'/>",
            "<?xml-stylesheet href='https://example.com/x'?><svg xmlns='http://www.w3.org/2000/svg'/>",
            "<svg xmlns='http://www.w3.org/2000/svg'><g fill='url(#x)'/></svg>", "<svg>", "<html/>" })
            Check(!EfactEvidenciaValidacion.ValidarImagen(Svg(xml)).Valida, "SVG activo o inválido rechazado");
        Check(!EfactEvidenciaValidacion.ValidarImagen(Svg("<svg xmlns='http://www.w3.org/2000/svg' fill='u\\72l(\\68ttp://example.com/x)'/>")).Valida, "Escapes CSS no ocultan referencias externas");
        Check(!EfactEvidenciaValidacion.ValidarImagen(Svg("<svg xmlns='http://www.w3.org/2000/svg' fill='u/**/rl(https://example.com/x)'/>")).Valida, "Comentarios CSS no ocultan referencias externas");
        foreach (string value in new[] { "", "AQID", "data:text/html;base64,PHNjcmlwdD4=", "data:image/png;base64,@@@=", "data:image/png;base64,AQID ", "data:image/png;base64,AR==" })
            Check(!EfactEvidenciaValidacion.ValidarImagen(value).Valida, "Formato Base64 y MIME estrictos");
        using (var image = new Bitmap(1, 1))
        foreach (bool png in new[] { true, false })
        using (var stream = new MemoryStream())
        {
            image.Save(stream, png ? ImageFormat.Png : ImageFormat.Jpeg); byte[] bytes = stream.ToArray();
            string mime = png ? "image/png" : "image/jpeg";
            var result = EfactEvidenciaValidacion.ValidarImagen("data:" + mime + ";base64," + Convert.ToBase64String(bytes));
            Check(result.Valida && result.PermiteVistaPrevia && result.TipoMime == mime, "Raster real decodificado y tipo verificado");
            Check(!EfactEvidenciaValidacion.ValidarImagen("data:" + (png ? "image/jpeg" : "image/png") + ";base64," + Convert.ToBase64String(bytes)).Valida, "MIME y bytes contradictorios rechazados");
            Check(!EfactEvidenciaValidacion.ValidarImagen("data:" + mime + ";base64," + Convert.ToBase64String(bytes.Concat(new byte[] { 1, 2 }).ToArray())).Valida, "Bytes añadidos después del fin de imagen rechazados");
            if (png)
            {
                bytes[16] = 0; bytes[17] = 0; bytes[18] = 16; bytes[19] = 1;
                Check(!EfactEvidenciaValidacion.ValidarImagen("data:image/png;base64," + Convert.ToBase64String(bytes)).Valida, "Dimensiones excesivas rechazadas antes de decodificar raster");
            }
        }
        Check(!EfactEvidenciaValidacion.ValidarImagen("data:image/png;base64," + Convert.ToBase64String(new byte[EfactEvidenciaValidacion.MaximoBytes + 1])).Valida, "Límite local de evidencia se aplica antes de mostrar");
    }
}
