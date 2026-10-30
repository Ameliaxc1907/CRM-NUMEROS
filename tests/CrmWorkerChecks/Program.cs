using ApiTramites.Services;
using Microsoft.Playwright;
using System.Reflection;

if (args.Contains("--solo-actualizacion-worker"))
{
    await ActualizacionWorkerChecks.RunAsync();
    return;
}

if (args.Contains("--solo-acreditaciones"))
{
    await AcreditacionChecks.RunAsync();
    return;
}

if (args.Contains("--solo-acreditaciones-sql"))
{
    await AcreditacionSqlChecks.RunAsync();
    return;
}

if (args.Contains("--solo-endosos"))
{
    await EndosoChecks.RunAsync();
    return;
}

if (args.Contains("--solo-liquidacion-resolucion"))
{
    LiquidacionResolucionChecks.Run();
    return;
}

if (args.Contains("--solo-documentos-worker"))
{
    await DocumentosWorkerChecks.RunAsync();
    return;
}

if (args.Contains("--solo-login-devolucion"))
{
    await LoginDevolucionChecks.RunAsync();
    return;
}

if (args.Contains("--solo-intereses"))
{
    await InteresesChecks.RunAsync();
    return;
}

if (args.Contains("--solo-correspondencia"))
{
    CorrespondenciaChecks.Run();
    return;
}

if (args.Contains("--solo-respaldo-normal"))
{
    await RespaldoNormalChecks.RunAsync();
    return;
}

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

var tipoPerfiles = typeof(SriService).Assembly.GetType("ApiTramites.CrmWorker.PerfilesEjecucion")!;
var raizPrueba = Path.Combine(Path.GetTempPath(), "crm-perfiles-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(raizPrueba);
var previo = Path.Combine(raizPrueba, "perfil-anterior.txt");
File.WriteAllText(previo, "Conservar");
string rutaPrimera;
string rutaSegunda;
try
{
    using (var primera = (IDisposable)Activator.CreateInstance(tipoPerfiles, raizPrueba)!)
    using (var segunda = (IDisposable)Activator.CreateInstance(tipoPerfiles, raizPrueba)!)
    {
        rutaPrimera = (string)tipoPerfiles.GetProperty("Ruta")!.GetValue(primera)!;
        rutaSegunda = (string)tipoPerfiles.GetProperty("Ruta")!.GetValue(segunda)!;
        File.WriteAllText(Path.Combine(rutaPrimera, "Cookies"), "Sesión anterior simulada");
        if (rutaPrimera == rutaSegunda || Directory.EnumerateFileSystemEntries(rutaSegunda).Any())
            throw new Exception("Las ejecuciones comparten caché.");
    }
    if (Directory.Exists(rutaPrimera) || Directory.Exists(rutaSegunda) || !File.Exists(previo))
        throw new Exception("La limpieza afectó perfiles anteriores o dejó perfiles temporales.");
}
finally
{
    File.Delete(previo);
    Directory.Delete(raizPrueba);
}
Console.WriteLine("Perfiles: ejecuciones aisladas, limpieza al terminar y perfiles anteriores conservados.");
if (args.Contains("--solo-perfiles")) return;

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

await page.Context.RouteAsync("https://sri-perfil-prueba.invalid/**", route => route.FulfillAsync(new()
{
    ContentType = "text/html",
    Body = "<main>Portal SRI cargado</main>"
}));
await page.GotoAsync("https://sri-perfil-prueba.invalid/sri-en-linea/contribuyente/perfil");
foreach (var servicio in new[] { typeof(SriHistorialTramitesService), typeof(SriProvidenciaRobustaService), typeof(SriResolucionDevolucionService) })
{
    var detectarPerfil = servicio.GetMethod("EsPerfilAutenticadoAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
    if (!await (Task<bool>)detectarPerfil.Invoke(null, new object[] { page })!)
        throw new Exception($"{servicio.Name} no reconoció el perfil autenticado del SRI.");
}
Console.WriteLine("Perfil SRI: la ruta /contribuyente/perfil se reconoce como sesión autenticada.");

var contexto = page.Context;
var fixture = Directory.EnumerateFiles("AspxMvc/Documentos/SeguimientoTramites", "*RDEV*.pdf", SearchOption.AllDirectories).First();
var pdfPrueba = await File.ReadAllBytesAsync(fixture);
await contexto.RouteAsync("**/prueba-descarga.pdf*", route => route.FulfillAsync(new()
{
    Status = 200, ContentType = "application/pdf", BodyBytes = pdfPrueba,
    Headers = new Dictionary<string, string> { ["Content-Disposition"] = "attachment; filename=contestacion.pdf" }
}));
await contexto.RouteAsync("**/prueba-historial", route => route.FulfillAsync(new()
{
    ContentType = "text/html", Body = "<form action='/prueba-descarga.pdf'><button id='pdf' onclick='window.clics=(window.clics||0)+1'>PDF</button></form>"
}));
await page.GotoAsync("https://sri-prueba.invalid/prueba-historial");
var tiempoDescarga = System.Diagnostics.Stopwatch.StartNew();
var pdfRecibido = await SriDescargaPdf.CapturarAsync(contexto, page, page.Locator("#pdf"), "cliente-test|documento-test");
if (pdfRecibido is null || !pdfRecibido.SequenceEqual(pdfPrueba)) throw new Exception("No capturó la descarga en pestaña nueva.");
if (await page.EvaluateAsync<int>("window.clics") != 1) throw new Exception("Repitió el clic de descarga.");
if (await page.Locator("form").GetAttributeAsync("target") is not null) throw new Exception("No restauró el formulario.");
var desdeCache = await SriDescargaPdf.CapturarAsync(contexto, page, page.Locator("#pdf"), "cliente-test|documento-test");
if (desdeCache is null || !desdeCache.SequenceEqual(pdfPrueba) || await page.EvaluateAsync<int>("window.clics") != 1) throw new Exception("La caché repitió la descarga.");
Console.WriteLine($"Descarga en pestaña nueva: {tiempoDescarga.Elapsed.TotalSeconds:F2}s; un solo clic y reutilización correctos.");
await page.SetContentAsync("<table id='layout'><tr><td>Sin encabezado</td></tr></table><table id='docs'><thead><tr><th>Documento</th><th>Número de Documento</th><th>Fecha Notificación</th><th>Vista Previa del Documento</th></tr></thead><tbody><tr><td>Oficio Persuasivo</td><td>PEQ-2019-123</td><td>18/07/2019</td><td>PDF</td></tr></tbody><tfoot><tr><td><div class='rich-datascr'><td class='rich-datascr-button-dsbld'>»</td></div></td></tr></tfoot></table>");
foreach (var servicio in new[] { typeof(SriProvidenciaRobustaService), typeof(SriResolucionDevolucionService) })
{
    var nombre = servicio == typeof(SriResolucionDevolucionService) ? "AvanzarPaginaAsync" : "AvanzarPaginaDocumentosAsync";
    var avanzar = servicio.GetMethod(nombre, BindingFlags.NonPublic | BindingFlags.Static)!;
    var reloj = System.Diagnostics.Stopwatch.StartNew();
    if (await (Task<bool>)avanzar.Invoke(null, new object[] { page.MainFrame, "docs" })!) throw new Exception("Avanzó con paginador deshabilitado.");
    if (reloj.Elapsed.TotalSeconds > 2) throw new Exception("Esperó elementos inexistentes del paginador.");
}
var tablasMetodo = typeof(SriResolucionDevolucionService).GetMethod("ObtenerTablasAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
var relojTablas = System.Diagnostics.Stopwatch.StartNew();
var tablas = await (Task<List<string>>)tablasMetodo.Invoke(null, new object[] { page.MainFrame })!;
if (tablas.Count != 1 || tablas[0] != "docs" || relojTablas.Elapsed.TotalSeconds > 2) throw new Exception("Esperó la cabecera inexistente de una tabla de diseño.");
Console.WriteLine("Tablas sin encabezado y paginadores sin página activa: no generan esperas largas.");

await page.SetContentAsync("<table id='frmPrincipal:tblTramites'><thead><tr><th>Número Trámite</th><th>Fecha Ingreso</th><th>Fecha Máxima Resolución</th><th>Estado Trámite</th><th>Número Contestación</th><th>Fecha Notificación</th><th>Trámite</th><th>Contestación</th></tr></thead><tbody><tr><td>1090120260570902</td><td>29/04/2026</td><td></td><td>NOTIFICADO</td><td>109012026RDEV0525326</td><td>06/05/2026</td><td>DEVOLUCION DE IMPUESTOS</td><td><a href='#'>PDF</a></td></tr><tr><td>1090120260570886</td><td>29/04/2026</td><td></td><td>NOTIFICADO</td><td>109012026RDEV0525317</td><td>06/05/2026</td><td>DEVOLUCION DE IMPUESTOS</td><td><a href='#'>PDF</a></td></tr></tbody></table>");
var metodoFilas = typeof(SriHistorialTramitesService).GetMethod("ObtenerFilasDelTramiteAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
var tareaFilas = (Task)metodoFilas.Invoke(null, new object[] { page, "1090120260570886" })!;
await tareaFilas;
var filasEncontradas = (System.Collections.IList)tareaFilas.GetType().GetProperty("Result")!.GetValue(tareaFilas)!;
if (filasEncontradas.Count != 1) throw new Exception("No identificó la segunda fila del historial.");
var filaEncontrada = filasEncontradas[0]!;
if ((string?)filaEncontrada.GetType().GetProperty("NumeroContestacion")!.GetValue(filaEncontrada) != "109012026RDEV0525317" || filaEncontrada.GetType().GetProperty("VistaPrevia")!.GetValue(filaEncontrada) is null) throw new Exception("No identificó el PDF de la contestación correcta.");
Console.WriteLine("Historial: trámite 1090120260570886 y contestación 109012026RDEV0525317 identificados en segunda fila simulada.");

foreach (var servicio in new[] { typeof(SriProvidenciaRobustaService), typeof(SriResolucionDevolucionService) })
{
    var tipoValido = servicio == typeof(SriResolucionDevolucionService) ? "Resolución de Devolución de Impuestos" : "Resolución Contestaciones Tramites";
    await page.SetContentAsync($"<table id='documentos'><thead><tr><th>Documento</th><th>Número de Documento</th><th>Fecha Notificación</th><th>Vista Previa del Documento</th><th>Número Trámite</th></tr></thead><tbody><tr><td>Oficio Persuasivo</td><td>109012026RDEV0525311</td><td>06/05/2026</td><td><a>PDF</a></td><td>1090120260570886</td></tr><tr><td>{tipoValido}</td><td>109012026RDEV0525317</td><td>06/05/2026</td><td><a>PDF</a></td><td>1090120260570886</td></tr><tr><td>{tipoValido}</td><td>109012026RDEV0525326</td><td>06/05/2026</td><td><a>PDF</a></td><td>1090120260570902</td></tr></tbody></table>");
    var buscar = servicio.GetMethod("ObtenerCandidatosAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
    var parametros = servicio == typeof(SriResolucionDevolucionService)
        ? new object[] { page.MainFrame, "documentos", new DateTime(2026, 4, 29), "1090120260570886" }
        : new object[] { page.MainFrame, "1090120260570886", "documentos", new DateTime(2026, 4, 29), true };
    var tarea = (Task)buscar.Invoke(null, parametros)!;
    await tarea;
    var candidatos = (System.Collections.IList)tarea.GetType().GetProperty("Result")!.GetValue(tarea)!;
    if (candidatos.Count != 1) throw new Exception("No filtró el tipo de documento y el número de trámite antes de descargar.");
}
Console.WriteLine("Filtrado previo: excluye oficios persuasivos y documentos de otro trámite.");

foreach (var caso in new[] { ("117012026PDEV0009643", "1170120260497826"), ("117012025PDEV0019458", "1170120250991105") })
{
    await page.SetContentAsync($"<table id='providencias'><thead><tr><th>Documento</th><th>Número de Documento</th><th>Fecha Notificación</th><th>Vista Previa del Documento</th><th>Número Trámite</th></tr></thead><tbody><tr><td>Providencia Contestaciones Tramites</td><td>{caso.Item1}</td><td>13/07/2026</td><td><a>PDF</a></td><td>{caso.Item2}</td></tr></tbody></table>");
    var buscar = typeof(SriProvidenciaRobustaService).GetMethod("ObtenerCandidatosAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
    var tarea = (Task)buscar.Invoke(null, new object[] { page.MainFrame, caso.Item2, "providencias", new DateTime(2025, 8, 29), true })!;
    await tarea;
    var candidatos = (System.Collections.IList)tarea.GetType().GetProperty("Result")!.GetValue(tarea)!;
    if (candidatos.Count != 1) throw new Exception("Excluyó la providencia " + caso.Item1);
}
await page.SetContentAsync("<table id='compensaciones'><thead><tr><th>Documento</th><th>Número de Documento</th><th>Fecha Notificación</th><th>Vista Previa del Documento</th></tr></thead><tbody><tr><td>Resolución de Compensación</td><td>DZ9-COZRCMC26-00002992</td><td>06/08/2026</td><td><a>PDF</a></td></tr></tbody></table>");
var buscarCompensacion = typeof(SriProvidenciaRobustaService).GetMethod("ObtenerCandidatosAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
var tareaCompensacion = (Task)buscarCompensacion.Invoke(null, new object[] { page.MainFrame, "1170120260865393", "compensaciones", new DateTime(2026, 7, 31), false })!;
await tareaCompensacion;
var candidatosCompensacion = (System.Collections.IList)tareaCompensacion.GetType().GetProperty("Result")!.GetValue(tareaCompensacion)!;
if (candidatosCompensacion.Count != 1) throw new Exception("Descartó una resolución de compensación porque la fila no muestra el número de trámite.");
Console.WriteLine("Compensación: acepta la fila por tipo y valida la pertenencia posteriormente en el PDF.");
var constructorCompartido = typeof(SriProvidenciaRobustaService).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance,
    null, new[] { typeof(IBrowserContext), typeof(string), typeof(int) }, null)!;
await ((IAsyncDisposable)constructorCompartido.Invoke(new object[] { contexto, "perfil-prueba", 10 })).DisposeAsync();
if (page.IsClosed) throw new Exception("La consulta complementaria cerró la sesión compartida.");
Console.WriteLine("Providencias en línea: ambos PDEV pasan el filtro y se conserva la sesión compartida.");

await contexto.RouteAsync("**/SriClaves/Generacion/cambia?legado=true", route => route.FulfillAsync(new()
{
    ContentType = "text/html", Body = "<h1>Cambiar clave</h1><p>Actualice la clave de acceso</p><form><input type='password' placeholder='Clave anterior'><input type='password' placeholder='Clave nueva'><button>Guardar</button></form>"
}));
await page.GotoAsync("https://sri-prueba.invalid/sri-en-linea/SriClaves/Generacion/cambia?legado=true");
var controlesCambio = 0;
foreach (var servicio in new[] { typeof(SriHistorialTramitesService), typeof(SriProvidenciaRobustaService), typeof(SriResolucionDevolucionService) })
{
    foreach (var nombre in new[] { "EsPerfilAutenticadoAsync", "EsperarFormularioLoginAsync", "EsperarLoginAsync", "EsperarLoginOPerfilAsync", "EsperarPerfilEstableAsync", "EsperarPerfilAsync" })
    {
        var metodo = servicio.GetMethod(nombre, BindingFlags.NonPublic | BindingFlags.Static);
        if (metodo is null) continue;
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await (Task)metodo.Invoke(null, new object[] { page })!;
            throw new Exception("No detuvo el cambio obligatorio de clave: " + servicio.Name + "." + nombre);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("CLAVE_SRI_VENCIDA")) { }
        if (reloj.Elapsed.TotalSeconds > 2) throw new Exception("La detección de clave vencida tardó demasiado.");
        controlesCambio++;
    }
}
if (await page.Locator("input").EvaluateAllAsync<bool>("els => els.some(el => el.value !== '')")) throw new Exception("Escribió en el formulario de cambio de clave.");
Console.WriteLine($"Clave vencida: {controlesCambio} controles previos y posteriores al login detenidos en menos de 2 segundos, sin escribir en el formulario.");
