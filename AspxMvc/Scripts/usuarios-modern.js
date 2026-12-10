/* ============================================================================
   Usuarios · mejora progresiva de presentación.
   No modifica valores, eventos, validaciones ni el envío del formulario.
   ============================================================================ */
(function () {
    'use strict';

    function cleanButtonText(button) {
        if (!button || typeof button.value !== 'string') {
            return;
        }
        var cleaned = button.value
            .replace(/^[\s\u{1F300}-\u{1FAFF}\u2600-\u27BF\uFE0F\u2B00-\u2BFF]+/u, '')
            .replace(/\s+/g, ' ')
            .trim();
        if (cleaned && cleaned !== button.value) {
            button.value = cleaned;
        }
    }

    function initFilePicker() {
        var box = document.querySelector('.usu-file');
        if (!box) {
            return;
        }
        var input = box.querySelector('input[type="file"]');
        var name = box.querySelector('.usu-file-name');
        if (!input || !name) {
            return;
        }
        if (!input.getAttribute('aria-label')) {
            input.setAttribute('aria-label', 'Seleccionar archivo Excel de clientes');
        }

        function refresh() {
            var file = input.files && input.files.length > 0 ? input.files[0] : null;
            var text = file ? file.name : 'Sin archivos seleccionados';
            if (name.textContent !== text) {
                name.textContent = text;
            }
            box.classList.toggle('has-file', !!file);
        }

        if (input.getAttribute('data-usi-file') !== '1') {
            input.setAttribute('data-usi-file', '1');
            input.addEventListener('change', refresh);
        }
        refresh();
    }

    function setEmptyState(searched) {
        var title = document.getElementById('usuGridEmptyTitle');
        var text = document.getElementById('usuGridEmptyText');
        if (!title || !text) {
            return;
        }
        var nextTitle = searched ? 'No se encontraron usuarios.' : 'Realiza una búsqueda para ver usuarios.';
        var nextText = searched ? 'Prueba con otro nombre o nombre de usuario.' : 'Puedes buscar por nombre o nombre de usuario.';
        if (title.textContent !== nextTitle) {
            title.textContent = nextTitle;
        }
        if (text.textContent !== nextText) {
            text.textContent = nextText;
        }
    }

    function initGrid() {
        var grid = document.querySelector('table.usu-grid');
        var counter = document.getElementById('usuGridCount');
        var empty = document.getElementById('usuGridEmpty');
        var editing = !!document.querySelector('.usu-edit-banner');
        if (!grid) {
            if (empty) {
                empty.style.display = editing ? 'none' : '';
            }
            setEmptyState(false);
            if (counter) {
                counter.textContent = editing ? '—' : '0 usuarios';
            }
            return;
        }

        var headerCells = grid.querySelectorAll('thead th, tr:first-child th');
        var headers = [];
        for (var h = 0; h < headerCells.length; h += 1) {
            headers.push((headerCells[h].textContent || '').replace(/\s+/g, ' ').trim().toUpperCase());
        }
        var stateIndex = headers.indexOf('ESTADO');

        var rows = grid.querySelectorAll('tbody tr, tr');
        var dataRows = 0;
        for (var i = 0; i < rows.length; i += 1) {
            var row = rows[i];
            if (!row.cells || row.cells.length === 0 || row.querySelector('th')) {
                continue;
            }
            if (row.classList.contains('usu-grid-empty')) {
                continue;
            }
            dataRows += 1;

            if (stateIndex < 0 || !row.cells[stateIndex]) {
                continue;
            }
            var cell = row.cells[stateIndex];
            if (cell.getAttribute('data-usi-state') === '1') {
                continue;
            }
            var raw = (cell.textContent || '').replace(/\s+/g, ' ').trim();
            var key = raw.toUpperCase();
            var label = null;
            var modifier = null;
            if (key === 'A' || key === 'ACTIVO') {
                label = 'Activo';
                modifier = 'on';
            } else if (key === 'I' || key === 'INACTIVO') {
                label = 'Inactivo';
                modifier = 'off';
            }
            if (!label) {
                continue;
            }
            cell.setAttribute('data-usi-state', '1');
            cell.textContent = '';
            var badge = document.createElement('span');
            badge.className = 'usu-badge usu-badge--' + modifier;
            badge.textContent = label;
            cell.appendChild(badge);
        }

        if (empty) {
            empty.style.display = dataRows > 0 || editing ? 'none' : '';
        }
        setEmptyState(true);
        grid.style.display = dataRows > 0 ? '' : 'none';

        if (counter) {
            var countText = editing ? '—' : (dataRows + (dataRows === 1 ? ' usuario' : ' usuarios'));
            if (counter.textContent !== countText) {
                counter.textContent = countText;
            }
        }
    }

    function initAutocomplete() {
        var input = document.querySelector('.usu-autocomplete-control .racInput');
        if (!input) {
            return;
        }
        if (!input.getAttribute('placeholder')) {
            input.setAttribute('placeholder', 'Buscar usuario...');
        }
        if (!input.getAttribute('aria-label')) {
            input.setAttribute('aria-label', 'Buscar usuario');
        }
    }

    function init() {
        cleanButtonText(document.getElementById('MainContent_btnGrabar'));
        cleanButtonText(document.getElementById('MainContent_btnGrabar0'));
        cleanButtonText(document.getElementById('MainContent_grabar'));
        initAutocomplete();
        initFilePicker();
        initGrid();
    }

    function scheduleInit() {
        window.setTimeout(init, 0);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init, { once: true });
    } else {
        init();
    }

    if (window.Sys && window.Sys.WebForms && window.Sys.WebForms.PageRequestManager) {
        try {
            window.Sys.WebForms.PageRequestManager.getInstance().add_endRequest(scheduleInit);
        } catch (ignore) { }
    }

    window.addEventListener('load', scheduleInit, { once: true });
}());
