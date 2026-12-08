<%@ Page Title="Themis IA - Asistente Jurídico" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected string NombreUsuario = "Abogada";
    protected string SaludoLocal = "Buenas tardes";
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
    protected void Page_Load(object sender, EventArgs e)
    {
        string u = Convert.ToString(Session["userName"] ?? Session["usuario"] ?? "").Trim();
        if (!string.IsNullOrEmpty(u)) NombreUsuario = u;
        int h = DateTime.Now.Hour;
        SaludoLocal = h < 12 ? "Buenos días" : (h < 19 ? "Buenas tardes" : "Buenas noches");
    }
</script>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src="LegalSwalFix.js"></script>
    <link href="<%= ResolveUrl("~/Legal/themis-ia.css?v=20261208-v6") %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div id="thRoot" class="themis-ui">
        <!-- Panel de historial -->
        <aside class="th-rail" id="thRail" aria-label="Historial de consultas">
            <button type="button" id="thBtnNew" class="th-btn-new">+ Nueva consulta</button>

            <input type="search" id="thSearchHist" class="th-search-inp" placeholder="Buscar en mis consultas" aria-label="Buscar en mis consultas" />

            <div class="th-hist-list" id="thHistorial">
                <div style="font-size:13px;color:var(--text-sec);padding:6px;">Cargando...</div>
            </div>

            <div class="th-rail-foot">
                <div class="th-pii-row">
                    <div>
                        <div class="th-pii-title" id="thPiiLbl">Proteger RUC y cédulas</div>
                        <div class="th-pii-help">Oculta datos personales antes de analizar</div>
                    </div>
                    <input type="hidden" id="thChkPii" value="1" />
                    <button type="button" id="thSwitchPii" class="th-switch" role="switch" aria-checked="true" aria-labelledby="thPiiLbl"></button>
                </div>
                <div class="th-foot-row" id="thPrivRow">
                    <span>Autorización</span>
                    <button type="button" id="thPrivBtn" class="th-priv-pill th-priv-ok">Permitido</button>
                </div>
            </div>
        </aside>

        <!-- Área principal de conversación -->
        <section class="th-main is-home" id="thMain">
            <header class="th-topbar">
                <div class="th-topbar-left">
                    <button type="button" id="thBtnMobHist" class="th-icon-btn th-mob-hist" aria-label="Mostrar historial">☰</button>
                    <h2 class="th-brand-title">Themis</h2>
                    <span class="th-model-pill" id="thModelPill">Asistente jurídico</span>
                </div>
                <div class="th-topbar-right">
                    <button type="button" id="thBtnToggleRail" class="th-icon-btn" title="Mostrar u ocultar historial" aria-label="Mostrar u ocultar historial">◧</button>
                    <button type="button" id="thBtnFull" class="th-icon-btn" title="Pantalla completa" aria-label="Pantalla completa">⛶</button>
                </div>
            </header>

            <div id="thAlertKey" class="th-alert-key" style="display:none;">
                <strong>Falta la OpenAI API Key:</strong> pega tu clave real en <code>Web.config</code> (clave <code>OpenAI:ApiKey</code>) para activar consultas en vivo.
            </div>

            <div class="th-stream" id="thStream">
                <div class="th-welcome" id="thWelcome">
                    <div class="th-home-hello">
                        <img src="<%= ResolveUrl("~/Legal/img/themis-avatar.png") %>" alt="Themis IA" class="th-avatar-lg" />
                        <h1 id="thSaludo"><%= Server.HtmlEncode(SaludoLocal) %>, <%= Server.HtmlEncode(NombreUsuario) %></h1>
                    </div>
                </div>

                <div class="th-thread" id="thThread" style="display:none;"></div>
            </div>

            <!-- Compositor fijo abajo -->
            <div class="th-composer-wrap">
                <div class="th-composer">
                    <div id="thCtxPanel" class="th-ctx-pills" style="display:none;">
                        <div class="th-modo-wrap">
                            <input type="hidden" id="thModo" value="REVISAR_CONTRATO" />
                            <button type="button" id="thModoBtn" class="th-btn-sm">Revisar contrato ▾</button>
                            <div id="thModoMenu" class="th-modo-menu">
                                <button type="button" class="th-modo-opt" data-val="REVISAR_CONTRATO">Revisar contrato</button>
                                <button type="button" class="th-modo-opt" data-val="COMPARAR_VERSIONES">Comparar versiones</button>
                                <button type="button" class="th-modo-opt" data-val="EXTRAER_FECHAS">Extraer fechas y oblig.</button>
                                <button type="button" class="th-modo-opt" data-val="RESUMIR">Resumir expediente</button>
                                <button type="button" class="th-modo-opt" data-val="BORRADOR_BIBLIOTECA">Borrador / Biblioteca</button>
                            </div>
                        </div>
                        <div class="th-ctx-unified" id="thCtxUnified">
                            <input type="search" id="thCtxSearch" class="th-ctx-search" placeholder="🔍 Buscar contrato, expediente o norma..." autocomplete="off" />
                            <div id="thCtxMenu" class="th-ctx-menu">
                                <div class="th-ctx-tabs" id="thCtxTabs">
                                    <button type="button" class="th-ctx-tab active" data-tab="CTR">Contratos</button>
                                    <button type="button" class="th-ctx-tab" data-tab="EXP">Expedientes</button>
                                    <button type="button" class="th-ctx-tab" data-tab="BIB">Biblioteca</button>
                                </div>
                                <div class="th-ctx-list" id="thCtxList"></div>
                            </div>
                        </div>
                        <div class="th-ctx-chips" id="thCtxChips"></div>
                        <select id="thVersion1" class="th-ctx-sel th-ctx-ver" style="display:none;" title="Versión principal"><option value="0">Última versión</option></select>
                        <select id="thVersion2" class="th-ctx-sel th-ctx-ver" style="display:none;" title="Comparar contra"><option value="0">Comparar vs...</option></select>
                        <div style="display:none;">
                            <select id="thExpediente" class="th-ctx-sel" title="Expediente"><option value="0">Sin expediente</option></select>
                            <select id="thContrato" class="th-ctx-sel" title="Contrato"><option value="0">Sin contrato</option></select>
                            <select id="thBiblioteca" class="th-ctx-sel" title="Biblioteca Jurídica"><option value="0">Biblioteca general</option></select>
                        </div>
                    </div>

                    <div id="thFileChip" style="display:none;margin-bottom:8px;"></div>
                    <textarea id="thPrompt" class="th-prompt-inp" rows="2" placeholder="Escribe tu consulta legal o pide revisar un contrato…"></textarea>

                    <div class="th-composer-foot">
                        <div class="th-attach-zone">
                            <input type="file" id="thArchivo" accept=".pdf,.docx,.txt,.csv,.md,.png,.jpg,.jpeg,.webp" style="display:none;" />
                            <button type="button" id="thBtnAttach" class="th-btn-attach" title="Adjuntar PDF, Word, texto o imagen">📎 Adjuntar</button>
                            <button type="button" id="thBtnCtx" class="th-btn-attach" aria-expanded="false" title="Seleccionar expediente, contrato o biblioteca">📄 Contexto</button>
                            <button type="button" id="thBtnWeb" class="th-btn-attach" data-on="0" aria-pressed="false" title="Buscar leyes o artículos vigentes en internet">🌐 Web</button>
                        </div>
                        <button type="button" id="thBtnEnviar" class="th-btn-send">Enviar →</button>
                    </div>
                </div>

                <div class="th-legal-foot">
                    Themis IA puede cometer errores. Verifica la información importante antes de tomar decisiones.
                </div>
            </div>
        </section>
    </div>

    <script>
        (function () {
            var HANDLER = '<%= ResolveUrl("~/Legal/ThemisIaHandler.ashx") %>';
            (function () {
                var h = new Date().getHours();
                var sal = h < 12 ? 'Buenos días' : (h < 19 ? 'Buenas tardes' : 'Buenas noches');
                var el = document.getElementById('thSaludo');
                if (el) el.textContent = sal + ', <%= Server.HtmlEncode(NombreUsuario) %>';
            })();
            var AVATAR_URL = '<%= ResolveUrl("~/Legal/img/themis-avatar.png") %>';
            var DATA = { expedientes: [], contratos: [], biblioteca: [], historial: [] };
            var CONVERSACION = [];
            var CHAT_ID_ACTUAL = '';
            var TAB_SEQ = 0;

            function esc(s) {
                return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
            }

            function renderInlineMd(s) {
                return esc(s)
                    .replace(/`([^`]+)`/g, '<code>$1</code>')
                    .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
                    .replace(/\*([^*]+)\*/g, '<em>$1</em>');
            }

            function renderMarkdown(md) {
                var lines = String(md || '').replace(/\r\n/g, '\n').split('\n');
                var html = [], inUl = false, inOl = false, inTbl = false, tblHeadDone = false;
                function closeLists() {
                    if (inUl) { html.push('</ul>'); inUl = false; }
                    if (inOl) { html.push('</ol>'); inOl = false; }
                    if (inTbl) { html.push('</tbody></table></div>'); inTbl = false; tblHeadDone = false; }
                }
                for (var i = 0; i < lines.length; i++) {
                    var ln = lines[i], tr = ln.trim();
                    if (!tr) { closeLists(); continue; }
                    if (/^\|.+\|$/.test(tr)) {
                        if (inUl) { html.push('</ul>'); inUl = false; }
                        if (inOl) { html.push('</ol>'); inOl = false; }
                        if (/^\|[\s:-]+\|$/.test(tr.replace(/\|/g, '|').replace(/[^|\s:-]/g, ''))) { continue; }
                        var cells = tr.slice(1, -1).split('|').map(function (c) { return renderInlineMd(c.trim()); });
                        if (!inTbl) {
                            html.push('<div class="th-md-tbl-wrap"><table class="th-md-tbl"><thead><tr>' + cells.map(function (c) { return '<th>' + c + '</th>'; }).join('') + '</tr></thead><tbody>');
                            inTbl = true; tblHeadDone = true;
                        } else {
                            html.push('<tr>' + cells.map(function (c) { return '<td>' + c + '</td>'; }).join('') + '</tr>');
                        }
                        continue;
                    }
                    if (/^#{1,4}\s+/.test(tr)) {
                        closeLists();
                        var lvl = tr.match(/^(#{1,4})/)[1].length;
                        var tag = lvl <= 2 ? 'h3' : 'h4';
                        html.push('<' + tag + '>' + renderInlineMd(tr.replace(/^#{1,4}\s+/, '')) + '</' + tag + '>');
                        continue;
                    }
                    if (/^[-*•]\s+/.test(tr)) {
                        if (inOl) { html.push('</ol>'); inOl = false; }
                        if (inTbl) { html.push('</tbody></table></div>'); inTbl = false; }
                        if (!inUl) { html.push('<ul>'); inUl = true; }
                        html.push('<li>' + renderInlineMd(tr.replace(/^[-*•]\s+/, '')) + '</li>');
                        continue;
                    }
                    if (/^\d+\.\s+/.test(tr)) {
                        if (inUl) { html.push('</ul>'); inUl = false; }
                        if (inTbl) { html.push('</tbody></table></div>'); inTbl = false; }
                        if (!inOl) { html.push('<ol>'); inOl = true; }
                        html.push('<li>' + renderInlineMd(tr.replace(/^\d+\.\s+/, '')) + '</li>');
                        continue;
                    }
                    closeLists();
                    html.push('<p>' + renderInlineMd(tr) + '</p>');
                }
                closeLists();
                return html.join('');
            }

            // Drawer móvil historial <=980px
            document.getElementById('thBtnMobHist').addEventListener('click', function () {
                document.getElementById('thRail').classList.toggle('open');
            });

            // Switch accesible PII sincronizado con #thChkPii
            var chkPii = document.getElementById('thChkPii');
            var swPii = document.getElementById('thSwitchPii');
            swPii.addEventListener('click', function () {
                var activo = chkPii.value === '1';
                chkPii.value = activo ? '0' : '1';
                swPii.setAttribute('aria-checked', chkPii.value === '1' ? 'true' : 'false');
            });

            // Buscador visual en historial
            document.getElementById('thSearchHist').addEventListener('input', function () {
                var q = (this.value || '').trim().toLowerCase();
                document.querySelectorAll('#thHistorial .th-hist-item').forEach(function (el) {
                    var txt = (el.getAttribute('data-search') || '').toLowerCase();
                    el.style.display = (!q || txt.indexOf(q) !== -1) ? '' : 'none';
                });
            });

            // Selector de modo
            var modoBtn = document.getElementById('thModoBtn');
            var modoMenu = document.getElementById('thModoMenu');
            function setModo(val, label) {
                document.getElementById('thModo').value = val;
                if (!label) {
                    var opt = modoMenu.querySelector('[data-val="' + val + '"]');
                    label = opt ? opt.textContent : val;
                }
                modoBtn.textContent = label + ' ▾';
                modoMenu.style.display = 'none';
                actualizarVisibilidadVersiones();
            }
            modoBtn.addEventListener('click', function (e) {
                e.stopPropagation();
                modoMenu.style.display = (modoMenu.style.display === 'block') ? 'none' : 'block';
            });
            document.addEventListener('click', function () { modoMenu.style.display = 'none'; });
            modoMenu.querySelectorAll('.th-modo-opt').forEach(function (o) {
                o.addEventListener('click', function () { setModo(o.getAttribute('data-val'), o.textContent); });
            });

            function actualizarVisibilidadVersiones() {
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var modo = document.getElementById('thModo').value;
                document.getElementById('thVersion1').style.display = cId > 0 ? 'inline-block' : 'none';
                document.getElementById('thVersion2').style.display = (cId > 0 && modo === 'COMPARAR_VERSIONES') ? 'inline-block' : 'none';
            }

            function actualizarPrivacidadUI() {
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var eId = parseInt(document.getElementById('thExpediente').value, 10) || 0;
                var btn = document.getElementById('thPrivBtn');
                var lbl = document.querySelector('#thPrivRow span');
                var obj = cId ? DATA.contratos.find(function (x) { return x.id === cId; }) : (eId ? DATA.expedientes.find(function (x) { return x.id === eId; }) : null);
                if (!obj) {
                    lbl.textContent = 'Privacidad (General)';
                    btn.textContent = 'Permitido';
                    btn.className = 'th-priv-pill th-priv-ok';
                    btn.onclick = null;
                    return;
                }
                lbl.textContent = cId ? 'Privacidad (Contrato)' : 'Privacidad (Expediente)';
                btn.textContent = obj.iaHabilitada ? 'Permitido' : 'Bloqueado';
                btn.className = 'th-priv-pill ' + (obj.iaHabilitada ? 'th-priv-ok' : 'th-priv-off');
                btn.onclick = function () {
                    var fd = new FormData();
                    fd.append('op', 'toggle_privacidad');
                    fd.append('tipo', cId ? 'CONTRATO' : 'EXPEDIENTE');
                    fd.append('id', cId || eId);
                    fd.append('habilitada', obj.iaHabilitada ? '0' : '1');
                    var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                        .then(function (r) { return r.json(); })
                        .then(function (res) {
                            if (res.success) {
                                obj.iaHabilitada = res.habilitada;
                                actualizarPrivacidadUI();
                            }
                        });
                };
            }

            document.getElementById('thExpediente').addEventListener('change', actualizarPrivacidadUI);
            document.getElementById('thContrato').addEventListener('change', function () {
                var cId = parseInt(this.value, 10) || 0;
                var v1 = document.getElementById('thVersion1');
                var v2 = document.getElementById('thVersion2');
                v1.innerHTML = '<option value="0">Última versión</option>';
                v2.innerHTML = '<option value="0">Comparar vs...</option>';
                var ctr = DATA.contratos.find(function (x) { return x.id === cId; });
                if (ctr && ctr.versiones) {
                    ctr.versiones.forEach(function (v) {
                        var opt = '<option value="' + v.versionId + '">' + esc(v.numero + ' · ' + v.archivo) + '</option>';
                        v1.insertAdjacentHTML('beforeend', opt);
                        v2.insertAdjacentHTML('beforeend', opt);
                    });
                }
                actualizarVisibilidadVersiones();
                actualizarPrivacidadUI();
            });

            document.getElementById('thBtnNew').addEventListener('click', function () {
                CONVERSACION = [];
                CHAT_ID_ACTUAL = '';
                document.getElementById('thMain').classList.add('is-home');
                document.getElementById('thWelcome').style.display = 'block';
                document.getElementById('thThread').style.display = 'none';
                document.getElementById('thThread').innerHTML = '';
                document.getElementById('thRail').classList.remove('open');
                renderHistorial();
                var p = document.getElementById('thPrompt');
                p.value = '';
                p.placeholder = 'Escribe tu consulta legal o pide revisar un contrato…';
                p.focus();
            });

            document.getElementById('thBtnCtx').addEventListener('click', function () {
                var panel = document.getElementById('thCtxPanel');
                var show = (panel.style.display === 'none' || !panel.style.display);
                panel.style.display = show ? 'flex' : 'none';
                this.setAttribute('aria-expanded', show ? 'true' : 'false');
            });

            document.getElementById('thBtnWeb').addEventListener('click', function () {
                var on = this.getAttribute('data-on') === '1';
                this.setAttribute('data-on', on ? '0' : '1');
                this.setAttribute('aria-pressed', on ? 'false' : 'true');
                this.textContent = on ? '🌐 Web' : '🌐 Web activa';
            });

            document.getElementById('thBtnAttach').addEventListener('click', function () {
                document.getElementById('thArchivo').click();
            });
            document.getElementById('thArchivo').addEventListener('change', function () {
                var chip = document.getElementById('thFileChip');
                if (this.files && this.files.length > 0) {
                    var fname = this.files[0].name;
                    var ext = (fname.split('.').pop() || 'DOC').toUpperCase();
                    chip.style.display = 'flex';
                    chip.innerHTML =
                        '<span style="display:inline-flex;align-items:center;gap:8px;background:var(--surface-alt);border:1px solid var(--border);border-radius:10px;padding:6px 10px;font-size:12.5px;font-weight:600;color:var(--text);">' +
                            '<span style="background:var(--navy);color:#fff;font-size:10px;font-weight:700;padding:2px 6px;border-radius:5px;">' + esc(ext) + '</span>' +
                            '<span>' + esc(fname) + '</span>' +
                            '<span style="cursor:pointer;color:var(--risk-high-fg);font-weight:700;margin-left:2px;" id="thRmFile" title="Quitar archivo">✕</span>' +
                        '</span>';
                    document.getElementById('thRmFile').onclick = function () {
                        document.getElementById('thArchivo').value = '';
                        chip.style.display = 'none';
                        chip.innerHTML = '';
                    };
                } else {
                    chip.style.display = 'none';
                    chip.innerHTML = '';
                }
            });

            function cargarCatalogos() {
                fetch(HANDLER + '?op=catalogos')
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        if (!res || !res.success) {
                            document.getElementById('thHistorial').innerHTML = '<div style="font-size:12.5px;color:var(--risk-high-fg);padding:6px;">No se pudo cargar historial.</div>';
                            return;
                        }
                        DATA = res;
                        document.getElementById('thModelPill').textContent = 'Asistente jurídico';
                        document.getElementById('thAlertKey').style.display = res.apiKeyConfigurada ? 'none' : 'block';

                        var selC = document.getElementById('thContrato');
                        selC.innerHTML = '<option value="0">Sin contrato</option>';
                        (res.contratos || []).forEach(function (c) {
                            selC.insertAdjacentHTML('beforeend', '<option value="' + c.id + '">' + esc(c.codigo + ' · ' + c.titulo) + '</option>');
                        });

                        var selE = document.getElementById('thExpediente');
                        selE.innerHTML = '<option value="0">Sin expediente</option>';
                        (res.expedientes || []).forEach(function (e) {
                            selE.insertAdjacentHTML('beforeend', '<option value="' + e.id + '">' + esc(e.codigo + ' · ' + e.titulo) + '</option>');
                        });

                        var selB = document.getElementById('thBiblioteca');
                        selB.innerHTML = '<option value="0">Biblioteca general</option>';
                        (res.biblioteca || []).forEach(function (b) {
                            selB.insertAdjacentHTML('beforeend', '<option value="' + b.id + '">' + esc('[' + b.pais + '] ' + b.titulo) + '</option>');
                        });

                        renderHistorial();
                        actualizarPrivacidadUI();
                        try {
                            var cidParam = new URLSearchParams(window.location.search || '').get('chatId');
                            if (cidParam) mostrarConversacion(cidParam);
                        } catch (e) { }
                    })
                    .catch(function () {
                        document.getElementById('thHistorial').innerHTML = '<div style="font-size:12.5px;color:var(--text-sec);padding:6px;">Sin historial disponible.</div>';
                    });
            }

            function etiquetaModo(m) {
                var map = {
                    REVISAR_CONTRATO: 'Revisión de contrato',
                    COMPARAR_VERSIONES: 'Comparación',
                    EXTRAER_FECHAS: 'Fechas y oblig.',
                    RESUMIR: 'Expediente',
                    BORRADOR_BIBLIOTECA: 'Borrador legal',
                    CHAT_CONVERSACIONAL: 'Consulta general'
                };
                return map[m] || m;
            }

            function renderHistorial() {
                var wrap = document.getElementById('thHistorial');
                var list = DATA.historial || [];
                if (!list.length) {
                    wrap.innerHTML = '<div style="font-size:12.5px;color:var(--text-sec);padding:6px;">Sin consultas aún.</div>';
                    return;
                }
                var grupos = [];
                var mapa = {};
                list.forEach(function (h) {
                    var cid = h.chatId || ('msg_' + h.analisisId);
                    if (!mapa[cid]) {
                        mapa[cid] = { chatId: cid, items: [], ultimo: h };
                        grupos.push(mapa[cid]);
                    }
                    mapa[cid].items.push(h);
                });

                var html = '<div class="th-rail-lbl">Hoy / Recientes</div>';
                html += grupos.map(function (g) {
                    var h = g.ultimo;
                    var tituloMostrar = (h.tituloContexto && h.tituloContexto !== 'Consulta Themis IA')
                        ? h.tituloContexto
                        : (g.items[g.items.length - 1].prompt || h.tituloContexto || h.modo);
                    var actCls = (CHAT_ID_ACTUAL && CHAT_ID_ACTUAL === g.chatId) ? ' active' : '';
                    var horaCorta = (h.fechaCreacion || '').split(' ').pop() || h.fechaCreacion;
                    var modoLbl = etiquetaModo(h.modo);
                    return '<div class="th-hist-item' + actCls + '" data-cid="' + esc(g.chatId) + '" data-search="' + esc(tituloMostrar + ' ' + modoLbl) + '">' +
                        '<div class="th-hist-top">' +
                            '<div class="th-hist-title" title="' + esc(tituloMostrar) + '">' + esc(tituloMostrar) + '</div>' +
                            '<div class="th-hist-actions">' +
                                '<button type="button" class="th-hist-act ren" data-cid="' + esc(g.chatId) + '" data-tit="' + esc(tituloMostrar) + '" aria-label="Renombrar consulta" title="Renombrar">✎</button>' +
                                '<button type="button" class="th-hist-act del" data-cid="' + esc(g.chatId) + '" aria-label="Eliminar consulta" title="Eliminar">✕</button>' +
                            '</div>' +
                        '</div>' +
                        '<div class="th-hist-meta"><span>' + esc(horaCorta) + '</span><span>·</span><span>' + esc(modoLbl) + '</span></div>' +
                    '</div>';
                }).join('');
                wrap.innerHTML = html;

                wrap.querySelectorAll('.th-hist-item').forEach(function (el) {
                    el.addEventListener('click', function (ev) {
                        if (ev.target && ev.target.closest && ev.target.closest('.th-hist-act')) return;
                        mostrarConversacion(el.getAttribute('data-cid'));
                        document.getElementById('thRail').classList.remove('open');
                        renderHistorial();
                    });
                });

                wrap.querySelectorAll('.th-hist-act.ren').forEach(function (btnR) {
                    btnR.addEventListener('click', function (ev) {
                        ev.stopPropagation();
                        var cid = btnR.getAttribute('data-cid');
                        var titActual = btnR.getAttribute('data-tit') || '';
                        Swal.fire({
                            title: 'Renombrar conversación',
                            input: 'text',
                            inputValue: titActual,
                            showCancelButton: true,
                            confirmButtonText: 'Guardar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (ans) {
                            if (!ans.isConfirmed || !(ans.value || '').trim()) return;
                            var fd = new FormData();
                            fd.append('op', 'renombrar_chat');
                            fd.append('chatId', cid);
                            fd.append('titulo', ans.value.trim());
                            var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                                .then(function (r) { return r.json(); })
                                .then(function (res) {
                                    if (!res.success) return;
                                    (DATA.historial || []).forEach(function (x) {
                                        if ((x.chatId || ('msg_' + x.analisisId)) === cid) x.tituloContexto = res.titulo;
                                    });
                                    renderHistorial();
                                });
                        });
                    });
                });

                wrap.querySelectorAll('.th-hist-act.del').forEach(function (btnD) {
                    btnD.addEventListener('click', function (ev) {
                        ev.stopPropagation();
                        var cid = btnD.getAttribute('data-cid');
                        Swal.fire({
                            title: '¿Eliminar conversación?',
                            text: 'Se borrará este historial de consultas en Themis IA.',
                            icon: 'warning',
                            showCancelButton: true,
                            confirmButtonColor: '#b42318',
                            confirmButtonText: 'Sí, eliminar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (ans) {
                            if (!ans.isConfirmed) return;
                            var fd = new FormData();
                            fd.append('op', 'eliminar_chat');
                            fd.append('chatId', cid);
                            var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                                .then(function (r) { return r.json(); })
                                .then(function (res) {
                                    if (!res.success) return;
                                    DATA.historial = (DATA.historial || []).filter(function (x) {
                                        return (x.chatId || ('msg_' + x.analisisId)) !== cid;
                                    });
                                    if (CHAT_ID_ACTUAL === cid) document.getElementById('thBtnNew').click();
                                    renderHistorial();
                                });
                        });
                    });
                });
            }

            function renderRespuestaNodo(item) {
                var r = item.resultado || {};
                if (typeof r === 'string') { try { r = JSON.parse(r); } catch (e) { r = { resumenEjecutivo: r }; } }

                var riesgos = r.riesgos || [];
                var clausulas = r.clausulasAusentesOInconsistentes || [];
                var diffs = r.diferenciasVersiones || [];
                var fechas = r.fechasYObligaciones || [];
                var fuentes = r.fuentesCitadas || [];
                var advs = (r.advertencias || []).filter(function (a) {
                    return !/(no se genera.*pdf|procesador de texto|borrador de apoyo|validaci[oó]n de abogada|plantilla b[aá]sica|debe ser revisado.*abogado)/i.test(String(a || ''));
                });
                var borrador = (r.borradorSugerido || '').trim();

                var accion = (r.accionPropuesta && r.accionPropuesta.tipo) ? r.accionPropuesta : null;
                var promptLower = (item.prompt || '').toLowerCase();
                var textoAccion = accion ? ((accion.tipo || '') + ' ' + (accion.resumen || '')) : '';
                var esOperacionExterna = /\b(notion|calendario|reunion|reunión|agenda|agendar|tarea)\b/i.test(promptLower + ' ' + textoAccion)
                    && !riesgos.length && !clausulas.length && !diffs.length && !borrador;
                var pideExportar = /\b(pdf|word|doc|docx|exporta|exportar|descarga|descargar|imprim|informe|reporte|resumen|contrato|borrador|clausul|cláusul|riesgo)\b/i.test(promptLower);
                var tieneContenidoDocumental = riesgos.length || clausulas.length || diffs.length || fechas.length || borrador;
                var tieneContextoFormal = (parseInt(item.contratoId, 10) > 0 || parseInt(item.expedienteId, 10) > 0)
                    || /\b(contrato|cláusula|clausula|expediente|adenda|rescisi|incumplim|revisar documento|comparar versi)\b/i.test(promptLower);
                var tieneEstructurado = Boolean(tieneContenidoDocumental || (tieneContextoFormal && fuentes.length && !esOperacionExterna && !accion));

                var wrap = document.createElement('div');
                wrap.className = 'th-msg-ai';

                function buildAccionHtml(ac) {
                    if (!ac) return '';
                    return '<div class="th-item th-accion-box" style="margin-top:12px;border-left:4px solid var(--teal);display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;">' +
                        '<div><div style="font-size:12px;font-weight:700;color:var(--teal);">Acción propuesta (' + esc(ac.codigo || ac.tipo) + ')</div>' +
                        '<div style="font-size:13.5px;margin-top:2px;">' + esc(ac.resumen || '') + '</div></div>' +
                        '<button type="button" class="th-btn-approve th-btn-aplicar">✓ Aplicar cambio</button>' +
                    '</div>';
                }

                function bindAccion(container, ac) {
                    if (!ac) return;
                    var btnAcc = container.querySelector('.th-btn-aplicar');
                    if (!btnAcc) return;
                    btnAcc.addEventListener('click', function () {
                        var fd = new FormData();
                        fd.append('op', 'aplicar_accion');
                        fd.append('tipo', ac.tipo || '');
                        fd.append('codigo', ac.codigo || '');
                        var cmp = ac.campos || {};
                        fd.append('titulo', cmp.titulo || '');
                        fd.append('estado', cmp.estado || '');
                        fd.append('responsable', cmp.responsable || '');
                        fd.append('fecha', cmp.fecha || '');
                        btnAcc.disabled = true;
                        btnAcc.textContent = 'Aplicando…';
                        var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                            .then(function (resp) { return resp.json(); })
                            .then(function (res) {
                                if (res.success) {
                                    btnAcc.textContent = '✓ Aplicado';
                                    Swal.fire('Actualizado', res.mensaje || 'Cambio aplicado correctamente.', 'success');
                                } else {
                                    btnAcc.disabled = false;
                                    btnAcc.textContent = '✓ Aplicar cambio';
                                    Swal.fire('No permitido', res.error || 'No se pudo aplicar el cambio.', 'warning');
                                }
                            });
                    });
                }

                if (!tieneEstructurado) {
                    var txtResp = r.resumenEjecutivo || 'Listo. ¿En qué más te ayudo?';
                    wrap.innerHTML =
                        '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis" />' +
                        '<div class="th-ai-card" style="padding:14px 18px;">' +
                            '<div class="th-prose">' + renderMarkdown(txtResp) + '</div>' +
                            buildAccionHtml(accion) +
                        '</div>';
                    bindAccion(wrap, accion);
                    return wrap;
                }

                // Contadores calculados en cliente a partir de riesgos reales
                var cAlto = 0, cMedio = 0, cBajo = 0;
                riesgos.forEach(function (x) {
                    var nv = (x.nivel || '').toUpperCase();
                    if (nv === 'ALTO') cAlto++;
                    else if (nv === 'MEDIO') cMedio++;
                    else cBajo++;
                });

                var verdictCls = cAlto > 0 ? 'high' : (cMedio > 0 ? 'med' : '');
                var verdictTxt = cAlto > 0
                    ? (cAlto + (cAlto === 1 ? ' riesgo alto requiere atención' : ' riesgos altos requieren atención'))
                    : (cMedio > 0 ? (cMedio + ' observación(es) de nivel medio por revisar') : 'Sin riesgos altos detectados');
                if (clausulas.length > 0) verdictTxt += ' · ' + clausulas.length + ' cláusula(s) por revisar';

                var estadoHtml = item.estadoRevision === 'APROBADO_ABOGADA'
                    ? '<span class="th-pill th-pill-ok">✓ Aprobado por ' + esc(item.aprobadoPor) + ' (' + esc(item.fechaAprobacion) + ')</span>'
                    : '<span class="th-pill th-pill-warn">Pendiente de revisión</span>' +
                      ' <button type="button" class="th-btn-approve">✓ Aprobar como abogada</button>';

                var tid = ++TAB_SEQ;
                var bodyHtml =
                    '<div class="th-ai-head">' +
                        '<div>' +
                            '<h3 class="th-ai-title">' + esc(item.tituloContexto || etiquetaModo(item.modo)) + '</h3>' +
                            '<div class="th-ai-sub">Respondido ' + esc(item.fechaCreacion || 'Ahora') + '</div>' +
                        '</div>' +
                        '<div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">' + estadoHtml + '</div>' +
                    '</div>' +
                    '<div class="th-verdict ' + verdictCls + '">' +
                        '<span class="th-verdict-txt">' + esc(verdictTxt) + '</span>' +
                        '<div class="th-verdict-counts">' +
                            '<span class="th-pill th-pill-red">' + cAlto + ' Alto</span>' +
                            '<span class="th-pill th-pill-warn">' + cMedio + ' Medio</span>' +
                            '<span class="th-pill th-pill-ok">' + cBajo + ' Bajo</span>' +
                        '</div>' +
                    '</div>' +
                    '<div class="th-tabs" role="tablist" aria-label="Secciones del análisis">' +
                        '<button type="button" class="th-tab" role="tab" id="tab-res-' + tid + '" aria-controls="panel-res-' + tid + '" aria-selected="true" tabindex="0">Resumen</button>' +
                        '<button type="button" class="th-tab" role="tab" id="tab-rie-' + tid + '" aria-controls="panel-rie-' + tid + '" aria-selected="false" tabindex="-1">Riesgos (' + riesgos.length + ')</button>' +
                        '<button type="button" class="th-tab" role="tab" id="tab-cla-' + tid + '" aria-controls="panel-cla-' + tid + '" aria-selected="false" tabindex="-1">Cláusulas faltantes (' + clausulas.length + ')</button>' +
                        '<button type="button" class="th-tab" role="tab" id="tab-fue-' + tid + '" aria-controls="panel-fue-' + tid + '" aria-selected="false" tabindex="-1">Fuentes (' + (fuentes.length + fechas.length) + ')</button>' +
                    '</div>';

                // Panel Resumen
                bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-res-' + tid + '" aria-labelledby="tab-res-' + tid + '">';
                if (r.resumenEjecutivo)
                    bodyHtml += '<div class="th-prose">' + renderMarkdown(r.resumenEjecutivo) + '</div>';
                if (diffs.length) {
                    bodyHtml += '<div style="margin-top:14px;">' + diffs.map(function (x) {
                        return '<details class="th-det" open><summary><span>' + esc(x.aspecto) + '</span><span class="th-pill th-pill-blue">Cambio</span></summary>' +
                            '<div class="th-det-body"><div><strong>Antes:</strong> ' + esc(x.antes) + '</div><div><strong>Ahora:</strong> ' + esc(x.ahora) + '</div>' +
                            '<span class="th-cite-chip">' + esc(x.impacto) + '</span></div></details>';
                    }).join('') + '</div>';
                }
                if (borrador)
                    bodyHtml += '<div style="margin-top:14px;"><div style="font-weight:700;font-size:13px;margin-bottom:6px;">Primer borrador sugerido</div><div class="th-item" style="white-space:pre-wrap;">' + esc(borrador) + '</div></div>';
                if (fuentes.length)
                    bodyHtml += '<div style="margin-top:10px;"><span class="th-cite-chip">' + esc(fuentes[0]) + '</span></div>';
                bodyHtml += '</div>';

                // Panel Riesgos
                bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-rie-' + tid + '" aria-labelledby="tab-rie-' + tid + '" hidden>';
                if (!riesgos.length) bodyHtml += '<div class="th-prose" style="color:var(--text-sec);">No se detectaron riesgos en este análisis.</div>';
                else bodyHtml += riesgos.map(function (x, idx) {
                    var nv = (x.nivel || 'BAJO').toUpperCase();
                    var cls = nv === 'ALTO' ? 'th-pill-red' : (nv === 'MEDIO' ? 'th-pill-warn' : 'th-pill-ok');
                    var lbl = nv === 'ALTO' ? 'Alto' : (nv === 'MEDIO' ? 'Medio' : 'Bajo');
                    return '<details class="th-det"' + (idx === 0 ? ' open' : '') + '>' +
                        '<summary><span>' + esc(x.titulo) + '</span><span class="th-pill ' + cls + '">' + lbl + '</span></summary>' +
                        '<div class="th-det-body"><div>' + esc(x.detalle) + '</div>' +
                        '<span class="th-cite-chip">Fuente: ' + esc(x.cita || 'No verificable con la fuente provista') + '</span></div>' +
                    '</details>';
                }).join('');
                bodyHtml += '</div>';

                // Panel Cláusulas faltantes
                bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-cla-' + tid + '" aria-labelledby="tab-cla-' + tid + '" hidden>';
                if (!clausulas.length) bodyHtml += '<div class="th-prose" style="color:var(--text-sec);">No se reportaron cláusulas ausentes o inconsistentes.</div>';
                else bodyHtml += clausulas.map(function (x, idx) {
                    return '<details class="th-det"' + (idx === 0 ? ' open' : '') + '>' +
                        '<summary><span>' + esc(x.clausula) + '</span><span class="th-pill th-pill-warn">Por revisar</span></summary>' +
                        '<div class="th-det-body"><div>' + esc(x.detalle) + '</div>' +
                        '<span class="th-cite-chip">Fuente: ' + esc(x.cita || 'No verificable con la fuente provista') + '</span></div>' +
                    '</details>';
                }).join('');
                bodyHtml += '</div>';

                // Panel Fuentes y Fechas/Obligaciones reales
                bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-fue-' + tid + '" aria-labelledby="tab-fue-' + tid + '" hidden>';
                if (fechas.length) {
                    bodyHtml += fechas.map(function (x, i) {
                        return '<div class="th-item" style="display:flex;justify-content:space-between;gap:10px;align-items:center;flex-wrap:wrap;">' +
                            '<div style="flex:1;min-width:200px;"><span class="th-pill th-pill-blue">' + esc(x.fecha || 'Sin fecha') + '</span> <strong>' + esc(x.obligacion) + '</strong>' +
                            '<div style="font-size:12px;color:var(--text-sec);margin-top:3px;">Responsable: ' + esc(x.responsable || 'Por asignar') + '</div>' +
                            '<span class="th-cite-chip">' + esc(x.cita || '-') + '</span></div>' +
                            '<div style="display:flex;gap:6px;">' +
                                '<button type="button" class="th-btn-sm th-btn-tarea" data-tidx="' + i + '">+ Tarea</button>' +
                                '<button type="button" class="th-btn-sm th-btn-cal" data-cidx="' + i + '">+ Calendario</button>' +
                            '</div></div>';
                    }).join('');
                }
                if (fuentes.length)
                    bodyHtml += '<div class="th-item">' + fuentes.map(function (f) { return '• ' + esc(f); }).join('<br/>') + '</div>';
                if (advs.length)
                    bodyHtml += '<div class="th-item" style="background:var(--risk-med-bg);color:var(--risk-med-fg);">' + advs.map(function (a) { return '⚠ ' + esc(a); }).join('<br/>') + '</div>';
                if (!fechas.length && !fuentes.length && !advs.length)
                    bodyHtml += '<div class="th-prose" style="color:var(--text-sec);">Sin fuentes adicionales registradas.</div>';
                bodyHtml += '</div>';

                // Atajos reales existentes + redirección 1-clic a Contratos / Expedientes detectados
                var linksHtml = '';
                var textoBusquedaCods = (r.resumenEjecutivo || '') + ' ' + (fuentes || []).join(' ') + ' ' + (item.tituloContexto || '');
                var codsCtr = (textoBusquedaCods.match(/CTR-[A-Z0-9-]+/gi) || []).filter(function (v, i, a) { return a.indexOf(v.toUpperCase()) === i && a.findIndex(function (x) { return x.toUpperCase() === v.toUpperCase(); }) === i; });
                var codsExp = (textoBusquedaCods.match(/EXP-[A-Z0-9-]+/gi) || []).filter(function (v, i, a) { return a.findIndex(function (x) { return x.toUpperCase() === v.toUpperCase(); }) === i; });
                codsCtr.slice(0, 3).forEach(function (cod) {
                    linksHtml += '<a class="th-btn-sm" style="text-decoration:none;display:inline-flex;align-items:center;" href="<%= ResolveUrl("~/Legal/Contratos.aspx") %>">↗ Ir a ' + esc(cod.toUpperCase()) + '</a>';
                });
                codsExp.slice(0, 3).forEach(function (cod) {
                    var expObj = (DATA.expedientes || []).find(function (e) { return (e.codigo || '').toUpperCase() === cod.toUpperCase(); });
                    var hrefExp = expObj ? ('<%= ResolveUrl("~/Legal/FichaAsunto.aspx") %>?id=' + expObj.id) : '<%= ResolveUrl("~/Legal/Asuntos.aspx") %>';
                    linksHtml += '<a class="th-btn-sm" style="text-decoration:none;display:inline-flex;align-items:center;" href="' + hrefExp + '">↗ Ir a ' + esc(cod.toUpperCase()) + '</a>';
                });

                var permitirExportar = !esOperacionExterna && (borrador || riesgos.length || clausulas.length || diffs.length || pideExportar);
                var shortcutsHtml = '';
                if (!esOperacionExterna && tieneContenidoDocumental) {
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-copy-res">Copiar resumen</button>';
                }
                if (borrador) {
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-copy">Copiar borrador</button>';
                }
                if (permitirExportar) {
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-word">⬇ Word</button>' +
                        '<button type="button" class="th-btn-sm th-btn-pdf">🖨 PDF</button>';
                }
                shortcutsHtml += linksHtml;

                if (shortcutsHtml) {
                    bodyHtml += '<div class="th-shortcuts">' + shortcutsHtml + '</div>';
                }

                bodyHtml += buildAccionHtml(accion);
                wrap.innerHTML = '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis" /><div class="th-ai-card">' + bodyHtml + '</div>';
                bindAccion(wrap, accion);

                // Lógica de pestañas accesibles
                var tabs = wrap.querySelectorAll('[role="tab"]');
                var panels = wrap.querySelectorAll('[role="tabpanel"]');
                function activarTab(tabEl) {
                    tabs.forEach(function (t) { t.setAttribute('aria-selected', 'false'); t.setAttribute('tabindex', '-1'); });
                    panels.forEach(function (p) { p.hidden = true; });
                    tabEl.setAttribute('aria-selected', 'true');
                    tabEl.setAttribute('tabindex', '0');
                    var target = wrap.querySelector('#' + tabEl.getAttribute('aria-controls'));
                    if (target) target.hidden = false;
                }
                tabs.forEach(function (t, idx) {
                    t.addEventListener('click', function () { activarTab(t); });
                    t.addEventListener('keydown', function (ev) {
                        if (ev.key === 'ArrowRight') { var n = tabs[(idx + 1) % tabs.length]; n.focus(); activarTab(n); }
                        else if (ev.key === 'ArrowLeft') { var p = tabs[(idx - 1 + tabs.length) % tabs.length]; p.focus(); activarTab(p); }
                    });
                });

                var btnAp = wrap.querySelector('.th-btn-approve');
                if (btnAp) {
                    btnAp.addEventListener('click', function () {
                        Swal.fire({
                            title: 'Aprobar versión revisada',
                            text: 'Se registrará en auditoría que una abogada revisó y aprobó este resultado.',
                            input: 'text',
                            inputPlaceholder: 'Observación opcional...',
                            icon: 'question',
                            showCancelButton: true,
                            confirmButtonText: 'Sí, aprobar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (ans) {
                            if (!ans.isConfirmed) return;
                            var fd = new FormData();
                            fd.append('op', 'aprobar');
                            fd.append('analisisId', item.analisisId);
                            fd.append('observacion', ans.value || '');
                            var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                                .then(function (resp) { return resp.json(); })
                                .then(function (res) {
                                    if (!res.success) { Swal.fire('Error', res.error || 'No se pudo aprobar', 'error'); return; }
                                    item.estadoRevision = 'APROBADO_ABOGADA';
                                    item.aprobadoPor = res.aprobadoPor;
                                    item.fechaAprobacion = res.fecha;
                                    var nuevoNodo = renderRespuestaNodo(item);
                                    wrap.parentNode.replaceChild(nuevoNodo, wrap);
                                    renderHistorial();
                                    Swal.fire('Aprobado', 'Constancia registrada en auditoría.', 'success');
                                });
                        });
                    });
                }

                wrap.querySelectorAll('.th-btn-tarea').forEach(function (btnT) {
                    btnT.addEventListener('click', function () {
                        var ob = fechas[parseInt(btnT.getAttribute('data-tidx'), 10)];
                        if (!ob) return;
                        var fd = new FormData();
                        fd.append('op', 'crear_tarea');
                        fd.append('expedienteId', item.expedienteId || document.getElementById('thExpediente').value || 0);
                        fd.append('titulo', ob.obligacion || '');
                        fd.append('responsable', ob.responsable || 'Por asignar');
                        fd.append('fecha', ob.fecha || '');
                        fd.append('cita', ob.cita || '');
                        var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                            .then(function (resp) { return resp.json(); })
                            .then(function (res) {
                                if (res.success) { btnT.textContent = '✓ Tarea #' + res.tareaId; btnT.disabled = true; }
                            });
                    });
                });

                wrap.querySelectorAll('.th-btn-cal').forEach(function (btnC) {
                    btnC.addEventListener('click', function () {
                        var ob = fechas[parseInt(btnC.getAttribute('data-cidx'), 10)];
                        if (!ob) return;
                        var fd = new FormData();
                        fd.append('op', 'crear_evento');
                        fd.append('expedienteId', item.expedienteId || document.getElementById('thExpediente').value || 0);
                        fd.append('titulo', ob.obligacion || '');
                        fd.append('fecha', ob.fecha || '');
                        var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                            .then(function (resp) { return resp.json(); })
                            .then(function (res) {
                                if (res.success) { btnC.textContent = '✓ Agendado'; btnC.disabled = true; }
                            });
                    });
                });

                var btnCopyRes = wrap.querySelector('.th-btn-copy-res');
                if (btnCopyRes && navigator.clipboard) {
                    btnCopyRes.addEventListener('click', function () {
                        navigator.clipboard.writeText(r.resumenEjecutivo || '').then(function () {
                            btnCopyRes.textContent = '✓ Copiado';
                            setTimeout(function () { btnCopyRes.textContent = 'Copiar resumen'; }, 1600);
                        });
                    });
                }
                var btnCopy = wrap.querySelector('.th-btn-copy');
                if (btnCopy && navigator.clipboard) {
                    btnCopy.addEventListener('click', function () {
                        navigator.clipboard.writeText(borrador).then(function () {
                            btnCopy.textContent = '✓ Copiado';
                            setTimeout(function () { btnCopy.textContent = 'Copiar borrador'; }, 1600);
                        });
                    });
                }

                function construirDocHtml() {
                    var estLbl = item.estadoRevision === 'APROBADO_ABOGADA'
                        ? ('Aprobado por ' + esc(item.aprobadoPor) + ' (' + esc(item.fechaAprobacion) + ')')
                        : 'Borrador de apoyo · Pendiente de validación por abogada';
                    var logoUrl = '<%= Request.Url.GetLeftPart(UriPartial.Authority) + ResolveUrl("~/Legal/img/numeros-one-logo.jpg") %>';
                    var d = '<!DOCTYPE html><html><head><meta charset="utf-8"><title>' + esc(item.tituloContexto || 'Documento Legal') + '</title>' +
                        '<style>body{font-family:Calibri,Arial,sans-serif;color:#16222f;margin:32px;line-height:1.5;}h1{color:#0d2744;font-size:20px;margin-bottom:4px;}h2{color:#143a63;font-size:14px;border-bottom:1px solid #dde3ea;padding-bottom:4px;margin-top:18px;}.meta{font-size:12px;color:#4a5a6b;margin-bottom:16px;}.box{background:#f7f9fb;border:1px solid #dde3ea;padding:10px 12px;margin:8px 0;border-radius:6px;}</style></head><body>' +
                        '<div style="display:flex;justify-content:space-between;align-items:center;border-bottom:2px solid #0d2744;padding-bottom:10px;margin-bottom:14px;">' +
                        '<img src="' + logoUrl + '" alt="Números One · Asesoría Legal y Tributaria" style="height:50px;width:auto;" />' +
                        '<div style="font-size:11.5px;color:#4a5a6b;text-align:right;"><strong>N&Uacute;MEROS ONE</strong><br/>Asesor&iacute;a Legal y Tributaria</div></div>' +
                        '<h1>' + esc(item.tituloContexto || 'Análisis Jurídico - Themis') + '</h1>' +
                        '<div class="meta">Fecha: ' + esc(item.fechaCreacion || 'Ahora') + ' · Estado: <strong>' + estLbl + '</strong></div>';
                    if (r.resumenEjecutivo) d += '<h2>Resumen / Análisis</h2><p>' + esc(r.resumenEjecutivo).replace(/\n/g, '<br/>') + '</p>';
                    if (riesgos.length) {
                        d += '<h2>Riesgos detectados</h2>';
                        riesgos.forEach(function (x) { d += '<div class="box"><strong>[' + esc(x.nivel) + '] ' + esc(x.titulo) + '</strong><br/>' + esc(x.detalle) + '<br/><em>Fuente: ' + esc(x.cita) + '</em></div>'; });
                    }
                    if (clausulas.length) {
                        d += '<h2>Cláusulas faltantes o inconsistentes</h2>';
                        clausulas.forEach(function (x) { d += '<div class="box"><strong>' + esc(x.clausula) + '</strong><br/>' + esc(x.detalle) + '<br/><em>Fuente: ' + esc(x.cita) + '</em></div>'; });
                    }
                    if (fechas.length) {
                        d += '<h2>Fechas y obligaciones</h2>';
                        fechas.forEach(function (x) { d += '<div class="box"><strong>' + esc(x.fecha) + '</strong> — ' + esc(x.obligacion) + ' (Resp: ' + esc(x.responsable) + ')</div>'; });
                    }
                    if (borrador) d += '<h2>Primer borrador sugerido</h2><div class="box" style="white-space:pre-wrap;">' + esc(borrador) + '</div>';
                    if (fuentes.length) d += '<h2>Fuentes citadas</h2><ul>' + fuentes.map(function (f) { return '<li>' + esc(f) + '</li>'; }).join('') + '</ul>';
                    d += '</body></html>';
                    return d;
                }

                var btnWord = wrap.querySelector('.th-btn-word');
                if (btnWord) {
                    btnWord.addEventListener('click', function () {
                        var blob = new Blob(['\ufeff', construirDocHtml()], { type: 'application/msword' });
                        var url = URL.createObjectURL(blob);
                        var a = document.createElement('a');
                        a.href = url;
                        a.download = ((item.tituloContexto || 'Themis_Legal').replace(/[^a-z0-9_-]/gi, '_').substring(0, 40)) + '.doc';
                        document.body.appendChild(a);
                        a.click();
                        document.body.removeChild(a);
                        setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
                    });
                }

                var btnPdf = wrap.querySelector('.th-btn-pdf');
                if (btnPdf) {
                    btnPdf.addEventListener('click', function () {
                        var w = window.open('', '_blank', 'width=860,height=720');
                        if (!w) return;
                        w.document.open();
                        w.document.write(construirDocHtml());
                        w.document.close();
                        setTimeout(function () { w.focus(); w.print(); }, 250);
                    });
                }

                return wrap;
            }

            function mostrarConversacion(chatId) {
                var items = (DATA.historial || []).filter(function (x) {
                    return (x.chatId || ('msg_' + x.analisisId)) === chatId;
                }).slice().reverse();
                if (!items.length) return;

                CHAT_ID_ACTUAL = chatId;
                document.getElementById('thMain').classList.remove('is-home');
                document.getElementById('thWelcome').style.display = 'none';
                document.getElementById('thPrompt').placeholder = 'Responder a Themis…';
                var thread = document.getElementById('thThread');
                thread.style.display = 'flex';
                thread.innerHTML = '';
                CONVERSACION = [];

                items.forEach(function (item) {
                    if (item.prompt) {
                        var uDiv = document.createElement('div');
                        uDiv.className = 'th-msg-user';
                        uDiv.textContent = item.prompt;
                        thread.appendChild(uDiv);
                        CONVERSACION.push({ role: 'user', content: item.prompt });
                    }
                    var r = item.resultado || {};
                    if (typeof r === 'string') { try { r = JSON.parse(r); } catch (e) { r = { resumenEjecutivo: r }; } }
                    if (r.resumenEjecutivo) CONVERSACION.push({ role: 'assistant', content: r.resumenEjecutivo });
                    thread.appendChild(renderRespuestaNodo(item));
                });

                var stream = document.getElementById('thStream');
                requestAnimationFrame(function () { stream.scrollTop = stream.scrollHeight; });
            }

            function enviarConsulta() {
                var btn = document.getElementById('thBtnEnviar');
                var promptInp = document.getElementById('thPrompt');
                var promptTxt = (promptInp.value || '').trim();
                var arch = document.getElementById('thArchivo');
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var eId = parseInt(document.getElementById('thExpediente').value, 10) || 0;
                var bId = parseInt(document.getElementById('thBiblioteca').value, 10) || 0;

                if (!promptTxt && (!arch.files || !arch.files.length) && !cId && !eId && !bId) {
                    promptInp.focus();
                    return;
                }
                try {
                    if (document.body) document.body.classList.remove('app-is-loading');
                    if (window.AppGlobalLoader && window.AppGlobalLoader.hide) window.AppGlobalLoader.hide();
                    if (window.parent && window.parent.AppGlobalLoader && window.parent.AppGlobalLoader.hide) window.parent.AppGlobalLoader.hide();
                } catch (e) { }

                document.getElementById('thMain').classList.remove('is-home');
                document.getElementById('thWelcome').style.display = 'none';
                promptInp.placeholder = 'Responder a Themis…';
                var thread = document.getElementById('thThread');
                thread.style.display = 'flex';
                var stream = document.getElementById('thStream');

                var fileAdj = (arch.files && arch.files.length > 0) ? arch.files[0] : null;
                if (promptTxt || fileAdj) {
                    var uDiv = document.createElement('div');
                    uDiv.className = 'th-msg-user';
                    var uHtml = '';
                    if (fileAdj) {
                        uHtml += '<div style="display:inline-flex;align-items:center;gap:6px;background:rgba(255,255,255,0.16);padding:4px 9px;border-radius:8px;font-size:12px;font-weight:600;margin-bottom:' + (promptTxt ? '6px' : '0') + ';">📎 ' + esc(fileAdj.name) + '</div>';
                    }
                    if (promptTxt) uHtml += '<div>' + esc(promptTxt).replace(/\n/g, '<br/>') + '</div>';
                    uDiv.innerHTML = uHtml;
                    thread.appendChild(uDiv);
                }

                var typing = document.createElement('div');
                typing.className = 'th-msg-ai';
                typing.innerHTML =
                    '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis" />' +
                    '<div class="th-ai-card" style="padding:12px 16px;">' +
                        '<div class="th-typing">Themis está analizando…</div>' +
                    '</div>';
                thread.appendChild(typing);
                stream.scrollTop = stream.scrollHeight;

                var fd = new FormData();
                fd.append('op', 'analizar');
                fd.append('chatId', CHAT_ID_ACTUAL);
                fd.append('modo', document.getElementById('thModo').value);
                fd.append('contratoId', cId);
                fd.append('versionId1', document.getElementById('thVersion1').value);
                fd.append('versionId2', document.getElementById('thVersion2').value);
                fd.append('expedienteId', eId);
                fd.append('bibliotecaId', bId);
                fd.append('instruccion', promptTxt);
                fd.append('ocultarPii', document.getElementById('thChkPii').value === '1' ? '1' : '0');
                fd.append('usarWeb', document.getElementById('thBtnWeb').getAttribute('data-on') === '1' ? '1' : '0');
                fd.append('historialChat', JSON.stringify(CONVERSACION.slice(-8)));
                if (fileAdj) fd.append('archivo', fileAdj);

                arch.value = '';
                var chipEl = document.getElementById('thFileChip');
                if (chipEl) { chipEl.style.display = 'none'; chipEl.innerHTML = ''; }
                promptInp.value = '';
                btn.disabled = true;

                try {
                    if ('Notification' in window && Notification.permission === 'default') {
                        Notification.requestPermission();
                    }
                    var maxId = 0;
                    (DATA.historial || []).forEach(function (h) { if ((h.analisisId || 0) > maxId) maxId = h.analisisId; });
                    localStorage.setItem('themis_pending_req', JSON.stringify({ chatId: CHAT_ID_ACTUAL || '', ultimoId: maxId, ts: Date.now() }));
                } catch (e) { }

                var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        try { localStorage.removeItem('themis_pending_req'); } catch (e) { }
                        btn.disabled = false;
                        if (!res.success) {
                            typing.innerHTML = '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis" /><div class="th-ai-card" style="background:var(--risk-med-bg);color:var(--risk-med-fg);padding:12px 16px;"><div>' + esc(res.error || 'No pude completar el análisis.') + '</div></div>';
                            stream.scrollTop = stream.scrollHeight;
                            return;
                        }
                        if (res.chatId) CHAT_ID_ACTUAL = res.chatId;
                        var nuevo = {
                            chatId: res.chatId || CHAT_ID_ACTUAL,
                            analisisId: res.analisisId,
                            expedienteId: eId,
                            contratoId: cId,
                            modo: document.getElementById('thModo').value,
                            tituloContexto: res.tituloContexto,
                            prompt: promptTxt,
                            modelo: res.modelo,
                            estadoRevision: res.estadoRevision,
                            fechaCreacion: res.fechaCreacion || 'Ahora',
                            resultado: res.resultado
                        };
                        if (promptTxt) CONVERSACION.push({ role: 'user', content: promptTxt });
                        var rr = res.resultado || {};
                        if (typeof rr === 'string') { try { rr = JSON.parse(rr); } catch (e) { rr = { resumenEjecutivo: rr }; } }
                        if (rr.resumenEjecutivo) CONVERSACION.push({ role: 'assistant', content: rr.resumenEjecutivo });

                        var nodo = renderRespuestaNodo(nuevo);
                        if (typing.parentNode) typing.parentNode.replaceChild(nodo, typing);
                        else thread.appendChild(nodo);
                        requestAnimationFrame(function () { stream.scrollTop = stream.scrollHeight; });

                        if (document.hidden && window.themisNotifyBrowser) {
                            var prev = (rr.resumenEjecutivo || 'Tu consulta está lista.').slice(0, 110);
                            window.themisNotifyBrowser('Themis ha respondido', prev);
                        }

                        DATA.historial.unshift(nuevo);
                        renderHistorial();
                    })
                    .catch(function (err) {
                        if (!pageUnloading) {
                            try { localStorage.removeItem('themis_pending_req'); } catch (e) { }
                        }
                        btn.disabled = false;
                        typing.innerHTML = '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis" /><div class="th-ai-card" style="background:var(--risk-high-bg);color:var(--risk-high-fg);padding:12px 16px;"><div>Error de conexión: ' + esc(err.message || 'No fue posible consultar a Themis IA') + '</div></div>';
                        stream.scrollTop = stream.scrollHeight;
                    });
            }

            document.getElementById('thBtnEnviar').addEventListener('click', enviarConsulta);
            document.getElementById('thPrompt').addEventListener('keydown', function (e) {
                if (e.key === 'Enter' && !e.shiftKey) {
                    e.preventDefault();
                    enviarConsulta();
                }
            });

            var thRootEl = document.getElementById('thRoot');
            var btnToggleRail = document.getElementById('thBtnToggleRail');
            var btnFull = document.getElementById('thBtnFull');
            if (btnToggleRail && thRootEl) {
                btnToggleRail.addEventListener('click', function () {
                    var hid = thRootEl.classList.toggle('rail-hidden');
                    btnToggleRail.title = hid ? 'Mostrar historial' : 'Ocultar historial';
                });
            }
            if (btnFull && thRootEl) {
                btnFull.addEventListener('click', function () {
                    var full = thRootEl.classList.toggle('is-fullscreen');
                    btnFull.textContent = full ? '✕' : '⛶';
                    btnFull.title = full ? 'Salir de pantalla completa (Esc)' : 'Pantalla completa';
                    var st = document.getElementById('thStream');
                    if (st) requestAnimationFrame(function () { st.scrollTop = st.scrollHeight; });
                });
                document.addEventListener('keydown', function (e) {
                    if (e.key === 'Escape' && thRootEl.classList.contains('is-fullscreen')) {
                        thRootEl.classList.remove('is-fullscreen');
                        btnFull.textContent = '⛶';
                        btnFull.title = 'Pantalla completa';
                    }
                });
            }

            function normTxt(s) {
                return String(s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
            }

            (function initUnifiedContextPicker() {
                var searchInp = document.getElementById('thCtxSearch');
                var menu = document.getElementById('thCtxMenu');
                var list = document.getElementById('thCtxList');
                var chips = document.getElementById('thCtxChips');
                var tabsWrap = document.getElementById('thCtxTabs');
                var selE = document.getElementById('thExpediente');
                var selC = document.getElementById('thContrato');
                var selB = document.getElementById('thBiblioteca');
                if (!searchInp || !menu || !list || !chips || !selE || !selC || !selB) return;

                var activeTab = 'CTR';

                function seleccionarTab(tab) {
                    activeTab = tab;
                    Array.prototype.forEach.call(tabsWrap.querySelectorAll('.th-ctx-tab'), function (b) {
                        b.classList.toggle('active', b.getAttribute('data-tab') === tab);
                    });
                    var ph = { CTR: '🔍 Buscar contrato...', EXP: '🔍 Buscar expediente...', BIB: '🔍 Buscar norma o criterio...' };
                    searchInp.placeholder = ph[tab] || '🔍 Buscar...';
                }

                var modoSelEl = document.getElementById('thModo');
                if (modoSelEl) {
                    document.querySelectorAll('.th-modo-opt').forEach(function (o) {
                        o.addEventListener('click', function () {
                            var m = o.getAttribute('data-val');
                            if (m === 'REVISAR_CONTRATO' || m === 'COMPARAR_VERSIONES') seleccionarTab('CTR');
                            else if (m === 'BORRADOR_BIBLIOTECA') seleccionarTab('BIB');
                            else seleccionarTab('EXP');
                        });
                    });
                }

                function setVal(sel, val) {
                    sel.value = val;
                    sel.dispatchEvent(new Event('change', { bubbles: true }));
                    renderChips();
                }

                function renderChips() {
                    chips.innerHTML = '';
                    var items = [
                        { sel: selC, icon: '📄' },
                        { sel: selE, icon: '📁' },
                        { sel: selB, icon: '⚖️' }
                    ];
                    items.forEach(function (it) {
                        if (!it.sel.value || it.sel.value === '0') return;
                        var opt = it.sel.options[it.sel.selectedIndex];
                        var txt = opt ? opt.textContent : '';
                        var chip = document.createElement('span');
                        chip.className = 'th-ctx-chip';
                        chip.innerHTML = '<span class="th-ctx-chip-txt" title="' + esc(txt) + '">' + it.icon + ' ' + esc(txt) + '</span>' +
                            '<button type="button" class="th-ctx-chip-x" title="Quitar">×</button>';
                        chip.querySelector('.th-ctx-chip-x').addEventListener('click', function () {
                            setVal(it.sel, '0');
                        });
                        chips.appendChild(chip);
                    });
                }

                function recolectarOpciones() {
                    var arr = [];
                    function pushFrom(sel) {
                        Array.prototype.forEach.call(sel.options, function (opt) {
                            if (!opt.value || opt.value === '0') return;
                            arr.push({ sel: sel, val: opt.value, txt: opt.textContent || '' });
                        });
                    }
                    if (activeTab === 'EXP') pushFrom(selE);
                    else if (activeTab === 'CTR') pushFrom(selC);
                    else pushFrom(selB);
                    return arr;
                }

                function renderLista() {
                    var q = normTxt(searchInp.value.trim());
                    var opts = recolectarOpciones().filter(function (o) {
                        return !q || normTxt(o.txt).indexOf(q) !== -1;
                    });
                    list.innerHTML = '';
                    if (!opts.length) {
                        list.innerHTML = '<div class="th-sel-empty">Sin coincidencias</div>';
                        return;
                    }
                    opts.slice(0, 60).forEach(function (o) {
                        var b = document.createElement('button');
                        b.type = 'button';
                        b.className = 'th-sel-opt' + (o.sel.value === o.val ? ' active' : '');
                        b.textContent = o.txt;
                        b.addEventListener('click', function () {
                            setVal(o.sel, o.val);
                            searchInp.value = '';
                            menu.style.display = 'none';
                        });
                        list.appendChild(b);
                    });
                }

                tabsWrap.addEventListener('click', function (e) {
                    var t = e.target.closest('.th-ctx-tab');
                    if (!t) return;
                    e.stopPropagation();
                    seleccionarTab(t.getAttribute('data-tab') || 'CTR');
                    renderLista();
                    searchInp.focus();
                });

                searchInp.addEventListener('focus', function () {
                    renderLista();
                    menu.style.display = 'block';
                });
                searchInp.addEventListener('input', function () {
                    renderLista();
                    menu.style.display = 'block';
                });
                searchInp.addEventListener('click', function (e) { e.stopPropagation(); });
                searchInp.addEventListener('keydown', function (e) {
                    if (e.key === 'Escape') { menu.style.display = 'none'; searchInp.blur(); }
                });
                menu.addEventListener('click', function (e) { e.stopPropagation(); });
                document.addEventListener('click', function () { menu.style.display = 'none'; });

                [selE, selC, selB].forEach(function (s) {
                    s.addEventListener('change', renderChips);
                    if (window.MutationObserver) {
                        new MutationObserver(function () {
                            renderChips();
                            if (menu.style.display === 'block') renderLista();
                        }).observe(s, { childList: true });
                    }
                });
                renderChips();
            })();

            cargarCatalogos();
        })();
    </script>
</asp:Content>
