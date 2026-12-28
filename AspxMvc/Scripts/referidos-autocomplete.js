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
            '.ref-card-modern{background:linear-gradient(180deg,#ffffff 0%,#f8fbff 100%) !important;border:1px solid #cbdced !important;border-left:4px solid #0369a1 !important;border-radius:12px !important;padding:16px 18px !important;box-shadow:0 4px 14px rgba(15,23,42,.05) !important;}' +
            '.ref-card-kicker{display:flex !important;align-items:center !important;gap:8px !important;font-size:11px !important;font-weight:800 !important;letter-spacing:.06em !important;text-transform:uppercase !important;color:#0369a1 !important;margin-bottom:12px !important;}' +
            '.ref-search-wrap{position:relative !important;display:flex !important;align-items:center !important;width:100% !important;}' +
            '.ref-search-icon{position:absolute !important;left:12px !important;top:50% !important;transform:translateY(-50%) !important;color:#64748b !important;font-size:13px !important;pointer-events:none !important;z-index:3 !important;}' +
            '.ref-search-input{width:100% !important;padding-left:34px !important;padding-right:38px !important;box-sizing:border-box !important;}' +
            'button.ref-search-clear,.ref-search-clear{position:absolute !important;right:8px !important;top:50% !important;transform:translateY(-50%) !important;width:24px !important;min-width:24px !important;max-width:24px !important;height:24px !important;min-height:0 !important;max-height:24px !important;padding:0 !important;margin:0 !important;border:0 !important;border-style:none !important;outline:none !important;border-radius:50% !important;background:transparent !important;background-color:transparent !important;background-image:none !important;box-shadow:none !important;color:#64748b !important;font-size:16px !important;font-weight:600 !important;line-height:1 !important;text-align:center !important;cursor:pointer !important;display:none;align-items:center !important;justify-content:center !important;z-index:4 !important;appearance:none !important;-webkit-appearance:none !important;}' +
            'button.ref-search-clear:hover,.ref-search-clear:hover{color:#0f172a !important;background:#e2e8f0 !important;background-color:#e2e8f0 !important;border:0 !important;box-shadow:none !important;}' +
            '.ref-search-chev{position:absolute !important;right:11px !important;top:50% !important;transform:translateY(-50%) !important;color:#64748b !important;font-size:11px !important;pointer-events:none !important;z-index:3 !important;display:none !important;}' +
            '.ref-sel-pill{display:inline-flex !important;align-items:center !important;gap:6px !important;margin-top:6px !important;padding:3px 10px !important;border-radius:999px !important;font-size:11.5px !important;font-weight:700 !important;background:#e0f2fe !important;color:#075985 !important;}' +
            '.ref-sel-pill.t-CLIENTE{background:#dcfce7 !important;color:#166534 !important;}' +
            '.ref-sel-pill.t-ASESOR{background:#e0f2fe !important;color:#075985 !important;}' +
            '.ref-sel-pill.t-EXTERNO{background:#fef3c7 !important;color:#92400e !important;}' +
            '.ref-sel-pill.t-NUEVO_EXTERNO{background:#f1f5f9 !important;color:#334155 !important;}' +
            '#refAcPortal{position:fixed !important;display:none;background:#ffffff !important;border:1px solid #cbd5e1 !important;border-radius:10px !important;box-shadow:0 16px 38px rgba(15,23,42,.18) !important;max-height:310px !important;overflow-y:auto !important;z-index:25000 !important;font-family:"Segoe UI",system-ui,-apple-system,sans-serif !important;box-sizing:border-box !important;}' +
            '.ref-ac-head{padding:7px 12px !important;font-size:11px !important;font-weight:700 !important;text-transform:uppercase !important;letter-spacing:.05em !important;color:#64748b !important;background:#f8fafc !important;border-bottom:1px solid #e2e8f0 !important;}' +
            '.ref-ac-item{padding:9px 12px !important;cursor:pointer !important;border-bottom:1px solid #f1f5f9 !important;display:flex !important;align-items:center !important;justify-content:space-between !important;gap:10px !important;background:#ffffff !important;}' +
            '.ref-ac-item:hover,.ref-ac-item.active{background:#eff6ff !important;}' +
            '.ref-ac-left{display:flex !important;align-items:center !important;gap:10px !important;min-width:0 !important;}' +
            '.ref-ac-avatar{width:30px !important;height:30px !important;border-radius:50% !important;display:inline-flex !important;align-items:center !important;justify-content:center !important;font-size:12px !important;font-weight:800 !important;flex-shrink:0 !important;}' +
            '.ref-av-CLIENTE{background:#dcfce7 !important;color:#166534 !important;}' +
            '.ref-av-ASESOR{background:#dbeafe !important;color:#1d4ed8 !important;}' +
            '.ref-av-EXTERNO{background:#fef3c7 !important;color:#92400e !important;}' +
            '.ref-ac-meta{min-width:0 !important;}' +
            '.ref-ac-name{font-size:13px !important;font-weight:600 !important;color:#0f172a !important;white-space:nowrap !important;overflow:hidden !important;text-overflow:ellipsis !important;}' +
            '.ref-ac-id{font-size:11.5px !important;color:#64748b !important;}' +
            '.ref-ac-badge{font-size:10.5px !important;font-weight:700 !important;padding:3px 8px !important;border-radius:999px !important;white-space:nowrap !important;flex-shrink:0 !important;}' +
            '.ref-ac-CLIENTE{background:#dcfce7 !important;color:#166534 !important;}' +
            '.ref-ac-ASESOR{background:#e0f2fe !important;color:#075985 !important;}' +
            '.ref-ac-EXTERNO{background:#fef3c7 !important;color:#92400e !important;}' +
            '.ref-ac-empty{padding:14px 12px !important;font-size:12.5px !important;color:#64748b !important;text-align:center !important;}' +
            '.ref-ac-new{padding:10px 12px !important;background:#f0f9ff !important;color:#0369a1 !important;font-size:13px !important;font-weight:700 !important;cursor:pointer !important;display:flex !important;align-items:center !important;gap:8px !important;border-top:1px solid #bae6fd !important;}' +
            '.ref-ac-new:hover,.ref-ac-new.active{background:#e0f2fe !important;}' +
            '.ref-ext-box{margin-top:12px !important;padding:14px !important;border-radius:10px !important;background:#fffbeb !important;border:1px solid #fcd34d !important;}' +
            '.ref-ext-btn{display:inline-flex !important;align-items:center !important;gap:6px !important;background:#0369a1 !important;background-image:none !important;box-shadow:none !important;color:#fff !important;border:0 !important;border-radius:8px !important;padding:8px 14px !important;font-size:12.5px !important;font-weight:700 !important;cursor:pointer !important;}' +
            '.ref-ext-btn:hover{background:#075985 !important;}' +
            '.ref-ext-cancel{display:inline-flex !important;align-items:center !important;gap:6px !important;background:#fff !important;background-image:none !important;box-shadow:none !important;color:#334155 !important;border:1px solid #cbd5e1 !important;border-radius:8px !important;padding:8px 12px !important;font-size:12.5px !important;font-weight:600 !important;cursor:pointer !important;}';
        (document.head || document.documentElement).appendChild(st);
    }

    function getPortal() {
        injectStyles();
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
        if (!ctx || !ctx.badge) return;
        ctx.badge.style.display = 'none';
        ctx.badge.innerText = '';
    }

    function syncUiFromHidden() {
        injectStyles();
        var ctx = getCtx();
        if (!ctx || !ctx.hfTipo || !ctx.hfId || !ctx.hfNom) return;
        var t = (ctx.hfTipo.value || '').toUpperCase();
        var idVal = parseInt(ctx.hfId.value || '0', 10) || 0;
        var n = ctx.hfNom.value || '';
        if (t === 'NUEVO_EXTERNO') {
            if (ctx.divNuevo) ctx.divNuevo.style.display = 'block';
            setBadge(ctx, t, 'Nuevo referido externo (pendiente de confirmar)');
            if (ctx.btnClear) ctx.btnClear.style.display = 'inline-flex';
        } else if (t && idVal > 0) {
            if (ctx.divNuevo) ctx.divNuevo.style.display = 'none';
            setBadge(ctx, '', '');
            ctx.input.value = n;
            if (ctx.btnClear) ctx.btnClear.style.display = 'inline-flex';
        } else {
            if (ctx.divNuevo) ctx.divNuevo.style.display = 'none';
            setBadge(ctx, '', '');
            if (ctx.btnClear) ctx.btnClear.style.display = ctx.input.value ? 'inline-flex' : 'none';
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
        if (ctx.btnClear) ctx.btnClear.style.display = 'inline-flex';
        if (ctx.divNuevo) ctx.divNuevo.style.display = 'none';
        setBadge(ctx, '', '');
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
        if (ctx.btnClear) ctx.btnClear.style.display = q ? 'inline-flex' : 'none';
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

    injectStyles();
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', syncUiFromHidden);
    else syncUiFromHidden();
    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(syncUiFromHidden);
    }
    window.initReferidoAutocomplete = syncUiFromHidden;
})();
