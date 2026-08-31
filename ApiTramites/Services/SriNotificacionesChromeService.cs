using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Automatización autenticada usando Google Chrome real y un perfil persistente.
/// El recorrido preserva el contexto SSO: Inicio SRI en Línea -> Iniciar sesión
/// -> perfil -> Trámites y Notificaciones -> Notificaciones -> Documentos notificados.
/// La URL interna solo es un respaldo tras abrir el contexto de Notificaciones.
/// </summary>
public sealed class SriNotificacionesChromeService : IAsyncDisposable
{
    private const string UrlDocumentosNotificados =
        "https://srienlinea.sri.gob.ec/gestion-documentos-internet/pages/materializacion.xhtml" +
        "?&contextoMPT=https://srienlinea.sri.gob.ec/tuportal-internet" +
        "&pathMPT=Tr%E1mites%20y%20Notificaciones%20%2F%20Notificaciones" +
        "&actualMPT=Documentos%20notificados%20electr%F3nicamente" +
        "%20&linkMPT=%2Fgestion-documentos-internet%2Fpages%2Fmaterializacion.xhtml%3F&esFavorito=S";
    private readonly string _inicioUrl;
    private readonly string _perfilChrome;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowserContext? _contexto;

    private enum EstadoLogin { Correcto, Rechazado, Indeterminado }

    public SriNotificacionesChromeService(
        string inicioUrl,
        string perfilChrome,
        int timeoutSegundos,
        bool headless)
    {
        _inicioUrl = inicioUrl;
        _perfilChrome = perfilChrome;
        _timeoutMs = timeoutSegundos * 1000;
        _headless = headless;
    }

    public async Task InicializarAsync()
    {
        Directory.CreateDirectory(_perfilChrome);
        _playwright = await Playwright.CreateAsync();

        _contexto = await _playwright.Chromium.LaunchPersistentContextAsync(
            _perfilChrome,
            new BrowserTypeLaunchPersistentContextOptions
            {
                Channel = "chrome",
                Headless = _headless,
                AcceptDownloads = true,
                ViewportSize = new ViewportSize { Width = 1366, Height = 850 }
            });
    }

    public async Task<ResultadoBusquedaProvidencia> BuscarProvidenciaAsync(
        string usuario,
        string clave,
        string numeroTramite,
        string carpetaDestino)
    {
        if (_contexto is null)
            throw new InvalidOperationException("SriNotificacionesChromeService no fue inicializado.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-login");
        Directory.CreateDirectory(diagnostico);

        var pagina = _contexto.Pages.FirstOrDefault(p => !p.IsClosed) ?? await _contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            Console.WriteLine("[SRI] Paso 1/6: abriendo página principal de SRI en Línea...");
            await pagina.GotoAsync(_inicioUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });
            await Task.Delay(700);
            await GuardarDiagnosticoAsync(pagina, diagnostico, "01-inicio-sri");

            var sesionExistente = await EsPerfilAutenticadoAsync(pagina);
            if (!sesionExistente)
            {
                Console.WriteLine("[SRI] Paso 2/6: abriendo Iniciar sesión desde el portal...");

                if (!await ClickTextoVisibleAsync(pagina, "Iniciar sesión", false) &&
                    !await ClickTextoVisibleAsync(pagina, "Iniciar sesion", false))
                {
                    // En algunas versiones es un icono/enlace cuyo title contiene iniciar sesión.
                    var loginIcono = pagina.Locator("[title*='Iniciar sesi' i]:visible,[aria-label*='Iniciar sesi' i]:visible").First;
                    if (await loginIcono.CountAsync() > 0)
                        await loginIcono.ClickAsync();
                    else
                    {
                        await GuardarDiagnosticoAsync(pagina, diagnostico, "02-no-encontro-iniciar-sesion");
                        return new(false, false, numeroTramite,
                            Mensaje: "No se encontró el acceso Iniciar sesión en la página principal del SRI.");
                    }
                }

                var resultadoEntrada = await EsperarLoginOPerfilAsync(pagina);

                if (resultadoEntrada == EstadoLogin.Correcto)
                {
                    // El perfil persistente todavía tenía sesión y el botón de inicio la reutilizó.
                    Console.WriteLine("[SRI] La sesión persistente fue reutilizada; no se envió la clave.");
                }
                else
                {
                    if (!await EsperarFormularioLoginAsync(pagina))
                    {
                        await GuardarDiagnosticoAsync(pagina, diagnostico, "02-formulario-login-no-aparece");
                        return new(false, false, numeroTramite,
                            Mensaje: $"No apareció el formulario de autenticación. URL: {pagina.Url}");
                    }

                    await GuardarDiagnosticoAsync(pagina, diagnostico, "02-login");

                    var inputsTexto = pagina.Locator(
                        "input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
                    var inputClave = pagina.Locator("input[type='password']:visible").First;

                    if (await inputsTexto.CountAsync() == 0 || await inputClave.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se identificaron usuario/clave. No se envió el login.");

                    // Solo primer campo (RUC/C.I./Pasaporte). C.I. adicional se deja vacío.
                    var inputUsuario = inputsTexto.First;
                    await inputUsuario.FillAsync(usuario);
                    await inputClave.FillAsync(clave);

                    if (!string.Equals((await inputUsuario.InputValueAsync()).Trim(), usuario, StringComparison.Ordinal) ||
                        string.IsNullOrWhiteSpace(await inputClave.InputValueAsync()))
                    {
                        return new(false, false, numeroTramite,
                            Mensaje: "El formulario no conservó los valores. No se envió el login.");
                    }

                    var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible").First;
                    if (await ingresar.CountAsync() == 0)
                        ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;

                    if (await ingresar.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se encontró el botón Ingresar. No se envió el login.");

                    // Exactamente un intento de contraseña en toda la ejecución.
                    Console.WriteLine("[SRI] Enviando credenciales una sola vez...");
                    await ingresar.ClickAsync();

                    var estado = await EsperarPerfilEstableAsync(pagina, diagnostico);
                    if (estado == EstadoLogin.Rechazado)
                    {
                        return new(false, false, numeroTramite,
                            Mensaje: "El SRI rechazó la autenticación. Se abortó sin reintentar la contraseña.");
                    }

                    if (estado != EstadoLogin.Correcto)
                    {
                        return new(false, false, numeroTramite,
                            Mensaje: $"No se pudo confirmar el perfil autenticado. No se reintentó la clave. URL final: {pagina.Url}");
                    }
                }
            }

            Console.WriteLine("[SRI] Paso 3/6: perfil autenticado confirmado.");
            await GuardarDiagnosticoAsync(pagina, diagnostico, "03-perfil-autenticado");

            // El portal angular termina de inicializar el contexto SSO al abrir su menú.
            // Por ello este recorrido debe ocurrir antes de cualquier URL interna.
            Console.WriteLine("[SRI] Paso 4/6: abriendo Trámites y Notificaciones...");
            if (!await AbrirSidebarAsync(pagina))
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "04-sidebar-no-abre");
                return new(true, false, numeroTramite,
                    Mensaje: "El login está correcto, pero el menú lateral del SRI no terminó de cargar.");
            }

            if (!await ClickMenuTextoAsync(pagina, "Trámites y Notificaciones", false) ||
                !await EsperarMenuTextoAsync(pagina, new[] { "Notificaciones" }, 12))
            {
                await GuardarMenuDiagnosticoAsync(pagina, diagnostico, "04-no-tramites-notificaciones");
                return new(true, false, numeroTramite,
                    Mensaje: "No se pudo abrir Trámites y Notificaciones desde el menú lateral del SRI.");
            }

            Console.WriteLine("[SRI] Paso 5/6: abriendo Notificaciones...");
            if (!await ClickMenuTextoAsync(pagina, "Notificaciones", true))
            {
                await GuardarMenuDiagnosticoAsync(pagina, diagnostico, "05-no-notificaciones");
                return new(true, false, numeroTramite,
                    Mensaje: "Se abrió Trámites y Notificaciones, pero no apareció el submenú Notificaciones.");
            }

            Console.WriteLine("[SRI] Paso 6/6: abriendo Documentos notificados electrónicamente...");
            var documentosAbiertosPorBuscador = !await EsperarMenuTextoAsync(pagina, new[]
                {
                    "Documentos notificados electrónicamente",
                    "Documentos notificados electronicamente"
                }, 12) && await BuscarServicioYClicarAsync(pagina, "Documentos notificados electrónicamente");

            IPage? paginaDocumentos = null;
            var paginasAntes = _contexto.Pages.Count;
            if (!documentosAbiertosPorBuscador &&
                !await ClickMenuTextoAsync(pagina, "Documentos notificados electrónicamente", false) &&
                !await ClickMenuTextoAsync(pagina, "Documentos notificados electronicamente", false))
            {
                // El enlace del menú puede terminar de establecer el contexto SSO pero no
                // dejar un nodo clicable. Solo en este punto usamos la URL autenticada.
                paginaDocumentos = await AbrirModuloDocumentosDirectoAsync(pagina);
                if (paginaDocumentos is null)
                {
                    await GuardarMenuDiagnosticoAsync(pagina, diagnostico, "06-no-documentos-notificados");
                    return new(true, false, numeroTramite,
                        Mensaje: "Se abrió Notificaciones, pero no apareció Documentos notificados electrónicamente.");
                }
            }

            paginaDocumentos ??= await EsperarModuloDocumentosAsync(_contexto, pagina, paginasAntes);
            if (paginaDocumentos is null)
            {
                await GuardarMenuDiagnosticoAsync(pagina, diagnostico, "06-modulo-no-carga");
                return new(true, false, numeroTramite,
                    Mensaje: "Se hizo clic en Documentos notificados electrónicamente, pero el módulo no terminó de cargar.");
            }
            pagina = paginaDocumentos;
            pagina.SetDefaultTimeout(_timeoutMs);
            await GuardarDiagnosticoAsync(pagina, diagnostico, "07-documentos-notificados");

            var frameDocumentos = await ResolverFrameDocumentosAsync(pagina);
            if (frameDocumentos is null)
                return new(true, false, numeroTramite, Mensaje: $"El módulo abrió, pero no se encontró Consulta de Documentos. URL: {pagina.Url}");

            Console.WriteLine("[SRI] Consulta de Documentos abierta correctamente.");
            var candidatos = await ObtenerProvidenciasCandidatasAsync(frameDocumentos, numeroTramite);
            await GuardarCandidatosAsync(candidatos, diagnostico);
            Console.WriteLine($"[SRI] Providencias candidatas visibles: {candidatos.Count}.");

            if (candidatos.Count == 0)
                return new(true, false, numeroTramite, Mensaje: "No se detectaron providencias visibles para el contribuyente.");

            // Si el número de trámite aparece en la grilla, esas filas son la correlación
            // primaria. Si no aparece, se conserva la correlación por contenido del PDF.
            foreach (var candidato in candidatos.OrderByDescending(x => x.CoincideTramite).Take(20))
            {
                Console.WriteLine($"[SRI] Revisando providencia {candidato.NumeroDocumento}...");
                var ruta = await DescargarPdfCandidatoAsync(
                    _contexto, pagina, candidato.Fila, candidato.NumeroDocumento, carpetaDestino, diagnostico);

                if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                    continue;

                var textoPdf = ExtraerTextoPdf(ruta);
                if (!ContieneTramite(textoPdf, numeroTramite))
                    continue;

                return new(true, true, numeroTramite,
                    NumeroProvidencia: candidato.NumeroDocumento,
                    RutaPdf: ruta,
                    FechaNotificacion: candidato.Fecha,
                    Mensaje: "Providencia localizada y correlacionada con el trámite dentro del PDF.");
            }

            return new(true, false, numeroTramite,
                Mensaje: $"Se localizaron {candidatos.Count} providencia(s), pero ninguna de las descargadas contenía el trámite indicado.");
        }
        catch (PlaywrightException ex)
        {
            try { await GuardarDiagnosticoAsync(pagina, diagnostico, "error-playwright"); } catch { }
            return new(false, false, numeroTramite, Mensaje: $"Error de navegación SRI: {ex.Message}");
        }
        catch (Exception ex)
        {
            try { await GuardarDiagnosticoAsync(pagina, diagnostico, "error-general"); } catch { }
            return new(false, false, numeroTramite, Mensaje: $"Error buscando providencia: {ex.Message}");
        }
    }

    private static async Task<EstadoLogin> EsperarLoginOPerfilAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            if (await EsPerfilAutenticadoAsync(pagina))
                return EstadoLogin.Correcto;
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
                return EstadoLogin.Indeterminado;
            await Task.Delay(300);
        }
        return EstadoLogin.Indeterminado;
    }

    private static async Task<EstadoLogin> EsperarPerfilEstableAsync(IPage pagina, string diagnostico)
    {
        var limite = DateTime.UtcNow.AddSeconds(40);
        DateTime? estableDesde = null;

        while (DateTime.UtcNow < limite)
        {
            string body;
            try { body = Normalizar(await pagina.Locator("body").InnerTextAsync()); }
            catch { await Task.Delay(300); continue; }

            if (EsLoginRechazado(body))
            {
                await GuardarDiagnosticoAsync(pagina, diagnostico, "03-login-rechazado");
                return EstadoLogin.Rechazado;
            }

            if (await EsPerfilAutenticadoAsync(pagina))
            {
                estableDesde ??= DateTime.UtcNow;
                if (DateTime.UtcNow - estableDesde.Value >= TimeSpan.FromSeconds(5))
                    return EstadoLogin.Correcto;
            }
            else
            {
                estableDesde = null;
            }

            await Task.Delay(350);
        }

        await GuardarDiagnosticoAsync(pagina, diagnostico, "03-login-indeterminado");
        return EstadoLogin.Indeterminado;
    }

    private static async Task<bool> EsPerfilAutenticadoAsync(IPage pagina)
    {
        if (EsPantallaLogin(pagina)) return false;
        if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return false;
        if (!pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase)) return false;

        string body;
        try { body = Normalizar(await pagina.Locator("body").InnerTextAsync()); }
        catch { return false; }

        return body.Contains("CAMBIO DE CLAVE") ||
               body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") ||
               body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES");
    }

    private static async Task<bool> AbrirSidebarAsync(IPage pagina)
    {
        const string buscadorSelector = "input[placeholder*='Buscar servicios' i]:visible";
        var selectores = new[]
        {
            "button[aria-label*='menu' i]:visible",
            "button[title*='menu' i]:visible",
            "a[aria-label*='menu' i]:visible",
            "a[title*='menu' i]:visible",
            "a.top-icono-menu:visible",
            "a[href*='mostrarOcultaSidebar']:visible",
            "[class*='hamburguesa']:visible",
            "[class*='hamburger']:visible",
            "[class*='navbar-toggle']:visible",
            "[class*='menu-toggle']:visible",
            "[class*='sidebar-toggle']:visible",
            ".fa-bars:visible",
            ".glyphicon-menu-hamburger:visible"
        };

        // El perfil se confirma antes de que Angular termine de renderizar el menú.
        // Se sondea la interfaz completa, sin recargar ni abandonar el contexto SSO.
        var limite = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < limite)
        {
            if (EsPantallaLogin(pagina)) return false;
            if (await pagina.Locator(buscadorSelector).CountAsync() > 0) return true;

            foreach (var selector in selectores)
            {
                var control = pagina.Locator(selector).First;
                if (await control.CountAsync() == 0) continue;
                try
                {
                    await control.ClickAsync(new LocatorClickOptions { Timeout = 2000 });
                    await Task.Delay(400);
                    if (await pagina.Locator(buscadorSelector).CountAsync() > 0)
                        return true;
                }
                catch { }
            }

            // Fallback: detectar un control pequeño en la esquina superior izquierda.
            var candidatos = pagina.Locator("button:visible,a:visible");
            var total = Math.Min(await candidatos.CountAsync(), 100);
            for (var i = 0; i < total; i++)
            {
                var candidato = candidatos.Nth(i);
                try
                {
                    var box = await candidato.BoundingBoxAsync();
                    if (box is null || box.X > 90 || box.Y > 100 || box.Width > 100 || box.Height > 100)
                        continue;

                    await candidato.ClickAsync(new LocatorClickOptions { Timeout = 2000 });
                    await Task.Delay(450);
                    if (await pagina.Locator(buscadorSelector).CountAsync() > 0)
                        return true;
                }
                catch { }
            }

            await Task.Delay(500);
        }

        return false;
    }

    private static async Task<bool> ClickMenuTextoAsync(IPage pagina, string texto, bool exacto)
    {
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                var candidatos = frame.GetByText(texto, new() { Exact = exacto });
                var total = Math.Min(await candidatos.CountAsync(), 30);

                // Priorizar elementos ubicados en el sidebar izquierdo.
                for (var pasada = 0; pasada < 2; pasada++)
                {
                    for (var i = 0; i < total; i++)
                    {
                        if (await IntentarClicMenuAsync(candidatos.Nth(i), pasada))
                            return true;
                    }
                }

                // Fallback para PrimeNG/Angular: el texto suele estar dentro de un span y
                // el evento de clic está en su ancestro a/button/role=menuitem.
                var xpath = exacto
                    ? $"xpath=//*[self::a or self::button or @role='menuitem' or @role='treeitem' or contains(@class, 'menu')]//*[normalize-space(translate(., 'ÁÉÍÓÚÜáéíóúü', 'AEIOUUaeiouu')) = '{Normalizar(texto)}']"
                    : $"xpath=//*[self::a or self::button or @role='menuitem' or @role='treeitem' or contains(@class, 'menu')]//*[contains(normalize-space(translate(., 'ÁÉÍÓÚÜáéíóúü', 'AEIOUUaeiouu')), '{Normalizar(texto)}')]";
                var alternativos = frame.Locator(xpath);
                var totalAlternativos = Math.Min(await alternativos.CountAsync(), 30);
                for (var i = 0; i < totalAlternativos; i++)
                    if (await IntentarClicMenuAsync(alternativos.Nth(i), 0))
                        return true;
            }

            await Task.Delay(300);
        }

        return false;
    }

    private static async Task<bool> IntentarClicMenuAsync(ILocator candidato, int pasada)
    {
        try
        {
            if (!await candidato.IsVisibleAsync()) return false;
            var box = await candidato.BoundingBoxAsync();
            if (box is null) return false;

            var estaEnSidebar = box.X < 420;
            if ((pasada == 0 && !estaEnSidebar) || (pasada == 1 && estaEnSidebar))
                return false;

            var clic = candidato.Locator(
                "xpath=ancestor-or-self::*[self::a or self::button or @role='menuitem' or @role='treeitem' or @onclick][1]").First;
            if (await clic.CountAsync() == 0) clic = candidato;

            await clic.ScrollIntoViewIfNeededAsync();
            await clic.ClickAsync(new LocatorClickOptions { Timeout = 3500 });
            return true;
        }
        catch { return false; }
    }

    private static async Task<bool> EsperarMenuTextoAsync(IPage pagina, IEnumerable<string> textos, int timeoutSegundos)
    {
        var objetivo = textos.Select(Normalizar).ToArray();
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    var visibles = Normalizar(await frame.Locator("body").InnerTextAsync(
                        new LocatorInnerTextOptions { Timeout = 1500 }));
                    if (objetivo.Any(visibles.Contains)) return true;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<bool> BuscarServicioYClicarAsync(IPage pagina, string texto)
    {
        var buscadores = new[]
        {
            "input[placeholder*='Buscar servicios' i]:visible",
            "input[aria-label*='Buscar' i]:visible",
            "input[type='search']:visible"
        };

        foreach (var selector in buscadores)
        {
            var buscador = pagina.Locator(selector).First;
            if (await buscador.CountAsync() == 0) continue;
            try
            {
                await buscador.FillAsync(texto);
                if (await EsperarMenuTextoAsync(pagina, new[] { texto, "Documentos notificados electronicamente" }, 8) &&
                    (await ClickMenuTextoAsync(pagina, texto, false) ||
                     await ClickMenuTextoAsync(pagina, "Documentos notificados electronicamente", false)))
                    return true;
                await buscador.FillAsync(string.Empty);
            }
            catch { }
        }
        return false;
    }

    private static async Task<bool> ClickTextoVisibleAsync(IPage pagina, string texto, bool exacto)
    {
        foreach (var frame in pagina.Frames)
        {
            var candidatos = frame.GetByText(texto, new() { Exact = exacto });
            var total = Math.Min(await candidatos.CountAsync(), 25);
            for (var i = 0; i < total; i++)
            {
                var candidato = candidatos.Nth(i);
                try
                {
                    if (!await candidato.IsVisibleAsync()) continue;
                    await candidato.ClickAsync(new LocatorClickOptions { Timeout = 3000 });
                    return true;
                }
                catch { }
            }
        }
        return false;
    }

    private static async Task<IPage?> EsperarModuloDocumentosAsync(
        IBrowserContext contexto,
        IPage paginaOriginal,
        int paginasAntes)
    {
        var limite = DateTime.UtcNow.AddSeconds(25);
        while (DateTime.UtcNow < limite)
        {
            foreach (var pagina in contexto.Pages.Where(p => !p.IsClosed).Reverse())
            {
                if (EsPantallaLogin(pagina)) continue;
                try
                {
                    var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
                    if (body.Contains("CONSULTA DE DOCUMENTOS") && body.Contains("VISTA PREVIA DEL DOCUMENTO"))
                        return pagina;
                }
                catch { }
            }

            if (EsPantallaLogin(paginaOriginal))
                return null;

            await Task.Delay(350);
        }
        return null;
    }

    private static async Task<IPage?> AbrirModuloDocumentosDirectoAsync(IPage pagina)
    {
        try
        {
            await pagina.GotoAsync(UrlDocumentosNotificados, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 30_000
            });
        }
        catch (PlaywrightException)
        {
            return null;
        }

        var limite = DateTime.UtcNow.AddSeconds(25);
        while (DateTime.UtcNow < limite)
        {
            if (EsPantallaLogin(pagina)) return null;
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(
                        new LocatorInnerTextOptions { Timeout = 1500 }));
                    if (body.Contains("CONSULTA DE DOCUMENTOS") &&
                        body.Contains("VISTA PREVIA DEL DOCUMENTO"))
                        return pagina;
                }
                catch { }
            }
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
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(new() { Timeout = 1500 }));
                    if (body.Contains("NUMERO DE DOCUMENTO") &&
                        body.Contains("VISTA PREVIA DEL DOCUMENTO") &&
                        await frame.Locator("table").CountAsync() > 0)
                        return frame;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return null;
    }

    private sealed record Candidato(
        ILocator Fila,
        string NumeroDocumento,
        DateTime? Fecha,
        string Texto,
        bool CoincideTramite);

    private static async Task<List<Candidato>> ObtenerProvidenciasCandidatasAsync(IFrame frame, string numeroTramite)
    {
        var resultado = new List<Candidato>();
        var filas = await EsperarFilasDocumentosAsync(frame);
        var total = await filas.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var fila = filas.Nth(i);
            string texto;
            try { texto = (await fila.InnerTextAsync()).Trim(); }
            catch { continue; }
            if (!Normalizar(texto).Contains("PROVIDENCIA")) continue;

            var numero = await ExtraerNumeroDocumentoAsync(fila);
            if (string.IsNullOrWhiteSpace(numero)) continue;
            resultado.Add(new(fila, numero, ExtraerFecha(texto), texto,
                ContieneTramiteExacto(texto, numeroTramite)));
        }

        return resultado
            .OrderByDescending(x => x.CoincideTramite)
            .ThenByDescending(x => x.Fecha ?? DateTime.MinValue)
            .ToList();
    }

    private static async Task<ILocator> EsperarFilasDocumentosAsync(IFrame frame)
    {
        var selectores = new[]
        {
            ".p-datatable-tbody > tr",
            "p-table tbody > tr",
            "table tbody > tr",
            "[role='table'] [role='row']"
        };
        var limite = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < limite)
        {
            foreach (var selector in selectores)
            {
                var filas = frame.Locator(selector);
                try
                {
                    if (await filas.CountAsync() > 0) return filas;
                }
                catch { }
            }
            await Task.Delay(300);
        }

        // Conserva un locator válido para que el llamador pueda reportar "cero filas"
        // sin tratar la carga lenta del componente como una excepción no controlada.
        return frame.Locator("table tbody > tr");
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
            if ((!descriptor.Contains("PDF") && !descriptor.Contains("ADOBE") && !descriptor.Contains("VISTA")) ||
                descriptor.Contains("P7M"))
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

            try
            {
                var descarga = await pagina.RunAndWaitForDownloadAsync(
                    async () => await clic.ClickAsync(),
                    new PageRunAndWaitForDownloadOptions { Timeout = 6000 });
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

    private static bool ContieneTramiteExacto(string textoFila, string numeroTramite)
    {
        var tramite = SoloAlfanumerico(numeroTramite);
        if (tramite.Length == 0) return false;

        var texto = Normalizar(textoFila);
        return Regex.IsMatch(texto, $@"(?<![A-Z0-9]){Regex.Escape(tramite)}(?![A-Z0-9])");
    }

    private static DateTime? ExtraerFecha(string texto)
    {
        var match = Regex.Match(texto, @"\b\d{1,2}/\d{1,2}/\d{4}\b");
        if (!match.Success) return null;
        return DateTime.TryParseExact(match.Value,
            new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : null;
    }

    private static async Task<bool> EsperarFormularioLoginAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < limite)
        {
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return true;
            await Task.Delay(300);
        }
        return false;
    }

    private static bool EsPantallaLogin(IPage pagina) =>
        pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
        pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);

    private static bool EsLoginRechazado(string body) =>
        body.Contains("CLAVE INVALIDA") || body.Contains("CLAVE INACTIVA") ||
        body.Contains("INTENTO FALLIDO") || body.Contains("CLAVE INCORRECTA") ||
        body.Contains("DATOS INCORRECTOS") || body.Contains("CREDENCIALES INVALIDAS") ||
        body.Contains("USUARIO O CLAVE");

    private static async Task GuardarCandidatosAsync(IEnumerable<Candidato> candidatos, string diagnostico)
    {
        var sb = new StringBuilder();
        foreach (var c in candidatos)
            sb.AppendLine($"coincideTramite={c.CoincideTramite} | {c.Fecha:dd/MM/yyyy} | {c.NumeroDocumento} | {c.Texto.Replace(Environment.NewLine, " | ")}");
        await File.WriteAllTextAsync(Path.Combine(diagnostico, "candidatos.txt"), sb.ToString());
    }

    private static async Task GuardarMenuDiagnosticoAsync(IPage pagina, string diagnostico, string nombre)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"URL={pagina.Url}");
        var modal = pagina.Locator("[role='dialog']:visible,.p-dialog:visible,.modal:visible").First;
        if (await modal.CountAsync() > 0)
        {
            try { sb.AppendLine($"MODAL VISIBLE: {(await modal.InnerTextAsync()).Trim()}"); }
            catch { }
        }
        sb.AppendLine("TEXTOS VISIBLES:");
        var body = await pagina.Locator("body").InnerTextAsync();
        sb.AppendLine(body.Length > 16000 ? body[..16000] : body);
        await File.WriteAllTextAsync(Path.Combine(diagnostico, $"{nombre}.txt"), sb.ToString());
        await GuardarDiagnosticoAsync(pagina, diagnostico, nombre);
    }

    private static string SanitizarNombre(string valor) => string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
    private static string SoloAlfanumerico(string valor) => new(valor.Where(char.IsLetterOrDigit).ToArray());
    private static string Normalizar(string texto) => texto.Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
        .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");

    private static async Task GuardarDiagnosticoAsync(IPage pagina, string carpeta, string nombre)
    {
        var marca = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(carpeta, $"{marca}-{nombre}.html"),
                await pagina.ContentAsync());
        }
        catch { }
        await pagina.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = Path.Combine(carpeta, $"{marca}-{nombre}.png"),
            FullPage = true
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (_contexto is not null)
            await _contexto.CloseAsync();
        _playwright?.Dispose();
    }
}
