(function () {
    "use strict";

    const panelSelector = "[data-declaration-drafts]";
    const dialogSelector = "[data-draft-dialog]";
    const stateSelector = "[data-draft-open-state]";
    const attached = new WeakSet();

    function updateDateField(panel) {
        const response = panel.querySelector("[data-draft-response]");
        const field = panel.querySelector("[data-draft-defer]");
        if (response && field) field.hidden = response.value !== "APLAZADA";
    }

    function open(panel) {
        const dialog = panel.querySelector(dialogSelector);
        if (!dialog.open) {
            dialog.showModal();
            panel.querySelector(stateSelector).value = "1";
        }
    }

    function initialize() {
        document.querySelectorAll(panelSelector).forEach(function (panel) {
            const dialog = panel.querySelector(dialogSelector);
            if (!attached.has(panel)) {
                attached.add(panel);
                dialog.addEventListener("close", function () {
                    panel.querySelector(stateSelector).value = "0";
                    const launcher = panel.querySelector("[data-draft-open]");
                    const sale = panel.dataset.draftSale;
                    const gridButton = sale && document.querySelector('[data-draft-grid-sale="' + sale + '"]');
                    (launcher || gridButton)?.focus();
                });
            }
            updateDateField(panel);
            if (panel.querySelector(stateSelector).value === "1") open(panel);
        });
    }

    document.addEventListener("click", function (event) {
        const panel = event.target.closest(panelSelector);
        if (!panel) return;
        const dialog = panel.querySelector(dialogSelector);
        if (event.target.closest("[data-draft-open]")) open(panel);
        if (event.target.closest("[data-draft-close]") || event.target === dialog) dialog.close();
    });

    document.addEventListener("change", function (event) {
        if (event.target.matches("[data-draft-response]")) updateDateField(event.target.closest(panelSelector));
    });

    if (window.Sys && Sys.Application) Sys.Application.add_load(initialize);
    initialize();
}());
