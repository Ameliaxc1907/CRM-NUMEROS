(function (window, document) {
    if (window.AppGlobalLoader) {
        return;
    }

    var loaderElement = null;
    var loaderPanel = null;
    var loaderText = null;
    var showTimer = null;
    var activeRequests = 0;
    var visible = false;
    var userActionUntil = 0;
    var userActionWindowMs = 1600;

    function getFrameHostLoader() {
        try {
            if (window.parent && window.parent !== window && window.parent.AppGlobalLoader) {
                return window.parent.AppGlobalLoader;
            }
        } catch (error) {
        }

        return null;
    }

    function ensureLoader() {
        if (loaderElement) {
            return loaderElement;
        }

        loaderElement = document.getElementById('appGlobalLoader');
        if (!loaderElement) {
            loaderElement = document.createElement('div');
            loaderElement.id = 'appGlobalLoader';
            loaderElement.className = 'app-global-loader';
            loaderElement.setAttribute('aria-hidden', 'true');
            loaderElement.setAttribute('aria-live', 'polite');
            loaderElement.innerHTML = '<div class="app-global-loader__panel" role="status"><span class="app-global-loader__spinner"></span><span class="app-global-loader__text">Procesando...</span></div>';
            document.body.appendChild(loaderElement);
        }

        loaderPanel = loaderElement.querySelector('.app-global-loader__panel');
        loaderText = loaderElement.querySelector('.app-global-loader__text');
        return loaderElement;
    }

    function updateLoaderPosition() {
        if (!loaderElement) {
            return;
        }

        var viewport = window.visualViewport;
        var width = viewport ? viewport.width : window.innerWidth;
        var height = viewport ? viewport.height : window.innerHeight;
        var left = viewport ? viewport.offsetLeft + width / 2 : width / 2;
        var top = viewport ? viewport.offsetTop + height / 2 : height / 2;

        loaderElement.style.setProperty('--app-loader-left', left + 'px');
        loaderElement.style.setProperty('--app-loader-top', top + 'px');

        if (loaderPanel) {
            loaderPanel.style.maxWidth = Math.max(210, width - 48) + 'px';
        }
    }

    function show(message, delay) {
        var hostLoader = getFrameHostLoader();
        if (hostLoader) {
            hostLoader.show(message || 'Procesando...');
            return;
        }

        clearTimeout(showTimer);
        showTimer = setTimeout(function () {
            var element = ensureLoader();
            if (loaderText && message) {
                loaderText.textContent = message;
            }
            updateLoaderPosition();
            visible = true;
            element.classList.add('is-visible');
            element.setAttribute('aria-hidden', 'false');
            if (document.body) {
                document.body.classList.add('app-is-loading');
            }
        }, typeof delay === 'number' ? delay : 80);
    }

    function hide(force) {
        var hostLoader = getFrameHostLoader();
        if (hostLoader) {
            hostLoader.hide();
            return;
        }

        if (!force && activeRequests > 0) {
            return;
        }

        clearTimeout(showTimer);
        if (!loaderElement || !visible) {
            return;
        }

        visible = false;
        loaderElement.classList.remove('is-visible');
        loaderElement.setAttribute('aria-hidden', 'true');
        if (document.body) {
            document.body.classList.remove('app-is-loading');
        }
    }

    function beginRequest(message) {
        var hostLoader = getFrameHostLoader();
        if (hostLoader) {
            hostLoader.begin(message || 'Procesando...');
            return;
        }

        activeRequests += 1;
        show(message || 'Procesando...', 120);
    }

    function endRequest() {
        var hostLoader = getFrameHostLoader();
        if (hostLoader) {
            hostLoader.end();
            return;
        }

        activeRequests = Math.max(0, activeRequests - 1);
        if (activeRequests === 0) {
            hide(true);
        }
    }

    function closest(element, selector) {
        while (element && element !== document) {
            if (element.matches && element.matches(selector)) {
                return element;
            }
            element = element.parentNode;
        }
        return null;
    }

    function hasModifiedClick(event) {
        return event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey;
    }

    function markUserAction(event) {
        if (event && event.isTrusted === false) {
            return;
        }

        userActionUntil = new Date().getTime() + userActionWindowMs;
    }

    function hasRecentUserAction() {
        return new Date().getTime() <= userActionUntil;
    }

    function shouldTrackUrl(url) {
        if (!url) {
            return false;
        }

        var normalized = String(url).split(/[?#]/)[0].toLowerCase();
        // Los avisos automáticos siguen consultándose sin bloquear el trabajo del usuario.
        if ((/\/revisionventas\.ashx$/.test(normalized) && /[?&]accion=avisos(?:&|$)/i.test(String(url)))
            || /\/(?:workerfinalizacion\.ashx|home\/(?:getmessagecount|getalertaspendientes|obteneragendatimbrado|obtenerestadoasistenciahoy))\/?$/.test(normalized)) {
            return false;
        }
        return normalized.indexOf('/content/app-loader.css') < 0
            && normalized.indexOf('/scripts/app-loader.js') < 0
            && !/\.(css|js|png|jpg|jpeg|gif|svg|ico|woff|woff2|ttf|eot|map)$/i.test(normalized);
    }

    function shouldTrackLink(link) {
        var href = link.getAttribute('href');
        var target = link.getAttribute('target');

        if (!href || href.charAt(0) === '#' || link.hasAttribute('download')) {
            return false;
        }

        if (target && target.toLowerCase() !== '_self') {
            return false;
        }

        var id = (link.id || '').toLowerCase();
        var txt = (link.innerText || link.textContent || '').trim().toLowerCase();
        if (id.indexOf('descargar') >= 0 || txt.indexOf('descargar') >= 0) {
            return false;
        }

        return !/^(javascript:|mailto:|tel:)/i.test(href);
    }

    function attachPageRequestManager() {
        if (!window.Sys || !Sys.WebForms || !Sys.WebForms.PageRequestManager) {
            return;
        }

        var manager = Sys.WebForms.PageRequestManager.getInstance();
        if (!manager || manager._appLoaderAttached) {
            return;
        }

        manager._appLoaderAttached = true;
        manager._appLoaderTrackedRequests = 0;
        manager.add_beginRequest(function () {
            if (hasRecentUserAction()) {
                manager._appLoaderTrackedRequests += 1;
                beginRequest('Procesando...');
            }
        });
        manager.add_endRequest(function () {
            if (manager._appLoaderTrackedRequests > 0) {
                manager._appLoaderTrackedRequests -= 1;
                endRequest();
            }
        });
    }

    function wrapPostBack() {
        if (typeof window.__doPostBack === 'function' && !window.__doPostBack._appLoaderWrapped) {
            var originalPostBack = window.__doPostBack;
            window.__doPostBack = function (eventTarget, eventArgument) {
                var targetStr = String(eventTarget || '').toLowerCase();
                if (targetStr.indexOf('descargar') >= 0) {
                    setTimeout(function () {
                        if (window.AppGlobalLoader) {
                            window.AppGlobalLoader.hide();
                        }
                    }, 500);
                } else if (hasRecentUserAction()) {
                    show('Procesando...', 0);
                }
                return originalPostBack.apply(this, arguments);
            };
            window.__doPostBack._appLoaderWrapped = true;
        }

        if (window.HTMLFormElement && HTMLFormElement.prototype.submit && !HTMLFormElement.prototype.submit._appLoaderWrapped) {
            var originalSubmit = HTMLFormElement.prototype.submit;
            HTMLFormElement.prototype.submit = function () {
                if (hasRecentUserAction()) {
                    show('Procesando...', 0);
                }
                return originalSubmit.apply(this, arguments);
            };
            HTMLFormElement.prototype.submit._appLoaderWrapped = true;
        }
    }

    function patchNetworkRequests() {
        if (window.XMLHttpRequest && !XMLHttpRequest.prototype._appLoaderWrapped) {
            var originalOpen = XMLHttpRequest.prototype.open;
            var originalSend = XMLHttpRequest.prototype.send;

            XMLHttpRequest.prototype.open = function (method, url) {
                this._appLoaderUrl = url;
                return originalOpen.apply(this, arguments);
            };

            XMLHttpRequest.prototype.send = function () {
                var track = shouldTrackUrl(this._appLoaderUrl) && hasRecentUserAction();
                if (track) {
                    this._appLoaderTracked = true;
                    beginRequest('Procesando...');
                    this.addEventListener('loadend', endRequest);
                }
                try {
                    return originalSend.apply(this, arguments);
                } catch (error) {
                    if (track && this._appLoaderTracked) {
                        this._appLoaderTracked = false;
                        endRequest();
                    }
                    throw error;
                }
            };

            XMLHttpRequest.prototype._appLoaderWrapped = true;
        }

        if (window.fetch && !window.fetch._appLoaderWrapped) {
            var originalFetch = window.fetch;
            window.fetch = function (input) {
                var url = typeof input === 'string' ? input : input && input.url;
                var track = shouldTrackUrl(url) && hasRecentUserAction();

                if (track) {
                    beginRequest('Procesando...');
                }

                return originalFetch.apply(this, arguments).then(function (response) {
                    if (track) {
                        endRequest();
                    }
                    return response;
                }, function (error) {
                    if (track) {
                        endRequest();
                    }
                    throw error;
                });
            };
            window.fetch._appLoaderWrapped = true;
        }
    }

    function bindDomEvents() {
        document.addEventListener('pointerdown', markUserAction, true);
        document.addEventListener('keydown', markUserAction, true);
        document.addEventListener('change', markUserAction, true);

        document.addEventListener('submit', function (event) {
            markUserAction(event);
            setTimeout(function () {
                if (!event.defaultPrevented && hasRecentUserAction()) {
                    show('Procesando...', 0);
                }
            }, 0);
        }, false);

        document.addEventListener('click', function (event) {
            markUserAction(event);

            if (event.defaultPrevented || hasModifiedClick(event)) {
                return;
            }

            var link = closest(event.target, 'a');
            if (link && shouldTrackLink(link)) {
                setTimeout(function () {
                    if (!event.defaultPrevented && hasRecentUserAction()) {
                        show('Cargando...', 80);
                        setTimeout(function () {
                            if (window.AppGlobalLoader && !activeRequests) {
                                window.AppGlobalLoader.hide();
                            }
                        }, 8000);
                    }
                }, 0);
            }
        }, true);

        window.addEventListener('beforeunload', function () {
            if (hasRecentUserAction()) {
                show('Cargando...', 0);
                setTimeout(function () {
                    if (window.AppGlobalLoader && !activeRequests) {
                        window.AppGlobalLoader.hide();
                    }
                }, 5000);
            }
        });

        window.addEventListener('focus', function () {
            setTimeout(function () {
                if (window.AppGlobalLoader && !activeRequests) {
                    window.AppGlobalLoader.hide();
                }
            }, 300);
        });

        document.addEventListener('click', function (event) {
            var closeBtn = closest(event.target, '.app-dialog-close, [data-hc-cerrar], .fe-invoice-close, .fe-observation-close, [aria-label="Cerrar"], [aria-label="Cerrar formulario"]');
            if (closeBtn) {
                setTimeout(function () {
                    if (window.AppGlobalLoader) {
                        window.AppGlobalLoader.hide();
                    }
                }, 50);
            }
        }, true);

        window.addEventListener('load', function () {
            activeRequests = 0;
            hide(true);
        });

        window.addEventListener('pageshow', function () {
            activeRequests = 0;
            hide(true);
        });

        window.addEventListener('scroll', updateLoaderPosition, true);
        window.addEventListener('resize', updateLoaderPosition);
        if (window.visualViewport) {
            window.visualViewport.addEventListener('scroll', updateLoaderPosition);
            window.visualViewport.addEventListener('resize', updateLoaderPosition);
        }
    }

    window.AppGlobalLoader = {
        show: function (message) {
            show(message || 'Procesando...', 0);
        },
        hide: function () {
            activeRequests = 0;
            hide(true);
        },
        begin: beginRequest,
        end: endRequest
    };

    function init() {
        ensureLoader();
        updateLoaderPosition();
        attachPageRequestManager();
        wrapPostBack();
        patchNetworkRequests();
        bindDomEvents();

        var hostLoader = getFrameHostLoader();
        if (hostLoader) {
            hostLoader.hide();
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})(window, document);

(function (window, document) {
    'use strict';

    function isSeguimientoPage() {
        return /\/GestionTributaria\/Seguimiento\.aspx$/i.test(window.location.pathname);
    }

    function endpoint() {
        return window.location.pathname.replace(/Seguimiento\.aspx$/i, 'SeguimientoActivo.ashx');
    }

    function getProcesoSec(row) {
        if (!row || !row.cells || row.cells.length === 0) return 0;
        var match = (row.cells[0].textContent || '').match(/TRM-(\d+)/i);
        return match ? parseInt(match[1], 10) : 0;
    }

    function addStyle() {
        if (document.getElementById('st-activo-style')) return;
        var style = document.createElement('style');
        style.id = 'st-activo-style';
        style.textContent =
            '.st-active-toggle{margin-left:6px;min-height:34px;padding:0 10px;border:1px solid #d4a6a1;border-radius:8px;background:#fff;color:#9a4038;font-size:11px;font-weight:800;cursor:pointer}' +
            '.st-active-toggle:hover{background:#fff5f4}' +
            '.st-active-toggle.is-inactive{border-color:#a9c7b4;color:#2d7048;background:#f5fbf7}' +
            '.st-active-toggle:disabled{opacity:.55;cursor:wait}';
        document.head.appendChild(style);
    }

    function showMessage(message) {
        var labels = document.querySelectorAll('[id$="lblMensaje"]');
        if (labels.length) labels[0].textContent = message || '';
    }

    function postToggle(sec, button) {
        if (!sec || !button) return;
        var currentInactive = button.classList.contains('is-inactive');
        var actionText = currentInactive ? 'reactivar' : 'desactivar';
        if (!window.confirm('¿Desea ' + actionText + ' este trámite?')) return;

        button.disabled = true;
        var body = 'sec=' + encodeURIComponent(sec);

        window.fetch(endpoint(), {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
            credentials: 'same-origin',
            body: body
        }).then(function (response) {
            return response.json().then(function (data) {
                if (!response.ok || !data || !data.ok) {
                    throw new Error(data && data.mensaje ? data.mensaje : 'No se pudo actualizar el trámite.');
                }
                return data;
            });
        }).then(function (data) {
            showMessage(data.mensaje);
            window.location.reload();
        }).catch(function (error) {
            button.disabled = false;
            showMessage(error.message || 'No se pudo actualizar el trámite.');
        });
    }

    function installButtons(statuses) {
        addStyle();
        var rows = document.querySelectorAll('.st-grid tbody tr');
        for (var i = 0; i < rows.length; i += 1) {
            var row = rows[i];
            var sec = getProcesoSec(row);
            if (!sec || !row.cells || row.cells.length === 0) continue;
            if (row.querySelector('.st-active-toggle')) continue;

            var active = statuses.hasOwnProperty(sec) ? statuses[sec] : true;
            var cell = row.cells[row.cells.length - 1];
            var button = document.createElement('button');
            button.type = 'button';
            button.className = 'st-active-toggle' + (active ? '' : ' is-inactive');
            button.textContent = active ? 'Desactivar' : 'Reactivar';
            button.title = active
                ? 'El Worker ignorará este trámite mientras permanezca desactivado.'
                : 'El Worker volverá a incluir este trámite en próximas revisiones.';
            button.setAttribute('data-sec', String(sec));
            button.addEventListener('click', (function (recordSec, control) {
                return function () { postToggle(recordSec, control); };
            })(sec, button));
            cell.appendChild(button);
        }
    }

    function loadStatuses() {
        if (!isSeguimientoPage() || typeof window.fetch !== 'function') return;
        window.fetch(endpoint(), { credentials: 'same-origin' })
            .then(function (response) { return response.json(); })
            .then(function (data) {
                if (!data || !data.ok || !data.items) return;
                var statuses = {};
                for (var i = 0; i < data.items.length; i += 1) {
                    statuses[data.items[i].sec] = !!data.items[i].activo;
                }
                installButtons(statuses);
            })
            .catch(function () { });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', loadStatuses);
    } else {
        loadStatuses();
    }

    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        try {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(loadStatuses);
        } catch (ignore) { }
    }
})(window, document);
