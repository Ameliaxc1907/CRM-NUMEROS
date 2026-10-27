using System.Diagnostics;
using System.Reflection;
using ApiTramites.Services;
using Microsoft.Playwright;

internal static class LoginDevolucionChecks
{
    public static async Task RunAsync()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var redirigir = true;
        await context.RouteAsync("https://sri-login-prueba.invalid/**", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = route.Request.Url.Contains("/login-actions/", StringComparison.Ordinal)
                ? "<label>Clave<input type='password'></label>"
                : redirigir
                    ? "<main>Cargando portal</main><script>setTimeout(() => location.href='/login-actions/authenticate', 700)</script>"
                    : "<main>Portal autenticado</main>"
        }));

        var esperar = typeof(SriResolucionDevolucionService).GetMethod("EsperarLoginOPerfilAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        async Task<bool> EsperarAsync() => await (Task<bool>)esperar.Invoke(null, new object[] { page })!;
        const string perfil = "https://sri-login-prueba.invalid/sri-en-linea/contribuyente/perfil";

        await page.GotoAsync(perfil);
        if (!await EsperarAsync() || await page.Locator("input[type='password']:visible").CountAsync() != 1)
            throw new Exception("Confundió la ruta transitoria del perfil con una sesión autenticada y no esperó el formulario de acceso.");
        Console.WriteLine("Login devolución: espera la redirección del perfil al formulario de acceso.");

        redirigir = false;
        await page.GotoAsync(perfil);
        var reloj = Stopwatch.StartNew();
        if (!await EsperarAsync() || reloj.Elapsed < TimeSpan.FromSeconds(4)
            || await page.Locator("input[type='password']:visible").CountAsync() != 0)
            throw new Exception("No reconoció una sesión autenticada estable sin exigir otro formulario de acceso.");
        Console.WriteLine("Login devolución: reconoce la sesión estable sin volver a pedir la clave.");

        await page.GotoAsync("https://sri-login-prueba.invalid/login-actions/authenticate");
        await page.SetContentAsync("<p>Clave incorrecta</p><input type='password'>");
        reloj.Restart();
        try
        {
            await EsperarAsync();
            throw new Exception("No detuvo las credenciales rechazadas.");
        }
        catch (Exception ex) when (ex.Message.Contains("CREDENCIALES_RECHAZADAS", StringComparison.Ordinal))
        {
            if (reloj.Elapsed > TimeSpan.FromSeconds(3))
                throw new Exception("Demoró en detener las credenciales rechazadas.");
        }
        Console.WriteLine("Login devolución: conserva el bloqueo inmediato ante credenciales rechazadas.");

        await page.SetContentAsync("<p>Portal en transición</p>");
        await page.EvaluateAsync("() => document.body.remove()");
        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(page);
        await page.SetContentAsync("<p>Clave incorrecta</p>");
        try
        {
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(page);
            throw new Exception("Omitió el rechazo de credenciales después de cargar la página.");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("CREDENCIALES_RECHAZADAS", StringComparison.Ordinal)) { }
        Console.WriteLine("Login devolución: tolera un documento sin body durante la carga y mantiene el bloqueo de clave incorrecta.");
    }
}
