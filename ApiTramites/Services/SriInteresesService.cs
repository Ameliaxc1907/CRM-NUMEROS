using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ApiTramites.Services;

public sealed class SriInteresesService
{
    private const string BuzonUrl = "https://srienlinea.sri.gob.ec/sri-en-linea/SriBuzon/Contribuyente/notificaciones";
    private const string CuentaUrl = "https://srienlinea.sri.gob.ec/tuportal-internet/accederAplicacion.jspa?redireccion=2792&idGrupo=145";
    private readonly IBrowserContext _contexto;
    private readonly Stopwatch _reloj = new();
    private IPage _pagina = null!;
    private int _filasMovimientosLeidas;

    private sealed record Tabla(IFrame Frame, ILocator Elemento, int[] Columnas, string[] Cabeceras);
    private sealed record AccesoMovimientos(IFrame Frame, ILocator Accion);
    private sealed record BloqueMovimientos(List<EmisionSri> Emisiones, List<MovimientoCuentaSri> Movimientos);

    public SriInteresesService(IBrowserContext contexto) => _contexto = contexto;

    public async Task<ResultadoValorConIntereses> BuscarAsync(
        string tramite,
        string? resolucion,
        DateTime? fechaContestacion,
        decimal? valorAprobado,
        string? carpetaDestino = null,
        bool referenciaEsValorSolicitado = false,
        bool completarLiquidacion = false,
        string? beneficiarioEndoso = null)
    {
        _reloj.Restart();
        _filasMovimientosLeidas = 0;
        _pagina = await _contexto.NewPageAsync();
        _pagina.SetDefaultTimeout(3000);

        try
        {
            ResultadoValorConIntereses? buzon = null;
            try
            {
                buzon = await BuscarBuzonAsync(tramite, resolucion, fechaContestacion);
            }
            catch (PlaywrightException) { }
            catch (TimeoutException) { }

            if (buzon?.Emision is not null)
            {
                var emisionExacta = buzon.Emision;
                // Completar primero los importes: la búsqueda opcional del endoso no debe agotar su tiempo.
                if (completarLiquidacion)
                    buzon = await CompletarCompensacionAsync(buzon, tramite, fechaContestacion, carpetaDestino);
                if (beneficiarioEndoso is not null)
                {
                    try
                    {
                        var historial = await BuscarCuentaAsync(emisionExacta.Fecha, emisionExacta.Valor,
                            false, emisionExacta, beneficiarioEndoso);
                        buzon = buzon with { BusquedaEndoso = historial.BusquedaEndoso };
                    }
                    catch (Exception ex)
                    {
                        // La búsqueda adicional no debe descartar la emisión exacta ya comprobada.
                        buzon = buzon with { BusquedaEndoso = new(null, "Endoso pendiente: " + ex.Message) };
                    }
                }
                return buzon;
            }

            // Una resolución ya validada solo necesita el endoso. Sin ancla exacta no hay nada que asignar.
            if (beneficiarioEndoso is not null && !completarLiquidacion)
                return new(null, buzon?.Mensaje ?? "No se encontró una emisión exacta en el buzón.")
                { BusquedaEndoso = EndosoSinEmisionExacta() };

            if (!fechaContestacion.HasValue || !valorAprobado.HasValue || valorAprobado.Value <= 0)
            {
                var sinDatos = new ResultadoValorConIntereses(
                    null,
                    "No se encontró una emisión exacta en el buzón y faltan fecha de contestación o valor aprobado para revisar el estado de cuenta.");
                var respaldo = await BuscarCompensacionAsync(tramite, fechaContestacion, carpetaDestino) ?? sinDatos;
                return beneficiarioEndoso is not null ? respaldo with { BusquedaEndoso = EndosoSinEmisionExacta() } : respaldo;
            }

            // Aunque el buzón resulte ambiguo, el estado de cuenta puede desambiguar por
            // movimiento, fecha e importe. No detener la búsqueda antes de revisarlo.
            var cuenta = await BuscarCuentaAsync(
                fechaContestacion.Value, valorAprobado.Value, referenciaEsValorSolicitado);
            if (beneficiarioEndoso is not null) cuenta = cuenta with { BusquedaEndoso = EndosoSinEmisionExacta() };
            if (cuenta.Emision is not null)
                return completarLiquidacion
                    ? await CompletarCompensacionAsync(cuenta, tramite, fechaContestacion, carpetaDestino) : cuenta;
            var compensacion = await BuscarCompensacionAsync(tramite, fechaContestacion, carpetaDestino);
            return compensacion is null
                ? cuenta
                : compensacion with { Mensaje = cuenta.Mensaje + " " + compensacion.Mensaje, BusquedaEndoso = cuenta.BusquedaEndoso };
        }
        catch (Exception ex)
        {
            return new(null, "Consulta de aprobado más intereses pendiente: " + ex.Message);
        }
        finally
        {
            try
            {
                if (!_pagina.IsClosed)
                    await _pagina.CloseAsync();
            }
            catch (PlaywrightException) { }
        }
    }

    private static ResultadoEndosoSri EndosoSinEmisionExacta() =>
        new(null, "Endoso pendiente: falta una emisión vinculada exactamente al trámite en el buzón; no se asigna por cercanía de fechas o importes.");

    private async Task<ResultadoValorConIntereses> CompletarCompensacionAsync(
        ResultadoValorConIntereses emision, string tramite, DateTime? fecha, string? carpeta)
    {
        try
        {
            var compensacion = await BuscarCompensacionAsync(tramite, fecha, carpeta);
            return SriValorConIntereses.CompletarConRespaldo(emision, compensacion);
        }
        catch (Exception ex)
        {
            return emision with { Mensaje = emision.Mensaje + " Compensación y neto pendientes: " + ex.Message };
        }
    }

    private async Task<ResultadoValorConIntereses?> BuscarCompensacionAsync(
        string tramite, DateTime? fechaContestacion, string? carpetaDestino)
    {
        if (!fechaContestacion.HasValue) return null;

        var carpetaBase = string.IsNullOrWhiteSpace(carpetaDestino)
            ? Path.Combine(Path.GetTempPath(), "SriCompensacion")
            : carpetaDestino;
        var carpeta = Path.Combine(carpetaBase, "compensacion");
        Console.WriteLine($"[SRI-COMPENSACION] Estado de cuenta sin resultado. Buscando 'Resolución de Compensación' para {tramite} desde {fechaContestacion:dd/MM/yyyy}.");
        await using var documentos = new SriProvidenciaRobustaService(
            _contexto, Path.Combine(Path.GetTempPath(), "SriCompensacion"), 15);
        var resultado = await documentos.BuscarResolucionCompensacionAsync(tramite, carpeta, fechaContestacion.Value);
        var documento = resultado.Documentos
            .OrderByDescending(x => x.FechaNotificacion)
            .FirstOrDefault(x => string.Equals(x.Tipo, "RESOLUCIÓN DE COMPENSACIÓN", StringComparison.Ordinal));
        if (documento is null)
        {
            Console.WriteLine("[SRI-COMPENSACION] No se encontró un PDF compatible. " + resultado.Mensaje);
            return new(null,
                "Se ejecutó el último recurso en Documentos notificados electrónicamente, pero no se encontró una Resolución de Compensación que pertenezca al trámite. " +
                resultado.Mensaje);
        }

        var compensacion = SriResolucionCompensacion.Leer(documento.RutaPdf, tramite);
        if (compensacion is null)
        {
            Console.WriteLine($"[SRI-COMPENSACION] Se descargó {documento.NumeroDocumento}, pero no se validaron los importes del trámite.");
            return new(null,
                $"Se encontró la Resolución de Compensación {documento.NumeroDocumento}, pero no se pudieron validar su deuda y valor de devolución para el trámite.");
        }

        var emision = new EmisionSri(
            documento.NumeroDocumento,
            documento.FechaNotificacion ?? fechaContestacion.Value,
            compensacion.ValorAntesCompensacion,
            "RESOLUCION_COMPENSACION");
        Console.WriteLine($"[SRI-COMPENSACION] OK {documento.NumeroDocumento}: valor antes de compensar USD {compensacion.ValorAntesCompensacion:F2}; deuda USD {compensacion.ValorDeuda:F2}; devolución USD {compensacion.ValorDevolucion:F2}.");
        return new ResultadoValorConIntereses(
            emision,
            $"Resolución de compensación {documento.NumeroDocumento}: valor aprobado más intereses antes de compensar USD {compensacion.ValorAntesCompensacion:F2}; valor pendiente por pagar USD {compensacion.ValorDeuda:F2}; devolución posterior al pago USD {compensacion.ValorDevolucion:F2}.",
            compensacion.ValorDeuda,
            compensacion.ValorDevolucion,
            documento.RutaPdf);
    }

    private async Task AbrirAsync(string url)
    {
        VerificarTiempo();
        await _pagina.GotoAsync(url, new()
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 15000
        });

        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(_pagina);
        if (_pagina.Url.Contains("/auth/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La sesión SRI expiró durante la consulta de intereses; no se reenviaron credenciales.");

        await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(_pagina);
    }

    private void VerificarTiempo()
    {
        // Con varios títulos valor se debe abrir y consultar cada bloque por separado.
        // 75 segundos alcanzaban para uno, pero cortaban clientes con varios trámites.
        if (_reloj.Elapsed > TimeSpan.FromMinutes(4))
            throw new TimeoutException("Se agotó el tiempo de consulta de intereses después de recorrer los títulos valor disponibles; se conserva el importe anterior.");
    }

    private async Task<Tabla?> BuscarTablaAsync(params string[] nombres)
    {
        var limite = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < limite)
        {
            VerificarTiempo();
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(_pagina);
            var encontrada = await LocalizarTablaAsync(nombres);
            if (encontrada is not null)
                return encontrada;
            await Task.Delay(200);
        }
        return null;
    }

    private async Task<Tabla?> LocalizarTablaAsync(params string[] nombres)
    {
        foreach (var frame in _pagina.Frames)
        {
            var tabla = await LocalizarTablaEnFrameAsync(frame, nombres);
            if (tabla is not null)
                return tabla;
        }
        return null;
    }

    private static async Task<Tabla?> LocalizarTablaEnFrameAsync(IFrame frame, params string[] nombres)
    {
        var tablas = frame.Locator("table:visible");
        var total = await tablas.CountAsync();

        for (var i = 0; i < total; i++)
        {
            var tabla = tablas.Nth(i);
            var headers = (await tabla
                    .Locator(":scope > thead > tr > th, :scope > thead > tr > td")
                    .AllInnerTextsAsync())
                .Select(SriValorConIntereses.Normalizar)
                .ToArray();

            var indices = nombres
                .Select(n => Array.FindIndex(headers, h => h.Contains(n, StringComparison.Ordinal)))
                .ToArray();

            if (indices.All(c => c >= 0))
            {
                // PrimeFaces separa cabecera y filas en dos tablas cuando hay scroll.
                var cuerpo = tabla;
                if (await tabla.Locator(":scope > tbody").CountAsync() == 0 ||
                    await tabla.Locator(":scope > tbody > tr > td").CountAsync() == 0)
                {
                    var contenedor = tabla.Locator("xpath=ancestor::*[contains(concat(' ',normalize-space(@class),' '),' ui-datatable ') or contains(concat(' ',normalize-space(@class),' '),' p-datatable ')][1]");
                    var cuerpos = contenedor.Locator(".ui-datatable-scrollable-body table:visible,.p-datatable-scrollable-body table:visible");
                    if (await cuerpos.CountAsync() == 1) cuerpo = cuerpos.First;
                }
                return new Tabla(frame, cuerpo, indices, headers);
            }
        }

        return null;
    }

    private static ILocator EtiquetasVerMovimientos(IFrame frame) =>
        frame.GetByText(new Regex(@"^\s*Ver\s+movimientos\s*:?\s*$", RegexOptions.IgnoreCase));

    private static async Task<ILocator?> ResolverAccionVerMovimientosAsync(IFrame frame, ILocator etiqueta)
    {
        var zona = etiqueta;
        for (var nivel = 0; nivel < 6; nivel++)
        {
            var acciones = zona.Locator(
                "a:visible,button:visible,input[type='image']:visible,[role='button']:visible,[onclick]:visible");

            if (await acciones.CountAsync() == 1)
                return acciones.First;

            var lupa = zona
                .Locator("a:visible,button:visible,[onclick]:visible")
                .Filter(new()
                {
                    Has = frame.Locator(
                        ".fa-search,.ui-icon-search,.pi-search,img[alt*='movimiento' i],img[alt*='lupa' i]")
                });

            if (await lupa.CountAsync() == 1)
                return lupa.First;

            zona = zona.Locator(
                "xpath=parent::*[not(self::body) and not(self::html) and not(self::form)]");
            if (await zona.CountAsync() == 0)
                break;
        }

        return null;
    }

    private async Task<int> ContarAccesosMovimientosAsync()
    {
        var total = 0;
        foreach (var frame in _pagina.Frames)
        {
            var etiquetas = EtiquetasVerMovimientos(frame);
            var cantidad = await etiquetas.CountAsync();
            for (var i = 0; i < cantidad; i++)
            {
                var etiqueta = etiquetas.Nth(i);
                if (!await etiqueta.IsVisibleAsync())
                    continue;
                if (await ResolverAccionVerMovimientosAsync(frame, etiqueta) is not null)
                    total++;
            }
        }
        return total;
    }

    private async Task<AccesoMovimientos?> LocalizarAccesoMovimientosAsync(int indiceGlobal)
    {
        var actual = 0;
        foreach (var frame in _pagina.Frames)
        {
            var etiquetas = EtiquetasVerMovimientos(frame);
            var cantidad = await etiquetas.CountAsync();

            for (var i = 0; i < cantidad; i++)
            {
                var etiqueta = etiquetas.Nth(i);
                if (!await etiqueta.IsVisibleAsync())
                    continue;

                var accion = await ResolverAccionVerMovimientosAsync(frame, etiqueta);
                if (accion is null)
                    continue;

                if (actual == indiceGlobal)
                    return new AccesoMovimientos(frame, accion);

                actual++;
            }
        }

        return null;
    }

    private async Task<IFrame?> EsperarFrameMovimientosAsync(int segundos = 10)
    {
        var limite = DateTime.UtcNow.AddSeconds(segundos);
        while (DateTime.UtcNow < limite)
        {
            VerificarTiempo();
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(_pagina);

            foreach (var frame in _pagina.Frames)
            {
                var fechaInicio = frame.GetByText("Fecha inicio", new() { Exact = true }).First;
                if (await fechaInicio.CountAsync() > 0 && await fechaInicio.IsVisibleAsync())
                    return frame;

                var tabla = await LocalizarTablaEnFrameAsync(
                    frame,
                    "FECHA DE MOVIMIENTO",
                    "CODIGO DE MOVIMIENTO",
                    "NOMBRE DE MOVIMIENTO",
                    "MONTO DEL MOVIMIENTO",
                    "SALDO FINAL");
                if (tabla is not null)
                    return frame;
            }

            await Task.Delay(150);
        }

        return null;
    }

    private static Task<string[][]> FilasAsync(Tabla tabla) =>
        tabla.Elemento
            .Locator(":scope > tbody > tr")
            .EvaluateAllAsync<string[][]>(
                "rows => rows.map(r => Array.from(r.querySelectorAll(':scope > td')).map(c => c.innerText.trim()))");

    private async Task<ResultadoValorConIntereses?> BuscarBuzonAsync(
        string tramite,
        string? resolucion,
        DateTime? fecha)
    {
        await AbrirAsync(BuzonUrl);
        var tabla = await BuscarTablaAsync("FECHA", "DESCRIPCION", "ACCIONES");
        if (tabla is null)
            return null;

        var encontrados = new List<EmisionSri>();
        var paginas = new HashSet<string>();

        for (var pagina = 0; pagina < 30; pagina++)
        {
            VerificarTiempo();
            var filas = await FilasAsync(tabla);
            if (!paginas.Add(System.Text.Json.JsonSerializer.Serialize(filas)))
                throw new InvalidOperationException("La paginación del buzón no avanzó.");

            for (var i = 0; i < filas.Length; i++)
            {
                if (filas[i].Length <= tabla.Columnas.Max())
                    continue;

                var descripcion = SriValorConIntereses.Normalizar(filas[i][tabla.Columnas[1]]);
                if (!descripcion.Contains("EMISION", StringComparison.Ordinal) ||
                    !descripcion.Contains("NOTA DE CREDITO", StringComparison.Ordinal))
                    continue;

                var celda = tabla.Elemento
                    .Locator(":scope > tbody > tr")
                    .Nth(i)
                    .Locator(":scope > td")
                    .Nth(tabla.Columnas[2]);

                var accion = await AccionLecturaAsync(celda);
                if (accion is null)
                    continue;

                try
                {
                    await accion.ClickAsync(new() { Timeout = 3000 });
                    var modal = await EsperarAlertaAsync(tabla.Frame,
                        new Regex(@"C[OÓ]DIGO\s+DE\s+MOVIMIENTO\s*:\s*\d+", RegexOptions.IgnoreCase));

                    var texto = await modal.InnerTextAsync();
                    var emision = SriValorConIntereses.LeerAlerta(texto, tramite, resolucion, fecha);
                    if (emision is not null)
                        encontrados.Add(emision);

                    await CerrarAlertaAsync(modal);
                }
                catch (PlaywrightException)
                {
                    // Una alerta defectuosa no debe impedir revisar las demás.
                }
            }

            if (!await SiguienteAsync(tabla))
                return SriValorConIntereses.Resolver(encontrados, "BUZON");
        }

        return SriValorConIntereses.Resolver(encontrados, "BUZON");
    }

    private static async Task<ILocator?> AccionLecturaAsync(ILocator celda)
    {
        var acciones = celda.Locator("a,button,input[type='image'],[role='button']");
        var total = await acciones.CountAsync();
        for (var i = 0; i < total; i++)
        {
            var accion = acciones.Nth(i);
            var descriptor = await accion.EvaluateAsync<string>(
                "e => [e.innerText,e.title,e.getAttribute('aria-label'),e.className,...Array.from(e.querySelectorAll('*')).map(x => x.className)].join(' ')");

            if (Regex.IsMatch(
                    descriptor,
                    "eliminar|borrar|delete|trash|remove",
                    RegexOptions.IgnoreCase))
                continue;

            if (await accion.IsVisibleAsync())
                return accion;
        }

        return null;
    }

    private static async Task<ILocator> EsperarAlertaAsync(IFrame frame, Regex contenido)
    {
        // El SRI abre primero un diálogo de carga. Esperar los datos, no cualquier modal visible.
        var modal = frame.Locator("[role='dialog']:visible,.ui-dialog:visible,.p-dialog:visible,.modal:visible")
            .Filter(new() { HasTextRegex = contenido }).First;
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10000 });
        return modal;
    }

    private static async Task CerrarAlertaAsync(ILocator modal)
    {
        var cerrar = modal.GetByRole(AriaRole.Button, new()
        {
            Name = "Cerrar",
            Exact = true
        }).First;

        if (await cerrar.CountAsync() == 0)
            cerrar = modal.GetByText("Cerrar", new() { Exact = true }).First;

        if (await cerrar.CountAsync() == 0)
        {
            cerrar = modal
                .Locator(".ui-dialog-titlebar-close,.p-dialog-header-close,[aria-label='Cerrar'],[aria-label='Close'],.close")
                .First;
        }

        if (await cerrar.CountAsync() == 0)
            throw new InvalidOperationException("No se identificó el cierre de la alerta.");

        await cerrar.ClickAsync(new() { Timeout = 2000 });
        await modal.WaitForAsync(new()
        {
            State = WaitForSelectorState.Hidden,
            Timeout = 3000
        });
    }

    private async Task<ResultadoValorConIntereses> BuscarCuentaAsync(
        DateTime fecha, decimal aprobado, bool referenciaEsValorSolicitado,
        EmisionSri? emisionEndoso = null, string? beneficiarioEndoso = null)
    {
        // La pantalla de estado de cuenta puede mostrar varios títulos valor para el mismo
        // cliente. Cada uno tiene su propio "Ver movimientos". La implementación anterior
        // retornaba al encontrar el primero, por lo que nunca inspeccionaba los demás.
        await AbrirAsync(CuentaUrl);

        var totalBloques = await ContarAccesosMovimientosAsync();
        var emisiones = new List<EmisionSri>();
        var movimientos = new List<IReadOnlyList<MovimientoCuentaSri>>();
        var bloquesRevisados = 0;
        var bloquesConError = 0;
        var erroresBloques = new List<string>();
        void RegistrarBloqueIncompleto(int indice, string motivo)
        {
            bloquesConError++;
            var resumen = motivo.Split('\r', '\n')[0];
            erroresBloques.Add($"Bloque {indice + 1}: {resumen[..Math.Min(resumen.Length, 250)]}");
        }

        // Algunas cuentas llegan directamente al detalle de movimientos y no muestran tarjetas.
        if (totalBloques == 0)
        {
            var frameDirecto = await EsperarFrameMovimientosAsync(4);
            if (frameDirecto is null)
            {
                return new(
                    null,
                    "No se encontraron títulos valor con 'Ver movimientos' ni un formulario directo de movimientos en el estado de cuenta.")
                { BusquedaEndoso = emisionEndoso is null ? null : new(null, "Endoso pendiente: no se pudo consultar el historial de movimientos.") };
            }

            var bloque = await LeerBloqueMovimientosAsync(
                frameDirecto, fecha, aprobado, referenciaEsValorSolicitado, emisionEndoso);
            emisiones.AddRange(bloque.Emisiones);
            movimientos.Add(bloque.Movimientos);
            bloquesRevisados = 1;
        }
        else
        {
            for (var indice = 0; indice < totalBloques; indice++)
            {
                VerificarTiempo();

                // Volver a la pantalla principal antes de cada título evita depender del DOM
                // anterior y permite abrir #1, #2, #3... de forma determinista.
                await AbrirAsync(CuentaUrl);
                await Task.Delay(250);

                var acceso = await LocalizarAccesoMovimientosAsync(indice);
                if (acceso is null)
                {
                    RegistrarBloqueIncompleto(indice, "No se pudo localizar su acceso a movimientos.");
                    continue;
                }

                try
                {
                    // Click JavaScript como primer intento para evitar el problema de elementos
                    // que se desprenden durante re-renderizados del portal.
                    try
                    {
                        await acceso.Accion.EvaluateAsync("e => e.click()");
                    }
                    catch (PlaywrightException)
                    {
                        // Reabrir y relocalizar el mismo índice antes del fallback normal.
                        await AbrirAsync(CuentaUrl);
                        var accesoReubicado = await LocalizarAccesoMovimientosAsync(indice);
                        if (accesoReubicado is null)
                        {
                            RegistrarBloqueIncompleto(indice, "El acceso desapareció al volver a la pantalla de títulos.");
                            continue;
                        }
                        await accesoReubicado.Accion.ClickAsync(new() { Timeout = 4000 });
                    }

                    var frame = await EsperarFrameMovimientosAsync(12);
                    if (frame is null)
                    {
                        RegistrarBloqueIncompleto(indice, "El acceso no abrió una tabla de movimientos ni su filtro de fechas.");
                        continue;
                    }

                    var encontradas = await LeerBloqueMovimientosAsync(
                        frame, fecha, aprobado, referenciaEsValorSolicitado, emisionEndoso);
                    emisiones.AddRange(encontradas.Emisiones);
                    movimientos.Add(encontradas.Movimientos);
                    bloquesRevisados++;
                }
                catch (Exception ex) when (ex is PlaywrightException or InvalidOperationException)
                {
                    RegistrarBloqueIncompleto(indice, ex.Message);
                }
            }
        }

        var resultado = SriValorConIntereses.ResolverEstadoCuenta(
            emisiones, fecha, aprobado, referenciaEsValorSolicitado);
        var movimientosUnicos = emisiones
            .GroupBy(x => new { x.Codigo, x.Fecha, x.Valor })
            .Count();

        var diagnostico =
            $" Bloques/títulos revisados: {bloquesRevisados} de {(totalBloques == 0 ? 1 : totalBloques)}; " +
            $"filas leídas: {_filasMovimientosLeidas}; emisiones candidatas: {movimientosUnicos}" +
            (bloquesConError > 0 ? $"; bloques no legibles: {bloquesConError}. " + string.Join("; ", erroresBloques) : ".");

        if (bloquesConError > 0)
            return new(null, "La consulta de movimientos quedó incompleta; no se asignó un importe." + diagnostico)
            { BusquedaEndoso = emisionEndoso is null ? null : new(null, "Endoso pendiente: la consulta de movimientos quedó incompleta." + diagnostico) };
        return resultado with
        {
            Mensaje = resultado.Mensaje + diagnostico,
            BusquedaEndoso = emisionEndoso is null ? null : SriEndoso.Relacionar(emisionEndoso, movimientos, beneficiarioEndoso)
        };
    }

    private async Task<BloqueMovimientos> LeerBloqueMovimientosAsync(
        IFrame frame,
        DateTime fecha,
        decimal aprobado,
        bool referenciaEsValorSolicitado,
        EmisionSri? emisionEndoso)
    {
        VerificarTiempo();

        var fechaInicio = SriValorConIntereses.FechaInicioConsulta(fecha);
        // El endoso puede ocurrir mucho después de la emisión. No recortar su historial a 180 días.
        var fechaFin = emisionEndoso is null
            ? SriValorConIntereses.FechaFinConsulta(fecha, DateTime.Today) : DateTime.Today;

        var tieneFiltroFecha = await frame.GetByText("Fecha inicio", new() { Exact = true }).CountAsync() > 0;
        if (tieneFiltroFecha)
        {
            await LlenarFechaAsync(frame, "Fecha inicio", fechaInicio);
            await LlenarFechaAsync(frame, "Fecha fin", fechaFin);

            var buscar = frame.GetByRole(AriaRole.Button, new()
            {
                Name = "Buscar",
                Exact = true
            }).First;

            if (await buscar.CountAsync() == 0)
                buscar = frame.Locator("input[type='submit'][value='Buscar'],button:has-text('Buscar')").First;

            if (await buscar.CountAsync() > 0)
                await ClickCargaAsync(buscar);
            else if (emisionEndoso is not null)
                throw new InvalidOperationException("No se pudo aplicar el período completo para comprobar el endoso.");
        }

        Tabla? tabla = null;
        var limiteTabla = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < limiteTabla)
        {
            tabla = await LocalizarTablaEnFrameAsync(
                frame,
                "FECHA DE MOVIMIENTO",
                "CODIGO DE MOVIMIENTO",
                "NOMBRE DE MOVIMIENTO",
                "MONTO DEL MOVIMIENTO",
                "SALDO FINAL");

            if (tabla is not null)
                break;

            await Task.Delay(150);
        }

        if (tabla is null)
            throw new InvalidOperationException("No se identificaron las columnas de la tabla de movimientos; no se considera una consulta sin emisiones.");
        if (emisionEndoso is not null)
            await CambiarPaginaAsync(tabla, ".ui-paginator-first,.p-paginator-first,[aria-label='First Page'],[aria-label='Primera página']");

        var emisiones = new List<EmisionSri>();
        var movimientos = new List<MovimientoCuentaSri>();
        var inicial = Array.FindIndex(tabla.Cabeceras, h => h.Contains("SALDO INICIAL", StringComparison.Ordinal));
        var tipo = Array.FindIndex(tabla.Cabeceras, h => h.Contains("TIPO DE MOVIMIENTO", StringComparison.Ordinal));
        var accion = Array.FindIndex(tabla.Cabeceras, h => h == "ACCION" || h == "ACCIONES");
        var paginas = new HashSet<string>();

        for (var pagina = 0; pagina < 50; pagina++)
        {
            VerificarTiempo();
            var filas = await FilasAsync(tabla);
            var firma = System.Text.Json.JsonSerializer.Serialize(filas);

            if (!paginas.Add(firma))
                throw new InvalidOperationException("La tabla repitió una página; la consulta de emisiones quedó incompleta.");
            _filasMovimientosLeidas += filas.Length;

            for (var indice = 0; indice < filas.Length; indice++)
            {
                var fila = filas[indice];
                if (fila.Length <= tabla.Columnas.Max())
                {
                    if (emisionEndoso is not null && !Regex.IsMatch(string.Join(" ", fila),
                            "sin registros|no (?:se encontraron|existen|hay) (?:registros|movimientos)|no records", RegexOptions.IgnoreCase))
                        movimientos.Add(new("", null, "", "", null, null, null));
                    continue;
                }
                var nombre = fila[tabla.Columnas[2]];
                var fechaMovimiento = fila[tabla.Columnas[0]];
                var codigo = fila[tabla.Columnas[1]];
                var monto = fila[tabla.Columnas[3]];
                var saldo = fila[tabla.Columnas[4]];
                var leidas = SriValorConIntereses.LeerMovimientos(
                    nombre,
                    fechaMovimiento,
                    codigo,
                    monto,
                    saldo,
                    fecha,
                    aprobado,
                    referenciaEsValorSolicitado);
                emisiones.AddRange(leidas);
                if (emisionEndoso is not null)
                {
                    string Celda(int columna) => columna >= 0 && columna < fila.Length ? fila[columna] : string.Empty;
                    var movimiento = new MovimientoCuentaSri(codigo.Trim(), SriEndoso.FechaHora(fechaMovimiento),
                        nombre, Celda(tipo), SriValorConIntereses.Importe(Celda(inicial)),
                        SriValorConIntereses.Importe(monto), SriValorConIntereses.Importe(saldo));
                    if (SriValorConIntereses.Normalizar(nombre) == "ENDOSO" && accion >= 0
                        && movimiento.Monto == emisionEndoso.Valor && movimiento.SaldoInicial == emisionEndoso.Valor
                        && movimiento.SaldoFinal == 0 && movimiento.FechaHora?.Date >= emisionEndoso.Fecha.Date)
                        movimiento = movimiento with { Beneficiario = await LeerBeneficiarioEndosoAsync(tabla, indice, accion) };
                    movimientos.Add(movimiento);
                }
            }

            if (!await SiguienteAsync(tabla))
                return new(emisiones, movimientos);
        }

        throw new InvalidOperationException("Se alcanzó el límite de páginas del estado de cuenta; consulta incompleta.");
    }

    private static async Task<string?> LeerBeneficiarioEndosoAsync(Tabla tabla, int fila, int columna)
    {
        var celda = tabla.Elemento.Locator(":scope > tbody > tr").Nth(fila).Locator(":scope > td").Nth(columna);
        var accion = await AccionLecturaAsync(celda);
        if (accion is null) return null;
        await accion.ClickAsync(new() { Timeout = 3000 });
        var modal = await EsperarAlertaAsync(tabla.Frame,
            new Regex(@"DATOS\s+DEL\s+NUEVO\s+BENEFICIARIO[\s\S]*IDENTIFICACI[OÓ]N\s*:\s*\d{10}", RegexOptions.IgnoreCase));
        try { return SriEndoso.LeerBeneficiario(await modal.InnerTextAsync()); }
        finally { await CerrarAlertaAsync(modal); }
    }

    private static async Task LlenarFechaAsync(IFrame frame, string etiqueta, DateTime fecha)
    {
        var input = frame.GetByLabel(etiqueta, new() { Exact = true }).First;
        if (await input.CountAsync() == 0)
        {
            input = frame
                .GetByText(etiqueta, new() { Exact = true })
                .First
                .Locator("xpath=following::input[not(@type='hidden')][1]");
        }

        if (await input.CountAsync() == 0)
            throw new InvalidOperationException($"No se encontró el campo {etiqueta} en la consulta de intereses.");

        var valor = await input.GetAttributeAsync("type") == "date"
            ? fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        if (FechaConfirmada(await input.InputValueAsync(), fecha))
            return;

        if (await input.IsEditableAsync())
        {
            try
            {
                await input.FillAsync(valor, new() { Timeout = 2500 });
                await input.DispatchEventAsync("input");
                await input.DispatchEventAsync("change");
                await input.PressAsync("Tab", new() { Timeout = 1500 });
            }
            catch (PlaywrightException) { }

            if (FechaConfirmada(await input.InputValueAsync(), fecha))
                return;
        }

        if (await EstablecerFechaProgramaticamenteAsync(input, fecha, valor))
        {
            await Task.Delay(80);
            if (FechaConfirmada(await input.InputValueAsync(), fecha))
                return;
        }

        await AbrirCalendarioAsync(frame, input);
        if (await SeleccionarFechaCalendarioAsync(frame, input, fecha) &&
            FechaConfirmada(await input.InputValueAsync(), fecha))
            return;

        if (await EstablecerFechaProgramaticamenteAsync(input, fecha, valor))
        {
            await Task.Delay(80);
            if (FechaConfirmada(await input.InputValueAsync(), fecha))
                return;
        }

        throw new InvalidOperationException(
            $"El calendario no confirmó {etiqueta}; se canceló la consulta para evitar leer otro período.");
    }

    private static bool FechaConfirmada(string? valor, DateTime fecha) =>
        SriValorConIntereses.Fecha(valor ?? string.Empty) == fecha.Date;

    private static async Task<bool> EstablecerFechaProgramaticamenteAsync(
        ILocator input,
        DateTime fecha,
        string valor)
    {
        try
        {
            return await input.EvaluateAsync<bool>(@"(e,arg) => {
                const win = e.ownerDocument.defaultView;
                if (!win) return false;
                const target = new win.Date(arg.year, arg.month - 1, arg.day, 12, 0, 0);
                let aplicadoPorWidget = false;
                try {
                    const jq = win.jQuery || win.$;
                    if (jq && jq.fn && typeof jq.fn.datepicker === 'function') {
                        jq(e).datepicker('setDate', target);
                        aplicadoPorWidget = true;
                    }
                } catch (_) { }
                if (!aplicadoPorWidget || !e.value) {
                    try {
                        const descriptor = Object.getOwnPropertyDescriptor(win.HTMLInputElement.prototype, 'value');
                        if (descriptor && descriptor.set) descriptor.set.call(e, arg.value);
                        else e.value = arg.value;
                    } catch (_) { e.value = arg.value; }
                }
                try { e.dispatchEvent(new win.Event('input', { bubbles: true })); } catch (_) { }
                try { e.dispatchEvent(new win.Event('change', { bubbles: true })); } catch (_) { }
                return true;
            }", new
            {
                year = fecha.Year,
                month = fecha.Month,
                day = fecha.Day,
                value = valor
            });
        }
        catch (PlaywrightException)
        {
            return false;
        }
    }

    private static async Task AbrirCalendarioAsync(IFrame frame, ILocator input)
    {
        for (var intento = 0; intento < 3; intento++)
        {
            var visible = frame.Locator(".ui-datepicker:visible").First;
            if (await visible.CountAsync() > 0)
                return;

            try
            {
                var boton = input
                    .Locator("xpath=following-sibling::*[contains(@class,'ui-datepicker-trigger')]")
                    .First;

                if (await boton.CountAsync() > 0)
                    await boton.EvaluateAsync("e => e.click()");
                else
                    await input.EvaluateAsync("e => e.click()");
            }
            catch (PlaywrightException) { }

            var limite = DateTime.UtcNow.AddMilliseconds(1200);
            while (DateTime.UtcNow < limite)
            {
                if (await frame.Locator(".ui-datepicker:visible").CountAsync() > 0)
                    return;
                await Task.Delay(60);
            }
        }

        throw new InvalidOperationException("No se pudo abrir el calendario del SRI para seleccionar la fecha.");
    }

    private static async Task<bool> SeleccionarFechaCalendarioAsync(
        IFrame frame,
        ILocator input,
        DateTime fecha)
    {
        var year = fecha.Year.ToString(CultureInfo.InvariantCulture);
        var month = (fecha.Month - 1).ToString(CultureInfo.InvariantCulture);
        var patronDia = new Regex($"^{fecha.Day}$");

        for (var paso = 0; paso < 36; paso++)
        {
            var calendario = frame.Locator(".ui-datepicker:visible").First;
            if (await calendario.CountAsync() == 0)
                return FechaConfirmada(await input.InputValueAsync(), fecha);

            for (var intento = 0; intento < 4; intento++)
            {
                var dia = frame
                    .Locator(".ui-datepicker:visible")
                    .First
                    .Locator($"td[data-year='{year}'][data-month='{month}'] a")
                    .Filter(new() { HasTextRegex = patronDia })
                    .First;

                if (await dia.CountAsync() == 0)
                    break;

                try
                {
                    await dia.EvaluateAsync("e => e.click()");
                    await Task.Delay(100);
                    if (FechaConfirmada(await input.InputValueAsync(), fecha))
                        return true;
                }
                catch (PlaywrightException)
                {
                    await Task.Delay(60);
                }
            }

            calendario = frame.Locator(".ui-datepicker:visible").First;
            if (await calendario.CountAsync() == 0)
                return FechaConfirmada(await input.InputValueAsync(), fecha);

            var anio = calendario.Locator("select.ui-datepicker-year").First;
            if (await anio.CountAsync() > 0)
            {
                var actual = await anio.InputValueAsync();
                if (actual != year)
                {
                    await CambiarSelectCalendarioAsync(anio, year);
                    await Task.Delay(100);
                    continue;
                }
            }

            calendario = frame.Locator(".ui-datepicker:visible").First;
            if (await calendario.CountAsync() == 0)
                return FechaConfirmada(await input.InputValueAsync(), fecha);

            var mes = calendario.Locator("select.ui-datepicker-month").First;
            if (await mes.CountAsync() > 0)
            {
                var actual = await mes.InputValueAsync();
                if (actual != month)
                {
                    await CambiarSelectCalendarioAsync(mes, month);
                    await Task.Delay(100);
                    continue;
                }
            }

            calendario = frame.Locator(".ui-datepicker:visible").First;
            var referencia = calendario
                .Locator("td[data-year][data-month]:not(.ui-datepicker-other-month)")
                .First;

            if (await referencia.CountAsync() == 0)
                break;

            var yearVisible = await referencia.GetAttributeAsync("data-year");
            var monthVisible = await referencia.GetAttributeAsync("data-month");
            if (!int.TryParse(yearVisible, NumberStyles.Integer, CultureInfo.InvariantCulture, out var y) ||
                !int.TryParse(monthVisible, NumberStyles.Integer, CultureInfo.InvariantCulture, out var m))
                break;

            var visible = new DateTime(y, m + 1, 1);
            var selector = fecha.Date < visible ? ".ui-datepicker-prev" : ".ui-datepicker-next";
            var navegacion = calendario.Locator(selector).First;

            if (await navegacion.CountAsync() == 0 ||
                await navegacion.GetAttributeAsync("aria-disabled") == "true")
                break;

            try
            {
                await navegacion.EvaluateAsync("e => e.click()");
                await Task.Delay(100);
            }
            catch (PlaywrightException)
            {
                await Task.Delay(80);
            }
        }

        return FechaConfirmada(await input.InputValueAsync(), fecha);
    }

    private static async Task CambiarSelectCalendarioAsync(ILocator select, string valor)
    {
        try
        {
            await select.EvaluateAsync(@"(e,value) => {
                e.value = value;
                const win = e.ownerDocument.defaultView;
                e.dispatchEvent(new win.Event('change', { bubbles: true }));
            }", valor);
        }
        catch (PlaywrightException)
        {
            await select.SelectOptionAsync(valor, new() { Timeout = 1500 });
        }
    }

    private async Task ClickCargaAsync(ILocator control)
    {
        VerificarTiempo();
        try
        {
            var response = await _pagina.RunAndWaitForResponseAsync(
                () => control.ClickAsync(new() { Timeout = 4000 }),
                r => r.Request.ResourceType is "xhr" or "fetch" or "document",
                new() { Timeout = 6000 });

            await response.FinishedAsync().WaitAsync(TimeSpan.FromSeconds(6));
        }
        catch (TimeoutException)
        {
            // Algunos componentes del SRI actualizan la tabla localmente. No repetir el clic.
        }
        foreach (var frame in _pagina.Frames)
        {
            await frame.WaitForFunctionAsync(@"() => {
                const jq=window.jQuery;
                const queue=window.PrimeFaces && PrimeFaces.ajax && PrimeFaces.ajax.Queue;
                return (!jq || !jq.active) && (!queue || typeof queue.isEmpty !== 'function' || queue.isEmpty());
            }", null, new() { Timeout = 15000 });
            await frame.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
        }
    }

    private Task<bool> SiguienteAsync(Tabla tabla) => CambiarPaginaAsync(tabla,
        ".ui-paginator-next,.p-paginator-next,[aria-label='Next Page'],[aria-label='Siguiente página'],[title='Siguiente página']");

    private async Task<bool> CambiarPaginaAsync(Tabla tabla, string selector)
    {
        var zona = tabla.Elemento.Locator("xpath=ancestor::*[contains(concat(' ',normalize-space(@class),' '),' ui-datatable ') or contains(concat(' ',normalize-space(@class),' '),' p-datatable ')][1]");
        if (await zona.CountAsync() == 0) zona = tabla.Elemento.Locator("xpath=parent::*");
        var siguiente = zona
            .Locator(selector)
            .First;

        if (await siguiente.CountAsync() == 0)
            return false;

        var deshabilitado = await siguiente.EvaluateAsync<bool>(
            "e => e.disabled || e.getAttribute('aria-disabled') === 'true' || /(?:ui|p)-state-disabled|p-disabled/.test(e.className)");

        if (deshabilitado || !await siguiente.IsVisibleAsync())
            return false;

        var antes = System.Text.Json.JsonSerializer.Serialize(await FilasAsync(tabla));
        await ClickCargaAsync(siguiente);

        var limite = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < limite)
        {
            var despues = System.Text.Json.JsonSerializer.Serialize(await FilasAsync(tabla));
            if (despues != antes)
                return true;
            await Task.Delay(150);
        }

        throw new InvalidOperationException("El paginador no cambió los registros; la búsqueda de emisiones quedó incompleta.");
    }
}
