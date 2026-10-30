using ApiTramites.CrmWorker;
using ApiTramites.Services;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var basePath = AppContext.BaseDirectory;
var navegadoresPlaywright = Path.Combine(basePath, "pw-browsers");
var chromeEmpaquetado = Path.Combine(basePath, "google-chrome", "chrome.exe");
var runtimeRoot = Path.Combine(basePath, "data", "Runtime");
var runtimeTemp = Path.Combine(runtimeRoot, "Temp");
var runtimeLocal = Path.Combine(runtimeRoot, "LocalAppData");
Directory.CreateDirectory(runtimeTemp);
Directory.CreateDirectory(runtimeLocal);
Environment.SetEnvironmentVariable("TEMP", runtimeTemp);
Environment.SetEnvironmentVariable("TMP", runtimeTemp);
Environment.SetEnvironmentVariable("LOCALAPPDATA", runtimeLocal);
if (Directory.Exists(navegadoresPlaywright) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH")))
{
    Environment.SetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH", navegadoresPlaywright);
}
if (Directory.Exists(navegadoresPlaywright) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CRM_USE_BUNDLED_CHROMIUM")))
{
    Environment.SetEnvironmentVariable("CRM_USE_BUNDLED_CHROMIUM", "true");
}
if (File.Exists(chromeEmpaquetado) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CRM_CHROME_HEADLESS")))
{
    Environment.SetEnvironmentVariable("CRM_CHROME_HEADLESS", "true");
}

var configuracion = new ConfigurationBuilder()
    .SetBasePath(basePath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

var connectionString = Environment.GetEnvironmentVariable("CRM_CONNECTION_STRING")?.Trim();
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Falta la variable de entorno CRM_CONNECTION_STRING.");
    Environment.ExitCode = 2;
    return;
}

int? clienteFiltro = null;
var clienteConfigurado = Environment.GetEnvironmentVariable("CRM_CLIENTE_FILTRO");
if (!string.IsNullOrWhiteSpace(clienteConfigurado))
{
    if (!int.TryParse(clienteConfigurado, out var idCliente))
    {
        Console.Error.WriteLine("CRM_CLIENTE_FILTRO no es un identificador válido.");
        Environment.ExitCode = 2;
        return;
    }
    clienteFiltro = idCliente;
}

var paginaFiltro = Environment.GetEnvironmentVariable("CRM_TRAMITES_PAGINA");
if (!string.IsNullOrEmpty(paginaFiltro) &&
    (paginaFiltro.Split(',').Length > 20 || paginaFiltro.Split(',').Any(x => !int.TryParse(x, out var id) || id <= 0)))
{
    Console.Error.WriteLine("CRM_TRAMITES_PAGINA contiene identificadores inválidos.");
    Environment.ExitCode = 2;
    return;
}

string? numeroFiltro = null;
string? loteFiltro = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i].Equals("--tramite", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
    {
        numeroFiltro = args[++i].Trim();
        continue;
    }

    if (args[i].Equals("--lote", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
    {
        loteFiltro = args[++i].Trim();
    }
}

using var bloqueoEjecucion = new Mutex(false, @"Local\NumAs.CrmWorker");
bool ejecucionAdquirida;
try { ejecucionAdquirida = bloqueoEjecucion.WaitOne(0); }
catch (AbandonedMutexException) { ejecucionAdquirida = true; }
if (!ejecucionAdquirida)
{
    Console.Error.WriteLine("Ya existe otro Worker CRM en ejecución.");
    Environment.ExitCode = 3;
    return;
}

var repoRoot = BuscarRaizRepositorio(basePath);
var webRoot = repoRoot is null ? null : Path.Combine(repoRoot, "AspxMvc");
var documentosRoot = Environment.GetEnvironmentVariable("CRM_SEGUIMIENTO_DOCUMENTOS")?.Trim();
if (string.IsNullOrWhiteSpace(documentosRoot))
{
    if (webRoot is null)
    {
        Console.Error.WriteLine("Falta CRM_SEGUIMIENTO_DOCUMENTOS.");
        Environment.ExitCode = 2;
        return;
    }
    documentosRoot = Path.Combine(webRoot, "Documentos", "SeguimientoTramites");
}
documentosRoot = Path.GetFullPath(documentosRoot);
Directory.CreateDirectory(documentosRoot);

var perfilRoot = Environment.GetEnvironmentVariable("CRM_CHROME_PROFILE_ROOT")?.Trim();
if (string.IsNullOrWhiteSpace(perfilRoot))
    perfilRoot = repoRoot is null ? Path.Combine(basePath, "data", "ChromeProfileSriCRM") : Path.Combine(repoRoot, "ApiTramites", "data", "ChromeProfileSriCRM");
perfilRoot = Path.GetFullPath(perfilRoot);
using var perfilesEjecucion = new PerfilesEjecucion(perfilRoot);
perfilRoot = perfilesEjecucion.Ruta;
Console.WriteLine("Chrome iniciará con perfiles limpios para esta ejecución, sin sesiones anteriores.");

var consultaUrl = configuracion["Sri:ConsultaUrl"] ?? throw new InvalidOperationException("Falta Sri:ConsultaUrl.");
var loginUrl = configuracion["Sri:LoginUrl"] ?? throw new InvalidOperationException("Falta Sri:LoginUrl.");
var timeout = int.TryParse(configuracion["Sri:TimeoutSegundos"], out var t) ? t : 60;
var headless = !bool.TryParse(configuracion["Sri:Headless"], out var h) || h;
var limite = int.TryParse(configuracion["Ejecucion:LimiteTramites"], out var l) ? l : 0;
// Único destinatario admitido: NÚMEROS ASESORÍA LEGAL Y TRIBUTARIA S.A.S.
const string beneficiarioEndoso = "1793225825001";

var sql = new SeguimientoCrmSqlService(connectionString);
List<TramiteCrm> tramites;
try
{
    tramites = await sql.ObtenerActivosAsync(string.IsNullOrEmpty(paginaFiltro) ? limite : 0, numeroFiltro, loteFiltro, clienteFiltro, paginaFiltro);
}
catch (Exception ex)
{
    Console.Error.WriteLine("No se pudo leer Seguimiento de Trámites. " + ex.Message);
    Environment.ExitCode = 3;
    return;
}

if (!string.IsNullOrWhiteSpace(numeroFiltro)) Log($"Modo prueba individual. Trámite solicitado: {numeroFiltro}.");
if (!string.IsNullOrWhiteSpace(loteFiltro)) Log($"Modo lote filtrado. Marcador: {loteFiltro}.");
Log($"Inicio Worker CRM. Trámites activos a consultar: {tramites.Count}.");

var correctos = 0;
var noNotificados = 0;
var pendientes = new HashSet<int>();
var errores = 0;
var clavesPorActualizar = 0;
var accesosRechazados = new HashSet<string>(StringComparer.Ordinal);
var clavesVencidas = new HashSet<string>(StringComparer.Ordinal);

await using var consultaEstado = new SriService(consultaUrl, timeout, headless);
var consultaInicializada = false;
foreach (var tramite in tramites)
{
    var relojTramite = System.Diagnostics.Stopwatch.StartNew();
    var esDevolucion = EsDevolucionImpuestos(tramite.TipoTramite);
    var flujo = tramite.TramiteEnLinea
        ? "EN LINEA / HISTORIAL"
        : esDevolucion
            ? "DEVOLUCION / RESOLUCION DE IMPUESTOS"
            : "NORMAL / NOTIFICACIONES";
    Log($"TRM-{tramite.Sec:000000} | {tramite.NumeroTramite} | {flujo} | {tramite.TipoTramite}");

    try
    {
        await sql.PrepararRevisionAsync(tramite.Sec);

        Log("Consultando estado público del trámite en el SRI...");
        if (!consultaInicializada)
        {
            await consultaEstado.InicializarAsync();
            consultaInicializada = true;
        }
        var estado = await consultaEstado.ConsultarAsync(tramite.NumeroTramite);

        if (!estado.Exitoso)
        {
            await sql.RegistrarErrorAsync(tramite.Sec, "ESTADO_SRI", estado.Error ?? "No fue posible identificar el estado del trámite.");
            errores++;
            continue;
        }

        await sql.ActualizarEstadoSriAsync(tramite.Sec, estado.Estado, tramite.EstadoSri);
        Log($"Estado SRI: {estado.Estado}.");

        if (!string.Equals(estado.Estado, "NOTIFICADO", StringComparison.OrdinalIgnoreCase))
        {
            await sql.MarcarSinDocumentoAsync(tramite.Sec, $"Estado SRI actualizado a {estado.Estado}. No corresponde iniciar búsqueda autenticada de documentos.", "ESTADO_SRI");
            noNotificados++;
            continue;
        }

        Log("El trámite está NOTIFICADO. Se iniciará el flujo autenticado correspondiente.");
        var credencial = await sql.ObtenerCredencialAsync(tramite.IdCliente);
        if (credencial is null)
        {
            await sql.RegistrarErrorAsync(tramite.Sec, "CREDENCIALES", "El cliente no tiene credenciales SRI válidas en CLIENTEPASSWORD.");
            errores++;
            continue;
        }

        if (clavesVencidas.Contains(credencial.Usuario))
        {
            await sql.RegistrarErrorAsync(tramite.Sec, "CLAVE_SRI_VENCIDA", "Acceso omitido: el SRI exige actualizar la clave de este cliente. No se reintentó durante el lote.");
            clavesPorActualizar++;
            continue;
        }

        if (accesosRechazados.Contains(credencial.Usuario))
        {
            await sql.RegistrarErrorAsync(tramite.Sec, "CREDENCIALES", "Acceso omitido: el SRI ya rechazó las credenciales de este cliente durante el lote.");
            errores++;
            continue;
        }

        // Todos los recorridos del mismo contribuyente deben compartir cookies y sesión.
        // Separar Historial/Notificaciones hacía que cada tipo de trámite volviera a autenticarse.
        var perfilCliente = Path.Combine(perfilRoot, Sanitizar(credencial.Usuario), "PortalSri");
        var carpetaTramite = Path.Combine(documentosRoot, Sanitizar(tramite.NumeroTramite));
        Directory.CreateDirectory(perfilCliente);
        Directory.CreateDirectory(carpetaTramite);

        if (tramite.TramiteEnLinea)
        {
            await using var historial = new SriHistorialTramitesService(loginUrl, perfilCliente, timeout, headless);
            await historial.InicializarAsync();
            var resultado = await historial.BuscarAsync(credencial.Usuario, credencial.Password, tramite.NumeroTramite, carpetaTramite);

            if (!resultado.LoginCorrecto)
            {
                if (resultado.Mensaje?.Contains("CREDENCIALES_RECHAZADAS", StringComparison.Ordinal) == true)
                    accesosRechazados.Add(credencial.Usuario);
                if (resultado.Mensaje?.Contains("CLAVE_SRI_VENCIDA", StringComparison.Ordinal) == true)
                {
                    clavesVencidas.Add(credencial.Usuario);
                    await sql.RegistrarErrorAsync(tramite.Sec, "CLAVE_SRI_VENCIDA", "Se debe actualizar la clave del cliente en el SRI.");
                    clavesPorActualizar++;
                    continue;
                }
                var mensajeAcceso = resultado.Mensaje ?? "No fue posible autenticar al cliente en el SRI.";
                await sql.RegistrarErrorAsync(tramite.Sec, ClasificarErrorAcceso(mensajeAcceso), mensajeAcceso);
                errores++;
                continue;
            }

            if (!resultado.Encontrado || resultado.Documentos.Count == 0)
            {
                Log("La contestación no apareció en Historial. Se probará Consultar Resoluciones de Devolución de impuesto a la renta.");
                var resultadoRenta = await historial.BuscarResolucionRentaAsync(tramite.NumeroTramite, carpetaTramite);
                var resolucionRenta = resultadoRenta.Documentos
                    .OrderByDescending(x => x.FechaNotificacion)
                    .FirstOrDefault();

                if (resultadoRenta.Encontrada && resolucionRenta is not null)
                {
                    await sql.GuardarResultadoEnLineaAsync(
                        tramite,
                        resolucionRenta.NumeroDocumento,
                        RutaWeb(resolucionRenta.RutaPdf, webRoot),
                        resolucionRenta.FechaNotificacion,
                        resultadoRenta.Mensaje ?? "Contestación encontrada en Resoluciones de Devolución de impuesto a la renta.",
                        ValorAprobadoPdf.Leer(resolucionRenta.RutaPdf, tramite.NumeroTramite, tramite.ValorSolicitado));
                    await sql.RegistrarErrorAsync(tramite.Sec, "PROVIDENCIA_PENDIENTE",
                        "No se pudo confirmar la providencia del trámite en línea, no existe para este caso.");
                    pendientes.Add(tramite.Sec);
                    await CompletarInteresesAsync(tramite,
                        (t, r, f, a, completar) => historial.BuscarValorConInteresesAsync(t, r, f, a, carpetaTramite,
                            beneficiarioEndoso: beneficiarioEndoso, completarLiquidacion: completar), resolucionRenta.RutaPdf,
                        (t, r, f) => historial.BuscarAcreditacionBancariaAsync(t, r, f, credencial.Usuario, credencial.Password));
                    correctos++;
                    continue;
                }

                var detalleRenta = string.IsNullOrWhiteSpace(resultadoRenta.Mensaje)
                    ? string.Empty
                    : " " + resultadoRenta.Mensaje;
                resultado = resultado with
                {
                    Mensaje = (resultado.Mensaje ?? "El trámite en línea no fue localizado en Historial de mis trámites.") + detalleRenta
                };
            }
            if (!resultado.Encontrado)
            {
                await sql.RegistrarErrorAsync(tramite.Sec, "HISTORIAL", resultado.Mensaje ?? "El trámite en línea no fue localizado en Historial de mis trámites.");
                errores++;
                continue;
            }
            if (resultado.Documentos.Count == 0)
            {
                await sql.MarcarSinDocumentoAsync(tramite.Sec, resultado.Mensaje ?? "Trámite en línea revisado sin documento descargable.", "HISTORIAL");
                pendientes.Add(tramite.Sec);
                continue;
            }

            var documento = resultado.Documentos.OrderByDescending(x => x.FechaNotificacion).First();
            await sql.GuardarResultadoEnLineaAsync(
                tramite,
                documento.NumeroDocumento,
                RutaWeb(documento.RutaPdf, webRoot),
                documento.FechaNotificacion,
                resultado.Mensaje ?? "Contestación del trámite en línea descargada y validada.",
                ValorAprobadoPdf.Leer(documento.RutaPdf, tramite.NumeroTramite, tramite.ValorSolicitado));
            var providenciasLinea = await historial.BuscarProvidenciasAsync(
                tramite.NumeroTramite, carpetaTramite, resultado.FechaIngreso ?? tramite.FechaIngreso);
            var providenciaLinea = providenciasLinea.Documentos.OrderByDescending(x => x.FechaNotificacion).FirstOrDefault();
            if (providenciaLinea is not null)
                await sql.GuardarProvidenciaAsync(
                    tramite.Sec,
                    providenciaLinea.NumeroDocumento,
                    RutaWeb(providenciaLinea.RutaPdf, webRoot),
                    SriProvidenciaPlazo.LeerFechaLimite(providenciaLinea.RutaPdf, providenciaLinea.FechaNotificacion));
            else
            {
                var mensajeProvidencia = providenciasLinea.Mensaje?.Contains("POSIBLE_RECORRIDO_INCORRECTO", StringComparison.Ordinal) == true
                    ? "No se pudo confirmar la providencia del tramite en linea, no existe para este caso."
                    : "No se pudo confirmar la providencia del trámite en línea. " + providenciasLinea.Mensaje;
                await sql.RegistrarErrorAsync(tramite.Sec, "PROVIDENCIA_PENDIENTE",
                    mensajeProvidencia);
                pendientes.Add(tramite.Sec);
            }
            await CompletarInteresesAsync(tramite, (t, r, f, a, completar) => historial.BuscarValorConInteresesAsync(t, r, f, a, carpetaTramite,
                beneficiarioEndoso: beneficiarioEndoso, completarLiquidacion: completar), documento.RutaPdf,
                (t, r, f) => historial.BuscarAcreditacionBancariaAsync(t, r, f, credencial.Usuario, credencial.Password));
            correctos++;
            continue;
        }

        if (esDevolucion)
            Log("Devolución IVA: se revisarán providencias y resoluciones del trámite, con respaldo en Historial y documentos físicos.");

        await using var notificaciones = new SriProvidenciaRobustaService(loginUrl, perfilCliente, timeout, headless);
        await notificaciones.InicializarAsync();
        var resultadoNormal = await notificaciones.BuscarProvidenciaAsync(
            credencial.Usuario,
            credencial.Password,
            tramite.NumeroTramite,
            carpetaTramite, estado.FechaIngreso);

        if (!resultadoNormal.LoginCorrecto)
        {
                if (resultadoNormal.Mensaje?.Contains("CREDENCIALES_RECHAZADAS", StringComparison.Ordinal) == true)
                    accesosRechazados.Add(credencial.Usuario);
            if (resultadoNormal.Mensaje?.Contains("CLAVE_SRI_VENCIDA", StringComparison.Ordinal) == true)
            {
                clavesVencidas.Add(credencial.Usuario);
                    await sql.RegistrarErrorAsync(tramite.Sec, "CLAVE_SRI_VENCIDA", "Se debe actualizar la clave del cliente en el SRI.");
                clavesPorActualizar++;
                continue;
            }
            var mensajeAcceso = resultadoNormal.Mensaje ?? "No fue posible autenticar al cliente en el SRI.";
            await sql.RegistrarErrorAsync(tramite.Sec, ClasificarErrorAcceso(mensajeAcceso), mensajeAcceso);
            errores++;
            continue;
        }
        if (!resultadoNormal.Encontrada || resultadoNormal.Documentos.Count == 0)
        {
            Log("No se encontraron documentos electrónicos. Se consultará el Historial y, si corresponde, las notificaciones físicas.");
            var resultadoHistorial = await notificaciones.BuscarHistorialAsync(
                credencial.Usuario, credencial.Password, tramite.NumeroTramite, carpetaTramite);
            var contestacionHistorial = resultadoHistorial.Documentos
                .OrderByDescending(x => x.FechaNotificacion)
                .FirstOrDefault();
            var numeroContestacion = contestacionHistorial?.NumeroDocumento ?? resultadoHistorial.NumeroContestacion;
            var fechaContestacion = contestacionHistorial?.FechaNotificacion ?? resultadoHistorial.FechaNotificacion;

            if (resultadoHistorial.LoginCorrecto && resultadoHistorial.Encontrado &&
                !string.IsNullOrWhiteSpace(numeroContestacion))
            {
                var resultadoFisico = await notificaciones.BuscarProvidenciaFisicaAsync(
                    tramite.NumeroTramite,
                    numeroContestacion,
                    carpetaTramite,
                    resultadoHistorial.FechaIngreso ?? estado.FechaIngreso ?? tramite.FechaIngreso,
                    fechaContestacion);
                var mensajeFallback = string.Join(" ", new[]
                {
                    resultadoHistorial.Mensaje,
                    resultadoFisico.Mensaje
                }.Where(x => !string.IsNullOrWhiteSpace(x)));
                var pdfContestacion = contestacionHistorial?.RutaPdf;

                await sql.GuardarResultadoNormalAsync(
                    tramite,
                    resultadoFisico.NumeroProvidencia,
                    RutaWeb(resultadoFisico.RutaPdf, webRoot),
                    numeroContestacion,
                    RutaWeb(pdfContestacion, webRoot),
                    fechaContestacion,
                    mensajeFallback,
                    ValorAprobadoPdf.Leer(pdfContestacion, tramite.NumeroTramite, tramite.ValorSolicitado),
                    SriProvidenciaPlazo.LeerFechaLimite(resultadoFisico.RutaPdf, resultadoFisico.FechaNotificacion));
                await CompletarInteresesAsync(tramite,
                    (t, r, f, a, completar) => notificaciones.BuscarValorConInteresesAsync(
                        t,
                        r,
                        f,
                        a ?? tramite.ValorSolicitado,
                        carpetaTramite,
                        !a.HasValue && tramite.ValorSolicitado.HasValue, beneficiarioEndoso, completar), pdfContestacion,
                    (t, r, f) => notificaciones.BuscarAcreditacionBancariaAsync(t, r, f, credencial.Usuario, credencial.Password));
                correctos++;
                continue;
            }

            if (!esDevolucion)
                Log("El recorrido normal y el Historial no entregaron una contestación. Se probará Consultar Resoluciones de Devolución de impuesto a la renta.");
            var resultadoRenta = esDevolucion ? null : await notificaciones.BuscarResolucionRentaAsync(
                tramite.NumeroTramite, carpetaTramite);
            var resolucionRenta = resultadoRenta?.Documentos
                .OrderByDescending(x => x.FechaNotificacion)
                .FirstOrDefault();

            if (resultadoRenta is { Encontrada: true } && resolucionRenta is not null)
            {
                await sql.GuardarResultadoNormalAsync(
                    tramite,
                    null,
                    null,
                    resolucionRenta.NumeroDocumento,
                    RutaWeb(resolucionRenta.RutaPdf, webRoot),
                    resolucionRenta.FechaNotificacion,
                    resultadoRenta.Mensaje ?? "Contestación encontrada en Resoluciones de Devolución de impuesto a la renta.",
                    ValorAprobadoPdf.Leer(resolucionRenta.RutaPdf, tramite.NumeroTramite, tramite.ValorSolicitado));
                await sql.RegistrarErrorAsync(tramite.Sec, "PROVIDENCIA_PENDIENTE",
                    "No se pudo confirmar la providencia del trámite en línea, no existe para este caso.");
                pendientes.Add(tramite.Sec);
                await CompletarInteresesAsync(tramite,
                    (t, r, f, a, completar) => notificaciones.BuscarValorConInteresesAsync(
                        t, r, f, a, carpetaTramite, beneficiarioEndoso: beneficiarioEndoso, completarLiquidacion: completar), resolucionRenta.RutaPdf,
                    (t, r, f) => notificaciones.BuscarAcreditacionBancariaAsync(t, r, f, credencial.Usuario, credencial.Password));
                correctos++;
                continue;
            }

            var mensajeSinDocumento = string.Join(" ", new[]
            {
                resultadoNormal.Mensaje,
                resultadoHistorial.Mensaje,
                resultadoRenta?.Mensaje
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
            if (resultadoNormal.Mensaje?.Contains("POSIBLE_RECORRIDO_INCORRECTO", StringComparison.Ordinal) == true)
            {
                await sql.RegistrarErrorAsync(tramite.Sec, "POSIBLE_RECORRIDO_INCORRECTO", mensajeSinDocumento);
                pendientes.Add(tramite.Sec);
                continue;
            }
            await sql.RegistrarErrorAsync(
                tramite.Sec,
                "DOCUMENTOS_PENDIENTES",
                string.IsNullOrWhiteSpace(mensajeSinDocumento)
                    ? "No se localizaron documentos relacionados con el trámite."
                    : mensajeSinDocumento);
            pendientes.Add(tramite.Sec);
            continue;
        }

        var providencia = resultadoNormal.Documentos
            .Where(x => x.Tipo.Contains("PROVIDENCIA", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.FechaNotificacion).FirstOrDefault();
        var resolucion = resultadoNormal.Documentos
            .Where(x => !x.Tipo.Contains("COMPENSACI", StringComparison.OrdinalIgnoreCase)
                && (x.Tipo.Contains("RESOLU", StringComparison.OrdinalIgnoreCase)
                    || x.Tipo.Contains("CONTESTACION", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(x => x.FechaNotificacion).FirstOrDefault();

        await sql.GuardarResultadoNormalAsync(
            tramite,
            providencia?.NumeroDocumento,
            RutaWeb(providencia?.RutaPdf, webRoot),
            resolucion?.NumeroDocumento,
            RutaWeb(resolucion?.RutaPdf, webRoot),
            resolucion?.FechaNotificacion,
            resultadoNormal.Mensaje ?? "Documentos del trámite normal descargados y validados.",
            ValorAprobadoPdf.Leer(resolucion?.RutaPdf, tramite.NumeroTramite, tramite.ValorSolicitado),
            SriProvidenciaPlazo.LeerFechaLimite(
                providencia?.RutaPdf,
                providencia?.FechaNotificacion));
        await sql.GuardarProvidenciasDetalleAsync(
            tramite.Sec,
            resultadoNormal.Documentos
                .Where(x => x.Tipo.Contains("PROVIDENCIA", StringComparison.OrdinalIgnoreCase))
                .Select(x => new ProvidenciaCrm(
                    x.NumeroDocumento,
                    RutaWeb(x.RutaPdf, webRoot),
                    x.FechaNotificacion,
                    SriProvidenciaPlazo.LeerFechaLimite(x.RutaPdf, x.FechaNotificacion))));
        if (resolucion is not null)
            await CompletarInteresesAsync(tramite, (t, r, f, a, completar) => notificaciones.BuscarValorConInteresesAsync(t, r, f, a, carpetaTramite,
                beneficiarioEndoso: beneficiarioEndoso, completarLiquidacion: completar), resolucion.RutaPdf,
                (t, r, f) => notificaciones.BuscarAcreditacionBancariaAsync(t, r, f, credencial.Usuario, credencial.Password));
        correctos++;
    }
    catch (Exception ex)
    {
        var mensajeError = ResumirError(ex);
        try { await sql.RegistrarErrorAsync(tramite.Sec, "EXCEPCION_WORKER", mensajeError); } catch { }
        errores++;
        Log($"ERROR {tramite.NumeroTramite}: {mensajeError}");
    }
    finally
    {
        try
        {
            // Despues de guardar importes/endoso; tambien atiende resoluciones obtenidas antes de un fallo posterior.
            await sql.AplicarRutaReclamoAsync(tramite.Sec);
        }
        catch (Exception ex)
        {
            errores++;
            pendientes.Add(tramite.Sec);
            Log("No se pudo aplicar la ruta del reclamo: " + ResumirError(ex));
        }
        Log($"TRM-{tramite.Sec:000000}: {relojTramite.Elapsed.TotalSeconds:F1} segundos.");
    }
}

var resumenFinal = $"Fin Worker CRM. Con documento: {correctos}; no notificados: {noNotificados}; pendientes: {pendientes.Count}; claves por actualizar: {clavesPorActualizar}; errores: {errores}.";
Log(resumenFinal);
RegistrarNotificacionFinalizacion(
    tramites.Count,
    correctos,
    noNotificados,
    pendientes.Count,
    clavesPorActualizar,
    errores,
    webRoot);
Environment.ExitCode = 0;

async Task CompletarInteresesAsync(TramiteCrm tramite,
    Func<string, string?, DateTime?, decimal?, bool, Task<ResultadoValorConIntereses>> buscar, string? rutaResolucion,
    Func<string, string, DateTime?, Task<ResultadoAcreditacionSri>> buscarAcreditacion)
{
    try
    {
        var datos = await sql.ObtenerDatosInteresesAsync(tramite.Sec);
        if (datos is null)
        {
            pendientes.Add(tramite.Sec);
            return;
        }
        if (datos.Value.Validada && datos.Value.FormaPago != "NOTA DE CREDITO")
        {
            Log("La resolución financiera ya está validada; se conservan sus importes.");
            if (datos.Value.FormaPago == "BANCO")
                await CompletarAcreditacionBancariaAsync(tramite, datos.Value.Resolucion, datos.Value.Fecha, buscarAcreditacion);
            return;
        }
        var resolucion = !datos.Value.Validada && datos.Value.Fecha.HasValue && !string.IsNullOrWhiteSpace(datos.Value.Resolucion)
            ? LiquidacionResolucionPdf.Leer(rutaResolucion, tramite.NumeroTramite, datos.Value.Resolucion, datos.Value.Fecha.Value)
            : null;
        var resultado = resolucion?.TieneImportesCompletos == true && resolucion.Emision?.FormaPago == "BANCO"
            ? resolucion
            : SriValorConIntereses.CompletarConRespaldo(
                await buscar(tramite.NumeroTramite, datos.Value.Resolucion, datos.Value.Fecha, datos.Value.Aprobado, !datos.Value.Validada), resolucion);
        if (!string.IsNullOrWhiteSpace(resultado.RutaPdfCompensacion))
            resultado = resultado with { RutaPdfCompensacion = RutaWeb(resultado.RutaPdfCompensacion, webRoot) };
        if (!datos.Value.Validada)
        {
            Log(await sql.GuardarInteresesAsync(tramite.Sec, resultado));
            if (!resultado.TieneImportesCompletos) pendientes.Add(tramite.Sec);
        }
        var formaPago = datos.Value.FormaPago;
        if (!datos.Value.Validada && !datos.Value.FormaPagoManual
            && resultado.Emision?.FormaPago is "BANCO" or "NOTA DE CREDITO")
            formaPago = resultado.Emision.FormaPago;
        if (formaPago == "NOTA DE CREDITO" && !string.IsNullOrWhiteSpace(datos.Value.Resolucion))
            Log(await sql.GuardarAcreditacionEmisionAsync(tramite, datos.Value.Resolucion, resultado.Emision));
        if (resultado.BusquedaEndoso is not null)
            Log(await sql.GuardarEndosoAsync(tramite, datos.Value.Resolucion, resultado.BusquedaEndoso));
        if (formaPago == "BANCO")
            await CompletarAcreditacionBancariaAsync(tramite, datos.Value.Resolucion, datos.Value.Fecha, buscarAcreditacion);
    }
    catch (Exception ex)
    {
        var mensajeError = ResumirError(ex);
        await sql.RegistrarErrorAsync(tramite.Sec, "INTERESES_PENDIENTE", mensajeError);
        pendientes.Add(tramite.Sec);
        Log("Consulta de intereses pendiente: " + mensajeError);
    }
}

async Task CompletarAcreditacionBancariaAsync(TramiteCrm tramite, string? resolucion, DateTime? fecha,
    Func<string, string, DateTime?, Task<ResultadoAcreditacionSri>> buscar)
{
    if (string.IsNullOrWhiteSpace(resolucion)) return;
    ResultadoAcreditacionSri resultado;
    try
    {
        resultado = await buscar(tramite.NumeroTramite, resolucion, fecha);
    }
    catch (Exception ex)
    {
        resultado = new(null, "Acreditación SRI pendiente: " + ResumirError(ex));
    }
    Log(await sql.GuardarAcreditacionSriAsync(tramite, resolucion, resultado));
    if (resultado.Acreditacion is null) pendientes.Add(tramite.Sec);
}

static string ResumirError(Exception ex)
{
    var mensaje = ex.Message ?? ex.GetType().Name;
    if (!mensaje.Contains("Browser logs:", StringComparison.OrdinalIgnoreCase))
        return mensaje.Length > 1400 ? mensaje[^1400..] : mensaje;

    var lineas = mensaje.Replace("\r", string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    var detalle = lineas
        .Where(linea => !linea.Contains("<launching>", StringComparison.OrdinalIgnoreCase) &&
                        !linea.Contains("--user-data-dir", StringComparison.OrdinalIgnoreCase))
        .TakeLast(14);
    var textoDetalle = string.Join(" | ", detalle.Select(linea => linea.Trim()));
    var resumen = string.IsNullOrWhiteSpace(textoDetalle)
        ? "El navegador se cerró durante el arranque y no devolvió un código de salida."
        : lineas[0].Trim() + " " + textoDetalle;
    return resumen.Length > 1400 ? resumen[^1400..] : resumen;
}

static string ClasificarErrorAcceso(string mensaje)
{
    if (mensaje.Contains("CLAVE_SRI_VENCIDA", StringComparison.OrdinalIgnoreCase))
        return "CLAVE_SRI_VENCIDA";
    if (mensaje.Contains("CREDENCIALES_RECHAZADAS", StringComparison.OrdinalIgnoreCase) ||
        mensaje.Contains("rechazó la autenticación", StringComparison.OrdinalIgnoreCase))
        return "CREDENCIALES";
    if (mensaje.Contains("SRI_NO_DISPONIBLE_TEMPORALMENTE", StringComparison.OrdinalIgnoreCase) ||
        mensaje.Contains("Error de navegación SRI", StringComparison.OrdinalIgnoreCase) ||
        mensaje.Contains("Timeout", StringComparison.OrdinalIgnoreCase) ||
        mensaje.Contains("Target page, context or browser has been closed", StringComparison.OrdinalIgnoreCase))
        return "SRI_NO_DISPONIBLE";
    return "ACCESO_SRI";
}

static string? BuscarRaizRepositorio(string inicio)
{
    var dir = new DirectoryInfo(inicio);
    while (dir is not null)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "AspxMvc")) && Directory.Exists(Path.Combine(dir.FullName, "ApiTramites"))) return dir.FullName;
        dir = dir.Parent;
    }
    return null;
}

static bool EsDevolucionImpuestos(string tipoTramite)
{
    var tipo = NormalizarTipo(tipoTramite);
    return tipo.Contains("DEVOLUCION IVA TERCERA EDAD", StringComparison.Ordinal)
        || tipo.Contains("DEVOLUCION IVA DISCAPACITADOS", StringComparison.Ordinal);
}

static string NormalizarTipo(string valor)
{
    return (valor ?? string.Empty).Trim().ToUpperInvariant()
        .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
        .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U");
}

static string Sanitizar(string valor)
{
    var seguro = string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
    return string.IsNullOrWhiteSpace(seguro) ? "sin-id" : seguro;
}

static string? RutaWeb(string? rutaFisica, string? webRoot)
{
    if (string.IsNullOrWhiteSpace(rutaFisica)) return null;
    var full = Path.GetFullPath(rutaFisica);
    if (webRoot is null) return full;
    var webFull = Path.GetFullPath(webRoot);
    if (!full.StartsWith(webFull, StringComparison.OrdinalIgnoreCase)) return full;
    return "~/" + Path.GetRelativePath(webFull, full).Replace('\\', '/');
}

static void RegistrarNotificacionFinalizacion(
    int total,
    int correctos,
    int noNotificados,
    int pendientes,
    int clavesPorActualizar,
    int errores,
    string? webRoot)
{
    var ruta = Environment.GetEnvironmentVariable("CRM_WORKER_NOTIFICATION_FILE")?.Trim();
    if (string.IsNullOrWhiteSpace(ruta) && !string.IsNullOrWhiteSpace(webRoot))
        ruta = Path.Combine(webRoot, "App_Data", "CrmWorkerFinalizacion.json");
    if (string.IsNullOrWhiteSpace(ruta)) return;

    var procesados = Math.Max(0, total);
    var mensaje = errores == 0 && clavesPorActualizar == 0 && pendientes == 0
        ? $"La revisión de {procesados} trámite(s) finalizó correctamente."
        : $"La revisión de {procesados} trámite(s) finalizó. Correctos: {correctos}; no notificados: {noNotificados}; pendientes: {pendientes}; claves por actualizar: {clavesPorActualizar}; errores: {errores}.";

    var temporal = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
    try
    {
        var directorio = Path.GetDirectoryName(ruta);
        if (!string.IsNullOrWhiteSpace(directorio)) Directory.CreateDirectory(directorio);
        var contenido = System.Text.Json.JsonSerializer.Serialize(new
        {
            id = Guid.NewGuid().ToString("N"),
            fechaUtc = DateTime.UtcNow.ToString("O"),
            mensaje
        });
        File.WriteAllText(temporal, contenido, System.Text.Encoding.UTF8);
        File.Move(temporal, ruta, true);
    }
    catch (Exception ex)
    {
        try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
        Log("No se pudo publicar la notificación de finalización: " + ex.Message);
    }
}

static void Log(string mensaje) => Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {mensaje}");
