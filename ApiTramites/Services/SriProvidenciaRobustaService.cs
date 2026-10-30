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

    public Task<ResultadoBusquedaProvidencia> BuscarResolucionCompensacionAsync(
        string numeroTramite, string carpetaDestino, DateTime fechaDesde) =>
        BuscarProvidenciaAsync(string.Empty, string.Empty, numeroTramite, carpetaDestino, fechaDesde,
            "RESOLUCION DE COMPENSACION");

    public async Task<ResultadoAcreditacionSri> BuscarAcreditacionBancariaAsync(string tramite,
        string resolucion, DateTime? fechaNotificacion, string usuario, string clave)
    {
        await using var historial = new SriHistorialTramitesService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."),
            _perfilChrome, _timeoutMs / 1000);
        return await historial.BuscarAcreditacionBancariaAsync(tramite, resolucion, fechaNotificacion, usuario, clave);
    }

    public async Task<ResultadoHistorialTramite> BuscarHistorialAsync(
        string usuario, string clave, string numeroTramite, string carpetaDestino)
    {
        await using var historial = new SriHistorialTramitesService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."),
            _perfilChrome,
            _timeoutMs / 1000);
        return await historial.BuscarAsync(usuario, clave, numeroTramite, carpetaDestino);
    }

    public Task<ResultadoBusquedaProvidencia> BuscarResolucionRentaAsync(
        string numeroTramite, string carpetaDestino) => new SriResolucionRentaService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."),
            _perfilChrome,
            _timeoutMs)
            .BuscarAsync(numeroTramite, carpetaDestino);

    public async Task<ResultadoBusquedaProvidencia> BuscarProvidenciaFisicaAsync(
        string numeroTramite,
        string? numeroContestacion,
        string carpetaDestino,
        DateTime fechaIngreso,
        DateTime? fechaContestacion)
    {
        await using var historial = new SriHistorialTramitesService(
            _contexto ?? throw new InvalidOperationException("No existe sesión SRI activa."),
            _perfilChrome,
            _timeoutMs / 1000);
        return await historial.BuscarProvidenciaFisicaAsync(
            numeroTramite, numeroContestacion, carpetaDestino, fechaIngreso, fechaContestacion);
    }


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

    internal SriProvidenciaRobustaService(IBrowserContext contexto, string perfilChrome, int timeoutSegundos)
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

    public async Task<ResultadoBusquedaProvidencia> BuscarProvidenciaAsync(
        string usuario,
        string clave,
        string numeroTramite,
        string carpetaDestino,
        DateTime? fechaIngresoConsultada = null,
        string? tipoDocumentoObjetivo = null)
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

            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
            var fechaIngresoTramite = fechaIngresoConsultada ?? await ObtenerFechaIngresoTramiteAsync(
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

            if (_sesionCompartida && (pagina.Url.Contains("/auth/", StringComparison.OrdinalIgnoreCase) ||
                await pagina.Locator("input[type='password']:visible").CountAsync() > 0))
                return new(false, false, numeroTramite, Mensaje: "La sesión expiró al consultar providencias; no se repitió el login.");

            if (!_sesionCompartida && !await EsPerfilAutenticadoAsync(pagina))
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
                    var formularioVisible = await EsperarFormularioLoginAsync(pagina);
                    if (!formularioVisible && await EsPerfilAutenticadoAsync(pagina))
                        entrada = EstadoLogin.Correcto;
                    else if (!formularioVisible)
                        return new(false, false, numeroTramite,
                            Mensaje: $"SRI_NO_DISPONIBLE_TEMPORALMENTE: El portal del SRI no terminó de cargar el acceso ni confirmó la sesión autenticada. URL: {pagina.Url}");

                    if (entrada != EstadoLogin.Correcto)
                    {
                        var inputs = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])");
                        var password = pagina.Locator("input[type='password']:visible").First;
                        if (await inputs.CountAsync() == 0 || await password.CountAsync() == 0)
                            return new(false, false, numeroTramite, Mensaje: "SRI_NO_DISPONIBLE_TEMPORALMENTE: El formulario de acceso del SRI cargó de forma incompleta.");

                        await inputs.First.FillAsync(usuario);
                        await password.FillAsync(clave);

                        var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible").First;
                        if (await ingresar.CountAsync() == 0)
                            ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;
                        if (await ingresar.CountAsync() == 0)
                            return new(false, false, numeroTramite, Mensaje: "SRI_NO_DISPONIBLE_TEMPORALMENTE: El formulario del SRI no mostró el botón Ingresar.");

                        // Un solo envío de clave por ejecución.
                        await ingresar.ClickAsync();
                        var login = await EsperarPerfilEstableAsync(pagina);
                        if (login == EstadoLogin.Rechazado)
                            return new(false, false, numeroTramite, Mensaje: "El SRI rechazó la autenticación. No se reintentó la clave.");
                        if (login != EstadoLogin.Correcto)
                            return new(false, false, numeroTramite,
                                Mensaje: $"SRI_NO_DISPONIBLE_TEMPORALMENTE: El SRI recibió el acceso, pero no terminó de cargar el perfil. URL: {pagina.Url}");
                    }
                }
            }

            Console.WriteLine("[SRI] 3. Perfil autenticado.");

            // El portal puede mostrar una encuesta/modal inmediatamente después del login.
            // Reutilizamos exactamente la misma lógica de cierre que usa el flujo de
            // Historial de mis trámites (trámites en línea), ya probada contra el SRI.
            for (var intentoModal = 0; intentoModal < 3; intentoModal++)
            {
                var cerro = await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(pagina);
                if (!cerro) break;
                await Task.Delay(350);
            }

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
                    Mensaje: EsConsultaSinDocumentos(Normalizar(await frame.EvaluateAsync<string>("() => document.body?.innerText ?? ''")))
                        ? "El SRI informa que actualmente el cliente no cuenta con documentos firmados electrónicamente en esta consulta."
                        : "No se detectaron tablas con Número de Documento y Vista Previa.");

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
                        frame, numeroTramite, idTabla, fechaIngresoTramite.Value,
                        string.IsNullOrWhiteSpace(tipoDocumentoObjetivo));
                    await GuardarCandidatosAsync(
                        candidatos, diagnostico, numeroTramite, idTabla, indiceTabla + 1, paginaTabla);
                    Console.WriteLine(
                        $"[SRI] Tabla {indiceTabla + 1}, página {paginaTabla}: " +
                        $"{candidatos.Count} providencia(s)/resolución(es) candidata(s).");

                    foreach (var candidato in candidatos.Where(x =>
                        (string.IsNullOrWhiteSpace(tipoDocumentoObjetivo)
                            ? (!_sesionCompartida || Normalizar(x.Texto).Contains("PROVIDENCIA"))
                            : Normalizar(x.Texto).Contains(tipoDocumentoObjetivo, StringComparison.Ordinal)) &&
                        revisados.Add(x.NumeroDocumento)))
                    {
                        var textoCandidato = Normalizar(candidato.Texto);
                        var tipo = textoCandidato.Contains("COMPENSACION")
                            ? "RESOLUCIÓN DE COMPENSACIÓN"
                            : textoCandidato.Contains("RESOLUCION") ? "RESOLUCIÓN" : "PROVIDENCIA";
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

                        var contieneTramite = PdfContieneTramite(bytes, numeroTramite, out var textoExtraido);
                        if (!contieneTramite)
                        {
                            Console.WriteLine("[SRI]   PDF descartado: no pertenece al trámite buscado.");
                            await RegistrarRechazoAsync(
                                diagnostico, candidato.NumeroDocumento, numeroTramite, bytes.Length, textoExtraido);
                            continue;
                        }

                        await File.WriteAllBytesAsync(rutaFinal, bytes);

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
                    Mensaje: revisados.Count == 0 ? "POSIBLE_RECORRIDO_INCORRECTO: No hay documentos del tipo esperado para este trámite. Verifique si corresponde el recorrido En línea." : $"Se revisaron {revisados.Count} providencia(s)/resolución(es), pero ninguna contenía el trámite indicado.");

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

    private async Task<byte[]?> CapturarPdfRobustoAsync(IBrowserContext contexto, IPage pagina,
        ILocator celdaVistaPrevia, string numeroDocumento, string diagnostico)
    {
        var control = await ResolverControlVistaPreviaAsync(celdaVistaPrevia);
        return control is null ? null : await SriDescargaPdf.CapturarAsync(contexto, pagina, control, _perfilChrome + "|" + numeroDocumento);
    }

    private static async Task<ILocator?> ResolverControlVistaPreviaAsync(ILocator celda)
    {
        var controles = celda.Locator("a:visible,button:visible,input[type='button']:visible,input[type='submit']:visible,img:visible");
        var total = await controles.CountAsync();
        if (total == 0) return null;
        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = await DescriptorAsync(control);
            if (!descriptor.Contains("PDF") && !descriptor.Contains("ADOBE") && !descriptor.Contains("VISTA")) continue;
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
            for (var h = 0; h < totalEncabezados; h++) textos.Add(Normalizar(await encabezados.Nth(h).InnerTextAsync()));
            if (!textos.Any(x => x.Contains("NUMERO") && x.Contains("DOCUMENT")) || !textos.Any(x => x.Contains("VISTA PREVIA") && x.Contains("DOCUMENT"))) continue;
            var id = await tabla.GetAttributeAsync("id");
            if (!string.IsNullOrWhiteSpace(id)) resultado.Add(id);
        }
        return resultado.Distinct(StringComparer.Ordinal).ToList();
    }

    private static async Task<DateTime?> ObtenerFechaIngresoTramiteAsync(IPage pagina, string numeroTramite, int timeoutMs)
    {
        var input = pagina.GetByLabel("Número de Trámite", new() { Exact = false }).First;
        if (await input.CountAsync() == 0) input = pagina.Locator("input[type='text']:visible").Last;
        if (await input.CountAsync() == 0) return null;
        await input.FillAsync(numeroTramite);
        var consultar = pagina.GetByRole(AriaRole.Button, new() { Name = "Consultar", Exact = false }).First;
        if (await consultar.CountAsync() == 0) consultar = pagina.Locator("input[type='submit'][value*='Consultar' i],button:has-text('Consultar')").First;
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
            var coincidencia = Regex.Match(Normalizar(textoPagina), @"FECHA\s+INGRESO[^0-9]{0,80}(\d{1,2}/\d{1,2}/\d{4})");
            if (coincidencia.Success && DateTime.TryParseExact(coincidencia.Groups[1].Value,
                new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" }, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var fechaPagina)) return fechaPagina.Date;
            await Task.Delay(350);
        }
        return null;
    }

    private static async Task<string> ObtenerNombreClienteAsync(IFrame frame, IReadOnlyList<string> tablasDocumentos)
    {
        var cabeceras = frame.Locator(".sri-razon-social-cabecera,[class*='razon-social' i],[class*='razonsocial' i]");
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
                if (texto.Contains("RAZON") && texto.Contains("SOCIAL")) { indiceRazonSocial = i; break; }
            }
            if (indiceRazonSocial < 0) continue;
            var filas = tabla.Locator(":scope > tbody > tr");
            var totalFilas = await filas.CountAsync();
            for (var i = 0; i < totalFilas; i++)
            {
                var celdas = filas.Nth(i).Locator(":scope > td");
                if (await celdas.CountAsync() <= indiceRazonSocial) continue;
                var nombre = Regex.Replace(await celdas.Nth(indiceRazonSocial).InnerTextAsync(), @"\s+", " ").Trim();
                if (!string.IsNullOrWhiteSpace(nombre)) return nombre;
            }
        }
        return string.Empty;
    }

    private static async Task<List<CandidatoProvidencia>> ObtenerCandidatosAsync(IFrame frame, string numeroTramite,
        string idTabla, DateTime fechaIngresoTramite, bool validarTramiteEnFila = true)
    {
        var resultado = new List<CandidatoProvidencia>();
        var anioTramite = ExtraerAnio(numeroTramite);
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        if (await tabla.CountAsync() == 0) return resultado;
        var encabezados = tabla.Locator(":scope > thead > tr > th");
        var totalEncabezados = await encabezados.CountAsync();
        var indiceVista = -1;
        var indiceTramite = -1;
        var indiceFechaNotificacion = -1;
        var indiceNumeroDocumento = -1;
        for (var h = 0; h < totalEncabezados; h++)
        {
            var texto = Normalizar(await encabezados.Nth(h).InnerTextAsync());
            if (texto.Contains("NUMERO") && texto.Contains("TRAMITE")) indiceTramite = h;
            if (texto.Contains("VISTA PREVIA") && texto.Contains("DOCUMENT")) indiceVista = h;
            if (texto.Contains("FECHA") && texto.Contains("NOTIFICACION")) indiceFechaNotificacion = h;
            if (texto.Contains("NUMERO") && texto.Contains("DOCUMENTO")) indiceNumeroDocumento = h;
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
            if (validarTramiteEnFila && indiceTramite >= 0 && await celdas.CountAsync() > indiceTramite)
            {
                var tramiteFila = (await celdas.Nth(indiceTramite).InnerTextAsync()).Trim();
                if (!string.IsNullOrEmpty(tramiteFila) && !Regex.IsMatch(tramiteFila, @"(?<!\d)" + Regex.Escape(numeroTramite) + @"(?!\d)")) continue;
            }
            var tipoFila = Regex.Replace(Normalizar(await celdas.First.InnerTextAsync()), @"\s+", " ");
            var esDocumentoPermitido = tipoFila is "PROVIDENCIA CONTESTACIONES TRAMITES" or "RESOLUCION CONTESTACIONES TRAMITES" or "RESOLUCION DE DEVOLUCION DE IMPUESTOS" or "RESOLUCION DE RECLAMO" or "PROVIDENCIA DE REQUERIMIENTO DE INFORMACION" or "PROVIDENCIA DE DEVOLUCION DE IMPUESTOS"
                || tipoFila.Contains("RESOLUCION DE COMPENSACION", StringComparison.Ordinal);
            if (!esDocumentoPermitido) continue;
            var numero = await ExtraerNumeroDocumentoAsync(fila, indiceNumeroDocumento);
            var fecha = ExtraerFecha(await celdas.Nth(indiceFechaNotificacion).InnerTextAsync());
            if (!fecha.HasValue || fecha.Value.Date < fechaIngresoTramite.Date) continue;
            // Las resoluciones de compensación pueden dividir su código en elementos que
            // el navegador no expone como un único texto. Se descarga la fila igual y el
            // PDF valida el número de trámite antes de aceptar cualquier resultado.
            if (string.IsNullOrWhiteSpace(numero) && !validarTramiteEnFila)
                numero = "COMPENSACION-" + fecha.Value.ToString("yyyyMMdd") + "-" + f;
            if (string.IsNullOrWhiteSpace(numero)) continue;
            var mismoAnio = !string.IsNullOrWhiteSpace(anioTramite) && string.Equals(anioTramite, ExtraerAnio(numero), StringComparison.Ordinal);
            resultado.Add(new(fila, celdas.Nth(indiceVista), numero, fecha, textoFila, mismoAnio));
        }
        return resultado.OrderByDescending(x => x.MismoAnio).ThenByDescending(x => x.Fecha ?? DateTime.MinValue).ToList();
    }

    private static async Task<bool> AvanzarPaginaDocumentosAsync(IFrame frame, string idTabla)
    {
        var tabla = frame.Locator($"table[id='{idTabla}']").First;
        if (await tabla.CountAsync() == 0) return false;
        var paginador = tabla.Locator(":scope > tfoot .rich-datascr").First;
        if (await paginador.CountAsync() == 0) return false;
        var paginaAnterior = string.Empty;
        try { paginaAnterior = (string.Join("", await paginador.Locator("td.rich-datascr-act").AllInnerTextsAsync())).Trim(); } catch { }
        var siguiente = int.TryParse(paginaAnterior, out var numeroPagina)
            ? paginador.Locator("td.rich-datascr-inact").Filter(new() { HasText = (numeroPagina + 1).ToString() }).First
            : paginador.Locator("xpath=.//td[contains(@class,'rich-datascr-button') and not(contains(@class,'rich-datascr-button-dsbld'))][.//a[normalize-space(.)='»']]").First;
        if (await siguiente.CountAsync() == 0 || !await siguiente.IsVisibleAsync())
            siguiente = paginador.Locator("xpath=.//td[contains(@class,'rich-datascr-button') and not(contains(@class,'rich-datascr-button-dsbld'))][.//a[normalize-space(.)='»']]").First;
        if (await siguiente.CountAsync() == 0 || !await siguiente.IsVisibleAsync()) return false;
        var primeraFilaAnterior = string.Empty;
        try { primeraFilaAnterior = (await tabla.Locator(":scope > tbody > tr").AllInnerTextsAsync()).FirstOrDefault() ?? string.Empty; } catch { }
        try { await siguiente.ClickAsync(new() { Timeout = 4000 }); } catch (PlaywrightException) { }
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            try
            {
                var tablaActual = frame.Locator($"table[id='{idTabla}']").First;
                var paginadorActual = tablaActual.Locator(":scope > tfoot .rich-datascr").First;
                var paginaActual = (string.Join("", await paginadorActual.Locator("td.rich-datascr-act").AllInnerTextsAsync())).Trim();
                if (!string.IsNullOrWhiteSpace(paginaActual) && paginaActual != paginaAnterior) return true;
                var primeraFilaActual = (await tablaActual.Locator(":scope > tbody > tr").AllInnerTextsAsync()).FirstOrDefault() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(primeraFilaAnterior) && primeraFilaActual != primeraFilaAnterior) return true;
            }
            catch { }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<string> ExtraerNumeroDocumentoAsync(ILocator fila, int indiceNumeroDocumento)
    {
        var celdas = fila.Locator(":scope > td");
        var total = await celdas.CountAsync();
        if (indiceNumeroDocumento >= 0)
        {
            if (indiceNumeroDocumento >= total) return string.Empty;
            var valor = Regex.Replace((await celdas.Nth(indiceNumeroDocumento).InnerTextAsync()).Trim(), @"\s+", string.Empty).ToUpperInvariant();
            return Regex.Match(valor, @"(?:\d{8,}[A-Z]{2,}\d+|[A-Z]{2,}\d+(?:-[A-Z0-9]+)+)").Value;
        }

        // Sin una columna identificada, sólo reconocer un código numérico SRI completo.
        // Una dirección como "FLORES 6-59 ENTRE BOLÍVAR" también satisface el patrón genérico con guiones.
        for (var i = 0; i < total; i++)
        {
            var valor = Regex.Replace((await celdas.Nth(i).InnerTextAsync()).Trim(), @"\s+", string.Empty).ToUpperInvariant();
            var numero = Regex.Match(valor, @"^\d{8,}[A-Z]{2,}\d+$").Value;
            if (!string.IsNullOrWhiteSpace(numero)) return numero;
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
        catch { return false; }
        finally { try { if (File.Exists(temporal)) File.Delete(temporal); } catch { } }
    }

    private static bool PdfArchivoContieneTramite(string ruta, string numeroTramite) => ContieneTramite(ExtraerTextoPdf(ruta), numeroTramite);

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

    private static async Task RegistrarRechazoAsync(string diagnostico, string numeroDocumento, string numeroTramite, int bytes, string texto)
    {
        var muestra = Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim();
        if (muestra.Length > 180) muestra = muestra[..180];
        await File.AppendAllTextAsync(Path.Combine(diagnostico, "pdf-rechazados.txt"),
            $"{DateTime.Now:O} | doc={numeroDocumento} | tramite={numeroTramite} | bytes={bytes} | texto={muestra}{Environment.NewLine}");
    }

    private static async Task GuardarCandidatosAsync(IEnumerable<CandidatoProvidencia> candidatos, string diagnostico, string tramite, string idTabla, int indiceTabla, int pagina)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"TRAMITE BUSCADO: {tramite}");
        sb.AppendLine($"TABLA: {idTabla}");
        sb.AppendLine($"PAGINA: {pagina}");
        foreach (var c in candidatos) sb.AppendLine($"prioridadAnio={c.MismoAnio} | {c.Fecha:dd/MM/yyyy} | {c.NumeroDocumento} | {c.Texto.Replace(Environment.NewLine, " | ")}");
        await File.WriteAllTextAsync(Path.Combine(diagnostico, $"candidatos-tabla-{indiceTabla:00}-pagina-{pagina:00}.txt"), sb.ToString());
    }

    private static Task<bool> AbrirSidebarAsync(IPage pagina) =>
        SriHistorialTramitesService.AbrirMenuLateralAsync(pagina);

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
                    frame.Locator("a:visible,button:visible,[role='menuitem']:visible,[role='treeitem']:visible").Filter(new() { HasText = texto }),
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
            var clic = candidato.Locator("xpath=ancestor-or-self::*[self::a or self::button or @role='menuitem' or @role='treeitem' or @onclick][1]").First;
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
                    (await ClickMenuTextoAsync(pagina, texto, false) || await ClickMenuTextoAsync(pagina, "Documentos notificados electronicamente", false))) return true;
                await buscador.FillAsync(string.Empty);
            }
            catch { }
        }
        return false;
    }

    private static async Task<IPage?> AbrirDocumentosDesdeMenuAsync(IBrowserContext contexto, IPage pagina)
    {
        var textos = new[] { "Documentos notificados electrónicamente", "Documentos notificados electronicamente" };
        var aparecio = await EsperarMenuTextoAsync(pagina, textos, 12);
        var clic = aparecio && (await ClickMenuTextoAsync(pagina, textos[0], false) || await ClickMenuTextoAsync(pagina, textos[1], false));
        if (!clic)
        {
            var moduloYaAbierto = await EsperarModuloDocumentosAsync(contexto, pagina, 6);
            if (moduloYaAbierto is not null) return moduloYaAbierto;
            clic = await BuscarServicioYClicarAsync(pagina, textos[0]);
        }
        if (!clic) return null;
        var modulo = await EsperarModuloDocumentosAsync(contexto, pagina, 25);
        if (modulo is not null) return modulo;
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

    private static bool EsConsultaSinDocumentos(string texto) =>
        texto.Contains("CONSULTA DE DOCUMENTOS") && texto.Contains("NO CUENTA CON DOCUMENTOS FIRMADOS ELECTRONICAMENTE");

    private static async Task<IPage?> EsperarModuloDocumentosAsync(IBrowserContext contexto, IPage original, int timeoutSegundos = 25)
    {
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var p in contexto.Pages.Where(x => !x.IsClosed).Reverse())
            {
                if (EsPantallaLogin(p)) continue;
                foreach (var frame in p.Frames)
                {
                    try
                    {
                        var body = Normalizar(await frame.EvaluateAsync<string>("() => document.body?.innerText ?? ''"));
                        if ((body.Contains("CONSULTA DE DOCUMENTOS") && body.Contains("VISTA PREVIA DEL DOCUMENTO"))
                            || EsConsultaSinDocumentos(body)) return p;
                    }
                    catch (PlaywrightException) { }
                }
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
                    var body = Normalizar(await frame.EvaluateAsync<string>("() => document.body?.innerText ?? ''"));
                    if ((body.Contains("NUMERO DE DOCUMENTO") && body.Contains("VISTA PREVIA DEL DOCUMENTO") && await frame.Locator("table").CountAsync() > 0)
                        || EsConsultaSinDocumentos(body)) return frame;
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
        DateTime? perfilEstableDesde = null;
        while (DateTime.UtcNow < limite)
        {
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return EstadoLogin.Indeterminado;
            if (await EsPerfilAutenticadoAsync(pagina))
            {
                perfilEstableDesde ??= DateTime.UtcNow;
                if (DateTime.UtcNow - perfilEstableDesde.Value >= TimeSpan.FromSeconds(4)) return EstadoLogin.Correcto;
            }
            else perfilEstableDesde = null;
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
        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
        if (EsPantallaLogin(pagina)) return false;
        try
        {
            if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0) return false;
        }
        catch { }
        if (!pagina.Url.Contains("/sri-en-linea/", StringComparison.OrdinalIgnoreCase)) return false;

        // Keycloak redirige exclusivamente a esta ruta después de autenticar. El texto
        // interno cambia entre versiones del portal y no siempre contiene RUC o razón social.
        if (pagina.Url.Contains("/sri-en-linea/contribuyente/perfil", StringComparison.OrdinalIgnoreCase))
            return true;

        try
        {
            var ruc = pagina.Locator(".sri-ruc-cabecera:visible").First;
            if (await ruc.CountAsync() > 0)
            {
                var textoRuc = (await ruc.InnerTextAsync()).Trim();
                if (textoRuc.Count(char.IsDigit) >= 10) return true;
            }
        }
        catch { }

        try
        {
            var salir = pagina.Locator("a[href*='salir']:visible, [title*='Cerrar sesi' i]:visible, [aria-label*='Cerrar sesi' i]:visible").First;
            if (await salir.CountAsync() > 0) return true;
        }
        catch { }

        try
        {
            var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
            if (body.Contains("CAMBIO DE CLAVE") || body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") ||
                body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES"))
                return true;

            return false;
        }
        catch { return false; }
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

    private static bool EsPantallaLogin(IPage pagina) =>
        pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) || pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);

    private static bool EsLoginRechazado(string body) =>
        body.Contains("CLAVE INVALIDA") || body.Contains("CLAVE INACTIVA") || body.Contains("INTENTO FALLIDO") ||
        body.Contains("CLAVE INCORRECTA") || body.Contains("DATOS INCORRECTOS") || body.Contains("CREDENCIALES INVALIDAS") || body.Contains("USUARIO O CLAVE");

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

    private static string ExtraerAnio(string valor)
    {
        var m = Regex.Match(valor ?? string.Empty, @"20\d{2}");
        return m.Success ? m.Value : string.Empty;
    }

    private static DateTime? ExtraerFecha(string texto)
    {
        var match = Regex.Match(texto, @"\b\d{1,2}/\d{1,2}/\d{4}\b");
        if (!match.Success) return null;
        return DateTime.TryParseExact(match.Value, new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;
    }

    private static bool EsPdf(byte[]? bytes) =>
        bytes is { Length: > 500 } && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' && bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    private static string SanitizarNombre(string valor) => string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private static string SanitizarNombreCarpeta(string valor)
    {
        var nombre = Regex.Replace(valor ?? string.Empty, @"\s+", " ").Trim();
        var invalidos = Path.GetInvalidFileNameChars();
        nombre = new string(nombre.Where(c => !invalidos.Contains(c)).ToArray()).Trim().TrimEnd('.');
        if (nombre is "." or "..") return string.Empty;
        if (nombre.Length > 120) nombre = nombre[..120].Trim().TrimEnd('.');
        return nombre;
    }

    private static string SoloAlfanumerico(string valor) => new((valor ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());

    private static string Normalizar(string texto) => Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");

    private static async Task GuardarDiagnosticoNavegacionAsync(IPage pagina, string carpeta, string nombre)
    {
        var marca = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var baseNombre = $"{marca}-{SanitizarNombre(nombre)}";
        try
        {
            await pagina.ScreenshotAsync(new() { Path = Path.Combine(carpeta, $"{baseNombre}.png"), FullPage = true });
        }
        catch { }
        try
        {
            await File.WriteAllTextAsync(Path.Combine(carpeta, $"{baseNombre}.html"), await pagina.ContentAsync());
        }
        catch { }
        var resumen = new StringBuilder();
        resumen.AppendLine($"URL={pagina.Url}");
        try
        {
            var modal = pagina.Locator("[role='dialog']:visible,.p-dialog:visible,.modal:visible").First;
            if (await modal.CountAsync() > 0) resumen.AppendLine($"MODAL={Regex.Replace(await modal.InnerTextAsync(), @"\s+", " ").Trim()}");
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
        if (!_sesionCompartida && _contexto is not null) await _contexto.CloseAsync();
        _playwright?.Dispose();
    }
}
