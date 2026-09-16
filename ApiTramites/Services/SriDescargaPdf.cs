using Microsoft.Playwright;

namespace ApiTramites.Services;

public static class SriDescargaPdf
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> Cache = new(StringComparer.Ordinal);

    public static async Task<byte[]?> CapturarAsync(IBrowserContext contexto, IPage pagina, ILocator control, string? claveCache = null)
    {
        if (claveCache is not null && Cache.TryGetValue(claveCache, out var almacenado)) return almacenado;
        var resultado = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var originales = contexto.Pages.ToHashSet();
        var observadas = new System.Collections.Concurrent.ConcurrentDictionary<IPage, byte>();
        var enlaces = new HashSet<string>(StringComparer.Ordinal);
        EventHandler<IDownload> descarga = (_, download) => _ = LeerDescarga(download);
        EventHandler<IPage> nueva = (_, page) => Observar(page);
        EventHandler<IResponse> respuesta = (_, response) => _ = LeerRespuesta(response);
        EventHandler<IDialog> dialogo = async (_, dialog) =>
        {
            try
            {
                if (dialog.Message.Contains("document", StringComparison.OrdinalIgnoreCase) || dialog.Message.Contains("descarg", StringComparison.OrdinalIgnoreCase)) await dialog.AcceptAsync();
                else await dialog.DismissAsync();
            }
            catch (PlaywrightException) { }
        };
        void Observar(IPage page)
        {
            if (observadas.TryAdd(page, 0)) page.Download += descarga;
        }
        async Task LeerDescarga(IDownload download)
        {
            try
            {
                var path = await download.PathAsync();
                if (path is not null) Aceptar(await File.ReadAllBytesAsync(path));
            }
            catch (Exception) { }
        }
        async Task LeerRespuesta(IResponse response)
        {
            try
            {
                if (!response.Ok) return;
                var tipo = await response.HeaderValueAsync("content-type") ?? "";
                if (tipo.Contains("pdf", StringComparison.OrdinalIgnoreCase) || tipo.Contains("octet-stream", StringComparison.OrdinalIgnoreCase))
                    Aceptar(await response.BodyAsync());
            }
            catch (PlaywrightException) { }
        }
        void Aceptar(byte[] bytes)
        {
            if (bytes.Length >= 5 && System.Text.Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-")
            {
                if (claveCache is not null && bytes.Length <= 2 * 1024 * 1024 && Cache.Count < 32) Cache.TryAdd(claveCache, bytes);
                resultado.TrySetResult(bytes);
            }
        }
        contexto.Page += nueva;
        contexto.Response += respuesta;
        contexto.Dialog += dialogo;
        foreach (var page in contexto.Pages) Observar(page);
        string? destinoOriginal = null;
        var formulario = control.Locator("xpath=ancestor::form[1]");
        var tieneFormulario = false;
        try
        {
            tieneFormulario = await formulario.CountAsync() > 0;
            if (tieneFormulario)
            {
                destinoOriginal = await formulario.GetAttributeAsync("target", new() { Timeout = 1500 });
                await formulario.EvaluateAsync("form => form.target = '_blank'", null, new() { Timeout = 1500 });
            }
            // La vista previa del SRI a veces abre una pestaña sin entregar el PDF. El
            // segundo intento es seguro porque solo vuelve a solicitar el mismo documento.
            for (var intento = 1; intento <= 2; intento++)
            {
                try { await control.ClickAsync(new() { Timeout = 5000 }); }
                catch (PlaywrightException) { }
                catch (TimeoutException) { }

                var limite = DateTime.UtcNow.AddSeconds(12);
                while (DateTime.UtcNow < limite)
                {
                    if (resultado.Task.IsCompletedSuccessfully) return await resultado.Task;
                    foreach (var page in contexto.Pages.Where(p => !p.IsClosed && (!originales.Contains(p) || p == pagina)).ToArray())
                    {
                        try
                        {
                            var urls = await page.Locator("embed[src],object[data],iframe[src]").EvaluateAllAsync<string[]>("els => els.map(e => e.src || e.data).filter(Boolean)");
                            if (!originales.Contains(page) && page.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) urls = urls.Append(page.Url).ToArray();
                            foreach (var url in urls.Where(u => u.StartsWith("http", StringComparison.OrdinalIgnoreCase) || u.StartsWith("blob:", StringComparison.OrdinalIgnoreCase)))
                            {
                                if (DateTime.UtcNow >= limite) break;
                                if (!enlaces.Add(url)) continue;
                                if (url.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
                                {
                                    var bytes = await page.EvaluateAsync<byte[]>("async url => Array.from(new Uint8Array(await (await fetch(url)).arrayBuffer()))", url);
                                    Aceptar(bytes);
                                }
                                else
                                {
                                    var response = await contexto.APIRequest.GetAsync(url, new() { Timeout = 5000, FailOnStatusCode = false });
                                    try { if (response.Ok) Aceptar(await response.BodyAsync()); }
                                    finally { await response.DisposeAsync(); }
                                }
                                if (resultado.Task.IsCompletedSuccessfully) return await resultado.Task;
                            }
                        }
                        catch (PlaywrightException) { }
                    }
                    await Task.WhenAny(resultado.Task, Task.Delay(200));
                }

                if (resultado.Task.IsCompletedSuccessfully) return await resultado.Task;
                if (intento == 1)
                {
                    foreach (var nuevaPagina in contexto.Pages.Where(p => !p.IsClosed && !originales.Contains(p)).ToArray())
                    {
                        try { await nuevaPagina.CloseAsync(); } catch (PlaywrightException) { }
                    }
                    await Task.Delay(500);
                }
            }
            return resultado.Task.IsCompletedSuccessfully ? await resultado.Task : null;
        }
        finally
        {
            contexto.Page -= nueva;
            contexto.Response -= respuesta;
            contexto.Dialog -= dialogo;
            foreach (var page in observadas.Keys) page.Download -= descarga;
            if (!pagina.IsClosed && tieneFormulario)
            {
                try { await formulario.EvaluateAsync("(form, target) => target === null ? form.removeAttribute('target') : form.setAttribute('target', target)", destinoOriginal, new() { Timeout = 1500 }); }
                catch (PlaywrightException) { }
                catch (TimeoutException) { }
            }
            foreach (var page in contexto.Pages.Where(p => !p.IsClosed && !originales.Contains(p)).ToArray())
            {
                try { await page.CloseAsync(); } catch (PlaywrightException) { }
            }
        }
    }
}
