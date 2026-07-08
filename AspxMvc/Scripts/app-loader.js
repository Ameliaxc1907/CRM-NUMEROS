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

        var normalized = String(url).split('?')[0].toLowerCase();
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
            window.__doPostBack = function () {
                if (hasRecentUserAction()) {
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
                    }
                }, 0);
            }
        }, true);

        window.addEventListener('beforeunload', function () {
            if (hasRecentUserAction()) {
                show('Cargando...', 0);
            }
        });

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
