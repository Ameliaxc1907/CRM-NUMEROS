using ApiTramites.Models;

namespace ApiTramites.Services;

public sealed class PruebaIntegradaSriService
{
    private readonly string _excelPath;
    private readonly string _credencialesPath;
    private readonly string _providenciasPath;
    private readonly string _perfilChromeBasePath;
    private readonly string _consultaUrl;
    private readonly string _inicioSriUrl;
    private readonly int _timeoutSegundos;
    private readonly bool _headless;
    private readonly Action<string> _log;

    public PruebaIntegradaSriService(
        string excelPath,
        string credencialesPath,
        string providenciasPath,
        string perfilChromeBasePath,
        string consultaUrl,
        string inicioSriUrl,
        int timeoutSegundos,
        bool headless,
        Action<string> log)
    {
        _excelPath = excelPath;
        _credencialesPath = credencialesPath;
        _providenciasPath = providenciasPath;
        _perfilChromeBasePath = perfilChromeBasePath;
        _consultaUrl = consultaUrl;
        _inicioSriUrl = inicioSriUrl;
        _timeoutSegundos = timeoutSegundos;
        _headless = headless;
        _log = log;
    }

    public async Task EjecutarAsync()
    {
        var excel = new ExcelService();
        var tramites = excel.LeerOCrear(_excelPath);
        var lote = SeleccionarLote(tramites);

        if (lote.Count < 5)
            throw new InvalidOperationException("No fue posible formar un lote de 5 clientes distintos con trámites SRI válidos.");

        var conProvidenciaHistorica = lote.Count(TieneIndicadorProvidencia);
        if (conProvidenciaHistorica < 2)
            throw new InvalidOperationException("No se encontraron al menos 2 clientes con indicador histórico de providencia para construir la prueba.");

        _log("=== PRUEBA INTEGRADA SRI: 5 CLIENTES ===");
        _log($"Excel: {_excelPath}");
        _log($"Lote seleccionado: 5 clientes distintos; con indicador histórico de providencia: {conProvidenciaHistorica}.");

        for (var i = 0; i < lote.Count; i++)
        {
            var t = lote[i];
            _log($"Lote {i + 1}/5 | Fila {t.FilaOrigen} | Proceso {t.Proceso} | {t.Cliente} | Trámite {t.NumeroTramite}" +
                 (TieneIndicadorProvidencia(t) ? " | candidato providencia" : string.Empty));
        }

        var credencialesService = new CredencialesSriLocalService();
        if (!File.Exists(_credencialesPath))
        {
            credencialesService.CrearPlantilla(_credencialesPath, lote);
            _log("Se creó la plantilla local de credenciales para este lote.");
            _log($"Complete Usuario y Clave SOLO LOCALMENTE en: {_credencialesPath}");
            _log("Después vuelva a ejecutar --prueba-integrada-5. El archivo está ignorado por Git.");
            return;
        }

        var credenciales = credencialesService.Leer(_credencialesPath);
        Directory.CreateDirectory(_providenciasPath);
        Directory.CreateDirectory(_perfilChromeBasePath);

        await using var sri = new SriService(_consultaUrl, _timeoutSegundos, _headless);
        await sri.InicializarAsync();

        var estadosCorrectos = 0;
        var erroresEstado = 0;
        var providenciasDetectadas = 0;
        var providenciasDescargadas = 0;
        var erroresProvidencia = 0;

        for (var indice = 0; indice < lote.Count; indice++)
        {
            var tramite = lote[indice];
            _log(string.Empty);
            _log($"--- CLIENTE {indice + 1}/5: {tramite.Cliente} ---");
            _log($"Consultando estado público del trámite {tramite.NumeroTramite}...");

            ResultadoConsulta resultado;
            try
            {
                resultado = await sri.ConsultarAsync(tramite.NumeroTramite);
            }
            catch (Exception ex)
            {
                resultado = new ResultadoConsulta(false, string.Empty, ex.Message);
            }

            tramite.FechaConsulta = DateTime.Now;

            if (!resultado.Exitoso)
            {
                tramite.Error = resultado.Error ?? "No fue posible consultar el estado del trámite.";
                tramite.Cambio = false;
                erroresEstado++;
                _log($"ERROR ESTADO: {tramite.Error}");
                excel.Guardar(_excelPath, tramites);
                continue;
            }

            ActualizarEstado(tramite, resultado);
            estadosCorrectos++;
            _log($"Estado SRI: {tramite.EstadoSri} -> estado interno: {tramite.EstadoActual}");

            if (!resultado.RequiereGestionManual && tramite.EstadoActual != "PROVIDENCIA")
            {
                _log("No requiere descarga de providencia. Continúa con el siguiente cliente.");
                excel.Guardar(_excelPath, tramites);
                continue;
            }

            providenciasDetectadas++;
            tramite.RequiereGestionManual = true;
            tramite.ActivoConsulta = true; // se mantiene pendiente hasta obtener el documento.
            _log("PROVIDENCIA/REVISION detectada. Iniciando flujo autenticado para localizar el PDF...");

            var credencial = credencialesService.Buscar(credenciales, tramite);
            if (credencial is null ||
                string.IsNullOrWhiteSpace(credencial.Usuario) ||
                string.IsNullOrWhiteSpace(credencial.Clave))
            {
                tramite.Error = "Providencia detectada, pero faltan credenciales locales SRI para este cliente.";
                erroresProvidencia++;
                _log($"PENDIENTE: {tramite.Error}");
                excel.Guardar(_excelPath, tramites);
                continue;
            }

            var perfilCliente = Path.Combine(_perfilChromeBasePath, Sanitizar(credencial.Usuario));
            var carpetaCliente = Path.Combine(_providenciasPath, Sanitizar(tramite.Proceso), Sanitizar(tramite.NumeroTramite));
            Directory.CreateDirectory(perfilCliente);
            Directory.CreateDirectory(carpetaCliente);

            try
            {
                await using var notificaciones = new SriNotificacionesChromeService(
                    _inicioSriUrl,
                    perfilCliente,
                    _timeoutSegundos,
                    _headless);

                await notificaciones.InicializarAsync();
                var resultadoProvidencia = await notificaciones.BuscarProvidenciaAsync(
                    credencial.Usuario,
                    credencial.Clave,
                    tramite.NumeroTramite,
                    carpetaCliente);

                if (!resultadoProvidencia.LoginCorrecto)
                {
                    tramite.Error = resultadoProvidencia.Mensaje ?? "No se pudo autenticar en el SRI para buscar la providencia.";
                    erroresProvidencia++;
                    _log($"ERROR PROVIDENCIA: {tramite.Error}");
                }
                else if (!resultadoProvidencia.Encontrada)
                {
                    tramite.Error = resultadoProvidencia.Mensaje ?? "La providencia fue detectada por estado, pero no se localizó el PDF.";
                    erroresProvidencia++;
                    _log($"PENDIENTE PROVIDENCIA: {tramite.Error}");
                }
                else
                {
                    tramite.ProvidenciaNumero = resultadoProvidencia.NumeroProvidencia ?? tramite.ProvidenciaNumero;
                    tramite.RutaProvidenciaPdf = resultadoProvidencia.RutaPdf ?? string.Empty;
                    tramite.FechaNotificacionProvidencia = resultadoProvidencia.FechaNotificacion;
                    tramite.ProvidenciaDescargada = !string.IsNullOrWhiteSpace(resultadoProvidencia.RutaPdf) &&
                                                    File.Exists(resultadoProvidencia.RutaPdf);
                    tramite.ActivoConsulta = !tramite.ProvidenciaDescargada;
                    tramite.Error = tramite.ProvidenciaDescargada
                        ? string.Empty
                        : "Providencia identificada, pero el PDF no quedó guardado localmente.";

                    if (tramite.ProvidenciaDescargada)
                    {
                        providenciasDescargadas++;
                        _log($"PDF PROVIDENCIA OK: {tramite.ProvidenciaNumero}");
                        _log($"Ruta: {tramite.RutaProvidenciaPdf}");
                    }
                    else
                    {
                        erroresProvidencia++;
                        _log($"PROVIDENCIA IDENTIFICADA SIN PDF: {tramite.ProvidenciaNumero}");
                    }
                }
            }
            catch (Exception ex)
            {
                tramite.Error = $"Error durante el flujo autenticado de providencia: {ex.Message}";
                erroresProvidencia++;
                _log($"ERROR PROVIDENCIA: {tramite.Error}");
            }

            // Persistimos después de cada cliente para no perder avances si el SRI falla después.
            excel.Guardar(_excelPath, tramites);
        }

        excel.Guardar(_excelPath, tramites);
        _log(string.Empty);
        _log("=== FIN PRUEBA INTEGRADA ===");
        _log($"Clientes procesados: {lote.Count}/5");
        _log($"Estados consultados correctamente: {estadosCorrectos}; errores de estado: {erroresEstado}");
        _log($"Providencias detectadas: {providenciasDetectadas}; PDF descargados: {providenciasDescargadas}; pendientes/errores providencia: {erroresProvidencia}");
        _log("Revise la hoja 'Estados SRI' del Excel y la carpeta data/Providencias.");
    }

    private static List<ClienteTramite> SeleccionarLote(IReadOnlyList<ClienteTramite> tramites)
    {
        var unicos = tramites
            .Where(t => !string.IsNullOrWhiteSpace(t.NumeroTramite) && !string.IsNullOrWhiteSpace(t.Cliente))
            .GroupBy(t => NormalizarCliente(t.Cliente))
            .Select(g => g
                .OrderByDescending(PuntajeProvidencia)
                .ThenByDescending(x => x.FilaOrigen)
                .First())
            .ToList();

        var providencias = unicos
            .Where(TieneIndicadorProvidencia)
            .OrderByDescending(PuntajeProvidencia)
            .ThenBy(x => x.FilaOrigen)
            .Take(2)
            .ToList();

        var seleccionados = new List<ClienteTramite>(providencias);
        var clientesSeleccionados = seleccionados
            .Select(x => NormalizarCliente(x.Cliente))
            .ToHashSet(StringComparer.Ordinal);

        var normales = unicos
            .Where(x => !clientesSeleccionados.Contains(NormalizarCliente(x.Cliente)))
            .OrderBy(x => TieneIndicadorProvidencia(x) ? 1 : 0)
            .ThenBy(x => x.FilaOrigen)
            .Take(5 - seleccionados.Count);

        seleccionados.AddRange(normales);
        return seleccionados.Take(5).ToList();
    }

    private static int PuntajeProvidencia(ClienteTramite t)
    {
        var puntaje = 0;
        if (string.Equals(t.EstadoActual, "PROVIDENCIA", StringComparison.OrdinalIgnoreCase)) puntaje += 100;
        if (t.EstadoSri.Contains("REVISION", StringComparison.OrdinalIgnoreCase)) puntaje += 90;
        if (!string.IsNullOrWhiteSpace(t.ProvidenciaNumero)) puntaje += 50;
        if (t.Detalle.Contains("REVISION", StringComparison.OrdinalIgnoreCase)) puntaje += 25;
        if (t.RequiereGestionManual) puntaje += 20;
        return puntaje;
    }

    private static bool TieneIndicadorProvidencia(ClienteTramite t) => PuntajeProvidencia(t) > 0;

    private static void ActualizarEstado(ClienteTramite tramite, ResultadoConsulta resultado)
    {
        var anterior = string.IsNullOrWhiteSpace(tramite.EstadoActual)
            ? tramite.EstadoAnterior
            : tramite.EstadoActual;

        tramite.EstadoAnterior = anterior;
        tramite.EstadoActual = resultado.Estado;
        tramite.EstadoSri = string.IsNullOrWhiteSpace(resultado.EstadoSri) ? resultado.Estado : resultado.EstadoSri;
        tramite.RequiereGestionManual = resultado.RequiereGestionManual;
        tramite.Cambio = !string.IsNullOrWhiteSpace(anterior) &&
                         !string.Equals(anterior, resultado.Estado, StringComparison.OrdinalIgnoreCase);
        tramite.Error = string.Empty;

        tramite.ActivoConsulta = resultado.Estado switch
        {
            "NOTIFICADO" => false,
            "ANULADO" => false,
            "PROVIDENCIA" => true,
            _ => true
        };
    }

    private static string NormalizarCliente(string valor) =>
        string.Join(' ', valor.Trim().ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string Sanitizar(string valor)
    {
        var seguro = string.Concat(valor.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
        return string.IsNullOrWhiteSpace(seguro) ? "sin-id" : seguro;
    }
}
