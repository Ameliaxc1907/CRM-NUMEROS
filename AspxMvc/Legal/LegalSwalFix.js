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

    window.ocultarProcesandoLegal = ocultarProcesandoLegal;
    hookSwal();
    document.addEventListener('DOMContentLoaded', function () {
        hookSwal();
        hookPageRequestManager();
        ocultarProcesandoLegal();
    });
    window.addEventListener('load', function () {
        hookSwal();
        hookPageRequestManager();
        ocultarProcesandoLegal();
    });
})();
