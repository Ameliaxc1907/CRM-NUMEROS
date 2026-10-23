(function () {
    'use strict';
    var modalInit = document.getElementById('crmReturnModal');
    var version = modalInit ? (modalInit.getAttribute('data-alert-key') || '') : '';
    var pending = false, timer, previousFocus, reminder;
    var endpoint = window.crmRevisionVentasEndpoint;
    if (!endpoint) return;

    function programarRecordatorio(hasta) {
        clearTimeout(reminder);
        return;
        reminder = setTimeout(function () {
            if (version !== '0') {
                try { sessionStorage.removeItem('crm_devuelto_dismissed_until'); } catch (e) { }
                var modal = document.getElementById('crmReturnModal');
                if (modal) modal.removeAttribute('data-shown');
                // Solo se muestra al recargar o entrar a nueva vista, no en polling de fondo
            }
        }, hasta - Date.now());
    }

    var dismissReturn = window.crmCerrarAvisoDevuelto;
    window.crmCerrarAvisoDevuelto = function () {
        if (dismissReturn) dismissReturn();
        clearTimeout(reminder);
    };
    clearTimeout(reminder);

    window.crmAbrirHistorial = function (venta) {
        venta = Number(venta);
        if (!Number.isSafeInteger(venta) || venta <= 0) return false;
        var modal = document.getElementById('crmHistorialModal');
        var body = document.getElementById('crmHistorialContenido');
        previousFocus = document.activeElement;
        modal.hidden = false;
        body.textContent = 'Cargando historial de la orden...';
        document.getElementById('crmHistorialCerrar').focus();
        fetch(endpoint + '?accion=historial&venta=' + venta, { credentials: 'same-origin', cache: 'no-store' })
            .then(function (response) {
                if (response.status === 403) throw new Error('Su perfil no tiene acceso al historial de devoluciones.');
                if (!response.ok) throw new Error('No fue posible consultar el historial.');
                return response.json();
            }).then(function (data) {
                body.textContent = '';
                if (!data.Filas.length) { body.textContent = 'No hay movimientos visibles para esta orden.'; return; }
                data.Filas.forEach(function (fila) {
                    var entry = document.createElement('article');
                    var title = document.createElement('strong');
                    title.textContent = fila.Movimiento + ' · ' + fila.Fecha;
                    var meta = document.createElement('p');
                    meta.textContent = 'Orden ' + fila.Venta + ' · Proceso ' + fila.Proceso + ' · ' + fila.Cliente + ' · ' + fila.Servicio;
                    var author = document.createElement('p');
                    author.textContent = fila.Desde + ' → ' + fila.Hacia + ' · ' + fila.Autor + ' (' + fila.Perfil + ')';
                    var message = document.createElement('p');
                    message.className = 'crm-history-message';
                    message.textContent = fila.Mensaje;
                    entry.appendChild(title); entry.appendChild(meta); entry.appendChild(author); entry.appendChild(message);
                    body.appendChild(entry);
                });
            }).catch(function (error) { body.textContent = error.message; });
        return false;
    };

    window.crmCerrarHistorial = function () {
        document.getElementById('crmHistorialModal').hidden = true;
        if (previousFocus) previousFocus.focus();
    };
    document.addEventListener('click', function (event) {
        var link = event.target.closest('[data-crm-historial]');
        if (link) { event.preventDefault(); window.crmAbrirHistorial(link.getAttribute('data-crm-historial')); }
    });
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && !document.getElementById('crmHistorialModal').hidden) window.crmCerrarHistorial();
    });

    function poll() {
        timer = null;
        if (pending || document.hidden) { timer = setTimeout(poll, 1000); return; }
        pending = true;
        fetch(endpoint + '?accion=avisos&version=' + encodeURIComponent(version), { credentials: 'same-origin', cache: 'no-store' })
            .then(function (response) {
                if (response.status === 401) { endpoint = null; return null; }
                if (!response.ok) throw new Error('Avisos temporalmente no disponibles');
                return response.json();
            }).then(function (data) {
                if (!data) return;
                document.querySelectorAll('.crm-history-link').forEach(function (link) { link.hidden = !data.PuedeHistorial; });
                if (data.Version === version) return;
                var savedVersion;
                try { savedVersion = sessionStorage.getItem('crm_devuelto_version'); } catch (e) { }
                var changed = version !== '' || (savedVersion && savedVersion !== data.Version);
                try { sessionStorage.setItem('crm_devuelto_version', data.Version); } catch (e) { }
                if (data.Version === '0') changed = false;
                version = data.Version;
                var host = document.getElementById('crm-return-current-alerts');
                if (host) host.innerHTML = data.Html;
                if (changed || data.Version === '0') clearTimeout(reminder);
                if (changed) {
                    try { sessionStorage.removeItem('crm_devuelto_dismissed_until'); } catch (e) { }
                }
                // Solo se muestra al recargar o entrar a nueva vista, no en polling de fondo
            }).catch(function () { /* Retry without interrupting the current form. */ pending = false; timer = setTimeout(poll, 15000); })
            .finally(function () { pending = false; if (endpoint && !timer) timer = setTimeout(poll, 15000); });
    }
    if (!new URLSearchParams(window.location.search).has('popup')) poll();
    document.addEventListener('visibilitychange', function () {
        if (!document.hidden && !pending) { clearTimeout(timer); poll(); }
    });
    if (window.Sys && Sys.WebForms) Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
        if (!pending) { clearTimeout(timer); poll(); }
    });
}());
