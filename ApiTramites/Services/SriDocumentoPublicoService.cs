using ApiTramites.Models;
using Microsoft.Playwright;

namespace ApiTramites.Services;

public sealed class SriDocumentoPublicoService : IAsyncDisposable
{
    private readonly string _url;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public SriDocumentoPublicoService(string url, int timeoutSegundos, bool headless)
    {
        _url = url;
        _timeoutMs = timeoutSegundos * 1000;
        _headless = headless;
    }

    public async Task InicializarAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = _headless });
    }

    public async Task<ResultadoDocumentoPublico> ConsultarYDescargarAsync(string numeroDocumento, string identificacion, string carpetaDestino)
    {
        if (_browser is null) throw new InvalidOperationException("SriDocumentoPublicoService no fue inicializado.");
        if (string.IsNullOrWhiteSpace(numeroDocumento)) return new(false, false, numeroDocumento, Mensaje: "Falta el número de providencia/documento.");
        if (string.IsNullOrWhiteSpace(identificacion)) return new(false, false, numeroDocumento, Mensaje: "La consulta pública requiere Número de Identificación.");

        Directory.CreateDirectory(carpetaDestino);
        var diag = Path.Combine(carpetaDestino, "diagnostico");
        Directory.CreateDirectory(diag);

        await using var contexto = await _browser.NewContextAsync(new BrowserNewContextOptions { AcceptDownloads = true });
        var pagina = await contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            await pagina.GotoAsync(_url, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = _timeoutMs });

            var visibles = pagina.Locator("input[type='text']:visible");
            if (await visibles.CountAsync() < 2)
            {
                await GuardarDiag(pagina, diag, "sin-campos");
                return new(false, false, numeroDocumento, Mensaje: "No se encontraron los dos campos visibles del formulario público del SRI.");
            }

            var campoDocumento = visibles.Nth(0);
            var campoIdentificacion = visibles.Nth(1);

            await campoDocumento.FillAsync(numeroDocumento);
            await campoIdentificacion.FillAsync(identificacion);

            var docEscrito = (await campoDocumento.InputValueAsync()).Trim();
            var idEscrita = (await campoIdentificacion.InputValueAsync()).Trim();

            if (docEscrito != numeroDocumento || idEscrita != identificacion)
            {
                await GuardarDiag(pagina, diag, "valores-no-escritos");
                return new(false, false, numeroDocumento, Mensaje: $"No se conservaron los valores en el formulario. Documento='{docEscrito}', Identificación='{idEscrita}'.");
            }

            await GuardarDiag(pagina, diag, "antes-buscar");

            var botonBuscar = pagina.GetByRole(AriaRole.Button, new() { Name = "Buscar", Exact = true });
            if (await botonBuscar.CountAsync() == 0)
                botonBuscar = pagina.Locator("input[type='submit'][value='Buscar'],input[type='button'][value='Buscar'],button:has-text('Buscar')").First;

            if (await botonBuscar.CountAsync() == 0)
            {
                await GuardarDiag(pagina, diag, "sin-boton-buscar");
                return new(false, false, numeroDocumento, Mensaje: "No se encontró el botón Buscar del formulario del SRI.");
            }

            await botonBuscar.ClickAsync();

            var limite = DateTime.UtcNow.AddMilliseconds(_timeoutMs);
            ILocator? filaEncontrada = null;

            while (DateTime.UtcNow < limite)
            {
                await Task.Delay(500);
                var filas = pagina.Locator("table tbody tr");
                var total = await filas.CountAsync();

                for (var i = 0; i < total; i++)
                {
                    var fila = filas.Nth(i);
                    var texto = (await fila.InnerTextAsync()).Trim();
                    if (texto.Contains(numeroDocumento, StringComparison.OrdinalIgnoreCase))
                    {
                        filaEncontrada = fila;
                        break;
                    }
                }

                if (filaEncontrada is not null) break;

                var body = (await pagina.Locator("body").InnerTextAsync()).ToUpperInvariant();
                if (body.Contains("NO SE ENCONTR") || body.Contains("NO EXISTE") || body.Contains("SIN RESULTADOS")) break;
            }

            await GuardarDiag(pagina, diag, "despues-buscar");

            if (filaEncontrada is null)
                return new(false, false, numeroDocumento, Mensaje: "Los campos se llenaron y se pulsó Buscar correctamente, pero el SRI no devolvió coincidencias para ese documento e identificación.");

            var detalleFila = (await filaEncontrada.InnerTextAsync()).Trim();
            var nombreSeguro = string.Concat(numeroDocumento.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
            var ruta = Path.Combine(carpetaDestino, $"{nombreSeguro}.pdf");

            var candidatos = filaEncontrada.Locator("a,button,input[type='button'],input[type='submit'],img");
            var totalCandidatos = await candidatos.CountAsync();

            for (var i = 0; i < totalCandidatos; i++)
            {
                var candidato = candidatos.Nth(i);
                try
                {
                    var descarga = await pagina.RunAndWaitForDownloadAsync(async () => await candidato.ClickAsync(),
                        new PageRunAndWaitForDownloadOptions { Timeout = 5000 });
                    await descarga.SaveAsAsync(ruta);
                    if (File.Exists(ruta) && new FileInfo(ruta).Length > 0)
                        return new(true, true, numeroDocumento, ruta, "PDF descargado desde la consulta pública del SRI.", detalleFila);
                }
                catch (TimeoutException) { }
                catch (PlaywrightException) { }
            }

            return new(true, false, numeroDocumento, Mensaje: "El documento existe, pero el SRI no inició una descarga directa del PDF. Hace falta capturar el visor/popup.", DetalleFila: detalleFila);
        }
        catch (PlaywrightException ex)
        {
            try { await GuardarDiag(pagina, diag, "error"); } catch { }
            return new(false, false, numeroDocumento, Mensaje: $"Error navegando la consulta pública del SRI: {ex.Message}");
        }
    }

    private static async Task GuardarDiag(IPage pagina, string carpeta, string nombre)
    {
        var marca = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        await pagina.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(carpeta, $"{marca}-{nombre}.png"), FullPage = true });
        await File.WriteAllTextAsync(Path.Combine(carpeta, $"{marca}-{nombre}.html"), await pagina.ContentAsync());
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null) await _browser.CloseAsync();
        _playwright?.Dispose();
    }
}
