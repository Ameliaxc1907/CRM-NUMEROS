using Microsoft.Playwright;
using System.Text.Json;

internal static class ActualizacionWorkerChecks
{
    public static async Task RunAsync()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
        var scripts = Path.GetFullPath("AspxMvc/Scripts");
        var checks = 0;
        void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; Console.WriteLine("OK: " + message); }
        foreach (var embedded in new[] { true, false })
        {
            await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 1100, Height = 700 } });
            string completion = "{\"ok\":true,\"id\":\"\"}";
            int posts = 0, delay = 0;
            string lastBody = "";
            var errors = new List<string>();
            string Field(string name, string fallback) => lastBody.Split('&').Select(x => x.Split('=', 2))
                .Where(x => x.Length == 2 && x[0] == name).Select(x => System.Net.WebUtility.HtmlEncode(Uri.UnescapeDataString(x[1].Replace("+", " ")))).FirstOrDefault() ?? fallback;
            string Panel() => $"""
                <div data-worker-seguimiento><div class="filters"><input id="buscar" name="buscar" value="{Field("buscar", "MANCHENO")}"><select name="estado"><option selected>CONTESTACION</option></select></div>
                <input type="hidden" name="pagina" value="{Field("pagina", "2")}"><input type="hidden" name="detalle" value="{Field("detalle", "591")}">
                <button type="button" data-worker-actualizar style="display:none" id="btnActualizarWorker" onclick="__doPostBack('btnActualizarWorker','')"></button>
                <div style="height:300px"></div><div class="grid-wrap" style="width:400px;height:120px;overflow:auto"><div style="width:1600px;height:200px">Valor + intereses: <span id="valor">{(posts == 0 ? "pendiente" : "337,37")}</span></div></div>
                <div id="detalle">TRM-000591 · MANCHENO · <span id="novedad">Resultado {posts}</span></div><textarea id="manual" name="manual"></textarea><div style="height:800px"></div></div>
                """;
            string Page() => """
                <!doctype html><html><head><meta charset="utf-8"></head><body><form id="form1" method="post" action="/seguimiento">
                <input type="hidden" name="__EVENTTARGET" id="__EVENTTARGET"><input type="hidden" name="__EVENTARGUMENT" id="__EVENTARGUMENT">
                <input type="hidden" name="__VIEWSTATE" id="__VIEWSTATE" value="inicial">
                """ + "<div class='scrollhost' style='height:450px;overflow:auto'><div id='upSeguimiento'>" + Panel() + "</div></div></form>" + """
                <script>var theForm=document.forms[0];function __doPostBack(t,a){theForm.__EVENTTARGET.value=t;theForm.__EVENTARGUMENT.value=a;theForm.submit();}</script>
                <script src="/scripts/WebForms/MSAjax/MicrosoftAjax.js"></script><script src="/scripts/WebForms/MSAjax/MicrosoftAjaxWebForms.js"></script>
                <script>Sys.WebForms.PageRequestManager._initialize('sm','form1',['fupSeguimiento','upSeguimiento'],['btnActualizarWorker','btnActualizarWorker'],[],90,'');Sys.Application.initialize();</script>
                <script src="/scripts/seguimiento-worker.js"></script><script>window.crmWorkerCompletionEndpoint='/worker';</script><script src="/scripts/worker-finalizacion.js"></script>
                </body></html>
                """;
            await context.RouteAsync("**/*", async route =>
            {
                var path = new Uri(route.Request.Url).AbsolutePath;
                if (path.StartsWith("/scripts/"))
                    await route.FulfillAsync(new() { Path = Path.Combine(scripts, path[9..].Replace('/', Path.DirectorySeparatorChar)), ContentType = "text/javascript" });
                else if (path == "/worker") await route.FulfillAsync(new() { Body = completion, ContentType = "application/json" });
                else if (route.Request.Method == "POST")
                {
                    posts++;
                    lastBody = route.Request.PostData ?? "";
                    if (delay > 0) await Task.Delay(delay);
                    string Delta(string type, string id, string body) => $"{body.Length}|{type}|{id}|{body}|";
                    var metadata = Delta("asyncPostBackControlIDs", "", "btnActualizarWorker,btnActualizarWorker") + Delta("postBackControlIDs", "", "")
                        + Delta("updatePanelIDs", "", "fupSeguimiento,upSeguimiento") + Delta("panelsToRefreshIDs", "", "upSeguimiento,upSeguimiento") + Delta("childUpdatePanelIDs", "", "");
                    try { await route.FulfillAsync(new() { ContentType = "text/plain", Body = Delta("#", "", "4") + metadata + Delta("updatePanel", "upSeguimiento", Panel()) + Delta("hiddenField", "__VIEWSTATE", "actualizado-" + posts) }); }
                    catch (PlaywrightException) when (delay > 0) { /* Petición cancelada al empezar a editar. */ }
                }
                else if (path == "/shell") await route.FulfillAsync(new() { ContentType = "text/html", Body = "<div style='height:350px'></div><iframe id='mainIframe' src='/seguimiento' style='width:900px;height:550px'></iframe><div style='height:800px'></div><script>window.crmWorkerCompletionEndpoint='/worker';</script><script src='/scripts/worker-finalizacion.js'></script>" });
                else await route.FulfillAsync(new() { ContentType = "text/html", Body = Page() });
            });
            var page = await context.NewPageAsync();
            page.PageError += (_, error) => errors.Add(error);
            await page.GotoAsync("http://worker.test/" + (embedded ? "shell" : "seguimiento"));
            var frame = embedded ? page.Frames.Single(x => x.ParentFrame != null) : page.MainFrame;
            await frame.WaitForFunctionAsync("window.__seguimientoWorkerInitialized === true");
            async Task Complete(string id, string message = "Finalizó con pendientes y errores", bool seen = false, bool stale = false)
            {
                completion = JsonSerializer.Serialize(new { ok = true, id, fechaUtc = DateTime.UtcNow.AddHours(stale ? -1 : 0).ToString("O"), mensaje = message });
                if (seen) await page.EvaluateAsync("id => localStorage.setItem('numas.crmWorker.ultimaFinalizacion.v2',id)", id);
                await page.EvaluateAsync("document.dispatchEvent(new Event('visibilitychange'))");
            }
            async Task WaitPosts(int expected)
            {
                try { await frame.WaitForFunctionAsync("n => document.getElementById('__VIEWSTATE').value === 'actualizado-' + n", expected, new() { Timeout = 8000 }); }
                catch (TimeoutException error) { throw new Exception($"Actualización {expected}: peticiones={posts}; errores={string.Join("; ", errors)}; formulario={lastBody}", error); }
            }
            await frame.EvaluateAsync("document.querySelector('.scrollhost').scrollTop=250;document.querySelector('.grid-wrap').scrollLeft=500");
            if (embedded) await page.EvaluateAsync("window.scrollTo(0,200)");
            await Complete("primero", "La revisión finalizó correctamente.", seen: true);
            await WaitPosts(1);
            Check(await frame.Locator("#valor").InnerTextAsync() == "337,37", $"{embedded}: actualiza datos usando AJAX real de WebForms aunque el aviso ya se haya visto");
            Check(lastBody.Contains("buscar=MANCHENO") && lastBody.Contains("estado=CONTESTACION") && lastBody.Contains("pagina=2") && lastBody.Contains("detalle=591"), "Conserva filtros, paginación y trámite seleccionado en el postback");
            Check(await frame.EvaluateAsync<bool>("document.querySelector('.scrollhost').scrollTop===250 && document.querySelector('.grid-wrap').scrollLeft===500"), "Conserva desplazamiento vertical y horizontal");
            if (embedded) Check(await page.EvaluateAsync<int>("window.scrollY") == 200, "Conserva desplazamiento de Comercial");
            await Complete("primero");
            await Task.Delay(350);
            Check(posts == 1, "No duplica la actualización al repetir el mismo aviso");
            await Complete("antiguo", stale: true);
            await Task.Delay(350);
            Check(posts == 1, "Ignora avisos vencidos");
            await frame.EvaluateAsync("document.querySelector('[data-worker-seguimiento]').insertAdjacentHTML('beforeend','<div class=modal-mask>Observación abierta</div>')");
            await Complete("pendientes");
            await Task.Delay(350);
            Check(posts == 1, "Espera mientras hay un formulario abierto");
            Check(await page.Locator("#crmWorkerToastMessage").InnerTextAsync() == "Finalizó con pendientes y errores", "Mantiene el aviso de finalización con pendientes o errores");
            await frame.GotoAsync("http://worker.test/seguimiento"); // Cerrar el modal conserva el postback habitual de la página.
            await WaitPosts(2);
            Check(await frame.Locator("#novedad").InnerTextAsync() == "Resultado 2", "Actualiza también al terminar con pendientes o errores");

            delay = 900;
            await Complete("durante-edicion");
            for (var i = 0; posts < 3 && i < 50; i++) await Task.Delay(40);
            await frame.Locator("#buscar").FillAsync("NARVAEZ");
            await frame.EvaluateAsync("document.querySelector('.scrollhost').scrollTop=280;document.querySelector('.grid-wrap').scrollLeft=550");
            await Task.Delay(1100);
            Check(await frame.Locator("#buscar").InputValueAsync() == "NARVAEZ" && await frame.Locator("#__VIEWSTATE").InputValueAsync() == "actualizado-2", "Cancela la actualización si el usuario comienza a escribir durante la petición");
            delay = 0;
            await frame.Locator("#buscar").BlurAsync();
            await WaitPosts(4);
            Check(lastBody.Contains("buscar=NARVAEZ"), "Reintenta después de editar conservando el filtro nuevo");
            Check(await frame.EvaluateAsync<bool>("document.querySelector('.scrollhost').scrollTop===280 && document.querySelector('.grid-wrap').scrollLeft===550"), "Conserva el desplazamiento actual al completar la petición");
            await frame.Locator("#manual").FillAsync("Observación sin guardar");
            await frame.Locator("#manual").BlurAsync();
            await Complete("sin-guardar");
            await Task.Delay(1200);
            Check(posts == 4 && await frame.Locator("#manual").InputValueAsync() == "Observación sin guardar", "No reemplaza cambios manuales pendientes de guardar");
            await frame.GotoAsync("http://worker.test/seguimiento");
            await WaitPosts(5);
            Check(posts == 5, "Recupera la actualización pendiente después de cerrar o guardar mediante postback");
            Check(errors.Count == 0, "Sin errores JavaScript: " + string.Join("; ", errors));
        }
        Console.WriteLine($"Actualización automática: {checks} comprobaciones correctas, sin SQL ni SRI.");
    }
}
