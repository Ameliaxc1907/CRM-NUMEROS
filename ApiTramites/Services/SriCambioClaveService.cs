using Microsoft.Playwright;

namespace ApiTramites.Services;

public enum EstadoAccesoSri
{
    AccesoValido,
    RequiereCambioClave,
    CredencialesRechazadas,
    Indeterminado
}

public sealed record ResultadoValidacionAccesoSri(
    EstadoAccesoSri Estado,
    string Mensaje);

/// <summary>
/// Valida el acceso SRI antes de entrar al flujo autenticado de un trámite.
/// Detecta específicamente la pantalla obligatoria de cambio de clave para que
/// el Worker registre la novedad y continúe con el siguiente trámite.
/// </summary>
public sealed class SriCambioClaveService : IAsyncDisposable
{
    private readonly string _inicioUrl;
    private readonly string _perfilChrome;
    private readonly int _timeoutMs;
    private readonly bool _headless;
    private IPlaywright? _playwright;
    private IBrowserContext? _contexto;

    public SriCambioClaveService(string inicioUrl, string perfilChrome, int timeoutSegundos, bool headless)
    {
        _inicioUrl = inicioUrl;
        _perfilChrome = perfilChrome;
        _timeoutMs = Math.Max(15_000, timeoutSegundos * 1000);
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

    public async Task<ResultadoValidacionAccesoSri> VerificarAsync(string usuario, string clave)
    {
        if (_contexto is null)
            throw new InvalidOperationException("SriCambioClaveService no fue inicializado.");

        var pagina = _contexto.Pages.FirstOrDefault(p => !p.IsClosed) ?? await _contexto.NewPageAsync();
        pagina.SetDefaultTimeout(_timeoutMs);

        try
        {
            await pagina.GotoAsync(_inicioUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _timeoutMs
            });

            var estadoInicial = await DetectarEstadoAsync(pagina);
            if (estadoInicial == EstadoAccesoSri.RequiereCambioClave)
                return ResultadoCambioClave();
            if (estadoInicial == EstadoAccesoSri.AccesoValido)
                return new(EstadoAccesoSri.AccesoValido, "Sesión SRI disponible.");

            if (await pagina.Locator("input[type='password']:visible").CountAsync() == 0)
                await AbrirLoginAsync(pagina);

            var antesLogin = await EsperarEstadoAsync(pagina, 20_000, aceptarFormularioLogin: true);
            if (antesLogin == EstadoAccesoSri.RequiereCambioClave)
                return ResultadoCambioClave();
            if (antesLogin == EstadoAccesoSri.AccesoValido)
                return new(EstadoAccesoSri.AccesoValido, "Sesión SRI disponible.");
            if (antesLogin == EstadoAccesoSri.CredencialesRechazadas)
                return new(EstadoAccesoSri.CredencialesRechazadas, "El SRI rechazó las credenciales del cliente.");

            var usuarioInput = pagina.Locator("input:visible:not([type='password']):not([type='hidden']):not([type='submit']):not([type='button'])").First;
            var claveInput = pagina.Locator("input[type='password']:visible").First;
            if (await usuarioInput.CountAsync() == 0 || await claveInput.CountAsync() == 0)
                return new(EstadoAccesoSri.Indeterminado, "No se pudo validar preventivamente el estado de la clave SRI. El flujo normal continuará.");

            await usuarioInput.FillAsync(usuario);
            await claveInput.FillAsync(clave);

            var ingresar = pagina.Locator("input[type='submit'][value='Ingresar']:visible,input#kc-login:visible,button#kc-login:visible").First;
            if (await ingresar.CountAsync() == 0)
                ingresar = pagina.GetByRole(AriaRole.Button, new() { Name = "Ingresar", Exact = false }).First;

            if (await ingresar.CountAsync() == 0)
                return new(EstadoAccesoSri.Indeterminado, "No se encontró el botón Ingresar durante la validación preventiva. El flujo normal continuará.");

            try { await ingresar.ScrollIntoViewIfNeededAsync(); } catch { }
            await ingresar.ClickAsync();

            var despuesLogin = await EsperarEstadoAsync(
                pagina,
                Math.Min(_timeoutMs, 35_000),
                aceptarFormularioLogin: false);

            return despuesLogin switch
            {
                EstadoAccesoSri.RequiereCambioClave => ResultadoCambioClave(),
                EstadoAccesoSri.AccesoValido => new(EstadoAccesoSri.AccesoValido, "Acceso SRI validado."),
                EstadoAccesoSri.CredencialesRechazadas => new(EstadoAccesoSri.CredencialesRechazadas, "El SRI rechazó las credenciales del cliente."),
                _ => new(EstadoAccesoSri.Indeterminado, "No se pudo concluir preventivamente el estado del acceso SRI. El flujo normal continuará.")
            };
        }
        catch (PlaywrightException ex)
        {
            return new(EstadoAccesoSri.Indeterminado,
                "No se pudo completar la validación preventiva de la clave SRI: " + ex.Message);
        }
        catch (Exception ex)
        {
            return new(EstadoAccesoSri.Indeterminado,
                "No se pudo completar la validación preventiva de la clave SRI: " + ex.Message);
        }
    }

    private static ResultadoValidacionAccesoSri ResultadoCambioClave() =>
        new(
            EstadoAccesoSri.RequiereCambioClave,
            "Se debe actualizar la clave del cliente en el SRI antes de continuar con sus trámites.");

    private static async Task AbrirLoginAsync(IPage pagina)
    {
        foreach (var texto in new[] { "Iniciar sesión", "Iniciar sesion" })
        {
            var items = pagina.GetByText(texto, new() { Exact = false });
            var total = Math.Min(await items.CountAsync(), 10);
            for (var i = 0; i < total; i++)
            {
                try
                {
                    if (!await items.Nth(i).IsVisibleAsync()) continue;
                    await items.Nth(i).ClickAsync(new() { Timeout = 3000 });
                    return;
                }
                catch { }
            }
        }

        var acceso = pagina.Locator("[title*='Iniciar sesi' i]:visible,[aria-label*='Iniciar sesi' i]:visible,a:has-text('Iniciar'):visible").First;
        if (await acceso.CountAsync() > 0)
        {
            try { await acceso.ClickAsync(new() { Timeout = 3000 }); } catch { }
        }
    }

    private static async Task<EstadoAccesoSri> EsperarEstadoAsync(
        IPage pagina,
        int timeoutMs,
        bool aceptarFormularioLogin)
    {
        var limite = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < limite)
        {
            var estado = await DetectarEstadoAsync(pagina);
            if (estado != EstadoAccesoSri.Indeterminado)
            {
                if (aceptarFormularioLogin &&
                    estado == EstadoAccesoSri.Indeterminado &&
                    await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
                    return EstadoAccesoSri.Indeterminado;

                return estado;
            }

            if (aceptarFormularioLogin && await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
                return EstadoAccesoSri.Indeterminado;

            await Task.Delay(300);
        }

        return EstadoAccesoSri.Indeterminado;
    }

    private static async Task<EstadoAccesoSri> DetectarEstadoAsync(IPage pagina)
    {
        if (await EsCambioClaveObligatorioAsync(pagina))
            return EstadoAccesoSri.RequiereCambioClave;

        string body;
        try
        {
            body = Normalizar(await pagina.Locator("body").InnerTextAsync());
        }
        catch
        {
            body = string.Empty;
        }

        if (body.Contains("USUARIO O CLAVE INCORRECT") ||
            body.Contains("USUARIO O CONTRASENA INCORRECT") ||
            body.Contains("CREDENCIALES INVALID") ||
            body.Contains("AUTENTICACION FALLIDA"))
            return EstadoAccesoSri.CredencialesRechazadas;

        if (await pagina.Locator("input[type='password']:visible").CountAsync() > 0)
            return EstadoAccesoSri.Indeterminado;

        if (body.Contains("LISTADO DE OBLIGACIONES TRIBUTARIAS") ||
            body.Contains("CREAR Y ADMINISTRAR USUARIOS ADICIONALES") ||
            body.Contains("BUSCAR SERVICIOS"))
            return EstadoAccesoSri.AccesoValido;

        return EstadoAccesoSri.Indeterminado;
    }

    public static async Task DetenerSiCredencialesRechazadasAsync(IPage pagina)
    {
        if (await EsCambioClaveObligatorioAsync(pagina))
            throw new InvalidOperationException("CLAVE_SRI_VENCIDA: Se debe actualizar la clave del cliente en el SRI.");
        string texto;
        try { texto = Normalizar(await pagina.EvaluateAsync<string>("() => document.body?.innerText ?? ''")); }
        catch (PlaywrightException ex) when (ex.Message.Contains("Execution context was destroyed", StringComparison.Ordinal))
        {
            return; // El documento está navegando; el siguiente control revisará la nueva página.
        }
        if (texto.Contains("CLAVE INVALIDA") || texto.Contains("CLAVE INACTIVA") ||
            texto.Contains("INTENTO FALLIDO") || texto.Contains("CLAVE INCORRECTA") ||
            texto.Contains("CREDENCIALES INVALID") || texto.Contains("USUARIO O CLAVE") ||
            texto.Contains("DATOS INCORRECTOS"))
            throw new InvalidOperationException("CREDENCIALES_RECHAZADAS: El SRI rechazó la clave. No se volverá a intentar durante esta revisión.");
    }

    public static async Task<bool> EsCambioClaveObligatorioAsync(IPage pagina)
    {
        var url = pagina.Url ?? string.Empty;
        if (url.Contains("/SriClaves/Generacion/cambia", StringComparison.OrdinalIgnoreCase) ||
            (url.Contains("SriClaves", StringComparison.OrdinalIgnoreCase) &&
             url.Contains("cambia", StringComparison.OrdinalIgnoreCase)))
            return true;

        try
        {
            if (await pagina.Locator("body").CountAsync() == 0) return false;
            var body = Normalizar(await pagina.Locator("body").InnerTextAsync(new() { Timeout = 1000 }));
            return body.Contains("CAMBIAR CLAVE") &&
                   (body.Contains("ACTUALICE LA CLAVE") || body.Contains("ACTUALIZAR CLAVE"));
        }
        catch
        {
            return false;
        }
    }

    private static string Normalizar(string valor) =>
        System.Text.RegularExpressions.Regex.Replace(valor ?? string.Empty, @"\s+", " ").Trim().ToUpperInvariant()
            .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
            .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U").Replace("Ñ", "N");

    public async ValueTask DisposeAsync()
    {
        if (_contexto is not null)
        {
            try { await _contexto.CloseAsync(); } catch { }
            _contexto = null;
        }

        _playwright?.Dispose();
        _playwright = null;
    }
}
