using System.Globalization;
using System.Text.RegularExpressions;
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
            Channel = SriChromeOculto.CanalNavegador(),
            ExecutablePath = SriChromeOculto.RutaEjecutableNavegador(),
            Headless = SriChromeOculto.UsarHeadlessReal(_headless),
            Args = SriChromeOculto.Argumentos(_headless),
            IgnoreDefaultArgs = SriChromeOculto.ArgumentosIgnorados(_headless)
        });
    }

    public async Task<ResultadoConsulta> ConsultarAsync(string numeroTramite)
    {
        if (_browser is null)
            throw new InvalidOperationException("SriService no fue inicializado.");

        await using var contexto = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            UserAgent = SriChromeOculto.AgenteUsuario(_headless),
            Locale = "es-EC"
        });
        await SriChromeOculto.PrepararContextoAsync(contexto);
        var pagina = await contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            try
            {
                await pagina.GotoAsync(_url, new PageGotoOptions
                {
                    // El portal del SRI puede dejar recursos secundarios pendientes en modo
                    // headless. El documento principal ya es suficiente para que Playwright
                    // espere y complete automáticamente las acciones sobre el formulario.
                    WaitUntil = WaitUntilState.Commit,
                    Timeout = _timeoutMs
                });

                try
                {
                    await pagina.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new()
                    {
                        Timeout = Math.Min(_timeoutMs, 10_000)
                    });
                }
                catch (TimeoutException)
                {
                    // Continúa: la página puede ser utilizable aunque el SRI no complete
                    // todos sus recursos antes de este límite.
                }
            }
            catch (TimeoutException)
            {
                return new(false, string.Empty, "Tiempo de espera agotado al abrir la consulta pública del SRI.");
            }

            var input = pagina.GetByLabel("Número de Trámite", new() { Exact = false });
            if (await input.CountAsync() == 0)
                input = pagina.Locator("input[type='text']:visible").Last;

            if (await input.CountAsync() == 0)
                return new(false, string.Empty, "No se encontró el campo Número de Trámite en la consulta pública del SRI.");

            try
            {
                await input.FillAsync(numeroTramite);
            }
            catch (TimeoutException)
            {
                return new(false, string.Empty, "El SRI abrió, pero no fue posible escribir el número de trámite antes del timeout.");
            }

            var boton = pagina.GetByRole(AriaRole.Button, new() { Name = "Consultar", Exact = false });
            if (await boton.CountAsync() == 0)
                boton = pagina.Locator("input[type='submit']:visible, input[type='button']:visible, button:visible")
                    .Filter(new() { HasText = "Consultar" }).First;

            if (await boton.CountAsync() == 0)
            {
                var candidatos = pagina.Locator("input[type='submit']:visible, input[type='button']:visible");
                var cantidad = await candidatos.CountAsync();
                for (var i = 0; i < cantidad; i++)
                {
                    var candidato = candidatos.Nth(i);
                    var value = (await candidato.GetAttributeAsync("value") ?? string.Empty).Trim();
                    if (Normalizar(value).Contains("CONSULTAR"))
                    {
                        boton = candidato;
                        break;
                    }
                }
            }

            if (await boton.CountAsync() == 0)
                return new(false, string.Empty, "No se encontró el botón Consultar en la consulta pública del SRI.");

            try
            {
                await boton.ClickAsync();
            }
            catch (TimeoutException)
            {
                return new(false, string.Empty, "Se encontró el botón Consultar, pero el clic no terminó antes del timeout.");
            }

            var limite = DateTime.UtcNow.AddMilliseconds(_timeoutMs);
            while (DateTime.UtcNow < limite)
            {
                await Task.Delay(350);

                foreach (var frame in pagina.Frames)
                {
                    var resultado = await BuscarEstadoEnFrameAsync(frame);
                    if (resultado is not null)
                    {
                        var texto = Normalizar(await frame.Locator("body").InnerTextAsync());
                        var match = Regex.Match(texto, @"FECHA\s+INGRESO[^0-9]{0,80}(\d{1,2}/\d{1,2}/\d{4})");
                        DateTime fechaIngreso;
                        if (match.Success && DateTime.TryParseExact(match.Groups[1].Value,
                            new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaIngreso))
                            resultado = resultado with { FechaIngreso = fechaIngreso.Date };
                        return resultado;
                    }
                }

                string body;
                try { body = Normalizar(await pagina.Locator("body").InnerTextAsync()); }
                catch { body = string.Empty; }

                if (body.Contains("NO EXISTE") || body.Contains("NO ENCONTRADO") || body.Contains("NO SE ENCONTRO"))
                    return new(false, string.Empty, "Trámite no encontrado en el SRI.");
            }

            return new(false, string.Empty,
                "El SRI respondió, pero no fue posible identificar el estado del trámite antes de agotar el tiempo de espera.");
        }
        catch (PlaywrightException ex)
        {
            return new(false, string.Empty, $"Error de navegación SRI: {ex.Message}");
        }
    }

    private static async Task<ResultadoConsulta?> BuscarEstadoEnFrameAsync(IFrame frame)
    {
        var tablas = frame.Locator("table");
        var totalTablas = await tablas.CountAsync();

        for (var i = 0; i < totalTablas; i++)
        {
            var tabla = tablas.Nth(i);
            string textoTabla;
            try { textoTabla = Normalizar(await tabla.InnerTextAsync()); }
            catch { continue; }

            if (!textoTabla.Contains("ESTADO TRAMITE"))
                continue;

            var filas = tabla.Locator("tr");
            var totalFilas = await filas.CountAsync();
            for (var f = 0; f < totalFilas; f++)
            {
                var celdas = filas.Nth(f).Locator("td");
                if (await celdas.CountAsync() < 2) continue;

                var primera = (await celdas.Nth(0).InnerTextAsync()).Trim();
                var segunda = (await celdas.Nth(1).InnerTextAsync()).Trim();
                if (string.IsNullOrWhiteSpace(segunda)) continue;

                DateTime fecha;
                var pareceFecha = DateTime.TryParseExact(
                    primera,
                    new[] { "dd/MM/yyyy", "d/M/yyyy" },
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out fecha);

                var estado = MapearEstado(segunda);
                if (pareceFecha && estado is not null)
                    return estado;
            }
        }

        var todasFilas = frame.Locator("tr:visible");
        var cantidadFilas = await todasFilas.CountAsync();
        for (var i = 0; i < cantidadFilas; i++)
        {
            var celdas = todasFilas.Nth(i).Locator("td");
            if (await celdas.CountAsync() < 2) continue;

            var primera = (await celdas.Nth(0).InnerTextAsync()).Trim();
            var segunda = (await celdas.Nth(1).InnerTextAsync()).Trim();
            DateTime fecha;
            if (!DateTime.TryParseExact(primera, new[] { "dd/MM/yyyy", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                continue;

            var estado = MapearEstado(segunda);
            if (estado is not null)
                return estado;
        }

        string textoFrame;
        try { textoFrame = Normalizar(await frame.Locator("body").InnerTextAsync()); }
        catch { textoFrame = string.Empty; }

        var estadoTexto = MapearEstado(textoFrame);
        if (estadoTexto is not null)
            return estadoTexto;

        return null;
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
        return (texto ?? string.Empty)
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
