using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ApiTramites.Models;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

/// <summary>
/// Último recorrido para trámites en línea cuya contestación no aparece en el
/// historial: Devoluciones (TAX refund) / Devolución de impuesto a la renta /
/// Consultar Resoluciones de Devolución.
/// </summary>
internal sealed class SriResolucionRentaService
{
    private const string UrlPerfil =
        "https://srienlinea.sri.gob.ec/sri-en-linea/contribuyente/perfil";

    private readonly IBrowserContext _contexto;
    private readonly string _perfilChrome;
    private readonly int _timeoutMs;

    private sealed record TablaResoluciones(IFrame Frame, ILocator Tabla);

    public SriResolucionRentaService(IBrowserContext contexto, string perfilChrome, int timeoutMs)
    {
        _contexto = contexto;
        _perfilChrome = perfilChrome;
        _timeoutMs = timeoutMs;
    }

    public async Task<ResultadoBusquedaProvidencia> BuscarAsync(string numeroTramite, string carpetaDestino)
    {
        Directory.CreateDirectory(carpetaDestino);
        var carpetaResoluciones = Path.Combine(carpetaDestino, "resolucion-renta");
        Directory.CreateDirectory(carpetaResoluciones);

        var pagina = _contexto.Pages.LastOrDefault(p => !p.IsClosed) ?? await _contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            Console.WriteLine("[SRI-RENTA] Consultando Resoluciones de Devolución como recorrido alternativo...");
            TablaResoluciones? tabla = null;
            for (var intento = 1; intento <= 2 && tabla is null; intento++)
            {
                var modulo = await AbrirModuloRentaAsync(pagina);
                if (modulo is null)
                {
                    Console.WriteLine($"[SRI-RENTA] Intento {intento}: no se abrió el módulo de devolución de renta.");
                    continue;
                }

                pagina = modulo;
                if (EsPantallaLogin(pagina))
                    return new(false, false, numeroTramite,
                        Mensaje: "La sesión del SRI terminó antes de consultar las resoluciones de devolución de renta.");

                await AceptarAvisoAsync(pagina);
                tabla = await EsperarTablaAsync(_contexto, pagina, 5);
                if (tabla is null && await ClickOpcionConsultaAsync(pagina))
                    tabla = await EsperarTablaAsync(_contexto, pagina, 20);

                if (tabla is null && intento < 2)
                    Console.WriteLine("[SRI-RENTA] La consulta no abrió en el primer intento; se reiniciará el recorrido desde el perfil.");
            }

            if (tabla is null)
                return new(true, false, numeroTramite,
                    Mensaje: "Se intentó el recorrido Devolución de impuesto a la renta, pero no se abrió Consultar Resoluciones de Devolución.");

            for (var numeroPagina = 1; numeroPagina <= 50; numeroPagina++)
            {
                var documento = await BuscarEnPaginaAsync(tabla, pagina, numeroTramite, carpetaResoluciones);
                if (documento is not null)
                {
                    Console.WriteLine($"[SRI-RENTA] OK: resolución {documento.NumeroDocumento} descargada y validada.");
                    return new(true, true, numeroTramite,
                        NumeroProvidencia: documento.NumeroDocumento,
                        RutaPdf: documento.RutaPdf,
                        FechaNotificacion: documento.FechaNotificacion,
                        Mensaje: "Contestación encontrada en Consultar Resoluciones de Devolución de impuesto a la renta.")
                    {
                        Documentos = new[] { documento }
                    };
                }

                if (!await AvanzarPaginaAsync(tabla)) break;
            }

            return new(true, false, numeroTramite,
                Mensaje: $"Se consultaron las Resoluciones de Devolución de impuesto a la renta, pero no se encontró el trámite {numeroTramite}.");
        }
        catch (PlaywrightException ex)
        {
            return new(true, false, numeroTramite,
                Mensaje: "No se pudo completar el recorrido alternativo de devolución de renta: " + ex.Message);
        }
        catch (Exception ex)
        {
            return new(true, false, numeroTramite,
                Mensaje: "Error buscando la resolución de devolución de renta: " + ex.Message);
        }
    }

    private async Task<IPage?> AbrirModuloRentaAsync(IPage pagina)
    {
        Console.WriteLine("[SRI-RENTA] 1. Regresando al perfil autenticado...");
        await pagina.GotoAsync(UrlPerfil, new()
        {
            WaitUntil = WaitUntilState.Commit,
            Timeout = _timeoutMs
        });
        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(pagina);
        if (EsPantallaLogin(pagina)) return pagina;

        try
        {
            await pagina.WaitForLoadStateAsync(LoadState.DOMContentLoaded,
                new() { Timeout = Math.Min(_timeoutMs, 10_000) });
        }
        catch (TimeoutException) { }

        for (var i = 0; i < 3; i++)
        {
            if (!await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(pagina)) break;
            await Task.Delay(250);
        }

        Console.WriteLine("[SRI-RENTA] 2. Abriendo menú lateral...");
        if (!await SriHistorialTramitesService.AbrirMenuLateralAsync(pagina))
        {
            Console.WriteLine("[SRI-RENTA] No se pudo abrir el menú lateral.");
            return null;
        }
        Console.WriteLine("[SRI-RENTA] 3. Abriendo Devoluciones (TAX refund)...");
        if (!await ClickMenuLateralAsync(pagina, "DEVOLUCIONES (TAX REFUND)"))
        {
            Console.WriteLine("[SRI-RENTA] No se encontró Devoluciones (TAX refund).");
            return null;
        }
        if (!await EsperarTextoAsync(pagina, "DEVOLUCION DE IMPUESTO A LA RENTA", 12))
        {
            Console.WriteLine("[SRI-RENTA] No apareció Devolución de impuesto a la renta.");
            return null;
        }
        Console.WriteLine("[SRI-RENTA] 4. Abriendo Devolución de impuesto a la renta...");
        if (!await ClickMenuLateralAsync(pagina, "DEVOLUCION DE IMPUESTO A LA RENTA"))
        {
            Console.WriteLine("[SRI-RENTA] No se pudo pulsar Devolución de impuesto a la renta.");
            return null;
        }

        var modulo = await EsperarPaginaRentaAsync(pagina, 25);
        Console.WriteLine(modulo is null
            ? "[SRI-RENTA] El módulo de devolución de renta no terminó de abrir."
            : "[SRI-RENTA] 5. Módulo de devolución de renta abierto.");
        return modulo;
    }

    private async Task<IPage?> EsperarPaginaRentaAsync(IPage original, int timeoutSegundos)
    {
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var pagina in _contexto.Pages.Where(p => !p.IsClosed).Reverse())
            {
                if (EsPantallaLogin(pagina)) return pagina;
                try
                {
                    var body = Normalizar(await pagina.Locator("body").InnerTextAsync(new() { Timeout = 1500 }));
                    if (pagina.Url.Contains("devoluciones-renta", StringComparison.OrdinalIgnoreCase) ||
                        body.Contains("ENVIAR PRESOLICITUD") ||
                        body.Contains("CONSULTAR RESOLUCIONES DE DEVOLUCION"))
                        return pagina;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return original.Url.Contains("devoluciones-renta", StringComparison.OrdinalIgnoreCase) ? original : null;
    }

    private static async Task<bool> ClickMenuLateralAsync(IPage pagina, string texto)
    {
        var objetivo = Normalizar(texto);
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                var candidatos = frame.Locator("a:visible,button:visible,[role='menuitem']:visible,[role='treeitem']:visible,li:visible,span:visible");
                string[] descriptores;
                try
                {
                    descriptores = await candidatos.EvaluateAllAsync<string[]>(@"els => els.map(e => [
                        e.innerText || '', e.getAttribute('value') || '', e.getAttribute('title') || '',
                        e.getAttribute('alt') || '', e.getAttribute('aria-label') || ''
                    ].join(' '))");
                }
                catch { continue; }

                var indices = descriptores
                    .Select((valor, indice) => new { Valor = Normalizar(valor), Indice = indice })
                    .Where(x => x.Valor.Contains(objetivo))
                    .OrderBy(x => x.Valor.Length)
                    .Select(x => x.Indice);

                foreach (var indice in indices)
                {
                    var candidato = candidatos.Nth(indice);
                    try
                    {
                        var box = await candidato.BoundingBoxAsync();
                        if (box is null || box.X >= 450) continue;
                        var clic = candidato.Locator("xpath=ancestor-or-self::*[self::a or self::button or @role='menuitem' or @role='treeitem' or @onclick][1]").First;
                        if (await clic.CountAsync() == 0) clic = candidato;
                        await clic.ClickAsync(new() { Timeout = 3500 });
                        return true;
                    }
                    catch { }
                }
            }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<bool> EsperarTextoAsync(IPage pagina, string texto, int timeoutSegundos)
    {
        var objetivo = Normalizar(texto);
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                try
                {
                    if (Normalizar(await frame.Locator("body").InnerTextAsync(new() { Timeout = 1500 })).Contains(objetivo))
                        return true;
                }
                catch { }
            }
            await Task.Delay(300);
        }
        return false;
    }

    private async Task<DocumentoTramiteDescargado?> BuscarEnPaginaAsync(
        TablaResoluciones origen,
        IPage pagina,
        string numeroTramite,
        string carpetaDestino)
    {
        var tabla = origen.Tabla;
        var encabezados = tabla.Locator("th");
        var indiceTramite = -1;
        var indiceResolucion = -1;
        var indiceFecha = -1;
        var indiceArchivo = -1;

        for (var i = 0; i < await encabezados.CountAsync(); i++)
        {
            var texto = Normalizar(await encabezados.Nth(i).InnerTextAsync());
            if (texto.Contains("TRAMITE")) indiceTramite = i;
            if (texto.Contains("RESOLUCION")) indiceResolucion = i;
            if (texto.Contains("FECHA") && texto.Contains("CARGA")) indiceFecha = i;
            if (texto.Contains("ARCHIVO")) indiceArchivo = i;
        }

        if (indiceTramite < 0 || indiceResolucion < 0 || indiceArchivo < 0) return null;

        var filas = tabla.Locator("tr");
        for (var i = 0; i < await filas.CountAsync(); i++)
        {
            var fila = filas.Nth(i);
            var celdas = fila.Locator(":scope > td");
            if (await celdas.CountAsync() <= Math.Max(indiceArchivo, Math.Max(indiceTramite, indiceResolucion))) continue;

            var tramiteFila = SoloLetrasNumeros(await celdas.Nth(indiceTramite).InnerTextAsync());
            if (!string.Equals(tramiteFila, SoloLetrasNumeros(numeroTramite), StringComparison.OrdinalIgnoreCase)) continue;

            var numeroResolucion = SoloLetrasNumeros(await celdas.Nth(indiceResolucion).InnerTextAsync());
            if (string.IsNullOrWhiteSpace(numeroResolucion)) continue;

            DateTime? fecha = null;
            if (indiceFecha >= 0 && await celdas.CountAsync() > indiceFecha)
                fecha = ExtraerFecha(await celdas.Nth(indiceFecha).InnerTextAsync());

            var ruta = Path.Combine(carpetaDestino, SanitizarArchivo(numeroResolucion) + ".pdf");
            if (File.Exists(ruta) && new FileInfo(ruta).Length > 500 && PdfArchivoContieneTramite(ruta, numeroTramite))
                return new("RESOLUCIÓN DE DEVOLUCIÓN DE RENTA", numeroResolucion, ruta, fecha);

            var control = await ResolverDescargaAsync(celdas.Nth(indiceArchivo));
            if (control is null) continue;

            var bytes = await SriDescargaPdf.CapturarAsync(
                _contexto, pagina, control, _perfilChrome + "|RENTA|" + numeroResolucion);
            if (!EsPdf(bytes) || !PdfContieneTramite(bytes!, numeroTramite)) continue;

            await File.WriteAllBytesAsync(ruta, bytes!);
            if (!PdfArchivoContieneTramite(ruta, numeroTramite))
            {
                try { File.Delete(ruta); } catch { }
                continue;
            }

            return new("RESOLUCIÓN DE DEVOLUCIÓN DE RENTA", numeroResolucion, ruta, fecha);
        }

        return null;
    }

    private static async Task AceptarAvisoAsync(IPage pagina)
    {
        var limite = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                var controles = frame.Locator("button:visible,a:visible,input[type='button']:visible,input[type='submit']:visible");
                var total = Math.Min(await controles.CountAsync(), 40);
                for (var i = 0; i < total; i++)
                {
                    var control = controles.Nth(i);
                    if (!Normalizar(await DescriptorAsync(control)).Contains("ENTENDIDO")) continue;
                    try { await control.ClickAsync(new() { Timeout = 3000 }); } catch { }
                    return;
                }
            }
            await Task.Delay(250);
        }
    }

    private static async Task<bool> ClickOpcionConsultaAsync(IPage pagina)
    {
        var objetivo = "CONSULTAR RESOLUCIONES DE DEVOLUCION";
        var limite = DateTime.UtcNow.AddSeconds(12);
        while (DateTime.UtcNow < limite)
        {
            foreach (var frame in pagina.Frames)
            {
                var controles = frame.Locator("a:visible,button:visible,input[type='button']:visible,input[type='submit']:visible,[role='button']:visible,[onclick]:visible");
                var total = Math.Min(await controles.CountAsync(), 80);
                for (var i = 0; i < total; i++)
                {
                    var control = controles.Nth(i);
                    if (!Normalizar(await DescriptorAsync(control)).Contains(objetivo)) continue;
                    try
                    {
                        await control.ClickAsync(new() { Timeout = 4000 });
                        return true;
                    }
                    catch
                    {
                        try
                        {
                            await control.EvaluateAsync("element => element.click()");
                            return true;
                        }
                        catch { }
                    }
                }
            }
            await Task.Delay(300);
        }
        return false;
    }

    private static async Task<TablaResoluciones?> EsperarTablaAsync(
        IBrowserContext contexto, IPage original, int timeoutSegundos)
    {
        var limite = DateTime.UtcNow.AddSeconds(timeoutSegundos);
        while (DateTime.UtcNow < limite)
        {
            foreach (var pagina in contexto.Pages.Where(p => !p.IsClosed).Reverse())
            {
                foreach (var frame in pagina.Frames)
                {
                    TablaResoluciones? encontrada = null;
                    var tablas = frame.Locator("table");
                    var total = await tablas.CountAsync();
                    for (var i = 0; i < total; i++)
                    {
                        var tabla = tablas.Nth(i);
                        string encabezado;
                        try { encabezado = Normalizar(string.Join(" ", await tabla.Locator("th").AllInnerTextsAsync())); }
                        catch { continue; }
                        if (encabezado.Contains("TRAMITE") && encabezado.Contains("RESOLUCION") && encabezado.Contains("ARCHIVO"))
                            encontrada = new(frame, tabla);
                    }
                    if (encontrada is not null) return encontrada;
                }
            }
            if (EsPantallaLogin(original)) return null;
            await Task.Delay(300);
        }
        return null;
    }

    private static async Task<ILocator?> ResolverDescargaAsync(ILocator celda)
    {
        var controles = celda.Locator("a:visible,button:visible,input[type='button']:visible,input[type='submit']:visible,img:visible");
        var total = await controles.CountAsync();
        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = Normalizar(await DescriptorAsync(control));
            if (!descriptor.Contains("DESCARG") && !descriptor.Contains("PDF") && !descriptor.Contains("VISUALIZ")) continue;
            if (await control.EvaluateAsync<string>("e => e.tagName") == "IMG")
            {
                var clic = control.Locator("xpath=ancestor::a[1]").First;
                if (await clic.CountAsync() > 0) return clic;
            }
            return control;
        }
        return null;
    }

    private static async Task<bool> AvanzarPaginaAsync(TablaResoluciones origen)
    {
        var primeraFila = (await origen.Tabla.Locator("tr").AllInnerTextsAsync()).Skip(1).FirstOrDefault() ?? string.Empty;
        var controles = origen.Frame.Locator("a:visible,button:visible,input[type='button']:visible,input[type='submit']:visible");
        var total = await controles.CountAsync();
        for (var i = 0; i < total; i++)
        {
            var control = controles.Nth(i);
            var descriptor = Normalizar(await DescriptorAsync(control));
            var esSiguiente = descriptor.Contains("SIGUIENTE") || descriptor.Contains("NEXT") ||
                              descriptor.Trim() is ">" or "»";
            if (!esSiguiente || descriptor.Contains("ULTIM") || descriptor.Contains("LAST") || descriptor.Contains(">>")) continue;
            try { await control.ClickAsync(new() { Timeout = 3500 }); }
            catch { continue; }

            var limite = DateTime.UtcNow.AddSeconds(8);
            while (DateTime.UtcNow < limite)
            {
                var actual = (await origen.Tabla.Locator("tr").AllInnerTextsAsync()).Skip(1).FirstOrDefault() ?? string.Empty;
                if (!string.Equals(actual, primeraFila, StringComparison.Ordinal)) return true;
                await Task.Delay(250);
            }
        }
        return false;
    }

    private static async Task<string> DescriptorAsync(ILocator control)
    {
        var partes = new List<string>();
        try { partes.Add(await control.InnerTextAsync(new() { Timeout = 1000 })); } catch { }
        foreach (var atributo in new[] { "value", "title", "alt", "aria-label", "href", "src", "id", "class" })
        {
            try
            {
                var valor = await control.GetAttributeAsync(atributo, new() { Timeout = 1000 });
                if (!string.IsNullOrWhiteSpace(valor)) partes.Add(valor);
            }
            catch { }
        }
        return string.Join(" ", partes);
    }

    private static DateTime? ExtraerFecha(string texto)
    {
        var match = Regex.Match(texto ?? string.Empty, @"\b\d{4}-\d{1,2}-\d{1,2}|\b\d{1,2}/\d{1,2}/\d{4}");
        if (!match.Success) return null;
        return DateTime.TryParse(match.Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            ? fecha.Date
            : null;
    }

    private static bool PdfContieneTramite(byte[] bytes, string numeroTramite)
    {
        var temporal = Path.Combine(Path.GetTempPath(), "sri-renta-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            File.WriteAllBytes(temporal, bytes);
            return PdfArchivoContieneTramite(temporal, numeroTramite);
        }
        catch { return false; }
        finally { try { if (File.Exists(temporal)) File.Delete(temporal); } catch { } }
    }

    private static bool PdfArchivoContieneTramite(string ruta, string numeroTramite)
    {
        var texto = new StringBuilder();
        try
        {
            using var pdf = PdfDocument.Open(ruta);
            foreach (var pagina in pdf.GetPages())
            {
                texto.AppendLine(UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(pagina));
                if (texto.Length > 300_000) break;
            }
        }
        catch { return false; }
        return SriDocumentoTramite.Corresponde(texto.ToString(), numeroTramite);
    }

    private static bool EsPdf(byte[]? bytes) =>
        bytes is { Length: > 500 } && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' && bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    private static bool EsPantallaLogin(IPage pagina) =>
        pagina.Url.Contains("/auth/realms/Internet/", StringComparison.OrdinalIgnoreCase) ||
        pagina.Url.Contains("login-actions", StringComparison.OrdinalIgnoreCase);

    private static string SoloLetrasNumeros(string valor) =>
        string.Concat((valor ?? string.Empty).Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static string SanitizarArchivo(string valor) =>
        string.Concat((valor ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private static string Normalizar(string texto) => Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");
}
