namespace ApiTramites.Services;

internal static class SriChromeOculto
{
    private static readonly string[] ArgumentosVentanaOculta =
    {
        "--window-position=-32000,-32000",
        "--window-size=1366,850",
        "--no-first-run"
    };

    public static IEnumerable<string>? Argumentos(bool ocultar)
    {
        return ocultar ? ArgumentosVentanaOculta : null;
    }
}
