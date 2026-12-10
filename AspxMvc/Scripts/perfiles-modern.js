/* ============================================================================
   Perfiles · mejora progresiva de presentación del árbol de permisos.

   No modifica valores, eventos ni el envío del formulario: únicamente agrega
   clases, iconos y atributos de accesibilidad a los controles ya renderizados
   por ASP.NET (TreeView + checkboxes nativos).
   ============================================================================ */
(function () {
    'use strict';

    var SVG_OPEN = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">';
    var SVG_CLOSE = '</svg>';

    var ICONS = {
        cart: '<circle cx="8" cy="21" r="1"/><circle cx="19" cy="21" r="1"/><path d="M2.05 2.05h2l2.66 12.42a2 2 0 0 0 2 1.58h9.78a2 2 0 0 0 1.95-1.57l1.65-7.43H5.12"/>',
        users: '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>',
        wallet: '<path d="M19 7V4a1 1 0 0 0-1-1H5a2 2 0 0 0 0 4h15a1 1 0 0 1 1 1v4h-3a2 2 0 0 0 0 4h3v4a1 1 0 0 1-1 1H5a2 2 0 0 1-2-2V5"/><path d="M18 12a2 2 0 0 0 0 4h4v-4Z"/>',
        chart: '<path d="M3 3v16a2 2 0 0 0 2 2h16"/><path d="M18 17V9"/><path d="M13 17V5"/><path d="M8 17v-3"/>',
        settings: '<path d="M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.08a2 2 0 0 1-1-1.74v-.5a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2z"/><circle cx="12" cy="12" r="3"/>',
        calendar: '<path d="M8 2v4"/><path d="M16 2v4"/><rect width="18" height="18" x="3" y="4" rx="2"/><path d="M3 10h18"/>',
        grid: '<rect width="7" height="7" x="3" y="3" rx="1"/><rect width="7" height="7" x="14" y="3" rx="1"/><rect width="7" height="7" x="14" y="14" rx="1"/><rect width="7" height="7" x="3" y="14" rx="1"/>'
    };

    var MODULE_ICON = {
        'VENTAS': 'cart',
        'COTIZACIONES': 'cart',
        'RENOVACIONES': 'cart',
        'VENTAS DEVUELTAS': 'cart',
        'NEGOCIACIONES': 'cart',
        'LIQUIDACIONES': 'cart',
        'SERVICIOS': 'cart',
        'CLIENTES': 'users',
        'USUARIOS': 'users',
        'ATENCION CLIENTE': 'users',
        'EXPERTICIA AL CLIENTE': 'users',
        'FICHA PERSONAL': 'users',
        'VESTIMENTA': 'users',
        'CLIENTE 360': 'users',
        'COBRANZA': 'wallet',
        'CONTABILIDAD': 'wallet',
        'ROL DE PAGOS': 'wallet',
        'MULTAS': 'wallet',
        'ANALISIS': 'chart',
        'DASHBOARD': 'chart',
        'REPORTES': 'chart',
        'SRI': 'settings',
        'SISTEMA': 'settings',
        'CRM': 'settings',
        'CONFIGURAR ESPACIO': 'settings',
        'HISTORIAL DEVUELTAS': 'settings',
        'HORARIOS': 'calendar',
        'VACACIONES': 'calendar',
        'EVENTOS': 'calendar',
        'PENDIENTES COORDINADOR': 'calendar',
        'NOVEDADES': 'grid'
    };

    var observed = false;
    var scheduled = false;
    var boundHosts = typeof WeakSet === 'function' ? new WeakSet() : null;

    function normalize(value) {
        value = String(value || '').replace(/\s+/g, ' ').trim().toUpperCase();
        if (value.normalize) {
            value = value.normalize('NFD').replace(/[\u0300-\u036f]/g, '');
        }
        return value;
    }

    function iconMarkup(name) {
        var key = MODULE_ICON[normalize(name)] || 'grid';
        return SVG_OPEN + ICONS[key] + SVG_CLOSE;
    }

    function nodeLabelOf(cell) {
        return cell.querySelector('a[href^="javascript:__doPostBack"]');
    }

    function nodeCheckboxOf(cell) {
        return cell.querySelector('input[type="checkbox"]');
    }

    function depthOf(element, root) {
        var depth = 0;
        var current = element;
        while (current && current !== root) {
            if (current.id && /Nodes$/.test(current.id)) {
                depth += 1;
            }
            current = current.parentElement;
        }
        return depth;
    }

    // El argumento del postback del nodo codifica la ruta: s1, s1\6, s1\6\9...
    function depthFromHref(label) {
        var href = label.getAttribute('href') || '';
        var match = href.match(/'s([^']+)'/);
        if (!match) {
            return null;
        }
        return match[1].split(/\\+/).length - 1;
    }

    function refreshRows(host) {
        var tree = host.querySelector('.pf-tree');
        if (!tree) {
            return;
        }
        var boxes = tree.querySelectorAll('input[type="checkbox"]');
        for (var i = 0; i < boxes.length; i += 1) {
            var cell = boxes[i].closest ? boxes[i].closest('td') : null;
            if (cell) {
                syncRow(cell);
            }
        }
        updateCount(host);
    }

    function syncRow(cell) {
        var checkbox = nodeCheckboxOf(cell);
        var row = cell.parentElement;
        if (!checkbox || !row) {
            return;
        }
        if (checkbox.checked) {
            row.classList.add('pf-row-checked');
        } else {
            row.classList.remove('pf-row-checked');
        }
    }

    function syncToggle(link) {
        var nodes = document.getElementById(link.id + 'Nodes');
        if (!nodes) {
            return;
        }
        var expanded = nodes.style.display !== 'none';
        var row = link.parentElement ? link.parentElement.parentElement : null;
        var label = row ? nodeLabelOf(row) : null;
        var text = label ? label.textContent.trim() : '';
        link.setAttribute('data-pf-expanded', expanded ? 'true' : 'false');
        link.setAttribute('aria-expanded', expanded ? 'true' : 'false');
        if (text) {
            var action = expanded ? 'Contraer ' : 'Expandir ';
            link.setAttribute('aria-label', action + text);
            link.setAttribute('title', action + text);
        }
    }

    function updateCount(host) {
        var tree = host.querySelector('.pf-tree');
        var counter = document.getElementById('pfTreeCount');
        if (!tree || !counter) {
            return;
        }
        var boxes = tree.querySelectorAll('input[type="checkbox"]');
        var checked = 0;
        for (var i = 0; i < boxes.length; i += 1) {
            if (boxes[i].checked) {
                checked += 1;
            }
        }
        var text = checked + ' de ' + boxes.length + ' asignados';
        if (counter.textContent !== text) {
            counter.textContent = text;
        }
    }

    function enhance() {
        var page = document.getElementById('pfProfilesPage');
        if (!page) {
            return;
        }
        var host = document.getElementById('pfTreeHost');
        if (!host) {
            return;
        }
        var tree = host.querySelector('.pf-tree');
        if (!tree) {
            return;
        }

        var boxes = tree.querySelectorAll('input[type="checkbox"]');
        for (var i = 0; i < boxes.length; i += 1) {
            var checkbox = boxes[i];
            var cell = checkbox.closest ? checkbox.closest('td') : null;
            if (!cell) {
                continue;
            }
            var label = nodeLabelOf(cell);
            if (!label) {
                continue;
            }

            var depth = depthFromHref(label);
            if (depth === null) {
                depth = depthOf(cell, tree);
            }
            cell.classList.add('pf-node-cell');
            cell.setAttribute('data-pf-depth', String(depth));
            label.setAttribute('data-pf-depth', String(depth));
            checkbox.classList.add('pf-checkbox');

            if (!checkbox.getAttribute('aria-label')) {
                checkbox.setAttribute('aria-label', label.textContent.trim());
            }

            if (depth === 0 && !label.querySelector('.pf-node-icon')) {
                var icon = document.createElement('span');
                icon.className = 'pf-node-icon';
                icon.setAttribute('aria-hidden', 'true');
                icon.innerHTML = iconMarkup(label.textContent);
                label.insertBefore(icon, label.firstChild);
            }

            syncRow(cell);
        }

        var toggles = tree.querySelectorAll('a[href*="TreeView_ToggleNode"]');
        for (var j = 0; j < toggles.length; j += 1) {
            var toggle = toggles[j];
            toggle.classList.add('pf-toggle');
            syncToggle(toggle);
        }

        if (!boundHosts || !boundHosts.has(host)) {
            if (boundHosts) {
                boundHosts.add(host);
            }
            host.addEventListener('change', function (event) {
                var target = event.target;
                if (!target || target.type !== 'checkbox') {
                    return;
                }
                var cell = target.closest ? target.closest('td') : null;
                if (cell) {
                    syncRow(cell);
                }
                updateCount(host);
            });

            // La cascada existente del TreeView marca hijos por código y no
            // dispara "change"; se refresca la presentación tras el clic.
            host.addEventListener('click', function (event) {
                var target = event.target;
                if (!target || target.type !== 'checkbox') {
                    return;
                }
                window.setTimeout(function () {
                    refreshRows(host);
                }, 0);
            });

            // El árbol actualiza display:none/block al expandir o contraer.
            // Se observa ese cambio para reflejarlo en aria-expanded y en el chevron.
            if (window.MutationObserver) {
                new MutationObserver(function (mutations) {
                    for (var k = 0; k < mutations.length; k += 1) {
                        var target = mutations[k].target;
                        if (!target || !target.id || !/Nodes$/.test(target.id)) {
                            continue;
                        }
                        var toggle = document.getElementById(target.id.slice(0, -5));
                        if (toggle && toggle.classList.contains('pf-toggle')) {
                            syncToggle(toggle);
                        }
                    }
                }).observe(host, { attributes: true, attributeFilter: ['style'], subtree: true });
            }
        }

        updateCount(host);
    }

    function scheduleEnhance() {
        if (scheduled) {
            return;
        }
        scheduled = true;
        window.setTimeout(function () {
            scheduled = false;
            try {
                enhance();
            } catch (error) {
                if (window.console && window.console.warn) {
                    window.console.warn('Perfiles UI:', error);
                }
            }
        }, 60);
    }

    function start() {
        try {
            enhance();
        } catch (error) {
            if (window.console && window.console.warn) {
                window.console.warn('Perfiles UI:', error);
            }
        }

        if (!observed && window.MutationObserver) {
            observed = true;
            new MutationObserver(scheduleEnhance).observe(document.body, {
                childList: true,
                subtree: true
            });
        }

        if (document.readyState === 'complete' || document.readyState === 'interactive') {
            scheduleEnhance();
        } else {
            document.addEventListener('DOMContentLoaded', scheduleEnhance, { once: true });
        }
        window.addEventListener('load', scheduleEnhance, { once: true });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', start, { once: true });
    } else {
        start();
    }
}());
