/* Autocomplete unificado de NOMBRE DEL REFERIDO (Cliente / Asesor / Persona externa)
   - Portal en document.body (position: fixed, z-index: 25000): inmune a overflow:hidden !important
   - Event delegation en document: funciona siempre tras postbacks parciales de UpdatePanel
   - Al hacer clic/focus (vacio): carga lista inicial de clientes activos reales
   - Al escribir 2+ caracteres: filtra dinamicamente en Clientes, Asesores y Externos
   - Sin coincidencias: muestra "+ Registrar como nuevo referido externo" (POST a GTReferidoExterno)
*/
(function () {
    var portal = null;
    var activeInput = null;
    var items = [];
    var activeIdx = -1;
    var timer = null;
    var lastReqId = 0;

    function injectStyles() {
        if (document.getElementById('ref-ac-styles')) return;
        var st = document.createElement('style');
        st.id = 'ref-ac-styles';
        st.type = 'text/css';
        st.textContent =
            '.ref-card-modern{background:linear-gradient(180deg,#ffffff 0%,#f8fbff 100%);border:1px solid #cbdced;border-left:4px solid #0369a1;border-radius:12px;padding:16px 18px;box-shadow:0 4px 14px rgba(15,23,42,.05);}' +
            '.ref-card-kicker{display:flex;align-items:center;gap:8px;font-size:11px;font-weight:800;letter-spacing:.06em;text-transform:uppercase;color:#0369a1;margin-bottom:12px;}' +
            '.ref-search-wrap{position:relative;display:flex;align-items:center;}' +
            '.ref-search-icon{position:absolute;left:11px;top:50%;transform:translateY(-50%);color:#64748b;font-size:13px;pointer-events:none;z-index:2;}' +
            '.ref-search-input{padding-left:34px !important;padding-right:54px !important;}' +
            '.ref-search-clear{position:absolute;right:28px;top:50%;transform:translateY(-50%);background:transparent;border:0;color:#64748b;font-size:17px;line-height:1;cursor:pointer;padding:2px 5px;display:none;z-index:2;}' +
            '.ref-search-clear:hover{color:#0f172a;}' +
            '.ref-search-chev{position:absolute;right:10px;top:50%;transform:translateY(-50%);color:#64748b;font-size:11px;pointer-events:none;z-index:2;}' +
            '.ref-sel-pill{display:inline-flex;align-items:center;gap:6px;margin-top:6px;padding:3px 9px;border-radius:999px;font-size:11.5px;font-weight:700;background:#e0f2fe;color:#075985;}' +
            '.ref-sel-pill.t-CLIENTE{background:#dcfce7;color:#166534;}' +
            '.ref-sel-pill.t-ASESOR{background:#e0f2fe;color:#075985;}' +
            '.ref-sel-pill.t-EXTERNO{background:#fef3c7;color:#92400e;}' +
            '.ref-sel-pill.t-NUEVO_EXTERNO{background:#f1f5f9;color:#334155;}' +
            '#refAcPortal{position:fixed;display:none;background:#ffffff;border:1px solid #cbd5e1;border-radius:10px;box-shadow:0 16px 38px rgba(15,23,42,.18);max-height:310px;overflow-y:auto;z-index:25000;font-family:"Segoe UI",system-ui,-apple-system,sans-serif;}' +
            '.ref-ac-head{padding:7px 12px;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:.05em;color:#64748b;background:#f8fafc;border-bottom:1px solid #e2e8f0;}' +
            '.ref-ac-item{padding:9px 12px;cursor:pointer;border-bottom:1px solid #f1f5f9;display:flex;align-items:center;justify-content:space-between;gap:10px;transition:background .12s;}' +
            '.ref-ac-item:hover,.ref-ac-item.active{background:#eff6ff;}' +
            '.ref-ac-left{display:flex;align-items:center;gap:10px;min-width:0;}' +
            '.ref-ac-avatar{width:30px;height:30px;border-radius:50%;display:inline-flex;align-items:center;justify-content:center;font-size:12px;font-weight:800;flex-shrink:0;}' +
            '.ref-av-CLIENTE{background:#dcfce7;color:#166534;}' +
            '.ref-av-ASESOR{background:#dbeafe;color:#1d4ed8;}' +
            '.ref-av-EXTERNO{background:#fef3c7;color:#92400e;}' +
            '.ref-ac-meta{min-width:0;}' +
            '.ref-ac-name{font-size:13px;font-weight:600;color:#0f172a;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;}' +
            '.ref-ac-id{font-size:11.5px;color:#64748b;}' +
            '.ref-ac-badge{font-size:10.5px;font-weight:700;padding:3px 8px;border-radius:999px;white-space:nowrap;flex-shrink:0;}' +
            '.ref-ac-CLIENTE{background:#dcfce7;color:#166534;}' +
            '.ref-ac-ASESOR{background:#e0f2fe;color:#075985;}' +
            '.ref-ac-EXTERNO{background:#fef3c7;color:#92400e;}' +
            '.ref-ac-empty{padding:14px 12px;font-size:12.5px;color:#64748b;text-align:center;}' +
            '.ref-ac-new{padding:10px 12px;background:#f0f9ff;color:#0369a1;font-size:13px;font-weight:700;cursor:pointer;display:flex;align-items:center;gap:8px;border-top:1px solid #bae6fd;}' +
            '.ref-ac-new:hover,.ref-ac-new.active{background:#e0f2fe;}' +
            '.ref-ext-box{margin-top:12px;padding:14px;border-radius:10px;background:#fffbeb;border:1px solid #fcd34d;}' +
            '.ref-ext-btn{display:inline-flex;align-items:center;gap:6px;background:#0369a1;color:#fff;border:0;border-radius:8px;padding:8px 14px;font-size:12.5px;font-weight:700;cursor:pointer;}' +
            '.ref-ext-btn:hover{background:#075985;}' +
            '.ref-ext-cancel{display:inline-flex;align-items:center;gap:6px;background:#fff;color:#334155;border:1px solid #cbd5e1;border-radius:8px;padding:8px 12px;font-size:12.5px;font-weight:600;cursor:pointer;}';
        document.head.appendChild(st);
    }

    function getPortal() {
        if (!portal || !document.body.contains(portal)) {
            portal = document.createElement('div');
            portal.id = 'refAcPortal';
            document.body.appendChild(portal);
        }
        return portal;
    }

    function getCtx() {
        var container = document.getElementById('pnlRefUniData');
        var input = document.getElementById('txtRefBuscarUni');
        if (!container || !input) return null;
        return {
            container: container,
            input: input,
            btnClear: document.getElementById('btnRefLimpiarUni'),
            badge: document.getElementById('lblRefTipoBadgeUni'),
            divNuevo: document.getElementById('divRefNuevoExterno'),
            hfTipo: document.getElementById(container.getAttribute('data-hf-tipo') || ''),
            hfId: document.getElementById(container.getAttribute('data-hf-id') || ''),
            hfNom: document.getElementById(container.getAttribute('data-hf-nombre') || ''),
            lblCli: document.getElementById(container.getAttribute('data-lbl-cliente') || ''),
            txtExtNom: document.getElementById(container.getAttribute('data-txt-ext-nombre') || ''),
            txtExtId: document.getElementById(container.getAttribute('data-txt-ext-id') || ''),
            txtExtTel: document.getElementById(container.getAttribute('data-txt-ext-tel') || ''),
            txtExtCor: document.getElementById(container.getAttribute('data-txt-ext-correo') || ''),
            txtExtObs: document.getElementById(container.getAttribute('data-txt-ext-obs') || ''),
            buscarUrl: container.getAttribute('data-buscar-url') || '/GestionTributaria/BuscarReferidos.ashx'
        };
    }

    function positionPortal(input) {
        var p = getPortal();
        var r = input.getBoundingClientRect();
        p.style.left = Math.max(8, r.left) + 'px';
        p.style.top = (r.bottom + 4) + 'px';
        p.style.width = Math.max(280, r.width) + 'px';
    }

    function hidePortal() {
        if (portal) portal.style.display = 'none';
        activeIdx = -1;
    }

    function setBadge(ctx, tipo, texto) {
        if (!ctx.badge) return;
        if (!texto) {
            ctx.badge.style.display = 'none';
            ctx.badge.innerText = '';
            return;
        }
        ctx.badge.className = 'ref-sel-pill t-' + (tipo || '');
        ctx.badge.innerText = texto;
        ctx.badge.style.display = 'inline-flex';
    }

    function syncUiFromHidden() {
        var ctx = getCtx();
        if (!ctx || !ctx.hfTipo || !ctx.hfId || !ctx.hfNom) return;
        var t = (ctx.hfTipo.value || '').toUpperCase();
        var idVal = parseInt(ctx.hfId.value || '0', 10) || 0;
        var n = ctx.hfNom.value || '';
        if (t === 'NUEVO_EXTERNO') {
            if (ctx.divNuevo) ctx.divNuevo.style.display = 'block';
            setBadge(ctx, t, 'Nuevo referido externo (pendiente de confirmar)');
            if (ctx.btnClear) ctx.btnClear.style.display = 'inline-block';
        } else if (t && idVal > 0) {
            if (ctx.divNuevo) ctx.divNuevo.style.display = 'none';
            var lbl = t === 'CLIENTE' ? 'Cliente registrado' : (t === 'ASESOR' ? 'Asesor registrado' : 'Persona externa');
            setBadge(ctx, t, lbl + ' · ID #' + idVal);
            ctx.input.value = n;
            if (ctx.btnClear) ctx.btnClear.style.display = 'inline-block';
        } else {
            if (ctx.divNuevo) ctx.divNuevo.style.display = 'none';
            setBadge(ctx, '', '');
            if (ctx.btnClear) ctx.btnClear.style.display = ctx.input.value ? 'inline-block' : 'none';
        }
    }

    function clearSelection(clearText) {
        var ctx = getCtx();
        if (!ctx) return;
        if (ctx.hfTipo) ctx.hfTipo.value = '';
        if (ctx.hfId) ctx.hfId.value = '';
        if (ctx.hfNom) ctx.hfNom.value = '';
        if (ctx.divNuevo) ctx.divNuevo.style.display = 'none';
        setBadge(ctx, '', '');
        if (clearText) {
            ctx.input.value = '';
            if (ctx.btnClear) ctx.btnClear.style.display = 'none';
            hidePortal();
        }
    }

    function selectItem(it) {
        var ctx = getCtx();
        if (!ctx) return;
        if (it.tipo === 'NUEVO_EXTERNO') {
            ctx.hfTipo.value = 'NUEVO_EXTERNO';
            ctx.hfId.value = '0';
            ctx.hfNom.value = '';
            if (ctx.divNuevo) ctx.divNuevo.style.display = 'block';
            setBadge(ctx, 'NUEVO_EXTERNO', 'Complete los datos del referido externo');
            if (ctx.txtExtNom && !ctx.txtExtNom.value && ctx.input.value.trim()) {
                ctx.txtExtNom.value = ctx.input.value.trim().toUpperCase();
            }
            hidePortal();
            if (ctx.btnClear) ctx.btnClear.style.display = 'inline-block';
            if (ctx.txtExtNom) ctx.txtExtNom.focus();
            return;
        }
        var display = it.nombre + (it.identificacion ? ' (' + it.identificacion + ')' : '');
        ctx.hfTipo.value = it.tipo;
        ctx.hfId.value = String(it.id);
        ctx.hfNom.value = display;
        ctx.input.value = display;
        if (ctx.btnClear) ctx.btnClear.style.display = 'inline-block';
        if (ctx.divNuevo) ctx.divNuevo.style.display = 'none';
        setBadge(ctx, it.tipo, it.tipoLabel + ' · ID #' + it.id);
        hidePortal();
    }

    function renderResults(list, query) {
        var ctx = getCtx();
        if (!ctx) return;
        var p = getPortal();
        positionPortal(ctx.input);
        p.innerHTML = '';
        items = list.slice();
        activeIdx = -1;

        var head = document.createElement('div');
        head.className = 'ref-ac-head';
        head.innerText = query ? ('Resultados para "' + query + '" (' + list.length + ')') : 'Clientes registrados activos (escriba para filtrar)';
        p.appendChild(head);

        if (list.length === 0) {
            var empty = document.createElement('div');
            empty.className = 'ref-ac-empty';
            empty.innerText = 'No se encontraron clientes registrados con ese nombre o identificación.';
            p.appendChild(empty);
        } else {
            list.forEach(function (it, idx) {
                var row = document.createElement('div');
                row.className = 'ref-ac-item';
                row.setAttribute('data-idx', String(idx));

                var left = document.createElement('div');
                left.className = 'ref-ac-left';
                var av = document.createElement('span');
                av.className = 'ref-ac-avatar ref-av-' + it.tipo;
                av.innerText = (it.nombre || '?').charAt(0).toUpperCase();
                var meta = document.createElement('div');
                meta.className = 'ref-ac-meta';
                var nm = document.createElement('div');
                nm.className = 'ref-ac-name';
                nm.innerText = it.nombre;
                var idEl = document.createElement('div');
                idEl.className = 'ref-ac-id';
                idEl.innerText = it.identificacion ? ('ID: ' + it.identificacion) : 'Sin identificación';
                meta.appendChild(nm);
                meta.appendChild(idEl);
                left.appendChild(av);
                left.appendChild(meta);

                var badge = document.createElement('span');
                badge.className = 'ref-ac-badge ref-ac-' + it.tipo;
                badge.innerText = it.tipoLabel;

                row.appendChild(left);
                row.appendChild(badge);
                row.addEventListener('mousedown', function (ev) {
                    ev.preventDefault();
                    selectItem(it);
                });
                p.appendChild(row);
            });
        }

        var extItem = { tipo: 'NUEVO_EXTERNO', tipoLabel: 'Persona externa', id: 0, nombre: '+ Registrar como nuevo referido externo', identificacion: '' };
        items.push(extItem);
        var newRow = document.createElement('div');
        newRow.className = 'ref-ac-new';
        newRow.setAttribute('data-idx', String(items.length - 1));
        newRow.innerText = '+ Registrar como nuevo referido externo';
        newRow.addEventListener('mousedown', function (ev) {
            ev.preventDefault();
            selectItem(extItem);
        });
        p.appendChild(newRow);
        p.style.display = 'block';
    }

    function executeSearch(allowEmpty) {
        var ctx = getCtx();
        if (!ctx) return;
        var q = ctx.input.value.trim();
        if (ctx.btnClear) ctx.btnClear.style.display = q ? 'inline-block' : 'none';
        if (!allowEmpty && q.length < 2) {
            if (q.length === 0) {
                // seguir con carga inicial
            } else {
                var pMin = getPortal();
                positionPortal(ctx.input);
                pMin.innerHTML = '<div class="ref-ac-empty">Escriba al menos 2 caracteres para buscar...</div>';
                pMin.style.display = 'block';
                return;
            }
        }
        var p = getPortal();
        positionPortal(ctx.input);
        p.innerHTML = '<div class="ref-ac-empty">Buscando en CRM...</div>';
        p.style.display = 'block';

        var reqId = ++lastReqId;
        var excluir = (ctx.lblCli && ctx.lblCli.innerText) ? (parseInt(ctx.lblCli.innerText.trim(), 10) || 0) : 0;
        var sep = ctx.buscarUrl.indexOf('?') >= 0 ? '&' : '?';
        var url = ctx.buscarUrl + sep + 'q=' + encodeURIComponent(q) + '&excluir=' + excluir;

        var xhr = new XMLHttpRequest();
        xhr.open('GET', url, true);
        xhr.onreadystatechange = function () {
            if (xhr.readyState !== 4 || reqId !== lastReqId) return;
            if (xhr.status === 200) {
                try {
                    var data = JSON.parse(xhr.responseText);
                    renderResults(Array.isArray(data) ? data : [], q);
                } catch (e) {
                    p.innerHTML = '<div class="ref-ac-empty" style="color:#991b1b;">Error al leer resultados del servidor.</div>';
                }
            } else if (xhr.status === 401) {
                p.innerHTML = '<div class="ref-ac-empty" style="color:#991b1b;">Sesión expirada. Recargue la página.</div>';
            } else {
                p.innerHTML = '<div class="ref-ac-empty" style="color:#991b1b;">Error al consultar referidos (' + xhr.status + ').</div>';
            }
        };
        xhr.send();
    }

    function crearExternoAjax() {
        var ctx = getCtx();
        if (!ctx) return;
        var nombre = ctx.txtExtNom ? ctx.txtExtNom.value.trim() : '';
        if (nombre.length < 2) {
            if (window.Swal) Swal.fire({ icon: 'warning', title: 'Nombre requerido', text: 'Ingrese el nombre completo de la persona externa.' });
            if (ctx.txtExtNom) ctx.txtExtNom.focus();
            return;
        }
        var btn = document.getElementById('btnConfirmarExtUni');
        if (btn) { btn.disabled = true; btn.innerText = 'Guardando...'; }

        var body =
            'nombre=' + encodeURIComponent(nombre) +
            '&identificacion=' + encodeURIComponent(ctx.txtExtId ? ctx.txtExtId.value.trim() : '') +
            '&telefono=' + encodeURIComponent(ctx.txtExtTel ? ctx.txtExtTel.value.trim() : '') +
            '&correo=' + encodeURIComponent(ctx.txtExtCor ? ctx.txtExtCor.value.trim() : '') +
            '&observacion=' + encodeURIComponent(ctx.txtExtObs ? ctx.txtExtObs.value.trim() : '');

        var sep = ctx.buscarUrl.indexOf('?') >= 0 ? '&' : '?';
        var xhr = new XMLHttpRequest();
        xhr.open('POST', ctx.buscarUrl + sep + 'accion=crearexterno', true);
        xhr.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded; charset=UTF-8');
        xhr.onreadystatechange = function () {
            if (xhr.readyState !== 4) return;
            if (btn) { btn.disabled = false; btn.innerText = 'Confirmar y seleccionar'; }
            if (xhr.status === 200) {
                try {
                    var res = JSON.parse(xhr.responseText);
                    if (res.ok && res.id > 0) {
                        selectItem({ tipo: 'EXTERNO', tipoLabel: 'Persona externa', id: res.id, nombre: res.nombre, identificacion: res.identificacion || '' });
                        if (window.Swal) Swal.fire({ icon: 'success', title: 'Referido externo listo', text: res.mensaje, timer: 2000, showConfirmButton: false });
                    } else {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Validación', text: res.mensaje || 'No se pudo registrar.' });
                    }
                } catch (e) {
                    if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: 'Respuesta inválida del servidor.' });
                }
            } else {
                if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: 'No se pudo registrar el referido externo (' + xhr.status + ').' });
            }
        };
        xhr.send(body);
    }

    // Event delegation global (funciona siempre tras cualquier postback parcial)
    document.addEventListener('focusin', function (ev) {
        if (ev.target && ev.target.id === 'txtRefBuscarUni') {
            activeInput = ev.target;
            var ctx = getCtx();
            var yaTiene = ctx && ctx.hfId && parseInt(ctx.hfId.value || '0', 10) > 0;
            if (!yaTiene) executeSearch(true);
        }
    });

    document.addEventListener('click', function (ev) {
        if (!ev.target) return;
        if (ev.target.id === 'txtRefBuscarUni') {
            activeInput = ev.target;
            if (!portal || portal.style.display === 'none') executeSearch(true);
            return;
        }
        if (ev.target.id === 'btnRefLimpiarUni') {
            clearSelection(true);
            var inp = document.getElementById('txtRefBuscarUni');
            if (inp) inp.focus();
            return;
        }
        if (ev.target.id === 'btnConfirmarExtUni') {
            crearExternoAjax();
            return;
        }
        if (ev.target.id === 'btnCancelarExtUni') {
            clearSelection(true);
            return;
        }
        if (portal && !portal.contains(ev.target)) {
            hidePortal();
        }
    });

    document.addEventListener('input', function (ev) {
        if (!ev.target || ev.target.id !== 'txtRefBuscarUni') return;
        activeInput = ev.target;
        var ctx = getCtx();
        if (ctx && ctx.hfTipo && ctx.hfTipo.value && ctx.hfTipo.value !== 'NUEVO_EXTERNO' && ev.target.value !== ctx.hfNom.value) {
            clearSelection(false);
        }
        clearTimeout(timer);
        timer = setTimeout(function () { executeSearch(false); }, 140);
    });

    document.addEventListener('keydown', function (ev) {
        if (!ev.target || ev.target.id !== 'txtRefBuscarUni') return;
        if (!portal || portal.style.display === 'none') return;
        var rows = portal.querySelectorAll('[data-idx]');
        if (!rows.length) return;
        if (ev.key === 'ArrowDown') { ev.preventDefault(); activeIdx = (activeIdx + 1) % rows.length; }
        else if (ev.key === 'ArrowUp') { ev.preventDefault(); activeIdx = (activeIdx - 1 + rows.length) % rows.length; }
        else if (ev.key === 'Enter' && activeIdx >= 0) { ev.preventDefault(); selectItem(items[activeIdx]); return; }
        else if (ev.key === 'Escape') { hidePortal(); return; }
        else return;
        for (var i = 0; i < rows.length; i++) {
            if (i === activeIdx) rows[i].classList.add('active');
            else rows[i].classList.remove('active');
        }
    });

    window.addEventListener('scroll', function () {
        if (portal && portal.style.display === 'block' && activeInput) positionPortal(activeInput);
    }, true);
    window.addEventListener('resize', function () {
        if (portal && portal.style.display === 'block' && activeInput) positionPortal(activeInput);
    });

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', syncUiFromHidden);
    else syncUiFromHidden();
    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(syncUiFromHidden);
    }
    window.initReferidoAutocomplete = syncUiFromHidden;
})();
