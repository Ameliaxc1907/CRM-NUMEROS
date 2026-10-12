using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI.WebControls;
using Newtonsoft.Json.Linq;

internal static class EfactRegistroClienteChecks
{
    private static int checks;
    private static Type service;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
    private static object Invoke(string method, params object[] args) { return service.GetMethods(Static).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(null, args); }
    private static void Rejected(Action action, string message)
    {
        try { action(); } catch (TargetInvocationException ex) { if (ex.InnerException is InvalidOperationException) { checks++; return; } throw; }
        throw new Exception(message);
    }
    private sealed class ResponseHandler : HttpMessageHandler
    {
        internal int Calls;
        internal string Url, Body, Method, MediaType;
        internal HttpStatusCode Status = HttpStatusCode.Created;
        internal bool Timeout;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            Calls++; Url = request.RequestUri.OriginalString; Method = request.Method.Method;
            MediaType = request.Content.Headers.ContentType.MediaType;
            Body = await request.Content.ReadAsStringAsync();
            if (Timeout) throw new TaskCanceledException();
            return new HttpResponseMessage(Status);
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
                    bool failed = false;
                    try { ((Task)Invoke("RegistrarAsync", natural, client)).GetAwaiter().GetResult(); }
                    catch (InvalidOperationException) { failed = true; }
                    Check(failed == (status != HttpStatusCode.Created), "Éxito o error HTTP explícito");
                    Check(handler.Calls == 1, "Sin reintentos automáticos");
                    Check(handler.Url == "https://efact.numericasoftware.com/api/register" && handler.Method == "POST" && handler.MediaType == "application/json", "Destino, método y contenido");
                    Check(JToken.DeepEquals(JObject.Parse(handler.Body), natural), "Cuerpo transmitido exacto");
                }
            }
            var timeout = new ResponseHandler { Timeout = true };
            using (var client = new HttpClient(timeout))
            {
                bool failed = false;
                try { ((Task)Invoke("RegistrarAsync", natural, client)).GetAwaiter().GetResult(); }
                catch (InvalidOperationException ex) { failed = ex.Message.Contains("antes de reintentar"); }
                Check(failed && timeout.Calls == 1, "Timeout sin doble registro");
            }
            var pageType = assembly.GetType("AspxMvc.Formulario_web1", true);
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
            var tableMethod = pageType.GetMethod("TablaPendiente", Instance);
            var emails = (System.Data.DataTable)tableMethod.Invoke(page, new object[] { "PendCorreos" }); emails.Rows.Add(-1, "guardado@example.invalid", "natural", 0);
            Text(page, "txtCorreoNat", ""); Check((string)Capture(page)["email"] == "guardado@example.invalid", "Correo agregado previamente");
            var credentials = (System.Data.DataTable)tableMethod.Invoke(page, new object[] { "PendClaves" }); credentials.Rows.Add(-1, "FACTURADOR | Sistema de facturacion: Efact", "EXT123", "", "", " Prueba1! ");
            Dropdown(page, "ddlInstitucion", "", "Seleccione"); Text(page, "txtContrasena", "");
            Check((string)Capture(page)["password"] == " Prueba1! ", "Credencial Efact agregada antes de guardar");
            Dropdown(page, "cbxTCliente", "2", "Empresa"); Text(page, "txtRazonSocialSoc", "Empresa de prueba"); Text(page, "txtNumIdSoc", "1710034065001"); Text(page, "txtDireccionSoc", "Dirección empresa");
            var contacts = (System.Data.DataTable)tableMethod.Invoke(page, new object[] { "PendContactos" }); contacts.Rows.Add(-1, "Contacto", "Cargo", "empresa@example.invalid", "", "+593999999999", "Dirección");
            captured = Capture(page); Check((int)captured["tipoCliente"] == 2 && (string)captured["razonSocial"] == "Empresa de prueba" && (string)captured["email"] == "empresa@example.invalid", "Empresa y datos de contacto agregados");
            Console.WriteLine(checks + " comprobaciones correctas. Sin peticiones externas ni SQL."); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("Fallaron las comprobaciones de registro Efact: " + ex.GetBaseException().Message); return 1; }
    }
}
