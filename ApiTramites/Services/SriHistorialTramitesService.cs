using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Consulta exclusiva para trámites ingresados en línea mediante el módulo
/// "Trámites y Notificaciones / Trámites / Historial de mis trámites".
/// No interviene en la búsqueda de documentos notificados electrónicamente.
/// </summary>
public sealed class SriHistorialTramitesService : IAsyncDisposable
{
    private const string UrlHistorialTramites =
        "https://srienlinea.sri.gob.ec/tuportal-internet/accederAplicacion.jspa?redireccion=138&idGrupo=136";
    private readonly string _inicioUrl;
    private readonly string _perfilChrome;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowserContext? _contexto;

    private enum EstadoLogin { Correcto, Rechazado, Indeterminado }

    private sealed record FilaTramiteHistorial(
        ILocator Fila,
        ILocator? VistaPrevia,
        string NumeroTramite,
        string Estado,
        string NumeroContestacion,
        DateTime? FechaIngreso,
        DateTime? FechaNotificacion,
        string TipoTramite,
        string TextoFila);

    public SriHistorialTramitesService(string inicioUrl, string perfilChrome, int timeoutSegundos, bool headless)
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

    public async Task<ResultadoHistorialTramite> BuscarAsync(
        string usuario,
        string clave,
        string numeroTramite,
        string carpetaDestino)
    {
        if (_contexto is null)
            throw new InvalidOperationException("SriHistorialTramitesService no fue inicializado.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-historial-tramites");
        Directory.CreateDirectory(diagnostico);
        var pagina = _contexto.Pages.FirstOrDefault(p => !p.IsClosed) ?? await _contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            Console.WriteLine("[SRI-HISTORIAL] 1. Abriendo portal SRI...");
            await pagina.GotoAsync(_inicioUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });
            await CerrarModalesOEncuestasAsync(pagina);

            if (!await EsPerfilAutenticadoAsync(pagina))
            {
                Console.WriteLine("[SRI-HISTORIAL] 2. Autenticando en el SRI...");
                if (!await RealizarLoginAsync(pagina, usuario, clave))
                    return new(false, false, numeroTramite, Mensaje: "No se pudo completar la autenticación en el SRI.");
            }

            Console.WriteLine("[SRI-HISTORIAL] 3. Perfil autenticado.");
            await CerrarModalesOEncuestasAsync(pagina);

            Console.WriteLine("[SRI-HISTORIAL] 4. Abriendo Historial de mis trámites...");
            var historial = await AbrirHistorialAsync(_contexto, pagina, usuario, clave);
            if (historial is null)
                return await ErrorAsync(pagina, diagnostico, numeroTramite,
                    "No se pudo abrir Historial de mis trámites.");

            await CerrarModalesOEncuestasAsync(historial);
            Console.WriteLine($"[SRI-HISTORIAL] 5. Buscando trámite {numeroTramite} en el listado...");
            var filasTramite = await ObtenerFilasDelTramiteAsync(historial, numeroTramite);
            if (filasTramite.Count == 0)
                return await ErrorAsync(historial, diagnostico, numeroTramite,
                    "El historial abrió correctamente, pero no se encontró el trámite indicado.", true);

            var filaPrincipal = filasTramite[0];
            var estadoNormalizado = Normalizar(filaPrincipal.Estado);
            var detalleFila = string.Join(" | ", filasTramite.Select(x => x.TextoFila));

            Console.WriteLine($"[SRI-HISTORIAL] Trámite {numeroTramite} localizado en el listado.");
            Console.WriteLine($"[SRI-HISTORIAL]   Estado: '{filaPrincipal.Estado}'");
            if (filaPrincipal.FechaIngreso.HasValue)
                Console.WriteLine($"[SRI-HISTORIAL]   Fecha Ingreso: {filaPrincipal.FechaIngreso:dd/MM/yyyy}");
            if (!string.IsNullOrWhiteSpace(filaPrincipal.NumeroContestacion))
                Console.WriteLine($"[SRI-HISTORIAL]   Número Contestación: {filaPrincipal.NumeroContestacion}");
            if (filaPrincipal.FechaNotificacion.HasValue)
                Console.WriteLine($"[SRI-HISTORIAL]   Fecha Notificación: {filaPrincipal.FechaNotificacion:dd/MM/yyyy}");

            // VALIDACIÓN DEL ESTADO: Solo se descarga si el estado es NOTIFICADO
            var esNotificado = estadoNormalizado.Contains("NOTIFICADO");
            if (!esNotificado)
            {
                Console.WriteLine($"[SRI-HISTORIAL] El trámite no está en estado NOTIFICADO (Estado actual: '{filaPrincipal.Estado}'). No se realiza descarga.");
                return new(true, true, numeroTramite,
                    DetalleFila: detalleFila,
                    Mensaje: $"Trámite encontrado con estado '{filaPrincipal.Estado}'. No se descarga porque no está NOTIFICADO.");
            }

            Console.WriteLine("[SRI-HISTORIAL] 6. Trámite NOTIFICADO. Procediendo a descargar contestación...");
            var nombreCliente = SanitizarNombreCarpeta(await ObtenerNombreClienteAsync(historial));
            if (string.IsNullOrWhiteSpace(nombreCliente))
                return await ErrorAsync(historial, diagnostico, numeroTramite,
                    "Se encontró el trámite notificado, pero no fue posible leer el nombre del cliente en el SRI.");

            var carpetaCliente = Path.Combine(carpetaDestino, nombreCliente);
            Directory.CreateDirectory(carpetaCliente);
            Console.WriteLine($"[SRI-HISTORIAL] Carpeta del cliente: {carpetaCliente}");

            var descargados = new List<DocumentoHistorialTramiteDescargado>();
            foreach (var fila in filasTramite)
            {
                if (fila.VistaPrevia is null)
                {
                    Console.WriteLine("[SRI-HISTORIAL]   La fila no contiene botón de vista previa / contestación.");
                    continue;
                }

                var numDoc = !string.IsNullOrWhiteSpace(fila.NumeroContestacion) ? fila.NumeroContestacion : numeroTramite;
                Console.WriteLine($"[SRI-HISTORIAL] Descargando contestación {numDoc}...");
                var rutaPdf = Path.Combine(carpetaCliente, $"{Sanitizar(numDoc)}.pdf");
                if (File.Exists(rutaPdf) && new FileInfo(rutaPdf).Length >= 500 &&
                    PdfArchivoContieneTramite(rutaPdf, numeroTramite))
                {
                    descargados.Add(new(numDoc, rutaPdf, fila.FechaNotificacion));
                    continue;
                }

                var bytes = await CapturarPdfAsync(
                    _contexto, historial, fila.VistaPrevia, numDoc, diagnostico);
                if (bytes is null || !EsPdf(bytes) || !PdfContieneTramite(bytes, numeroTramite))
                {
                    Console.WriteLine("[SRI-HISTORIAL]   PDF descartado: no corresponde al trámite.");
                    continue;
                }

                await File.WriteAllBytesAsync(rutaPdf, bytes);
                if (!PdfArchivoContieneTramite(rutaPdf, numeroTramite))
                {
                    try { File.Delete(rutaPdf); } catch { }
                    continue;
                }

                descargados.Add(new(numDoc, rutaPdf, fila.FechaNotificacion));
                Console.WriteLine("[SRI-HISTORIAL]   PDF validado y guardado correctamente.");
            }

            if (descargados.Count == 0)
                return await ErrorAsync(historial, diagnostico, numeroTramite,
                    "El trámite está notificado, pero no se pudo descargar un PDF válido relacionado.");

            return new(true, true, numeroTramite,
                detalleFila,
                $"Trámite NOTIFICADO. Se descargaron y validaron {descargados.Count} documento(s) del trámite en línea.")
            {
                Documentos = descargados
            };
        }
        catch (PlaywrightException ex)
        {
            try { await GuardarDiagnosticoAsync(pagina, diagnostico, "error-playwright"); } catch { }
            return new(false, false, numeroTramite, Mensaje: $"Error de navegación SRI: {ex.Message}");
        }
        catch (Exception ex)
        {
            try { await GuardarDiagnosticoAsync(pagina, diagnostico, "error-general"); } catch { }
            return new(false, false, numeroTramite, Mensaje: $"Error buscando el trámite en línea: {ex.Message}");
        }
    }

    private static async Task<ResultadoHistorialTramite> ErrorAsync(
        IPage pagina, string carpeta, string numeroTramite, string mensaje, bool loginCorrecto = true)
    {
        await GuardarDiagnosticoAsync(pagina, carpeta, "historial-no-encontrado");
        return new(loginCorrecto, false, numeroTramite, Mensaje: mensaje);
    }

    private static async Task<bool> RealizarLoginAsync(IPage pagina, string usuario, string clave)
    {
        if (await EsPerfilAutenticadoAsync(pagina)) return true;

        if (!EsPantallaLogin(pagina) && await pagina.Locator("input[type='password']:visible").CountAsync() == 0)
        {
            if (!await ClickTextoVisibleAsync(pagina, "Iniciar sesión", false) &&
                !await ClickTextoVisibleAsync(pagina, "Iniciar sesion", false))
            {
                var acceso = pagina.Locator("[title*='Iniciar sesi' i]:visible,[aria-label*='Iniciar sesi' i]:visible, a:has-text('Iniciar'):visible").First;
                if (await acceso.CountAsync() > 0)
                {
                    await acceso.ClickAsync();
                }
                else
                {
                    try
                    {
                        await pagina.GotoAsync(UrlHistorialTramites, new()
                        {
                            WaitUntil = WaitUntilState.DOMContentLoaded,
                            Timeout = 30_000
                        });
                    }
                    catch { }
                }
            }
        }

        if (await EsperarLoginOPerfilAsync(pagina) == EstadoLogin.Correcto) return true;
        if (!await EsperarFormularioLoginAsync(pagina)) return false;

        var usuarioInput = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])").First;
        var claveInput = pagina.Locator("input[type='password']:visible").First;
        if (await usuarioInput.CountAsync() == 0 || await claveInput.CountAsync() == 0)
            return false;

        await usuarioInput.FillAsync(usuario);
        await claveInput.FillAsync(clave);

        var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible, input#kc-login:visible, button#kc-login:visible").First;
        if (await ingresar.CountAsync() == 0)
            ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;

        if (await ingresar.CountAsync() == 0) return false;

        try { await ingresar.ScrollIntoViewIfNeededAsync(); } catch { }
        await ingresar.ClickAsync();

        var estadoLogin = await EsperarPerfilEstableAsync(pagina);
        return estadoLogin == EstadoLogin.Correcto;
    }

    private static async Task<IPage?> AbrirHistorialAsync(IBrowserContext contexto, IPage pagina, string usuario, string clave)
    {
        // 1. Si la página actual ya está en el módulo de historial, reutilizarla
        if (await EsModuloHistorialAsync(pagina)) return pagina;

        // 2. Navegación directa por URL autenticada de la aplicación
        Console.WriteLine("[SRI-HISTORIAL] Navegando a la URL del módulo Historial de mis trámites...");
        try
        {
            await pagina.GotoAsync(UrlHistorialTramites, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 30_000
            });
        }
        catch (PlaywrightException) { }

        var limite = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < limite)
        {
            if (EsPantallaLogin(pagina) || await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
            {
                Console.WriteLine("[SRI-HISTORIAL] Redirigido a pantalla de login. Autenticando...");
                var loginOk = await RealizarLoginAsync(pagina, usuario, clave);
                if (!loginOk) return null;
            }

            foreach (var candidata in contexto.Pages.Where(p => !p.IsClosed).Reverse())
            {
                await CerrarModalesOEncuestasAsync(candidata);
                if (await EsModuloHistorialAsync(candidata)) return candidata;
            }
            await Task.Delay(400);
        }

        // 3. Fallback: Apertura mediante menú lateral
        Console.WriteLine("[SRI-HISTORIAL] Fallback: Intentando abrir mediante menú lateral...");
        if (await AbrirSidebarAsync(pagina))
        {
            var textos = new[] { "Historial de mis trámites", "Historial de mis tramites" };
            var clic = await ClickMenuTextoAsync(pagina, "Trámites y Notificaciones", false) &&
                       (await ClickMenuTextoAsync(pagina, "Trámites", true) || true) &&
                       (await ClickMenuTextoAsync(pagina, textos[0], false) ||
                        await ClickMenuTextoAsync(pagina, textos[1], false));

            if (!clic)
            {
                var buscador = pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").First;
                if (await buscador.CountAsync() > 0)
                {
                    await buscador.FillAsync(textos[0]);
                    clic = await EsperarMenuTextoAsync(pagina, textos, 8) &&
                           (await ClickMenuTextoAsync(pagina, textos[0], false) ||
                            await ClickMenuTextoAsync(pagina, textos[1], false));
                }
            }

            limite = DateTime.UtcNow.AddSeconds(25);
            while (DateTime.UtcNow < limite)
            {
                if (EsPantallaLogin(pagina) || await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
                {
                    var loginOk = await RealizarLoginAsync(pagina, usuario, clave);
                    if (!loginOk) return null;
                }

                foreach (var candidata in contexto.Pages.Where(p => !p.IsClosed).Reverse())
                {
                    await CerrarModalesOEncuestasAsync(candidata);
                    if (await EsModuloHistorialAsync(candidata)) return candidata;
                }
                await Task.Delay(400);
            }
        }

        return null;
    }

    private static async Task<bool> EsModuloHistorialAsync(IPage pagina)
    {
        if (pagina.Url.Contains("/seguimiento-tramites-internet/pages/consultaTramitesGeneral.jsf", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var frame in pagina.Frames)
            {
                var tabla = frame.Locator("[id='frmPrincipal:tblTramites'],[id$='tblTramites'],[id='frmPrincipal']").First;
                try { if (await tabla.CountAsync() > 0) return true; }
                catch { }
            }
        }

        foreach (var frame in pagina.Frames)
        {
            var tabla = frame.Locator("[id='frmPrincipal:tblTramites'],[id$='tblTramites']").First;
            try { if (await tabla.CountAsync() > 0 && await tabla.IsVisibleAsync()) return true; }
            catch { }
        }

        return false;
    }

    private static async Task<List<FilaTramiteHistorial>> ObtenerFilasDelTramiteAsync(
        IPage pagina,
        string numeroTramite)
    {
        var resultado = new List<FilaTramiteHistorial>();
        var buscado = SoloDigitos(numeroTramite);

        foreach (var frame in pagina.Frames)
        {
            var tabla = frame.Locator("[id='frmPrincipal:tblTramites'] table, [id$='tblTramites'] table, [id='frmPrincipal:tblTramites']").First;
            if (await tabla.CountAsync() == 0) continue;

            var encabezados = tabla.Locator("thead th");
            var totalEncabezados = await encabezados.CountAsync();
            var colTramite = 0;
            var colFechaIngreso = -1;
            var colEstado = -1;
            var colContestacion = -1;
            var colFechaNotificacion = -1;
            var colTipoTramite = -1;

            for (var i = 0; i < totalEncabezados; i++)
            {
                var texto = Normalizar(await encabezados.Nth(i).InnerTextAsync());
                if (texto.Contains("NUMERO") && texto.Contains("TRAMITE")) colTramite = i;
                else if (texto.Contains("FECHA") && texto.Contains("INGRESO")) colFechaIngreso = i;
                else if (texto.Contains("ESTADO")) colEstado = i;
                else if (texto.Contains("NUMERO") && texto.Contains("CONTESTACION")) colContestacion = i;
                else if (texto.Contains("FECHA") && texto.Contains("NOTIFICACION")) colFechaNotificacion = i;
                else if (texto.Contains("TRAMITE") && !texto.Contains("NUMERO")) colTipoTramite = i;
            }

            if (colEstado < 0 && totalEncabezados >= 4) colEstado = 3;
            if (colContestacion < 0 && totalEncabezados >= 5) colContestacion = 4;
            if (colFechaNotificacion < 0 && totalEncabezados >= 6) colFechaNotificacion = 5;
            if (colTipoTramite < 0 && totalEncabezados >= 7) colTipoTramite = 6;

            var filas = tabla.Locator("tbody tr");
            var totalFilas = await filas.CountAsync();
            for (var i = 0; i < totalFilas; i++)
            {
                var fila = filas.Nth(i);
                var celdas = fila.Locator("td");
                var totalCeldas = await celdas.CountAsync();
                if (totalCeldas == 0) continue;

                var numTramiteFila = SoloDigitos(await celdas.Nth(colTramite).InnerTextAsync());
                if (!string.Equals(numTramiteFila, buscado, StringComparison.Ordinal))
                    continue;

                var estado = colEstado >= 0 && colEstado < totalCeldas
                    ? Regex.Replace(await celdas.Nth(colEstado).InnerTextAsync(), @"\s+", " ").Trim()
                    : string.Empty;

                var contestacion = colContestacion >= 0 && colContestacion < totalCeldas
                    ? Regex.Replace(await celdas.Nth(colContestacion).InnerTextAsync(), @"\s+", string.Empty).Trim()
                    : string.Empty;

                if (string.IsNullOrWhiteSpace(contestacion))
                    contestacion = await ExtraerNumeroDocumentoAsync(celdas, buscado);

                DateTime? fechaIngreso = null;
                if (colFechaIngreso >= 0 && colFechaIngreso < totalCeldas)
                    fechaIngreso = ExtraerFecha(await celdas.Nth(colFechaIngreso).InnerTextAsync());

                DateTime? fechaNotificacion = null;
                if (colFechaNotificacion >= 0 && colFechaNotificacion < totalCeldas)
                    fechaNotificacion = ExtraerFecha(await celdas.Nth(colFechaNotificacion).InnerTextAsync());

                var tipoTramite = colTipoTramite >= 0 && colTipoTramite < totalCeldas
                    ? Regex.Replace(await celdas.Nth(colTipoTramite).InnerTextAsync(), @"\s+", " ").Trim()
                    : string.Empty;

                var vistaPrevia = fila.Locator("a[id$=':cmlVer']:visible, a:has(img[title*='Vista previa' i]):visible, a[id*='cmlVer']:visible").First;
                var tieneVistaPrevia = await vistaPrevia.CountAsync() > 0;

                resultado.Add(new(
                    fila,
                    tieneVistaPrevia ? vistaPrevia : null,
                    numTramiteFila,
                    estado,
                    contestacion,
                    fechaIngreso,
                    fechaNotificacion,
                    tipoTramite,
                    Regex.Replace(await fila.InnerTextAsync(), @"\s+", " ").Trim()));
            }
        }

        return resultado;
    }

    private static async Task<string> ExtraerNumeroDocumentoAsync(ILocator celdas, string numeroTramite)
    {
        var total = await celdas.CountAsync();
        for (var i = 1; i < total; i++)
        {
            var valor = Regex.Replace(await celdas.Nth(i).InnerTextAsync(), @"\s+", string.Empty).ToUpperInvariant();
            if (valor == numeroTramite) continue;
            if (Regex.IsMatch(valor, @"^\d{8,}[A-Z]{2,}[A-Z0-9-]*$")) return valor;
        }
        return string.Empty;
    }

    private static async Task<string> ObtenerNombreClienteAsync(IPage pagina)
    {
        foreach (var frame in pagina.Frames)
        {
            var cabecera = frame.Locator(".sri-razon-social-cabecera,[class*='razon-social' i]").First;
            try
            {
                if (await cabecera.CountAsync() == 0) continue;
                var nombre = Regex.Replace(await cabecera.InnerTextAsync(), @"\s+", " ").Trim();
                if (!string.IsNullOrWhiteSpace(nombre)) return nombre;
            }
            catch { }
        }
        return string.Empty;
    }

    private static async Task<byte[]?> CapturarPdfAsync(
        IBrowserContext contexto,
        IPage pagina,
        ILocator vistaPrevia,
        string numeroDocumento,
        string diagnostico)
    {
        var respuestaPdf = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler<IResponse>? respuestaHandler = null;
        respuestaHandler = async (_, respuesta) =>
        {
            try
            {
                if (!respuesta.Ok) return;
                var contentType = await respuesta.HeaderValueAsync("content-type") ?? string.Empty;
                if (!contentType.Contains("application/pdf", StringComparison.OrdinalIgnoreCase) &&
                    !respuesta.Url.Contains("pdf", StringComparison.OrdinalIgnoreCase) &&
                    !respuesta.Url.Contains("document", StringComparison.OrdinalIgnoreCase))
                    return;

                var bytes = await respuesta.BodyAsync();
                if (EsPdf(bytes)) respuestaPdf.TrySetResult(bytes);
            }
            catch { }
        };

        contexto.Response += respuestaHandler;
        var paginasAntes = contexto.Pages.Where(p => !p.IsClosed).ToList();
        try
        {
            // La vista previa usa submit JSF. Abrirla en otra pestaña conserva el historial
            // para posibles filas adicionales del mismo trámite.
            try
            {
                await vistaPrevia.EvaluateAsync(@"enlace => {
                    const form = enlace.closest('form');
                    if (form) form.target = '_blank';
                }");
            }
            catch { }

            try
            {
                var descarga = await pagina.RunAndWaitForDownloadAsync(
                    async () => await vistaPrevia.ClickAsync(new() { Timeout = 5000 }),
                    new() { Timeout = 9000 });
                var temporal = await descarga.PathAsync();
                if (!string.IsNullOrWhiteSpace(temporal) && File.Exists(temporal))
                {
                    var bytes = await File.ReadAllBytesAsync(temporal);
                    if (EsPdf(bytes)) return bytes;
                }
            }
            catch (TimeoutException) { }
            catch (PlaywrightException) { }

            var completada = await Task.WhenAny(respuestaPdf.Task, Task.Delay(4000));
            if (completada == respuestaPdf.Task && respuestaPdf.Task.IsCompletedSuccessfully)
                return await respuestaPdf.Task;

            foreach (var candidata in contexto.Pages.Where(p => !p.IsClosed && !paginasAntes.Contains(p)).Reverse())
            {
                var bytes = await IntentarExtraerPdfDePaginaAsync(contexto, candidata);
                if (bytes is not null) return bytes;
            }

            return await IntentarExtraerPdfDePaginaAsync(contexto, pagina);
        }
        catch (Exception ex)
        {
            await File.AppendAllTextAsync(
                Path.Combine(diagnostico, "intentos-descarga-historial.txt"),
                $"{DateTime.Now:O} | {numeroDocumento} | {ex.Message}{Environment.NewLine}");
            return null;
        }
        finally
        {
            contexto.Response -= respuestaHandler;
            foreach (var candidata in contexto.Pages.Where(p => !p.IsClosed && !paginasAntes.Contains(p)))
            {
                try { await candidata.CloseAsync(); } catch { }
            }
        }
    }

    private static async Task<byte[]?> IntentarExtraerPdfDePaginaAsync(IBrowserContext contexto, IPage pagina)
    {
        try { await pagina.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new() { Timeout = 2500 }); } catch { }

        if (pagina.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            var bytes = await DescargarUrlConSesionAsync(contexto, pagina.Url);
            if (bytes is not null) return bytes;
        }

        foreach (var (selector, atributo) in new[]
        {
            ("embed[src]", "src"),
            ("object[data]", "data"),
            ("iframe[src]", "src")
        })
        {
            var elementos = pagina.Locator(selector);
            var total = Math.Min(await elementos.CountAsync(), 10);
            for (var i = 0; i < total; i++)
            {
                var valor = await elementos.Nth(i).GetAttributeAsync(atributo);
                var url = ResolverUrl(pagina.Url, valor);
                if (url is null) continue;

                var bytes = await DescargarUrlConSesionAsync(contexto, url);
                if (bytes is not null) return bytes;
            }
        }

        return null;
    }

    private static async Task<byte[]?> DescargarUrlConSesionAsync(IBrowserContext contexto, string url)
    {
        try
        {
            var respuesta = await contexto.APIRequest.GetAsync(url, new() { Timeout = 8000, FailOnStatusCode = false });
            try
            {
                var bytes = await respuesta.BodyAsync();
                return EsPdf(bytes) ? bytes : null;
            }
            finally { await respuesta.DisposeAsync(); }
        }
        catch { return null; }
    }

    private static bool PdfContieneTramite(byte[] bytes, string numeroTramite)
    {
        var temporal = Path.Combine(Path.GetTempPath(), $"sri-historial-{Guid.NewGuid():N}.pdf");
        try
        {
            File.WriteAllBytes(temporal, bytes);
            return PdfArchivoContieneTramite(temporal, numeroTramite);
        }
        catch { return false; }
        finally
        {
            try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
        }
    }

    private static bool PdfArchivoContieneTramite(string rutaPdf, string numeroTramite)
    {
        try
        {
            using var documento = PdfDocument.Open(rutaPdf);
            var texto = string.Concat(documento.GetPages().Select(p => p.Text));
            return SoloDigitos(texto).Contains(SoloDigitos(numeroTramite), StringComparison.Ordinal);
        }
        catch { return false; }
    }

    private static DateTime? ExtraerFecha(string texto) =>
        DateTime.TryParseExact(
            Regex.Match(texto ?? string.Empty, @"\b\d{1,2}/\d{1,2}/\d{4}\b").Value,
            new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var fecha) ? fecha : null;

    private static string? ResolverUrl(string baseUrl, string? valor) =>
        Uri.TryCreate(new Uri(baseUrl), valor, out var url) ? url.ToString() : null;

    private static bool EsPdf(byte[]? bytes) =>
        bytes is { Length: > 500 } && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' &&
        bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    private static async Task<bool> AbrirSidebarAsync(IPage pagina)
    {
        const string selectorBuscador = "input[placeholder*='Buscar servicios' i]:visible";
        var selectores = new[]
        {
            "button[aria-label*='menu' i]:visible", "button[title*='menu' i]:visible",
            "a[aria-label*='menu' i]:visible", "a[title*='menu' i]:visible",
            "a.top-icono-menu:visible", "a[href*='mostrarOcultaSidebar']:visible",
            "[class*='hamburguesa']:visible", "[class*='hamburger']:visible",
            "[class*='navbar-toggle']:visible", "[class*='menu-toggle']:visible",
            "[class*='sidebar-toggle']:visible", ".fa-bars:visible", ".glyphicon-menu-hamburger:visible"
        };

        var limite = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < limite)
        {
            if (EsPantallaLogin(pagina)) return false;
            if (await pagina.Locator(selectorBuscador).CountAsync() > 0) return true;

            foreach (var selector in selectores)
            {
                var control = pagina.Locator(selector).First;
                if (await control.CountAsync() == 0) continue;
                try
                {
                    await control.ClickAsync(new() { Timeout = 2200 });
                    await pagina.Locator(selectorBuscador).First.WaitForAsync(new()
                    {
                        State = WaitForSelectorState.Visible,
                        Timeout = 2500
                    });
                    return true;
                }
                catch { }
            }
            await Task.Delay(400);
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
                var estrategias = new[]
                {
                    frame.GetByText(texto, new() { Exact = exacto }),
                    frame.Locator("a:visible,button:visible,[role='menuitem']:visible,[role='treeitem']:visible")
                        .Filter(new() { HasText = texto }),
                    frame.Locator($"[aria-label*='{texto}' i]:visible,[title*='{texto}' i]:visible")
                };

                foreach (var candidatos in estrategias)
                {
                    var total = Math.Min(await candidatos.CountAsync(), 30);
                    for (var pasada = 0; pasada < 2; pasada++)
                        for (var i = 0; i < total; i++)
                            if (await IntentarClicMenuAsync(candidatos.Nth(i), pasada)) return true;
                }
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

            var estaEnSidebar = box.X < 430;
            if ((pasada == 0 && !estaEnSidebar) || (pasada == 1 && estaEnSidebar)) return false;

            var clic = candidato.Locator(
                "xpath=ancestor-or-self::*[self::a or self::button or @role='menuitem' or @role='treeitem' or @onclick][1]").First;
            if (await clic.CountAsync() == 0) clic = candidato;

            await clic.ScrollIntoViewIfNeededAsync();
            await clic.ClickAsync(new() { Timeout = 3500 });
            return true;
        }
        catch { return false; }
    }

    private static async Task<bool> EsperarMenuTextoAsync(IPage pagina, IEnumerable<string> textos, int timeoutSegundos)
    {
        var objetivos = textos.Select(Normalizar).ToArray();
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(new() { Timeout = 1500 }));
                    if (objetivos.Any(body.Contains)) return true;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<bool> ClickTextoVisibleAsync(IPage pagina, string texto, bool exacto)
    {
        foreach (var frame in pagina.Frames)
        {
            var candidatos = frame.GetByText(texto, new() { Exact = exacto });
            var total = Math.Min(await candidatos.CountAsync(), 20);
            for (var i = 0; i < total; i++)
            {
                try
                {
                    var candidato = candidatos.Nth(i);
                    if (!await candidato.IsVisibleAsync()) continue;
                    await candidato.ClickAsync(new() { Timeout = 3000 });
                    return true;
                }
                catch { }
            }
        }
        return false;
    }

    private static async Task<EstadoLogin> EsperarLoginOPerfilAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            if (await EsPerfilAutenticadoAsync(pagina)) return EstadoLogin.Correcto;
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return EstadoLogin.Indeterminado;
            await Task.Delay(300);
        }
        return EstadoLogin.Indeterminado;
    }

    private static async Task<EstadoLogin> EsperarPerfilEstableAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(40);
        DateTime? estableDesde = null;
        while (DateTime.UtcNow < limite)
        {
            string body;
            try { body = Normalizar(await pagina.Locator("body").InnerTextAsync()); }
            catch { await Task.Delay(300); continue; }

            if (EsLoginRechazado(body)) return EstadoLogin.Rechazado;
            if (await EsPerfilAutenticadoAsync(pagina) || await EsModuloHistorialAsync(pagina))
            {
                estableDesde ??= DateTime.UtcNow;
                if (DateTime.UtcNow - estableDesde.Value >= TimeSpan.FromSeconds(2)) return EstadoLogin.Correcto;
            }
            else estableDesde = null;

            await Task.Delay(350);
        }
        return EstadoLogin.Indeterminado;
    }

    private static async Task<bool> EsPerfilAutenticadoAsync(IPage pagina)
    {
        if (EsPantallaLogin(pagina)) return false;
        try
        {
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return false;
        }
        catch { }

        // 1. Cabecera con RUC autenticado
        try
        {
            var ruc = pagina.Locator(".sri-ruc-cabecera:visible").First;
            if (await ruc.CountAsync() > 0)
            {
                var textoRuc = (await ruc.InnerTextAsync()).Trim();
                if (textoRuc.Length >= 10 && textoRuc.All(char.IsDigit)) return true;
            }
        }
        catch { }

        // 2. Botón o enlace de Cerrar sesión
        try
        {
            var salir = pagina.Locator("a[href*='salir']:visible, [title*='Cerrar sesi' i]:visible, [aria-label*='Cerrar sesi' i]:visible").First;
            if (await salir.CountAsync() > 0) return true;
        }
        catch { }

        // 3. Portal Angular / SRI en línea
        try
        {
            if (pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase))
            {
                var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
                if (body.Contains("CAMBIO DE CLAVE") || body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") ||
                    body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES"))
                    return true;
            }
        }
        catch { }

        // 4. Módulo de Historial autenticado
        try
        {
            if (pagina.Url.Contains("/seguimiento-tramites-internet/pages/consultaTramitesGeneral.jsf", StringComparison.OrdinalIgnoreCase))
            {
                var tabla = pagina.Locator("[id='frmPrincipal:tblTramites'], [id$='tblTramites']").First;
                if (await tabla.CountAsync() > 0) return true;
            }
        }
        catch { }

        return false;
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

    private static async Task GuardarDiagnosticoAsync(IPage pagina, string carpeta, string nombre)
    {
        var baseNombre = $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Sanitizar(nombre)}";
        try
        {
            await pagina.ScreenshotAsync(new()
            {
                Path = Path.Combine(carpeta, $"{baseNombre}.png"),
                FullPage = true
            });
        }
        catch { }

        try
        {
            await File.WriteAllTextAsync(Path.Combine(carpeta, $"{baseNombre}.html"), await pagina.ContentAsync());
        }
        catch { }
    }

    private static bool EsPantallaLogin(IPage pagina) =>
        pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
        pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);

    private static bool EsLoginRechazado(string body) =>
        body.Contains("CLAVE INVALIDA") || body.Contains("CLAVE INACTIVA") || body.Contains("INTENTO FALLIDO") ||
        body.Contains("CLAVE INCORRECTA") || body.Contains("DATOS INCORRECTOS") ||
        body.Contains("CREDENCIALES INVALIDAS") || body.Contains("USUARIO O CLAVE");

    private static string SoloDigitos(string valor) => new((valor ?? string.Empty).Where(char.IsDigit).ToArray());

    private static string Sanitizar(string valor) =>
        string.Concat((valor ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private static string SanitizarNombreCarpeta(string valor)
    {
        var nombre = Regex.Replace(valor ?? string.Empty, @"\s+", " ").Trim();
        var invalidos = Path.GetInvalidFileNameChars();
        nombre = new string(nombre.Where(c => !invalidos.Contains(c)).ToArray()).Trim().TrimEnd('.');
        if (nombre is "." or "..") return string.Empty;
        return nombre.Length > 120 ? nombre[..120].Trim().TrimEnd('.') : nombre;
    }

    private static string Normalizar(string texto) => (texto ?? string.Empty).Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
        .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");

    public static async Task<bool> CerrarModalesOEncuestasAsync(IPage pagina)
    {
        var cerroAlgo = false;
        try
        {
            foreach (var frame in pagina.Frames)
            {
                // 1. Selectores de botones "X" o de cierre de diálogos/modales PrimeFaces, Angular, Bootstrap, SweetAlert
                var selectoresCierre = new[]
                {
                    ".ui-dialog:visible .ui-dialog-titlebar-close:visible",
                    ".ui-dialog-titlebar-close:visible",
                    ".ui-dialog-titlebar-icon:visible",
                    ".p-dialog:visible .p-dialog-header-close:visible",
                    ".p-dialog-header-close:visible",
                    ".p-dialog-header-icon:visible",
                    ".modal:visible .close:visible",
                    ".modal-header button.close:visible",
                    "button.close:visible",
                    ".swal2-close:visible",
                    "[aria-label*='close' i]:visible",
                    "[aria-label*='cerrar' i]:visible",
                    "[title*='cerrar' i]:visible",
                    "[title*='close' i]:visible",
                    "button.cerrar:visible",
                    "a.cerrar:visible",
                    "span.ui-icon-closethick:visible"
                };

                foreach (var sel in selectoresCierre)
                {
                    try
                    {
                        var elementos = frame.Locator(sel);
                        var count = await elementos.CountAsync();
                        for (var i = 0; i < count; i++)
                        {
                            var elem = elementos.Nth(i);
                            if (await elem.IsVisibleAsync())
                            {
                                Console.WriteLine($"[SRI-HISTORIAL] Modal/encuesta detectado. Cerrando con '{sel}'...");
                                try { await elem.ScrollIntoViewIfNeededAsync(); } catch { }
                                await elem.ClickAsync(new() { Timeout = 2000 });
                                cerroAlgo = true;
                                await Task.Delay(300);
                            }
                        }
                    }
                    catch { }
                }

                // 2. Botones con texto de ignorar / omitir / cerrar / más tarde / no deseo participar
                var textosIgnorar = new[]
                {
                    "Cerrar", "Omitir", "Ignorar", "Ahora no", "Más tarde", "Mas tarde",
                    "No deseo participar", "Cancelar", "No gracias", "Continuar sin calificar", "Entendido"
                };

                foreach (var texto in textosIgnorar)
                {
                    try
                    {
                        var botones = frame.Locator($"button:has-text('{texto}'):visible, a:has-text('{texto}'):visible, input[value='{texto}']:visible");
                        var count = await botones.CountAsync();
                        for (var i = 0; i < count; i++)
                        {
                            var btn = botones.Nth(i);
                            var dentroDeModal = await btn.Locator("xpath=ancestor::*[contains(@class, 'dialog') or contains(@class, 'modal') or contains(@class, 'swal') or contains(@role, 'dialog') or contains(@class, 'encuesta') or contains(@class, 'popup') or contains(@class, 'pop-up')]").CountAsync() > 0;
                            if (dentroDeModal && await btn.IsVisibleAsync())
                            {
                                Console.WriteLine($"[SRI-HISTORIAL] Omitiendo modal/encuesta mediante botón '{texto}'...");
                                try { await btn.ScrollIntoViewIfNeededAsync(); } catch { }
                                await btn.ClickAsync(new() { Timeout = 2000 });
                                cerroAlgo = true;
                                await Task.Delay(300);
                            }
                        }
                    }
                    catch { }
                }
            }
        }
        catch { }

        return cerroAlgo;
    }

    public async ValueTask DisposeAsync()
    {
        if (_contexto is not null) await _contexto.CloseAsync();
        _playwright?.Dispose();
    }
}
