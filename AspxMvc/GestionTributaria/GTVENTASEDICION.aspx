<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GTVENTASEDICION.aspx.cs" Inherits="AspxMvc.GestionTributaria.GTVENTASEDICION" MaintainScrollPositionOnPostback="true" %>
<%@ Register Src="~/Controls/PeriodicidadServicioInfo.ascx" TagPrefix="crm" TagName="PeriodicidadServicioInfo" %>
<%@ Register Src="~/GestionTributaria/ServicioDesglosePanel.ascx" TagPrefix="crm" TagName="ServicioDesglosePanel" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>.swal2-container { z-index: 20000 !important; }</style>
    <script type="text/javascript">
        (function () {
            var MAX_BYTES_ARCHIVO = <%= AspxMvc.GestionTributaria.VentaDevolucionArchivoValidator.MaxTamanoArchivoBytes %>;
            function mostrarAlertaTamano(nombreArchivo) {
                var msg = (nombreArchivo ? ('El archivo "' + nombreArchivo + '" ') : 'El archivo seleccionado ') +
                    'supera el tamaño máximo permitido de 10 MB. Selecciona un archivo de menor tamaño para continuar.';
                if (typeof Swal !== 'undefined' && Swal.fire) {
                    Swal.fire({ icon: 'warning', title: 'Archivo demasiado grande', text: msg, confirmButtonText: 'Entendido' });
                }
            }
            document.addEventListener('change', function (e) {
                var input = e.target;
                if (!input || input.tagName !== 'INPUT' || input.type !== 'file' || !input.files || !input.files.length) return;
                for (var i = 0; i < input.files.length; i++) {
                    if (input.files[i].size > MAX_BYTES_ARCHIVO) {
                        var nombre = input.files[i].name;
                        input.value = '';
                        mostrarAlertaTamano(nombre);
                        break;
                    }
                }
            }, true);
            document.addEventListener('DOMContentLoaded', function () {
                if (window.location.search.indexOf('errTamano=1') !== -1) {
                    mostrarAlertaTamano('');
                    if (window.history && window.history.replaceState) {
                        var cleanUrl = window.location.href.replace(/([?&])errTamano=1(&|$)/, function (m, p1, p2) {
                            return p2 === '&' ? p1 : '';
                        }).replace(/[?&]$/, '');
                        window.history.replaceState(null, '', cleanUrl);
                    }
                }
            });
        })();
    </script>
    <script type="text/javascript">
        function permitirNumeroDecimal(e, input) {
            var key = e.key || String.fromCharCode(e.which || e.keyCode);
            if (key === "Backspace" || key === "Tab" || key === "Delete" || key === "ArrowLeft" || key === "ArrowRight") return true;
            if (!/[0-9.,]/.test(key)) return false;
            if ((key === "." || key === ",") && (input.value.indexOf(".") >= 0 || input.value.indexOf(",") >= 0)) return false;
            return true;
        }

        function filtrarNumeroDecimal(input) {
            input.value = input.value.replace(/[^0-9.,]/g, "");
        }

        function marcarContratoFirmado(input) {
            if (!input || !input.files || input.files.length === 0) return;
            var opcionSi = document.querySelector('input[name="<%= rblContratoFirmado.UniqueID %>"][value="SI"]');
            if (opcionSi) opcionSi.checked = true;
        }

        function habilitarFechaEntregaEdicion(picker) {
            if (!picker) return;
            var puedeEditar = <%= PuedeEditarFechaEntrega ? "true" : "false" %>;
            var dateInput = picker.get_dateInput && picker.get_dateInput();
            if (!puedeEditar) {
                if (picker.set_enabled) picker.set_enabled(false);
                if (dateInput) {
                    if (dateInput.set_enabled) dateInput.set_enabled(false);
                    if (dateInput.set_readOnly) dateInput.set_readOnly(true);
                    var inputRo = dateInput.get_element && dateInput.get_element();
                    if (inputRo && inputRo.tagName !== 'INPUT') inputRo = inputRo.querySelector('input');
                    if (inputRo) {
                        inputRo.setAttribute('readonly', 'readonly');
                        inputRo.setAttribute('disabled', 'disabled');
                    }
                }
                return;
            }
            if (picker.set_enabled) picker.set_enabled(true);
            if (!dateInput) return;
            if (dateInput.set_enabled) dateInput.set_enabled(true);
            if (dateInput.set_readOnly) dateInput.set_readOnly(false);
            var input = dateInput.get_element && dateInput.get_element();
            if (input && input.tagName !== 'INPUT') input = input.querySelector('input');
            if (input) {
                input.removeAttribute('readonly');
                input.removeAttribute('disabled');
            }
        }

        function ajustarPeriodoEdicion() {
            var panel = document.getElementById('<%= pnlPeriodosContenedor.ClientID %>');
            if (!panel) return;
            panel.style.display = '';
            var campos = panel.querySelectorAll('input:not([type="hidden"]), select, textarea');
            var hayCamposVisibles = Array.prototype.some.call(campos, function (campo) {
                return campo.getClientRects().length > 0;
            });
            panel.style.display = hayCamposVisibles ? '' : 'none';
        }

        function renderCondicionesPagoEdicion() {
            var select = document.querySelector("[id$='ddlCondiciones']");
            if (!select) return;

            var options = Array.prototype.filter.call(select.options, function (option) {
                var text = option && option.text ? option.text.replace(/\s+/g, ' ').trim() : '';
                return option && option.value && text && option.style.display !== 'none' && !/^selecc/i.test(text);
            });
            if (!options.length) return;

            select.classList.add('choice-source-hidden');
            var host = select.nextElementSibling;
            if (!host || !host.classList.contains('sales-condiciones-choices')) {
                host = document.createElement('div');
                select.parentNode.insertBefore(host, select.nextSibling);
            }

            host.className = 'sales-condiciones-choices choice-chip-row';
            host.innerHTML = '';
            options.forEach(function (option) {
                var button = document.createElement('button');
                button.type = 'button';
                button.className = 'choice-chip' + (option.selected ? ' is-active' : '');
                button.textContent = option.text;
                button.onclick = function () {
                    if (select.value === option.value) return;
                    select.value = option.value;
                    var inline = select.getAttribute('onchange');
                    if (inline) new Function(inline).call(select);
                    else if (window.__doPostBack) __doPostBack(select.name, '');
                };
                host.appendChild(button);
            });
        }

        document.addEventListener('DOMContentLoaded', function () {
            ajustarPeriodoEdicion();
            renderCondicionesPagoEdicion();
            if (window.Sys && Sys.Application) {
                Sys.Application.add_load(ajustarPeriodoEdicion);
                Sys.Application.add_load(renderCondicionesPagoEdicion);
            }
        });
    </script>
    <style>
        .header-minimalist {
            background-color: #ffffff;
            padding: 20px 10px;
            border-radius: 12px;
            border: 1px solid #e2e8f0; /* Un borde gris muy suave */
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05); /* Sombra casi imperceptible */
            width: 100%;
            max-width: 1200px;
            display: flex;
            justify-content: center;
            align-items: center;
            box-sizing: border-box;
            margin-bottom: 30px;
            margin: 0 auto;
        }

        .header-content {
            text-align: center;
        }

        .header-subtitle {
            display: block;
            color: #64748b; /* Gris azulado suave */
            font-size: 0.85rem;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: 0.1em;
            margin-bottom: 4px;
        }

        .main-title {
            color: #0f172a; /* Azul muy oscuro, casi negro */
            font-family: 'Inter', 'Segoe UI', sans-serif;
            font-weight: 800;
            font-size: 2.2rem;
            margin: 0;
            letter-spacing: -0.02em;
        }

        .status-badge {
            display: inline-block;
            margin-top: 15px;
            padding: 4px 12px;
            background-color: #f1f5f9;
            color: #475569;
            border-radius: 9999px;
            font-size: 0.75rem;
            font-weight: 500;
            border: 1px solid #e2e8f0;
        }
    </style>
    <style>
        .main-container-modern {
            width: 100%;
            max-width: 1200px;
            margin: 0 auto;
            padding: 20px;
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 5px 15px rgba(0,0,0,0.05);
        }

        .row-grid {
            display: grid;
            grid-template-columns: 1fr 350px; /* Columna principal y lateral fija */
            gap: 30px;
            margin-bottom: 20px;
        }

        .row-flex {
            display: flex;
            margin-bottom: 20px;
        }

        .form-group {
            margin-bottom: 15px;
        }

        .label-modern {
            display: block;
            font-weight: 600;
            color: #475569;
            font-size: 0.85rem;
            margin-bottom: 5px;
        }

        .input-modern {
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 8px;
            color: #1e293b;
        }

        .section-divider {
            border-bottom: 1px solid #f1f5f9;
            margin: 25px 0;
            position: relative;
        }

            .section-divider span {
                background: #fff;
                padding-right: 15px;
                color: #64748b;
                font-weight: 700;
                text-transform: uppercase;
                font-size: 0.8rem;
            }

        .btn-modern-action {
            background: #f1f5f9;
            padding: 10px 20px;
            border-radius: 8px;
            text-decoration: none;
            color: #475569;
            font-weight: 600;
            display: inline-block;
            transition: 0.3s;
        }

            .btn-modern-action:hover {
                background: #e2e8f0;
            }

        .text-help {
            font-size: 0.75rem;
            color: #94a3b8;
            font-style: italic;
        }

        /* Ajuste para pantallas pequeÃ¯Â¿Â½as */
        @media (max-width: 900px) {
            .row-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .main-card-service {
            background: #fff;
            border-radius: 15px;
            box-shadow: 0 10px 25px rgba(0,0,0,0.05);
            border: 1px solid #edf2f7;
            overflow: hidden;
            margin-top: 25px;
        }

        body.module-comercial .app-content #salesClientHeader,
        body.module-comercial .app-content #salesAssignmentHeader,
        body.module-comercial .app-content #salesServiceHeader,
        body.module-comercial .app-content #salesSummaryHeader,
        #salesClientHeader,
        #salesAssignmentHeader,
        #salesServiceHeader,
        #salesSummaryHeader,
        .section-header-modern {
            display: flex !important;
            justify-content: flex-start !important;
            align-items: flex-start !important;
            min-height: 62px !important;
            padding: 13px 18px !important;
            border-bottom: 1px solid #b7cae0 !important;
            background: #e4effb !important;
            text-align: left !important;
            box-sizing: border-box !important;
        }

        body.module-comercial .app-content #salesClientHeader::before,
        body.module-comercial .app-content #salesAssignmentHeader::before,
        body.module-comercial .app-content #salesServiceHeader::before,
        body.module-comercial .app-content #salesSummaryHeader::before,
        #salesClientHeader::before,
        #salesAssignmentHeader::before,
        #salesServiceHeader::before,
        #salesSummaryHeader::before,
        .section-header-modern::before {
            display: none !important;
            content: none !important;
        }

        #salesClientHeader > div,
        #salesAssignmentHeader > div,
        #salesServiceHeader > div,
        #salesSummaryHeader > div,
        .section-header-modern > div {
            width: 100%;
            text-align: left !important;
        }

        #salesClientHeader h3,
        #salesClientHeader p,
        #salesAssignmentHeader h3,
        #salesAssignmentHeader p,
        #salesServiceHeader h3,
        #salesServiceHeader p,
        #salesSummaryHeader h3,
        #salesSummaryHeader p,
        .section-header-modern h3,
        .section-header-modern p {
            margin-left: 0 !important;
            margin-right: 0 !important;
            text-align: left !important;
        }

        #salesClientHeader h3,
        #salesAssignmentHeader h3,
        #salesServiceHeader h3,
        #salesSummaryHeader h3,
        .section-header-modern h3 {
            color: #123f6d !important;
            text-transform: uppercase !important;
            font-size: 1.1rem !important;
            font-weight: 800 !important;
            letter-spacing: .02em !important;
            margin-bottom: 4px !important;
        }

        #salesClientHeader p,
        #salesAssignmentHeader p,
        #salesServiceHeader p,
        #salesSummaryHeader p,
        .section-header-modern p {
            color: #536b82 !important;
            font-size: 0.85rem !important;
            margin: 0 !important;
        }

        .service-grid-layout {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 25px;
            padding: 25px;
        }

        .label-modern {
            display: block;
            font-size: 0.8rem;
            font-weight: 700;
            color: #4a5568;
            margin-bottom: 6px;
            text-transform: uppercase;
        }

        .input-modern-full {
            width: 100%;
            padding: 8px 12px;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            outline: none;
        }

        .price-summary-card {
            background: #f8fafc;
            padding: 15px;
            border-radius: 10px;
            margin-top: 20px;
            border-left: 4px solid #4B6D80;
        }

        .price-row {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 8px;
        }

        .total-row {
            border-top: 2px solid #e2e8f0;
            margin-top: 10px;
            padding-top: 10px;
        }

        .total-amount {
            font-size: 1.4rem;
            font-weight: 800;
            color: #1a202c;
        }

        .requirements-panel {
            background: antiquewhite;
            border-radius: 8px;
            margin-top: 15px;
            padding: 10px;
        }

        .req-title {
            text-align: center;
            font-weight: bold;
            background: #17a2b8;
            color: white;
            border-radius: 4px;
            margin-bottom: 10px;
            padding: 5px;
        }

        .flex-row-wrap {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: center;
        }

        .input-modern-small {
            width: 60px;
            border-radius: 4px;
            border: 1px solid #ccc;
            padding: 4px;
        }

        .input-modern-mid {
            border-radius: 4px;
            border: 1px solid #ccc;
            padding: 4px;
        }

        .input-price {
            width: 100px;
            text-align: center;
            border-radius: 6px;
            border: 1px solid #cbd5e0;
            padding: 5px;
        }

        .service-values-panel .price-row {
            display: grid !important;
            grid-template-columns: minmax(0, 1fr) !important;
            grid-template-rows: 22px 40px minmax(26px, auto) !important;
            text-align: center !important;
            align-items: center !important;
            align-content: start !important;
            gap: 6px !important;
            min-height: 118px !important;
            height: 100% !important;
        }
        .service-values-panel .price-row .dsg-precio-composicion {
            grid-row: 3 !important;
            align-self: start !important;
            font-size: 11px !important;
            color: #64748b !important;
            line-height: 1.25 !important;
            white-space: normal !important;
        }

        .service-values-panel .price-row label,
        .service-values-panel .price-row > span:first-child {
            justify-content: center !important;
            text-align: center !important;
            width: 100% !important;
        }

        .service-values-panel input,
        .service-values-panel select,
        .service-values-panel .input-price,
        .service-values-panel .input-mini,
        .service-values-panel .total-amount,
        .service-values-panel .text-bold,
        .service-values-panel .text-bold-blue {
            text-align: center !important;
        }

        .service-values-panel .total-amount,
        .service-values-panel .text-bold,
        .service-values-panel .text-bold-blue {
            display: block !important;
            width: 100% !important;
            text-align: center !important;
        }

        .textarea-style {
            font-family: sans-serif;
            resize: vertical;
        }

        @media (max-width: 850px) {
            .service-grid-layout {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .summary-container-modern {
            margin-top: 25px;
            margin-bottom: 24px;
            padding: 0 !important;
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #edf2f7;
            overflow: hidden;
            box-shadow: 0 5px 15px rgba(0,0,0,0.05);
        }

        .grids-layout {
            display: flex;
            flex-direction: column;
            gap: 20px;
            align-items: center;
            padding: 20px;
            width: 100%;
            box-sizing: border-box;
        }

        .grid-box {
            width: 100%;
            max-width: 100%;
            overflow-x: auto;
        }

        .modern-radgrid {
            border: none !important;
            box-shadow: 0 4px 12px rgba(0,0,0,0.05);
            border-radius: 8px;
        }

        /* Estilos de Botones */
        .actions-footer {
            display: flex;
            justify-content: center;
            gap: 15px;
            margin-top: 40px;
            padding: 20px;
            border-top: 1px solid #eee;
        }

        .btn-modern {
            padding: 10px 25px;
            border: none;
            border-radius: 6px;
            font-weight: 600;
            cursor: pointer;
            transition: all 0.3s ease;
        }

        .btn-primary {
            background: #4B6D80;
            color: white;
        }

        .btn-wait {
            background: #cbd5e0;
            color: #2d3748;
        }

        .btn-flow {
            background: #e8f2ff;
            color: #1e527a;
        }

        .btn-update {
            background: #3182ce;
            color: white;
        }

        .btn-cancel {
            background: #e53e3e;
            color: white;
        }

        .btn-modern:hover {
            transform: translateY(-2px);
            box-shadow: 0 4px 8px rgba(0,0,0,0.15);
            filter: brightness(1.1);
        }

        .grid-select {
            padding: 4px;
            border-radius: 4px;
            font-size: 11px;
        }
    </style>
    <style>
        .window-content-wrapper {
            padding: 20px;
            background-color: #ffffff;
        }

        .modal-footer-actions {
            margin-top: 20px;
            text-align: center;
            padding: 15px;
            border-top: 1px solid #eee;
        }

        .grid-textarea-light {
            width: 100%;
            min-width: 200px;
            border: 1px solid #dcdfe6;
            border-radius: 4px;
            padding: 5px;
            font-family: inherit;
            font-size: 12px;
            resize: vertical;
        }

        .checkbox-wrapper {
            display: inline-flex;
            align-items: center;
            gap: 8px;
        }
        /* Modernización visual Editar Venta (solo presentación) */
        .commercial-workflow .main-container-modern {
            max-width: 100% !important;
            width: 100% !important;
        }
        .commercial-workflow .period-box {
            background: #f8fbff !important;
            border: 1px solid #dbe7f5 !important;
            border-radius: 10px !important;
            padding: 16px 18px !important;
            width: 100% !important;
            box-sizing: border-box !important;
        }
        .commercial-workflow #cblRentaPeriodosEdicion,
        .commercial-workflow #chkRequisitos {
            width: auto !important;
            border-collapse: separate !important;
            border-spacing: 12px 6px !important;
        }
        .commercial-workflow #cblRentaPeriodosEdicion td,
        .commercial-workflow #chkRequisitos td {
            display: inline-flex !important;
            align-items: center !important;
            gap: 8px !important;
            padding: 4px 10px 4px 0 !important;
            vertical-align: middle !important;
        }
        .commercial-workflow #cblRentaPeriodosEdicion input[type="checkbox"],
        .commercial-workflow #chkRequisitos input[type="checkbox"],
        .commercial-workflow .period-box input[type="checkbox"] {
            position: static !important;
            float: none !important;
            accent-color: #0284c7;
            width: 16px !important;
            height: 16px !important;
            margin: 0 !important;
            flex: none !important;
            opacity: 1 !important;
            cursor: pointer;
        }
        .commercial-workflow input[type="checkbox"]:checked + label,
        .commercial-workflow .period-box td label,
        .commercial-workflow #cblRentaPeriodosEdicion label,
        .commercial-workflow #chkRequisitos label {
            position: static !important;
            display: inline-block !important;
            margin: 0 !important;
            padding: 0 !important;
            background: transparent !important;
            color: #1e293b !important;
            font-weight: 600 !important;
            font-size: 13px !important;
            line-height: 1.3 !important;
            cursor: pointer;
        }
        .commercial-workflow .RadComboBox,
        .commercial-workflow .RadPicker {
            width: 100% !important;
        }
        .commercial-workflow .RadComboBoxDropDown,
        .commercial-workflow .RadCalendarPopup {
            z-index: 10060 !important;
        }
        .commercial-workflow .RadPicker_Bootstrap .riTextBox[disabled],
        .commercial-workflow .RadPicker_Default .riTextBox[disabled],
        .commercial-workflow .RadPicker input[readonly] {
            background-color: #f1f5f9 !important;
            color: #64748b !important;
            cursor: not-allowed !important;
        }
            text-align: center;
            transform: scale(1.2);
        }

        .select-link {
            color: #3182ce !important;
            font-weight: bold;
            text-decoration: none;
        }

            .select-link:hover {
                text-decoration: underline;
            }

        .id-label-hidden {
            display: none;
        }
    </style>
    <link rel="stylesheet" href="../Content/ventas-servicios.css?v=20261019-proveedor-compacto" />

    <script src="../Scripts/ventas-anexo-patrimonial.js?v=20260908-modalfix" type="text/javascript"></script>
    <style>
        .crm-devolucion-docs { background:#f8fbff; border:1px solid #cfe2f5; border-radius:12px; padding:16px 18px; margin-top:16px; box-sizing:border-box; }
        .crm-devolucion-docs__header { display:flex; align-items:flex-start; justify-content:space-between; flex-wrap:wrap; gap:12px; margin-bottom:14px; }
        .crm-devolucion-docs__title { color:#075985; font-weight:700; font-size:14px; margin:0 0 4px 0; }
        .crm-devolucion-docs__desc { color:#475569; font-size:12px; margin:0; line-height:1.45; }
        .crm-devolucion-docs__badge { flex:0 0 auto; display:inline-flex; align-items:center; gap:6px; color:#075985; background:#e0f2fe; border:1px solid #bae6fd; border-radius:999px; padding:4px 10px; font-size:11px; font-weight:700; }
        .crm-devolucion-docs__form { display:grid; grid-template-columns:minmax(180px, 230px) minmax(0, 1fr); gap:14px; align-items:end; }
        .crm-devolucion-docs__form--with-action { grid-template-columns:minmax(180px, 230px) minmax(0, 1fr) auto; }
        .crm-devolucion-docs__field { min-width:0; display:flex; flex-direction:column; gap:6px; }
        .crm-devolucion-docs__select { width:100%; min-height:36px; padding:7px 9px; border:1px solid #b9d4ee; border-radius:8px; background:#fff; color:#0f172a; font-size:12px; box-sizing:border-box; }
        .crm-devolucion-docs__file { width:100%; max-width:100%; box-sizing:border-box; padding:8px 10px; border:1px solid #b9d4ee; border-radius:8px; background:#fff; color:#0f172a; font-size:12px; }
        .crm-devolucion-docs__hint { color:#64748b; font-size:11px; line-height:1.4; }
        .crm-devolucion-docs__list { display:flex; flex-direction:column; gap:8px; margin-top:14px; }
        .crm-devolucion-docs__empty { color:#64748b; font-size:12px; padding:10px 12px; border:1px dashed #cbd5e1; border-radius:8px; background:#fff; }
        .crm-devolucion-docs__item { display:flex; align-items:center; justify-content:space-between; flex-wrap:wrap; gap:12px; border:1px solid #dbeafe; border-radius:9px; background:#fff; padding:9px 12px; min-width:0; }
        .crm-devolucion-docs__item-info { display:flex; align-items:center; gap:9px; min-width:0; flex:1 1 auto; }
        .crm-devolucion-docs__item-icon { color:#b91c1c; font-size:16px; flex:0 0 auto; }
        .crm-devolucion-docs__item-copy { display:flex; flex-direction:column; gap:2px; min-width:0; }
        .crm-devolucion-docs__item-name { color:#0f172a; font-size:12px; font-weight:600; overflow-wrap:anywhere; }
        .crm-devolucion-docs__item-size { color:#64748b; font-size:10px; }
        .crm-devolucion-docs__item-type { display:flex; align-items:center; flex-wrap:wrap; gap:8px; flex:0 1 260px; min-width:0; }
        .crm-devolucion-docs__item-label { color:#075985; font-size:11px; font-weight:700; white-space:nowrap; }
        .crm-devolucion-docs__item-type .crm-devolucion-docs__select { min-width:130px; }
        .crm-devolucion-docs__message { display:block; margin-top:10px; font-size:12px; }
        .crm-devolucion-docs__remove { display:inline-flex; align-items:center; justify-content:center; min-height:36px; padding:0 12px; border:1px solid #fecaca; border-radius:8px; background:#fff; color:#b91c1c; font-size:11px; font-weight:700; cursor:pointer; text-decoration:none; white-space:nowrap; }
        .crm-devolucion-docs__remove:hover { background:#fef2f2; text-decoration:none; }
        .crm-devolucion-docs__actions { display:flex; justify-content:flex-end; align-items:end; }
        .crm-devolucion-docs__upload { min-width:150px; }
        .crm-devolucion-docs__existing { margin-top:18px; padding-top:14px; border-top:1px dashed #cbd5e1; }
        .crm-devolucion-docs__existing-title { color:#075985; font-weight:700; font-size:12px; margin-bottom:8px; }
        .crm-devolucion-docs__table-wrap { width:100%; overflow-x:auto; -webkit-overflow-scrolling:touch; }
        .crm-devolucion-docs__table { width:100%; min-width:560px; }
        .crm-devolucion-docs__inner { width:100%; max-width:980px; margin:0 auto; }
        .crm-devolucion-docs__toolbar { display:flex; justify-content:center; align-items:flex-end; gap:12px; flex-wrap:wrap; }
        .crm-devolucion-docs__toolbar-field { display:flex; flex-direction:column; gap:6px; min-width:260px; max-width:360px; width:100%; }
        .crm-devolucion-docs__add { min-width:190px; }
        .crm-devolucion-docs__pending { display:flex; flex-direction:column; gap:10px; margin-top:14px; }
        .crm-devolucion-docs__pending-row { display:grid; grid-template-columns:minmax(180px,220px) minmax(0,1fr) auto; gap:12px; align-items:end; background:#fff; border:1px solid #dbeafe; border-radius:9px; padding:10px 12px; }
        .crm-devolucion-docs__pending-field { display:flex; flex-direction:column; gap:5px; min-width:0; }
        .crm-devolucion-docs__pending-label { color:#075985; font-size:11px; font-weight:700; }
        .crm-devolucion-docs__pending-file { width:100%; box-sizing:border-box; padding:7px 9px; border:1px solid #b9d4ee; border-radius:8px; background:#fff; font-size:12px; }
        .crm-devolucion-docs__pending-meta { display:flex; align-items:center; gap:8px; }
        .crm-devolucion-docs__pending-file-row { display:flex; align-items:center; gap:8px; min-width:0; }
        .crm-devolucion-docs__pending-file-row .crm-devolucion-docs__pending-file { flex:1 1 auto; min-width:0; min-height:36px; }
        .crm-devolucion-docs__pending-state { flex:0 0 auto; white-space:nowrap; }
        .crm-devolucion-docs__add { display:inline-flex; align-items:center; justify-content:center; min-height:36px; }
        .crm-devolucion-docs__pending-state { color:#0369a1; background:#e0f2fe; border:1px solid #bae6fd; border-radius:999px; padding:2px 8px; font-size:10px; font-weight:700; }
        .crm-devolucion-docs__pending-actions { display:flex; justify-content:flex-end; align-items:end; }
        .crm-devolucion-docs__actions { justify-content:center; }
        @media (max-width: 760px) {
            .crm-devolucion-docs__toolbar { flex-direction:column; align-items:stretch; }
            .crm-devolucion-docs__toolbar-field { max-width:none; }
            .crm-devolucion-docs__pending-row { grid-template-columns:1fr; }
            .crm-devolucion-docs__pending-actions { justify-content:stretch; }
            .crm-devolucion-docs__pending-actions .crm-devolucion-docs__remove { width:100%; }
        }
        @media (max-width: 900px) {
            .crm-devolucion-docs__form,
            .crm-devolucion-docs__form--with-action { grid-template-columns:1fr; }
            .crm-devolucion-docs__actions { justify-content:stretch; }
            .crm-devolucion-docs__upload { width:100%; }
        }
        @media (max-width: 760px) {
            .crm-devolucion-docs { padding:14px; }
            .crm-devolucion-docs__item { flex-direction:column; align-items:stretch; }
            .crm-devolucion-docs__item-type { flex:1 1 auto; }
            .crm-devolucion-docs__item-type .crm-devolucion-docs__select { width:100%; max-width:none; }
        }
    </style>
    <script type="text/javascript">
        function agregarDocumentoDevolucion() {
            var ddl = document.getElementById('<%= ddlTipoDocumentoDevolucion.ClientID %>');
            var cont = document.getElementById('divDocumentosDevolucionPendientes');
            if (!ddl || !cont) return;

            var idx = cont.getAttribute('data-next') || '0';
            cont.setAttribute('data-next', String(Number(idx) + 1));

            var fila = document.createElement('div');
            fila.className = 'crm-devolucion-docs__pending-row';

            var campoTipo = document.createElement('div');
            campoTipo.className = 'crm-devolucion-docs__pending-field';
            var labelTipo = document.createElement('label');
            labelTipo.className = 'crm-devolucion-docs__pending-label';
            labelTipo.textContent = 'Tipo documental';
            var selectTipo = document.createElement('select');
            selectTipo.className = 'crm-devolucion-docs__select';
            selectTipo.name = 'docDevTipo_' + idx;
            selectTipo.innerHTML = ddl.innerHTML;
            selectTipo.value = ddl.value;
            campoTipo.appendChild(labelTipo);
            campoTipo.appendChild(selectTipo);

            var campoArchivo = document.createElement('div');
            campoArchivo.className = 'crm-devolucion-docs__pending-field';
            var labelArchivo = document.createElement('label');
            labelArchivo.className = 'crm-devolucion-docs__pending-label';
            labelArchivo.textContent = 'Archivo PDF';
            var inputArchivo = document.createElement('input');
            inputArchivo.type = 'file';
            inputArchivo.name = 'docDevArchivo_' + idx;
            inputArchivo.accept = '.pdf,application/pdf';
            inputArchivo.className = 'crm-devolucion-docs__pending-file';
            var estado = document.createElement('span');
            estado.className = 'crm-devolucion-docs__pending-state';
            estado.textContent = 'Pendiente';
            var filaArchivo = document.createElement('div');
            filaArchivo.className = 'crm-devolucion-docs__pending-file-row';
            filaArchivo.appendChild(inputArchivo);
            filaArchivo.appendChild(estado);
            campoArchivo.appendChild(labelArchivo);
            campoArchivo.appendChild(filaArchivo);

            var acciones = document.createElement('div');
            acciones.className = 'crm-devolucion-docs__pending-actions';
            var quitar = document.createElement('button');
            quitar.type = 'button';
            quitar.className = 'crm-devolucion-docs__remove';
            quitar.textContent = 'Quitar';
            quitar.onclick = function () {
                if (fila.parentNode) fila.parentNode.removeChild(fila);
            };
            acciones.appendChild(quitar);

            fila.appendChild(campoTipo);
            fila.appendChild(campoArchivo);
            fila.appendChild(acciones);
            cont.appendChild(fila);
        }

        (function () {
            var pendingHolder = null;

            function esServicioRentaActivo() {
                var ddl = document.querySelector("[id$='ddlServicios']");
                if (!ddl || ddl.selectedIndex < 0) return false;
                var txt = (ddl.options[ddl.selectedIndex].text || "").toUpperCase();
                var val = ddl.value || "";
                return val === "97" || val === "98" || val === "68" || val === "69"
                    || txt.indexOf("RECLAMO DE RENTA") >= 0 || txt.indexOf("RECLAMO RENTA") >= 0;
            }

            function obtenerContenedorCache() {
                if (!pendingHolder) {
                    pendingHolder = document.getElementById('divDocDevPendingPreserve');
                    if (!pendingHolder) {
                        pendingHolder = document.createElement('div');
                        pendingHolder.id = 'divDocDevPendingPreserve';
                        pendingHolder.style.display = 'none';
                        document.body.appendChild(pendingHolder);
                    }
                }
                return pendingHolder;
            }

            window.preservarDocumentosDevolucionPendientes = function () {
                var cache = obtenerContenedorCache();
                if (!esServicioRentaActivo()) {
                    if (cache) cache.innerHTML = '';
                    return;
                }
                var cont = document.getElementById('divDocumentosDevolucionPendientes');
                if (!cont || cont.children.length === 0) return;

                cache.innerHTML = '';
                var nextIdx = cont.getAttribute('data-next');
                if (nextIdx) {
                    cache.setAttribute('data-next', nextIdx);
                }
                while (cont.firstChild) {
                    cache.appendChild(cont.firstChild);
                }
            };

            window.restaurarDocumentosDevolucionPendientes = function () {
                var cache = document.getElementById('divDocDevPendingPreserve');
                if (!cache || cache.children.length === 0) return;
                if (!esServicioRentaActivo()) {
                    cache.innerHTML = '';
                    return;
                }
                var cont = document.getElementById('divDocumentosDevolucionPendientes');
                if (!cont) return;

                var nextIdx = cache.getAttribute('data-next');
                if (nextIdx) {
                    cont.setAttribute('data-next', nextIdx);
                }
                while (cache.firstChild) {
                    cont.appendChild(cache.firstChild);
                }
            };

            function inicializarPreservacionDocumentos() {
                if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                    var prm = Sys.WebForms.PageRequestManager.getInstance();
                    if (!prm._docDevPreserveHooked) {
                        prm.add_pageLoading(function () {
                            window.preservarDocumentosDevolucionPendientes();
                        });
                        prm.add_pageLoaded(function () {
                            window.restaurarDocumentosDevolucionPendientes();
                        });
                        prm._docDevPreserveHooked = true;
                    }
                }
            }

            if (window.Sys && Sys.Application) {
                Sys.Application.add_load(inicializarPreservacionDocumentos);
            } else {
                document.addEventListener('DOMContentLoaded', inicializarPreservacionDocumentos);
            }
        })();
    </script>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <style>
        .app-content .sales-edit-workflow .sales-service-card .sales-service-config > .service-selection-grid {
            grid-column: 1 / -1 !important;
            display: grid !important;
            grid-template-columns: repeat(2, minmax(0, 1fr)) !important;
            width: 100% !important;
            max-width: none !important;
            justify-self: stretch !important;
            gap: 12px 18px !important;
        }

        .app-content .sales-edit-workflow .sales-service-card .service-selection-grid > .form-item {
            width: 100% !important;
            min-width: 0 !important;
            margin: 0 !important;
        }

        .app-content .sales-edit-workflow .sales-service-card .service-selection-grid select,
        .app-content .sales-edit-workflow .sales-service-card .service-selection-grid input {
            width: 100% !important;
            max-width: none !important;
            box-sizing: border-box !important;
        }

        .app-content .sales-edit-workflow .sales-service-card .sales-service-config > .sales-edit-payment {
            grid-column: 1 / span 6 !important;
            width: 100% !important;
            max-width: none !important;
            justify-self: stretch !important;
        }

        .app-content .sales-edit-workflow .sales-payment-details {
            grid-column: 1 / -1 !important;
            display: grid !important;
            grid-template-columns: repeat(3, minmax(0, 1fr)) !important;
            gap: 14px !important;
            width: 100% !important;
        }

        .app-content .sales-edit-workflow .sales-condiciones-choices.choice-chip-row {
            display: flex !important;
            flex-wrap: nowrap !important;
            align-items: center;
            width: 100%;
        }

        .app-content .sales-edit-workflow .sales-condiciones-choices .choice-chip {
            flex: 0 0 auto !important;
            width: auto !important;
            white-space: nowrap;
            text-transform: uppercase;
        }

        .app-content .sales-edit-workflow .payment-condition-status {
            display: block;
            margin-top: 8px;
            color: #a34700 !important;
            font-size: 12px;
            font-weight: 700;
        }

        @media (max-width: 640px) {
            .app-content .sales-edit-workflow .sales-service-card .sales-service-config > .service-selection-grid {
                grid-template-columns: minmax(0, 1fr) !important;
            }
            .app-content .sales-edit-workflow .sales-payment-details {
                grid-template-columns: minmax(0, 1fr) !important;
            }
        }

        .app-content .sales-edit-workflow.crm-reference-layout .sales-section-heading {
            display: flex !important;
            justify-content: flex-start !important;
            align-items: center !important;
            text-align: left !important;
            background: #e4effb !important;
            border-bottom: 1px solid #b7cae0 !important;
        }

        .app-content .sales-edit-workflow.crm-reference-layout .sales-section-heading::before {
            display: none !important;
        }

        .app-content .sales-edit-workflow.crm-reference-layout .sales-section-heading > div,
        .app-content .sales-edit-workflow.crm-reference-layout .sales-section-heading h3,
        .app-content .sales-edit-workflow.crm-reference-layout .sales-section-heading p {
            width: 100%;
            margin-left: 0 !important;
            text-align: left !important;
        }

        .app-content .sales-edit-workflow .sales-service-card .sales-service-details {
            grid-template-columns: minmax(0, 1fr) !important;
            grid-template-rows: auto !important;
        }

        .app-content .sales-edit-workflow .sales-service-details > #asesoria-inputs-container {
            grid-column: 1 !important;
            grid-row: auto !important;
            display: grid !important;
            width: 100% !important;
            max-width: 760px;
            grid-template-columns: repeat(2, minmax(0, 1fr)) !important;
            gap: 12px 18px !important;
        }

        .app-content .sales-edit-workflow #asesoria-inputs-container > .sales-field-vendedor,
        .app-content .sales-edit-workflow #asesoria-inputs-container > .sales-field-detalle,
        .app-content .sales-edit-workflow #asesoria-inputs-container > .sales-field-especificaciones,
        .app-content .sales-edit-workflow #asesoria-inputs-container > #divDetalleHeaderEdicion {
            grid-column: 1 / -1 !important;
        }

        .app-content .sales-edit-workflow #asesoria-inputs-container > .sales-field-fecha-venta {
            grid-column: 1 !important;
        }

        .app-content .sales-edit-workflow #asesoria-inputs-container > .sales-field-fecha-entrega {
            grid-column: 2 !important;
        }

        .app-content .sales-edit-workflow #asesoria-inputs-container > .form-item {
            min-width: 0 !important;
            width: 100% !important;
            margin: 0 !important;
        }

        .app-content .sales-edit-workflow .sales-service-card .sales-service-details > .requirements-panel {
            grid-column: 1 !important;
            grid-row: auto !important;
        }

        .app-content .sales-edit-workflow #divDetalleHeaderEdicion,
        .app-content .sales-edit-workflow .sales-service-details .req-title,
        .app-content .sales-edit-workflow .sales-edit-price-heading {
            grid-column: 1 / -1 !important;
            width: 100%;
            margin: 0 !important;
            padding: 10px 14px !important;
            border: 0 !important;
            border-left: 3px solid #1557c0 !important;
            border-bottom: 1px solid #b7cae0 !important;
            border-radius: 0 !important;
            background: #e4effb !important;
            color: #123f6d !important;
            font-weight: 800 !important;
            text-align: left !important;
            box-sizing: border-box;
        }

        .app-content .sales-edit-workflow .sales-service-card .service-values-panel > .price-row input[type="text"],
        .app-content .sales-edit-workflow .sales-service-card .service-values-panel > .price-row select,
        .app-content .sales-edit-workflow .sales-service-card .service-values-panel > .price-row .total-amount,
        .app-content .sales-edit-workflow .sales-service-card .service-values-panel > .price-row .text-bold,
        .app-content .sales-edit-workflow .sales-service-card .service-values-panel > .price-row .text-bold-blue {
            text-align: center !important;
        }

        @media (max-width: 640px) {
            .app-content .sales-edit-workflow .sales-service-card .sales-service-config > .sales-edit-payment {
                grid-column: 1 / -1 !important;
            }
            .app-content .sales-edit-workflow .sales-service-details > #asesoria-inputs-container {
                grid-template-columns: minmax(0, 1fr) !important;
            }
            .app-content .sales-edit-workflow #asesoria-inputs-container > .form-item {
                grid-column: 1 / -1 !important;
            }
        }
    </style>
    <asp:UpdatePanel ID="UpdatePanel1" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
        <ContentTemplate>
            <div class="commercial-workflow crm-reference-layout commercial-workflow--sales commercial-workflow--no-sidebar sales-edit-workflow" style="margin: 0 auto; background-color: white">
                <div class="header-minimalist crm-page-header">
                    <div class="header-content">
                        <span class="header-subtitle crm-page-kicker">Gesti&oacute;n de Operaciones</span>
                        <h2 class="main-title">Editar Venta de Servicios</h2>
                        <p class="crm-page-description">Localice el registro, actualice su configuraci&oacute;n y confirme los valores antes de guardar los cambios.</p>
                        <asp:Label ID="lblPago" runat="server" Visible="false" CssClass="status-badge"></asp:Label>
                    </div>
                </div>
                <div class="main-container-modern">

                    <div class="crm-stage-flow crm-stepper" role="list" aria-label="Etapas de actualizaci&oacute;n de la venta">
                        <div class="crm-stage-item" role="listitem">
                            <strong>1 Selecci&oacute;n</strong>
                            <span>Venta y cliente</span>
                        </div>
                        <div class="crm-stage-item" role="listitem">
                            <strong>2 Servicio</strong>
                            <span>Detalle contratado</span>
                        </div>
                        <div class="crm-stage-item" role="listitem">
                            <strong>3 Valores</strong>
                            <span>IVA y saldo</span>
                        </div>
                        <div class="crm-stage-item" role="listitem">
                            <strong>4 Confirmaci&oacute;n</strong>
                            <span>Guardar o enviar</span>
                        </div>
                    </div>

                    <section class="crm-section crm-section--client" aria-labelledby="crmEdicionClienteTitulo">
                        <div id="salesClientHeader" class="section-header-modern crm-section-header sales-section-heading">
                            <div>
                                <h3 id="crmEdicionClienteTitulo">VENTA Y CLIENTE</h3>
                                <p>SELECCIONE LA ORDEN O BUSQUE AL CLIENTE PARA CARGAR LA OPERACION QUE DESEA ACTUALIZAR.</p>
                            </div>
                        </div>
                        <div class="crm-section-body">
                            <div class="row-flex crm-action-bar">
                                <div class="col-20">
                                    <asp:LinkButton ID="LinkButton2" runat="server" OnClick="LinkButton2_Click" CssClass="btn-modern-action" aria-haspopup="dialog">Seleccionar Orden</asp:LinkButton>
                                </div>
                            </div>

                            <div class="row-grid client-search-row crm-form-grid">
                                <div class="form-group col-main">
                                    <label class="label-modern">Filtro de busqueda por nombre:</label>
                                    <asp:LinkButton ID="LinkButton1" runat="server" OnClick="LinkButton1_Click" Visible="False" CssClass="link-small">Ver clientes sin servicio seleccionado en este mes</asp:LinkButton>

                                    <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" AutoPostBack="True" AllowCustomEntry="False" InputType="Token" OnClientEntryAdding="commercialSingleClientEntryAdding" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Width="100%">
                                    </telerik:RadAutoCompleteBox>

                                    <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>

                                    <asp:DropDownList ID="cbx_opcion" runat="server" AutoPostBack="True" Visible="False" Width="100%" CssClass="input-modern">
                                        <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                                        <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                                    </asp:DropDownList>
                                </div>

                                <div class="form-group col-side">
                                    <div class="form-item">
                                        <label class="label-modern" for="<%= txtCotizacion.ClientID %>">N.&ordm; de cotizaci&oacute;n <% if (EsOperacionActualCotizacion()) { %>*<% } %></label>
                                        <asp:TextBox ID="txtCotizacion" runat="server" CssClass="controlPersonalizado input-modern" MaxLength="50"></asp:TextBox>
                                    </div>
                                    <% if (!EsOperacionActualCotizacion()) { %>
                                    <div class="form-item">
                                         <label class="label-modern" for="<%= lblNumProceso.ClientID %>">N.&ordm; de proceso *</label>
                                        <asp:TextBox ID="lblNumProceso" runat="server" CssClass="controlPersonalizado input-modern" aria-required="true"></asp:TextBox>
                                     </div>
                                    <% } %>
                                     <div class="form-item">
                                         <label class="label-modern">Historial de la venta:</label>
                                         <asp:Literal ID="litHistorialVenta" runat="server" />
                                    </div>
                                </div>
                            </div>
                        </div>
                    </section>

                    <%--<div class="section-divider">
                    <span>Servicios con periodicidad</span>
                </div>--%>

                    <section class="crm-section crm-section--assignment" aria-labelledby="crmEdicionAsignacionTitulo">
                        <div id="salesAssignmentHeader" class="section-header-modern crm-section-header sales-section-heading">
                            <div>
                                <h3 id="crmEdicionAsignacionTitulo">ASIGNACI&Oacute;N COMERCIAL</h3>
                                <p>REVISE LA FECHA, LA PERIODICIDAD Y LOS  RESPONSABLES ASOCIADOS A LA VENTA.</p>
                            </div>
                        </div>
                        <div class="crm-section-body">
                            <div class="row-grid service-period-row crm-form-grid">
                                <div class="col-main">
                                    <label class="label-modern">Servicios con periodicidad:</label>
                                    <div class="grid-container-modern">
                                        <asp:Label ID="lblEstadoApro" runat="server" Visible="False"></asp:Label>
                                        <asp:DropDownList ID="ddlServiciosPeriodicos" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnSelectedIndexChanged="ddlServiciosPeriodicos_SelectedIndexChanged">
                                        </asp:DropDownList>
                                    </div>
                                </div>

                                <div class="col-side" style="display :none">

                                    <div class="form-group"   style="display: none">
                                        <label class="label-modern">
                                            <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                                            Ejecutivo de Cuenta:
                                        </label>
                                        <asp:Label ID="lblEjecutivoCuenta" runat="server" CssClass="text-data" Font-Size="Small"></asp:Label>
                                        <asp:DropDownList ID="ddlEjecutivoCuenta" runat="server" Width="100%" CssClass="input-modern" Visible="False"></asp:DropDownList>
                                        <asp:Label ID="lblIdEjecutivoCuenta" runat="server" Visible="False"></asp:Label>
                                    </div>


                                    <div class="form-group"   style="display: none">
                                        <label class="label-modern">Vendedor compartido:</label>
                                        <asp:DropDownList ID="cbxVendedor2" runat="server" Width="100%" CssClass="input-modern"></asp:DropDownList>
                                        <span class="text-help">*Sujeto a autorizacion</span>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </section>

                    <div class="main-card-service sales-service-card sales-service-card--edit crm-section" aria-labelledby="crmEdicionServicioTitulo">
                        <div id="salesServiceHeader" class="section-header-modern crm-section-header sales-section-heading">
                            <div>
                                <h3 id="crmEdicionServicioTitulo">SERVICIO, CONFIGURACI&Oacute;N Y VALORES</h3>
                                <p>ACTUALICE EL ALCANCE DEL SERVICIO Y VERIFIQUE EL TOTAL, EL ANTICIPO Y EL SALDO.</p>
                            </div>
                        </div>

                        <div class="sales-service-layout crm-section-body">
                            <div class="sales-service-config">

                                <div class="service-selection-grid">
                                    <div class="form-item">
                                        <label class="label-modern">Seleccione linea de servicio</label>
                                        <div class="flex-row">
                                            <asp:DropDownList ID="ddlServicioLinea" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlServicio_SelectedIndexChanged" CssClass="input-modern-full">
                                            </asp:DropDownList>
                                            <asp:Label ID="lblAprobado" runat="server" Visible="False"></asp:Label>
                                            <asp:DropDownList ID="ddlPeriodicidad" runat="server" AutoPostBack="True" Visible="False" CssClass="input-modern-full">
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <div class="form-item">
                                        <label class="label-modern">Escoja el servicio a realizar</label>
                                        <asp:DropDownList ID="ddlServicios" runat="server" OnSelectedIndexChanged="cbxServicios_SelectedIndexChanged" AutoPostBack="True" CssClass="input-modern-full">
                                        </asp:DropDownList>
                                        <asp:Label ID="lblMensaje" runat="server" ForeColor="Red" CssClass="msg-alert"></asp:Label>
                                    </div>

                                    <div class="form-item" id="pnlFechaDeclaracionSRI" runat="server">
                                        <label class="label-modern">Fecha Declaracion SRI:</label>
                                        <asp:TextBox ID="txtFechaDeclaracionSRI" runat="server" CssClass="input-modern-full" ReadOnly="true"></asp:TextBox>
                                    </div>

                                    <div class="form-item" id="pnlFechaDeclaracionMunicipio" runat="server">
                                        <label class="label-modern">Fecha Declaracion Municipio:</label>
                                        <asp:TextBox ID="txtFechaDeclaracionMunicipio" runat="server" CssClass="input-modern-full" ReadOnly="true"></asp:TextBox>
                                    </div>
                                </div>

                                <crm:ServicioDesglosePanel ID="ucServicioDesglose" runat="server" />

                                <asp:Panel ID="pnlCondicionesPago" runat="server" CssClass="form-item sales-edit-payment">
                                    <label class="label-modern">Condiciones de Pago:</label>
                                    <asp:DropDownList ID="ddlCondiciones" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlCondiciones_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                    <asp:Label ID="lblEstado" runat="server" CssClass="payment-condition-status"></asp:Label>
                                    <asp:Label ID="lblPagoCoord" runat="server" ForeColor="Red" Visible="False"></asp:Label>
                                </asp:Panel>

                                <asp:Panel ID="pnlDatosPagoEdicion" runat="server" CssClass="sales-payment-details" Visible="False">
                                    <asp:Panel ID="pnlBancoPagoEdicion" runat="server" CssClass="form-item">
                                        <asp:Label runat="server" AssociatedControlID="txtBancoPagoEdicion" CssClass="label-modern" Text="Banco (opcional)" />
                                        <asp:TextBox ID="txtBancoPagoEdicion" runat="server" CssClass="input-modern-full" MaxLength="80" />
                                    </asp:Panel>
                                    <asp:Panel ID="pnlNumeroComprobanteEdicion" runat="server" CssClass="form-item">
                                        <asp:Label runat="server" AssociatedControlID="txtNumeroComprobanteEdicion" CssClass="label-modern" Text="No. de Comprobante (opcional)" />
                                        <asp:TextBox ID="txtNumeroComprobanteEdicion" runat="server" CssClass="input-modern-full" MaxLength="80" />
                                    </asp:Panel>
                                    <asp:Panel ID="pnlInstitucionTramiteEdicion" runat="server" CssClass="form-item" Visible="False">
                                        <asp:Label runat="server" AssociatedControlID="ddlInstitucionTramiteEdicion" CssClass="label-modern" Text="Institución *" />
                                        <asp:DropDownList ID="ddlInstitucionTramiteEdicion" runat="server" CssClass="input-modern-full">
                                            <asp:ListItem Value="">Seleccione institución / empresa</asp:ListItem>
                                            <asp:ListItem>IESS Patronal</asp:ListItem>
                                            <asp:ListItem>IESS Doméstico</asp:ListItem>
                                            <asp:ListItem>Servicio de Rentas Internas (SRI)</asp:ListItem>
                                            <asp:ListItem>Municipio del DMQ</asp:ListItem>
                                            <asp:ListItem>Superintendencia de Compañías</asp:ListItem>
                                            <asp:ListItem>Salarios en Línea</asp:ListItem>
                                            <asp:ListItem>Ministerio de trabajo</asp:ListItem>
                                        </asp:DropDownList>
                                    </asp:Panel>
                                </asp:Panel>

                                <asp:Panel ID="pnlAnexoGastos" runat="server" Visible="False" CssClass="service-parameter-panel crm-section">
                                    <span class="service-parameter-heading">Configuraci&oacute;n del servicio</span>
                                    <div class="service-parameter-grid">
                                        <div class="form-item">
                                            <label class="label-modern">Tipo de servicio / plan</label>
                                            <asp:DropDownList ID="ddlAnexoGastosPlan" runat="server" AutoPostBack="True"
                                                OnSelectedIndexChanged="anexoGastosPlan_Changed" CssClass="input-modern-full">
                                            </asp:DropDownList>
                                            <span class="service-parameter-help">B&aacute;sica: 0 cargas · Intermedia: 1 a 3 · Completa: 4 a 5 · Especial: enfermedad.</span>
                                        </div>
                                    </div>
                                </asp:Panel>


                                <asp:Panel ID="pnlFacturacionElectronica" runat="server" Visible="False" CssClass="service-parameter-panel efact-config crm-section">
                                    <asp:HiddenField ID="hfFacturacionElectronicaPlan" runat="server" />
                                    <div class="efact-heading">
                                        <div>
                                            <span class="service-parameter-heading">Proveedor de facturaci&oacute;n electr&oacute;nica</span>
                                        </div>
                                        <span class="efact-badge">Facturaci&oacute;n electr&oacute;nica</span>
                                    </div>

                                    <div class="efact-provider-fields">
                                    <div class="service-parameter-grid">
                                        <div class="form-item">
                                            <label class="label-modern" for="<%= ddlProveedorFacturacionElectronica.ClientID %>">Proveedor de facturaci&oacute;n electr&oacute;nica *</label>
                                            <asp:DropDownList ID="ddlProveedorFacturacionElectronica" runat="server" CssClass="input-modern-full"
                                                AutoPostBack="True" OnSelectedIndexChanged="ddlProveedorFacturacionElectronica_SelectedIndexChanged">
                                                <asp:ListItem Value="">Seleccione un proveedor</asp:ListItem>
                                                <asp:ListItem Value="Facturador SRI">Facturador SRI</asp:ListItem>
                                                <asp:ListItem Value="Efact">Efact</asp:ListItem>
                                                <asp:ListItem Value="iConta">iConta</asp:ListItem>
                                                <asp:ListItem Value="Contifico">Contifico</asp:ListItem>
                                                <asp:ListItem Value="Perseo">Perseo</asp:ListItem>
                                                <asp:ListItem Value="Fenix">Fenix</asp:ListItem>
                                                <asp:ListItem Value="__OTRO_PROVEEDOR__">AGREGAR OTRO PROVEEDOR</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <asp:Panel ID="pnlOtroProveedorFacturacion" runat="server" Visible="False" CssClass="service-parameter-grid">
                                        <div class="form-item">
                                            <label class="label-modern" for="<%= txtOtroProveedorFacturacion.ClientID %>">Otro proveedor de facturaci&oacute;n *</label>
                                            <asp:TextBox ID="txtOtroProveedorFacturacion" runat="server" CssClass="input-modern-full" MaxLength="100" />
                                        </div>
                                    </asp:Panel>

                                    <asp:Panel ID="pnlConsultaSaldoEfact" runat="server" Visible="False" CssClass="service-parameter-grid">
                                        <div class="form-item">
                                            <label class="label-modern" for="<%= txtIdUsuarioEfact.ClientID %>">ID Usuario Efact *</label>
                                            <div style="display:flex; gap:8px; align-items:center;">
                                                <asp:TextBox ID="txtIdUsuarioEfact" runat="server" CssClass="input-modern-full" TextMode="Number" min="1" step="1"
                                                    placeholder="ID usuario Efact" AutoPostBack="True" OnTextChanged="txtIdUsuarioEfact_TextChanged" />
                                                <asp:Button ID="btnConsultarSaldoEfact" runat="server" Text="Consultar saldo" CssClass="btn-modern btn-flow"
                                                    CausesValidation="False" OnClick="btnConsultarSaldoEfact_Click" UseSubmitBehavior="False" />
                                            </div>
                                            <asp:Label ID="lblSaldoDocumentosEfact" runat="server" CssClass="text-bold-blue" style="display:block; margin-top:4px;" />
                                            <asp:Panel ID="pnlAlertaSaldoEfact" runat="server" Visible="false" style="margin-top:6px; padding:8px 12px; background-color:#fee2e2; border:1px solid #ef4444; border-radius:6px; color:#b91c1c; font-weight:600;">
                                                <asp:Label ID="lblAlertaSaldoEfact" runat="server" />
                                            </asp:Panel>
                                        </div>
                                    </asp:Panel>

                                    </div>

                                    <asp:Panel ID="pnlConfiguracionEfact" runat="server" Visible="False">
                                    <div class="efact-heading">
                                        <div>
                                            <span class="service-parameter-heading">Plan / Recarga e-fact</span>
                                            <span class="service-parameter-help">Seleccione la cantidad de documentos. Los precios mostrados ya incluyen IVA.</span>
                                        </div>
                                        <span class="efact-badge">Efact</span>
                                    </div>

                                    <div class="efact-plan-grid" role="group" aria-label="Planes de recarga e-fact">
                                        <asp:LinkButton ID="btnEfact25" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="25" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False">
                                        <span class="efact-plan-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M7 3h10v18l-2-1.5L13 21l-2-1.5L9 21l-2-1.5V3z"/><path d="M10 8h4m-4 4h4m-4 4h3"/></svg></span>
                                        <strong class="efact-plan-quantity">25</strong>
                                        <span class="efact-plan-unit">documentos</span>
                                        <span class="efact-plan-price">USD $11.50</span>
                                        <span class="efact-plan-copy">Recarga inicial</span>
                                        </asp:LinkButton>
                                        <asp:LinkButton ID="btnEfact120" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="120" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False">
                                        <span class="efact-plan-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M5 4h14v16H5z"/><path d="M8 8h8M8 12h8M8 16h5"/></svg></span>
                                        <strong class="efact-plan-quantity">120</strong>
                                        <span class="efact-plan-unit">documentos</span>
                                        <span class="efact-plan-price">USD $31.74</span>
                                        <span class="efact-plan-copy">Recomendado</span>
                                        </asp:LinkButton>
                                        <asp:LinkButton ID="btnEfact600" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="600" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False">
                                        <span class="efact-plan-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M4 7l8-4 8 4-8 4-8-4z"/><path d="M4 12l8 4 8-4M4 17l8 4 8-4"/></svg></span>
                                        <strong class="efact-plan-quantity">600</strong>
                                        <span class="efact-plan-unit">documentos</span>
                                        <span class="efact-plan-price">USD $69.00</span>
                                        <span class="efact-plan-copy">Operaci&oacute;n constante</span>
                                        </asp:LinkButton>
                                        <asp:LinkButton ID="btnEfactIlimitado" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="ILIMITADO" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False">
                                        <span class="efact-plan-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M7.5 8.5c-2.2 0-4 1.6-4 3.5s1.8 3.5 4 3.5c4 0 5-7 9-7 2.2 0 4 1.6 4 3.5s-1.8 3.5-4 3.5c-4 0-5-7-9-7z"/></svg></span>
                                        <strong class="efact-plan-quantity efact-plan-quantity--word">Ilimitados</strong>
                                        <span class="efact-plan-unit">durante 1 a&ntilde;o</span>
                                        <span class="efact-plan-price">USD $90.00</span>
                                        <span class="efact-plan-copy">Mayor ahorro</span>
                                        </asp:LinkButton>
                                    </div>

                                    <div class="efact-custom-panel">
                                        <div class="efact-custom-heading">
                                            <div>
                                                <strong>Recarga personalizada</strong>
                                                <span>Ingrese documentos o dinero; el otro valor se calcular&aacute; autom&aacute;ticamente al salir del campo.</span>
                                            </div>
                                            <span class="efact-custom-bulk">Desde USD $65: $0.06 por documento</span>
                                        </div>
                                        <div class="efact-custom-fields">
                                            <div class="form-item">
                                                <label class="label-modern" for="<%= txtEfactDocumentosPersonalizados.ClientID %>">Cantidad de documentos</label>
                                                <asp:TextBox ID="txtEfactDocumentosPersonalizados" runat="server" AutoPostBack="True"
                                                    OnTextChanged="facturacionElectronicaDocumentos_Changed"
                                                    CssClass="input-modern-full efact-custom-input" inputmode="numeric"
                                                    oninput="filtrarNumeroEntero(this)" onkeypress="return permitirNumeroEntero(event)"></asp:TextBox>
                                                <span class="service-parameter-help">M&iacute;nimo operativo: 10 documentos.</span>
                                            </div>
                                            <span class="efact-custom-exchange" aria-hidden="true">&#8644;</span>
                                            <div class="form-item">
                                                <label class="label-modern" for="<%= txtEfactMontoPersonalizado.ClientID %>">Valor de recarga (USD, IVA incluido)</label>
                                                <asp:TextBox ID="txtEfactMontoPersonalizado" runat="server" AutoPostBack="True"
                                                    OnTextChanged="facturacionElectronicaMonto_Changed"
                                                    CssClass="input-modern-full efact-custom-input" inputmode="decimal"
                                                    oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)"></asp:TextBox>
                                                <span class="service-parameter-help">M&iacute;nimo de recarga: USD $4.60.</span>
                                            </div>
                                            <div class="efact-custom-rate">
                                                <span>Tarifa calculada</span>
                                                <asp:Label ID="lblEfactTarifa" runat="server"></asp:Label>
                                            </div>
                                        </div>
                                    </div>

                                    <div class="efact-selection-summary" aria-live="polite">
                                        <div class="efact-selection-main">
                                            <span class="efact-summary-icon" aria-hidden="true">&#9638;</span>
                                            <div>
                                                <span class="efact-summary-label">Documentos de la recarga</span>
                                                <asp:Label ID="lblEfactDocumentos" runat="server" CssClass="efact-summary-value"></asp:Label>
                                                <asp:Label ID="lblEfactDescripcion" runat="server" CssClass="efact-summary-help"></asp:Label>
                                            </div>
                                        </div>
                                        <div class="efact-amounts">
                                            <div><span>Subtotal</span><asp:Label ID="lblEfactSubtotal" runat="server"></asp:Label></div>
                                            <div><span>IVA 15%</span><asp:Label ID="lblEfactIva" runat="server"></asp:Label></div>
                                            <div class="efact-amount-total"><span>Total a cobrar</span><asp:Label ID="lblEfactTotal" runat="server"></asp:Label></div>
                                        </div>
                                    </div>

                                    <div class="efact-note" role="note">
                                        <span aria-hidden="true">&#10003;</span>
                                        <div><strong>La recarga no caduca.</strong> El cliente podr&aacute; adquirir nuevas recargas cuando las necesite.</div>
                                    </div>
                                    </asp:Panel>
                                </asp:Panel>

                                <crm:PeriodicidadServicioInfo ID="infoPeriodicidadComercial" runat="server" Visible="false" OnSeleccionCambiada="PeriodicidadComercialCambio" />
                                <asp:Panel ID="pnlDeclaracionIva" runat="server" Visible="False" CssClass="service-parameter-panel declaration-iva-config crm-section">
                                    <div class="declaration-iva-heading">
                                        <div>
                                            <span class="service-parameter-heading">Informaci&oacute;n del servicio</span>
                                            <span class="service-parameter-help">Actualice la frecuencia y el volumen estimado de la declaraci&oacute;n.</span>
                                        </div>
                                        <span class="declaration-iva-badge">Declaraci&oacute;n de IVA</span>
                                    </div>
                                    <div class="declaration-iva-body">
                                        <div class="declaration-iva-periodicity">
                                            <label class="label-modern">Periodicidad del servicio <span class="required-mark">*</span></label>
                                            <asp:RadioButtonList ID="rblDeclaracionIvaPeriodicidad" runat="server"
                                                AutoPostBack="True" OnSelectedIndexChanged="declaracionIva_Changed"
                                                RepeatDirection="Horizontal" RepeatLayout="Table"
                                                CssClass="iva-periodicity-options">
                                                <asp:ListItem Text="Mensual" Value="MENSUAL"></asp:ListItem>
                                                <asp:ListItem Text="Semestral" Value="SEMESTRAL"></asp:ListItem>
                                                <asp:ListItem Text="Ocasional" Value="OCASIONAL"></asp:ListItem>
                                            </asp:RadioButtonList>
                                        </div>
                                        <div class="declaration-iva-movements form-item">
                                            <label class="label-modern">Movimientos estimados <span class="required-mark">*</span></label>
                                            <asp:TextBox ID="txtDeclaracionIvaMovimientos" runat="server"
                                                AutoPostBack="True" Text="30"
                                                OnTextChanged="declaracionIva_Changed"
                                                CssClass="input-modern-full declaration-iva-movements-input"
                                                inputmode="numeric" pattern="[0-9]*"></asp:TextBox>
                                            <span class="service-parameter-help">Cantidad estimada de comprobantes o movimientos de compra y venta. Este valor determina una sola tarifa por rango; no se multiplica por el precio.</span>
                                        </div>
                                    </div>
                                </asp:Panel>


                                <asp:Panel ID="pnlDeclaracionRenta" runat="server" Visible="False" CssClass="service-parameter-panel declaration-income-tax-config crm-section">
                                    <div class="declaration-income-tax-heading">
                                        <div>
                                            <span class="service-parameter-heading">Informaci&oacute;n del servicio</span>
                                            <span class="service-parameter-help">Complete los datos en orden; el precio se calcular&aacute; al finalizar el campo de horas.</span>
                                        </div>
                                        <span class="declaration-income-tax-badge">Declaraci&oacute;n de Renta</span>
                                    </div>

                                    <div class="declaration-income-tax-grid">
                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <path d="M4 19h16M6 16V9m4 7V5m4 11v-4m4 4V7M5 9l5-4 4 7 4-5" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Fuentes de ingresos <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Cantidad de fuentes de ingreso que posee el cliente.</span>
                                            </div>
                                            <asp:TextBox ID="txtDeclaracionRentaFuentes" runat="server" Text="1" TextMode="Number"
                                                min="1" step="1" inputmode="numeric" aria-label="Cantidad de fuentes de ingresos"
                                                CssClass="input-modern-full income-tax-number-input"></asp:TextBox>
                                        </div>

                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <path d="M12 3l7 3v5c0 4.6-2.8 7.8-7 10-4.2-2.2-7-5.4-7-10V6l7-3z" />
                                                    <path d="M9 12l2 2 4-5" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Tiene exoneraciones <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Tercera edad, discapacidad u otra exoneraci&oacute;n aplicable.</span>
                                            </div>
                                            <asp:DropDownList ID="ddlDeclaracionRentaExoneraciones" runat="server"
                                                CssClass="input-modern-full income-tax-select" aria-label="Tiene exoneraciones">
                                                <asp:ListItem Text="No" Value="NO" Selected="True"></asp:ListItem>
                                                <asp:ListItem Text="S&iacute;" Value="SI"></asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <path d="M7 3h10v18l-2-1.5L13 21l-2-1.5L9 21l-2-1.5V3z" />
                                                    <path d="M10 8h4m-4 4h4m-4 4h3" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Uso de gastos personales <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Indica si el cliente utiliza gastos personales en su declaraci&oacute;n.</span>
                                            </div>
                                            <asp:DropDownList ID="ddlDeclaracionRentaGastosPersonales" runat="server"
                                                CssClass="input-modern-full income-tax-select" aria-label="Uso de gastos personales">
                                                <asp:ListItem Text="No" Value="NO" Selected="True"></asp:ListItem>
                                                <asp:ListItem Text="S&iacute;" Value="SI"></asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <path d="M8 4h8l2 2v15H6V6l2-2z" />
                                                    <path d="M9 4v3h6V4m-6 9l2 2 4-4" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Revisi&oacute;n documental: actas de finiquito <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Revisa si existen actas de finiquito que deban registrarse como ingreso.</span>
                                            </div>
                                            <asp:DropDownList ID="ddlDeclaracionRentaActaFiniquito" runat="server"
                                                CssClass="input-modern-full income-tax-select" aria-label="Revisión documental de actas de finiquito">
                                                <asp:ListItem Text="No" Value="NO" Selected="True"></asp:ListItem>
                                                <asp:ListItem Text="S&iacute;" Value="SI"></asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <path d="M6 3h9l3 3v8" />
                                                    <path d="M15 3v4h4M6 3v18h7" />
                                                    <circle cx="16.5" cy="17.5" r="3.5" />
                                                    <path d="M19 20l2 2" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Revisi&oacute;n documental: gastos por Anexo RDEP <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Indica si deben revisarse gastos relacionados con el Anexo RDEP.</span>
                                            </div>
                                            <asp:DropDownList ID="ddlDeclaracionRentaRdep" runat="server"
                                                CssClass="input-modern-full income-tax-select" aria-label="Revisión documental de gastos por Anexo RDEP">
                                                <asp:ListItem Text="No" Value="NO" Selected="True"></asp:ListItem>
                                                <asp:ListItem Text="S&iacute;" Value="SI"></asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <path d="M4 19h16M6 16V8m5 8v-5m5 5v-2" />
                                                    <path d="M5 5l5 4 4-3 5 4" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Depreciaci&oacute;n por unidad <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Cantidad de unidades que requieren c&aacute;lculo de depreciaci&oacute;n.</span>
                                            </div>
                                            <asp:TextBox ID="txtDeclaracionRentaDepreciaciones" runat="server" Text="0" TextMode="Number"
                                                min="0" step="1" inputmode="numeric" aria-label="Depreciaciones por unidad"
                                                CssClass="input-modern-full income-tax-number-input"></asp:TextBox>
                                        </div>

                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <path d="M3 11l9-7 9 7" />
                                                    <path d="M5 10v10h14V10M9 20v-6h6v6" />
                                                    <path d="M16 7h3V4h-3" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Aval&uacute;os de bienes por unidad <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Cantidad de bienes que requieren aval&uacute;o.</span>
                                            </div>
                                            <asp:TextBox ID="txtDeclaracionRentaAvaluos" runat="server" Text="0" TextMode="Number"
                                                min="0" step="1" inputmode="numeric" aria-label="Avalúos de bienes por unidad"
                                                CssClass="input-modern-full income-tax-number-input"></asp:TextBox>
                                        </div>

                                        <div class="income-tax-field">
                                            <span class="income-tax-field-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" aria-hidden="true">
                                                    <circle cx="12" cy="12" r="9" />
                                                    <path d="M12 7v6l4 2" />
                                                </svg></span>
                                            <div class="income-tax-field-copy">
                                                <span class="income-tax-field-title">Horas de an&aacute;lisis previa carga al sistema <span class="required-mark">*</span></span>
                                                <span class="income-tax-field-help">Horas estimadas de revisi&oacute;n antes de cargar la informaci&oacute;n.</span>
                                            </div>
                                            <div class="income-tax-hours-control">
                                                <asp:TextBox ID="txtDeclaracionRentaHoras" runat="server" TextMode="Number"
                                                    AutoPostBack="True" OnTextChanged="declaracionRenta_Changed"
                                                    min="0" step="0.5" inputmode="decimal" placeholder="Ingrese las horas"
                                                    aria-label="Horas de análisis previa carga al sistema"
                                                    CssClass="input-modern-full income-tax-number-input"></asp:TextBox>
                                                <span>horas</span>
                                            </div>
                                        </div>
                                    </div>

                                    <div class="declaration-income-tax-note">
                                        Complete los campos en orden. El precio se calcular&aacute; una sola vez al finalizar las horas de an&aacute;lisis; la fecha m&aacute;xima se obtiene del noveno d&iacute;gito de la identificaci&oacute;n.
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlRelacionDependencia" runat="server" Visible="False" CssClass="service-parameter-panel relation-dependency-config crm-section">
                                    <span class="service-parameter-heading">Configuraci&oacute;n del servicio</span>
                                    <div class="service-parameter-grid">
                                        <div class="form-item">
                                            <label class="label-modern">Cantidad de empleados <span class="required-mark">*</span></label>
                                            <asp:TextBox ID="txtRelacionDependenciaEmpleados" runat="server" AutoPostBack="True" Text="1"
                                                OnTextChanged="relacionDependenciaEmpleados_Changed"
                                                CssClass="input-modern-full relation-employee-input"
                                                inputmode="numeric" pattern="[0-9]*"></asp:TextBox>
                                            <span class="service-parameter-help">La tarifa es $20 por el primer empleado y $10 por cada empleado adicional.</span>
                                        </div>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlPeriodosContenedor" runat="server" CssClass="period-box service-period-panel">
                                    <asp:Label ID="lblPeriodo" runat="server" Text="Periodo:" Visible="False" CssClass="label-modern-bold"></asp:Label>
                                    <div class="flex-row-wrap">
                                        <asp:Label ID="lblDesde" runat="server" Text="Desde:" Visible="False"></asp:Label>
                                        <asp:Label ID="lblAnioInicio" runat="server" Text="Anio:" Visible="False"></asp:Label>
                                        <asp:DropDownList ID="txtAnioInicio" runat="server" CssClass="input-modern-small service-year-select" Visible="False" AutoPostBack="True" OnSelectedIndexChanged="declaracionPeriodo_Changed"></asp:DropDownList>
                                        <asp:Label ID="lblMesInicio" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                        <asp:DropDownList ID="ddlMesInicio" runat="server" Visible="False" CssClass="input-modern-mid" AutoPostBack="True" OnSelectedIndexChanged="declaracionPeriodo_Changed"></asp:DropDownList>

                                        <span class="spacer"></span>

                                        <asp:Label ID="lblHasta" runat="server" Text="Hasta:" Visible="False"></asp:Label>
                                        <asp:Label ID="lblAnioHasta" runat="server" Text="Anio:" Visible="False"></asp:Label>
                                        <asp:DropDownList ID="txtAnioFinal" runat="server" Visible="False" CssClass="input-modern-small service-year-select"></asp:DropDownList>
                                        <asp:Label ID="lblMesHasta" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                        <asp:DropDownList ID="ddlMesFinal" runat="server" Visible="False" CssClass="input-modern-mid"></asp:DropDownList>
                                        <asp:Panel ID="pnlRentaMultiPeriodosEdicion" runat="server" Visible="False" style="margin-top:6px;padding:8px 10px;border:1px solid #cbd5e1;border-radius:8px;background:#f8fafc;width:100%;">
                                            <div style="font-size:12px;font-weight:700;color:#1e3a8a;margin-bottom:4px;">Ejercicios fiscales (últimos 3 años + año actual)</div>
                                            <asp:CheckBoxList ID="cblRentaPeriodosEdicion" runat="server" RepeatDirection="Horizontal" RepeatLayout="Flow" CssClass="d-flex flex-wrap gap-3" />
                                        </asp:Panel>

                                        <!-- TIPO DE DECLARACIÓN (ANEXO PATRIMONIAL ESTILO DIMM SRI) -->
                                        <asp:Panel ID="pnlPatrimonialTipoDecCol" runat="server" Visible="False">
                                            <div id="divPatrimonialTipoDecCol" class="patrimonial-tipo-dec-field" style="display: flex; align-items: center; gap: 10px;">
                                                <label for="patTopXmlTipoDec" class="label-modern" style="white-space: nowrap; font-weight: bold; color: #004b87;">Tipo declaraci&oacute;n: <span style="color: red;">*</span></label>
                                                <select id="patTopXmlTipoDec" class="input-modern-full patrimonial-top-select">
                                                    <option value="IND" selected>Individual</option>
                                                    <option value="CON">Sociedad conyugal o uni&oacute;n de hecho</option>
                                                    <option value="SOC">Sociedad</option>
                                                </select>
                                            </div>
                                        </asp:Panel>
                                    </div>

                                    <!-- DESPLIEGUE CONYUGAL ESTILO DIMM SRI (ANEXO PATRIMONIAL) -->
                                    <asp:Panel ID="pnlPatrimonialConyugalCard" runat="server" Visible="False">
                                        <div id="divPatrimonialConyugalCard" class="patrimonial-conyugal-card" style="display: none;">
                                            <div class="patrimonial-conyugal-header">
                                                <span class="patrimonial-conyugal-title">&iquest;Posee c&oacute;nyuge o conviviente?</span>
                                                <div class="patrimonial-radio-wrap">
                                                    <label class="patrimonial-radio-item">
                                                        <input type="radio" name="patPoseeConyuge" id="patPoseeConyugeSi" value="SI" checked />
                                                        <span>S&iacute;</span>
                                                    </label>
                                                    <label class="patrimonial-radio-item">
                                                        <input type="radio" name="patPoseeConyuge" id="patPoseeConyugeNo" value="NO" />
                                                        <span>No</span>
                                                    </label>
                                                </div>
                                            </div>

                                            <div id="divPatrimonialConyugeCampos" class="patrimonial-conyuge-body">
                                                <div class="patrimonial-conyuge-kicker">C&oacute;nyuge</div>
                                                <div class="patrimonial-conyuge-grid">
                                                    <div class="patrimonial-conyuge-field">
                                                        <label class="label-modern" style="font-size: 12px; font-weight: 700; color: #17477f;">Tipo de identificaci&oacute;n</label>
                                                        <select id="patConyugeTipoIdent" class="input-modern-full">
                                                            <option value="C" selected>C&eacute;dula</option>
                                                            <option value="R">RUC</option>
                                                            <option value="P">Pasaporte</option>
                                                        </select>
                                                    </div>
                                                    <div class="patrimonial-conyuge-field">
                                                        <label class="label-modern" style="font-size: 12px; font-weight: 700; color: #17477f;">N&uacute;mero de identificaci&oacute;n <span style="color: red;">*</span></label>
                                                        <input type="text" id="patConyugeNumIdent" class="input-modern-full" placeholder="Ej: 1712345678" maxlength="20" />
                                                    </div>
                                                    <div class="patrimonial-conyuge-field patrimonial-conyuge-field--wide">
                                                        <label class="label-modern" style="font-size: 12px; font-weight: 700; color: #17477f;">Apellidos y Nombres <span style="color: red;">*</span></label>
                                                        <input type="text" id="patConyugeNombre" class="input-modern-full" placeholder="Apellidos y nombres completos" maxlength="150" />
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    </asp:Panel>
                                </asp:Panel>

                            </div>

                            <div class="sales-service-details">
                                <div id="asesoria-inputs-container" style="width: 100%; grid-column: 1 / -1;">
                                    <div id="divDetalleHeaderEdicion" style="display: flex; align-items: center; color: #2a52be; font-weight: bold; font-size: 14px; text-transform: uppercase; margin-bottom: 15px; border-bottom: 1px solid #e0e0e0; padding-bottom: 8px;">
                                        <i class="fa fa-file-text-o" style="margin-right: 8px; font-size: 16px;"></i><span id="lblTituloDetalleRevision" runat="server">DETALLE DEL SERVICIO</span>
                                    </div>
                                    <div class="form-item sales-field-vendedor">
                                        <label class="label-modern">Vendedor:</label>
                                        <asp:DropDownList ID="cbxVendedor" runat="server" Width="100%" Visible="False" CssClass="input-modern"></asp:DropDownList>
                                        <asp:Label ID="lblVendedor" runat="server" CssClass="text-data" Font-Size="Small"></asp:Label>
                                        <asp:Label ID="lblIdCliente" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdVendedor" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdPeriodo" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdVenta" runat="server" Visible="False"></asp:Label>
                                    </div>
                                    <div class="form-item sales-field-fecha-venta">
                                        <label class="label-modern">Fecha de venta:</label>
                                        <telerik:RadDatePicker ID="txtFechaVenta" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="form-item sales-field-fecha-entrega">
                                        <label class="label-modern">Fecha de entrega:</label>
                                        <telerik:RadDatePicker ID="txtFechaEntrega" runat="server" Width="100%" Culture="es-EC" Enabled="true" DateInput-ReadOnly="false" EnableTyping="true" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy" OnClientLoad="habilitarFechaEntregaEdicion"></telerik:RadDatePicker>
                                    </div>
                                    <asp:Panel ID="pnlVencimientoServicio" runat="server" CssClass="form-item" Visible="false">
                                        <label for="<%= txtVencimientoServicio.ClientID %>">Fecha de vencimiento:</label>
                                        <asp:TextBox ID="txtVencimientoServicio" runat="server" CssClass="input-modern-full" TextMode="Date" />
                                    </asp:Panel>
                                    <div class="form-item sales-field-detalle" id="divDetalleFacturacionEdicion" runat="server">
                                        <label class="label-modern" id="lblDetalleRevision" runat="server">Detalle del Servicio:</label>
                                        <asp:TextBox ID="txtDetalle" runat="server" CssClass="input-modern-full textarea-style" OnTextChanged="txtDetalle_TextChanged" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                    </div>
                                    <div class="form-item sales-field-especificaciones" id="divEspecificacionesFacturacionEdicion" runat="server">
                                        <label class="label-modern">Especificaciones del caso:</label>
                                        <asp:TextBox ID="txtEspecificaciones" runat="server" CssClass="input-modern-full textarea-style" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                    </div>
                                </div>

                                <asp:Panel ID="pnlRequisitos" runat="server" Visible="False" CssClass="requirements-panel service-requirements-panel crm-section">
                                    <div class="req-title crm-section-header">REQUISITOS</div>
                                    <div class="req-content crm-section-body crm-scroll-region">
                                                                            <div class="requirements-firma-type">
                                        <asp:DropDownList ID="ddlTipoRequisitosFirma" runat="server" Visible="false" CssClass="input-modern" AutoPostBack="true" OnSelectedIndexChanged="TipoRequisitosFirma_Changed" aria-label="Tipo de requisitos de firma">
                                            <asp:ListItem Value="NATURAL">Persona natural</asp:ListItem><asp:ListItem Value="EMPRESA">Sociedad</asp:ListItem>
                                        </asp:DropDownList>
                                        <asp:Button ID="btnCambiarTipoRequisitosFirma" runat="server" Visible="false" Text="Cambiar requisitos" CssClass="btn-modern" CausesValidation="false" OnClick="TipoRequisitosFirma_Changed" />
                                    </div><telerik:RadGrid ID="rdgRequisitos" runat="server" AllowPaging="True" AllowSorting="True" Culture="es-ES" PageSize="50" CssClass="grid-requisitos">
                                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="Id">
                                                <Columns>
                                                    <telerik:GridTemplateColumn HeaderText="SI" UniqueName="SI">
                                                        <ItemTemplate>
                                                            <asp:RadioButton ID="rdgSI" runat="server" GroupName="grid" />
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn HeaderText="N/A" UniqueName="NA">
                                                        <ItemTemplate>
                                                            <asp:RadioButton ID="rdgNA" runat="server" GroupName="grid" />
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridBoundColumn DataField="Descripcion" HeaderText="Descripcion" UniqueName="Descripcion"></telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="Id" Display="false" UniqueName="Id"></telerik:GridBoundColumn>
                                                </Columns>
                                            </MasterTableView>
                                        </telerik:RadGrid>
                                        <asp:Panel ID="pnlContratoRequerido" runat="server" Visible="False" CssClass="contract-requirement">
                                            <div class="contract-requirement-title">Contrato firmado</div>
                                            <asp:RadioButtonList ID="rblContratoFirmado" runat="server" RepeatDirection="Horizontal" CssClass="contract-requirement-options">
                                                <asp:ListItem Value="SI">Sí</asp:ListItem>
                                                <asp:ListItem Value="NO" Selected="True">No</asp:ListItem>
                                            </asp:RadioButtonList>
                                            <asp:HyperLink ID="lnkDescargarFormatoContrato" runat="server" Target="_blank" CssClass="contract-requirement-download">Descargar formato de contrato (PDF)</asp:HyperLink>
                                            <asp:FileUpload ID="fuContratoFirmado" runat="server" CssClass="contract-requirement-upload" onchange="marcarContratoFirmado(this)" />
                                            <asp:HyperLink ID="hlContratoFirmado" runat="server" Target="_blank" Visible="False" CssClass="contract-requirement-download">Ver contrato firmado</asp:HyperLink>
                                            <asp:Label ID="lblEstadoContrato" runat="server" CssClass="contract-requirement-status"></asp:Label>
                                        </asp:Panel>
                                        <asp:CheckBoxList ID="chkRequisitos" runat="server" RepeatColumns="2" CssClass="modern-chk-list"></asp:CheckBoxList>
                                        <asp:Panel ID="pnlDocumentosDevolucion" runat="server" Visible="false" CssClass="crm-devolucion-docs">
    <div class="crm-devolucion-docs__inner">
        <div class="crm-devolucion-docs__header">
            <div>
                <div class="crm-devolucion-docs__title">Documentos Requeridos de Devoluci&oacute;n</div>
                <p class="crm-devolucion-docs__desc">Adjunte o consulte los documentos del expediente de devoluci&oacute;n en formato PDF.</p>
            </div>
            <span class="crm-devolucion-docs__badge"><i class="fa fa-file-pdf-o" aria-hidden="true"></i> PDF</span>
        </div>
        <div class="crm-devolucion-docs__toolbar">
            <div class="crm-devolucion-docs__toolbar-field">
                <label class="label-modern" for="<%= ddlTipoDocumentoDevolucion.ClientID %>">Tipo de documento</label>
                <asp:DropDownList ID="ddlTipoDocumentoDevolucion" runat="server" CssClass="input-modern-full crm-devolucion-docs__select">
                    <asp:ListItem Value="CEDULA_PAPELETA">C&eacute;dula de identidad</asp:ListItem>
                    <asp:ListItem Value="F701">Formulario 701</asp:ListItem>
                </asp:DropDownList>
            </div>
            <button type="button" class="btn-modern crm-devolucion-docs__add" onclick="agregarDocumentoDevolucion();">+ Agregar documento</button>
        </div>
        <p class="crm-devolucion-docs__hint">Seleccione el tipo y agregue una fila por cada archivo. Use «Guardar documentos» para persistir las filas pendientes.</p>
        <div id="divDocumentosDevolucionPendientes" class="crm-devolucion-docs__pending" aria-live="polite"></div>
        <div class="crm-devolucion-docs__actions">
            <asp:Button ID="btnSubirDocumentoDevolucion" runat="server" Text="Guardar documentos" CssClass="btn-modern crm-devolucion-docs__upload" CausesValidation="false" OnClick="btnSubirDocumentoDevolucion_Click" />
        </div>
        <asp:Label ID="lblMensajeDocDevolucion" runat="server" CssClass="crm-devolucion-docs__message" /><div class="crm-devolucion-docs__existing">
                                                <div class="crm-devolucion-docs__existing-title">Documentos ya adjuntados</div>
                                                <div class="crm-devolucion-docs__table-wrap">
                                                    <asp:GridView ID="gvDocumentosDevolucion" runat="server" AutoGenerateColumns="false" GridLines="None" OnRowCommand="gvDocumentosDevolucion_RowCommand" CssClass="crm-grid crm-devolucion-docs__table" EmptyDataText="No se han cargado documentos en el expediente de esta venta.">
                                                        <Columns>
                                                            <asp:TemplateField HeaderText="Tipo"><ItemTemplate><%# FormatearTipoDocumentoDevolucion(Eval("TipoDocumento")) %></ItemTemplate></asp:TemplateField>
                                                            <asp:TemplateField HeaderText="Documento">
                                                                <ItemTemplate>
                                                                    <asp:HyperLink runat="server" Text='<%# Eval("NombreArchivo") %>' NavigateUrl='<%# Eval("RutaArchivo") %>' Target="_blank" />
                                                                </ItemTemplate>
                                                            </asp:TemplateField>
                                                            <asp:BoundField DataField="EstadoDocumento" HeaderText="Estado" />
                                                            <asp:BoundField DataField="FechaCarga" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                                            <asp:TemplateField HeaderText="">
                                                                <ItemTemplate>
                                                                    <asp:LinkButton runat="server" Text="Quitar" CssClass="crm-devolucion-docs__remove" CommandName="QuitarDocumento" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" OnClientClick="return confirm('¿Quitar este documento?');" Visible='<%# Convert.ToString(Eval("TipoDocumento")) != "COMPROBANTE_SRI" %>' />
                                                                </ItemTemplate>
                                                            </asp:TemplateField>
                                                        </Columns>
                                                    </asp:GridView>
                                                </div>
                                            </div>
                                        </div>
                                        </asp:Panel>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlRelacionDependenciaAyuda" runat="server" Visible="False" CssClass="relation-dependency-info" role="note">
                                    <span class="relation-dependency-info-icon" aria-hidden="true">i</span>
                                    <div>
                                        <strong>Informaci&oacute;n importante</strong>
                                        <p>Para elaborar correctamente el Anexo de Relaci&oacute;n de Dependencia, verifique la informaci&oacute;n de ingresos, IESS, d&eacute;cimos, utilidades y discapacidad de cada empleado.</p>
                                    </div>
                                </asp:Panel>

                                <div class="price-summary-card service-values-panel crm-summary-panel" aria-label="Resumen econ&oacute;mico del servicio">
                                    <asp:Panel ID="pnlFacturasEmitir" runat="server" CssClass="price-row" Visible="false">
                                        <label for="<%= txtFacturasEmitir.ClientID %>">Facturas por emitir:</label>
                                        <asp:TextBox ID="txtFacturasEmitir" runat="server" CssClass="input-price" TextMode="Number" min="1" step="1" AutoPostBack="True" OnTextChanged="txtFacturasEmitir_TextChanged" />
                                        <asp:Label ID="lblAvisoFacturasEfact" runat="server" CssClass="msg-alert" style="display:block; grid-column:span 2; font-size:12px; margin-top:2px;" />
                                    </asp:Panel>
                                    <div class="price-row">
                                        <asp:Label ID="lblValorReclamo" runat="server" Text="Valor de Reclamo:" Visible="False"></asp:Label>
                                        <asp:TextBox ID="txtValorReclamo" runat="server" AutoPostBack="True" CssClass="input-price" Visible="False" OnTextChanged="txtTasa_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </div>
                                    <div class="price-row">
                                        <asp:Label ID="lblTasa" runat="server" Text="Tasa:" Visible="False"></asp:Label>
                                        <asp:TextBox ID="txtTasa" runat="server" AutoPostBack="True" Visible="False" CssClass="input-price" OnTextChanged="txtTasa_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </div>
                                    <div class="price-row">
                                        <label><asp:Label ID="lblValor" runat="server" Text="Precio:"></asp:Label></label>
                                        <asp:TextBox ID="txtValorSolicitar" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtValorSolicitar_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        <small class="dsg-precio-composicion" style="display:none; font-size:11px; color:#64748b; margin-top:4px; line-height:1.25;"></small>
                                    </div>
                                    <div class="price-row">
                                        <label>Descuento (%):</label>
                                        <asp:TextBox ID="txtDescuento" runat="server" Text="0" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtDescuento_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </div>
                                    <div class="price-row">
                                        <label>Cargo extra:</label>
                                        <asp:TextBox ID="txtExtra" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtExtra_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </div>
                                    <div class="price-row highlight-iva">
                                        <label>IVA %:</label>
                                        <asp:DropDownList ID="ddlIva" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlIva_SelectedIndexChanged" CssClass="input-mini"></asp:DropDownList>
                                        <asp:Label ID="lblValorIva" runat="server" CssClass="text-bold" Style="display: none;"></asp:Label>
                                    </div>
                                    <div class="price-row total-row">
                                        <label>Total:</label>
                                        <asp:Label ID="lblTotal" runat="server" CssClass="total-amount"></asp:Label>
                                    </div>
                                    <asp:Panel ID="pnlAnticipo" runat="server" CssClass="price-row">
                                        <label>Anticipo:</label>
                                        <asp:TextBox ID="txtAnticipo" runat="server" CssClass="input-price" AutoPostBack="True" OnTextChanged="txtAnticipo_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </asp:Panel>
                                    <div class="price-row saldo">
                                        <label>Saldo a pagar:</label>
                                        <asp:Label ID="lblSaldo" runat="server" CssClass="text-bold-blue"></asp:Label>
                                    </div>
                                </div>


                            </div>

                            <asp:Panel ID="pnlAnexoPatrimonial" runat="server" Visible="False" CssClass="patrimonial-panel crm-section">
                                <asp:HiddenField ID="hfPatrimonialData" runat="server" Value="[]" />
                                <asp:HiddenField ID="hfPatrimonialLoadedFor" runat="server" />
                                <asp:Button ID="btnPatrimonialRecalcular" runat="server" Text="Recalcular anexo"
                                    OnClick="btnPatrimonialRecalcular_Click" CssClass="patrimonial-server-trigger" UseSubmitBehavior="False" />

                                <!-- PESTAÑAS PRINCIPALES DIMM / SRI -->
                                <div class="patrimonial-main-tabs" role="tablist" aria-label="Secciones del Anexo Patrimonial">
                                    <button type="button" class="patrimonial-main-tab is-active" data-patrimonial-main-tab="activos" role="tab" aria-selected="true">
                                        <span class="patrimonial-main-tab-num">1</span>
                                        <span>Activos</span>
                                        <span class="patrimonial-main-tab-badge" data-summary="activos">$ 0,00</span>
                                    </button>
                                    <button type="button" class="patrimonial-main-tab" data-patrimonial-main-tab="pasivos" role="tab" aria-selected="false">
                                        <span class="patrimonial-main-tab-num">2</span>
                                        <span>Pasivos</span>
                                        <span class="patrimonial-main-tab-badge" data-summary="pasivos">$ 0,00</span>
                                    </button>
                                    <button type="button" class="patrimonial-main-tab" data-patrimonial-main-tab="patrimonio" role="tab" aria-selected="false">
                                        <span class="patrimonial-main-tab-num">3</span>
                                        <span>Patrimonio</span>
                                        <span class="patrimonial-main-tab-badge" data-summary="patrimonio">$ 0,00</span>
                                    </button>
                                </div>

                                <asp:Label ID="lblPatrimonialEstado" runat="server" Visible="False" CssClass="patrimonial-status"></asp:Label>

                                <!-- CONTENIDO 1: ACTIVOS -->
                                <div class="patrimonial-section-view" data-tab-view="activos">
                                    <div class="patrimonial-header">
                                        <div>
                                            <span class="patrimonial-eyebrow">Activos del declarante</span>
                                            <h4>Categorías de Activos (A – H)</h4>
                                            <p>Seleccione una categoría para registrar, revisar o actualizar bienes y derechos.</p>
                                        </div>
                                        <span class="patrimonial-progress-label">A–H · 8 categorías de activos</span>
                                    </div>

                                    <!-- TABLA DE RESUMEN OFICIAL DIMM SRI (ACTIVOS) -->
                                    <div class="patrimonial-dimm-summary-box">
                                        <div class="patrimonial-dimm-summary-header">
                                            <div>
                                                <span class="patrimonial-grid-kicker">Resumen General DIMM SRI</span>
                                                <h5 class="patrimonial-dimm-summary-title">Tipo de Activo y Valor Acumulado</h5>
                                            </div>
                                            <span class="patrimonial-dimm-hint">Haga clic en una categoría para agregar o modificar registros</span>
                                        </div>
                                        <div class="patrimonial-grid-wrap patrimonial-dimm-table-wrap">
                                            <table class="patrimonial-dimm-summary-table">
                                                <thead>
                                                    <tr>
                                                        <th style="width: 44px; text-align: center;">Cód</th>
                                                        <th>Tipo de activo</th>
                                                        <th style="width: 100px; text-align: center;">Registros</th>
                                                        <th style="width: 160px; text-align: right;">Valor</th>
                                                        <th style="width: 100px; text-align: center;">Acción</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    <tr data-cat-row="A" class="is-selected">
                                                        <td class="text-center"><span class="dimm-cat-tag">A</span></td>
                                                        <td class="patrimonial-cat-name-cell">Dinero en efectivo e inversiones en instituciones financieras y otras del país y del exterior</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="A">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="A">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="A">Modificar</button></td>
                                                    </tr>
                                                    <tr data-cat-row="B">
                                                        <td class="text-center"><span class="dimm-cat-tag">B</span></td>
                                                        <td class="patrimonial-cat-name-cell">Derechos representativos de capital</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="B">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="B">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="B">Modificar</button></td>
                                                    </tr>
                                                    <tr data-cat-row="C">
                                                        <td class="text-center"><span class="dimm-cat-tag">C</span></td>
                                                        <td class="patrimonial-cat-name-cell">Cuentas y documentos por cobrar</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="C">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="C">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="C">Modificar</button></td>
                                                    </tr>
                                                    <tr data-cat-row="D">
                                                        <td class="text-center"><span class="dimm-cat-tag">D</span></td>
                                                        <td class="patrimonial-cat-name-cell">Bienes muebles</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="D">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="D">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="D">Modificar</button></td>
                                                    </tr>
                                                    <tr data-cat-row="E">
                                                        <td class="text-center"><span class="dimm-cat-tag">E</span></td>
                                                        <td class="patrimonial-cat-name-cell">Vehículos motorizados terrestres, naves y aeronaves</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="E">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="E">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="E">Modificar</button></td>
                                                    </tr>
                                                    <tr data-cat-row="F">
                                                        <td class="text-center"><span class="dimm-cat-tag">F</span></td>
                                                        <td class="patrimonial-cat-name-cell">Derechos</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="F">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="F">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="F">Modificar</button></td>
                                                    </tr>
                                                    <tr data-cat-row="G">
                                                        <td class="text-center"><span class="dimm-cat-tag">G</span></td>
                                                        <td class="patrimonial-cat-name-cell">Bienes inmuebles</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="G">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="G">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="G">Modificar</button></td>
                                                    </tr>
                                                    <tr data-cat-row="H">
                                                        <td class="text-center"><span class="dimm-cat-tag">H</span></td>
                                                        <td class="patrimonial-cat-name-cell">Otros activos</td>
                                                        <td class="text-center"><span class="dimm-count-badge" data-summary-count="H">0</span></td>
                                                        <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="H">$ 0,00</span></td>
                                                        <td class="text-center">
                                                            <button type="button" class="patrimonial-mini-btn" data-select-category="H">Modificar</button></td>
                                                    </tr>
                                                </tbody>
                                                <tfoot>
                                                    <tr class="patrimonial-dimm-total-row">
                                                        <td colspan="3" class="text-right"><strong>Total Activo:</strong></td>
                                                        <td class="text-right">
                                                            <span class="patrimonial-dimm-total-box" data-summary-activos-table-val>$ 0,00</span>
                                                        </td>
                                                        <td></td>
                                                    </tr>
                                                </tfoot>
                                            </table>
                                        </div>
                                    </div>

                                    <div class="patrimonial-cards" role="tablist" aria-label="Categorías de Activos">
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="A" aria-pressed="false">
                                            <span class="patrimonial-card-letter">A</span>
                                            <span class="patrimonial-card-title">Dinero e Inversiones</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="B" aria-pressed="false">
                                            <span class="patrimonial-card-letter">B</span>
                                            <span class="patrimonial-card-title">Capital</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="C" aria-pressed="false">
                                            <span class="patrimonial-card-letter">C</span>
                                            <span class="patrimonial-card-title">Ctas. por Cobrar</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="D" aria-pressed="false">
                                            <span class="patrimonial-card-letter">D</span>
                                            <span class="patrimonial-card-title">Bienes Muebles</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="E" aria-pressed="false">
                                            <span class="patrimonial-card-letter">E</span>
                                            <span class="patrimonial-card-title">Vehículos</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="F" aria-pressed="false">
                                            <span class="patrimonial-card-letter">F</span>
                                            <span class="patrimonial-card-title">Derechos</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="G" aria-pressed="false">
                                            <span class="patrimonial-card-letter">G</span>
                                            <span class="patrimonial-card-title">Inmuebles</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                        <button type="button" class="patrimonial-card" data-patrimonial-category="H" aria-pressed="false">
                                            <span class="patrimonial-card-letter">H</span>
                                            <span class="patrimonial-card-title">Otros Activos</span>
                                            <span class="patrimonial-card-count">0 registros</span>
                                            <span class="patrimonial-card-amount">$ 0,00</span>
                                        </button>
                                    </div>

                                    <section class="patrimonial-grid-section" aria-live="polite">
                                        <div class="patrimonial-grid-toolbar">
                                            <div>
                                                <span class="patrimonial-grid-kicker">Detalle registrado</span>
                                                <h5 class="patrimonial-grid-title">A. Dinero e inversiones en instituciones financieras</h5>
                                            </div>
                                            <button type="button" class="patrimonial-add-button" data-patrimonial-add>
                                                <span aria-hidden="true">＋</span> Agregar registro
                                            </button>
                                        </div>
                                        <div class="patrimonial-grid-wrap">
                                            <table class="patrimonial-grid">
                                                <thead></thead>
                                                <tbody></tbody>
                                            </table>
                                        </div>
                                        <div class="patrimonial-empty">
                                            <span class="patrimonial-empty-icon" aria-hidden="true">＋</span>
                                            <strong>Aún no hay registros en esta categoría</strong>
                                            <span>Seleccione “Agregar registro” para ingresar la información.</span>
                                        </div>
                                    </section>

                                    <div class="patrimonial-nav-row">
                                        <span></span>
                                        <button type="button" class="patrimonial-primary-button patrimonial-nav-button" data-nav-to="pasivos">
                                            Ingresar información de pasivos →
                                        </button>
                                    </div>
                                </div>

                                <!-- CONTENIDO 2: PASIVOS -->
                                <div class="patrimonial-section-view" data-tab-view="pasivos" hidden>
                                    <div class="patrimonial-header">
                                        <div>
                                            <span class="patrimonial-eyebrow">Pasivos y obligaciones</span>
                                            <h4>Deudas con Instituciones Financieras y Otros Acreedores</h4>
                                            <p>Registro detallado de acreedores, tipo de obligación, domicilio, país y saldo de la deuda.</p>
                                        </div>
                                        <div class="patrimonial-pasivos-summary-badge">
                                            <span class="patrimonial-pasivos-summary-label">Total Pasivos (B)</span>
                                            <strong class="patrimonial-pasivos-summary-val" data-summary-pasivos-val>$ 0,00</strong>
                                        </div>
                                    </div>

                                    <section class="patrimonial-grid-section" aria-live="polite">
                                        <div class="patrimonial-grid-toolbar">
                                            <div>
                                                <span class="patrimonial-grid-kicker">Detalle de pasivos registrados</span>
                                                <h5 class="patrimonial-pasivos-grid-title">I. Deudas y pasivos</h5>
                                            </div>
                                            <button type="button" class="patrimonial-add-button" data-patrimonial-add-pasivo>
                                                <span aria-hidden="true">＋</span> Nuevo pasivo
                                            </button>
                                        </div>
                                        <div class="patrimonial-grid-wrap patrimonial-pasivos-grid-wrap">
                                            <table class="patrimonial-pasivos-grid">
                                                <thead>
                                                    <tr>
                                                        <th>Tipo acreedor</th>
                                                        <th>Tipo identificación</th>
                                                        <th>Número identificación</th>
                                                        <th>Nombre del acreedor</th>
                                                        <th>Domicilio / País</th>
                                                        <th>Reg. Banco Central</th>
                                                        <th>Saldo (USD)</th>
                                                        <th>Relacionada</th>
                                                        <th class="patrimonial-actions-col">Acciones</th>
                                                    </tr>
                                                </thead>
                                                <tbody></tbody>
                                            </table>
                                        </div>
                                        <div class="patrimonial-empty patrimonial-pasivos-empty">
                                            <span class="patrimonial-empty-icon" aria-hidden="true">＋</span>
                                            <strong>Aún no hay pasivos registrados</strong>
                                            <span>Haga clic en “Nuevo pasivo” para ingresar deudas u obligaciones con acreedores.</span>
                                        </div>

                                        <!-- BARRA INFERIOR DE PASIVOS AL ESTILO DIMM -->
                                        <div class="patrimonial-dimm-table-footer">
                                            <div class="patrimonial-dimm-total-inline">
                                                <label>Total:</label>
                                                <span class="patrimonial-dimm-total-box" data-summary-pasivos-footer-val>$ 0,00</span>
                                            </div>
                                        </div>
                                    </section>

                                    <div class="patrimonial-nav-row">
                                        <button type="button" class="patrimonial-secondary-button" data-nav-to="activos">
                                            ← Volver a Activos
                                        </button>
                                        <button type="button" class="patrimonial-primary-button patrimonial-nav-button" data-nav-to="patrimonio">
                                            Ingresar información del patrimonio →
                                        </button>
                                    </div>
                                </div>

                                <!-- CONTENIDO 3: PATRIMONIO -->
                                <div class="patrimonial-section-view" data-tab-view="patrimonio" hidden>
                                    <div class="patrimonial-header">
                                        <div>
                                            <span class="patrimonial-eyebrow">Declaración Patrimonial SRI</span>
                                            <h4>Patrimonio Neto, Distribución y Declaración DIMM</h4>
                                            <p>Verifique los cálculos patrimoniales, complete la distribución adicional y descargue el XML oficial.</p>
                                        </div>
                                        <div class="patrimonial-actions-toolbar">
                                            <button type="button" class="patrimonial-primary-button" data-patrimonial-save-patrimonio>
                                                <span aria-hidden="true">💾</span> Guardar datos
                                            </button>
                                        </div>
                                    </div>

                                    <!-- PANELES OFICIALES DIMM SRI (4 BLOQUES) -->
                                    <div class="patrimonial-dimm-panels">

                                        <!-- BLOQUE 1: CÁLCULO DEL PATRIMONIO ACTUAL -->
                                        <div class="patrimonial-dimm-panel">
                                            <div class="patrimonial-dimm-panel-header">
                                                <span class="patrimonial-dimm-bullet">▾</span>
                                                <h5>Cálculo del patrimonio actual</h5>
                                            </div>
                                            <div class="patrimonial-dimm-panel-body">
                                                <div class="patrimonial-calc-grid">
                                                    <div class="patrimonial-calc-item">
                                                        <label>Total activo (A):</label>
                                                        <input type="text" id="patCalcTotalActivo" class="patrimonial-calc-input is-readonly" readonly value="$ 0,00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item">
                                                        <label>Total pasivo (B):</label>
                                                        <input type="text" id="patCalcTotalPasivo" class="patrimonial-calc-input is-readonly" readonly value="$ 0,00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item patrimonial-calc-item--highlight">
                                                        <label>Total patrimonio (A - B):</label>
                                                        <input type="text" id="patCalcTotalPatrimonio" class="patrimonial-calc-input is-highlight is-readonly" readonly value="$ 0,00" />
                                                    </div>
                                                </div>
                                            </div>
                                        </div>

                                        <!-- BLOQUE 2: INFORMACIÓN ADICIONAL SOBRE EL PATRIMONIO -->
                                        <div class="patrimonial-dimm-panel">
                                            <div class="patrimonial-dimm-panel-header">
                                                <span class="patrimonial-dimm-bullet">▾</span>
                                                <h5>Información adicional sobre el patrimonio para personas naturales, unión de hecho o sociedad conyugal</h5>
                                            </div>
                                            <div class="patrimonial-dimm-panel-body">
                                                <div class="patrimonial-calc-grid">
                                                    <div class="patrimonial-calc-item">
                                                        <label for="patAtribuibleHijos">Patrimonio atribuible a hijos no emancipados:</label>
                                                        <input type="number" step="0.01" min="0" id="patAtribuibleHijos" name="atribuibleHijos" class="patrimonial-calc-input" value="0.00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item">
                                                        <label for="patSociedadConyugal">Patrimonio de la sociedad conyugal o unión de hecho:</label>
                                                        <input type="number" step="0.01" min="0" id="patSociedadConyugal" name="sociedadConyugal" class="patrimonial-calc-input" value="0.00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item">
                                                        <label for="patIndividual">Patrimonio individual del declarante:</label>
                                                        <div class="patrimonial-input-with-action">
                                                            <input type="number" step="0.01" min="0" id="patIndividual" name="individual" class="patrimonial-calc-input" value="0.00" />
                                                            <button type="button" class="patrimonial-mini-btn patrimonial-primary-button" id="btnAutoCuadrarIndividual" title="Asignar automáticamente el remanente al individual">Auto-cuadrar</button>
                                                        </div>
                                                    </div>
                                                </div>
                                                <div class="patrimonial-balance-alert" id="patrimonialBalanceAlert" hidden></div>
                                            </div>
                                        </div>

                                        <!-- BLOQUE 3: VARIACIÓN PATRIMONIAL -->
                                        <div class="patrimonial-dimm-panel">
                                            <div class="patrimonial-dimm-panel-header">
                                                <span class="patrimonial-dimm-bullet">▾</span>
                                                <h5>Variación patrimonial para personas naturales, unión de hecho o sociedad conyugal</h5>
                                            </div>
                                            <div class="patrimonial-dimm-panel-body">
                                                <div class="patrimonial-calc-grid">
                                                    <div class="patrimonial-calc-item">
                                                        <label>Patrimonio actual:</label>
                                                        <input type="text" id="patVarActual" class="patrimonial-calc-input is-readonly" readonly value="$ 0,00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item">
                                                        <label for="patAnioAnterior">Patrimonio del año anterior:</label>
                                                        <input type="number" step="0.01" min="0" id="patAnioAnterior" name="anioAnterior" class="patrimonial-calc-input" value="0.00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item">
                                                        <label>Crecimiento patrimonial:</label>
                                                        <input type="text" id="patVarCrecimiento" class="patrimonial-calc-input is-readonly" readonly value="$ 0,00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item">
                                                        <label>Decrecimiento patrimonial:</label>
                                                        <input type="text" id="patVarDecrecimiento" class="patrimonial-calc-input is-readonly" readonly value="$ 0,00" />
                                                    </div>
                                                    <div class="patrimonial-calc-item patrimonial-calc-item--full" id="boxJustificVariacion">
                                                        <label for="patJustificVariacion">Justificación de la variación patrimonial: <span class="patrimonial-required-mark">*</span></label>
                                                        <select id="patJustificVariacion" name="justificVariacion" class="patrimonial-calc-input">
                                                            <option value="">Seleccione motivo de justificación</option>
                                                            <option value="1">1. Herencia, legado o donación</option>
                                                            <option value="2">2. Rifa, lotería o similares</option>
                                                            <option value="3">3. Ingresos exentos / no gravados</option>
                                                            <option value="4">4. Variación por avalúo / ajuste contable</option>
                                                            <option value="5">5. Otros motivos justificados</option>
                                                        </select>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>

                                        <!-- BLOQUE 4: IDENTIFICACIÓN DE LA DECLARACIÓN SRI DIMM (AUTODETECTADA) -->
                                        <div class="patrimonial-dimm-panel">
                                            <div class="patrimonial-dimm-panel-header">
                                                <span class="patrimonial-dimm-bullet">▾</span>
                                                <h5>Identificación de la declaración SRI DIMM</h5>
                                            </div>
                                            <div class="patrimonial-dimm-panel-body">
                                                <div class="patrimonial-declarante-summary">
                                                    <div class="patrimonial-meta-item">
                                                        <span class="patrimonial-meta-label">Año fiscal:</span>
                                                        <strong class="patrimonial-meta-val" id="patXmlPreviewAnio">—</strong>
                                                    </div>
                                                    <div class="patrimonial-meta-item">
                                                        <span class="patrimonial-meta-label">Tipo identificación:</span>
                                                        <strong class="patrimonial-meta-val" id="patXmlPreviewTipoIdent">RUC</strong>
                                                    </div>
                                                    <div class="patrimonial-meta-item">
                                                        <span class="patrimonial-meta-label">Número de identificación:</span>
                                                        <strong class="patrimonial-meta-val" id="patXmlPreviewNumIdent">—</strong>
                                                    </div>
                                                    <div class="patrimonial-meta-item patrimonial-meta-item--wide">
                                                        <span class="patrimonial-meta-label">Declarante / Razón Social:</span>
                                                        <strong class="patrimonial-meta-val" id="patXmlPreviewNombre">—</strong>
                                                    </div>
                                                    <div class="patrimonial-meta-item">
                                                        <span class="patrimonial-meta-label">Tipo declaración:</span>
                                                        <strong class="patrimonial-meta-val" id="patXmlPreviewTipoDec">Individual</strong>
                                                    </div>
                                                    <div class="patrimonial-meta-item patrimonial-meta-item--wide" id="divPatXmlPreviewConyugeRow" style="display: none;">
                                                        <span class="patrimonial-meta-label">C&oacute;nyuge / Conviviente:</span>
                                                        <strong class="patrimonial-meta-val" id="patXmlPreviewConyuge">—</strong>
                                                    </div>
                                                </div>
                                                <p class="patrimonial-dimm-note">✓ Los datos del declarante y cónyuge se vinculan desde la configuración fiscal superior y la ficha del cliente.</p>

                                                <!-- Campos ocultos sincronizados para persistencia y generación de XML oficial -->
                                                <input type="hidden" id="patXmlAnio" name="xmlAnio" />
                                                <input type="hidden" id="patXmlTipoDec" name="xmlTipoDec" value="IND" />
                                                <input type="hidden" id="patXmlPoseeConyuge" name="xmlPoseeConyuge" value="SI" />
                                                <input type="hidden" id="patXmlTipoIdentConyuge" name="xmlTipoIdentConyuge" value="C" />
                                                <input type="hidden" id="patXmlNumIdentConyuge" name="xmlNumIdentConyuge" />
                                                <input type="hidden" id="patXmlNombreConyuge" name="xmlNombreConyuge" />
                                                <input type="hidden" id="patXmlTipoIdent" name="xmlTipoIdent" value="R" />
                                                <input type="hidden" id="patXmlNumIdent" name="xmlNumIdent" />
                                                <input type="hidden" id="patXmlNombre" name="xmlNombre" />
                                                <input type="hidden" id="patXmlRegularizacion" name="xmlRegularizacion" value="2" />
                                            </div>
                                        </div>

                                    </div>

                                    <div class="patrimonial-nav-row">
                                        <button type="button" class="patrimonial-secondary-button" data-nav-to="pasivos">
                                            ← Volver a Pasivos
                                        </button>
                                    </div>
                                </div>

                                <div class="patrimonial-modal" hidden>
                                    <div class="patrimonial-modal-dialog" role="dialog" aria-modal="true" aria-labelledby="patrimonialModalTitle">
                                        <div class="patrimonial-modal-header">
                                            <div>
                                                <span class="patrimonial-modal-subtitle"></span>
                                                <h4 id="patrimonialModalTitle" class="patrimonial-modal-title">Nuevo registro</h4>
                                            </div>
                                            <button type="button" class="patrimonial-modal-close" data-patrimonial-close aria-label="Cerrar">×</button>
                                        </div>
                                        <div class="patrimonial-modal-form"></div>
                                        <div class="patrimonial-modal-footer">
                                            <button type="button" class="patrimonial-secondary-button" data-patrimonial-close>Cancelar</button>
                                            <button type="button" class="patrimonial-primary-button" data-patrimonial-save>Guardar registro</button>
                                        </div>
                                    </div>
                                </div>
                            </asp:Panel>
                        </div>
                    </div>
                    <details class="summary-container-modern crm-section crm-table-panel" aria-labelledby="crmEdicionServiciosTitulo">
                        <summary id="salesSummaryHeader" class="section-header-modern crm-section-header sales-section-heading" style="cursor:pointer">
                            <div>
                                <h3 id="crmEdicionServiciosTitulo">RESUMEN DE SERVICIOS ALMACENADOS</h3>
                                <p>Servicios registrados y estado de las operaciones de este cliente.</p>
                            </div>
                        </summary>

                        <div class="grids-layout crm-section-body">
                            <div class="grid-box crm-scroll-region" role="region" aria-label="Servicios pendientes o en proceso">
                                <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand" OnItemDataBound="RadGrid_ItemDataBoundDeclaracionIva" CssClass="modern-radgrid">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="PROCESO" HeaderText="FECHA DEL PROCESO" SortExpression="PROCESO" UniqueName="PROCESO"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="NUMCOTIZACION" HeaderText="N.º COTIZACIÓN" SortExpression="NUMCOTIZACION" UniqueName="NUMCOTIZACION"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="fechaVenta" Display="false" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" Display="false" HeaderText="DIAS TRANSCURRIDOS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="COD" Display="false" HeaderText="COD" SortExpression="COD" UniqueName="COD"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="CLIENTE" Display="false" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="DETALLE" Display="false" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE"></telerik:GridBoundColumn>

                                            <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACION" SortExpression="ASIGNACION" UniqueName="ASIGNACION">
                                                <ItemTemplate>
                                                    <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" CssClass="grid-select"></asp:DropDownList>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridBoundColumn DataField="ESPECIFICACIONES" Display="false" HeaderText="ESPECIFICACIONES DEL CASO" SortExpression="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="OBSERVACION" Display="false" HeaderText="OBSERVACIONES ADICIONALES" SortExpression="OBSERVACION" UniqueName="OBSERVACION"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="TIPOREGISTRO" HeaderText="Tipo" SortExpression="TIPOREGISTRO" UniqueName="TIPOREGISTRO"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="periodicidad" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="DETALLEREGISTRO" HeaderText="Detalle" SortExpression="DETALLEREGISTRO" UniqueName="DETALLEREGISTRO"></telerik:GridBoundColumn>

                                            <telerik:GridTemplateColumn DataField="ESTADOPROC" Display="false" HeaderText="ESTADO PROCESO" SortExpression="ESTADOPROC" UniqueName="ESTADOPROC">
                                                <ItemTemplate>
                                                    <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" CssClass="grid-select"></asp:DropDownList>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridTemplateColumn DataField="OBSANALISIS" Display="false" HeaderText="OBSERVACIONES ANALISIS" SortExpression="OBSANALISIS" UniqueName="OBSANALISIS">
                                                <ItemTemplate>
                                                    <asp:TextBox ID="txtObsAnalisis" runat="server" TextMode="MultiLine" CssClass="grid-textarea"></asp:TextBox>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridTemplateColumn DataField="fechaObs" Display="false" HeaderText="FECHA OBSERVACIONES" SortExpression="fechaObs" UniqueName="fechaObs">
                                                <ItemTemplate>
                                                    <telerik:RadDatePicker ID="txtFechaObs" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="Fecha de Entrega" SortExpression="fechaEntrega" UniqueName="fechaEntrega"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="ESTADOAPROBADO" HeaderText="ESTADO SERVICIO" SortExpression="ESTADOAPROBADO" UniqueName="ESTADOAPROBADO"></telerik:GridBoundColumn>

                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar"></telerik:GridButtonColumn>
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Aprobar" ImageUrl="~/imagenes/Ok.ico" Text="Aprobar" UniqueName="Aprobar" Display="false"></telerik:GridButtonColumn>
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="DeleteColumn" Display="false"></telerik:GridButtonColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>

                                <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
                                <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
                            </div>

                            <div class="grid-box crm-scroll-region" role="region" aria-label="Servicios aprobados">
                                <telerik:RadGrid ID="RadGrid2" runat="server" OnItemCommand="RadGrid2_ItemCommand" OnItemDataBound="RadGrid_ItemDataBoundDeclaracionIva" Visible="False" CssClass="modern-radgrid">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="PROCESO" HeaderText="FECHA DEL PROCESO" UniqueName="PROCESO" SortExpression="PROCESO"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="NUMCOTIZACION" HeaderText="N.º COTIZACIÓN" UniqueName="NUMCOTIZACION" SortExpression="NUMCOTIZACION"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" UniqueName="VENDEDOR" SortExpression="VENDEDOR"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="fechaVenta" Display="false" UniqueName="fechaVenta" SortExpression="fechaVenta"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" Display="false" UniqueName="DIASTRANSCURRIDOS" SortExpression="DIASTRANSCURRIDOS"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="COD" Display="false" UniqueName="COD" SortExpression="COD"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="CLIENTE" Display="false" UniqueName="CLIENTE" SortExpression="CLIENTE"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="SERVICIO" UniqueName="SERVICIO" SortExpression="SERVICIO"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="DETALLE" Display="false" UniqueName="DETALLE" SortExpression="DETALLE"></telerik:GridBoundColumn>

                                            <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACION" SortExpression="ASIGNACION" UniqueName="ASIGNACION">
                                                <ItemTemplate>
                                                    <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial"></asp:DropDownList>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridBoundColumn DataField="ESPECIFICACIONES" Display="false" UniqueName="ESPECIFICACIONES" SortExpression="ESPECIFICACIONES"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="OBSERVACION" Display="false" UniqueName="OBSERVACION" SortExpression="OBSERVACION"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="TIPOREGISTRO" HeaderText="Tipo" UniqueName="TIPOREGISTRO" SortExpression="TIPOREGISTRO"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="periodicidad" HeaderText="Periodicidad" UniqueName="periodicidad" SortExpression="periodicidad"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="DETALLEREGISTRO" HeaderText="Detalle" UniqueName="DETALLEREGISTRO" SortExpression="DETALLEREGISTRO"></telerik:GridBoundColumn>

                                            <telerik:GridTemplateColumn DataField="ESTADOPROC" Display="false" HeaderText="ESTADO PROCESO" UniqueName="ESTADOPROC" SortExpression="ESTADOPROC">
                                                <ItemTemplate>
                                                    <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc"></asp:DropDownList>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridTemplateColumn DataField="OBSANALISIS" Display="false" HeaderText="OBSERVACIONES ANALISIS" UniqueName="OBSANALISIS" SortExpression="OBSANALISIS">
                                                <ItemTemplate>
                                                    <asp:TextBox ID="txtObsAnalisis" runat="server" TextMode="MultiLine"></asp:TextBox>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridTemplateColumn DataField="fechaObs" Display="false" HeaderText="FECHA OBSERVACIONES" UniqueName="fechaObs" SortExpression="fechaObs">
                                                <ItemTemplate>
                                                    <telerik:RadDatePicker ID="txtFechaObs" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="Fecha de Entrega" UniqueName="fechaEntrega" SortExpression="fechaEntrega"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="ESTADOAPROBADO" HeaderText="ESTADO SERVICIO" UniqueName="ESTADOAPROBADO" SortExpression="ESTADOAPROBADO"></telerik:GridBoundColumn>

                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar"></telerik:GridButtonColumn>
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Desaprobar" ImageUrl="~/imagenes/retorno.png" Text="Desaprobar" UniqueName="Desaprobar"></telerik:GridButtonColumn>
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>

                                <asp:SqlDataSource ID="SqlDataSource2" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
                                <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
                            </div>
                        </div>

                    </details>
                    <div class="actions-footer crm-action-bar" role="group" aria-label="Acciones de actualizaci&oacute;n de la venta">
                        <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="Enviar Orden" Visible="False" CssClass="btn-modern btn-primary" />
                        <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Guardar incompleta" CssClass="btn-modern btn-wait" />
                        <asp:Button ID="Button4" runat="server" OnClick="Button4_Click" Text="Guardar y enviar al flujo" CssClass="btn-modern btn-flow" />
                        <asp:Button ID="Button3" runat="server" OnClick="Button3_Click" Text="Actualizar" Visible="False" CssClass="btn-modern btn-update" />
                        <asp:Button ID="nuevo" runat="server" Text="Cancelar" OnClick="nuevo_Click1" CssClass="btn-modern btn-cancel" />
                    </div>
                </div>
            </div>
            <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow1" runat="server" OpenerElementID="imprime"
                Width="1050px" Height="600px" Modal="true" Title="Generacion de Servicios" Behaviors="Close, Move">
                <ContentTemplate>
                    <div class="window-content-wrapper crm-section">
                        <telerik:RadGrid ID="RadGrid3" runat="server" AllowPaging="True" AllowSorting="True"
                            Culture="es-ES" OnItemCommand="RadGrid3_ItemCommand" PageSize="50" CssClass="modern-radgrid">
                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="IdServCli">
                                <Columns>
                                    <telerik:GridBoundColumn DataField="IdServCli" DataType="System.Int32" Display="false" UniqueName="IdServCli"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="IdCli" DataType="System.Int32" Display="false" UniqueName="IdCli"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="nombre" HeaderText="Nombre Cliente" UniqueName="nombre"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="periodicidad" HeaderText="Periodicidad" UniqueName="periodicidad"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="TipoServ" HeaderText="Tipo de Servicio" UniqueName="TipoServ"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="servicio" HeaderText="Servicio" UniqueName="servicio"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="preServicio" HeaderText="Existente" UniqueName="preServicio"></telerik:GridBoundColumn>

                                    <telerik:GridTemplateColumn DataField="Obs" HeaderText="Observacion" UniqueName="Obs">
                                        <ItemTemplate>
                                            <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" Rows="2"
                                                CssClass="grid-textarea-light" Text='<%# DataBinder.Eval(Container, "DataItem.observacion") %>'></asp:TextBox>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridTemplateColumn DataField="Generar" HeaderText="Generar" UniqueName="Generar">
                                        <ItemTemplate>
                                            <div class="checkbox-wrapper">
                                                <asp:CheckBox ID="chkGenerar" runat="server" />
                                            </div>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>

                        <div class="modal-footer-actions crm-action-bar" role="group" aria-label="Acciones de generaci&oacute;n de servicios">
                            <asp:Button ID="btnGenerar" runat="server" Text="Generar Servicios Seleccionados"
                                OnClick="btnGenerar_Click" CssClass="btn-modern btn-flow" />
                        </div>
                    </div>
                </ContentTemplate>
            </telerik:RadWindow>
            <telerik:RadWindow ID="RadWindow2" runat="server" Width="950px" Height="600px" Modal="true"
                Title="Consulta de Ordenes" Behaviors="Close, Move">
                <ContentTemplate>
                    <div class="window-content-wrapper crm-section">
                        <asp:Label ID="lblIdOrden" runat="server" CssClass="id-label-hidden"></asp:Label>

                        <div class="section-divider-center crm-section-header">
                            <span>&Oacute;rdenes Registradas</span>
                        </div>

                        <telerik:RadGrid ID="rdgOrdenes" runat="server" Culture="es-ES" OnItemCommand="rdgOrdenes_ItemCommand"
                            CssClass="modern-radgrid">
                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                            <MasterTableView AutoGenerateColumns="False">
                                <Columns>
                                    <telerik:GridBoundColumn Display="false" DataField="sec" UniqueName="sec"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="ASESOR" HeaderText="Asesor" UniqueName="ASESOR"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="AGENCIA" HeaderText="Agencia" UniqueName="AGENCIA"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="apellidoPaterno" HeaderText="Apellido Paterno" UniqueName="apellidoPaterno"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="apellidoMaterno" HeaderText="Apellido Materno" UniqueName="apellidoMaterno"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Nombre1" HeaderText="Nombre" UniqueName="Nombre1"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Nombre2" Display="false" UniqueName="Nombre2"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="fecha" DataType="System.DateTime" HeaderText="Fecha"
                                        DataFormatString="{0:dd/MM/yyyy}" UniqueName="fecha">
                                    </telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="Servicio" HeaderText="Servicio" UniqueName="Servicio"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="periodos" HeaderText="Periodos" UniqueName="periodos"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="valor" DataType="System.Decimal" HeaderText="Valor"
                                        DataFormatString="{0:C}" UniqueName="valor">
                                    </telerik:GridBoundColumn>

                                    <%-- Columnas Ocultas para CodeBehind --%>
                                    <telerik:GridBoundColumn DataField="estado" Display="false" UniqueName="estado"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="obs" Display="false" UniqueName="obs"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="fechaObs" Display="false" UniqueName="fechaObs"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="horaObs" Display="false" UniqueName="horaObs"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Obs2" Display="false" UniqueName="Obs2"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="cargadoSRI" Display="false" UniqueName="cargadoSRI"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="fechaCarga" Display="false" UniqueName="fechaCarga"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="pagoRealizado" Display="false" UniqueName="pagoRealizado"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="usu_nombre" Display="false" UniqueName="usu_nombre"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="idCliente" Display="false" UniqueName="idCliente"></telerik:GridBoundColumn>

                                    <telerik:GridButtonColumn ButtonType="LinkButton" Text="Seleccionar" CommandName="Seleccionar"
                                        HeaderStyle-Width="100px" ItemStyle-CssClass="select-link">
                                    </telerik:GridButtonColumn>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>
                    </div>

                </ContentTemplate>
            </telerik:RadWindow>
        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="ddlServiciosPeriodicos" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="cbx_opcion" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlServicioLinea" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlPeriodicidad" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlServicios" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlAnexoGastosPlan" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtValorReclamo" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtTasa" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtValorSolicitar" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtFacturasEmitir" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtDescuento" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtExtra" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlIva" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtAnticipo" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlCondiciones" EventName="SelectedIndexChanged" />
            <asp:PostBackTrigger ControlID="Button2" />
            <asp:PostBackTrigger ControlID="Button3" />
            <asp:PostBackTrigger ControlID="Button4" />
            <asp:PostBackTrigger ControlID="btnSubirDocumentoDevolucion" />
        </Triggers>
    </asp:UpdatePanel>
    <script src="<%= ResolveUrl("~/Scripts/venta-electronica-datos.js?v=20261020-consulta-identificacion") %>"></script>
    <asp:UpdateProgress ID="UpdateProgress1" runat="server">
        <ProgressTemplate>
            <div style="position: fixed; text-align: center; height: 100%; width: 100%; top: 0; right: 0; left: 0; z-index: 9999; background-color: rgba(0,0,0,0.5);">
                <div style="position: relative; top: 45%; padding: 20px; background-color: #ffffff; border-radius: 10px; display: inline-block; box-shadow: 0 4px 15px rgba(0,0,0,0.2);">
                    <img src="https://i.gifer.com/ZKZg.gif" alt="Cargando..." style="width: 40px; vertical-align: middle; margin-right: 10px;" />
                    <span style="font-family: 'Inter', sans-serif; font-weight: 600; color: #4B6D80;">Procesando solicitud...</span>
                </div>
            </div>
        </ProgressTemplate>
    </asp:UpdateProgress>
</asp:Content>
