'use strict';
const fs = require('fs');
const path = require('path');
const assert = require('assert').strict;
const { chromium } = require(process.argv[3] || 'playwright');
const root = process.argv[2] || path.resolve(__dirname, '..');

async function main() {
    const source = fs.readFileSync(path.join(root, 'GestionTributaria/VentaElectronicaDatos.ascx'), 'utf8');
    const start = source.indexOf('<asp:Panel ID="facturacion"');
    const content = source.slice(start, source.lastIndexOf('</asp:Panel>') + '</asp:Panel>'.length)
        .replace(/<asp:Panel[^>]*>/g, '<div class="venta-facturas">').replace(/<\/asp:Panel>/g, '</div>')
        .replace(/<asp:HiddenField[^>]*\/>/g, '<input type="hidden" id="test_facturasJson" value="[]"/>');
    const html = '<!doctype html><html><head><style>' + fs.readFileSync(path.join(root, 'Content/venta-electronica-datos.css'), 'utf8')
        + '</style></head><body><form><input id="borrador" value="datos sin guardar"/><section class="venta-electronica-datos" data-consulta-identificacion="/GestionTributaria/ConsultaIdentificacion.ashx"'
        + ' data-contexto=\'{"FechaEmision":"2026-10-20","Asesor":"PRUEBA","SistemaFacturacion":"EFACT","ClienteNumeros":"CLIENTE LOCAL"}\'>'
        + content + '</section></form></body></html>';
    const browser = await chromium.launch({ headless: true, channel: 'msedge' });
    try {
        const page = await browser.newPage({ viewport: { width: 1400, height: 1000 } });
        const requests = [], responses = new Map();
        await page.route('https://crm.test/**', async route => {
            const url = new URL(route.request().url());
            if (!url.pathname.endsWith('ConsultaIdentificacion.ashx')) return route.fulfill({ contentType: 'text/html', body: html });
            const id = url.searchParams.get('identificacion'); requests.push(id);
            const response = responses.get(id) || { Nombre: '', Mensaje: 'No se encontró el nombre. Puede ingresarlo manualmente.' };
            if (response.delay) await new Promise(resolve => setTimeout(resolve, response.delay));
            try { await route.fulfill({ status: response.status || 200, contentType: 'application/json', body: JSON.stringify(response) }); }
            catch (error) { if (!/closed|intercept|abort/i.test(error.message)) throw error; }
        });
        await page.goto('https://crm.test/facturacion');
        let navigations = 0; page.on('framenavigated', frame => { if (frame === page.mainFrame()) navigations++; });
        await page.evaluate(() => {
            window.submits = 0;
            document.querySelector('form').addEventListener('submit', event => { event.preventDefault(); window.submits++; });
        });
        await page.addScriptTag({ content: fs.readFileSync(path.join(root, 'Scripts/venta-electronica-datos.js'), 'utf8') });
        const id = page.locator('[data-campo="Ruc"]'), name = page.locator('[data-campo="ClienteFactura"]');
        const status = page.locator('[data-identificacion-estado]');
        const open = () => page.locator('[data-factura-nueva]').click();
        const close = () => page.locator('[data-factura-cerrar]').click();
        const waitName = value => page.waitForFunction(value => document.querySelector('[data-campo="ClienteFactura"]').value === value, value);
        responses.set('1712345678', { Nombre: 'PERSONA DE PRUEBA', Mensaje: 'Nombre consultado.' });
        await open(); await id.fill('1712345678'); await waitName('PERSONA DE PRUEBA');
        assert.deepEqual(requests, ['1712345678']);
        await id.focus(); await id.blur(); await page.waitForTimeout(120);
        assert.equal(requests.length, 1);
        console.log('PASS: Cédula autocompleta el nombre y perder el foco no duplica la consulta.');

        await close(); await open();
        responses.set('1712345678001', { Nombre: 'PERSONA CON RUC', Mensaje: 'Nombre consultado.' });
        const beforeRuc = requests.length;
        await id.pressSequentially('1712345678001', { delay: 20 }); await waitName('PERSONA CON RUC');
        assert.deepEqual(requests.slice(beforeRuc), ['1712345678001']);
        console.log('PASS: Al escribir 13 dígitos consulta el RUC completo, sin consultar antes la cédula parcial.');

        await page.evaluate(() => { window.AbortController = undefined; });
        responses.set('1799999999001', { Nombre: 'RESULTADO ANTERIOR', Mensaje: 'Nombre consultado.', delay: 600 });
        responses.set('1760013210001', { Nombre: 'ENTIDAD ACTUAL', Mensaje: 'Nombre consultado.' });
        await id.fill('1799999999001'); await id.blur();
        await page.waitForFunction(() => document.querySelector('[data-identificacion-estado]').textContent.includes('Consultando'));
        await id.fill('1760013210001'); await id.blur(); await waitName('ENTIDAD ACTUAL');
        await page.waitForTimeout(700); assert.equal(await name.inputValue(), 'ENTIDAD ACTUAL');
        console.log('PASS: Una respuesta atrasada no reemplaza el nombre de otro RUC, incluso sin AbortController.');

        responses.set('1799999999001', { Nombre: 'NO SOBRESCRIBIR', Mensaje: 'Nombre consultado.', delay: 350 });
        await id.fill('1799999999001'); await id.blur(); await name.fill('NOMBRE MANUAL');
        await page.waitForTimeout(450); assert.equal(await name.inputValue(), 'NOMBRE MANUAL');
        const afterManual = requests.length;
        await id.focus(); await id.blur(); await page.waitForTimeout(450);
        assert.equal(await name.inputValue(), 'NOMBRE MANUAL'); assert.equal(requests.length, afterManual);
        console.log('PASS: La consulta respeta un nombre escrito manualmente mientras llega la respuesta.');

        responses.set('1700000000001', { status: 503 });
        await id.fill('1700000000001'); await id.blur();
        await page.waitForFunction(() => document.querySelector('[data-identificacion-estado]').textContent.includes('manualmente'));
        await name.fill('CLIENTE MANUAL'); await page.locator('[data-campo="Concepto"]').fill('Servicio de prueba');
        await page.locator('[data-factura-guardar]').click();
        assert.equal(JSON.parse(await page.locator('[id$="facturasJson"]').inputValue())[0].ClienteFactura, 'CLIENTE MANUAL');
        console.log('PASS: Si el proveedor falla, permite guardar el nombre manualmente.');

        const beforeEdit = requests.length;
        await page.locator('[data-facturas-filas] tr').click(); await id.focus(); await id.blur(); await page.waitForTimeout(700);
        assert.equal(await name.inputValue(), 'CLIENTE MANUAL'); assert.equal(requests.length, beforeEdit);
        await close(); await open(); await id.fill('1234'); await id.blur(); await page.waitForTimeout(700);
        assert.equal(requests.length, beforeEdit);
        console.log('PASS: Conserva nombres guardados al editar y no consulta identificaciones incompletas.');

        await id.fill('1712345678002'); await id.blur();
        await page.waitForFunction(() => document.querySelector('[data-identificacion-estado]').textContent.includes('No se encontró'));
        assert.equal(await name.inputValue(), ''); assert(await name.isEditable());
        await id.fill('1799999999001'); await id.blur(); await close(); await open();
        await page.waitForTimeout(450); assert.equal(await name.inputValue(), ''); assert.equal(await status.textContent(), '');
        assert.equal(navigations, 0); assert.equal(await page.evaluate(() => window.submits), 0);
        assert.equal(await page.locator('#borrador').inputValue(), 'datos sin guardar');
        console.log('PASS: Sin resultados o al cerrar el modal no deja nombres antiguos; no recarga ni envía el formulario.');
    } finally { await browser.close(); }
}
main().catch(error => { console.error(error); process.exitCode = 1; });
