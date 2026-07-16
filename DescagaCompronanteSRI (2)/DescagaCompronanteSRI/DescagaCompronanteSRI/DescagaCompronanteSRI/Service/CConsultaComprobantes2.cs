using DescargaComprobantesWSSRI.Services;
using Microsoft.Playwright;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Xml.Serialization;

public class CConsultaComprobantes2
{
    private readonly BrowserManager _browserManager;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    private const string JSF_URL =
        "https://srienlinea.sri.gob.ec/comprobantes-electronicos-internet" +
        "/pages/consultas/recibidos/comprobantesRecibidos.jsf";

    public CConsultaComprobantes2(BrowserManager browserManager)
    {
        _browserManager = browserManager;
    }

    public class Usuario
    {
        public string RUC { get; set; }
        public string RazonSocial { get; set; }
        public string NumeroComprobantes { get; set; }
        public List<ComprobanteSRI> listaComprobantes { get; set; }
    }

    public class ComprobanteSRI
    {
        public string RazonSocial { get; set; }
        public string TipoDocumento { get; set; }
        public string NumeroAutorizacion { get; set; }
        public string FechaEmision { get; set; }
        public string FechaAutorizacion { get; set; }
        public decimal ImporteTotal { get; set; }
        public decimal Impuestos { get; set; }
        public decimal Total { get; set; }
        public string XmlLink { get; set; }
        public string PdfLink { get; set; }
        public string DocumentosRelacionadosLink { get; set; }
        public string idDetalle { get; set; }
        public FacturaXML FacturaCabezera { get; set; }
        public ComprobanteRetencion comRetencion { get; set; }
        public NotaCredito comNotaCredito { get; set; }
        public LiquidacionCompra liquidacioncompra { get; set; }
        public NotaDebito comNotadebito { get; set; }
        public GuiaRemision guiaRemision { get; set; }
    }

    public class SriDatosRecibidosDto2
    {
        [Required] public string Usuario { get; set; }
        public string? UsuarioAdicional { get; set; }
        [Required] public string Password { get; set; }
        [Required] public int Dia { get; set; }
        [Required] public string Anio { get; set; }
        [Required] public int Mes { get; set; }
        [Required] public int Comprobante { get; set; }
        [Required] public bool XMLpdf { get; set; }
    }

    private async Task InicializarPlaywright(CancellationToken cancellationToken)
    {
        _context = await _browserManager.CreateContextAsync(new BrowserNewContextOptions
        {
            Locale = "es-ES",
            TimezoneId = "America/Guayaquil",
            IgnoreHTTPSErrors = true,
            ViewportSize = new ViewportSize { Width = 1920, Height = 1080 },
            UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                                "(KHTML, like Gecko) Chrome/125.0.0.0 Safari/537.36"
        }, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        await _context.AddInitScriptAsync(@"
            Object.defineProperty(navigator, 'webdriver',  { get: () => undefined });
            Object.defineProperty(navigator, 'plugins',    { get: () => [1,2,3,4,5] });
            Object.defineProperty(navigator, 'languages',  { get: () => ['es-EC','es','en-US','en'] });
            delete window.cdc_adoQpoasnfa76pfcZLmcfl_Array;
            delete window.cdc_adoQpoasnfa76pfcZLmcfl_Promise;
            delete window.cdc_adoQpoasnfa76pfcZLmcfl_Symbol;
        ");

        cancellationToken.ThrowIfCancellationRequested();
        _page = await _context.NewPageAsync();
    }

    private async Task CerrarModalAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _page.WaitForSelectorAsync("mat-dialog-container",
                new() { Timeout = 3500, State = WaitForSelectorState.Visible });
            Console.WriteLine("   Modal cerrando...");
            await _page.Keyboard.PressAsync("Escape");
            await Task.Delay(600, cancellationToken);
            if (await _page.QuerySelectorAsync("mat-dialog-container") != null)
            {
                var x = await _page.QuerySelectorAsync(
                    "mat-dialog-container button.sri-boton-cerrar," +
                    "mat-dialog-container button[aria-label='Cerrar dialogo']," +
                    "mat-dialog-container .fa-close");
                if (x != null) { await x.ClickAsync(); await Task.Delay(600, cancellationToken); }
            }
            if (await _page.QuerySelectorAsync("mat-dialog-container") != null)
                await _page.EvaluateAsync(@"() => {
                    document.querySelectorAll(
                        'mat-dialog-container,.cdk-overlay-container,' +
                        '.cdk-overlay-backdrop,.cdk-global-overlay-wrapper'
                    ).forEach(e => e.remove());
                    document.body.style.overflow = '';
                    document.body.classList.remove('cdk-global-scrollblock');
                }");
            Console.WriteLine("   Modal cerrado");
        }
        catch (TimeoutException) { }
    }

    private async Task<string?> ObtenerIdBotonConsultarAsync()
    {
        return await _page.EvaluateAsync<string?>(@"() => {
            const candidatos = [
                'frmPrincipal:btnConsultarSinRe',
                'frmPrincipal:btnBuscar',
                'frmPrincipal:btnConsultar',
                'frmPrincipal:j_idt36',
                'frmPrincipal:j_idt37',
                'frmPrincipal:j_idt38'
            ];
            for (const id of candidatos) {
                if (document.getElementById(id)) return id;
            }
            const btns = document.querySelectorAll('#frmPrincipal button[type=""submit""], #frmPrincipal input[type=""submit""]');
            for (const b of btns) {
                const txt = (b.textContent || b.value || '').trim().toLowerCase();
                if (txt.includes('consultar') || txt.includes('buscar')) return b.id || b.name;
            }
            const first = document.querySelector('#frmPrincipal button[type=""submit""]');
            return first ? (first.id || first.name || null) : null;
        }");
    }

    private string ExtraerXmlComprobante(string r)
    {
        try
        {
            var el = XDocument.Parse(r).Descendants("comprobante").FirstOrDefault();
            if (el == null) return "";
            var cd = el.DescendantNodes().OfType<XCData>().FirstOrDefault();
            if (cd != null) return cd.Value;
            string inner = el.Value;
            if (!string.IsNullOrWhiteSpace(inner) && inner.TrimStart().StartsWith("<")) return inner;
            return el.Elements().FirstOrDefault()?.ToString() ?? "";
        }
        catch { return ""; }
    }

    public async Task<Usuario> CConsultaFacturaComprobantesAsync(
        SriDatosRecibidosDto2 dto,
        string directorioArchivoPrincipal,
        CancellationToken cancellationToken = default)
    {
        var usuario = new Usuario { listaComprobantes = new List<ComprobanteSRI>() };

        try
        {
            await InicializarPlaywright(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Console.WriteLine("PASO 1: Login...");
            await _page.GotoAsync(
                "https://srienlinea.sri.gob.ec/auth/realms/Internet/protocol/openid-connect/auth" +
                "?client_id=app-sri-claves-angular" +
                "&redirect_uri=https%3A%2F%2Fsrienlinea.sri.gob.ec%2Fsri-en-linea%2F%2Fcontribuyente%2Fperfil" +
                "&response_mode=fragment&response_type=code&scope=openid",
                new() { WaitUntil = WaitUntilState.DOMContentLoaded });

            await _page.WaitForSelectorAsync("#usuario", new() { Timeout = 25000 });

            await _page.EvaluateAsync(@"({ u, p }) => {
                const set = (sel, val) => {
                    const el = document.querySelector(sel); if (!el) return;
                    const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set;
                    setter.call(el, val);
                    el.dispatchEvent(new Event('input',  { bubbles:true }));
                    el.dispatchEvent(new Event('change', { bubbles:true }));
                };
                set('#usuario',  u);
                set('#password', p);
            }", new { u = dto.Usuario.ToUpperInvariant(), p = dto.Password });

            if (!string.IsNullOrWhiteSpace(dto.UsuarioAdicional))
                await _page.EvaluateAsync(@"(ci) => {
                    const el = document.querySelector('#ciAdicional');
                    if (el) el.value = ci;
                }", dto.UsuarioAdicional);

            await _page.ClickAsync("#kc-login");
            await _page.WaitForSelectorAsync("#sri-menu, .kc-feedback-text", new() { Timeout = 35000 });

            var errEl = await _page.QuerySelectorAsync(".kc-feedback-text");
            if (errEl != null)
            {
                Console.WriteLine($"ERROR_LOGIN: {(await errEl.InnerTextAsync()).Trim()}");
                return null;
            }
            Console.WriteLine("   Login OK");
            await CerrarModalAsync(cancellationToken);

            try
            {
                await _page.GotoAsync("https://srienlinea.sri.gob.ec/sri-en-linea/contribuyente/perfil",
                    new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 15000 });
                usuario.RUC = await _page.EvaluateAsync<string>("() => document.querySelector('.area-usuario-blue span')?.textContent?.trim() ?? ''");
                usuario.RazonSocial = await _page.EvaluateAsync<string>("() => document.querySelector('#id_nombre_razon_social')?.textContent?.trim() ?? ''");
                Console.WriteLine($"   RUC: {usuario.RUC} | RazonSocial: {usuario.RazonSocial}");
            }
            catch { }

            Console.WriteLine("PASO 2: Estableciendo sesion JSF...");

            var resp2a = await _page.GotoAsync(
                "https://srienlinea.sri.gob.ec/tuportal-internet/accederAplicacion.jspa?redireccion=57&idGrupo=55",
                new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });
            await CerrarModalAsync(cancellationToken);

            var tokens = await _page.EvaluateAsync<JsonElement>(@"() => {
                const inputs = document.querySelectorAll('#form1 input, form input[name^=""j_""]');
                const result = {};
                inputs.forEach(i => { if (i.name) result[i.name] = i.value; });
                return result;
            }");

            string jUser = "";
            string jPass = "";
            string jToken = "";
            try { jUser = tokens.GetProperty("j_username").GetString() ?? ""; } catch { }
            try { jPass = tokens.GetProperty("j_password").GetString() ?? ""; } catch { }
            try { jToken = tokens.GetProperty("j_token").GetString() ?? ""; } catch { }

            Console.WriteLine($"   j_username len={jUser.Length} j_token len={jToken.Length}");

            if (string.IsNullOrEmpty(jUser))
            {
                await _page.GotoAsync(
                    "https://srienlinea.sri.gob.ec/tuportal-internet/menusFavoritos.jspa?redireccion=57&idGrupo=55",
                    new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 20000 });
                var tokens2 = await _page.EvaluateAsync<JsonElement>(@"() => {
                    const inputs = document.querySelectorAll('#form1 input');
                    const r = {};
                    inputs.forEach(i => { if (i.name) r[i.name] = i.value; });
                    return r;
                }");
                try { jUser = tokens2.GetProperty("j_username").GetString() ?? ""; } catch { }
                try { jPass = tokens2.GetProperty("j_password").GetString() ?? ""; } catch { }
                try { jToken = tokens2.GetProperty("j_token").GetString() ?? ""; } catch { }
                Console.WriteLine($"   (menusFavoritos) j_username len={jUser.Length}");
            }

            if (!string.IsNullOrEmpty(jUser))
            {
                Console.WriteLine("   j_security_check...");
                await _page.EvaluateAsync(@"async ({ u, p, t }) => {
                    const body = new URLSearchParams({
                        j_username: u, j_password: p, j_token: t
                    });
                    await fetch(
                        'https://srienlinea.sri.gob.ec/comprobantes-electronicos-internet' +
                        '/pages/consultas/recibidos/j_security_check',
                        { method:'POST', body: body.toString(), credentials:'include',
                          headers:{'Content-Type':'application/x-www-form-urlencoded'},
                          redirect:'follow' }
                    );
                }", new { u = jUser, p = jPass, t = jToken });
                await Task.Delay(800, cancellationToken);
            }

            await _page.GotoAsync(JSF_URL,
                new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });
            await CerrarModalAsync(cancellationToken);

            Console.WriteLine("   Esperando formulario JSF...");
            await _page.WaitForSelectorAsync(
                "#frmPrincipal\\:ano, #frmPrincipal\\:cmbTipoComprobante",
                new() { Timeout = 60000, State = WaitForSelectorState.Visible });

            string vs = await _page.EvaluateAsync<string>(
                @"() => document.querySelector('[name=""javax.faces.ViewState""]')?.value ?? ''");
            Console.WriteLine($"   ViewState len={vs.Length} | URL={_page.Url}");

            if (vs.Length < 100)
            {
                Console.WriteLine("   ViewState corto reintentando j_security_check...");

                await _page.GotoAsync(
                    "https://srienlinea.sri.gob.ec/tuportal-internet/accederAplicacion.jspa?redireccion=57&idGrupo=55",
                    new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 20000 });

                string jscBody = await _page.EvaluateAsync<string>(@"() => {
                    const inputs = document.querySelectorAll('#form1 input');
                    const p = new URLSearchParams();
                    inputs.forEach(i => { if (i.name) p.append(i.name, i.value); });
                    return p.toString();
                }");
                Console.WriteLine($"   form1 body len={jscBody.Length}");

                if (jscBody.Length > 10)
                {
                    await _page.EvaluateAsync<string>(@"async (body) => {
                        const r = await fetch(
                            'https://srienlinea.sri.gob.ec/comprobantes-electronicos-internet' +
                            '/pages/consultas/recibidos/j_security_check',
                            { method:'POST', body, credentials:'include',
                              headers:{'Content-Type':'application/x-www-form-urlencoded'},
                              redirect:'follow' });
                        return r.url;
                    }", jscBody);
                    await Task.Delay(1000, cancellationToken);
                }

                await _page.GotoAsync(JSF_URL,
                    new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });
                await _page.WaitForSelectorAsync(
                    "#frmPrincipal\\:ano, #frmPrincipal\\:cmbTipoComprobante",
                    new() { Timeout = 60000 });

                vs = await _page.EvaluateAsync<string>(
                    @"() => document.querySelector('[name=""javax.faces.ViewState""]')?.value ?? ''");
                Console.WriteLine($"   ViewState len={vs.Length} (reintento)");
            }

            if (vs.Length < 20)
            {
                Console.WriteLine($"ERROR: sesion JSF no establecida (ViewState={vs.Length})");
                return null;
            }
            Console.WriteLine("   Sesion JSF OK");

            Console.WriteLine("PASO 3: Llenando formulario...");

            string? btnId = await ObtenerIdBotonConsultarAsync();
            Console.WriteLine($"   Boton detectado: '{btnId}'");

            if (string.IsNullOrEmpty(btnId))
            {
                Console.WriteLine("ERROR: no se encontro el boton Consultar en el formulario");
                return null;
            }

            await _page.SelectOptionAsync("#frmPrincipal\\:ano", dto.Anio);
            await _page.SelectOptionAsync("#frmPrincipal\\:mes", dto.Mes.ToString());
            await _page.SelectOptionAsync("#frmPrincipal\\:dia", dto.Dia.ToString());
            await _page.SelectOptionAsync("#frmPrincipal\\:cmbTipoComprobante", dto.Comprobante.ToString());
            Console.WriteLine($"   {dto.Anio}/{dto.Mes}/{dto.Dia} tipo={dto.Comprobante}");

            await _page.Mouse.MoveAsync(400, 200, new() { Steps = 20 });
            await _page.Mouse.MoveAsync(700, 350, new() { Steps = 25 });
            await _page.Mouse.MoveAsync(300, 450, new() { Steps = 15 });
            await _page.Mouse.MoveAsync(600, 300, new() { Steps = 18 });
            await Task.Delay(2500, cancellationToken);

            Console.WriteLine("PASO 5: Buscando...");
            bool consultaOk = false;
            int filasTotal = 0;
            string btnCss = $"#{btnId.Replace(":", "\\:")}";

            for (int intento = 1; intento <= 5 && !consultaOk; intento++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Console.WriteLine($"\n   Intento {intento}/5 (boton: {btnId})");
                await CerrarModalAsync(cancellationToken);

                await _page.EvaluateAsync(@"(bid) => {
                    const b = document.getElementById(bid);
                    if (b) {
                        b.disabled = false;
                        b.setAttribute('aria-disabled','false');
                        b.classList.remove('ui-state-disabled');
                    }
                    document.querySelector('.ui-messages-warn')?.remove();
                }", btnId);

                await _page.EvaluateAsync(@"(bid) =>
                    document.getElementById(bid)
                            ?.scrollIntoView({ behavior:'smooth', block:'center' })", btnId);
                await Task.Delay(600, cancellationToken);

                var box = await _page.Locator(btnCss).BoundingBoxAsync();
                if (box == null)
                {
                    Console.WriteLine($"   Boton '{btnId}' sin BoundingBox");
                    await _page.EvaluateAsync(@"(bid) => document.getElementById(bid)?.click()", btnId);
                }
                else
                {
                    float cx = box.X + box.Width / 2;
                    float cy = box.Y + box.Height / 2;
                    await _page.Mouse.MoveAsync(cx - 100, cy - 50, new() { Steps = 20 });
                    await Task.Delay(150, cancellationToken);
                    await _page.Mouse.MoveAsync(cx, cy, new() { Steps = 10 });
                    await Task.Delay(200, cancellationToken);
                    await _page.Mouse.ClickAsync(cx, cy);
                }

                try
                {
                    await _page.WaitForFunctionAsync(@"() => {
                        if (document.querySelector('#frmPrincipal\\:tablaCompRecibidos_paginator_bottom')) return true;
                        if (document.querySelectorAll('#frmPrincipal\\:tablaCompRecibidos_data tr[data-ri]').length > 0) return true;
                        const w = document.querySelector('.ui-messages-warn-summary');
                        return w && w.textContent.trim().length > 0;
                    }", null, new() { Timeout = 90000, PollingInterval = 1000 });
                }
                catch { Console.WriteLine("   Timeout 90s"); }

                await Task.Delay(1500, cancellationToken);

                var st = await _page.EvaluateAsync<JsonElement>(@"() => ({
                    pag:   !!document.querySelector('#frmPrincipal\\:tablaCompRecibidos_paginator_bottom'),
                    filas: document.querySelectorAll('#frmPrincipal\\:tablaCompRecibidos_data tr[data-ri]').length,
                    warn:  document.querySelector('.ui-messages-warn-summary')?.textContent?.trim() ?? ''
                })");

                string warn = st.GetProperty("warn").GetString() ?? "";
                int filas = st.GetProperty("filas").GetInt32();
                bool pag = st.GetProperty("pag").GetBoolean();
                Console.WriteLine($"   filas={filas} pag={pag} warn='{warn}'");

                if (warn.Contains("captcha", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("   Captcha rechazado");
                    var rnd = new Random();
                    for (int m = 0; m < 12; m++)
                    {
                        await _page.Mouse.MoveAsync(rnd.Next(100, 1800), rnd.Next(100, 900),
                            new() { Steps = rnd.Next(8, 28) });
                        await Task.Delay(rnd.Next(80, 300), cancellationToken);
                    }
                    await Task.Delay(5000 * intento, cancellationToken);
                    continue;
                }

                if (warn.Contains("No existen datos", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("   Sin datos");
                    usuario.NumeroComprobantes = "Total Comprobantes: 0";
                    return usuario;
                }

                if (pag || filas > 0)
                {
                    consultaOk = true; filasTotal = filas;
                    Console.WriteLine($"   {filas} comprobantes");
                }
                else await Task.Delay(3000, cancellationToken);
            }

            if (!consultaOk)
            {
                Console.WriteLine("ERROR_CAPTCHA: 5 intentos fallidos");
                return null;
            }

            Console.WriteLine($"\nPASO 6: Descargando {filasTotal}...");
            await _page.WaitForSelectorAsync(
                "#frmPrincipal\\:tablaCompRecibidos_data tr[data-ri]",
                new() { Timeout = 15000 });
            Directory.CreateDirectory(directorioArchivoPrincipal);

            int descargados = 0, fallidos = 0;

            for (int i = 0; i < filasTotal; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var comp = new ComprobanteSRI();
                try
                {
                    var rows = await _page.QuerySelectorAllAsync(
                        "#frmPrincipal\\:tablaCompRecibidos_data tr[data-ri]");
                    if (i >= rows.Count) break;

                    var celdas = await rows[i].QuerySelectorAllAsync("td[role='gridcell']");
                    if (celdas.Count < 11) continue;

                    comp.RazonSocial = (await celdas[1].InnerTextAsync()).Trim();
                    comp.TipoDocumento = (await celdas[2].InnerTextAsync()).Trim();
                    comp.NumeroAutorizacion = (await celdas[3].InnerTextAsync()).Trim();
                    comp.FechaEmision = (await celdas[4].InnerTextAsync()).Trim();
                    comp.FechaAutorizacion = (await celdas[5].InnerTextAsync()).Trim();
                    comp.ImporteTotal = decimal.TryParse((await celdas[6].InnerTextAsync()).Trim(), out var imp) ? imp : 0;
                    comp.Impuestos = decimal.TryParse((await celdas[7].InnerTextAsync()).Trim(), out var imp2) ? imp2 : 0;
                    comp.Total = decimal.TryParse((await celdas[8].InnerTextAsync()).Trim(), out var tot) ? tot : 0;

                    var xmlLinkNode = await celdas[9].QuerySelectorAsync("a[id]");
                    var pdfLinkNode = await celdas[10].QuerySelectorAsync("a[id]");
                    comp.XmlLink = xmlLinkNode != null ? await xmlLinkNode.GetAttributeAsync("id") : "";
                    comp.PdfLink = pdfLinkNode != null ? await pdfLinkNode.GetAttributeAsync("id") : "";

                    if (celdas.Count > 11)
                    {
                        var docRelNode = await celdas[11].QuerySelectorAsync("a[id]");
                        comp.DocumentosRelacionadosLink = docRelNode != null ? await docRelNode.GetAttributeAsync("href") ?? "" : "";
                    }

                    var celda3Html = await celdas[3].InnerHTMLAsync();
                    var mId = System.Text.RegularExpressions.Regex.Match(celda3Html, @"<a[^>]*id=""([^""]*)""");
                    if (mId.Success)
                    {
                        comp.idDetalle = mId.Groups[1].Value;
                    }

                    string ext = dto.XMLpdf ? ".xml" : ".pdf";
                    string ruta = Path.Combine(directorioArchivoPrincipal, comp.NumeroAutorizacion + ext);

                    Console.WriteLine($"\n   [{i + 1}/{filasTotal}] {comp.NumeroAutorizacion}");
                    await rows[i].EvaluateAsync("el => el.scrollIntoView({ block:'center' })");
                    await Task.Delay(300, cancellationToken);

                    string linkId = dto.XMLpdf ? comp.XmlLink : comp.PdfLink;
                    if (string.IsNullOrEmpty(linkId)) { fallidos++; continue; }

                    bool ok = false;
                    for (int t = 1; t <= 3 && !ok; t++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            if (dto.XMLpdf)
                            {
                                string xmlRaw = await _page.EvaluateAsync<string>(@"async ({ lid, url }) => {
                                    const vs = document.querySelector(""[name='javax.faces.ViewState']"")?.value;
                                    if (!vs) return '';
                                    const b = new URLSearchParams({
                                        'frmPrincipal':'frmPrincipal',
                                        'javax.faces.ViewState': vs,
                                        [lid]: lid
                                    });
                                    const r = await fetch(url, {
                                        method:'POST',
                                        headers:{'Content-Type':'application/x-www-form-urlencoded'},
                                        body: b.toString(), credentials:'include'
                                    });
                                    return r.ok ? await r.text() : '';
                                }", new { lid = linkId, url = JSF_URL });

                                if (string.IsNullOrWhiteSpace(xmlRaw))
                                { await Task.Delay(2000 * t, cancellationToken); continue; }

                                string xmlComp = ExtraerXmlComprobante(xmlRaw);
                                if (string.IsNullOrWhiteSpace(xmlComp))
                                {
                                    if (xmlRaw.TrimStart().StartsWith("<")) xmlComp = xmlRaw;
                                    else { await Task.Delay(2000 * t, cancellationToken); continue; }
                                }

                                await File.WriteAllTextAsync(
                                    ruta,
                                    xmlComp,
                                    Encoding.UTF8,
                                    cancellationToken);

                                var cdataXml = XDocument.Parse(xmlComp);
                                switch (dto.Comprobante)
                                {
                                    case 1:
                                        using (var r = new StringReader(cdataXml.ToString()))
                                            comp.FacturaCabezera = (FacturaXML)
                                                new XmlSerializer(typeof(FacturaXML)).Deserialize(r);
                                        break;
                                    case 2:
                                        using (var r = new StringReader(cdataXml.ToString()))
                                            comp.liquidacioncompra = (LiquidacionCompra)
                                                new XmlSerializer(typeof(LiquidacionCompra)).Deserialize(r);
                                        break;
                                    case 3:
                                        using (var r = new StringReader(cdataXml.ToString()))
                                            comp.comNotaCredito = (NotaCredito)
                                                new XmlSerializer(typeof(NotaCredito)).Deserialize(r);
                                        break;
                                    case 4:
                                        using (var r = new StringReader(cdataXml.ToString()))
                                            comp.comNotadebito = (NotaDebito)
                                                new XmlSerializer(typeof(NotaDebito)).Deserialize(r);
                                        break;
                                    case 6:
                                        using (var r = new StringReader(cdataXml.ToString()))
                                            comp.comRetencion = (ComprobanteRetencion)
                                                new XmlSerializer(typeof(ComprobanteRetencion)).Deserialize(r);
                                        break;
                                }
                                comp.XmlLink = ruta;
                                Console.WriteLine($"      XML: {Path.GetFileName(ruta)}");
                                ok = true; descargados++;
                            }
                            else
                            {
                                var dl = await _page.RunAndWaitForDownloadAsync(async () =>
                                {
                                    await _page.EvaluateAsync(@"(lid) => {
                                        const f = document.getElementById('frmPrincipal');
                                        if      (typeof mojarra    !== 'undefined') mojarra.jsfcljs(f,{[lid]:lid},'');
                                        else if (typeof PrimeFaces !== 'undefined') PrimeFaces.ab({s:lid,u:lid});
                                        else document.getElementById(lid)?.click();
                                    }", linkId);
                                }, new() { Timeout = 45000 });
                                await dl.SaveAsAsync(ruta);

                                byte[] h = new byte[4];
                                using (var fs = File.OpenRead(ruta))
                                    await fs.ReadAsync(h.AsMemory(0, 4), cancellationToken);
                                if (h[0] != 0x25 || h[1] != 0x50 || h[2] != 0x44 || h[3] != 0x46)
                                { File.Delete(ruta); await Task.Delay(2000 * t, cancellationToken); continue; }

                                comp.PdfLink = ruta;
                                Console.WriteLine($"      PDF: {Path.GetFileName(ruta)}");
                                ok = true; descargados++;
                            }
                        }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"      t{t}: {ex.Message}");
                            if (t < 3) await Task.Delay(2000 * t, cancellationToken);
                        }
                    }
                    if (!ok) fallidos++;
                    else usuario.listaComprobantes.Add(comp);

                    await Task.Delay(500, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"   fila {i}: {ex.Message}");
                    fallidos++;
                }
            }

            usuario.NumeroComprobantes = $"Total Comprobantes: {filasTotal}";
            Console.WriteLine($"\n {descargados} |  {fallidos} de {filasTotal}");
            return usuario;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($" {ex.Message}\n{ex.StackTrace}");
            return null;
        }
        finally
        {
            if (_page is not null)
            {
                try { await _page.CloseAsync(); }
                catch (PlaywrightException) { }
            }

            if (_context is not null)
            {
                try { await _context.CloseAsync(); }
                catch (PlaywrightException) { }
            }

            _page = null!;
            _context = null!;
        }
    }
}
