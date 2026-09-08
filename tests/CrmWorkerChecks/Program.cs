using ApiTramites.Services;
using Microsoft.Playwright;
using System.Reflection;

var extractor = typeof(SriService).Assembly.GetType("ApiTramites.CrmWorker.ValorAprobadoPdf")!.GetMethod("Extraer")!;
if (args.Contains("--pdf-locales"))
{
    var esperados = new Dictionary<string, decimal>
    {
        ["117012026RDEV0746935.pdf"] = 486.08m,
        ["101012026RDEV0147167.pdf"] = 4208.29m,
        ["117012026RDEV0875254.pdf"] = 975.27m,
        ["117012026RDEV0649609.pdf"] = 498.15m
    };
    var leer = extractor.DeclaringType!.GetMethod("Leer")!;
    var verificados = 0;
    foreach (var ruta in Directory.EnumerateFiles("AspxMvc/Documentos/SeguimientoTramites", "*RDEV*.pdf", SearchOption.AllDirectories))
    {
        if (!esperados.TryGetValue(Path.GetFileName(ruta), out var esperado)) continue;
        var tramite = Directory.GetParent(ruta)!.Parent!.Name;
        var obtenido = (decimal?)leer.Invoke(null, new object?[] { ruta, tramite, null });
        if (obtenido != esperado) throw new Exception("Importe incorrecto en " + Path.GetFileName(ruta) + ": " + obtenido);
        verificados++;
    }
    if (verificados == 0) throw new Exception("No se encontraron las contestaciones locales de prueba.");
    Console.WriteLine($"Contestaciones reales: {verificados} archivos correctos, incluido control del número de trámite.");
    return;
}

var casos = new (string Texto, decimal? Esperado)[]
{
    ("Valor aprobado: USD 1.234,56", 1234.56m),
    ("Monto autorizado $ 1,234.56", 1234.56m),
    ("TOTAL A DEVOLVER: 123,45", 123.45m),
    ("VALOR APROBADO: 0,00", 0m),
    ("Valor solicitado: 1.000,00", null),
    ("Valor aprobado: 100,00 Valor aprobado: 200,00", null),
    ("Valor aprobado: 100,00 Valor aprobado: 100,00", 100m),
    ("Valor aprobado: 1,234,56", null),
    ("Valor aprobado: -100,00", null),
    ("Valor aprobado: 100,000", null),
    ("Sin texto reconocible", null)
};
foreach (var caso in casos)
    if ((decimal?)extractor.Invoke(null, new object?[] { caso.Texto, null }) != caso.Esperado)
        throw new Exception("Extracción incorrecta: " + caso.Texto);
Console.WriteLine($"Importes: {casos.Length} casos correctos.");

var aproximados = new (string Texto, decimal? Solicitado, decimal? Esperado)[]
{
    ("Solicitado USD 1.000,00. RECONOCER el derecho a la devolución por USD 940,00", 1000m, 940m),
    ("AUTORIZAR la devolución de USD 1,050.00", 1000m, 1050m),
    ("RECONOCER USD 700,00", 1000m, 700m),
    ("RECONOCER USD 699,00", 1000m, null),
    ("RECONOCER USD 1.300,00", 1000m, 1300m),
    ("RECONOCER USD 1.301,00", 1000m, null),
    ("Valor solicitado USD 1.000,00", 1000m, null),
    ("AUTORIZAR intereses USD 980,00", 1000m, null),
    ("NO SE PROCEDE A DEVOLVER USD 980,00", 1000m, null),
    ("RECONOCER USD 950,00. DEVOLVER USD 960,00", 1000m, null),
    ("RECONOCER USD 750,00. DEVOLVER USD 960,00", 1000m, 960m),
    ("Valor aprobado: 100,00", 1000m, 100m),
    ("Valor aprobado: 750,00 Valor aprobado: 960,00", 1000m, 960m),
    ("DEVOLVER USD 950,00", null, null),
    ("DEVOLVER USD 950,00", 0m, null),
    ("DEVOLVER USD 950,00", -1000m, null),
    ("RECONOCER USD 950,00. Intereses USD 1.000,00", 1000m, 950m)
};
foreach (var caso in aproximados)
    if ((decimal?)extractor.Invoke(null, new object?[] { caso.Texto, caso.Solicitado }) != caso.Esperado)
        throw new Exception("Aproximación incorrecta: " + caso.Texto);
Console.WriteLine($"Importes aproximados: {aproximados.Length} casos correctos.");
var cuadros = new (string Texto, decimal? Esperado)[]
{
    ("Concepto\tValor aprobado\tIntereses\nDevolución\t950,00\t10,00", 950m),
    ("Periodo\tValor aprobado\tIntereses\nEnero\t400,00\t5,00\nFebrero\t550,00\t5,00\nTOTAL\t950,00\t10,00", 950m),
    ("Periodo\tValor aprobado\tIntereses\nEnero\t940,00\t5,00\nFebrero\t950,00\t5,00", null),
    ("Saldo a favor del contribuyente calculado\t950,00", 950m),
    ("Saldo a favor del contribuyente\ncalculado\t950,00", 950m),
    ("Saldo a favor del contribuyente calculado\nUSD 950,00", 950m),
    ("Valor solicitado\tSaldo a favor del contribuyente calculado\tIntereses\n1.000,00\t950,00\t10,00", 950m),
    ("Total aprobado\t950,00\nIntereses\t10,00", 950m),
    ("Saldo a favor del contribuyente calculado\tIntereses 950,00", null),
    ("Saldo a favor del contribuyente calculado\t950,00 960,00", null),
    (string.Join("\n", Enumerable.Range(1, 50).Select(i => $"Punto {i}. Valor aprobado: 20,00")) + "\nTOTAL A DEVOLVER\t950,00", 950m),
    ("Saldo a favor del contribuyente calculado\t0,00", 0m),
    ("Saldo a favor del contribuyente calculado\t-950,00", null)
};
foreach (var caso in cuadros)
    if ((decimal?)extractor.Invoke(null, new object?[] { caso.Texto, 1000m }) != caso.Esperado)
        throw new Exception("Cuadro incorrecto: " + caso.Texto);
Console.WriteLine($"Cuadros: {cuadros.Length} casos correctos.");
var regresiones = new (string Texto, decimal? Esperado)[]
{
    ("TOTAL A DEVOLVER\nVéase resolución\nValor aprobado: 950,00", 950m),
    ("Saldo a favor del contribuyente calculado\rUSD 950,00", 950m),
    ("Saldo a favor del contribuyente calculado\t588,45\nRESUELVE\n2. RECONOCER el valor de USD 498.15 más los intereses.\n3. DISPONER otras medidas.", 498.15m),
    ("RESUELVE:\n2.- RECONOCER " + new string('X', 500) + " por el valor de USD 4.208,29.\n3.- DISPONER ajustes de USD 8.000,00.", 4208.29m),
    ("RESUELVE\n1. NEGAR USD 900,00.\n2. RECONOCER el monto USD. 486,08.\n3. DISPONER ajustes de USD 999,00.", 486.08m)
};
foreach (var caso in regresiones)
    if ((decimal?)extractor.Invoke(null, new object?[] { caso.Texto, 1000m }) != caso.Esperado)
        throw new Exception("Regresión de contestación: " + caso.Texto);
Console.WriteLine($"Regresiones: {regresiones.Length} casos correctos.");
if (args.Contains("--solo-importes")) return;

using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
var page = await browser.NewPageAsync();
await page.SetContentAsync("<div role='alert'>Clave inválida / inactiva. Intento fallido 2 de 5.</div><input type='password'><button>Ingresar</button>");
foreach (var servicio in new[] { typeof(SriHistorialTramitesService), typeof(SriProvidenciaRobustaService), typeof(SriResolucionDevolucionService) })
{
    var espera = servicio.GetMethod(servicio == typeof(SriResolucionDevolucionService) ? "EsperarPerfilAsync" : "EsperarPerfilEstableAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
    var reloj = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        await (Task)espera.Invoke(null, new object[] { page })!;
        throw new Exception("El servicio no detuvo las credenciales rechazadas.");
    }
    catch (InvalidOperationException ex) when (ex.Message.Contains("CREDENCIALES_RECHAZADAS")) { }
    if (reloj.Elapsed > TimeSpan.FromSeconds(3)) throw new Exception("Demora al detectar la clave rechazada.");
}
Console.WriteLine("Credenciales: los tres flujos detienen el rechazo en menos de 3 segundos.");
await page.SetContentAsync("""
<button title="Cerrar sesión" onclick="window.salio=true">Salir</button>
<button aria-label="Cerrar menú" onclick="window.cerroMenu=true">Cerrar menú</button>
<div role="dialog" class="p-sidebar"><button aria-label="Cerrar" onclick="window.cerroMenu=true">X</button></div>
<div role="dialog"><button aria-label="Cerrar" onclick="this.parentElement.remove()">X</button>Encuesta</div>
""");
if (!await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(page)) throw new Exception("Encuesta no cerrada");
if (await page.EvaluateAsync<bool>("!!window.salio || !!window.cerroMenu")) throw new Exception("Cierre fuera del modal");
if (await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(page)) throw new Exception("Cierre repetido");
await page.SetContentAsync("""
<button aria-label="menu" onclick="window.clicks=(window.clicks||0)+1;setTimeout(()=>document.querySelector('#menu').style.display='block',3000)">Menú</button>
<div id="menu" style="display:none">Trámites y Notificaciones</div>
""");
if (!await SriHistorialTramitesService.AbrirMenuLateralAsync(page)) throw new Exception("No abrió el menú demorado");
if (!await SriHistorialTramitesService.AbrirMenuLateralAsync(page)) throw new Exception("No detectó menú abierto");
if (await page.EvaluateAsync<int>("window.clicks") != 1) throw new Exception("Alternó el menú varias veces");
await page.SetContentAsync("<h1>Cambiar clave</h1><p>Actualice la clave</p>");
if (!await SriCambioClaveService.EsCambioClaveObligatorioAsync(page)) throw new Exception("No detectó clave vencida");
Console.WriteLine("Navegación: modal aislado, menú demorado sin doble clic y clave vencida correctos.");
