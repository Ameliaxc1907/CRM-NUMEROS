(function (window, document) {
    "use strict";

    var categoryTitles = {
        A: "Dinero e Inversiones",
        B: "Capital",
        C: "Ctas. por Cobrar",
        D: "Bienes Muebles",
        E: "Vehículos",
        F: "Derechos",
        G: "Inmuebles",
        H: "Otros Activos",
        I: "Deudas",
        J: "Patrimonio Anterior"
    };

    function field(key, label, type, options, required, full) {
        return { key: key, label: label, type: type || "text", options: options || [], required: required !== false, full: !!full };
    }

    var yesNo = ["No", "Sí"];
    var location = ["Ecuador", "Exterior"];
    var countries = ["Ecuador", "Colombia", "Perú", "Chile", "Argentina", "Estados Unidos", "España", "Otro"];
    var identityTypes = ["Cédula", "RUC", "Pasaporte", "Identificación del exterior"];

    var schemas = {
        A: {
            title: "Dinero e inversiones en instituciones financieras",
            fields: [
                field("tipoIngreso", "Tipo de ingreso", "select", ["Efectivo", "Instituciones financieras", "Otros depositarios"]),
                field("tipo", "Tipo", "select", ["Efectivo", "Inversiones financieras", "Cuenta de ahorros", "Cuenta corriente", "Otro"]),
                field("ubicacion", "Ubicación del dinero", "select", location),
                field("pais", "País", "select", countries),
                field("nombreInstitucion", "Nombre de la institución financiera", "text", [], false),
                field("moneda", "Tipo de moneda", "select", ["USD", "EUR", "Otra"]),
                field("saldo", "Saldo (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoIngreso", "Tipo de ingreso"], ["tipo", "Tipo"], ["pais", "País"], ["nombreInstitucion", "Institución"], ["saldo", "Saldo"]]
        },
        B: {
            title: "Derechos representativos de capital",
            fields: [
                field("tipoInversion", "Tipo de inversión", "select", ["Acciones o participaciones en sociedades", "Fondos de inversión", "Fideicomisos", "Fondos complementarios o previsionales cerrados", "Sociedades sin fines de lucro"]),
                field("ubicacion", "Ubicación de la inversión", "select", location),
                field("pais", "País", "select", countries),
                field("nombreEntidad", "Sociedad, fondo, fideicomiso u otro"),
                field("porcentaje", "Porcentaje de participación", "number", [], false),
                field("numeroAcciones", "Número de acciones o participaciones", "number", [], false),
                field("valor", "Valor de la inversión (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoInversion", "Tipo"], ["pais", "País"], ["nombreEntidad", "Entidad"], ["porcentaje", "Participación"], ["valor", "Valor"]]
        },
        C: {
            title: "Cuentas por cobrar",
            fields: [
                field("tipoDeudor", "Tipo de deudor", "select", ["Persona natural", "Persona jurídica"]),
                field("tipoIdentificacion", "Tipo de identificación", "select", identityTypes),
                field("identificacion", "Número de identificación"),
                field("nombreDeudor", "Nombre del deudor"),
                field("ubicacion", "Ubicación de la cuenta por cobrar", "select", location),
                field("pais", "País", "select", countries),
                field("saldo", "Saldo (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoDeudor", "Tipo"], ["identificacion", "Identificación"], ["nombreDeudor", "Deudor"], ["pais", "País"], ["saldo", "Saldo"]]
        },
        D: {
            title: "Bienes muebles y construcciones en curso",
            fields: [
                field("tipoBien", "Tipo de bien", "select", ["Maquinaria y equipo", "Inventario de mercaderías", "Activo biológico, incluye semovientes", "Muebles, enseres y otros", "Plantas productoras", "Construcciones en curso"]),
                field("ubicacion", "Ubicación de los bienes", "select", location),
                field("pais", "País", "select", countries),
                field("valor", "Valor (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoBien", "Tipo de bien"], ["ubicacion", "Ubicación"], ["pais", "País"], ["valor", "Valor"]]
        },
        E: {
            title: "Vehículos motorizados terrestres, naves y aeronaves",
            fields: [
                field("tipoVehiculo", "Tipo de vehículo", "select", ["Vehículo motorizado terrestre", "Nave", "Aeronave"]),
                field("registro", "Registro, matrícula, placa o chasis"),
                field("ubicacion", "Ubicación del vehículo", "select", location),
                field("pais", "País", "select", countries),
                field("valor", "Valor del vehículo (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoVehiculo", "Tipo"], ["registro", "Registro"], ["pais", "País"], ["valor", "Valor"]]
        },
        F: {
            title: "Derechos",
            fields: [
                field("tipoDerecho", "Tipo de derecho", "select", ["Usufructo", "Uso", "Habitación", "Propiedad intelectual", "Plusvalía o goodwill", "Marcas y patentes", "Derechos en acuerdos de concesión", "Otros"]),
                field("ubicacion", "Ubicación del derecho", "select", location),
                field("pais", "País", "select", countries),
                field("valor", "Valor (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoDerecho", "Tipo de derecho"], ["ubicacion", "Ubicación"], ["pais", "País"], ["valor", "Valor"]]
        },
        G: {
            title: "Bienes inmuebles",
            fields: [
                field("tipoInmueble", "Tipo de inmueble", "select", ["Casa", "Departamento", "Terreno", "Oficina", "Local comercial", "Almacenera o bodega", "Propiedad rural", "Otro"]),
                field("claveCatastral", "Clave catastral"),
                field("fechaInscripcion", "Fecha de inscripción", "date"),
                field("ubicacion", "Ubicación del inmueble", "select", location),
                field("pais", "País", "select", countries),
                field("provincia", "Provincia"),
                field("canton", "Cantón"),
                field("valor", "Valor del inmueble (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoInmueble", "Tipo"], ["claveCatastral", "Clave catastral"], ["provincia", "Provincia"], ["canton", "Cantón"], ["valor", "Valor"]]
        },
        H: {
            title: "Otros activos",
            fields: [
                field("descripcion", "Descripción"),
                field("ubicacion", "Ubicación del activo", "select", location),
                field("pais", "País", "select", countries),
                field("valor", "Valor (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["descripcion", "Descripción"], ["ubicacion", "Ubicación"], ["pais", "País"], ["valor", "Valor"]]
        },
        I: {
            title: "Deudas y pasivos",
            fields: [
                field("tipoAcreedor", "Tipo de acreedor", "select", ["Institución financiera", "IESS / BIESS", "Otro", "Crédito mutuo"]),
                field("tipoIdentificacion", "Tipo de identificación", "select", identityTypes),
                field("identificacion", "Número de identificación"),
                field("nombreAcreedor", "Nombre del acreedor"),
                field("domicilio", "Domicilio del acreedor", "select", location),
                field("pais", "País", "select", countries),
                field("registroBancoCentral", "Número de registro en Banco Central", "text", [], false),
                field("saldo", "Saldo de la deuda (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoAcreedor", "Tipo"], ["identificacion", "Identificación"], ["nombreAcreedor", "Acreedor"], ["pais", "País"], ["saldo", "Saldo"]]
        },
        J: {
            title: "Patrimonio del año anterior",
            fields: [
                field("patrimonioAnterior", "Patrimonio del ejercicio anterior (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["patrimonioAnterior", "Patrimonio anterior"], ["observaciones", "Observaciones"]]
        }
    };

    function escapeHtml(value) {
        return String(value == null ? "" : value)
            .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
    }

    function uid() {
        return "pat-" + Date.now().toString(36) + "-" + Math.random().toString(36).slice(2, 9);
    }

    function parseRecords(hidden) {
        try {
            var parsed = JSON.parse(hidden.value || "[]");
            return Array.isArray(parsed) ? parsed : [];
        } catch (ignore) {
            return [];
        }
    }

    function numericValue(fields) {
        var keys = ["saldo", "valor", "patrimonioAnterior"];
        for (var i = 0; i < keys.length; i++) {
            var value = parseFloat(String(fields[keys[i]] || "0").replace(",", "."));
            if (!isNaN(value)) return value;
        }
        return 0;
    }

    function summaryFor(category, fields) {
        var candidates = {
            A: ["tipoIngreso", "nombreInstitucion"],
            B: ["tipoInversion", "nombreEntidad"],
            C: ["nombreDeudor", "identificacion"],
            D: ["tipoBien"],
            E: ["tipoVehiculo", "registro"],
            F: ["tipoDerecho"],
            G: ["tipoInmueble", "claveCatastral"],
            H: ["descripcion"],
            I: ["nombreAcreedor", "tipoAcreedor"],
            J: ["patrimonioAnterior"]
        }[category] || [];
        var parts = [];
        for (var i = 0; i < candidates.length; i++) {
            if (fields[candidates[i]]) parts.push(fields[candidates[i]]);
        }
        return parts.join(" · ") || categoryTitles[category];
    }

    function currency(value) {
        var number = parseFloat(value || 0);
        return "$ " + (isNaN(number) ? 0 : number).toLocaleString("es-EC", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function initPanel(panel) {
        if (panel.getAttribute("data-patrimonial-ready") === "1") return;
        panel.setAttribute("data-patrimonial-ready", "1");

        var hidden = panel.querySelector("[id$='hfPatrimonialData']");
        var modal = panel.querySelector(".patrimonial-modal");
        var form = panel.querySelector(".patrimonial-modal-form");
        var modalTitle = panel.querySelector(".patrimonial-modal-title");
        var modalSubtitle = panel.querySelector(".patrimonial-modal-subtitle");
        var gridTitle = panel.querySelector(".patrimonial-grid-title");
        var gridHead = panel.querySelector(".patrimonial-grid thead");
        var gridBody = panel.querySelector(".patrimonial-grid tbody");
        var empty = panel.querySelector(".patrimonial-empty");
        var validationMessage = panel.querySelector(".patrimonial-modal-validation");
        if (!validationMessage) {
            validationMessage = document.createElement("div");
            validationMessage.className = "patrimonial-modal-validation";
            validationMessage.setAttribute("role", "alert");
            validationMessage.hidden = true;
            form.parentNode.insertBefore(validationMessage, form);
        }

        var activeCategory = "A";
        try {
            activeCategory = window.sessionStorage.getItem("anexo-patrimonial-categoria") || "A";
        } catch (storageError) {
            activeCategory = "A";
        }
        if (!schemas[activeCategory]) activeCategory = "A";
        var editingId = null;
        var records = parseRecords(hidden);

        function persist() {
            hidden.value = JSON.stringify(records);
        }

        function categoryRecords(category) {
            return records.filter(function (item) { return item.categoria === category; });
        }

        function renderCards() {
            var buttons = panel.querySelectorAll("[data-patrimonial-category]");
            Array.prototype.forEach.call(buttons, function (button) {
                var category = button.getAttribute("data-patrimonial-category");
                var list = categoryRecords(category);
                var total = list.reduce(function (sum, item) { return sum + (parseFloat(item.valor) || 0); }, 0);
                button.classList.toggle("is-active", category === activeCategory);
                button.setAttribute("aria-pressed", category === activeCategory ? "true" : "false");
                var count = button.querySelector(".patrimonial-card-count");
                var amount = button.querySelector(".patrimonial-card-amount");
                if (count) count.textContent = list.length + (list.length === 1 ? " registro" : " registros");
                if (amount) amount.textContent = currency(total);
            });
        }

        function renderGrid() {
            var schema = schemas[activeCategory];
            var list = categoryRecords(activeCategory);
            gridTitle.textContent = activeCategory + ". " + schema.title;
            gridHead.innerHTML = "<tr>" + schema.grid.map(function (column) {
                return "<th>" + escapeHtml(column[1]) + "</th>";
            }).join("") + "<th class='patrimonial-actions-col'>Acciones</th></tr>";

            gridBody.innerHTML = list.map(function (item) {
                return "<tr>" + schema.grid.map(function (column) {
                    var value = item.campos && item.campos[column[0]] != null ? item.campos[column[0]] : "";
                    if (column[0] === "saldo" || column[0] === "valor" || column[0] === "patrimonioAnterior")
                        value = currency(value);
                    return "<td data-label='" + escapeHtml(column[1]) + "'>" + escapeHtml(value || "—") + "</td>";
                }).join("") +
                "<td class='patrimonial-row-actions'>" +
                    "<button type='button' class='patrimonial-icon-button' data-edit='" + escapeHtml(item.id) + "' aria-label='Editar registro'>✎</button>" +
                    "<button type='button' class='patrimonial-icon-button is-danger' data-delete='" + escapeHtml(item.id) + "' aria-label='Eliminar registro'>×</button>" +
                "</td></tr>";
            }).join("");
            empty.hidden = list.length > 0;
            panel.querySelector(".patrimonial-grid-wrap").hidden = list.length === 0;
        }

        function render() {
            renderCards();
            renderGrid();
        }

        function inputHtml(definition, value) {
            var id = "pat-field-" + definition.key;
            var required = definition.required ? " required" : "";
            var full = definition.full ? " patrimonial-field--full" : "";
            var control = "";
            if (definition.type === "select") {
                control = "<select id='" + id + "' name='" + escapeHtml(definition.key) + "'" + required + ">" +
                    "<option value=''>Seleccione</option>" +
                    definition.options.map(function (option) {
                        return "<option value='" + escapeHtml(option) + "'" + (String(value) === String(option) ? " selected" : "") + ">" + escapeHtml(option) + "</option>";
                    }).join("") + "</select>";
            } else if (definition.type === "textarea") {
                control = "<textarea id='" + id + "' name='" + escapeHtml(definition.key) + "' rows='3' maxlength='500'" + required + ">" + escapeHtml(value || "") + "</textarea>";
            } else {
                var step = definition.type === "number" ? " step='0.01' min='0' inputmode='decimal'" : "";
                control = "<input id='" + id + "' name='" + escapeHtml(definition.key) + "' type='" + escapeHtml(definition.type) + "' value='" + escapeHtml(value || "") + "' maxlength='250'" + step + required + " />";
            }
            return "<div class='patrimonial-field" + full + "'><label for='" + id + "'>" +
                escapeHtml(definition.label) + (definition.required ? " <span aria-hidden='true'>*</span>" : "") +
                "</label>" + control + "</div>";
        }

        function setValidationMessage(message) {
            validationMessage.textContent = message || "";
            validationMessage.hidden = !message;
        }

        function modalControls() {
            return form.querySelectorAll("input, select, textarea");
        }

        function validateModal() {
            var firstInvalid = null;
            Array.prototype.forEach.call(modalControls(), function (control) {
                var valid = typeof control.checkValidity !== "function" || control.checkValidity();
                control.classList.toggle("is-invalid", !valid);
                control.setAttribute("aria-invalid", valid ? "false" : "true");
                if (!valid && !firstInvalid) firstInvalid = control;
            });

            if (!firstInvalid) {
                setValidationMessage("");
                return true;
            }

            setValidationMessage("Complete los campos obligatorios marcados con * antes de guardar.");
            firstInvalid.focus();
            if (typeof firstInvalid.reportValidity === "function")
                firstInvalid.reportValidity();
            return false;
        }

        function openModal(category, record) {
            activeCategory = category;
            editingId = record ? record.id : null;
            try {
                window.sessionStorage.setItem("anexo-patrimonial-categoria", category);
            } catch (storageError) {
                // El registro no depende del almacenamiento temporal del navegador.
            }
            var schema = schemas[category];
            var values = record && record.campos ? record.campos : {};
            modalTitle.textContent = (record ? "Editar registro: " : "Nuevo registro: ") + categoryTitles[category];
            modalSubtitle.textContent = category + ". " + schema.title;
            form.innerHTML = schema.fields.map(function (definition) {
                return inputHtml(definition, values[definition.key]);
            }).join("");
            setValidationMessage("");
            modal.hidden = false;
            document.body.classList.add("patrimonial-modal-open");
            render();
            var first = form.querySelector("input, select, textarea");
            if (first) window.setTimeout(function () { first.focus(); }, 0);
        }

        function closeModal() {
            modal.hidden = true;
            editingId = null;
            setValidationMessage("");
            document.body.classList.remove("patrimonial-modal-open");
        }

        function saveModal() {
            if (!validateModal()) return;

            var values = {};
            Array.prototype.forEach.call(modalControls(), function (control) {
                if (!control.name) return;
                var value = control.value == null ? "" : String(control.value);
                values[control.name] = value.trim();
            });

            if (activeCategory === "J") {
                records = records.filter(function (item) {
                    return item.categoria !== "J" || item.id === editingId;
                });
            }

            var record = {
                id: editingId || uid(),
                categoria: activeCategory,
                titulo: categoryTitles[activeCategory],
                resumen: summaryFor(activeCategory, values),
                valor: numericValue(values),
                campos: values
            };
            var index = records.findIndex(function (item) { return item.id === record.id; });
            if (index >= 0) records[index] = record;
            else records.push(record);

            persist();
            closeModal();
            render();

            var recalc = panel.querySelector("[id$='btnPatrimonialRecalcular']");
            if (recalc)
                window.setTimeout(function () { recalc.click(); }, 0);
        }

        panel.addEventListener("click", function (event) {
            var card = event.target.closest("[data-patrimonial-category]");
            if (card) {
                activeCategory = card.getAttribute("data-patrimonial-category");
                try {
                    window.sessionStorage.setItem("anexo-patrimonial-categoria", activeCategory);
                } catch (storageError) {
                    // El formulario sigue funcionando aunque el navegador bloquee sessionStorage.
                }
                render();
                openModal(activeCategory, null);
                return;
            }
            if (event.target.closest("[data-patrimonial-add]")) {
                openModal(activeCategory, null);
                return;
            }
            var edit = event.target.closest("[data-edit]");
            if (edit) {
                var item = records.find(function (candidate) { return candidate.id === edit.getAttribute("data-edit"); });
                if (item) openModal(item.categoria, item);
                return;
            }
            var remove = event.target.closest("[data-delete]");
            if (remove) {
                var id = remove.getAttribute("data-delete");
                if (window.confirm("¿Eliminar este registro patrimonial?")) {
                    records = records.filter(function (item) { return item.id !== id; });
                    persist();
                    render();
                    var recalcButton = panel.querySelector("[id$='btnPatrimonialRecalcular']");
                    if (recalcButton) recalcButton.click();
                }
                return;
            }
            if (event.target.closest("[data-patrimonial-close]")) closeModal();
            if (event.target.closest("[data-patrimonial-save]")) saveModal();
        });

        form.addEventListener("input", function (event) {
            var control = event.target;
            if (!control || !control.matches("input, select, textarea")) return;
            control.classList.remove("is-invalid");
            control.setAttribute("aria-invalid", "false");
            if (!form.querySelector(".is-invalid")) setValidationMessage("");
        });

        form.addEventListener("change", function (event) {
            var control = event.target;
            if (!control || !control.matches("input, select, textarea")) return;
            control.classList.remove("is-invalid");
            control.setAttribute("aria-invalid", "false");
        });

        modal.addEventListener("click", function (event) {
            if (event.target === modal) closeModal();
        });
        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && !modal.hidden) closeModal();
        });

        render();
    }

    function initAll() {
        var panels = document.querySelectorAll(".patrimonial-panel");
        Array.prototype.forEach.call(panels, function (panel) {
            try {
                initPanel(panel);
            } catch (error) {
                panel.removeAttribute("data-patrimonial-ready");
                if (window.console && window.console.error)
                    window.console.error("No fue posible inicializar el Anexo Patrimonial.", error);
            }
        });
    }

    var microsoftAjaxHooked = false;

    function hookMicrosoftAjax() {
        if (microsoftAjaxHooked || !window.Sys || !window.Sys.Application)
            return;

        microsoftAjaxHooked = true;
        window.Sys.Application.add_load(initAll);
    }

    function bootstrap() {
        hookMicrosoftAjax();
        initAll();
    }

    if (document.readyState === "loading")
        document.addEventListener("DOMContentLoaded", bootstrap);
    else
        bootstrap();

    window.addEventListener("load", bootstrap);

    window.AnexoPatrimonial = { init: initAll, bootstrap: bootstrap };
})(window, document);
