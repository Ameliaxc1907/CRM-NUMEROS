(function () {
    'use strict';
    var temporizador, pendiente, foco;
    var claveFoco = 'crmFiltroFoco:' + location.pathname + location.search;

    function ocupado() {
        return window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager.getInstance().get_isInAsyncPostBack();
    }

    function esAutocompletadoTelerik(campo) {
        return !!(campo && campo.classList && campo.classList.contains('racInput'));
    }

    function obtenerTextoAutocompletado(control, campo) {
        if (!campo || (campo.classList && campo.classList.contains('racEmptyMessage'))) return '';
        var valor = campo.value || '';
        if (!valor) return '';
        if (window.$find && control && control.id) {
            var inst = $find(control.id);
            if (inst && typeof inst.get_emptyMessage === 'function' && valor === inst.get_emptyMessage()) return '';
        }
        return valor;
    }

    function guardarFoco(campo) {
        if (esAutocompletadoTelerik(campo)) return;
        foco = { id: campo.id, inicio: campo.selectionStart, fin: campo.selectionEnd, valor: campo.value };
        try { sessionStorage.setItem(claveFoco, JSON.stringify(foco)); } catch (e) { }
    }

    function recordarAutocompletados(region) {
        var textos = {};
        if (region) {
            Array.prototype.forEach.call(region.querySelectorAll('.RadAutoCompleteBox'), function (control) {
                var campo = control.querySelector('.racInput');
                textos[control.id] = obtenerTextoAutocompletado(control, campo);
            });
        }
        var oculto = document.getElementById('crmFiltrosTexto');
        if (!oculto) {
            oculto = document.createElement('input');
            oculto.type = 'hidden'; oculto.id = oculto.name = 'crmFiltrosTexto';
            document.forms[0].appendChild(oculto);
        }
        oculto.value = JSON.stringify(textos);
    }

    function consultar() {
        clearTimeout(temporizador);
        if (!pendiente) return;
        if (ocupado()) { temporizador = setTimeout(consultar, 150); return; }
        var tarea = pendiente; pendiente = null;
        var campo = document.getElementById(tarea.id);
        if (!campo) return;
        if (!esAutocompletadoTelerik(campo)) campo.value = tarea.valor;
        guardarFoco(campo);
        tarea.ejecutar(campo);
    }

    function programar(campo, ejecutar, demora) {
        pendiente = { id: campo.id, valor: campo.value, ejecutar: ejecutar };
        clearTimeout(temporizador);
        temporizador = setTimeout(consultar, demora);
    }

    function vincular(campo, ejecutar) {
        if (campo.dataset.filtroVinculado || campo.readOnly || campo.disabled) return;
        campo.dataset.filtroVinculado = '1';
        if (esAutocompletadoTelerik(campo)) {
            // RadAutoCompleteBox ya consulta sugerencias por callback y hace AutoPostBack al seleccionar/quitar token;
            // disparar postback mientras escribe borra el texto y rompe el EmptyMessage.
            campo.addEventListener('keydown', function (evento) {
                if (evento.key !== 'Enter') return;
                if (document.querySelector('.racSlide .racHovered')) return;
                evento.preventDefault();
                programar(campo, ejecutar, 0);
            });
            return;
        }
        function postbackPropio() {
            return /__doPostBack|WebForm_DoPostBack/.test((campo.getAttribute('onchange') || '') + (campo.getAttribute('onclick') || ''));
        }
        campo.addEventListener('input', function (evento) {
            if (campo.type === 'checkbox' && postbackPropio()) return;
            if (!evento.isComposing && campo.type !== 'date' && campo.tagName !== 'SELECT') programar(campo, ejecutar, 550);
        });
        campo.addEventListener('compositionend', function () { programar(campo, ejecutar, 550); });
        campo.addEventListener('change', function () {
            if (!postbackPropio())
                programar(campo, ejecutar, 120);
        });
        campo.addEventListener('keydown', function (evento) {
            if (evento.key === 'Enter' && campo.type !== 'checkbox') { evento.preventDefault(); programar(campo, ejecutar, 0); }
        });
    }

    function inicializar() {
        Array.prototype.forEach.call(document.querySelectorAll('[data-filtro-boton]'), function (control) {
            var campo = control.matches('input, select, textarea') ? control : control.querySelector('input:not([type="hidden"])');
            if (!campo) return;
            vincular(campo, function () {
                var boton = document.getElementById(control.getAttribute('data-filtro-boton'));
                if (boton) boton.click();
            });
        });
        Array.prototype.forEach.call(document.querySelectorAll('[data-filtros-auto]'), function (region) {
            var boton = region.querySelector('[data-consultar-auto]');
            if (!boton) return;
            boton.style.display = 'none'; boton.tabIndex = -1;
            Array.prototype.forEach.call(region.querySelectorAll('input:not([type="hidden"]):not([type="submit"]):not([type="button"]):not([type="radio"]):not([type="file"]), select'), function (campo) {
                vincular(campo, function () {
                    var actual = document.getElementById(boton.id);
                    if (actual) {
                        recordarAutocompletados(actual.closest('[data-filtros-auto]'));
                        if (actual.href && actual.href.indexOf('javascript:') === 0) {
                            try { new Function(actual.href.substring(11))(); } catch (e) { actual.click(); }
                        } else {
                            actual.click();
                        }
                    }
                });
            });
        });
        Array.prototype.forEach.call(document.querySelectorAll('.rgFilterRow .rgFilterBox'), function (campo) {
            var contenedor = campo.closest('.RadGrid');
            var columna = campo.id.match(/_FilterTextBox_(.+)$/);
            if (!contenedor || !columna) return;
            vincular(campo, function (actual) {
                var grid = window.$find && $find(contenedor.id);
                var reglas = (window.crmFiltrosGrid || {})[contenedor.id] || {};
                if (grid) grid.get_masterTableView().filter(columna[1], actual.value, actual.value ? (reglas[columna[1]] || 1) : 0, true);
            });
            campo.title = 'Escriba para filtrar automáticamente';
        });
        try {
            var recordar = foco || JSON.parse(sessionStorage.getItem(claveFoco));
            if (recordar) {
                var campo = document.getElementById(recordar.id);
                if (campo && !esAutocompletadoTelerik(campo)) {
                    campo.value = pendiente && pendiente.id === campo.id ? pendiente.valor : recordar.valor;
                    campo.focus({ preventScroll: true });
                    if (typeof campo.setSelectionRange === 'function' && recordar.inicio !== null)
                        try { campo.setSelectionRange(recordar.inicio, recordar.fin); } catch (e) { }
                }
                sessionStorage.removeItem(claveFoco); foco = null;
            }
        } catch (e) { }
    }

    window.crmInicializarFiltros = inicializar;
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', inicializar); else inicializar();
    if (window.Sys && Sys.Application) Sys.Application.add_load(inicializar);
}());
