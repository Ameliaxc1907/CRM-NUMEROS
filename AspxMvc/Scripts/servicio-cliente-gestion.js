(function () {
    'use strict';
    var anterior, anteriorDevolucion;
    function cerrarDevolucion() {
        var modal = document.querySelector('[id$="pnlDevolucion"]');
        if (!modal || modal.style.display === 'none') return;
        modal.style.display = 'none';
        document.querySelector('[id$="hfDevolucionAbierta"]').value = '0';
        if (anteriorDevolucion && anteriorDevolucion.isConnected) anteriorDevolucion.focus({ preventScroll: true });
    }
    function cerrar() {
        var modal = document.getElementById('feObservacionModal');
        if (!modal || modal.hidden) return;
        modal.hidden = true;
        if (anterior && anterior.isConnected) anterior.focus({ preventScroll: true });
    }
    document.addEventListener('click', function (evento) {
        var devolver = evento.target.closest('[id$="btnAbrirDevolucion"]');
        var cancelar = evento.target.closest('[id$="btnCancelarDevolucion"]');
        var devolucion = document.querySelector('[id$="pnlDevolucion"]');
        if (devolver && devolucion) {
            evento.preventDefault();
            anteriorDevolucion = devolver;
            var destino = devolucion.querySelector('[id$="ddlDestinoDevolucion"]');
            destino.selectedIndex = 0;
            devolucion.querySelector('[id$="ddlComercialDevolucion"]').value = '0';
            devolucion.querySelector('[id$="txtMotivoDevolucion"]').value = '';
            document.querySelector('[id$="hfDevolucionAbierta"]').value = '1';
            devolucion.style.display = 'flex';
            if (typeof window.feActualizarDestinoComercial === 'function') window.feActualizarDestinoComercial();
            destino.focus({ preventScroll: true });
            return;
        }
        if (cancelar || (devolucion && evento.target === devolucion)) {
            evento.preventDefault();
            cerrarDevolucion();
            return;
        }
        var boton = evento.target.closest('.fe-observation-open');
        var modal = document.getElementById('feObservacionModal');
        if (!modal) return;
        if (boton) {
            evento.preventDefault();
            var editor = modal.querySelector('.fe-observation-editor');
            var editable = boton.dataset.permiteObservacion === '1';
            editor.hidden = !editable;
            var campo = editor.querySelector('textarea');
            campo.maxLength = 500;
            anterior = boton;
            modal.hidden = false;
            (editable ? campo : modal.querySelector('button')).focus({ preventScroll: true });
        } else if (evento.target === modal || evento.target.closest('.fe-observation-close')) cerrar();
    });
    document.addEventListener('keydown', function (evento) {
        var modal = document.getElementById('feObservacionModal');
        var observaciones = modal && !modal.hidden;
        if (!observaciones) {
            modal = document.querySelector('[id$="pnlDevolucion"]');
            if (!modal || modal.style.display === 'none') return;
        }
        if (evento.key === 'Escape') { evento.preventDefault(); if (observaciones) cerrar(); else cerrarDevolucion(); }
        else if (evento.key === 'Tab') {
            var controles = Array.prototype.filter.call(modal.querySelectorAll('button, textarea, select, a[href], input:not([type="hidden"])'),
                function (campo) { return !campo.disabled && campo.offsetParent !== null; });
            var primero = controles[0], ultimo = controles[controles.length - 1];
            if (evento.shiftKey && document.activeElement === primero) { evento.preventDefault(); ultimo.focus(); }
            else if (!evento.shiftKey && document.activeElement === ultimo) { evento.preventDefault(); primero.focus(); }
        }
    });
})();
