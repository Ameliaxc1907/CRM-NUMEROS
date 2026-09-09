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
    private sealed record Tabla(IFrame Frame, ILocator Elemento, int[] Columnas);

    public SriInteresesService(IBrowserContext contexto) => _contexto = contexto;

    public async Task<ResultadoValorConIntereses> BuscarAsync(string tramite, string? resolucion,
        DateTime? fechaContestacion, decimal? valorAprobado)
    {
        _reloj.Restart();
        _pagina = await _contexto.NewPageAsync();
        _pagina.SetDefaultTimeout(3000);
        try
        {
            ResultadoValorConIntereses? buzon = null;
            try { buzon = await BuscarBuzonAsync(tramite, resolucion, fechaContestacion); }
            catch (PlaywrightException) { }
            catch (TimeoutException) { }
            if (buzon?.Emision is not null) return buzon;
            // Una relación ambigua no se convierte en cierta por aproximar el importe en otra pantalla.
            if (buzon?.Mensaje.StartsWith("Hay varias", StringComparison.Ordinal) == true) return buzon;
            if (!fechaContestacion.HasValue || !valorAprobado.HasValue || valorAprobado.Value <= 0)
                return new(null, "No se encontró la emisión en el buzón. Falta fecha de contestación o valor aprobado para contrastar el estado de cuenta.");
            return await BuscarCuentaAsync(fechaContestacion.Value, valorAprobado.Value);
        }
        catch (Exception ex)
        {
            return new(null, "Consulta de aprobado más intereses pendiente: " + ex.Message);
        }
        finally
        {
            try { if (!_pagina.IsClosed) await _pagina.CloseAsync(); }
            catch (PlaywrightException) { }
        }
    }

    private async Task AbrirAsync(string url)
    {
        VerificarTiempo();
        await _pagina.GotoAsync(url, new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 12000 });
        await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(_pagina);
        if (_pagina.Url.Contains("/auth/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La sesión SRI expiró durante la consulta de intereses; no se reenviaron credenciales.");
        await SriHistorialTramitesService.CerrarModalesOEncuestasAsync(_pagina);
    }

    private void VerificarTiempo()
    {
        if (_reloj.Elapsed > TimeSpan.FromSeconds(75)) throw new TimeoutException("Se agotó el tiempo de consulta de intereses; se conserva el importe anterior.");
    }

    private async Task<Tabla?> BuscarTablaAsync(params string[] nombres)
    {
        var limite = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < limite)
        {
            VerificarTiempo();
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(_pagina);
            var encontrada = await LocalizarTablaAsync(nombres);
            if (encontrada is not null) return encontrada;
            await Task.Delay(200);
        }
        return null;
    }

    private async Task<Tabla?> LocalizarTablaAsync(params string[] nombres)
    {
        foreach (var frame in _pagina.Frames)
        {
            var tablas = frame.Locator("table:visible");
            for (var i = 0; i < await tablas.CountAsync(); i++)
            {
                var tabla = tablas.Nth(i);
                var headers = (await tabla.Locator(":scope > thead > tr > th, :scope > thead > tr > td").AllInnerTextsAsync())
                    .Select(SriValorConIntereses.Normalizar).ToArray();
                var indices = nombres.Select(n => Array.FindIndex(headers, h => h.Contains(n, StringComparison.Ordinal))).ToArray();
                if (indices.All(c => c >= 0)) return new(frame, tabla, indices);
            }
        }
        return null;
    }

    private static async Task<ILocator?> LocalizarVerMovimientosAsync(IFrame frame)
    {
        var etiquetas = frame.GetByText(new Regex(@"^\s*Ver\s+movimientos\s*:?\s*$", RegexOptions.IgnoreCase));
        for (var i = 0; i < await etiquetas.CountAsync(); i++)
        {
            var zona = etiquetas.Nth(i);
            if (!await zona.IsVisibleAsync()) continue;
            // El resumen del SRI puede ser una tarjeta div, no una fila de tabla.
            for (var nivel = 0; nivel < 5; nivel++)
            {
                var acciones = zona.Locator("a:visible,button:visible,input[type='image']:visible,[role='button']:visible,[onclick]:visible");
                if (await acciones.CountAsync() == 1) return acciones.First;
                var lupa = zona.Locator("a:visible,button:visible,[onclick]:visible").Filter(new()
                {
                    Has = frame.Locator(".fa-search,.ui-icon-search,.pi-search,img[alt*='movimiento' i],img[alt*='lupa' i]")
                });
                if (await lupa.CountAsync() == 1) return lupa.First;
                zona = zona.Locator("xpath=parent::*[not(self::body) and not(self::html) and not(self::form)]");
                if (await zona.CountAsync() == 0) break;
            }
        }
        return null;
    }

    private static Task<string[][]> FilasAsync(Tabla tabla) => tabla.Elemento.Locator(":scope > tbody > tr")
        .EvaluateAllAsync<string[][]>("rows => rows.map(r => Array.from(r.querySelectorAll(':scope > td')).map(c => c.innerText.trim()))");

    private async Task<ResultadoValorConIntereses?> BuscarBuzonAsync(string tramite, string? resolucion, DateTime? fecha)
    {
        await AbrirAsync(BuzonUrl);
        var tabla = await BuscarTablaAsync("FECHA", "DESCRIPCION", "ACCIONES");
        if (tabla is null) return null;
        var encontrados = new List<EmisionSri>();
        var paginas = new HashSet<string>();
        for (var pagina = 0; pagina < 30; pagina++)
        {
            VerificarTiempo();
            var filas = await FilasAsync(tabla);
            if (!paginas.Add(System.Text.Json.JsonSerializer.Serialize(filas))) throw new InvalidOperationException("La paginación del buzón no avanzó.");
            for (var i = 0; i < filas.Length; i++)
            {
                if (filas[i].Length <= tabla.Columnas.Max()) continue;
                if (SriValorConIntereses.Normalizar(filas[i][tabla.Columnas[1]]) != "EMISION DE NOTA DE CREDITO DESMATERIALIZADA") continue;
                var fechaAlerta = SriValorConIntereses.Fecha(filas[i][tabla.Columnas[0]]);
                if (fecha.HasValue && fechaAlerta.HasValue && fechaAlerta.Value < fecha.Value.Date) continue;
                var celda = tabla.Elemento.Locator(":scope > tbody > tr").Nth(i).Locator(":scope > td").Nth(tabla.Columnas[2]);
                var accion = await AccionLecturaAsync(celda);
                if (accion is null) throw new InvalidOperationException("No se identificó la acción para leer una alerta de emisión.");
                await accion.ClickAsync(new() { Timeout = 3000 });
                var modal = tabla.Frame.Locator("[role='dialog']:visible,.ui-dialog:visible,.p-dialog:visible,.modal:visible").First;
                await modal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 4000 });
                var texto = await modal.InnerTextAsync();
                var emision = SriValorConIntereses.LeerAlerta(texto, tramite, resolucion, fecha);
                if (emision is not null) encontrados.Add(emision);
                await CerrarAlertaAsync(modal);
            }
            if (!await SiguienteAsync(tabla)) return SriValorConIntereses.Resolver(encontrados, "BUZON");
        }
        throw new InvalidOperationException("Buzón incompleto: se alcanzó el límite de páginas sin confirmar la coincidencia.");
    }

    private static async Task<ILocator?> AccionLecturaAsync(ILocator celda)
    {
        var acciones = celda.Locator("a,button,input[type='image'],[role='button']");
        for (var i = 0; i < await acciones.CountAsync(); i++)
        {
            var accion = acciones.Nth(i);
            var descriptor = await accion.EvaluateAsync<string>("e => [e.innerText,e.title,e.getAttribute('aria-label'),e.className,...Array.from(e.querySelectorAll('*')).map(x => x.className)].join(' ')");
            if (Regex.IsMatch(descriptor, "eliminar|borrar|delete|trash|remove", RegexOptions.IgnoreCase)) continue;
            if (await accion.IsVisibleAsync()) return accion;
        }
        return null;
    }

    private static async Task CerrarAlertaAsync(ILocator modal)
    {
        var cerrar = modal.GetByRole(AriaRole.Button, new() { Name = "Cerrar", Exact = true }).First;
        if (await cerrar.CountAsync() == 0)
            cerrar = modal.Locator(".ui-dialog-titlebar-close,.p-dialog-header-close,[aria-label='Cerrar'],[aria-label='Close'],.close").First;
        if (await cerrar.CountAsync() == 0) throw new InvalidOperationException("No se identificó el cierre de la alerta.");
        await cerrar.ClickAsync(new() { Timeout = 2000 });
        await modal.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 3000 });
    }

    private async Task<ResultadoValorConIntereses> BuscarCuentaAsync(DateTime fecha, decimal aprobado)
    {
        await AbrirAsync(CuentaUrl);
        IFrame? frameDatos = null;
        Tabla? tabla = null;
        var abrioMovimientos = false;
        var limite = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < limite && frameDatos is null)
        {
            VerificarTiempo();
            await SriCambioClaveService.DetenerSiCredencialesRechazadasAsync(_pagina);
            tabla = await LocalizarTablaAsync("FECHA DE MOVIMIENTO", "CODIGO DE MOVIMIENTO", "NOMBRE DE MOVIMIENTO", "SALDO FINAL");
            if (tabla is not null) { frameDatos = tabla.Frame; break; }
            foreach (var frame in _pagina.Frames)
            {
                if (await frame.GetByText("Fecha inicio", new() { Exact = true }).First.IsVisibleAsync())
                {
                    frameDatos = frame;
                    break;
                }
                if (abrioMovimientos) continue;
                var ver = await LocalizarVerMovimientosAsync(frame);
                if (ver is null) continue;
                await ver.ClickAsync(new() { Timeout = 3000 });
                abrioMovimientos = true;
                break;
            }
            if (frameDatos is null) await Task.Delay(200);
        }
        if (frameDatos is null) return new(null, abrioMovimientos
            ? "Se abrió Ver movimientos, pero el formulario no terminó de cargar."
            : "No se encontró la tarjeta de títulos valor ni la tabla de movimientos en el estado de cuenta.");
        await LlenarFechaAsync(frameDatos, "Fecha inicio", fecha);
        await LlenarFechaAsync(frameDatos, "Fecha fin", fecha.AddDays(30) < DateTime.Today ? fecha.AddDays(30) : DateTime.Today);
        var buscar = frameDatos.GetByRole(AriaRole.Button, new() { Name = "Buscar", Exact = true }).First;
        if (await buscar.CountAsync() == 0) buscar = frameDatos.Locator("input[type='submit'][value='Buscar']").First;
        await ClickCargaAsync(buscar);
        tabla = await BuscarTablaAsync("FECHA DE MOVIMIENTO", "CODIGO DE MOVIMIENTO", "NOMBRE DE MOVIMIENTO", "SALDO FINAL");
        if (tabla is null) return new(null, "El estado de cuenta no mostró una tabla de movimientos para las fechas consultadas.");
        var emisiones = new List<EmisionSri>();
        var paginas = new HashSet<string>();
        for (var pagina = 0; pagina < 30; pagina++)
        {
            VerificarTiempo();
            var filas = await FilasAsync(tabla);
            if (!paginas.Add(System.Text.Json.JsonSerializer.Serialize(filas))) throw new InvalidOperationException("La paginación del estado de cuenta no avanzó.");
            foreach (var fila in filas.Where(f => f.Length > tabla.Columnas.Max()))
            {
                var emision = SriValorConIntereses.LeerMovimiento(fila[tabla.Columnas[2]], fila[tabla.Columnas[0]],
                    fila[tabla.Columnas[1]], fila[tabla.Columnas[3]], fecha, aprobado);
                if (emision is not null) emisiones.Add(emision);
            }
            if (!await SiguienteAsync(tabla)) return SriValorConIntereses.Resolver(emisiones, "ESTADO_CUENTA");
        }
        return new(null, "Consulta de movimientos incompleta; no se guardó un importe aproximado.");
    }

    private static async Task LlenarFechaAsync(IFrame frame, string etiqueta, DateTime fecha)
    {
        var input = frame.GetByLabel(etiqueta, new() { Exact = true }).First;
        if (await input.CountAsync() == 0)
            input = frame.GetByText(etiqueta, new() { Exact = true }).First
                .Locator("xpath=following::input[not(@type='hidden')][1]");
        if (await input.CountAsync() == 0)
            throw new InvalidOperationException($"No se encontró el campo {etiqueta} en la consulta de intereses.");

        var valor = await input.GetAttributeAsync("type") == "date"
            ? fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        if (FechaConfirmada(await input.InputValueAsync(), fecha)) return;

        // Primera opción: campo realmente editable. Es la ruta más simple y no abre el calendario.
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
            if (FechaConfirmada(await input.InputValueAsync(), fecha)) return;
        }

        // Segunda opción: usar directamente la API de jQuery UI DatePicker. El SRI vuelve a
        // renderizar las celdas del calendario; setDate evita depender de esos nodos efímeros.
        if (await EstablecerFechaProgramaticamenteAsync(input, fecha, valor))
        {
            await Task.Delay(80);
            if (FechaConfirmada(await input.InputValueAsync(), fecha)) return;
        }

        // Último recurso: abrir el calendario y navegarlo. Cada iteración vuelve a localizar
        // todos los elementos y el clic del día se ejecuta dentro del DOM actual de forma atómica.
        await AbrirCalendarioAsync(frame, input);
        if (await SeleccionarFechaCalendarioAsync(frame, input, fecha))
        {
            if (FechaConfirmada(await input.InputValueAsync(), fecha)) return;
        }

        // Un último set programático ayuda cuando el calendario se cerró/recreó durante el clic.
        if (await EstablecerFechaProgramaticamenteAsync(input, fecha, valor))
        {
            await Task.Delay(80);
            if (FechaConfirmada(await input.InputValueAsync(), fecha)) return;
        }

        throw new InvalidOperationException($"El calendario no confirmó {etiqueta}; se canceló la consulta para evitar leer otro período.");
    }

    private static bool FechaConfirmada(string? valor, DateTime fecha) =>
        SriValorConIntereses.Fecha(valor ?? string.Empty) == fecha.Date;

    private static async Task<bool> EstablecerFechaProgramaticamenteAsync(ILocator input, DateTime fecha, string valor)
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

                // Si no hay widget jQuery UI (o no actualizó el input), preservar readonly y
                // escribir mediante el setter nativo. El servidor recibe este mismo input.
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
            }", new { year = fecha.Year, month = fecha.Month, day = fecha.Day, value = valor });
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
            if (await visible.CountAsync() > 0) return;

            try
            {
                var boton = input.Locator("xpath=following-sibling::*[contains(@class,'ui-datepicker-trigger')]").First;
                if (await boton.CountAsync() > 0)
                    await boton.EvaluateAsync("e => e.click()");
                else
                    await input.EvaluateAsync("e => e.click()");
            }
            catch (PlaywrightException) { }

            var limite = DateTime.UtcNow.AddMilliseconds(1200);
            while (DateTime.UtcNow < limite)
            {
                if (await frame.Locator(".ui-datepicker:visible").CountAsync() > 0) return;
                await Task.Delay(60);
            }
        }

        throw new InvalidOperationException("No se pudo abrir el calendario del SRI para seleccionar la fecha.");
    }

    private static async Task<bool> SeleccionarFechaCalendarioAsync(IFrame frame, ILocator input, DateTime fecha)
    {
        var year = fecha.Year.ToString(CultureInfo.InvariantCulture);
        var month = (fecha.Month - 1).ToString(CultureInfo.InvariantCulture);
        var patronDia = new Regex($"^{fecha.Day}$");

        for (var paso = 0; paso < 36; paso++)
        {
            var calendario = frame.Locator(".ui-datepicker:visible").First;
            if (await calendario.CountAsync() == 0) return FechaConfirmada(await input.InputValueAsync(), fecha);

            // Re-localizar el día en cada intento. Evaluate(click) no espera estabilidad del nodo,
            // por lo que evita el error "element was detached from the DOM" del DatePicker del SRI.
            for (var intento = 0; intento < 4; intento++)
            {
                var dia = frame.Locator(".ui-datepicker:visible").First
                    .Locator($"td[data-year='{year}'][data-month='{month}'] a")
                    .Filter(new() { HasTextRegex = patronDia }).First;
                if (await dia.CountAsync() == 0) break;
                try
                {
                    await dia.EvaluateAsync("e => e.click()");
                    await Task.Delay(100);
                    if (FechaConfirmada(await input.InputValueAsync(), fecha)) return true;
                }
                catch (PlaywrightException)
                {
                    await Task.Delay(60);
                }
            }

            calendario = frame.Locator(".ui-datepicker:visible").First;
            if (await calendario.CountAsync() == 0) return FechaConfirmada(await input.InputValueAsync(), fecha);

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
            if (await calendario.CountAsync() == 0) return FechaConfirmada(await input.InputValueAsync(), fecha);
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
            var referencia = calendario.Locator("td[data-year][data-month]:not(.ui-datepicker-other-month)").First;
            if (await referencia.CountAsync() == 0) break;
            var yearVisible = await referencia.GetAttributeAsync("data-year");
            var monthVisible = await referencia.GetAttributeAsync("data-month");
            if (!int.TryParse(yearVisible, NumberStyles.Integer, CultureInfo.InvariantCulture, out var y) ||
                !int.TryParse(monthVisible, NumberStyles.Integer, CultureInfo.InvariantCulture, out var m))
                break;

            var visible = new DateTime(y, m + 1, 1);
            var selector = fecha.Date < visible ? ".ui-datepicker-prev" : ".ui-datepicker-next";
            var navegacion = calendario.Locator(selector).First;
            if (await navegacion.CountAsync() == 0 || await navegacion.GetAttributeAsync("aria-disabled") == "true") break;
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
            // Fallback estándar; el locator se vuelve a construir en la siguiente iteración.
            await select.SelectOptionAsync(valor, new() { Timeout = 1500 });
        }
    }

    private async Task ClickCargaAsync(ILocator control)
    {
        VerificarTiempo();
        try
        {
            var response = await _pagina.RunAndWaitForResponseAsync(() => control.ClickAsync(new() { Timeout = 3000 }),
                r => r.Request.ResourceType is "xhr" or "fetch" or "document", new() { Timeout = 5000 });
            await response.FinishedAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (TimeoutException) { /* La paginación también puede ser local. No repetir el clic. */ }
    }

    private async Task<bool> SiguienteAsync(Tabla tabla)
    {
        var zona = tabla.Elemento.Locator("xpath=parent::*");
        var siguiente = zona.Locator(".ui-paginator-next,.p-paginator-next,[aria-label='Next Page'],[aria-label='Siguiente página'],[title='Siguiente página']").First;
        if (await siguiente.CountAsync() == 0) return false;
        var deshabilitado = await siguiente.EvaluateAsync<bool>("e => e.disabled || e.getAttribute('aria-disabled') === 'true' || /(?:ui|p)-state-disabled|p-disabled/.test(e.className)");
        if (deshabilitado || !await siguiente.IsVisibleAsync()) return false;
        var antes = System.Text.Json.JsonSerializer.Serialize(await FilasAsync(tabla));
        await ClickCargaAsync(siguiente);
        var limite = DateTime.UtcNow.AddSeconds(4);
        while (DateTime.UtcNow < limite)
        {
            if (System.Text.Json.JsonSerializer.Serialize(await FilasAsync(tabla)) != antes) return true;
            await Task.Delay(150);
        }
        throw new InvalidOperationException("El paginador no cambió los registros; no se confirmó la búsqueda completa.");
    }
}