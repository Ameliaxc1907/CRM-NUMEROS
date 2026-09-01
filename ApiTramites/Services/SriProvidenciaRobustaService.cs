using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Flujo individual de prueba para providencias.
/// Navega paso a paso por SRI en Línea y conserva un PDF únicamente cuando
/// el contenido del documento contiene exactamente el número de trámite buscado.
/// En una sola ejecución combina descarga directa, captura de respuesta PDF,
/// popup/visor y lectura de recursos embebidos para evitar tener que repetir a mano.
/// </summary>
public sealed class SriProvidenciaRobustaService : IAsyncDisposable
{
    private readonly string _inicioUrl;
    private readonly string _perfilChrome;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowserContext? _contexto;

    private enum EstadoLogin { Correcto, Rechazado, Indeterminado }

    private sealed record CandidatoProvidencia(
        ILocator Fila,
        ILocator CeldaVistaPrevia,
        string NumeroDocumento,
        DateTime? Fecha,
        string Texto,
        bool MismoAnio);

    public SriProvidenciaRobustaService(string inicioUrl, string perfilChrome, int timeoutSegundos, bool headless)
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
            throw new InvalidOperationException("SriProvidenciaRobustaService no fue inicializado.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-descarga");
        Directory.CreateDirectory(diagnostico);

        var pagina = _contexto.Pages.FirstOrDefault(p => !p.IsClosed) ?? await _contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            Console.WriteLine("[SRI] 1. Abriendo consulta pública...");
            await pagina.GotoAsync(_inicioUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });

            var fechaIngresoTramite = await ObtenerFechaIngresoTramiteAsync(
                pagina, numeroTramite, _timeoutMs);
            if (!fechaIngresoTramite.HasValue)
            {
                await GuardarDiagnosticoNavegacionAsync(
                    pagina, diagnostico, "01-fecha-ingreso-no-encontrada");
                return new(false, false, numeroTramite,
                    Mensaje: "No fue posible obtener la Fecha Ingreso del trámite en la consulta pública del SRI.");
            }

            Console.WriteLine(
                $"[SRI] Fecha ingreso del trámite: {fechaIngresoTramite:dd/MM/yyyy}. " +
                "Solo se revisarán documentos notificados desde esa fecha.");

            if (!await EsPerfilAutenticadoAsync(pagina))
            {
                Console.WriteLine("[SRI] 2. Abriendo Iniciar sesión...");
                if (!await ClickTextoVisibleAsync(pagina, "Iniciar sesión", false) &&
                    !await ClickTextoVisibleAsync(pagina, "Iniciar sesion", false))
                {
                    var acceso = pagina.Locator("[title*='Iniciar sesi' i]:visible,[aria-label*='Iniciar sesi' i]:visible").First;
                    if (await acceso.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se encontró Iniciar sesión.");
                    await acceso.ClickAsync();
                }

                var entrada = await EsperarLoginOPerfilAsync(pagina);
                if (entrada != EstadoLogin.Correcto)
                {
                    if (!await EsperarFormularioLoginAsync(pagina))
                        return new(false, false, numeroTramite, Mensaje: $"No apareció el login. URL: {pagina.Url}");

                    var inputs = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
                    var password = pagina.Locator("input[type='password']:visible").First;
                    if (await inputs.CountAsync() == 0 || await password.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se identificaron usuario/clave. No se envió el login.");

                    await inputs.First.FillAsync(usuario);
                    await password.FillAsync(clave);

                    var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible").First;
                    if (await ingresar.CountAsync() == 0)
                        ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;
                    if (await ingresar.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se encontró el botón Ingresar.");

                    // Un solo envío de clave por ejecución.
                    await ingresar.ClickAsync();
                    var login = await EsperarPerfilEstableAsync(pagina);
                    if (login == EstadoLogin.Rechazado)
                        return new(false, false, numeroTramite, Mensaje: "El SRI rechazó la autenticación. No se reintentó la clave.");
                    if (login != EstadoLogin.Correcto)
                        return new(false, false, numeroTramite, Mensaje: $"No se confirmó el perfil autenticado. URL: {pagina.Url}");
                }
            }

            Console.WriteLine("[SRI] 3. Perfil autenticado.");
            await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "03-perfil-autenticado");
            if (!await AbrirSidebarAsync(pagina))
            {
                await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "04-sidebar-no-abre");
                return new(true, false, numeroTramite, Mensaje: "No se pudo abrir el menú lateral.");
            }

            Console.WriteLine("[SRI] 4. Trámites y Notificaciones...");
            if (!await ClickMenuTextoAsync(pagina, "Trámites y Notificaciones", false))
            {
                await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "04-no-tramites-notificaciones");
                return new(true, false, numeroTramite, Mensaje: "No se encontró Trámites y Notificaciones.");
            }
            if (!await EsperarMenuTextoAsync(pagina, new[] { "Notificaciones" }, 12))
            {
                await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "04-submenu-no-carga");
                return new(true, false, numeroTramite, Mensaje: "El submenú Notificaciones no terminó de cargar.");
            }

            Console.WriteLine("[SRI] 5. Notificaciones...");
            if (!await ClickMenuTextoAsync(pagina, "Notificaciones", true))
            {
                await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "05-no-notificaciones");
                return new(true, false, numeroTramite, Mensaje: "No se encontró Notificaciones.");
            }

            Console.WriteLine("[SRI] 6. Documentos notificados electrónicamente...");
            var paginaDocumentos = await AbrirDocumentosDesdeMenuAsync(_contexto, pagina);
            if (paginaDocumentos is null)
            {
                await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "06-no-documentos-notificados");
                return new(true, false, numeroTramite, Mensaje: "El módulo de documentos no terminó de cargar.");
            }

            pagina = paginaDocumentos;
            pagina.SetDefaultTimeout(_timeoutMs);
            await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "07-documentos-notificados");
            var frame = await ResolverFrameDocumentosAsync(pagina);
            if (frame is null)
            {
                await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "07-tabla-no-aparece");
                return new(true, false, numeroTramite, Mensaje: "No se encontró la tabla Consulta de Documentos.");
            }

            var descargados = new List<DocumentoTramiteDescargado>();
            var revisados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var tablasDocumentos = await ObtenerTablasDocumentosAsync(frame);

            if (tablasDocumentos.Count == 0)
                return new(true, false, numeroTramite,
                    Mensaje: "No se detectaron tablas con Número de Documento y Vista Previa.");

            var nombreCliente = await ObtenerNombreClienteAsync(frame, tablasDocumentos);
            var nombreCarpetaCliente = SanitizarNombreCarpeta(nombreCliente);
            if (string.IsNullOrWhiteSpace(nombreCarpetaCliente))
                return new(true, false, numeroTramite,
                    Mensaje: "Se abrió la consulta, pero no fue posible leer el nombre completo del cliente en el SRI.");

            var carpetaCliente = Path.Combine(carpetaDestino, nombreCarpetaCliente);
            Directory.CreateDirectory(carpetaCliente);
            Console.WriteLine($"[SRI] Carpeta del cliente: {carpetaCliente}");

            for (var indiceTabla = 0; indiceTabla < tablasDocumentos.Count; indiceTabla++)
            {
                var idTabla = tablasDocumentos[indiceTabla];
                var paginaTabla = 1;
                Console.WriteLine($"[SRI] Revisando tabla {indiceTabla + 1}/{tablasDocumentos.Count}: {idTabla}.");

                while (paginaTabla <= 50)
                {
                    var candidatos = await ObtenerCandidatosAsync(
                        frame, numeroTramite, idTabla, fechaIngresoTramite.Value);
                    await GuardarCandidatosAsync(
                        candidatos, diagnostico, numeroTramite, idTabla, indiceTabla + 1, paginaTabla);
                    Console.WriteLine(
                        $"[SRI] Tabla {indiceTabla + 1}, página {paginaTabla}: " +
                        $"{candidatos.Count} providencia(s)/resolución(es) candidata(s).");

                    foreach (var candidato in candidatos.Where(x => revisados.Add(x.NumeroDocumento)))
                    {
                        var tipo = Normalizar(candidato.Texto).Contains("RESOLUCION")
                            ? "RESOLUCIÓN"
                            : "PROVIDENCIA";
                        Console.WriteLine($"[SRI] Probando {tipo} {candidato.NumeroDocumento} ({candidato.Fecha:dd/MM/yyyy})...");

                        var nombre = SanitizarNombre(candidato.NumeroDocumento);
                        var rutaFinal = Path.Combine(carpetaCliente, $"{nombre}.pdf");
                        if (File.Exists(rutaFinal) && new FileInfo(rutaFinal).Length >= 500 &&
                            PdfArchivoContieneTramite(rutaFinal, numeroTramite))
                        {
                            descargados.Add(new(tipo, candidato.NumeroDocumento, rutaFinal, candidato.Fecha));
                            Console.WriteLine("[SRI]   OK: el PDF ya existía y volvió a validarse contra el trámite.");
                            continue;
                        }

                        var bytes = await CapturarPdfRobustoAsync(
                            _contexto,
                            pagina,
                            candidato.CeldaVistaPrevia,
                            candidato.NumeroDocumento,
                            diagnostico);

                        if (bytes is null || !EsPdf(bytes))
                        {
                            Console.WriteLine("[SRI]   No se obtuvo un PDF válido de esa fila.");
                            continue;
                        }

                        // La validación se hace ANTES de guardar el documento definitivo.
                        var contieneTramite = PdfContieneTramite(bytes, numeroTramite, out var textoExtraido);
                        if (!contieneTramite)
                        {
                            Console.WriteLine("[SRI]   PDF descartado: no pertenece al trámite buscado.");
                            await RegistrarRechazoAsync(
                                diagnostico, candidato.NumeroDocumento, numeroTramite, bytes.Length, textoExtraido);
                            continue;
                        }

                        await File.WriteAllBytesAsync(rutaFinal, bytes);

                        // Segunda validación sobre el archivo efectivamente guardado.
                        if (!File.Exists(rutaFinal) || new FileInfo(rutaFinal).Length < 500 ||
                            !PdfArchivoContieneTramite(rutaFinal, numeroTramite))
                        {
                            try { File.Delete(rutaFinal); } catch { }
                            continue;
                        }

                        descargados.Add(new(tipo, candidato.NumeroDocumento, rutaFinal, candidato.Fecha));
                        Console.WriteLine($"[SRI]   OK: {tipo.ToLowerInvariant()} validada contra trámite {numeroTramite}.");
                    }

                    if (!await AvanzarPaginaDocumentosAsync(frame, idTabla)) break;
                    paginaTabla++;
                }
            }

            if (descargados.Count == 0)
                return new(true, false, numeroTramite,
                    Mensaje: $"Se revisaron {revisados.Count} providencia(s)/resolución(es), pero ninguna contenía el trámite indicado.");

            var principal = descargados.FirstOrDefault(x => x.Tipo == "PROVIDENCIA") ?? descargados.First();
            var totalProvidencias = descargados.Count(x => x.Tipo == "PROVIDENCIA");
            var totalResoluciones = descargados.Count(x => x.Tipo == "RESOLUCIÓN");

            return new(true, true, numeroTramite,
                NumeroProvidencia: principal.NumeroDocumento,
                RutaPdf: principal.RutaPdf,
                FechaNotificacion: principal.FechaNotificacion,
                Mensaje: $"Se descargaron y validaron {totalProvidencias} providencia(s) y {totalResoluciones} resolución(es) relacionadas con el trámite.")
            {
                Documentos = descargados
            };
        }
        catch (PlaywrightException ex)
        {
            try { await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "error-playwright"); } catch { }
            return new(false, false, numeroTramite, Mensaje: $"Error de navegación SRI: {ex.Message}");
        }
        catch (Exception ex)
        {
            try { await GuardarDiagnosticoNavegacionAsync(pagina, diagnostico, "error-general"); } catch { }
            return new(false, false, numeroTramite, Mensaje: $"Error buscando providencia: {ex.Message}");
        }
    }

    private static async Task<byte[]?> CapturarPdfRobustoAsync(
        IBrowserContext contexto,
        IPage pagina,
        ILocator celdaVistaPrevia,
        string numeroDocumento,
        string diagnostico)
    {
        // Para el usuario sigue siendo un único intento/ejecución. Internamente hacemos
        // hasta tres estrategias de captura sin relogin ni intervención manual.
        for (var intento = 1; intento <= 3; intento++)
        {
            var tcsRespuesta = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            EventHandler<IResponse>? respuestaHandler = null;
            EventHandler<IDialog>? dialogHandler = null;

            respuestaHandler = async (_, response) =>
            {
                try
                {
                    if (!response.Ok) return;
                    var contentType = await response.HeaderValueAsync("content-type") ?? string.Empty;
                    var parecePdf = contentType.Contains("application/pdf", StringComparison.OrdinalIgnoreCase) ||
                                    response.Url.Contains(".pdf", StringComparison.OrdinalIgnoreCase) ||
                                    response.Url.Contains("visual", StringComparison.OrdinalIgnoreCase) ||
                                    response.Url.Contains("document", StringComparison.OrdinalIgnoreCase);
                    if (!parecePdf) return;

                    var body = await response.BodyAsync();
                    if (EsPdf(body))
                        tcsRespuesta.TrySetResult(body);
                }
                catch { }
            };

            dialogHandler = async (_, dialog) =>
            {
                try
                {
                    var mensaje = Normalizar(dialog.Message);
                    if (mensaje.Contains("DESCARG") || mensaje.Contains("DOCUMENT") || mensaje.Contains("PDF"))
                        await dialog.AcceptAsync();
                    else
                        await dialog.DismissAsync();
                }
                catch { }
            };

            contexto.Response += respuestaHandler;
            contexto.Dialog += dialogHandler;

            var paginasAntes = contexto.Pages.Where(p => !p.IsClosed).ToList();
            try
            {
                var clic = await ResolverControlVistaPreviaAsync(celdaVistaPrevia);
                if (clic is null)
                    return null;

                // El JSF del SRI envía la vista previa usando el formulario principal.
                // Forzamos una pestaña temporal para no perder la tabla ni su paginación.
                try
                {
                    await celdaVistaPrevia.EvaluateAsync(@"celda => {
                        const form = celda.closest('form');
                        if (form) form.target = '_blank';
                    }");
                }
                catch { }

                byte[]? desdeDownload = null;
                try
                {
                    var download = await pagina.RunAndWaitForDownloadAsync(
                        async () => await clic.ClickAsync(new LocatorClickOptions { Timeout = 5000 }),
                        new PageRunAndWaitForDownloadOptions { Timeout = 9000 });

                    var temporal = await download.PathAsync();
                    if (!string.IsNullOrWhiteSpace(temporal) && File.Exists(temporal))
                    {
                        var bytes = await File.ReadAllBytesAsync(temporal);
                        if (EsPdf(bytes)) desdeDownload = bytes;
                    }
                }
                catch (TimeoutException)
                {
                    // Normal cuando la vista previa abre inline o en popup.
                }
                catch (PlaywrightException)
                {
                    // Continuamos con captura de red/popup.
                }

                if (desdeDownload is not null)
                    return desdeDownload;

                var completada = await Task.WhenAny(tcsRespuesta.Task, Task.Delay(3500));
                if (completada == tcsRespuesta.Task && tcsRespuesta.Task.IsCompletedSuccessfully)
                    return await tcsRespuesta.Task;

                // Si se abrió un popup/visor, intentamos obtener el recurso desde esa página.
                var nuevas = contexto.Pages.Where(p => !p.IsClosed && !paginasAntes.Contains(p)).ToList();
                foreach (var nueva in nuevas.AsEnumerable().Reverse())
                {
                    var bytes = await IntentarExtraerPdfDePaginaAsync(contexto, nueva);
                    if (bytes is not null) return bytes;
                }

                // También puede haberse abierto el visor en la misma pestaña o en un iframe.
                var bytesPagina = await IntentarExtraerPdfDePaginaAsync(contexto, pagina);
                if (bytesPagina is not null) return bytesPagina;

                await File.AppendAllTextAsync(
                    Path.Combine(diagnostico, "intentos-descarga.txt"),
                    $"{DateTime.Now:O} | {numeroDocumento} | intento={intento} | sin PDF capturado{Environment.NewLine}");

                // Cerrar solo popups nuevos para volver a la tabla antes del reintento interno.
                foreach (var nueva in nuevas)
                {
                    try { await nueva.CloseAsync(); } catch { }
                }

                await Task.Delay(700);
            }
            finally
            {
                contexto.Response -= respuestaHandler;
                contexto.Dialog -= dialogHandler;
                foreach (var nueva in contexto.Pages.Where(p => !p.IsClosed && !paginasAntes.Contains(p)))
                {
                    try { await nueva.CloseAsync(); } catch { }
                }
            }
        }

        return null;
    }

    private static async Task<ILocator?> ResolverControlVistaPreviaAsync(ILocator celda)
    {
        var controles = celda.Locator("a:visible,button:visible,input[type='button']:visible,input[type='submit']:visible,img:visible");
        var total = await controles.CountAsync();
        if (total == 0) return null;

        // Priorizamos explícitamente PDF/Adobe/Vista. La columna ya es la correcta,
        // por lo que no tocamos jamás el icono P7M de la columna Descarga.
        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = await DescriptorAsync(control);
            if (!descriptor.Contains("PDF") && !descriptor.Contains("ADOBE") && !descriptor.Contains("VISTA"))
                continue;

            return await ConvertirImgAControlClicableAsync(control);
        }

        return await ConvertirImgAControlClicableAsync(controles.First);
    }

    private static async Task<ILocator> ConvertirImgAControlClicableAsync(ILocator control)
    {
        try
        {
            var tag = await control.EvaluateAsync<string>("el => el.tagName");
            if (string.Equals(tag, "IMG", StringComparison.OrdinalIgnoreCase))
            {
                var padre = control.Locator("xpath=ancestor::a[1]");
                if (await padre.CountAsync() > 0) return padre.First;
            }
        }
        catch { }
        return control;
    }

    private static async Task<byte[]?> IntentarExtraerPdfDePaginaAsync(IBrowserContext contexto, IPage pagina)
    {
        try { await pagina.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new() { Timeout = 2500 }); } catch { }

        // 1) URL http(s) de la propia página/visor. BrowserContext.APIRequest comparte cookies.
        if (pagina.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            var bytes = await DescargarUrlConSesionAsync(contexto, pagina.Url);
            if (bytes is not null) return bytes;
        }

        // 2) Recursos embed/object/iframe del visor.
        foreach (var selectorAtributo in new[]
        {
            (Selector: "embed[src]", Atributo: "src"),
            (Selector: "object[data]", Atributo: "data"),
            (Selector: "iframe[src]", Atributo: "src")
        })
        {
            var elementos = pagina.Locator(selectorAtributo.Selector);
            var total = Math.Min(await elementos.CountAsync(), 12);
            for (var i = 0; i < total; i++)
            {
                var valor = await elementos.Nth(i).GetAttributeAsync(selectorAtributo.Atributo);
                if (string.IsNullOrWhiteSpace(valor)) continue;
                var absoluta = ResolverUrl(pagina.Url, valor);
                if (absoluta is null) continue;

                if (absoluta.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
                {
                    var blob = await ExtraerBlobComoPdfAsync(pagina, absoluta);
                    if (blob is not null) return blob;
                }
                else if (absoluta.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    var bytes = await DescargarUrlConSesionAsync(contexto, absoluta);
                    if (bytes is not null) return bytes;
                }
            }
        }

        // 3) Si la propia pestaña es blob:, leerla desde el navegador.
        if (pagina.Url.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
            return await ExtraerBlobComoPdfAsync(pagina, pagina.Url);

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
            finally
            {
                await respuesta.DisposeAsync();
            }
        }
        catch
        {
            return null;
        }
    }

    private static async Task<byte[]?> ExtraerBlobComoPdfAsync(IPage pagina, string blobUrl)
    {
        try
        {
            var base64 = await pagina.EvaluateAsync<string>(@"async url => {
                const r = await fetch(url);
                const a = new Uint8Array(await r.arrayBuffer());
                let binary = '';
                const chunk = 0x8000;
                for (let i = 0; i < a.length; i += chunk) {
                    binary += String.fromCharCode(...a.subarray(i, i + chunk));
                }
                return btoa(binary);
            }", blobUrl);

            if (string.IsNullOrWhiteSpace(base64)) return null;
            var bytes = Convert.FromBase64String(base64);
            return EsPdf(bytes) ? bytes : null;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<List<string>> ObtenerTablasDocumentosAsync(IFrame frame)
    {
        var resultado = new List<string>();
        var tablas = frame.Locator("table[id]");
        var total = await tablas.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var tabla = tablas.Nth(i);
            var encabezados = tabla.Locator(":scope > thead > tr > th");
            if (await encabezados.CountAsync() == 0) continue;

            var textos = new List<string>();
            var totalEncabezados = await encabezados.CountAsync();
            for (var h = 0; h < totalEncabezados; h++)
                textos.Add(Normalizar(await encabezados.Nth(h).InnerTextAsync()));

            if (!textos.Any(x => x.Contains("NUMERO") && x.Contains("DOCUMENT")) ||
                !textos.Any(x => x.Contains("VISTA PREVIA") && x.Contains("DOCUMENT")))
                continue;

            var id = await tabla.GetAttributeAsync("id");
            if (!string.IsNullOrWhiteSpace(id)) resultado.Add(id);
        }

        return resultado.Distinct(StringComparer.Ordinal).ToList();
    }

    private static async Task<DateTime?> ObtenerFechaIngresoTramiteAsync(
        IPage pagina,
        string numeroTramite,
        int timeoutMs)
    {
        var input = pagina.GetByLabel("Número de Trámite", new() { Exact = false }).First;
        if (await input.CountAsync() == 0)
            input = pagina.Locator("input[type='text']:visible").Last;
        if (await input.CountAsync() == 0) return null;

        await input.FillAsync(numeroTramite);

        var consultar = pagina.GetByRole(AriaRole.Button, new()
        {
            Name = "Consultar",
            Exact = false
        }).First;
        if (await consultar.CountAsync() == 0)
            consultar = pagina.Locator(
                "input[type='submit'][value*='Consultar' i],button:has-text('Consultar')").First;
        if (await consultar.CountAsync() == 0) return null;

        await consultar.ClickAsync();

        var limite = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < limite)
        {
            var filas = pagina.Locator("table tr");
            var totalFilas = await filas.CountAsync();
            for (var i = 0; i < totalFilas; i++)
            {
                var fila = filas.Nth(i);
                var celdas = fila.Locator("td,th");
                if (await celdas.CountAsync() < 2) continue;

                var etiqueta = Normalizar(await celdas.First.InnerTextAsync());
                if (!etiqueta.Contains("FECHA INGRESO")) continue;

                var fecha = ExtraerFecha(await fila.InnerTextAsync());
                if (fecha.HasValue) return fecha.Value.Date;
            }

            var textoPagina = await pagina.Locator("body").InnerTextAsync();
            var coincidencia = Regex.Match(
                Normalizar(textoPagina),
                @"FECHA\s+INGRESO[^0-9]{0,80}(\d{1,2}/\d{1,2}/\d{4})");
            if (coincidencia.Success &&
                DateTime.TryParseExact(
                    coincidencia.Groups[1].Value,
                    new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var fechaPagina))
                return fechaPagina.Date;

            await Task.Delay(350);
        }

        return null;
    }

    private static async Task<string> ObtenerNombreClienteAsync(
        IFrame frame,
        IReadOnlyList<string> tablasDocumentos)
    {
        var cabeceras = frame.Locator(
            ".sri-razon-social-cabecera,[class*='razon-social' i],[class*='razonsocial' i]");
        var totalCabeceras = await cabeceras.CountAsync();
        for (var i = 0; i < totalCabeceras; i++)
        {
            var nombre = Regex.Replace(await cabeceras.Nth(i).InnerTextAsync(), @"\s+", " ").Trim();
            if (!string.IsNullOrWhiteSpace(nombre)) return nombre;
        }

        foreach (var idTabla in tablasDocumentos)
        {
            var tabla = frame.Locator($"table[id='{idTabla}']").First;
            var encabezados = tabla.Locator(":scope > thead > tr > th");
            var indiceRazonSocial = -1;
            var totalEncabezados = await encabezados.CountAsync();

            for (var i = 0; i < totalEncabezados; i++)
            {
                var texto = Normalizar(await encabezados.Nth(i).InnerTextAsync());
                if (texto.Contains("RAZON") && texto.Contains("SOCIAL"))
                {
                    indiceRazonSocial = i;
                    break;
                }
            }

            if (indiceRazonSocial < 0) continue;

            var filas = tabla.Locator(":scope > tbody > tr");
            var totalFilas = await filas.CountAsync();
            for (var i = 0; i < totalFilas; i++)
            {
                var celdas = filas.Nth(i).Locator(":scope > td");
                if (await celdas.CountAsync() <= indiceRazonSocial) continue;

                var nombre = Regex.Replace(
                    await celdas.Nth(indiceRazonSocial).InnerTextAsync(), @"\s+", " ").Trim();
                if (!string.IsNullOrWhiteSpace(nombre)) return nombre;
            }
        }

        return string.Empty;
    }

    private static async Task<List<CandidatoProvidencia>> ObtenerCandidatosAsync(
        IFrame frame,
        string numeroTramite,
        string idTabla,
        DateTime fechaIngresoTramite)
    {
        var resultado = new List<CandidatoProvidencia>();
        var anioTramite = ExtraerAnio(numeroTramite);
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        if (await tabla.CountAsync() == 0) return resultado;

        var encabezados = tabla.Locator(":scope > thead > tr > th");
        var totalEncabezados = await encabezados.CountAsync();
        var indiceVista = -1;
        var indiceFechaNotificacion = -1;
        for (var h = 0; h < totalEncabezados; h++)
        {
            var texto = Normalizar(await encabezados.Nth(h).InnerTextAsync());
            if (texto.Contains("VISTA PREVIA") && texto.Contains("DOCUMENT"))
                indiceVista = h;
            if (texto.Contains("FECHA") && texto.Contains("NOTIFICACION"))
                indiceFechaNotificacion = h;
        }

        if (indiceVista < 0 || indiceFechaNotificacion < 0) return resultado;

        var filas = tabla.Locator(":scope > tbody > tr");
        var totalFilas = await filas.CountAsync();
        for (var f = 0; f < totalFilas; f++)
        {
            var fila = filas.Nth(f);
            var textoFila = (await fila.InnerTextAsync()).Trim();
            var celdas = fila.Locator(":scope > td");
            var totalCeldas = await celdas.CountAsync();
            if (totalCeldas <= indiceVista || totalCeldas <= indiceFechaNotificacion) continue;

            var tipoFila = Regex.Replace(
                Normalizar(await celdas.First.InnerTextAsync()), @"\s+", " ");
            var esDocumentoPermitido = tipoFila is
                "PROVIDENCIA CONTESTACIONES TRAMITES" or
                "RESOLUCION CONTESTACIONES TRAMITES" or
                "RESOLUCION DE RECLAMO" or
                "PROVIDENCIA DE REQUERIMIENTO DE INFORMACION";
            if (!esDocumentoPermitido) continue;

            var numero = await ExtraerNumeroDocumentoAsync(fila);
            if (string.IsNullOrWhiteSpace(numero)) continue;

            var fecha = ExtraerFecha(await celdas.Nth(indiceFechaNotificacion).InnerTextAsync());
            if (!fecha.HasValue || fecha.Value.Date < fechaIngresoTramite.Date) continue;

            var mismoAnio = !string.IsNullOrWhiteSpace(anioTramite) &&
                            string.Equals(anioTramite, ExtraerAnio(numero), StringComparison.Ordinal);

            resultado.Add(new(
                fila,
                celdas.Nth(indiceVista),
                numero,
                fecha,
                textoFila,
                mismoAnio));
        }

        // Solo es una prioridad, nunca una validación final. La relación definitiva
        // siempre se comprueba leyendo el número de trámite dentro del PDF.
        return resultado
            .OrderByDescending(x => x.MismoAnio)
            .ThenByDescending(x => x.Fecha ?? DateTime.MinValue)
            .ToList();
    }

    private static async Task<bool> AvanzarPaginaDocumentosAsync(IFrame frame, string idTabla)
    {
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        if (await tabla.CountAsync() == 0) return false;

        var paginador = tabla.Locator(":scope > tfoot .rich-datascr").First;
        if (await paginador.CountAsync() == 0) return false;

        var paginaAnterior = string.Empty;
        try { paginaAnterior = (await paginador.Locator("td.rich-datascr-act").First.InnerTextAsync()).Trim(); }
        catch { }

        var siguiente = int.TryParse(paginaAnterior, out var numeroPagina)
            ? paginador.Locator("td.rich-datascr-inact").Filter(new() { HasText = (numeroPagina + 1).ToString() }).First
            : paginador.Locator("xpath=.//td[contains(@class,'rich-datascr-button') and " +
                                "not(contains(@class,'rich-datascr-button-dsbld'))][.//a[normalize-space(.)='»']]").First;

        if (await siguiente.CountAsync() == 0 || !await siguiente.IsVisibleAsync())
        {
            siguiente = paginador.Locator(
                "xpath=.//td[contains(@class,'rich-datascr-button') and " +
                "not(contains(@class,'rich-datascr-button-dsbld'))][.//a[normalize-space(.)='»']]").First;
        }
        if (await siguiente.CountAsync() == 0 || !await siguiente.IsVisibleAsync()) return false;

        var primeraFilaAnterior = string.Empty;
        try
        {
            primeraFilaAnterior = await tabla.Locator(":scope > tbody > tr").First.InnerTextAsync();
        }
        catch { }

        try
        {
            await siguiente.ClickAsync(new() { Timeout = 4000 });
        }
        catch (PlaywrightException)
        {
            // RichFaces reemplaza el paginador durante el AJAX y puede desmontar
            // el nodo antes de que ClickAsync confirme el evento.
        }

        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            try
            {
                var tablaActual = frame.Locator($"table[id='{idTabla}']").First;
                var paginadorActual = tablaActual.Locator(":scope > tfoot .rich-datascr").First;
                var paginaActual = (await paginadorActual.Locator("td.rich-datascr-act").First.InnerTextAsync()).Trim();
                if (!string.IsNullOrWhiteSpace(paginaActual) && paginaActual != paginaAnterior)
                    return true;

                var primeraFilaActual = await tablaActual.Locator(":scope > tbody > tr").First.InnerTextAsync();
                if (!string.IsNullOrWhiteSpace(primeraFilaAnterior) && primeraFilaActual != primeraFilaAnterior)
                    return true;
            }
            catch { }
            await Task.Delay(300);
        }

        return false;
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

    private static bool PdfContieneTramite(byte[] bytes, string numeroTramite, out string textoExtraido)
    {
        textoExtraido = string.Empty;
        var temporal = Path.Combine(Path.GetTempPath(), $"sri-{Guid.NewGuid():N}.pdf");
        try
        {
            File.WriteAllBytes(temporal, bytes);
            textoExtraido = ExtraerTextoPdf(temporal);
            return ContieneTramite(textoExtraido, numeroTramite);
        }
        catch
        {
            return false;
        }
        finally
        {
            try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
        }
    }

    private static bool PdfArchivoContieneTramite(string ruta, string numeroTramite) =>
        ContieneTramite(ExtraerTextoPdf(ruta), numeroTramite);

    private static string ExtraerTextoPdf(string ruta)
    {
        var sb = new StringBuilder();
        try
        {
            using var pdf = PdfDocument.Open(ruta);
            foreach (var pagina in pdf.GetPages())
            {
                sb.AppendLine(pagina.Text);
                if (sb.Length > 300_000) break;
            }
        }
        catch { }
        return sb.ToString();
    }

    private static bool ContieneTramite(string textoPdf, string numeroTramite)
    {
        var texto = SoloAlfanumerico(textoPdf);
        var tramite = SoloAlfanumerico(numeroTramite);
        return tramite.Length >= 12 && texto.Contains(tramite, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task RegistrarRechazoAsync(
        string diagnostico,
        string numeroDocumento,
        string numeroTramite,
        int bytes,
        string texto)
    {
        var muestra = Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim();
        if (muestra.Length > 180) muestra = muestra[..180];
        await File.AppendAllTextAsync(
            Path.Combine(diagnostico, "pdf-rechazados.txt"),
            $"{DateTime.Now:O} | doc={numeroDocumento} | tramite={numeroTramite} | bytes={bytes} | texto={muestra}{Environment.NewLine}");
    }

    private static async Task GuardarCandidatosAsync(
        IEnumerable<CandidatoProvidencia> candidatos,
        string diagnostico,
        string tramite,
        string idTabla,
        int indiceTabla,
        int pagina)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"TRAMITE BUSCADO: {tramite}");
        sb.AppendLine($"TABLA: {idTabla}");
        sb.AppendLine($"PAGINA: {pagina}");
        foreach (var c in candidatos)
            sb.AppendLine($"prioridadAnio={c.MismoAnio} | {c.Fecha:dd/MM/yyyy} | {c.NumeroDocumento} | {c.Texto.Replace(Environment.NewLine, " | ")}");
        await File.WriteAllTextAsync(
            Path.Combine(diagnostico, $"candidatos-tabla-{indiceTabla:00}-pagina-{pagina:00}.txt"),
            sb.ToString());
    }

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
                    try
                    {
                        await pagina.Locator(selectorBuscador).First.WaitForAsync(new()
                        {
                            State = WaitForSelectorState.Visible,
                            Timeout = 2500
                        });
                        return true;
                    }
                    catch (TimeoutException) { }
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
                    {
                        for (var i = 0; i < total; i++)
                            if (await IntentarClicMenuAsync(candidatos.Nth(i), pasada))
                                return true;
                    }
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

    private static async Task<bool> EsperarMenuTextoAsync(
        IPage pagina,
        IEnumerable<string> textos,
        int timeoutSegundos)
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
                if (await EsperarMenuTextoAsync(pagina,
                        new[] { texto, "Documentos notificados electronicamente" }, 8) &&
                    (await ClickMenuTextoAsync(pagina, texto, false) ||
                     await ClickMenuTextoAsync(pagina, "Documentos notificados electronicamente", false)))
                    return true;

                await buscador.FillAsync(string.Empty);
            }
            catch { }
        }
        return false;
    }

    private static async Task<IPage?> AbrirDocumentosDesdeMenuAsync(IBrowserContext contexto, IPage pagina)
    {
        var textos = new[]
        {
            "Documentos notificados electrónicamente",
            "Documentos notificados electronicamente"
        };

        var aparecio = await EsperarMenuTextoAsync(pagina, textos, 12);
        var clic = aparecio &&
                   (await ClickMenuTextoAsync(pagina, textos[0], false) ||
                    await ClickMenuTextoAsync(pagina, textos[1], false));

        if (!clic)
        {
            // Angular puede desmontar el nodo durante ClickAsync. En ese caso Playwright
            // informa fallo aunque la navegación ya se haya iniciado.
            var moduloYaAbierto = await EsperarModuloDocumentosAsync(contexto, pagina, 6);
            if (moduloYaAbierto is not null) return moduloYaAbierto;

            clic = await BuscarServicioYClicarAsync(pagina, textos[0]);
        }

        if (!clic) return null;

        var modulo = await EsperarModuloDocumentosAsync(contexto, pagina, 25);
        if (modulo is not null) return modulo;

        // Un segundo intento sin relogin cubre cuando la primera animación del menú
        // absorbe el clic antes de que Angular termine de asociar el enlace.
        if (!await AbrirSidebarAsync(pagina)) return null;
        if (!await BuscarServicioYClicarAsync(pagina, textos[0])) return null;
        return await EsperarModuloDocumentosAsync(contexto, pagina, 25);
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
                    await c.ClickAsync(new() { Timeout = 3000 });
                    return true;
                }
                catch { }
            }
        }
        return false;
    }

    private static async Task<IPage?> EsperarModuloDocumentosAsync(
        IBrowserContext contexto,
        IPage original,
        int timeoutSegundos = 25)
    {
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var p in contexto.Pages.Where(x => !x.IsClosed).Reverse())
            {
                if (EsPantallaLogin(p)) continue;
                try
                {
                    var body = Normalizar(await p.Locator("body").InnerTextAsync());
                    if (body.Contains("CONSULTA DE DOCUMENTOS") && body.Contains("VISTA PREVIA DEL DOCUMENTO")) return p;
                }
                catch { }
            }
            if (EsPantallaLogin(original)) return null;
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
                    if (body.Contains("NUMERO DE DOCUMENTO") && body.Contains("VISTA PREVIA DEL DOCUMENTO") &&
                        await frame.Locator("table").CountAsync() > 0) return frame;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return null;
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
            if (await EsPerfilAutenticadoAsync(pagina))
            {
                estableDesde ??= DateTime.UtcNow;
                if (DateTime.UtcNow - estableDesde.Value >= TimeSpan.FromSeconds(4)) return EstadoLogin.Correcto;
            }
            else estableDesde = null;

            await Task.Delay(350);
        }
        return EstadoLogin.Indeterminado;
    }

    private static async Task<bool> EsPerfilAutenticadoAsync(IPage pagina)
    {
        if (EsPantallaLogin(pagina)) return false;
        if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return false;
        if (!pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            return body.Contains("CAMBIO DE CLAVE") || body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") ||
                   body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES");
        }
        catch { return false; }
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
        body.Contains("CLAVE INVALIDA") || body.Contains("CLAVE INACTIVA") || body.Contains("INTENTO FALLIDO") ||
        body.Contains("CLAVE INCORRECTA") || body.Contains("DATOS INCORRECTOS") ||
        body.Contains("CREDENCIALES INVALIDAS") || body.Contains("USUARIO O CLAVE");

    private static async Task<string> DescriptorAsync(ILocator control)
    {
        var partes = new List<string>();
        foreach (var atributo in new[] { "title", "alt", "aria-label", "src", "href", "onclick" })
        {
            try
            {
                var v = await control.GetAttributeAsync(atributo);
                if (!string.IsNullOrWhiteSpace(v)) partes.Add(v);
            }
            catch { }
        }
        return Normalizar(string.Join(" ", partes));
    }

    private static string? ResolverUrl(string baseUrl, string valor)
    {
        try
        {
            if (valor.StartsWith("blob:", StringComparison.OrdinalIgnoreCase)) return valor;
            if (Uri.TryCreate(valor, UriKind.Absolute, out var absoluta)) return absoluta.ToString();
            if (Uri.TryCreate(new Uri(baseUrl), valor, out var relativa)) return relativa.ToString();
        }
        catch { }
        return null;
    }

    private static string ExtraerAnio(string valor)
    {
        var m = Regex.Match(valor ?? string.Empty, @"20\d{2}");
        return m.Success ? m.Value : string.Empty;
    }

    private static DateTime? ExtraerFecha(string texto)
    {
        var match = Regex.Match(texto, @"\b\d{1,2}/\d{1,2}/\d{4}\b");
        if (!match.Success) return null;
        return DateTime.TryParseExact(match.Value,
            new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;
    }

    private static bool EsPdf(byte[]? bytes) =>
        bytes is { Length: > 500 } && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' &&
        bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    private static string SanitizarNombre(string valor) =>
        string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private static string SanitizarNombreCarpeta(string valor)
    {
        var nombre = Regex.Replace(valor ?? string.Empty, @"\s+", " ").Trim();
        var invalidos = Path.GetInvalidFileNameChars();
        nombre = new string(nombre.Where(c => !invalidos.Contains(c)).ToArray()).Trim().TrimEnd('.');

        if (nombre is "." or "..") return string.Empty;
        if (nombre.Length > 120) nombre = nombre[..120].Trim().TrimEnd('.');
        return nombre;
    }

    private static string SoloAlfanumerico(string valor) =>
        new((valor ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());

    private static string Normalizar(string texto) => (texto ?? string.Empty).Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
        .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");

    private static async Task GuardarDiagnosticoNavegacionAsync(
        IPage pagina,
        string carpeta,
        string nombre)
    {
        var marca = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var baseNombre = $"{marca}-{SanitizarNombre(nombre)}";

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
            await File.WriteAllTextAsync(
                Path.Combine(carpeta, $"{baseNombre}.html"),
                await pagina.ContentAsync());
        }
        catch { }

        var resumen = new StringBuilder();
        resumen.AppendLine($"URL={pagina.Url}");
        try
        {
            var modal = pagina.Locator("[role='dialog']:visible,.p-dialog:visible,.modal:visible").First;
            if (await modal.CountAsync() > 0)
                resumen.AppendLine($"MODAL={Regex.Replace(await modal.InnerTextAsync(), @"\s+", " ").Trim()}");
        }
        catch { }

        try
        {
            var body = await pagina.Locator("body").InnerTextAsync();
            resumen.AppendLine(body.Length > 20_000 ? body[..20_000] : body);
        }
        catch { }

        await File.WriteAllTextAsync(Path.Combine(carpeta, $"{baseNombre}.txt"), resumen.ToString());
    }

    public async ValueTask DisposeAsync()
    {
        if (_contexto is not null) await _contexto.CloseAsync();
        _playwright?.Dispose();
    }
}
