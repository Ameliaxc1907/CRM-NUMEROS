'use strict';
const fs = require('fs');
const path = require('path');
const assert = require('assert').strict;
const { chromium } = require(process.argv[3] || 'playwright');
const root = process.argv[2] || path.resolve(__dirname, '..');

function render(source) {
    return source.replace(/<%[\s\S]*?%>/g, '')
        .replace(/<asp:Repeater\b[\s\S]*?<\/asp:Repeater>/g, '')
        .replace(/<asp:(?:Panel|UpdatePanel)\b([^>]*)>/g, '<div$1>')
        .replace(/<\/asp:(?:Panel|UpdatePanel)>/g, '</div>')
        .replace(/<\/?ContentTemplate>/g, '')
        .replace(/<asp:HiddenField\b([^>]*?)\/>/g, '<input type="hidden"$1/>')
        .replace(/<asp:DropDownList\b([^>]*)>/g, '<select$1>').replace(/<\/asp:DropDownList>/g, '</select>')
        .replace(/<asp:ListItem\b([^>]*)>/g, '<option$1>').replace(/<\/asp:ListItem>/g, '</option>')
        .replace(/<asp:TextBox\b([^>]*?)(?:\/>|><\/asp:TextBox>)/g, '<textarea$1></textarea>')
        .replace(/<asp:Button\b([^>]*?)\/>/g, '<input type="submit"$1/>')
        .replace(/<asp:Label\b[^>]*?Text="([^"]*)"[^>]*\/>/g, '<span>$1</span>')
        .replace(/<asp:Label\b([^>]*?)\/>/g, '<span$1></span>')
        .replace(/\bCssClass=/g, 'class=').replace(/\bText=/g, 'value=')
        .replace(/\bOnClientClick=/g, 'onclick=').replace(/\brunat="server"/g, '')
        .replace(/\bID="([^"]+)"/g, 'id="test_$1"');
}

async function main() {
    const browser = await chromium.launch({ headless: true, channel: 'msedge' });
    try {
        const page = await browser.newPage({ viewport: { width: 1400, height: 1000 } });
        const js = fs.readFileSync(path.join(root, 'Scripts/servicio-cliente-gestion.js'), 'utf8');
        const css = fs.readFileSync(path.join(root, 'Content/servicio-cliente-gestion.css'), 'utf8');
        for (const [service, file] of [['Facturación', 'FacturacionElectronica.aspx'], ['Firma', 'firmaelectronica.aspx'], ['Paquetes', 'FacturacionElectronica.aspx']]) {
            const source = fs.readFileSync(path.join(root, 'GestionTributaria', file), 'utf8');
            const buttons = source.match(/<button ID="btnObservaciones"[^>]*>[\s\S]*?<\/button>/)[0]
                + source.match(/<asp:Button ID="btnAbrirDevolucion"[^>]*\/>/)[0];
            const returnModal = source.slice(source.indexOf('<asp:HiddenField ID="hfDevolucionAbierta"'), source.indexOf('<div id="feCorreoModal"'));
            const observations = source.slice(source.indexOf('<div id="feObservacionModal"'), source.indexOf('<crm:HistorialCliente ID="historialCliente"'));
            assert(!returnModal.includes('Guardar observación'));
            assert(observations.includes('UpdateMode="Conditional"') && observations.includes('Server.HtmlEncode'));
            const styles = source.match(/<style>([\s\S]*?)<\/style>/)[1];
            await page.setContent('<style>' + styles + css + 'body{height:3000px}#scroller{margin-top:450px;height:350px;overflow:auto}</style>'
                + '<main id="fePage"><form><div id="scroller"><div style="height:400px"></div><input id="draft" value="datos sin guardar"/><input id="evidence" type="file"/>'
                + render(buttons) + '<div style="height:1000px"></div></div>' + render(returnModal + observations) + '</form></main>');
            await page.locator('#evidence').setInputFiles({ name: 'evidencia.txt', mimeType: 'text/plain', buffer: Buffer.from('Evidencia local') });
            await page.evaluate(() => {
                window.submits = 0;
                document.querySelector('form').addEventListener('submit', event => { event.preventDefault(); window.submits++; });
                document.getElementById('test_btnObservaciones').dataset.permiteObservacion = '1';
                document.getElementById('test_ddlComercialDevolucion').innerHTML = '<option value="0">Todos</option>';
                document.getElementById('scroller').scrollTop = 280;
                window.scrollTo(0, 300);
            });
            await page.addScriptTag({ content: js });
            const position = () => page.evaluate(() => [scrollX, scrollY, document.getElementById('scroller').scrollTop]);
            const before = await position();
            await page.locator('#test_btnAbrirDevolucion').click();
            assert.equal(await page.locator('#test_hfDevolucionAbierta').inputValue(), '1');
            assert(await page.locator('#test_pnlDevolucion').isVisible());
            assert.deepEqual(await position(), before);
            await page.locator('#test_txtMotivoDevolucion').fill('Motivo de prueba');
            await page.locator('#test_btnCancelarDevolucion').click();
            assert.equal(await page.locator('#test_hfDevolucionAbierta').inputValue(), '0');
            assert.deepEqual(await position(), before);
            await page.locator('#test_btnAbrirDevolucion').click();
            await page.keyboard.press('Escape');
            assert(!(await page.locator('#test_pnlDevolucion').isVisible()));
            await page.locator('#test_btnObservaciones').click();
            await page.locator('#test_txtObservacionVenta').fill('Borrador de observación');
            assert(await page.locator('.fe-observation-history').isVisible());
            await page.locator('.fe-observation-close').click();
            assert.deepEqual(await position(), before);
            await page.locator('#test_btnObservaciones').click();
            assert.equal(await page.locator('#test_txtObservacionVenta').inputValue(), 'Borrador de observación');
            await page.keyboard.press('Escape');
            assert.equal(await page.evaluate(() => window.submits), 0);
            assert.equal(await page.locator('#draft').inputValue(), 'datos sin guardar');
            assert.equal(await page.locator('#evidence').evaluate(input => input.files.length), 1);
            assert.deepEqual(await position(), before);
            console.log('PASS: ' + service + ': devolver, cancelar y observaciones sin envío ni salto; datos, adjuntos y borrador conservados.');
        }
    } finally { await browser.close(); }
}
main().catch(error => { console.error(error); process.exitCode = 1; });
