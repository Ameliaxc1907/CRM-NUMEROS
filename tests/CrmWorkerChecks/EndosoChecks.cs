using ApiTramites.Services;
using Microsoft.Playwright;
using System.Text.Json;

internal static class EndosoChecks
{
    public static async Task RunAsync()
    {
        const string beneficiario = "1793225825001";
        var fecha = new DateTime(2026, 10, 4);
        var emision = new EmisionSri("47133131", fecha, 1283.72m, "BUZON", "NOTA DE CREDITO");
        var origen = new MovimientoCuentaSri(emision.Codigo, fecha.AddHours(22).AddMinutes(32).AddSeconds(49),
            "Emisión", "Crédito", 0m, 1283.72m, 1283.72m);
        var destino = new MovimientoCuentaSri("47139573", new DateTime(2026, 10, 7, 11, 27, 21),
            "Endoso", "Débito", 1283.72m, 1283.72m, 0m, beneficiario);
        void Check(bool valido, string caso)
        {
            if (!valido) throw new Exception(caso);
            Console.WriteLine("OK: " + caso);
        }
        ResultadoEndosoSri Relacionar(params MovimientoCuentaSri[] movimientos) =>
            SriEndoso.Relacionar(emision, new[] { movimientos }, beneficiario);

        var confirmado = Relacionar(destino, origen);
        Check(confirmado.Endoso?.Codigo == destino.Codigo && confirmado.Endoso.CodigoEmision == origen.Codigo,
            "Captura: relaciona por código exacto, saldo cero y secuencia cronológica, aunque la tabla esté descendente");
        Check(Relacionar(origen with { Codigo = "47133132" }, destino).Endoso is null, "No relaciona por prefijo del código");
        Check(Relacionar(origen, origen, destino).Endoso is null, "Rechaza códigos de emisión repetidos");
        Check(Relacionar(origen with { SaldoInicial = 10m }, destino).Endoso is null, "Rechaza saldo acumulado previo");
        Check(Relacionar(origen with { Monto = 1283.73m }, destino).Endoso is null, "Exige importe exacto de emisión");
        Check(Relacionar(origen, destino with { Monto = 600m, SaldoFinal = 683.72m }).Endoso is null, "Rechaza endoso parcial");
        Check(Relacionar(origen, destino with { Tipo = "Crédito" }).Endoso is null, "Rechaza endoso que no sea débito");
        Check(Relacionar(origen, destino with { Beneficiario = "1790000000001" }).Endoso is null, "Rechaza otro beneficiario");
        Check(Relacionar(origen, destino with { Beneficiario = null }).Endoso is null, "No asigna sin leer la lupa");
        Check(Relacionar(origen, destino with { FechaHora = origen.FechaHora }).Endoso is null, "No desempata horas idénticas con el código");
        Check(Relacionar(origen, destino with { FechaHora = null }).Endoso is null, "Exige fecha y hora legibles");
        var intermedio = new MovimientoCuentaSri("47134000", fecha.AddDays(1), "Emisión", "Crédito", 1283.72m, 1283.72m, 2567.44m);
        Check(Relacionar(origen, intermedio, destino).Endoso is null, "Rechaza otra emisión intermedia del mismo importe");
        Check(Relacionar(origen, intermedio with { Nombre = "Ajuste", Monto = 0m }, destino).Endoso is null,
            "No ignora ajustes o movimientos intermedios de importe cero");
        Check(Relacionar(origen, destino, intermedio with { Codigo = "", FechaHora = null }).Endoso is null,
            "Una fila ilegible impide asumir que la secuencia está completa");
        Check(SriEndoso.Relacionar(emision, new[] { new[] { origen }, new[] { destino } }, beneficiario).Endoso is null,
            "No cruza movimientos de cuentas distintas");
        Check(SriEndoso.Relacionar(emision with { Fuente = "ESTADO_CUENTA_SALDO" }, new[] { new[] { origen, destino } }, beneficiario).Endoso is null,
            "La elección aproximada de emisión nunca confirma un endoso");
        var anterior = new[] { origen with { Codigo = "47000000", FechaHora = fecha.AddDays(-3) },
            destino with { Codigo = "47000001", FechaHora = fecha.AddDays(-2) } };
        Check(Relacionar(anterior.Concat(new[] { origen, destino }).ToArray()).Endoso?.Codigo == destino.Codigo,
            "Distingue dos emisiones y dos endosos del mismo importe por la emisión exacta");
        Check(SriEndoso.FechaHora("04/10/2026 22:32:49") == origen.FechaHora
            && SriEndoso.FechaHora("2026/10/04 22:32:49") == origen.FechaHora
            && SriEndoso.FechaHora("04/10/2026") is null, "Conserva la hora y no inventa una para fechas incompletas");
        Check(SriEndoso.LeerBeneficiario("Datos del nuevo beneficiario Usuario: GEN Identificación: " + beneficiario
            + " Razón social: NÚMEROS Institución: SRI") == beneficiario
            && SriEndoso.LeerBeneficiario("Datos del beneficiario Identificación: " + beneficiario) is null,
            "Lee la identificación del nuevo beneficiario, sin confundirla con la del titular");
        var resultado = new ResultadoValorConIntereses(emision, "Emisión", 0m, emision.Valor) { BusquedaEndoso = confirmado };
        Check(!JsonSerializer.Serialize(resultado).Contains("BusquedaEndoso"), "Mantiene el contrato JSON existente de intereses");
        Check(SriValorConIntereses.CompletarConRespaldo(resultado, resultado).BusquedaEndoso == confirmado,
            "La combinación de importes conserva la evidencia del endoso");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "chrome", Headless = true });
        foreach (var modo in new[] { "directo", "alerta-con-carga", "buzon-con-carga", "paginado", "inicio-pagina2", "paginacion-fallida", "sin-buzon", "otro-beneficiario", "columnas-incompletas" })
        {
            await using var context = await browser.NewContextAsync();
            var eliminaciones = 0;
            var cuentas = 0;
            string[]? fechas = null;
            await context.ExposeBindingAsync("eliminado", () => eliminaciones++);
            await context.ExposeBindingAsync("filtro", (BindingSource _, string[] valores) => fechas = valores);
            await context.RouteAsync("**/*", async route =>
            {
                if (route.Request.Url.EndsWith("/ajax"))
                {
                    await route.FulfillAsync(new() { Body = "ok" });
                    return;
                }
                string html;
                if (route.Request.Url.Contains("SriBuzon"))
                {
                    html = "<table><thead><tr><th>Fecha</th><th>Descripción</th><th>Acciones</th></tr></thead><tbody>"
                        + "<tr><td>04/10/2026</td><td>Emisión de nota de crédito</td><td><button onclick=\"detalle.hidden=false\">Ver</button></td></tr>"
                        + "</tbody></table><div id='detalle' role='dialog' hidden>Código de movimiento: 47133131 Fecha de movimiento: 2026-10-04 "
                        + "Número de trámite / juicio / solicitud: 123456789 Número de resolución / sentencia / acta de determinación: RDEV123 "
                        + "Valor / saldo emitido: 1.283,72<button onclick=\"this.parentNode.hidden=true\">Cerrar</button></div>";
                    if (modo == "sin-buzon") html = "<table><thead><tr><th>Fecha</th><th>Descripción</th><th>Acciones</th></tr></thead><tbody></tbody></table>";
                }
                else
                {
                    cuentas++;
                    var filaEmision = "<tr><td>04/10/2026 22:32:49</td><td>47133131</td><td>Emisión</td><td>Crédito</td><td>0,00</td><td>1.283,72</td><td>1.283,72</td><td></td></tr>";
                    var filaEndoso = "<tr><td>07/10/2026 11:27:21</td><td>47139573</td><td>Endoso</td><td>Débito</td><td>1.283,72</td><td>1.283,72</td><td>0,00</td>"
                        + "<td><button title='Eliminar' onclick='eliminado()'>Eliminar</button><button onclick=\"detalle.hidden=false\">Lupa</button></td></tr>";
                    var paginado = modo is "paginado" or "inicio-pagina2" or "paginacion-fallida";
                    html = "<label for='inicio'>Fecha inicio</label><input id='inicio'><label for='fin'>Fecha fin</label><input id='fin'>"
                        + "<button onclick=\"filtro([inicio.value,fin.value]);fetch('/ajax')\">Buscar</button>"
                        + "<div class='ui-datatable'><table><thead><tr><th>Fecha de movimiento</th><th>Código de movimiento</th><th>Nombre de movimiento</th>"
                        + "<th>Tipo de movimiento</th><th>Saldo inicial (USD)</th><th>Monto del movimiento</th><th>Saldo final (USD)</th><th>Acción</th></tr></thead>"
                        + "<tbody id='filas'>" + (modo == "inicio-pagina2" ? filaEmision : filaEndoso + (!paginado ? filaEmision : "")) + "</tbody></table>"
                        + (!paginado ? "" : "<button id='next' class='ui-paginator-next' onclick=\"siguiente(this)\" " + (modo == "inicio-pagina2" ? "disabled" : "") + ">Siguiente</button>")
                        + (modo == "inicio-pagina2" ? "<button class='ui-paginator-first' onclick=\"primera(this)\">Primera</button>" : "")
                        + "</div><div id='detalle' role='dialog' hidden>Datos del nuevo beneficiario Usuario: GEN_NOTIF "
                        + "Identificación: " + beneficiario + " Razón social: NÚMEROS Institución: SRI<button onclick=\"this.parentNode.hidden=true\">Cerrar</button></div>"
                        + "<script>function siguiente(b){fetch('/ajax');" + (modo is "paginado" or "inicio-pagina2"
                            ? "document.getElementById('filas').innerHTML=" + JsonSerializer.Serialize(filaEmision) + ";b.disabled=true;" : "")
                        + "}function primera(b){fetch('/ajax');document.getElementById('filas').innerHTML=" + JsonSerializer.Serialize(filaEndoso)
                        + ";b.disabled=true;document.getElementById('next').disabled=false;}</script>";
                    if (modo == "otro-beneficiario") html = html.Replace(beneficiario, "1790000000001");
                    if (modo == "columnas-incompletas") html = html.Replace("Saldo inicial (USD)", "Saldo no identificado");
                }
                if (modo is "alerta-con-carga" or "buzon-con-carga")
                {
                    var cargar = modo == "buzon-con-carga" ? route.Request.Url.Contains("SriBuzon") : !route.Request.Url.Contains("SriBuzon");
                    if (cargar)
                        html = "<div id='cargando' role='dialog' hidden>Espere por favor</div>" + html.Replace("detalle.hidden=false",
                            "cargando.hidden=false;setTimeout(function(){cargando.hidden=true;detalle.hidden=false},300)")
                            .Replace("<button onclick=\"this.parentNode.hidden=true\">Cerrar</button>",
                                "<a onclick=\"this.parentNode.hidden=true\">Cerrar</a>");
                }
                await route.FulfillAsync(new() { ContentType = "text/html; charset=utf-8", Body = html });
            });
            var encontrado = await new SriInteresesService(context).BuscarAsync("123456789", "RDEV123", fecha,
                emision.Valor, beneficiarioEndoso: beneficiario);
            Check(modo == "sin-buzon" ? encontrado.Emision is null
                : encontrado.Emision?.Codigo == emision.Codigo && encontrado.Emision.Valor == emision.Valor,
                "Navegación " + modo + ": solo usa una emisión comprobada en el buzón");
            Check(modo is "paginacion-fallida" or "sin-buzon" or "otro-beneficiario" or "columnas-incompletas" ? encontrado.BusquedaEndoso is { Endoso: null }
                : encontrado.BusquedaEndoso?.Endoso?.Codigo == destino.Codigo,
                "Navegación " + modo + ": " + encontrado.BusquedaEndoso?.Mensaje);
            Check(modo == "sin-buzon" ? fechas is null : fechas is not null
                && fechas[0] == "19/09/2026" && fechas[1] == DateTime.Today.ToString("dd/MM/yyyy"),
                "Solo consulta el historial cuando tiene un ancla exacta, desde antes de la emisión hasta hoy");
            Check(cuentas == (modo == "sin-buzon" ? 0 : 1) && eliminaciones == 0 && context.Pages.Count == 0,
                "Reutiliza el recorrido, no pulsa eliminar y cierra la pestaña");
        }
    }
}
