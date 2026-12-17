<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="ServicioDesglosePanel.ascx.cs" Inherits="AspxMvc.GestionTributaria.ServicioDesglosePanel" %>
<asp:Panel ID="pnlContenedor" runat="server" Visible="false" style="grid-column: 1 / -1; width: 100%; min-width: 0;">
    <asp:HiddenField ID="hfDesgloseJson" runat="server" />
    <asp:HiddenField ID="hfContextoJson" runat="server" />

    <style>
        .dsg-scope {
            width: 100%;
            min-width: 0;
            margin: 16px 0 20px 0;
            padding: 18px;
            background: #f8fafc;
            border: 1px solid #cbd5e1;
            border-radius: 12px;
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            color: #1e293b;
            font-size: 13px;
            box-sizing: border-box;
        }
        .dsg-scope * { box-sizing: border-box; }
        .dsg-header {
            display: flex;
            flex-wrap: wrap;
            justify-content: space-between;
            align-items: center;
            gap: 10px;
            padding-bottom: 12px;
            border-bottom: 1px solid #e2e8f0;
            margin-bottom: 16px;
        }
        .dsg-title {
            font-size: 15px;
            font-weight: 700;
            color: #0f3460;
            letter-spacing: 0.2px;
            margin: 0;
        }
        .dsg-subtitle {
            font-size: 12.5px;
            color: #475569;
            margin: 3px 0 0 0;
        }
        .dsg-badge {
            display: inline-block;
            padding: 5px 12px;
            border-radius: 999px;
            font-size: 12px;
            font-weight: 600;
            background: #e0f2fe;
            color: #0369a1;
        }
        .dsg-block {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 14px 16px;
            margin-bottom: 14px;
        }
        .dsg-block-title {
            font-size: 12px;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.5px;
            color: #0f3460;
            margin: 0 0 10px 0;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
        }
        .dsg-block-hint {
            font-size: 12px;
            font-weight: 400;
            text-transform: none;
            letter-spacing: 0;
            color: #64748b;
        }
        .dsg-principal-grid {
            display: grid;
            grid-template-columns: minmax(180px, 1.2fr) minmax(130px, 0.7fr) minmax(240px, 2fr);
            gap: 12px;
            align-items: end;
        }
        @media (max-width: 768px) {
            .dsg-principal-grid { grid-template-columns: 1fr; }
        }
        .dsg-principal-val {
            padding: 8px 10px;
            background: #f1f5f9;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            font-size: 13.5px;
            font-weight: 700;
            color: #0f172a;
        }
        .dsg-toolbar {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
        }
        .dsg-scope .dsg-btn {
            appearance: none;
            background: #ffffff !important;
            background-image: none !important;
            border: 1px solid #cbd5e1 !important;
            color: #1e293b !important;
            border-radius: 7px !important;
            padding: 7px 12px !important;
            font-size: 12.5px !important;
            font-weight: 600 !important;
            cursor: pointer;
            line-height: 1.3 !important;
            box-shadow: none !important;
            text-shadow: none !important;
            width: auto !important;
            min-width: 0 !important;
            height: auto !important;
            transition: background-color 0.15s, border-color 0.15s;
        }
        .dsg-scope .dsg-btn:hover { background: #f1f5f9 !important; border-color: #94a3b8 !important; }
        .dsg-scope .dsg-btn-sm {
            padding: 5px 9px !important;
            font-size: 12px !important;
        }
        .dsg-scope .dsg-btn-primary {
            background: #0f3460 !important;
            border-color: #0f3460 !important;
            color: #ffffff !important;
        }
        .dsg-scope .dsg-btn-primary:hover { background: #164785 !important; }
        .dsg-scope .dsg-btn-success {
            background: #047857 !important;
            border-color: #047857 !important;
            color: #ffffff !important;
        }
        .dsg-scope .dsg-btn-success:hover { background: #065f46 !important; }
        .dsg-scope .dsg-btn-danger {
            background: #fff1f2 !important;
            border-color: #fecdd3 !important;
            color: #be123c !important;
        }
        .dsg-scope .dsg-btn-danger:hover { background: #ffe4e6 !important; }
        .dsg-table-wrap {
            width: 100%;
            overflow-x: auto;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
        }
        .dsg-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
            min-width: 680px;
        }
        .dsg-table th {
            background: #f1f5f9;
            color: #334155;
            font-weight: 700;
            text-align: left;
            padding: 10px 8px;
            border-bottom: 1px solid #cbd5e1;
            font-size: 12px;
            white-space: nowrap;
        }
        .dsg-table td {
            padding: 8px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .dsg-precio-col {
            width: 224px;
            min-width: 224px;
        }
        .dsg-tiempo-grid {
            display: grid;
            grid-template-columns: 96px 112px;
            gap: 8px;
            justify-content: end;
            align-items: end;
        }
        .dsg-precio-single {
            display: flex;
            justify-content: flex-end;
            align-items: center;
        }
        .dsg-scope .dsg-precio-single .dsg-input {
            width: 112px !important;
        }
        .dsg-mini-lbl {
            display: block;
            font-size: 11px;
            font-weight: 700;
            color: #475569;
            line-height: 1.15;
            margin-bottom: 3px;
            text-align: right;
            white-space: nowrap;
        }
        .dsg-concepto-cell {
            white-space: normal !important;
            overflow-wrap: break-word;
            word-break: normal;
            line-height: 1.3;
            vertical-align: middle;
            font-weight: 600;
            color: #334155;
            min-width: 130px;
        }
        .dsg-row-inactiva {
            background: #f8fafc;
            opacity: 0.6;
        }
        .dsg-row-interna {
            background: #fffbeb;
        }
        .dsg-config-row td {
            background: #f8fafc;
            padding: 12px 14px;
            border-bottom: 1px solid #cbd5e1;
        }
        .dsg-config-panel {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
            gap: 12px;
        }
        .dsg-radio-group {
            display: flex;
            flex-direction: column;
            gap: 6px;
        }
        .dsg-radio-opt {
            display: flex;
            align-items: center;
            gap: 7px;
            font-size: 12.5px;
            color: #1e293b;
            cursor: pointer;
            padding: 5px 8px;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            background: #ffffff;
        }
        .dsg-radio-opt:hover { border-color: #94a3b8; }
        .dsg-pill {
            display: inline-block;
            padding: 3px 8px;
            border-radius: 999px;
            font-size: 11.5px;
            font-weight: 600;
            white-space: nowrap;
        }
        .dsg-pill-cobrable { background: #dcfce7; color: #166534; }
        .dsg-pill-oculto { background: #e0f2fe; color: #075985; }
        .dsg-pill-interno { background: #fef3c7; color: #92400e; }
        .dsg-pill-pausado { background: #e2e8f0; color: #475569; }
        .dsg-scope .dsg-input,
        .dsg-scope .dsg-textarea {
            width: 100% !important;
            padding: 7px 9px !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 6px !important;
            font-size: 13px !important;
            background: #ffffff !important;
            background-image: none !important;
            color: #0f172a !important;
            box-shadow: none !important;
        }
        .dsg-scope .dsg-input:focus,
        .dsg-scope .dsg-textarea:focus {
            outline: none;
            border-color: #2563eb !important;
        }
        .dsg-num { text-align: right; min-width: 78px; }
        .dsg-summary-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(185px, 1fr));
            gap: 12px;
        }
        .dsg-card {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 12px 14px;
        }
        .dsg-card-label {
            font-size: 11.5px;
            color: #475569;
            font-weight: 600;
        }
        .dsg-card-val {
            font-size: 18px;
            font-weight: 700;
            color: #0f172a;
            margin-top: 4px;
        }
        .dsg-card-interno {
            background: #fffbeb;
            border-color: #fde68a;
        }
        .dsg-card-interno .dsg-card-label { color: #92400e; }
        .dsg-card-interno .dsg-card-val { color: #b45309; }
        .dsg-card-highlight {
            background: #eff6ff;
            border-color: #93c5fd;
        }
        .dsg-card-highlight .dsg-card-label { color: #1e40af; }
        .dsg-card-highlight .dsg-card-val { color: #1d4ed8; font-size: 20px; }
        .dsg-doc-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
            gap: 12px;
            margin-bottom: 12px;
        }
        .dsg-field-label {
            display: block;
            font-size: 12px;
            font-weight: 600;
            color: #334155;
            margin-bottom: 5px;
        }
        .dsg-doc-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: center;
            justify-content: flex-end;
            padding-top: 10px;
            border-top: 1px solid #f1f5f9;
        }
    </style>

    <div class="dsg-scope" id="dsgRoot_<%= ClientID %>">
        <div class="dsg-header">
            <div>
                <h3 class="dsg-title">DESGLOSE Y CONFIGURACIÓN DEL SERVICIO</h3>
                <p class="dsg-subtitle">Construya el detalle económico del servicio separando los costos internos de los conceptos que se cobran al cliente.</p>
            </div>
            <span class="dsg-badge" id="dsgServicioBadge_<%= ClientID %>">Servicio aplicable</span>
        </div>

        <!-- BLOQUE 1: SERVICIO PRINCIPAL (oculto en asesorías tributaria/laboral/contable; visible en Legal) -->
        <div class="dsg-block" id="dsgBloquePrincipal_<%= ClientID %>">
            <h4 class="dsg-block-title">
                <span>1. Servicio principal</span>
                <span class="dsg-block-hint">Uso interno: el precio principal más los adicionales cobrables alimentan el campo Precio.</span>
            </h4>
            <div class="dsg-principal-grid" style="grid-template-columns: minmax(220px, 1.4fr) minmax(160px, 0.8fr);">
                <div>
                    <label class="dsg-field-label">Servicio seleccionado</label>
                    <div class="dsg-principal-val" id="dsgPrincipalNombre_<%= ClientID %>">—</div>
                </div>
                <div>
                    <label class="dsg-field-label">Precio del servicio principal ($)</label>
                    <input type="number" step="0.01" min="0" class="dsg-input dsg-num" id="dsgPrincipalPrecioInput_<%= ClientID %>" value="0.00" />
                </div>
            </div>
        </div>

        <!-- BLOQUE SERVICIOS ASOCIADOS (solo asesorías tributaria/municipal/laboral/contable) -->
        <div class="dsg-block" id="dsgBloqueAsociados_<%= ClientID %>" style="display:none;">
            <h4 class="dsg-block-title">
                <span>Servicios asociados</span>
                <span class="dsg-block-hint">Busque y agregue servicios del catálogo o registre servicios personalizados para esta operación.</span>
            </h4>

            <!-- Selector clásico (solo Asesoría Contable ID 90) -->
            <div id="dsgAsociadoSelectWrap_<%= ClientID %>" style="display:none;flex-wrap:wrap;gap:8px;align-items:center;margin-bottom:10px;">
                <select class="dsg-input" id="dsgSelAsociado_<%= ClientID %>" style="flex:1 1 280px;max-width:480px;">
                    <option value="">Seleccione un servicio de la misma línea...</option>
                </select>
                <button type="button" class="dsg-btn dsg-btn-primary" id="dsgBtnAddAsociado_<%= ClientID %>">+ Agregar servicio</button>
            </div>

            <!-- Buscador dinámico y filtros (Tributaria 54, Municipal 71, Laboral 77) -->
            <div id="dsgBuscadorWrap_<%= ClientID %>" style="display:none;margin-bottom:12px;">
                <div style="display:flex;flex-wrap:wrap;gap:8px;align-items:center;margin-bottom:8px;">
                    <input type="text" class="dsg-input" id="dsgBuscarTexto_<%= ClientID %>" style="flex:2 1 260px;" placeholder="Buscar servicio por nombre (sin distinguir tildes ni mayúsculas)..." />
                    <select class="dsg-input" id="dsgFiltroCat_<%= ClientID %>" style="flex:1 1 180px;max-width:240px;">
                        <option value="">Todas las categorías</option>
                    </select>
                    <select class="dsg-input" id="dsgFiltroTarifa_<%= ClientID %>" style="flex:0 1 150px;">
                        <option value="">Todas las tarifas</option>
                        <option value="CON">Con tarifa</option>
                        <option value="SIN">Sin tarifa</option>
                    </select>
                    <button type="button" class="dsg-btn dsg-btn-primary" id="dsgBtnTogglePers_<%= ClientID %>">+ Agregar servicio personalizado</button>
                </div>

                <!-- Panel inline para agregar servicio personalizado -->
                <div id="dsgPersPanel_<%= ClientID %>" style="display:none;padding:12px;margin-bottom:10px;background:#f8fafc;border:1px solid #cbd5e1;border-radius:8px;">
                    <div style="font-size:12px;font-weight:700;color:#0f3460;margin-bottom:8px;">Nuevo servicio personalizado (exclusivo de esta operación)</div>
                    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(190px,1fr));gap:8px;">
                        <div>
                            <label class="dsg-field-label">Nombre del servicio *</label>
                            <input type="text" class="dsg-input" id="dsgPersNombre_<%= ClientID %>" maxlength="350" placeholder="Ej. Gestión especial SRI" />
                        </div>
                        <div>
                            <label class="dsg-field-label">Precio ($) *</label>
                            <input type="number" step="0.01" min="0" class="dsg-input dsg-num" id="dsgPersPrecio_<%= ClientID %>" placeholder="0.00" />
                        </div>
                        <div>
                            <label class="dsg-field-label">Descripción (opcional)</label>
                            <input type="text" class="dsg-input" id="dsgPersDesc_<%= ClientID %>" maxlength="500" placeholder="Detalle opcional" />
                        </div>
                        <div>
                            <label class="dsg-field-label">Observación interna (opcional)</label>
                            <input type="text" class="dsg-input" id="dsgPersObs_<%= ClientID %>" maxlength="500" placeholder="Nota interna" />
                        </div>
                    </div>
                    <div style="display:flex;gap:8px;justify-content:flex-end;margin-top:8px;">
                        <button type="button" class="dsg-btn dsg-btn-sm" id="dsgBtnCancelPers_<%= ClientID %>">Cancelar</button>
                        <button type="button" class="dsg-btn dsg-btn-sm dsg-btn-success" id="dsgBtnSavePers_<%= ClientID %>">Agregar a la lista</button>
                    </div>
                </div>

                <div style="font-size:11.5px;color:#475569;margin-bottom:4px;" id="dsgResultadosInfo_<%= ClientID %>"></div>
                <div id="dsgResultadosLista_<%= ClientID %>" style="max-height:230px;overflow-y:auto;border:1px solid #cbd5e1;border-radius:8px;background:#ffffff;"></div>
            </div>

            <div class="dsg-table-wrap">
                <table class="dsg-table" style="min-width:560px;">
                    <thead>
                        <tr>
                            <th>Servicio asociado</th>
                            <th style="width:120px;">Línea</th>
                            <th style="width:130px;text-align:right;">Precio ($)</th>
                            <th style="width:195px;">Origen / Tarifa</th>
                            <th style="width:65px;text-align:center;">Retirar</th>
                        </tr>
                    </thead>
                    <tbody id="dsgTbodyAsociados_<%= ClientID %>"></tbody>
                </table>
            </div>
            <div id="dsgAsociadoAlerta_<%= ClientID %>" style="display:none;margin-top:8px;padding:8px 12px;border-radius:6px;background:#fffbeb;border:1px solid #fcd34d;color:#92400e;font-size:12.5px;font-weight:600;"></div>
        </div>

        <!-- BLOQUE 2: AGREGAR CONCEPTOS -->
        <div class="dsg-block">
            <h4 class="dsg-block-title">
                <span>2. Agregar conceptos adicionales</span>
                <span class="dsg-block-hint">Seleccione el tipo de concepto que desea incorporar al servicio.</span>
            </h4>
            <div class="dsg-toolbar">
                <button type="button" class="dsg-btn" data-dsg-add="TRANSPORTE" data-dsg-label="Transporte y movilización">+ Transporte</button>
                <button type="button" class="dsg-btn" data-dsg-add="TIEMPO" data-dsg-label="Tiempo profesional / horas">+ Tiempo profesional</button>
                <button type="button" class="dsg-btn" data-dsg-add="VISITA" data-dsg-label="Visita presencial">+ Visita</button>
                <button type="button" class="dsg-btn" data-dsg-add="GESTION" data-dsg-label="Gestión adicional">+ Gestión adicional</button>
                <button type="button" class="dsg-btn" data-dsg-add="RECURSO" data-dsg-label="Recursos utilizados">+ Recursos</button>
                <button type="button" class="dsg-btn dsg-btn-primary" data-dsg-add="PERSONALIZADO" data-dsg-label="">+ Otro concepto</button>
            </div>
        </div>

        <!-- BLOQUE 3: DETALLE DE CONCEPTOS -->
        <div class="dsg-block" style="margin-bottom: 0;">
            <h4 class="dsg-block-title">
                <span>3. Detalle de conceptos (uso interno)</span>
                <span class="dsg-block-hint">Use «Configurar» en cada fila para definir si se cobra al cliente o es solo informativo.</span>
            </h4>
            <div class="dsg-table-wrap">
                <table class="dsg-table">
                    <thead>
                        <tr>
                            <th style="width: 145px; min-width: 130px;">Concepto</th>
                            <th style="min-width: 200px;">Descripción</th>
                            <th id="dsgThCantidad_<%= ClientID %>" style="width: 86px; text-align:right;">Cantidad</th>
                            <th class="dsg-precio-col" style="text-align:right;">Horas / Precio</th>
                            <th style="width: 92px; text-align:right;">Total</th>
                            <th style="width: 175px;">Forma de cobro</th>
                            <th style="width: 138px; text-align:center;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="dsgTbody_<%= ClientID %>"></tbody>
                </table>
            </div>
            <div style="display:flex;flex-wrap:wrap;gap:12px;align-items:center;justify-content:space-between;margin-top:10px;padding:8px 12px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;font-size:12.5px;">
                <div>
                    <span>Servicio principal: <strong id="dsgInlinePrincipal_<%= ClientID %>">$0.00</strong></span>
                    <span id="dsgInlineAsociadosWrap_<%= ClientID %>" style="display:none;"><span style="margin:0 8px;color:#94a3b8;">+</span><span>Asociados: <strong id="dsgInlineAsociados_<%= ClientID %>">$0.00</strong></span></span>
                    <span style="margin:0 8px;color:#94a3b8;">+</span>
                    <span>Adicionales cobrables: <strong id="dsgInlineAdicionales_<%= ClientID %>">$0.00</strong></span>
                    <span style="margin:0 8px;color:#94a3b8;">=</span>
                    <span style="color:#1d4ed8;">Base enviada a Precio: <strong id="dsgInlineTotal_<%= ClientID %>">$0.00</strong></span>
                    <span id="dsgInternosInfo_<%= ClientID %>" style="margin-left:12px;color:#92400e;font-weight:600;display:none;"></span>
                </div>
                <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;">
                    <span style="font-size:12px; color:#64748b;" id="dsgDocVersionInfo_<%= ClientID %>"></span>
                    <span style="font-size:12px; color:#047857; font-weight:600;">La ficha interna se guardará automáticamente en Cliente 360 al registrar la venta.</span>
                </div>
            </div>
        </div>
    </div>
</asp:Panel>

<script type="text/javascript">
    window.dsgInitPanel = window.dsgInitPanel || function (cid, hfDesgloseId, hfContextoId) {
        var hfDesglose = document.getElementById(hfDesgloseId);
        var hfContexto = document.getElementById(hfContextoId);
        var root = document.getElementById('dsgRoot_' + cid);
        if (!hfDesglose || !hfContexto || !root) return;
        if (root.getAttribute('data-dsg-bound') === '1') return;
        root.setAttribute('data-dsg-bound', '1');

        var ctx = {};
        try { ctx = JSON.parse(hfContexto.value || '{}'); } catch (e) { ctx = {}; }

        var state = {};
        try { state = JSON.parse(hfDesglose.value || '{}'); } catch (e) { state = {}; }
        if (!Array.isArray(state.Conceptos)) state.Conceptos = [];
        if (!Array.isArray(state.ServiciosAsociados)) state.ServiciosAsociados = [];

        var esAsesoriaAsociados = !!ctx.esAsesoriaAsociados;
        var usaBuscadorCatalogo = !!ctx.usaBuscadorCatalogo;
        var expandedIdx = -1;
        var tbody = document.getElementById('dsgTbody_' + cid);
        var elBloquePrincipal = document.getElementById('dsgBloquePrincipal_' + cid);
        var elBloqueAsociados = document.getElementById('dsgBloqueAsociados_' + cid);
        var elAsociadoSelectWrap = document.getElementById('dsgAsociadoSelectWrap_' + cid);
        var elBuscadorWrap = document.getElementById('dsgBuscadorWrap_' + cid);
        var elBuscarTexto = document.getElementById('dsgBuscarTexto_' + cid);
        var elFiltroCat = document.getElementById('dsgFiltroCat_' + cid);
        var elFiltroTarifa = document.getElementById('dsgFiltroTarifa_' + cid);
        var elResultadosInfo = document.getElementById('dsgResultadosInfo_' + cid);
        var elResultadosLista = document.getElementById('dsgResultadosLista_' + cid);
        var elBtnTogglePers = document.getElementById('dsgBtnTogglePers_' + cid);
        var elPersPanel = document.getElementById('dsgPersPanel_' + cid);
        var elPersNombre = document.getElementById('dsgPersNombre_' + cid);
        var elPersPrecio = document.getElementById('dsgPersPrecio_' + cid);
        var elPersDesc = document.getElementById('dsgPersDesc_' + cid);
        var elPersObs = document.getElementById('dsgPersObs_' + cid);
        var elBtnCancelPers = document.getElementById('dsgBtnCancelPers_' + cid);
        var elBtnSavePers = document.getElementById('dsgBtnSavePers_' + cid);
        var elSelAsociado = document.getElementById('dsgSelAsociado_' + cid);
        var elBtnAddAsociado = document.getElementById('dsgBtnAddAsociado_' + cid);
        var elTbodyAsociados = document.getElementById('dsgTbodyAsociados_' + cid);
        var elAsociadoAlerta = document.getElementById('dsgAsociadoAlerta_' + cid);
        var elThCantidad = document.getElementById('dsgThCantidad_' + cid);
        var elInlineAsociadosWrap = document.getElementById('dsgInlineAsociadosWrap_' + cid);
        var elInlineAsociados = document.getElementById('dsgInlineAsociados_' + cid);
        var elBadge = document.getElementById('dsgServicioBadge_' + cid);
        var elPrincNombre = document.getElementById('dsgPrincipalNombre_' + cid);
        var elPrincInput = document.getElementById('dsgPrincipalPrecioInput_' + cid);
        var elInlinePrincipal = document.getElementById('dsgInlinePrincipal_' + cid);
        var elInlineAdicionales = document.getElementById('dsgInlineAdicionales_' + cid);
        var elInlineTotal = document.getElementById('dsgInlineTotal_' + cid);
        var elInternosInfo = document.getElementById('dsgInternosInfo_' + cid);
        var elDocVer = document.getElementById('dsgDocVersionInfo_' + cid);

        function round2(n) {
            var num = parseFloat(n);
            if (isNaN(num) || num < 0) return 0;
            return Math.round((num + Number.EPSILON) * 100) / 100;
        }

        function fmt(n) {
            return '$' + round2(n).toFixed(2);
        }

        function etiquetaTipo(tipo) {
            switch ((tipo || '').toUpperCase()) {
                case 'TRANSPORTE': return 'Transporte';
                case 'TIEMPO': return 'Tiempo profesional';
                case 'VISITA': return 'Visita';
                case 'GESTION': return 'Gestión adicional';
                case 'RECURSO': return 'Recursos';
                case 'PERSONALIZADO': return 'Otro concepto';
                default: return tipo || 'Adicional';
            }
        }

        function leerPrecioPrincipal() {
            if (esAsesoriaAsociados) {
                return round2(state.PrecioPrincipal || 0);
            }
            if (elPrincInput) {
                var raw = (elPrincInput.value || '').replace(',', '.');
                var v = parseFloat(raw);
                if (!isNaN(v) && v >= 0) return round2(v);
            }
            return round2(state.PrecioPrincipal || 0);
        }

        function actualizarResumenEconomicoOriginal(basePrecio) {
            var inpPrecio = ctx.precioInputId ? document.getElementById(ctx.precioInputId) : document.querySelector('[id$="txtValorSolicitar"]');
            if (inpPrecio && !inpPrecio.readOnly) {
                inpPrecio.value = round2(basePrecio).toFixed(2);
            }
            var inpDesc = document.querySelector('[id$="txtDescuento"]');
            var inpExtra = document.querySelector('[id$="txtExtra"]');
            var ddlIva = document.querySelector('[id$="ddlIva"]');
            var lblIva = document.querySelector('[id$="lblValorIva"]');
            var lblTot = document.querySelector('[id$="lblTotal"]');
            var lblSal = document.querySelector('[id$="lblSaldo"]');

            var descPct = inpDesc ? (parseFloat((inpDesc.value || '0').replace(',', '.')) || 0) : (ctx.descuentoPorcentaje || 0);
            if (descPct < 0) descPct = 0; if (descPct > 100) descPct = 100;
            var extraVal = inpExtra ? (parseFloat((inpExtra.value || '0').replace(',', '.')) || 0) : (ctx.cargoExtra || 0);
            if (extraVal < 0) extraVal = 0;
            var ivaPct = ddlIva ? (parseFloat((ddlIva.value || '0').replace(',', '.')) || 0) : (ctx.porcentajeIva || 0);
            if (ivaPct < 0) ivaPct = 0;

            var subtotal = round2(basePrecio + extraVal);
            var descuento = round2(subtotal * descPct / 100);
            var baseImponible = Math.max(0, round2(subtotal - descuento));
            var valorIva = round2(baseImponible * ivaPct / 100);
            var totalBase = round2(baseImponible + valorIva);
            var ddlPrioridad = document.querySelector('[id$="ddlLegalPrioridad"]');
            var recargoPct = ctx.recargoLegalPorcentaje || 0;
            if (ddlPrioridad) {
                if (ddlPrioridad.value === 'ALTA') recargoPct = 25;
                else if (ddlPrioridad.value === 'URGENTE') recargoPct = 50;
                else recargoPct = 0;
            }
            var recargo = recargoPct > 0 ? round2(totalBase * recargoPct / 100) : 0;
            var totalFinal = round2(totalBase + recargo);
            var lblRec = document.querySelector('[id$="lblLegalRecargo"]');
            if (lblRec && ddlPrioridad) {
                lblRec.textContent = 'Recargo por prioridad: ' + recargoPct + '% ($' + recargo.toFixed(2) + ')';
            }

            if (lblIva) lblIva.textContent = valorIva.toFixed(2);
            if (lblTot) lblTot.textContent = totalFinal.toFixed(2);
            if (lblSal) {
                var inpAnt = document.querySelector('[id$="txtAnticipo"]');
                var ant = inpAnt ? (parseFloat((inpAnt.value || '0').replace(',', '.')) || 0) : 0;
                var ddlCond = document.querySelector('[id$="ddlCondiciones"]');
                var condVal = ddlCond ? ddlCond.value : '';
                if (condVal === '1') ant = totalFinal;
                else if (condVal === '3') ant = 0;
                lblSal.textContent = Math.max(0, round2(totalFinal - ant)).toFixed(2);
            }
        }

        function sincronizarJson(actualizarOriginal) {
            state.PrecioPrincipal = leerPrecioPrincipal();

            var totalAsociados = 0;
            var faltaPrecioAsociado = false;
            if (esAsesoriaAsociados) {
                for (var a = 0; a < state.ServiciosAsociados.length; a++) {
                    var sa = state.ServiciosAsociados[a];
                    sa.PrecioAplicado = round2(sa.PrecioAplicado);
                    if (sa.Activo !== false) {
                        totalAsociados += sa.PrecioAplicado;
                        if (sa.PrecioAplicado <= 0) faltaPrecioAsociado = true;
                    }
                }
            }
            state.TotalServiciosAsociados = round2(totalAsociados);

            var totalAdic = 0;
            var totalInt = 0;
            for (var i = 0; i < state.Conceptos.length; i++) {
                var c = state.Conceptos[i];
                var esTiempo = (c.TipoConcepto || '').toUpperCase() === 'TIEMPO';
                c.Cantidad = (esAsesoriaAsociados && !esTiempo) ? 1 : round2(c.Cantidad);
                c.PrecioUnitario = round2(c.PrecioUnitario);
                c.Subtotal = round2(c.Cantidad * c.PrecioUnitario);
                c.VisibleCliente = false;
                if (c.Activo) {
                    if (c.EsCostoInterno && !c.EsCobrable) {
                        totalInt += c.Subtotal;
                    } else if (c.EsCobrable) {
                        totalAdic += c.Subtotal;
                    }
                }
            }
            state.TotalAdicionalesCobrables = round2(totalAdic);
            state.TotalCostosInternos = round2(totalInt);
            state.TotalServicio = round2(state.PrecioPrincipal + state.TotalServiciosAsociados + state.TotalAdicionalesCobrables);

            hfDesglose.value = JSON.stringify(state);
            if (elInlinePrincipal) elInlinePrincipal.textContent = fmt(state.PrecioPrincipal);
            if (elInlineAsociados) elInlineAsociados.textContent = fmt(state.TotalServiciosAsociados);
            if (elInlineAdicionales) elInlineAdicionales.textContent = fmt(state.TotalAdicionalesCobrables);
            if (elInlineTotal) elInlineTotal.textContent = fmt(state.TotalServicio);

            if (elAsociadoAlerta) {
                if (esAsesoriaAsociados && faltaPrecioAsociado) {
                    elAsociadoAlerta.style.display = 'block';
                    elAsociadoAlerta.textContent = 'Este servicio no tiene un precio configurado. Ingrese manualmente el valor correspondiente para continuar.';
                } else {
                    elAsociadoAlerta.style.display = 'none';
                    elAsociadoAlerta.textContent = '';
                }
            }

            if (actualizarOriginal !== false) {
                actualizarResumenEconomicoOriginal(state.TotalServicio);
            }

            var elCompPrecio = document.querySelector('.dsg-precio-composicion');
            if (elCompPrecio) {
                elCompPrecio.style.display = 'block';
                elCompPrecio.textContent = esAsesoriaAsociados
                    ? ('Principal: ' + fmt(state.PrecioPrincipal) + ' + Asociados: ' + fmt(state.TotalServiciosAsociados) + ' + Adicionales: ' + fmt(state.TotalAdicionalesCobrables))
                    : ('Servicio principal: ' + fmt(state.PrecioPrincipal) + ' + Adicionales: ' + fmt(state.TotalAdicionalesCobrables));
            }

            if (elInternosInfo) {
                if (state.TotalCostosInternos > 0) {
                    elInternosInfo.style.display = 'block';
                    elInternosInfo.textContent = 'Informativos (no cobrados): ' + fmt(state.TotalCostosInternos);
                } else {
                    elInternosInfo.style.display = 'none';
                    elInternosInfo.textContent = '';
                }
            }
        }

        function obtenerPillFormaCobro(c) {
            if (c.Activo === false) return '<span class="dsg-pill dsg-pill-pausado">Desactivado</span>';
            if (c.EsCostoInterno && !c.EsCobrable) return '<span class="dsg-pill dsg-pill-interno">Solo informativo</span>';
            return '<span class="dsg-pill dsg-pill-cobrable">Se cobra al cliente</span>';
        }

        function renderAsociados() {
            if (!esAsesoriaAsociados || !elTbodyAsociados) return;
            elTbodyAsociados.innerHTML = '';
            if (state.ServiciosAsociados.length === 0) {
                var trVacio = document.createElement('tr');
                trVacio.innerHTML = '<td colspan="5" style="text-align:center;color:#64748b;padding:12px;">No ha agregado servicios asociados. Seleccione uno de la lista superior si desea incluirlo.</td>';
                elTbodyAsociados.appendChild(trVacio);
                sincronizarJson(false);
                return;
            }

            for (var i = 0; i < state.ServiciosAsociados.length; i++) {
                (function (idx) {
                    var sa = state.ServiciosAsociados[idx];
                    var tr = document.createElement('tr');
                    var sinTarifa = !sa.TieneTarifaSistema && round2(sa.PrecioAplicado) <= 0;
                    var esPers = (sa.OrigenServicio || '').toUpperCase() === 'PERSONALIZADO';
                    var badgeHtml = esPers
                        ? '<span class="dsg-pill dsg-pill-oculto">Personalizado</span>'
                        : (sa.TieneTarifaSistema
                            ? '<span class="dsg-pill dsg-pill-cobrable">Catálogo · Tarifa</span>'
                            : (round2(sa.PrecioAplicado) > 0
                                ? '<span class="dsg-pill dsg-pill-oculto">Catálogo · Manual</span>'
                                : '<span class="dsg-pill dsg-pill-interno">Sin tarifa · Ingresar</span>'));

                    tr.innerHTML =
                        '<td style="color:#0f172a;white-space:normal;word-break:break-word;">' +
                            '<div style="font-weight:600;" data-asoc-nom="1"></div>' +
                            '<input type="text" class="dsg-input" data-asoc-det-inp="1" maxlength="500" style="margin-top:4px;font-size:11.5px;padding:4px 7px;" placeholder="Detalle variable (fecha, año, período, placa, expediente, motivo...)" />' +
                            '<div style="font-size:11px;color:#64748b;margin-top:2px;" data-asoc-obs="1"></div>' +
                        '</td>' +
                        '<td>' + (sa.LineaServicio || '') + '</td>' +
                        '<td><input type="number" step="0.01" min="0" class="dsg-input dsg-num" placeholder="0.00" /></td>' +
                        '<td>' + badgeHtml + '</td>' +
                        '<td style="text-align:center;"><button type="button" class="dsg-btn dsg-btn-sm dsg-btn-danger" title="Retirar">✕</button></td>';

                    tr.querySelector('[data-asoc-nom]').textContent = sa.DescripcionServicio || '';
                    var inpDetAsoc = tr.querySelector('[data-asoc-det-inp]');
                    inpDetAsoc.value = sa.DescripcionDetalle || '';
                    inpDetAsoc.addEventListener('input', function () {
                        sa.DescripcionDetalle = this.value;
                        sincronizarJson(false);
                    });
                    var elObs = tr.querySelector('[data-asoc-obs]');
                    if (sa.ObservacionInterna) elObs.textContent = 'Obs. interna: ' + sa.ObservacionInterna;
                    else elObs.style.display = 'none';
                    var inpPrecio = tr.querySelector('input[type="number"]');
                    inpPrecio.value = round2(sa.PrecioAplicado) > 0 ? round2(sa.PrecioAplicado).toFixed(2) : '';
                    if (sinTarifa) inpPrecio.style.borderColor = '#d97706';

                    inpPrecio.addEventListener('wheel', function () {
                        if (document.activeElement === this) this.blur();
                    }, { passive: true });
                    inpPrecio.addEventListener('input', function () {
                        sa.PrecioAplicado = round2(this.value);
                        if (sa.PrecioAplicado > 0) this.style.borderColor = '#cbd5e1';
                        sincronizarJson(true);
                    });
                    inpPrecio.addEventListener('change', function () {
                        renderAsociados();
                    });
                    tr.querySelector('button').addEventListener('click', function () {
                        state.ServiciosAsociados.splice(idx, 1);
                        renderAsociados();
                        sincronizarJson(true);
                    });
                    elTbodyAsociados.appendChild(tr);
                })(i);
            }
            sincronizarJson(false);
        }

        function renderTabla() {
            tbody.innerHTML = '';
            if (state.Conceptos.length === 0) {
                var trEmpty = document.createElement('tr');
                trEmpty.innerHTML = '<td colspan="7" style="text-align:center;color:#64748b;padding:14px;">No ha agregado conceptos adicionales. Use los botones del bloque superior si desea incluir alguno.</td>';
                tbody.appendChild(trEmpty);
                sincronizarJson();
                return;
            }

            for (var i = 0; i < state.Conceptos.length; i++) {
                (function (idx) {
                    var c = state.Conceptos[idx];
                    var esInterno = !!(c.EsCostoInterno && !c.EsCobrable);
                    var estaAbierto = expandedIdx === idx;

                    var tr = document.createElement('tr');
                    if (c.Activo === false) tr.className = 'dsg-row-inactiva';
                    else if (esInterno) tr.className = 'dsg-row-interna';

                    var esTiempo = (c.TipoConcepto || '').toUpperCase() === 'TIEMPO';
                    var precioCellHtml = esAsesoriaAsociados
                        ? (esTiempo
                            ? '<td class="dsg-precio-col"><div class="dsg-tiempo-grid">' +
                                '<div><span class="dsg-mini-lbl">Horas</span><input type="number" step="0.25" min="0" class="dsg-input dsg-num" data-f="Cantidad" style="width:96px !important;min-width:96px;max-width:96px;" /></div>' +
                                '<div><span class="dsg-mini-lbl">Precio por hora</span><input type="number" step="0.01" min="0" class="dsg-input dsg-num" data-f="PrecioUnitario" style="width:112px !important;min-width:112px;max-width:112px;" /></div>' +
                              '</div></td>'
                            : '<td class="dsg-precio-col"><div class="dsg-tiempo-grid">' +
                                '<div style="text-align:center;color:#94a3b8;font-size:12px;padding-bottom:8px;">—</div>' +
                                '<div><span class="dsg-mini-lbl">Precio ($)</span><input type="number" step="0.01" min="0" class="dsg-input dsg-num" data-f="PrecioUnitario" style="width:112px !important;min-width:112px;max-width:112px;" /></div>' +
                              '</div></td>')
                        : '<td><input type="number" step="0.01" min="0" class="dsg-input dsg-num" data-f="PrecioUnitario" /></td>';

                    tr.innerHTML =
                        '<td class="dsg-concepto-cell">' + etiquetaTipo(c.TipoConcepto) + '</td>' +
                        '<td><input type="text" class="dsg-input" data-main-desc="1" maxlength="250" placeholder="Descripción del concepto" /></td>' +
                        (esAsesoriaAsociados ? '' : '<td><input type="number" step="0.01" min="0" class="dsg-input dsg-num" data-f="Cantidad" /></td>') +
                        precioCellHtml +
                        '<td style="text-align:right;font-weight:700;" data-sub="1">$0.00</td>' +
                        '<td data-pill="1">' + obtenerPillFormaCobro(c) + '</td>' +
                        '<td style="text-align:center;white-space:nowrap;">' +
                            '<button type="button" class="dsg-btn dsg-btn-sm" data-act="toggle">' + (estaAbierto ? 'Ocultar ▲' : 'Configurar ▾') + '</button> ' +
                            '<button type="button" class="dsg-btn dsg-btn-sm dsg-btn-danger" data-act="del" title="Eliminar">✕</button>' +
                        '</td>';

                    var inpDesc = tr.querySelector('[data-main-desc]');
                    inpDesc.value = esInterno ? (c.DescripcionInterna || '') : (c.DescripcionComercial || c.DescripcionInterna || '');
                    var inpCant = tr.querySelector('[data-f="Cantidad"]');
                    if (inpCant) inpCant.value = c.Cantidad != null ? c.Cantidad : 1;
                    tr.querySelector('[data-f="PrecioUnitario"]').value = c.PrecioUnitario != null ? c.PrecioUnitario : 0;
                    tr.querySelector('[data-sub]').textContent = fmt(((esAsesoriaAsociados && !esTiempo) ? 1 : (c.Cantidad || 0)) * (c.PrecioUnitario || 0));

                    var numInputs = tr.querySelectorAll('input[type="number"]');
                    for (var ni = 0; ni < numInputs.length; ni++) {
                        numInputs[ni].addEventListener('wheel', function () {
                            if (document.activeElement === this) {
                                this.blur();
                            }
                        }, { passive: true });
                    }

                    inpDesc.addEventListener('input', function () {
                        if (esInterno) {
                            c.DescripcionInterna = inpDesc.value;
                        } else {
                            c.DescripcionComercial = inpDesc.value;
                            if (!c.DescripcionInterna) c.DescripcionInterna = inpDesc.value;
                        }
                        sincronizarJson();
                    });

                    tr.addEventListener('input', function (ev) {
                        var f = ev.target.getAttribute('data-f');
                        if (!f) return;
                        if (f === 'Cantidad' || f === 'PrecioUnitario') {
                            c[f] = round2(ev.target.value);
                            tr.querySelector('[data-sub]').textContent = fmt(c.Cantidad * c.PrecioUnitario);
                            sincronizarJson();
                        }
                    });

                    tr.querySelector('[data-act="toggle"]').addEventListener('click', function () {
                        expandedIdx = estaAbierto ? -1 : idx;
                        renderTabla();
                    });

                    tr.querySelector('[data-act="del"]').addEventListener('click', function () {
                        state.Conceptos.splice(idx, 1);
                        if (expandedIdx === idx) expandedIdx = -1;
                        else if (expandedIdx > idx) expandedIdx--;
                        renderTabla();
                    });

                    tbody.appendChild(tr);

                    if (estaAbierto) {
                        var trCfg = document.createElement('tr');
                        trCfg.className = 'dsg-config-row';
                        var radioNameCobro = 'dsgCobro_' + cid + '_' + idx;

                        trCfg.innerHTML =
                            '<td colspan="7"><div class="dsg-config-panel">' +
                                '<div>' +
                                    '<label class="dsg-field-label">¿Este concepto se cobra al cliente?</label>' +
                                    '<div class="dsg-radio-group">' +
                                        '<label class="dsg-radio-opt"><input type="radio" name="' + radioNameCobro + '" value="COBRAR" ' + (!esInterno ? 'checked' : '') + ' /> Sí</label>' +
                                        '<label class="dsg-radio-opt"><input type="radio" name="' + radioNameCobro + '" value="INTERNO" ' + (esInterno ? 'checked' : '') + ' /> No, es solamente informativo</label>' +
                                    '</div>' +
                                '</div>' +
                                '<div>' +
                                    '<label class="dsg-field-label">Descripción interna (solo empresa)</label>' +
                                    '<input type="text" class="dsg-input" data-cfg="DescripcionInterna" maxlength="250" placeholder="Referencia interna" />' +
                                    '<label class="dsg-radio-opt" style="margin-top:8px;"><input type="checkbox" data-cfg="Activo" ' + (c.Activo !== false ? 'checked' : '') + ' /> Incluir este concepto en el cálculo</label>' +
                                '</div>' +
                            '</div></td>';

                        var inpIntCfg = trCfg.querySelector('[data-cfg="DescripcionInterna"]');
                        inpIntCfg.value = c.DescripcionInterna || '';
                        inpIntCfg.addEventListener('input', function () {
                            c.DescripcionInterna = inpIntCfg.value;
                            if (esInterno) inpDesc.value = inpIntCfg.value;
                            sincronizarJson();
                        });

                        var chkAct = trCfg.querySelector('[data-cfg="Activo"]');
                        chkAct.addEventListener('change', function () {
                            c.Activo = chkAct.checked;
                            renderTabla();
                        });

                        var rCobros = trCfg.querySelectorAll('input[name="' + radioNameCobro + '"]');
                        for (var rc = 0; rc < rCobros.length; rc++) {
                            rCobros[rc].addEventListener('change', function () {
                                if (this.value === 'INTERNO') {
                                    c.EsCobrable = false;
                                    c.EsCostoInterno = true;
                                    c.VisibleCliente = false;
                                } else {
                                    c.EsCobrable = true;
                                    c.EsCostoInterno = false;
                                    c.VisibleCliente = false;
                                }
                                renderTabla();
                            });
                        }

                        tbody.appendChild(trCfg);
                    }
                })(i);
            }
            sincronizarJson();
        }

        if (elBadge) elBadge.textContent = (ctx.lineaServicio || '') + ' · ' + (ctx.servicioNombre || 'Servicio');
        if (elPrincNombre) elPrincNombre.textContent = ctx.servicioNombre || 'Servicio principal';
        if (esAsesoriaAsociados) {
            if (elBloquePrincipal) elBloquePrincipal.style.display = 'none';
            if (elBloqueAsociados) elBloqueAsociados.style.display = 'block';
            if (elThCantidad) elThCantidad.style.display = 'none';
            if (elInlineAsociadosWrap) elInlineAsociadosWrap.style.display = 'inline';

            if (usaBuscadorCatalogo) {
                if (elBuscadorWrap) elBuscadorWrap.style.display = 'block';
                if (elAsociadoSelectWrap) elAsociadoSelectWrap.style.display = 'none';

                function normBusq(t) {
                    return (t || '').toString().trim().toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
                }

                var catsMap = {};
                var catsArr = [];
                for (var cIdx = 0; cIdx < (ctx.serviciosDisponibles || []).length; cIdx++) {
                    var cNom = ctx.serviciosDisponibles[cIdx].Categoria || 'General';
                    if (!catsMap[cNom]) { catsMap[cNom] = true; catsArr.push(cNom); }
                }
                catsArr.sort();
                if (elFiltroCat) {
                    for (var ca = 0; ca < catsArr.length; ca++) {
                        var optC = document.createElement('option');
                        optC.value = catsArr[ca];
                        optC.textContent = catsArr[ca];
                        elFiltroCat.appendChild(optC);
                    }
                }

                function agregarDesdeCatalogo(cat) {
                    var yaExiste = state.ServiciosAsociados.some(function (x) {
                        return (cat.CodigoCatalogo && x.CodigoCatalogo === cat.CodigoCatalogo)
                            || (!cat.CodigoCatalogo && x.IdServicio > 0 && x.IdServicio === cat.IdServicio);
                    });
                    var ejecutar = function () {
                        state.ServiciosAsociados.push({
                            IdAsociado: 0,
                            IdServicio: cat.IdServicio || 0,
                            CodigoCatalogo: cat.CodigoCatalogo || '',
                            OrigenServicio: cat.OrigenServicio || 'CATALOGO_INTERNO',
                            CategoriaAuxiliar: cat.Categoria || '',
                            DescripcionServicio: cat.Descripcion,
                            DescripcionDetalle: '',
                            ObservacionInterna: '',
                            LineaServicio: cat.Linea,
                            PrecioAplicado: cat.TieneTarifa ? round2(cat.PrecioSugerido) : 0,
                            TieneTarifaSistema: !!cat.TieneTarifa,
                            Activo: true
                        });
                        renderAsociados();
                        sincronizarJson(true);
                        if (!cat.TieneTarifa && window.Swal) {
                            Swal.fire('Precio requerido', 'Este servicio no tiene un precio configurado. Ingrese manualmente el valor correspondiente para continuar.', 'warning');
                        }
                    };

                    if (yaExiste && window.Swal) {
                        Swal.fire({
                            icon: 'question',
                            title: 'Servicio ya agregado',
                            text: 'El servicio "' + cat.Descripcion + '" ya está seleccionado. ¿Desea agregarlo nuevamente?',
                            showCancelButton: true,
                            confirmButtonText: 'Sí, agregar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (r) { if (r.isConfirmed) ejecutar(); });
                    } else {
                        ejecutar();
                    }
                }

                function renderResultadosBuscador() {
                    if (!elResultadosLista) return;
                    var q = normBusq(elBuscarTexto ? elBuscarTexto.value : '');
                    var catF = elFiltroCat ? elFiltroCat.value : '';
                    var tarF = elFiltroTarifa ? elFiltroTarifa.value : '';
                    var lista = (ctx.serviciosDisponibles || []).filter(function (s) {
                        if (q && normBusq(s.Descripcion).indexOf(q) < 0) return false;
                        if (catF && (s.Categoria || 'General') !== catF) return false;
                        if (tarF === 'CON' && !s.TieneTarifa) return false;
                        if (tarF === 'SIN' && s.TieneTarifa) return false;
                        return true;
                    });

                    if (elResultadosInfo) {
                        elResultadosInfo.textContent = 'Mostrando ' + lista.length + ' de ' + (ctx.serviciosDisponibles || []).length + ' servicios disponibles';
                    }

                    elResultadosLista.innerHTML = '';
                    if (lista.length === 0) {
                        elResultadosLista.innerHTML = '<div style="padding:12px;text-align:center;color:#64748b;font-size:12.5px;">No se encontraron servicios con los filtros aplicados.</div>';
                        return;
                    }

                    for (var i = 0; i < lista.length; i++) {
                        (function (item) {
                            var row = document.createElement('div');
                            row.style.cssText = 'display:flex;align-items:center;justify-content:space-between;gap:10px;padding:7px 10px;border-bottom:1px solid #f1f5f9;';
                            var left = document.createElement('div');
                            left.style.cssText = 'flex:1;min-width:0;white-space:normal;word-break:break-word;font-size:12.5px;color:#0f172a;';
                            var tit = document.createElement('div');
                            tit.style.fontWeight = '600';
                            tit.textContent = item.Descripcion;
                            var meta = document.createElement('div');
                            meta.style.cssText = 'font-size:11px;color:#64748b;margin-top:2px;';
                            meta.textContent = (item.Categoria || 'General') + ' · ' + (item.TieneTarifa ? ('Tarifa: $' + round2(item.PrecioSugerido).toFixed(2)) : 'Sin tarifa');
                            left.appendChild(tit);
                            left.appendChild(meta);

                            var btn = document.createElement('button');
                            btn.type = 'button';
                            btn.className = 'dsg-btn dsg-btn-sm dsg-btn-primary';
                            btn.textContent = '+ Agregar';
                            btn.addEventListener('click', function () { agregarDesdeCatalogo(item); });

                            row.appendChild(left);
                            row.appendChild(btn);
                            elResultadosLista.appendChild(row);
                        })(lista[i]);
                    }
                }

                if (elBuscarTexto) elBuscarTexto.addEventListener('input', renderResultadosBuscador);
                if (elFiltroCat) elFiltroCat.addEventListener('change', renderResultadosBuscador);
                if (elFiltroTarifa) elFiltroTarifa.addEventListener('change', renderResultadosBuscador);
                renderResultadosBuscador();

                if (elBtnTogglePers && elPersPanel) {
                    elBtnTogglePers.addEventListener('click', function () {
                        elPersPanel.style.display = elPersPanel.style.display === 'none' ? 'block' : 'none';
                    });
                }
                if (elBtnCancelPers && elPersPanel) {
                    elBtnCancelPers.addEventListener('click', function () {
                        elPersPanel.style.display = 'none';
                    });
                }
                if (elPersPrecio) {
                    elPersPrecio.addEventListener('wheel', function () {
                        if (document.activeElement === this) this.blur();
                    }, { passive: true });
                }
                if (elBtnSavePers) {
                    elBtnSavePers.addEventListener('click', function () {
                        var nom = (elPersNombre ? elPersNombre.value : '').trim();
                        var pre = round2(elPersPrecio ? elPersPrecio.value : 0);
                        if (!nom) {
                            if (window.Swal) Swal.fire('Nombre requerido', 'Ingrese el nombre del servicio personalizado.', 'warning');
                            return;
                        }
                        if (pre <= 0) {
                            if (window.Swal) Swal.fire('Precio requerido', 'Ingrese un precio mayor a $0.00 para el servicio personalizado.', 'warning');
                            return;
                        }
                        state.ServiciosAsociados.push({
                            IdAsociado: 0,
                            IdServicio: 0,
                            CodigoCatalogo: '',
                            OrigenServicio: 'PERSONALIZADO',
                            CategoriaAuxiliar: 'Personalizado',
                            DescripcionServicio: nom,
                            DescripcionDetalle: (elPersDesc ? elPersDesc.value : '').trim(),
                            ObservacionInterna: (elPersObs ? elPersObs.value : '').trim(),
                            LineaServicio: ctx.lineaServicio || '',
                            PrecioAplicado: pre,
                            TieneTarifaSistema: false,
                            Activo: true
                        });
                        if (elPersNombre) elPersNombre.value = '';
                        if (elPersPrecio) elPersPrecio.value = '';
                        if (elPersDesc) elPersDesc.value = '';
                        if (elPersObs) elPersObs.value = '';
                        if (elPersPanel) elPersPanel.style.display = 'none';
                        renderAsociados();
                        sincronizarJson(true);
                    });
                }
            } else {
                if (elBuscadorWrap) elBuscadorWrap.style.display = 'none';
                if (elAsociadoSelectWrap) elAsociadoSelectWrap.style.display = 'flex';
                if (elSelAsociado && Array.isArray(ctx.serviciosDisponibles)) {
                    for (var sIdx = 0; sIdx < ctx.serviciosDisponibles.length; sIdx++) {
                        var sd = ctx.serviciosDisponibles[sIdx];
                        var opt = document.createElement('option');
                        opt.value = sd.IdServicio;
                        opt.textContent = sd.Descripcion + (sd.TieneTarifa ? (' ($' + round2(sd.PrecioSugerido).toFixed(2) + ')') : ' (Sin tarifa)');
                        elSelAsociado.appendChild(opt);
                    }
                }

                if (elBtnAddAsociado && elSelAsociado) {
                    elBtnAddAsociado.addEventListener('click', function () {
                        var idSel = parseInt(elSelAsociado.value, 10);
                        if (!idSel) {
                            if (window.Swal) Swal.fire('Seleccione un servicio', 'Elija un servicio de la lista antes de agregarlo.', 'info');
                            return;
                        }
                        var cat = null;
                        for (var k = 0; k < (ctx.serviciosDisponibles || []).length; k++) {
                            if (ctx.serviciosDisponibles[k].IdServicio === idSel) { cat = ctx.serviciosDisponibles[k]; break; }
                        }
                        if (!cat) return;

                        var yaExiste = state.ServiciosAsociados.some(function (x) { return x.IdServicio === idSel; });
                        var agregarItem = function () {
                            state.ServiciosAsociados.push({
                                IdAsociado: 0,
                                IdServicio: cat.IdServicio,
                                OrigenServicio: 'GTSERVICIOS',
                                DescripcionServicio: cat.Descripcion,
                                LineaServicio: cat.Linea,
                                PrecioAplicado: cat.TieneTarifa ? round2(cat.PrecioSugerido) : 0,
                                TieneTarifaSistema: !!cat.TieneTarifa,
                                Activo: true
                            });
                            renderAsociados();
                            sincronizarJson(true);
                            if (!cat.TieneTarifa && window.Swal) {
                                Swal.fire('Precio requerido', 'Este servicio no tiene un precio configurado. Ingrese manualmente el valor correspondiente para continuar.', 'warning');
                            }
                        };

                        if (yaExiste && window.Swal) {
                            Swal.fire({
                                icon: 'question',
                                title: 'Servicio ya agregado',
                                text: 'El servicio "' + cat.Descripcion + '" ya se encuentra en la lista. ¿Desea agregarlo nuevamente?',
                                showCancelButton: true,
                                confirmButtonText: 'Sí, agregar',
                                cancelButtonText: 'Cancelar'
                            }).then(function (r) {
                                if (r.isConfirmed) agregarItem();
                            });
                        } else {
                            agregarItem();
                        }
                    });
                }
            }
        }
        if (elPrincInput) {
            elPrincInput.value = round2(state.PrecioPrincipal || 0).toFixed(2);
            elPrincInput.addEventListener('wheel', function () {
                if (document.activeElement === this) this.blur();
            }, { passive: true });
            elPrincInput.addEventListener('input', function () {
                sincronizarJson(true);
            });
        }
        if (elDocVer && state.VersionDocumento > 0) {
            elDocVer.textContent = 'Último documento en Cliente 360: v' + state.VersionDocumento;
        }

        if (ctx.precioInputId) {
            var pInp = document.getElementById(ctx.precioInputId);
            if (pInp) {
                pInp.addEventListener('input', function () {
                    var val = parseFloat((pInp.value || '0').replace(',', '.'));
                    if (!isNaN(val) && val >= 0) {
                        var nuevoPrincipal = Math.max(0, round2(val - (state.TotalServiciosAsociados || 0) - (state.TotalAdicionalesCobrables || 0)));
                        state.PrecioPrincipal = nuevoPrincipal;
                        if (elPrincInput) elPrincInput.value = nuevoPrincipal.toFixed(2);
                        sincronizarJson(false);
                    }
                });
            }
        }

        var addButtons = root.querySelectorAll('[data-dsg-add]');
        for (var b = 0; b < addButtons.length; b++) {
            addButtons[b].addEventListener('click', function () {
                var tipo = this.getAttribute('data-dsg-add');
                var lbl = this.getAttribute('data-dsg-label');
                state.Conceptos.push({
                    IdConcepto: 0,
                    TipoConcepto: tipo,
                    DescripcionInterna: lbl || 'Concepto adicional',
                    DescripcionComercial: lbl || 'Servicio adicional',
                    Cantidad: 1,
                    PrecioUnitario: 0,
                    Subtotal: 0,
                    Activo: true,
                    EsCobrable: true,
                    VisibleCliente: true,
                    EsCostoInterno: false
                });
                expandedIdx = state.Conceptos.length - 1;
                renderTabla();
            });
        }

        renderAsociados();
        renderTabla();
    };
</script>
