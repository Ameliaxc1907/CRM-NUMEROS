(function (window, document) {
    "use strict";

    var VERSION = "3";
    var MENU_SELECTOR = ".custom-side-menu";
    var ACRONYMS = { "API": true, "CRM": true, "IVA": true, "KPI": true, "KPIS": true, "RRHH": true, "SRI": true };
    var ICONS = {
        dashboard: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 13h6V4H4v9Zm0 7h6v-3H4v3Zm10 0h6v-9h-6v9Zm0-16v3h6V4h-6Z" /></svg>',
        sales: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="m4 16 5-5 4 3 7-8" /><path d="M15 6h5v5" /></svg>',
        people: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="9" cy="8" r="3" /><path d="M3.5 20c.5-3.5 2.4-5.2 5.5-5.2s5 1.7 5.5 5.2M16 5.5a3 3 0 0 1 0 5M17.5 14.8c1.8.5 2.8 2.2 3 5.2" /></svg>',
        services: '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="4" y="4" width="6" height="6" rx="1" /><rect x="14" y="4" width="6" height="6" rx="1" /><rect x="4" y="14" width="6" height="6" rx="1" /><rect x="14" y="14" width="6" height="6" rx="1" /></svg>',
        document: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 3h8l4 4v14H6V3Z" /><path d="M14 3v5h5M9 13h6M9 17h4" /></svg>',
        crm: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="7" /><circle cx="12" cy="12" r="2" /><path d="M12 3V1M12 23v-2M3 12H1m22 0h-2" /></svg>',
        orbit: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="3" /><path d="M5.4 5.4c3.7-3.7 10.2-3.2 13.2 1.1 3 4.3 1.4 10.3-3.4 12.5-4.8 2.2-10.5-.2-12-5.2" /><path d="m5 15 .2-4 3.8 1.2" /></svg>',
        tasks: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 5h11M9 12h11M9 19h11M4 5h.01M4 12h.01M4 19h.01" /><path d="m2.5 12 1 1 2-2" /></svg>',
        menu: '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="4" y="4" width="16" height="16" rx="3" /><path d="M8 9h8M8 13h8M8 17h5" /></svg>'
    };

    function directChildren(element, predicate) {
        var result = [];
        if (!element) return result;
        for (var i = 0; i < element.children.length; i++) {
            if (predicate(element.children[i])) result.push(element.children[i]);
        }
        return result;
    }

    function directItems(group) {
        return directChildren(group, function (child) {
            return child.tagName === "LI" && child.classList && child.classList.contains("rmItem");
        });
    }

    function directLink(item) {
        if (!item) return null;
        for (var i = 0; i < item.children.length; i++) {
            var child = item.children[i];
            if (child.tagName === "A" && child.classList &&
                (child.classList.contains("rmLink") || child.classList.contains("rmRootLink"))) {
                return child;
            }
        }
        return null;
    }

    function directPanel(item) {
        if (!item) return null;
        for (var i = 0; i < item.children.length; i++) {
            var child = item.children[i];
            if (!child.classList) continue;
            if (child.classList.contains("rmSlide") || child.classList.contains("rmGroup")) {
                return child;
            }
        }
        return null;
    }

    function groupInside(panel) {
        if (!panel || !panel.classList) return null;
        if (panel.classList.contains("rmGroup")) return panel;
        return panel.querySelector(".rmGroup");
    }

    function normalizePath(value) {
        value = (value || "/").toLowerCase();
        try { value = decodeURIComponent(value); } catch (ignore) { }
        value = value.replace(/\/{2,}/g, "/");
        if (value.length > 1) value = value.replace(/\/$/, "");
        return value;
    }

    function linkIsCurrent(link) {
        if (!link) return false;
        if (link.classList.contains("rmSelected")) return true;

        var raw = (link.getAttribute("href") || "").trim();
        if (!raw || raw === "#" || /^javascript:/i.test(raw)) return false;

        var resolver = document.createElement("a");
        resolver.href = link.href;
        return normalizePath(resolver.pathname) === normalizePath(window.location.pathname);
    }

    function slug(value) {
        value = (value || "seccion").toLowerCase();
        if (value.normalize) value = value.normalize("NFD").replace(/[\u0300-\u036f]/g, "");
        return value.replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "") || "seccion";
    }

    function formatMenuLabel(value) {
        value = (value || "").replace(/\s+/g, " ").trim();
        if (!value || value !== value.toUpperCase()) return value;
        if (ACRONYMS[value]) return value;

        var words = value.toLowerCase().split(/(\s+)/);
        for (var i = 0; i < words.length; i++) {
            if (/^\s+$/.test(words[i])) continue;
            var upper = words[i].toUpperCase();
            if (ACRONYMS[upper]) {
                words[i] = upper;
                continue;
            }
            if (i > 0 && /^(de|del|la|las|el|los|y|o|a|en|para|por)$/.test(words[i])) continue;
            words[i] = words[i].charAt(0).toUpperCase() + words[i].slice(1);
        }
        return words.join("");
    }

    function menuIcon(text, href) {
        var value = ((text || "") + " " + (href || "")).toLowerCase();
        if (/cliente 360|xperticia 360|novedad/.test(value)) return "orbit";
        if (/venta|cotiza|propuesta|pago|cartera|cobranza/.test(value)) return "sales";
        if (/cliente|prospect|contacto|usuario|persona/.test(value)) return "people";
        if (/servicio|orden|producto/.test(value)) return "services";
        if (/crm|oportunidad|referido/.test(value)) return "crm";
        if (/gestion|tramite|tarea|recordatorio|asignacion/.test(value)) return "tasks";
        if (/reporte|consulta|documento|factura|contrato/.test(value)) return "document";
        if (/inicio|dashboard|principal|indicador|kpi/.test(value)) return "dashboard";
        return "menu";
    }

    function directIcon(link) {
        for (var i = 0; i < link.children.length; i++) {
            if (link.children[i].classList && link.children[i].classList.contains("sidebar-nav-icon")) {
                return link.children[i];
            }
        }
        return null;
    }

    function decorateLink(link, text) {
        var label = link.querySelector(".rmText");
        var displayText = formatMenuLabel(text);
        if (label && label.textContent !== displayText) label.textContent = displayText;

        var icon = directIcon(link);
        if (!icon) {
            icon = document.createElement("span");
            icon.setAttribute("aria-hidden", "true");
            link.insertBefore(icon, label || link.firstChild);
        }
        var iconName = menuIcon(displayText, link.getAttribute("href"));
        icon.className = "sidebar-nav-icon sidebar-nav-icon--" + iconName;
        icon.innerHTML = ICONS[iconName] || ICONS.menu;
        return displayText;
    }

    function readState(key) {
        var state = {};
        try {
            var values = JSON.parse(window.sessionStorage.getItem(key) || "[]");
            for (var i = 0; i < values.length; i++) state[values[i]] = true;
        } catch (ignore) { }
        return state;
    }

    function writeState(menu, key) {
        var values = [];
        var expanded = menu.querySelectorAll(".sidebar-nav-branch.is-expanded");
        for (var i = 0; i < expanded.length; i++) {
            var branchKey = expanded[i].getAttribute("data-sidebar-key");
            if (branchKey) values.push(branchKey);
        }
        try { window.sessionStorage.setItem(key, JSON.stringify(values)); } catch (ignore) { }
    }

    function setExpanded(item, expanded) {
        var link = directLink(item);
        var panel = directPanel(item);
        if (!link || !panel) return;

        item.classList.toggle("is-expanded", expanded);
        item.classList.toggle("is-open", expanded);
        link.setAttribute("aria-expanded", expanded ? "true" : "false");
        panel.setAttribute("aria-hidden", expanded ? "false" : "true");

        if (expanded) panel.removeAttribute("hidden");
        else panel.setAttribute("hidden", "hidden");
    }

    function collapseSiblingBranches(item) {
        var parent = item.parentElement;
        if (!parent) return;
        var siblings = directItems(parent);
        for (var i = 0; i < siblings.length; i++) {
            if (siblings[i] !== item && siblings[i].classList.contains("sidebar-nav-branch")) {
                setExpanded(siblings[i], false);
            }
        }
    }

    function prepareGroup(group, level, parentKey, saved, storageKey, menu) {
        var items = directItems(group);
        var containsCurrent = false;

        group.classList.add("sidebar-nav-list", "sidebar-nav-level-" + level);

        for (var i = 0; i < items.length; i++) {
            var item = items[i];
            var link = directLink(item);
            if (!link) continue;

            var text = (link.textContent || "").replace(/\s+/g, " ").trim();
            text = decorateLink(link, text);
            var itemKey = parentKey + "/" + slug(text) + "-" + i;
            var panel = directPanel(item);
            var ownCurrent = linkIsCurrent(link) ||
                item.classList.contains("rmSelected") ||
                item.classList.contains("rmExpanded");

            item.classList.add("sidebar-nav-item", "sidebar-nav-depth-" + level);
            item.setAttribute("data-sidebar-key", itemKey);
            link.classList.add("sidebar-nav-link");
            link.setAttribute("title", text);

            if (panel) {
                var childGroup = groupInside(panel);
                item.classList.add("sidebar-nav-branch");
                link.classList.add("sidebar-nav-toggle");
                link.setAttribute("role", "button");
                panel.classList.add("sidebar-nav-panel");

                var childCurrent = childGroup
                    ? prepareGroup(childGroup, level + 1, itemKey, saved, storageKey, menu)
                    : false;
                var branchCurrent = ownCurrent || childCurrent;
                item.classList.toggle("is-active-branch", branchCurrent);
                setExpanded(item, branchCurrent || saved[itemKey] === true);

                if (link.getAttribute("data-sidebar-handler") !== VERSION) {
                    link.setAttribute("data-sidebar-handler", VERSION);
                    link.addEventListener("click", function (event) {
                        event.preventDefault();
                        event.stopPropagation();
                        if (event.stopImmediatePropagation) event.stopImmediatePropagation();

                        var branch = this.parentElement;
                        var opening = !branch.classList.contains("is-expanded");
                        if (opening) collapseSiblingBranches(branch);
                        setExpanded(branch, opening);
                        writeState(menu, storageKey);
                    }, true);
                }

                containsCurrent = containsCurrent || branchCurrent;
            } else {
                item.classList.add("sidebar-nav-leaf");
                if (ownCurrent) {
                    item.classList.add("is-current");
                    link.setAttribute("aria-current", "page");
                    containsCurrent = true;
                }
            }
        }

        return containsCurrent;
    }

    function firstBranch(group) {
        var items = directItems(group);
        for (var i = 0; i < items.length; i++) {
            if (items[i].classList.contains("sidebar-nav-branch")) return items[i];
        }
        return null;
    }

    function initializeMenu(menu, index) {
        if (!menu) return;
        var root = menu.querySelector(".rmRootGroup");
        if (!root) return;

        if (menu.getAttribute("data-sidebar-nav-ready") === VERSION) return;
        menu.setAttribute("data-sidebar-nav-ready", VERSION);
        menu.removeAttribute("data-dropdown-ready");
        menu.classList.add("sidebar-navigation");

        var moduleClass = "";
        var classes = document.body.className.split(/\s+/);
        for (var i = 0; i < classes.length; i++) {
            if (classes[i].indexOf("module-") === 0) moduleClass = classes[i];
        }

        var storageKey = "crm-sidebar-v2:" + (moduleClass || "general") + ":" + index;
        var saved = readState(storageKey);
        var hasSaved = false;
        for (var savedKey in saved) {
            if (Object.prototype.hasOwnProperty.call(saved, savedKey)) {
                hasSaved = true;
                break;
            }
        }

        var hasCurrent = prepareGroup(root, 0, "menu-" + index, saved, storageKey, menu);
        if (!hasCurrent && !hasSaved) {
            var initial = firstBranch(root);
            if (initial) setExpanded(initial, true);
        }

        root.classList.add("sidebar-nav-root");
    }

    function initializeAll() {
        var menus = document.querySelectorAll(MENU_SELECTOR);
        for (var i = 0; i < menus.length; i++) initializeMenu(menus[i], i);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initializeAll);
    } else {
        initializeAll();
    }
    window.addEventListener("load", initializeAll);

    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
            var menus = document.querySelectorAll(MENU_SELECTOR);
            for (var i = 0; i < menus.length; i++) {
                menus[i].removeAttribute("data-sidebar-nav-ready");
            }
            initializeAll();
        });
    }
})(window, document);
