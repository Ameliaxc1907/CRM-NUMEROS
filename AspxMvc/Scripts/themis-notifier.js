(function (window, document) {
    var KEY = 'themis_pending_req';
    var MAX_AGE_MS = 180000;
    var timerId = null;

    function isThemisPage() {
        return /\/Legal\/ThemisIA(\.aspx)?$/i.test(window.location.pathname || '');
    }

    function readPending() {
        try {
            var raw = localStorage.getItem(KEY);
            if (!raw) return null;
            var obj = JSON.parse(raw);
            if (!obj || !obj.ts || (Date.now() - obj.ts) > MAX_AGE_MS) {
                localStorage.removeItem(KEY);
                return null;
            }
            return obj;
        } catch (e) {
            return null;
        }
    }

    function clearPending() {
        try { localStorage.removeItem(KEY); } catch (e) { }
        if (timerId) { clearTimeout(timerId); timerId = null; }
    }

    function fireBrowserNotification(title, body, targetUrl) {
        try {
            if (!('Notification' in window) || Notification.permission !== 'granted') return;
            var n = new Notification(title || 'Themis ha respondido', {
                body: body || 'Tu consulta en Themis IA está lista.',
                tag: 'themis-ia-ready'
            });
            n.onclick = function () {
                try { window.focus(); } catch (e) { }
                if (targetUrl) window.location.href = targetUrl;
                n.close();
            };
        } catch (e) { }
    }

    function escHtml(s) {
        return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    function showToast(data) {
        var base = window.themisPageUrl || '/Legal/ThemisIA.aspx';
        var url = base + (data.chatId ? ('?chatId=' + encodeURIComponent(data.chatId)) : '');
        var preview = data.resumenPreview || 'Tu consulta ya está lista para revisar.';

        if (document.hidden) {
            fireBrowserNotification('Themis ha respondido', preview, url);
        } else {
            fireBrowserNotification('Themis ha respondido', preview, url);
        }

        var old = document.getElementById('themisToastBox');
        if (old && old.parentNode) old.parentNode.removeChild(old);

        var box = document.createElement('div');
        box.id = 'themisToastBox';
        box.setAttribute('role', 'status');
        box.setAttribute('aria-live', 'polite');
        box.style.cssText = 'position:fixed;right:20px;bottom:20px;z-index:19500;max-width:360px;width:calc(100vw - 32px);' +
            'background:#0d2744;color:#ffffff;border:1px solid rgba(79,195,208,0.45);border-radius:14px;' +
            'box-shadow:0 12px 32px rgba(0,0,0,0.28);padding:14px 16px;font-family:"Segoe UI",system-ui,sans-serif;';

        box.innerHTML =
            '<div style="display:flex;align-items:flex-start;justify-content:space-between;gap:10px;">' +
                '<div style="display:flex;align-items:center;gap:8px;font-weight:700;font-size:14px;">' +
                    '<span style="width:9px;height:9px;border-radius:50%;background:#4fc3d0;display:inline-block;flex-shrink:0;"></span>' +
                    '<span>Themis ha respondido</span>' +
                '</div>' +
                '<button type="button" id="thToastClose" aria-label="Cerrar" style="background:transparent;border:none;color:#cbd5e1;font-size:18px;line-height:1;cursor:pointer;padding:0 2px;">&times;</button>' +
            '</div>' +
            '<div style="font-size:12.5px;color:#e2e8f0;margin-top:6px;line-height:1.4;">' + escHtml(preview) + '</div>' +
            '<div style="margin-top:10px;display:flex;justify-content:flex-end;gap:8px;">' +
                '<a href="' + escHtml(url) + '" style="background:#0f7f8c;color:#ffffff;text-decoration:none;padding:6px 12px;border-radius:8px;font-size:12.5px;font-weight:600;">Ver respuesta &rarr;</a>' +
            '</div>';

        document.body.appendChild(box);
        var closeBtn = document.getElementById('thToastClose');
        if (closeBtn) {
            closeBtn.addEventListener('click', function () {
                if (box.parentNode) box.parentNode.removeChild(box);
            });
        }
    }

    function poll() {
        var pending = readPending();
        if (!pending || isThemisPage()) return;
        var ep = window.themisHandlerEndpoint;
        if (!ep) return;

        var qs = '?op=estado_pendiente&ultimoId=' + encodeURIComponent(pending.ultimoId || 0) +
            '&chatId=' + encodeURIComponent(pending.chatId || '');

        fetch(ep + qs, { credentials: 'same-origin' })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (res) {
                if (res && res.success && res.listo) {
                    clearPending();
                    showToast(res);
                } else if (readPending()) {
                    timerId = setTimeout(poll, 3000);
                }
            })
            .catch(function () {
                if (readPending()) timerId = setTimeout(poll, 4500);
            });
    }

    window.themisNotifyBrowser = fireBrowserNotification;

    if (!isThemisPage() && readPending()) {
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', function () { timerId = setTimeout(poll, 1200); });
        } else {
            timerId = setTimeout(poll, 1200);
        }
    }
})(window, document);
