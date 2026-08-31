using System.Globalization;
using System.Text;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

public sealed class SriNotificacionesService : IAsyncDisposable
{
    private readonly string _loginUrl;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public SriNotificacionesService(string loginUrl, int timeoutSegundos, bool headless)
    {
        _loginUrl = loginUrl;
        _timeoutMs = timeoutSegundos * 1000;
        _headless = headless;
    }

    public async Task InicializarAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = _headless
        });
    }

    public async Task<ResultadoBusquedaProvidencia> BuscarProvidenciaAsync(
        string usuario,
        string clave,
        string numeroTramite,
        string carpetaDestino)
    {
        if (_browser is null)
            throw new InvalidOperationException("SriNotificacionesService no fue inicializado.");

        if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(clave))
            return new(false, false, numeroTramite, Mensaje: "Faltan usuario o clave SRI.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-login");
        Directory.CreateDirectory(diagnostico);

        await using var contexto = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            AcceptDownloads = true
        });
        var pagina = await contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            await pagina.GotoAsync(_loginUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });

            await ResolverEntradaLoginAsync(pagina);
            await EsperarFormularioLoginAsync(pagina);
            await GuardarDiagnosticoAsync(pagina, diagnostico, "01-login");

            var campoUsuario = await ResolverCampoLoginAsync(pagina, true);
            var campoClave = await ResolverCampoLoginAsync(pagina, false);

            if (campoUsuario is null || campoClave is null)
                return new(false, false, numeroTramite,
                    Mensaje: $"No se pudieron identificar los campos de usuario y clave del SRI. URL actual: {pagina.Url}. Revise diagnostico-login.");

            await campoUsuario.FillAsync(usuario);
            await campoClave.FillAsync(clave);

            var usuarioEscrito = (await campoUsuario.InputValueAsync()).Trim();
            var claveEscrita = await campoClave.InputValueAsync();
            if (!string.Equals(usuarioEscrito, usuario, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(claveEscrita))
                return new(false, false, numeroTramite, Mensaje: "El formulario de login apareció, pero no conservó los valores ingresados.");

            var botonIngresar = await ResolverBotonIngresarAsync(pagina);
            if (botonIngresar is null)
                return new(false, false, numeroTramite, Mensaje: "No se encontró el botón Ingresar/Acceder del SRI.");

            // IMPORTANTE: exactamente un intento de autenticación por ejecución.
            // No se reintenta automáticamente para evitar bloqueos de credenciales.
            await botonIngresar.ClickAsync();

            try
            {
                await pagina.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new() { Timeout = 10000 });
            }
            catch { }

            await EsperarSalidaDelLoginAsync(pagina);
            await Task.Delay(1000);
            await GuardarDiagnosticoAsync(pagina, diagnostico, "02-post-login");
            await GuardarInventarioNavegacionAsync(pagina, diagnostico, "02-post-login");

            var bodyLogin = Normalizar(await pagina.Locator("body").InnerTextAsync());
            if (bodyLogin.Contains("CLAVE INCORRECTA") || bodyLogin.Contains("CREDENCIALES") ||
                bodyLogin.Contains("USUARIO O CLAVE") || bodyLogin.Contains("INTENTE NUEVAMENTE") ||
                bodyLogin.Contains("DATOS INCORRECTOS"))
            {
                return new(false, false, numeroTramite, Mensaje: "El SRI rechazó las credenciales. No se realizaron reintentos.");
            }

            // Primero intentamos ir directamente a la opción final. En varias versiones del portal
            // el menú completo ya está renderizado aunque los grupos estén colapsados visualmente.
            var navegoDocumentos = await ClickTextoEnPaginaOFramesAsync(pagina, "Documentos notificados electrónicamente") ||
                                   await ClickTextoEnPaginaOFramesAsync(pagina, "Documentos notificados electronicamente");

            if (!navegoDocumentos)
            {
                // Si el sidebar está cerrado, intentamos abrir únicamente el control de menú.
                await AbrirMenuLateralSiExisteAsync(pagina);
                await Task.Delay(500);

                // Abrimos el grupo principal si existe. No es obligatorio: algunas versiones
                // presentan las opciones directamente en el sidebar.
                await ClickTextoEnPaginaOFramesAsync(pagina, "Trámites y Notificaciones");
                await Task.Delay(500);

                // Intentamos la opción final antes y después de expandir Notificaciones.
                navegoDocumentos = await ClickTextoEnPaginaOFramesAsync(pagina, "Documentos notificados electrónicamente") ||
                                   await ClickTextoEnPaginaOFramesAsync(pagina, "Documentos notificados electronicamente");

                if (!navegoDocumentos)
                {
                    await ClickTextoEnPaginaOFramesAsync(pagina, "Notificaciones");
                    await Task.Delay(500);
                    navegoDocumentos = await ClickTextoEnPaginaOFramesAsync(pagina, "Documentos notificados electrónicamente") ||
                                       await ClickTextoEnPaginaOFramesAsync(pagina, "Documentos notificados electronicamente");
                }
            }

            if (!navegoDocumentos)
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "02-menu-no-encontrado");
                await GuardarInventarioNavegacionAsync(pagina, diagnostico, "02-menu-no-encontrado");
                return new(true, false, numeroTramite,
                    Mensaje: "Login correcto, pero no se pudo abrir Documentos notificados electrónicamente. No se volvió a intentar el login. Revise el archivo inventario de diagnostico-login.");
            }

            await Task.Delay(1600);
            pagina = ObtenerUltimaPaginaAbierta(contexto, pagina);
            pagina.SetDefaultTimeout(_timeoutMs);

            await GuardarDiagnosticoAsync(pagina, diagnostico, "03-documentos-notificados");
            await GuardarInventarioNavegacionAsync(pagina, diagnostico, "03-documentos-notificados");

            var frameDocumentos = await ResolverFrameDocumentosAsync(pagina);
            if (frameDocumentos is null)
                return new(true, false, numeroTramite,
                    Mensaje: "Se abrió la opción de documentos, pero no se encontró la tabla de documentos notificados. Revise diagnostico-login.");

            var filas = frameDocumentos.Locator("table tbody tr");
            var totalFilas = await filas.CountAsync();
            if (totalFilas == 0)
                return new(true, false, numeroTramite,
                    Mensaje: "Se ingresó a Documentos notificados, pero no se encontraron filas en la tabla.");

            var candidatos = new List<(ILocator Fila, string Texto)>();
            for (var i = 0; i < Math.Min(totalFilas, 30); i++)
            {
                var fila = filas.Nth(i);
                var texto = (await fila.InnerTextAsync()).Trim();
                if (string.IsNullOrWhiteSpace(texto)) continue;

                var normalizado = Normalizar(texto);
                if (normalizado.Contains("PROVIDENCIA") || normalizado.Contains("CONTESTACIONES") || normalizado.Contains("TRAMITES"))
                    candidatos.Insert(0, (fila, texto));
                else
                    candidatos.Add((fila, texto));
            }

            foreach (var candidato in candidatos)
            {
                var numeroDocumento = ExtraerNumeroDocumento(candidato.Texto);
                var fecha = ExtraerFecha(candidato.Texto);

                var ruta = await IntentarDescargarPdfFilaAsync(pagina, candidato.Fila, numeroDocumento, carpetaDestino);
                if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                    continue;

                var textoPdf = ExtraerTextoPdf(ruta);
                if (ContieneTramite(textoPdf, numeroTramite))
                {
                    return new(true, true, numeroTramite,
                        NumeroProvidencia: numeroDocumento,
                        RutaPdf: ruta,
                        FechaNotificacion: fecha,
                        Mensaje: "Providencia localizada y correlacionada con el número de trámite dentro del PDF.");
                }
            }

            return new(true, false, numeroTramite,
                Mensaje: "Se revisaron documentos recientes, pero ninguno de los PDF descargados contenía el número de trámite indicado.");
        }
        catch (PlaywrightException ex)
        {
            try
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "error");
                await GuardarInventarioNavegacionAsync(pagina, diagnostico, "error");
            }
            catch { }

            return new(false, false, numeroTramite, Mensaje: $"Error de navegación autenticada SRI: {ex.Message}");
        }
        catch (Exception ex)
        {
            return new(false, false, numeroTramite, Mensaje: $"Error buscando providencia: {ex.Message}");
        }
    }

    private static async Task ResolverEntradaLoginAsync(IPage pagina)
    {
        for (var intento = 0; intento < 6; intento++)
        {
            var password = pagina.Locator("input[type='password']:visible");
            if (await password.CountAsync() > 0)
                return;

            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            if (body.Contains("VALIDACION DE NAVEGADORES"))
            {
                var link = pagina.GetByText("clic aquí", new() { Exact = false }).First;
                if (await link.CountAsync() > 0)
                {
                    try
                    {
                        await link.ClickAsync();
                        try { await pagina.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new() { Timeout = 10000 }); } catch { }
                    }
                    catch { }
                }
            }

            var continuar = pagina.GetByRole(AriaRole.Button, new() { Name = "Continuar Navegando", Exact = false });
            if (await continuar.CountAsync() > 0)
            {
                try
                {
                    await continuar.ClickAsync();
                    try { await pagina.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new() { Timeout = 10000 }); } catch { }
                }
                catch { }
            }

            await Task.Delay(700);
        }
    }

    private static async Task EsperarFormularioLoginAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < limite)
        {
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
                return;

            await Task.Delay(400);
        }
    }

    private static async Task EsperarSalidaDelLoginAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < limite)
        {
            var passwordVisible = await pagina.Locator("input[type='password']:visible").CountAsync() > 0;
            if (!passwordVisible)
                return;

            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            if (body.Contains("CLAVE INCORRECTA") || body.Contains("DATOS INCORRECTOS") ||
                body.Contains("USUARIO O CLAVE") || body.Contains("CREDENCIALES"))
                return;

            await Task.Delay(350);
        }
    }

    private static async Task<ILocator?> ResolverCampoLoginAsync(IPage pagina, bool usuario)
    {
        if (usuario)
        {
            var inputs = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
            var total = await inputs.CountAsync();
            for (var i = 0; i < total; i++)
            {
                var c = inputs.Nth(i);
                var type = (await c.GetAttributeAsync("type") ?? "text").ToLowerInvariant();
                if (type is "text" or "number" or "tel" or "email")
                    return c;
            }
        }
        else
        {
            var pass = pagina.Locator("input[type='password']:visible");
            if (await pass.CountAsync() > 0)
                return pass.First;
        }

        return null;
    }

    private static async Task<ILocator?> ResolverBotonIngresarAsync(IPage pagina)
    {
        foreach (var texto in new[] { "Ingresar", "Acceder", "Iniciar sesión", "Iniciar sesion" })
        {
            var role = pagina.GetByRole(AriaRole.Button, new() { Name = texto, Exact = false });
            if (await role.CountAsync() > 0)
                return role.First;
        }

        var submits = pagina.Locator("button:visible,input[type='submit']:visible");
        if (await submits.CountAsync() > 0)
            return submits.First;

        return null;
    }

    private static async Task<bool> ClickTextoEnPaginaOFramesAsync(IPage pagina, string texto)
    {
        foreach (var frame in pagina.Frames)
        {
            try
            {
                var candidatos = frame.GetByText(texto, new() { Exact = false });
                var total = Math.Min(await candidatos.CountAsync(), 12);

                for (var i = 0; i < total; i++)
                {
                    var candidato = candidatos.Nth(i);
                    if (!await candidato.IsVisibleAsync())
                        continue;

                    try
                    {
                        await candidato.ScrollIntoViewIfNeededAsync();
                        await candidato.ClickAsync(new LocatorClickOptions { Timeout = 4000 });
                        return true;
                    }
                    catch { }
                }
            }
            catch { }
        }

        return false;
    }

    private static async Task AbrirMenuLateralSiExisteAsync(IPage pagina)
    {
        var selectores = new[]
        {
            "[aria-label*='menu' i]:visible",
            "[title*='menu' i]:visible",
            "button[id*='menu' i]:visible",
            "button[class*='menu' i]:visible",
            "a[id*='menu' i]:visible",
            "a[class*='menu' i]:visible",
            ".fa-bars:visible",
            "[class*='bars']:visible"
        };

        foreach (var frame in pagina.Frames)
        {
            foreach (var selector in selectores)
            {
                try
                {
                    var controles = frame.Locator(selector);
                    var total = Math.Min(await controles.CountAsync(), 5);
                    for (var i = 0; i < total; i++)
                    {
                        var control = controles.Nth(i);
                        if (!await control.IsVisibleAsync()) continue;

                        try
                        {
                            await control.ClickAsync(new LocatorClickOptions { Timeout = 2500 });
                            return;
                        }
                        catch { }
                    }
                }
                catch { }
            }
        }
    }

    private static async Task<IFrame?> ResolverFrameDocumentosAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(new LocatorInnerTextOptions { Timeout = 2000 }));
                    var tieneCabecera = body.Contains("NUMERO DE DOCUMENTO") || body.Contains("VISTA PREVIA DEL DOCUMENTO");
                    var tieneTabla = await frame.Locator("table").CountAsync() > 0;
                    if (tieneCabecera && tieneTabla)
                        return frame;
                }
                catch { }
            }

            await Task.Delay(400);
        }

        return null;
    }

    private static IPage ObtenerUltimaPaginaAbierta(IBrowserContext contexto, IPage actual)
    {
        var abiertas = contexto.Pages.Where(p => !p.IsClosed).ToList();
        return abiertas.Count > 0 ? abiertas[^1] : actual;
    }

    private static async Task GuardarInventarioNavegacionAsync(IPage pagina, string carpeta, string nombre)
    {
        var marca = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var sb = new StringBuilder();
        sb.AppendLine($"PAGINA: {pagina.Url}");
        sb.AppendLine($"FRAMES: {pagina.Frames.Count}");
        sb.AppendLine();

        var frameIndex = 0;
        foreach (var frame in pagina.Frames)
        {
            sb.AppendLine($"--- FRAME {frameIndex++} ---");
            sb.AppendLine($"URL: {frame.Url}");

            try
            {
                var enlaces = frame.Locator("a:visible");
                var totalEnlaces = Math.Min(await enlaces.CountAsync(), 120);
                sb.AppendLine($"ENLACES VISIBLES: {totalEnlaces}");

                for (var i = 0; i < totalEnlaces; i++)
                {
                    var a = enlaces.Nth(i);
                    var texto = (await a.InnerTextAsync()).Trim().Replace(Environment.NewLine, " ");
                    var href = await a.GetAttributeAsync("href") ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(texto) || !string.IsNullOrWhiteSpace(href))
                        sb.AppendLine($"A | {texto} | {href}");
                }

                var botones = frame.Locator("button:visible,input[type='button']:visible,input[type='submit']:visible");
                var totalBotones = Math.Min(await botones.CountAsync(), 80);
                sb.AppendLine($"BOTONES VISIBLES: {totalBotones}");

                for (var i = 0; i < totalBotones; i++)
                {
                    var b = botones.Nth(i);
                    var texto = string.Empty;
                    try { texto = (await b.InnerTextAsync()).Trim(); } catch { }
                    var value = await b.GetAttributeAsync("value") ?? string.Empty;
                    var aria = await b.GetAttributeAsync("aria-label") ?? string.Empty;
                    var title = await b.GetAttributeAsync("title") ?? string.Empty;
                    sb.AppendLine($"B | {texto} | value={value} | aria={aria} | title={title}");
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"ERROR INVENTARIO FRAME: {ex.Message}");
            }

            sb.AppendLine();
        }

        await File.WriteAllTextAsync(Path.Combine(carpeta, $"{marca}-{nombre}-inventario.txt"), sb.ToString());
    }

    private static async Task<string?> IntentarDescargarPdfFilaAsync(IPage pagina, ILocator fila, string numeroDocumento, string carpetaDestino)
    {
        var controles = fila.Locator("a,button,input[type='button'],input[type='submit'],img");
        var total = await controles.CountAsync();
        var nombre = SanitizarNombre(string.IsNullOrWhiteSpace(numeroDocumento) ? Guid.NewGuid().ToString("N") : numeroDocumento);
        var ruta = Path.Combine(carpetaDestino, $"{nombre}.pdf");

        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = string.Join(" ",
                await control.GetAttributeAsync("title") ?? string.Empty,
                await control.GetAttributeAsync("alt") ?? string.Empty,
                await control.GetAttributeAsync("aria-label") ?? string.Empty,
                await control.GetAttributeAsync("src") ?? string.Empty,
                await control.GetAttributeAsync("href") ?? string.Empty).ToUpperInvariant();

            if (!descriptor.Contains("PDF") && !descriptor.Contains("DOCUMENT") && !descriptor.Contains("VISTA"))
                continue;

            try
            {
                var descarga = await pagina.RunAndWaitForDownloadAsync(
                    async () => await control.ClickAsync(),
                    new PageRunAndWaitForDownloadOptions { Timeout = 6000 });
                await descarga.SaveAsAsync(ruta);
                if (File.Exists(ruta) && new FileInfo(ruta).Length > 100)
                    return ruta;
            }
            catch { }
        }

        return null;
    }

    private static string ExtraerTextoPdf(string ruta)
    {
        var sb = new StringBuilder();
        try
        {
            using var pdf = PdfDocument.Open(ruta);
            foreach (var pagina in pdf.GetPages())
            {
                sb.AppendLine(pagina.Text);
                if (sb.Length > 200_000) break;
            }
        }
        catch
        {
            return string.Empty;
        }

        return sb.ToString();
    }

    private static bool ContieneTramite(string textoPdf, string numeroTramite)
    {
        var a = SoloAlfanumerico(textoPdf);
        var b = SoloAlfanumerico(numeroTramite);
        return !string.IsNullOrWhiteSpace(b) && a.Contains(b, StringComparison.OrdinalIgnoreCase);
    }

    private static string ExtraerNumeroDocumento(string textoFila)
    {
        var partes = textoFila.Split(new[] { '\r', '\n', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return partes.FirstOrDefault(p => p.Length >= 12 && p.Any(char.IsDigit) && p.Any(char.IsLetter))
               ?? partes.FirstOrDefault(p => p.Length >= 12 && p.All(char.IsDigit))
               ?? string.Empty;
    }

    private static DateTime? ExtraerFecha(string texto)
    {
        var tokens = texto.Split(new[] { '\r', '\n', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var token in tokens)
        {
            if (DateTime.TryParseExact(token, new[] { "dd/MM/yyyy", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                return fecha;
        }
        return null;
    }

    private static string SanitizarNombre(string valor) => string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
    private static string SoloAlfanumerico(string valor) => new(valor.Where(char.IsLetterOrDigit).ToArray());

    private static string Normalizar(string texto) => texto
        .Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
        .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");

    private static async Task GuardarDiagnosticoAsync(IPage pagina, string carpeta, string nombre)
    {
        var marca = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        await pagina.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(carpeta, $"{marca}-{nombre}.png"),
            FullPage = true
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
            await _browser.CloseAsync();
        _playwright?.Dispose();
    }
}
