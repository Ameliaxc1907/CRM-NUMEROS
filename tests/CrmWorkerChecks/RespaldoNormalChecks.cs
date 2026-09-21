using System.Collections;
using System.Reflection;
using ApiTramites.Services;
using Microsoft.Playwright;

internal static class RespaldoNormalChecks
{
    public static async Task RunAsync()
    {
        var tipo = typeof(SriHistorialTramitesService);
        var prefijo = tipo.GetMethod("PrefijoProvidencia", BindingFlags.NonPublic | BindingFlags.Static)!;
        var obtenido = (string)prefijo.Invoke(null, new object?[] { "117012026RREC0639048" })!;
        if (obtenido != "117012026PREC")
            throw new Exception("No relacionó la serie RREC con PREC.");

        using var playwright = await Playwright.CreateAsync();
        await using var navegador = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
        var pagina = await navegador.NewPageAsync();
        await pagina.SetContentAsync("""
            <table id="fisicos"><thead><tr>
              <th>Número del Documento Notificado Físicamente</th>
              <th>Fecha de Notificación del documento</th>
            </tr></thead><tbody>
              <tr><td>117012016PDEV006998</td><td>13/12/2016 12:50</td></tr>
              <tr><td>117012026PREC0006830</td><td>27/05/2026 13:09</td></tr>
              <tr><td>117012026PREC0009999</td><td>20/06/2026 09:00</td></tr>
            </tbody></table>
            """);

        var buscar = tipo.GetMethod("ObtenerCandidatosFisicosAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        var tarea = (Task)buscar.Invoke(null, new object[]
        {
            pagina.MainFrame, "fisicos", obtenido, new DateTime(2026, 2, 3), new DateTime(2026, 6, 18)
        })!;
        await tarea;
        var candidatos = (IList)tarea.GetType().GetProperty("Result")!.GetValue(tarea)!;
        if (candidatos.Count != 1 ||
            (string?)candidatos[0]!.GetType().GetProperty("NumeroDocumento")!.GetValue(candidatos[0]) !=
            "117012026PREC0006830")
            throw new Exception("No aisló la providencia física correspondiente por serie y fechas.");

        var buscarLocal = tipo.GetMethod("BuscarPdfLocal", BindingFlags.NonPublic | BindingFlags.Static)!;
        var carpeta = "AspxMvc/Documentos/SeguimientoTramites/1170120260157678";
        var ruta = (string?)buscarLocal.Invoke(null, new object[]
        {
            carpeta, "117012026PREC0006830", "1170120260157678"
        });
        if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
            throw new Exception("No reutilizó la providencia local validada del trámite 75.");

        Console.WriteLine("Respaldo normal: Historial RREC, providencia física PREC y PDF local relacionados correctamente.");
    }
}
