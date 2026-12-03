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

    var menuSocInyectado = false;
    var menuSocObs = null;

    function inyectarMenuSociedadesLegal() {
        try {
            if (menuSocInyectado) {
                if (menuSocObs) { try { menuSocObs.disconnect(); } catch (e) { } menuSocObs = null; }
                return;
            }
            var menu = document.getElementById('RadMenu1') || document.querySelector('.custom-side-menu');
            if (!menu) return;
            var existing = menu.querySelector('a[href*="Sociedades.aspx"], a[href*="sociedades.aspx"]');
            var isSocPage = window.location.pathname.toLowerCase().indexOf('sociedades.aspx') >= 0;
            if (!existing) {
                var paisLink = menu.querySelector('a[href*="Paises.aspx"], a[href*="paises.aspx"]');
                var paisItem = paisLink ? paisLink.closest('.rmItem') : null;
                if (paisItem && paisItem.parentNode) {
                    var li = paisItem.cloneNode(true);
                    li.classList.remove('is-active', 'is-current', 'is-active-branch');
                    var a = li.querySelector('a');
                    if (a) {
                        var origHref = paisLink.getAttribute('href') || 'Paises.aspx';
                        a.setAttribute('href', origHref.replace(/Paises\.aspx/i, 'Sociedades.aspx'));
                        a.classList.remove('rmSelected', 'is-active', 'is-current');
                        a.removeAttribute('aria-current');
                        var txt = a.querySelector('.rmText');
                        if (txt) txt.textContent = 'Sociedades';
                        else a.textContent = 'Sociedades';
                        var ic = a.querySelector('.sidebar-nav-icon');
                        if (ic) {
                            ic.className = 'sidebar-nav-icon sidebar-nav-icon--building';
                            ic.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><rect x="4" y="2" width="16" height="20" rx="2"/><path d="M9 22v-4h6v4"/><path d="M8 6h.01"/><path d="M16 6h.01"/><path d="M12 6h.01"/><path d="M12 10h.01"/><path d="M12 14h.01"/><path d="M16 10h.01"/><path d="M16 14h.01"/><path d="M8 10h.01"/><path d="M8 14h.01"/></svg>';
                        }
                    }
                    if (paisItem.nextSibling) paisItem.parentNode.insertBefore(li, paisItem.nextSibling);
                    else paisItem.parentNode.appendChild(li);
                    existing = a;
                }
            }
            if (existing) {
                menuSocInyectado = true;
                if (menuSocObs) { try { menuSocObs.disconnect(); } catch (e) { } menuSocObs = null; }
            }
            if (isSocPage && existing) {
                var allItems = menu.querySelectorAll('.rmItem');
                for (var i = 0; i < allItems.length; i++) {
                    allItems[i].classList.remove('is-active', 'is-current', 'is-active-branch');
                    var lnk = allItems[i].querySelector('a');
                    if (lnk) {
                        lnk.classList.remove('rmSelected', 'is-active', 'is-current');
                        lnk.removeAttribute('aria-current');
                    }
                }
                var socItem = existing.closest('.rmItem');
                if (socItem) socItem.classList.add('is-active', 'is-current');
                existing.classList.add('rmSelected', 'is-active', 'is-current');
                existing.setAttribute('aria-current', 'page');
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
        inyectarMenuSociedadesLegal();
        limpiarTelerikLegal();
        setTimeout(limpiarTelerikLegal, 80);
        setTimeout(limpiarTelerikLegal, 350);
        if (!menuSocInyectado && window.MutationObserver && document.body) {
            menuSocObs = new MutationObserver(function () {
                inyectarMenuSociedadesLegal();
            });
            menuSocObs.observe(document.body, { childList: true, subtree: true });
        }
    });
    window.addEventListener('load', function () {
        hookSwal();
        hookPageRequestManager();
        ocultarProcesandoLegal();
        inyectarMenuSociedadesLegal();
        limpiarTelerikLegal();
    });
})();
