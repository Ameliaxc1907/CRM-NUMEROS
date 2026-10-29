using System.Collections;
using System.Reflection;
using System.Text.Json;
using ApiTramites.Services;
using Microsoft.Playwright;

internal static class DocumentosWorkerChecks
{
    public static async Task RunAsync()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await context.RouteAsync("https://sri-documentos-prueba.invalid/**", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = route.Request.Url.EndsWith("/documentos", StringComparison.Ordinal)
                ? "<h1>Consulta de Documentos</h1><table><tr><th>Número de Documento</th><th>Vista previa del documento</th></tr></table>"
                : "<main>Portal SRI</main><iframe src='/documentos'></iframe>"
        }));
        await page.GotoAsync("https://sri-documentos-prueba.invalid/portal");
        var type = typeof(SriProvidenciaRobustaService);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var esperarModulo = type.GetMethod("EsperarModuloDocumentosAsync", flags)!;
        var modulo = await (Task<IPage?>)esperarModulo.Invoke(null, new object[] { context, page, 3 })!;
        if (modulo != page) throw new Exception("No reconoció los documentos dentro del iframe del portal.");
        Console.WriteLine("Documentos: reconoce el módulo embebido en iframe.");

        await context.RouteAsync("https://sri-documentos-prueba.invalid/sin-body", route => route.FulfillAsync(new()
        {
            ContentType = "image/svg+xml",
            Body = "<svg xmlns='http://www.w3.org/2000/svg'></svg>"
        }));
        await page.SetContentAsync("<iframe src='https://sri-documentos-prueba.invalid/sin-body'></iframe><iframe src='https://sri-documentos-prueba.invalid/documentos'></iframe>");
        await page.FrameLocator("iframe[src$='/documentos']").Locator("table").WaitForAsync();
        modulo = await (Task<IPage?>)esperarModulo.Invoke(null, new object[] { context, page, 4 })!;
        if (modulo != page) throw new Exception("Un iframe auxiliar sin body interrumpió la detección del módulo de documentos.");
        Console.WriteLine("Documentos: omite un iframe sin body y encuentra los documentos del otro marco.");

        await page.SetContentAsync("<h1>Consulta de Documentos</h1><p>Al momento no cuenta con documentos firmados electrónicamente</p>");
        modulo = await (Task<IPage?>)esperarModulo.Invoke(null, new object[] { context, page, 1 })!;
        var marcoVacio = await (Task<IFrame?>)type.GetMethod("ResolverFrameDocumentosAsync", flags)!.Invoke(null, new object[] { page })!;
        if (modulo != page || marcoVacio != page.MainFrame)
            throw new Exception("Confundió la respuesta del SRI sin documentos electrónicos con un fallo de carga.");
        Console.WriteLine("Documentos: reconoce la respuesta explícita del SRI sin documentos, sin esperar una tabla inexistente.");

        await page.SetContentAsync("""
            <table id="docs"><thead><tr><th>Documento</th><th>Número de Documento</th><th>Fecha Notificación</th><th>Vista Previa del Documento</th><th>Número Trámite</th></tr></thead><tbody>
            <tr><td>Providencia de Devolución de Impuestos</td><td>117012025PDEV0001001</td><td>25/10/2026</td><td>PDF</td><td>1170120251098382</td></tr>
            <tr><td>Resolución de Devolución de Impuestos</td><td>117012025RDEV0001002</td><td>26/10/2026</td><td>PDF</td><td>1170120251098382</td></tr>
            <tr><td>Resolución de Devolución de Impuestos</td><td>117012025RDEV0001003</td><td>26/10/2026</td><td>PDF</td><td>1170120251098383</td></tr>
            <tr><td>Oficio Persuasivo</td><td>117012025RDEV0001004</td><td>26/10/2026</td><td>PDF</td><td>1170120251098382</td></tr>
            </tbody></table>
            """);
        var candidatosTask = (Task)type.GetMethod("ObtenerCandidatosAsync", flags)!.Invoke(null,
            new object[] { page.MainFrame, "1170120251098382", "docs", new DateTime(2025, 1, 1), true })!;
        await candidatosTask;
        var candidatos = (IList)candidatosTask.GetType().GetProperty("Result")!.GetValue(candidatosTask)!;
        if (candidatos.Count != 2) throw new Exception("No conservó providencia y resolución del trámite, excluyendo documentos ajenos.");
        Console.WriteLine("Documentos: incluye providencia y resolución de devolución; excluye otro trámite y oficios.");

        await page.SetContentAsync("""
            <table id="docs"><thead><tr><th>Documento</th><th>Aplicación</th><th>Oficina</th><th>Número de Documento</th><th>Fecha Notificación</th><th>Vista Previa del Documento</th></tr></thead><tbody>
            <tr><td>Resolución Contestaciones Tramites</td><td>TRAMITES-WORKFLOW</td><td>ZONA 1\IMBABURA\IBARRA\FLORES 6-59 ENTRE BOLÍVAR Y SUCRE</td><td>110012026RDEV0094833</td><td>15/10/2026 16:07</td><td>PDF</td></tr>
            <tr><td>Resolución de Compensación</td><td>TRAMITES-WORKFLOW</td><td>FLORES 6-59 ENTRE BOLÍVAR Y SUCRE</td><td>DZ9-COZRCMC26-00002992</td><td>16/10/2026</td><td>PDF</td></tr>
            </tbody></table>
            """);
        candidatosTask = (Task)type.GetMethod("ObtenerCandidatosAsync", flags)!.Invoke(null,
            new object[] { page.MainFrame, "1100120260042977", "docs", new DateTime(2026, 1, 1), true })!;
        await candidatosTask;
        candidatos = (IList)candidatosTask.GetType().GetProperty("Result")!.GetValue(candidatosTask)!;
        var numeros = candidatos.Cast<object>().Select(c => (string)c.GetType().GetProperty("NumeroDocumento")!.GetValue(c)!).ToArray();
        if (numeros.Length != 2 || !numeros.Contains("110012026RDEV0094833") || !numeros.Contains("DZ9-COZRCMC26-00002992"))
            throw new Exception("Confundió la dirección de la oficina con el número de resolución o descartó el código de compensación.");
        Console.WriteLine("Documentos: caso Narváez, usa la columna Número de Documento y conserva los códigos de compensación.");

        var extraerNumero = type.GetMethod("ExtraerNumeroDocumentoAsync", flags)!;
        var filaSinNumero = page.Locator("#docs tbody tr").First;
        if (await (Task<string>)extraerNumero.Invoke(null, new object[] { filaSinNumero, -1 })! != "110012026RDEV0094833")
            throw new Exception("El respaldo sin encabezado no priorizó el código SRI completo.");
        await page.SetContentAsync("<table><tbody><tr><td>Resolución</td><td>FLORES 6-59 ENTRE BOLÍVAR Y SUCRE</td><td></td></tr></tbody></table>");
        if (await (Task<string>)extraerNumero.Invoke(null, new object[] { page.Locator("tr"), -1 })! != string.Empty
            || await (Task<string>)extraerNumero.Invoke(null, new object[] { page.Locator("tr"), 2 })! != string.Empty)
            throw new Exception("Una fila sin número de documento tomó una dirección como identificador.");
        Console.WriteLine("Documentos: sin número de documento no inventa una resolución a partir de la dirección.");

        await context.RouteAsync("https://sri-login-robusto.invalid/**", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = route.Request.Url.Contains("login-actions", StringComparison.Ordinal)
                ? "<input type='password'>"
                : "<main>Cargando</main><script>setTimeout(() => location.href='/login-actions/authenticate', 700)</script>"
        }));
        await page.GotoAsync("https://sri-login-robusto.invalid/sri-en-linea/contribuyente/perfil");
        var loginTask = (Task)type.GetMethod("EsperarLoginOPerfilAsync", flags)!.Invoke(null, new object[] { page })!;
        await loginTask;
        if (loginTask.GetType().GetProperty("Result")!.GetValue(loginTask)!.ToString() != "Indeterminado"
            || await page.Locator("input[type='password']:visible").CountAsync() != 1)
            throw new Exception("El recorrido normal confundió la redirección con un perfil autenticado.");
        Console.WriteLine("Documentos: el recorrido normal espera el formulario de acceso.");

        var notificar = typeof(SriService).Assembly.EntryPoint!.DeclaringType!.GetMethods(flags)
            .Single(m => m.Name.Contains("RegistrarNotificacionFinalizacion", StringComparison.Ordinal));
        var anterior = Environment.GetEnvironmentVariable("CRM_WORKER_NOTIFICATION_FILE");
        var archivo = Path.Combine(Path.GetTempPath(), "crm-notificacion-prueba-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            Environment.SetEnvironmentVariable("CRM_WORKER_NOTIFICATION_FILE", archivo);
            foreach (var caso in new[] { (1, 0, 0, true), (0, 1, 0, false), (0, 0, 1, false), (1, 1, 0, false) })
            {
                notificar.Invoke(null, new object?[] { 1, caso.Item1, 0, caso.Item2, 0, caso.Item3, null });
                using var json = JsonDocument.Parse(await File.ReadAllTextAsync(archivo));
                var mensaje = json.RootElement.GetProperty("mensaje").GetString()!;
                if (mensaje.Contains("finalizó correctamente", StringComparison.Ordinal) != caso.Item4)
                    throw new Exception("El aviso final ocultó un trámite pendiente o con error.");
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("CRM_WORKER_NOTIFICATION_FILE", anterior);
            File.Delete(archivo);
        }
        Console.WriteLine("Resumen: diferencia documentos obtenidos, pendientes y errores.");
    }
}
