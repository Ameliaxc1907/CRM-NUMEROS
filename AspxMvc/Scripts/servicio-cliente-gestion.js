(function () {
    'use strict';
    var anterior;
    function cerrar() {
        var modal = document.getElementById('feObservacionModal');
        if (!modal || modal.hidden) return;
        modal.hidden = true;
        if (anterior && anterior.isConnected) anterior.focus({ preventScroll: true });
    }
    document.addEventListener('click', function (evento) {
        var boton = evento.target.closest('.fe-observation-open');
        var modal = document.getElementById('feObservacionModal');
        if (!modal) return;
        if (boton) {
            var texto = boton.parentNode.querySelector('.fe-observation-text');
            var observacion = texto ? texto.textContent.trim() : '';
            var cuerpo = modal.querySelector('.fe-observation-body');
            var editor = modal.querySelector('.fe-observation-editor');
            var agregar = !observacion && boton.dataset.permiteObservacion === '1';
            cuerpo.textContent = observacion || 'Esta venta aún no tiene una observación registrada.';
            cuerpo.hidden = agregar;
            editor.hidden = !agregar;
            var campo = editor.querySelector('textarea');
            campo.value = '';
            campo.maxLength = 500;
            editor.querySelector('input[id$="hfObservacionVentaId"]').value = boton.dataset.venta;
            anterior = boton;
            modal.hidden = false;
            (agregar ? campo : modal.querySelector('button')).focus({ preventScroll: true });
        } else if (evento.target === modal || evento.target.closest('.fe-observation-close')) cerrar();
    });
    document.addEventListener('keydown', function (evento) {
        var modal = document.getElementById('feObservacionModal');
        if (!modal || modal.hidden) return;
        if (evento.key === 'Escape') { evento.preventDefault(); cerrar(); }
        else if (evento.key === 'Tab') {
            var controles = Array.prototype.filter.call(modal.querySelectorAll('button, textarea, input:not([type="hidden"])'),
                function (campo) { return !campo.disabled && campo.offsetParent !== null; });
            var primero = controles[0], ultimo = controles[controles.length - 1];
            if (evento.shiftKey && document.activeElement === primero) { evento.preventDefault(); ultimo.focus(); }
            else if (!evento.shiftKey && document.activeElement === ultimo) { evento.preventDefault(); primero.focus(); }
        }
    });
})();
