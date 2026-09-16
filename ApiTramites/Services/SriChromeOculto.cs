using Microsoft.Playwright;

namespace ApiTramites.Services;

internal static class SriChromeOculto
{
    private static readonly string[] ArgumentosVentanaOculta =
    {
        "--window-position=-32000,-32000",
        "--window-size=1366,850",
        "--no-first-run"
    };

    private static readonly string[] ArgumentosServidor =
    {
        "--disable-gpu",
        "--use-angle=swiftshader",
        "--disable-blink-features=AutomationControlled",
        "--lang=es-EC",
        "--no-first-run"
    };

    private static readonly string[] ArgumentosIgnoradosServidor =
    {
        "--enable-automation"
    };

    private const string UserAgentChrome =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
        "(KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

    public static IEnumerable<string>? Argumentos(bool ocultar)
    {
        if (UsarHeadlessReal(ocultar))
            return ArgumentosServidor;

        return ocultar ? ArgumentosVentanaOculta : null;
    }

    public static bool UsarHeadlessReal(bool solicitado)
    {
        var configurado = Environment.GetEnvironmentVariable("CRM_CHROME_HEADLESS");
        if (bool.TryParse(configurado, out var forzado))
            return forzado;

        return solicitado && !Environment.UserInteractive;
    }

    public static IEnumerable<string>? ArgumentosIgnorados(bool ocultar) =>
        UsarHeadlessReal(ocultar) ? ArgumentosIgnoradosServidor : null;

    public static string? AgenteUsuario(bool ocultar) =>
        UsarHeadlessReal(ocultar) ? UserAgentChrome : null;

    public static Task PrepararContextoAsync(IBrowserContext contexto) =>
        contexto.AddInitScriptAsync("Object.defineProperty(navigator, 'webdriver', { get: () => undefined });");

    public static string? CanalNavegador()
    {
        if (RutaEjecutableNavegador() is not null)
            return null;

        var rutaNavegadores = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH");
        return !string.IsNullOrWhiteSpace(rutaNavegadores) && Directory.Exists(rutaNavegadores)
            ? null
            : "chrome";
    }

    public static string? RutaEjecutableNavegador()
    {
        if (bool.TryParse(Environment.GetEnvironmentVariable("CRM_USE_BUNDLED_CHROMIUM"), out var usarChromium) && usarChromium)
            return null;

        // Se prefiere una instalación del servidor; las copias portables quedan como respaldo.
        var rutas = new[]
        {
            Environment.GetEnvironmentVariable("CRM_CHROME_EXECUTABLE"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(AppContext.BaseDirectory, "google-chrome", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "Application", "chrome.exe")
        };

        return rutas.FirstOrDefault(ruta => !string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta));
    }
}
