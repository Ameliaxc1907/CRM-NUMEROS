using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Flujo autenticado de prueba. Hace exactamente un intento de login por ejecución.
/// Si el SRI informa clave inválida/inactiva o intento fallido, aborta inmediatamente.
/// </summary>
public sealed class SriNotificacionesServiceSeguro : IAsyncDisposable
{
    private readonly string _loginUrl;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    private enum EstadoLogin
    {
        Correcto,
        Rechazado,
        Indeterminado
    }

    public SriNotificacionesServiceSeguro(string loginUrl, int timeoutSegundos, bool headless)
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
            throw new InvalidOperationException("SriNotificacionesServiceSeguro no fue inicializado.");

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

            await EsperarFormularioLoginAsync(pagina);
            await GuardarDiagnosticoAsync(pagina, diagnostico, "01-login");

            var camposTexto = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
            var campoClave = pagina.Locator("input[type='password']:visible").First;

            if (await camposTexto.CountAsync() == 0 || await campoClave.CountAsync() == 0)
            {
                return new(false, false, numeroTramite,
                    Mensaje: $"No se encontró el formulario de autenticación del SRI. URL: {pagina.Url}");
            }

            var campoUsuario = camposTexto.First;
            await campoUsuario.FillAsync(usuario);

            // Algunas cuentas empresariales usan C.I. adicional. Es opcional y se configura
            // únicamente si el usuario la define localmente.
            var ciAdicional = Environment.GetEnvironmentVariable("SRI_CI_ADICIONAL_PRUEBA")?.Trim();
            if (!string.IsNullOrWhiteSpace(ciAdicional) && await camposTexto.CountAsync() >= 2)
                await camposTexto.Nth(1).FillAsync(ciAdicional);

            await campoClave.FillAsync(clave);

            if (!string.Equals((await campoUsuario.InputValueAsync()).Trim(), usuario, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(await campoClave.InputValueAsync()))
            {
                return new(false, false, numeroTramite,
                    Mensaje: "El formulario apareció, pero no conservó los valores. No se envió ningún intento de login.");
            }

            var boton = pagina.Locator("input[type='submit'][value='Ingresar']:visible,button:visible").Filter(new() { HasText = "Ingresar" });
            if (await boton.CountAsync() == 0)
                boton = pagina.Locator("input[type='submit']:visible").First;

            if (await boton.CountAsync() == 0)
                return new(false, false, numeroTramite, Mensaje: "No se encontró el botón Ingresar. No se envió el login.");

            // UN SOLO intento. Nunca hay reintento automático de contraseña.
            await boton.First.ClickAsync();

            var estadoLogin = await EsperarResultadoLoginAsync(pagina, diagnostico);
            if (estadoLogin == EstadoLogin.Rechazado)
            {
                return new(false, false, numeroTramite,
                    Mensaje: "El SRI rechazó la autenticación (clave inválida/inactiva o intento fallido). Se abortó sin reintentar. Verifique la clave manualmente antes de volver a ejecutar.");
            }

            if (estadoLogin != EstadoLogin.Correcto)
            {
                return new(false, false, numeroTramite,
                    Mensaje: $"No se pudo confirmar un login correcto. No se reintentó. URL final: {pagina.Url}");
            }

            await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login-correcto");

            if (!await NavegarADocumentosNotificadosAsync(pagina, diagnostico))
            {
                return new(true, false, numeroTramite,
                    Mensaje: "Login correcto, pero no fue posible abrir Trámites y Notificaciones > Notificaciones > Documentos notificados electrónicamente. Revise diagnostico-login.");
            }

            await GuardarDiagnosticoAsync(pagina, diagnostico, "03-documentos-notificados");

            var frame = await ResolverFrameDocumentosAsync(pagina);
            if (frame is null)
            {
                return new(true, false, numeroTramite,
                    Mensaje: "Se abrió Documentos notificados electrónicamente, pero no se encontró la tabla de Consulta de Documentos.");
            }

            var candidatos = await ObtenerProvidenciasCandidatasAsync(frame);
            await GuardarCandidatosAsync(candidatos, diagnostico);

            if (candidatos.Count == 0)
            {
                return new(true, false, numeroTramite,
                    Mensaje: "No se encontraron filas de tipo Providencia en los documentos visibles del contribuyente.");
            }

            foreach (var candidato in candidatos.Take(20))
            {
                var ruta = await IntentarDescargarPdfAsync(
                    contexto,
                    pagina,
                    candidato.Fila,
                    candidato.NumeroDocumento,
                    carpetaDestino,
                    diagnostico);

                if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                    continue;

                var textoPdf = ExtraerTextoPdf(ruta);
                if (!ContieneTramite(textoPdf, numeroTramite))
                    continue;

                return new(true, true, numeroTramite,
                    NumeroProvidencia: candidato.NumeroDocumento,
                    RutaPdf: ruta,
                    FechaNotificacion: candidato.Fecha,
                    Mensaje: "Providencia localizada: el PDF contiene el número de trámite indicado.");
            }

            return new(true, false, numeroTramite,
                Mensaje: $"Se localizaron {candidatos.Count} providencia(s) candidatas, pero todavía no fue posible correlacionar un PDF con el trámite. Revise diagnostico-login/candidatos.txt.");
        }
        catch (PlaywrightException ex)
        {
            try { await GuardarDiagnosticoAsync(pagina, diagnostico, "error-playwright"); } catch { }
            return new(false, false, numeroTramite, Mensaje: $"Error de navegación SRI: {ex.Message}");
        }
        catch (Exception ex)
        {
            return new(false, false, numeroTramite, Mensaje: $"Error buscando providencia: {ex.Message}");
        }
    }

    private static async Task EsperarFormularioLoginAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < limite)
        {
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
                return;
            await Task.Delay(300);
        }
    }

    private static async Task<EstadoLogin> EsperarResultadoLoginAsync(IPage pagina, string diagnostico)
    {
        var limite = DateTime.UtcNow.AddSeconds(18);

        while (DateTime.UtcNow < limite)
        {
            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());

            if (EsMensajeLoginRechazado(body))
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login-rechazado");
                return EstadoLogin.Rechazado;
            }

            var sigueEnAuth = pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
                              pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);
            var passwordVisible = await pagina.Locator("input[type='password']:visible").CountAsync() > 0;

            if (!sigueEnAuth && !passwordVisible &&
                (pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase) ||
                 body.Contains("CAMBIO DE CLAVE") ||
                 body.Contains("TRAMITES Y NOTIFICACIONES")))
            {
                return EstadoLogin.Correcto;
            }

            await Task.Delay(300);
        }

        var bodyFinal = Normalizar(await pagina.Locator("body").InnerTextAsync());
        if (EsMensajeLoginRechazado(bodyFinal))
            return EstadoLogin.Rechazado;

        return EstadoLogin.Indeterminado;
    }

    private static bool EsMensajeLoginRechazado(string body)
    {
        return body.Contains("CLAVE INVALIDA") ||
               body.Contains("CLAVE INACTIVA") ||
               body.Contains("INTENTO FALLIDO") ||
               body.Contains("CLAVE INCORRECTA") ||
               body.Contains("DATOS INCORRECTOS") ||
               body.Contains("USUARIO O CLAVE") ||
               body.Contains("CREDENCIALES INVALIDAS");
    }

    private static async Task<bool> NavegarADocumentosNotificadosAsync(IPage pagina, string diagnostico)
    {
        // Según el portal actual, el sidebar se abre desde el botón superior izquierdo.
        await AbrirMenuLateralAsync(pagina);
        await Task.Delay(350);

        // La forma más estable es usar el buscador de servicios del propio sidebar.
        var buscador = pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").First;
        if (await buscador.CountAsync() > 0)
        {
            await buscador.FillAsync("Documentos notificados electrónicamente");
            await Task.Delay(500);

            if (await ClickTextoVisibleAsync(pagina, "Documentos notificados electrónicamente", exacto: false))
                return await EsperarPaginaDocumentosAsync(pagina);

            await buscador.FillAsync(string.Empty);
        }

        // Fallback: recorrido exacto observado en el portal.
        if (!await ClickTextoVisibleAsync(pagina, "Trámites y Notificaciones", exacto: false))
        {
            await GuardarDiagnosticoAsync(pagina, diagnostico, "menu-tramites-no-encontrado");
            return false;
        }

        await Task.Delay(350);

        if (!await ClickTextoVisibleAsync(pagina, "Notificaciones", exacto: true))
        {
            await GuardarDiagnosticoAsync(pagina, diagnostico, "submenu-notificaciones-no-encontrado");
            return false;
        }

        await Task.Delay(350);

        if (!await ClickTextoVisibleAsync(pagina, "Documentos notificados electrónicamente", exacto: false))
        {
            await GuardarDiagnosticoAsync(pagina, diagnostico, "documentos-notificados-no-encontrado");
            return false;
        }

        return await EsperarPaginaDocumentosAsync(pagina);
    }

    private static async Task AbrirMenuLateralAsync(IPage pagina)
    {
        if (await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync() > 0)
            return;

        var selectores = new[]
        {
            "button[aria-label*='menu' i]:visible",
            "button[title*='menu' i]:visible",
            "[class*='navbar-toggle']:visible",
            "[class*='menu-toggle']:visible",
            "[class*='sidebar-toggle']:visible",
            ".fa-bars:visible"
        };

        foreach (var selector in selectores)
        {
            var control = pagina.Locator(selector).First;
            if (await control.CountAsync() == 0) continue;
            try
            {
                await control.ClickAsync(new LocatorClickOptions { Timeout = 2500 });
                await Task.Delay(250);
                if (await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync() > 0)
                    return;
            }
            catch { }
        }

        // Fallback geométrico: el botón hamburguesa actual está en la esquina superior izquierda.
        var controles = pagina.Locator("button:visible,a:visible");
        var total = Math.Min(await controles.CountAsync(), 80);
        for (var i = 0; i < total; i++)
        {
            var c = controles.Nth(i);
            try
            {
                var box = await c.BoundingBoxAsync();
                if (box is null || box.X > 70 || box.Y > 180 || box.Width > 90 || box.Height > 90)
                    continue;

                await c.ClickAsync(new LocatorClickOptions { Timeout = 2000 });
                await Task.Delay(250);
                if (await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync() > 0)
                    return;
            }
            catch { }
        }
    }

    private static async Task<bool> ClickTextoVisibleAsync(IPage pagina, string texto, bool exacto)
    {
        foreach (var frame in pagina.Frames)
        {
            var candidatos = frame.GetByText(texto, new() { Exact = exacto });
            var total = Math.Min(await candidatos.CountAsync(), 20);
            for (var i = 0; i < total; i++)
            {
                var c = candidatos.Nth(i);
                try
                {
                    if (!await c.IsVisibleAsync()) continue;
                    await c.ScrollIntoViewIfNeededAsync();
                    await c.ClickAsync(new LocatorClickOptions { Timeout = 3000 });
                    return true;
                }
                catch { }
            }
        }

        return false;
    }

    private static async Task<bool> EsperarPaginaDocumentosAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < limite)
        {
            try
            {
                if (pagina.Url.Contains("gestion-documentos-internet", StringComparison.OrdinalIgnoreCase))
                    return true;

                foreach (var frame in pagina.Frames)
                {
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(new LocatorInnerTextOptions { Timeout = 1500 }));
                    if (body.Contains("CONSULTA DE DOCUMENTOS") && body.Contains("VISTA PREVIA DEL DOCUMENTO"))
                        return true;
                }
            }
            catch { }

            await Task.Delay(350);
        }

        return false;
    }

    private static async Task<IFrame?> ResolverFrameDocumentosAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(new LocatorInnerTextOptions { Timeout = 1500 }));
                    if (body.Contains("CONSULTA DE DOCUMENTOS") &&
                        body.Contains("NUMERO DE DOCUMENTO") &&
                        await frame.Locator("table").CountAsync() > 0)
                        return frame;
                }
                catch { }
            }

            await Task.Delay(300);
        }

        return null;
    }

    private sealed record CandidatoProvidencia(ILocator Fila, string NumeroDocumento, DateTime? Fecha, string Texto);

    private static async Task<List<CandidatoProvidencia>> ObtenerProvidenciasCandidatasAsync(IFrame frame)
    {
        var resultado = new List<CandidatoProvidencia>();
        var filas = frame.Locator("table tbody tr");
        var total = await filas.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var fila = filas.Nth(i);
            var texto = (await fila.InnerTextAsync()).Trim();
            var normal = Normalizar(texto);

            if (!normal.Contains("PROVIDENCIA"))
                continue;

            var numero = await ExtraerNumeroDocumentoAsync(fila);
            if (string.IsNullOrWhiteSpace(numero))
                continue;

            var fecha = ExtraerFecha(texto);
            resultado.Add(new(fila, numero, fecha, texto));
        }

        return resultado
            .OrderByDescending(x => x.Fecha ?? DateTime.MinValue)
            .ToList();
    }

    private static async Task<string> ExtraerNumeroDocumentoAsync(ILocator fila)
    {
        var celdas = fila.Locator("td");
        var total = await celdas.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var valor = Regex.Replace((await celdas.Nth(i).InnerTextAsync()).Trim(), @"\s+", string.Empty).ToUpperInvariant();
            if (Regex.IsMatch(valor, @"^\d{8,}[A-Z]{2,}\d+$"))
                return valor;
        }

        return string.Empty;
    }

    private static async Task<string?> IntentarDescargarPdfAsync(
        IBrowserContext contexto,
        IPage pagina,
        ILocator fila,
        string numeroDocumento,
        string carpetaDestino,
        string diagnostico)
    {
        var nombre = SanitizarNombre(numeroDocumento);
        var ruta = Path.Combine(carpetaDestino, $"{nombre}.pdf");
        if (File.Exists(ruta) && new FileInfo(ruta).Length > 100)
            return ruta;

        var controles = fila.Locator("a,button,input,img");
        var total = await controles.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = await DescriptorControlAsync(control);
            if (!descriptor.Contains("PDF") && !descriptor.Contains("VISTA") && !descriptor.Contains("ADOBE"))
                continue;

            ILocator clic = control;
            try
            {
                if ((await control.EvaluateAsync<string>("el => el.tagName")) == "IMG")
                {
                    var padre = control.Locator("xpath=ancestor::a[1]");
                    if (await padre.CountAsync() > 0)
                        clic = padre.First;
                }
            }
            catch { }

            var paginasAntes = contexto.Pages.Count;
            try
            {
                var descarga = await pagina.RunAndWaitForDownloadAsync(
                    async () => await clic.ClickAsync(),
                    new PageRunAndWaitForDownloadOptions { Timeout = 5000 });

                await descarga.SaveAsAsync(ruta);
                if (File.Exists(ruta) && new FileInfo(ruta).Length > 100)
                    return ruta;
            }
            catch (TimeoutException)
            {
                // Puede abrir un visor/pestaña en vez de emitir una descarga directa.
            }
            catch { }

            if (contexto.Pages.Count > paginasAntes)
            {
                var nueva = contexto.Pages[^1];
                try
                {
                    await nueva.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new() { Timeout = 5000 });
                    var url = nueva.Url;
                    if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        var response = await nueva.APIRequest.GetAsync(url);
                        var bytes = await response.BodyAsync();
                        if (EsPdf(bytes))
                        {
                            await File.WriteAllBytesAsync(ruta, bytes);
                            return ruta;
                        }
                    }
                }
                catch { }
            }
        }

        await File.AppendAllTextAsync(
            Path.Combine(diagnostico, "pdf-no-descargados.txt"),
            $"{DateTime.Now:O} | {numeroDocumento}{Environment.NewLine}");
        return null;
    }

    private static async Task<string> DescriptorControlAsync(ILocator control)
    {
        var partes = new List<string>();
        foreach (var atributo in new[] { "title", "alt", "aria-label", "src", "href", "onclick" })
        {
            try
            {
                var valor = await control.GetAttributeAsync(atributo);
                if (!string.IsNullOrWhiteSpace(valor)) partes.Add(valor);
            }
            catch { }
        }

        try
        {
            var texto = await control.InnerTextAsync();
            if (!string.IsNullOrWhiteSpace(texto)) partes.Add(texto);
        }
        catch { }

        return Normalizar(string.Join(" ", partes));
    }

    private static bool EsPdf(byte[] bytes) =>
        bytes.Length > 4 && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' && bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    private static string ExtraerTextoPdf(string ruta)
    {
        var sb = new StringBuilder();
        try
        {
            using var pdf = PdfDocument.Open(ruta);
            foreach (var pagina in pdf.GetPages())
            {
                sb.AppendLine(pagina.Text);
                if (sb.Length > 250_000) break;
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
        var texto = SoloAlfanumerico(textoPdf);
        var tramite = SoloAlfanumerico(numeroTramite);
        return tramite.Length > 0 && texto.Contains(tramite, StringComparison.OrdinalIgnoreCase);
    }

    private static DateTime? ExtraerFecha(string texto)
    {
        var match = Regex.Match(texto, @"\b\d{1,2}/\d{1,2}/\d{4}\b");
        if (!match.Success) return null;

        return DateTime.TryParseExact(match.Value, new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            ? fecha
            : null;
    }

    private static async Task GuardarCandidatosAsync(IEnumerable<CandidatoProvidencia> candidatos, string diagnostico)
    {
        var sb = new StringBuilder();
        foreach (var c in candidatos)
            sb.AppendLine($"{c.Fecha:dd/MM/yyyy} | {c.NumeroDocumento} | {c.Texto.Replace(Environment.NewLine, " | ")}");

        await File.WriteAllTextAsync(Path.Combine(diagnostico, "candidatos.txt"), sb.ToString());
    }

    private static string SanitizarNombre(string valor) =>
        string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private static string SoloAlfanumerico(string valor) =>
        new(valor.Where(char.IsLetterOrDigit).ToArray());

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
