using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Flujo autenticado de prueba con un solo intento de login.
/// Después de autenticar navega directamente al módulo de documentos notificados
/// conservando el mismo BrowserContext/cookies. No reintenta credenciales.
/// </summary>
public sealed class SriNotificacionesDirectoService : IAsyncDisposable
{
    private readonly string _loginUrl;
    private readonly string _documentosUrl;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    private enum EstadoLogin { Correcto, Rechazado, Indeterminado }

    public SriNotificacionesDirectoService(
        string loginUrl,
        string documentosUrl,
        int timeoutSegundos,
        bool headless)
    {
        _loginUrl = loginUrl;
        _documentosUrl = documentosUrl;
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
            throw new InvalidOperationException("SriNotificacionesDirectoService no fue inicializado.");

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

            if (!await EsperarFormularioLoginAsync(pagina))
                return new(false, false, numeroTramite, Mensaje: $"No apareció el formulario de login. URL: {pagina.Url}");

            await GuardarDiagnosticoAsync(pagina, diagnostico, "01-login");

            var textos = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
            var claveInput = pagina.Locator("input[type='password']:visible").First;

            if (await textos.CountAsync() == 0 || await claveInput.CountAsync() == 0)
                return new(false, false, numeroTramite, Mensaje: "No se identificaron los campos de autenticación. No se envió el login.");

            await textos.First.FillAsync(usuario);

            var ciAdicional = Environment.GetEnvironmentVariable("SRI_CI_ADICIONAL_PRUEBA")?.Trim();
            if (!string.IsNullOrWhiteSpace(ciAdicional) && await textos.CountAsync() >= 2)
                await textos.Nth(1).FillAsync(ciAdicional);

            await claveInput.FillAsync(clave);

            if (!string.Equals((await textos.First.InputValueAsync()).Trim(), usuario, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(await claveInput.InputValueAsync()))
            {
                return new(false, false, numeroTramite,
                    Mensaje: "Los campos no conservaron los valores. No se envió el login.");
            }

            var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible").First;
            if (await ingresar.CountAsync() == 0)
                ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;

            if (await ingresar.CountAsync() == 0)
                return new(false, false, numeroTramite, Mensaje: "No se encontró el botón Ingresar. No se envió el login.");

            // Exactamente un intento por ejecución.
            await ingresar.ClickAsync();

            var estado = await EsperarResultadoLoginAsync(pagina, diagnostico);
            if (estado == EstadoLogin.Rechazado)
            {
                return new(false, false, numeroTramite,
                    Mensaje: "El SRI rechazó la autenticación. Se abortó sin reintentar la clave.");
            }

            if (estado != EstadoLogin.Correcto)
            {
                return new(false, false, numeroTramite,
                    Mensaje: $"No se pudo confirmar el login. No hubo reintento. URL: {pagina.Url}");
            }

            await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login-correcto");
            await GuardarCookiesDiagnosticoAsync(contexto, diagnostico);

            // Ya autenticado, vamos directamente al módulo que el usuario mostró manualmente.
            // Se usa el mismo BrowserContext, por tanto se conservan las cookies/sesión.
            await pagina.GotoAsync(_documentosUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });

            await Task.Delay(900);
            await GuardarDiagnosticoAsync(pagina, diagnostico, "03-directo-documentos");

            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            var volvioLogin = pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
                              pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase) ||
                              await pagina.Locator("input[type='password']:visible").CountAsync() > 0;

            if (volvioLogin)
            {
                return new(true, false, numeroTramite,
                    Mensaje: "El login fue correcto, pero al abrir directamente el módulo de documentos el SRI redirigió otra vez al login. No se reenviaron credenciales.");
            }

            if (!body.Contains("CONSULTA DE DOCUMENTOS") || !body.Contains("VISTA PREVIA DEL DOCUMENTO"))
            {
                return new(true, false, numeroTramite,
                    Mensaje: $"La sesión se conservó, pero el módulo abierto no mostró Consulta de Documentos. URL: {pagina.Url}. Revise 03-directo-documentos.png.");
            }

            var candidatos = await ObtenerProvidenciasCandidatasAsync(pagina);
            await GuardarCandidatosAsync(candidatos, diagnostico);

            if (candidatos.Count == 0)
                return new(true, false, numeroTramite, Mensaje: "Se abrió Consulta de Documentos, pero no se detectaron filas de providencia.");

            foreach (var candidato in candidatos.Take(20))
            {
                var ruta = await DescargarVistaPreviaPdfAsync(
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
                    Mensaje: "Providencia localizada y correlacionada por el número de trámite dentro del PDF.");
            }

            return new(true, false, numeroTramite,
                Mensaje: $"El módulo abrió correctamente y se detectaron {candidatos.Count} providencia(s), pero todavía no se logró correlacionar el PDF con el trámite. Revise candidatos.txt.");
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

    private static async Task<bool> EsperarFormularioLoginAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < limite)
        {
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
                return true;
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<EstadoLogin> EsperarResultadoLoginAsync(IPage pagina, string diagnostico)
    {
        var limite = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < limite)
        {
            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            if (EsLoginRechazado(body))
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login-rechazado");
                return EstadoLogin.Rechazado;
            }

            var auth = pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
                       pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);
            var password = await pagina.Locator("input[type='password']:visible").CountAsync() > 0;

            if (!auth && !password && pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase))
                return EstadoLogin.Correcto;

            await Task.Delay(300);
        }

        var final = Normalizar(await pagina.Locator("body").InnerTextAsync());
        return EsLoginRechazado(final) ? EstadoLogin.Rechazado : EstadoLogin.Indeterminado;
    }

    private static bool EsLoginRechazado(string body) =>
        body.Contains("CLAVE INVALIDA") ||
        body.Contains("CLAVE INACTIVA") ||
        body.Contains("INTENTO FALLIDO") ||
        body.Contains("CLAVE INCORRECTA") ||
        body.Contains("DATOS INCORRECTOS") ||
        body.Contains("CREDENCIALES INVALIDAS") ||
        body.Contains("USUARIO O CLAVE");

    private sealed record Candidato(ILocator Fila, string NumeroDocumento, DateTime? Fecha, string Texto);

    private static async Task<List<Candidato>> ObtenerProvidenciasCandidatasAsync(IPage pagina)
    {
        var resultado = new List<Candidato>();
        var filas = pagina.Locator("table tbody tr");
        var total = await filas.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var fila = filas.Nth(i);
            var texto = (await fila.InnerTextAsync()).Trim();
            if (!Normalizar(texto).Contains("PROVIDENCIA"))
                continue;

            var numero = await ExtraerNumeroDocumentoAsync(fila);
            if (string.IsNullOrWhiteSpace(numero))
                continue;

            resultado.Add(new(fila, numero, ExtraerFecha(texto), texto));
        }

        return resultado.OrderByDescending(x => x.Fecha ?? DateTime.MinValue).ToList();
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

    private static async Task<string?> DescargarVistaPreviaPdfAsync(
        IBrowserContext contexto,
        IPage pagina,
        ILocator fila,
        string numeroDocumento,
        string carpetaDestino,
        string diagnostico)
    {
        var ruta = Path.Combine(carpetaDestino, $"{SanitizarNombre(numeroDocumento)}.pdf");
        if (File.Exists(ruta) && new FileInfo(ruta).Length > 100)
            return ruta;

        var controles = fila.Locator("a,button,input,img");
        var total = await controles.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = await DescriptorAsync(control);
            if (!descriptor.Contains("PDF") && !descriptor.Contains("ADOBE") && !descriptor.Contains("VISTA"))
                continue;

            ILocator clic = control;
            try
            {
                var tag = await control.EvaluateAsync<string>("el => el.tagName");
                if (tag == "IMG")
                {
                    var padre = control.Locator("xpath=ancestor::a[1]");
                    if (await padre.CountAsync() > 0) clic = padre.First;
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
            catch (TimeoutException) { }
            catch { }

            if (contexto.Pages.Count > paginasAntes)
            {
                var nueva = contexto.Pages[^1];
                try
                {
                    await nueva.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new() { Timeout = 5000 });
                    var response = await contexto.APIRequest.GetAsync(nueva.Url);
                    var bytes = await response.BodyAsync();
                    if (EsPdf(bytes))
                    {
                        await File.WriteAllBytesAsync(ruta, bytes);
                        return ruta;
                    }
                }
                catch { }
            }
        }

        await File.AppendAllTextAsync(Path.Combine(diagnostico, "pdf-no-descargados.txt"),
            $"{DateTime.Now:O} | {numeroDocumento}{Environment.NewLine}");
        return null;
    }

    private static async Task<string> DescriptorAsync(ILocator control)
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
        return Normalizar(string.Join(" ", partes));
    }

    private static string ExtraerTextoPdf(string ruta)
    {
        var sb = new StringBuilder();
        try
        {
            using var pdf = PdfDocument.Open(ruta);
            foreach (var p in pdf.GetPages())
            {
                sb.AppendLine(p.Text);
                if (sb.Length > 250_000) break;
            }
        }
        catch { return string.Empty; }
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
        return DateTime.TryParseExact(match.Value,
            new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;
    }

    private static async Task GuardarCandidatosAsync(IEnumerable<Candidato> candidatos, string diagnostico)
    {
        var sb = new StringBuilder();
        foreach (var c in candidatos)
            sb.AppendLine($"{c.Fecha:dd/MM/yyyy} | {c.NumeroDocumento} | {c.Texto.Replace(Environment.NewLine, " | ")}");
        await File.WriteAllTextAsync(Path.Combine(diagnostico, "candidatos.txt"), sb.ToString());
    }

    private static async Task GuardarCookiesDiagnosticoAsync(IBrowserContext contexto, string diagnostico)
    {
        var cookies = await contexto.CookiesAsync();
        var sb = new StringBuilder();
        foreach (var c in cookies)
            sb.AppendLine($"{c.Domain} | {c.Name} | expires={c.Expires} | secure={c.Secure} | httpOnly={c.HttpOnly}");
        await File.WriteAllTextAsync(Path.Combine(diagnostico, "cookies-sin-valores.txt"), sb.ToString());
    }

    private static bool EsPdf(byte[] bytes) =>
        bytes.Length > 4 && bytes[0] == '%' && bytes[1] == 'P' && bytes[2] == 'D' && bytes[3] == 'F';

    private static string SanitizarNombre(string valor) => string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
    private static string SoloAlfanumerico(string valor) => new(valor.Where(char.IsLetterOrDigit).ToArray());
    private static string Normalizar(string texto) => texto.Trim().ToUpperInvariant()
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
        if (_browser is not null) await _browser.CloseAsync();
        _playwright?.Dispose();
    }
}
