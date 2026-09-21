using ApiTramites.Services;
using Microsoft.Playwright;

internal static class InteresesChecks
{
    public static async Task RunAsync()
    {
        const string alerta = "Código de movimiento: 47068083 Fecha de movimiento: 2026-09-01 Número de trámite / juicio / solicitud: 1170120260497826 Número de resolución / sentencia / acta de determinación: 117012026RDEV0885176 Valor / saldo emitido: 51,403.52";
        var fecha = new DateTime(2026, 8, 31);
        void Check(bool valido, string caso) { if (!valido) throw new Exception(caso); Console.WriteLine("OK: " + caso); }
        var emision = SriValorConIntereses.LeerAlerta(alerta, "1170120260497826", "117012026RDEV0885176", fecha);
        Check(emision?.Valor == 51403.52m, "Detalle real: total emitido y trámite exacto");
        Check(SriValorConIntereses.LeerAlerta(alerta, "otro", null, fecha) is null, "Rechaza otro trámite");
        Check(SriValorConIntereses.LeerAlerta(alerta, "1170120260497826", "otra", fecha) is null, "Rechaza otra resolución");
        Check(SriValorConIntereses.Importe("51.403,52") == 51403.52m && SriValorConIntereses.Importe("-1,00") is null, "Formato monetario y negativos");
        Check(SriValorConIntereses.Fecha("2026/06/17 22:57:11") == new DateTime(2026, 6, 17), "Fecha ISO con barras del SRI");
        var compensacion = SriResolucionCompensacion.LeerTexto(
            "Resolución de Compensación Nro. DZ9-COZRCMC26-00002992 Número de trámite: 1170120260865393 " +
            "TOTAL DEUDA CONTRIBUYENTE: 74.58 TOTAL VALORES POR DEVOLVER USD1,213.07",
            "1170120260865393");
        Check(compensacion?.ValorDeuda == 74.58m && compensacion.ValorDevolucion == 1213.07m &&
            compensacion.ValorAntesCompensacion == 1287.65m,
            "Resolución de compensación: valor previo, deuda y devolución neta");
        Check(SriResolucionCompensacion.LeerTexto(
            "Resolución de Compensación Número de trámite: 1170120260865393 TOTAL DEUDA CONTRIBUYENTE: 74.58",
            "1170120260865393") is null, "Resolución de compensación incompleta no asigna valor");
        Check(SriValorConIntereses.LeerMovimiento("Endoso", "01/09/2026", "1", "51.403,52", fecha, 51400m) is null, "Ignora endosos");
        Check(SriValorConIntereses.LeerMovimiento("Emisión", "01/07/2026", "1", "51.403,52", fecha, 51400m) is null, "Rechaza fecha ajena");
        Check(SriValorConIntereses.LeerMovimiento("Emisión", "01/09/2026", "1", "251.403,52", fecha, 51000m) is null, "Rechaza importe distante");
        Check(SriValorConIntereses.LeerMovimiento("Emisión", "01/09/2026", "2", "530,00", fecha, 498.15m)?.Valor == 530m,
            "Acepta una variación realista por intereses en importes pequeños");
        Check(SriValorConIntereses.LeerMovimiento("Emisión", "01/09/2026", "3", "497,00", fecha, 498.15m) is null,
            "Rechaza un total inferior al aprobado");
        Check(SriValorConIntereses.LeerMovimientos(
                "Emisión", "03/07/2026", "4", "31.153,45", "31.153,45",
                new DateTime(2026, 6, 18), 31153.55m, true).Single().Valor == 31153.45m,
            "Acepta una variación mínima cuando la referencia disponible es el valor solicitado");
        Check(SriValorConIntereses.Resolver(new[] { emision!, emision! with { Codigo = "2" } }, "BUZON").Emision is null, "No elige entre dos emisiones");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
        foreach (var caso in new[] {
            (Modo: "buzon", Fecha: fecha, Valor: 51403.52m),
            (Modo: "fila", Fecha: fecha, Valor: 51403.52m),
            (Modo: "tarjeta", Fecha: new DateTime(2026, 6, 17), Valor: 31153.45m),
            (Modo: "directo", Fecha: new DateTime(2026, 1, 7), Valor: 76613.34m) })
        {
            var buzon = caso.Modo == "buzon";
            await using var context = await browser.NewContextAsync();
            var cuentas = 0;
            var eliminaciones = 0;
            string[]? fechasConsultadas = null;
            await context.ExposeBindingAsync("fechasConsultadas", (BindingSource source, string[] valores) => { fechasConsultadas = valores; });
            await context.ExposeBindingAsync("eliminado", () => eliminaciones++);
            await context.RouteAsync("**/*", async route =>
            {
                string html;
                if (route.Request.Url.Contains("SriBuzon"))
                {
                    html = "<table><thead><tr><th>Fecha</th><th>Descripción</th><th>Acciones</th></tr></thead><tbody>" +
                        (buzon ? "<tr><td>01/09/2026</td><td>Emisión de nota de crédito desmaterializada</td><td><button title='Eliminar' onclick='eliminado()'>basura</button><button onclick=\"document.getElementById('detalle').style.display='block'\">Documento</button></td></tr>" : "") +
                        "</tbody></table><div role='dialog' id='detalle' style='display:none'>" + alerta + "<button onclick=\"this.parentNode.style.display='none'\">Cerrar</button></div>";
                }
                else
                {
                    cuentas++;
                    html = "<table><tr><td>Ver movimientos</td><td><button onclick=\"document.getElementById('mov').hidden=false\">Lupa</button></td></tr></table>" +
                        "<div id='mov' hidden><label for='inicio'>Fecha inicio</label><input id='inicio'><label for='fin'>Fecha fin</label><input id='fin'><button>Buscar</button>" +
                        "<table><thead><tr><th>Fecha de movimiento</th><th>Código de movimiento</th><th>Nombre de movimiento</th><th>Monto del movimiento</th><th>Saldo final (USD)</th></tr></thead><tbody>" +
                        "<tr><td>01/09/2026 16:26:27</td><td>47068083</td><td>Emisión</td><td>99.999,99</td><td>51.403,52</td></tr>" +
                        "<tr><td>02/09/2026</td><td>47070380</td><td>Endoso</td><td>51.403,52</td><td>0,00</td></tr></tbody></table></div>";
                }
                if (!buzon && !route.Request.Url.Contains("SriBuzon"))
                {
                    html = html.Replace("</tbody></table></div>", "<tr><td>03/07/2026 16:13:33</td><td>46957910</td><td>Emisión</td><td>31.153,45</td><td>31.153,45</td></tr><tr><td>26/01/2026 13:59:31</td><td>46491535</td><td>Emisión</td><td>76.613,34</td><td>76.613,34</td></tr></tbody></table></div>");
                    if (caso.Modo == "tarjeta")
                        html = html[html.IndexOf("<div id='mov'")..] + "<div><h3>Nota de crédito desmaterializada (Saldos)</h3><div><span>Ver movimientos</span><span><a href='#' onclick=\"document.getElementById('mov').hidden=false;return false\"><i class='fa-search'>Lupa</i></a></span></div></div>";
                    if (caso.Modo == "directo") html = html[html.IndexOf("<div id='mov'")..].Replace("id='mov' hidden", "id='mov'");
                }
                if (caso.Modo is "tarjeta" or "directo")
                {
                    html = html.Replace("<input id='inicio'>", "<input id='inicio' readonly value='26/01/2026'><button class='ui-datepicker-trigger' onclick=\"abrir('inicio')\">Calendario</button>")
                        .Replace("<input id='fin'>", "<input id='fin' readonly value='02/09/2026'><button class='ui-datepicker-trigger' onclick=\"abrir('fin')\">Calendario</button>")
                        .Replace("<button>Buscar</button>", "<button onclick=\"fechasConsultadas([document.getElementById('inicio').value,document.getElementById('fin').value,String(document.getElementById('inicio').readOnly)])\">Buscar</button>");
                    html += """
                        <div class='ui-datepicker' style='display:none'></div>
                        <script>
                        let campo,year=2026,month=8;
                        function abrir(id){campo=document.getElementById(id);render();}
                        function setYear(value){year=value;render();}
                        function setMonth(value){month=value;render();}
                        function render(){
                          const cal=document.querySelector('.ui-datepicker');cal.style.display='block';
                          cal.innerHTML='<select class="ui-datepicker-year" onchange="setYear(+this.value)">'+[2025,2026].map(y=>`<option value="${y}" ${y===year?'selected':''}>${y}</option>`).join('')+'</select>'+
                            '<select class="ui-datepicker-month" onchange="setMonth(+this.value)">'+Array.from({length:12},(_,m)=>`<option value="${m}" ${m===month?'selected':''}>${m+1}</option>`).join('')+'</select><table><tbody><tr>'+Array.from({length:new Date(year,month+1,0).getDate()},(_,i)=>`<td data-year="${year}" data-month="${month}"><a href="#" onclick="elegir(${i+1});return false">${i+1}</a></td>`).join('')+'</tr></tbody></table>';
                        }
                        function elegir(day){campo.value=String(day).padStart(2,'0')+'/'+String(month+1).padStart(2,'0')+'/'+year;document.querySelector('.ui-datepicker').style.display='none';}
                        </script>
                        """;
                }
                await route.FulfillAsync(new() { ContentType = "text/html; charset=utf-8", Body = html });
            });
            var resultado = await new SriInteresesService(context).BuscarAsync("1170120260497826", "117012026RDEV0885176", caso.Fecha, caso.Valor);
            Check(resultado.Emision?.Valor == caso.Valor, "Navegación " + caso.Modo + ": " + resultado.Mensaje);
            if (caso.Modo is "tarjeta" or "directo")
            {
                var inicioEsperado = SriValorConIntereses.FechaInicioConsulta(caso.Fecha).ToString("dd/MM/yyyy");
                var finEsperado = SriValorConIntereses.FechaFinConsulta(caso.Fecha, DateTime.Today).ToString("dd/MM/yyyy");
                Check(fechasConsultadas is not null && fechasConsultadas[0] == inicioEsperado &&
                    fechasConsultadas[1] == finEsperado && fechasConsultadas[2] == "true",
                    "Calendario readonly: seleccionó ventana de emisión y mantuvo la restricción");
            }
            Check(eliminaciones == 0, "Nunca pulsa eliminar");
            Check(buzon ? cuentas == 0 : cuentas >= 1, "Prioridad del buzón sin consultas redundantes");
            Check(context.Pages.Count == 0, "Cierra la pestaña de consulta");
        }
    }
}
