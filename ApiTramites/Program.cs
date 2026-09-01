using ApiTramites.Services;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var basePath = AppContext.BaseDirectory;
var configuracion = new ConfigurationBuilder()
    .SetBasePath(basePath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

var excelRelativo = configuracion["Archivos:Excel"] ?? "data/Copia_Tramites.xlsx";
var logsRelativo = configuracion["Archivos:Logs"] ?? "logs";
var providenciasRelativo = configuracion["Archivos:Providencias"] ?? "data/Providencias";
var perfilChromeRelativo = configuracion["Archivos:PerfilChrome"] ?? "data/ChromeProfileSri";
var credencialesSriRelativo = configuracion["Archivos:CredencialesSri"] ?? "data/credenciales-sri.local.json";
var excelPath = Path.GetFullPath(Path.Combine(basePath, excelRelativo));
var logsPath = Path.GetFullPath(Path.Combine(basePath, logsRelativo));
var providenciasPath = Path.GetFullPath(Path.Combine(basePath, providenciasRelativo));
var perfilChromePath = Path.GetFullPath(Path.Combine(basePath, perfilChromeRelativo));
var credencialesSriPath = Path.GetFullPath(Path.Combine(basePath, credencialesSriRelativo));
Directory.CreateDirectory(logsPath);
Directory.CreateDirectory(providenciasPath);
Directory.CreateDirectory(perfilChromePath);

var logPath = Path.Combine(logsPath, $"{DateTime.Now:yyyy-MM-dd}.log");
void Log(string mensaje)
{
    var linea = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {mensaje}";
    Console.WriteLine(linea);
    File.AppendAllText(logPath, linea + Environment.NewLine);
}

if (args.Length >= 2 && args[0].Equals("--probar-documento", StringComparison.OrdinalIgnoreCase))
{
    var numeroDocumento = args[1].Trim();
    var identificacion = Environment.GetEnvironmentVariable("SRI_IDENTIFICACION_DOCUMENTO")?.Trim() ?? string.Empty;

    if (string.IsNullOrWhiteSpace(identificacion))
    {
        Console.WriteLine("Falta la variable SRI_IDENTIFICACION_DOCUMENTO con la cédula/RUC del contribuyente.");
        return;
    }

    var urlDocumentos = configuracion["Sri:DocumentosPublicosUrl"]
        ?? throw new InvalidOperationException("Falta Sri:DocumentosPublicosUrl.");
    var timeoutDocumento = int.TryParse(configuracion["Sri:TimeoutSegundos"], out var td) ? td : 60;
    var headlessDocumento = !bool.TryParse(configuracion["Sri:Headless"], out var hd) || hd;

    Log($"PRUEBA DOCUMENTO público SRI. Providencia/documento: {numeroDocumento}.");

    await using var documentos = new SriDocumentoPublicoService(urlDocumentos, timeoutDocumento, headlessDocumento);
    await documentos.InicializarAsync();
    var resultadoDocumento = await documentos.ConsultarYDescargarAsync(
        numeroDocumento,
        identificacion,
        providenciasPath);

    Log($"Resultado documento: encontrado={resultadoDocumento.Encontrado}; descargado={resultadoDocumento.Descargado}; " +
        $"mensaje={resultadoDocumento.Mensaje}");

    if (!string.IsNullOrWhiteSpace(resultadoDocumento.DetalleFila))
        Log($"Detalle fila SRI: {resultadoDocumento.DetalleFila.Replace(Environment.NewLine, " | ")}");

    if (!string.IsNullOrWhiteSpace(resultadoDocumento.RutaPdf))
        Log($"PDF: {resultadoDocumento.RutaPdf}");

    return;
}

// Consulta independiente para trámites creados en línea desde el historial autenticado.
if (args.Length >= 2 &&
    (args[0].Equals("--buscar-tramite-linea", StringComparison.OrdinalIgnoreCase) ||
     args[0].Equals("--buscar-tramite-en-linea", StringComparison.OrdinalIgnoreCase)))
{
    var numeroTramite = args[1].Trim();
    var usuario = Environment.GetEnvironmentVariable("SRI_USUARIO_PRUEBA")?.Trim() ?? string.Empty;
    var clave = Environment.GetEnvironmentVariable("SRI_CLAVE_PRUEBA") ?? string.Empty;

    if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(clave))
    {
        Console.WriteLine("Faltan SRI_USUARIO_PRUEBA o SRI_CLAVE_PRUEBA.");
        Console.WriteLine("En CMD: set SRI_USUARIO_PRUEBA=...  y  set SRI_CLAVE_PRUEBA=...");
        return;
    }

    var loginUrl = configuracion["Sri:LoginUrl"]
        ?? throw new InvalidOperationException("Falta Sri:LoginUrl.");
    var timeoutLogin = int.TryParse(configuracion["Sri:TimeoutSegundos"], out var tl) ? tl : 60;
    var headlessLogin = !bool.TryParse(configuracion["Sri:Headless"], out var hl) || hl;
    var perfilHistorialPath = Path.Combine(perfilChromePath, "HistorialTramites");

    Log($"BÚSQUEDA SRI EN HISTORIAL DE MIS TRÁMITES. Trámite: {numeroTramite}.");
    Log($"Perfil Chrome dedicado: {perfilHistorialPath}");

    await using var historial = new SriHistorialTramitesService(
        loginUrl,
        perfilHistorialPath,
        timeoutLogin,
        headlessLogin);

    await historial.InicializarAsync();
    var resultadoHistorial = await historial.BuscarAsync(
        usuario,
        clave,
        numeroTramite,
        providenciasPath);

    Log($"Resultado historial: login={resultadoHistorial.LoginCorrecto}; encontrada={resultadoHistorial.Encontrado}; " +
        $"mensaje={resultadoHistorial.Mensaje}");
    if (!string.IsNullOrWhiteSpace(resultadoHistorial.DetalleFila))
        Log($"Detalle historial: {resultadoHistorial.DetalleFila}");
    foreach (var documento in resultadoHistorial.Documentos)
        Log($"Documento historial: {documento.NumeroDocumento}; fecha={documento.FechaNotificacion:dd/MM/yyyy}; PDF={documento.RutaPdf}");
    return;
}

// Prueba individual robusta: descubre la providencia desde el trámite y solo
// conserva un PDF si dentro del documento aparece exactamente ese número de trámite.
if (args.Length >= 2 && args[0].Equals("--buscar-providencia", StringComparison.OrdinalIgnoreCase))
{
    var numeroTramite = args[1].Trim();
    var usuario = Environment.GetEnvironmentVariable("SRI_USUARIO_PRUEBA")?.Trim() ?? string.Empty;
    var clave = Environment.GetEnvironmentVariable("SRI_CLAVE_PRUEBA") ?? string.Empty;

    if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(clave))
    {
        Console.WriteLine("Faltan SRI_USUARIO_PRUEBA o SRI_CLAVE_PRUEBA.");
        Console.WriteLine("En CMD: set SRI_USUARIO_PRUEBA=...  y  set SRI_CLAVE_PRUEBA=...");
        return;
    }

    var loginUrl = configuracion["Sri:LoginUrl"]
        ?? throw new InvalidOperationException("Falta Sri:LoginUrl.");
    var timeoutLogin = int.TryParse(configuracion["Sri:TimeoutSegundos"], out var tl) ? tl : 60;
    var headlessLogin = !bool.TryParse(configuracion["Sri:Headless"], out var hl) || hl;

    Log($"PRUEBA PROVIDENCIA ROBUSTA SRI. Trámite: {numeroTramite}.");
    Log($"Perfil Chrome dedicado: {perfilChromePath}");

    await using var notificaciones = new SriProvidenciaRobustaService(
        loginUrl,
        perfilChromePath,
        timeoutLogin,
        headlessLogin);

    await notificaciones.InicializarAsync();
    var resultado = await notificaciones.BuscarProvidenciaAsync(
        usuario,
        clave,
        numeroTramite,
        providenciasPath);

    Log($"Resultado providencia: login={resultado.LoginCorrecto}; encontrada={resultado.Encontrada}; " +
        $"numero={resultado.NumeroProvidencia}; fecha={resultado.FechaNotificacion:dd/MM/yyyy}; mensaje={resultado.Mensaje}");

    if (resultado.Documentos.Count == 0 && !string.IsNullOrWhiteSpace(resultado.RutaPdf))
        Log($"PDF VALIDADO: {resultado.RutaPdf}");

    foreach (var documento in resultado.Documentos)
        Log($"{documento.Tipo}: {documento.NumeroDocumento}; fecha={documento.FechaNotificacion:dd/MM/yyyy}; PDF={documento.RutaPdf}");

    return;
}

// Prueba completa: selecciona 5 clientes distintos del Excel, prioriza al menos
// 2 con indicadores históricos de providencia, consulta estado de los 5 y, cuando
// el SRI devuelve REVISION/PROVIDENCIA, realiza el flujo autenticado y descarga PDF.
if (args.Length >= 1 && args[0].Equals("--prueba-integrada-5", StringComparison.OrdinalIgnoreCase))
{
    var consultaUrl = configuracion["Sri:ConsultaUrl"]
        ?? throw new InvalidOperationException("Falta Sri:ConsultaUrl.");
    var inicioSriUrl = configuracion["Sri:LoginUrl"]
        ?? throw new InvalidOperationException("Falta Sri:LoginUrl.");
    var timeout = int.TryParse(configuracion["Sri:TimeoutSegundos"], out var ti) ? ti : 60;
    var headless = !bool.TryParse(configuracion["Sri:Headless"], out var hi) || hi;

    var prueba = new PruebaIntegradaSriService(
        excelPath,
        credencialesSriPath,
        providenciasPath,
        perfilChromePath,
        consultaUrl,
        inicioSriUrl,
        timeout,
        headless,
        Log);

    await prueba.EjecutarAsync();
    return;
}

try
{
    Log("Inicio de consulta de trámites SRI.");
    Log($"Archivo: {excelPath}");

    var excel = new ExcelService();
    var tramites = excel.LeerOCrear(excelPath);
    var pendientes = tramites
        .Where(t => t.ActivoConsulta && !string.IsNullOrWhiteSpace(t.NumeroTramite))
        .ToList();

    var limitePrueba = int.TryParse(configuracion["Ejecucion:LimiteTramites"], out var limite)
        ? limite
        : 0;

    if (limitePrueba > 0)
        pendientes = pendientes.Take(limitePrueba).ToList();

    if (pendientes.Count == 0)
    {
        excel.Guardar(excelPath, tramites);
        Log("No existen trámites activos para procesar.");
        return;
    }

    Log($"Trámites SRI encontrados en Excel: {tramites.Count}. A procesar en esta ejecución: {pendientes.Count}.");

    var url = configuracion["Sri:ConsultaUrl"] ?? throw new InvalidOperationException("Falta Sri:ConsultaUrl.");
    var timeout = int.TryParse(configuracion["Sri:TimeoutSegundos"], out var t) ? t : 60;
    var headless = !bool.TryParse(configuracion["Sri:Headless"], out var h) || h;

    await using var sri = new SriService(url, timeout, headless);
    await sri.InicializarAsync();

    var correctos = 0;
    var errores = 0;
    var cambios = 0;
    var manuales = 0;

    foreach (var tramite in pendientes)
    {
        Log($"Fila {tramite.FilaOrigen} | Proceso {tramite.Proceso} | {tramite.Cliente} | Trámite {tramite.NumeroTramite}");

        var resultado = await sri.ConsultarAsync(tramite.NumeroTramite);
        tramite.FechaConsulta = DateTime.Now;

        if (!resultado.Exitoso)
        {
            tramite.Error = resultado.Error ?? "Error desconocido";
            tramite.Cambio = false;
            errores++;
            Log($"ERROR trámite {tramite.NumeroTramite}: {tramite.Error}");
            continue;
        }

        var anterior = string.IsNullOrWhiteSpace(tramite.EstadoActual)
            ? tramite.EstadoAnterior
            : tramite.EstadoActual;

        tramite.EstadoAnterior = anterior;
        tramite.EstadoActual = resultado.Estado;
        tramite.EstadoSri = string.IsNullOrWhiteSpace(resultado.EstadoSri)
            ? resultado.Estado
            : resultado.EstadoSri;
        tramite.RequiereGestionManual = resultado.RequiereGestionManual;
        tramite.Cambio = !string.IsNullOrWhiteSpace(anterior) &&
                         !string.Equals(anterior, resultado.Estado, StringComparison.OrdinalIgnoreCase);
        tramite.Error = string.Empty;

        if (resultado.Estado is "NOTIFICADO" or "ANULADO" or "PROVIDENCIA")
            tramite.ActivoConsulta = false;

        if (tramite.Cambio)
            cambios++;
        if (tramite.RequiereGestionManual)
            manuales++;

        correctos++;
        Log($"OK trámite {tramite.NumeroTramite}: -> {tramite.EstadoActual} (SRI: {tramite.EstadoSri})");
    }

    excel.Guardar(excelPath, tramites);
    Log($"Proceso finalizado. Procesados: {pendientes.Count}; correctos: {correctos}; errores: {errores}; cambios: {cambios}; gestión manual: {manuales}.");
}
catch (Exception ex)
{
    Log($"ERROR GENERAL: {ex.Message}");
    throw;
}
