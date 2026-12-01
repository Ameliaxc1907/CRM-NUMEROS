<%@ Page Title="Themis IA - Asistente Jurídico" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }
        .th-scope {
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
            color: #0f172a;
            padding: 18px 22px 32px;
            background: #f4f7fb;
            min-height: calc(100vh - 80px);
            box-sizing: border-box;
        }
        .th-scope *, .th-scope *::before, .th-scope *::after { box-sizing: border-box; }
        .th-scope button, .th-scope input, .th-scope select, .th-scope textarea {
            font-family: inherit;
            background-image: none;
            box-shadow: none;
        }
        .th-hero {
            background: linear-gradient(135deg, #0b2447 0%, #133b6e 100%);
            color: #fff;
            border-radius: 16px;
            padding: 16px 22px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            margin-bottom: 18px;
            border: 1px solid rgba(212, 175, 55, 0.35);
        }
        .th-hero-left { display: flex; align-items: center; gap: 14px; }
        .th-avatar {
            width: 62px; height: 62px; border-radius: 16px;
            object-fit: cover; background: #fff;
            border: 2px solid #eab308; padding: 2px;
        }
        .th-title { margin: 0; font-size: 20px; font-weight: 800; letter-spacing: -0.01em; color: #fff; }
        .th-sub { margin: 4px 0 0; font-size: 12.5px; color: #dbeafe; }
        .th-badge-rule {
            background: rgba(250, 204, 21, 0.16);
            border: 1px solid rgba(250, 204, 21, 0.55);
            color: #fef08a;
            padding: 6px 12px;
            border-radius: 999px;
            font-size: 11.5px;
            font-weight: 700;
            white-space: nowrap;
        }
        .th-grid {
            display: grid;
            grid-template-columns: 370px 1fr;
            gap: 18px;
            align-items: start;
        }
        @media (max-width: 1050px) { .th-grid { grid-template-columns: 1fr; } }
        .th-card {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            padding: 16px;
        }
        .th-card-title {
            font-size: 13.5px; font-weight: 800; color: #0f294a;
            margin: 0 0 12px; display: flex; align-items: center; justify-content: space-between;
        }
        .th-lbl { display: block; font-size: 11px; font-weight: 700; color: #475569; text-transform: uppercase; margin: 10px 0 4px; }
        .th-inp, .th-sel, .th-txt {
            width: 100%; border: 1px solid #cbd5e1; border-radius: 10px;
            padding: 8px 10px; font-size: 13px; color: #0f172a; background: #fff;
        }
        .th-txt { min-height: 76px; resize: vertical; }
        .th-inp:focus, .th-sel:focus, .th-txt:focus { outline: none; border-color: #1d4ed8; }
        .th-modes { display: grid; grid-template-columns: 1fr 1fr; gap: 6px; margin-bottom: 6px; }
        .th-mode-btn {
            border: 1px solid #cbd5e1; background: #f8fafc; color: #1e293b;
            border-radius: 10px; padding: 8px 9px; font-size: 12px; font-weight: 700;
            cursor: pointer; text-align: left; transition: all .15s;
        }
        .th-mode-btn.active {
            background: #0f3460; color: #fff; border-color: #0f3460;
        }
        .th-btn-primary {
            width: 100%; margin-top: 12px; padding: 11px 16px;
            background: #0f3460; color: #fff; border: none; border-radius: 11px;
            font-size: 13.5px; font-weight: 800; cursor: pointer;
            display: flex; align-items: center; justify-content: center; gap: 8px;
        }
        .th-btn-primary:hover { background: #164882; }
        .th-btn-primary:disabled { opacity: .6; cursor: not-allowed; }
        .th-priv-box {
            margin-top: 8px; padding: 8px 10px; border-radius: 10px;
            background: #f8fafc; border: 1px solid #e2e8f0;
            display: flex; align-items: center; justify-content: space-between; gap: 8px;
            font-size: 12px;
        }
        .th-btn-sm {
            border: 1px solid #cbd5e1; background: #fff; color: #0f172a;
            border-radius: 8px; padding: 5px 10px; font-size: 11.5px; font-weight: 700; cursor: pointer;
        }
        .th-btn-approve {
            background: #059669; color: #fff; border: none; border-radius: 10px;
            padding: 8px 14px; font-size: 12.5px; font-weight: 800; cursor: pointer;
        }
        .th-btn-approve:hover { background: #047857; }
        .th-pill {
            display: inline-flex; align-items: center; padding: 3px 9px;
            border-radius: 999px; font-size: 11px; font-weight: 700;
        }
        .th-pill-warn { background: #fef3c7; color: #92400e; }
        .th-pill-ok { background: #dcfce7; color: #166534; }
        .th-pill-red { background: #fee2e2; color: #991b1b; }
        .th-pill-blue { background: #dbeafe; color: #1e40af; }
        .th-sec { margin-top: 14px; border-top: 1px solid #e2e8f0; padding-top: 12px; }
        .th-sec h4 { margin: 0 0 8px; font-size: 13px; font-weight: 800; color: #0f294a; }
        .th-item {
            background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px;
            padding: 10px 12px; margin-bottom: 8px; font-size: 12.5px; line-height: 1.45;
        }
        .th-cite { display: block; margin-top: 4px; font-size: 11.5px; color: #0369a1; font-weight: 600; }
        .th-hist-item {
            padding: 9px 10px; border: 1px solid #e2e8f0; border-radius: 10px;
            margin-bottom: 7px; cursor: pointer; background: #fff; font-size: 12px;
        }
        .th-hist-item:hover { border-color: #2563eb; background: #f8fafc; }
        .th-empty {
            text-align: center; padding: 48px 20px; color: #64748b;
        }
        .th-alert-key {
            background: #fffbeb; border: 1px solid #fcd34d; color: #92400e;
            border-radius: 12px; padding: 10px 14px; font-size: 12.5px; margin-bottom: 14px;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="th-scope">
        <div class="th-hero">
            <div class="th-hero-left">
                <img src="<%= ResolveUrl("~/Legal/img/themis-avatar.png") %>" alt="Themis IA" class="th-avatar" />
                <div>
                    <h1 class="th-title">Themis IA · Asistente Jurídico</h1>
                    <p class="th-sub">Revisión de contratos, comparación de versiones, extracción de plazos y primeros borradores con citas verificables.</p>
                </div>
            </div>
            <div class="th-badge-rule">Sugerencia IA · La versión final siempre la aprueba una abogada</div>
        </div>

        <div id="thAlertKey" class="th-alert-key" style="display:none;">
            <strong>Falta la OpenAI API Key:</strong> pega tu clave real en <code>Web.config</code> (clave <code>OpenAI:ApiKey</code>) para activar las consultas en vivo con <span id="thModelName"></span>.
        </div>

        <div class="th-grid">
            <!-- Panel de control -->
            <div>
                <div class="th-card">
                    <div class="th-card-title">1. Qué deseas hacer</div>
                    <div class="th-modes" id="thModes">
                        <button type="button" class="th-mode-btn active" data-modo="REVISAR_CONTRATO">Revisar contrato</button>
                        <button type="button" class="th-mode-btn" data-modo="COMPARAR_VERSIONES">Comparar versiones</button>
                        <button type="button" class="th-mode-btn" data-modo="EXTRAER_FECHAS">Extraer fechas y oblig.</button>
                        <button type="button" class="th-mode-btn" data-modo="RESUMIR">Resumir expediente</button>
                        <button type="button" class="th-mode-btn" data-modo="BORRADOR_BIBLIOTECA" style="grid-column:span 2;">Primer borrador desde Biblioteca</button>
                    </div>

                    <label class="th-lbl">Contrato (opcional)</label>
                    <select id="thContrato" class="th-sel"><option value="0">-- Ninguno --</option></select>

                    <div id="thVersionesWrap" style="display:none;">
                        <label class="th-lbl">Versión principal</label>
                        <select id="thVersion1" class="th-sel"><option value="0">-- Última versión --</option></select>
                        <div id="thVersion2Wrap" style="display:none;">
                            <label class="th-lbl">Comparar contra versión</label>
                            <select id="thVersion2" class="th-sel"><option value="0">-- Seleccionar versión --</option></select>
                        </div>
                    </div>

                    <label class="th-lbl">Expediente / Asunto (opcional)</label>
                    <select id="thExpediente" class="th-sel"><option value="0">-- Ninguno --</option></select>

                    <div id="thPrivBox" class="th-priv-box" style="display:none;">
                        <span id="thPrivText">IA habilitada</span>
                        <button type="button" id="thPrivBtn" class="th-btn-sm">Bloquear IA</button>
                    </div>

                    <label class="th-lbl">Modelo / Norma de Biblioteca (opcional)</label>
                    <select id="thBiblioteca" class="th-sel"><option value="0">-- Consultar biblioteca general --</option></select>

                    <label class="th-lbl">Adjuntar .docx o .txt adicional (opcional)</label>
                    <input type="file" id="thArchivo" class="th-inp" accept=".docx,.txt,.csv,.md" />

                    <label class="th-lbl">Texto / cláusula pegada (opcional)</label>
                    <textarea id="thTextoExtra" class="th-txt" placeholder="Pega aquí un extracto o cláusula si no está subida como archivo..."></textarea>

                    <label class="th-lbl">Instrucción para Themis</label>
                    <textarea id="thInstruccion" class="th-txt" placeholder="Ej.: Señala riesgos, cláusulas ausentes y cita página o sección exacta."></textarea>

                    <button type="button" id="thBtnAnalizar" class="th-btn-primary">Consultar a Themis IA</button>
                </div>

                <div class="th-card" style="margin-top:14px;">
                    <div class="th-card-title">Historial reciente</div>
                    <div id="thHistorial"><div style="font-size:12px;color:#64748b;">Cargando...</div></div>
                </div>
            </div>

            <!-- Panel amplio de resultados -->
            <div class="th-card" id="thResultadoCard">
                <div class="th-empty" id="thEmptyState">
                    <img src="<%= ResolveUrl("~/Legal/img/themis-avatar.png") %>" alt="Themis IA" style="width:92px;height:92px;border-radius:20px;margin-bottom:10px;border:2px solid #eab308;" />
                    <h3 style="margin:0 0 6px;color:#0f294a;">Lista para revisar contigo</h3>
                    <p style="margin:0;font-size:13px;max-width:480px;margin-inline:auto;">
                        Selecciona un contrato, expediente o documento de Biblioteca y elige qué análisis necesitas. Todas las respuestas incluyen citas verificables y requieren aprobación de una abogada.
                    </p>
                </div>
                <div id="thResultadoBody" style="display:none;"></div>
            </div>
        </div>
    </div>

    <script>
        (function () {
            var HANDLER = '<%= ResolveUrl("~/Legal/ThemisIaHandler.ashx") %>';
            var DATA = { expedientes: [], contratos: [], biblioteca: [], historial: [] };
            var MODO = 'REVISAR_CONTRATO';
            var ANALISIS_ACTUAL = null;

            function esc(s) {
                return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
            }

            document.querySelectorAll('#thModes .th-mode-btn').forEach(function (btn) {
                btn.addEventListener('click', function () {
                    document.querySelectorAll('#thModes .th-mode-btn').forEach(function (b) { b.classList.remove('active'); });
                    btn.classList.add('active');
                    MODO = btn.getAttribute('data-modo');
                    actualizarVisibilidadVersiones();
                });
            });

            function actualizarVisibilidadVersiones() {
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                document.getElementById('thVersionesWrap').style.display = cId > 0 ? 'block' : 'none';
                document.getElementById('thVersion2Wrap').style.display = (cId > 0 && MODO === 'COMPARAR_VERSIONES') ? 'block' : 'none';
            }

            function actualizarPrivacidadUI() {
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var eId = parseInt(document.getElementById('thExpediente').value, 10) || 0;
                var box = document.getElementById('thPrivBox');
                if (!cId && !eId) { box.style.display = 'none'; return; }

                var obj = cId ? DATA.contratos.find(function (x) { return x.id === cId; }) : DATA.expedientes.find(function (x) { return x.id === eId; });
                if (!obj) { box.style.display = 'none'; return; }

                box.style.display = 'flex';
                var txt = document.getElementById('thPrivText');
                var btn = document.getElementById('thPrivBtn');
                if (obj.iaHabilitada) {
                    txt.innerHTML = '<span class="th-pill th-pill-ok">IA habilitada</span>';
                    btn.textContent = 'Bloquear IA';
                } else {
                    txt.innerHTML = '<span class="th-pill th-pill-red">IA bloqueada (Confidencial)</span>';
                    btn.textContent = 'Habilitar IA';
                }
                btn.onclick = function () {
                    var fd = new FormData();
                    fd.append('op', 'toggle_privacidad');
                    fd.append('tipo', cId ? 'CONTRATO' : 'EXPEDIENTE');
                    fd.append('id', cId || eId);
                    fd.append('habilitada', obj.iaHabilitada ? '0' : '1');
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

            document.getElementById('thContrato').addEventListener('change', function () {
                var cId = parseInt(this.value, 10) || 0;
                var v1 = document.getElementById('thVersion1');
                var v2 = document.getElementById('thVersion2');
                v1.innerHTML = '<option value="0">-- Última versión --</option>';
                v2.innerHTML = '<option value="0">-- Seleccionar versión --</option>';
                var ctr = DATA.contratos.find(function (x) { return x.id === cId; });
                if (ctr && ctr.versiones) {
                    ctr.versiones.forEach(function (v) {
                        var opt = '<option value="' + v.versionId + '">' + esc(v.numero + ' · ' + v.archivo + ' (' + v.fecha + ')') + '</option>';
                        v1.insertAdjacentHTML('beforeend', opt);
                        v2.insertAdjacentHTML('beforeend', opt);
                    });
                }
                actualizarVisibilidadVersiones();
                actualizarPrivacidadUI();
            });

            document.getElementById('thExpediente').addEventListener('change', actualizarPrivacidadUI);

            function cargarCatalogos() {
                fetch(HANDLER + '?op=catalogos')
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        if (!res.success) return;
                        DATA = res;
                        document.getElementById('thModelName').textContent = res.modelo || 'gpt-4.1-mini';
                        document.getElementById('thAlertKey').style.display = res.apiKeyConfigurada ? 'none' : 'block';

                        var selC = document.getElementById('thContrato');
                        selC.innerHTML = '<option value="0">-- Ninguno --</option>';
                        (res.contratos || []).forEach(function (c) {
                            selC.insertAdjacentHTML('beforeend', '<option value="' + c.id + '">' + esc(c.codigo + ' · ' + c.titulo) + '</option>');
                        });

                        var selE = document.getElementById('thExpediente');
                        selE.innerHTML = '<option value="0">-- Ninguno --</option>';
                        (res.expedientes || []).forEach(function (e) {
                            selE.insertAdjacentHTML('beforeend', '<option value="' + e.id + '">' + esc(e.codigo + ' · ' + e.titulo + ' (' + e.pais + ')') + '</option>');
                        });

                        var selB = document.getElementById('thBiblioteca');
                        selB.innerHTML = '<option value="0">-- Consultar biblioteca general --</option>';
                        (res.biblioteca || []).forEach(function (b) {
                            selB.insertAdjacentHTML('beforeend', '<option value="' + b.id + '">' + esc('[' + b.pais + '] ' + b.titulo) + '</option>');
                        });

                        renderHistorial();
                    });
            }

            function renderHistorial() {
                var wrap = document.getElementById('thHistorial');
                var list = DATA.historial || [];
                if (!list.length) {
                    wrap.innerHTML = '<div style="font-size:12px;color:#64748b;">Aún no hay análisis guardados.</div>';
                    return;
                }
                wrap.innerHTML = list.map(function (h, idx) {
                    var badge = h.estadoRevision === 'APROBADO_ABOGADA'
                        ? '<span class="th-pill th-pill-ok">Aprobado</span>'
                        : '<span class="th-pill th-pill-warn">Pendiente revisión</span>';
                    return '<div class="th-hist-item" data-idx="' + idx + '">' +
                        '<div style="display:flex;justify-content:space-between;gap:6px;align-items:center;">' +
                        '<strong>' + esc(h.tituloContexto) + '</strong>' + badge + '</div>' +
                        '<div style="color:#64748b;font-size:11px;margin-top:3px;">' + esc(h.modo + ' · ' + h.fechaCreacion) + '</div>' +
                    '</div>';
                }).join('');
                wrap.querySelectorAll('.th-hist-item').forEach(function (el) {
                    el.addEventListener('click', function () {
                        var h = DATA.historial[parseInt(el.getAttribute('data-idx'), 10)];
                        if (h) mostrarResultado(h);
                    });
                });
            }

            function mostrarResultado(item) {
                ANALISIS_ACTUAL = item;
                document.getElementById('thEmptyState').style.display = 'none';
                var body = document.getElementById('thResultadoBody');
                body.style.display = 'block';

                var r = item.resultado || {};
                if (typeof r === 'string') { try { r = JSON.parse(r); } catch (e) { r = { resumenEjecutivo: r }; } }

                var estadoHtml = item.estadoRevision === 'APROBADO_ABOGADA'
                    ? '<span class="th-pill th-pill-ok">Aprobado por ' + esc(item.aprobadoPor) + ' (' + esc(item.fechaAprobacion) + ')</span>'
                    : '<span class="th-pill th-pill-warn">Borrador IA · Pendiente de revisión por abogada</span>' +
                      ' <button type="button" class="th-btn-approve" id="thBtnAprobar">Aprobar versión por Abogada</button>';

                var html = '<div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;">' +
                    '<div><h3 style="margin:0;color:#0f294a;">' + esc(item.tituloContexto) + '</h3>' +
                    '<div style="font-size:11.5px;color:#64748b;margin-top:2px;">Modo: ' + esc(item.modo) + ' · Modelo: ' + esc(item.modelo) + '</div></div>' +
                    '<div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">' + estadoHtml + '</div></div>';

                if (r.resumenEjecutivo) {
                    html += '<div class="th-sec"><h4>Resumen / Análisis</h4><div class="th-item">' + esc(r.resumenEjecutivo).replace(/\n/g, '<br/>') + '</div></div>';
                }

                if (r.riesgos && r.riesgos.length) {
                    html += '<div class="th-sec"><h4>Riesgos detectados</h4>' + r.riesgos.map(function (x) {
                        var cls = (x.nivel || '').toUpperCase() === 'ALTO' ? 'th-pill-red' : ((x.nivel || '').toUpperCase() === 'MEDIO' ? 'th-pill-warn' : 'th-pill-blue');
                        return '<div class="th-item"><span class="th-pill ' + cls + '">' + esc(x.nivel || 'RIESGO') + '</span> <strong>' + esc(x.titulo) + '</strong>' +
                            '<div style="margin-top:4px;">' + esc(x.detalle) + '</div>' +
                            '<span class="th-cite">Fuente / Cita: ' + esc(x.cita || 'No verificable') + '</span></div>';
                    }).join('') + '</div>';
                }

                if (r.clausulasAusentesOInconsistentes && r.clausulasAusentesOInconsistentes.length) {
                    html += '<div class="th-sec"><h4>Cláusulas ausentes o inconsistentes</h4>' + r.clausulasAusentesOInconsistentes.map(function (x) {
                        return '<div class="th-item"><strong>' + esc(x.clausula) + '</strong><div>' + esc(x.detalle) + '</div>' +
                            '<span class="th-cite">Fuente / Cita: ' + esc(x.cita || 'No verificable') + '</span></div>';
                    }).join('') + '</div>';
                }

                if (r.diferenciasVersiones && r.diferenciasVersiones.length) {
                    html += '<div class="th-sec"><h4>Diferencias entre versiones</h4>' + r.diferenciasVersiones.map(function (x) {
                        return '<div class="th-item"><strong>' + esc(x.aspecto) + '</strong>' +
                            '<div><strong>Antes:</strong> ' + esc(x.antes) + '</div>' +
                            '<div><strong>Ahora:</strong> ' + esc(x.ahora) + '</div>' +
                            '<span class="th-cite">Impacto: ' + esc(x.impacto) + '</span></div>';
                    }).join('') + '</div>';
                }

                if (r.fechasYObligaciones && r.fechasYObligaciones.length) {
                    html += '<div class="th-sec"><h4>Fechas y obligaciones extraídas</h4>' + r.fechasYObligaciones.map(function (x, i) {
                        return '<div class="th-item" style="display:flex;justify-content:space-between;gap:10px;align-items:center;">' +
                            '<div><span class="th-pill th-pill-blue">' + esc(x.fecha || 'Sin fecha') + '</span> <strong>' + esc(x.obligacion) + '</strong>' +
                            '<div style="font-size:11.5px;color:#475569;margin-top:2px;">Responsable sugerido: ' + esc(x.responsable || 'Por asignar') + '</div>' +
                            '<span class="th-cite">Fuente: ' + esc(x.cita || '-') + '</span></div>' +
                            '<button type="button" class="th-btn-sm th-btn-tarea" data-tidx="' + i + '">+ Crear Tarea</button></div>';
                    }).join('') + '</div>';
                }

                if (r.borradorSugerido) {
                    html += '<div class="th-sec"><h4>Primer borrador sugerido</h4>' +
                        '<div class="th-item" style="white-space:pre-wrap;background:#fff;">' + esc(r.borradorSugerido) + '</div></div>';
                }

                if (r.fuentesCitadas && r.fuentesCitadas.length) {
                    html += '<div class="th-sec"><h4>Fuentes citadas</h4><div class="th-item">' +
                        r.fuentesCitadas.map(function (f) { return '• ' + esc(f); }).join('<br/>') + '</div></div>';
                }

                if (r.advertencias && r.advertencias.length) {
                    html += '<div class="th-sec"><h4>Advertencias legales</h4><div class="th-item" style="background:#fffbeb;border-color:#fde68a;">' +
                        r.advertencias.map(function (a) { return '⚠ ' + esc(a); }).join('<br/>') + '</div></div>';
                }

                body.innerHTML = html;

                var btnAp = document.getElementById('thBtnAprobar');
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
                            fetch(HANDLER, { method: 'POST', body: fd })
                                .then(function (resp) { return resp.json(); })
                                .then(function (res) {
                                    if (!res.success) { Swal.fire('Error', res.error || 'No se pudo aprobar', 'error'); return; }
                                    item.estadoRevision = 'APROBADO_ABOGADA';
                                    item.aprobadoPor = res.aprobadoPor;
                                    item.fechaAprobacion = res.fecha;
                                    mostrarResultado(item);
                                    renderHistorial();
                                    Swal.fire('Aprobado', 'Constancia registrada en auditoría.', 'success');
                                });
                        });
                    });
                }

                body.querySelectorAll('.th-btn-tarea').forEach(function (btnT) {
                    btnT.addEventListener('click', function () {
                        var ob = r.fechasYObligaciones[parseInt(btnT.getAttribute('data-tidx'), 10)];
                        if (!ob) return;
                        var fd = new FormData();
                        fd.append('op', 'crear_tarea');
                        fd.append('expedienteId', item.expedienteId || document.getElementById('thExpediente').value || 0);
                        fd.append('titulo', ob.obligacion || '');
                        fd.append('responsable', ob.responsable || 'Por asignar');
                        fd.append('fecha', ob.fecha || '');
                        fd.append('cita', ob.cita || '');
                        fetch(HANDLER, { method: 'POST', body: fd })
                            .then(function (resp) { return resp.json(); })
                            .then(function (res) {
                                if (res.success) Swal.fire('Tarea creada', 'Se creó la tarea #' + res.tareaId + ' en Legal.', 'success');
                                else Swal.fire('Error', res.error || 'No se pudo crear la tarea', 'error');
                            });
                    });
                });
            }

            document.getElementById('thBtnAnalizar').addEventListener('click', function () {
                var btn = this;
                var fd = new FormData();
                fd.append('op', 'analizar');
                fd.append('modo', MODO);
                fd.append('contratoId', document.getElementById('thContrato').value);
                fd.append('versionId1', document.getElementById('thVersion1').value);
                fd.append('versionId2', document.getElementById('thVersion2').value);
                fd.append('expedienteId', document.getElementById('thExpediente').value);
                fd.append('bibliotecaId', document.getElementById('thBiblioteca').value);
                fd.append('textoExtra', document.getElementById('thTextoExtra').value);
                fd.append('instruccion', document.getElementById('thInstruccion').value);
                var arch = document.getElementById('thArchivo');
                if (arch.files && arch.files.length > 0) fd.append('archivo', arch.files[0]);

                btn.disabled = true;
                btn.textContent = 'Analizando con Themis IA...';

                fetch(HANDLER, { method: 'POST', body: fd })
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        btn.disabled = false;
                        btn.textContent = 'Consultar a Themis IA';
                        if (!res.success) {
                            Swal.fire('No se pudo analizar', res.error || 'Error inesperado', 'warning');
                            return;
                        }
                        var nuevo = {
                            analisisId: res.analisisId,
                            expedienteId: parseInt(document.getElementById('thExpediente').value, 10) || 0,
                            contratoId: parseInt(document.getElementById('thContrato').value, 10) || 0,
                            modo: MODO,
                            tituloContexto: res.tituloContexto,
                            modelo: res.modelo,
                            estadoRevision: res.estadoRevision,
                            fechaCreacion: 'Ahora',
                            resultado: res.resultado
                        };
                        DATA.historial.unshift(nuevo);
                        mostrarResultado(nuevo);
                        renderHistorial();
                    })
                    .catch(function (err) {
                        btn.disabled = false;
                        btn.textContent = 'Consultar a Themis IA';
                        Swal.fire('Error de conexión', err.message || 'No fue posible consultar a Themis IA', 'error');
                    });
            });

            cargarCatalogos();
        })();
    </script>
</asp:Content>
