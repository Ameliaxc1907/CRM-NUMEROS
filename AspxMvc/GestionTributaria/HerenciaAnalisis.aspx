<%@ Page Title="Análisis - Declaración de Herencias" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="HerenciaAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.HerenciaAnalisis" MaintainScrollPositionOnPostBack="true" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .herencia-page { max-width:1580px;margin:10px auto 40px;padding:0 16px;font-family:'Segoe UI',sans-serif;color:#0f172a; }
        .herencia-page .h-header,.herencia-page .h-card { background:#fff;border:1px solid #cce4f5;border-radius:8px;margin-bottom:16px;box-shadow:0 3px 12px rgba(2,132,199,.05); }
        .herencia-page .h-header { border-top:4px solid #0284c7;padding:14px 20px;display:flex;justify-content:space-between;gap:14px;flex-wrap:wrap; }
        .herencia-page h1 { font-size:1.4rem;color:#075985;font-weight:800;margin:0 0 8px; }
        .herencia-page h2 { font-size:1.05rem;color:#075985;margin:0 0 16px; }
        .herencia-page .h-subtitle { color:#0284c7;font-size:.74rem;font-weight:700;letter-spacing:.08em; }
        .herencia-page .h-card { padding:18px 20px; }
        .herencia-page summary { font-weight:700;color:#075985;cursor:pointer;padding:4px 0; }
        .herencia-page details[open] summary { margin-bottom:16px; }
        .herencia-page .h-grid { display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:14px; }
        .herencia-page .h-field { display:flex;flex-direction:column;gap:5px;font-size:.84rem;font-weight:600; }
        .herencia-page input:not([type=checkbox]),.herencia-page select { border:1px solid #cbd5e1;border-radius:6px;padding:8px 10px;font:inherit;min-width:0;background:#fff; }
        .herencia-page input[readonly] { background:#f1f5f9; }
        .herencia-page .h-actions { display:flex;gap:8px;flex-wrap:wrap;align-items:center;margin:14px 0; }
        .herencia-page .h-btn { background:#0284c7;color:#fff;border:1px solid #0369a1;border-radius:6px;padding:7px 15px;font-size:.84rem;font-weight:600;cursor:pointer;text-decoration:none; }
        .herencia-page .h-btn-secondary { background:#fff;color:#075985;border-color:#cbd5e1; }
        .herencia-page .h-btn:disabled { opacity:.5;cursor:default; }
        .herencia-page .h-table-wrap { overflow-x:auto;margin-top:12px; }
        .herencia-page table { width:100%;border-collapse:collapse;font-size:.82rem; }
        .herencia-page th { background:#f0f9ff;color:#075985;text-align:left;white-space:nowrap; }
        .herencia-page td,.herencia-page th { padding:10px;border-bottom:1px solid #e2e8f0; }
        .herencia-page .h-total { text-align:right;font-weight:700;color:#075985;margin-top:12px; }
        .herencia-page .h-note { color:#64748b;font-size:.84rem;margin-top:10px; }
        .herencia-page .h-state { border-radius:6px;padding:6px 10px;background:#f0f9ff;color:#075985;font-weight:600;align-self:center; }
        .herencia-page dialog { width:min(850px,95vw);max-height:90vh;overflow:auto;border:1px solid #cce4f5;border-top:4px solid #0284c7;border-radius:8px;padding:24px;color:#0f172a; }
        .herencia-page dialog::backdrop { background:rgba(15,23,42,.45); }
        .herencia-page [hidden] { display:none!important; }
        .herencia-page .alert:empty { display:none; }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="herencia-page" id="herenciaPage">
        <asp:HiddenField ID="hfDocumento" runat="server" />
        <asp:HiddenField ID="hfConfiguracion" runat="server" />
        <asp:HiddenField ID="hfSoloLectura" runat="server" Value="1" />
        <div class="h-header">
            <div><span class="h-subtitle">GESTIÓN TRIBUTARIA / ANÁLISIS</span><h1>DECLARACIÓN DE HERENCIAS</h1>
                <asp:Label ID="lblCliente" runat="server" /> · Identificación: <asp:Label ID="lblRuc" runat="server" /> · Venta #<asp:Label ID="lblVenta" runat="server" />
            </div><asp:Label ID="lblEstado" runat="server" CssClass="h-state" />
        </div>
        <asp:Label ID="lblMensaje" runat="server" role="status" />
        <div class="h-actions">
            <a class="h-btn h-btn-secondary" href="PrincipalFlujo.aspx">Volver a Análisis</a>
            <asp:Button ID="btnGuardar" runat="server" Text="GUARDAR AVANCE" CssClass="h-btn" OnClick="btnGuardar_Click" OnClientClick="return window.herenciaPreparar(false);" />
            <asp:Button ID="btnFinalizar" runat="server" Text="FINALIZAR SERVICIO Y AVANZAR PROCESO" CssClass="h-btn" OnClick="btnFinalizar_Click" OnClientClick="return window.herenciaPreparar(true);" />
        </div>
        <div class="h-card">
            <label class="h-field" for="hModalidad">Modalidad<select id="hModalidad" aria-label="Modalidad"><option value="HERENCIA">HERENCIA</option><option value="DONACION">DONACIÓN</option></select></label>
            <p class="h-note">Guarde el avance antes de salir. El caso permanece abierto hasta registrar la declaración realizada en el SRI.</p>
        </div>
        <details class="h-card" open><summary id="hDatosTitulo">Datos del Fallecido</summary><div class="h-grid" id="hDatos"></div></details>
        <details class="h-card" open><summary>Ingresos de herencias, legados o donaciones</summary><div id="hIngresos"></div>
            <div class="h-grid" id="hInfoIngresos"></div><div class="h-total">Monto total de porción recibida: <output id="hTotalIngresos"></output></div>
        </details>
        <details class="h-card"><summary>Deducibles</summary><div id="hDeducibles"></div>
            <div class="h-grid" id="hInfoDeudas"></div><div class="h-total">Monto total deducible: <output id="hTotalDeducibles"></output></div>
        </details>
        <details class="h-card"><summary>Exenciones</summary><div id="hExenciones"></div></details>
        <div class="h-card"><h2>Liquidación / cálculo</h2><div class="h-grid" id="hLiquidacion"></div><p id="hAvisoCalculo" class="h-note" role="status"></p></div>
        <details class="h-card" open><summary>Declaración en el SRI</summary>
            <label><input type="checkbox" id="hDeclarado" /> Confirmo que la declaración fue realizada en el SRI</label>
            <div class="h-grid" id="hSriDatos" hidden style="margin-top:14px">
                <label class="h-field">Fecha de declaración<input type="date" id="hFechaSri" /></label>
                <label class="h-field">Número de declaración / comprobante<input type="text" id="hComprobanteSri" maxlength="500" /></label>
            </div><p class="h-note">Registre el comprobante de la declaración presentada. Esta pantalla no envía información al SRI.</p>
        </details>
        <dialog id="hDialogo" aria-labelledby="hDialogoTitulo"><h2 id="hDialogoTitulo"></h2><div class="h-grid" id="hFilaCampos"></div>
            <p id="hFilaError" class="alert alert-danger" role="alert" hidden></p>
            <div class="h-actions"><button type="button" id="hFilaGuardar" class="h-btn">Guardar fila</button><button type="button" id="hFilaCancelar" class="h-btn h-btn-secondary">Cancelar</button></div>
        </dialog>
    </div>
    <script>
    (function () {
        'use strict';
        const root = document.getElementById('herenciaPage');
        const payload = document.getElementById('<%= hfDocumento.ClientID %>');
        const config = JSON.parse(document.getElementById('<%= hfConfiguracion.ClientID %>').value || '{}');
        if (!config.Campos) return;
        const readOnly = document.getElementById('<%= hfSoloLectura.ClientID %>').value === '1';
        let doc;
        try { doc = JSON.parse(payload.value || '{}'); } catch (_) { doc = {}; }
        doc.Datos = doc.Datos || {}; doc.Tablas = doc.Tablas || {}; doc.Modalidad = doc.Modalidad || 'HERENCIA';
        const byId = id => document.getElementById(id);
        const money = value => value == null ? 'Pendiente' : Number(value).toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        const numeric = field => ['money','percent','integer'].includes(field.Tipo);
        const today = new Date();
        const maxDate = today.getFullYear() + '-' + String(today.getMonth()+1).padStart(2,'0') + '-' + String(today.getDate()).padStart(2,'0');
        let dirty = false, editing = null;
        function element(tag, text, className) { const e = document.createElement(tag); if (text != null) e.textContent = text; if (className) e.className = className; return e; }
        function fieldControl(field, value, parent, prefix) {
            const label = element('label', null, 'h-field'); label.dataset.field = field.Nombre;
            label.appendChild(element('span', field.Etiqueta));
            const options = field.Opciones || (field.Tipo === 'sino' ? ['SI','NO'] : field.Tipo === 'representante' ? ['NINGUNO','TUTOR','CURADOR','APODERADO'] : null);
            const input = element(options ? 'select' : 'input'); input.id = prefix + field.Nombre;
            label.htmlFor = input.id; input.setAttribute('aria-label', field.Etiqueta);
            if (options) {
                const blank = element('option', 'Seleccione'); blank.value = ''; input.appendChild(blank);
                options.forEach(o => { const option = element('option', o === 'SI' ? 'Sí' : o === 'NO' ? 'No' : o); option.value = o; input.appendChild(option); });
            } else {
                input.type = numeric(field) ? 'number' : field.Tipo === 'date' ? 'date' : 'text';
                if (numeric(field)) { input.min = '0'; input.max = field.Tipo === 'percent' ? '100' : '999999999999'; input.step = field.Tipo === 'integer' ? '1' : 'any'; }
                if (input.type === 'date') input.max = maxDate;
                if (input.type === 'text') input.maxLength = 500;
            }
            input.value = value == null ? '' : value; input.disabled = readOnly;
            label.appendChild(input); parent.appendChild(label); return input;
        }
        function visible(field) {
            if (!field.Condicion) return true;
            if (field.Condicion === 'HERENCIA') return doc.Modalidad === 'HERENCIA';
            if (field.Condicion === 'Representante') return !!doc.Datos.Representante && doc.Datos.Representante !== 'NINGUNO';
            if (['Testamento','SucesionIndivisa'].includes(field.Condicion) && doc.Modalidad !== 'HERENCIA') return false;
            return doc.Datos[field.Condicion] === 'SI';
        }
        function conditional() {
            byId('hDatosTitulo').textContent = doc.Modalidad === 'HERENCIA' ? 'Datos del Fallecido' : 'Datos del Donante';
            config.Campos.forEach(f => {
                const input = byId('hDato' + f.Nombre), show = visible(f); input.parentElement.hidden = !show;
                if (!show) { input.value = ''; delete doc.Datos[f.Nombre]; }
            });
            byId('hSriDatos').hidden = !byId('hDeclarado').checked;
        }
        config.Campos.forEach(f => {
            const input = fieldControl(f, doc.Datos[f.Nombre], byId('hDatos'), 'hDato');
            input.addEventListener('input', () => { doc.Datos[f.Nombre] = input.value; dirty = true; conditional(); calculate(); });
        });
        [ ['PorcionExterior','Valor de la porción correspondiente a incrementos provenientes del exterior (informativo)','hInfoIngresos'],
          ['DeudaExterior','Deudas heredadas provenientes del exterior (informativo)','hInfoDeudas'] ].forEach(([name,label,parent]) => {
            const input = fieldControl({ Nombre:name, Etiqueta:label, Tipo:'money' }, doc.Datos[name], byId(parent), 'hDato');
            input.addEventListener('input', () => { doc.Datos[name] = input.value; dirty = true; });
        });
        ['631 — Base imponible gravada','632 — Impuesto calculado','635 — Reducción por parentesco','699 — Impuesto causado'].forEach((label,index) => {
            const input = fieldControl({ Nombre:String(index), Etiqueta:label, Tipo:'text' }, '', byId('hLiquidacion'), 'hResultado'); input.readOnly = true;
        });
        config.Tablas.forEach(t => {
            doc.Tablas[t.Codigo] = doc.Tablas[t.Codigo] || [];
            const section = element('details'); section.className = 'h-card';
            section.appendChild(element('summary', (t.Codigo === 'EX' ? '' : t.Codigo + ' — ') + t.Titulo));
            const add = element('button', 'Agregar registro', 'h-btn'); add.type = 'button'; add.disabled = readOnly;
            add.addEventListener('click', () => openRow(t, -1)); section.appendChild(add);
            const wrap = element('div', null, 'h-table-wrap'); wrap.id = 'hTabla' + t.Codigo; section.appendChild(wrap);
            const total = element('div', null, 'h-total'); total.id = 'hTotal' + t.Codigo; section.appendChild(total);
            byId(t.Codigo.startsWith('3') ? 'hIngresos' : t.Codigo.startsWith('4') ? 'hDeducibles' : 'hExenciones').appendChild(section);
            renderTable(t);
        });
        function renderTable(t) {
            const wrap = byId('hTabla' + t.Codigo); wrap.replaceChildren();
            if (!doc.Tablas[t.Codigo].length) { wrap.appendChild(element('p', 'Sin registros', 'h-note')); return; }
            const table = element('table'), head = element('thead'), tr = element('tr');
            t.Campos.forEach(f => tr.appendChild(element('th', f.Etiqueta)));
            tr.appendChild(element('th', t.EtiquetaValor)); if (t.Codigo !== 'EX') { tr.appendChild(element('th','% Cuota')); tr.appendChild(element('th','Valor de la porción')); }
            tr.appendChild(element('th', 'Acciones')); head.appendChild(tr); table.appendChild(head);
            const body = element('tbody');
            doc.Tablas[t.Codigo].forEach((row,index) => {
                const r = element('tr'); t.Campos.forEach(f => r.appendChild(element('td', row.Campos[f.Nombre] || '')));
                r.appendChild(element('td', money(row.ValorTotal)));
                if (t.Codigo !== 'EX') { r.appendChild(element('td', row.Cuota)); r.appendChild(element('td', money(row.ValorTotal * row.Cuota / 100))); }
                const actions = element('td');
                const edit = element('button', 'Editar', 'h-btn h-btn-secondary'); edit.type = 'button'; edit.disabled = readOnly; edit.addEventListener('click', () => openRow(t,index)); actions.appendChild(edit);
                const remove = element('button', 'Eliminar', 'h-btn h-btn-secondary'); remove.type = 'button'; remove.disabled = readOnly;
                remove.addEventListener('click', () => { doc.Tablas[t.Codigo].splice(index,1); dirty = true; renderTable(t); calculate(); }); actions.appendChild(remove);
                r.appendChild(actions); body.appendChild(r);
            });
            table.appendChild(body); wrap.appendChild(table);
        }
        function openRow(t,index) {
            editing = { table:t, index:index }; const row = index < 0 ? { Campos:{}, ValorTotal:'', Cuota:100 } : doc.Tablas[t.Codigo][index];
            byId('hDialogoTitulo').textContent = t.Titulo; byId('hFilaCampos').replaceChildren(); byId('hFilaError').hidden = true;
            t.Campos.forEach(f => { const input = fieldControl(f, row.Campos[f.Nombre], byId('hFilaCampos'), 'hFila'); input.required = true; });
            const total = fieldControl({ Nombre:'ValorTotal', Etiqueta:t.EtiquetaValor, Tipo:'money' }, row.ValorTotal, byId('hFilaCampos'), 'hFila'); total.required = true;
            if (t.Codigo !== 'EX') {
                const cuota = fieldControl({ Nombre:'Cuota', Etiqueta:'% Cuota / porción', Tipo:'percent' }, row.Cuota, byId('hFilaCampos'), 'hFila'); cuota.required = true;
                const portion = fieldControl({ Nombre:'Porcion', Etiqueta:'Valor de la porción', Tipo:'text' }, '', byId('hFilaCampos'), 'hFila'); portion.readOnly = true;
                const preview = () => { portion.value = money(Number(total.value || 0) * Number(cuota.value || 0) / 100); };
                total.addEventListener('input', preview); cuota.addEventListener('input', preview); preview();
            }
            byId('hDialogo').showModal();
        }
        byId('hFilaGuardar').addEventListener('click', () => {
            const inputs = Array.from(byId('hFilaCampos').querySelectorAll('input:not([readonly]),select'));
            if (inputs.some(input => !input.reportValidity() || !input.value.trim())) { byId('hFilaError').textContent = 'Complete los campos de la fila con datos válidos.'; byId('hFilaError').hidden = false; return; }
            const row = { Campos:{}, ValorTotal:Number(byId('hFilaValorTotal').value), Cuota:editing.table.Codigo === 'EX' ? 100 : Number(byId('hFilaCuota').value), Porcion:0 };
            editing.table.Campos.forEach(f => { row.Campos[f.Nombre] = byId('hFila' + f.Nombre).value.trim(); });
            const rows = doc.Tablas[editing.table.Codigo]; if (editing.index < 0) rows.push(row); else rows[editing.index] = row;
            dirty = true; renderTable(editing.table); calculate(); byId('hDialogo').close();
        });
        byId('hFilaCancelar').addEventListener('click', () => byId('hDialogo').close());
        byId('hDialogo').addEventListener('close', () => { byId('hFilaCampos').replaceChildren(); editing = null; });
        function calculate() {
            let income = 0, deductions = 0, exemptions = 0;
            config.Tablas.forEach(t => {
                const total = doc.Tablas[t.Codigo].reduce((sum,row) => sum + Number(row.ValorTotal) * (t.Codigo === 'EX' ? 1 : Number(row.Cuota) / 100),0);
                byId('hTotal' + t.Codigo).textContent = 'Total: ' + money(total);
                if (t.Codigo.startsWith('3')) income += total; else if (t.Codigo.startsWith('4')) deductions += total; else exemptions += total;
            });
            byId('hTotalIngresos').textContent = money(income); byId('hTotalDeducibles').textContent = money(deductions);
            const base = Math.max(0,income - deductions - exemptions);
            let tax = null, note = '';
            if (doc.Modalidad === 'DONACION') note = 'Falta definir el ejercicio aplicable para Donación con respaldo oficial.';
            else if (!doc.Datos.FechaDefuncion) note = 'Ingrese la fecha de defunción para determinar el ejercicio tributario.';
            else {
                const year = doc.Datos.FechaDefuncion.slice(0,4), bands = config.Tarifas[year];
                if (year === '2024') { if (base <= 76558) tax = 0; else note = 'La tabla 2024 del Excel está incompleta: faltan impuestos de fracción básica y rangos superiores.'; }
                else if (!bands) note = 'Ejercicio ' + year + ' sin tabla tributaria soportada.';
                else { const band = bands.find(b => base <= b[1]); if (band) tax = band[2] + (base - band[0]) * band[3]; }
            }
            const reduction = tax == null ? null : doc.Datos.PrimerGrado === 'SI' ? tax / 2 : 0;
            [base,tax,reduction,tax == null ? null : tax - reduction].forEach((value,index) => { byId('hResultado' + index).value = money(value); });
            byId('hAvisoCalculo').textContent = note;
        }
        byId('hModalidad').value = doc.Modalidad;
        byId('hModalidad').addEventListener('change', () => { doc.Modalidad = byId('hModalidad').value; dirty = true; conditional(); calculate(); });
        byId('hDeclarado').checked = !!doc.DeclaradoSri; byId('hFechaSri').value = doc.FechaSri || ''; byId('hComprobanteSri').value = doc.ComprobanteSri || '';
        ['hDeclarado','hFechaSri','hComprobanteSri'].forEach(id => { byId(id).disabled = readOnly; byId(id).addEventListener('input', () => { dirty = true; conditional(); }); });
        byId('hFechaSri').max = maxDate; byId('hModalidad').disabled = readOnly;
        window.herenciaPreparar = function (finish) {
            if (byId('hDialogo').open) { alert('Guarde o cancele la fila abierta antes de continuar.'); return false; }
            doc.DeclaradoSri = byId('hDeclarado').checked; doc.FechaSri = byId('hFechaSri').value; doc.ComprobanteSri = byId('hComprobanteSri').value.trim();
            if (finish && !doc.DeclaradoSri) { alert('El caso permanece abierto hasta registrar la declaración realizada en el SRI.'); return false; }
            conditional(); payload.value = JSON.stringify(doc); dirty = false; return true;
        };
        window.addEventListener('beforeunload', e => { if (dirty) { e.preventDefault(); e.returnValue = ''; } });
        conditional(); calculate();
    })();
    </script>
</asp:Content>
