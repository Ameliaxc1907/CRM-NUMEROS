(function () {
    try {
        if (window.EventTarget && EventTarget.prototype && typeof EventTarget.prototype.addEventListener === 'function' && !EventTarget.prototype.__legalUnloadFiltered) {
            var origAddEvt = EventTarget.prototype.addEventListener;
            EventTarget.prototype.addEventListener = function (type, listener, options) {
                if (String(type).toLowerCase() === 'unload') return;
                return origAddEvt.call(this, type, listener, options);
            };
            EventTarget.prototype.__legalUnloadFiltered = true;
        }
    } catch (e) { }

    function ocultarEnDoc(doc) {
        if (!doc) return;
        var els = doc.querySelectorAll('#appGlobalLoader, .app-global-loader');
        for (var i = 0; i < els.length; i++) {
            els[i].style.display = 'none';
            els[i].style.visibility = 'hidden';
            els[i].classList.remove('is-active', 'show', 'open', 'visible');
        }
    }

    function ocultarProcesandoLegal() {
        try {
            if (window.AppGlobalLoader && typeof window.AppGlobalLoader.hide === 'function') window.AppGlobalLoader.hide();
            if (window.parent && window.parent !== window && window.parent.AppGlobalLoader && typeof window.parent.AppGlobalLoader.hide === 'function') {
                window.parent.AppGlobalLoader.hide();
            }
        } catch (e) { }
        try { ocultarEnDoc(document); } catch (e) { }
        try {
            if (window.parent && window.parent !== window && window.parent.document) ocultarEnDoc(window.parent.document);
        } catch (e) { }
    }

    function hookSwal() {
        if (!window.Swal || typeof window.Swal.fire !== 'function' || window.Swal.__legalHooked) return;
        var origFire = window.Swal.fire.bind(window.Swal);
        window.Swal.fire = function () {
            ocultarProcesandoLegal();
            var resultado = origFire.apply(window.Swal, arguments);
            var capa = typeof window.Swal.getContainer === 'function' ? window.Swal.getContainer() : null;
            elevarAlertaLegal(capa);
            return resultado;
        };
        window.Swal.__legalHooked = true;
    }

    function elevarAlertaLegal(capa) {
        if (!capa) return;
        capa.style.setProperty('z-index', '2147483000', 'important');
        if (typeof capa.showPopover !== 'function' || capa.matches(':popover-open')) return;
        // La capa superior del navegador evita que un fondo con blur tape la alerta.
        capa.setAttribute('popover', 'manual');
        capa.style.setProperty('margin', '0', 'important');
        capa.style.setProperty('border', '0', 'important');
        try {
            capa.showPopover();
        } catch (e) {
            capa.removeAttribute('popover');
        }
    }

    function hookPageRequestManager() {
        try {
            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                var prm = Sys.WebForms.PageRequestManager.getInstance();
                if (prm && !prm.__legalHooked) {
                    prm.add_endRequest(ocultarProcesandoLegal);
                    prm.__legalHooked = true;
                }
            }
        } catch (e) { }
    }

    function limpiarTelerikLegal() {
        try {
            if (window.Telerik && Telerik.Web && Telerik.Web.UI && Telerik.Web.UI.RadFormDecorator && !Telerik.Web.UI.RadFormDecorator.__legalDisabled) {
                Telerik.Web.UI.RadFormDecorator.__legalDisabled = true;
                Telerik.Web.UI.RadFormDecorator.prototype.decorate = function () { };
                Telerik.Web.UI.RadFormDecorator.prototype._decorate = function () { };
            }
            var root = document.querySelector('.app-content') || document.body;
            if (!root) return;
            var skinned = root.querySelectorAll('.rfdSelect, .rfdSelect_Silk, .rfdSelectBox, [id^="Skinned"]');
            for (var i = 0; i < skinned.length; i++) {
                var el = skinned[i];
                if (el.tagName !== 'SELECT' && el.parentNode) {
                    el.parentNode.removeChild(el);
                }
            }
            var sels = root.querySelectorAll('select.filter-select, .asuntos-row-filters select, .c-toolbar select, .bj-toolbar select, .cli-filters select, .soc-toolbar select, .sol-filters select, .tar-filters select, .p-toolbar-inline select, .md-toolbar select, #selMiDiaResp, #selEstadoFiltro');
            for (var j = 0; j < sels.length; j++) {
                var s = sels[j];
                s.classList.remove('rfdDecorated');
                if (s.__lssEnhanced) {
                    s.style.setProperty('display', 'none', 'important');
                    continue;
                }
                s.style.setProperty('display', 'inline-block', 'important');
                s.style.setProperty('visibility', 'visible', 'important');
                s.style.setProperty('opacity', '1', 'important');
                s.style.setProperty('position', 'static', 'important');
                s.style.setProperty('width', 'auto', 'important');
                s.style.setProperty('min-width', '145px', 'important');
                s.style.setProperty('max-width', '225px', 'important');
                s.style.setProperty('flex', '0 0 auto', 'important');
            }
        } catch (e) { }
    }

    var _LEGAL_FLAG_ISO = {
        ec: 'ec', ecuador: 'ec', co: 'co', colombia: 'co', pe: 'pe', peru: 'pe',
        ar: 'ar', argentina: 'ar', cl: 'cl', chile: 'cl', br: 'br', brasil: 'br', brazil: 'br',
        mx: 'mx', mexico: 'mx', cr: 'cr', 'costa rica': 'cr', pa: 'pa', panama: 'pa',
        py: 'py', paraguay: 'py', uy: 'uy', uruguay: 'uy', bo: 'bo', bolivia: 'bo',
        ve: 've', venezuela: 've', do: 'do', 'republica dominicana': 'do',
        sv: 'sv', 'el salvador': 'sv', gt: 'gt', guatemala: 'gt', hn: 'hn', honduras: 'hn',
        ni: 'ni', nicaragua: 'ni', cu: 'cu', cuba: 'cu', pr: 'pr', 'puerto rico': 'pr',
        es: 'es', espana: 'es', spain: 'es', pt: 'pt', portugal: 'pt',
        us: 'us', 'estados unidos': 'us', eeuu: 'us', usa: 'us', ca: 'ca', canada: 'ca',
        fr: 'fr', francia: 'fr', de: 'de', alemania: 'de', it: 'it', italia: 'it',
        gb: 'gb', uk: 'gb', 'reino unido': 'gb', ch: 'ch', suiza: 'ch', cn: 'cn', china: 'cn', jp: 'jp', japon: 'jp'
    };

    window.getLegalFlagHtml = function (pais) {
        var k = String(pais || '').toLowerCase();
        if (k.normalize) k = k.normalize('NFD').replace(/[\u0300-\u036f]/g, '');
        k = k.trim();
        var iso = _LEGAL_FLAG_ISO[k] || (/^[a-z]{2}$/.test(k) ? k : '');
        if (!iso) return '';
        return '<img src="https://flagcdn.com/w20/' + iso + '.png" alt="' + iso.toUpperCase() + '" ' +
            'style="width:16px;height:12px;border-radius:2px;object-fit:cover;vertical-align:-1px;margin-right:6px;box-shadow:0 0 0 1px rgba(15,23,42,.12);flex-shrink:0;" />';
    };

    window.ocultarProcesandoLegal = ocultarProcesandoLegal;
    window.limpiarTelerikLegal = limpiarTelerikLegal;
    hookSwal();
    limpiarTelerikLegal();
    document.addEventListener('DOMContentLoaded', function () {
        hookSwal();
        if (window.MutationObserver && document.body && !document.body.__legalSwalObserver) {
            document.body.__legalSwalObserver = new MutationObserver(function (cambios) {
                cambios.forEach(function (cambio) {
                    Array.prototype.forEach.call(cambio.addedNodes, function (nodo) {
                        if (nodo.nodeType === 1 && nodo.classList.contains('swal2-container')) elevarAlertaLegal(nodo);
                    });
                });
            });
            document.body.__legalSwalObserver.observe(document.body, { childList: true });
        }
        hookPageRequestManager();
        ocultarProcesandoLegal();
        limpiarTelerikLegal();
        setTimeout(limpiarTelerikLegal, 80);
        setTimeout(limpiarTelerikLegal, 350);
        initLegalSelectSearch();
    });
    window.addEventListener('load', function () {
        hookSwal();
        hookPageRequestManager();
        ocultarProcesandoLegal();
        limpiarTelerikLegal();
        initLegalSelectSearch();
    });

    /* ===== BUSCADOR CON PREDICTOR TAB PARA SELECTORES EXTENSOS EN LEGAL ===== */
    function normTxt(s) {
        var t = String(s || '').toLowerCase();
        if (t.normalize) t = t.normalize('NFD').replace(/[\u0300-\u036f]/g, '');
        return t.trim();
    }

    function injectSelectSearchStyles() {
        if (document.getElementById('legalSelectSearchStyles')) return;
        var st = document.createElement('style');
        st.id = 'legalSelectSearchStyles';
        st.textContent =
            '.lss-wrap{position:relative;display:inline-flex;align-items:center;width:100%;min-width:155px;box-sizing:border-box;font-family:inherit;}' +
            '.app-content .lss-wrap .lss-inp,.lss-inp{width:100%;box-sizing:border-box;min-height:36px;padding:6px 26px 6px 12px !important;border:1px solid var(--legal-border,#cbd5e1) !important;border-radius:9px !important;background:var(--legal-wash,#ffffff) !important;background-image:none !important;color:var(--legal-ink,#0f172a) !important;font-size:12.5px !important;font-weight:500;line-height:1.3;outline:none;appearance:none;-webkit-appearance:none;box-shadow:none !important;position:relative;z-index:2;}' +
            '.app-content .lss-wrap.lss-wrap--pill .lss-inp,.lss-wrap--pill .lss-inp{min-height:34px;height:34px;border-radius:9999px !important;padding:5px 28px 5px 14px !important;}' +
            '.app-content .lss-wrap .lss-inp:focus,.lss-inp:focus{border-color:var(--legal-accent,#0a54a9) !important;background:var(--legal-surface,#ffffff) !important;background-image:none !important;box-shadow:none !important;}' +
            '.lss-ghost{position:absolute;left:12px;right:26px;top:50%;transform:translateY(-50%);pointer-events:none;white-space:nowrap;overflow:hidden;font-size:12.5px;color:var(--legal-sub,#94a3b8);opacity:0.75;z-index:1;}' +
            '.lss-caret{position:absolute;right:9px;top:50%;transform:translateY(-50%);pointer-events:none;font-size:11px;color:var(--legal-sub,#64748b);z-index:3;}' +
            '.lss-menu{display:none;position:absolute;left:0;right:0;top:calc(100% + 4px);max-height:220px;overflow-y:auto;background:var(--legal-surface,#ffffff);border:1px solid var(--legal-border,#cbd5e1);border-radius:10px;box-shadow:0 10px 25px rgba(15,23,42,0.14);z-index:2147483100;padding:4px;}' +
            '.lss-menu.open{display:block;}' +
            '.lss-opt{padding:7px 10px;border-radius:7px;font-size:12.5px;color:var(--legal-ink,#0f172a);cursor:pointer;display:flex;align-items:center;justify-content:space-between;gap:6px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;}' +
            '.lss-opt:hover,.lss-opt.is-hi{background:var(--legal-soft,#eff6ff);color:var(--legal-ink,#0f172a);}' +
            '.lss-opt.is-sel{font-weight:700;color:var(--legal-accent,#0a54a9);}' +
            '.lss-empty{padding:9px 10px;font-size:12px;color:var(--legal-sub,#64748b);text-align:center;}';
        (document.head || document.documentElement).appendChild(st);
    }

    function enhanceSelect(sel) {
        if (!sel || sel.__lssEnhanced) return;
        if (sel.multiple || sel.disabled || sel.dataset.noSearch === '1') return;
        if (sel.classList.contains('th-ctx-ver') || (sel.closest && sel.closest('#popLegalNotif'))) return;
        if (!sel.options || sel.options.length < 6) {
            if (!sel.__lssWaitObs && window.MutationObserver) {
                sel.__lssWaitObs = new MutationObserver(function () {
                    if (sel.options && sel.options.length >= 6) {
                        sel.__lssWaitObs.disconnect();
                        enhanceSelect(sel);
                    }
                });
                sel.__lssWaitObs.observe(sel, { childList: true });
            }
            return;
        }
        sel.__lssEnhanced = true;
        injectSelectSearchStyles();

        var esPill = sel.classList.contains('filter-select') || sel.classList.contains('soc-sel') ||
            !!(sel.closest && sel.closest('.c-toolbar, .bj-toolbar, .cli-filters, .soc-toolbar, .sol-filters, .tar-filters, .p-toolbar-inline, .md-toolbar, .asuntos-row-filters'));
        var wrap = document.createElement('div');
        wrap.className = 'lss-wrap' + (esPill ? ' lss-wrap--pill' : '');
        if (sel.style.width) wrap.style.width = sel.style.width;
        else if (esPill) {
            wrap.style.width = 'auto';
            wrap.style.minWidth = '165px';
        }
        if (sel.style.flex) wrap.style.flex = sel.style.flex;
        if (sel.style.margin) wrap.style.margin = sel.style.margin;

        var ghost = document.createElement('span');
        ghost.className = 'lss-ghost';

        var inp = document.createElement('input');
        inp.type = 'text';
        inp.className = 'lss-inp';
        inp.autocomplete = 'off';
        inp.setAttribute('aria-label', sel.getAttribute('aria-label') || 'Buscar y seleccionar');

        var caret = document.createElement('span');
        caret.className = 'lss-caret';
        caret.textContent = '▾';

        var menu = document.createElement('div');
        menu.className = 'lss-menu';

        wrap.appendChild(ghost);
        wrap.appendChild(inp);
        wrap.appendChild(caret);
        wrap.appendChild(menu);

        sel.parentNode.insertBefore(wrap, sel.nextSibling);
        sel.style.setProperty('display', 'none', 'important');

        var hiIdx = -1;
        var visibleOpts = [];
        var typingMode = false;

        function selectedOptionText() {
            if (sel.selectedIndex >= 0 && sel.options[sel.selectedIndex]) {
                return sel.options[sel.selectedIndex].text || '';
            }
            return '';
        }

        function syncFromSelect() {
            if (document.activeElement === inp && typingMode) return;
            inp.value = selectedOptionText();
            ghost.textContent = '';
        }

        function updateGhost(qRaw) {
            ghost.textContent = '';
            if (!qRaw) return;
            var qNorm = normTxt(qRaw);
            for (var i = 0; i < sel.options.length; i++) {
                var txt = sel.options[i].text || '';
                if (!sel.options[i].value && i === 0) continue;
                if (normTxt(txt).indexOf(qNorm) === 0 && txt.length > qRaw.length) {
                    ghost.textContent = qRaw + txt.substring(qRaw.length);
                    return;
                }
            }
        }

        function renderMenu(filterTxt) {
            var q = normTxt(filterTxt);
            visibleOpts = [];
            var html = '';
            for (var i = 0; i < sel.options.length; i++) {
                var o = sel.options[i];
                var txt = o.text || '';
                if (q && normTxt(txt).indexOf(q) < 0) continue;
                var isSel = (o.value === sel.value);
                var idx = visibleOpts.length;
                visibleOpts.push(o);
                html += '<div class="lss-opt' + (isSel ? ' is-sel' : '') + (idx === hiIdx ? ' is-hi' : '') + '" data-vidx="' + idx + '">' +
                    txt.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;') + '</div>';
            }
            menu.innerHTML = html || '<div class="lss-empty">Sin coincidencias</div>';
        }

        function pickOption(opt) {
            if (!opt) return;
            typingMode = false;
            var changed = (sel.value !== opt.value);
            sel.value = opt.value;
            inp.value = opt.text || '';
            ghost.textContent = '';
            menu.classList.remove('open');
            if (changed) {
                sel.dispatchEvent(new Event('change', { bubbles: true }));
            }
        }

        function openMenu(filterTxt) {
            hiIdx = -1;
            renderMenu(filterTxt);
            menu.classList.add('open');
        }

        inp.addEventListener('focus', function () {
            typingMode = false;
            inp.select();
            openMenu('');
        });

        inp.addEventListener('click', function (ev) {
            ev.stopPropagation();
            if (!menu.classList.contains('open')) {
                typingMode = false;
                openMenu('');
            }
        });

        inp.addEventListener('input', function () {
            typingMode = true;
            updateGhost(inp.value);
            openMenu(inp.value);
        });

        inp.addEventListener('keydown', function (ev) {
            if (ev.key === 'Tab' && ghost.textContent) {
                ev.preventDefault();
                var targetNorm = normTxt(ghost.textContent);
                for (var i = 0; i < sel.options.length; i++) {
                    if (normTxt(sel.options[i].text) === targetNorm) {
                        pickOption(sel.options[i]);
                        break;
                    }
                }
                return;
            }
            if (ev.key === 'ArrowDown') {
                ev.preventDefault();
                if (!menu.classList.contains('open')) openMenu(typingMode ? inp.value : '');
                if (visibleOpts.length > 0) {
                    hiIdx = (hiIdx + 1) % visibleOpts.length;
                    renderMenu(typingMode ? inp.value : '');
                    var hiEl = menu.querySelector('.lss-opt.is-hi');
                    if (hiEl && hiEl.scrollIntoView) hiEl.scrollIntoView({ block: 'nearest' });
                }
            } else if (ev.key === 'ArrowUp') {
                ev.preventDefault();
                if (visibleOpts.length > 0) {
                    hiIdx = (hiIdx <= 0 ? visibleOpts.length - 1 : hiIdx - 1);
                    renderMenu(typingMode ? inp.value : '');
                    var hiEl2 = menu.querySelector('.lss-opt.is-hi');
                    if (hiEl2 && hiEl2.scrollIntoView) hiEl2.scrollIntoView({ block: 'nearest' });
                }
            } else if (ev.key === 'Enter') {
                if (menu.classList.contains('open')) {
                    ev.preventDefault();
                    var chosen = (hiIdx >= 0 && visibleOpts[hiIdx]) ? visibleOpts[hiIdx] : visibleOpts[0];
                    if (chosen) pickOption(chosen);
                }
            } else if (ev.key === 'Escape') {
                typingMode = false;
                menu.classList.remove('open');
                syncFromSelect();
            }
        });

        menu.addEventListener('mousedown', function (ev) {
            var optEl = ev.target && ev.target.closest ? ev.target.closest('.lss-opt') : null;
            if (!optEl) return;
            ev.preventDefault();
            var idx = parseInt(optEl.getAttribute('data-vidx'), 10);
            if (!isNaN(idx) && visibleOpts[idx]) pickOption(visibleOpts[idx]);
        });

        inp.addEventListener('blur', function () {
            setTimeout(function () {
                if (!menu.contains(document.activeElement)) {
                    menu.classList.remove('open');
                    if (typingMode && !inp.value.trim()) {
                        for (var i = 0; i < sel.options.length; i++) {
                            if (sel.options[i].value === '') { pickOption(sel.options[i]); return; }
                        }
                    }
                    typingMode = false;
                    syncFromSelect();
                }
            }, 140);
        });

        sel.addEventListener('change', syncFromSelect);
        if (window.MutationObserver) {
            var optObs = new MutationObserver(syncFromSelect);
            optObs.observe(sel, { childList: true });
        }
        syncFromSelect();
    }

    function scanSelects(root) {
        var scope = (root && root.querySelectorAll) ? root : document;
        var list = scope.querySelectorAll('select');
        for (var i = 0; i < list.length; i++) enhanceSelect(list[i]);
    }

    function initLegalSelectSearch() {
        scanSelects(document);
        if (window.MutationObserver && document.body && !document.body.__lssBodyObs) {
            document.body.__lssBodyObs = new MutationObserver(function (muts) {
                for (var i = 0; i < muts.length; i++) {
                    var added = muts[i].addedNodes;
                    for (var j = 0; j < added.length; j++) {
                        var nd = added[j];
                        if (nd.nodeType !== 1) continue;
                        if (nd.tagName === 'SELECT') enhanceSelect(nd);
                        else if (nd.querySelectorAll) scanSelects(nd);
                    }
                }
            });
            document.body.__lssBodyObs.observe(document.body, { childList: true, subtree: true });
        }
    }
})();
