(function (window, document) {
    'use strict';

    var root = document.documentElement;
    var script = document.currentScript;
    var account = script.getAttribute('data-account');
    var storageKey = account ? 'crm-legal-palette:' + account : null;
    var modes = {"atlantico":"light","bosque":"light","lavanda":"light","terracota":"light","arena":"light","petroleo":"light","ciruela":"dark","grafito":"dark"};
    var selected = readPalette();

    function readPalette() {
        try {
            var stored = storageKey && window.localStorage.getItem(storageKey);
            return Object.prototype.hasOwnProperty.call(modes, stored) ? stored : null;
        } catch (error) {
            return null;
        }
    }

    function render(mode) {
        if (selected) root.setAttribute('data-legal-palette', selected);
        else root.removeAttribute('data-legal-palette');

        var active = selected || (mode === 'dark' ? 'grafito' : 'atlantico');
        var options = document.querySelectorAll('input[name="legalPalette"]');
        for (var i = 0; i < options.length; i++) {
            options[i].checked = options[i].value === active;
        }
        return selected ? modes[selected] : mode;
    }

    function applyPalette(palette) {
        selected = palette;
        try {
            if (storageKey) window.localStorage.setItem(storageKey, palette);
        } catch (error) {
            // La selección sigue disponible en la página si el navegador bloquea el almacenamiento.
        }
        window.CrmTheme.applyTheme(window.CrmTheme.getTheme());
    }

    document.addEventListener('change', function (event) {
        var option = event.target;
        if (option.name === 'legalPalette' && option.checked &&
            Object.prototype.hasOwnProperty.call(modes, option.value)) {
            applyPalette(option.value);
        }
    });

    window.addEventListener('storage', function (event) {
        if (storageKey && (event.key === storageKey || event.key === null)) {
            selected = readPalette();
            window.CrmTheme.applyTheme(window.CrmTheme.getTheme());
        }
    });

    window.LegalPalette = {
        apply: render,
        toggle: function () {
            var current = root.getAttribute('data-theme');
            var palette = current === 'dark' ? 'atlantico' : 'grafito';
            applyPalette(palette);
            return modes[palette];
        }
    };
    render(root.getAttribute('data-theme'));
})(window, document);
