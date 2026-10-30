(function () {
    if (window.top !== window.self || window.__crmWorkerNotificationInitialized) return;
    window.__crmWorkerNotificationInitialized = true;

    var endpoint = window.crmWorkerCompletionEndpoint;
    if (!endpoint) return;

    var storageKey = 'numas.crmWorker.ultimaFinalizacion.v2';
    var closeTimer = 0;
    var checking = false;
    var lastSeenId = '';
    var lastPublishedId = '';
    var toast;
    var message;

    function createToast() {
        toast = document.createElement('div');
        toast.id = 'crmWorkerToast';
        toast.className = 'crm-worker-toast';
        toast.setAttribute('role', 'status');
        toast.setAttribute('aria-live', 'polite');
        toast.setAttribute('aria-atomic', 'true');
        toast.innerHTML = '<span class="crm-worker-toast-icon" aria-hidden="true">&#10003;</span>' +
            '<span class="crm-worker-toast-copy"><strong>Revisión de trámites finalizada</strong>' +
            '<span id="crmWorkerToastMessage">La operación finalizó correctamente.</span></span>' +
            '<button type="button" class="crm-worker-toast-close" aria-label="Cerrar notificación">&times;</button>';
        document.body.appendChild(toast);
        message = document.getElementById('crmWorkerToastMessage');
        toast.querySelector('.crm-worker-toast-close').addEventListener('click', hideToast);
    }

    function hideToast() {
        if (closeTimer) window.clearTimeout(closeTimer);
        closeTimer = 0;
        if (toast) toast.className = 'crm-worker-toast';
    }

    function showToast(text) {
        if (!toast) createToast();
        message.textContent = text || 'La operación finalizó correctamente.';
        toast.className = 'crm-worker-toast is-visible';
        if (closeTimer) window.clearTimeout(closeTimer);
        closeTimer = window.setTimeout(hideToast, 15000);
    }

    function markAsSeen(id) {
        lastSeenId = id;
        try { window.localStorage.setItem(storageKey, id); } catch (ignore) { }
    }

    function wasSeen(id) {
        if (lastSeenId === id) return true;
        try { return window.localStorage.getItem(storageKey) === id; } catch (ignore) { return false; }
    }

    function checkCompletion() {
        if (checking) return;
        checking = true;
        var request = new XMLHttpRequest();
        request.open('GET', endpoint + (endpoint.indexOf('?') >= 0 ? '&' : '?') + '_=' + new Date().getTime(), true);
        request.timeout = 6000;
        request.onreadystatechange = function () {
            if (request.readyState !== 4) return;
            checking = false;
            if (request.status < 200 || request.status >= 300) return;
            try {
                var data = JSON.parse(request.responseText);
                if (!data.ok || !data.id) return;
                var finishedAt = Date.parse(data.fechaUtc || '');
                if (isNaN(finishedAt) || (new Date().getTime() - finishedAt) > 1800000) {
                    markAsSeen(data.id);
                    return;
                }
                // Cada página recibe el resultado aunque otra pestaña haya mostrado el aviso.
                if (lastPublishedId !== data.id) {
                    lastPublishedId = data.id;
                    window.crmWorkerLastCompletion = data;
                    window.dispatchEvent(new CustomEvent('crm:worker-finalizado', { detail: data }));
                }
                if (!wasSeen(data.id)) {
                    showToast(data.mensaje);
                    markAsSeen(data.id);
                }
            } catch (ignore) { }
        };
        request.onerror = function () { checking = false; };
        request.ontimeout = function () { checking = false; };
        request.onabort = function () { checking = false; };
        request.send();
    }

    document.addEventListener('visibilitychange', function () {
        if (!document.hidden) checkCompletion();
    });
    window.setTimeout(checkCompletion, 250);
    window.setInterval(checkCompletion, 2000);
}());
