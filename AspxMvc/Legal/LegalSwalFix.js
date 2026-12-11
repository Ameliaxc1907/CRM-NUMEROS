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
            return origFire.apply(window.Swal, arguments);
        };
        window.Swal.__legalHooked = true;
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

    window.ocultarProcesandoLegal = ocultarProcesandoLegal;
    window.limpiarTelerikLegal = limpiarTelerikLegal;
    hookSwal();
    limpiarTelerikLegal();
    document.addEventListener('DOMContentLoaded', function () {
        hookSwal();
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
