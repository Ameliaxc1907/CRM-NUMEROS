(function (window, document) {
    "use strict";

    var VERSION = "6";
    var MENU_SELECTOR = ".custom-side-menu";
    var ACRONYMS = { "API": true, "CRM": true, "IVA": true, "KPI": true, "KPIS": true, "RRHH": true, "SRI": true };
    var ICONS = {
        home: '<svg viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="2"><path d="m3 9 9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/><polyline points="9 22 9 12 15 12 15 22"/></svg>',
        dashboard: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 13h6V4H4v9Zm0 7h6v-3H4v3Zm10 0h6v-9h-6v9Zm0-16v3h6V4h-6Z" /></svg>',
        sales: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="m4 16 5-5 4 3 7-8" /><path d="M15 6h5v5" /></svg>',
        people: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="9" cy="8" r="3" /><path d="M3.5 20c.5-3.5 2.4-5.2 5.5-5.2s5 1.7 5.5 5.2M16 5.5a3 3 0 0 1 0 5M17.5 14.8c1.8.5 2.8 2.2 3 5.2" /></svg>',
        services: '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="4" y="4" width="6" height="6" rx="1" /><rect x="14" y="4" width="6" height="6" rx="1" /><rect x="4" y="14" width="6" height="6" rx="1" /><rect x="14" y="14" width="6" height="6" rx="1" /></svg>',
        document: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 3h8l4 4v14H6V3Z" /><path d="M14 3v5h5M9 13h6M9 17h4" /></svg>',
        crm: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="7" /><circle cx="12" cy="12" r="2" /><path d="M12 3V1M12 23v-2M3 12H1m22 0h-2" /></svg>',
        orbit: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="3" /><path d="M5.4 5.4c3.7-3.7 10.2-3.2 13.2 1.1 3 4.3 1.4 10.3-3.4 12.5-4.8 2.2-10.5-.2-12-5.2" /><path d="m5 15 .2-4 3.8 1.2" /></svg>',
        tasks: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 5h11M9 12h11M9 19h11M4 5h.01M4 12h.01M4 19h.01" /><path d="m2.5 12 1 1 2-2" /></svg>',
        calendar: '<svg viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>',
        globe: '<svg viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/></svg>',
        settings: '<svg viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>',
        chart: '<svg viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="2"><line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/></svg>',
        menu: '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="4" y="4" width="16" height="16" rx="3" /><path d="M8 9h8M8 13h8M8 17h5" /></svg>',
        sidebarCollapse: '<svg viewBox="0 0 24 24" aria-hidden="true" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6" /></svg>'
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

    function getFolderAndFile(p) {
        if (!p) return { folder: "", file: "" };
        p = p.toLowerCase();
        try { p = decodeURIComponent(p); } catch (e) { }
        p = p.split("?")[0].split("#")[0];
        p = p.replace(/\\/g, "/");
        var parts = p.split("/").filter(Boolean);
        var file = (parts.pop() || "").replace(/\.aspx$/i, "").trim();
        var folder = (parts.pop() || "").trim();
        return { folder: folder, file: file };
    }

    function parseQueryParams(searchStr) {
        var params = {};
        if (!searchStr) return params;
        var q = searchStr.indexOf("?") >= 0 ? searchStr.substring(searchStr.indexOf("?") + 1) : searchStr;
        q = q.split("#")[0];
        var parts = q.split("&");
        for (var i = 0; i < parts.length; i++) {
            var pair = parts[i].split("=");
            if (pair[0]) {
                var k = decodeURIComponent(pair[0]).toLowerCase().trim();
                if (k === "embedded" || k === "popup") continue;
                var v = pair.length > 1 ? decodeURIComponent(pair[1]).toLowerCase().trim() : "";
                params[k] = v;
            }
        }
        return params;
    }

    function getLinkScore(link, currentInfo, currentParams) {
        if (!link) return 0;

        var raw = (link.getAttribute("href") || "").trim();
        if (!raw || raw === "#" || /^javascript:/i.test(raw)) return 0;

        var linkInfo = getFolderAndFile(raw);
        var resolvedPath = link.pathname || "";
        var resolvedInfo = (resolvedPath && resolvedPath !== raw) ? getFolderAndFile(resolvedPath) : linkInfo;

        var fileMatches = (linkInfo.file && linkInfo.file === currentInfo.file) ||
                          (resolvedInfo.file && resolvedInfo.file === currentInfo.file);
        if (!fileMatches || !currentInfo.file) {
            return 0;
        }

        if (linkInfo.folder && currentInfo.folder && linkInfo.folder !== currentInfo.folder) {
            if (resolvedInfo.folder && resolvedInfo.folder !== currentInfo.folder) {
                return 0;
            }
        }

        var rawQuery = raw.indexOf("?") >= 0 ? raw.substring(raw.indexOf("?")) : (link.search || "");
        var linkParams = parseQueryParams(rawQuery);

        var linkParamKeys = Object.keys(linkParams);
        if (linkParamKeys.length > 0) {
            for (var k = 0; k < linkParamKeys.length; k++) {
                var key = linkParamKeys[k];
                if (currentParams[key] !== linkParams[key]) {
                    return 0;
                }
            }
            return 100;
        }

        var currentKeys = Object.keys(currentParams);
        for (var c = 0; c < currentKeys.length; c++) {
            if (/^(modo|op|vista|gestiones)$/i.test(currentKeys[c])) {
                return 20;
            }
        }

        return 60;
    }

    function findBestMatchingLeaf(root, menu) {
        var items = root.querySelectorAll(".rmItem");
        var bestItem = null;
        var bestScore = 0;

        var sidebar = menu && menu.closest ? menu.closest(".app-sidebar") : null;
        var canonicalUrl = sidebar ? (sidebar.getAttribute("data-active-menu-url") || "").trim() : "";

        var currentInfo = canonicalUrl
            ? getFolderAndFile(canonicalUrl)
            : getFolderAndFile(window.location.pathname);
        var currentParams = canonicalUrl
            ? parseQueryParams(canonicalUrl.indexOf("?") >= 0 ? canonicalUrl.substring(canonicalUrl.indexOf("?")) : "")
            : parseQueryParams(window.location.search);

        for (var i = 0; i < items.length; i++) {
            var item = items[i];
            if (directPanel(item)) continue;
            var link = directLink(item);
            if (!link) continue;
            var score = getLinkScore(link, currentInfo, currentParams);
            if (score > bestScore) {
                bestScore = score;
                bestItem = item;
            }
        }
        return bestScore > 0 ? bestItem : null;
    }

    function linkIsCurrent(link) {
        var currentInfo = getFolderAndFile(window.location.pathname);
        var currentParams = parseQueryParams(window.location.search);
        return getLinkScore(link, currentInfo, currentParams) > 0;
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
        if (/^inicio$|home/.test(value) || value.indexOf("inicio") >= 0) return "home";
        if (/asunto/.test(value)) return "document";
        if (/cliente 360|xperticia 360|novedad/.test(value)) return "orbit";
        if (/venta|cotiza|propuesta|pago|cartera|cobranza/.test(value)) return "sales";
        if (/cliente|prospect|contacto|usuario|persona/.test(value)) return "people";
        if (/servicio|orden|producto/.test(value)) return "services";
        if (/crm|oportunidad|referido/.test(value)) return "crm";
        if (/gestion|tramite|tarea|recordatorio|asignacion/.test(value)) return "tasks";
        if (/calendario|agenda|cita|audiencia/.test(value)) return "calendar";
        if (/pais|país|internacional/.test(value)) return "globe";
        if (/configuracion|configuración|ajuste/.test(value)) return "settings";
        if (/reporte|estadistica/.test(value)) return "chart";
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

    function prepareGroup(group, level, parentKey, saved, storageKey, menu, bestLeaf) {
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
            var ownCurrent = (bestLeaf && item === bestLeaf);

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
                    ? prepareGroup(childGroup, level + 1, itemKey, saved, storageKey, menu, bestLeaf)
                    : false;
                var branchCurrent = childCurrent;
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
                    link.classList.add("is-current");
                    link.setAttribute("aria-current", "page");
                    containsCurrent = true;
                } else {
                    item.classList.remove("is-current");
                    link.classList.remove("is-current");
                    link.removeAttribute("aria-current");
                    item.classList.remove("rmSelected");
                    link.classList.remove("rmSelected");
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

    function updateSidebarToggleButtons() {
        var collapsed = document.body.classList.contains("app-sidebar-collapsed");
        var title = collapsed ? "Desplegar menú lateral" : "Ocultar menú lateral";
        var allBtns = document.querySelectorAll(".sidebar-toggle-btn");
        for (var b = 0; b < allBtns.length; b++) {
            allBtns[b].setAttribute("title", title);
            allBtns[b].setAttribute("aria-label", title);
        }
    }

    function initSidebarToggle() {
        var STORAGE_KEY = "app-sidebar-collapsed";

        try {
            if (localStorage.getItem(STORAGE_KEY) === "1") {
                document.body.classList.add("app-sidebar-collapsed");
            }
        } catch (e) { }

        var oldTabs = document.querySelectorAll(".sidebar-unfold-tab");
        for (var t = 0; t < oldTabs.length; t++) {
            if (oldTabs[t].parentNode) oldTabs[t].parentNode.removeChild(oldTabs[t]);
        }

        var headings = document.querySelectorAll(".app-sidebar-heading");
        for (var h = 0; h < headings.length; h++) {
            var heading = headings[h];
            var btn = heading.querySelector(".sidebar-toggle-btn");
            if (!btn) {
                btn = document.createElement("button");
                btn.type = "button";
                btn.className = "sidebar-toggle-btn";
                btn.setAttribute("data-sidebar-action", "toggle");
                btn.innerHTML = ICONS.sidebarCollapse;
                heading.appendChild(btn);
            }
        }
        updateSidebarToggleButtons();

        var toggles = document.querySelectorAll("[data-sidebar-action='toggle'], .sidebar-toggle-btn");
        for (var i = 0; i < toggles.length; i++) {
            var el = toggles[i];
            if (el.getAttribute("data-toggle-bound") === VERSION) continue;
            el.setAttribute("data-toggle-bound", VERSION);
            el.addEventListener("click", function (evt) {
                evt.preventDefault();
                evt.stopPropagation();
                document.body.classList.toggle("app-sidebar-collapsed");
                var collapsed = document.body.classList.contains("app-sidebar-collapsed");
                try {
                    localStorage.setItem(STORAGE_KEY, collapsed ? "1" : "0");
                } catch (ex) { }
                updateSidebarToggleButtons();
            });
        }

        var sidebars = document.querySelectorAll(".app-sidebar");
        for (var s = 0; s < sidebars.length; s++) {
            var sb = sidebars[s];
            if (sb.getAttribute("data-expand-bound") === VERSION) continue;
            sb.setAttribute("data-expand-bound", VERSION);
            sb.addEventListener("click", function (evt) {
                if (!document.body.classList.contains("app-sidebar-collapsed")) return;
                var target = evt.target;
                if (target && !target.closest(".sidebar-toggle-btn")) {
                    document.body.classList.remove("app-sidebar-collapsed");
                    try { localStorage.setItem(STORAGE_KEY, "0"); } catch (ex) { }
                    updateSidebarToggleButtons();
                }
            });
        }
    }

    function initializeMenu(menu, index) {
        if (!menu) return;
        var root = menu.querySelector(".rmRootGroup");
        if (!root) return;

        if (menu.getAttribute("data-sidebar-nav-ready") === VERSION) return;
        menu.setAttribute("data-sidebar-nav-ready", VERSION);
        menu.removeAttribute("data-dropdown-ready");
        menu.classList.add("sidebar-navigation");

        var staleSelected = menu.querySelectorAll(".rmSelected");
        for (var s = 0; s < staleSelected.length; s++) {
            staleSelected[s].classList.remove("rmSelected");
        }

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

        var bestLeaf = findBestMatchingLeaf(root, menu);
        var hasCurrent = prepareGroup(root, 0, "menu-" + index, saved, storageKey, menu, bestLeaf);
        if (!hasCurrent && !hasSaved) {
            var initial = firstBranch(root);
            if (initial) setExpanded(initial, true);
        }

        root.classList.add("sidebar-nav-root");
    }

    var isInitialized = false;
    function initializeAll() {
        if (isInitialized) return;
        isInitialized = true;
        initSidebarToggle();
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
            isInitialized = false;
            initializeAll();
        });
    }
})(window, document);
