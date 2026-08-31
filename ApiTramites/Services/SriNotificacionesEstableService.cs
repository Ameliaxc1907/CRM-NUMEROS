using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Flujo autenticado SRI que espera a que el callback OpenID y el perfil estén
/// realmente estabilizados antes de tocar el menú. Hace exactamente un intento
/// de login por ejecución y nunca reenvía automáticamente la contraseña.
/// </summary>
public sealed class SriNotificacionesEstableService : IAsyncDisposable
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

    public SriNotificacionesEstableService(string loginUrl, int timeoutSegundos, bool headless)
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
            throw new InvalidOperationException("SriNotificacionesEstableService no fue inicializado.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-login");
        Directory.CreateDirectory(diagnostico);

        await using var contexto = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            AcceptDownloads = true,
            ViewportSize = new ViewportSize { Width = 1366, Height = 850 }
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
            {
                return new(false, false, numeroTramite,
                    Mensaje: $"No apareció el formulario de autenticación. URL: {pagina.Url}");
            }

            await GuardarDiagnosticoAsync(pagina, diagnostico, "01-login");

            var inputsTexto = pagina.Locator(
                "input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
            var inputClave = pagina.Locator("input[type='password']:visible").First;

            if (await inputsTexto.CountAsync() == 0 || await inputClave.CountAsync() == 0)
            {
                return new(false, false, numeroTramite,
                    Mensaje: "No se identificaron los campos de usuario/clave. No se envió ningún intento de login.");
            }

            var inputUsuario = inputsTexto.First;
            await inputUsuario.FillAsync(usuario);

            // Para cuentas que realmente requieren C.I. adicional, se puede definir localmente:
            // set SRI_CI_ADICIONAL_PRUEBA=XXXXXXXXXX
            var ciAdicional = Environment.GetEnvironmentVariable("SRI_CI_ADICIONAL_PRUEBA")?.Trim();
            if (!string.IsNullOrWhiteSpace(ciAdicional) && await inputsTexto.CountAsync() >= 2)
                await inputsTexto.Nth(1).FillAsync(ciAdicional);

            await inputClave.FillAsync(clave);

            if (!string.Equals((await inputUsuario.InputValueAsync()).Trim(), usuario, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(await inputClave.InputValueAsync()))
            {
                return new(false, false, numeroTramite,
                    Mensaje: "El formulario no conservó los valores escritos. No se envió el login.");
            }

            var botonIngresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible").First;
            if (await botonIngresar.CountAsync() == 0)
                botonIngresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;

            if (await botonIngresar.CountAsync() == 0)
            {
                return new(false, false, numeroTramite,
                    Mensaje: "No se encontró el botón Ingresar. No se envió el login.");
            }

            // ÚNICO intento de contraseña durante esta ejecución.
            await botonIngresar.ClickAsync();

            Console.WriteLine("[SRI] Esperando que finalice la autenticación OpenID...");
            var estadoLogin = await EsperarPerfilEstableAsync(pagina, diagnostico);

            if (estadoLogin == EstadoLogin.Rechazado)
            {
                return new(false, false, numeroTramite,
                    Mensaje: "El SRI rechazó la autenticación. Se abortó inmediatamente y no se reintentó la clave.");
            }

            if (estadoLogin != EstadoLogin.Correcto)
            {
                return new(false, false, numeroTramite,
                    Mensaje: $"No se pudo confirmar que el perfil autenticado quedara estable. No se reintentó el login. URL final: {pagina.Url}");
            }

            Console.WriteLine("[SRI] Perfil autenticado y estable.");
            await GuardarDiagnosticoAsync(pagina, diagnostico, "02-perfil-estable");

            // Damos tiempo extra al frontend para terminar de registrar token/estado local.
            try
            {
                await pagina.WaitForLoadStateAsync(LoadState.NetworkIdle,
                    new PageWaitForLoadStateOptions { Timeout = 5000 });
            }
            catch { }

            await Task.Delay(1800);

            if (!await SiguePerfilAutenticadoAsync(pagina))
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "02-perfil-perdido");
                return new(false, false, numeroTramite,
                    Mensaje: "El SRI volvió al login antes de iniciar la navegación. No se reenviaron credenciales.");
            }

            Console.WriteLine("[SRI] Abriendo Documentos notificados electrónicamente desde el portal...");
            var paginaDocumentos = await AbrirDocumentosDesdePortalAsync(contexto, pagina, diagnostico);
            if (paginaDocumentos is null)
            {
                return new(true, false, numeroTramite,
                    Mensaje: "Login estable, pero no se logró abrir Documentos notificados electrónicamente desde el portal. Revise menu-diagnostico.txt y las capturas.");
            }

            pagina = paginaDocumentos;
            pagina.SetDefaultTimeout(_timeoutMs);
            await GuardarDiagnosticoAsync(pagina, diagnostico, "03-documentos-notificados");

            if (EsPantallaLogin(pagina))
            {
                return new(true, false, numeroTramite,
                    Mensaje: "El SRI redirigió al login al abrir Documentos notificados. No se reenviaron credenciales.");
            }

            var frameDocumentos = await ResolverFrameDocumentosAsync(pagina);
            if (frameDocumentos is null)
            {
                return new(true, false, numeroTramite,
                    Mensaje: $"Se navegó al módulo, pero no apareció la tabla Consulta de Documentos. URL: {pagina.Url}");
            }

            Console.WriteLine("[SRI] Consulta de Documentos abierta correctamente.");
            var candidatos = await ObtenerProvidenciasCandidatasAsync(frameDocumentos);
            await GuardarCandidatosAsync(candidatos, diagnostico);
            Console.WriteLine($"[SRI] Providencias candidatas visibles: {candidatos.Count}.");

            if (candidatos.Count == 0)
            {
                return new(true, false, numeroTramite,
                    Mensaje: "Se abrió Consulta de Documentos, pero no se detectaron filas de providencia visibles.");
            }

            foreach (var candidato in candidatos.Take(20))
            {
                Console.WriteLine($"[SRI] Revisando providencia {candidato.NumeroDocumento}...");

                var rutaPdf = await DescargarPdfCandidatoAsync(
                    contexto,
                    pagina,
                    candidato.Fila,
                    candidato.NumeroDocumento,
                    carpetaDestino,
                    diagnostico);

                if (string.IsNullOrWhiteSpace(rutaPdf) || !File.Exists(rutaPdf))
                    continue;

                var textoPdf = ExtraerTextoPdf(rutaPdf);
                if (!ContieneTramite(textoPdf, numeroTramite))
                    continue;

                return new(true, true, numeroTramite,
                    NumeroProvidencia: candidato.NumeroDocumento,
                    RutaPdf: rutaPdf,
                    FechaNotificacion: candidato.Fecha,
                    Mensaje: "Providencia localizada y correlacionada con el número de trámite dentro del PDF.");
            }

            return new(true, false, numeroTramite,
                Mensaje: $"Se encontraron {candidatos.Count} providencia(s), pero ninguna de las descargadas pudo correlacionarse con el trámite indicado. Revise candidatos.txt.");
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

    private static async Task<EstadoLogin> EsperarPerfilEstableAsync(IPage pagina, string diagnostico)
    {
        var limite = DateTime.UtcNow.AddSeconds(35);
        DateTime? estableDesde = null;

        while (DateTime.UtcNow < limite)
        {
            string body;
            try
            {
                body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            }
            catch
            {
                await Task.Delay(300);
                continue;
            }

            if (EsLoginRechazado(body))
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login-rechazado");
                return EstadoLogin.Rechazado;
            }

            var enAuth = EsPantallaLogin(pagina);
            var passwordVisible = await pagina.Locator("input[type='password']:visible").CountAsync() > 0;
            var enPerfil = pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase) &&
                           pagina.Url.Contains("/contribuyente/perfil", StringComparison.OrdinalIgnoreCase);

            var contenidoPerfil = body.Contains("CAMBIO DE CLAVE") ||
                                  body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") ||
                                  body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES");

            if (!enAuth && !passwordVisible && enPerfil && contenidoPerfil)
            {
                estableDesde ??= DateTime.UtcNow;

                // Requerimos varios segundos continuos en el perfil real. Esto evita
                // tomar como login correcto el redirect_uri transitorio del callback OpenID.
                if (DateTime.UtcNow - estableDesde.Value >= TimeSpan.FromSeconds(4))
                    return EstadoLogin.Correcto;
            }
            else
            {
                estableDesde = null;
            }

            await Task.Delay(350);
        }

        var bodyFinal = Normalizar(await pagina.Locator("body").InnerTextAsync());
        if (EsLoginRechazado(bodyFinal))
            return EstadoLogin.Rechazado;

        await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login-indeterminado");
        return EstadoLogin.Indeterminado;
    }

    private static async Task<bool> SiguePerfilAutenticadoAsync(IPage pagina)
    {
        if (EsPantallaLogin(pagina))
            return false;

        if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
            return false;

        if (!pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase))
            return false;

        var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
        return body.Contains("CAMBIO DE CLAVE") ||
               body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") ||
               body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES");
    }

    private static async Task<IPage?> AbrirDocumentosDesdePortalAsync(
        IBrowserContext contexto,
        IPage pagina,
        string diagnostico)
    {
        // Abrir sidebar si todavía está cerrado.
        var buscadorSelector = "input[placeholder*='Buscar servicios' i]:visible";
        if (await pagina.Locator(buscadorSelector).CountAsync() == 0)
        {
            var selectoresMenu = new[]
            {
                "button[aria-label*='menu' i]:visible",
                "button[title*='menu' i]:visible",
                "[class*='navbar-toggle']:visible",
                "[class*='menu-toggle']:visible",
                "[class*='sidebar-toggle']:visible",
                ".fa-bars:visible",
                ".glyphicon-menu-hamburger:visible"
            };

            foreach (var selector in selectoresMenu)
            {
                var control = pagina.Locator(selector).First;
                if (await control.CountAsync() == 0) continue;

                try
                {
                    await control.ClickAsync(new LocatorClickOptions { Timeout = 2000 });
                    await Task.Delay(400);
                    if (await pagina.Locator(buscadorSelector).CountAsync() > 0)
                        break;
                }
                catch { }
            }
        }

        if (await pagina.Locator(buscadorSelector).CountAsync() == 0)
        {
            // Fallback geométrico al botón hamburguesa de la esquina superior izquierda.
            try
            {
                await pagina.Mouse.ClickAsync(25, 25);
                await Task.Delay(600);
            }
            catch { }
        }

        if (EsPantallaLogin(pagina))
        {
            await GuardarDiagnosticoAsync(pagina, diagnostico, "menu-volvio-login");
            return null;
        }

        var buscador = pagina.Locator(buscadorSelector).First;
        if (await buscador.CountAsync() > 0)
        {
            await buscador.FillAsync("Documentos notificados electrónicamente");
            await Task.Delay(900);

            var resultado = await BuscarYClicarTextoAsync(pagina, "Documentos notificados electrónicamente", false);
            if (!resultado)
                resultado = await BuscarYClicarTextoAsync(pagina, "Documentos notificados electronicamente", false);

            if (resultado)
            {
                var destino = await EsperarModuloDocumentosEnContextoAsync(contexto, pagina);
                if (destino is not null)
                    return destino;
            }

            await buscador.FillAsync(string.Empty);
        }

        // Fallback por jerarquía, exactamente como se hace manualmente.
        if (await BuscarYClicarTextoAsync(pagina, "Trámites y Notificaciones", false))
        {
            await Task.Delay(500);
            if (await BuscarYClicarTextoAsync(pagina, "Notificaciones", true))
            {
                await Task.Delay(500);
                if (await BuscarYClicarTextoAsync(pagina, "Documentos notificados electrónicamente", false))
                {
                    var destino = await EsperarModuloDocumentosEnContextoAsync(contexto, pagina);
                    if (destino is not null)
                        return destino;
                }
            }
        }

        await GuardarDiagnosticoAsync(pagina, diagnostico, "menu-fallo");
        await GuardarMenuDiagnosticoAsync(pagina, diagnostico);
        return null;
    }

    private static async Task<IPage?> EsperarModuloDocumentosEnContextoAsync(IBrowserContext contexto, IPage paginaOriginal)
    {
        var limite = DateTime.UtcNow.AddSeconds(22);

        while (DateTime.UtcNow < limite)
        {
            foreach (var candidata in contexto.Pages.Where(p => !p.IsClosed).Reverse())
            {
                if (EsPantallaLogin(candidata))
                    continue;

                try
                {
                    if (candidata.Url.Contains("gestion-documentos-internet", StringComparison.OrdinalIgnoreCase))
                    {
                        var body = Normalizar(await candidata.Locator("body").InnerTextAsync());
                        if (body.Contains("CONSULTA DE DOCUMENTOS") || body.Contains("VISTA PREVIA DEL DOCUMENTO"))
                            return candidata;
                    }

                    var texto = Normalizar(await candidata.Locator("body").InnerTextAsync());
                    if (texto.Contains("CONSULTA DE DOCUMENTOS") && texto.Contains("VISTA PREVIA DEL DOCUMENTO"))
                        return candidata;
                }
                catch { }
            }

            if (EsPantallaLogin(paginaOriginal))
                return null;

            await Task.Delay(350);
        }

        return null;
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
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(
                        new LocatorInnerTextOptions { Timeout = 1500 }));

                    if (body.Contains("NUMERO DE DOCUMENTO") &&
                        body.Contains("VISTA PREVIA DEL DOCUMENTO") &&
                        await frame.Locator("table").CountAsync() > 0)
                    {
                        return frame;
                    }
                }
                catch { }
            }

            await Task.Delay(300);
        }

        return null;
    }

    private static async Task<bool> BuscarYClicarTextoAsync(IPage pagina, string texto, bool exacto)
    {
        foreach (var frame in pagina.Frames)
        {
            var candidatos = frame.GetByText(texto, new() { Exact = exacto });
            var total = Math.Min(await candidatos.CountAsync(), 20);

            for (var i = 0; i < total; i++)
            {
                var candidato = candidatos.Nth(i);
                try
                {
                    if (!await candidato.IsVisibleAsync())
                        continue;

                    await candidato.ScrollIntoViewIfNeededAsync();
                    await candidato.ClickAsync(new LocatorClickOptions { Timeout = 3500 });
                    return true;
                }
                catch { }
            }
        }

        return false;
    }

    private sealed record CandidatoProvidencia(
        ILocator Fila,
        string NumeroDocumento,
        DateTime? Fecha,
        string Texto);

    private static async Task<List<CandidatoProvidencia>> ObtenerProvidenciasCandidatasAsync(IFrame frame)
    {
        var resultado = new List<CandidatoProvidencia>();
        var filas = frame.Locator("table tbody tr");
        var total = await filas.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var fila = filas.Nth(i);
            var texto = (await fila.InnerTextAsync()).Trim();
            if (!Normalizar(texto).Contains("PROVIDENCIA"))
                continue;

            var numeroDocumento = await ExtraerNumeroDocumentoAsync(fila);
            if (string.IsNullOrWhiteSpace(numeroDocumento))
                continue;

            resultado.Add(new(
                fila,
                numeroDocumento,
                ExtraerFecha(texto),
                texto));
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
            var valor = Regex.Replace(
                (await celdas.Nth(i).InnerTextAsync()).Trim(),
                @"\s+",
                string.Empty).ToUpperInvariant();

            if (Regex.IsMatch(valor, @"^\d{8,}[A-Z]{2,}\d+$"))
                return valor;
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
        if (File.Exists(ruta) && new FileInfo(ruta).Length > 100)
            return ruta;

        var controles = fila.Locator("a,button,input,img");
        var total = await controles.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = await DescriptorControlAsync(control);

            // Evitar seleccionar el P7M; buscamos la vista previa PDF.
            if ((!descriptor.Contains("PDF") && !descriptor.Contains("ADOBE") && !descriptor.Contains("VISTA")) ||
                descriptor.Contains("P7M"))
            {
                continue;
            }

            ILocator clic = control;
            try
            {
                var tag = await control.EvaluateAsync<string>("el => el.tagName");
                if (tag == "IMG")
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
                // La vista previa puede abrir una pestaña/visor en vez de emitir Download.
            }
            catch { }

            await Task.Delay(700);

            if (contexto.Pages.Count > paginasAntes)
            {
                var nueva = contexto.Pages[^1];
                try
                {
                    await nueva.WaitForLoadStateAsync(LoadState.DOMContentLoaded,
                        new PageWaitForLoadStateOptions { Timeout = 5000 });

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
                if (!string.IsNullOrWhiteSpace(valor))
                    partes.Add(valor);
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
            foreach (var pagina in pdf.GetPages())
            {
                sb.AppendLine(pagina.Text);
                if (sb.Length > 250_000)
                    break;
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
        if (!match.Success)
            return null;

        return DateTime.TryParseExact(
            match.Value,
            new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var fecha)
            ? fecha
            : null;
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

    private static bool EsPantallaLogin(IPage pagina) =>
        pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
        pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);

    private static bool EsLoginRechazado(string body) =>
        body.Contains("CLAVE INVALIDA") ||
        body.Contains("CLAVE INACTIVA") ||
        body.Contains("INTENTO FALLIDO") ||
        body.Contains("CLAVE INCORRECTA") ||
        body.Contains("DATOS INCORRECTOS") ||
        body.Contains("CREDENCIALES INVALIDAS") ||
        body.Contains("USUARIO O CLAVE");

    private static async Task GuardarCandidatosAsync(
        IEnumerable<CandidatoProvidencia> candidatos,
        string diagnostico)
    {
        var sb = new StringBuilder();
        foreach (var candidato in candidatos)
        {
            sb.AppendLine(
                $"{candidato.Fecha:dd/MM/yyyy} | {candidato.NumeroDocumento} | " +
                candidato.Texto.Replace(Environment.NewLine, " | "));
        }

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

    private static bool EsPdf(byte[] bytes) =>
        bytes.Length > 4 &&
        bytes[0] == (byte)'%' &&
        bytes[1] == (byte)'P' &&
        bytes[2] == (byte)'D' &&
        bytes[3] == (byte)'F';

    private static string SanitizarNombre(string valor) =>
        string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private static string SoloAlfanumerico(string valor) =>
        new(valor.Where(char.IsLetterOrDigit).ToArray());

    private static string Normalizar(string texto) => texto
        .Trim()
        .ToUpperInvariant()
        .Replace("Á", "A")
        .Replace("É", "E")
        .Replace("Í", "I")
        .Replace("Ó", "O")
        .Replace("Ú", "U")
        .Replace("Ü", "U");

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
