using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.SessionState;
using AspxMvc.GestionTributaria;
using Newtonsoft.Json.Linq;

internal static class ConsultaIdentificacionChecks
{
    private static int comprobaciones;
    private static void Check(bool condicion, string mensaje)
    {
        if (!condicion) throw new Exception("FAIL: " + mensaje);
        comprobaciones++; Console.WriteLine("PASS: " + mensaje);
    }

    private sealed class Transporte : HttpMessageHandler
    {
        internal string Json, Ruta;
        internal int Llamadas;
        internal HttpStatusCode Estado = HttpStatusCode.OK;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Llamadas++; Ruta = request.RequestUri.AbsolutePath;
            return Task.FromResult(new HttpResponseMessage(Estado) { Content = new StringContent(Json) });
        }
    }

    private static HttpContext Contexto(string identificacion, bool sesion)
    {
        var contexto = new HttpContext(new HttpRequest("", "http://crm.test/GestionTributaria/ConsultaIdentificacion.ashx", "identificacion=" + identificacion),
            new HttpResponse(new StringWriter()));
        if (sesion)
        {
            var estado = new HttpSessionStateContainer("prueba", new SessionStateItemCollection(), new HttpStaticObjectsCollection(),
                20, true, HttpCookieMode.UseCookies, SessionStateMode.InProc, false);
            SessionStateUtility.AddHttpSessionStateToContext(contexto, estado);
            contexto.Session["userName"] = "prueba"; contexto.Session["userId"] = 1;
        }
        HttpContext.Current = contexto;
        return contexto;
    }

    private static async Task Run(string[] identificacionesReales)
    {
        Check(ConsultaIdentificacionService.EsValida("1712345678") && ConsultaIdentificacionService.EsValida("1712345678001"), "Admite cédula y RUC, sin rechazar RUC por algoritmos de cédula");
        Check(!ConsultaIdentificacionService.EsValida("171234567") && !ConsultaIdentificacionService.EsValida("17123456780012")
            && !ConsultaIdentificacionService.EsValida("171234567x") && !ConsultaIdentificacionService.EsValida("1712345678\n"), "Rechaza longitudes incorrectas y caracteres adicionales");
        var transporte = new Transporte { Json = "[\"respuesta\",false,[{\"cedula\":\"1712345678\",\"nombre\":\" Pérez López Ana \",\"fechaNacimiento\":\"dato privado\"}]]" };
        using (var cliente = new HttpClient(transporte))
        {
            string nombre = await ConsultaIdentificacionService.ConsultarAsync("1712345678", cliente, "clave ficticia");
            Check(nombre == "PÉREZ LÓPEZ ANA" && transporte.Ruta == "/api/ConsultasDatos/ConsultaCedulaV3", "Extrae solo el nombre de la respuesta V3, aunque incluya el indicador false");
            transporte.Json = "[\"respuesta\",false,[{\"cedula\":\"9999999999\",\"nombre\":\"OTRA PERSONA\"}]]";
            Check(await ConsultaIdentificacionService.ConsultarAsync("1712345678", cliente, "prueba") == null, "No utiliza datos de una cédula diferente");
            transporte.Json = "[\"respuesta\",false,[]]";
            Check(await ConsultaIdentificacionService.ConsultarAsync("1712345678", cliente, "prueba") == null, "Una cédula sin resultados permite el ingreso manual");
            transporte.Json = "{\"numeroRuc\":\"1712345678001\",\"razonSocial\":\"Empresa de prueba\",\"representantesLegales\":[{\"nombre\":\"NO UTILIZAR\"}]}";
            nombre = await ConsultaIdentificacionService.ConsultarAsync("1712345678001", cliente, "prueba");
            Check(nombre == "EMPRESA DE PRUEBA" && transporte.Ruta == "/api/ConsultasDatosSri/RucSri", "El RUC consulta su ruta propia y utiliza la razón social, sin confundirla con el representante");
            transporte.Json = "{\"numeroRuc\":\"9999999999001\",\"razonSocial\":\"OTRA ENTIDAD\"}";
            Check(await ConsultaIdentificacionService.ConsultarAsync("1712345678001", cliente, "prueba") == null, "Verifica que el RUC devuelto coincida con el solicitado");
            transporte.Json = "{\"numeroRuc\":\"1712345678001\",\"razonSocial\":null}";
            Check(await ConsultaIdentificacionService.ConsultarAsync("1712345678001", cliente, "prueba") == null, "No inventa nombres cuando el proveedor no devuelve razón social");
            int antes = transporte.Llamadas;
            try { await ConsultaIdentificacionService.ConsultarAsync("123", cliente, "prueba"); throw new Exception("Se consultó una identificación inválida"); }
            catch (ArgumentException) { Check(transporte.Llamadas == antes, "La validación ocurre antes de llamar al proveedor"); }
            try { await ConsultaIdentificacionService.ConsultarAsync("1712345678", cliente, ""); throw new Exception("Se consultó sin clave"); }
            catch (InvalidOperationException) { Check(transporte.Llamadas == antes, "Una clave ausente no genera peticiones externas"); }
            transporte.Estado = HttpStatusCode.ServiceUnavailable;
            try { await ConsultaIdentificacionService.ConsultarAsync("1712345678", cliente, "prueba"); throw new Exception("Se ignoró el error HTTP"); }
            catch (HttpRequestException) { Check(true, "Los errores HTTP del proveedor se distinguen de los resultados sin nombre"); }
        }
        var handler = new ConsultaIdentificacionHandler();
        var anonimo = Contexto("1712345678001", false);
        await handler.ProcessRequestAsync(anonimo);
        Check(anonimo.Response.StatusCode == 401, "El endpoint requiere una sesión del sistema");
        var invalido = Contexto("123", true);
        await handler.ProcessRequestAsync(invalido);
        Check(invalido.Response.StatusCode == 400, "El endpoint rechaza entradas inválidas sin consultar servicios ni SQL");
        foreach (string identificacion in identificacionesReales)
        {
            var contexto = Contexto(identificacion, true);
            await handler.ProcessRequestAsync(contexto);
            Check(contexto.Response.StatusCode == 200, "Consulta real desde el handler autenticado: " + identificacion.Length + " dígitos");
            var salida = JObject.Parse(contexto.Response.Output.ToString());
            Check(!string.IsNullOrWhiteSpace((string)salida["Nombre"]) && salida.Count == 2 && salida["Mensaje"] != null,
                "La respuesta real entrega únicamente nombre y mensaje, sin otros datos personales ni clave");
        }
        Console.WriteLine("COMPLETADO: " + comprobaciones + " comprobaciones; sin acceso a la base del CRM.");
    }

    public static int Main(string[] args)
    {
        try { Run(args).GetAwaiter().GetResult(); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message); return 1; }
    }
}
