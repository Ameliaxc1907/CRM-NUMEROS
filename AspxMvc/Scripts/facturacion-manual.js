(function () {
    'use strict';

    function camposFactura() {
        var formulario = document.getElementById('feFacturaForm');
        if (!formulario) return null;
        var campos = {};
        ['cantidad', 'unitario', 'base0', 'base15', 'iva', 'total'].forEach(function (nombre) {
            campos[nombre] = formulario.querySelector('[data-factura="' + nombre + '"]');
        });
        return campos;
    }

    function decimal(texto) {
        texto = texto.trim();
        if (!/^[+-]?(?:\d+(?:[.,]\d*)?|[.,]\d+)$/.test(texto)) return null;
        var valor = Number(texto.replace(',', '.'));
        return isFinite(valor) && valor >= 0 ? valor : null;
    }

    function redondear(valor) {
        return Math.round((valor + 2.220446049250313e-16 * Math.max(1, valor)) * 100) / 100;
    }

    function sugerir(campo, valor, forzar) {
        if (forzar || campo.dataset.manual !== 'true') {
            campo.value = redondear(valor).toFixed(2);
            campo.dataset.manual = 'false';
        }
    }

    function calcular(forzar) {
        var campos = camposFactura();
        if (!campos) return;
        var cantidad = decimal(campos.cantidad.value);
        var unitario = decimal(campos.unitario.value);
        if (cantidad === null || unitario === null) return;
        if (!campos.base0.value.trim()) sugerir(campos.base0, 0, true);
        var base0 = decimal(campos.base0.value);
        if (base0 === null) return;
        sugerir(campos.base15, Math.max(0, redondear(cantidad * unitario) - base0), forzar);
        var base15 = decimal(campos.base15.value);
        if (base15 === null) return;
        sugerir(campos.iva, base15 * 0.15, forzar);
        var iva = decimal(campos.iva.value);
        if (iva !== null) sugerir(campos.total, base0 + base15 + iva, forzar);
    }

    var focoAnterior;
    var overflowAnterior;

    function modalFactura() {
        return document.querySelector('#fePage .fe-invoice-modal');
    }

    window.feNuevaFactura = function () {
        var modal = modalFactura();
        if (!modal) return true;
        var campos = modal.querySelectorAll('.fe-input:not([readonly])');
        Array.prototype.forEach.call(campos, function (campo) {
            campo.value = '';
            campo.dataset.manual = 'false';
        });
        var id = modal.querySelector('input[id$="hfFacturaId"]');
        if (id) id.value = '';
        var finalizada = modal.querySelector('input[id$="chkFacturaFinalizada"]');
        if (finalizada) finalizada.checked = false;
        var mensaje = modal.querySelector('[id$="lblFacturaMensaje"]');
        if (mensaje) { mensaje.textContent = ''; mensaje.style.display = 'none'; }
        var guardar = modal.querySelector('input[id$="btnAgregarFactura"]');
        if (guardar) guardar.value = 'Guardar factura';
        window.feAbrirFactura();
        return false;
    };

    window.feAbrirFactura = function () {
        var modal = modalFactura();
        if (!modal || modal.dataset.abierto === 'true') return;
        modal.dataset.abierto = 'true';
        focoAnterior = document.activeElement;
        overflowAnterior = document.body.style.overflow;
        document.body.style.overflow = 'hidden';
        modal.classList.add('is-open');
        modal.setAttribute('aria-hidden', 'false');
        var estado = document.querySelector('input[id$="hfFacturaModalAbierto"]');
        if (estado) estado.value = '1';
        var id = modal.querySelector('input[id$="hfFacturaId"]');
        document.getElementById('feFacturaModalTitulo').textContent = id && id.value ? 'Editar factura' : 'Nueva factura';
        var mensaje = modal.querySelector('[id$="lblFacturaMensaje"]');
        var primerCampo = mensaje && mensaje.offsetParent !== null ? mensaje
            : modal.querySelector('input:not([type="hidden"]):not([readonly])');
        if (primerCampo) primerCampo.focus();
    };

    window.feCerrarFactura = function () {
        var modal = modalFactura();
        if (!modal || !modal.classList.contains('is-open')) return;
        modal.dataset.abierto = 'false';
        modal.classList.remove('is-open');
        modal.setAttribute('aria-hidden', 'true');
        document.body.style.overflow = overflowAnterior || '';
        var estado = document.querySelector('input[id$="hfFacturaModalAbierto"]');
        if (estado) estado.value = '0';
        var volver = focoAnterior && focoAnterior !== document.body && focoAnterior.isConnected
            ? focoAnterior : document.querySelector('input[id$="btnNuevaFactura"]');
        if (volver) volver.focus();
    };

    function inicializarModal() {
        var modal = modalFactura();
        if (!modal) return;
        if (!modal.dataset.inicializado) {
            modal.dataset.inicializado = 'true';
            modal.addEventListener('click', function (evento) {
                if (evento.target === modal) window.feCerrarFactura();
            });
            modal.addEventListener('keydown', function (evento) {
                if (evento.key === 'Escape') {
                    evento.preventDefault();
                    window.feCerrarFactura();
                } else if (evento.key === 'Tab') {
                    var controles = modal.querySelectorAll('button, input:not([type="hidden"]), textarea, select, a[href]');
                    var visibles = Array.prototype.filter.call(controles, function (campo) { return !campo.disabled && campo.offsetParent !== null; });
                    if (!visibles.length) return;
                    var primero = visibles[0], ultimo = visibles[visibles.length - 1];
                    if (evento.shiftKey && document.activeElement === primero) { evento.preventDefault(); ultimo.focus(); }
                    else if (!evento.shiftKey && document.activeElement === ultimo) { evento.preventDefault(); primero.focus(); }
                }
            });
        }
        var estado = document.querySelector('input[id$="hfFacturaModalAbierto"]');
        if (estado && estado.value === '1') window.feAbrirFactura();
    }

    function inicializar() {
        inicializarModal();
        var campos = camposFactura();
        if (!campos) return;
        Object.keys(campos).forEach(function (nombre) {
            var campo = campos[nombre];
            if (!campo || campo.dataset.inicializado) return;
            campo.dataset.inicializado = 'true';
            campo.dataset.manual = campo.value.trim() ? 'true' : 'false';
            campo.addEventListener('input', function () {
                if (nombre !== 'cantidad' && nombre !== 'unitario') campo.dataset.manual = 'true';
                calcular(false);
            });
        });
    }

    window.feRecalcularFactura = function () { calcular(true); };
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', inicializar);
    else inicializar();
    if (window.Sys && window.Sys.Application) window.Sys.Application.add_load(inicializar);
}());
