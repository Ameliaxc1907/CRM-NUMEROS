(function (w) {
    'use strict';

    var HANDLER = 'ImportacionOperacion.ashx';
    var CSS_ID = 'legal-import-css';
    var MODAL_ID = 'legalImportModalBg';
    var STATE = { opts: {}, data: null };

    function esc(s) {
        return String(s == null ? '' : s)
            .replace(/&/g, '&amp;').replace(/</g, '&lt;')
            .replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    function nombreModulo(m) {
        var map = {
            SOLICITUDES: 'Solicitudes', SOCIEDADES: 'Sociedades', CLIENTES: 'Clientes',
            ASUNTOS: 'Asuntos', CONTRATOS: 'Contratos', TAREAS: 'Tareas',
            CALENDARIO: 'Calendario', BIBLIOTECA: 'Biblioteca Jurídica'
        };
        var k = String(m || '').toUpperCase().trim();
        return map[k] || m || 'Área Legal';
    }

    function ensureStyle() {
        if (document.getElementById(CSS_ID)) return;
        var st = document.createElement('style');
        st.id = CSS_ID;
        st.textContent =
            '#' + MODAL_ID + '{position:fixed;inset:0;background:rgba(15,23,42,.58);z-index:10050;display:none;align-items:center;justify-content:center;padding:16px;font-family:Inter,Segoe UI,sans-serif;}' +
            '#' + MODAL_ID + '.open{display:flex;}' +
            '.lim-card{width:100%;max-width:1100px;max-height:92vh;background:#fff;border-radius:16px;border:1px solid #E2E8F0;display:flex;flex-direction:column;overflow:hidden;color:#0F172A;}' +
            '.lim-head{padding:14px 20px;background:#0B2545;color:#fff;display:flex;align-items:center;justify-content:space-between;gap:12px;}' +
            '.lim-head h3{margin:0;font-size:16px;font-weight:700;color:#fff !important;}' +
            '.lim-close{width:30px;height:30px;border-radius:999px;border:1px solid rgba(255,255,255,.28);background:rgba(255,255,255,.12);color:#fff;font-weight:700;cursor:pointer;}' +
            '.lim-body{padding:16px 20px;overflow:auto;flex:1;display:flex;flex-direction:column;gap:12px;}' +
            '.lim-drop{border:1.5px dashed #94A3B8;border-radius:12px;padding:16px;background:#F8FAFC;display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap;transition:border-color .15s ease,background .15s ease;}' +
            '.lim-drop.is-dragover{border-color:#0A54A9;background:#EFF6FF;}' +
            '.lim-map-box{border:1px solid #E2E8F0;border-radius:10px;padding:12px;background:#F8FAFC;display:none;flex-direction:column;gap:10px;}' +
            '.lim-map-grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(210px,1fr));gap:8px;}' +
            '.lim-map-item label{display:block;font-size:11px;font-weight:700;color:#475569;margin-bottom:3px;}' +
            '.lim-tabs{display:flex;gap:8px;flex-wrap:wrap;border-bottom:1px solid #E2E8F0;padding-bottom:8px;}' +
            '.lim-tab{padding:6px 13px;border-radius:999px;border:1px solid #E2E8F0;background:#fff;color:#475569;font-size:12.5px;font-weight:700;cursor:pointer;}' +
            '.lim-tab.active{background:#0B315B;border-color:#0B315B;color:#fff;}' +
            '.lim-tbl-wrap{overflow:auto;border:1px solid #E2E8F0;border-radius:10px;max-height:350px;}' +
            '.lim-tbl{width:100%;border-collapse:collapse;font-size:12px;}' +
            '.lim-tbl th{background:#F4F7FB;color:#0B2545;padding:8px 10px;text-align:left;border-bottom:1px solid #E2E8F0;position:sticky;top:0;z-index:2;}' +
            '.lim-tbl td{padding:6px 8px;border-bottom:1px solid #F1F5F9;vertical-align:middle;}' +
            '.lim-inp{width:100%;min-width:100px;padding:4px 7px;border:1px solid #CBD5E1;border-radius:6px;font-size:12px;color:#0F172A;background:#fff;}' +
            '.lim-pill{display:inline-block;padding:2px 8px;border-radius:999px;font-size:11px;font-weight:700;white-space:nowrap;}' +
            '.lim-pill-ok{background:#DDF7E7;color:#166534;}' +
            '.lim-pill-warn{background:#FFF3D6;color:#9A5B00;}' +
            '.lim-pill-err{background:#FEF2F2;color:#B91C1C;}' +
            '.lim-foot{padding:12px 20px;border-top:1px solid #E2E8F0;background:#F8FAFC;display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;}' +
            '.lim-btn{padding:7px 14px;border-radius:999px;font-size:12px;font-weight:700;cursor:pointer;border:1px solid #CBD5E1;background:#fff;color:#0B2545;}' +
            '.lim-btn-pri{background:#0B315B;border-color:#0B315B;color:#fff;}' +
            '.lim-btn:disabled{opacity:.55;cursor:not-allowed;}';
        document.head.appendChild(st);
    }

    function ensureModal() {
        ensureStyle();
        var bg = document.getElementById(MODAL_ID);
        if (bg) return bg;
        bg = document.createElement('div');
        bg.id = MODAL_ID;
        bg.innerHTML =
            '<div class="lim-card">' +
                '<div class="lim-head">' +
                    '<h3 id="limTitle">Importar información</h3>' +
                    '<div style="display:flex;align-items:center;gap:8px;">' +
                        '<button type="button" class="lim-btn" id="limBtnHistToggle" style="background:rgba(255,255,255,.15);border-color:rgba(255,255,255,.35);color:#fff;">Historial de archivos</button>' +
                        '<button type="button" class="lim-close" id="limBtnClose">✕</button>' +
                    '</div>' +
                '</div>' +
                '<div class="lim-body">' +
                    '<div id="limHistWrap" style="display:none;flex-direction:column;gap:10px;"></div>' +
                    '<div id="limMainWrap" style="display:flex;flex-direction:column;gap:12px;">' +
                    '<div class="lim-drop" id="limDropZone">' +
                        '<div><strong>Selecciona o arrastra tu archivo aquí</strong><div style="font-size:12px;color:#64748B;margin-top:2px;">Compatible con Excel (.xlsx/.xls), CSV, Word (.docx), PDF e imágenes (.png, .jpg, .bmp, .tif).</div><div id="limFilePicked" style="font-size:11.5px;color:#0A54A9;font-weight:700;margin-top:4px;display:none;"></div></div>' +
                        '<div style="display:flex;gap:8px;align-items:center;">' +
                            '<input type="file" id="limFile" accept=".xlsx,.xls,.csv,.txt,.docx,.pdf,.png,.jpg,.jpeg,.bmp,.tif,.tiff" style="font-size:12px;" />' +
                            '<button type="button" class="lim-btn lim-btn-pri" id="limBtnPreview">Analizar y previsualizar</button>' +
                        '</div>' +
                    '</div>' +
                    '<div id="limSummary" style="display:none;font-size:12.5px;padding:10px 14px;border-radius:10px;background:#EFF6FF;border:1px solid #BFDBFE;color:#0B2545;"></div>' +
                    '<div id="limMapBox" class="lim-map-box"></div>' +
                    '<div id="limPreviewWrap" style="display:none;">' +
                        '<div class="lim-tabs" id="limTabs"></div>' +
                        '<div class="lim-tbl-wrap" id="limTblWrap"></div>' +
                    '</div>' +
                    '<div id="limFreeWrap" style="display:none;flex-direction:column;gap:8px;">' +
                        '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;">' +
                            '<strong style="font-size:13px;">Texto leído del archivo</strong>' +
                            '<button type="button" class="lim-btn" id="limBtnThemis">Organizar con Themis IA (opcional)</button>' +
                        '</div>' +
                        '<pre id="limFreeText" style="margin:0;padding:10px;border:1px solid #E2E8F0;border-radius:8px;background:#F8FAFC;max-height:220px;overflow:auto;font-size:12px;white-space:pre-wrap;"></pre>' +
                    '</div>' +
                    '</div>' +
                '</div>' +
                '<div class="lim-foot">' +
                    '<span style="font-size:12px;color:#64748B;">Revisa y corrige los campos antes de aprobar. Los duplicados y filas con error no se importan.</span>' +
                    '<div style="display:flex;gap:8px;">' +
                        '<button type="button" class="lim-btn" id="limBtnCancel">Cancelar</button>' +
                        '<button type="button" class="lim-btn lim-btn-pri" id="limBtnApprove" disabled>Aprobar e importar</button>' +
                    '</div>' +
                '</div>' +
            '</div>';
        document.body.appendChild(bg);

        document.getElementById('limBtnClose').onclick = cerrar;
        document.getElementById('limBtnCancel').onclick = cerrar;
        document.getElementById('limBtnPreview').onclick = previsualizar;
        document.getElementById('limBtnApprove').onclick = confirmar;
        document.getElementById('limBtnThemis').onclick = asistirThemis;
        document.getElementById('limBtnHistToggle').onclick = toggleHistorial;

        var dz = document.getElementById('limDropZone');
        var fileInp = document.getElementById('limFile');
        var pickedEl = document.getElementById('limFilePicked');
        var extOk = /\.(xlsx|xls|csv|txt|docx|pdf|png|jpe?g|bmp|tiff?)$/i;
        function setArchivoSeleccionado(file) {
            if (!file) return;
            if (!extOk.test(file.name || '')) {
                Swal.fire('Formato no compatible', 'Usa Excel (.xlsx/.xls), CSV, TXT, Word (.docx), PDF o imagen.', 'warning');
                return;
            }
            STATE.droppedFile = file;
            try {
                var dt = new DataTransfer();
                dt.items.add(file);
                fileInp.files = dt.files;
            } catch (ex) { }
            if (pickedEl) {
                pickedEl.textContent = 'Archivo listo: ' + file.name;
                pickedEl.style.display = 'block';
            }
        }
        fileInp.addEventListener('change', function () {
            if (fileInp.files && fileInp.files[0]) setArchivoSeleccionado(fileInp.files[0]);
        });
        ['dragenter', 'dragover'].forEach(function (ev) {
            bg.addEventListener(ev, function (e) {
                e.preventDefault(); e.stopPropagation();
                dz.classList.add('is-dragover');
            });
        });
        ['dragleave', 'drop'].forEach(function (ev) {
            bg.addEventListener(ev, function (e) {
                e.preventDefault(); e.stopPropagation();
                if (ev === 'drop' || !bg.contains(e.relatedTarget)) dz.classList.remove('is-dragover');
            });
        });
        bg.addEventListener('drop', function (e) {
            var files = e.dataTransfer && e.dataTransfer.files;
            if (files && files.length) setArchivoSeleccionado(files[0]);
        });
        return bg;
    }

    function toggleHistorial(forzarCerrar) {
        var hist = document.getElementById('limHistWrap');
        var main = document.getElementById('limMainWrap');
        var btn = document.getElementById('limBtnHistToggle');
        var foot = document.querySelector('#' + MODAL_ID + ' .lim-foot');
        if (!hist || !main) return;
        var abrir = (forzarCerrar === true) ? false : (hist.style.display === 'none');
        hist.style.display = abrir ? 'flex' : 'none';
        main.style.display = abrir ? 'none' : 'flex';
        if (foot) foot.style.display = abrir ? 'none' : 'flex';
        if (btn) btn.textContent = abrir ? 'Volver a importar' : 'Historial de archivos';
        if (abrir) cargarHistorial();
    }

    function cargarHistorial() {
        var hist = document.getElementById('limHistWrap');
        if (!hist) return;
        hist.innerHTML = '<div style="padding:16px;text-align:center;color:#64748B;font-size:12.5px;">Cargando historial de importaciones...</div>';
        var fd = new FormData();
        fd.append('op', 'listar_lotes');
        fd.append('modulo', STATE.opts.modulo || 'SOCIEDADES');
        fd.append('todos', '1');
        fetch(HANDLER, { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(parseJsonSafe)
            .then(function (res) {
                if (!res || !res.success) {
                    hist.innerHTML = '<div style="padding:14px;color:#B91C1C;font-size:12.5px;">' + esc((res && res.error) || 'No se pudo cargar el historial.') + '</div>';
                    return;
                }
                var lotes = res.lotes || [];
                if (!lotes.length) {
                    hist.innerHTML = '<div style="padding:20px;text-align:center;color:#64748B;font-size:12.5px;border:1px dashed #CBD5E1;border-radius:10px;">Aún no hay lotes registrados en el historial de importaciones.</div>';
                    return;
                }
                var rows = lotes.map(function (l) {
                    var esAct = l.estado === 'ACTIVO';
                    var pill = esAct
                        ? '<span class="lim-pill lim-pill-ok">Activo (' + l.totalItems + ')</span>'
                        : '<span class="lim-pill lim-pill-warn">Revertido</span>';
                    var acc = esAct
                        ? '<button type="button" class="lim-btn" style="color:#B91C1C;border-color:#FECACA;padding:4px 10px;" data-rev-lote="' + l.loteId + '">Deshacer carga</button>'
                        : '<span style="font-size:11px;color:#64748B;">Por ' + esc(l.usuarioReversion) + '<br/>' + esc(l.fechaReversion) + '</span>';
                    return '<tr>' +
                        '<td><strong>#' + l.loteId + '</strong></td>' +
                        '<td><div style="font-weight:700;">' + esc(l.archivo) + '</div><div style="font-size:11px;color:#64748B;">' + esc(l.resumen) + '</div></td>' +
                        '<td>' + esc(nombreModulo(l.modulo)) + '</td>' +
                        '<td><div>' + esc(l.usuario) + '</div><div style="font-size:11px;color:#64748B;">' + esc(l.fechaImportacion) + '</div></td>' +
                        '<td>' + pill + '</td>' +
                        '<td>' + acc + '</td>' +
                    '</tr>';
                }).join('');
                hist.innerHTML =
                    '<div style="font-size:12px;color:#475569;">Solo se pueden deshacer cargas cuyos registros no hayan sido editados ni vinculados después.</div>' +
                    '<div class="lim-tbl-wrap"><table class="lim-tbl"><thead><tr><th>Carga</th><th>Archivo / Resumen</th><th>Sección</th><th>Usuario / Fecha</th><th>Estado</th><th>Acción</th></tr></thead><tbody>' + rows + '</tbody></table></div>';
                hist.querySelectorAll('[data-rev-lote]').forEach(function (b) {
                    b.onclick = function () { solicitarReversion(parseInt(b.getAttribute('data-rev-lote'), 10)); };
                });
            })
            .catch(function () {
                hist.innerHTML = '<div style="padding:14px;color:#B91C1C;font-size:12.5px;">Error de conexión al consultar historial.</div>';
            });
    }

    function solicitarReversion(loteId) {
        var fd = new FormData();
        fd.append('op', 'previsualizar_reversion');
        fd.append('loteId', String(loteId));
        fetch(HANDLER, { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(parseJsonSafe)
            .then(function (res) {
                if (!res || !res.success) {
                    Swal.fire('No permitido', (res && res.error) || 'No se pudo analizar el lote.', 'error');
                    return;
                }
                if (!res.puedeRevertir) {
                    var lista = (res.conflictos || []).slice(0, 6).map(function (c) { return '• ' + esc(c); }).join('<br/>');
                    Swal.fire({
                        icon: 'warning',
                        title: 'Reversión bloqueada por seguridad',
                        html: '<div style="text-align:left;font-size:12.5px;">No se puede revertir el lote #' + res.loteId + ' (' + esc(res.archivo) + '):<br/><br/>' +
                              (lista || 'No hay registros activos por revertir.') + '</div>'
                    });
                    return;
                }
                Swal.fire({
                    icon: 'warning',
                    title: '¿Revertir lote #' + res.loteId + '?',
                    html: '<div style="font-size:12.5px;color:#334155;">Se eliminarán <strong>' + res.eliminables + ' registro(s)</strong> creados por <strong>' + esc(res.archivo) + '</strong>. Indica el motivo de la reversión:</div>',
                    input: 'text',
                    inputPlaceholder: 'Ej. Archivo cargado con porcentajes incorrectos',
                    showCancelButton: true,
                    confirmButtonColor: '#DC2626',
                    confirmButtonText: 'Sí, revertir lote',
                    cancelButtonText: 'Cancelar',
                    preConfirm: function (val) {
                        var v = (val || '').trim();
                        if (v.length < 5) { Swal.showValidationMessage('Ingresa un motivo de al menos 5 caracteres.'); return false; }
                        return v;
                    }
                }).then(function (ans) {
                    if (!ans.isConfirmed) return;
                    fetch(HANDLER + '?op=revertir_lote', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json' },
                        credentials: 'same-origin',
                        body: JSON.stringify({ loteId: res.loteId, motivo: ans.value, confirmado: true })
                    })
                        .then(function (r2) { return r2.json(); })
                        .then(function (res2) {
                            if (!res2 || !res2.success) {
                                Swal.fire('No se pudo revertir', (res2 && res2.error) || 'Error al revertir.', 'error');
                                return;
                            }
                            cargarHistorial();
                            Swal.fire('Lote revertido', res2.mensaje, 'success').then(function () {
                                if (typeof STATE.opts.onSuccess === 'function') STATE.opts.onSuccess(res2);
                            });
                        })
                        .catch(function () { Swal.fire('Error', 'Error de conexión al revertir.', 'error'); });
                });
            })
            .catch(function () { Swal.fire('Error', 'No se pudo verificar el lote.', 'error'); });
    }

    function cerrar() {
        var bg = document.getElementById(MODAL_ID);
        if (bg) bg.classList.remove('open');
    }

    function parseJsonSafe(r) {
        return r.text().then(function (txt) {
            try { return JSON.parse(txt); }
            catch (e) {
                var m = txt.match(/<title[^>]*>([^<]+)<\/title>/i);
                var info = m ? m[1].trim() : txt.replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim().slice(0, 180);
                throw new Error('HTTP ' + r.status + ': ' + (info || 'Respuesta no JSON del servidor'));
            }
        });
    }

    function previsualizar() {
        var inp = document.getElementById('limFile');
        var file = (inp.files && inp.files.length) ? inp.files[0] : STATE.droppedFile;
        if (!file) {
            Swal.fire('Archivo requerido', 'Selecciona o arrastra un archivo para analizar.', 'warning');
            return;
        }
        var fd = new FormData();
        fd.append('op', 'previsualizar');
        fd.append('modulo', STATE.opts.modulo || 'SOCIEDADES');
        fd.append('archivo', file);

        var btn = document.getElementById('limBtnPreview');
        btn.disabled = true;
        btn.textContent = 'Extrayendo...';

        fetch(HANDLER, { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(parseJsonSafe)
            .then(function (res) {
                btn.disabled = false;
                btn.textContent = 'Analizar y previsualizar';
                if (!res || !res.success) {
                    Swal.fire('Error', (res && res.error) || 'No se pudo procesar el archivo.', 'error');
                    return;
                }
                STATE.data = res;
                aplicarConfigGuardadaSiAplica();
                renderPreview();
            })
            .catch(function (err) {
                btn.disabled = false;
                btn.textContent = 'Analizar y previsualizar';
                Swal.fire('Error', err.message || 'Error de conexión.', 'error');
            });
    }

    function aplicarConfigGuardadaSiAplica() {
        var d = STATE.data;
        if (!d || !d.encabezadosDetectados || !d.encabezadosDetectados.length) return;
        try {
            var raw = localStorage.getItem('legal_import_cfg_' + d.modulo);
            if (!raw) return;
            var cfg = JSON.parse(raw);
            var map = {};
            Object.keys(cfg || {}).forEach(function (k) {
                var idx = d.encabezadosDetectados.indexOf(cfg[k]);
                if (idx >= 0) map[k] = idx;
            });
            if (Object.keys(map).length > 0) d._cfgSugerida = map;
        } catch (e) { }
    }

    var TAB_ACTIVA = 'SOC';

    function renderMapeoManual() {
        var box = document.getElementById('limMapBox');
        if (box) box.style.display = 'none';
    }

    function leerMapeoUI() {
        var map = {};
        document.querySelectorAll('#limMapBox .lim-map-sel').forEach(function (sel) {
            var v = parseInt(sel.value, 10);
            if (!isNaN(v) && v >= 0) map[sel.getAttribute('data-key')] = v;
        });
        return map;
    }

    function enviarRemapeo(map) {
        var d = STATE.data;
        if (!d) return;
        fetch(HANDLER + '?op=remapear', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'same-origin',
            body: JSON.stringify({ batchId: d.batchId, token: d.token, mapeo: map })
        })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.success) { Swal.fire('Error', (res && res.error) || 'No se pudo remapear.', 'error'); return; }
                STATE.data = res;
                renderPreview();
            });
    }

    function renderPreview() {
        var d = STATE.data;
        var sum = d.resumen || {};
        var sumEl = document.getElementById('limSummary');
        sumEl.style.display = 'block';

        var esCorp = (d.sociedades && d.sociedades.length) || (d.accionistas && d.accionistas.length) || (d.locales && d.locales.length);
        var esGen = d.registrosGenericos && d.registrosGenericos.length;

        if (esCorp) {
            sumEl.innerHTML = '<strong>Resumen del archivo (' + esc(nombreModulo(d.modulo)) + '):</strong> ' +
                '<strong>' + (sum.sociedades || 0) + '</strong> sociedades · ' +
                '<strong>' + (sum.accionistas || 0) + '</strong> accionistas · ' +
                '<strong>' + (sum.locales || 0) + '</strong> locales/vencimientos · ' +
                'Repetidos: <strong>' + (sum.duplicados || 0) + '</strong> · Con observaciones: <strong>' + (sum.conErrores || 0) + '</strong>.';
        } else {
            sumEl.innerHTML = '<strong>Resumen del archivo (' + esc(nombreModulo(d.modulo)) + '):</strong> ' +
                '<strong>' + (sum.genericos || 0) + '</strong> registro(s) detectados · ' +
                'Repetidos: <strong>' + (sum.duplicados || 0) + '</strong> · Con observaciones: <strong>' + (sum.conErrores || 0) + '</strong>.';
        }

        renderMapeoManual();

        var hasAny = esCorp || esGen;
        document.getElementById('limPreviewWrap').style.display = hasAny ? 'block' : 'none';
        document.getElementById('limFreeWrap').style.display = (!hasAny && d.textoLibre) ? 'flex' : 'none';
        if (d.textoLibre) document.getElementById('limFreeText').textContent = d.textoLibre;
        document.getElementById('limBtnApprove').disabled = !hasAny;
        if (!hasAny) return;

        var tabsEl = document.getElementById('limTabs');
        var tblWrap = document.getElementById('limTblWrap');

        if (esCorp) {
            tabsEl.style.display = 'flex';
            tabsEl.innerHTML =
                '<button type="button" class="lim-tab' + (TAB_ACTIVA === 'SOC' ? ' active' : '') + '" data-t="SOC">Sociedades (' + d.sociedades.length + ')</button>' +
                '<button type="button" class="lim-tab' + (TAB_ACTIVA === 'ACC' ? ' active' : '') + '" data-t="ACC">Accionistas (' + d.accionistas.length + ')</button>' +
                '<button type="button" class="lim-tab' + (TAB_ACTIVA === 'LOC' ? ' active' : '') + '" data-t="LOC">Locales y Vencimientos (' + d.locales.length + ')</button>';
            tabsEl.querySelectorAll('.lim-tab').forEach(function (b) {
                b.onclick = function () { TAB_ACTIVA = b.getAttribute('data-t'); renderPreview(); };
            });

            if (TAB_ACTIVA === 'SOC') {
                tblWrap.innerHTML = '<table class="lim-tbl"><thead><tr><th>Incluir</th><th>País</th><th>Denominación Social</th><th>RUC / NIT / CUIT</th><th>Gerente / Rep.</th><th>Estado</th></tr></thead><tbody>' +
                    d.sociedades.map(function (s, i) {
                        var hasErr = s.Errores && s.Errores.length > 0;
                        var pillCls = hasErr ? 'lim-pill-err' : (s.Duplicado ? 'lim-pill-warn' : 'lim-pill-ok');
                        return '<tr>' +
                            '<td><input type="checkbox" ' + (s.Incluir && !hasErr ? 'checked' : '') + (hasErr ? ' disabled' : '') + ' data-arr="sociedades" data-idx="' + i + '" /></td>' +
                            '<td><input class="lim-inp" value="' + esc(s.Pais) + '" data-arr="sociedades" data-idx="' + i + '" data-k="Pais" /></td>' +
                            '<td><input class="lim-inp" value="' + esc(s.RazonSocial) + '" data-arr="sociedades" data-idx="' + i + '" data-k="RazonSocial" /></td>' +
                            '<td><input class="lim-inp" value="' + esc(s.Ruc) + '" data-arr="sociedades" data-idx="' + i + '" data-k="Ruc" /></td>' +
                            '<td><input class="lim-inp" value="' + esc(s.RepresentanteLegal) + '" data-arr="sociedades" data-idx="' + i + '" data-k="RepresentanteLegal" /></td>' +
                            '<td><span class="lim-pill ' + pillCls + '">' + esc(hasErr ? s.Errores.join('; ') : s.Estado) + '</span></td>' +
                        '</tr>';
                    }).join('') + '</tbody></table>';
            } else if (TAB_ACTIVA === 'ACC') {
                tblWrap.innerHTML = '<table class="lim-tbl"><thead><tr><th>Incluir</th><th>País</th><th>Accionista</th><th>Pasaporte / ID</th><th>%</th><th>Capital</th><th>Fecha Adq.</th><th>Estado</th></tr></thead><tbody>' +
                    d.accionistas.map(function (a, i) {
                        var hasErr = a.Errores && a.Errores.length > 0;
                        var pillCls = hasErr ? 'lim-pill-err' : (a.Duplicado ? 'lim-pill-warn' : 'lim-pill-ok');
                        return '<tr>' +
                            '<td><input type="checkbox" ' + (a.Incluir && !hasErr ? 'checked' : '') + (hasErr ? ' disabled' : '') + ' data-arr="accionistas" data-idx="' + i + '" /></td>' +
                            '<td><input class="lim-inp" style="min-width:85px" value="' + esc(a.Pais) + '" data-arr="accionistas" data-idx="' + i + '" data-k="Pais" /></td>' +
                            '<td><input class="lim-inp" value="' + esc(a.Nombre) + '" data-arr="accionistas" data-idx="' + i + '" data-k="Nombre" /></td>' +
                            '<td><input class="lim-inp" style="min-width:90px" value="' + esc(a.Pasaporte) + '" data-arr="accionistas" data-idx="' + i + '" data-k="Pasaporte" /></td>' +
                            '<td><input class="lim-inp" style="min-width:65px" value="' + esc(a.Porcentaje) + '" data-arr="accionistas" data-idx="' + i + '" data-k="Porcentaje" /></td>' +
                            '<td><input class="lim-inp" style="min-width:85px" value="' + esc(a.CapitalMonto) + '" data-arr="accionistas" data-idx="' + i + '" data-k="CapitalMonto" /></td>' +
                            '<td><input class="lim-inp" style="min-width:95px" value="' + esc(a.FechaAdquisicion) + '" data-arr="accionistas" data-idx="' + i + '" data-k="FechaAdquisicion" /></td>' +
                            '<td><span class="lim-pill ' + pillCls + '">' + esc(hasErr ? a.Errores.join('; ') : a.Estado) + '</span></td>' +
                        '</tr>';
                    }).join('') + '</tbody></table>';
            } else {
                tblWrap.innerHTML = '<table class="lim-tbl"><thead><tr><th>Incluir</th><th>País</th><th>Arrendador</th><th>Tipo de local</th><th>Vencimiento</th><th>Valor</th><th>Moneda</th><th>Estado</th></tr></thead><tbody>' +
                    d.locales.map(function (l, i) {
                        var hasErr = l.Errores && l.Errores.length > 0;
                        var pillCls = hasErr ? 'lim-pill-err' : (l.Duplicado ? 'lim-pill-warn' : 'lim-pill-ok');
                        return '<tr>' +
                            '<td><input type="checkbox" ' + (l.Incluir && !hasErr ? 'checked' : '') + (hasErr ? ' disabled' : '') + ' data-arr="locales" data-idx="' + i + '" /></td>' +
                            '<td><input class="lim-inp" style="min-width:85px" value="' + esc(l.Pais) + '" data-arr="locales" data-idx="' + i + '" data-k="Pais" /></td>' +
                            '<td><input class="lim-inp" value="' + esc(l.Arrendador) + '" data-arr="locales" data-idx="' + i + '" data-k="Arrendador" /></td>' +
                            '<td><input class="lim-inp" value="' + esc(l.TipoLocal) + '" data-arr="locales" data-idx="' + i + '" data-k="TipoLocal" /></td>' +
                            '<td><input class="lim-inp" style="min-width:95px" value="' + esc(l.FechaVencimientoIso) + '" placeholder="YYYY-MM-DD" data-arr="locales" data-idx="' + i + '" data-k="FechaVencimientoIso" /></td>' +
                            '<td><input class="lim-inp" style="min-width:70px" value="' + esc(l.ValorMensual) + '" data-arr="locales" data-idx="' + i + '" data-k="ValorMensual" /></td>' +
                            '<td><input class="lim-inp" style="min-width:70px" value="' + esc(l.Moneda) + '" data-arr="locales" data-idx="' + i + '" data-k="Moneda" /></td>' +
                            '<td><span class="lim-pill ' + pillCls + '">' + esc(hasErr ? l.Errores.join('; ') : l.Estado) + '</span></td>' +
                        '</tr>';
                    }).join('') + '</tbody></table>';
            }
        } else {
            tabsEl.style.display = 'none';
            var cols = d.camposModulo || [];
            tblWrap.innerHTML = '<table class="lim-tbl"><thead><tr><th>Incluir</th>' +
                cols.map(function (c) { return '<th>' + esc(c.Label) + '</th>'; }).join('') +
                '<th>Estado</th></tr></thead><tbody>' +
                d.registrosGenericos.map(function (reg, i) {
                    var hasErr = reg.Errores && reg.Errores.length > 0;
                    var pillCls = hasErr ? 'lim-pill-err' : (reg.Duplicado ? 'lim-pill-warn' : 'lim-pill-ok');
                    return '<tr>' +
                        '<td><input type="checkbox" ' + (reg.Incluir && !hasErr ? 'checked' : '') + (hasErr ? ' disabled' : '') + ' data-gen-idx="' + i + '" /></td>' +
                        cols.map(function (c) {
                            return '<td><input class="lim-inp" value="' + esc((reg.Campos && reg.Campos[c.Key]) || '') + '" data-gen-idx="' + i + '" data-gen-k="' + esc(c.Key) + '" /></td>';
                        }).join('') +
                        '<td><span class="lim-pill ' + pillCls + '">' + esc(hasErr ? reg.Errores.join('; ') : reg.Estado) + '</span></td>' +
                    '</tr>';
                }).join('') + '</tbody></table>';
        }

        tblWrap.querySelectorAll('input[data-arr][type="checkbox"]').forEach(function (chk) {
            chk.onchange = function () {
                STATE.data[chk.getAttribute('data-arr')][parseInt(chk.getAttribute('data-idx'), 10)].Incluir = chk.checked;
            };
        });
        tblWrap.querySelectorAll('input[data-arr].lim-inp').forEach(function (inp) {
            inp.onchange = function () {
                STATE.data[inp.getAttribute('data-arr')][parseInt(inp.getAttribute('data-idx'), 10)][inp.getAttribute('data-k')] = inp.value;
            };
        });
        tblWrap.querySelectorAll('input[data-gen-idx][type="checkbox"]').forEach(function (chk) {
            chk.onchange = function () {
                STATE.data.registrosGenericos[parseInt(chk.getAttribute('data-gen-idx'), 10)].Incluir = chk.checked;
            };
        });
        tblWrap.querySelectorAll('input[data-gen-k]').forEach(function (inp) {
            inp.onchange = function () {
                STATE.data.registrosGenericos[parseInt(inp.getAttribute('data-gen-idx'), 10)].Campos[inp.getAttribute('data-gen-k')] = inp.value;
            };
        });
    }

    function asistirThemis() {
        var d = STATE.data;
        if (!d) return;
        var fd = new FormData();
        fd.append('op', 'asistir_themis');
        fd.append('batchId', d.batchId);
        fd.append('token', d.token);
        fetch(HANDLER, { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(parseJsonSafe)
            .then(function (res) {
                if (!res || !res.success) { Swal.fire('Atención', (res && res.error) || 'No disponible.', 'warning'); return; }
                Swal.fire({ title: 'Asistencia de Themis', text: res.asistencia, icon: 'info', width: 680 });
            });
    }

    function confirmar() {
        var d = STATE.data;
        if (!d) return;
        Swal.fire({
            title: '¿Confirmar importación?',
            text: 'Se guardarán únicamente los registros válidos seleccionados en ' + d.modulo + '.',
            icon: 'question',
            showCancelButton: true,
            confirmButtonText: 'Sí, aprobar y guardar',
            cancelButtonText: 'Cancelar'
        }).then(function (ans) {
            if (!ans.isConfirmed) return;
            var btn = document.getElementById('limBtnApprove');
            btn.disabled = true;
            var payload = {
                batchId: d.batchId,
                token: d.token,
                sociedades: (d.sociedades || []).map(function (s) {
                    return { incluir: s.Incluir, pais: s.Pais, razonSocial: s.RazonSocial, ruc: s.Ruc, tipoSocietario: s.TipoSocietario, representanteLegal: s.RepresentanteLegal, gerenteGeneral: s.GerenteGeneral, presidente: s.Presidente, apoderado: s.Apoderado };
                }),
                accionistas: (d.accionistas || []).map(function (a) {
                    return { incluir: a.Incluir, pais: a.Pais, nombre: a.Nombre, pasaporte: a.Pasaporte, porcentaje: a.Porcentaje, capitalMonto: a.CapitalMonto, fechaAdquisicion: a.FechaAdquisicion };
                }),
                locales: (d.locales || []).map(function (l) {
                    return { incluir: l.Incluir, pais: l.Pais, ubicacion: l.Ubicacion, tipoLocal: l.TipoLocal, arrendador: l.Arrendador, vigenciaTexto: l.VigenciaTexto, fechaVencimientoIso: l.FechaVencimientoIso, valorMensual: l.ValorMensual, garantia: l.Garantia, moneda: l.Moneda };
                }),
                registros: (d.registrosGenericos || []).map(function (g) {
                    return { incluir: g.Incluir, campos: g.Campos };
                })
            };
            fetch(HANDLER + '?op=confirmar', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify(payload)
            })
                .then(parseJsonSafe)
                .then(function (res) {
                    if (!res || !res.success) {
                        btn.disabled = false;
                        Swal.fire('No permitido', (res && res.error) || 'No se pudo completar la importación.', 'error');
                        return;
                    }
                    cerrar();
                    Swal.fire('Importación completada', res.mensaje, 'success').then(function () {
                        if (typeof STATE.opts.onSuccess === 'function') STATE.opts.onSuccess(res);
                    });
                })
                .catch(function (err) {
                    btn.disabled = false;
                    Swal.fire('Error', err.message || 'Error de conexión.', 'error');
                });
        });
    }

    w.LegalImport = {
        abrir: function (opts) {
            STATE.opts = opts || {};
            STATE.data = null;
            STATE.droppedFile = null;
            TAB_ACTIVA = 'SOC';
            var bg = ensureModal();
            toggleHistorial(true);
            document.getElementById('limTitle').textContent = 'Importar en ' + nombreModulo(STATE.opts.modulo);
            document.getElementById('limFile').value = '';
            var pk = document.getElementById('limFilePicked');
            if (pk) { pk.textContent = ''; pk.style.display = 'none'; }
            document.getElementById('limSummary').style.display = 'none';
            document.getElementById('limMapBox').style.display = 'none';
            document.getElementById('limPreviewWrap').style.display = 'none';
            document.getElementById('limFreeWrap').style.display = 'none';
            document.getElementById('limBtnApprove').disabled = true;
            bg.classList.add('open');
        }
    };
})(window);
