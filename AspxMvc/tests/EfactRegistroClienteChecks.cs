using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.SessionState;
using System.Web.UI;
using System.Web.UI.WebControls;
using Newtonsoft.Json.Linq;
using AspxMvc.Clases;

internal static class EfactRegistroClienteChecks
{
    private static int checks;
    private static Type service;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
    private static object Invoke(string method, params object[] args) { return service.GetMethods(Static).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(null, args); }
    private static object Register(JObject payload, HttpClient client)
    {
        var task = (Task)Invoke("RegistrarAsync", payload, client);
        task.GetAwaiter().GetResult();
        return task.GetType().GetProperty("Result").GetValue(task, null);
    }
    private static object Search(JObject payload, HttpClient client)
    {
        var task = (Task)Invoke("BuscarUsuarioAsync", payload, client);
        task.GetAwaiter().GetResult();
        return task.GetType().GetProperty("Result").GetValue(task, null);
    }
    private static object Property(object result, string name)
    {
        return result.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(result, null);
    }
    private static string State(object result) { return Property(result, "Estado").ToString(); }
    private static void Rejected(Action action, string message)
    {
        try { action(); } catch (TargetInvocationException ex) { if (ex.InnerException is InvalidOperationException) { checks++; return; } throw; }
        throw new Exception(message);
    }
    private sealed class ResponseHandler : HttpMessageHandler
    {
        internal int Calls;
        internal string Url, Body, Method, MediaType, ResponseBody, Authorization, Accept;
        internal HttpStatusCode Status = HttpStatusCode.Created;
        internal bool Timeout, Disconnected;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            Calls++; Url = request.RequestUri.OriginalString; Method = request.Method.Method;
            MediaType = request.Content == null ? null : request.Content.Headers.ContentType.MediaType;
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync();
            Authorization = request.Headers.Authorization == null ? null : request.Headers.Authorization.ToString();
            Accept = string.Join(",", request.Headers.Accept.Select(value => value.MediaType));
            if (Timeout) throw new TaskCanceledException();
            if (Disconnected) throw new HttpRequestException();
            return new HttpResponseMessage(Status) { Content = ResponseBody == null ? null : new StringContent(ResponseBody) };
        }
    }
    private static string ErrorResponse(HttpStatusCode status, string body, params string[] expected)
    {
        var handler = new ResponseHandler { Status = status, ResponseBody = body };
        using (var client = new HttpClient(handler))
        {
            object result = Register(Payload(1, "Prueba1!"), client);
            string message = (string)Property(result, "Mensaje");
            Check(!(bool)Property(result, "Confirmado") && expected.All(message.Contains), "Mensaje y detalles recibidos desde Efact");
            Check(Convert.ToInt32(Property(result, "HttpStatus")) == (int)status, "Código HTTP preservado");
            Check(handler.Calls == 1, "Error sin reenvío automático");
            return message;
        }
    }
    private static JObject Payload(int type, string password)
    {
        return (JObject)Invoke("CrearSolicitud", type, "Juan Carlos", "Pérez López", "Empresa Ejemplo S.A.",
            "prueba@example.invalid", "Dirección de prueba", "+593999999999", "RUC", "1710034065001", password);
    }
    private static TextBox Text(object page, string field, string value)
    {
        var control = new TextBox { Text = value }; page.GetType().GetField(field, Instance).SetValue(page, control); return control;
    }
    private static void Dropdown(object page, string field, string value, string description)
    {
        var control = new DropDownList(); control.Items.Add(new ListItem(description, value));
        page.GetType().GetField(field, Instance).SetValue(page, control);
    }
    private static JObject Capture(object page) { return (JObject)page.GetType().GetMethod("CapturarSolicitudEfact", Instance).Invoke(page, null); }
    private static void CheckDisabledClientFlow(Type pageType, JObject request)
    {
        Check(System.Configuration.ConfigurationManager.AppSettings["EfactRegistroLocalHabilitado"] == null
            && System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"] == null,
            "La regresión de formulario no dispone de habilitación ni conexión CRM");
        Check(!(bool)pageType.GetMethod("BusquedaEfactHabilitada", Static).Invoke(null, null),
            "La consulta GET Efact permanece desactivada por defecto sin configuración explícita");
        var page = (Page)Activator.CreateInstance(pageType);
        HttpContext previous = HttpContext.Current;
        var context = new HttpContext(new HttpRequest("", "http://localhost/Mantenimientos/Clientes.aspx", ""), new HttpResponse(new StringWriter()));
        var state = new HttpSessionStateContainer("efact-sesion-simulada", new SessionStateItemCollection(),
            new HttpStaticObjectsCollection(), 20, true, HttpCookieMode.UseCookies, SessionStateMode.InProc, false);
        SessionStateUtility.AddHttpSessionStateToContext(context, state);
        try
        {
            HttpContext.Current = context;
            typeof(Page).GetMethod("SetIntrinsics", Instance, null, new[] { typeof(HttpContext) }, null)
                .Invoke(page, new object[] { context });
            pageType.GetField("lblIdCliente", Instance).SetValue(page, new Label { Text = "987654321" });
            string key = (string)pageType.GetProperty("RegistroEfactKey", Instance).GetValue(page, null);
            context.Session[key + ".Completado"] = 987654321;
            context.Session[key + ".ConfirmadoPersistente"] = true;
            context.Session[key + ".Resultado"] = "Confirmación anterior que no debe reutilizarse";
            context.Session["DatoCRM"] = "conservado";
            var task = (Task<bool>)pageType.GetMethod("EnviarRegistroEfactAsync", Instance)
                .Invoke(page, new object[] { 987654321, request });
            Check(task.GetAwaiter().GetResult(), "Efact desactivado permite continuar el guardado normal del CRM");
            Check(context.Session[key + ".Completado"] == null && context.Session[key + ".ConfirmadoPersistente"] == null,
                "Efact desactivado no confirma una cuenta ni reutiliza la confirmación de Session");
            string notice = Convert.ToString(context.Session[key + ".Aviso"]);
            Check(notice.Contains("desactivado") && notice.Contains("no se envió") && (string)context.Session["DatoCRM"] == "conservado",
                "La continuación informa el no envío y conserva los demás datos de Session");
            pageType.GetMethod("CompletarGuardadoCliente", Instance).Invoke(page, new object[] { 987654321 });
            Check(page.ClientScript.IsStartupScriptRegistered(pageType, "ShowSuccessModal"),
                "El guardado CRM conserva el modal de continuación con Efact desactivado");
            using (var output = new StringWriter())
            {
                typeof(ClientScriptManager).GetMethod("RenderClientStartupScripts", Instance)
                    .Invoke(page.ClientScript, new object[] { new HtmlTextWriter(output) });
                string script = output.ToString();
                Check(script.Contains("mostrarModalExito(") && script.Contains(notice) && !script.Contains("Confirmación anterior"),
                    "El modal comunica que no hubo envío Efact sin presentar una confirmación antigua");
            }
        }
        finally
        {
            SessionStateUtility.RemoveHttpSessionStateFromContext(context);
            HttpContext.Current = previous;
            page.Dispose();
        }
    }
    private static void CheckResponses(JObject request)
    {
        Check(!new EfactRegistroResultado().Confirmado && new EfactRegistroResultado().Estado == EfactRegistroEstado.ResultadoDesconocido, "Resultado sin inicializar nunca confirma un registro");
        const string confirmed = "{\"success\":true,\"idUsuario\":123,\"idVendedor\":45,\"message\":\"Registro confirmado\"}";
        var created = EfactRegistroValidacion.Interpretar(201, confirmed, request);
        Check(created.Estado.ToString() == "RegistroConfirmado" && created.Confirmado, "Registro nuevo confirmado únicamente con respuesta completa");
        Check(created.IdUsuario == 123 && created.IdVendedor == 45, "Recuperación de identificadores externos");
        var handler = new ResponseHandler { ResponseBody = confirmed };
        using (var client = new HttpClient(handler))
        {
            object sent = Register(request, client);
            Check(State(sent) == "RegistroConfirmado" && (bool)Property(sent, "Confirmado"), "Transporte devuelve el resultado validado");
            Check(Convert.ToInt64(Property(sent, "IdUsuario")) == 123 && Convert.ToInt64(Property(sent, "IdVendedor")) == 45 && handler.Calls == 1, "Transporte recupera ambos IDs sin duplicar el POST");
        }
        string existing = "{\"success\":false,\"status\":\"already_registered\",\"idUsuario\":123,\"idVendedor\":45}";
        foreach (int http in new[] { 200, 409 })
        {
            var result = EfactRegistroValidacion.Interpretar(http, existing, request);
            Check(result.Estado.ToString() == "UsuarioExistentePendienteVerificacion" && !result.Confirmado, "Usuario existente no se transforma en registro nuevo ni identidad verificada");
            Check(result.IdUsuario == 123 && result.IdVendedor == 45, "Usuario existente conserva IDs candidatos");
        }
        var identity = JObject.Parse(existing);
        identity["identificacion"] = request["identificacion"].DeepClone();
        identity["tipoDocumento"] = request["tipoDocumento"].DeepClone();
        var verified = EfactRegistroValidacion.Interpretar(200, identity.ToString(), request);
        Check(verified.Estado.ToString() == "UsuarioExistenteVerificado" && verified.Confirmado, "Usuario existente exige documento y tipo explícitos coincidentes");
        identity["identificacion"] = "OTRO-DOCUMENTO";
        Check(!EfactRegistroValidacion.Interpretar(200, identity.ToString(), request).Confirmado, "Identidad contradictoria nunca se confirma");
        foreach (string body in new[] { "", " ", "{}", "[]", "null", "no-json", "{\"success\":true}", "{\"success\":true,\"idUsuario\":123}", "{\"idUsuario\":123,\"idVendedor\":45}" })
        {
            var result = EfactRegistroValidacion.Interpretar(201, body, request);
            Check(!result.Confirmado && result.Estado.ToString() == "ResultadoDesconocido", "Respuesta vacía, ilegible o incompleta queda desconocida");
        }
        foreach (string field in new[] { "idUsuario", "idVendedor" })
            foreach (string invalid in new[] { "0", "-1", "1.5", "\"123\"", "true", "null", "9223372036854775808" })
            {
                JObject value = JObject.Parse(confirmed); value[field] = JToken.Parse(invalid);
                Check(!EfactRegistroValidacion.Interpretar(201, value.ToString(), request).Confirmado, "IDs requieren entero JSON positivo dentro de Int64");
            }
        foreach (int http in new[] { 0, 408, 500, 502, 503 })
        {
            var result = EfactRegistroValidacion.Interpretar(http, confirmed, request);
            Check(!result.Confirmado && result.Estado.ToString() == "ResultadoDesconocido", "Resultado ambiguo no se confirma por el contenido del body");
        }
        foreach (int http in new[] { 400, 401, 403, 422 })
        {
            var result = EfactRegistroValidacion.Interpretar(http, confirmed, request);
            Check(!result.Confirmado && result.Estado.ToString() == "Error", "Error HTTP nunca se confirma aunque el body diga success");
        }
        Check(!EfactRegistroValidacion.Interpretar(200, "{\"success\":false,\"idUsuario\":123,\"idVendedor\":45}", request).Confirmado, "Rechazo funcional no equivale a confirmación");
    }
    private static void CheckIdentity()
    {
        const string document = "0012345678";
        Check(EfactRegistroValidacion.CompararBusqueda(document, new JArray()).Estado.ToString() == "Vacio", "Búsqueda vacía no autoriza vínculo");
        Check(EfactRegistroValidacion.CompararBusqueda(document, null).Estado.ToString() == "Incompleto", "Respuesta ausente no equivale a sin resultados");
        var candidate = JObject.Parse("{\"idUsuario\":123,\"identificacion\":\"0012345678\",\"nombres\":\"Juan Carlos\",\"correo\":\"prueba@example.invalid\"}");
        var match = EfactRegistroValidacion.CompararBusqueda(document, new JArray(candidate));
        Check(match.Estado.ToString() == "CoincidenciaVerificada" && match.IdUsuario == 123, "Documento completo exacto conserva ceros iniciales");
        var weak = (JObject)candidate.DeepClone(); weak.Remove("identificacion");
        Check(EfactRegistroValidacion.CompararBusqueda(document, new JArray(weak)).Estado.ToString() == "Incompleto", "Nombre y correo coincidentes no vinculan una identidad");
        var wrong = (JObject)candidate.DeepClone(); wrong["identificacion"] = "12345678";
        Check(EfactRegistroValidacion.CompararBusqueda(document, new JArray(wrong)).Estado.ToString() == "Contradictorio", "No se normalizan ni eliminan ceros del documento");
        var second = (JObject)candidate.DeepClone(); second["idUsuario"] = 456;
        var ambiguous = EfactRegistroValidacion.CompararBusqueda(document, new JArray(candidate, second));
        Check(ambiguous.Estado.ToString() == "Ambiguo" && !ambiguous.IdUsuario.HasValue, "Dos cuentas para la misma identificación no seleccionan la primera");
        Check(EfactRegistroValidacion.CompararBusqueda(document, new JArray(candidate, wrong)).Estado.ToString() != "CoincidenciaVerificada", "Candidato contradictorio impide vinculación automática");
        var invalid = (JObject)candidate.DeepClone(); invalid["idUsuario"] = "123";
        Check(EfactRegistroValidacion.CompararBusqueda(document, new JArray(invalid)).Estado.ToString() == "Incompleto", "ID externo en formato no confirmado no vincula");
        var ruc = (JObject)candidate.DeepClone(); ruc["identificacion"] = document + "001";
        Check(EfactRegistroValidacion.CompararBusqueda(document, new JArray(ruc)).Estado.ToString() != "CoincidenciaVerificada", "RUC y cédula no se igualan por prefijo");
        var typed = (JObject)candidate.DeepClone(); typed["tipoDocumento"] = "RUC";
        Check(EfactRegistroValidacion.CompararBusqueda(document, "CEDULA", new JArray(typed)).Estado.ToString() != "CoincidenciaVerificada", "Tipo de documento contradictorio impide vínculo");
    }
    private sealed class MemoryLinks : IEfactVinculoRepositorio
    {
        private readonly Dictionary<string, EfactVinculo> values = new Dictionary<string, EfactVinculo>();
        private readonly object sync = new object();
        internal bool Available = true, FailRead, FailReserve, FailComplete;
        internal Barrier InitialReadBarrier;
        internal int Reservations, Completions;
        public bool Disponible { get { return Available; } }
        private static string Key(int id, string provider, string environment) { return id + "|" + provider + "|" + environment; }
        private static EfactVinculo Copy(EfactVinculo v)
        {
            return v == null ? null : new EfactVinculo { ClienteId = v.ClienteId, Proveedor = v.Proveedor, Ambiente = v.Ambiente,
                TipoDocumento = v.TipoDocumento, Identificacion = v.Identificacion, Referencia = v.Referencia,
                IdUsuario = v.IdUsuario, IdVendedor = v.IdVendedor, Estado = v.Estado, Mensaje = v.Mensaje };
        }
        public EfactVinculo Consultar(int id, string provider, string environment)
        {
            if (FailRead) throw new InvalidOperationException("Lectura simulada fallida");
            EfactVinculo snapshot;
            lock (sync) { EfactVinculo v; snapshot = values.TryGetValue(Key(id, provider, environment), out v) ? Copy(v) : null; }
            if (snapshot == null && InitialReadBarrier != null && !InitialReadBarrier.SignalAndWait(TimeSpan.FromSeconds(5)))
                throw new InvalidOperationException("No coincidieron las lecturas concurrentes simuladas");
            return snapshot;
        }
        public bool IntentarIniciar(int id, string provider, string environment, string type, string document, string reference)
        {
            if (FailReserve) throw new InvalidOperationException("Reserva simulada fallida");
            lock (sync)
            {
                string key = Key(id, provider, environment);
                if (values.ContainsKey(key)) return false;
                values.Add(key, new EfactVinculo { ClienteId = id, Proveedor = provider, Ambiente = environment,
                    TipoDocumento = type, Identificacion = document, Referencia = reference, Estado = "ENVIANDO" });
                Reservations++; return true;
            }
        }
        public void Completar(int id, string provider, string environment, string reference, EfactRegistroResultado result)
        {
            if (FailComplete) throw new InvalidOperationException("Confirmación simulada fallida");
            lock (sync)
            {
                EfactVinculo v = values[Key(id, provider, environment)];
                if (v.Referencia != reference || v.Estado != "ENVIANDO") throw new InvalidOperationException("Reserva incompatible");
                v.Estado = EfactVinculoRepositorio.EstadoPersistido(result.Estado);
                v.IdUsuario = result.IdUsuario; v.IdVendedor = result.IdVendedor; v.Mensaje = result.Mensaje;
                Completions++;
            }
        }
        internal void Seed(EfactVinculo value) { lock (sync) values[Key(value.ClienteId, value.Proveedor, value.Ambiente)] = Copy(value); }
    }
    private static EfactRegistroResultado Confirmed()
    {
        return new EfactRegistroResultado { Estado = EfactRegistroEstado.RegistroConfirmado, IdUsuario = 123, IdVendedor = 45, HttpStatus = 201 };
    }
    private static void CheckCoordinator(JObject request)
    {
        int calls = 0;
        var links = new MemoryLinks();
        var pending = new TaskCompletionSource<EfactRegistroResultado>();
        Func<JObject, Task<EfactRegistroResultado>> send = body => { Interlocked.Increment(ref calls); return pending.Task; };
        var first = new EfactRegistroCoordinador(links, send, "ambiente-simulado", true);
        var second = new EfactRegistroCoordinador(links, send, "ambiente-simulado", true);
        Task<EfactRegistroResultado> one = first.RegistrarAsync(1, request, "reserva-uno");
        Task<EfactRegistroResultado> two = second.RegistrarAsync(1, request, "reserva-dos");
        Check(calls == 1 && links.Reservations == 1 && !one.IsCompleted, "Dos solicitudes solapadas reclaman un único envío");
        Check(two.GetAwaiter().GetResult().Estado == EfactRegistroEstado.ResultadoDesconocido, "Solicitud concurrente no confirma ni duplica el registro en curso");
        pending.SetResult(Confirmed());
        Check(one.GetAwaiter().GetResult().Confirmado && links.Completions == 1, "El ganador conserva el resultado en el repositorio");
        var reopened = new EfactRegistroCoordinador(links, send, "ambiente-simulado", true);
        var recovered = reopened.RegistrarAsync(1, request, "otra-sesion").GetAwaiter().GetResult();
        Check(recovered.Confirmado && recovered.IdUsuario == 123 && recovered.IdVendedor == 45 && calls == 1, "Reapertura sin Session reutiliza la identidad persistida en memoria");
        Check(new EfactRegistroCoordinador(links, send, "ambiente-simulado", false).RegistrarAsync(1, request, "solo-consulta").GetAwaiter().GetResult().Confirmado && calls == 1, "Envío desactivado permite reutilizar un vínculo ya confirmado sin POST");
        var different = (JObject)request.DeepClone(); different["identificacion"] = "OTRA-IDENTIDAD";
        Check(!reopened.RegistrarAsync(1, different, "cambio-identidad").GetAwaiter().GetResult().Confirmado && calls == 1, "Identidad modificada no sobrescribe ni registra otra cuenta");
        Check(links.Consultar(1, "Efact", "ambiente-simulado").Identificacion == (string)request["identificacion"], "El vínculo anterior permanece íntegro");

        using (var readBarrier = new Barrier(2))
        {
            var raceLinks = new MemoryLinks { InitialReadBarrier = readBarrier };
            int raceCalls = 0;
            var response = new TaskCompletionSource<EfactRegistroResultado>();
            Func<JObject, Task<EfactRegistroResultado>> raceSend = body => { Interlocked.Increment(ref raceCalls); return response.Task; };
            var left = new EfactRegistroCoordinador(raceLinks, raceSend, "ambiente-simulado", true);
            var right = new EfactRegistroCoordinador(raceLinks, raceSend, "ambiente-simulado", true);
            Task<EfactRegistroResultado> leftTask = Task.Run(() => left.RegistrarAsync(8, request, "carrera-uno"));
            Task<EfactRegistroResultado> rightTask = Task.Run(() => right.RegistrarAsync(8, request, "carrera-dos"));
            bool sent = SpinWait.SpinUntil(() => Volatile.Read(ref raceCalls) == 1, TimeSpan.FromSeconds(8));
            response.TrySetResult(Confirmed());
            Check(sent && Task.WaitAll(new Task[] { leftTask, rightTask }, TimeSpan.FromSeconds(8)), "Dos hilos llegan con lectura vacía y terminan sin bloqueo");
            Check(raceCalls == 1 && raceLinks.Reservations == 1 && raceLinks.Completions == 1, "Reserva atómica en memoria impide duplicados en carrera entre solicitudes");
        }

        foreach (EfactRegistroEstado state in new[] { EfactRegistroEstado.ResultadoDesconocido, EfactRegistroEstado.UsuarioExistentePendienteVerificacion, EfactRegistroEstado.Error })
        {
            var repository = new MemoryLinks(); int attempts = 0;
            Func<JObject, Task<EfactRegistroResultado>> unknown = body => { attempts++; return Task.FromResult(new EfactRegistroResultado { Estado = state, IdUsuario = 123, IdVendedor = 45 }); };
            var current = new EfactRegistroCoordinador(repository, unknown, "ambiente-simulado", true);
            current.RegistrarAsync(2, request, "primero").GetAwaiter().GetResult();
            var next = new EfactRegistroCoordinador(repository, unknown, "ambiente-simulado", true);
            var result = next.RegistrarAsync(2, request, "segundo").GetAwaiter().GetResult();
            Check(!result.Confirmado && attempts == 1 && repository.Reservations == 1, "Resultado incierto, existente pendiente o error no reintenta automáticamente entre sesiones");
        }
        var interrupted = new MemoryLinks(); int interruptedCalls = 0;
        Func<JObject, Task<EfactRegistroResultado>> timeout = body => { interruptedCalls++; throw new TaskCanceledException(); };
        new EfactRegistroCoordinador(interrupted, timeout, "ambiente-simulado", true).RegistrarAsync(3, request, "timeout").GetAwaiter().GetResult();
        Check(new EfactRegistroCoordinador(interrupted, timeout, "ambiente-simulado", true).RegistrarAsync(3, request, "reabrir").GetAwaiter().GetResult().Estado == EfactRegistroEstado.ResultadoDesconocido && interruptedCalls == 1, "Timeout persiste la incertidumbre y bloquea segundo POST");

        var failedSave = new MemoryLinks { FailComplete = true }; int saveCalls = 0;
        Func<JObject, Task<EfactRegistroResultado>> saved = body => { saveCalls++; return Task.FromResult(Confirmed()); };
        var saveResult = new EfactRegistroCoordinador(failedSave, saved, "ambiente-simulado", true).RegistrarAsync(4, request, "respuesta").GetAwaiter().GetResult();
        Check(!saveResult.Confirmado && failedSave.Consultar(4, "Efact", "ambiente-simulado").Estado == "ENVIANDO", "Fallo al guardar respuesta no confirma y conserva la reserva");
        new EfactRegistroCoordinador(failedSave, saved, "ambiente-simulado", true).RegistrarAsync(4, request, "otra-respuesta").GetAwaiter().GetResult();
        Check(saveCalls == 1, "Respuesta no persistida no permite reenviar");
        foreach (var repository in new[] { new MemoryLinks { Available = false }, new MemoryLinks { FailRead = true }, new MemoryLinks { FailReserve = true } })
        {
            int attempts = 0;
            var coordinator = new EfactRegistroCoordinador(repository, body => { attempts++; return Task.FromResult(Confirmed()); }, "ambiente-simulado", true);
            Check(!coordinator.RegistrarAsync(5, request, "sin-persistencia").GetAwaiter().GetResult().Confirmado && attempts == 0, "Sin esquema, lectura o reserva segura no se envía HTTP");
        }
        foreach (bool enabled in new[] { false, true })
        {
            int attempts = 0; var repository = new MemoryLinks();
            var coordinator = new EfactRegistroCoordinador(repository, body => { attempts++; return Task.FromResult(Confirmed()); }, enabled ? "" : "ambiente-simulado", enabled);
            Check(!coordinator.RegistrarAsync(6, request, "desactivado").GetAwaiter().GetResult().Confirmado && attempts == 0 && repository.Reservations == 0, "Habilitación y ambiente explícitos antes de reservar o enviar");
        }
        var corrupt = new MemoryLinks();
        corrupt.Seed(new EfactVinculo { ClienteId = 7, Proveedor = "Efact", Ambiente = "ambiente-simulado", Estado = "REGISTRO_CONFIRMADO", TipoDocumento = (string)request["tipoDocumento"], Identificacion = (string)request["identificacion"], IdUsuario = 123 });
        int corruptCalls = 0;
        var corruptResult = new EfactRegistroCoordinador(corrupt, body => { corruptCalls++; return Task.FromResult(Confirmed()); }, "ambiente-simulado", true).RegistrarAsync(7, request, "incompleto").GetAwaiter().GetResult();
        Check(!corruptResult.Confirmado && corruptCalls == 0, "Vínculo incompleto no se confirma ni se reemplaza automáticamente");
    }
    private static string SearchResponse(JObject request, long id = 123)
    {
        var candidate = new JObject();
        candidate["idUsuario"] = id; candidate["identificacion"] = request["identificacion"];
        candidate["nombres"] = "Ejemplo"; candidate["apellidos"] = "Simulado"; candidate["correo"] = "busqueda@example.invalid";
        return new JArray(candidate).ToString();
    }
    private static void CheckSearchResponses(JObject request)
    {
        var exact = EfactRegistroValidacion.InterpretarBusqueda(200, SearchResponse(request), request);
        Check(exact.Estado == EfactRegistroEstado.UsuarioExistentePendienteVerificacion && !exact.Confirmado,
            "La búsqueda documental exacta prepara revisión, nunca confirma por sí sola una cuenta");
        Check(exact.IdUsuario == 123 && !exact.IdVendedor.HasValue && exact.HttpStatus == 200,
            "La búsqueda recupera idUsuario y no inventa idVendedor ausente");
        foreach (string body in new[] { "[]", "", "null", "{}", "{\"usuarios\":[]}", "contenido inválido", "<html>Error</html>",
            "[{\"identificacion\":\"" + (string)request["identificacion"] + "\"}]", "[{\"idUsuario\":123}]",
            "[{\"idUsuario\":\"123\",\"identificacion\":\"" + (string)request["identificacion"] + "\"}]" })
        {
            var result = EfactRegistroValidacion.InterpretarBusqueda(200, body, request);
            Check(result.Estado == EfactRegistroEstado.ResultadoDesconocido && !result.Confirmado,
                "Búsqueda vacía, JSON inválido o candidato incompleto no autoriza registro ni vínculo");
        }
        var multiple = JArray.Parse(SearchResponse(request));
        multiple.Add(JArray.Parse(SearchResponse(request, 456))[0]);
        Check(EfactRegistroValidacion.InterpretarBusqueda(200, multiple.ToString(), request).Estado == EfactRegistroEstado.Error,
            "Dos identificadores externos coincidentes en documento exigen revisión por ambigüedad");
        var wrong = JArray.Parse(SearchResponse(request)); wrong[0]["identificacion"] = "OTRO-DOCUMENTO";
        Check(EfactRegistroValidacion.InterpretarBusqueda(200, wrong.ToString(), request).Estado == EfactRegistroEstado.Error,
            "Nombres o correo no compensan un documento diferente");
        var wrongType = JArray.Parse(SearchResponse(request)); wrongType[0]["tipoDocumento"] = "OTRO-TIPO";
        Check(EfactRegistroValidacion.InterpretarBusqueda(200, wrongType.ToString(), request).Estado == EfactRegistroEstado.Error,
            "Un tipo documental contradictorio tampoco permite preparar la vinculación");
        var complete = JArray.Parse(SearchResponse(request)); complete[0]["tipoDocumento"] = request["tipoDocumento"]; complete[0]["idVendedor"] = 45;
        Check(!EfactRegistroValidacion.InterpretarBusqueda(200, complete.ToString(), request).Confirmado,
            "Incluso una búsqueda enriquecida permanece sin confirmar por faltar garantías del contrato externo");
        foreach (int status in new[] { 401, 403, 404, 422 })
        {
            var result = EfactRegistroValidacion.InterpretarBusqueda(status, SearchResponse(request), request);
            Check(result.Estado == EfactRegistroEstado.Error && result.HttpStatus == status && !result.Confirmado,
                "Error HTTP no permite utilizar candidatos contenidos en su cuerpo");
        }
        foreach (int status in new[] { 0, 408, 500, 503 })
            Check(EfactRegistroValidacion.InterpretarBusqueda(status, SearchResponse(request), request).Estado == EfactRegistroEstado.ResultadoDesconocido,
                "Timeout o error de servidor no demuestra que la cuenta no exista");

        var handler = new ResponseHandler { Status = HttpStatusCode.OK, ResponseBody = SearchResponse(request) };
        using (var client = new HttpClient(handler))
        {
            var result = Search(request, client);
            Check(State(result) == "UsuarioExistentePendienteVerificacion" && handler.Calls == 1,
                "La consulta usa el transporte simulado una sola vez y deja pendiente la vinculación");
            Check(handler.Method == "GET" && handler.Url == "https://efact.numericasoftware.com/api/usuarios-admin/buscar-id?valor="
                + Uri.EscapeDataString((string)request["identificacion"]), "Búsqueda por documento completo en la ruta documentada");
            Check(handler.Body == null && handler.MediaType == null && handler.Authorization == null && handler.Accept == "application/json",
                "GET no transmite cuerpo, contraseña ni autenticación inventada");
        }
        var special = (JObject)request.DeepClone(); special["identificacion"] = "EXT A&?/+";
        var encoded = new ResponseHandler { Status = HttpStatusCode.OK, ResponseBody = SearchResponse(special) };
        using (var client = new HttpClient(encoded)) Search(special, client);
        Check(encoded.Url.EndsWith("?valor=" + Uri.EscapeDataString((string)special["identificacion"]), StringComparison.Ordinal),
            "El documento se codifica sin inyectar parámetros de consulta");
        foreach (bool timeout in new[] { true, false })
        {
            var failed = new ResponseHandler { Timeout = timeout, Disconnected = !timeout };
            using (var client = new HttpClient(failed))
                Check(State(Search(request, client)) == "ResultadoDesconocido" && failed.Calls == 1,
                    "Búsqueda interrumpida conserva incertidumbre sin reintento ni POST");
        }
    }
    private static void CheckSearchCoordinator(JObject request)
    {
        int posts = 0, gets = 0;
        var links = new MemoryLinks();
        Func<JObject, Task<EfactRegistroResultado>> post = body => { posts++; return Task.FromResult(Confirmed()); };
        Func<JObject, Task<EfactRegistroResultado>> search = body =>
        {
            gets++;
            Check(body.Properties().Select(value => value.Name).OrderBy(value => value)
                .SequenceEqual(new[] { "identificacion", "tipoDocumento" }), "La búsqueda recibe solamente identidad documental, nunca credenciales CRM");
            return Task.FromResult(EfactRegistroValidacion.InterpretarBusqueda(200, SearchResponse(body), body));
        };
        links.Seed(new EfactVinculo { ClienteId = 10, Proveedor = "Efact", Ambiente = "ambiente-simulado", Estado = "REGISTRO_CONFIRMADO",
            TipoDocumento = (string)request["tipoDocumento"], Identificacion = (string)request["identificacion"], IdUsuario = 123, IdVendedor = 45 });
        var coordinator = new EfactRegistroCoordinador(links, post, "ambiente-simulado", true);
        var result = coordinator.RevisarVinculoAsync(10, request, "consultar-vinculo", search, false).GetAwaiter().GetResult();
        Check(result.Confirmado && result.IdUsuario == 123 && result.IdVendedor == 45 && gets == 0 && posts == 0,
            "Vínculo confirmado se reutiliza antes de cualquier GET o POST incluso con consulta desactivada");
        var reopened = new EfactRegistroCoordinador(links, post, "ambiente-simulado", true);
        Check(reopened.RevisarVinculoAsync(10, request, "otra-sesion", search, true).GetAwaiter().GetResult().Confirmado && gets == 0,
            "La revisión recupera el vínculo entre instancias sin depender de Session");
        var changed = (JObject)request.DeepClone(); changed["identificacion"] = "OTRA-IDENTIDAD";
        Check(!coordinator.RevisarVinculoAsync(10, changed, "identidad-distinta", search, true).GetAwaiter().GetResult().Confirmado && gets == 0,
            "Revisión con otra identidad no sobrescribe el vínculo ni consulta otra cuenta");
        result = coordinator.RevisarVinculoAsync(11, request, "consulta-desactivada", search, false).GetAwaiter().GetResult();
        Check(!result.Confirmado && gets == 0 && links.Reservations == 0, "Sin vínculo y sin habilitación no se consulta ni reserva");
        result = coordinator.RevisarVinculoAsync(11, request, "consulta-exacta", search, true).GetAwaiter().GetResult();
        Check(result.Estado == EfactRegistroEstado.UsuarioExistentePendienteVerificacion && result.IdUsuario == 123 && !result.IdVendedor.HasValue,
            "Candidato exacto sin vendedor queda pendiente y no se convierte en vínculo confirmado");
        Check(gets == 1 && posts == 0 && links.Reservations == 0 && links.Completions == 0 && links.Consultar(11, "Efact", "ambiente-simulado") == null,
            "La preparación de búsqueda es de solo lectura y no crea reservas ni persistencia implícita");
        foreach (string state in new[] { "ENVIANDO", "RESULTADO_DESCONOCIDO", "USUARIO_EXISTENTE_PENDIENTE_VERIFICACION", "ERROR" })
        {
            links.Seed(new EfactVinculo { ClienteId = 12, Proveedor = "Efact", Ambiente = "ambiente-simulado", Estado = state,
                TipoDocumento = (string)request["tipoDocumento"], Identificacion = (string)request["identificacion"] });
            result = coordinator.RevisarVinculoAsync(12, request, "revisar-intento", search, true).GetAwaiter().GetResult();
            Check(!result.Confirmado && gets == 1 && posts == 0 && links.Consultar(12, "Efact", "ambiente-simulado").Estado == state,
                "Un intento previo incierto, pendiente o rechazado se conserva sin búsqueda ni reenvío automático");
        }
        foreach (var broken in new[] { new MemoryLinks { Available = false }, new MemoryLinks { FailRead = true } })
        {
            result = new EfactRegistroCoordinador(broken, post, "ambiente-simulado", true)
                .RevisarVinculoAsync(13, request, "error-lectura", search, true).GetAwaiter().GetResult();
            Check(!result.Confirmado && gets == 1 && broken.Reservations == 0, "Error de persistencia detiene revisión sin consultar ni escribir");
        }
        result = coordinator.RevisarVinculoAsync(14, request, "timeout-busqueda", body => { throw new TaskCanceledException(); }, true).GetAwaiter().GetResult();
        Check(result.Estado == EfactRegistroEstado.ResultadoDesconocido && links.Reservations == 0 && posts == 0,
            "Timeout de búsqueda conserva la incertidumbre sin generar registro");
        result = coordinator.RevisarVinculoAsync(14, request, "confirmacion-indebida", body => Task.FromResult(Confirmed()), true).GetAwaiter().GetResult();
        Check(!result.Confirmado && links.Completions == 0 && posts == 0,
            "La consulta no puede confirmar una vinculación aunque el transporte devuelva una confirmación indebida");
        var concurrent = new TaskCompletionSource<EfactRegistroResultado>(); int reads = 0;
        Func<JObject, Task<EfactRegistroResultado>> concurrentSearch = body => { Interlocked.Increment(ref reads); return concurrent.Task; };
        Task<EfactRegistroResultado> left = coordinator.RevisarVinculoAsync(15, request, "lectura-uno", concurrentSearch, true);
        Task<EfactRegistroResultado> right = reopened.RevisarVinculoAsync(15, request, "lectura-dos", concurrentSearch, true);
        concurrent.SetResult(EfactRegistroValidacion.InterpretarBusqueda(200, SearchResponse(request), request));
        Check(Task.WaitAll(new Task[] { left, right }, TimeSpan.FromSeconds(5)) && reads == 2 && !left.Result.Confirmado && !right.Result.Confirmado,
            "Dos revisiones concurrentes solo efectúan lecturas y dejan el candidato pendiente");
        Check(posts == 0 && links.Reservations == 0 && links.Completions == 0,
            "Ningún camino de la preparación de búsqueda ejecuta POST ni escribe el repositorio");
    }
    public static int Main(string[] args)
    {
        try
        {
            var assembly = Assembly.LoadFrom(args[0]); service = assembly.GetType("AspxMvc.Clases.EfactRegistroClienteService", true);
            var natural = Payload(1, " Prueba1! "); var company = Payload(2, "Prueba2!");
            var common = new[] { "email", "direccion", "celular", "tipoDocumento", "identificacion", "password", "tipoCliente", "vendedorUrl" };
            Check(natural.Properties().Select(p => p.Name).OrderBy(n => n).SequenceEqual(common.Concat(new[] { "nombres", "apellidos" }).OrderBy(n => n)), "Claves exactas de persona natural");
            Check(company.Properties().Select(p => p.Name).OrderBy(n => n).SequenceEqual(common.Concat(new[] { "razonSocial" }).OrderBy(n => n)), "Claves exactas de empresa");
            Check((int)natural["tipoCliente"] == 1 && (int)company["tipoCliente"] == 2, "Tipo de cliente numérico");
            Check((string)natural["password"] == " Prueba1! ", "Contraseña sin cifrado ni modificación");
            Check((string)natural["vendedorUrl"] == "https://efact.numericasoftware.com/register?vendedor=N%C3%BAmerosasesor%C3%ADaleg", "URL del vendedor exacta");
            foreach (var doc in new[] { new[] { "06", "Pasaporte", "EXTERIOR" }, new[] { "PASAPORTE", "", "EXTERIOR" }, new[] { "EXTERIOR", "", "EXTERIOR" }, new[] { "05", "Cédula", "CEDULA" }, new[] { "04", "RUC", "RUC" } })
                Check((string)Invoke("TipoDocumento", doc[0], doc[1]) == doc[2], "Mapeo del documento");
            Rejected(() => Payload(1, ""), "Contraseña obligatoria");
            Rejected(() => Payload(2, new string('a', 51)), "Límite de almacenamiento existente");
            Rejected(() => Payload(3, "Prueba1!"), "Tipo de cliente inválido");
            foreach (var status in new[] { HttpStatusCode.Created, HttpStatusCode.Conflict, HttpStatusCode.InternalServerError })
            {
                var handler = new ResponseHandler { Status = status };
                using (var client = new HttpClient(handler))
                {
                    object result = Register(natural, client);
                    Check(!(bool)Property(result, "Confirmado"), "HTTP sin contenido no confirma una cuenta");
                    Check(State(result) == (status == HttpStatusCode.Conflict ? "Error" : "ResultadoDesconocido"), "Estado explícito para respuesta vacía");
                    Check(handler.Calls == 1, "Sin reintentos automáticos");
                    Check(handler.Url == "https://efact.numericasoftware.com/api/register" && handler.Method == "POST" && handler.MediaType == "application/json", "Destino, método y contenido");
                    Check(JToken.DeepEquals(JObject.Parse(handler.Body), natural), "Cuerpo transmitido exacto");
                }
            }
            ErrorResponse((HttpStatusCode)422,
                "{\"message\":\"Los datos no son válidos.\",\"errors\":{\"email\":[\"El correo ya está registrado.\"],\"password\":[\"La contraseña debe tener al menos 8 caracteres.\"]}}",
                "Los datos no son válidos.", "El correo ya está registrado.", "La contraseña debe tener al menos 8 caracteres.");
            ErrorResponse(HttpStatusCode.Conflict, "{\"error\":\"El usuario ya existe.\"}", "El usuario ya existe.");
            ErrorResponse(HttpStatusCode.OK, "{\"success\":false,\"message\":\"Registro rechazado por Efact.\"}", "Registro rechazado por Efact.");
            ErrorResponse(HttpStatusCode.BadRequest, "{\"mensaje\":\"Identificación inválida.\"}", "Identificación inválida.");
            ErrorResponse(HttpStatusCode.BadRequest, "{\"error\":{\"message\":\"Registro rechazado.\"}}", "Registro rechazado.");
            ErrorResponse(HttpStatusCode.InternalServerError, "Servicio temporalmente no disponible.", "Servicio temporalmente no disponible.");
            ErrorResponse(HttpStatusCode.BadRequest, "\"No se pudo registrar el cliente.\"", "No se pudo registrar el cliente.");
            Check(!ErrorResponse(HttpStatusCode.BadGateway, "<html>Error del servidor</html>").Contains("<html>"), "Una página HTML no se muestra como mensaje de la API");
            Check(!ErrorResponse(HttpStatusCode.BadRequest, "{\"password\":\"Prueba1!\",\"request\":{\"email\":\"prueba@example.invalid\"}}").Contains("Prueba1!"), "No se vuelca el JSON ni las credenciales de una respuesta desconocida");
            Check(!ErrorResponse(HttpStatusCode.BadRequest, "{\"message\":\"Contraseña rechazada: Prueba1!\"}", "[oculta]").Contains("Prueba1!"), "La contraseña nunca se expone en el error");
            var disconnected = new ResponseHandler { Disconnected = true };
            using (var client = new HttpClient(disconnected))
            {
                object result = Register(natural, client);
                Check(State(result) == "ResultadoDesconocido" && !(bool)Property(result, "Confirmado") && disconnected.Calls == 1, "Conexión interrumpida conserva resultado desconocido sin reintentos");
            }
            var timeout = new ResponseHandler { Timeout = true };
            using (var client = new HttpClient(timeout))
            {
                object result = Register(natural, client);
                Check(State(result) == "ResultadoDesconocido" && !(bool)Property(result, "Confirmado") && timeout.Calls == 1, "Timeout sin doble registro");
            }
            CheckResponses(natural);
            CheckIdentity();
            CheckCoordinator(natural);
            CheckSearchResponses(natural);
            CheckSearchCoordinator(natural);
            var pageType = assembly.GetType("AspxMvc.Formulario_web1", true);
            CheckDisabledClientFlow(pageType, natural);
            var localDatabase = pageType.GetMethod("EsBaseLocalEfact", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (string host in new[] { ".", "localhost", "tcp:localhost,1433", "(localdb)\\MSSQLLocalDB" })
                Check((bool)localDatabase.Invoke(null, new object[] { "Data Source=" + host + ";Initial Catalog=Simulada;Integrated Security=True" }), "Se reconoce servidor local sin conectar a SQL");
            foreach (string host in new[] { "servidor.example.invalid", "localhost.example.invalid" })
                Check(!(bool)localDatabase.Invoke(null, new object[] { "Data Source=" + host + ";Initial Catalog=Simulada;Integrated Security=True" }), "Un servidor remoto no habilita el adaptador local");
            var page = Activator.CreateInstance(pageType);
            foreach (var field in new[] { "txtNombre1", "txtNombre2", "txtApellidoP", "txtApellidoM", "txtRazonSocialSoc", "txtEmailSoc", "txtMovilSoc", "txtDireccionSoc", "txtNumIdSoc", "txtCorreoNat", "txtMovilNat", "txtDireccionNat", "txtNIdentNat", "txtContrasena", "txtUsuario" }) Text(page, field, "");
            Dropdown(page, "cbxTCliente", "1", "Persona natural"); Dropdown(page, "cbxTIdentNat", "06", "Pasaporte"); Dropdown(page, "ddlTipoIdSoc", "04", "RUC");
            Dropdown(page, "ddlInstitucion", "__OTROS__", "FACTURADOR"); Dropdown(page, "ddlSistemaFacturacion", "Contifico", "Contifico");
            Check(Capture(page) == null, "Otros proveedores no generan registro Efact");
            Dropdown(page, "ddlSistemaFacturacion", "Efact", "Efact");
            Text(page, "txtNombre1", "Juan"); Text(page, "txtNombre2", "Carlos"); Text(page, "txtApellidoP", "Pérez"); Text(page, "txtApellidoM", "López");
            Text(page, "txtNIdentNat", "EXT123"); Text(page, "txtCorreoNat", "prueba@example.invalid"); Text(page, "txtMovilNat", "+593999999999"); Text(page, "txtDireccionNat", "Dirección de prueba"); Text(page, "txtContrasena", "Prueba1!");
            var captured = Capture(page);
            Check((string)captured["nombres"] == "Juan Carlos" && (string)captured["apellidos"] == "Pérez López" && (string)captured["tipoDocumento"] == "EXTERIOR", "Campos del formulario natural");
            var username = pageType.GetMethod("UsuarioCredencialActual", Instance);
            Check((string)username.Invoke(page, null) == "prueba@example.invalid", "El usuario Efact se propone desde el correo, no desde la identificación");
            Text(page, "txtUsuario", "editado@example.invalid");
            Check((string)username.Invoke(page, null) == "editado@example.invalid" && (string)Capture(page)["email"] == "editado@example.invalid", "La edición del usuario se conserva y se envía como email de Efact");
            Text(page, "txtUsuario", "usuario-invalido");
            Rejected(() => Capture(page), "Un usuario Efact sin formato de correo no se envía");
            Text(page, "txtUsuario", "");
            var tableMethod = pageType.GetMethod("TablaPendiente", Instance);
            var emails = (System.Data.DataTable)tableMethod.Invoke(page, new object[] { "PendCorreos" }); emails.Rows.Add(-1, "guardado@example.invalid", "natural", 0);
            Text(page, "txtCorreoNat", ""); Check((string)Capture(page)["email"] == "guardado@example.invalid", "Correo agregado previamente");
            var credentials = (System.Data.DataTable)tableMethod.Invoke(page, new object[] { "PendClaves" }); credentials.Rows.Add(-1, "FACTURADOR | Sistema de facturacion: Efact", "EXT123", "", "", " Prueba1! ");
            Dropdown(page, "ddlInstitucion", "", "Seleccione"); Text(page, "txtContrasena", "");
            Check((string)Capture(page)["password"] == " Prueba1! ", "Credencial Efact agregada antes de guardar");
            credentials.Rows[0]["nombreusuario"] = "efact@example.invalid";
            Check((string)Capture(page)["email"] == "efact@example.invalid", "Se usa el correo editado de la credencial agregada, aunque el selector se haya limpiado");
            Dropdown(page, "cbxTCliente", "2", "Empresa"); Text(page, "txtRazonSocialSoc", "Empresa de prueba"); Text(page, "txtNumIdSoc", "1710034065001"); Text(page, "txtDireccionSoc", "Dirección empresa");
            credentials.Rows[0]["nombreusuario"] = "empresa@example.invalid";
            var contacts = (System.Data.DataTable)tableMethod.Invoke(page, new object[] { "PendContactos" }); contacts.Rows.Add(-1, "Contacto", "Cargo", "empresa@example.invalid", "", "+593999999999", "Dirección");
            captured = Capture(page); Check((int)captured["tipoCliente"] == 2 && (string)captured["razonSocial"] == "Empresa de prueba" && (string)captured["email"] == "empresa@example.invalid", "Empresa y datos de contacto agregados");
            var companyHandler = new ResponseHandler();
            using (var client = new HttpClient(companyHandler))
            {
                Register(captured, client);
                Check(JToken.DeepEquals(JObject.Parse(companyHandler.Body), captured), "JSON de empresa enviado con los datos capturados del formulario");
            }
            var logHandler = new ResponseHandler { ResponseBody = "{\"success\":true,\"token\":\"token-prueba-no-real\",\"imagenBase64\":\"documento-prueba-no-real\",\"message\":\"Registro confirmado\"}" };
            using (var client = new HttpClient(logHandler))
                Register(natural, client);
            string logPath = (string)service.GetProperty("RutaLog", Static).GetValue(null, null);
            string log = File.ReadAllText(logPath);
            Check(log.Contains("POST_INICIO") && log.Contains("POST_RESPUESTA") && log.Contains("POST_TIMEOUT") && log.Contains("POST_CONEXION_ERROR"), "El log distingue petición, respuesta, timeout y conexión");
            Check(!log.Contains("Prueba1!") && !log.Contains("Prueba2!") && !log.Contains("token-prueba-no-real"), "El log no contiene contraseñas ni tokens");
            Check(!log.Contains("documento-prueba-no-real"), "El log no conserva imágenes Base64 de una respuesta");
            Check(!log.Contains("prueba@example.invalid") && !log.Contains("1710034065001"), "El JSON del log oculta los datos personales");
            Check(log.Contains("https://efact.numericasoftware.com/api/register") && log.Contains("Registro rechazado por Efact."), "El log contiene destino y respuesta diagnóstica");
            Console.WriteLine(checks + " comprobaciones correctas. Sin peticiones externas ni SQL."); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("Fallaron las comprobaciones de registro Efact: " + ex.GetBaseException().Message); Console.Error.WriteLine(ex.GetBaseException().StackTrace); return 1; }
    }
}
