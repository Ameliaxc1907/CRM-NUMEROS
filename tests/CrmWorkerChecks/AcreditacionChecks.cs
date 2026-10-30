using ApiTramites.Services;
using Microsoft.Playwright;
using System.Reflection;

internal static class AcreditacionChecks
{
    public static async Task RunAsync()
    {
        const string tramite = "1170120251098382", resolucion = "117012025RDEV1002801";
        const string detalle = "Información Crédito\nEstado Acreditación\tAcreditada\nFecha Acreditación\t26/02/2026\nMonto Acreditación\t$515.23";
        var referencia = new DateTime(2025, 11, 19);
        var hoy = new DateTime(2026, 10, 29);
        var checks = 0;
        void Check(bool ok, string caso) { if (!ok) throw new Exception(caso); checks++; Console.WriteLine("OK: " + caso); }
        ResultadoAcreditacionSri Leer(string texto) => SriAcreditacion.Leer(tramite, resolucion, texto, referencia, hoy);
        var real = Leer(detalle).Acreditacion;
        Check(real?.Fecha == new DateTime(2026, 2, 26) && real.Monto == 515.23m, "Galarza: fecha y monto oficiales comprobados");
        var glasfeld = SriAcreditacion.Leer("1040120250041751", "104012025RDEV0045132",
            detalle.Replace("26/02/2026", "18/03/2026").Replace("515.23", "159.09"), referencia, hoy);
        Check(glasfeld.Acreditacion?.Fecha == new DateTime(2026, 3, 18), "Glasfeld: obtiene la fecha bancaria confirmada del SRI");
        foreach (var estado in new[] { "Pendiente", "Reversada", "No acreditada", "Acreditada parcialmente", "Enviada" })
            Check(Leer(detalle.Replace("\tAcreditada", "\t" + estado)).Acreditacion is null, "No confirma estado " + estado);
        foreach (var fecha in new[] { "31/02/2026", "30/10/2026", "18/11/2025", "", "26/02/2026 00:00" })
            Check(Leer(detalle.Replace("26/02/2026", fecha)).Acreditacion is null, "Rechaza fecha inválida, futura o ajena: " + fecha);
        foreach (var monto in new[] { "$0.00", "-$515.23", "no disponible" })
            Check(Leer(detalle.Replace("$515.23", monto)).Acreditacion is null, "Rechaza monto " + monto);
        Check(Leer(detalle + "\nFecha Acreditación\t27/02/2026").Acreditacion is null, "Rechaza detalle con dos fechas");
        Check(Leer("Fecha de emisión 26/02/2026\nEndoso 27/02/2026").Acreditacion is null, "Banco: exige el detalle de acreditación de la lupa");
        Check(SriAcreditacion.Leer(tramite, "", detalle, referencia, hoy).Acreditacion is null, "Exige resolución identificada");

        var emision = new EmisionSri("47133508", new DateTime(2026, 10, 4), 433.49m, "BUZON", "NOTA DE CREDITO");
        var nota = SriAcreditacion.DesdeEmision(tramite, resolucion, emision, hoy);
        Check(nota.Acreditacion?.Fecha == new DateTime(2026, 10, 4), "Nota de crédito: acredita en la emisión, aunque el endoso sea el 19/10");
        foreach (var fuente in new[] { "RESOLUCION_DEVOLUCION", "RESOLUCION_COMPENSACION", "ESTADO_CUENTA_SALDO", "ESTADO_CUENTA_MONTO", "ENDOSO" })
            Check(SriAcreditacion.DesdeEmision(tramite, resolucion, emision with { Fuente = fuente }, hoy).Acreditacion is null,
                "No usa resolución, endoso o una emisión aproximada: " + fuente);
        foreach (var invalida in new[] { emision with { FormaPago = "BANCO" }, emision with { Fecha = hoy.AddDays(1) },
            emision with { Codigo = "" }, emision with { Valor = 0 } })
            Check(SriAcreditacion.DesdeEmision(tramite, resolucion, invalida, hoy).Acreditacion is null, "Rechaza emisión sin datos confirmados: " + invalida);
        Check(SriAcreditacion.DesdeEmision(tramite, resolucion, null, hoy).Acreditacion is null, "La ausencia de emisión deja la fecha pendiente");
        Check(SriAcreditacion.DesdeEmision(tramite, "", emision, hoy).Acreditacion is null, "La emisión requiere una resolución identificada");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
        foreach (var caso in new[] { "exacto", "otra-resolucion", "duplicado", "pendiente", "obsoleto" })
        {
            await using var context = await browser.NewContextAsync();
            var consultas = 0;
            var fila = $"<tr><td>{tramite}</td><td>23/09/2025</td><td>23/12/2025</td><td>NOTIFICADO</td><td>{resolucion}</td><td>19/11/2025</td><td>DEVOLUCION</td><td></td><td><button id='acreditar' title='Visualizar Acreditación' onclick='abrir()'>Lupa</button></td></tr>";
            if (caso == "duplicado") fila += fila;
            var html = "<table id='frmPrincipal:tblTramites'><thead><tr><th>Número Trámite</th><th>Fecha Ingreso</th><th>Fecha Máxima Resolución</th><th>Estado Trámite</th><th>Número Contestación</th><th>Fecha Notificación</th><th>Trámite</th><th>Contestación</th><th>Información de Acreditación</th></tr></thead><tbody>" + fila + "</tbody></table>" +
                "<div role='dialog' id='credito' style='display:" + (caso == "obsoleto" ? "block" : "none") + "'><a class='ui-dialog-titlebar-close' onclick=\"document.getElementById('credito').style.display='none'\">Cerrar</a><div id='frmPrincipal:sadDetalle'>" + (caso == "obsoleto" ? "Estado Acreditación Acreditada Fecha Acreditación 25/02/2026 Monto Acreditación $515.23" : "") + "</div></div>" +
                "<script>async function abrir(){let r=await fetch(location.href,{method:'POST',body:'javax.faces.source=acreditar'});let xml=new DOMParser().parseFromString(await r.text(),'text/xml');document.getElementById('frmPrincipal:sadDetalle').innerHTML=xml.querySelector('update').textContent;document.getElementById('credito').style.display='block';}</script>";
            await context.RouteAsync("**/*", async route =>
            {
                if (route.Request.Method == "POST")
                {
                    consultas++;
                    await Task.Delay(100);
                    await route.FulfillAsync(new() { ContentType = "text/xml; charset=utf-8", Body = "<partial-response><changes><update id='frmPrincipal:sadDetalle'><![CDATA[<table><tr><td>Estado Acreditación</td><td>" + (caso == "pendiente" ? "Pendiente" : "Acreditada") + "</td></tr><tr><td>Fecha Acreditación</td><td>26/02/2026</td></tr><tr><td>Monto Acreditación</td><td>$515.23</td></tr></table>]]></update></changes></partial-response>" });
                }
                else await route.FulfillAsync(new() { ContentType = "text/html; charset=utf-8", Body = html });
            });
            var page = await context.NewPageAsync();
            await page.GotoAsync("https://srienlinea.sri.gob.ec/seguimiento-tramites-internet/pages/consultaTramitesGeneral.jsf");
            await using var servicio = (SriHistorialTramitesService)Activator.CreateInstance(
                typeof(SriHistorialTramitesService), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { context, "perfil-no-utilizado", 15 }, null)!;
            var resultado = await servicio.BuscarAcreditacionBancariaAsync(tramite,
                caso == "otra-resolucion" ? "OTRA-RESOLUCION" : resolucion, referencia, "", "");
            Check((resultado.Acreditacion is not null) == (caso is "exacto" or "obsoleto"), "Navegación " + caso + ": " + resultado.Mensaje);
            Check(resultado.Acreditacion is null || resultado.Acreditacion.Fecha == new DateTime(2026, 2, 26), "Usa la respuesta actual del SRI: " + caso);
            Check(consultas == (caso is "exacto" or "pendiente" or "obsoleto" ? 1 : 0), "Solo abre la lupa de una relación exacta: " + caso);
            Check(await page.Locator("#credito").IsVisibleAsync() == false, "Cierra el detalle: " + caso);
        }
        Console.WriteLine($"Acreditación SRI: {checks} comprobaciones correctas; sin SQL ni acceso al SRI real.");
    }
}
