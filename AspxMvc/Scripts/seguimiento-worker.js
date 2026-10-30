(function () {
    'use strict';
    if (window.__seguimientoWorkerInitialized || !window.Sys || !Sys.WebForms) return;
    window.__seguimientoWorkerInitialized = true;

    var host = window.top;
    try { if (host.location.origin !== window.location.origin) return; } catch (error) { return; }
    var manager = Sys.WebForms.PageRequestManager.getInstance();
    var storageKey = 'numas.seguimiento.workerActualizado:' + window.location.pathname;
    var appliedId = '';
    try { appliedId = window.sessionStorage.getItem(storageKey) || ''; } catch (error) { }
    var pending, refreshing, scroll, timer;
    var dirty = false;

    function root() { return document.querySelector('[data-worker-seguimiento]'); }
    function editable(element) { return element && element.matches('input:not([type="hidden"]):not([type="submit"]):not([type="button"]), select, textarea, [contenteditable="true"]'); }

    function captureScroll() {
        var positions = [];
        for (var element = root().parentElement; element; element = element.parentElement)
            positions.push({ element: element, left: element.scrollLeft, top: element.scrollTop });
        var grid = root().querySelector('.grid-wrap');
        return { positions: positions, gridLeft: grid ? grid.scrollLeft : 0, gridTop: grid ? grid.scrollTop : 0, hostX: host.scrollX, hostY: host.scrollY };
    }

    function restoreScroll(position) {
        position.positions.forEach(function (item) { item.element.scrollLeft = item.left; item.element.scrollTop = item.top; });
        var grid = root().querySelector('.grid-wrap');
        if (grid) { grid.scrollLeft = position.gridLeft; grid.scrollTop = position.gridTop; }
        host.scrollTo(position.hostX, position.hostY);
    }

    function refresh() {
        window.clearTimeout(timer);
        if (!pending || refreshing || !root()) return;
        if (document.hidden || dirty || manager.get_isInAsyncPostBack() || root().querySelector('.modal-mask') || editable(document.activeElement)) return;
        var button = root().querySelector('[data-worker-actualizar]');
        if (!button) return;
        scroll = captureScroll();
        refreshing = pending;
        pending = null;
        button.click();
    }

    function completed(event) {
        var data = event.detail;
        if (!data || !data.id || data.id === appliedId || (refreshing && data.id === refreshing.id)) return;
        var finishedAt = Date.parse(data.fechaUtc || '');
        if (isNaN(finishedAt) || Date.now() - finishedAt > 1800000) return;
        pending = data;
        refresh();
    }

    // Si el usuario empieza a editar durante la petición, conservamos sus cambios.
    function editing(event) {
        if (!root() || !root().contains(event.target) || !editable(event.target)) return;
        if (event.type !== 'focusin' && !event.target.closest('.filters')) dirty = true;
        if (refreshing) {
            pending = pending || refreshing;
            refreshing = null;
            manager.abortPostBack();
        }
    }

    manager.add_pageLoading(function () { if (refreshing) scroll = captureScroll(); });
    manager.add_endRequest(function (sender, args) {
        if (!refreshing) {
            if (pending) timer = window.setTimeout(refresh, 0);
            return;
        }
        var result = refreshing;
        refreshing = null;
        var response = args.get_response();
        if (args.get_error() || (response && response.get_aborted())) return; // No se marca como actualizado.
        appliedId = result.id;
        try { window.sessionStorage.setItem(storageKey, appliedId); } catch (error) { }
        var position = scroll;
        restoreScroll(position);
        window.requestAnimationFrame(function () { restoreScroll(position); });
        if (pending) timer = window.setTimeout(refresh, 0);
    });
    host.addEventListener('crm:worker-finalizado', completed);
    document.addEventListener('focusin', editing);
    document.addEventListener('input', editing);
    document.addEventListener('change', editing);
    document.addEventListener('focusout', function () { timer = window.setTimeout(refresh, 0); });
    document.addEventListener('visibilitychange', refresh);
    window.addEventListener('unload', function () {
        host.removeEventListener('crm:worker-finalizado', completed);
        window.clearTimeout(timer);
    });
    if (host.crmWorkerLastCompletion) completed({ detail: host.crmWorkerLastCompletion });
}());
