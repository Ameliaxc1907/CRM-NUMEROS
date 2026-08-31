using ApiTramites.Models;
using Microsoft.Playwright;

namespace ApiTramites.Services;

public sealed class SriService : IAsyncDisposable
{
    private readonly string _url;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public SriService(string url, int timeoutSegundos, bool headless)
    {
        _url = url;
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

    public async Task<ResultadoConsulta> ConsultarAsync(string numeroTramite)
    {
        if (_browser is null)
            throw new InvalidOperationException("SriService no fue inicializado.");

        await using var contexto = await _browser.NewContextAsync();
        var pagina = await contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            await pagina.GotoAsync(_url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });

            var input = pagina.GetByLabel("Número de Trámite", new() { Exact = false });
            if (await input.CountAsync() == 0)
                input = pagina.Locator("input[type='text']").Last;

            await input.FillAsync(numeroTramite);

            var boton = pagina.GetByRole(AriaRole.Button, new()
            {
                Name = "Consultar",
                Exact = false
            });

            if (await boton.CountAsync() == 0)
                boton = pagina.Locator("input[type='submit'],button")
                    .Filter(new() { HasText = "Consultar" })
                    .First;

            await boton.ClickAsync();

            var limite = DateTime.UtcNow.AddMilliseconds(_timeoutMs);
            while (DateTime.UtcNow < limite)
            {
                await Task.Delay(350);

                var filas = pagina.Locator("table tr");
                var totalFilas = await filas.CountAsync();

                for (var i = 0; i < totalFilas; i++)
                {
                    var celdas = filas.Nth(i).Locator("td");
                    if (await celdas.CountAsync() < 2) continue;

                    var primera = Normalizar(await celdas.Nth(0).InnerTextAsync());
                    var segunda = Normalizar(await celdas.Nth(1).InnerTextAsync());

                    if (string.IsNullOrWhiteSpace(segunda)) continue;
                    if (primera.Contains("FECHA INGRESO")) continue;

                    var estado = MapearEstado(segunda);
                    if (estado is not null)
                        return estado;
                }

                var body = Normalizar(await pagina.Locator("body").InnerTextAsync());
                if (body.Contains("NO EXISTE") || body.Contains("NO ENCONTRADO") || body.Contains("NO SE ENCONTRO"))
                    return new(false, string.Empty, "Trámite no encontrado en el SRI.");
            }

            return new(false, string.Empty,
                "El SRI respondió, pero no fue posible identificar el estado del trámite antes de agotar el tiempo de espera.");
        }
        catch (TimeoutException)
        {
            return new(false, string.Empty, "Tiempo de espera agotado al consultar el SRI.");
        }
        catch (PlaywrightException ex)
        {
            return new(false, string.Empty, $"Error de navegación SRI: {ex.Message}");
        }
    }

    private static ResultadoConsulta? MapearEstado(string estadoSri)
    {
        var valor = Normalizar(estadoSri);

        if (valor.Contains("NOTIFICADO"))
            return new(true, "NOTIFICADO", null, valor, false);

        if (valor.Contains("ANULADO"))
            return new(true, "ANULADO", null, valor, false);

        if (valor.Contains("ANALISIS"))
            return new(true, "EN ANALISIS", null, valor, false);

        if (valor.Contains("INGRESADO"))
            return new(true, "INGRESADO", null, valor, false);

        if (valor.Contains("REVISION") || valor.Contains("PROVIDENCIA"))
            return new(true, "PROVIDENCIA", null, valor, true);

        return null;
    }

    private static string Normalizar(string texto)
    {
        return texto
            .Trim()
            .ToUpperInvariant()
            .Replace("Á", "A")
            .Replace("É", "E")
            .Replace("Í", "I")
            .Replace("Ó", "O")
            .Replace("Ú", "U")
            .Replace("Ü", "U");
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
            await _browser.CloseAsync();

        _playwright?.Dispose();
    }
}
