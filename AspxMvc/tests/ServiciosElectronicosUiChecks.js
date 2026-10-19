'use strict';
const fs = require('fs');
const path = require('path');
const assert = require('assert').strict;
const { chromium } = require(process.argv[3] || 'playwright');
const root = process.argv[2] || path.resolve(__dirname, '..');
const source = fs.readFileSync(path.join(root, 'GestionTributaria/VentaElectronicaDatos.ascx'), 'utf8');
function fixture(esPaquete) {
    let html = source.replace(/<%@[^%]*%>/g, '');
    html = html.replace(/<asp:Button[^>]*Visible="false"[^>]*\/>/g, '');
    html = html.replace(/<asp:Panel ID="(paquete|facturacion)"[\s\S]*?<\/asp:Panel>/g, (s, id) =>
        (id === 'paquete') === esPaquete ? s : '');
    html = html.replace(/<asp:Panel[^>]*CssClass="([^"]+)"[^>]*>/g, '<div class="$1">').replace(/<\/asp:Panel>/g, '</div>');
    html = html.replace(/<asp:HiddenField([^>]+)\/>/g, '<input type="hidden"$1/>');
    html = html.replace(/<asp:TextBox([^>]+)\/>/g, '<input type="text"$1/>');
    html = html.replace(/<asp:FileUpload([^>]+)\/>/g, '<input type="file"$1/>');
    html = html.replace(/<asp:Button([^>]+)\/>/g, '<input type="submit"$1/>');
    html = html.replace(/<asp:CheckBox ID="([^"]+)"[^>]*Text="([^"]+)"[^>]*data-requisito="([^"]+)"[^>]*\/>/g,
        '<span data-requisito="$3"><input type="checkbox" id="$1"/><label for="$1">$2</label></span>');
    html = html.replace(/<asp:Label([^>]+)\/>/g, '<span$1></span>');
    html = html.replace(/\bCssClass=/g, 'class=').replace(/\bID=/g, 'id=').replace(/\bText=/g, 'value=');
    html = html.replace(/\srunat="server"/g, '').replace(/\bid="([^"]+)"/g, 'id="test_$1"');
    html = html.replace('<section id="test_contenido"', '<section data-modo="'+(esPaquete?'paquete':'facturacion')+'" data-contexto=\'{"FechaEmision":"2026-09-01","Asesor":"Asesor de prueba","ClienteNumeros":"Cliente de prueba","SistemaFacturacion":"Efact"}\' id="test_contenido"');
    return html;
}
async function main() {
    const browser = await chromium.launch({ headless: true, channel: 'msedge' });
    const page = await browser.newPage({ viewport: { width: 1400, height: 1000 } });
    try {
        const css = fs.readFileSync(path.join(root, 'Content/venta-electronica-datos.css'), 'utf8');
        const js = fs.readFileSync(path.join(root, 'Scripts/venta-electronica-datos.js'), 'utf8');
        const ventasCss = fs.readFileSync(path.join(root, 'Content/ventas-servicios.css'), 'utf8');
        const accesoCss = fs.readFileSync(path.join(root, 'Content/servicio-cliente-gestion.css'), 'utf8');
        const shell = content => '<style>body{font-family:Arial;padding:20px;max-width:1250px;margin:auto}*{box-sizing:border-box}' + ventasCss + css + accesoCss + '</style>' + content;
        for(const name of ['GTVENTAS.aspx','GTVENTASEDICION.aspx']) {
            const venta=fs.readFileSync(path.join(root,'GestionTributaria',name),'utf8');
            const resumen=venta.match(/<div class="efact-selection-summary"[\s\S]*?(?=\s*<div (?:id="notaRecargaEfact"[^>]*|class="efact-note"))/)[0];
            const inicio=venta.indexOf('<div class="price-summary-card service-values-panel');
            let controles=(resumen+'<div id="origen-valores">'+venta.slice(inicio,venta.indexOf('<asp:Panel ID="pnlAnexoPatrimonial"',inicio))+'</div>')
                .replace(/<asp:Panel([^>]*)>/g,'<div$1>').replace(/<\/asp:Panel>/g,'</div>')
                .replace(/<asp:TextBox([^>]*?)(?:\/>|><\/asp:TextBox>)/g,'<input type="text"$1/>')
                .replace(/<asp:Label([^>]*?)(?:\/>|><\/asp:Label>)/g,'<span$1></span>')
                .replace(/<asp:DropDownList([^>]*)><\/asp:DropDownList>/g,'<select$1><option value="15">15</option></select>')
                .replace(/<%[\s\S]*?%>/g,'').replace(/\bCssClass=/g,'class=').replace(/\bID=/g,'id=')
                .replace(/\bText="([^"]*)"/g,'value="$1"').replace(/\soninput="[^"]*"|\sonkeypress="[^"]*"/g,'');
            await page.goto('about:blank');
            await page.setContent(shell('<main class="app-content"><section class="main-card-service sales-service-card"><div class="sales-service-config">'+controles+'</div></section></main>'));
            await page.evaluate(()=>{
                window.cargasPaquete=[];window.Sys={Application:{add_load:fn=>cargasPaquete.push(fn)}};
                window.descuentoOriginal=document.querySelector('[id$="txtDescuento"]');
                window.cambiosPaquete=0;descuentoOriginal.addEventListener('change',()=>cambiosPaquete++);
                document.querySelector('[id$="lblSaldo"]').textContent='0.00';
            });
            await page.addScriptTag({content:js});
            assert.equal(await page.locator('.efact-selection-summary .service-values-panel').count(),1);
            for(const id of ['txtDescuento','txtExtra','lblSaldo']) {
                assert.equal(await page.locator('[id$="'+id+'"]').count(),1);
                assert(await page.locator('.efact-selection-summary [id$="'+id+'"]').isVisible());
            }
            assert.equal(await page.locator('[id$="txtValorSolicitar"]').isVisible(),false);
            assert.equal(await page.locator('[id$="lblTotal"]').isVisible(),false);
            await page.locator('[id$="txtDescuento"]').fill('10');
            await page.locator('[id$="txtDescuento"]').dispatchEvent('change');
            assert(await page.evaluate(()=>descuentoOriginal===document.querySelector('[id$="txtDescuento"]') && cambiosPaquete===1));
            await page.locator('[id$="txtExtra"]').fill('2');
            assert.equal(await page.locator('.efact-values-inline .efact-adjustment-row:visible').count(),3);
            assert.equal(await page.locator('[id$="lblSaldo"]').textContent(),'USD $0.00');
            const medidas=await page.evaluate(()=>{
                const arriba=document.querySelector('.efact-amount-cell').getBoundingClientRect();
                return {arriba:{width:arriba.width,height:arriba.height},abajo:Array.from(document.querySelectorAll('.efact-adjustment-row')).map(el=>{
                    const r=el.getBoundingClientRect();return {width:r.width,height:r.height};
                })};
            });
            assert(medidas.abajo.every(r=>Math.abs(r.width-medidas.arriba.width)<2 && Math.abs(r.height-medidas.arriba.height)<2),
                'Los ajustes deben medir lo mismo que los importes del resumen: '+JSON.stringify(medidas));
            const enUnaFila=()=>{
                const importes=Array.from(document.querySelectorAll('.efact-values-inline > .efact-amount-cell')).map(el=>el.getBoundingClientRect());
                return importes.length===6 && importes.every((r,i)=>Math.abs(r.top-importes[0].top)<2 && (i===0 || r.left>=importes[i-1].right));
            };
            assert.equal(await page.locator('.efact-amounts').isVisible(),false);
            assert.deepEqual(await page.locator('.efact-values-inline > .efact-amount-cell').evaluateAll(celdas=>celdas.map(c=>c.querySelector('[id]').id)),
                ['txtDescuento','txtExtra','lblEfactSubtotal','lblEfactIva','lblEfactTotal','lblSaldo']);
            assert(await page.evaluate(enUnaFila),'Los seis importes deben aparecer en una sola fila');
            await page.setViewportSize({width:430,height:900});
            assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
            assert(await page.evaluate(enUnaFila),'En móvil se conserva la fila con desplazamiento dentro del resumen');
            await page.evaluate(()=>{document.querySelector('.efact-selection-summary').classList.remove('efact-selection-summary');cargasPaquete.forEach(fn=>fn());});
            assert.equal(await page.locator('.efact-values-inline').count(),0);
            assert.equal(await page.locator('.efact-amount-cell').count(),0);
            assert(await page.locator('[id$="txtValorSolicitar"]').isVisible());
            await page.evaluate(()=>delete window.Sys);
            await page.setViewportSize({width:1400,height:1000});
        }
        console.log('PASS: Paquetes en venta y edición: descuento y cargo extra editables y saldo automático dentro de la recarga, sin duplicados, eventos conservados y vista móvil.');
        await page.setContent(shell('<input id="test_cantidad" value="0"/>'+fixture(false).replace('data-modo="facturacion"','data-modo="facturacion" data-cantidad-control="test_cantidad"') + '<section id="test_pnlRequisitos"><h3>Requisitos</h3><p>Documentación de respaldo del servicio</p></section>'));
        await page.locator('#test_cantidad').evaluate(el=>el.addEventListener('change',()=>window.cambiosCantidad=(window.cambiosCantidad||0)+1));
        await page.addScriptTag({ content: js });
        await page.locator('[data-factura-nueva]').click();
        assert.equal(await page.locator('[data-campo="FechaEmision"]').inputValue(), '2026-09-01');
        assert(await page.locator('[data-campo="Ruc"]').evaluate(el => !!(el.compareDocumentPosition(document.querySelector('[data-campo="ClienteFactura"]')) & Node.DOCUMENT_POSITION_FOLLOWING)));
        await page.locator('[data-campo="Ruc"]').fill('1712345678001');
        await page.locator('[data-campo="ClienteFactura"]').fill('Cliente de la factura');
        assert.equal(await page.locator('[data-campo="ClienteFactura"]').inputValue(),'CLIENTE DE LA FACTURA');
        await page.locator('[data-campo="Direccion"]').fill('av. bolívar y río coca');
        assert.equal(await page.locator('[data-campo="Direccion"]').inputValue(),'AV. BOLÍVAR Y RÍO COCA');
        assert.equal(await page.locator('[data-campo="Asesor"]').inputValue(),'ASESOR DE PRUEBA');
        assert(await page.locator('[data-campo="FormaPago"]').isEnabled());
        assert.deepEqual(await page.locator('[data-campo="FormaPago"] option').evaluateAll(opciones=>opciones.map(o=>[o.value,o.textContent])),[
            ['','-- Seleccione --'],['16','TARJETA DE DÉBITO'],['19','TARJETA DE CRÉDITO'],
            ['20','OTROS CON UTILIZACIÓN DEL SISTEMA FINANCIERO'],['01','SIN UTILIZACIÓN DEL SISTEMA FINANCIERO (EFECTIVO)']
        ]);
        await page.locator('[data-campo="FormaPago"]').selectOption('19');
        await page.locator('[data-campo="Concepto"]').fill('Arriendo');
        await page.locator('[data-campo="Cantidad"]').fill('2');
        await page.locator('[data-campo="ValorUnitario"]').fill('10');
        assert.equal(await page.locator('[data-campo="Total"]').inputValue(), '23.00');
        await page.locator('[data-factura-guardar]').click();
        assert.equal(await page.locator('[data-facturas-filas] tr').count(), 1);
        assert.equal(await page.locator('#test_cantidad').inputValue(),'1');
        assert.equal(await page.locator('.ve-tabla th').count(), 10);
        assert.equal(await page.locator('[data-facturas-filas] tr td').nth(8).textContent(),'TARJETA DE CRÉDITO');
        assert.equal(await page.locator('[data-facturas-filas] tr td').nth(9).textContent(),'—');
        await page.locator('[data-facturas-filas] tr').click();
        assert.equal(await page.locator('[data-campo="FormaPago"]').inputValue(),'19');
        await page.locator('[data-campo="FormaPago"]').selectOption('20');
        await page.locator('[data-campo="Concepto"]').fill('Arriendo editado');
        await page.locator('[data-factura-guardar]').click();
        assert((await page.locator('[data-facturas-filas]').textContent()).includes('ARRIENDO EDITADO'));
        assert.equal(JSON.parse(await page.locator('[id$="facturasJson"]').inputValue())[0].FormaPago,'20');
        assert.equal(await page.locator('[data-facturas-filas] tr td').nth(8).textContent(),'OTROS CON UTILIZACIÓN DEL SISTEMA FINANCIERO');
        assert.equal(await page.evaluate(()=>window.cambiosCantidad),1);
        for(let i=2;i<=5;i++) {
            await page.locator('[data-factura-nueva]').click();
            assert.equal(await page.locator('[data-campo="FormaPago"]').inputValue(),'01');
            await page.locator('[data-campo="ClienteFactura"]').fill('Cliente '+i);
            await page.locator('[data-campo="Concepto"]').fill('Servicio '+i);
            if(i===2)await page.locator('[data-campo="FormaPago"]').selectOption('01');
            if(i===3)await page.locator('[data-campo="FormaPago"]').selectOption('');
            await page.locator('[data-factura-guardar]').click();
        }
        assert.equal(await page.locator('#test_cantidad').inputValue(),'5');
        assert.equal(await page.locator('[data-facturas-filas] tr').count(),5);
        assert.equal(await page.locator('[data-facturas-filas] tr').nth(1).locator('td').nth(8).textContent(),'SIN UTILIZACIÓN DEL SISTEMA FINANCIERO (EFECTIVO)');
        assert.equal(await page.locator('[data-facturas-filas] tr').nth(2).locator('td').nth(8).textContent(),'—');
        assert.equal(await page.evaluate(()=>window.cambiosCantidad),5);
        assert(JSON.parse(await page.locator('[id$="facturasJson"]').inputValue()).every(f=>f.ClienteFactura===f.ClienteFactura.toUpperCase()));
        await page.evaluate(()=>{document.querySelector('.venta-electronica-datos').dataset.fechaVentaControl='fechaVenta';window.$find=()=>({get_selectedDate:()=>new Date(2026,7,15)});});
        await page.locator('[data-factura-nueva]').click();
        assert.equal(await page.locator('[data-campo="FechaEmision"]').inputValue(),'2026-08-15');
        await page.locator('[data-factura-cerrar]').click();
        const layout = await page.evaluate(() => {
            const a = document.querySelector('.venta-electronica-datos').getBoundingClientRect();
            const b = document.querySelector('[id$="pnlRequisitos"]').getBoundingClientRect();
            return { correcto: a.right <= b.left, overflow: document.documentElement.scrollWidth > innerWidth };
        });
        assert(layout.correcto && !layout.overflow);
        if (process.argv[4]) await page.screenshot({ path: path.join(process.argv[4], 'facturacion.png'), fullPage: true });
        console.log('PASS: Facturas: fecha de venta, orden de campos, cálculo, alta, edición por fila y distribución sin desbordamiento.');
        await page.setContent(shell('<main class="app-content"><section class="main-card-service sales-service-card"><div class="sales-service-layout"><div class="sales-service-config">'+fixture(true)+'</div></div></section></main>'));
        await page.addScriptTag({ content: js });
        const tarjetas = await page.locator('.paquete-requisito').evaluateAll(els => els.map(el => {
            const r=el.getBoundingClientRect();return {width:r.width,top:r.top};
        }));
        assert.equal(tarjetas.length,6);
        assert(tarjetas.every(r=>r.width>250));
        assert.equal(new Set(tarjetas.map(r=>r.top)).size,2);
        assert(await page.locator('.venta-electronica-datos').evaluate(el=>el.clientWidth>el.parentElement.clientWidth*.9));
        await page.locator('[id$="cargarArchivo"]').evaluate(el=>{
            const wrapper=document.createElement('span');el.parentNode.insertBefore(wrapper,el);wrapper.appendChild(el);
            el.addEventListener('click',()=>{window.solicitudesPdf=(window.solicitudesPdf||0)+1;});
        });
        await page.locator('input[type="file"][id$="_archivo"]').setInputFiles({name:'prueba.pdf',mimeType:'application/pdf',buffer:Buffer.from('%PDF-1.4\nPrueba')});
        assert.equal(await page.evaluate(()=>window.solicitudesPdf),1);
        await page.locator('[data-requisito="emision"]').fill('001');
        await page.locator('[data-requisito="establecimiento"]').fill('002');
        await page.locator('[data-requisito="secuencia"]').fill('000001');
        await page.locator('[data-requisito="firma"] input').check();
        await page.locator('[data-requisito="clave"] input').check();
        for (const key of ['emision','establecimiento','secuencia','firma','clave'])
            assert((await page.locator('[data-cumplido="'+key+'"]').textContent()).includes('Sí'));
        await page.locator('[data-requisito="emision"]').fill('');
        assert.equal(await page.locator('[data-cumplido="emision"]').textContent(), 'N/A');
        await page.locator('[data-requisito="clave"] input').uncheck();
        assert.equal(await page.locator('[data-cumplido="clave"]').textContent(), 'N/A');
        await page.locator('[data-requisito="firma"] input').uncheck();
        for(const tipo of ['firma','clave']) {
            await page.locator('[data-archivo="'+tipo+'"]').evaluate((el,nombre)=>{el.textContent=nombre;el.dispatchEvent(new Event('change',{bubbles:true}));},tipo==='firma'?'firma.p12':'clave.txt');
            assert((await page.locator('[data-cumplido="'+tipo+'"]').textContent()).includes('Sí'));
            assert.equal(await page.locator('[data-requisito="'+tipo+'"] input').isChecked(),false);
        }
        if (process.argv[4]) await page.screenshot({ path: path.join(process.argv[4], 'paquete.png'), fullPage: true });
        await page.setViewportSize({ width: 430, height: 900 });
        assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
        console.log('PASS: Paquete: tarjetas de ancho completo en el formulario real de 12 columnas, dos filas compactas, Sí automático y móvil sin desbordamiento.');
        const fePage=fs.readFileSync(path.join(root,'GestionTributaria/FacturacionElectronica.aspx'),'utf8');
        const launch=fePage.match(/<asp:Panel ID="pnlRequisitosPaquete"[\s\S]*?<\/asp:Panel>/)[0];
        const popup=launch.replace(/<asp:Panel[^>]*>/,'<div class="paquete-requisitos-launch">').replace('</asp:Panel>','</div>')
            .replace(/<crm:VentaElectronicaDatos[^>]*\/>/,fixture(true))
            .replace(/<asp:Label[^>]*\/>/g,'')
            .replace(/<asp:Button([^>]+)\/>/g,'<input type="button"$1/>').replace(/\bText=/g,'value=').replace(/\bCssClass=/g,'class=');
        await page.setViewportSize({ width: 1400, height: 1000 });
        await page.setContent(shell('<div id="fePage"><div class="fe-service-tools"><div class="fe-credentials-launch"><button type="button">Ver datos de acceso</button></div>'+popup+'</div></div>'));
        const herramientas=await page.locator('.fe-service-tools').evaluate(el=>{
            const r=el.getBoundingClientRect(),b=el.querySelector('.paquete-requisitos-launch').getBoundingClientRect();
            return Math.abs(r.right-b.right)<2 && b.left>el.querySelector('.fe-credentials-launch').getBoundingClientRect().right+12;
        });
        assert(herramientas);
        await page.addScriptTag({content:js});
        assert.equal(await page.locator('.paquete-requisitos-grid').isVisible(),false);
        await page.getByRole('button',{name:'Ver requisitos',exact:true}).click();
        assert(await page.locator('.paquete-requisitos-grid').isVisible());
        await page.locator('[data-requisito="emision"]').fill('003');
        await page.locator('[data-requisito="clave"] input').check();
        assert.equal(await page.getByRole('button',{name:'Guardar requisitos',exact:true}).count(),1);
        assert((await page.locator('[data-cumplido="clave"]').textContent()).includes('Sí'));
        assert.equal(await page.locator('[data-factura-nueva],.ve-tabla').count(),0);
        assert(await page.locator('.paquete-ventana').evaluate(el=>el.clientHeight<600 && el.scrollWidth<=el.clientWidth));
        if(process.argv[4])await page.screenshot({path:path.join(process.argv[4],'paquete-popup.png')});
        await page.getByRole('button',{name:'Cerrar',exact:true}).click();
        assert.equal(await page.locator('.paquete-requisitos-grid').isVisible(),false);
        console.log('PASS: Servicio al Cliente: requisitos ocultos hasta abrir el popup, sin botón ni tabla de información del cliente.');
        const history=fs.readFileSync(path.join(root,'GestionTributaria/HistorialCliente.ascx'),'utf8');
        let historyFixture=history.replace(/<%@[^%]*%>/g,'').replace(/<asp:GridView[\s\S]*?<\/asp:GridView>/g,'<table><tr><td>Registro de prueba</td></tr></table>')
            .replace(/<asp:Panel[^>]*>/g,'<div class="hc-overlay">').replace(/<\/asp:Panel>/g,'</div>')
            .replace(/<asp:HiddenField[^>]*\/>/g,'<input type="hidden" id="hfHistorialAbierto" value="1"/>')
            .replace(/<%= hfHistorialAbierto.ClientID %>/g,'hfHistorialAbierto')
            .replace(/<asp:Label[^>]*\/>/g,'').replace(/<asp:Button[^>]*\/>/g,'').replace(/<%[\s\S]*?%>/g,'');
        assert(!history.includes('HeaderText="Descarga"'));
        await page.setContent(shell('<style>body{height:2400px}</style><div id="pagina-scroll" style="height:200px;overflow:auto"><div style="height:1200px">Contenido de prueba</div></div><form id="historial-form">'+historyFixture+'</form>'));
        await page.evaluate(()=>{window.postbacksHistorial=0;document.getElementById('historial-form').addEventListener('submit',e=>{e.preventDefault();window.postbacksHistorial++;});window.scrollTo(0,400);document.getElementById('pagina-scroll').scrollTop=240;});
        const sections=page.locator('.hc-section');
        assert.equal(await sections.count(),2);
        assert.deepEqual(await sections.locator(':scope>summary').allTextContents(),['Historial de órdenes','Historial de correos']);
        for(const section of await sections.all())assert.equal(await section.evaluate(el=>el.open),false);
        await sections.nth(0).locator('summary').click();
        assert(await sections.nth(0).locator('table').isVisible());
        assert.equal(await sections.nth(1).locator('table').isVisible(),false);
        await sections.nth(1).locator('summary').click();
        assert(await sections.nth(1).locator('table').isVisible());
        assert.equal(await page.getByRole('button',{name:'Cerrar',exact:true}).count(),1);
        await page.getByRole('button',{name:'Cerrar',exact:true}).click();
        assert.equal(await page.locator('.hc-overlay').isVisible(),false);
        assert.equal(await page.locator('#hfHistorialAbierto').inputValue(),'0');
        assert.deepEqual(await page.evaluate(()=>({postbacks:window.postbacksHistorial,y:window.scrollY,panel:document.getElementById('pagina-scroll').scrollTop})),{postbacks:0,y:400,panel:240});
        console.log('PASS: Historial: dos desplegables inicialmente cerrados y cada lista se abre de forma independiente.');
        console.log('PASS: Una sola X superior cierra el historial sin postback ni cambios de desplazamiento; tabla sin descarga y requisitos alineados a la derecha.');
        for(const service of ['Paquete de facturación','Facturación electrónica','Firma electrónica']) {
            await page.setContent(shell('<div id="fePage"><h1 class="fe-service-title">'+service+'<span class="fe-title-client">CLIENTE DE PRUEBA</span></h1></div>'));
            assert(await page.locator('.fe-title-client').isVisible());
            assert(await page.locator('.fe-title-client').evaluate(el=>el.getBoundingClientRect().left>el.parentElement.getBoundingClientRect().left));
        }
        for(const name of ['FacturacionElectronica.aspx','firmaelectronica.aspx']) {
            const servicePage=fs.readFileSync(path.join(root,'GestionTributaria',name),'utf8');
            assert(servicePage.includes('ID="lblClienteGestion" runat="server" Visible="false"'));
            assert(servicePage.indexOf('ID="pnlRetornos"')<servicePage.indexOf('<section class="fe-panel fe-filters"'));
            assert(servicePage.indexOf('<section class="fe-panel fe-filters"')<servicePage.indexOf('<header class="fe-header"'));
            assert(servicePage.indexOf('<header class="fe-header"')<servicePage.indexOf('<crm:DatosAccesoEfact'));
            assert(servicePage.indexOf('<crm:DatosAccesoEfact')<servicePage.indexOf('ID="pnlGestion"'));
            assert(servicePage.includes('Value="10">En gestión</asp:ListItem>') && servicePage.includes('Value="10-GESTION">Pendiente</asp:ListItem>'));
        }
        console.log('PASS: El nombre del cliente acompaña el título de los tres servicios.');
        let acceso=fs.readFileSync(path.join(root,'GestionTributaria/DatosAccesoEfact.ascx'),'utf8').replace(/<%@[^%]*%>/g,'');
        acceso=acceso.replace(/<asp:HyperLink([^>]+)\/>/g,'<a$1 href="https://example.invalid/">Plataforma de prueba</a>')
            .replace(/<asp:Label([^>]+)\/>/g,'<span$1></span>').replace(/\bCssClass=/g,'class=').replace(/\bID=/g,'id=');
        await page.setContent(shell(acceso));
        await page.locator('[data-pass]').evaluate(el=>{el.dataset.pass='clave-de-prueba';el.textContent='••••••••';});
        await page.locator('.fe-credentials-open').click();
        assert.equal(await page.locator('.fe-credential-col').count(),3);
        assert(await page.locator('.fe-credentials-dialog').evaluate(el=>el.clientWidth>750 && el.scrollWidth<=el.clientWidth));
        await page.locator('[data-toggle-pass]').click();
        assert.equal(await page.locator('[data-pass]').textContent(),'clave-de-prueba');
        await page.keyboard.press('Escape');
        await page.locator('.fe-credentials-open').click();
        assert.equal(await page.locator('[data-pass]').textContent(),'••••••••');
        if(process.argv[4])await page.screenshot({path:path.join(process.argv[4],'acceso.png')});
        await page.setViewportSize({width:430,height:900});
        assert(await page.locator('.fe-credentials-dialog').evaluate(el=>el.scrollWidth<=el.clientWidth));
        await page.locator('.fe-credentials-close').click();
        assert.equal(await page.locator('.fe-credentials-dialog').isVisible(),false);
        assert(fePage.includes('<crm:DatosAccesoEfact'));
        assert(fs.readFileSync(path.join(root,'GestionTributaria/firmaelectronica.aspx'),'utf8').includes('<crm:DatosAccesoEfact'));
        console.log('PASS: Acceso compartido por los tres servicios: tres campos, revelar/ocultar contraseña, cierre con X/Escape y adaptación móvil.');
        await page.setViewportSize({ width: 1400, height: 1000 });
        await page.setContent(shell('<div id="test_pnlFirmaEleccion" class="firma-eleccion" data-tipo="NATURAL"><section class="firma-opcion" data-firma-tipo="NATURAL"><h3>Persona natural</h3><ul><li>Requisitos naturales</li></ul></section><section class="firma-opcion" data-firma-tipo="EMPRESA"><h3>Persona jurídica</h3><ul><li>Requisitos de persona jurídica</li></ul></section></div><table id="test_rdgRequisitos"><tr><td><input type="radio" name="req"/>Sí</td><td><input type="radio" name="req"/>N/A</td></tr></table>'));
        await page.addScriptTag({ content: 'window.cargas=[];window.Sys={Application:{add_load:fn=>cargas.push(fn)}};' });
        await page.addScriptTag({ content: js });
        assert.equal(await page.locator('[data-firma-tipo="NATURAL"] #test_rdgRequisitos').count(),1);
        await page.evaluate(()=>{document.getElementById('test_pnlFirmaEleccion').dataset.tipo='EMPRESA';cargas.forEach(fn=>fn());});
        assert.equal(await page.locator('[data-firma-tipo="EMPRESA"] #test_rdgRequisitos').count(),1);
        assert.equal(await page.locator('.firma-opcion.is-active').count(),1);
        console.log('PASS: Firma: ambas tarjetas disponibles y controles de requisitos activos únicamente en la categoría elegida.');
        await page.setContent('<style>body{height:3000px}#panel{height:180px;overflow:auto;margin-top:500px}#interior{height:1000px}</style><div id="panel"><div id="interior"><input id="siguiente" value="Siguiente campo"/></div></div>');
        await page.addScriptTag({ content: 'window.inicios=[];window.finales=[];window.Sys={WebForms:{PageRequestManager:{getInstance:()=>({add_beginRequest:fn=>inicios.push(fn),add_endRequest:fn=>finales.push(fn)})}}};' });
        await page.addScriptTag({ content: fs.readFileSync(path.join(root,'Scripts/clientes-navegacion.js'),'utf8') });
        await page.evaluate(()=>{
            window.scrollTo(0,400);document.getElementById('panel').scrollTop=200;
            document.getElementById('siguiente').focus({preventScroll:true});inicios.forEach(fn=>fn());
            document.getElementById('interior').innerHTML='<input id="siguiente" value="Siguiente campo"/>';
            window.scrollTo(0,0);document.getElementById('panel').scrollTop=0;finales.forEach(fn=>fn());
        });
        await page.waitForFunction(()=>document.activeElement.id==='siguiente' && window.scrollY===400 && document.getElementById('panel').scrollTop===200);
        console.log('PASS: Clientes: el reemplazo del formulario conserva el foco y el desplazamiento de la página y del panel.');
        const cliente=fs.readFileSync(path.join(root,'Mantenimientos/Clientes.aspx'),'utf8');
        const begin=cliente.indexOf('function updateTabs('), end=cliente.indexOf('</script>',begin);
        const tabs=cliente.slice(begin,end).replace(/<%= hdnPasoCliente.ClientID %>/g,'pasoTest');
        await page.setContent('<input type="hidden" id="pasoTest"/><nav class="crm-reference-tabs"><button class="crm-reference-tab" data-reference-tab="informacion-general" onclick="window.activa=\'general\'">General</button><button class="crm-reference-tab" data-reference-tab="credenciales" onclick="window.activa=\'credenciales\'">Credenciales</button></nav>');
        await page.addScriptTag({content:'window.activa="persona-natural";'+tabs});
        await page.evaluate(()=>updateTabs('sec-informacion-general',1,true));
        assert.equal(await page.evaluate(()=>window.activa),'persona-natural');
        await page.evaluate(()=>updateTabs('sec-credenciales',2));
        assert.equal(await page.evaluate(()=>window.activa),'credenciales');
        console.log('PASS: Clientes: un postback de contactos conserva la pestaña actual y la navegación explícita sigue funcionando.');
    } finally { await browser.close(); }
}
main().catch(error => { console.error(error); process.exitCode = 1; });
