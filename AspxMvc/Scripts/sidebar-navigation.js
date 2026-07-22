(function (window, document) {
    "use strict";

    var VERSION = "2";
    var MENU_SELECTOR = ".custom-side-menu";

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
