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
        if (await input.CountAsync() == 0) input = frame.GetByText(etiqueta, new() { Exact = true }).First.Locator("xpath=following::input[not(@type='hidden')][1]");
        var valor = await input.GetAttributeAsync("type") == "date" ? fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        if (await input.InputValueAsync() == valor) return;
        if (await input.IsEditableAsync())
        {
            await input.FillAsync(valor, new() { Timeout = 3000 });
            await input.PressAsync("Tab");
        }
        else
        {
            var boton = input.Locator("xpath=following-sibling::*[contains(@class,'ui-datepicker-trigger')]").First;
            if (await boton.CountAsync() > 0) await boton.ClickAsync();
            else await input.ClickAsync();
            var calendario = frame.Locator(".ui-datepicker:visible").First;
            await calendario.WaitForAsync(new() { Timeout = 3000 });
            var elegido = false;
            for (var paso = 0; paso < 36; paso++)
            {
                var dia = calendario.Locator($"td[data-year='{fecha.Year}'][data-month='{fecha.Month - 1}'] a")
                    .Filter(new() { HasTextRegex = new Regex($"^{fecha.Day}$") });
                if (await dia.CountAsync() > 0)
                {
                    await dia.First.ClickAsync();
                    elegido = true;
                    break;
                }
                var anio = calendario.Locator("select.ui-datepicker-year");
                var mes = calendario.Locator("select.ui-datepicker-month");
                if (await anio.CountAsync() > 0 && await anio.InputValueAsync() != fecha.Year.ToString(CultureInfo.InvariantCulture))
                {
                    await anio.SelectOptionAsync(fecha.Year.ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                if (await mes.CountAsync() > 0 && await mes.InputValueAsync() != (fecha.Month - 1).ToString(CultureInfo.InvariantCulture))
                {
                    await mes.SelectOptionAsync((fecha.Month - 1).ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                var referencia = calendario.Locator("td[data-year][data-month]:not(.ui-datepicker-other-month)").First;
                var visible = new DateTime(int.Parse((await referencia.GetAttributeAsync("data-year"))!, CultureInfo.InvariantCulture),
                    int.Parse((await referencia.GetAttributeAsync("data-month"))!, CultureInfo.InvariantCulture) + 1, 1);
                var navegacion = calendario.Locator(fecha < visible ? ".ui-datepicker-prev" : ".ui-datepicker-next");
                if (await navegacion.CountAsync() == 0 || await navegacion.GetAttributeAsync("aria-disabled") == "true") break;
                await navegacion.ClickAsync(new() { Timeout = 2000 });
            }
            if (!elegido) throw new InvalidOperationException($"No se pudo seleccionar {etiqueta} en el calendario del SRI.");
        }
        if (SriValorConIntereses.Fecha(await input.InputValueAsync()) != fecha.Date)
            throw new InvalidOperationException($"El calendario no confirmó {etiqueta}; se canceló la consulta para evitar leer otro período.");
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
