(function () {
    "use strict";

    var tabLabels = {
        "persona-natural": "Datos del cliente",
        "sociedad": "Datos de la sociedad",
        "contactos": "Contactos",
        "credenciales": "Claves y contraseñas",
        "servicios": "Servicios"
    };

    function toArray(list) {
        return Array.prototype.slice.call(list || []);
    }

    function isRendered(element) {
        if (!element) return false;
        var style = window.getComputedStyle ? window.getComputedStyle(element) : null;
        return !style || (style.display !== "none" && style.visibility !== "hidden");
    }

    function storageKey() {
        return "numas-commercial-tab:" + window.location.pathname.toLowerCase();
    }

    function updateStage(root, sectionName) {
        var stages = toArray(root.querySelectorAll(".crm-stage-item"));
        if (!stages.length) return;

        var activeIndex = 1;
        if (sectionName === "persona-natural" || sectionName === "sociedad") activeIndex = 2;
        if (sectionName === "contactos" || sectionName === "credenciales" || sectionName === "servicios") activeIndex = 3;

        stages.forEach(function (stage, index) {
            stage.classList.toggle("is-active", index === activeIndex);
            if (index === activeIndex) {
                stage.setAttribute("aria-current", "step");
            } else {
                stage.removeAttribute("aria-current");
            }
        });
    }

    function buildClientTabs(root) {
        if (root.querySelector(".crm-reference-tabs")) return;

        var sections = toArray(root.querySelectorAll("[data-commercial-section]")).filter(function (section) {
            return tabLabels[section.getAttribute("data-commercial-section")] && isRendered(section);
        });

        if (sections.length < 2) return;

        var general = root.querySelector('[data-commercial-section="informacion-general"]');
        var nav = document.createElement("div");
        nav.className = "crm-reference-tabs";
        nav.setAttribute("role", "tablist");
        nav.setAttribute("aria-label", "Secciones del expediente del cliente");

        sections.forEach(function (section) {
            var name = section.getAttribute("data-commercial-section");
            var button = document.createElement("button");
            button.type = "button";
            button.className = "crm-reference-tab";
            button.setAttribute("role", "tab");
            button.setAttribute("data-reference-tab", name);
            button.textContent = tabLabels[name];
            nav.appendChild(button);
        });

        if (general && general.parentNode) {
            general.parentNode.insertBefore(nav, general.nextSibling);
        } else {
            var stepper = root.querySelector(".crm-stepper");
            if (stepper && stepper.parentNode) stepper.parentNode.insertBefore(nav, stepper.nextSibling);
        }

        function activate(name, shouldScroll) {
            var selected = sections.some(function (section) {
                return section.getAttribute("data-commercial-section") === name;
            }) ? name : sections[0].getAttribute("data-commercial-section");

            sections.forEach(function (section) {
                var active = section.getAttribute("data-commercial-section") === selected;
                section.classList.toggle("crm-reference-tab-hidden", !active);
                section.setAttribute("aria-hidden", active ? "false" : "true");
            });

            toArray(nav.querySelectorAll(".crm-reference-tab")).forEach(function (button) {
                var active = button.getAttribute("data-reference-tab") === selected;
                button.classList.toggle("is-active", active);
                button.setAttribute("aria-selected", active ? "true" : "false");
                button.setAttribute("tabindex", active ? "0" : "-1");
            });

            updateStage(root, selected);
            try {
                window.sessionStorage.setItem(storageKey(), selected);
            } catch (ignore) { }

            if (shouldScroll) {
                var target = root.querySelector('[data-commercial-section="' + selected + '"]');
                if (target && target.scrollIntoView) target.scrollIntoView({ behavior: "smooth", block: "start" });
            }

            window.setTimeout(function () {
                window.dispatchEvent(new Event("resize"));
            }, 40);
        }

        nav.addEventListener("click", function (event) {
            var button = event.target.closest ? event.target.closest(".crm-reference-tab") : event.target;
            if (!button || !button.getAttribute("data-reference-tab")) return;
            activate(button.getAttribute("data-reference-tab"), true);
        });

        var stored = "";
        try {
            stored = window.sessionStorage.getItem(storageKey()) || "";
        } catch (ignore) { }
        activate(stored, false);
    }

    function buildClientTypePicker(root) {
        var select = root.querySelector('select[id$="_cbxTCliente"], select[id="cbxTCliente"]');
        if (!select) return;

        var group = select.parentNode;
        while (group && group !== root && !(group.classList && group.classList.contains("form-group"))) {
            group = group.parentNode;
        }
        if (!group || group === root) group = select.parentNode;
        if (group.querySelector(".crm-client-type-picker")) return;

        var choices = toArray(select.options).filter(function (option) {
            return option.value === "1" || option.value === "2";
        });
        if (!choices.length) return;

        group.classList.add("crm-client-type-enhanced");
        var picker = document.createElement("div");
        picker.className = "crm-client-type-picker";
        picker.setAttribute("role", "radiogroup");
        picker.setAttribute("aria-label", "Tipo de cliente");

        function sync() {
            toArray(picker.querySelectorAll(".crm-client-type-option")).forEach(function (button) {
                var active = button.getAttribute("data-client-type") === select.value;
                button.classList.toggle("is-active", active);
                button.setAttribute("aria-checked", active ? "true" : "false");
            });
        }

        choices.forEach(function (option) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "crm-client-type-option";
            button.setAttribute("role", "radio");
            button.setAttribute("data-client-type", option.value);
            button.innerHTML = '<span class="crm-client-type-icon" aria-hidden="true">' + (option.value === "2" ? "▦" : "○") + '</span>' +
                '<span><strong>' + (option.value === "2" ? "Sociedad" : "Persona natural") + '</strong>' +
                '<small>' + (option.value === "2" ? "Persona jurídica" : "Cliente individual") + '</small></span>';

            button.addEventListener("click", function () {
                select.value = option.value;
                sync();
                if (typeof select.onchange === "function") {
                    select.onchange();
                } else {
                    var changeEvent;
                    try {
                        changeEvent = new Event("change", { bubbles: true });
                    } catch (ignore) {
                        changeEvent = document.createEvent("Event");
                        changeEvent.initEvent("change", true, true);
                    }
                    select.dispatchEvent(changeEvent);
                }
            });
            picker.appendChild(button);
        });

        group.insertBefore(picker, select);
        select.addEventListener("change", sync);
        sync();
    }

    function applyMode(root) {
        var params;
        try {
            params = new URLSearchParams(window.location.search || "");
        } catch (ignore) {
            params = { get: function () { return ""; } };
        }

        var mode = (params.get("modo") || "VENTA").toUpperCase();
        var quotation = mode.indexOf("COT") >= 0;
        root.classList.toggle("is-quotation", quotation);
        root.classList.toggle("is-sale", !quotation);
        root.setAttribute("data-reference-mode", quotation ? "quotation" : "sale");
    }

    function keepLatestClientEntry(sender) {
        if (!sender || typeof sender.get_entries !== "function") return;
        var entries = sender.get_entries();
        if (!entries || typeof entries.clear !== "function" || entries.get_count() === 0) return;
        entries.clear();
    }

    window.commercialSingleClientEntryAdding = keepLatestClientEntry;

    function bindClientSearches(root) {
        if (typeof window.$find !== "function") return;

        toArray(root.querySelectorAll('.RadAutoCompleteBox[id$="_txtNombreC"], .RadAutoCompleteBox[id="txtNombreC"]')).forEach(function (element) {
            if (element.getAttribute("data-single-client-bound") === "true") return;

            var autocomplete = window.$find(element.id);
            if (!autocomplete || typeof autocomplete.add_entryAdding !== "function") return;

            autocomplete.add_entryAdding(keepLatestClientEntry);
            element.setAttribute("data-single-client-bound", "true");
        });
    }

    function closestGeneralField(control, grid) {
        var current = control;
        while (current && current !== grid) {
            if (current.classList && current.classList.contains("form-group")) return current;
            current = current.parentNode;
        }
        return null;
    }

    function organizeClientGeneralInfo(root) {
        var section = root.querySelector('[data-commercial-section="informacion-general"]');
        if (!section) return;

        var grid = section.querySelector(".crm-form-grid");
        if (!grid) return;

        grid.classList.add("crm-general-info-grid");

        toArray(grid.children).forEach(function (child) {
            if (child.classList && child.classList.contains("form-group")) {
                child.classList.add("crm-general-field", "crm-general-field--empty");
            }
        });

        var fields = [
            ["txtFechaIngreso", "date"],
            ["cbxEstado", "state"],
            ["ddlCausaInac", "inactive"],
            ["ddlCanal", "channel"],
            ["txtGrupo", "group"],
            ["cbxVendedor", "seller"],
            ["ddltipoRef", "ref-type"],
            ["txtReferidoGT", "ref-name"],
            ["txtFechaReferido", "ref-dates"],
            ["txtFechaCaducidad", "ref-dates"],
            ["lblTipoCliente", "client-type"],
            ["cbxOrigen", "point"],
            ["ddlEjecutivoCuenta", "executive"],
            ["txtObservacion", "observations"]
        ];

        fields.forEach(function (definition) {
            var control = grid.querySelector('[id$="_' + definition[0] + '"], [id="' + definition[0] + '"]');
            if (!control) return;

            if (definition[0] === "txtReferidoGT" && control.style && control.style.display === "none") return;

            var field = closestGeneralField(control, grid);
            if (!field) return;

            field.classList.remove("crm-general-field--empty");
            field.classList.add("crm-general-field--" + definition[1]);
        });
    }

    function improveAccessibility(root) {
        toArray(root.querySelectorAll(".crm-stage-item")).forEach(function (stage, index) {
            if (!stage.getAttribute("aria-label")) stage.setAttribute("aria-label", "Paso " + (index + 1));
        });

        toArray(root.querySelectorAll('input[type="submit"], input[type="button"], button, a')).forEach(function (control) {
            var text = (control.value || control.textContent || control.title || "").replace(/\s+/g, " ").trim();
            if (text && !control.getAttribute("aria-label")) control.setAttribute("aria-label", text);
        });
    }

    function initialize() {
        var roots = toArray(document.querySelectorAll(".crm-reference-layout"));
        if (!roots.length) return;

        document.body.classList.add("crm-reference-active");
        roots.forEach(function (root) {
            applyMode(root);
            buildClientTypePicker(root);
            organizeClientGeneralInfo(root);
            buildClientTabs(root);
            bindClientSearches(root);
            improveAccessibility(root);
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initialize);
    } else {
        initialize();
    }

    if (window.Sys && Sys.Application) {
        Sys.Application.add_load(initialize);
    }

    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initialize);
    }
}());
