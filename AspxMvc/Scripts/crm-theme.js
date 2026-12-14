/* ==========================================================================
   CRM NÚMEROS — CONTROLADOR GLOBAL DE TEMA (CLARO / OSCURO)
   Archivo: Scripts/crm-theme.js
   Gestiona estado, persistencia segura en localStorage, sincronización con
   iframes/modales, adaptación de gráficos Chart.js y accesibilidad del selector.
   ========================================================================== */
(function (window, document) {
    'use strict';

    var STORAGE_KEY = 'crm-theme';
    var DEFAULT_THEME = 'light';
    var memoryTheme = null;

    function normalizeTheme(value) {
        return value === 'dark' ? 'dark' : 'light';
    }

    function readStoredTheme() {
        try {
            var stored = window.localStorage.getItem(STORAGE_KEY);
            if (stored === 'dark' || stored === 'light') {
                return stored;
            }
        } catch (e) { }

        try {
            if (window.top && window.top !== window && window.top.document && window.top.document.documentElement) {
                var topTheme = window.top.document.documentElement.getAttribute('data-theme');
                if (topTheme === 'dark' || topTheme === 'light') {
                    return topTheme;
                }
            }
        } catch (e) { }

        if (memoryTheme === 'dark' || memoryTheme === 'light') {
            return memoryTheme;
        }

        var currentAttr = document.documentElement ? document.documentElement.getAttribute('data-theme') : null;
        return normalizeTheme(currentAttr || DEFAULT_THEME);
    }

    function writeStoredTheme(theme) {
        var normalized = normalizeTheme(theme);
        memoryTheme = normalized;
        try {
            window.localStorage.setItem(STORAGE_KEY, normalized);
        } catch (e) { }
    }

    function updateToggleButtons(doc, theme) {
        if (!doc) return;
        var isDark = theme === 'dark';
        var label = isDark ? 'Activar modo claro' : 'Activar modo oscuro';
        var buttons = doc.querySelectorAll('[data-theme-toggle], #btnThemeToggle');
        for (var i = 0; i < buttons.length; i++) {
            var btn = buttons[i];
            btn.setAttribute('title', label);
            btn.setAttribute('aria-label', label);
            btn.setAttribute('aria-pressed', isDark ? 'true' : 'false');
            btn.setAttribute('data-theme-state', theme);
        }
    }

    function applyThemeToSingleChart(chart, theme) {
        if (!chart || !chart.options) return;
        var isDark = theme === 'dark';
        var textColor = isDark ? '#F1F5F9' : '#334155';
        var tickColor = isDark ? '#B8C4D3' : '#64748B';
        var gridColor = isDark ? 'rgba(148, 163, 184, 0.24)' : '#E2E8F0';
        var segmentBorderColor = isDark ? '#202C3A' : '#FFFFFF';

        if (chart.options.scales) {
            var axes = Object.keys(chart.options.scales);
            for (var a = 0; a < axes.length; a++) {
                var axis = chart.options.scales[axes[a]];
                if (!axis) continue;
                if (axis.ticks) {
                    axis.ticks.color = tickColor;
                    axis.ticks.backdropColor = 'transparent';
                }
                if (axis.grid) {
                    axis.grid.color = gridColor;
                }
                if (axis.angleLines) {
                    axis.angleLines.color = gridColor;
                }
                if (axis.pointLabels) {
                    axis.pointLabels.color = textColor;
                }
                if (axis.border) {
                    axis.border.color = gridColor;
                }
                if (axis.title) {
                    axis.title.color = textColor;
                }
            }
        }

        if (chart.options.plugins) {
            if (chart.options.plugins.legend && chart.options.plugins.legend.labels) {
                chart.options.plugins.legend.labels.color = textColor;
            }
            if (chart.options.plugins.title) {
                chart.options.plugins.title.color = textColor;
            }
        }

        var chartType = (chart.config && chart.config.type) || chart.options.type || '';
        if (chart.data && Array.isArray(chart.data.datasets)) {
            for (var d = 0; d < chart.data.datasets.length; d++) {
                var ds = chart.data.datasets[d];
                if (!ds) continue;
                if (chartType === 'doughnut' || chartType === 'pie' || chartType === 'polarArea') {
                    if (typeof ds.borderColor === 'string') {
                        var bc = ds.borderColor.toLowerCase();
                        if (bc === '#fff' || bc === '#ffffff' || bc === 'white' || bc === '#202c3a') {
                            ds.borderColor = segmentBorderColor;
                        }
                    }
                    if (Array.isArray(ds.backgroundColor) && ds.backgroundColor.length === 1) {
                        var bg0 = String(ds.backgroundColor[0] || '').toLowerCase();
                        if (bg0 === '#e2e8f0' || bg0 === '#334155') {
                            ds.backgroundColor[0] = isDark ? '#334155' : '#e2e8f0';
                        }
                    }
                }
            }
        }
    }

    function collectChartsInWindow(win) {
        var list = [];
        function addChart(c) {
            if (c && c.options && list.indexOf(c) === -1) {
                list.push(c);
            }
        }

        try {
            if (win.principalDashboardCharts) {
                var pKeys = Object.keys(win.principalDashboardCharts);
                for (var i = 0; i < pKeys.length; i++) addChart(win.principalDashboardCharts[pKeys[i]]);
            }
            if (win.rrhhCharts) {
                var rKeys = Object.keys(win.rrhhCharts);
                for (var j = 0; j < rKeys.length; j++) addChart(win.rrhhCharts[rKeys[j]]);
            }
            if (win.Chart && win.Chart.instances) {
                var iKeys = Object.keys(win.Chart.instances);
                for (var k = 0; k < iKeys.length; k++) addChart(win.Chart.instances[iKeys[k]]);
            }
            if (win.Chart && typeof win.Chart.getChart === 'function' && win.document) {
                var canvases = win.document.querySelectorAll('canvas');
                for (var c = 0; c < canvases.length; c++) {
                    addChart(win.Chart.getChart(canvases[c]));
                }
            }
        } catch (e) { }

        return list;
    }

    function ensureChartPluginRegistered(win) {
        try {
            if (!win || !win.Chart || typeof win.Chart.register !== 'function' || win.Chart._crmThemePluginRegistered) {
                return;
            }
            win.Chart._crmThemePluginRegistered = true;
            win.Chart.register({
                id: 'crmDarkThemeAdapter',
                beforeUpdate: function (chart) {
                    try {
                        applyThemeToSingleChart(chart, readStoredTheme());
                    } catch (e) { }
                }
            });
        } catch (e) { }
    }

    function updateChartsForTheme(win, theme) {
        if (!win) return;
        try {
            var isDark = theme === 'dark';
            var textColor = isDark ? '#F1F5F9' : '#334155';
            var gridColor = isDark ? 'rgba(148, 163, 184, 0.24)' : '#E2E8F0';

            ensureChartPluginRegistered(win);

            if (win.Chart && win.Chart.defaults) {
                win.Chart.defaults.color = textColor;
                if (win.Chart.defaults.scale && win.Chart.defaults.scale.grid) {
                    win.Chart.defaults.scale.grid.color = gridColor;
                }
            }

            var charts = collectChartsInWindow(win);
            for (var i = 0; i < charts.length; i++) {
                var chart = charts[i];
                applyThemeToSingleChart(chart, theme);
                if (typeof chart.update === 'function') {
                    chart.update('none');
                }
            }
        } catch (e) { }
    }

    function ensureDarkStylesheetInDoc(doc) {
        if (!doc || !doc.head) return;
        var links = doc.querySelectorAll('link[rel="stylesheet"]');
        for (var i = 0; i < links.length; i++) {
            var href = (links[i].getAttribute('href') || '').toLowerCase();
            if (href.indexOf('crm-dark-theme.css') >= 0) {
                return;
            }
        }
        var currentLink = document.querySelector('link[href*="crm-dark-theme.css"]');
        var cssHref = currentLink ? currentLink.href : '/Content/crm-dark-theme.css?v=20261118-v2';
        var link = doc.createElement('link');
        link.rel = 'stylesheet';
        link.href = cssHref;
        doc.head.appendChild(link);
    }

    function syncChildIframes(win, theme) {
        if (!win || !win.document) return;
        var iframes = win.document.querySelectorAll('iframe');
        for (var i = 0; i < iframes.length; i++) {
            var frame = iframes[i];
            try {
                var childWin = frame.contentWindow;
                var childDoc = frame.contentDocument || (childWin && childWin.document);
                if (!childDoc || !childDoc.documentElement) continue;

                ensureDarkStylesheetInDoc(childDoc);

                if (childWin && childWin.CrmTheme && typeof childWin.CrmTheme.applyTheme === 'function') {
                    childWin.CrmTheme.applyTheme(theme, { skipTop: true });
                } else {
                    childDoc.documentElement.setAttribute('data-theme', theme);
                    childDoc.documentElement.style.colorScheme = theme;
                    if (childDoc.body) {
                        childDoc.body.setAttribute('data-theme', theme);
                    }
                    updateToggleButtons(childDoc, theme);
                    updateChartsForTheme(childWin, theme);
                    syncChildIframes(childWin, theme);
                }
            } catch (e) { }
        }
    }

    function applyTheme(theme, options) {
        var normalized = normalizeTheme(theme);
        options = options || {};
        memoryTheme = normalized;
        var effectiveTheme = window.LegalPalette ? window.LegalPalette.apply(normalized) : normalized;

        if (document.documentElement) {
            document.documentElement.setAttribute('data-theme', effectiveTheme);
            document.documentElement.style.colorScheme = effectiveTheme;
        }
        if (document.body) {
            document.body.setAttribute('data-theme', effectiveTheme);
        }

        updateToggleButtons(document, effectiveTheme);
        updateChartsForTheme(window, effectiveTheme);
        syncChildIframes(window, normalized);

        return normalized;
    }

    function setTheme(theme) {
        var normalized = normalizeTheme(theme);
        writeStoredTheme(normalized);

        try {
            if (window.top && window.top !== window && window.top.CrmTheme && typeof window.top.CrmTheme.applyTheme === 'function') {
                window.top.CrmTheme.applyTheme(normalized);
                return normalized;
            }
        } catch (e) { }

        return applyTheme(normalized);
    }

    function toggleTheme() {
        if (window.LegalPalette) return window.LegalPalette.toggle();
        var current = readStoredTheme();
        var next = current === 'dark' ? 'light' : 'dark';
        return setTheme(next);
    }

    function bindIframeLoadListeners(root) {
        if (!root || !root.querySelectorAll) return;
        var iframes = root.querySelectorAll('iframe');
        for (var i = 0; i < iframes.length; i++) {
            var frame = iframes[i];
            if (frame.getAttribute('data-crm-theme-bound') === '1') continue;
            frame.setAttribute('data-crm-theme-bound', '1');
            frame.addEventListener('load', function () {
                syncChildIframes(window, readStoredTheme());
            });
        }
    }

    function scheduleChartAndIframeRefresh() {
        var delays = [0, 90, 280];
        for (var i = 0; i < delays.length; i++) {
            (function (delay) {
                window.setTimeout(function () {
                    var current = readStoredTheme();
                    updateChartsForTheme(window, document.documentElement.getAttribute('data-theme'));
                    syncChildIframes(window, current);
                }, delay);
            })(delays[i]);
        }
    }

    function init() {
        var activeTheme = readStoredTheme();
        applyTheme(activeTheme);
        bindIframeLoadListeners(document);
        scheduleChartAndIframeRefresh();

        if (window.MutationObserver && document.body) {
            try {
                var observer = new MutationObserver(function (mutations) {
                    var needsSync = false;
                    for (var i = 0; i < mutations.length; i++) {
                        var added = mutations[i].addedNodes;
                        for (var j = 0; j < added.length; j++) {
                            var node = added[j];
                            if (!node || node.nodeType !== 1) continue;
                            if (node.tagName === 'IFRAME' || node.tagName === 'CANVAS' || (node.querySelector && node.querySelector('iframe, canvas, [data-theme-toggle], #btnThemeToggle'))) {
                                needsSync = true;
                                break;
                            }
                        }
                        if (needsSync) break;
                    }
                    if (needsSync) {
                        var current = readStoredTheme();
                        var effectiveTheme = document.documentElement.getAttribute('data-theme');
                        updateToggleButtons(document, effectiveTheme);
                        bindIframeLoadListeners(document);
                        updateChartsForTheme(window, effectiveTheme);
                        syncChildIframes(window, current);
                    }
                });
                observer.observe(document.body, { childList: true, subtree: true });
            } catch (e) { }
        }

        if (window.Sys && window.Sys.Application && typeof window.Sys.Application.add_load === 'function') {
            try {
                window.Sys.Application.add_load(function () {
                    var current = readStoredTheme();
                    applyTheme(current);
                    bindIframeLoadListeners(document);
                    scheduleChartAndIframeRefresh();
                });
            } catch (e) { }
        }

        if (window.Sys && window.Sys.WebForms && window.Sys.WebForms.PageRequestManager) {
            try {
                window.Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    var current = readStoredTheme();
                    applyTheme(current);
                    bindIframeLoadListeners(document);
                    scheduleChartAndIframeRefresh();
                });
            } catch (e) { }
        }
    }

    // Aplicar inmediatamente antes del renderizado del body para evitar FOUC
    applyTheme(readStoredTheme());

    document.addEventListener('click', function (event) {
        var target = event.target;
        while (target && target !== document) {
            if (target.hasAttribute && (target.hasAttribute('data-theme-toggle') || target.id === 'btnThemeToggle')) {
                event.preventDefault();
                toggleTheme();
                return;
            }
            target = target.parentNode;
        }
    });

    window.addEventListener('storage', function (event) {
        if (!event || event.key === STORAGE_KEY || event.key === null) {
            applyTheme(readStoredTheme());
        }
    });

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }

    window.addEventListener('load', function () {
        applyTheme(readStoredTheme());
        bindIframeLoadListeners(document);
        scheduleChartAndIframeRefresh();
    });

    window.CrmTheme = {
        getTheme: readStoredTheme,
        setTheme: setTheme,
        toggleTheme: toggleTheme,
        applyTheme: applyTheme,
        refreshCharts: function () { updateChartsForTheme(window, document.documentElement.getAttribute('data-theme')); }
    };
})(window, document);
