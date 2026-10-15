(function () {
    'use strict';
    if (window.clienteNavegacionInstalada) return;
    window.clienteNavegacionInstalada = true;
    var posicion = null;
    function capturar() {
        var activo = document.activeElement;
        posicion = { foco: activo && activo.id, x: window.scrollX, y: window.scrollY, paneles: [] };
        document.querySelectorAll('[id]').forEach(function (el) {
            if (el.scrollTop || el.scrollLeft) posicion.paneles.push({ id: el.id, x: el.scrollLeft, y: el.scrollTop });
        });
    }
    function restaurar() {
        if (!posicion) return;
        var actual = posicion;
        posicion = null;
        window.setTimeout(function () {
            window.requestAnimationFrame(function () {
                var foco = document.getElementById(actual.foco);
                if (foco && !foco.disabled && foco.offsetParent !== null) foco.focus({ preventScroll: true });
                actual.paneles.forEach(function (p) {
                    var el = document.getElementById(p.id);
                    if (el) { el.scrollTop = p.y; el.scrollLeft = p.x; }
                });
                window.scrollTo(actual.x, actual.y);
            });
        }, 0);
    }
    function instalar() {
        if (!window.Sys || !Sys.WebForms) return;
        var manager = Sys.WebForms.PageRequestManager.getInstance();
        manager.add_beginRequest(capturar);
        manager.add_endRequest(restaurar);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', instalar);
    else instalar();
}());
