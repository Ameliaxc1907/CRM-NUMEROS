using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Flujo específico para DEVOLUCION IVA TERCERA EDAD y
/// DEVOLUCION IVA DISCAPACITADOS.
/// En Documentos notificados electrónicamente solo considera filas cuyo tipo es
/// "Resolución de Devolución de Impuestos" y conserva el PDF únicamente si
/// contiene el número exacto del trámite buscado.
/// </summary>
public sealed class SriResolucionDevolucionService : IAsyncDisposable
{
    private const string TipoDocumentoObjetivo = "RESOLUCION DE DEVOLUCION DE IMPUESTOS";

    private readonly string _inicioUrl;
    private readonly string _perfilChrome;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowserContext? _contexto;

    public Task<ResultadoValorConIntereses> BuscarValorConInteresesAsync(string tramite, string? resolucion,
        DateTime? fecha, decimal? aprobado, string? carpetaDestino = null) => new SriInteresesService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."))
            .BuscarAsync(tramite, resolucion, fecha, aprobado, carpetaDestino, completarLiquidacion: true);


    private sealed record Candidato(
        ILocator CeldaVistaPrevia,
        string NumeroDocumento,
        DateTime? Fecha,
        string Texto);

    public SriResolucionDevolucionService(string inicioUrl, string perfilChrome, int timeoutSegundos, bool headless)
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

    public async Task<ResultadoBusquedaProvidencia> BuscarAsync(
        string usuario,
        string clave,
        string numeroTramite,
        string carpetaDestino,
        DateTime? fechaIngresoConsultada = null)
    {
        if (_contexto is null)
            throw new InvalidOperationException("SriResolucionDevolucionService no fue inicializado.");

        Directory.CreateDirectory(carpetaDestino);
        var diagnostico = Path.Combine(carpetaDestino, "diagnostico-resolucion-devolucion");
        Directory.CreateDirectory(diagnostico);

        var pagina = _contexto.Pages.FirstOrDefault(p => !p.IsClosed) ?? await _contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            Console.WriteLine("[SRI-DEV] Abriendo consulta pública...");
            await pagina.GotoAsync(_inicioUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });

            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
            var fechaIngreso = fechaIngresoConsultada ?? await ObtenerFechaIngresoAsync(pagina, numeroTramite);
            if (!fechaIngreso.HasValue)
                return new(false, false, numeroTramite,
                    Mensaje: "No fue posible obtener la Fecha Ingreso del trámite de devolución.");

            if (!await EsPerfilAutenticadoAsync(pagina))
            {
                if (!await ClickTextoAsync(pagina, "Iniciar sesión", false) &&
                    !await ClickTextoAsync(pagina, "Iniciar sesion", false))
                {
                    var acceso = pagina.Locator("[title*='Iniciar sesi' i]:visible,[aria-label*='Iniciar sesi' i]:visible").First;
                    if (await acceso.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se encontró Iniciar sesión.");
                    await acceso.ClickAsync();
                }

                if (!await EsperarLoginOPerfilAsync(pagina))
                    return new(false, false, numeroTramite, Mensaje: "SRI_NO_DISPONIBLE_TEMPORALMENTE: El SRI no mostró el formulario de acceso ni confirmó una sesión autenticada estable.");

                var passwordInput = pagina.Locator("input[type='password']:visible").First;
                if (await passwordInput.CountAsync() > 0)
                {
                    var usuarioInput = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])").First;
                    if (await usuarioInput.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se identificaron usuario/clave en el login SRI.");

                    await usuarioInput.FillAsync(usuario);
                    await passwordInput.FillAsync(clave);

                    var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible").First;
                    if (await ingresar.CountAsync() == 0)
                        ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;
                    if (await ingresar.CountAsync() == 0)
                        return new(false, false, numeroTramite, Mensaje: "No se encontró el botón Ingresar.");

                    await ingresar.ClickAsync();
                    if (!await EsperarPerfilAsync(pagina))
                        return new(false, false, numeroTramite, Mensaje: "No se confirmó el perfil autenticado en el SRI.");
                }
            }

            for (var i = 0; i < 3; i++)
            {
                if (!await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(pagina)) break;
                await Task.Delay(300);
            }

            if (!await AbrirSidebarAsync(pagina))
                return new(true, false, numeroTramite, Mensaje: "No se pudo abrir el menú lateral del SRI.");

            if (!await ClickMenuAsync(pagina, "Trámites y Notificaciones", false))
                return new(true, false, numeroTramite, Mensaje: "No se encontró Trámites y Notificaciones.");

            if (!await EsperarTextoAsync(pagina, "Notificaciones", 12))
                return new(true, false, numeroTramite, Mensaje: "El submenú Notificaciones no terminó de cargar.");

            if (!await ClickMenuAsync(pagina, "Notificaciones", true))
                return new(true, false, numeroTramite, Mensaje: "No se encontró Notificaciones.");

            var paginaDocumentos = await AbrirDocumentosAsync(_contexto, pagina);
            if (paginaDocumentos is null)
                return new(true, false, numeroTramite, Mensaje: "No se abrió Documentos notificados electrónicamente.");

            pagina = paginaDocumentos;
            pagina.SetDefaultTimeout(_timeoutMs);
            var frame = await ResolverFrameDocumentosAsync(pagina);
            if (frame is null)
                return new(true, false, numeroTramite, Mensaje: "No se encontró la tabla Consulta de Documentos.");

            var tablas = await ObtenerTablasAsync(frame);
            if (tablas.Count == 0)
                return new(true, false, numeroTramite, Mensaje: "No se detectaron tablas de documentos notificadas.");

            var nombreCliente = await ObtenerNombreClienteAsync(frame, tablas);
            var carpetaCliente = Path.Combine(carpetaDestino,
                string.IsNullOrWhiteSpace(nombreCliente) ? "Cliente" : SanitizarCarpeta(nombreCliente));
            Directory.CreateDirectory(carpetaCliente);

            var documentos = new List<DocumentoTramiteDescargado>();
            var revisados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var idTabla in tablas)
            {
                for (var paginaTabla = 1; paginaTabla <= 50; paginaTabla++)
                {
                    var candidatos = await ObtenerCandidatosAsync(frame, idTabla, fechaIngreso.Value, numeroTramite);
                    Console.WriteLine($"[SRI-DEV] Tabla {idTabla}, página {paginaTabla}: {candidatos.Count} resolución(es) de devolución candidata(s).");

                    foreach (var candidato in candidatos.Where(x => revisados.Add(x.NumeroDocumento)))
                    {
                        var ruta = Path.Combine(carpetaCliente, SanitizarArchivo(candidato.NumeroDocumento) + ".pdf");

                        if (File.Exists(ruta) && new FileInfo(ruta).Length > 500 && PdfArchivoContieneTramite(ruta, numeroTramite))
                        {
                            documentos.Add(new("RESOLUCIÓN DE DEVOLUCIÓN DE IMPUESTOS", candidato.NumeroDocumento, ruta, candidato.Fecha));
                            continue;
                        }

                        var bytes = await CapturarPdfAsync(_contexto, pagina, candidato.CeldaVistaPrevia, candidato.NumeroDocumento);
                        if (bytes is null || !EsPdf(bytes)) continue;

                        if (!PdfContieneTramite(bytes, numeroTramite))
                        {
                            await File.AppendAllTextAsync(Path.Combine(diagnostico, "pdf-rechazados.txt"),
                                $"{DateTime.Now:O} | doc={candidato.NumeroDocumento} | tramite={numeroTramite} | motivo=no contiene numero de tramite{Environment.NewLine}");
                            continue;
                        }

                        await File.WriteAllBytesAsync(ruta, bytes);
                        if (!PdfArchivoContieneTramite(ruta, numeroTramite))
                        {
                            try { File.Delete(ruta); } catch { }
                            continue;
                        }

                        documentos.Add(new("RESOLUCIÓN DE DEVOLUCIÓN DE IMPUESTOS", candidato.NumeroDocumento, ruta, candidato.Fecha));
                        Console.WriteLine($"[SRI-DEV] OK: Resolución de Devolución de Impuestos {candidato.NumeroDocumento} validada.");
                    }

                    if (!await AvanzarPaginaAsync(frame, idTabla)) break;
                }
            }

            if (documentos.Count == 0)
                return new(true, false, numeroTramite,
                    Mensaje: revisados.Count == 0 ? "POSIBLE_RECORRIDO_INCORRECTO: No hay Resolución de Devolución de Impuestos para revisar. Verifique si corresponde el recorrido En línea." : $"Se revisaron {revisados.Count} Resolución(es) de Devolución de Impuestos, pero ninguna correspondió al trámite {numeroTramite}.");

            var principal = documentos.OrderByDescending(x => x.FechaNotificacion).First();
            return new(true, true, numeroTramite,
                NumeroProvidencia: principal.NumeroDocumento,
                RutaPdf: principal.RutaPdf,
                FechaNotificacion: principal.FechaNotificacion,
                Mensaje: $"Se descargaron y validaron {documentos.Count} Resolución(es) de Devolución de Impuestos.")
            {
                Documentos = documentos
            };
        }
        catch (PlaywrightException ex)
        {
            return new(false, false, numeroTramite, Mensaje: "Error de navegación SRI devolución: " + ex.Message);
        }
        catch (Exception ex)
        {
            return new(false, false, numeroTramite, Mensaje: "Error buscando Resolución de Devolución de Impuestos: " + ex.Message);
        }
    }

    private async Task<DateTime?> ObtenerFechaIngresoAsync(IPage pagina, string numeroTramite)
    {
        var input = pagina.GetByLabel("Número de Trámite", new() { Exact = false }).First;
        if (await input.CountAsync() == 0) input = pagina.Locator("input[type='text']:visible").Last;
        if (await input.CountAsync() == 0) return null;
        await input.FillAsync(numeroTramite);

        var consultar = pagina.GetByRole(AriaRole.Button, new() { Name = "Consultar", Exact = false }).First;
        if (await consultar.CountAsync() == 0)
            consultar = pagina.Locator("input[type='submit'][value*='Consultar' i],button:has-text('Consultar')").First;
        if (await consultar.CountAsync() == 0) return null;
        await consultar.ClickAsync();

        var limite = DateTime.UtcNow.AddMilliseconds(_timeoutMs);
        while (DateTime.UtcNow < limite)
        {
            var texto = await pagina.Locator("body").InnerTextAsync();
            var match = Regex.Match(Normalizar(texto), @"FECHA\s+INGRESO[^0-9]{0,80}(\d{1,2}/\d{1,2}/\d{4})");
            if (match.Success && DateTime.TryParseExact(match.Groups[1].Value,
                new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                return fecha.Date;
            await Task.Delay(350);
        }
        return null;
    }

    private static async Task<bool> EsperarLoginOPerfilAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(20);
        DateTime? perfilEstableDesde = null;
        while (DateTime.UtcNow < limite)
        {
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return true;
            // El portal atraviesa /contribuyente/perfil antes de redirigir al login.
            // Una sesión reutilizada debe permanecer estable antes de omitir el formulario.
            if (await EsPerfilAutenticadoAsync(pagina))
            {
                perfilEstableDesde ??= DateTime.UtcNow;
                if (DateTime.UtcNow - perfilEstableDesde.Value >= TimeSpan.FromSeconds(4)) return true;
            }
            else perfilEstableDesde = null;
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<bool> EsperarPerfilAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(40);
        while (DateTime.UtcNow < limite)
        {
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
            await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(pagina);
            if (await EsPerfilAutenticadoAsync(pagina)) return true;
            await Task.Delay(350);
        }
        return false;
    }

    private static async Task<bool> EsPerfilAutenticadoAsync(IPage pagina)
    {
        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
        if (pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase)) return false;
        if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return false;
        if (pagina.Url.Contains("/sri-en-linea/contribuyente/perfil", StringComparison.OrdinalIgnoreCase)) return true;
        try
        {
            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            return body.Contains("CAMBIO DE CLAVE") || body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") || body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES");
        }
        catch { return false; }
    }

    private static Task<bool> AbrirSidebarAsync(IPage pagina) =>
        SriHistorialTramitesService.AbrirMenuLateralAsync(pagina);

    private static async Task<bool> ClickTextoAsync(IPage pagina, string texto, bool exacto)
    {
        foreach (var frame in pagina.Frames)
        {
            var items = frame.GetByText(texto, new() { Exact = exacto });
            var total = Math.Min(await items.CountAsync(), 20);
            for (var i = 0; i < total; i++)
            {
                try
                {
                    if (!await items.Nth(i).IsVisibleAsync()) continue;
                    await items.Nth(i).ClickAsync(new() { Timeout = 3000 });
                    return true;
                }
                catch { }
            }
        }
        return false;
    }

    private static async Task<bool> ClickMenuAsync(IPage pagina, string texto, bool exacto)
    {
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                var items = frame.GetByText(texto, new() { Exact = exacto });
                var total = Math.Min(await items.CountAsync(), 30);
                for (var i = 0; i < total; i++)
                {
                    var item = items.Nth(i);
                    try
                    {
                        if (!await item.IsVisibleAsync()) continue;
                        var box = await item.BoundingBoxAsync();
                        if (box is null || box.X >= 450) continue;
                        await item.ClickAsync(new() { Timeout = 3500 });
                        return true;
                    }
                    catch { }
                }
            }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<bool> EsperarTextoAsync(IPage pagina, string texto, int segundos)
    {
        var objetivo = Normalizar(texto);
        var limite = DateTime.UtcNow.AddSeconds(segundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    if (Normalizar(await frame.Locator("body").InnerTextAsync(new() { Timeout = 1500 })).Contains(objetivo)) return true;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<IPage?> AbrirDocumentosAsync(IBrowserContext contexto, IPage pagina)
    {
        const string conAcento = "Documentos notificados electrónicamente";
        const string sinAcento = "Documentos notificados electronicamente";
        if (!await EsperarTextoAsync(pagina, conAcento, 12) && !await EsperarTextoAsync(pagina, sinAcento, 2))
            return null;

        if (!await ClickMenuAsync(pagina, conAcento, false) && !await ClickMenuAsync(pagina, sinAcento, false))
            return null;

        var limite = DateTime.UtcNow.AddSeconds(25);
        while (DateTime.UtcNow < limite)
        {
            foreach (var p in contexto.Pages.Where(x => !x.IsClosed).Reverse())
            {
                try
                {
                    var body = Normalizar(await p.Locator("body").InnerTextAsync());
                    if (body.Contains("CONSULTA DE DOCUMENTOS") && body.Contains("VISTA PREVIA DEL DOCUMENTO")) return p;
                }
                catch { }
            }
            await Task.Delay(350);
        }
        return null;
    }

    private static async Task<IFrame?> ResolverFrameDocumentosAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    var body = Normalizar(await frame.Locator("body").InnerTextAsync(new() { Timeout = 1500 }));
                    if (body.Contains("NUMERO DE DOCUMENTO") && body.Contains("VISTA PREVIA DEL DOCUMENTO")) return frame;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return null;
    }

    private static async Task<List<string>> ObtenerTablasAsync(IFrame frame)
    {
        var ids = new List<string>();
        var tablas = frame.Locator("table[id]");
        var total = await tablas.CountAsync();
        for (var i = 0; i < total; i++)
        {
            var tabla = tablas.Nth(i);
            var encabezados = Normalizar(string.Join(" ", await tabla.Locator(":scope > thead").AllInnerTextsAsync()));
            if (!encabezados.Contains("NUMERO") || !encabezados.Contains("DOCUMENT") || !encabezados.Contains("VISTA PREVIA")) continue;
            var id = await tabla.GetAttributeAsync("id");
            if (!string.IsNullOrWhiteSpace(id)) ids.Add(id);
        }
        return ids.Distinct(StringComparer.Ordinal).ToList();
    }

    private static async Task<List<Candidato>> ObtenerCandidatosAsync(IFrame frame, string idTabla, DateTime fechaIngreso, string numeroTramite)
    {
        var resultado = new List<Candidato>();
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        if (await tabla.CountAsync() == 0) return resultado;

        var encabezados = tabla.Locator(":scope > thead > tr > th");
        var indiceVista = -1;
        var indiceTramite = -1;
        var indiceFecha = -1;
        var totalEncabezados = await encabezados.CountAsync();
        for (var i = 0; i < totalEncabezados; i++)
        {
            var texto = Normalizar(await encabezados.Nth(i).InnerTextAsync());
            if (texto.Contains("NUMERO") && texto.Contains("TRAMITE")) indiceTramite = i;
            if (texto.Contains("VISTA PREVIA") && texto.Contains("DOCUMENT")) indiceVista = i;
            if (texto.Contains("FECHA") && texto.Contains("NOTIFICACION")) indiceFecha = i;
        }
        if (indiceVista < 0 || indiceFecha < 0) return resultado;

        var filas = tabla.Locator(":scope > tbody > tr");
        var totalFilas = await filas.CountAsync();
        for (var i = 0; i < totalFilas; i++)
        {
            var fila = filas.Nth(i);
            var celdas = fila.Locator(":scope > td");
            if (await celdas.CountAsync() <= Math.Max(indiceVista, indiceFecha)) continue;

            if (indiceTramite >= 0 && await celdas.CountAsync() > indiceTramite)
            {
                var tramiteFila = (await celdas.Nth(indiceTramite).InnerTextAsync()).Trim();
                if (!string.IsNullOrEmpty(tramiteFila) && !Regex.IsMatch(tramiteFila, @"(?<!\d)" + Regex.Escape(numeroTramite) + @"(?!\d)")) continue;
            }
            var tipo = Regex.Replace(Normalizar(await celdas.First.InnerTextAsync()), @"\s+", " ");
            if (!string.Equals(tipo, TipoDocumentoObjetivo, StringComparison.Ordinal)) continue;

            var numero = await ExtraerNumeroDocumentoAsync(fila);
            if (string.IsNullOrWhiteSpace(numero)) continue;
            var fecha = ExtraerFecha(await celdas.Nth(indiceFecha).InnerTextAsync());
            if (!fecha.HasValue || fecha.Value.Date < fechaIngreso.Date) continue;

            resultado.Add(new(celdas.Nth(indiceVista), numero, fecha, await fila.InnerTextAsync()));
        }
        return resultado.OrderByDescending(x => x.Fecha ?? DateTime.MinValue).ToList();
    }

    private async Task<byte[]?> CapturarPdfAsync(IBrowserContext contexto, IPage pagina, ILocator celda, string numeroDocumento)
    {
        var control = celda.Locator("a:visible,button:visible,input[type='button']:visible,input[type='submit']:visible").First;
        if (await control.CountAsync() == 0) return null;
        return await SriDescargaPdf.CapturarAsync(contexto, pagina, control, _perfilChrome + "|" + numeroDocumento);
    }

    private static async Task<bool> AvanzarPaginaAsync(IFrame frame, string idTabla)
    {
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        var paginador = tabla.Locator(":scope > tfoot .rich-datascr").First;
        if (await paginador.CountAsync() == 0) return false;

        var actual = string.Empty;
        try { actual = (string.Join("", await paginador.Locator("td.rich-datascr-act").AllInnerTextsAsync())).Trim(); } catch { }
        var siguiente = int.TryParse(actual, out var n)
            ? paginador.Locator("td.rich-datascr-inact").Filter(new() { HasText = (n + 1).ToString() }).First
            : paginador.Locator("xpath=.//td[contains(@class,'rich-datascr-button') and not(contains(@class,'rich-datascr-button-dsbld'))][.//a[normalize-space(.)='»']]").First;
        if (await siguiente.CountAsync() == 0 || !await siguiente.IsVisibleAsync()) return false;

        try { await siguiente.ClickAsync(new() { Timeout = 4000 }); }
        catch { return false; }

        var limite = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < limite)
        {
            try
            {
                var nuevo = (await frame.Locator($"table[id='{idTabla}'] tfoot td.rich-datascr-act").First.InnerTextAsync()).Trim();
                if (!string.IsNullOrWhiteSpace(nuevo) && nuevo != actual) return true;
            }
            catch { }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<string> ObtenerNombreClienteAsync(IFrame frame, IReadOnlyList<string> tablas)
    {
        var cabecera = frame.Locator(".sri-razon-social-cabecera,[class*='razon-social' i],[class*='razonsocial' i]").First;
        if (await cabecera.CountAsync() > 0)
        {
            var nombre = Regex.Replace(await cabecera.InnerTextAsync(), @"\s+", " ").Trim();
            if (!string.IsNullOrWhiteSpace(nombre)) return nombre;
        }
        return string.Empty;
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

    private static DateTime? ExtraerFecha(string texto)
    {
        var match = Regex.Match(texto ?? string.Empty, @"\b\d{1,2}/\d{1,2}/\d{4}\b");
        if (!match.Success) return null;
        return DateTime.TryParseExact(match.Value,
            new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;
    }

    private static bool PdfContieneTramite(byte[] bytes, string numeroTramite)
    {
        var temporal = Path.Combine(Path.GetTempPath(), "sri-dev-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            File.WriteAllBytes(temporal, bytes);
            return ContieneTramite(ExtraerTextoPdf(temporal), numeroTramite);
        }
        catch { return false; }
        finally { try { if (File.Exists(temporal)) File.Delete(temporal); } catch { } }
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
                sb.AppendLine(UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(pagina));
                if (sb.Length > 300_000) break;
            }
        }
        catch { }
        return sb.ToString();
    }

    private static bool ContieneTramite(string texto, string numeroTramite) =>
        SriDocumentoTramite.Corresponde(texto, numeroTramite);

    private static bool EsPdf(byte[]? bytes) =>
        bytes is { Length: > 500 } && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' && bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    private static string SanitizarArchivo(string valor) =>
        string.Concat((valor ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private static string SanitizarCarpeta(string valor)
    {
        var invalidos = Path.GetInvalidFileNameChars();
        var limpio = new string((valor ?? string.Empty).Where(c => !invalidos.Contains(c)).ToArray());
        limpio = Regex.Replace(limpio, @"\s+", " ").Trim().TrimEnd('.');
        return string.IsNullOrWhiteSpace(limpio) ? "Cliente" : (limpio.Length > 120 ? limpio[..120] : limpio);
    }

    private static string Normalizar(string texto) => Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");

    public async ValueTask DisposeAsync()
    {
        if (_contexto is not null) await _contexto.CloseAsync();
        _playwright?.Dispose();
    }
}
