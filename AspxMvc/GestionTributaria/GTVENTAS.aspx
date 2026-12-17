<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GTVENTAS.aspx.cs" Inherits="AspxMvc.GTVENTAS" Culture="es-EC" UICulture="es-EC" ResponseEncoding="utf-8" MaintainScrollPositionOnPostback="true" %>
<%@ Register Src="~/Controls/PeriodicidadServicioInfo.ascx" TagPrefix="crm" TagName="PeriodicidadServicioInfo" %>
<%@ Register Src="~/GestionTributaria/VentaElectronicaDatos.ascx" TagPrefix="crm" TagName="VentaElectronicaDatos" %>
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
    <asp:PlaceHolder ID="phRenovacionPopupHead" runat="server" Visible="false">
        <style>
            body.app-body.sidebar-v2.page-gtventas .app-sidebar,
            body.app-body.sidebar-v2.page-gtventas .app-topbar,
            body.page-gtventas #crm-return-alert-host { display:none!important; }
            body.app-body.sidebar-v2.page-gtventas { padding:0!important; margin:0!important; }
            body.app-body.sidebar-v2.page-gtventas .app-shell,
            body.app-body.sidebar-v2.page-gtventas .app-workspace { display:block!important; margin:0!important; padding:0!important; min-height:0!important; }
            body.app-body.sidebar-v2.page-gtventas .app-content { width:100%!important; max-width:none!important; margin:0!important; padding:16px!important; box-sizing:border-box; }
        </style>
    </asp:PlaceHolder>
    <% if (Request.QueryString["popup"] == "1" || Request.QueryString["modo"] == "DEVOLUCIONES" && Request.QueryString["popup"] != null) { %>
        <style>
            .app-sidebar,
            .app-topbar,
            #crm-return-alert-host,
            .crm-section--assignment { display:none!important; }
            body.app-body { padding:0!important; margin:0!important; background:#f8fafc!important; }
            .app-shell,
            .app-workspace { display:block!important; margin:0!important; padding:0!important; min-height:0!important; width:100%!important; }
            .app-content { width:100%!important; max-width:none!important; margin:0!important; padding:8px 16px 24px 16px!important; box-sizing:border-box!important; }
        </style>
    <% } %>
        <script>
            function crmCerrarEditorRenovacion() {
                var editor = window.radWindow || (window.frameElement && window.frameElement.radWindow);
                if (!editor) return true;
                editor.close();
                return false;
            }
        </script>
    </asp:PlaceHolder>
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/venta-electronica-datos.css?v=20261019-requisitos") %>" />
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
        function permitirNumeroEntero(e) {
            var key = e.key || String.fromCharCode(e.which || e.keyCode);
            if (key === "Backspace" || key === "Tab" || key === "Delete" || key === "ArrowLeft" || key === "ArrowRight") return true;
            return /[0-9]/.test(key);
        }
        function filtrarNumeroEntero(input) {
            input.value = input.value.replace(/[^0-9]/g, "");
        }
    </script>
    <style>
        html body .app-content .main-card-service.sales-service-card .negociacion-numeros {
            grid-column: 1 / -1 !important;
            width: 100% !important;
            min-width: 0 !important;
            box-sizing: border-box !important;
            margin: 10px 0 16px !important;
            padding: 0 !important;
            border: 2px solid #2563eb !important;
            border-left-width: 6px !important;
            border-radius: 12px !important;
            background: #eaf2ff !important;
            box-shadow: 0 4px 12px rgba(37,99,235,.12) !important;
        }
        html body .app-content .main-card-service.sales-service-card .negociacion-numeros label {
            display: flex !important;
            align-items: center !important;
            gap: 14px !important;
            margin: 0 !important;
            padding: 18px 20px !important;
            color: #123f7a !important;
            font: 800 17px/1.4 'Segoe UI',Arial,sans-serif !important;
            text-transform: none !important;
            cursor: pointer;
        }
        html body .app-content .main-card-service.sales-service-card .negociacion-numeros input[type="checkbox"] {
            position: static !important;
            display: inline-block !important;
            opacity: 1 !important;
            width: 24px !important;
            height: 24px !important;
            margin: 0 !important;
            flex-shrink: 0;
            appearance: auto !important;
            accent-color: #2563eb;
            cursor: pointer;
        }
        html body .app-content .main-card-service.sales-service-card .negociacion-numeros:has(input:checked) {
            background: #dbeafe !important;
        }
        html body .app-content .main-card-service.sales-service-card .negociacion-numeros:focus-within {
            outline: 2px solid #2563eb;
            outline-offset: 3px;
        }
        .app-content .sales-service-card .sales-service-config > .obligacion-contable-iva {
            grid-column: 7 / -1;
            align-self: start;
            justify-self: start;
            border: 1px solid #d6e3f2;
            border-radius: 8px;
            background: #f8fbff;
        }
        .app-content .sales-service-card .obligacion-contable-iva label {
            display: flex;
            align-items: center;
            gap: 8px;
            margin: 0;
            padding: 8px 12px;
            color: #123f7a;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
        }
        .app-content .sales-service-card .obligacion-contable-iva input[type="checkbox"] {
            width: 16px;
            height: 16px;
            margin: 0;
            flex-shrink: 0;
            accent-color: #2563eb;
        }
        @media (min-width: 901px) {
            .app-content .sales-service-card .sales-service-config:has(> .obligacion-contable-iva) > .service-period-panel {
                grid-column: 1 / span 6 !important;
            }
        }
        @media (max-width: 900px) {
            .app-content .sales-service-card .sales-service-config > .obligacion-contable-iva {
                grid-column: 1 / -1;
            }
        }
        .app-content .main-card-service.sales-service-card .sales-service-config > .fe-venta-container,
        .app-content .main-card-service.sales-service-card .sales-service-config > [id$="pnlFirmaConfig"],
        .app-content .main-card-service.sales-service-card .sales-service-layout > .fe-venta-container,
        .app-content .main-card-service.sales-service-card .sales-service-layout > [id$="pnlFirmaConfig"],
        .sales-service-config > .fe-venta-container,
        .sales-service-layout > .fe-venta-container,
        .fe-venta-container {
            grid-column: 1 / -1 !important;
            width: 100% !important;
            max-width: 100% !important;
            min-width: 0 !important;
            box-sizing: border-box !important;
        }

        .fe-ocultar-panel {
            display: none !important;
        }

        .service-selection-grid {
            grid-column: 1 / -1;
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 16px;
            align-items: start;
            width: 100%;
        }

        .service-selection-grid > .legal-area-field {
            grid-column: 1 / -1;
        }

        @media (max-width: 640px) {
            .service-selection-grid {
                grid-template-columns: minmax(0, 1fr);
            }
        }

        .legal-area-field {
            min-width: 0;
        }

        .legal-service-panel {
            grid-column: 1 / -1;
            margin: 4px 0 10px;
            padding: 18px;
            border: 1px solid #cbdcf2;
            border-radius: 12px;
            background: #f8fbff;
            box-shadow: 0 6px 18px rgba(15, 67, 119, 0.05);
        }

        .legal-service-header {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 20px;
            padding-bottom: 14px;
            margin-bottom: 16px;
            border-bottom: 1px solid #e3edf8;
        }

            .legal-service-header h4 {
                margin: 0 0 5px;
                color: #123d67;
                font-size: 1rem;
            }

        .legal-service-description {
            display: block;
            color: #5b7189;
            font-size: .82rem;
            line-height: 1.45;
        }

        .legal-priority-summary {
            flex: 0 0 auto;
            padding: 7px 11px;
            border-radius: 999px;
            background: #eaf3ff;
            color: #07579e;
            font-size: .78rem;
            font-weight: 700;
        }

        .legal-fields-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 15px 18px;
            align-items: start;
        }

        .legal-other-attorney {
            grid-column: 1 / -1;
            max-width: calc(50% - 9px);
        }

        .legal-required {
            color: #c62828;
        }

        .asesoria-contable-panel {
            margin-top: 16px;
            padding: 20px;
            border: 1px solid #d5e3f1;
            border-radius: 14px;
            background: linear-gradient(145deg, #ffffff 0%, #f8fbff 100%);
            box-shadow: 0 8px 22px rgba(23, 71, 127, .06);
        }

        .asesoria-contable-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 16px;
            margin-bottom: 6px;
        }

        .asesoria-contable-heading {
            color: #17477f;
            font-size: 13px;
            font-weight: 800;
            letter-spacing: .04em;
            text-transform: uppercase;
        }

        .asesoria-contable-help {
            color: #1976d2;
            font-size: 12px;
            font-weight: 700;
            text-decoration: none;
            white-space: nowrap;
        }

        .asesoria-contable-description {
            margin: 0 0 15px;
            color: #617c9e;
            font-size: 12px;
        }

        .asesoria-contable-options {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 14px;
        }

        .asesoria-contable-option {
            display: flex;
            position: relative;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            min-height: 168px;
            padding: 20px;
            border: 1px solid #d8e6f3;
            border-radius: 11px;
            background: #fff;
            cursor: pointer;
            text-align: center;
            transition: border-color .18s ease, box-shadow .18s ease, transform .18s ease;
        }

            .asesoria-contable-option:hover {
                border-color: #82add8;
                box-shadow: 0 5px 14px rgba(23, 87, 160, .10);
                transform: translateY(-1px);
            }

            .asesoria-contable-option:has(input:checked) {
                border-color: #1557c0;
                background: #f0f7ff;
                box-shadow: 0 5px 16px rgba(21, 87, 192, .14);
            }

        .asesoria-contable-radio {
            position: absolute;
            top: 14px;
            right: 14px;
            width: 17px;
            height: 17px;
            margin: 0;
            accent-color: #1976d2;
        }

        .asesoria-contable-icon {
            display: flex;
            align-items: center;
            justify-content: center;
            width: 58px;
            height: 58px;
            margin: 0 0 12px;
            border-radius: 18px;
            flex: 0 0 auto;
        }

            .asesoria-contable-icon svg {
                width: 28px;
                height: 28px;
            }

        .asesoria-contable-icon-basic {
            background: #eaf7ed;
            color: #28a745;
        }

        .asesoria-contable-icon-normal {
            background: #e8f3ff;
            color: #1976d2;
        }

        .asesoria-contable-icon-advanced {
            background: #fff3df;
            color: #ed8500;
        }

        .asesoria-contable-option-title {
            margin-bottom: 3px;
            color: #004b87;
            font-size: 14px;
            font-weight: 800;
        }

        .asesoria-contable-option-text {
            color: #455b73;
            font-size: 12px;
            line-height: 1.45;
        }

        @media (max-width: 980px) {
            .legal-fields-grid {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }

            .legal-other-attorney {
                max-width: 100%;
            }

            .asesoria-contable-options {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }
        }

        @media (max-width: 640px) {
            .legal-service-header {
                flex-direction: column;
            }

            .legal-fields-grid {
                grid-template-columns: 1fr;
            }

            .service-selection-grid {
                grid-template-columns: 1fr;
            }

            .asesoria-contable-header {
                align-items: flex-start;
                flex-direction: column;
                gap: 6px;
            }

            .asesoria-contable-panel {
                padding: 15px;
            }

            .asesoria-contable-options {
                grid-template-columns: 1fr;
            }
        }
    </style>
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

        html body .commercial-workflow--renovacion .requirements-panel .req-title,
        html body .commercial-workflow--renovacion .requirements-panel .grid-requisitos {
            display: block !important;
        }

        html body .commercial-workflow--renovacion .requirements-panel .requirements-confirmation-wrap {
            display: flex !important;
        }

        .commercial-workflow--renovacion .actions-footer { display:none; }

        .renovacion-confirmacion { margin-top:20px; padding:20px; border:1px solid #c9dff0; border-radius:14px; background:#f4f9ff; color:#15314f; }
        .renovacion-confirmacion > span { display:block; margin-bottom:14px; }
        .renovacion-confirmacion ul:empty { display:none; }
        .renovacion-confirmacion .renovacion-acciones { display:flex; align-items:center; flex-wrap:wrap; gap:12px; margin-top:16px; }
        html body .renovacion-confirmacion .renovacion-aceptacion { display:flex; align-items:center; gap:10px; }
        html body .renovacion-confirmacion .renovacion-aceptacion label { display:inline!important; margin:0!important; padding:0!important; height:auto!important; background:none!important; border:0!important; box-shadow:none!important; color:#15314f!important; font:600 13px/1.5 'Segoe UI',sans-serif!important; text-transform:none!important; text-decoration:none!important; cursor:pointer; }
        html body .renovacion-confirmacion .renovacion-aceptacion label::before,
        html body .renovacion-confirmacion .renovacion-aceptacion label::after { content:none!important; }
        html body .renovacion-confirmacion .renovacion-aceptacion input[type=checkbox] { position:static!important; display:inline-block!important; visibility:visible!important; opacity:1!important; width:18px!important; height:18px!important; margin:0!important; clip:auto!important; clip-path:none!important; appearance:auto!important; -webkit-appearance:checkbox!important; accent-color:#075bbb; flex-shrink:0; }

        /* Ajuste para pantallas pequeñas */
        @media (max-width: 900px) {
            .row-grid {
                grid-template-columns: 1fr !important;
            }
        }

        .row-grid {
            display: grid !important;
            grid-template-columns: 1fr 1fr !important; /* Columnas simétricas */
            gap: 30px;
            margin-bottom: 20px;
        }

            .row-grid .col-side .input-modern, .row-grid .col-side .controlPersonalizado {
                width: 100%;
            }

        .crm-section-header,
        .section-header-modern {
            justify-content: flex-start !important;
            gap: 15px !important;
        }

        .crm-action-bar {
            justify-content: flex-start !important;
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

        .section-header-modern {
            background-color: #4B6D80;
            padding: 12px;
            text-align: center;
        }

            .section-header-modern h3 {
                color: white !important;
                margin: 0;
                font-size: 1.1rem;
                letter-spacing: 1px;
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

        .renta-preanalisis .sales-field-vendedor,
        .renta-preanalisis .sales-field-fecha-venta,
        .renta-preanalisis .sales-field-fecha-entrega,
        .renta-preanalisis [id$='pnlVencimientoServicio'] {
            display: none !important;
        }

        .renta-year-only .RadPicker,
        .renta-year-only .RadDatePicker,
        .renta-year-only .rcTable,
        .renta-year-only .RadInput,
        .renta-year-only table.rcTable,
        .renta-year-only table {
            display: none !important;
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

        .opportunity-value-reference {
            grid-column: 1 / -1;
            background: #eef6ff;
            border: 1px solid #b8d7f5;
            border-left: 4px solid #1976d2;
            border-radius: 10px;
            padding: 14px 16px;
            margin-top: 15px;
        }

            .opportunity-value-reference strong {
                color: #0d4777;
                display: block;
                margin-bottom: 4px;
            }

            .opportunity-value-reference p {
                color: #4a6478;
                font-size: 12px;
                margin: 0 0 12px;
            }

        .opportunity-value-metrics {
            display: grid;
            grid-template-columns: repeat(3, minmax(160px, 1fr));
            gap: 10px;
        }

        .opportunity-value-metric {
            background: #fff;
            border-radius: 8px;
            padding: 10px 12px;
            color: #294861;
            font-size: 12px;
        }

            .opportunity-value-metric span {
                display: block;
                color: #102f49;
                font-size: 16px;
                font-weight: 800;
                margin-top: 3px;
            }

        .opportunity-value-difference.is-complete span {
            color: #198754;
        }

        .opportunity-value-difference.is-pending span {
            color: #c06b00;
        }

        .opportunity-value-difference.is-over span {
            color: #c62828;
        }

        @media (max-width: 760px) {
            .opportunity-value-metrics {
                grid-template-columns: 1fr;
            }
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
            text-align: right;
            border-radius: 6px;
            border: 1px solid #cbd5e0;
            padding: 5px;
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
            margin-top: 30px;
            padding: 20px;
            background: #fdfdfd;
            border-radius: 15px;
        }

        .section-divider-center {
            text-align: center;
            border-bottom: 2px solid #eef2f7;
            line-height: 0.1em;
            margin: 20px 0 30px;
        }

            .section-divider-center span {
                background: #fdfdfd;
                padding: 0 20px;
                color: #4B6D80;
                font-weight: bold;
                text-transform: uppercase;
                letter-spacing: 1.5px;
            }

        .grids-layout {
            display: flex;
            flex-direction: column;
            gap: 20px;
            align-items: center;
        }

        .grid-box {
            width: 100%;
            max-width: 1000px;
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

        .reclamo-iva-empresas-period [id$='lblAnioInicio'],
        .reclamo-iva-empresas-period [id$='lblMesInicio'],
        .reclamo-iva-empresas-period [id$='lblAnioHasta'],
        .reclamo-iva-empresas-period [id$='lblMesHasta'] {
            width: auto !important;
            min-width: 132px;
            flex: 0 0 auto;
            line-height: 1.25;
            padding-right: 5px;
        }

        .requirements-panel--sociedad .requirement-item-check {
            margin: 0;
            vertical-align: middle;
            display: inline-block;
        }

        html body .commercial-workflow .requirements-confirmation-wrap {
            margin-top: 15px;
            padding: 10px;
            background: #e3f2fd;
            border-radius: 6px;
            text-align: center;
        }

        html body .commercial-workflow .requirements-confirmation-text {
            margin-left: 6px;
            color: #1976d2;
            font-size: 12px;
            font-weight: 700;
            vertical-align: middle;
        }

        html body .commercial-workflow .requirements-confirmation-wrap label[for$='chkConfirmarRequisitosSociedad'],
        html body .commercial-workflow .requirements-confirmation-wrap .rfdCheckboxUnchecked,
        html body .commercial-workflow .requirements-confirmation-wrap .rfdCheckboxChecked {
            display: none !important;
        }

        html body .commercial-workflow .requirements-confirmation-wrap input[type="checkbox"],
        html body .commercial-workflow .requirements-panel--sociedad input[id$='chkRequisitoSociedad'],
        html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad input[id$='chkRequisitoSociedad'],
        html body .app-content .main-card-service.sales-service-card .requirements-confirmation-wrap input[type="checkbox"] {
            position: static !important;
            width: 18px !important;
            height: 18px !important;
            margin: 0 !important;
            padding: 0 !important;
            overflow: visible !important;
            clip: auto !important;
            clip-path: none !important;
            appearance: auto !important;
            -webkit-appearance: checkbox !important;
            accent-color: #1976d2 !important;
            cursor: pointer !important;
            vertical-align: middle !important;
        }
    </style>
    <link rel="stylesheet" href="../Content/ventas-servicios.css?v=20261019-proveedor-compacto" />
    <style>
        #salesClientHeader,
        #salesAssignmentHeader,
        #salesServiceHeader {
            display: flex !important;
            justify-content: flex-start !important;
            align-items: flex-start !important;
            min-height: 62px;
            padding: 13px 18px !important;
            border-bottom: 1px solid #b7cae0 !important;
            background: #e4effb !important;
            text-align: left !important;
            box-sizing: border-box;
        }

        #salesClientHeader > div,
        #salesAssignmentHeader > div,
        #salesServiceHeader > div {
            width: 100%;
            text-align: left !important;
        }

        #salesClientHeader h3,
        #salesClientHeader p,
        #salesAssignmentHeader h3,
        #salesAssignmentHeader p,
        #salesServiceHeader h3,
        #salesServiceHeader p {
            margin-left: 0 !important;
            text-align: left !important;
        }

        #salesClientHeader h3,
        #salesAssignmentHeader h3,
        #salesServiceHeader h3 {
            color: #123f6d !important;
            text-transform: uppercase !important;
        }

        #salesClientHeader p,
        #salesAssignmentHeader p,
        #salesServiceHeader p {
            color: #536b82 !important;
        }

        .payment-condition-status {
            display: block;
            margin-top: 8px;
            color: #a34700 !important;
            font-size: 12px;
            font-weight: 700;
        }

        html body .app-content [id$='pnlCondicionesPago'] {
            grid-column: 1 / -1 !important;
            width: 100% !important;
        }

        html body .app-content .sales-condiciones-choices.choice-chip-row {
            display: flex !important;
            flex-wrap: nowrap !important;
            align-items: center;
            width: 100%;
        }

        html body .app-content .sales-condiciones-choices .choice-chip {
            flex: 0 0 auto !important;
            width: auto !important;
            white-space: nowrap;
            text-transform: uppercase;
        }

        .sales-payment-details {
            grid-column: 1 / -1;
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 14px;
        }

        @media (max-width: 640px) {
            .sales-payment-details { grid-template-columns: 1fr; }
        }

        .app-content .sales-service-card .sales-service-config > .valor-aproximado-solicitar {
            grid-column: 1 / -1 !important;
            width: 100% !important;
            max-width: 100% !important;
            min-width: 0 !important;
            box-sizing: border-box !important;
            margin-bottom: 16px;
            padding: 14px 16px;
            border: 1px solid #cce2f5;
            border-radius: 10px;
            background: #f8fbfe;
        }

        .valor-aproximado-solicitar .valor-aproximado-grid {
            display: grid;
            grid-template-columns: minmax(240px, 340px) minmax(0, 1fr);
            gap: 12px 20px;
            align-items: end;
        }

        @media (max-width: 768px) {
            .valor-aproximado-solicitar .valor-aproximado-grid {
                grid-template-columns: 1fr;
            }
        }

        .devolucion-period-info {
            grid-column: 1 / -1;
            display: flex;
            align-items: center;
            gap: 10px;
            margin-top: 12px;
            padding: 12px 16px;
            border: 1px solid #bfd2ec;
            border-radius: 8px;
            background: #f4f7fe;
            color: #004b87;
            font-size: 13px;
            font-weight: 600;
        }

        .sales-service-details #asesoria-inputs-container {
            display: grid;
            width: 100%;
            max-width: 760px;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 12px 18px;
            align-items: start;
        }

        .sales-service-details #asesoria-inputs-container > [id$='divDetalleHeaderDevolucion'],
        .sales-service-details #asesoria-inputs-container > .sales-field-vendedor,
        .sales-service-details #asesoria-inputs-container > .devolucion-vendedor,
        .sales-service-details #asesoria-inputs-container > [id$='pnlPeriodosContenedor'],
        .sales-service-details #asesoria-inputs-container > .sales-field-detalle,
        .sales-service-details #asesoria-inputs-container > .devolucion-detalle,
        .sales-service-details #asesoria-inputs-container > [id$='divEspecificaciones'],
        .sales-service-details #asesoria-inputs-container > .sales-field-especificaciones {
            grid-column: 1 / -1;
        }

        .sales-service-details #asesoria-inputs-container > .sales-field-fecha-venta {
            grid-column: 1;
        }

        .sales-service-details #asesoria-inputs-container > .sales-field-fecha-entrega {
            grid-column: 2;
        }

        .sales-service-details #asesoria-inputs-container > .form-item {
            min-width: 0;
            margin: 0;
        }

        .sales-service-details #asesoria-inputs-container > [id$='pnlPeriodosContenedor'] {
            width: 100%;
            max-width: 760px;
            min-height: 0 !important;
            height: auto;
            align-self: start;
            box-sizing: border-box;
        }

        @media (max-width: 640px) {
            .sales-service-details #asesoria-inputs-container {
                grid-template-columns: minmax(0, 1fr);
            }
            .sales-service-details #asesoria-inputs-container > * {
                grid-column: 1 / -1 !important;
            }
        }

        html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad label[for$='chkConfirmarRequisitosSociedad'],
        html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rfdCheckboxUnchecked,
        html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rfdCheckboxChecked {
            display: none !important;
        }

        html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad input.rfdRealInput[type="checkbox"],
        html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad input[type="checkbox"] {
            position: static !important;
            display: inline-block !important;
            visibility: visible !important;
            opacity: 1 !important;
            width: 18px !important;
            height: 18px !important;
            margin: 0 !important;
            overflow: visible !important;
            clip: auto !important;
            clip-path: none !important;
            appearance: auto !important;
            -webkit-appearance: checkbox !important;
            accent-color: #1976d2 !important;
        }

        html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rgMasterTable {
            width: 100% !important;
            table-layout: fixed !important;
        }

            html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rgMasterTable th:first-child,
            html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rgMasterTable td:first-child,
            html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rgMasterTable th:nth-child(2),
            html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rgMasterTable td:nth-child(2) {
                width: 66px !important;
                min-width: 66px !important;
                max-width: 66px !important;
                text-align: center !important;
                vertical-align: middle !important;
            }

            html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rgMasterTable th:nth-child(3),
            html body .app-content .main-card-service.sales-service-card .requirements-panel--sociedad .rgMasterTable td:nth-child(3) {
                text-align: center !important;
                vertical-align: middle !important;
            }
    </style>
    <style>
        .contabilidad-ventas-panel {
            margin-top: 16px;
            padding: 20px;
            border: 1px solid #d5e3f1;
            border-radius: 14px;
            background: linear-gradient(145deg, #fff 0%, #f7fbff 100%);
            box-shadow: 0 8px 22px rgba(23, 71, 127, .06);
        }

        .contabilidad-ventas-heading {
            margin: 0 0 5px;
            color: #17477f;
            font-size: 13px;
            font-weight: 800;
            letter-spacing: .04em;
            text-transform: uppercase;
        }

        .contabilidad-ventas-description {
            margin: 0 0 15px;
            color: #617c9e;
            font-size: 12px;
        }

        .contabilidad-ventas-option {
            display: flex;
            position: relative;
            align-items: center;
            min-height: 82px;
            padding: 16px 20px;
            border: 1px solid #1d72d8;
            border-radius: 12px;
            background: #f0f7ff;
            box-shadow: 0 5px 14px rgba(29, 95, 209, .10);
        }

        .contabilidad-ventas-radio {
            position: static !important;
            display: inline-block !important;
            visibility: visible !important;
            opacity: 1 !important;
            width: 18px !important;
            height: 18px !important;
            margin: 0 16px 0 0 !important;
            overflow: visible !important;
            clip: auto !important;
            clip-path: none !important;
            appearance: radio !important;
            -webkit-appearance: radio !important;
            accent-color: #1976d2;
            flex: 0 0 auto;
        }

        .contabilidad-ventas-option .rfdRadioUnchecked,
        .contabilidad-ventas-option .rfdRadioChecked {
            display: none !important;
        }

        .contabilidad-ventas-icon {
            display: flex;
            align-items: center;
            justify-content: center;
            width: 50px;
            height: 50px;
            margin-right: 15px;
            border-radius: 15px;
            background: #e6f5ea;
            color: #2ca24c;
            flex: 0 0 auto;
        }

            .contabilidad-ventas-icon svg {
                width: 25px;
                height: 25px;
            }

        .contabilidad-ventas-title {
            margin-bottom: 3px;
            color: #004b87;
            font-size: 15px;
            font-weight: 800;
        }

        .contabilidad-ventas-text {
            color: #455b73;
            font-size: 12px;
            line-height: 1.45;
        }

        .tributaria-asesoria-panel {
            margin-top: 16px;
            padding: 19px;
            border: 1px solid #d5e3f1;
            border-radius: 14px;
            background: linear-gradient(145deg, #fff 0%, #f8fbff 100%);
            box-shadow: 0 8px 22px rgba(23, 71, 127, .06);
        }

        .tributaria-asesoria-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            margin-bottom: 6px;
        }

        .tributaria-asesoria-heading {
            color: #17477f;
            font-size: 13px;
            font-weight: 800;
            letter-spacing: .04em;
            text-transform: uppercase;
        }

        .tributaria-asesoria-help {
            color: #1976d2;
            font-size: 12px;
            font-weight: 700;
            text-decoration: none;
            white-space: nowrap;
        }

        .tributaria-asesoria-description {
            margin: 0 0 15px;
            color: #617c9e;
            font-size: 12px;
        }

        .tributaria-asesoria-options {
            display: flex;
            flex-direction: column;
            gap: 11px;
        }

        .tributaria-asesoria-option {
            display: flex;
            position: relative;
            align-items: center;
            min-height: 86px;
            padding: 14px 16px;
            border: 1px solid #d8e6f3;
            border-radius: 11px;
            background: #fff;
            cursor: pointer;
            transition: border-color .18s ease, box-shadow .18s ease, transform .18s ease;
        }

            .tributaria-asesoria-option:hover {
                border-color: #82add8;
                box-shadow: 0 5px 14px rgba(23, 87, 160, .10);
                transform: translateY(-1px);
            }

            .tributaria-asesoria-option:has(input:checked) {
                box-shadow: 0 5px 16px rgba(21, 87, 192, .14);
            }

        .tributaria-asesoria-radio {
            position: static !important;
            display: inline-block !important;
            visibility: visible !important;
            opacity: 1 !important;
            width: 17px !important;
            height: 17px !important;
            margin: 0 15px 0 1px !important;
            overflow: visible !important;
            clip: auto !important;
            clip-path: none !important;
            appearance: radio !important;
            -webkit-appearance: radio !important;
            accent-color: #1976d2;
            flex: 0 0 auto;
        }

        .tributaria-asesoria-option .rfdRadioUnchecked,
        .tributaria-asesoria-option .rfdRadioChecked {
            display: none !important;
        }

        .tributaria-asesoria-icon {
            display: flex;
            align-items: center;
            justify-content: center;
            width: 48px;
            height: 48px;
            margin-right: 15px;
            border-radius: 14px;
            flex: 0 0 auto;
        }

            .tributaria-asesoria-icon svg {
                width: 25px !important;
                height: 25px !important;
            }

        .tributaria-asesoria-icon-simple {
            background: #eaf7ed;
            color: #28a745;
        }

        .tributaria-asesoria-icon-intermedia {
            background: #e8f3ff;
            color: #1976d2;
        }

        .tributaria-asesoria-icon-avanzada {
            background: #fff3df;
            color: #ed8500;
        }

        .tributaria-asesoria-title {
            margin-bottom: 3px;
            color: #004b87;
            font-size: 14px;
            font-weight: 800;
        }

        .tributaria-asesoria-text {
            color: #455b73;
            font-size: 12px;
            line-height: 1.45;
        }

        .contabilidad-ventas-panel ~ .contabilidad-period-panel {
            margin: 16px 0 0 !important;
            padding: 20px !important;
            border: 1px solid #cbdff6 !important;
            border-top: 3px solid #4f8bd6 !important;
            border-radius: 14px !important;
            background: #f8fbff !important;
            box-shadow: 0 8px 22px rgba(23, 71, 127, .05);
        }

            .contabilidad-ventas-panel ~ .contabilidad-period-panel [id$='lblPeriodo'] {
                margin-bottom: 16px !important;
                color: #17477f !important;
                font-size: 14px !important;
                font-weight: 800 !important;
            }

            .contabilidad-ventas-panel ~ .contabilidad-period-panel select {
                min-height: 42px;
                border: 1px solid #b8cfe6 !important;
                border-radius: 8px !important;
                background: #fff !important;
                color: #17324d;
                font-weight: 600;
            }

                .contabilidad-ventas-panel ~ .contabilidad-period-panel select:focus {
                    border-color: #1976d2 !important;
                    box-shadow: 0 0 0 3px rgba(25, 118, 210, .13);
                    outline: 0;
                }

        .contabilidad-ventas-panel ~ .contabilidad-requirements-panel {
            margin-bottom: 0 !important;
            border: 0 !important;
            border-radius: 0 !important;
            background: transparent !important;
            overflow: visible;
        }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .req-title {
                display: none !important;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .req-content {
                padding: 0 !important;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .grid-requisitos,
            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .requirements-confirmation-wrap {
                display: none !important;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .requirements-confirmation-wrap {
                display: flex;
                align-items: center;
                justify-content: center;
                gap: 8px;
                margin-top: 14px;
                padding: 12px;
                border-radius: 9px;
                background: #eaf4ff;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .requirements-confirmation-text {
                margin-left: 0;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement {
                display: grid;
                grid-template-columns: auto auto minmax(0, 1fr);
                align-items: center;
                gap: 12px;
                margin-top: 16px;
                padding: 15px 17px;
                border: 1px solid #bfd7ff;
                border-left: 4px solid #2563eb;
                border-radius: 10px;
                background: #f5f8ff;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-options {
                margin: 0;
            }

                .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-options table {
                    border-collapse: collapse;
                }

                .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-options td {
                    padding: 0 10px 0 0;
                }

                .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-options input[type="radio"] {
                    position: static !important;
                    display: inline-block !important;
                    visibility: visible !important;
                    opacity: 1 !important;
                    width: 16px !important;
                    height: 16px !important;
                    margin: 0 5px 0 0 !important;
                    overflow: visible !important;
                    clip: auto !important;
                    clip-path: none !important;
                    appearance: radio !important;
                    -webkit-appearance: radio !important;
                    accent-color: #1976d2;
                    vertical-align: middle;
                }

                .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-options .rfdRadioUnchecked,
                .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-options .rfdRadioChecked {
                    display: none !important;
                }

                .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-options label {
                    font-weight: 700;
                    vertical-align: middle;
                }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-download {
                justify-self: start;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-status {
                grid-column: 1 / -1;
            }

        .contabilidad-requirements-empty {
            display: flex;
            align-items: center;
            justify-content: center;
            gap: 9px;
            min-height: 66px;
            color: #5c7188;
            font-size: 12px;
            font-weight: 600;
        }

            .contabilidad-requirements-empty svg {
                width: 19px;
                height: 19px;
                color: #4f8bd6;
            }

        .requirements-panel.legal-contract-requirements {
            margin-bottom: 0 !important;
            border: 0 !important;
            border-radius: 0 !important;
            background: transparent !important;
            overflow: visible;
        }

            .requirements-panel.legal-contract-requirements .req-title,
            .requirements-panel.legal-contract-requirements .grid-requisitos,
            .requirements-panel.legal-contract-requirements .requirements-confirmation-wrap {
                display: none !important;
            }

            .requirements-panel.legal-contract-requirements .req-content {
                padding: 0 !important;
            }

            .requirements-panel.legal-contract-requirements .contract-requirement {
                display: grid;
                grid-template-columns: auto auto minmax(0, 1fr);
                align-items: center;
                gap: 13px;
                margin-top: 16px;
                padding: 16px 18px;
                border: 1px solid #bfd7ff;
                border-left: 4px solid #2563eb;
                border-radius: 11px;
                background: #f5f8ff;
                box-shadow: 0 5px 14px rgba(37, 99, 235, .07);
            }

            .requirements-panel.legal-contract-requirements .contract-requirement-title {
                color: #123b73;
                font-weight: 800;
            }

            .requirements-panel.legal-contract-requirements .contract-requirement-options {
                margin: 0;
            }

                .requirements-panel.legal-contract-requirements .contract-requirement-options table {
                    border-collapse: collapse;
                }

                .requirements-panel.legal-contract-requirements .contract-requirement-options td {
                    padding: 0 10px 0 0;
                }

                .requirements-panel.legal-contract-requirements .contract-requirement-options input[type="radio"] {
                    position: static !important;
                    display: inline-block !important;
                    visibility: visible !important;
                    opacity: 1 !important;
                    width: 16px !important;
                    height: 16px !important;
                    margin: 0 5px 0 0 !important;
                    overflow: visible !important;
                    clip: auto !important;
                    clip-path: none !important;
                    appearance: radio !important;
                    -webkit-appearance: radio !important;
                    accent-color: #1976d2;
                    vertical-align: middle;
                }

                .requirements-panel.legal-contract-requirements .contract-requirement-options .rfdRadioUnchecked,
                .requirements-panel.legal-contract-requirements .contract-requirement-options .rfdRadioChecked {
                    display: none !important;
                }

                .requirements-panel.legal-contract-requirements .contract-requirement-options label {
                    font-weight: 700;
                    vertical-align: middle;
                }

            .requirements-panel.legal-contract-requirements .contract-requirement-download {
                justify-self: start;
                padding: 8px 11px;
                border: 1px solid #a9c9ef;
                border-radius: 7px;
                background: #fff;
                color: #0d55b7;
                font-size: 12px;
                font-weight: 700;
                text-decoration: none;
            }

                .requirements-panel.legal-contract-requirements .contract-requirement-download:hover {
                    background: #eaf3ff;
                }

            .requirements-panel.legal-contract-requirements .contract-requirement-status {
                grid-column: 1 / -1;
            }

        @media (max-width: 640px) {
            .contabilidad-ventas-panel {
                padding: 15px;
            }

            .tributaria-asesoria-panel {
                padding: 15px;
            }

            .tributaria-asesoria-header {
                align-items: flex-start;
                flex-direction: column;
                gap: 6px;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement {
                grid-template-columns: 1fr;
                gap: 9px;
            }

            .contabilidad-ventas-panel ~ .contabilidad-requirements-panel .contract-requirement-status {
                grid-column: auto;
            }

            .requirements-panel.legal-contract-requirements .contract-requirement {
                grid-template-columns: 1fr;
                gap: 9px;
            }

            .requirements-panel.legal-contract-requirements .contract-requirement-status {
                grid-column: auto;
            }
        }
        .app-content .main-card-service.sales-service-card .sales-service-config > .contabilidad-ventas-panel.contabilidad-ventas-panel--devoluciones {
            grid-column: 1 / -1 !important;
        }

        .app-content .main-card-service.sales-service-card .sales-service-config--anexo-gastos > [id$='pnlCotizacionParametros'] {
            grid-column: 1 / span 6 !important;
            grid-row: 1 !important;
        }

        .app-content .main-card-service.sales-service-card .sales-service-config--anexo-gastos > .contabilidad-ventas-panel {
            grid-column: 7 / span 6 !important;
            grid-row: 1 / span 2 !important;
        }

        .app-content .main-card-service.sales-service-card .sales-service-config--anexo-gastos > [id$='pnlPeriodosContenedor'] {
            grid-column: 1 / span 6 !important;
            grid-row: 2 !important;
            margin-top: 0 !important;
        }

        @media (max-width: 900px) {
            .app-content .main-card-service.sales-service-card .sales-service-config--anexo-gastos > [id$='pnlCotizacionParametros'],
            .app-content .main-card-service.sales-service-card .sales-service-config--anexo-gastos > .contabilidad-ventas-panel,
            .app-content .main-card-service.sales-service-card .sales-service-config--anexo-gastos > [id$='pnlPeriodosContenedor'] {
                grid-column: 1 / -1 !important;
                grid-row: auto !important;
            }
        }
    </style>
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
            .crm-devolucion-docs__form { grid-template-columns:1fr; }
            .crm-devolucion-docs__item { flex-direction:column; align-items:stretch; }
            .crm-devolucion-docs__item-type { flex:1 1 auto; }
            .crm-devolucion-docs__item-type .crm-devolucion-docs__select { width:100%; max-width:none; }
            .crm-devolucion-docs__actions { justify-content:stretch; }
            .crm-devolucion-docs__upload { width:100%; }
        }
    </style>
    <script type="text/javascript">
        function obtenerIdVentaActual() {
            var lbl = document.getElementById('<%= lblIdVenta.ClientID %>');
            if (!lbl) return 0;
            var txt = (lbl.innerText || lbl.textContent || '').trim();
            var id = parseInt(txt, 10);
            return isNaN(id) ? 0 : id;
        }

        function formatBytes(bytes) {
            if (!bytes || bytes === 0) return '0 B';
            var k = 1024, dm = 1;
            var sizes = ['B', 'KB', 'MB', 'GB'];
            var i = Math.floor(Math.log(bytes) / Math.log(k));
            return parseFloat((bytes / Math.pow(k, i)).toFixed(dm)) + ' ' + sizes[i];
        }

        function formatearFechaActual() {
            var now = new Date();
            var pad = function (n) { return (n < 10 ? '0' : '') + n; };
            return pad(now.getDate()) + '/' + pad(now.getMonth() + 1) + '/' + now.getFullYear() + ' ' + pad(now.getHours()) + ':' + pad(now.getMinutes());
        }

        function escapeHtml(text) {
            if (!text) return '';
            return text
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;")
                .replace(/'/g, "&#039;");
        }

        function actualizarVisibilidadTablaPendientes() {
            var tbody = document.getElementById('tbodyDocumentosDevolucionPendientes');
            var tbl = document.getElementById('tblDocumentosDevolucionPendientes');
            var gv = document.getElementById('<%= gvDocumentosDevolucion.ClientID %>');
            var count = tbody ? tbody.children.length : 0;

            if (tbl) {
                tbl.style.display = count > 0 ? 'table' : 'none';
            }

            if (gv) {
                var emptyCells = gv.querySelectorAll('td');
                for (var i = 0; i < emptyCells.length; i++) {
                    var cellText = (emptyCells[i].innerText || emptyCells[i].textContent || '');
                    if (cellText.indexOf('No se han cargado documentos') >= 0) {
                        var emptyTr = emptyCells[i].closest('tr');
                        if (emptyTr) {
                            emptyTr.style.display = count > 0 ? 'none' : '';
                        }
                    }
                }
            }
        }

        function agregarFilaTablaPendiente(idx, tipoTexto, nombreArchivo, tamanoBytes) {
            var tbody = document.getElementById('tbodyDocumentosDevolucionPendientes');
            if (!tbody) return;

            var tr = document.createElement('tr');
            tr.id = 'docDevTablaRow_' + idx;
            tr.className = 'crm-grid-row';
            tr.setAttribute('data-idx', idx);

            var tdTipo = document.createElement('td');
            tdTipo.textContent = tipoTexto;

            var tdDoc = document.createElement('td');
            tdDoc.innerHTML = '<i class="fa fa-file-pdf-o" style="color:#dc2626; margin-right:6px;" aria-hidden="true"></i>' +
                '<span style="font-weight:600; color:#1e293b;">' + escapeHtml(nombreArchivo) + '</span> ' +
                '<span style="color:#64748b; font-size:11px;">(' + formatBytes(tamanoBytes) + ')</span>';

            var tdEstado = document.createElement('td');
            tdEstado.innerHTML = '<span class="crm-devolucion-docs__pending-state" style="background:#e0f2fe; color:#0369a1; border:1px solid #bae6fd; border-radius:999px; padding:3px 9px; font-size:10px; font-weight:700;"><i class="fa fa-clock-o" aria-hidden="true"></i> Listo para guardar con la venta</span>';

            var tdFecha = document.createElement('td');
            tdFecha.textContent = formatearFechaActual();

            var tdAccion = document.createElement('td');
            var btnQuitar = document.createElement('button');
            btnQuitar.type = 'button';
            btnQuitar.className = 'crm-devolucion-docs__remove';
            btnQuitar.textContent = 'Quitar';
            btnQuitar.onclick = function () {
                quitarDocumentoDevolucionPendiente(idx);
            };
            tdAccion.appendChild(btnQuitar);

            tr.appendChild(tdTipo);
            tr.appendChild(tdDoc);
            tr.appendChild(tdEstado);
            tr.appendChild(tdFecha);
            tr.appendChild(tdAccion);
            tbody.appendChild(tr);

            actualizarVisibilidadTablaPendientes();
            if (window.actualizarIndicadoresDocumentosDevolucion) {
                window.actualizarIndicadoresDocumentosDevolucion();
            }

            var lblMsg = document.getElementById('<%= lblMensajeDocDevolucion.ClientID %>');
            if (lblMsg) {
                lblMsg.innerHTML = '<div style="background:#f0fdf4; border:1px solid #86efac; color:#166534; padding:8px 12px; border-radius:6px; font-weight:600; margin-top:6px;"><i class="fa fa-check-circle" style="color:#16a34a; margin-right:6px;"></i> Documento agregado a la lista inferior. Se guardar\u00e1 en el expediente al registrar la venta.</div>';
            }
        }

        function quitarDocumentoDevolucionPendiente(idx) {
            var tr = document.getElementById('docDevTablaRow_' + idx);
            if (tr && tr.parentNode) tr.parentNode.removeChild(tr);

            var item = document.getElementById('docDevPendingItem_' + idx);
            if (item && item.parentNode) item.parentNode.removeChild(item);

            actualizarVisibilidadTablaPendientes();
            if (window.actualizarIndicadoresDocumentosDevolucion) {
                window.actualizarIndicadoresDocumentosDevolucion();
            }

            var tbody = document.getElementById('tbodyDocumentosDevolucionPendientes');
            var count = tbody ? tbody.children.length : 0;
            var lblMsg = document.getElementById('<%= lblMensajeDocDevolucion.ClientID %>');
            if (lblMsg && count === 0) {
                lblMsg.innerHTML = '';
            }
        }

        window.actualizarIndicadoresDocumentosDevolucion = function () {
            var badgeCedula = document.getElementById('spnEstadoDocCedula');
            var badgeF701 = document.getElementById('spnEstadoDocF701');
            if (!badgeCedula && !badgeF701) return;

            var tieneCedula = false;
            var tieneF701 = false;

            var inputsPendientes = document.querySelectorAll("#divDocumentosDevolucionPendientes input[name^='docDevTipo_']");
            for (var i = 0; i < inputsPendientes.length; i++) {
                var val = (inputsPendientes[i].value || '').toUpperCase();
                if (val === 'CEDULA_PAPELETA') tieneCedula = true;
                if (val === 'F701') tieneF701 = true;
            }

            var gv = document.querySelector("[id$='gvDocumentosDevolucion']");
            if (gv) {
                var filas = gv.querySelectorAll('tr');
                for (var j = 0; j < filas.length; j++) {
                    var primeraCelda = filas[j].querySelector('td');
                    if (!primeraCelda) continue;
                    var txt = (primeraCelda.textContent || primeraCelda.innerText || '').toUpperCase();
                    if (txt.indexOf('701') >= 0) tieneF701 = true;
                    if (txt.indexOf('CEDULA') >= 0 || txt.indexOf('CÉDULA') >= 0 || txt.indexOf('IDENTIDAD') >= 0 || txt.indexOf('PAPELETA') >= 0) tieneCedula = true;
                }
            }

            function aplicarEstadoBadge(el, ok) {
                if (!el) return;
                el.textContent = ok ? 'Adjuntado' : 'Pendiente';
                el.style.background = ok ? '#dcfce7' : '#fef3c7';
                el.style.color = ok ? '#166534' : '#92400e';
                el.style.border = ok ? '1px solid #86efac' : '1px solid #fcd34d';
            }

            aplicarEstadoBadge(badgeCedula, tieneCedula);
            aplicarEstadoBadge(badgeF701, tieneF701);
        };

        function agregarDocumentoDevolucion() {
            var ddl = document.getElementById('<%= ddlTipoDocumentoDevolucion.ClientID %>');
            var cont = document.getElementById('divDocumentosDevolucionPendientes');
            if (!ddl || !cont) return;

            var tipoVal = ddl.value;
            var tipoTexto = ddl.options && ddl.selectedIndex >= 0 ? ddl.options[ddl.selectedIndex].text : tipoVal;

            var idx = cont.getAttribute('data-next') || '0';
            var nextIdx = String(Number(idx) + 1);
            cont.setAttribute('data-next', nextIdx);

            var wrap = document.createElement('div');
            wrap.id = 'docDevPendingItem_' + idx;
            wrap.style.display = 'none';

            var fileInput = document.createElement('input');
            fileInput.type = 'file';
            fileInput.name = 'docDevArchivo_' + idx;
            fileInput.id = 'docDevArchivo_' + idx;
            fileInput.accept = '.pdf,application/pdf';

            var hiddenTipo = document.createElement('input');
            hiddenTipo.type = 'hidden';
            hiddenTipo.name = 'docDevTipo_' + idx;
            hiddenTipo.id = 'docDevTipo_' + idx;
            hiddenTipo.value = tipoVal;

            wrap.appendChild(fileInput);
            wrap.appendChild(hiddenTipo);
            cont.appendChild(wrap);

            fileInput.onchange = function () {
                if (!fileInput.files || fileInput.files.length === 0) {
                    if (wrap.parentNode) wrap.parentNode.removeChild(wrap);
                    return;
                }
                var archivo = fileInput.files[0];
                if (!archivo.name.toLowerCase().endsWith('.pdf')) {
                    alert('Solo se permiten archivos en formato PDF.');
                    if (wrap.parentNode) wrap.parentNode.removeChild(wrap);
                    return;
                }
                agregarFilaTablaPendiente(idx, tipoTexto, archivo.name, archivo.size);
            };

            fileInput.click();
        }

        function manejarGuardarDocumentosDevolucion() {
            var idVenta = obtenerIdVentaActual();
            var tbody = document.getElementById('tbodyDocumentosDevolucionPendientes');
            var count = tbody ? tbody.children.length : 0;
            var lblMsg = document.getElementById('<%= lblMensajeDocDevolucion.ClientID %>');

            if (idVenta > 0) {
                if (count === 0) {
                    if (lblMsg) {
                        lblMsg.innerHTML = '<span style="color:#b91c1c; font-weight:600;"><i class="fa fa-exclamation-triangle"></i> Primero agregue al menos un documento PDF.</span>';
                    } else {
                        alert('Primero agregue al menos un documento PDF.');
                    }
                    return false;
                }
                return true;
            }

            // Nueva venta (idVenta <= 0):
            if (count === 0) {
                if (lblMsg) {
                    lblMsg.innerHTML = '<span style="color:#b91c1c; font-weight:600;"><i class="fa fa-exclamation-triangle"></i> No hay documentos en la lista. Primero seleccione el tipo y haga clic en Â«+ Agregar documentoÂ».</span>';
                } else {
                    alert('No hay documentos en la lista. Primero seleccione el tipo y haga clic en Â«+ Agregar documentoÂ».');
                }
                return false;
            }

            if (lblMsg) {
                lblMsg.innerHTML = '<div style="background:#f0fdf4; border:1px solid #86efac; color:#166534; padding:8px 12px; border-radius:6px; font-weight:600; margin-top:6px;">' +
                    '<i class="fa fa-check-circle" style="color:#16a34a; margin-right:6px;"></i>' +
                    count + (count === 1 ? ' documento listo en la lista inferior.' : ' documentos listos en la lista inferior.') +
                    ' Se guardar\u00e1n autom\u00e1ticamente en el expediente al registrar la venta.' +
                    '</div>';
            }
            return false;
        }

        (function () {
            var pendingHolder = null;
            var pendingTableRowsHolder = null;
            var pendingMsgHolder = null;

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
                if (!pendingTableRowsHolder) {
                    pendingTableRowsHolder = document.getElementById('divDocDevPendingTablePreserve');
                    if (!pendingTableRowsHolder) {
                        pendingTableRowsHolder = document.createElement('div');
                        pendingTableRowsHolder.id = 'divDocDevPendingTablePreserve';
                        pendingTableRowsHolder.style.display = 'none';
                        document.body.appendChild(pendingTableRowsHolder);
                    }
                }
                if (!pendingMsgHolder) {
                    pendingMsgHolder = document.getElementById('divDocDevPendingMsgPreserve');
                    if (!pendingMsgHolder) {
                        pendingMsgHolder = document.createElement('div');
                        pendingMsgHolder.id = 'divDocDevPendingMsgPreserve';
                        pendingMsgHolder.style.display = 'none';
                        document.body.appendChild(pendingMsgHolder);
                    }
                }
                return pendingHolder;
            }

            window.preservarDocumentosDevolucionPendientes = function () {
                obtenerContenedorCache();
                if (!esServicioRentaActivo()) {
                    if (pendingHolder) pendingHolder.innerHTML = '';
                    if (pendingTableRowsHolder) pendingTableRowsHolder.innerHTML = '';
                    if (pendingMsgHolder) pendingMsgHolder.innerHTML = '';
                    return;
                }
                var cont = document.getElementById('divDocumentosDevolucionPendientes');
                if (cont && cont.children.length > 0) {
                    pendingHolder.innerHTML = '';
                    var nextIdx = cont.getAttribute('data-next');
                    if (nextIdx) {
                        pendingHolder.setAttribute('data-next', nextIdx);
                    }
                    while (cont.firstChild) {
                        pendingHolder.appendChild(cont.firstChild);
                    }
                }

                var tbody = document.getElementById('tbodyDocumentosDevolucionPendientes');
                if (tbody && tbody.children.length > 0) {
                    pendingTableRowsHolder.innerHTML = '';
                    while (tbody.firstChild) {
                        pendingTableRowsHolder.appendChild(tbody.firstChild);
                    }
                }

                var lblMsg = document.getElementById('<%= lblMensajeDocDevolucion.ClientID %>');
                if (lblMsg && lblMsg.innerHTML) {
                    pendingMsgHolder.innerHTML = lblMsg.innerHTML;
                }
            };

            window.restaurarDocumentosDevolucionPendientes = function () {
                if (!pendingHolder && !document.getElementById('divDocDevPendingPreserve')) return;
                obtenerContenedorCache();
                if (!esServicioRentaActivo()) {
                    if (pendingHolder) pendingHolder.innerHTML = '';
                    if (pendingTableRowsHolder) pendingTableRowsHolder.innerHTML = '';
                    if (pendingMsgHolder) pendingMsgHolder.innerHTML = '';
                    return;
                }
                var cont = document.getElementById('divDocumentosDevolucionPendientes');
                if (cont && pendingHolder && pendingHolder.children.length > 0) {
                    var nextIdx = pendingHolder.getAttribute('data-next');
                    if (nextIdx) {
                        cont.setAttribute('data-next', nextIdx);
                    }
                    while (pendingHolder.firstChild) {
                        cont.appendChild(pendingHolder.firstChild);
                    }
                }

                var tbody = document.getElementById('tbodyDocumentosDevolucionPendientes');
                if (tbody && pendingTableRowsHolder && pendingTableRowsHolder.children.length > 0) {
                    while (pendingTableRowsHolder.firstChild) {
                        tbody.appendChild(pendingTableRowsHolder.firstChild);
                    }
                }

                var lblMsg = document.getElementById('<%= lblMensajeDocDevolucion.ClientID %>');
                if (lblMsg && pendingMsgHolder && pendingMsgHolder.innerHTML) {
                    lblMsg.innerHTML = pendingMsgHolder.innerHTML;
                }

                actualizarVisibilidadTablaPendientes();
                if (window.actualizarIndicadoresDocumentosDevolucion) {
                    window.actualizarIndicadoresDocumentosDevolucion();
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
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/gtventas-redesign.css?v=20261217-redesign-v12") %>" />
    <asp:UpdatePanel ID="UpdatePanel1" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
        <ContentTemplate>
            <div class='commercial-workflow crm-reference-layout commercial-workflow--sales commercial-workflow--no-sidebar gtv-redesign<%= EsSolicitudRenovacion ? " commercial-workflow--renovacion" : "" %>' style="margin: 0 auto; background-color: white">
                <div class="header-minimalist crm-page-header">
                    <div class="header-content">
                        <span class="header-subtitle crm-page-kicker">Gesti&oacute;n de Operaciones</span>
                        <h2 class="main-title">
                            <asp:Label ID="lblTituloVenta" runat="server" Text="Registro de Ventas"></asp:Label></h2>
                        <p class="crm-page-description">Complete los datos de la venta.</p>
                        <asp:Label ID="lblPago" runat="server" Visible="false" CssClass="status-badge"></asp:Label>
                        <asp:Label ID="lblModoVenta" runat="server" CssClass="status-badge"></asp:Label>
                    </div>
                </div>
                <div class="main-container-modern">
                    <div class="crm-stage-flow crm-stepper" role="list" aria-label="Etapas del registro de venta">
                        <div class="crm-stage-item" role="listitem">
                            <strong>1 Cliente</strong>
                            <span>Seleccionado</span>
                        </div>
                        <div class="crm-stage-item" role="listitem">
                            <strong>2 Servicio</strong>
                            <span>Detalle</span>
                        </div>
                        <div class="crm-stage-item" role="listitem">
                            <strong>3 Valores</strong>
                            <span>IVA y saldo</span>
                        </div>
                        <div class="crm-stage-item" role="listitem">
                            <strong>4 Cobranza</strong>
                            <span>Seguimiento</span>
                        </div>
                    </div>

                    <section class="crm-section crm-section--client" aria-labelledby="crmVentaClienteTitulo">
                        <div id="salesClientHeader" class="section-header-modern crm-section-header sales-section-heading">
                            <div>
                                <h3 id="crmVentaClienteTitulo">CLIENTE Y REFERENCIA</h3>
                                <p>Datos del cliente y de la operaci&oacute;n.</p>
                            </div>
                        </div>
                        <div class="crm-section-body">
                            <div class="gtv-hidden-legacy" style="display: none !important;" aria-hidden="true">
                                <div class="col-20">
                                    <asp:LinkButton ID="LinkButton2" runat="server" OnClick="LinkButton2_Click" CssClass="btn-modern-action" aria-haspopup="dialog">Seleccionar Orden</asp:LinkButton>
                                </div>
                            </div>

                            <div class="row-grid sales-client-row crm-form-grid">
                                <div class="form-group col-main">
                                    <label class="label-modern">Buscar cliente</label>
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
                                        <label class="label-modern" for="<%= txtCotizacion.ClientID %>">N.&ordm; de cotizaci&oacute;n <% if (EsModoCotizacion()) { %>*<% } %></label>
                                        <asp:TextBox ID="txtCotizacion" runat="server" CssClass="controlPersonalizado input-modern" MaxLength="50"></asp:TextBox>
                                    </div>
                                    <% if (!EsModoCotizacion()) { %>
                                    <div class="form-item">
                                        <label class="label-modern" for="<%= lblNumProceso.ClientID %>">N.&ordm; de proceso *</label>
                                        <asp:TextBox ID="lblNumProceso" runat="server" CssClass="controlPersonalizado input-modern" aria-required="true"></asp:TextBox>
                                    </div>
                                    <% } %>
                                </div>
                            </div>

                        </div>
                    </section>


                    <%--<div class="section-divider">
                    <span>Servicios con periodicidad</span>
                </div>--%>

                    <% if (!EsModoCotizacion()) { %>
                    <section class="crm-section crm-section--assignment" aria-labelledby="crmVentaAsignacionTitulo" style='<%= EsSolicitudRenovacion || Request.QueryString["popup"] == "1" || (Request.QueryString["modo"] ?? "").ToUpperInvariant().Contains("DEVOLUCION") || string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) ? "display:none;" : "" %>'>
                        <div id="salesAssignmentHeader" class="section-header-modern crm-section-header sales-section-heading">
                            <div>
                                <h3 id="crmVentaAsignacionTitulo">ASIGNACI&Oacute;N COMERCIAL (INFORMATIVO)</h3>
                                <p>REVISE LA PERIODICIDAD, LA FECHA DE VENTA Y LOS RESPONSABLES DE LA CUENTA.</p>
                            </div>
                        </div>
                        <div class="crm-section-body">
                            <div class="row-grid service-period-row crm-form-grid">
                                <div class="col-main">
                                    <label class="label-modern">Servicios con periodicidad:</label>
                                    <div class="grid-container-modern">
                                        <asp:DropDownList ID="ddlServiciosPeriodicos" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnSelectedIndexChanged="ddlServiciosPeriodicos_SelectedIndexChanged">
                                        </asp:DropDownList>
                                    </div>
                                </div>

                                <div class="col-side"  style="display: none">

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
                                        <span class="text-help">*Sujeto a autorizaci&oacute;n</span>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </section>
                    <% } %>

                    <div class="main-card-service sales-service-card sales-service-card--regular crm-section" aria-labelledby="crmVentaServicioTitulo">
                        <div id="salesServiceHeader" class="section-header-modern crm-section-header sales-section-heading">
                            <div>
                                <h3 id="crmVentaServicioTitulo">SERVICIO, CONFIGURACI&Oacute;N Y VALORES</h3>
                                <p>Configure el servicio y sus valores.</p>
                            </div>
                        </div>

                        <div class="sales-service-layout crm-section-body">
                            <div class="sales-service-config">

                                <div class="service-selection-grid">
                                    <div class="form-item">
                                        <label class="label-modern">L&iacute;nea de servicio</label>
                                        <div class="flex-row">
                                            <asp:DropDownList ID="ddlServicioLinea" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlServicio_SelectedIndexChanged" CssClass="input-modern-full">
                                            </asp:DropDownList>
                                            <asp:Label ID="lblAprobado" runat="server" Visible="False"></asp:Label>
                                            <asp:DropDownList ID="ddlPeriodicidad" runat="server" AutoPostBack="True" Visible="False" CssClass="input-modern-full">
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <div class="form-item">
                                        <label class="label-modern">Servicio a realizar</label>
                                        <asp:DropDownList ID="ddlServicios" runat="server" OnSelectedIndexChanged="cbxServicios_SelectedIndexChanged" AutoPostBack="True" CssClass="input-modern-full">
                                        </asp:DropDownList>
                                        <asp:Label ID="lblMensaje" runat="server" ForeColor="Red" CssClass="msg-alert"></asp:Label>
                                    </div>

                                    <div class="form-item gtv-hidden-legacy" id="pnlFechaDeclaracionSRI" runat="server" style="display: none !important;">
                                        <label class="label-modern">Fecha Declaracion SRI:</label>
                                        <asp:TextBox ID="txtFechaDeclaracionSRI" runat="server" CssClass="input-modern-full" ReadOnly="true"></asp:TextBox>
                                    </div>

                                    <div class="form-item gtv-hidden-legacy" id="pnlFechaDeclaracionMunicipio" runat="server" style="display: none !important;">
                                        <label class="label-modern">Fecha Declaracion Municipio:</label>
                                        <asp:TextBox ID="txtFechaDeclaracionMunicipio" runat="server" CssClass="input-modern-full" ReadOnly="true"></asp:TextBox>
                                    </div>

                                    <asp:Panel ID="pnlLegalArea" runat="server" Visible="False" CssClass="form-item legal-area-field">
                                        <label class="label-modern">&Aacute;rea del servicio <span class="legal-required">*</span></label>
                                        <asp:DropDownList ID="ddlLegalArea" runat="server" CssClass="input-modern-full">
                                            <asp:ListItem Value="" Text="Seleccione un &aacute;rea"></asp:ListItem>
                                            <asp:ListItem Value="TRIBUTARIO" Text="Tributario"></asp:ListItem>
                                            <asp:ListItem Value="LABORAL" Text="Laboral"></asp:ListItem>
                                            <asp:ListItem Value="CIVIL" Text="Civil"></asp:ListItem>
                                            <asp:ListItem Value="SOCIETARIO" Text="Societario"></asp:ListItem>
                                            <asp:ListItem Value="ADMINISTRATIVO" Text="Administrativo"></asp:ListItem>
                                            <asp:ListItem Value="MUNICIPAL" Text="Municipal"></asp:ListItem>
                                            <asp:ListItem Value="CONTRATACION_PUBLICA" Text="Contrataci&oacute;n P&uacute;blica"></asp:ListItem>
                                            <asp:ListItem Value="PROPIEDAD_INTELECTUAL" Text="Propiedad Intelectual"></asp:ListItem>
                                            <asp:ListItem Value="CONSTITUCIONAL" Text="Constitucional"></asp:ListItem>
                                            <asp:ListItem Value="FAMILIA" Text="Familia"></asp:ListItem>
                                            <asp:ListItem Value="PENAL_TRIBUTARIO" Text="Penal Tributario"></asp:ListItem>
                                            <asp:ListItem Value="OTRO" Text="Otro"></asp:ListItem>
                                        </asp:DropDownList>
                                    </asp:Panel>
                                </div>

                                <asp:Panel ID="pnlServicioSinVista" runat="server" Visible="False"
                                    CssClass="service-view-pending" role="status" aria-live="polite">
                                    <span class="service-view-pending__icon" aria-hidden="true">
                                        <i class="fa fa-info-circle"></i>
                                    </span>
                                    <span class="service-view-pending__content">
                                        <asp:Label ID="lblServicioSinVistaTitulo" runat="server"
                                            CssClass="service-view-pending__title"></asp:Label>
                                        <asp:Label ID="lblServicioSinVistaDescripcion" runat="server"
                                            CssClass="service-view-pending__description"></asp:Label>
                                    </span>
                                </asp:Panel>

                                <asp:Panel ID="pnlLegal" runat="server" Visible="False" CssClass="legal-service-panel">
                                    <div class="legal-service-header">
                                        <div>
                                            <h4>Configuraci&oacute;n del servicio legal</h4>
                                            <asp:Label ID="lblLegalDescripcionServicio" runat="server" CssClass="legal-service-description"
                                                Text="Seleccione un servicio legal para consultar su alcance."></asp:Label>
                                        </div>
                                        <asp:Label ID="lblLegalRecargo" runat="server" CssClass="legal-priority-summary"
                                            Text="Recargo por prioridad: 0% ($0.00)"></asp:Label>
                                    </div>

                                    <div class="legal-fields-grid">
                                        <div class="form-item">
                                            <label class="label-modern">Prioridad <span class="legal-required">*</span></label>
                                            <asp:DropDownList ID="ddlLegalPrioridad" runat="server" CssClass="input-modern-full"
                                                AutoPostBack="True" OnSelectedIndexChanged="ddlLegalPrioridad_SelectedIndexChanged">
                                                <asp:ListItem Value="" Text="Seleccione una prioridad"></asp:ListItem>
                                                <asp:ListItem Value="NORMAL" Text="Normal - sin recargo"></asp:ListItem>
                                                <asp:ListItem Value="ALTA" Text="Alta - recargo del 25%"></asp:ListItem>
                                                <asp:ListItem Value="URGENTE" Text="Urgente - recargo del 50%"></asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="form-item">
                                            <label class="label-modern">Responsable Legal <span class="legal-required">*</span></label>
                                            <asp:DropDownList ID="ddlLegalResponsable" runat="server" CssClass="input-modern-full"
                                                AutoPostBack="True" OnSelectedIndexChanged="ddlLegalResponsable_SelectedIndexChanged">
                                                <asp:ListItem Value="" Text="Seleccione un responsable"></asp:ListItem>
                                                <asp:ListItem Value="JEANNETH_JARA" Text="Jeanneth Jara"></asp:ListItem>
                                                <asp:ListItem Value="DIANA_TIMBILA" Text="Barbara David"></asp:ListItem>
                                                <asp:ListItem Value="OTRO" Text="Otro abogado"></asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="form-item">
                                            <label class="label-modern">Fecha del servicio <span class="legal-required">*</span></label>
                                            <telerik:RadDatePicker ID="dtpLegalFecha" runat="server" Width="100%" Culture="es-EC"
                                                DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                                            </telerik:RadDatePicker>
                                        </div>

                                        <div class="form-item">
                                            <label class="label-modern">Costo <span class="legal-required">*</span></label>
                                            <asp:DropDownList ID="ddlLegalTipoCosto" runat="server" CssClass="input-modern-full">
                                                <asp:ListItem Value="" Text="Seleccione un tipo de costo"></asp:ListItem>
                                                <asp:ListItem Value="HONORARIOS_PROFESIONALES" Text="Honorarios profesionales"></asp:ListItem>
                                                <asp:ListItem Value="GASTOS_PROCESALES" Text="Gastos procesales"></asp:ListItem>
                                                <asp:ListItem Value="OTROS_GASTOS" Text="Otros Gastos"></asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <asp:Panel ID="pnlLegalOtroAbogado" runat="server" Visible="False" CssClass="form-item legal-other-attorney">
                                            <label class="label-modern">Nombre del abogado <span class="legal-required">*</span></label>
                                            <asp:TextBox ID="txtLegalOtroAbogado" runat="server" CssClass="input-modern-full" MaxLength="160"
                                                placeholder="Nombre completo del responsable"></asp:TextBox>
                                        </asp:Panel>
                                    </div>
                                </asp:Panel>

                                <crm:ServicioDesglosePanel ID="ucServicioDesglose" runat="server" />

                                <div class="form-item" id="divDevolucionFechaInicio" runat="server" visible="false">
                                    <label class="label-modern" style="color: #004b87; font-weight: bold;">Fecha de Inicio <span style="color: red;">*</span></label>
                                    <telerik:RadDatePicker ID="txtDevolucionFechaInicio" runat="server" Width="100%" Culture="es-EC" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                </div>

                                <div class="form-item" id="divDevolucionFechaFin" runat="server" visible="false">
                                    <label class="label-modern" style="color: #004b87; font-weight: bold;">Fecha de Fin <span style="color: red;">*</span></label>
                                    <telerik:RadDatePicker ID="txtDevolucionFechaFin" runat="server" Width="100%" Culture="es-EC" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                </div>

                                <asp:Panel ID="pnlSolicitudTasaDevolucion" runat="server" Visible="False" CssClass="form-item" Style="display: none !important; grid-column: 1 / -1;">
                                    <asp:CheckBox ID="chkSolicitarTasa9" runat="server" Text="Solicitar autorizaci&oacute;n para aplicar la tasa del 9%" AutoPostBack="True" OnCheckedChanged="chkSolicitarTasa9_CheckedChanged" />
                                    <div style="display: flex; gap: 10px; align-items: end; margin-top: 10px; flex-wrap: wrap;">
                                        <div style="min-width: 240px; flex: 1;">
                                            <label class="label-modern">Colaborador que autoriza</label>
                                            <asp:DropDownList ID="ddlColaboradorTasa9" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <asp:Button ID="btnSolicitarTasa9" runat="server" Text="Enviar solicitud" OnClick="btnSolicitarTasa9_Click" CssClass="btn-modern btn-wait" />
                                    </div>
                                    <asp:Label ID="lblSolicitudTasa9" runat="server" CssClass="text-help" Style="display: block; margin-top: 8px;"></asp:Label>
                                </asp:Panel>

                                <asp:Panel ID="pnlCondicionesPago" runat="server" CssClass="form-item mt-3">
                                    <label class="label-modern">Condiciones de pago</label>
                                    <asp:DropDownList ID="ddlCondiciones" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlCondiciones_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                    <asp:Label ID="lblEstado" runat="server" CssClass="payment-condition-status"></asp:Label>
                                    <asp:Label ID="lblPagoCoord" runat="server" ForeColor="Red" Visible="False"></asp:Label>
                                    <asp:HiddenField ID="hdnRequiereAuthSinAnticipo" runat="server" Value="0" />
                                    <asp:HiddenField ID="hdnEstadoSinAnticipo" runat="server" Value="NONE" />
                                    <asp:HiddenField ID="hdnMotivoSinAnticipo" runat="server" Value="" />
                                    <asp:Button ID="btnSolicitarSinAnticipo" runat="server" OnClick="btnSolicitarSinAnticipo_Click" CausesValidation="False" UseSubmitBehavior="False" Style="display:none;" />
                                    <asp:Panel ID="pnlEstadoSinAnticipo" runat="server" Visible="False" Style="margin-top:8px;padding:10px 12px;border-radius:8px;font-size:12px;line-height:1.45;display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;">
                                        <asp:Label ID="lblEstadoSinAnticipo" runat="server" Style="font-weight:600;"></asp:Label>
                                        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                                            <asp:Button ID="btnRefrescarEstadoSinAnticipo" runat="server" Text="Actualizar estado" OnClick="btnRefrescarEstadoSinAnticipo_Click" CausesValidation="False" UseSubmitBehavior="False" Visible="False" CssClass="btn-modern" Style="padding:4px 10px;font-size:11px;" />
                                        </div>
                                    </asp:Panel>
                                </asp:Panel>
                                <asp:Panel ID="pnlDatosComprobante" runat="server" CssClass="sales-payment-details" Visible="False">
                                    <asp:Panel ID="pnlBancoPago" runat="server" CssClass="form-item">
                                        <asp:Label runat="server" AssociatedControlID="ddlBancoPago" CssClass="label-modern" Text="Banco (opcional)" />
                                        <asp:DropDownList ID="ddlBancoPago" runat="server" CssClass="input-modern-full" onchange="actualizarOtroBancoPago();">
                                            <asp:ListItem Value="">Seleccione un banco</asp:ListItem>
                                            <asp:ListItem>BanEcuador</asp:ListItem>
                                            <asp:ListItem>Banco Amazonas</asp:ListItem>
                                            <asp:ListItem>Banco Atlántida</asp:ListItem>
                                            <asp:ListItem>Banco Austro</asp:ListItem>
                                            <asp:ListItem>Banco Bolivariano</asp:ListItem>
                                            <asp:ListItem>Banco Capital</asp:ListItem>
                                            <asp:ListItem>Banco Coopnacional</asp:ListItem>
                                            <asp:ListItem>Banco de Desarrollo del Ecuador</asp:ListItem>
                                            <asp:ListItem>Banco de la Producción (Produbanco)</asp:ListItem>
                                            <asp:ListItem>Banco de Loja</asp:ListItem>
                                            <asp:ListItem>Banco de Machala</asp:ListItem>
                                            <asp:ListItem>Banco del Litoral</asp:ListItem>
                                            <asp:ListItem>Banco del Pacífico</asp:ListItem>
                                            <asp:ListItem>Banco Delbank</asp:ListItem>
                                            <asp:ListItem>Banco Desarrollo de los Pueblos (Codesarrollo)</asp:ListItem>
                                            <asp:ListItem>Banco Diners Club del Ecuador</asp:ListItem>
                                            <asp:ListItem>Banco General Rumiñahui</asp:ListItem>
                                            <asp:ListItem>Banco Guayaquil</asp:ListItem>
                                            <asp:ListItem>Banco Internacional</asp:ListItem>
                                            <asp:ListItem>Banco Manabí</asp:ListItem>
                                            <asp:ListItem>Banco Pichincha</asp:ListItem>
                                            <asp:ListItem>Banco ProCredit</asp:ListItem>
                                            <asp:ListItem>Banco Solidario</asp:ListItem>
                                            <asp:ListItem>Banco Sudamericano</asp:ListItem>
                                            <asp:ListItem>Banco VisionFund Ecuador</asp:ListItem>
                                            <asp:ListItem>BIESS</asp:ListItem>
                                            <asp:ListItem>Citibank N.A. Sucursal Ecuador</asp:ListItem>
                                            <asp:ListItem>Corporación Financiera Nacional</asp:ListItem>
                                            <asp:ListItem Value="OTRO">Agregar otro</asp:ListItem>
                                        </asp:DropDownList>
                                        <div id="otroBancoPago" style="display:none; margin-top:8px;">
                                            <asp:Label runat="server" AssociatedControlID="txtBancoPago" CssClass="label-modern" Text="Otro banco (opcional)" />
                                            <asp:TextBox ID="txtBancoPago" runat="server" CssClass="input-modern-full" MaxLength="80" placeholder="Escriba el nombre del banco" />
                                        </div>
                                    </asp:Panel>
                                    <asp:Panel ID="pnlNumeroComprobante" runat="server" CssClass="form-item">
                                        <asp:Label runat="server" AssociatedControlID="txtNumeroComprobante" CssClass="label-modern" Text="No. de Comprobante (opcional)" />
                                        <asp:TextBox ID="txtNumeroComprobante" runat="server" CssClass="input-modern-full" MaxLength="80" />
                                    </asp:Panel>
                                    <asp:Panel ID="pnlInstitucionTramite" runat="server" CssClass="form-item" Visible="False">
                                        <asp:Label runat="server" AssociatedControlID="ddlInstitucionTramite" CssClass="label-modern" Text="Institución *" />
                                        <asp:DropDownList ID="ddlInstitucionTramite" runat="server" CssClass="input-modern-full">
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
                                <asp:Panel ID="pnlAnticipoContratoDefinitivo" runat="server" Visible="False" style="grid-column:1 / -1;margin-top:10px;padding:14px 16px;background:#f0f9ff;border:1px solid #bae6fd;border-radius:10px;">
                                    <div style="font-size:11.5px;font-weight:800;color:#075985;text-transform:uppercase;letter-spacing:.04em;margin-bottom:10px;">Anticipo acordado para contrato y cobranza (CON ANTICIPO)</div>
                                    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(190px,1fr));gap:12px;align-items:stretch;">
                                        <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:10px 12px;display:flex;flex-direction:column;justify-content:space-between;">
                                            <label class="label-modern" for="<%= txtContratoPorcentajeAnticipo.ClientID %>" style="margin:0 0 6px 0;font-size:11px;font-weight:700;color:#075985;text-transform:uppercase;letter-spacing:.03em;display:block;">Porcentaje de anticipo (%) *</label>
                                            <asp:TextBox ID="txtContratoPorcentajeAnticipo" runat="server" CssClass="input-modern-full" placeholder="Ej. 20" inputmode="decimal"
                                                style="height:36px;margin:0;padding:6px 10px;font-size:13.5px;font-weight:700;box-sizing:border-box;width:100%;"
                                                oninput="filtrarNumeroDecimal(this);recalcularAnticipoContratoDef();" onchange="recalcularAnticipoContratoDef();" onkeypress="return permitirNumeroDecimal(event,this)" />
                                        </div>
                                        <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:10px 12px;display:flex;flex-direction:column;justify-content:space-between;">
                                            <div style="color:#64748b;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:.03em;margin-bottom:6px;">Total honorarios</div>
                                            <div style="height:36px;display:flex;align-items:center;padding:0 4px;"><strong id="spnContratoTotalRef" style="color:#0f172a;font-size:14.5px;font-weight:800;">USD 0,00</strong></div>
                                        </div>
                                        <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:10px 12px;display:flex;flex-direction:column;justify-content:space-between;">
                                            <div style="color:#64748b;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:.03em;margin-bottom:6px;">Anticipo calculado</div>
                                            <div style="height:36px;display:flex;align-items:center;padding:0 4px;"><strong id="spnContratoAnticipoCalc" style="color:#0369a1;font-size:14.5px;font-weight:800;">USD 0,00</strong></div>
                                        </div>
                                        <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:10px 12px;display:flex;flex-direction:column;justify-content:space-between;">
                                            <div style="color:#64748b;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:.03em;margin-bottom:6px;">Saldo restante</div>
                                            <div style="height:36px;display:flex;align-items:center;padding:0 4px;"><strong id="spnContratoSaldoCalc" style="color:#047857;font-size:14.5px;font-weight:800;">USD 0,00</strong></div>
                                        </div>
                                    </div>
                                    <script type="text/javascript">
                                        function recalcularAnticipoContratoDef() {
                                            var txtPct = document.getElementById('<%= txtContratoPorcentajeAnticipo.ClientID %>');
                                            var lblTot = document.getElementById('<%= lblTotal.ClientID %>');
                                            var spnTot = document.getElementById('spnContratoTotalRef');
                                            var spnAnt = document.getElementById('spnContratoAnticipoCalc');
                                            var spnSal = document.getElementById('spnContratoSaldoCalc');
                                            if (!txtPct || !spnTot || !spnAnt || !spnSal) return;
                                            var rawTot = lblTot ? (lblTot.textContent || lblTot.innerText || '0') : '0';
                                            rawTot = rawTot.replace(/[^0-9,.-]/g, '').replace(/\./g, '').replace(',', '.');
                                            var total = parseFloat(rawTot);
                                            if (isNaN(total)) {
                                                var rawTotAlt = lblTot ? (lblTot.textContent || lblTot.innerText || '0').replace(/[^0-9.,]/g, '').replace(',', '.') : '0';
                                                total = parseFloat(rawTotAlt) || 0;
                                            }
                                            var pct = parseFloat((txtPct.value || '').trim().replace(',', '.'));
                                            var fmt = function (n) { return 'USD ' + Number(n || 0).toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); };
                                            spnTot.textContent = fmt(total);
                                            if (isNaN(pct) || pct <= 0 || pct > 100 || total <= 0) {
                                                spnAnt.textContent = fmt(0);
                                                spnSal.textContent = fmt(total > 0 ? total : 0);
                                                return;
                                            }
                                            var ant = Math.round((total * pct / 100) * 100 + Number.EPSILON) / 100;
                                            if (ant > total) ant = total;
                                            var saldo = Math.round((total - ant) * 100 + Number.EPSILON) / 100;
                                            spnAnt.textContent = fmt(ant);
                                            spnSal.textContent = fmt(saldo);
                                        }
                                        if (typeof Sys !== 'undefined' && Sys.Application) {
                                            Sys.Application.add_load(recalcularAnticipoContratoDef);
                                        } else {
                                            setTimeout(recalcularAnticipoContratoDef, 150);
                                        }
                                    </script>
                                </asp:Panel>
                                <!-- NEGOCIACIÓN CON NÚMEROS (DEBAJO DE ANTICIPO ACORDADO) -->
                                <asp:Panel ID="pnlNegociacionConNumeros" runat="server" Visible="false" style="grid-column: 1 / -1; margin: 10px 0 4px 0; padding: 11px 16px; background: #f0f9ff; border: 1px solid #bae6fd; border-left: 4px solid #1d4ed8; border-radius: 10px; width: 100%; box-sizing: border-box;">
                                    <div style="display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:10px;">
                                        <div style="display:inline-flex;align-items:center;gap:10px;flex-wrap:wrap;">
                                            <input type="checkbox" id="chkNegociacionConNumeros" runat="server" class="native-check"
                                                style="width:18px;height:18px;accent-color:#1d4ed8;cursor:pointer;margin:0;flex-shrink:0;"
                                                onserverchange="chkNegociacionConNumeros_ServerChange"
                                                onclick="var uid=this.name; setTimeout(function(){ __doPostBack(uid,''); }, 0);" />
                                            <label for="<%= chkNegociacionConNumeros.ClientID %>" style="margin:0;cursor:pointer;display:inline-flex;align-items:baseline;gap:8px;flex-wrap:wrap;text-transform:none;">
                                                <span style="font-weight:700;font-size:13.5px;color:#075985;">Negociaci&oacute;n con N&uacute;meros</span>
                                                <span style="font-size:12px;color:#475569;font-weight:400;">· Autoriza descuento en liquidaci&oacute;n (Carta PDF)</span>
                                            </label>
                                        </div>
                                        <div id="pnlNegociacionAcciones" runat="server" style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
                                            <asp:HyperLink ID="lnkDescargarAutorizacionNegociacion" runat="server" Visible="false" Target="_blank"
                                                CssClass="btn-modern btn-primary"
                                                style="padding:6px 12px;font-size:12px;text-decoration:none;display:inline-flex;align-items:center;gap:5px;background:#0369a1;color:#fff;border-radius:6px;font-weight:600;">
                                                <i class="fa fa-file-pdf-o"></i> Descargar Autorizaci&oacute;n PDF
                                            </asp:HyperLink>
                                            <asp:Label ID="lblMensajeAutorizacionNegociacion" runat="server" style="font-size:12px;font-weight:600;"></asp:Label>
                                        </div>
                                    </div>

                                    <asp:Panel ID="pnlAutorizacionFirmada" runat="server" Visible="false" style="margin-top:10px;padding-top:10px;border-top:1px dashed #93c5fd;">
                                        <div style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:10px;">
                                            <div style="flex:1 1 260px;">
                                                <span style="display:block;font-size:12px;font-weight:700;color:#075985;">
                                                    <i class="fa fa-shield"></i> Carta de autorizaci&oacute;n firmada (PDF obligatorio)
                                                </span>
                                                <span style="display:block;font-size:11px;color:#475569;">
                                                    Suba el PDF firmado por el cliente. Se respalda autom&aacute;ticamente en Cliente 360 y en el expediente de devoluci&oacute;n.
                                                </span>
                                            </div>

                                            <asp:Panel ID="pnlCargaAutorizacionFirmada" runat="server" style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
                                                <asp:FileUpload ID="fuAutorizacionFirmada" runat="server" accept=".pdf,application/pdf"
                                                    style="font-size:12px;max-width:260px;padding:4px;border:1px solid #93c5fd;border-radius:6px;background:#fff;" />
                                                <asp:Button ID="btnSubirAutorizacionFirmada" runat="server" Text="Subir PDF firmado"
                                                    OnClick="btnSubirAutorizacionFirmada_Click" CausesValidation="False"
                                                    CssClass="btn-modern btn-primary"
                                                    style="padding:6px 14px;font-size:12px;font-weight:600;background:#0284c7;color:#fff;border:none;border-radius:6px;cursor:pointer;" />
                                            </asp:Panel>

                                            <asp:Panel ID="pnlAutorizacionFirmadaExistente" runat="server" Visible="false" style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;background:#ecfdf5;border:1px solid #6ee7b7;padding:6px 12px;border-radius:6px;">
                                                <span style="font-size:12px;font-weight:700;color:#047857;">
                                                    <i class="fa fa-check-circle"></i> Respaldado en Cliente 360:
                                                </span>
                                                <asp:Label ID="lblNombreAutorizacionFirmada" runat="server" style="font-size:12px;color:#065f46;font-weight:600;"></asp:Label>
                                                <asp:HyperLink ID="lnkDescargarAutorizacionFirmada" runat="server" Target="_blank"
                                                    style="font-size:12px;font-weight:700;color:#0369a1;text-decoration:underline;margin-left:4px;">
                                                    Ver PDF
                                                </asp:HyperLink>
                                            </asp:Panel>
                                        </div>
                                        <asp:Label ID="lblMensajeAutorizacionFirmada" runat="server" style="display:block;margin-top:6px;font-size:12px;"></asp:Label>
                                    </asp:Panel>
                                </asp:Panel>
                                <asp:Panel ID="pnlAnticipoPagoDevolucion" runat="server" CssClass="sales-payment-details" Visible="False" style="margin-top:10px; grid-column: 1 / -1;">
                                    <div style="grid-column: 1 / -1; font-size: 12px; font-weight: 700; text-transform: uppercase; color: #075985; letter-spacing: .04em;">
                                        Registro de anticipo (pago parcial)
                                    </div>
                                    <div class="form-item">
                                        <label class="label-modern">Fecha del anticipo *</label>
                                        <asp:TextBox ID="txtFechaAnticipoDev" runat="server" TextMode="Date" CssClass="input-modern-full" />
                                    </div>
                                    <div class="form-item">
                                        <label class="label-modern">Método de pago *</label>
                                        <asp:DropDownList ID="ddlMetodoAnticipoDev" runat="server" CssClass="input-modern-full">
                                            <asp:ListItem Value="">Seleccione</asp:ListItem>
                                            <asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem>
                                            <asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem>
                                            <asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem>
                                            <asp:ListItem Value="TARJETA">TARJETA</asp:ListItem>
                                            <asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem>
                                            <asp:ListItem Value="OTRO">OTRO</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>
                                    <div class="form-item">
                                        <label class="label-modern">No. de referencia / comprobante</label>
                                        <asp:TextBox ID="txtReferenciaAnticipoDev" runat="server" CssClass="input-modern-full" MaxLength="100" />
                                    </div>
                                    <div class="form-item">
                                        <label class="label-modern">Comprobante de pago (imagen: JPG, PNG, etc. · máx. 8 MB)</label>
                                        <asp:FileUpload ID="fuComprobanteAnticipoDev" runat="server" CssClass="input-modern-full" accept=".jpg,.jpeg,.jpe,.png,.gif,.bmp,.webp,.tif,.tiff,image/jpeg,image/png,image/gif,image/bmp,image/webp,image/tiff" />
                                    </div>
                                    <div class="form-item">
                                        <label class="label-modern">Observación del anticipo</label>
                                        <asp:TextBox ID="txtObservacionAnticipoDev" runat="server" CssClass="input-modern-full" MaxLength="500" />
                                    </div>
                                </asp:Panel>
                                <asp:PlaceHolder ID="phPeriodoReclamoIvaEmpresas" runat="server"></asp:PlaceHolder>
                                <asp:Panel ID="pnlCantidadServicio" runat="server" Visible="False">
                                    <asp:TextBox ID="txtCantidad" runat="server" Text="1"></asp:TextBox>
                                </asp:Panel>

                            </div>
                        </div>

                        <div class="sales-service-layout crm-section-body">
                            <div class="sales-service-config">
                                <asp:Panel ID="pnlCotizacionParametros" runat="server" Visible="False" CssClass="service-parameter-panel crm-section">
                                    <asp:Label ID="lblCotizacionParametrosTitulo" runat="server" Text="Par&aacute;metros de cotizaci&oacute;n" CssClass="label-modern-bold"></asp:Label>
                                    <div class="row-grid crm-form-grid">
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam1" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:DropDownList ID="ddlCotParam1" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cotizacionParametro_Changed" CssClass="input-modern-full"></asp:DropDownList>
                                            <asp:TextBox ID="txtCotParam1" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam2" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:DropDownList ID="ddlCotParam2" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cotizacionParametro_Changed" CssClass="input-modern-full"></asp:DropDownList>
                                            <asp:TextBox ID="txtCotParam2" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam3" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:DropDownList ID="ddlCotParam3" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cotizacionParametro_Changed" CssClass="input-modern-full"></asp:DropDownList>
                                            <asp:TextBox ID="txtCotParam3" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam4" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:DropDownList ID="ddlCotParam4" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cotizacionParametro_Changed" CssClass="input-modern-full"></asp:DropDownList>
                                            <asp:TextBox ID="txtCotParam4" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam5" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:TextBox ID="txtCotParam5" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam6" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:TextBox ID="txtCotParam6" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam7" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:TextBox ID="txtCotParam7" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam8" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:TextBox ID="txtCotParam8" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam9" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:TextBox ID="txtCotParam9" runat="server" AutoPostBack="True" OnTextChanged="cotizacionParametro_Changed" CssClass="input-modern-full" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        </div>
                                        <div class="form-item">
                                            <asp:Label ID="lblCotParam10" runat="server" CssClass="label-modern"></asp:Label>
                                            <asp:TextBox ID="txtCotParam10" runat="server" ReadOnly="True" CssClass="input-modern-full"></asp:TextBox>
                                        </div>
                                    </div>
                                </asp:Panel>

                                <div class="form-item mt-3" id="divProyeccionAnioFiscal" runat="server" visible="false">
                                    <style>
                                        .crm-renta-anios-panel {
                                            margin-top: 8px;
                                            padding: 12px 14px;
                                            border: 1px solid #cbd5e1;
                                            border-radius: 10px;
                                            background: #f8fafc;
                                        }
                                        .crm-renta-anios-grid {
                                            display: flex;
                                            flex-wrap: wrap;
                                            gap: 10px;
                                        }
                                        .crm-renta-anios-panel .crm-renta-anio-card {
                                            display: inline-flex;
                                            align-items: center;
                                            justify-content: center;
                                            gap: 8px;
                                            min-width: 92px;
                                            padding: 8px 14px;
                                            border: 1.5px solid #cbd5e1;
                                            border-radius: 10px;
                                            background: #ffffff;
                                            color: #334155;
                                            font-size: 13px;
                                            font-weight: 600;
                                            cursor: pointer;
                                            user-select: none;
                                            transition: background-color .18s ease, border-color .18s ease, box-shadow .18s ease, color .18s ease, transform .12s ease;
                                        }
                                        .crm-renta-anios-panel .crm-renta-anio-card:hover {
                                            border-color: #60a5fa;
                                            background: #f0f7ff;
                                            box-shadow: 0 2px 6px rgba(12, 74, 110, 0.10);
                                        }
                                        .crm-renta-anios-panel .crm-renta-anio-card:focus-within {
                                            outline: 2px solid #2563eb;
                                            outline-offset: 2px;
                                        }
                                        .crm-renta-anios-panel .crm-renta-anio-card.is-selected {
                                            background: #e0f2fe;
                                            border-color: #0284c7;
                                            color: #0c4a6e;
                                            font-weight: 700;
                                            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.16);
                                        }
                                        .crm-renta-anios-panel .crm-renta-anio-card.is-disabled {
                                            opacity: 0.72;
                                            cursor: not-allowed;
                                        }
                                        .crm-renta-anios-panel .crm-renta-anio-card input[type="checkbox"] {
                                            width: 16px;
                                            height: 16px;
                                            margin: 0;
                                            accent-color: #0c4a6e;
                                            cursor: inherit;
                                        }
                                        .crm-renta-anios-resumen {
                                            margin-top: 10px;
                                            padding: 6px 10px;
                                            border: 1px solid #bfdbfe;
                                            border-radius: 6px;
                                            background: #eff6ff;
                                            font-size: 12.5px;
                                            font-weight: 700;
                                            color: #0c4a6e;
                                            display: inline-block;
                                        }
                                        .crm-renta-anios-hint {
                                            margin-top: 6px;
                                            font-size: 11.5px;
                                            color: #64748b;
                                            line-height: 1.4;
                                        }
                                    </style>
                                    <label class="label-modern" style="color: #0c4a6e; font-weight: 700; font-size: 13px; display: inline-flex; align-items: center; gap: 4px; margin-bottom: 4px;">A&ntilde;o Fiscal <span style="color: #dc2626;">*</span></label>
                                    <asp:HiddenField ID="hfRentaPeriodos" runat="server" />
                                    <telerik:RadDatePicker ID="txtProyeccionAnioFiscal" runat="server" Width="100%" Culture="es-EC" DateInput-DateFormat="yyyy" DateInput-DisplayDateFormat="yyyy"></telerik:RadDatePicker>
                                    <div id="pnlRentaMultiAnios" class="crm-renta-anios-panel" style="display:none;">
                                        <div id="divRentaAniosOpciones" class="crm-renta-anios-grid"></div>
                                        <div id="lblRentaAniosResumen" class="crm-renta-anios-resumen"></div>
                                        <div class="crm-renta-anios-hint">Puede seleccionar uno o varios ejercicios fiscales (rango operativo: &uacute;ltimos 3 a&ntilde;os + a&ntilde;o actual).</div>
                                    </div>
                                    <select id="pgFiscalYearSelect" name="pgFiscalYearSelect" class="input-modern-full" aria-label="Año Fiscal" style="display:none">
                                        <option value="">Seleccione a&ntilde;o</option>
                                        <option value="2026">2026</option>
                                        <option value="2025">2025</option>
                                        <option value="2024">2024</option>
                                        <option value="2023">2023</option>
                                        <option value="2022">2022</option>
                                        <option value="2021">2021</option>
                                        <option value="2020">2020</option>
                                        <option value="2019">2019</option>
                                        <option value="2018">2018</option>
                                        <option value="2017">2017</option>
                                        <option value="2016">2016</option>
                                        <option value="2015">2015</option>
                                    </select>
                                </div>

                                <asp:Panel ID="pnlAsesoriaUI" runat="server" Visible="False" CssClass="crm-section service-parameter-panel tributaria-asesoria-panel">
                                    <div class="form-item">
                                        <div class="tributaria-asesoria-header">
                                            <label class="tributaria-asesoria-heading">
                                                TIPO DE ASESOR&Iacute;A TRIBUTARIA <span style="color: red;">*</span>
                                            </label>
                                            <a href="#" onclick="return false;" class="tributaria-asesoria-help">&iquest;Qu&eacute; implica cada tipo?</a>
                                        </div>
                                        <p class="tributaria-asesoria-description">Seleccione el tipo de asesor&iacute;a que requiere el cliente.</p>
                                        <div class="asesoria-options tributaria-asesoria-options">
                                            <label class="asesoria-option tributaria-asesoria-option" id="lblOptSimple">
                                                <input class="tributaria-asesoria-radio" type="radio" name="asesoriaType" value="50" onclick="seleccionarAsesoria(this,'Simple')" onchange="seleccionarAsesoria(this,'Simple')" id="asesoriaTypeSimple" runat="server" />
                                                <div class="tributaria-asesoria-icon tributaria-asesoria-icon-simple">
                                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" style="width: 24px; height: 24px;">
                                                        <polyline points="20 6 9 17 4 12"></polyline></svg>
                                                </div>
                                                <div>
                                                    <div class="tributaria-asesoria-title">Simple</div>
                                                    <div class="tributaria-asesoria-text">Se lo puede hacer directamente sin requerir reuniones de equipo.</div>
                                                </div>
                                            </label>
                                            <label class="asesoria-option tributaria-asesoria-option" id="lblOptIntermedia">
                                                <input class="tributaria-asesoria-radio" type="radio" name="asesoriaType" value="100" onclick="seleccionarAsesoria(this,'Intermedia')" onchange="seleccionarAsesoria(this,'Intermedia')" id="asesoriaTypeIntermedia" runat="server" />
                                                <div class="tributaria-asesoria-icon tributaria-asesoria-icon-intermedia">
                                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width: 24px; height: 24px;">
                                                        <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"></path><circle cx="9" cy="7" r="4"></circle><path d="M23 21v-2a4 4 0 0 0-3-3.87"></path><path d="M16 3.13a4 4 0 0 1 0 7.75"></path></svg>
                                                </div>
                                                <div>
                                                    <div class="tributaria-asesoria-title">Intermedia</div>
                                                    <div class="tributaria-asesoria-text">Se requiere reuniones con an&aacute;lisis y servicio al cliente, con desarrollo de informe.</div>
                                                </div>
                                            </label>
                                            <label class="asesoria-option tributaria-asesoria-option" id="lblOptAvanzada">
                                                <input class="tributaria-asesoria-radio" type="radio" name="asesoriaType" value="200" onclick="seleccionarAsesoria(this,'Avanzada')" onchange="seleccionarAsesoria(this,'Avanzada')" id="asesoriaTypeAvanzada" runat="server" />
                                                <div class="tributaria-asesoria-icon tributaria-asesoria-icon-avanzada">
                                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width: 24px; height: 24px;">
                                                        <path d="M12 3v18"></path><path d="M3 14l3-9 3 9h-6z"></path><path d="M15 14l3-9 3 9h-6z"></path><path d="M6 5h12"></path></svg>
                                                </div>
                                                <div>
                                                    <div class="tributaria-asesoria-title">Avanzada</div>
                                                    <div class="tributaria-asesoria-text">Se requiere asistencia del departamento legal, y se requiere informe del caso.</div>
                                                </div>
                                            </label>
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
                                            <span id="tituloPlanesFacturacion" runat="server" class="service-parameter-heading">Plan / Recarga e-fact</span>
                                            <span id="ayudaPlanesFacturacion" runat="server" class="service-parameter-help">Seleccione la cantidad de documentos. Los precios mostrados ya incluyen IVA.</span>
                                        </div>
                                        <span id="proveedorPlanesFacturacion" runat="server" class="efact-badge">Efact</span>
                                    </div>

                                    <div class="efact-plan-grid" role="group" aria-label="Planes del proveedor seleccionado">
                                        <asp:LinkButton ID="btnEfact25" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="25" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False" />
                                        <asp:LinkButton ID="btnEfact120" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="120" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False" />
                                        <asp:LinkButton ID="btnEfact600" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="600" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False" />
                                        <asp:LinkButton ID="btnEfactIlimitado" runat="server" CssClass="efact-plan-card"
                                            CommandArgument="ILIMITADO" OnCommand="facturacionElectronicaPlan_Command" CausesValidation="False" />
                                    </div>

                                    <div id="recargaPersonalizadaEfact" runat="server" class="efact-custom-panel">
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
                                                <span id="documentosPlanesFacturacion" runat="server" class="efact-summary-label">Documentos de la recarga</span>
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

                                    <div id="notaRecargaEfact" runat="server" class="efact-note" role="note">
                                        <span aria-hidden="true">&#10003;</span>
                                        <div><strong>La recarga no caduca.</strong> El cliente podr&aacute; adquirir nuevas recargas cuando las necesite.</div>
                                    </div>
                                    </asp:Panel>
                                </asp:Panel>

                                <asp:Panel ID="pnlAsesoriaContable" runat="server" Visible="False" CssClass="service-parameter-panel asesoria-contable-panel crm-section">
                                    <div class="asesoria-contable-header">
                                        <div>
                                            <span class="asesoria-contable-heading">TIPO DE ASESOR&Iacute;A CONTABLE <span style="color: red;">*</span></span>
                                        </div>
                                        <a href="#" onclick="return false;" class="asesoria-contable-help"><i class="fa fa-question-circle"></i>&iquest;Qu&eacute; implica cada tipo?</a>
                                    </div>
                                    <p class="asesoria-contable-description">Seleccione el tipo de asesor&iacute;a que requiere el cliente.</p>

                                    <div class="asesoria-contable-options">
                                        <label class="asesoria-option asesoria-contable-option" id="lblOptBasicoContable">
                                            <input class="asesoria-contable-radio" type="radio" name="asesoriaContableType" value="Basico" onchange="seleccionarAsesoriaContable(this,'Basico')" id="asesoriaContableTypeBasico" runat="server" />
                                            <div class="asesoria-contable-icon asesoria-contable-icon-basic" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round">
                                                    <circle cx="12" cy="12" r="8.5"></circle><path d="m8.5 12 2.3 2.3 4.8-5"></path></svg>
                                            </div>
                                            <div>
                                                <div class="asesoria-contable-option-title">B&aacute;sico</div>
                                                <div class="asesoria-contable-option-text">Se lo puede hacer directamente sin requerir reuniones de equipo.</div>
                                            </div>
                                        </label>

                                        <label class="asesoria-option asesoria-contable-option" id="lblOptNormalContable">
                                            <input class="asesoria-contable-radio" type="radio" name="asesoriaContableType" value="Normal" onclick="seleccionarAsesoriaContable(this,'Normal')" onchange="seleccionarAsesoriaContable(this,'Normal')" id="asesoriaContableTypeNormal" runat="server" />
                                            <div class="asesoria-contable-icon asesoria-contable-icon-normal" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                                    <circle cx="9" cy="8" r="3"></circle><path d="M3.5 19c.5-3.1 2.4-5 5.5-5s5 1.9 5.5 5"></path><path d="M16 6.5a2.7 2.7 0 0 1 0 5.1"></path><path d="M17.5 14.3c1.7.8 2.7 2.3 3 4.7"></path></svg>
                                            </div>
                                            <div>
                                                <div class="asesoria-contable-option-title">Normal</div>
                                                <div class="asesoria-contable-option-text">Se requiere reuniones con an&aacute;lisis y servicio al cliente, con desarrollo de informe.</div>
                                            </div>
                                        </label>

                                        <label class="asesoria-option asesoria-contable-option" id="lblOptAvanzadoContable">
                                            <input class="asesoria-contable-radio" type="radio" name="asesoriaContableType" value="Avanzado" onclick="seleccionarAsesoriaContable(this,'Avanzado')" onchange="seleccionarAsesoriaContable(this,'Avanzado')" id="asesoriaContableTypeAvanzado" runat="server" />
                                            <div class="asesoria-contable-icon asesoria-contable-icon-advanced" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                                    <path d="M12 4v15"></path><path d="M7 7h10"></path><path d="m6 8-3 6h6l-3-6Z"></path><path d="m18 8-3 6h6l-3-6Z"></path><path d="M8 19h8"></path></svg>
                                            </div>
                                            <div>
                                                <div class="asesoria-contable-option-title">Avanzado</div>
                                                <div class="asesoria-contable-option-text">Se requiere asistencia del departamento legal, y se requiere informe del caso.</div>
                                            </div>
                                        </label>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlContabilidadVentasPanel" runat="server" Visible="False" CssClass="service-parameter-panel contabilidad-ventas-panel crm-section">
                                    <asp:PlaceHolder ID="contabilidadPeriodicidadAnterior" runat="server">
                                    <div>
                                        <label class="contabilidad-ventas-heading">
                                            PERIODICIDAD DEL SERVICIO <span style="color: red;">*</span>
                                        </label>
                                    </div>
                                    <p class="contabilidad-ventas-description">Seleccione la periodicidad requerida para el servicio.</p>
                                    <div class="contabilidad-ventas-options">
                                        <label class="asesoria-option contabilidad-ventas-option">
                                            <input class="contabilidad-ventas-radio" type="radio" name="contabilidadVentasType" value="Mensual" checked="checked" />
                                            <div class="contabilidad-ventas-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
                                                    <rect x="4" y="5" width="16" height="15" rx="2"></rect><path d="M8 3v4M16 3v4M4 10h16"></path><path d="m9 15 2 2 4-4"></path></svg>
                                            </div>
                                            <div>
                                                <div class="contabilidad-ventas-title">Mensual</div>
                                                <div class="contabilidad-ventas-text">Se generar&aacute; el servicio cada mes.</div>
                                            </div>
                                        </label>
                                    </div>
                                    </asp:PlaceHolder>
                                    <crm:PeriodicidadServicioInfo ID="infoPeriodicidadComercial" runat="server" Visible="false" OnSeleccionCambiada="PeriodicidadComercialCambio" />
                                </asp:Panel>

                                <asp:Panel ID="pnlDeclaracionIva" runat="server" Visible="False" CssClass="service-parameter-panel declaration-iva-config crm-section">
                                    <div class="declaration-iva-heading">
                                        <div>
                                            <span class="service-parameter-heading">Informaci&oacute;n del servicio</span>
                                            <span class="service-parameter-help">Seleccione la frecuencia y el volumen estimado de la declaraci&oacute;n.</span>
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
                                                oninput="filtrarNumeroEntero(this)" onkeypress="return permitirNumeroEntero(event)" inputmode="numeric"></asp:TextBox>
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
                                                oninput="filtrarNumeroEntero(this)" onkeypress="return permitirNumeroEntero(event)" inputmode="numeric"></asp:TextBox>
                                            <span class="service-parameter-help">La tarifa es $20 por el primer empleado y $10 por cada empleado adicional.</span>
                                        </div>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlFirmaElectronicaMensaje" runat="server" Visible="False" Style="background: #eafaf1; border: 1px solid #a3e4d7; border-radius: 8px; padding: 15px; margin-bottom: 15px; display: flex; align-items: flex-start; margin-top: 20px; grid-column: span 6 !important; width: 100% !important; max-width: none !important; box-sizing: border-box;">
                                    <i class="fa fa-check-circle" style="color: #229954; font-size: 24px; margin-right: 15px; margin-top: 2px;"></i>
                                    <div>
                                        <div style="color: #196f3d; font-weight: bold; font-size: 14px; margin-bottom: 10px;">Las firmas electr&oacute;nicas tienen validez legal en el Ecuador.</div>
                                        <div style="color: #2a52be; font-size: 13px; font-weight: 500;">M&aacute;s informaci&oacute;n sobre e-r&uacute;brica disponible pr&oacute;ximamente.</div>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlPeriodosContenedor" runat="server" Visible="False" CssClass="period-box service-period-panel contabilidad-period-panel">
                                    <asp:Label ID="lblPeriodo" runat="server" Text="Periodo:" Visible="False" CssClass="label-modern-bold" Style="display: block; margin-bottom: 15px; color: #004b87; font-size: 14px;"></asp:Label>
                                    <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 20px;">
                                        <div style="display: flex; flex-direction: column; gap: 10px;">
                                            <asp:Label ID="lblDesde" runat="server" Text="Desde:" Visible="False" Style="font-weight: bold; color: #004b87;"></asp:Label>
                                            <div style="display: flex; align-items: center; gap: 10px;">
                                                <asp:Label ID="lblAnioInicio" runat="server" Text="A&ntilde;o:" Visible="False" Style="min-width: 40px; white-space: nowrap;"></asp:Label>
                                                <asp:DropDownList ID="txtAnioInicio" runat="server" CssClass="input-modern-full service-year-select" Visible="False" AutoPostBack="True" OnSelectedIndexChanged="declaracionPeriodo_Changed"></asp:DropDownList>
                                            </div>
                                            <div style="display: flex; align-items: center; gap: 10px;">
                                                <asp:Label ID="lblMesInicio" runat="server" Text="Mes:" Visible="False" Style="min-width: 40px; white-space: normal; line-height: 1.2; padding-right: 5px;"></asp:Label>
                                                <asp:DropDownList ID="ddlMesInicio" runat="server" Visible="False" CssClass="input-modern-full" AutoPostBack="True" OnSelectedIndexChanged="declaracionPeriodo_Changed"></asp:DropDownList>
                                            </div>
                                        </div>

                                        <div style="display: flex; flex-direction: column; gap: 10px;">
                                            <asp:Label ID="lblHasta" runat="server" Text="Hasta:" Visible="False" Style="font-weight: bold; color: #004b87;"></asp:Label>
                                            <div style="display: flex; align-items: center; gap: 10px;">
                                                <asp:Label ID="lblAnioHasta" runat="server" Text="A&ntilde;o:" Visible="False" Style="min-width: 40px; white-space: nowrap;"></asp:Label>
                                                <asp:DropDownList ID="txtAnioFinal" runat="server" AutoPostBack="True" OnSelectedIndexChanged="declaracionPeriodo_Changed" Visible="False" CssClass="input-modern-full service-year-select"></asp:DropDownList>
                                            </div>
                                            <div style="display: flex; align-items: center; gap: 10px;">
                                                <asp:Label ID="lblMesHasta" runat="server" Text="Mes:" Visible="False" Style="min-width: 40px; white-space: normal; line-height: 1.2; padding-right: 5px;"></asp:Label>
                                                <asp:DropDownList ID="ddlMesFinal" runat="server" AutoPostBack="True" OnSelectedIndexChanged="declaracionPeriodo_Changed" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                            </div>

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

                                    <asp:Panel ID="pnlDevolucionInfo" runat="server" Visible="false" CssClass="devolucion-period-info">
                                        <i class="fa fa-info-circle" aria-hidden="true"></i>
                                        <span>El periodo m&aacute;ximo permitido es de 60 meses (5 a&ntilde;os) contados desde la fecha de fin.</span>
                                    </asp:Panel>
                                </asp:Panel>

                                <asp:Panel ID="pnlObligacionContableIva" runat="server" Visible="false" CssClass="rfdIgnore obligacion-contable-iva">
                                    <label>
                                        <input id="chkObligadoContabilidadIva" type="checkbox" runat="server" class="rfdIgnore" />
                                        Obligado a llevar contabilidad
                                    </label>
                                </asp:Panel>

                                <crm:VentaElectronicaDatos ID="datosElectronicos" runat="server" Visible="false" />
                                <asp:Panel ID="pnlValorAproximadoSolicitar" runat="server" Visible="False" CssClass="crm-section valor-aproximado-solicitar">
                                    <div class="valor-aproximado-grid">
                                        <div class="form-item" style="margin-bottom: 0;">
                                            <label for="<%= txtValorAproximadoSolicitar.ClientID %>" class="label-modern" style="font-weight: 700; color: #075985; white-space: nowrap;">VALOR APROXIMADO A SOLICITAR (USD)</label>
                                            <asp:TextBox ID="txtValorAproximadoSolicitar" runat="server" CssClass="input-modern-full" MaxLength="24" placeholder="0.00" inputmode="decimal" />
                                        </div>
                                        <small class="text-help" style="display: block; margin: 0; color: #475569; font-size: 12.5px; line-height: 1.45;">Ingrese un valor estimado de devolución que el cliente considera que podría recuperar. Análisis verificará y confirmará el importe durante el preanálisis.</small>
                                    </div>
                                </asp:Panel>
                                <asp:Panel ID="pnlRequisitos" runat="server" Visible="False" CssClass="requirements-panel contabilidad-requirements-panel service-requirements-panel crm-section" Style="margin-bottom: 20px;">
                                    <div class="req-title crm-section-header">REQUISITOS</div>
                                    <div class="req-content crm-section-body crm-scroll-region">
                                                                            <div id="pnlFirmaEleccion" runat="server" visible="false" class="firma-eleccion">
    <section class="firma-opcion" data-firma-tipo="NATURAL">
        <a href="#" class="firma-opcion-boton" onclick="document.getElementById('<%= ddlTipoRequisitosFirma.ClientID %>').value='NATURAL'; __doPostBack('<%= ddlTipoRequisitosFirma.UniqueID %>',''); return false;">Persona natural</a>
        <asp:Literal ID="requisitosFirmaNatural" runat="server" />
    </section>
    <section class="firma-opcion" data-firma-tipo="EMPRESA">
        <a href="#" class="firma-opcion-boton" onclick="document.getElementById('<%= ddlTipoRequisitosFirma.ClientID %>').value='EMPRESA'; __doPostBack('<%= ddlTipoRequisitosFirma.UniqueID %>',''); return false;">Persona jurídica</a>
        <asp:Literal ID="requisitosFirmaJuridica" runat="server" />
    </section>
</div><div class="requirements-firma-type firma-selector-oculto">
                                        <asp:DropDownList ID="ddlTipoRequisitosFirma" runat="server" Visible="false" CssClass="input-modern" AutoPostBack="true" OnSelectedIndexChanged="TipoRequisitosFirma_Changed" aria-label="Tipo de requisitos de firma">
                                            <asp:ListItem Value="NATURAL">Persona natural</asp:ListItem><asp:ListItem Value="EMPRESA">Persona jurídica</asp:ListItem>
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

                                                    <telerik:GridBoundColumn DataField="Descripcion" HeaderText="Descripci&oacute;n" UniqueName="Descripcion">
                                                        <HeaderStyle HorizontalAlign="Center" />
                                                        <ItemStyle HorizontalAlign="Center" />
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="Id" Display="false" UniqueName="Id"></telerik:GridBoundColumn>
                                                </Columns>
                                                <NoRecordsTemplate>
                                                    <div class="contabilidad-requirements-empty" role="status">
                                                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                                                            <circle cx="12" cy="12" r="9"></circle><path d="M12 10v5M12 7h.01"></path></svg>
                                                        <span>No hay requisitos configurados para este servicio.</span>
                                                    </div>
                                                </NoRecordsTemplate>
                                            </MasterTableView>
                                        </telerik:RadGrid>
                                        <div class="requirements-confirmation-wrap">
                                            <asp:CheckBox ID="chkConfirmarRequisitosSociedad" runat="server" Text="" AutoPostBack="False" CssClass="requirements-confirmation-input" />
                                            <span class="requirements-confirmation-text">El cliente cuenta con todos los requisitos</span>
                                        </div>
                                        <asp:Panel ID="pnlContratoRequerido" runat="server" Visible="False" CssClass="contract-requirement">
                                            <div class="contract-requirement-title">Contrato firmado</div>
                                            <asp:RadioButtonList ID="rblContratoFirmado" runat="server" RepeatDirection="Horizontal" CssClass="contract-requirement-options">
                                                <asp:ListItem Value="SI">Sí</asp:ListItem>
                                                <asp:ListItem Value="NO" Selected="True">No</asp:ListItem>
                                            </asp:RadioButtonList>
                                            <asp:HyperLink ID="lnkDescargarFormatoContrato" runat="server" Target="_blank" CssClass="contract-requirement-download">Descargar formato de contrato (PDF)</asp:HyperLink>
                                            <asp:Label ID="lblEstadoContrato" runat="server" CssClass="contract-requirement-status"></asp:Label>
                                        </asp:Panel>
                                        <asp:CheckBoxList ID="chkRequisitos" runat="server" RepeatColumns="2" CssClass="modern-chk-list"></asp:CheckBoxList>
                                    </div>
                                </asp:Panel>



                            </div>

                            <div class="sales-service-details">
                                <asp:Panel ID="pnlNominaBasicoInfo" runat="server" Visible="False" Style="margin-bottom: 20px; background-color: #e3f2fd; padding: 15px; border-radius: 8px; border: 1px solid #90caf9; width: 100%; grid-column: 1 / -1; box-sizing: border-box;">
                                    <div style="display: flex; align-items: center; gap: 10px;">
                                        <span style="color: #1976d2; font-weight: bold;">Este paquete incluye los siguientes servicios:</span>
                                        <button type="button" style="background: #1976d2 !important; background-image: none !important; color: white !important; border: none !important; padding: 6px 12px; border-radius: 4px; cursor: pointer; font-size: 12px; font-weight: bold; box-shadow: 0 2px 4px rgba(0,0,0,0.1);" onclick="var d = document.getElementById('divNominaBasicoServiciosList'); d.style.display = d.style.display === 'none' ? 'block' : 'none'; return false;">
                                            <i class="fa fa-eye"></i>Ver / Ocultar
                                        </button>
                                    </div>
                                    <div id="divNominaBasicoServiciosList" style="display: none; margin-top: 10px; background: #ffffff; border: 1px solid #bbdefb; border-radius: 6px; padding: 15px; color: #0d47a1;">
                                        <ul style="margin: 0; padding-left: 20px; line-height: 1.6; font-size: 13px; display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 10px;">
                                            <li>ROLES DE PAGO MENSUALES ENVIADOS ELECTRÓNICAMENTE, HORAS EXTRAS, REGISTRO DE NOVEDADES IESS</li>
                                            <li>PLANILLAS IESS ENVIADAS ELECTRÓNICAMENTE</li>
                                            <li>APORTES</li>
                                            <li>FONDOS DE RESERVA</li>
                                            <li>PRESTAMO QUIROGRAFARIO</li>
                                            <li>PRESTAMO HIPOTECARIO</li>
                                        </ul>
                                    </div>
                                </asp:Panel>
                                <asp:Panel ID="pnlNominaIdealInfo" runat="server" Visible="False" Style="margin-bottom: 20px; background-color: #e3f2fd; padding: 15px; border-radius: 8px; border: 1px solid #90caf9; width: 100%; grid-column: 1 / -1; box-sizing: border-box;">
                                    <div style="display: flex; align-items: center; gap: 10px;">
                                        <span style="color: #1976d2; font-weight: bold;">Este paquete incluye los siguientes servicios:</span>
                                        <button type="button" style="background: #1976d2 !important; background-image: none !important; color: white !important; border: none !important; padding: 6px 12px; border-radius: 4px; cursor: pointer; font-size: 12px; font-weight: bold; box-shadow: 0 2px 4px rgba(0,0,0,0.1);" onclick="var d = document.getElementById('divNominaIdealServiciosList'); d.style.display = d.style.display === 'none' ? 'block' : 'none'; return false;">
                                            <i class="fa fa-eye"></i>Ver / Ocultar
                                        </button>
                                    </div>
                                    <div id="divNominaIdealServiciosList" style="display: none; margin-top: 10px; background: #ffffff; border: 1px solid #bbdefb; border-radius: 6px; padding: 15px; color: #0d47a1;">
                                        <ul style="margin: 0; padding-left: 20px; line-height: 1.6; font-size: 13px; display: grid; grid-template-columns: repeat(auto-fit, minmax(350px, 1fr)); gap: 10px;">
                                            <li>ANÁLISIS COSTO EMPLEADO</li>
                                            <li>CLAVE PATRONAL IESS</li>
                                            <li>CLAVE SUT</li>
                                            <li>AVISO DE ENTRADA IESS</li>
                                            <li>CONTRATO DE TRABAJO</li>
                                            <li>LEGALIZACIÓN DE CONTRATO</li>
                                            <li>AVISO DE SALIDA IESS</li>
                                            <li>LEGALIZACIÓN ACTA DE FINIQUITO</li>
                                            <li>ACTA DE FINIQUITO</li>
                                            <li>LEGALIZACIÓN DÉCIMO TERCERO</li>
                                            <li>LEGALIZACIÓN DÉCIMO CUARTO</li>
                                            <li>ROLES DE PAGO MENSUALES ENVIADOS ELECTRÓNICAMENTE, HORAS EXTRAS, REGISTRO DE NOVEDADES IESS</li>
                                            <li>PLANILLAS IESS ENVIADAS ELECTRÓNICAMENTE</li>
                                            <li>APORTES</li>
                                            <li>FONDOS DE RESERVA</li>
                                            <li>PRESTAMO QUIROGRAFARIO</li>
                                            <li>PRESTAMO HIPOTECARIO</li>
                                            <li>CONTROL DE VACACIONES</li>
                                            <li>ENVÍO DE FORMULARIOS (MINISTERIO DEL TRABAJO)</li>
                                        </ul>
                                    </div>
                                </asp:Panel>
                                <asp:Panel ID="pnlNominaPremiumInfo" runat="server" Visible="False" Style="margin-bottom: 20px; background-color: #e3f2fd; padding: 15px; border-radius: 8px; border: 1px solid #90caf9; width: 100%; grid-column: 1 / -1; box-sizing: border-box;">
                                    <div style="display: flex; align-items: center; gap: 10px;">
                                        <span style="color: #1976d2; font-weight: bold;">Este paquete incluye los siguientes servicios:</span>
                                        <button type="button" style="background: #1976d2 !important; background-image: none !important; color: white !important; border: none !important; padding: 6px 12px; border-radius: 4px; cursor: pointer; font-size: 12px; font-weight: bold; box-shadow: 0 2px 4px rgba(0,0,0,0.1);" onclick="var d = document.getElementById('divNominaPremiumServiciosList'); d.style.display = d.style.display === 'none' ? 'block' : 'none'; return false;">
                                            <i class="fa fa-eye"></i>Ver / Ocultar
                                        </button>
                                    </div>
                                    <div id="divNominaPremiumServiciosList" style="display: none; margin-top: 10px; background: #ffffff; border: 1px solid #bbdefb; border-radius: 6px; padding: 15px; color: #0d47a1;">
                                        <ul style="margin: 0; padding-left: 20px; line-height: 1.6; font-size: 13px; display: grid; grid-template-columns: repeat(auto-fit, minmax(350px, 1fr)); gap: 10px;">
                                            <li>ANÁLISIS COSTO EMPLEADO</li>
                                            <li>CLAVE PATRONAL IESS</li>
                                            <li>CLAVE SUT</li>
                                            <li>AVISO DE ENTRADA IESS</li>
                                            <li>CONTRATO DE TRABAJO</li>
                                            <li>LEGALIZACIÓN DE CONTRATO</li>
                                            <li>AVISO DE SALIDA IESS</li>
                                            <li>LEGALIZACIÓN ACTA DE FINIQUITO</li>
                                            <li>ACTA DE FINIQUITO</li>
                                            <li>LEGALIZACIÓN DÉCIMO TERCERO</li>
                                            <li>LEGALIZACIÓN DÉCIMO CUARTO</li>
                                            <li>ROLES DE PAGO MENSUALES ENVIADOS ELECTRÓNICAMENTE, HORAS EXTRAS, REGISTRO DE NOVEDADES IESS</li>
                                            <li>PLANILLAS IESS ENVIADAS ELECTRÓNICAMENTE</li>
                                            <li>APORTES</li>
                                            <li>FONDOS DE RESERVA</li>
                                            <li>PRESTAMO QUIROGRAFARIO</li>
                                            <li>PRESTAMO HIPOTECARIO</li>
                                            <li>CONTROL DE VACACIONES</li>
                                            <li>ENVÍO DE FORMULARIOS (MINISTERIO DEL TRABAJO)</li>
                                            <li>VISITA MENSUAL ASESORÍA</li>
                                            <li>REPORTE COSTO EMPLEADO</li>
                                            <li>CÁLCULO DE PROVISIONES RRHH</li>
                                            <li>ACOMPAÑAMIENTO EN REUNIONES DE PERSONAL</li>
                                        </ul>
                                    </div>
                                </asp:Panel>
                                <div id="asesoria-inputs-container" style="width: 100%; grid-column: 1 / -1;">
                                    <div id="divDetalleHeaderDevolucion" runat="server" style="display: flex; align-items: center; color: #2a52be; font-weight: bold; font-size: 14px; text-transform: uppercase; margin-bottom: 15px; border-bottom: 1px solid #e0e0e0; padding-bottom: 8px;">
                                        <i class="fa fa-file-text-o" style="margin-right: 8px; font-size: 16px;"></i><span id="lblTituloDetalleRevision" runat="server">DETALLE DEL SERVICIO</span>
                                    </div>
                                    <div class="form-item sales-field-vendedor">
                                        <label class="label-modern">Vendedor</label>
                                        <asp:DropDownList ID="cbxVendedor" runat="server" Width="100%" Visible="False" CssClass="input-modern"></asp:DropDownList>
                                        <asp:Label ID="lblVendedor" runat="server" CssClass="text-data" Font-Size="Small"></asp:Label>
                                        <asp:Label ID="lblIdCliente" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdVendedor" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdPeriodo" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdVenta" runat="server" style="display:none;"></asp:Label>
                                    </div>
                                    <div class="form-item sales-field-fecha-venta">
                                        <label class="label-modern">Fecha de venta</label>
                                        <telerik:RadDatePicker ID="txtFechaVenta" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="form-item sales-field-fecha-entrega">
                                        <label class="label-modern" id="lblFechaEntregaTitle" runat="server">Fecha de entrega</label>
                                        <telerik:RadDatePicker ID="txtFechaEntrega" runat="server" Width="100%" Culture="es-EC" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                    </div>
                                    <asp:Panel ID="pnlVencimientoServicio" runat="server" CssClass="form-item" Visible="false">
                                        <label for="<%= txtVencimientoServicio.ClientID %>">Fecha de vencimiento</label>
                                        <asp:TextBox ID="txtVencimientoServicio" runat="server" CssClass="input-modern-full" TextMode="Date" />
                                    </asp:Panel>
                                    <div class="form-item sales-field-detalle" id="divDetalleFacturacion" runat="server">
                                        <label class="label-modern" id="lblDetalleTitle" runat="server">Detalle del servicio</label>
                                        <span id="lblDetalleHelp" runat="server" style="display: none; font-size: 12px; color: #555; margin-bottom: 5px;"></span>
                                        <asp:TextBox ID="txtDetalle" runat="server" CssClass="input-modern-full textarea-style" OnTextChanged="txtDetalle_TextChanged" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                    </div>

                                    <div class="form-item sales-field-especificaciones" id="divEspecificaciones" runat="server">
                                        <label class="label-modern">Especificaciones</label>
                                        <asp:TextBox ID="txtEspecificaciones" runat="server" CssClass="input-modern-full textarea-style" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                    </div>
                                </div>

                                <asp:Panel ID="pnlInfoImportante" runat="server" Visible="False" Style="background: #f4f7fe; border-radius: 8px; padding: 15px; margin-top: 15px; width: 100%; grid-column: 1 / -1; height: fit-content;">
                                    <div style="display: flex; align-items: center; color: #1976d2; font-weight: bold; font-size: 13px; margin-bottom: 8px;">
                                        <i class="fa fa-info-circle" style="margin-right: 8px; font-size: 16px;"></i>Informaci&oacute;n importante
                                    </div>
                                    <div style="color: #004b87; font-size: 12px; line-height: 1.4;">
                                        La informaci&oacute;n proporcionada ser&aacute; utilizada &uacute;nicamente para la prestaci&oacute;n del servicio de asesor&iacute;a tributaria y su presentaci&oacute;n ante el Servicio de Rentas Internas (SRI).
                                    </div>
                                </asp:Panel>



                                <asp:Panel ID="pnlRelacionDependenciaAyuda" runat="server" Visible="False" CssClass="relation-dependency-info" role="note">
                                    <span class="relation-dependency-info-icon" aria-hidden="true">i</span>
                                    <div>
                                        <strong>Informaci&oacute;n importante</strong>
                                        <p>Para elaborar correctamente el Anexo de Relaci&oacute;n de Dependencia, verifique la informaci&oacute;n de ingresos, IESS, d&eacute;cimos, utilidades y discapacidad de cada empleado.</p>
                                    </div>
                                </asp:Panel>


                                <asp:Panel ID="pnlRecurrenciaGrupo1" runat="server" Visible="false" CssClass="crm-summary-panel" style="margin-bottom:14px;padding:14px 16px;border:1px solid #bfdcf4;border-radius:10px;background:#f8fbfe;" aria-label="Servicios recurrentes del cliente">
                                    <asp:Literal ID="litRecurrenciaGrupo1" runat="server" />
                                </asp:Panel>

                                <asp:Panel ID="pnlResumenEconomicoServicio" runat="server" CssClass="price-summary-card service-values-panel crm-summary-panel" aria-label="Resumen econ&oacute;mico del servicio">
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
                                    <div class="price-row" id="divValorSaldoFavorEstimado" runat="server" visible="false">
                                        <asp:Label ID="lblValorSaldoFavorEstimado" runat="server" Text="Valor Saldo a Favor Estimado (casilla 869):" ToolTip="Copiar de la casilla 869 de la declaraci&oacute;n de renta. No es un valor aprobado por el SRI."></asp:Label>
                                        <asp:TextBox ID="txtValorSaldoFavorEstimado" runat="server" AutoPostBack="True" OnTextChanged="txtValorSaldoFavorEstimado_TextChanged" CssClass="input-price" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal" placeholder="0.00" ToolTip="Copiar de la casilla 869 de la declaraci&oacute;n de renta. No es un valor aprobado por el SRI."></asp:TextBox>
                                        <small class="text-muted" style="display:block; grid-column:span 2; font-size:11px; color:#6c757d;">Copiar de la casilla 869 de la declaraci&oacute;n de renta. No es un valor aprobado por el SRI.</small>
                                    </div>
                                    <div class="price-row">
                                        <label>
                                            <asp:Label ID="lblValor" runat="server" Text="Precio"></asp:Label></label>
                                        <asp:TextBox ID="txtValorSolicitar" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtValorSolicitar_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                        <small class="dsg-precio-composicion" style="display:none; font-size:11px; color:#64748b; margin-top:4px; line-height:1.25;"></small>
                                    </div>
                                    <div class="price-row" id="divAutorizacionPatente" runat="server" visible="false" style="grid-column: span 2;">
                                        <asp:CheckBox ID="chkAutorizacionPatente" runat="server" Text="¿Autorización para editar precio?" AutoPostBack="True" OnCheckedChanged="chkAutorizacionPatente_CheckedChanged" Style="color: #d32f2f; font-weight: bold;" />
                                    </div>
                                    <div class="price-row">
                                        <label>Descuento (%)</label>
                                        <asp:TextBox ID="txtDescuento" runat="server" Text="0" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtDescuento_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </div>
                                    <div class="price-row">
                                        <label>Cargo extra</label>
                                        <asp:TextBox ID="txtExtra" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtExtra_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </div>
                                    <div class="price-row highlight-iva">
                                        <label>IVA %</label>
                                        <asp:DropDownList ID="ddlIva" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlIva_SelectedIndexChanged" CssClass="input-mini"></asp:DropDownList>
                                        <asp:Label ID="lblValorIva" runat="server" CssClass="text-bold" Style="display: none;"></asp:Label>
                                    </div>
                                    <div class="price-row total-row">
                                        <label>Total</label>
                                        <asp:Label ID="lblTotal" runat="server" CssClass="total-amount"></asp:Label>
                                    </div>
                                    <asp:Panel ID="pnlAnticipo" runat="server" CssClass="price-row">
                                        <label>Anticipo</label>
                                        <asp:TextBox ID="txtAnticipo" runat="server" CssClass="input-price" AutoPostBack="True" OnTextChanged="txtAnticipo_TextChanged" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal"></asp:TextBox>
                                    </asp:Panel>

                                    <div class="price-row saldo">
                                        <label>Saldo a pagar</label>
                                        <asp:Label ID="lblSaldo" runat="server" CssClass="text-bold-blue"></asp:Label>
                                    </div>

                                    <asp:Panel ID="pnlCambioTarifaDefinitiva" runat="server" Visible="False" style="grid-column:1 / -1;margin-top:10px;padding:12px 14px;border:1px solid #cbd5e1;border-radius:10px;background:#f8fafc;">
                                        <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;margin-bottom:8px;">
                                            <span style="font-size:12px;font-weight:800;color:#0f172a;letter-spacing:.03em;text-transform:uppercase;">Tarifa y autorización de cambio (<%= EsVentaDefinitivaRetencionIva() ? "Retención IVA" : "Retención Renta" %>)</span>
                                            <asp:Label ID="lblCTEstadoBadge" runat="server" style="padding:3px 9px;border-radius:999px;font-size:11px;font-weight:700;" />
                                        </div>
                                        <div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:8px;font-size:12px;margin-bottom:8px;">
                                            <div style="background:#ffffff;border:1px solid #e2e8f0;border-radius:8px;padding:7px 9px;">
                                                <div style="color:#64748b;font-size:11px;font-weight:600;">Valor recuperable confirmado</div>
                                                <asp:Label ID="lblCTValorRecuperable" runat="server" style="font-weight:800;color:#0f172a;" />
                                            </div>
                                            <div style="background:#ffffff;border:1px solid #e2e8f0;border-radius:8px;padding:7px 9px;">
                                                <div style="color:#64748b;font-size:11px;font-weight:600;">Tarifa calculada automáticamente</div>
                                                <asp:Label ID="lblCTTarifaOriginal" runat="server" style="font-weight:800;color:#0369a1;" />
                                            </div>
                                            <div style="background:#ffffff;border:1px solid #e2e8f0;border-radius:8px;padding:7px 9px;">
                                                <div style="color:#64748b;font-size:11px;font-weight:600;">Honorarios tarifa original (con IVA)</div>
                                                <asp:Label ID="lblCTHonorariosOriginales" runat="server" style="font-weight:800;color:#0f172a;" />
                                            </div>
                                        </div>
                                        <asp:Panel ID="pnlCTDetalleSolicitud" runat="server" Visible="False" style="margin-bottom:8px;padding:9px 11px;border-radius:8px;font-size:12px;line-height:1.45;">
                                            <div>
                                                <strong>Tarifa solicitada:</strong> <asp:Label ID="lblCTTarifaSolicitada" runat="server" /> &middot;
                                                <strong>Solicitado por:</strong> <asp:Label ID="lblCTSolicitante" runat="server" />
                                            </div>
                                            <div style="margin-top:3px;"><strong>Motivo:</strong> <asp:Label ID="lblCTMotivo" runat="server" /></div>
                                            <asp:Label ID="lblCTResolucionDetalle" runat="server" Visible="False" style="display:block;margin-top:4px;font-weight:600;" />
                                            <asp:HyperLink ID="hlCTPropuestaActualizada" runat="server" Visible="False" Target="_blank" style="display:inline-block;margin-top:6px;padding:5px 10px;border-radius:6px;background:#ecfeff;border:1px solid #67e8f9;color:#0e7490;font-weight:700;font-size:11.5px;text-decoration:none;">Ver / Descargar propuesta comercial formal actualizada (PDF)</asp:HyperLink>
                                        </asp:Panel>
                                        <asp:Panel ID="pnlCTContrapropuesta" runat="server" Visible="False" style="margin-bottom:10px;padding:12px 14px;border-radius:10px;background:#f0f9ff;border:1.5px solid #38bdf8;font-size:12px;">
                                            <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;margin-bottom:8px;">
                                                <span style="font-size:12px;font-weight:800;color:#075985;letter-spacing:.03em;text-transform:uppercase;">CONTRAPROPUESTA DE TARIFA &middot; PENDIENTE DE RESPUESTA DEL CLIENTE</span>
                                                <asp:Label ID="lblCTContraRonda" runat="server" style="padding:2px 8px;border-radius:999px;background:#e0f2fe;border:1px solid #7dd3fc;color:#075985;font-size:11px;font-weight:700;" />
                                            </div>
                                            <div style="display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:8px;margin-bottom:8px;">
                                                <div style="background:#ffffff;border:1px solid #bae6fd;border-radius:7px;padding:7px 9px;">
                                                    <div style="color:#64748b;font-size:10.5px;font-weight:600;">Tarifa original sistema</div>
                                                    <asp:Label ID="lblCTContraTarifaOrig" runat="server" style="font-weight:800;color:#0f172a;" />
                                                </div>
                                                <div style="background:#ffffff;border:1px solid #bae6fd;border-radius:7px;padding:7px 9px;">
                                                    <div style="color:#64748b;font-size:10.5px;font-weight:600;">Solicitada inicialmente</div>
                                                    <asp:Label ID="lblCTContraTarifaSol" runat="server" style="font-weight:800;color:#475569;" />
                                                </div>
                                                <div style="background:#ffffff;border:1px solid #38bdf8;border-radius:7px;padding:7px 9px;">
                                                    <div style="color:#0369a1;font-size:10.5px;font-weight:700;">Tarifa alternativa propuesta</div>
                                                    <asp:Label ID="lblCTContraTarifaProp" runat="server" style="font-weight:800;color:#075985;font-size:13px;" />
                                                </div>
                                                <div style="background:#ffffff;border:1px solid #bae6fd;border-radius:7px;padding:7px 9px;">
                                                    <div style="color:#64748b;font-size:10.5px;font-weight:600;">Honorarios resultantes</div>
                                                    <asp:Label ID="lblCTContraHonorarios" runat="server" style="font-weight:800;color:#075985;" />
                                                </div>
                                            </div>
                                            <div style="background:#ffffff;border:1px solid #bae6fd;border-radius:7px;padding:8px 10px;margin-bottom:10px;line-height:1.45;color:#0f172a;">
                                                <div><strong>Motivo de la contrapropuesta:</strong> <asp:Label ID="lblCTContraMotivo" runat="server" /></div>
                                                <div style="margin-top:4px;color:#475569;font-size:11.5px;">
                                                    <strong>Autorizador:</strong> <asp:Label ID="lblCTContraAutorizador" runat="server" /> &middot;
                                                    <strong>Fecha respuesta interna:</strong> <asp:Label ID="lblCTContraFecha" runat="server" />
                                                </div>
                                            </div>
                                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                                <asp:Button ID="btnAceptarContrapropuesta" runat="server" Text="Cliente acepta la contrapropuesta" CssClass="btn-modern" CausesValidation="False" UseSubmitBehavior="False"
                                                    OnClientClick="return confirm('¿Confirma que el cliente ACEPTA la contrapropuesta de tarifa? Se aplicará de forma definitiva.');"
                                                    OnClick="btnAceptarContrapropuesta_Click"
                                                    style="background:#059669;color:#ffffff;border:none;font-weight:700;" />
                                                <button type="button" id="btnMostrarNoAceptaContrapropuesta" class="btn-modern"
                                                    onclick="var p=document.getElementById('divCTNoAceptaOpciones'); if(p){p.style.display=(p.style.display==='none'||!p.style.display)?'block':'none';}"
                                                    style="background:#fff7ed;border:1px solid #fdba74;color:#9a3412;font-weight:700;">
                                                    Cliente no acepta la contrapropuesta
                                                </button>
                                            </div>
                                            <div id="divCTNoAceptaOpciones" style="display:none;margin-top:10px;padding:10px 12px;border-radius:8px;background:#ffffff;border:1px solid #fed7aa;">
                                                <div style="font-size:11.5px;font-weight:800;color:#9a3412;margin-bottom:8px;text-transform:uppercase;">Opciones ante no aceptación del cliente</div>
                                                <div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:10px;">
                                                    <div style="background:#f8fafc;border:1px solid #cbd5e1;border-radius:8px;padding:10px;">
                                                        <div style="font-weight:800;color:#1e3a8a;margin-bottom:6px;">1. Continuar negociando</div>
                                                        <div style="font-size:11px;color:#475569;margin-bottom:6px;">Envíe una nueva propuesta tarifaria a Administrador y Gerencia General conservando el historial.</div>
                                                        <label style="display:block;font-size:11px;font-weight:700;color:#0f172a;margin-bottom:3px;">Nueva tarifa solicitada (%) *</label>
                                                        <asp:TextBox ID="txtCTNuevaTarifaNeg" runat="server" CssClass="input-modern-full" placeholder="Ej. 9.50" inputmode="decimal" oninput="filtrarNumeroDecimal(this);" onkeypress="return permitirNumeroDecimal(event,this)" />
                                                        <label style="display:block;font-size:11px;font-weight:700;color:#0f172a;margin:6px 0 3px 0;">Nueva justificación * (mínimo 5 caracteres)</label>
                                                        <asp:TextBox ID="txtCTNuevoMotivoNeg" runat="server" CssClass="input-modern-full" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="Explique el nuevo acuerdo negociado con el cliente..." />
                                                        <asp:Button ID="btnContinuarNegociandoTarifa" runat="server" Text="Enviar nueva ronda a autorización" CssClass="btn-modern" CausesValidation="False" UseSubmitBehavior="False"
                                                            OnClientClick="return validarContinuarNegociandoCT();" OnClick="btnContinuarNegociandoTarifa_Click"
                                                            style="margin-top:8px;background:#1d4ed8;color:#ffffff;border:none;font-weight:700;width:100%;" />
                                                    </div>
                                                    <div style="background:#fef2f2;border:1px solid #fecaca;border-radius:8px;padding:10px;">
                                                        <div style="font-weight:800;color:#991b1b;margin-bottom:6px;">2. Finalizar la oportunidad</div>
                                                        <div style="font-size:11px;color:#7f1d1d;margin-bottom:6px;">Cierra la orden sin venta definitiva, sin anticipo y sin enviar a Análisis, conservando toda la trazabilidad.</div>
                                                        <label style="display:block;font-size:11px;font-weight:700;color:#7f1d1d;margin-bottom:3px;">Motivo de cierre sin venta * (mínimo 5 caracteres)</label>
                                                        <asp:TextBox ID="txtCTMotivoFinalizarOportunidad" runat="server" CssClass="input-modern-full" TextMode="MultiLine" Rows="3" MaxLength="500" placeholder="Indique el motivo por el cual el cliente no aceptó continuar..." />
                                                        <asp:Button ID="btnFinalizarOportunidadTarifa" runat="server" Text="Finalizar oportunidad sin venta" CssClass="btn-modern" CausesValidation="False" UseSubmitBehavior="False"
                                                            OnClientClick="return validarFinalizarOportunidadCT();" OnClick="btnFinalizarOportunidadTarifa_Click"
                                                            style="margin-top:8px;background:#dc2626;color:#ffffff;border:none;font-weight:700;width:100%;" />
                                                    </div>
                                                </div>
                                            </div>
                                        </asp:Panel>
                                        <asp:Panel ID="pnlCTHistorialRondas" runat="server" Visible="False" style="margin-bottom:8px;padding:8px 10px;border-radius:8px;background:#ffffff;border:1px solid #cbd5e1;font-size:11.5px;">
                                            <div style="font-weight:800;color:#334155;margin-bottom:4px;text-transform:uppercase;font-size:11px;">Historial de rondas de negociación tarifaria</div>
                                            <asp:Literal ID="litCTHistorialRondas" runat="server" />
                                        </asp:Panel>
                                        <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;">
                                            <span style="font-size:11.5px;color:#475569;">La tarifa automática solo puede modificarse previa autorización de Administrador o Gerencia General.</span>
                                            <asp:Button ID="btnAbrirModalCambioTarifa" runat="server" Text="Solicitar cambio de tarifa" CssClass="btn-modern" CausesValidation="False" OnClick="btnAbrirModalCambioTarifa_Click" style="background:#eff6ff;border:1px solid #93c5fd;color:#1d4ed8;font-weight:700;" />
                                        </div>
                                        <script type="text/javascript">
                                            function validarContinuarNegociandoCT() {
                                                var txtT = document.getElementById('<%= txtCTNuevaTarifaNeg.ClientID %>');
                                                var txtM = document.getElementById('<%= txtCTNuevoMotivoNeg.ClientID %>');
                                                if (!txtT || !txtM) return true;
                                                var raw = (txtT.value || '').trim().replace(',', '.');
                                                var val = parseFloat(raw);
                                                if (raw === '' || isNaN(val) || val <= 0 || val > 100) {
                                                    alert('Ingrese una nueva tarifa solicitada válida mayor a 0% y hasta 100%.');
                                                    txtT.focus();
                                                    return false;
                                                }
                                                if ((txtM.value || '').trim().length < 5) {
                                                    alert('Ingrese la nueva justificación (mínimo 5 caracteres).');
                                                    txtM.focus();
                                                    return false;
                                                }
                                                return confirm('¿Confirma registrar la no aceptación del cliente y enviar una nueva ronda de solicitud con tarifa ' + val.toFixed(2) + '%?');
                                            }
                                            function validarFinalizarOportunidadCT() {
                                                var txtF = document.getElementById('<%= txtCTMotivoFinalizarOportunidad.ClientID %>');
                                                if (!txtF) return true;
                                                if ((txtF.value || '').trim().length < 5) {
                                                    alert('Ingrese el motivo de cierre sin venta (mínimo 5 caracteres).');
                                                    txtF.focus();
                                                    return false;
                                                }
                                                return confirm('¿Confirma FINALIZAR la oportunidad sin venta definitiva? La orden quedará cerrada conservando todo el historial.');
                                            }
                                        </script>
                                    </asp:Panel>
                                </asp:Panel>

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
                                                <p class="patrimonial-dimm-note">✓ Los datos de identificación y año fiscal se vinculan automáticamente desde la ficha del cliente y la venta.</p>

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
                    <details class="summary-container-modern crm-section crm-table-panel" aria-labelledby="crmVentaServiciosTitulo">
                        <summary class="section-divider-center crm-section-header" style="cursor:pointer;list-style:disclosure-closed">
                            <span id="crmVentaServiciosTitulo">Servicios almacenados</span>
                        </summary>

                        <div class="grids-layout crm-section-body">
                            <div class="grid-box crm-scroll-region" role="region" aria-label="Servicios pendientes o en proceso">
                                <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand" OnItemDataBound="RadGrid_ItemDataBoundDeclaracionIva" CssClass="modern-radgrid">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="PROCESO" HeaderText="FECHA DEL PROCESO" SortExpression="PROCESO" UniqueName="PROCESO"></telerik:GridBoundColumn>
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

                                            <telerik:GridBoundColumn DataField="serviciotipo" HeaderText="Tipo" SortExpression="serviciotipo" UniqueName="serviciotipo"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="periodicidad" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="tiempo" HeaderText="Detalle" SortExpression="tiempo" UniqueName="tiempo"></telerik:GridBoundColumn>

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
                                                    <telerik:RadDatePicker ID="txtFechaObs" runat="server" Culture="es-EC" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="Fecha de Entrega" SortExpression="fechaEntrega" UniqueName="fechaEntrega"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="ESTADOAPROBADO" HeaderText="ESTADO SERVICIO" SortExpression="ESTADOAPROBADO" UniqueName="ESTADOAPROBADO"></telerik:GridBoundColumn>

                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar" Display="false"></telerik:GridButtonColumn>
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

                                            <telerik:GridBoundColumn DataField="serviciotipo" HeaderText="Tipo" UniqueName="serviciotipo" SortExpression="serviciotipo"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="periodicidad" HeaderText="Periodicidad" UniqueName="periodicidad" SortExpression="periodicidad"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="tiempo" HeaderText="Detalle" UniqueName="tiempo" SortExpression="tiempo"></telerik:GridBoundColumn>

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
                                                    <telerik:RadDatePicker ID="txtFechaObs" runat="server" Culture="es-EC" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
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

                        <asp:Panel ID="pnlServiciosPendientes" runat="server" CssClass="pending-services-panel" Visible="False">
                            <div class="pending-services-header">
                                <div>
                                    <span class="pending-services-kicker">Servicios preparados en esta venta</span>
                                    <h3>SERVICIOS POR GUARDAR</h3>
                                </div>
                                <asp:Label ID="lblCantidadServiciosPendientes" runat="server" CssClass="pending-services-count"></asp:Label>
                            </div>
                            <div class="crm-scroll-region">
                                <telerik:RadGrid ID="RadGridServiciosPendientes" runat="server" CssClass="modern-radgrid pending-services-grid"
                                    OnItemCommand="RadGridServiciosPendientes_ItemCommand">
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="TOKEN">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="LINEA" HeaderText="Línea" UniqueName="LINEA"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="Servicio" UniqueName="SERVICIO"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="CANTIDAD" HeaderText="Cant." UniqueName="CANTIDAD"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="PRECIO" HeaderText="Precio" DataFormatString="{0:C2}" UniqueName="PRECIO"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="DESCUENTO" HeaderText="Desc. %" DataFormatString="{0:0.##}" UniqueName="DESCUENTO"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="IVA" HeaderText="IVA" DataFormatString="{0:C2}" UniqueName="IVA"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="AREA_LEGAL" HeaderText="Área legal" UniqueName="AREA_LEGAL"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="PRIORIDAD_LEGAL" HeaderText="Prioridad" UniqueName="PRIORIDAD_LEGAL"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="TOTAL" HeaderText="Total" DataFormatString="{0:C2}" UniqueName="TOTAL"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="ENTREGA" HeaderText="Entrega" DataFormatString="{0:dd/MM/yyyy}" UniqueName="ENTREGA"></telerik:GridBoundColumn>
                                            <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="EliminarPendiente" Text="Quitar" UniqueName="EliminarPendiente"></telerik:GridButtonColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>
                            </div>
                        </asp:Panel>

                    </details>

                        <asp:Button ID="btnAgregarOtroServicio" runat="server" Text="+ Agregar otro servicio"
                            OnClick="btnAgregarOtroServicio_Click" CssClass="btn-add-another-service" />

                        <asp:Panel ID="pnlDocumentoFirmadoVentaDefinitiva" runat="server" Visible="False" style="margin: 12px 0 14px 0; padding: 18px 20px; background: #f8fbff; border: 1px solid #bfdbfe; border-radius: 12px; width: 100%; box-sizing: border-box;">
                            <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:14px;padding-bottom:10px;border-bottom:1px solid #dbeafe;">
                                <div>
                                    <span style="font-size:13.5px;font-weight:800;letter-spacing:.04em;color:#075985;text-transform:uppercase;">DOCUMENTACI&Oacute;N Y RESPALDOS DE LA VENTA</span>
                                    <div style="font-size:11.5px;color:#475569;margin-top:2px;">Centralice en un solo expediente los documentos del tr&aacute;mite, los respaldos contractuales y la autorizaci&oacute;n de negociaci&oacute;n.</div>
                                </div>
                                <asp:Label ID="lblEstadoDocumentoFirmado" runat="server" Text="Pendiente" style="display:inline-block;padding:3px 10px;border-radius:999px;font-size:11px;font-weight:700;background:#fef3c7;color:#92400e;border:1px solid #fcd34d;" />
                            </div>

                            <!-- BLOQUE A: DOCUMENTOS DEL TRÁMITE DE DEVOLUCIÓN -->
                            <asp:Panel ID="pnlDocumentosDevolucion" runat="server" Visible="false" style="margin-bottom:14px;padding:14px 16px;background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;">
                                <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;flex-wrap:wrap;gap:8px;">
                                    <div>
                                        <span style="font-weight:800;color:#0f172a;font-size:12.5px;text-transform:uppercase;letter-spacing:.03em;">A. Documentos del tr&aacute;mite de devoluci&oacute;n</span>
                                        <span style="display:block;color:#64748b;font-size:11.5px;margin-top:2px;">Adjunte en formato PDF la C&eacute;dula de identidad y el Formulario 701 del reclamo.</span>
                                    </div>
                                    <span style="background:#e0f2fe;color:#0369a1;padding:3px 10px;border-radius:12px;font-size:11px;font-weight:700;">PDF</span>
                                </div>

                                <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:8px;margin-bottom:12px;">
                                    <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:8px 12px;display:flex;justify-content:space-between;align-items:center;gap:8px;">
                                        <div>
                                            <div style="font-size:11px;color:#475569;font-weight:700;">1. C&eacute;dula de identidad *</div>
                                            <div style="font-size:10.5px;color:#64748b;">Documento de identificaci&oacute;n</div>
                                        </div>
                                        <span id="spnEstadoDocCedula" style="display:inline-block;padding:2px 9px;border-radius:999px;font-size:11px;font-weight:700;background:#fef3c7;color:#92400e;border:1px solid #fcd34d;">Pendiente</span>
                                    </div>
                                    <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:8px 12px;display:flex;justify-content:space-between;align-items:center;gap:8px;">
                                        <div>
                                            <div style="font-size:11px;color:#475569;font-weight:700;">2. Formulario 701 *</div>
                                            <div style="font-size:10.5px;color:#64748b;">Solicitud del tr&aacute;mite</div>
                                        </div>
                                        <span id="spnEstadoDocF701" style="display:inline-block;padding:2px 9px;border-radius:999px;font-size:11px;font-weight:700;background:#fef3c7;color:#92400e;border:1px solid #fcd34d;">Pendiente</span>
                                    </div>
                                </div>

                                <div style="display:flex;flex-wrap:wrap;gap:10px;align-items:flex-end;">
                                    <div style="min-width:240px;flex:1 1 260px;max-width:360px;">
                                        <label style="display:block;font-size:12px;color:#334155;font-weight:600;margin-bottom:4px;">Tipo de documento</label>
                                        <asp:DropDownList ID="ddlTipoDocumentoDevolucion" runat="server" CssClass="form-control" style="width:100%;height:36px;padding:4px 8px;border:1px solid #cbd5e1;border-radius:6px;font-size:13px;">
                                            <asp:ListItem Value="CEDULA_PAPELETA">C&eacute;dula de identidad</asp:ListItem>
                                            <asp:ListItem Value="F701">Formulario 701</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>
                                    <div>
                                        <button type="button" class="btn-modern btn-flow" onclick="agregarDocumentoDevolucion();" style="height:36px;padding:0 16px;font-size:12.5px;">+ Agregar documento</button>
                                    </div>
                                    <div>
                                        <asp:Button ID="btnSubirDocumentoDevolucion" runat="server" Text="Guardar documentos en expediente" CssClass="btn-modern btn-primary" OnClick="btnSubirDocumentoDevolucion_Click" CausesValidation="False" Visible="false" />
                                    </div>
                                </div>
                                <span style="display:block;font-size:11px;color:#64748b;margin-top:6px;">Seleccione el tipo y agregue una fila por cada archivo. Los archivos agregados se guardar&aacute;n autom&aacute;ticamente en el expediente al registrar la venta.</span>
                                <div id="divDocumentosDevolucionPendientes" style="display:grid;gap:8px;margin-top:10px;"></div>
                                <asp:Label ID="lblMensajeDocDevolucion" runat="server" style="display:block;margin-top:6px;font-size:12px;font-weight:600;color:#0369a1;"></asp:Label>

                                <div style="margin-top:12px;padding-top:10px;border-top:1px dashed #cbd5e1;">
                                    <span style="display:block;font-size:12px;font-weight:700;color:#334155;margin-bottom:6px;">Documentos ya adjuntados / en expediente</span>
                                    <table id="tblDocumentosDevolucionPendientes" class="table table-sm" style="display:none;width:100%;font-size:12px;margin-bottom:8px;background:#ffffff;border:1px solid #e2e8f0;">
                                        <thead>
                                            <tr style="background:#f8fafc;">
                                                <th style="padding:6px 8px;">Tipo</th>
                                                <th style="padding:6px 8px;">Archivo</th>
                                                <th style="padding:6px 8px;">Estado</th>
                                                <th style="padding:6px 8px;">Fecha</th>
                                                <th style="padding:6px 8px;">Acciones</th>
                                            </tr>
                                        </thead>
                                        <tbody id="tbodyDocumentosDevolucionPendientes"></tbody>
                                    </table>
                                    <asp:GridView ID="gvDocumentosDevolucion" runat="server" AutoGenerateColumns="False" CssClass="table table-sm"
                                        EmptyDataText="No se han cargado documentos en el expediente de esta venta."
                                        OnRowCommand="gvDocumentosDevolucion_RowCommand"
                                        style="width:100%;font-size:12px;margin-bottom:0;background:#ffffff;">
                                        <Columns>
                                            <asp:TemplateField HeaderText="Tipo">
                                                <ItemTemplate><%# FormatearTipoDocumentoDevolucion(Eval("TipoDocumento")) %></ItemTemplate>
                                            </asp:TemplateField>
                                            <asp:BoundField DataField="NombreArchivo" HeaderText="Archivo" />
                                            <asp:BoundField DataField="EstadoDocumento" HeaderText="Estado" />
                                            <asp:BoundField DataField="FechaCarga" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                            <asp:TemplateField HeaderText="Acciones">
                                                <ItemTemplate>
                                                    <a href='<%# ResolveUrl("~/GestionTributaria/DescargaExpedienteDevolucion.ashx?id=" + Eval("Id")) %>' target="_blank" style="color:#0284c7;font-weight:600;margin-right:10px;">Ver PDF</a>
                                                    <a href='<%# ResolveUrl("~/GestionTributaria/DescargaExpedienteDevolucion.ashx?id=" + Eval("Id") + "&download=1") %>' style="color:#0f766e;font-weight:600;margin-right:10px;">Descargar</a>
                                                    <asp:LinkButton ID="lnkQuitarDocDevolucion" runat="server"
                                                        CommandName="QuitarDocumento"
                                                        CommandArgument='<%# Eval("Id") %>'
                                                        CausesValidation="False"
                                                        OnClientClick="return confirm('¿Desea quitar este documento del expediente?');"
                                                        style="color:#dc2626;font-weight:600;">Quitar</asp:LinkButton>
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                        </Columns>
                                    </asp:GridView>
                                </div>
                            </asp:Panel>

                            <!-- BLOQUE B: DOCUMENTACIÓN CONTRACTUAL -->
                            <asp:Panel ID="pnlBloqueContractualUnificado" runat="server" style="margin-bottom:14px;">
                                <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:10px;">
                                    <span style="font-size:12.5px;font-weight:800;letter-spacing:.03em;color:#0f172a;text-transform:uppercase;">B. Documentaci&oacute;n contractual</span>
                                    <span style="font-size:11px;color:#64748b;font-weight:600;">Respaldo en Cliente 360</span>
                                </div>

                                <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:8px;margin-bottom:12px;">
                                    <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:8px 10px;">
                                        <div style="font-size:11px;color:#64748b;font-weight:600;">1. Propuesta generada</div>
                                        <asp:Label ID="lblDocStatusPropGen" runat="server" Text="Pendiente" style="display:inline-block;margin-top:4px;padding:2px 8px;border-radius:999px;font-size:11px;font-weight:700;" />
                                        <div style="margin-top:4px;"><asp:HyperLink ID="hlVerPropGenDoc" runat="server" Visible="False" Target="_blank" Text="Ver PDF" style="font-size:11px;color:#0369a1;font-weight:700;" /></div>
                                    </div>
                                    <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:8px 10px;">
                                        <div style="font-size:11px;color:#64748b;font-weight:600;">2. Propuesta firmada *</div>
                                        <asp:Label ID="lblDocStatusPropFirm" runat="server" Text="Pendiente" style="display:inline-block;margin-top:4px;padding:2px 8px;border-radius:999px;font-size:11px;font-weight:700;" />
                                    </div>
                                    <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:8px 10px;">
                                        <div style="font-size:11px;color:#64748b;font-weight:600;">3. Contrato generado</div>
                                        <asp:Label ID="lblDocStatusContratoGen" runat="server" Text="Pendiente" style="display:inline-block;margin-top:4px;padding:2px 8px;border-radius:999px;font-size:11px;font-weight:700;" />
                                    </div>
                                    <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:8px 10px;">
                                        <div style="font-size:11px;color:#64748b;font-weight:600;">4. Contrato firmado *</div>
                                        <asp:Label ID="lblDocStatusContratoFirm" runat="server" Text="Pendiente" style="display:inline-block;margin-top:4px;padding:2px 8px;border-radius:999px;font-size:11px;font-weight:700;" />
                                    </div>
                                </div>

                                <!-- Verificación de Datos del Cliente (Consulta SRI + CRM) -->
                                <asp:Panel ID="pnlDatosSriContrato" runat="server" Visible="False" style="display:none;background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:12px 14px;margin-bottom:12px;">
                                    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:10px;">
                                        <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
                                            <span style="font-size:12.5px;font-weight:800;color:#0f172a;text-transform:uppercase;">DATOS DEL CLIENTE — CONSULTA SRI</span>
                                            <asp:Label ID="lblSriEstadoConsulta" runat="server" Text="Pendiente" style="display:inline-block;padding:2px 9px;border-radius:999px;font-size:11px;font-weight:700;" />
                                        </div>
                                        <asp:Button ID="btnConsultarSriContrato" runat="server" Text="Consultar / Reintentar SRI" CssClass="btn-modern btn-flow" CausesValidation="False" OnClick="btnConsultarSriContrato_Click" style="padding:5px 12px;font-size:11.5px;" />
                                    </div>
                                    <div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:8px;font-size:12px;">
                                        <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:7px 10px;">
                                            <div style="font-size:10.5px;color:#64748b;font-weight:700;text-transform:uppercase;">RUC / ID consultado</div>
                                            <asp:Label ID="lblSriRucConsultado" runat="server" Text="—" style="display:block;color:#0f172a;font-weight:700;margin-top:2px;" />
                                        </div>
                                        <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:7px 10px;">
                                            <div style="font-size:10.5px;color:#64748b;font-weight:700;text-transform:uppercase;">Raz&oacute;n social (SRI / CRM)</div>
                                            <asp:Label ID="lblSriRazonSocial" runat="server" Text="—" style="display:block;color:#0f172a;font-weight:700;margin-top:2px;" />
                                        </div>
                                        <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:7px 10px;">
                                            <div style="font-size:10.5px;color:#64748b;font-weight:700;text-transform:uppercase;">Estado / Tipo SRI</div>
                                            <asp:Label ID="lblSriEstadoContribuyente" runat="server" Text="—" style="display:block;color:#0f172a;font-weight:600;margin-top:2px;" />
                                        </div>
                                        <div style="grid-column:span 3;background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:7px 10px;">
                                            <div style="font-size:10.5px;color:#64748b;font-weight:700;text-transform:uppercase;">Actividad econ&oacute;mica</div>
                                            <asp:Label ID="lblSriActividadEconomica" runat="server" Text="—" style="display:block;color:#0f172a;font-weight:600;margin-top:2px;" />
                                        </div>
                                        <div style="grid-column:span 2;background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:7px 10px;">
                                            <div style="font-size:10.5px;color:#64748b;font-weight:700;text-transform:uppercase;">Representante legal (SRI / CRM)</div>
                                            <asp:Label ID="lblSriRepresentanteLegal" runat="server" Text="—" style="display:block;color:#0f172a;font-weight:600;margin-top:2px;" />
                                        </div>
                                        <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:7px 10px;">
                                            <div style="font-size:10.5px;color:#64748b;font-weight:700;text-transform:uppercase;">C&eacute;dula representante</div>
                                            <asp:Label ID="lblSriCedulaRepresentante" runat="server" Text="—" style="display:block;color:#0f172a;font-weight:600;margin-top:2px;" />
                                        </div>
                                    </div>
                                    <asp:Label ID="lblSriMensajeDetalle" runat="server" Visible="False" style="display:block;margin-top:8px;padding:7px 10px;border-radius:6px;font-size:11.5px;font-weight:600;" />
                                </asp:Panel>

                                <!-- Generación dinámica de contrato oficial -->
                                <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:12px 14px;margin-bottom:12px;">
                                    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
                                        <div>
                                            <div style="font-size:12.5px;font-weight:800;color:#0f172a;">CONTRATO DE SERVICIOS DE ASESORAMIENTO TRIBUTARIO</div>
                                            <div style="font-size:11.5px;color:#475569;margin-top:2px;">Genera el contrato oficial con los datos del cliente, per&iacute;odo confirmado, tarifa definitiva, condiciones de pago/anticipo y correos.</div>
                                        </div>
                                        <asp:Button ID="btnGenerarContratoDefinitivo" runat="server" Text="GENERAR CONTRATO" CssClass="btn-modern btn-flow" CausesValidation="False" OnClick="btnGenerarContratoDefinitivo_Click" />
                                    </div>
                                    <asp:Label ID="lblContratoGenMensaje" runat="server" Visible="False" style="display:block;margin-top:8px;padding:8px 12px;border-radius:6px;font-size:12px;font-weight:600;" />
                                    <asp:Panel ID="pnlContratoGenConfirmado" runat="server" Visible="False" style="margin-top:8px;padding:9px 12px;background:#eff6ff;border:1px solid #bfdbfe;border-radius:8px;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
                                        <div style="font-size:12px;color:#1e3a8a;line-height:1.45;">
                                            <strong>Contrato generado:</strong>
                                            <asp:Label ID="lblContratoGenDetalle" runat="server" />
                                        </div>
                                        <div style="display:flex;gap:6px;flex-wrap:wrap;">
                                            <asp:HyperLink ID="hlDescargarContratoPdf" runat="server" Target="_blank" Text="Ver / Descargar contrato" style="display:inline-block;padding:6px 12px;border-radius:6px;background:#1d4ed8;color:#ffffff;font-size:12px;font-weight:700;text-decoration:none;" />
                                            <asp:HyperLink ID="hlDescargarContratoDocx" runat="server" Target="_blank" Text="Descargar Word (.docx)" style="display:inline-block;padding:6px 12px;border-radius:6px;background:#ffffff;border:1px solid #93c5fd;color:#1d4ed8;font-size:12px;font-weight:700;text-decoration:none;" />
                                        </div>
                                    </asp:Panel>
                                </div>

                                <!-- Carga de Propuesta firmada -->
                                <asp:Panel ID="pnlBloquePropuestaFirmada" runat="server" style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:12px 14px;margin-bottom:12px;">
                                    <div style="display:grid;grid-template-columns:minmax(0,1fr) auto;gap:10px;align-items:end;">
                                        <div class="form-item" style="margin:0;">
                                            <label class="label-modern" style="font-weight:700;color:#0f172a;">Propuesta firmada por el cliente (opcional)</label>
                                            <asp:FileUpload ID="fuDocumentoFirmadoVenta" runat="server" CssClass="input-modern-full" accept=".pdf,.jpg,.jpeg,.png,.webp,application/pdf,image/jpeg,image/png,image/webp" onchange="mostrarArchivoFirmadoSeleccionado(this, 'spnArchivoFirmadoSel')" />
                                            <div style="font-size:11px;color:#64748b;margin-top:4px;">
                                                Formatos permitidos: PDF, JPG, JPEG, PNG, WEBP &middot; Tama&ntilde;o m&aacute;ximo: 10 MB &middot;
                                                <span id="spnArchivoFirmadoSel" style="font-weight:600;color:#0369a1;"></span>
                                            </div>
                                        </div>
                                        <div>
                                            <asp:Button ID="btnCargarDocumentoFirmado" runat="server" Text="Cargar propuesta firmada" CssClass="btn-modern btn-flow" CausesValidation="False" OnClick="btnCargarDocumentoFirmado_Click" />
                                        </div>
                                    </div>
                                    <asp:Label ID="lblDocFirmadoMensaje" runat="server" Visible="False" style="display:block;margin-top:10px;padding:8px 12px;border-radius:6px;font-size:12.5px;font-weight:600;" />
                                    <asp:Panel ID="pnlDocFirmadoConfirmado" runat="server" Visible="False" style="margin-top:10px;padding:10px 12px;background:#ecfdf5;border:1px solid #a7f3d0;border-radius:8px;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
                                        <div style="font-size:12px;color:#065f46;line-height:1.45;">
                                            <strong>Propuesta firmada en Cliente 360:</strong>
                                            <asp:Label ID="lblDocFirmadoDetalle" runat="server" />
                                        </div>
                                        <asp:HyperLink ID="hlDescargarDocFirmado" runat="server" Target="_blank" Text="Ver / Descargar propuesta" style="display:inline-block;padding:6px 12px;border-radius:6px;background:#047857;color:#ffffff;font-size:12px;font-weight:700;text-decoration:none;" />
                                    </asp:Panel>
                                </asp:Panel>

                                <!-- Carga de Contrato firmado -->
                                <div style="background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;padding:12px 14px;">
                                    <div style="display:grid;grid-template-columns:minmax(0,1fr) auto;gap:10px;align-items:end;">
                                        <div class="form-item" style="margin:0;">
                                            <label class="label-modern" style="font-weight:700;color:#0f172a;">Contrato firmado por el cliente * (obligatorio para cerrar la venta)</label>
                                            <asp:FileUpload ID="fuContratoFirmadoVenta" runat="server" CssClass="input-modern-full" accept=".pdf,.jpg,.jpeg,.png,.webp,application/pdf,image/jpeg,image/png,image/webp" onchange="mostrarArchivoFirmadoSeleccionado(this, 'spnArchivoContratoFirmadoSel')" />
                                            <div style="font-size:11px;color:#64748b;margin-top:4px;">
                                                Formatos permitidos: PDF, JPG, JPEG, PNG, WEBP &middot; Tama&ntilde;o m&aacute;ximo: 10 MB (no se admite el contrato sin firma) &middot;
                                                <span id="spnArchivoContratoFirmadoSel" style="font-weight:600;color:#0369a1;"></span>
                                            </div>
                                        </div>
                                        <div>
                                            <asp:Button ID="btnCargarContratoFirmado" runat="server" Text="Cargar contrato firmado" CssClass="btn-modern btn-flow" CausesValidation="False" OnClick="btnCargarContratoFirmado_Click" />
                                        </div>
                                    </div>
                                    <asp:Label ID="lblContratoFirmadoMensaje" runat="server" Visible="False" style="display:block;margin-top:10px;padding:8px 12px;border-radius:6px;font-size:12.5px;font-weight:600;" />
                                    <asp:Panel ID="pnlContratoFirmadoConfirmado" runat="server" Visible="False" style="margin-top:10px;padding:10px 12px;background:#ecfdf5;border:1px solid #a7f3d0;border-radius:8px;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
                                        <div style="font-size:12px;color:#065f46;line-height:1.45;">
                                            <strong>Contrato firmado en Cliente 360:</strong>
                                            <asp:Label ID="lblContratoFirmadoDetalle" runat="server" />
                                        </div>
                                        <asp:HyperLink ID="hlDescargarContratoFirmado" runat="server" Target="_blank" Text="Ver / Descargar contrato firmado" style="display:inline-block;padding:6px 12px;border-radius:6px;background:#047857;color:#ffffff;font-size:12px;font-weight:700;text-decoration:none;" />
                                    </asp:Panel>
                                </div>
                            </asp:Panel>

                            <script type="text/javascript">
                                function mostrarArchivoFirmadoSeleccionado(input, spanId) {
                                    var spn = document.getElementById(spanId || 'spnArchivoFirmadoSel');
                                    if (!spn) return;
                                    if (input && input.files && input.files.length > 0) {
                                        var f = input.files[0];
                                        var mb = (f.size / (1024 * 1024)).toFixed(2);
                                        spn.textContent = 'Seleccionado: ' + f.name + ' (' + mb + ' MB)';
                                    } else {
                                        spn.textContent = '';
                                    }
                                }
                            </script>
                        </asp:Panel>

                        <div class="actions-footer crm-action-bar" role="group" aria-label="Acciones del registro de venta">
                            <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="Enviar Orden" Visible="False" CssClass="btn-modern btn-primary" />
                            <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Poner en Espera" CssClass="btn-modern btn-wait" />
                            <asp:Button ID="Button4" runat="server" OnClick="Button4_Click" Text="Enviar al Flujo" CssClass="btn-modern btn-flow" />
                            <asp:Button ID="btnPreanalisisDevolucion" runat="server" OnClick="btnPreanalisisDevolucion_Click" Text="PREANALISIS" CssClass="btn-modern btn-flow" Visible="false" />
                            <asp:Button ID="btnProcesarDevolucion" runat="server" OnClick="btnProcesarDevolucion_Click" Text="PROCESAR" CssClass="btn-modern btn-flow" Visible="false" />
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
            <asp:AsyncPostBackTrigger ControlID="ddlLegalPrioridad" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlLegalResponsable" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtValorReclamo" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtTasa" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtValorSolicitar" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtFacturasEmitir" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtDescuento" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtExtra" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlIva" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtAnticipo" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlCondiciones" EventName="SelectedIndexChanged" />
            <asp:PostBackTrigger ControlID="btnPreanalisisDevolucion" />
            <asp:PostBackTrigger ControlID="btnProcesarDevolucion" />
            <asp:PostBackTrigger ControlID="btnSubirDocumentoDevolucion" />
            <asp:PostBackTrigger ControlID="btnSubirAutorizacionFirmada" />
            <asp:PostBackTrigger ControlID="btnCargarDocumentoFirmado" />
            <asp:PostBackTrigger ControlID="btnConsultarSriContrato" />
            <asp:PostBackTrigger ControlID="btnGenerarContratoDefinitivo" />
            <asp:PostBackTrigger ControlID="btnCargarContratoFirmado" />
            <asp:PostBackTrigger ControlID="btnAbrirModalCambioTarifa" />
            <asp:PostBackTrigger ControlID="btnAceptarContrapropuesta" />
            <asp:PostBackTrigger ControlID="btnContinuarNegociandoTarifa" />
            <asp:PostBackTrigger ControlID="btnFinalizarOportunidadTarifa" />
            <asp:PostBackTrigger ControlID="Button2" />
            <asp:PostBackTrigger ControlID="Button4" />
        </Triggers>
    </asp:UpdatePanel>
    <asp:Panel ID="pnlModalAnticipoDefinitivo" runat="server" Visible="False">
        <div style="position:fixed;inset:0;background:rgba(15,23,42,.55);z-index:9999900;display:flex;align-items:center;justify-content:center;padding:16px;">
            <div style="background:#ffffff;border-radius:12px;width:min(640px,100%);max-height:92vh;overflow-y:auto;box-shadow:0 24px 60px rgba(15,23,42,.28);border:1px solid #cbd5e1;">
                <div style="padding:16px 20px;background:#075985;color:#ffffff;border-radius:12px 12px 0 0;display:flex;justify-content:space-between;align-items:center;">
                    <h3 style="margin:0;font-size:15px;font-weight:800;letter-spacing:.04em;">REGISTRAR ANTICIPO DEL SERVICIO</h3>
                    <asp:Button ID="btnCerrarModalAnticipoX" runat="server" Text="×" CausesValidation="False" OnClick="btnCerrarModalAnticipo_Click" style="background:transparent;border:none;color:#ffffff;font-size:20px;cursor:pointer;line-height:1;" />
                </div>
                <div style="padding:18px 20px;">
                    <p style="margin:0 0 12px 0;font-size:13px;color:#0f172a;background:#f0f9ff;border:1px solid #bae6fd;border-radius:8px;padding:10px 12px;">
                        La venta se ha registrado correctamente. Ingrese el porcentaje del anticipo sobre el total de honorarios del servicio para enviarlo a validación de Cobranza.
                    </p>
                    <asp:HiddenField ID="hfTokenAnticipoDefinitivo" runat="server" />
                    <asp:HiddenField ID="hfModalTotalServicioReferencia" runat="server" Value="0" />
                    <asp:Label ID="lblModalAnticipoError" runat="server" Visible="False" style="display:block;margin-bottom:12px;padding:8px 12px;border-radius:6px;background:#fef2f2;border:1px solid #fecaca;color:#b91c1c;font-size:12.5px;font-weight:600;" />
                    <div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:12px;">
                        <div class="form-item">
                            <label class="label-modern">Fecha del anticipo *</label>
                            <asp:TextBox ID="txtModalFechaAnticipo" runat="server" TextMode="Date" CssClass="input-modern-full" />
                        </div>
                        <div class="form-item">
                            <label class="label-modern">PORCENTAJE DEL ANTICIPO (%) *</label>
                            <asp:TextBox ID="txtModalPorcentajeAnticipo" runat="server" CssClass="input-modern-full" placeholder="Ej. 20" inputmode="decimal" oninput="filtrarNumeroDecimal(this);recalcularAnticipoPorcentajeModal();" onchange="recalcularAnticipoPorcentajeModal();" onkeypress="return permitirNumeroDecimal(event,this)" />
                        </div>
                        <div style="grid-column:1 / -1;background:#f8fafc;border:1px solid #cbd5e1;border-radius:8px;padding:10px 12px;">
                            <div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 14px;font-size:12.5px;">
                                <div style="display:flex;justify-content:space-between;gap:8px;padding:4px 0;border-bottom:1px solid #e2e8f0;">
                                    <span style="color:#475569;font-weight:600;">Total de honorarios:</span>
                                    <asp:Label ID="lblModalAnticipoTotal" runat="server" style="font-weight:700;color:#0f172a;" Text="USD 0,00" />
                                </div>
                                <div style="display:flex;justify-content:space-between;gap:8px;padding:4px 0;border-bottom:1px solid #e2e8f0;">
                                    <span style="color:#475569;font-weight:600;">Porcentaje seleccionado:</span>
                                    <asp:Label ID="lblModalPorcentajeSeleccionado" runat="server" style="font-weight:700;color:#0369a1;" Text="0%" />
                                </div>
                                <div style="display:flex;justify-content:space-between;gap:8px;padding:4px 0;">
                                    <span style="color:#475569;font-weight:700;">Anticipo calculado:</span>
                                    <asp:Label ID="lblModalAnticipoCalculado" runat="server" style="font-weight:800;color:#0369a1;font-size:14px;" Text="USD 0,00" />
                                </div>
                                <div style="display:flex;justify-content:space-between;gap:8px;padding:4px 0;">
                                    <span style="color:#475569;font-weight:700;">Saldo restante:</span>
                                    <asp:Label ID="lblModalSaldoRestante" runat="server" style="font-weight:800;color:#0f172a;font-size:14px;" Text="USD 0,00" />
                                </div>
                            </div>
                        </div>
                        <div class="form-item">
                            <label class="label-modern">Método de pago *</label>
                            <asp:DropDownList ID="ddlModalMetodoAnticipo" runat="server" CssClass="input-modern-full">
                                <asp:ListItem Value="">Seleccione</asp:ListItem>
                                <asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem>
                                <asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem>
                                <asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem>
                                <asp:ListItem Value="TARJETA">TARJETA</asp:ListItem>
                                <asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem>
                                <asp:ListItem Value="OTRO">OTRO</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="form-item">
                            <label class="label-modern">Número de referencia o comprobante</label>
                            <asp:TextBox ID="txtModalReferenciaAnticipo" runat="server" CssClass="input-modern-full" MaxLength="100" />
                        </div>
                        <div class="form-item" style="grid-column:1 / -1;">
                            <label class="label-modern">Comprobante de pago (imagen JPG/PNG/WEBP, máx. 8 MB — obligatorio para Transferencia)</label>
                            <asp:FileUpload ID="fuModalComprobanteAnticipo" runat="server" CssClass="input-modern-full" accept=".jpg,.jpeg,.jpe,.png,.gif,.bmp,.webp,.tif,.tiff,image/jpeg,image/png,image/gif,image/bmp,image/webp,image/tiff" />
                        </div>
                        <div class="form-item" style="grid-column:1 / -1;">
                            <label class="label-modern">Observación del anticipo</label>
                            <asp:TextBox ID="txtModalObservacionAnticipo" runat="server" CssClass="input-modern-full" TextMode="MultiLine" Rows="2" MaxLength="500" />
                        </div>
                    </div>
                    <div style="display:flex;justify-content:flex-end;gap:10px;margin-top:16px;padding-top:12px;border-top:1px solid #e2e8f0;">
                        <asp:Button ID="btnCerrarModalAnticipo" runat="server" Text="Cancelar / cerrar" CssClass="btn-modern" CausesValidation="False" OnClick="btnCerrarModalAnticipo_Click" />
                        <asp:Button ID="btnConfirmarAnticipoModal" runat="server" Text="Registrar anticipo" CssClass="btn-modern btn-flow" CausesValidation="False" UseSubmitBehavior="False" OnClientClick="if(!validarPorcentajeAnticipoModal()){return false;}if(this.dataset.enviando==='1'){return false;}this.dataset.enviando='1';this.value='Registrando...';" OnClick="btnConfirmarAnticipoModal_Click" />
                    </div>
                </div>
            </div>
        </div>
        <script type="text/javascript">
            function formatoUsdEcModal(val) {
                var num = Number(val || 0);
                return 'USD ' + num.toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
            }
            function recalcularAnticipoPorcentajeModal() {
                var hfTotal = document.getElementById('<%= hfModalTotalServicioReferencia.ClientID %>');
                var txtPct = document.getElementById('<%= txtModalPorcentajeAnticipo.ClientID %>');
                var lblPct = document.getElementById('<%= lblModalPorcentajeSeleccionado.ClientID %>');
                var lblAnt = document.getElementById('<%= lblModalAnticipoCalculado.ClientID %>');
                var lblSal = document.getElementById('<%= lblModalSaldoRestante.ClientID %>');
                if (!hfTotal || !txtPct) return;
                var total = parseFloat((hfTotal.value || '0').replace(',', '.'));
                if (isNaN(total) || total < 0) total = 0;
                var raw = (txtPct.value || '').trim().replace(',', '.');
                var pct = parseFloat(raw);
                if (isNaN(pct) || pct <= 0 || pct > 100) {
                    if (lblPct) lblPct.textContent = (raw === '' ? '0%' : (raw + '% (inválido)'));
                    if (lblAnt) lblAnt.textContent = formatoUsdEcModal(0);
                    if (lblSal) lblSal.textContent = formatoUsdEcModal(total);
                    return;
                }
                var anticipo = Math.round((total * pct / 100) * 100 + Number.EPSILON) / 100;
                if (anticipo > total) anticipo = total;
                var saldo = Math.round((total - anticipo) * 100 + Number.EPSILON) / 100;
                if (lblPct) lblPct.textContent = pct.toLocaleString('es-EC', { maximumFractionDigits: 2 }) + ' %';
                if (lblAnt) lblAnt.textContent = formatoUsdEcModal(anticipo);
                if (lblSal) lblSal.textContent = formatoUsdEcModal(saldo);
            }
            function validarPorcentajeAnticipoModal() {
                var txtPct = document.getElementById('<%= txtModalPorcentajeAnticipo.ClientID %>');
                var hfTotal = document.getElementById('<%= hfModalTotalServicioReferencia.ClientID %>');
                if (!txtPct || !hfTotal) return true;
                var raw = (txtPct.value || '').trim().replace(',', '.');
                var pct = parseFloat(raw);
                var total = parseFloat((hfTotal.value || '0').replace(',', '.')) || 0;
                if (raw === '' || isNaN(pct) || pct <= 0 || pct > 100) {
                    alert('Ingrese un porcentaje de anticipo válido mayor a 0% y hasta 100%.');
                    txtPct.focus();
                    return false;
                }
                var anticipo = Math.round((total * pct / 100) * 100 + Number.EPSILON) / 100;
                if (anticipo <= 0) {
                    alert('El importe calculado del anticipo debe ser mayor a USD 0,00.');
                    txtPct.focus();
                    return false;
                }
                return true;
            }
            recalcularAnticipoPorcentajeModal();
        </script>
    </asp:Panel>
    <asp:Panel ID="pnlModalCambioTarifa" runat="server" Visible="False">
        <div style="position:fixed;inset:0;background:rgba(15,23,42,.58);z-index:9999910;display:flex;align-items:center;justify-content:center;padding:16px;">
            <div style="background:#ffffff;border-radius:12px;width:min(600px,100%);max-height:92vh;overflow-y:auto;box-shadow:0 24px 60px rgba(15,23,42,.28);border:1px solid #cbd5e1;">
                <div style="padding:16px 20px;background:#1e3a8a;color:#ffffff;border-radius:12px 12px 0 0;display:flex;justify-content:space-between;align-items:center;">
                    <h3 style="margin:0;font-size:15px;font-weight:800;letter-spacing:.04em;">SOLICITAR AUTORIZACIÓN DE CAMBIO DE TARIFA</h3>
                    <asp:Button ID="btnCerrarModalCambioTarifaX" runat="server" Text="×" CausesValidation="False" OnClick="btnCerrarModalCambioTarifa_Click" style="background:transparent;border:none;color:#ffffff;font-size:20px;cursor:pointer;line-height:1;" />
                </div>
                <div style="padding:18px 20px;">
                    <p style="margin:0 0 12px 0;font-size:12.5px;color:#1e293b;background:#fffbeb;border:1px solid #fde68a;border-radius:8px;padding:10px 12px;">
                        Al enviar esta solicitud se guardará el borrador de la venta definitiva y no podrá cerrarse ni enviarse a Cobranza o Análisis hasta que <strong>ADMINISTRADOR</strong> o <strong>GERENCIA GENERAL</strong> la autorice o rechace.
                    </p>
                    <asp:HiddenField ID="hfModalCTValorRecuperable" runat="server" Value="0" />
                    <asp:HiddenField ID="hfModalCTTarifaOriginal" runat="server" Value="0" />
                    <asp:HiddenField ID="hfModalCTPorcentajeIva" runat="server" Value="15" />
                    <asp:Label ID="lblModalCTError" runat="server" Visible="False" style="display:block;margin-bottom:12px;padding:8px 12px;border-radius:6px;background:#fef2f2;border:1px solid #fecaca;color:#b91c1c;font-size:12.5px;font-weight:600;" />
                    <div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;margin-bottom:12px;font-size:12px;">
                        <div>
                            <div style="color:#64748b;font-weight:600;">Valor recuperable</div>
                            <asp:Label ID="lblModalCTRecuperable" runat="server" style="font-weight:800;color:#0f172a;" />
                        </div>
                        <div>
                            <div style="color:#64748b;font-weight:600;">Tarifa automática</div>
                            <asp:Label ID="lblModalCTTarifaOrig" runat="server" style="font-weight:800;color:#0369a1;" />
                        </div>
                        <div>
                            <div style="color:#64748b;font-weight:600;">Honorarios originales</div>
                            <asp:Label ID="lblModalCTHonOrig" runat="server" style="font-weight:800;color:#0f172a;" />
                        </div>
                    </div>
                    <div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:12px;">
                        <div class="form-item">
                            <label class="label-modern">Tarifa alternativa solicitada (%) *</label>
                            <asp:TextBox ID="txtModalTarifaSolicitada" runat="server" CssClass="input-modern-full" placeholder="Ej. 8.50" inputmode="decimal" oninput="filtrarNumeroDecimal(this);recalcularModalCambioTarifa();" onchange="recalcularModalCambioTarifa();" onkeypress="return permitirNumeroDecimal(event,this)" />
                        </div>
                        <div style="background:#eff6ff;border:1px solid #bfdbfe;border-radius:8px;padding:8px 10px;font-size:12px;">
                            <div style="display:flex;justify-content:space-between;padding:2px 0;">
                                <span style="color:#475569;">Honorarios base nuevos:</span>
                                <span id="spnModalCTHonBaseNuevo" style="font-weight:700;color:#0f172a;">USD 0,00</span>
                            </div>
                            <div style="display:flex;justify-content:space-between;padding:2px 0;">
                                <span style="color:#475569;">Total estimado con IVA:</span>
                                <span id="spnModalCTTotalNuevo" style="font-weight:800;color:#1d4ed8;">USD 0,00</span>
                            </div>
                            <div style="display:flex;justify-content:space-between;padding:2px 0;border-top:1px solid #dbeafe;margin-top:2px;">
                                <span style="color:#475569;">Diferencia (base):</span>
                                <span id="spnModalCTDiferencia" style="font-weight:700;color:#0f172a;">USD 0,00</span>
                            </div>
                        </div>
                        <div class="form-item" style="grid-column:1 / -1;">
                            <label class="label-modern">Motivo de la solicitud * (mínimo 5 caracteres)</label>
                            <asp:TextBox ID="txtModalMotivoCambioTarifa" runat="server" CssClass="input-modern-full" TextMode="MultiLine" Rows="3" MaxLength="500" placeholder="Explique el motivo comercial o acuerdo que justifica solicitar una tarifa distinta a la tabla..." />
                        </div>
                    </div>
                    <div style="display:flex;justify-content:flex-end;gap:10px;margin-top:16px;padding-top:12px;border-top:1px solid #e2e8f0;">
                        <asp:Button ID="btnCerrarModalCambioTarifa" runat="server" Text="Cancelar" CssClass="btn-modern" CausesValidation="False" OnClick="btnCerrarModalCambioTarifa_Click" />
                        <asp:Button ID="btnEnviarSolicitudCambioTarifa" runat="server" Text="Enviar solicitud de autorización" CssClass="btn-modern btn-flow" CausesValidation="False" UseSubmitBehavior="False" OnClientClick="if(!validarModalCambioTarifa()){return false;}if(this.dataset.enviando==='1'){return false;}this.dataset.enviando='1';this.value='Enviando...';" OnClick="btnEnviarSolicitudCambioTarifa_Click" />
                    </div>
                </div>
            </div>
        </div>
        <script type="text/javascript">
            function recalcularModalCambioTarifa() {
                var hfRec = document.getElementById('<%= hfModalCTValorRecuperable.ClientID %>');
                var hfOrig = document.getElementById('<%= hfModalCTTarifaOriginal.ClientID %>');
                var hfIva = document.getElementById('<%= hfModalCTPorcentajeIva.ClientID %>');
                var txtTar = document.getElementById('<%= txtModalTarifaSolicitada.ClientID %>');
                var spnBase = document.getElementById('spnModalCTHonBaseNuevo');
                var spnTot = document.getElementById('spnModalCTTotalNuevo');
                var spnDif = document.getElementById('spnModalCTDiferencia');
                if (!hfRec || !txtTar) return;
                var rec = parseFloat((hfRec.value || '0').replace(',', '.')) || 0;
                var tOrig = parseFloat((hfOrig.value || '0').replace(',', '.')) || 0;
                var iva = parseFloat((hfIva.value || '15').replace(',', '.'));
                var tNew = parseFloat((txtTar.value || '').trim().replace(',', '.'));
                var fmt = function (v) { return 'USD ' + Number(v || 0).toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); };
                if (isNaN(tNew) || tNew <= 0 || tNew > 100) {
                    if (spnBase) spnBase.textContent = fmt(0);
                    if (spnTot) spnTot.textContent = fmt(0);
                    if (spnDif) spnDif.textContent = fmt(0);
                    return;
                }
                var honOrig = Math.round((rec * tOrig / 100) * 100 + Number.EPSILON) / 100;
                var honNew = Math.round((rec * tNew / 100) * 100 + Number.EPSILON) / 100;
                var totNew = Math.round((honNew * (1 + iva / 100)) * 100 + Number.EPSILON) / 100;
                var dif = Math.round((honNew - honOrig) * 100 + Number.EPSILON) / 100;
                if (spnBase) spnBase.textContent = fmt(honNew);
                if (spnTot) spnTot.textContent = fmt(totNew);
                if (spnDif) {
                    spnDif.textContent = (dif >= 0 ? '+' : '') + fmt(dif) + ' (' + (tNew - tOrig >= 0 ? '+' : '') + (tNew - tOrig).toFixed(2) + ' pp)';
                    spnDif.style.color = dif < 0 ? '#b91c1c' : (dif > 0 ? '#047857' : '#0f172a');
                }
            }
            function validarModalCambioTarifa() {
                var txtTar = document.getElementById('<%= txtModalTarifaSolicitada.ClientID %>');
                var txtMot = document.getElementById('<%= txtModalMotivoCambioTarifa.ClientID %>');
                var hfOrig = document.getElementById('<%= hfModalCTTarifaOriginal.ClientID %>');
                if (!txtTar || !txtMot) return true;
                var raw = (txtTar.value || '').trim().replace(',', '.');
                var val = parseFloat(raw);
                var orig = hfOrig ? (parseFloat((hfOrig.value || '0').replace(',', '.')) || 0) : 0;
                if (raw === '' || isNaN(val) || val <= 0 || val > 100) {
                    alert('Ingrese una tarifa alternativa válida mayor a 0% y hasta 100%.');
                    txtTar.focus();
                    return false;
                }
                if (Math.abs(val - orig) < 0.0001) {
                    alert('La tarifa solicitada debe ser diferente a la tarifa calculada automáticamente (' + orig.toFixed(2) + '%).');
                    txtTar.focus();
                    return false;
                }
                var mot = (txtMot.value || '').trim();
                if (mot.length < 5) {
                    alert('Ingrese el motivo de la solicitud (mínimo 5 caracteres).');
                    txtMot.focus();
                    return false;
                }
                return true;
            }
            recalcularModalCambioTarifa();
        </script>
    </asp:Panel>
    <asp:Panel ID="pnlRenovacion" runat="server" Visible="false" CssClass="renovacion-confirmacion">
        <asp:Label ID="lblRenovacion" runat="server" />
        <ul><asp:Literal ID="litLoteRenovaciones" runat="server" /></ul>
        <asp:CheckBox ID="chkRenovacionAceptada" runat="server" CssClass="renovacion-aceptacion" Text="He revisado los datos y el cliente aceptó esta renovación." />
        <div class="renovacion-acciones">
            <asp:DropDownList ID="ddlAccionRenovacion" runat="server" aria-label="Acción de la venta para confirmación por lote">
                <asp:ListItem Value="NORMAL">Venta normal</asp:ListItem><asp:ListItem Value="PREANALISIS">PREANÁLISIS</asp:ListItem><asp:ListItem Value="PROCESAR">PROCESAR (sujeto a validaciones)</asp:ListItem>
            </asp:DropDownList>
            <asp:Button ID="btnGuardarBorradorRenovacion" runat="server" Text="Guardar borrador" OnClick="GuardarBorradorRenovacion_Click" CssClass="btn-modern btn-flow" />
            <asp:Button ID="btnConfirmarLoteRenovaciones" runat="server" Visible="false" Text="Confirmar y gestionar seleccionadas" OnClick="ConfirmarLoteRenovaciones_Click" CssClass="btn-modern btn-flow" OnClientClick="return confirm('¿Confirma la gestión de las renovaciones seleccionadas que estén preparadas y aceptadas?');" />
            <asp:HyperLink ID="lnkVolverRenovaciones" runat="server" NavigateUrl="~/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR" Text="Volver a Gestionar" />
        </div>
    </asp:Panel>
    <!-- Modal Popup: Confirmación de compra realizada exitosamente -->
    <div id="crmCompraExitosaModal" class="crm-modal-overlay" style="display:none; position:fixed; inset:0; z-index:13000; align-items:center; justify-content:center; padding:20px; background:rgba(15,23,42,.6); backdrop-filter:blur(4px);">
        <div style="background:#ffffff; border-radius:16px; box-shadow:0 25px 60px rgba(0,0,0,.25); width:min(600px, 95%); overflow:hidden;">
            <div style="display:flex; justify-content:space-between; align-items:flex-start; padding:18px 24px; background:#f0fdf4; border-bottom:1px solid #bbf7d0;">
                <div>
                    <span style="display:inline-block; font-size:.75rem; font-weight:700; color:#15803d; background:#dcfce7; border:1px solid #86efac; border-radius:999px; padding:3px 10px; margin-bottom:4px;">COMPRA REALIZADA</span>
                    <h3 style="margin:2px 0; color:#166534; font-size:1.3rem;">¡Transacción de recarga exitosa!</h3>
                    <p style="margin:0; color:#15803d; font-size:.85rem;">La recarga comercial ha sido enviada y registrada en Efact.</p>
                </div>
                <button type="button" onclick="crmCerrarCompraModal();" style="border:none; background:transparent; font-size:1.6rem; color:#64748b; cursor:pointer; line-height:1;" aria-label="Cerrar">&times;</button>
            </div>
            <div style="padding:20px; text-align:center;">
                <img id="crmImgCompraExitosa" src="" alt="Comprobante de compra" style="max-width:100%; max-height:260px; border-radius:8px; border:1px solid #cbd5e1; box-shadow:0 2px 6px rgba(0,0,0,.06);" />
                <p id="crmTxtCompraExitosa" style="margin-top:10px; font-size:.88rem; color:#475569;">Comprobante de compra generado por Efact.</p>
            </div>
            <div style="display:flex; justify-content:flex-end; gap:10px; padding:14px 20px; background:#f8fafc; border-top:1px solid #e2e8f0;">
                <button type="button" class="btn-modern btn-cancel" onclick="crmCerrarCompraModal();">Cerrar</button>
                <a id="crmLnkDescargarCompra" href="#" download="comprobante_compra_efact.svg" class="btn-modern btn-flow" style="text-decoration:none; display:inline-flex; align-items:center;">DESCARGAR COMPROBANTE</a>
            </div>
        </div>
    </div>
    <script type="text/javascript">
        function crmCerrarCompraModal() {
            var m = document.getElementById('crmCompraExitosaModal');
            if (m) m.style.display = 'none';
            if (window.AppGlobalLoader && typeof window.AppGlobalLoader.hide === 'function') window.AppGlobalLoader.hide();
        }
        function crmAbrirCompraModal(dataUrl, detalle) {
            var m = document.getElementById('crmCompraExitosaModal');
            var img = document.getElementById('crmImgCompraExitosa');
            var lnk = document.getElementById('crmLnkDescargarCompra');
            var txt = document.getElementById('crmTxtCompraExitosa');
            if (img && dataUrl) img.src = dataUrl;
            if (lnk && dataUrl) lnk.href = dataUrl;
            if (txt && detalle) txt.textContent = detalle;
            if (m) m.style.display = 'flex';
            if (window.AppGlobalLoader && typeof window.AppGlobalLoader.hide === 'function') window.AppGlobalLoader.hide();
        }
    </script>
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
    <script type="text/javascript">
        (function () {
            function validOptions(select) {
                return Array.prototype.filter.call(select.options, function (opt) {
                    var text = opt && opt.text ? opt.text.replace(/\s+/g, ' ').trim() : '';
                    if (!opt || !opt.value || !text || opt.style.display === 'none') {
                        return false;
                    }
                    return !/^selecc/i.test(text);
                });
            }

            function runPostback(select) {
                if (typeof select.onchange === 'function') {
                    select.onchange();
                    return;
                }
                var inline = select.getAttribute('onchange');
                if (inline) {
                    new Function(inline).call(select);
                    return;
                }
                if (window.__doPostBack) {
                    __doPostBack(select.name, '');
                }
            }

            function ensureHost(select, className) {
                var next = select.nextElementSibling;
                if (!next || next.className.indexOf(className) === -1) {
                    next = document.createElement('div');
                    next.className = className;
                    select.parentNode.insertBefore(next, select.nextSibling);
                }
                return next;
            }

            function renderChipRow(select, className) {
                if (!select) return;
                var options = validOptions(select);
                if (!options.length) return;
                select.classList.add('choice-source-hidden');
                var host = ensureHost(select, className);
                host.className = className + ' choice-chip-row';
                host.innerHTML = '';
                options.forEach(function (opt) {
                    var button = document.createElement('button');
                    button.type = 'button';
                    button.className = 'choice-chip' + (opt.selected ? ' is-active' : '');
                    button.textContent = opt.text;
                    button.onclick = function () {
                        if (select.id && select.id.indexOf('ddlCondiciones') !== -1 && opt.value === '1') {
                            var reqEl = document.querySelector("[id$='hdnRequiereAuthSinAnticipo']");
                            var estEl = document.querySelector("[id$='hdnEstadoSinAnticipo']");
                            if (reqEl && reqEl.value === '1') {
                                var est = estEl ? (estEl.value || 'NONE').toUpperCase() : 'NONE';
                                if (est === 'PENDIENTE') {
                                    alert('Ya existe una solicitud PENDIENTE de aprobación del Coordinador Comercial para esta venta. Debe esperar la respuesta antes de seleccionar SIN ANTICIPO.');
                                    return;
                                }
                                if (est !== 'APROBADA') {
                                    if (typeof window.abrirModalAutorizacionSinAnticipo === 'function') {
                                        window.abrirModalAutorizacionSinAnticipo();
                                    }
                                    return;
                                }
                            }
                        }
                        if (select.value === opt.value) return;
                        select.value = opt.value;
                        runPostback(select);
                    };
                    host.appendChild(button);
                });
            }

            function renderOptionPanel(select, className) {
                if (!select) return;
                var options = validOptions(select);
                if (!options.length) return;
                select.classList.add('choice-source-hidden');
                var host = ensureHost(select, className);
                host.className = className + ' choice-option-panel';
                host.innerHTML = '<div class="choice-option-list"></div>';
                var list = host.firstChild;
                options.forEach(function (opt) {
                    var row = document.createElement('button');
                    row.type = 'button';
                    row.className = 'choice-option' + (opt.selected ? ' is-active' : '');
                    row.textContent = opt.text;
                    row.onclick = function () {
                        if (select.value === opt.value) return;
                        select.value = opt.value;
                        runPostback(select);
                    };
                    list.appendChild(row);
                });
            }

            function initSalesChoiceUx() {
                renderChipRow(document.querySelector("[id$='ddlCondiciones']"), 'sales-condiciones-choices');
            }

            window.seleccionarAsesoriaContable = function (radio, valorTexto) {
                var container = radio.closest('.asesoria-contable-options') || radio.closest('.asesoria-options');
                if (container) {
                    container.querySelectorAll('.asesoria-option').forEach(function (el) {
                        el.style.borderColor = '#d8e6f3';
                        el.style.backgroundColor = '#fff';
                    });
                    radio.closest('.asesoria-option').style.borderColor = '#1557c0';
                    radio.closest('.asesoria-option').style.backgroundColor = '#f0f7ff';
                }
                // La selección describe el alcance; no debe sobrescribir el precio
                // ya acordado ni los importes precargados desde una cotización aprobada.
            };

            window.seleccionarAsesoria = function (radio, valorTexto) {
                try {
                    var container = radio.closest('.asesoria-options') || document;
                    container.querySelectorAll('.asesoria-option').forEach(function (el) {
                        el.style.borderColor = '#e0e0e0';
                        el.style.backgroundColor = '#fff';
                    });
                    var opcion = radio.closest('.asesoria-option');
                    if (opcion) {
                        opcion.style.borderColor = '#1976d2';
                        opcion.style.backgroundColor = '#f0f7ff';
                    }

                    var precio = 50;
                    var target = (valorTexto || '').trim().toLowerCase();
                    if (target.indexOf('intermedia') !== -1) precio = 100;
                    else if (target.indexOf('avanzada') !== -1) precio = 200;

                    // Sync ddlCotParam1
                    var ddl = document.querySelector("[id$='ddlCotParam1']");
                    if (ddl) {
                        for (var i = 0; i < ddl.options.length; i++) {
                            if (ddl.options[i].text.trim().toLowerCase().indexOf(target) !== -1) {
                                ddl.selectedIndex = i;
                                break;
                            }
                        }
                    }

                    // Update price
                    var txtPrecio = document.querySelector("[id$='txtValorSolicitar']");
                    if (txtPrecio && txtPrecio.readOnly) return;
                    if (txtPrecio) txtPrecio.value = precio;

                    // Read IVA %
                    var ddlIva = document.querySelector("[id$='ddlIva']");
                    var ivaPct = ddlIva ? parseFloat(ddlIva.value.replace(',', '.')) || 15 : 15;

                    // Calc
                    var valorIva = Math.round(precio * ivaPct) / 100;
                    var total = Math.round((precio + valorIva) * 100) / 100;

                    // Update DOM
                    var eIva = document.querySelector("[id$='lblValorIva']");
                    var eTotal = document.querySelector("[id$='lblTotal']");
                    var eSaldo = document.querySelector("[id$='lblSaldo']");
                    if (eIva) eIva.innerText = valorIva;
                    if (eTotal) eTotal.innerText = total;
                    if (eSaldo) eSaldo.innerText = total;

                    alert('Precio actualizado a: ' + precio + ' | Total: ' + total);
                } catch (ex) {
                    alert('Error en seleccionarAsesoria: ' + ex.message);
                }
            };

            window.renderReclamoIvaLayout = function () {
                var ddlServ = document.querySelector("[id$='ddlServicios']");
                var srv = ddlServ && ddlServ.selectedIndex >= 0 ? ddlServ.options[ddlServ.selectedIndex].text.trim().toUpperCase() : '';
                if (srv !== 'RECLAMO DE IVA NATURALES' && srv !== 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES') return;

                var layout = document.querySelector('.sales-service-layout');
                var detailsContainer = document.querySelector("[id$='asesoria-inputs-container']");
                var priceCard = document.querySelector('.price-summary-card');
                var reqPanel = document.querySelector("[id$='pnlRequisitos']");
                var pnlPeriodos = document.querySelector("[id$='pnlPeriodosContenedor']");
                var obligacionContable = document.querySelector("[id$='pnlObligacionContableIva']");
                var configCol = document.querySelector('.sales-service-config');
                var detailsCol = document.querySelector('.sales-service-details');

                if (configCol) {
                    configCol.style.setProperty('grid-column', '1 / -1', 'important');
                    if (pnlPeriodos) {
                        configCol.appendChild(pnlPeriodos);
                        if (obligacionContable) configCol.appendChild(obligacionContable);
                        pnlPeriodos.style.display = 'block';
                        pnlPeriodos.style.width = '100%';
                    }
                }

                if (layout) {
                    layout.style.setProperty('display', 'flex', 'important');
                    layout.style.setProperty('flex-direction', 'column', 'important');

                    if (detailsContainer) {
                        layout.appendChild(detailsContainer);
                        detailsContainer.style.setProperty('grid-column', '1 / -1', 'important');
                        detailsContainer.style.marginTop = "20px";
                    }
                    if (reqPanel) {
                        layout.appendChild(reqPanel);
                        reqPanel.style.marginTop = "20px";
                        reqPanel.style.width = "100%";
                    }
                    if (priceCard) {
                        layout.appendChild(priceCard);
                        priceCard.style.setProperty('grid-column', '1 / -1', 'important');
                        priceCard.style.marginTop = "20px";
                        priceCard.style.width = "100%";
                    }
                }

                if (detailsCol) {
                    detailsCol.style.display = 'none';
                }

                var divInicio = document.querySelector("[id$='divDevolucionFechaInicio']");
                if (divInicio) divInicio.style.setProperty('display', 'none', 'important');

                var divFin = document.querySelector("[id$='divDevolucionFechaFin']");
                if (divFin) divFin.style.setProperty('display', 'none', 'important');

                var pnlInfo = document.querySelector("[id$='pnlDevolucionInfo']");
                if (pnlInfo) pnlInfo.style.setProperty('display', 'none', 'important');

                var txtFechaEntrega = document.querySelector("[id$='txtFechaEntrega']");
                if (txtFechaEntrega && txtFechaEntrega.closest('.form-item')) {
                    txtFechaEntrega.closest('.form-item').style.display = 'none';
                }
            };

            window.renderReclamoRentaLayout = function () {
                var ddlServ = document.querySelector("[id$='ddlServicios']");
                var srv = ddlServ && ddlServ.selectedIndex >= 0 ? ddlServ.options[ddlServ.selectedIndex].text.trim().toUpperCase() : '';
                var esRenta = srv === 'RECLAMO DE RENTA NATURALES' || srv === 'RECLAMO RENTA NATURALES' ||
                              srv === 'RECLAMO DE RENTA EMPRESAS' || srv === 'RECLAMO RENTA EMPRESAS';
                if (!esRenta) return;

                try {
                    var layout = document.querySelector('.sales-service-layout');
                    var config = document.querySelector('.sales-service-config');
                    var detailsCol = document.querySelector('.sales-service-details');
                    var detailsContainer = document.querySelector("[id$='asesoria-inputs-container']");
                    var priceCard = document.querySelector('.price-summary-card');
                    var reqPanel = document.querySelector("[id$='pnlRequisitos']");
                    var divAnioFiscal = document.querySelector("[id$='divProyeccionAnioFiscal']");
                    var valorAproximado = document.querySelector("[id$='pnlValorAproximadoSolicitar']");

                    if (layout) {
                        layout.classList.toggle('renta-preanalisis', !!valorAproximado);
                        layout.style.setProperty('display', 'flex', 'important');
                        layout.style.setProperty('flex-direction', 'column', 'important');

                        if (detailsContainer) {
                            layout.appendChild(detailsContainer);
                            detailsContainer.style.setProperty('grid-column', '1 / -1', 'important');
                            detailsContainer.style.marginTop = "20px";
                        }
                        if (valorAproximado && divAnioFiscal) {
                            layout.appendChild(divAnioFiscal);
                            layout.appendChild(valorAproximado);
                        }
                        if (reqPanel) {
                            layout.appendChild(reqPanel);
                            reqPanel.style.marginTop = "20px";
                            reqPanel.style.width = "100%";
                        }
                        if (priceCard) {
                            layout.appendChild(priceCard);
                            priceCard.style.marginTop = "20px";
                            priceCard.style.width = "100%";
                        }
                    }

                    if (detailsCol) {
                        detailsCol.style.display = 'none';
                    }

                    var pnlInfo = document.querySelector("[id$='pnlDevolucionInfo']");
                    if (pnlInfo) pnlInfo.style.display = 'none';

                    var divEspec = document.querySelector("[id$='divEspecificaciones']");
                    if (divEspec) divEspec.style.display = 'none';

                    if (divAnioFiscal) {
                        divAnioFiscal.classList.add('renta-year-only');
                        var lbl = divAnioFiscal.querySelector('label');
                        if (lbl) lbl.innerHTML = 'A&ntilde;o de la Devoluci&oacute;n <span style="color:red;">*</span>';

                        var nextEl = divAnioFiscal.nextElementSibling;
                        if (nextEl && nextEl.tagName === 'TEXTAREA') {
                            nextEl.style.display = 'none';
                        }

                        divAnioFiscal.querySelectorAll('.RadPicker, .RadDatePicker, .rcTable, .RadInput, table').forEach(function (el) {
                            el.style.display = 'none';
                        });

                        // Selector de solo anios sin calendario
                        var esMultiRenta = divAnioFiscal.classList.contains('renta-year-only');
                        var selector = document.getElementById('pgFiscalYearSelect');
                        var multiBox = document.getElementById('pnlRentaMultiAnios');
                        var multiOpc = document.getElementById('divRentaAniosOpciones');
                        var multiRes = document.getElementById('lblRentaAniosResumen');
                        var hfPeriodos = document.getElementById('<%= hfRentaPeriodos.ClientID %>');
                        var fecha = window.$find && $find('<%= txtProyeccionAnioFiscal.ClientID %>');

                        if (esMultiRenta && multiBox && multiOpc && hfPeriodos) {
                            if (selector) selector.style.display = 'none';
                            if (fecha && fecha.get_element()) fecha.get_element().style.display = 'none';
                            multiBox.style.display = 'block';

                            var actualAnio = new Date().getFullYear();
                            var minAnio = actualAnio - 3;
                            var bloqueado = !!divAnioFiscal.getAttribute('data-ejercicio-confirmado');
                            var confirmadosAttr = divAnioFiscal.getAttribute('data-ejercicios-confirmados') || divAnioFiscal.getAttribute('data-ejercicio-confirmado') || '';
                            var inicialesRaw = (confirmadosAttr || hfPeriodos.value || '').split(',').map(function (x) { return parseInt(x.trim(), 10); }).filter(function (n) { return !isNaN(n) && n >= minAnio && n <= actualAnio; });
                            if (inicialesRaw.length === 0 && fecha && fecha.get_selectedDate()) {
                                var y = fecha.get_selectedDate().getFullYear();
                                if (y >= minAnio && y <= actualAnio) inicialesRaw.push(y);
                            }
                            var elegidosSet = {};
                            inicialesRaw.forEach(function (n) { elegidosSet[n] = true; });

                            var syncMulti = function () {
                                var lista = [];
                                multiOpc.querySelectorAll('input[type="checkbox"]').forEach(function (chk) {
                                    var card = chk.parentElement;
                                    if (card) card.classList.toggle('is-selected', chk.checked);
                                    if (chk.checked) {
                                        var val = parseInt(chk.value, 10);
                                        if (!isNaN(val) && lista.indexOf(val) === -1) lista.push(val);
                                    }
                                });
                                lista.sort(function (a, b) { return a - b; });
                                hfPeriodos.value = lista.join(',');
                                if (multiRes) {
                                    multiRes.textContent = lista.length > 0
                                        ? 'Períodos seleccionados (' + lista.length + '): ' + lista.join(', ')
                                        : 'Ningún período seleccionado.';
                                }
                                if (fecha) {
                                    if (lista.length > 0) fecha.set_selectedDate(new Date(lista[0], 0, 1));
                                    else fecha.clear();
                                }
                            };

                            multiOpc.innerHTML = '';
                            for (var a = actualAnio; a >= minAnio; a--) {
                                var lbl = document.createElement('label');
                                lbl.className = 'crm-renta-anio-card' + (elegidosSet[a] ? ' is-selected' : '') + (bloqueado ? ' is-disabled' : '');
                                var chk = document.createElement('input');
                                chk.type = 'checkbox';
                                chk.value = String(a);
                                chk.checked = !!elegidosSet[a];
                                chk.disabled = bloqueado;
                                chk.addEventListener('change', syncMulti);
                                lbl.appendChild(chk);
                                var spanTxt = document.createElement('span');
                                spanTxt.textContent = String(a);
                                lbl.appendChild(spanTxt);
                                multiOpc.appendChild(lbl);
                            }
                            syncMulti();
                        } else if (multiBox) {
                            multiBox.style.display = 'none';
                        }

                        if (!esMultiRenta && selector) {
                            selector.style.display = 'block';
                            if (selector.options.length <= 1) {
                                var actualAnio = new Date().getFullYear();
                                for (var anio = actualAnio + 1; anio >= 2015; anio--) {
                                    selector.add(new Option(String(anio), String(anio)));
                                }
                            }
                            if (fecha) {
                                var elegido = fecha.get_selectedDate();
                                if (elegido) {
                                    selector.value = String(elegido.getFullYear());
                                }
                                if (fecha.get_element()) {
                                    fecha.get_element().style.display = 'none';
                                }
                            }
                            var ejercicioConfirmado = divAnioFiscal.getAttribute('data-ejercicio-confirmado');
                            selector.disabled = !!ejercicioConfirmado;
                            if (ejercicioConfirmado) selector.value = ejercicioConfirmado;
                            selector.onchange = function () {
                                var f = window.$find && $find('<%= txtProyeccionAnioFiscal.ClientID %>');
                                if (f) {
                                    if (selector.value) f.set_selectedDate(new Date(Number(selector.value), 0, 1));
                                    else f.clear();
                                }
                            };

                            var syncAll = function () {
                                var s = document.getElementById('pgFiscalYearSelect');
                                var f = window.$find && $find('<%= txtProyeccionAnioFiscal.ClientID %>');
                                if (s && s.value && f) {
                                    f.set_selectedDate(new Date(Number(s.value), 0, 1));
                                }
                                var est = document.querySelector("[id$='txtValorSaldoFavorEstimado']");
                                var rec = document.querySelector("[id$='txtValorReclamo']");
                                if (est && rec && (!rec.value || rec.value === '0' || rec.value === '0.00' || rec.value === '')) {
                                    rec.value = est.value;
                                }
                            };
                            var txtEst = document.querySelector("[id$='txtValorSaldoFavorEstimado']");
                            var txtRec = document.querySelector("[id$='txtValorReclamo']");
                            if (txtEst && txtRec && !txtEst._syncAttached) {
                                var syncMonto = function () {
                                    if (!txtRec.value || txtRec.value === '0' || txtRec.value === '0.00' || txtRec.value === '') {
                                        txtRec.value = txtEst.value;
                                    }
                                };
                                ['input', 'change', 'blur'].forEach(function(ev) { txtEst.addEventListener(ev, syncMonto); });
                                txtEst._syncAttached = true;
                            }
                            if (txtEst && txtRec && !txtRec._syncSaldoEstimado) {
                                var copiarValorAEstimado = function () {
                                    txtEst.value = txtRec.value;
                                };
                                ['input', 'change', 'blur'].forEach(function(ev) { txtRec.addEventListener(ev, copiarValorAEstimado); });
                                txtRec._syncSaldoEstimado = true;
                            }
                            if (txtEst && txtRec && txtRec.value) {
                                txtEst.value = txtRec.value;
                            }
                            var btnPre = document.querySelector("[id$='btnPreanalisisDevolucion']");
                            if (btnPre && !btnPre._syncAttached) {
                                ['click', 'mousedown'].forEach(function(ev) { btnPre.addEventListener(ev, syncAll); });
                                btnPre._syncAttached = true;
                            }
                            var btnProc = document.querySelector("[id$='btnProcesarDevolucion']");
                            if (btnProc && !btnProc._syncAttached) {
                                ['click', 'mousedown'].forEach(function(ev) { btnProc.addEventListener(ev, syncAll); });
                                btnProc._syncAttached = true;
                            }
                            var btnFlow = document.querySelector("[id$='Button4']");
                            if (btnFlow && !btnFlow._syncAttached) {
                                ['click', 'mousedown'].forEach(function(ev) { btnFlow.addEventListener(ev, syncAll); });
                                btnFlow._syncAttached = true;
                            }
                        }
                    }
                    if (divAnioFiscal && priceCard && priceCard.parentNode) {
                        priceCard.parentNode.insertBefore(divAnioFiscal, priceCard);
                        divAnioFiscal.style.marginTop = "20px";
                        divAnioFiscal.style.width = "100%";
                    }
                } catch (err) {
                    console.error('Error in renderReclamoRentaLayout:', err);
                }
                if (window.restaurarDocumentosDevolucionPendientes) {
                    window.restaurarDocumentosDevolucionPendientes();
                }
            };

            window.renderReporteIngresosLayout = function () {
                var ddlServ = document.querySelector("[id$='ddlServicios']");
                var srv = ddlServ && ddlServ.selectedIndex >= 0 ? ddlServ.options[ddlServ.selectedIndex].text.trim().toUpperCase() : '';
                if (srv !== 'REPORTE DE INGRESOS Y EGRESOS' && srv !== 'REPORTE INGRESOS Y EGRESOS') return;

                var layout = document.querySelector('.sales-service-layout');
                var config = document.querySelector('.sales-service-config');
                var pnlDeclIva = document.querySelector("[id$='pnlDeclaracionIva']");
                var divAnioFiscal = document.querySelector("[id$='divProyeccionAnioFiscal']");
                var pnlPeriodos = document.querySelector("[id$='pnlPeriodosContenedor']");
                var details = document.querySelector('.sales-service-details');
                var priceCard = document.querySelector('.price-summary-card');
                var divEspecificaciones = document.querySelector("[id$='divEspecificaciones']");
                var pnlRequisitos = document.querySelector("[id$='pnlRequisitos']");

                if (layout) {
                    layout.style.setProperty('display', 'grid', 'important');
                    layout.style.setProperty('grid-template-columns', '55% 45%', 'important');
                    layout.style.gap = '25px';

                    var leftCol = document.getElementById('reporte-ingresos-left') || document.createElement('div');
                    leftCol.id = 'reporte-ingresos-left';
                    leftCol.style.display = 'flex';
                    leftCol.style.flexDirection = 'column';
                    leftCol.style.gap = '20px';
                    leftCol.style.gridColumn = '1';

                    var rightCol = document.getElementById('reporte-ingresos-right') || document.createElement('div');
                    rightCol.id = 'reporte-ingresos-right';
                    rightCol.style.display = 'flex';
                    rightCol.style.flexDirection = 'column';
                    rightCol.style.gap = '20px';
                    rightCol.style.gridColumn = '2';

                    if (!document.getElementById('reporte-ingresos-left')) {
                        layout.appendChild(leftCol);
                        layout.appendChild(rightCol);
                    }

                    if (config) {
                        config.style.setProperty('display', 'grid', 'important');
                        config.style.setProperty('grid-template-columns', '25% 45% auto', 'important');
                        config.style.setProperty('gap', '20px', 'important');
                        config.style.setProperty('align-items', 'start', 'important');
                        config.style.setProperty('width', '100%', 'important');

                        var formItems = config.querySelectorAll('.form-item');
                        formItems.forEach(function (fi) {
                            fi.style.setProperty('width', '100%', 'important');
                            fi.style.setProperty('max-width', '100%', 'important');
                        });

                        var selects = config.querySelectorAll('select, input[type="text"]');
                        selects.forEach(function (s) {
                            s.style.setProperty('width', '100%', 'important');
                            s.style.setProperty('max-width', '100%', 'important');
                            s.style.boxSizing = 'border-box';
                        });

                        leftCol.appendChild(config);

                        var ddlPer = document.querySelector("[id$='ddlPeriodicidad']");
                        if (ddlPer) {
                            ddlPer.style.display = 'none';

                            var infoPanel = document.getElementById('reporte-info-panel') || document.createElement('div');
                            infoPanel.id = 'reporte-info-panel';
                            infoPanel.className = 'crm-section';
                            infoPanel.style.padding = '20px';
                            infoPanel.style.background = '#fff';
                            infoPanel.style.borderRadius = '10px';
                            infoPanel.style.border = '1px solid #e2e8f0';

                            if (infoPanel.innerHTML === '') {
                                var hdrInfo = document.createElement('div');
                                hdrInfo.innerHTML = '<span style="color:#004b87; font-weight:bold; font-size:14px; text-transform:uppercase;">INFORMACIÓN DEL SERVICIO</span>';
                                hdrInfo.style.marginBottom = '20px';
                                infoPanel.appendChild(hdrInfo);

                                var infoGrid = document.createElement('div');
                                infoGrid.style.display = 'grid';
                                infoGrid.style.gridTemplateColumns = '3fr 2fr';
                                infoGrid.style.gap = '25px';

                                // Columna Izquierda: Periodicidad
                                var colPer = document.createElement('div');
                                var lblPer = document.createElement('div');
                                lblPer.innerHTML = '<span style="color:#004b87; font-weight:bold; font-size:12px;">PERIODICIDAD DEL REPORTE <span style="color:red;">*</span></span>';
                                lblPer.style.marginBottom = '10px';
                                colPer.appendChild(lblPer);

                                var cardsContainer = document.createElement('div');
                                cardsContainer.style.display = 'flex';
                                cardsContainer.style.gap = '10px';

                                var createCard = function (text, icon, desc) {
                                    var card = document.createElement('div');
                                    card.style.flex = '1';
                                    card.style.border = '1px solid #e2e8f0';
                                    card.style.borderRadius = '8px';
                                    card.style.padding = '15px 10px';
                                    card.style.textAlign = 'center';
                                    card.style.cursor = 'pointer';
                                    card.style.display = 'flex';
                                    card.style.flexDirection = 'column';
                                    card.style.alignItems = 'center';
                                    card.style.gap = '10px';

                                    var val = text.toUpperCase();
                                    for (var i = 0; i < ddlPer.options.length; i++) {
                                        if (ddlPer.options[i].text.trim().toUpperCase() === text.toUpperCase()) {
                                            val = ddlPer.options[i].value;
                                            break;
                                        }
                                    }

                                    var isSelected = (ddlPer.value === val);
                                    if (isSelected) {
                                        card.style.setProperty('border-color', '#004b87', 'important');
                                        card.style.setProperty('background', '#e3f2fd', 'important');
                                    }

                                    var topRow = document.createElement('div');
                                    topRow.style.display = 'flex';
                                    topRow.style.alignItems = 'center';
                                    topRow.style.gap = '8px';

                                    var radioIcon = document.createElement('i');
                                    radioIcon.className = isSelected ? 'fa fa-dot-circle-o' : 'fa fa-circle-o';
                                    radioIcon.style.color = isSelected ? '#004b87' : '#b0bec5';
                                    radioIcon.style.fontSize = '16px';

                                    var txtSpan = document.createElement('span');
                                    txtSpan.innerText = text;
                                    txtSpan.style.color = '#004b87';
                                    txtSpan.style.fontWeight = 'bold';
                                    txtSpan.style.fontSize = '13px';

                                    topRow.appendChild(radioIcon);
                                    topRow.appendChild(txtSpan);

                                    var midIcon = document.createElement('i');
                                    midIcon.className = icon;
                                    midIcon.style.color = isSelected ? '#004b87' : '#5c6bc0';
                                    midIcon.style.fontSize = '24px';

                                    var descSpan = document.createElement('div');
                                    descSpan.innerText = desc;
                                    descSpan.style.fontSize = '11px';
                                    descSpan.style.color = '#555';
                                    descSpan.style.lineHeight = '1.3';

                                    card.appendChild(topRow);
                                    card.appendChild(midIcon);
                                    card.appendChild(descSpan);

                                    card.onclick = function () {
                                        if (ddlPer.value !== val) {
                                            ddlPer.value = val;
                                            if (typeof __doPostBack === 'function') {
                                                __doPostBack(ddlPer.name, '');
                                            } else if (ddlPer.onchange) {
                                                ddlPer.onchange();
                                            }
                                        }
                                    };
                                    return card;
                                };

                                cardsContainer.appendChild(createCard('Mensual', 'fa fa-calendar', 'Se generará el servicio cada mes.'));
                                cardsContainer.appendChild(createCard('Semestral', 'fa fa-calendar-o', 'Se generará el servicio cada 6 meses.'));
                                cardsContainer.appendChild(createCard('Ocasional', 'fa fa-calendar-check-o', 'Servicio único para un periodo específico.'));

                                if (document.querySelector('.periodicidad-comercial')) {
                                    hdrInfo.style.display = 'none';
                                    colPer.style.display = 'none';
                                    infoGrid.style.gridTemplateColumns = '1fr';
                                }

                                colPer.appendChild(cardsContainer);
                                infoGrid.appendChild(colPer);

                                // Columna Derecha: Año Fiscal y Período a reportar
                                var colAnio = document.createElement('div');
                                colAnio.style.display = 'flex';
                                colAnio.style.flexDirection = 'column';
                                colAnio.style.gap = '20px';

                                var txtAnio = document.querySelector("[id$='txtAnioInicio']");
                                if (txtAnio) {
                                    var boxAnio = document.createElement('div');
                                    var lblA = document.createElement('div');
                                    lblA.innerHTML = '<span style="color:#004b87; font-weight:bold; font-size:12px;">AÑO FISCAL <span style="color:red;">*</span></span>';
                                    lblA.style.marginBottom = '8px';

                                    txtAnio.style.width = '100%';
                                    boxAnio.appendChild(lblA);
                                    boxAnio.appendChild(txtAnio);
                                    colAnio.appendChild(boxAnio);
                                }

                                var ddlM1 = document.querySelector("[id$='ddlMesInicio']");
                                var ddlM2 = document.querySelector("[id$='ddlMesFinal']");
                                if (ddlM1 && ddlM2) {
                                    var boxMeses = document.createElement('div');
                                    var lblM = document.createElement('div');
                                    lblM.innerHTML = '<span style="color:#004b87; font-weight:bold; font-size:12px;">PERÍODO A REPORTAR <span style="color:red;">*</span></span>';
                                    lblM.style.marginBottom = '8px';

                                    var ddlCont = document.createElement('div');
                                    ddlCont.style.display = 'flex';
                                    ddlCont.style.gap = '15px';

                                    ddlM1.style.flex = '1';
                                    ddlM2.style.flex = '1';

                                    ddlCont.appendChild(ddlM1);
                                    ddlCont.appendChild(ddlM2);

                                    boxMeses.appendChild(lblM);
                                    boxMeses.appendChild(ddlCont);
                                    colAnio.appendChild(boxMeses);
                                }

                                infoGrid.appendChild(colAnio);
                                infoPanel.appendChild(infoGrid);

                                // Ocultar el contenedor de periodos original ya que sacamos los campos
                                if (pnlPeriodos) {
                                    pnlPeriodos.style.display = 'none';
                                }
                            }
                            leftCol.appendChild(infoPanel);
                        }
                    }

                    var pnlRequisitos = document.querySelector("[id$='pnlRequisitos']");

                    if (details) {
                        details.style.width = '100%';
                        details.style.boxSizing = 'border-box';
                        details.style.overflow = 'hidden';
                        var txtDet = details.querySelector('textarea');
                        if (txtDet) {
                            txtDet.style.width = '100%';
                            txtDet.style.boxSizing = 'border-box';
                            txtDet.style.maxWidth = '100%';
                        }

                        leftCol.appendChild(details);
                    }

                    if (pnlRequisitos) {
                        pnlRequisitos.style.marginLeft = '0';
                        pnlRequisitos.style.marginRight = '0';
                        pnlRequisitos.style.width = '100%';
                        pnlRequisitos.style.boxSizing = 'border-box';

                        // Si queremos que Requisitos se muestre antes del detalle (como en la imagen):
                        leftCol.insertBefore(pnlRequisitos, details);
                    }

                    if (priceCard) {
                        // Cambiar a layout GRID de 3 columnas
                        priceCard.style.marginTop = '0';
                        priceCard.style.width = '100%';
                        priceCard.style.display = 'grid';
                        priceCard.style.gridTemplateColumns = 'repeat(3, 1fr)';
                        priceCard.style.gap = '15px';
                        priceCard.style.background = '#fff';
                        priceCard.style.border = '1px solid #e2e8f0';
                        priceCard.style.borderLeft = '1px solid #e2e8f0';

                        var rows = priceCard.querySelectorAll('.price-row');
                        rows.forEach(function (r) {
                            r.style.display = 'flex';
                            r.style.flexDirection = 'column';
                            r.style.alignItems = 'flex-start';
                            r.style.borderTop = 'none';
                            r.style.margin = '0';
                            r.style.padding = '0';
                            r.style.gap = '5px';

                            var lbl = r.querySelector('label');
                            if (lbl) {
                                lbl.style.fontSize = '12px';
                                lbl.style.fontWeight = 'bold';
                                lbl.style.color = '#004b87';

                                // Ajustar textos de los labels
                                var t = lbl.innerText.trim().toLowerCase();
                                if (t.indexOf('precio') >= 0) lbl.innerText = 'Precio de Servicio (USD)';
                                if (t.indexOf('descuento') >= 0) lbl.innerText = 'Descuento (%)';
                                if (t.indexOf('cargo extra') >= 0) lbl.innerText = 'Cargo extra (USD)';
                                if (t.indexOf('iva') >= 0) lbl.innerText = 'IVA (%)';
                                if (t.indexOf('total') >= 0) lbl.innerText = 'Total (USD)';
                                if (t.indexOf('anticipo') >= 0) lbl.innerText = 'Anticipo (USD)';
                                if (t.indexOf('saldo') >= 0) lbl.innerText = 'Saldo a Pagar (USD)';
                            }

                            var input = r.querySelector('input[type="text"], input[type="number"], select');
                            if (input) {
                                input.style.width = '100%';
                                input.style.boxSizing = 'border-box';
                            }
                        });

                        var crmPanelPrice = document.getElementById('reporte-price-panel') || document.createElement('div');
                        crmPanelPrice.id = 'reporte-price-panel';
                        crmPanelPrice.className = 'crm-section';
                        crmPanelPrice.style.padding = '15px';
                        crmPanelPrice.style.background = '#fff';
                        crmPanelPrice.style.borderRadius = '10px';
                        crmPanelPrice.style.border = '1px solid #e2e8f0';

                        var hdrPrice = document.createElement('div');
                        hdrPrice.innerHTML = '<i class="fa fa-money" style="color:#2a52be; margin-right:8px; font-size:16px;"></i><span style="color:#2a52be; font-weight:bold; font-size:14px; text-transform:uppercase;">BANDA DE PRECIOS</span>';
                        hdrPrice.style.marginBottom = '15px';
                        hdrPrice.style.paddingBottom = '10px';

                        if (crmPanelPrice.innerHTML === '') {
                            crmPanelPrice.appendChild(hdrPrice);
                            crmPanelPrice.appendChild(priceCard);
                        }

                        rightCol.appendChild(crmPanelPrice);
                    }

                    if (divEspecificaciones) {
                        divEspecificaciones.style.display = 'block';
                        var lblEsp = divEspecificaciones.querySelector('label');
                        if (lblEsp) lblEsp.innerHTML = 'Comentarios';
                        var txtEsp = divEspecificaciones.querySelector('textarea');
                        if (txtEsp) txtEsp.placeholder = 'Ingrese comentarios adicionales sobre este servicio (opcional)';

                        var crmPanel = document.getElementById('reporte-comments-panel') || document.createElement('div');
                        crmPanel.id = 'reporte-comments-panel';
                        crmPanel.className = 'crm-section';
                        crmPanel.style.padding = '15px';
                        crmPanel.style.background = '#fff';
                        crmPanel.style.borderRadius = '10px';
                        crmPanel.style.border = '1px solid #e2e8f0';

                        var hdrCom = document.createElement('div');
                        hdrCom.innerHTML = '<i class="fa fa-commenting-o" style="color:#2a52be; margin-right:8px; font-size:16px;"></i><span style="color:#2a52be; font-weight:bold; font-size:14px; text-transform:uppercase;">INFORMACIÓN ADICIONAL (OPCIONAL)</span>';
                        hdrCom.style.marginBottom = '15px';
                        hdrCom.style.paddingBottom = '10px';

                        if (crmPanel.innerHTML === '') {
                            crmPanel.appendChild(hdrCom);
                            crmPanel.appendChild(divEspecificaciones);
                        }

                        rightCol.appendChild(crmPanel);
                    }
                }
            };

            window.renderProyeccionAnioFiscalLayout = function () {
                var servicio = document.querySelector("[id$='ddlServicios']");
                if (!servicio || servicio.value !== '97') return;
                var campo = document.querySelector("[id$='divProyeccionAnioFiscal']");
                var condiciones = document.querySelector("[id$='pnlCondicionesPago']");
                if (campo && condiciones && condiciones.parentNode)
                    condiciones.parentNode.insertBefore(campo, condiciones.nextSibling);
                var selector = document.getElementById('pgFiscalYearSelect');
                var fecha = window.$find && $find('<%= txtProyeccionAnioFiscal.ClientID %>');
                if (!selector || !fecha) return;
                if (selector.options.length === 1) {
                    var primero = Math.max(2000, fecha.get_minDate().getFullYear());
                    var ultimo = Math.min(2100, fecha.get_maxDate().getFullYear());
                    for (var anio = ultimo; anio >= primero; anio--) selector.add(new Option(String(anio), String(anio)));
                }
                var elegido = fecha.get_selectedDate();
                selector.value = elegido ? String(elegido.getFullYear()) : '';
                selector.onchange = function () {
                    if (selector.value) fecha.set_selectedDate(new Date(Number(selector.value), 0, 1));
                    else fecha.clear();
                };
                fecha.get_element().style.display = 'none';
                selector.style.display = '';
            };

            window.renderDevolucionLayout = function () {
                var ddlServ = document.querySelector("[id$='ddlServicios']");
                var srv = ddlServ && ddlServ.selectedIndex >= 0 ? ddlServ.options[ddlServ.selectedIndex].text.trim().toUpperCase() : '';
                if (srv === 'RECLAMO DE IVA NATURALES' || srv === 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES' || srv === 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS' || srv === 'RECLAMO DE IVA EMPRESAS' || srv === 'RECLAMO DE RENTA NATURALES' || srv === 'RECLAMO RENTA NATURALES' || srv === 'RECLAMO DE RENTA EMPRESAS' || srv === 'RECLAMO RENTA EMPRESAS') return;

                var pnlInfo = document.querySelector("[id$='pnlDevolucionInfo']");
                var pnlAnio = document.querySelector("[id$='divProyeccionAnioFiscal']");
                var isDevolucion = (pnlInfo && pnlInfo.style.display !== 'none' && pnlInfo.style.visibility !== 'hidden');
                var isProyeccion = (pnlAnio && pnlAnio.style.display !== 'none' && pnlAnio.style.visibility !== 'hidden');

                if (!isDevolucion && !isProyeccion) return;

                var layout = document.querySelector('.sales-service-layout');
                var config = document.querySelector('.sales-service-config');
                var details = document.querySelector('.sales-service-details');
                var priceCard = document.querySelector('.price-summary-card');
                var reqPanel = document.querySelector("[id$='pnlRequisitos']");

                var servicioIvaEspecial = normText(srv);
                if (servicioIvaEspecial.indexOf('DEVOLUCION') >= 0 && servicioIvaEspecial.indexOf('IVA') >= 0 &&
                    (servicioIvaEspecial.indexOf('DISCAPACITADOS') >= 0 || servicioIvaEspecial.indexOf('TERCERA EDAD') >= 0)) {
                    if (details) details.classList.add('devolucion-iva-especial-layout');
                    var camposDetalle = details && details.querySelector('#asesoria-inputs-container');
                    var campo = function (selector) {
                        var control = camposDetalle && camposDetalle.querySelector(selector);
                        return control && control.closest('.form-item');
                    };
                    var fechaVenta = campo("[id$='txtFechaVenta']");
                    var vendedor = campo("[id$='lblVendedor']");
                    var fechaEntrega = campo("[id$='txtFechaEntrega']");
                    var detalle = campo("[id$='txtDetalle']");
                    var periodo = document.querySelector("[id$='pnlPeriodosContenedor']");
                    if (camposDetalle && fechaVenta && vendedor && fechaEntrega && detalle && periodo) {
                        vendedor.classList.add('devolucion-vendedor');
                        detalle.classList.add('devolucion-detalle');
                        camposDetalle.insertBefore(vendedor, fechaVenta);
                        camposDetalle.insertBefore(fechaEntrega, detalle);
                        camposDetalle.insertBefore(periodo, detalle);
                    }
                }

                if (layout && config && details) {
                    var d1 = document.querySelector("[id$='divDevolucionFechaInicio']");
                    var d2 = document.querySelector("[id$='divDevolucionFechaFin']");
                    if (d1 && d2) {
                        d1.style.setProperty('grid-column', 'span 2', 'important');
                        d2.style.setProperty('grid-column', 'span 2', 'important');
                    }

                    layout.style.setProperty('display', 'flex', 'important');
                    layout.style.setProperty('flex-direction', 'column', 'important');

                    layout.appendChild(details);

                    if (reqPanel) {
                        layout.appendChild(reqPanel);
                        reqPanel.style.marginTop = "20px";
                        reqPanel.style.width = "100%";
                    }

                    if (priceCard) {
                        layout.appendChild(priceCard);
                        priceCard.style.marginTop = "20px";
                        priceCard.style.width = "100%";
                    }
                }
            };

            window.renderFirmaElectronicaLayout = function () {
                var ddlServ = document.querySelector("[id$='ddlServicios']");
                var srv = ddlServ && ddlServ.selectedIndex >= 0 ? ddlServ.options[ddlServ.selectedIndex].text.trim().toUpperCase() : '';
                var pnlMsg = document.querySelector("[id$='pnlFirmaElectronicaMensaje']");
                var isFirma = (srv.indexOf('FIRMA') >= 0) || (pnlMsg && pnlMsg.style.display !== 'none' && pnlMsg.style.visibility !== 'hidden');

                if (!isFirma) return;

                var layout = document.querySelector('.sales-service-layout');
                var reqPanel = document.querySelector("[id$='pnlRequisitos']");
                var fePanel = document.querySelector(".fe-venta-container, [id$='pnlFirmaConfig']");

                if (layout && reqPanel) {
                    layout.appendChild(reqPanel);
                    reqPanel.style.setProperty('grid-column', '1 / -1', 'important');
                    reqPanel.style.setProperty('width', '100%', 'important');
                    reqPanel.style.setProperty('margin', '20px auto 0 auto', 'important');
                    reqPanel.style.setProperty('box-sizing', 'border-box', 'important');

                    if (fePanel) {
                        layout.appendChild(fePanel);
                        fePanel.style.setProperty('grid-column', '1 / -1', 'important');
                        fePanel.style.setProperty('width', '100%', 'important');
                        fePanel.style.setProperty('margin', '15px auto 25px auto', 'important');
                        fePanel.style.setProperty('box-sizing', 'border-box', 'important');
                    }
                }
            };

            window.renderAsesoriaLayout = function () {
                var pnl = document.querySelector("[id$='pnlAsesoriaUI']");
                if (!pnl || pnl.style.display === 'none' || pnl.style.visibility === 'hidden') return;

                var layout = document.querySelector('.sales-service-layout');
                var priceCard = document.querySelector('.price-summary-card');
                if (layout && priceCard) {
                    layout.parentNode.insertBefore(priceCard, layout.nextSibling);
                    priceCard.style.marginTop = "20px";
                    priceCard.style.width = "100%";
                }

                var detailsCol = document.querySelector('.sales-service-details');
                var infoPanel = document.querySelector("[id$='pnlInfoImportante']");
                var reqPanel = document.querySelector("[id$='pnlRequisitos']");
                var inputsContainer = document.getElementById('asesoria-inputs-container');

                if (detailsCol && inputsContainer && infoPanel) {
                    detailsCol.className = '';
                    pnl.appendChild(detailsCol);

                    pnl.style.setProperty('display', 'grid', 'important');
                    var columnasAsesoria = window.matchMedia('(max-width: 900px)').matches
                        ? '1fr'
                        : 'minmax(430px, 40%) minmax(0, 1fr)';
                    pnl.style.setProperty('grid-template-columns', columnasAsesoria, 'important');
                    pnl.style.setProperty('gap', '30px', 'important');
                    pnl.style.setProperty('width', '100%', 'important');
                    pnl.style.setProperty('align-items', 'start', 'important');
                    pnl.style.setProperty('border', 'none', 'important');
                    pnl.style.setProperty('padding', '0', 'important');
                    pnl.style.setProperty('background', 'transparent', 'important');
                    pnl.style.setProperty('box-shadow', 'none', 'important');
                    pnl.style.setProperty('grid-column', '1 / -1', 'important');

                    var formItem = pnl.querySelector('.form-item');
                    if (formItem) {
                        formItem.style.width = '100%';
                        formItem.style.border = '1px solid #e0e0e0';
                        formItem.style.padding = '15px';
                        formItem.style.borderRadius = '8px';
                        formItem.style.background = '#fff';
                        formItem.style.boxSizing = 'border-box';
                        formItem.style.margin = '0';
                    }

                    detailsCol.style.setProperty('display', 'flex', 'important');
                    detailsCol.style.setProperty('flex-direction', 'column', 'important');
                    detailsCol.style.setProperty('gap', '20px', 'important');
                    detailsCol.style.setProperty('width', '100%', 'important');
                    detailsCol.style.setProperty('margin', '0', 'important');
                    detailsCol.style.setProperty('padding', '0', 'important');
                    detailsCol.style.setProperty('border', 'none', 'important');
                    detailsCol.style.cssText += 'border: none !important; background: transparent !important; box-shadow: none !important;';

                    detailsCol.appendChild(infoPanel);

                    inputsContainer.style.width = '100%';
                    inputsContainer.style.display = 'block';
                    inputsContainer.style.margin = '0';
                    inputsContainer.style.padding = '0';
                    inputsContainer.style.cssText += 'border: none !important; background: transparent !important; box-shadow: none !important;';

                    var innerItems = inputsContainer.querySelectorAll('.form-item');
                    for (var j = 0; j < innerItems.length; j++) {
                        var item = innerItems[j];

                        var input = item.querySelector('textarea, input');
                        if (input) {
                            input.style.width = '100%';
                            input.style.maxWidth = '100%';
                            input.style.boxSizing = 'border-box';
                            input.style.display = 'block';
                            input.style.marginTop = '8px';
                        }
                    }

                    infoPanel.style.setProperty('width', '100%', 'important');
                    infoPanel.style.setProperty('margin', '0', 'important');
                    infoPanel.style.setProperty('position', 'static', 'important');
                    infoPanel.style.setProperty('box-sizing', 'border-box', 'important');

                    if (reqPanel) {
                        reqPanel.style.setProperty('display', 'none', 'important');
                        reqPanel.style.cssText += 'display: none !important;';
                    }
                    var pnlCot = document.querySelector("[id$='pnlCotizacionParametros']");
                    if (pnlCot) {
                        pnlCot.style.setProperty('display', 'none', 'important');
                        pnlCot.style.cssText += 'display: none !important;';
                    }
                    var emptyDivs = document.querySelectorAll('.service-parameter-panel:empty, .requirements-panel:empty');
                    emptyDivs.forEach(function (el) { el.style.setProperty('display', 'none', 'important'); });
                }

                var ddl = document.querySelector("[id$='ddlCotParam1']");
                if (ddl && ddl.selectedIndex >= 0) {
                    var val = ddl.options[ddl.selectedIndex].text;
                    var targetText = val.includes("Simple") ? "Simple" : (val.includes("Intermedia") ? "Intermedia" : (val.includes("Avanzada") ? "Avanzada" : ""));
                    if (targetText !== "") {
                        var labels = document.querySelectorAll('.asesoria-option');
                        for (var i = 0; i < labels.length; i++) {
                            if (labels[i].innerHTML.indexOf(targetText) > -1) {
                                var r = labels[i].querySelector('input[type="radio"]');
                                if (r) r.checked = true;
                                labels[i].style.borderColor = '#1976d2';
                                labels[i].style.backgroundColor = '#f0f7ff';
                            }
                        }
                    }
                }
            };

            window.renderReclamoIvaEmpresasLayout = function () {
                var ddlServ = document.querySelector("[id$='ddlServicios']");
                var srv = ddlServ && ddlServ.selectedIndex >= 0 ? ddlServ.options[ddlServ.selectedIndex].text.trim().toUpperCase() : '';
                var esReclamoEmpresarial = (srv.indexOf('RECLAMO') >= 0 || srv.indexOf('DEVOLUCION') >= 0 || srv.indexOf('DEVOLUCIÃ“N') >= 0) &&
                    (srv.indexOf('IVA') >= 0 || srv.indexOf('RENTA') >= 0) &&
                    (srv.indexOf('EMPRESA') >= 0 || srv.indexOf('SOCIEDAD') >= 0);
                if (!esReclamoEmpresarial) return;

                var reqPanel = document.querySelector("[id$='pnlRequisitos']");
                var layout = document.querySelector('.sales-service-layout');
                var details = document.querySelector('.sales-service-details');
                var priceCard = document.querySelector('.price-summary-card');
                var config = layout ? layout.querySelector('.sales-service-config') : null;
                if (!layout || !config || !details || !reqPanel || !priceCard ||
                    reqPanel.className.indexOf('requirements-panel--sociedad') < 0) return;

                layout.style.setProperty('display', 'grid', 'important');
                layout.style.setProperty('grid-template-columns', 'minmax(0, 2fr) minmax(300px, 1fr)', 'important');
                layout.style.setProperty('gap', '20px', 'important');

                layout.appendChild(details);
                layout.appendChild(reqPanel);
                layout.appendChild(priceCard);

                config.style.setProperty('grid-column', '1 / -1', 'important');
                config.style.setProperty('grid-row', '1', 'important');
                details.style.setProperty('display', 'block', 'important');
                details.style.setProperty('grid-column', '1', 'important');
                details.style.setProperty('grid-row', '2', 'important');
                reqPanel.style.setProperty('grid-column', '2', 'important');
                reqPanel.style.setProperty('grid-row', '2', 'important');
                reqPanel.style.setProperty('width', '100%', 'important');
                reqPanel.style.margin = '0';
                priceCard.style.setProperty('grid-column', '1 / -1', 'important');
                priceCard.style.setProperty('grid-row', '3', 'important');
                priceCard.style.marginTop = '0';
                priceCard.style.width = '100%';
            };

            window.configurarChecksReclamoIvaEmpresas = function () {
                var panel = document.querySelector("[id$='pnlRequisitos']");
                if (!panel) return;

                var checksSi = Array.prototype.slice.call(panel.querySelectorAll("input[id$='rdgSI']"));
                var checksNa = Array.prototype.slice.call(panel.querySelectorAll("input[id$='rdgNA']"));
                var confirmar = panel.querySelector("input[id$='chkConfirmarRequisitosSociedad']");
                if (!checksSi.length || !confirmar) return;

                var scrollKey = 'crm.reclamoIvaEmpresas.scrollY';
                function guardarScroll() {
                    try { sessionStorage.setItem(scrollKey, String(window.pageYOffset || document.documentElement.scrollTop || 0)); } catch (e) { }
                }
                function restaurarScroll() {
                    try {
                        var y = sessionStorage.getItem(scrollKey);
                        if (y !== null) {
                            window.setTimeout(function () { window.scrollTo(0, parseInt(y, 10) || 0); }, 0);
                            sessionStorage.removeItem(scrollKey);
                        }
                    } catch (e) { }
                }

                var isUpdating = false;
                function actualizarConfirmacion() {
                    if (isUpdating) return;
                    var todos = true;
                    for (var i = 0; i < checksSi.length; i++) {
                        if (!checksSi[i].checked) {
                            todos = false;
                            break;
                        }
                    }
                    if (confirmar.checked !== todos) {
                        confirmar.checked = todos;
                    }
                }
                checksSi.concat(checksNa).forEach(function (check) {
                    if (check) {
                        check.addEventListener('mousedown', guardarScroll, true);
                        check.addEventListener('change', actualizarConfirmacion);
                    }
                });
                function aplicarConfirmacion() {
                    guardarScroll();
                    var estado = confirmar.checked;

                    isUpdating = true;

                    var findDecorator = function (el) {
                        if (!el) return null;
                        if (el.parentNode && typeof el.parentNode.className === 'string' && el.parentNode.className.indexOf('rfdRadio') > -1) return el.parentNode;
                        if (el.previousElementSibling && typeof el.previousElementSibling.className === 'string' && el.previousElementSibling.className.indexOf('rfdRadio') > -1) return el.previousElementSibling;
                        if (el.nextElementSibling && typeof el.nextElementSibling.className === 'string' && el.nextElementSibling.className.indexOf('rfdRadio') > -1) return el.nextElementSibling;
                        return null;
                    };

                    checksSi.forEach(function (check, index) {
                        var naCheck = checksNa[index];
                        var siDec = findDecorator(check);
                        var naDec = findDecorator(naCheck);

                        if (estado) {
                            if (!check.checked) check.click();
                            if (naCheck) naCheck.checked = false;

                            if (siDec) { siDec.classList.remove('rfdRadioUnchecked'); siDec.classList.add('rfdRadioChecked'); }
                            if (naDec) { naDec.classList.remove('rfdRadioChecked'); naDec.classList.add('rfdRadioUnchecked'); }
                        } else {
                            check.checked = false;
                            if (naCheck && !naCheck.checked) naCheck.click();

                            if (siDec) { siDec.classList.remove('rfdRadioChecked'); siDec.classList.add('rfdRadioUnchecked'); }
                            if (naDec) { naDec.classList.remove('rfdRadioUnchecked'); naDec.classList.add('rfdRadioChecked'); }
                        }

                    });

                    isUpdating = false;

                    actualizarConfirmacion();
                }

                confirmar.addEventListener('mousedown', guardarScroll, true);
                confirmar.addEventListener('change', aplicarConfirmacion);
                confirmar.addEventListener('click', function () {
                    window.setTimeout(aplicarConfirmacion, 0);
                });
                if (confirmar.parentNode) {
                    confirmar.parentNode.addEventListener('click', function () {
                        window.setTimeout(aplicarConfirmacion, 0);
                    });
                }
                actualizarConfirmacion();
                restaurarScroll();
            };

            window.renderPosicionInformacionServicio = function () {
                if (window.actualizarIndicadoresDocumentosDevolucion) {
                    window.actualizarIndicadoresDocumentosDevolucion();
                }
                var servicio = document.querySelector("[id$='ddlServicios']");
                var informacion = document.querySelector("[id$='pnlContabilidadVentasPanel']");
                if (!servicio || !informacion || !informacion.querySelector('.periodicidad-comercial')) return;

                if (servicio.value === '51') {
                    var configuracion = informacion.closest('.sales-service-config');
                    if (configuracion && configuracion.querySelector("[id$='pnlCotizacionParametros']") &&
                        configuracion.querySelector("[id$='pnlPeriodosContenedor']")) {
                        configuracion.classList.add('sales-service-config--anexo-gastos');
                    }
                }

                if (<%= (Request.QueryString["modo"] ?? "").ToUpperInvariant().Contains("DEVOLUCION") ? "true" : "false" %>) {
                    var datosPago = document.querySelector("[id$='pnlDatosComprobante']") ||
                        document.querySelector("[id$='pnlCondicionesPago']");
                    if (datosPago && datosPago.parentNode) {
                        informacion.classList.add('contabilidad-ventas-panel--devoluciones');
                        datosPago.parentNode.insertBefore(informacion, datosPago.nextSibling);
                    }
                }
            };

            window.hideBlueBoxForPrescripcion = function () {
                var ddlServ = document.querySelector("[id$='ddlServicios']");
                var srv = ddlServ && ddlServ.selectedIndex >= 0 ? ddlServ.options[ddlServ.selectedIndex].text.trim().toUpperCase() : '';
                if (srv === 'SOLICITUD DE PRESCRIPCION') {
                    var pnl = document.querySelector("[id$='pnlPeriodosContenedor']");
                    if (pnl) {
                        pnl.style.setProperty('display', 'none', 'important');
                    }
                }
            };

            window.aplicarVistaContratoLegal = function () {
                var ddlLinea = document.querySelector("[id$='ddlServicioLinea']");
                var ddlServicio = document.querySelector("[id$='ddlServicios']");
                var panel = document.querySelector("[id$='pnlRequisitos']");
                if (!ddlLinea || !ddlServicio || !panel) return;

                var linea = ddlLinea.selectedIndex >= 0 ? normText(ddlLinea.options[ddlLinea.selectedIndex].text) : '';
                var servicio = ddlServicio.selectedIndex >= 0 ? normText(ddlServicio.options[ddlServicio.selectedIndex].text) : '';
                panel.classList.toggle('legal-contract-requirements', linea.indexOf('LEGAL') >= 0 && servicio.indexOf('CONTRATO') >= 0);
            };

            window.actualizarOtroBancoPago = function () {
                var banco = document.getElementById('<%= ddlBancoPago.ClientID %>');
                var otro = document.getElementById('otroBancoPago');
                if (banco && otro)
                    otro.style.display = banco.value === 'OTRO' ? 'block' : 'none';
            };

            // Helper normalization function (removes accents and converts to uppercase)
            function normText(str) {
                if (!str) return '';
                return str.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toUpperCase().trim();
            }

            // Detecta modo: VENTAS o COTIZACIONES
            function esModoVenta() {
                var qs = (window.location.search || '').toUpperCase();
                return qs.indexOf('COT') === -1;
            }

            if (window.Sys && Sys.Application) {
                Sys.Application.add_load(initSalesChoiceUx);
                Sys.Application.add_load(window.renderAsesoriaLayout);
                Sys.Application.add_load(window.renderDevolucionLayout);
                Sys.Application.add_load(window.renderProyeccionAnioFiscalLayout);
                Sys.Application.add_load(window.renderReclamoIvaLayout);
                Sys.Application.add_load(window.renderReclamoRentaLayout);
                Sys.Application.add_load(window.renderReporteIngresosLayout);
                Sys.Application.add_load(window.renderFirmaElectronicaLayout);
                Sys.Application.add_load(window.renderReclamoIvaEmpresasLayout);
                Sys.Application.add_load(window.configurarChecksReclamoIvaEmpresas);
                Sys.Application.add_load(window.aplicarVistaContratoLegal);
                Sys.Application.add_load(window.actualizarOtroBancoPago);
                Sys.Application.add_load(window.hideBlueBoxForPrescripcion);
                Sys.Application.add_load(window.renderPosicionInformacionServicio);
            } else {
                document.addEventListener('DOMContentLoaded', initSalesChoiceUx);
                document.addEventListener('DOMContentLoaded', window.renderAsesoriaLayout);
                document.addEventListener('DOMContentLoaded', window.renderDevolucionLayout);
                document.addEventListener('DOMContentLoaded', window.renderProyeccionAnioFiscalLayout);
                document.addEventListener('DOMContentLoaded', window.renderReclamoIvaLayout);
                document.addEventListener('DOMContentLoaded', window.renderReclamoRentaLayout);
                document.addEventListener('DOMContentLoaded', window.renderReporteIngresosLayout);
                document.addEventListener('DOMContentLoaded', window.renderFirmaElectronicaLayout);
                document.addEventListener('DOMContentLoaded', window.renderReclamoIvaEmpresasLayout);
                document.addEventListener('DOMContentLoaded', window.configurarChecksReclamoIvaEmpresas);
                document.addEventListener('DOMContentLoaded', window.aplicarVistaContratoLegal);
                document.addEventListener('DOMContentLoaded', window.actualizarOtroBancoPago);
                document.addEventListener('DOMContentLoaded', window.hideBlueBoxForPrescripcion);
                document.addEventListener('DOMContentLoaded', window.renderPosicionInformacionServicio);
            }
        })();
    </script>
    <script type="text/javascript">
        window.seleccionarAsesoria = function (radio, valorTexto) {
            try {
                var allOpts = document.querySelectorAll('#<%= pnlAsesoriaUI.ClientID %> .asesoria-option');
                for (var k = 0; k < allOpts.length; k++) {
                    allOpts[k].style.borderColor = '#e0e0e0';
                    allOpts[k].style.backgroundColor = '#fff';
                }
                var opcion = radio.closest('.asesoria-option');
                if (opcion) {
                    opcion.style.borderColor = '#1976d2';
                    opcion.style.backgroundColor = '#f0f7ff';
                }

                var precio = 50;
                var t = (valorTexto || '').trim().toLowerCase();
                if (t.indexOf('intermedia') !== -1) precio = 100;
                else if (t.indexOf('avanzada') !== -1) precio = 200;

                var ddl = document.getElementById('<%= ddlCotParam1.ClientID %>');
                if (ddl) {
                    for (var i = 0; i < ddl.options.length; i++) {
                        if (ddl.options[i].text.trim().toLowerCase().indexOf(t) !== -1) {
                            ddl.selectedIndex = i;
                            break;
                        }
                    }
                }

                var txtPrecio = document.getElementById('<%= txtValorSolicitar.ClientID %>');
                if (txtPrecio && txtPrecio.readOnly) return;
                if (txtPrecio) txtPrecio.value = precio;

                var ddlIva = document.getElementById('<%= ddlIva.ClientID %>');
                var ivaPct = 15;
                if (ddlIva) {
                    var v = parseFloat(ddlIva.value.replace(',', '.'));
                    if (!isNaN(v)) ivaPct = v;
                }

                var valorIva = Math.round(precio * ivaPct) / 100;
                var total = Math.round((precio + valorIva) * 100) / 100;

                var eIva = document.getElementById('<%= lblValorIva.ClientID %>');
                var eTotal = document.getElementById('<%= lblTotal.ClientID %>');
                var eSaldo = document.getElementById('<%= lblSaldo.ClientID %>');
                if (eIva) eIva.innerText = valorIva;
                if (eTotal) eTotal.innerText = total;
                if (eSaldo) eSaldo.innerText = total;
            } catch (ex) {
                alert('Error: ' + ex.message);
            }
        };

        (function () {
            function actualizarStepperVentaNuevo() {
                var root = document.querySelector('.gtv-redesign');
                if (!root) return;
                var stepper = root.querySelector('.crm-stepper');
                if (!stepper) return;
                var items = stepper.querySelectorAll('.crm-stage-item');
                if (items.length < 4) return;

                var hasClient = !!root.querySelector('.RadAutoCompleteBox .racToken');
                var ddlServ = document.getElementById('<%= ddlServicios.ClientID %>');
                var hasService = !!(ddlServ && ddlServ.selectedIndex > 0 && ddlServ.value);
                var txtPrecio = document.getElementById('<%= txtValorSolicitar.ClientID %>');
                var precioVal = txtPrecio ? parseFloat((txtPrecio.value || '').replace(',', '.')) : 0;
                var hasValues = !isNaN(precioVal) && precioVal > 0;
                var ddlCond = document.getElementById('<%= ddlCondiciones.ClientID %>');
                var hasCobranza = !!(ddlCond && ddlCond.selectedIndex > 0 && ddlCond.value);

                var done = [hasClient, hasClient && hasService, hasClient && hasService && hasValues, hasClient && hasService && hasValues && hasCobranza];
                var activeIndex = done.indexOf(false);
                if (activeIndex === -1) activeIndex = 3;

                stepper.classList.add('gtv-stepper-ready');
                for (var i = 0; i < 4; i++) {
                    items[i].classList.toggle('is-completed', done[i]);
                    items[i].classList.toggle('is-active', !done[i] && i === activeIndex);
                    if (i === activeIndex) items[i].setAttribute('aria-current', 'step');
                    else items[i].removeAttribute('aria-current');
                }
            }

            function asegurarCalendariosDetalleServicio() {
                var ids = ['<%= txtFechaVenta.ClientID %>', '<%= txtFechaEntrega.ClientID %>'];
                ids.forEach(function (id) {
                    var picker = window.$find ? window.$find(id) : null;
                    if (picker) {
                        if (typeof picker.set_enabled === 'function') picker.set_enabled(true);
                        var dateInput = typeof picker.get_dateInput === 'function' ? picker.get_dateInput() : null;
                        if (dateInput) {
                            if (typeof dateInput.set_enabled === 'function') dateInput.set_enabled(true);
                            if (typeof dateInput.set_readOnly === 'function') dateInput.set_readOnly(false);
                        }
                        var popupBtn = typeof picker.get_popupButton === 'function' ? picker.get_popupButton() : null;
                        if (popupBtn) {
                            popupBtn.style.display = '';
                            popupBtn.style.visibility = 'visible';
                        }
                    }

                    var wrapper = document.getElementById(id + '_wrapper');
                    if (!wrapper) return;
                    var textInput = wrapper.querySelector('input.riTextBox');
                    if (textInput) {
                        textInput.removeAttribute('readonly');
                        textInput.removeAttribute('disabled');
                        if (!textInput.getAttribute('data-gtv-cal-bound')) {
                            textInput.setAttribute('data-gtv-cal-bound', '1');
                            textInput.addEventListener('click', function () {
                                var p = window.$find ? window.$find(id) : null;
                                if (p && typeof p.showPopup === 'function') {
                                    var visible = typeof p.isPopupVisible === 'function' ? p.isPopupVisible() : false;
                                    if (!visible) p.showPopup();
                                }
                            });
                        }
                    }
                });
            }

            function inicializarMejorasVisualesVenta() {
                actualizarStepperVentaNuevo();
                asegurarCalendariosDetalleServicio();
            }

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', inicializarMejorasVisualesVenta);
            } else {
                inicializarMejorasVisualesVenta();
            }
            if (window.Sys && Sys.Application) {
                Sys.Application.add_load(inicializarMejorasVisualesVenta);
            }
        })();
    </script>

    <div id="modalAutorizacionSinAnticipo" style="display:none;position:fixed;inset:0;background:rgba(15,23,42,0.58);z-index:10050;align-items:center;justify-content:center;padding:16px;">
        <div style="background:#fff;border-radius:12px;max-width:480px;width:100%;box-shadow:0 20px 50px rgba(15,23,42,0.28);overflow:hidden;border:1px solid #cbd5e1;">
            <div style="background:#0f3a60;color:#fff;padding:14px 18px;font-weight:800;font-size:14px;letter-spacing:.02em;">
                AUTORIZACIÓN PARA VENTA SIN ANTICIPO
            </div>
            <div style="padding:18px;color:#1e293b;font-size:13.5px;line-height:1.5;">
                <p style="margin:0 0 10px;">Las ventas de este servicio requieren autorización del Coordinador Comercial para poder registrarse sin anticipo.</p>
                <p style="margin:0 0 12px;font-weight:700;color:#0f3a60;">¿Desea solicitar autorización al Coordinador Comercial?</p>
                <label for="txtMotivoSinAnticipoModal" style="display:block;font-size:12px;font-weight:700;color:#475569;margin-bottom:5px;">Motivo de la solicitud (opcional)</label>
                <textarea id="txtMotivoSinAnticipoModal" rows="3" maxlength="400" style="width:100%;box-sizing:border-box;border:1px solid #cbd5e1;border-radius:8px;padding:8px 10px;font-size:13px;resize:vertical;" placeholder="Ingrese una breve justificación para el Coordinador Comercial..."></textarea>
            </div>
            <div style="padding:12px 18px;background:#f8fafc;border-top:1px solid #e2e8f0;display:flex;justify-content:flex-end;gap:10px;">
                <button type="button" onclick="cerrarModalAutorizacionSinAnticipo()" style="background:#fff;border:1px solid #cbd5e1;color:#334155;padding:8px 14px;border-radius:8px;font-weight:700;font-size:12.5px;cursor:pointer;">CANCELAR</button>
                <button type="button" onclick="confirmarSolicitudSinAnticipo()" style="background:#1557c0;border:1px solid #1557c0;color:#fff;padding:8px 14px;border-radius:8px;font-weight:700;font-size:12.5px;cursor:pointer;">SOLICITAR AUTORIZACIÓN</button>
            </div>
        </div>
    </div>
    <script type="text/javascript">
        window.abrirModalAutorizacionSinAnticipo = function () {
            var modal = document.getElementById('modalAutorizacionSinAnticipo');
            var txt = document.getElementById('txtMotivoSinAnticipoModal');
            if (txt) txt.value = '';
            if (modal) modal.style.display = 'flex';
        };
        window.cerrarModalAutorizacionSinAnticipo = function () {
            var modal = document.getElementById('modalAutorizacionSinAnticipo');
            if (modal) modal.style.display = 'none';
        };
        window.confirmarSolicitudSinAnticipo = function () {
            var txt = document.getElementById('txtMotivoSinAnticipoModal');
            var hdn = document.querySelector("[id$='hdnMotivoSinAnticipo']");
            if (hdn) hdn.value = txt ? (txt.value || '').trim() : '';
            cerrarModalAutorizacionSinAnticipo();
            var btn = document.querySelector("[id$='btnSolicitarSinAnticipo']");
            if (btn) btn.click();
        };
    </script>
</asp:Content>
