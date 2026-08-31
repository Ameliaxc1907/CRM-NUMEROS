using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Flujo autenticado SRI siguiendo el menú real del portal.
/// Realiza exactamente un intento de login por ejecución y nunca reenvía la clave.
/// </summary>
public sealed class SriNotificacionesMenuService : IAsyncDisposable
{
    private readonly string _loginUrl;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    private enum EstadoLogin { Correcto, Rechazado, Indeterminado }

    public SriNotificacionesMenuService(string loginUrl, int timeoutSegundos, bool headless)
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
            throw new InvalidOperationException("SriNotificacionesMenuService no fue inicializado.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-login");
        Directory.CreateDirectory(diagnostico);

        await using var contexto = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            AcceptDownloads = true,
            ViewportSize = new ViewportSize { Width = 1280, Height = 800 }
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

            var inputsTexto = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
            var inputClave = pagina.Locator("input[type='password']:visible").First;

            if (await inputsTexto.CountAsync() == 0 || await inputClave.CountAsync() == 0)
                return new(false, false, numeroTramite, Mensaje: "No se identificaron los campos del login. No se envió ningún intento.");

            await inputsTexto.First.FillAsync(usuario);

            var ciAdicional = Environment.GetEnvironmentVariable("SRI_CI_ADICIONAL_PRUEBA")?.Trim();
            if (!string.IsNullOrWhiteSpace(ciAdicional) && await inputsTexto.CountAsync() >= 2)
                await inputsTexto.Nth(1).FillAsync(ciAdicional);

            await inputClave.FillAsync(clave);

            if (!string.Equals((await inputsTexto.First.InputValueAsync()).Trim(), usuario, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(await inputClave.InputValueAsync()))
            {
                return new(false, false, numeroTramite, Mensaje: "Los campos no conservaron los valores. No se envió el login.");
            }

            var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible").First;
            if (await ingresar.CountAsync() == 0)
                ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;

            if (await ingresar.CountAsync() == 0)
                return new(false, false, numeroTramite, Mensaje: "No se encontró el botón Ingresar. No se envió el login.");

            // ÚNICO intento de autenticación de toda la ejecución.
            await ingresar.ClickAsync();

            var estado = await EsperarResultadoLoginAsync(pagina, diagnostico);
            if (estado == EstadoLogin.Rechazado)
                return new(false, false, numeroTramite, Mensaje: "El SRI rechazó la autenticación. Se abortó sin reintentar la clave.");

            if (estado != EstadoLogin.Correcto)
                return new(false, false, numeroTramite, Mensaje: $"No se pudo confirmar el login. No se reintentó. URL: {pagina.Url}");

            await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login-correcto");

            var navego = await AbrirDocumentosDesdeMenuAsync(pagina, diagnostico);
            if (!navego)
            {
                return new(true, false, numeroTramite,
                    Mensaje: "Login correcto, pero no se logró abrir Documentos notificados electrónicamente desde el menú real. Revise menu-diagnostico.txt y las capturas.");
            }

            await GuardarDiagnosticoAsync(pagina, diagnostico, "03-documentos-notificados");

            if (EsPantallaLogin(pagina))
                return new(true, false, numeroTramite, Mensaje: "El portal volvió al login al abrir el módulo. No se reenviaron credenciales.");

            if (!await EsperarTablaDocumentosAsync(pagina))
                return new(true, false, numeroTramite, Mensaje: $"Se abrió el módulo, pero no apareció la tabla Consulta de Documentos. URL: {pagina.Url}");

            var candidatos = await ObtenerProvidenciasCandidatasAsync(pagina);
            await GuardarCandidatosAsync(candidatos, diagnostico);

            if (candidatos.Count == 0)
                return new(true, false, numeroTramite, Mensaje: "Se abrió Consulta de Documentos, pero no se detectaron providencias visibles.");

            foreach (var candidato in candidatos.Take(20))
            {
                var ruta = await DescargarPdfCandidatoAsync(contexto, pagina, candidato.Fila, candidato.NumeroDocumento, carpetaDestino, diagnostico);
                if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                    continue;

                var texto = ExtraerTextoPdf(ruta);
                if (!ContieneTramite(texto, numeroTramite))
                    continue;

                return new(true, true, numeroTramite,
                    NumeroProvidencia: candidato.NumeroDocumento,
                    RutaPdf: ruta,
                    FechaNotificacion: candidato.Fecha,
                    Mensaje: "Providencia localizada y correlacionada con el número de trámite dentro del PDF.");
            }

            return new(true, false, numeroTramite,
                Mensaje: $"Se encontraron {candidatos.Count} providencia(s), pero no se logró correlacionar el PDF con el trámite. Revise candidatos.txt.");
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

    private static async Task<bool> AbrirDocumentosDesdeMenuAsync(IPage pagina, string diagnostico)
    {
        // 1) Abrir sidebar. Si ya está abierto, el buscador ya será visible.
        if (await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync() == 0)
        {
            var posibles = new[]
            {
                "button[aria-label*='menu' i]:visible",
                "button[title*='menu' i]:visible",
                "[class*='navbar-toggle']:visible",
                "[class*='menu-toggle']:visible",
                "[class*='sidebar-toggle']:visible",
                ".fa-bars:visible",
                ".glyphicon-menu-hamburger:visible"
            };

            foreach (var selector in posibles)
            {
                var loc = pagina.Locator(selector).First;
                if (await loc.CountAsync() == 0) continue;
                try
                {
                    await loc.ClickAsync(new LocatorClickOptions { Timeout = 2000 });
                    await Task.Delay(300);
                    if (await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync() > 0)
                        break;
                }
                catch { }
            }
        }

        // Fallback exacto para el layout actual: hamburguesa arriba a la izquierda.
        if (await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync() == 0)
        {
            try
            {
                await pagina.Mouse.ClickAsync(26, 30);
                await Task.Delay(500);
            }
            catch { }
        }

        var buscador = pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").First;
        if (await buscador.CountAsync() > 0)
        {
            await buscador.FillAsync("Documentos notificados electrónicamente");
            await Task.Delay(700);

            if (await ClickResultadoDocumentosAsync(pagina))
            {
                if (await EsperarModuloDocumentosAsync(pagina))
                    return true;
            }

            // Segundo intento solo de navegación, nunca de login.
            await buscador.FillAsync("Documentos notificados");
            await Task.Delay(500);
            if (await ClickResultadoDocumentosAsync(pagina) && await EsperarModuloDocumentosAsync(pagina))
                return true;

            await buscador.FillAsync(string.Empty);
        }

        // Fallback siguiendo exactamente la jerarquía mostrada por el usuario.
        if (await ClickVisibleAsync(pagina, "Trámites y Notificaciones", false))
        {
            await Task.Delay(350);
            if (await ClickVisibleAsync(pagina, "Notificaciones", true))
            {
                await Task.Delay(350);
                if (await ClickVisibleAsync(pagina, "Documentos notificados electrónicamente", false) &&
                    await EsperarModuloDocumentosAsync(pagina))
                    return true;
            }
        }

        await GuardarDiagnosticoAsync(pagina, diagnostico, "menu-fallo");
        await GuardarMenuDiagnosticoAsync(pagina, diagnostico);
        return false;
    }

    private static async Task<bool> ClickResultadoDocumentosAsync(IPage pagina)
    {
        var textos = new[]
        {
            "Documentos notificados electrónicamente",
            "Documentos notificados electronicamente"
        };

        foreach (var texto in textos)
        {
            var candidatos = pagina.GetByText(texto, new() { Exact = false });
            var total = Math.Min(await candidatos.CountAsync(), 20);
            for (var i = 0; i < total; i++)
            {
                var c = candidatos.Nth(i);
                try
                {
                    if (!await c.IsVisibleAsync()) continue;
                    await c.ScrollIntoViewIfNeededAsync();
                    await c.ClickAsync(new LocatorClickOptions { Timeout = 3500 });
                    return true;
                }
                catch { }
            }
        }

        return false;
    }

    private static async Task<bool> ClickVisibleAsync(IPage pagina, string texto, bool exacto)
    {
        var candidatos = pagina.GetByText(texto, new() { Exact = exacto });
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
        return false;
    }

    private static async Task<bool> EsperarModuloDocumentosAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(18);
        while (DateTime.UtcNow < limite)
        {
            if (EsPantallaLogin(pagina))
                return false;

            if (pagina.Url.Contains("gestion-documentos-internet", StringComparison.OrdinalIgnoreCase))
            {
                var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
                if (body.Contains("CONSULTA DE DOCUMENTOS") || body.Contains("VISTA PREVIA DEL DOCUMENTO"))
                    return true;
            }

            var contenido = Normalizar(await pagina.Locator("body").InnerTextAsync());
            if (contenido.Contains("CONSULTA DE DOCUMENTOS") && contenido.Contains("VISTA PREVIA DEL DOCUMENTO"))
                return true;

            await Task.Delay(350);
        }
        return false;
    }

    private static async Task<bool> EsperarTablaDocumentosAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            if (body.Contains("NUMERO DE DOCUMENTO") &&
                body.Contains("VISTA PREVIA DEL DOCUMENTO") &&
                await pagina.Locator("table").CountAsync() > 0)
                return true;
            await Task.Delay(300);
        }
        return false;
    }

    private static bool EsPantallaLogin(IPage pagina) =>
        pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
        pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);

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

            var enAuth = EsPantallaLogin(pagina);
            var password = await pagina.Locator("input[type='password']:visible").CountAsync() > 0;
            if (!enAuth && !password && pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase))
                return EstadoLogin.Correcto;

            await Task.Delay(300);
        }

        var final = Normalizar(await pagina.Locator("body").InnerTextAsync());
        return EsLoginRechazado(final) ? EstadoLogin.Rechazado : EstadoLogin.Indeterminado;
    }

    private static bool EsLoginRechazado(string body) =>
        body.Contains("CLAVE INVALIDA") || body.Contains("CLAVE INACTIVA") ||
        body.Contains("INTENTO FALLIDO") || body.Contains("CLAVE INCORRECTA") ||
        body.Contains("DATOS INCORRECTOS") || body.Contains("CREDENCIALES INVALIDAS") ||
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
            if (!Normalizar(texto).Contains("PROVIDENCIA")) continue;

            var numero = await ExtraerNumeroDocumentoAsync(fila);
            if (string.IsNullOrWhiteSpace(numero)) continue;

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
            if (Regex.IsMatch(valor, @"^\d{8,}[A-Z]{2,}\d+$")) return valor;
        }
        return string.Empty;
    }

    private static async Task<string?> DescargarPdfCandidatoAsync(
        IBrowserContext contexto,
        IPage pagina,
        ILocator fila,
        string numeroDocumento,
        string carpetaDestino,
        string diagnostico)
    {
        var ruta = Path.Combine(carpetaDestino, $"{SanitizarNombre(numeroDocumento)}.pdf");
        if (File.Exists(ruta) && new FileInfo(ruta).Length > 100) return ruta;

        var controles = fila.Locator("a,button,input,img");
        var total = await controles.CountAsync();
        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = await DescriptorAsync(control);
            if (!descriptor.Contains("PDF") && !descriptor.Contains("ADOBE") && !descriptor.Contains("VISTA")) continue;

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

            try
            {
                var descarga = await pagina.RunAndWaitForDownloadAsync(
                    async () => await clic.ClickAsync(),
                    new PageRunAndWaitForDownloadOptions { Timeout = 5000 });
                await descarga.SaveAsAsync(ruta);
                if (File.Exists(ruta) && new FileInfo(ruta).Length > 100) return ruta;
            }
            catch (TimeoutException) { }
            catch { }
        }

        await File.AppendAllTextAsync(Path.Combine(diagnostico, "pdf-no-descargados.txt"),
            $"{DateTime.Now:O} | {numeroDocumento}{Environment.NewLine}");
        return null;
    }

    private static async Task<string> DescriptorAsync(ILocator control)
    {
        var partes = new List<string>();
        foreach (var atr in new[] { "title", "alt", "aria-label", "src", "href", "onclick" })
        {
            try
            {
                var v = await control.GetAttributeAsync(atr);
                if (!string.IsNullOrWhiteSpace(v)) partes.Add(v);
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
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : null;
    }

    private static async Task GuardarCandidatosAsync(IEnumerable<Candidato> candidatos, string diagnostico)
    {
        var sb = new StringBuilder();
        foreach (var c in candidatos)
            sb.AppendLine($"{c.Fecha:dd/MM/yyyy} | {c.NumeroDocumento} | {c.Texto.Replace(Environment.NewLine, " | ")}");
        await File.WriteAllTextAsync(Path.Combine(diagnostico, "candidatos.txt"), sb.ToString());
    }

    private static async Task GuardarMenuDiagnosticoAsync(IPage pagina, string diagnostico)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"URL={pagina.Url}");
        sb.AppendLine($"BUSCADOR_VISIBLE={await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync()}");
        sb.AppendLine("TEXTOS VISIBLES:");
        var body = await pagina.Locator("body").InnerTextAsync();
        sb.AppendLine(body.Length > 12000 ? body[..12000] : body);
        await File.WriteAllTextAsync(Path.Combine(diagnostico, "menu-diagnostico.txt"), sb.ToString());
    }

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
