using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Consulta exclusiva para trámites ingresados en línea mediante el módulo
/// "Trámites y Notificaciones / Trámites / Historial de mis trámites".
/// Complementa la contestación con providencias de documentos notificados electrónicamente.
/// </summary>
public sealed class SriHistorialTramitesService : IAsyncDisposable
{
    private const string UrlHistorialTramites =
        "https://srienlinea.sri.gob.ec/tuportal-internet/accederAplicacion.jspa?redireccion=138&idGrupo=136";
    private const string UrlDocumentosFisicos =
        "https://srienlinea.sri.gob.ec/gestion-documentos-internet/pages/notificacionInterna.xhtml";
    private readonly string _inicioUrl;
    private readonly string _perfilChrome;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private readonly bool _sesionCompartida;
    private IPlaywright? _playwright;
    private IBrowserContext? _contexto;

    public Task<ResultadoValorConIntereses> BuscarValorConInteresesAsync(string tramite, string? resolucion,
        DateTime? fecha, decimal? aprobado, string? carpetaDestino = null,
        bool referenciaEsValorSolicitado = false, string? beneficiarioEndoso = null,
        bool completarLiquidacion = true) => new SriInteresesService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."))
            .BuscarAsync(tramite, resolucion, fecha, aprobado, carpetaDestino, referenciaEsValorSolicitado,
                completarLiquidacion: completarLiquidacion, beneficiarioEndoso: beneficiarioEndoso);

    public Task<ResultadoBusquedaProvidencia> BuscarResolucionRentaAsync(
        string numeroTramite, string carpetaDestino) => new SriResolucionRentaService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."),
            _perfilChrome,
            _timeoutMs)
            .BuscarAsync(numeroTramite, carpetaDestino);


    public async Task<ResultadoBusquedaProvidencia> BuscarProvidenciasAsync(string tramite, string carpeta, DateTime fechaIngreso)
    {
        await using var servicio = new SriProvidenciaRobustaService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."), _perfilChrome, _timeoutMs / 1000);
        return await servicio.BuscarProvidenciaAsync("", "", tramite, carpeta, fechaIngreso);
    }

    private enum EstadoLogin { Correcto, Rechazado, Indeterminado }

    public async Task<ResultadoAcreditacionSri> BuscarAcreditacionBancariaAsync(string tramite,
        string resolucion, DateTime? fechaNotificacion, string usuario, string clave)
    {
        var contexto = _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa.");
        var pagina = contexto.Pages.FirstOrDefault(p => !p.IsClosed) ?? await contexto.NewPageAsync();
        var historial = await AbrirHistorialAsync(contexto, pagina, usuario, clave);
        if (historial is null)
            return new(null, "Acreditación SRI pendiente: no se pudo abrir Historial de mis trámites.");
        var filas = (await ObtenerFilasDelTramiteAsync(historial, tramite))
            .Where(f => string.Equals(f.NumeroContestacion, resolucion.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (filas.Length != 1)
            return new(null, "Acreditación SRI pendiente: no existe una fila única del trámite con la resolución esperada.");
        var boton = filas[0].Fila.Locator("button[title='Visualizar Acreditación']");
        if (await boton.CountAsync() != 1)
            return new(null, "Acreditación SRI pendiente: el trámite no ofrece un detalle único de acreditación.");
        var id = await boton.GetAttributeAsync("id");
        if (string.IsNullOrWhiteSpace(id))
            return new(null, "Acreditación SRI pendiente: no se pudo identificar la acción del detalle.");
        var respuesta = await historial.RunAndWaitForResponseAsync(() => boton.ClickAsync(), r =>
            r.Request.Method == "POST" && Uri.UnescapeDataString(r.Request.PostData ?? string.Empty)
                .Split('&').Contains("javax.faces.source=" + id, StringComparer.Ordinal), new() { Timeout = 15_000 });
        if (!respuesta.Ok)
            return new(null, "Acreditación SRI pendiente: el SRI no completó la consulta del detalle.");
        var respuestaXml = XDocument.Parse(await respuesta.TextAsync());
        var actualizaciones = respuestaXml.Descendants("update")
            .Where(x => ((string?)x.Attribute("id"))?.EndsWith(":sadDetalle", StringComparison.Ordinal) == true).ToArray();
        if (respuestaXml.Descendants("error").Any() || actualizaciones.Length != 1)
            return new(null, "Acreditación SRI pendiente: la respuesta no contiene un detalle único actualizado.");
        var detalle = System.Net.WebUtility.HtmlDecode(Regex.Replace(actualizaciones[0].Value, "<[^>]+>", " "));
        foreach (var frame in historial.Frames)
        {
            if (await frame.Locator("[id$=':sadDetalle']").CountAsync() == 0) continue;
            var modal = frame.Locator("[role='dialog']:visible").Filter(new()
            {
                HasTextRegex = new Regex(@"ESTADO\s+ACREDITACI[OÓ]N[\s\S]*FECHA\s+ACREDITACI[OÓ]N[\s\S]*MONTO\s+ACREDITACI[OÓ]N", RegexOptions.IgnoreCase)
            });
            await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10_000 });
            try
            {
                return SriAcreditacion.Leer(tramite, resolucion, detalle,
                    fechaNotificacion, DateTime.UtcNow.AddHours(-5).Date);
            }
            finally
            {
                await modal.Locator(".ui-dialog-titlebar-close").ClickAsync(new() { Timeout = 2500 });
            }
        }
        return new(null, "Acreditación SRI pendiente: no se encontró un detalle completo de acreditación.");
    }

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

    private sealed record CandidatoDocumentoFisico(string NumeroDocumento, DateTime? FechaNotificacion);

    public SriHistorialTramitesService(string inicioUrl, string perfilChrome, int timeoutSegundos, bool headless)
    {
        _inicioUrl = inicioUrl;
        _perfilChrome = perfilChrome;
        _timeoutMs = timeoutSegundos * 1000;
        _headless = headless;
    }

    internal SriHistorialTramitesService(IBrowserContext contexto, string perfilChrome, int timeoutSegundos)
        : this("https://srienlinea.sri.gob.ec/sri-en-linea/contribuyente/perfil", perfilChrome, timeoutSegundos, true)
    {
        _contexto = contexto;
        _sesionCompartida = true;
    }

    public async Task InicializarAsync()
    {
        Directory.CreateDirectory(_perfilChrome);
        _playwright = await Playwright.CreateAsync();
        _contexto = await _playwright.Chromium.LaunchPersistentContextAsync(
            _perfilChrome,
            new BrowserTypeLaunchPersistentContextOptions
            {
                Channel = SriChromeOculto.CanalNavegador(),
                ExecutablePath = SriChromeOculto.RutaEjecutableNavegador(),
                Headless = SriChromeOculto.UsarHeadlessReal(_headless),
                Args = SriChromeOculto.Argumentos(_headless),
                IgnoreDefaultArgs = SriChromeOculto.ArgumentosIgnorados(_headless),
                UserAgent = SriChromeOculto.AgenteUsuario(_headless),
                Locale = "es-EC",
                AcceptDownloads = true,
                ViewportSize = new ViewportSize { Width = 1366, Height = 850 }
            });
        await SriChromeOculto.PrepararContextoAsync(_contexto);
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
                    return new(false, false, numeroTramite,
                        Mensaje: $"SRI_NO_DISPONIBLE_TEMPORALMENTE: El portal del SRI no terminó de cargar el acceso o el perfil autenticado. URL: {pagina.Url}");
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
                    "POSIBLE_RECORRIDO_INCORRECTO: El historial abrió, pero no se encontró el trámite. Verifique el número y si corresponde el recorrido Normal.", true);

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
                    Mensaje: $"Trámite encontrado con estado '{filaPrincipal.Estado}'. No se descarga porque no está NOTIFICADO.")
                {
                    FechaIngreso = filaPrincipal.FechaIngreso,
                    NumeroContestacion = filaPrincipal.NumeroContestacion,
                    FechaNotificacion = filaPrincipal.FechaNotificacion
                };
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
            var documentosRevisados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var fila in filasTramite)
            {
                var numDoc = !string.IsNullOrWhiteSpace(fila.NumeroContestacion) ? fila.NumeroContestacion : numeroTramite;
                if (!documentosRevisados.Add(numDoc)) continue;
                var rutaPdf = Path.Combine(carpetaCliente, $"{Sanitizar(numDoc)}.pdf");
                if (File.Exists(rutaPdf) && new FileInfo(rutaPdf).Length >= 500 &&
                    PdfArchivoContieneTramite(rutaPdf, numeroTramite))
                {
                    descargados.Add(new(numDoc, rutaPdf, fila.FechaNotificacion));
                    Console.WriteLine("[SRI-HISTORIAL]   El PDF local existente se validó contra el trámite.");
                    continue;
                }

                if (fila.VistaPrevia is null)
                {
                    Console.WriteLine("[SRI-HISTORIAL]   Contestación identificada sin botón de descarga.");
                    continue;
                }

                Console.WriteLine($"[SRI-HISTORIAL] Descargando contestación {numDoc}...");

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
                return new(true, true, numeroTramite, detalleFila,
                    "El trámite y su contestación se encontraron en el Historial, pero el SRI no ofrece un PDF descargable para esta fila.")
                {
                    FechaIngreso = filaPrincipal.FechaIngreso,
                    NumeroContestacion = filaPrincipal.NumeroContestacion,
                    FechaNotificacion = filaPrincipal.FechaNotificacion
                };

            return new(true, true, numeroTramite,
                detalleFila,
                $"Trámite NOTIFICADO. Se descargaron y validaron {descargados.Count} documento(s) del trámite en línea.")
            {
                FechaIngreso = filaPrincipal.FechaIngreso,
                NumeroContestacion = filaPrincipal.NumeroContestacion,
                FechaNotificacion = filaPrincipal.FechaNotificacion,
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

    public async Task<ResultadoBusquedaProvidencia> BuscarProvidenciaFisicaAsync(
        string numeroTramite,
        string? numeroContestacion,
        string carpetaDestino,
        DateTime fechaIngreso,
        DateTime? fechaContestacion)
    {
        if (_contexto is null)
            throw new InvalidOperationException("SriHistorialTramitesService no fue inicializado.");

        var prefijo = PrefijoProvidencia(numeroContestacion);
        if (string.IsNullOrWhiteSpace(prefijo))
            return new(true, false, numeroTramite,
                Mensaje: "La contestación fue identificada, pero su numeración no permite relacionar una providencia física de forma segura.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-documentos-fisicos");
        Directory.CreateDirectory(diagnostico);
        var pagina = _contexto.Pages.LastOrDefault(p => !p.IsClosed) ?? await _contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            var modulo = await AbrirDocumentosFisicosAsync(_contexto, pagina);
            if (modulo is null)
                return new(true, false, numeroTramite,
                    Mensaje: "No se pudo abrir Documentos notificados físicamente y/o correos electrónicos.");

            pagina = modulo;
            var frame = await ResolverFrameDocumentosFisicosAsync(pagina);
            if (frame is null)
                return new(true, false, numeroTramite,
                    Mensaje: "El módulo de documentos físicos abrió, pero no apareció su tabla.");

            var candidatos = new List<CandidatoDocumentoFisico>();
            foreach (var idTabla in await ObtenerTablasDocumentosFisicosAsync(frame))
            {
                var paginaTabla = 1;
                while (paginaTabla <= 50)
                {
                    candidatos.AddRange(await ObtenerCandidatosFisicosAsync(
                        frame, idTabla, prefijo, fechaIngreso, fechaContestacion));
                    if (!await AvanzarPaginaFisicosAsync(frame, idTabla)) break;
                    paginaTabla++;
                }
            }

            var candidato = candidatos
                .GroupBy(x => x.NumeroDocumento, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.OrderByDescending(y => y.FechaNotificacion).First())
                .OrderByDescending(x => x.FechaNotificacion ?? DateTime.MinValue)
                .FirstOrDefault();
            if (candidato is null)
                return new(true, false, numeroTramite,
                    Mensaje: $"No se encontró una providencia física de la serie {prefijo} dentro de las fechas del trámite.");

            var rutaLocal = BuscarPdfLocal(carpetaDestino, candidato.NumeroDocumento, numeroTramite);
            var mensaje = rutaLocal is null
                ? $"Providencia {candidato.NumeroDocumento} identificada en documentos notificados físicamente. El SRI no ofrece descarga en esa pantalla."
                : $"Providencia {candidato.NumeroDocumento} identificada en documentos físicos y validada con el PDF local existente.";
            var resultado = new ResultadoBusquedaProvidencia(
                true, true, numeroTramite, candidato.NumeroDocumento, rutaLocal,
                candidato.FechaNotificacion, mensaje);
            if (rutaLocal is not null)
                resultado = resultado with
                {
                    Documentos = new[]
                    {
                        new DocumentoTramiteDescargado("PROVIDENCIA", candidato.NumeroDocumento, rutaLocal,
                            candidato.FechaNotificacion)
                    }
                };
            return resultado;
        }
        catch (PlaywrightException ex)
        {
            try { await GuardarDiagnosticoAsync(pagina, diagnostico, "error-documentos-fisicos"); } catch { }
            return new(true, false, numeroTramite,
                Mensaje: "Error navegando por documentos físicos del SRI: " + ex.Message);
        }
    }

    private static async Task<IPage?> AbrirDocumentosFisicosAsync(IBrowserContext contexto, IPage pagina)
    {
        try
        {
            await pagina.GotoAsync(UrlDocumentosFisicos, new()
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 30_000
            });
        }
        catch (PlaywrightException) { }

        var modulo = await EsperarModuloDocumentosFisicosAsync(contexto, 18);
        if (modulo is not null) return modulo;

        if (!await AbrirSidebarAsync(pagina)) return null;
        await ClickMenuTextoAsync(pagina, "Trámites y Notificaciones", false);
        await ClickMenuTextoAsync(pagina, "Notificaciones", true);
        var textos = new[]
        {
            "Documentos notificados físicamente y/o correos electrónicos",
            "Documentos notificados fisicamente y/o correos electronicos"
        };
        var clic = await ClickMenuTextoAsync(pagina, textos[0], false) ||
                   await ClickMenuTextoAsync(pagina, textos[1], false);
        if (!clic)
        {
            var buscador = pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").First;
            if (await buscador.CountAsync() > 0)
            {
                await buscador.FillAsync(textos[0]);
                clic = await ClickMenuTextoAsync(pagina, textos[0], false) ||
                       await ClickMenuTextoAsync(pagina, textos[1], false);
            }
        }
        return clic ? await EsperarModuloDocumentosFisicosAsync(contexto, 25) : null;
    }

    private static async Task<IPage?> EsperarModuloDocumentosFisicosAsync(IBrowserContext contexto, int timeoutSegundos)
    {
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var pagina in contexto.Pages.Where(x => !x.IsClosed).Reverse())
            {
                foreach (var frame in pagina.Frames)
                {
                    try
                    {
                        var body = Normalizar(await frame.Locator("body").InnerTextAsync(new() { Timeout = 1500 }));
                        if (body.Contains("NUMERO DEL DOCUMENTO NOTIFICADO FISICAMENTE") &&
                            body.Contains("FECHA DE NOTIFICACION DEL DOCUMENTO"))
                            return pagina;
                    }
                    catch { }
                }
            }
            await Task.Delay(300);
        }
        return null;
    }

    private static async Task<IFrame?> ResolverFrameDocumentosFisicosAsync(IPage pagina)
    {
        foreach (var frame in pagina.Frames)
        {
            try
            {
                if ((await ObtenerTablasDocumentosFisicosAsync(frame)).Count > 0) return frame;
            }
            catch { }
        }
        return null;
    }

    private static async Task<List<string>> ObtenerTablasDocumentosFisicosAsync(IFrame frame)
    {
        var resultado = new List<string>();
        var tablas = frame.Locator("table[id]");
        var total = await tablas.CountAsync();
        for (var i = 0; i < total; i++)
        {
            var tabla = tablas.Nth(i);
            var encabezados = tabla.Locator(":scope > thead > tr > th");
            if (await encabezados.CountAsync() == 0) encabezados = tabla.Locator("thead th");
            var textos = await encabezados.AllInnerTextsAsync();
            if (!textos.Any(x => Normalizar(x).Contains("NUMERO DEL DOCUMENTO NOTIFICADO FISICAMENTE")) ||
                !textos.Any(x => Normalizar(x).Contains("FECHA DE NOTIFICACION DEL DOCUMENTO")))
                continue;
            var id = await tabla.GetAttributeAsync("id");
            if (!string.IsNullOrWhiteSpace(id)) resultado.Add(id);
        }
        return resultado.Distinct(StringComparer.Ordinal).ToList();
    }

    private static async Task<List<CandidatoDocumentoFisico>> ObtenerCandidatosFisicosAsync(
        IFrame frame,
        string idTabla,
        string prefijo,
        DateTime fechaIngreso,
        DateTime? fechaContestacion)
    {
        var resultado = new List<CandidatoDocumentoFisico>();
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        if (await tabla.CountAsync() == 0) return resultado;
        var encabezados = tabla.Locator(":scope > thead > tr > th");
        if (await encabezados.CountAsync() == 0) encabezados = tabla.Locator("thead th");
        var indiceNumero = -1;
        var indiceFecha = -1;
        for (var i = 0; i < await encabezados.CountAsync(); i++)
        {
            var texto = Normalizar(await encabezados.Nth(i).InnerTextAsync());
            if (texto.Contains("NUMERO DEL DOCUMENTO NOTIFICADO FISICAMENTE")) indiceNumero = i;
            if (texto.Contains("FECHA DE NOTIFICACION DEL DOCUMENTO")) indiceFecha = i;
        }
        if (indiceNumero < 0 || indiceFecha < 0) return resultado;

        var filas = tabla.Locator(":scope > tbody > tr");
        for (var i = 0; i < await filas.CountAsync(); i++)
        {
            var celdas = filas.Nth(i).Locator(":scope > td");
            if (await celdas.CountAsync() <= Math.Max(indiceNumero, indiceFecha)) continue;
            var numero = Regex.Replace(await celdas.Nth(indiceNumero).InnerTextAsync(), @"\s+", string.Empty).Trim();
            if (!SoloAlfanumerico(numero).StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)) continue;
            var fecha = ExtraerFecha(await celdas.Nth(indiceFecha).InnerTextAsync());
            if (!fecha.HasValue || fecha.Value.Date < fechaIngreso.Date) continue;
            if (fechaContestacion.HasValue && fecha.Value.Date > fechaContestacion.Value.Date) continue;
            resultado.Add(new(numero, fecha));
        }
        return resultado;
    }

    private static async Task<bool> AvanzarPaginaFisicosAsync(IFrame frame, string idTabla)
    {
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        if (await tabla.CountAsync() == 0) return false;
        var paginador = tabla.Locator(":scope > tfoot .rich-datascr").First;
        if (await paginador.CountAsync() == 0) return false;
        var paginaAnterior = string.Empty;
        try { paginaAnterior = string.Join("", await paginador.Locator("td.rich-datascr-act").AllInnerTextsAsync()).Trim(); } catch { }
        var siguiente = int.TryParse(paginaAnterior, out var numeroPagina)
            ? paginador.Locator("td.rich-datascr-inact").Filter(new() { HasText = (numeroPagina + 1).ToString() }).First
            : paginador.Locator("xpath=.//td[contains(@class,'rich-datascr-button') and not(contains(@class,'rich-datascr-button-dsbld'))][.//a[normalize-space(.)='»']]").First;
        if (await siguiente.CountAsync() == 0 || !await siguiente.IsVisibleAsync()) return false;
        var primeraFilaAnterior = (await tabla.Locator(":scope > tbody > tr").AllInnerTextsAsync()).FirstOrDefault() ?? string.Empty;
        try { await siguiente.ClickAsync(new() { Timeout = 4000 }); }
        catch (PlaywrightException) { return false; }
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            var tablaActual = frame.Locator($"table[id='{idTabla}']").First;
            var paginaActual = string.Join("", await tablaActual.Locator(":scope > tfoot td.rich-datascr-act").AllInnerTextsAsync()).Trim();
            var primeraFilaActual = (await tablaActual.Locator(":scope > tbody > tr").AllInnerTextsAsync()).FirstOrDefault() ?? string.Empty;
            if ((!string.IsNullOrWhiteSpace(paginaActual) && paginaActual != paginaAnterior) ||
                primeraFilaActual != primeraFilaAnterior) return true;
            await Task.Delay(300);
        }
        return false;
    }

    private static string PrefijoProvidencia(string? numeroContestacion)
    {
        var numero = SoloAlfanumerico(numeroContestacion ?? string.Empty).ToUpperInvariant();
        var coincidencia = Regex.Match(numero, @"^(?<base>\d+)R(?<tipo>[A-Z]+)\d+$");
        return coincidencia.Success
            ? coincidencia.Groups["base"].Value + "P" + coincidencia.Groups["tipo"].Value
            : string.Empty;
    }

    private static string? BuscarPdfLocal(string carpetaDestino, string numeroDocumento, string numeroTramite)
    {
        if (!Directory.Exists(carpetaDestino)) return null;
        var nombre = Sanitizar(numeroDocumento) + ".pdf";
        var ruta = Directory.EnumerateFiles(carpetaDestino, "*.pdf", SearchOption.AllDirectories)
            .FirstOrDefault(x => string.Equals(Path.GetFileName(x), nombre, StringComparison.OrdinalIgnoreCase));
        return ruta is not null && new FileInfo(ruta).Length >= 500 && PdfArchivoContieneTramite(ruta, numeroTramite)
            ? ruta
            : null;
    }

    private static string SoloAlfanumerico(string valor) =>
        new((valor ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());

    private static async Task<ResultadoHistorialTramite> ErrorAsync(
        IPage pagina, string carpeta, string numeroTramite, string mensaje, bool loginCorrecto = true)
    {
        await GuardarDiagnosticoAsync(pagina, carpeta, "historial-no-encontrado");
        return new(loginCorrecto, false, numeroTramite, Mensaje: mensaje);
    }

    private static async Task<bool> RealizarLoginAsync(IPage pagina, string usuario, string clave)
    {
        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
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
        if (!await EsperarFormularioLoginAsync(pagina)) return await EsPerfilAutenticadoAsync(pagina);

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
            var colPdf = -1;

            for (var i = 0; i < totalEncabezados; i++)
            {
                var texto = Normalizar(await encabezados.Nth(i).InnerTextAsync());
                if (texto.Contains("NUMERO") && texto.Contains("TRAMITE")) colTramite = i;
                else if (texto.Contains("FECHA") && texto.Contains("INGRESO")) colFechaIngreso = i;
                else if (texto.Contains("ESTADO")) colEstado = i;
                else if (texto.Contains("NUMERO") && texto.Contains("CONTESTACION")) colContestacion = i;
                else if (texto.Contains("FECHA") && texto.Contains("NOTIFICACION")) colFechaNotificacion = i;
                else if (texto.Contains("TRAMITE") && !texto.Contains("NUMERO")) colTipoTramite = i;
                else if (texto.Trim() == "CONTESTACION") colPdf = i;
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
                if (await vistaPrevia.CountAsync() == 0 && colPdf >= 0 && colPdf < totalCeldas)
                    vistaPrevia = celdas.Nth(colPdf).Locator("a:visible,button:visible,input[type='image']:visible").First;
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

    private Task<byte[]?> CapturarPdfAsync(IBrowserContext contexto, IPage pagina,
        ILocator vistaPrevia, string numeroDocumento, string diagnostico) =>
        SriDescargaPdf.CapturarAsync(contexto, pagina, vistaPrevia, _perfilChrome + "|" + numeroDocumento);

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
            var texto = string.Join("\n", documento.GetPages().Select(p => UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(p)));
            return SriDocumentoTramite.Corresponde(texto, numeroTramite);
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
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
            await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(pagina);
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
        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
        if (EsPantallaLogin(pagina)) return false;
        try
        {
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return false;
        }
        catch { }

        if (pagina.Url.Contains("/sri-en-linea/contribuyente/perfil", StringComparison.OrdinalIgnoreCase))
            return true;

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
        var limite = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < limite)
        {
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return true;
            if (await EsPerfilAutenticadoAsync(pagina)) return false;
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

    private static string Normalizar(string texto) => Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
        .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");

    public static async Task<bool> CerrarModalesOEncuestasAsync(IPage pagina)
    {
        var cerro = false;
        foreach (var frame in pagina.Frames)
        {
            // Nunca buscar "cerrar" en toda la página: también coincide con salir y con el sidebar.
            var dialogos = frame.Locator("[role='dialog']:visible,.ui-dialog:visible,.p-dialog:visible,.modal:visible,.swal2-popup:visible,[class*='encuesta']:visible");
            for (var i = await dialogos.CountAsync() - 1; i >= 0; i--)
            {
                var dialogo = dialogos.Nth(i);
                if (await dialogo.Locator("xpath=ancestor-or-self::*[contains(@class,'sidebar') or contains(@class,'Sidebar')]").CountAsync() > 0) continue;
                var cierre = dialogo.Locator(".ui-dialog-titlebar-close:visible,.p-dialog-header-close:visible,.close:visible,.swal2-close:visible,[aria-label*='close' i]:visible,[aria-label*='cerrar' i]:visible,[title*='cerrar' i]:visible,[title*='close' i]:visible,button.cerrar:visible,.ui-icon-closethick:visible,.fa-times:visible,.pi-times:visible").First;
                if (await cierre.CountAsync() == 0)
                    cierre = dialogo.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^(Cerrar|Omitir|Ahora no|Más tarde|No gracias|[×✕✖Xx])$", RegexOptions.IgnoreCase) }).First;
                if (await cierre.CountAsync() == 0) continue;
                try
                {
                    await cierre.ClickAsync(new() { Timeout = 1500 });
                    cerro = true;
                }
                catch (PlaywrightException) { }
            }
        }
        return cerro;
    }

    public static async Task<bool> AbrirMenuLateralAsync(IPage pagina)
    {
        var pulsado = false;
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            await CerrarModalesOEncuestasAsync(pagina);
            if (await pagina.Locator("input[placeholder*='Buscar servicios' i]:visible").CountAsync() > 0 ||
                await pagina.GetByText("Trámites y Notificaciones", new() { Exact = true }).First.IsVisibleAsync()) return true;
            if (!pulsado)
            {
                var control = pagina.Locator("button[aria-label*='menu' i]:visible,button[title*='menu' i]:visible,a.top-icono-menu:visible,a[href*='mostrarOcultaSidebar']:visible,[class*='hamburguesa']:visible,[class*='hamburger']:visible,[class*='menu-toggle']:visible,.fa-bars:visible").First;
                if (await control.CountAsync() > 0)
                {
                    try
                    {
                        await control.ClickAsync(new() { Timeout = 3500 });
                        pulsado = true;
                    }
                    catch (Exception)
                    {
                        // El menú de Angular puede estar visible mientras termina su animación.
                        // El clic DOM evita abortar el recorrido por ese estado transitorio.
                        try
                        {
                            await control.EvaluateAsync("element => element.click()");
                            pulsado = true;
                        }
                        catch (Exception) { }
                    }
                }
            }
            await Task.Delay(250);
        }
        return false;
    }

    public async ValueTask DisposeAsync()
    {
        if (!_sesionCompartida && _contexto is not null) await _contexto.CloseAsync();
        _playwright?.Dispose();
    }
}
