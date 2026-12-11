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
    });
    window.addEventListener('load', function () {
        hookSwal();
        hookPageRequestManager();
        ocultarProcesandoLegal();
        limpiarTelerikLegal();
    });
})();
