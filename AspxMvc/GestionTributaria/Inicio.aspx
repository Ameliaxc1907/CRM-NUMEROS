<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Inicio.aspx.cs" Inherits="AspxMvc.GestionTributaria.Inicio1" %>

<%@ Register Src="~/Controls/BorradoresDeclaracionPanel.ascx" TagPrefix="uc" TagName="BorradoresDeclaracion" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        /* Custom Tab wizard styling */
        .step-wizard-container {
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #ffffff;
            padding: 20px;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            margin-bottom: 25px;
            box-shadow: 0 1px 3px rgba(0,0,0,0.02);
        }

        .wizard-step {
            display: flex;
            align-items: center;
            gap: 12px;
            cursor: pointer;
            transition: all 0.25s ease;
            text-decoration: none !important;
        }

            .wizard-step:hover {
                opacity: 1 !important;
            }

        .btn-help-link {
            background: transparent;
            border: 1px solid #cbd5e0;
            border-radius: 20px;
            padding: 6px 18px;
            font-size: 0.8rem;
            font-weight: 600;
            color: #4a5568;
            cursor: pointer;
            transition: all 0.2s ease;
        }

            .btn-help-link:hover {
                background: #f7fafc;
                border-color: #a0aec0;
                color: #2d3748;
            }
    </style>
    <script type="text/javascript">
        function selectTab(index) {
            var tabStrip = $find("<%= RadTabStrip1.ClientID %>");
            if (tabStrip) {
                var tab = tabStrip.get_tabs().getTab(index);
                if (tab) {
                    tab.click();
                }
            }
        }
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

        /* Ajuste para pantallas pequeñas */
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

        .sri-card {
            margin: 0 auto 20px auto;
            padding: 20px 24px;
            background: #ffffff;
            border: 1px solid #dbe7f0;
            border-radius: 14px;
            box-shadow: 0 8px 24px rgba(15, 23, 42, 0.05);
        }

        .sri-card-wide {
            width: calc(100% - 20px);
            max-width: 1750px;
        }

        .sri-title {
            margin: 0 0 6px 0;
            font-size: 1.15rem;
            font-weight: 800;
            color: #163447;
        }

        .sri-copy {
            margin: 0 0 16px 0;
            color: #64748b;
            font-size: 0.82rem;
        }

        .sri-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 14px;
            align-items: end;
        }

        .sri-actions {
            display: flex;
            align-items: center;
            gap: 10px;
            margin-top: 14px;
            flex-wrap: wrap;
        }

        .sri-button {
            border: 0;
            border-radius: 8px;
            padding: 10px 18px;
            background: #1d6788;
            color: #fff;
            font-weight: 700;
            cursor: pointer;
        }

        .sri-message {
            display: block;
            margin-top: 10px;
            color: #b91c1c;
            font-size: 0.82rem;
            font-weight: 600;
        }

        .sri-results {
            margin-top: 16px;
            overflow-x: hidden;
        }

        .sri-table {
            width: 100%;
            border-collapse: collapse;
            table-layout: fixed;
            font-size: 0.76rem;
        }

            .sri-table th,
            .sri-table td {
                padding: 8px 8px;
                border-bottom: 1px solid #e5edf4;
                text-align: left;
                vertical-align: top;
                white-space: normal;
                overflow-wrap: anywhere;
                word-break: break-word;
            }

            .sri-table th {
                background: #f8fbfd;
                color: #355064;
                font-size: 0.72rem;
                text-transform: uppercase;
            }

        .sri-table {
            width: 100%;
            border-collapse: separate;
            border-spacing: 0 14px;
            table-layout: fixed;
        }

            .sri-table > tbody > tr > td {
                width: 100% !important;
                padding: 0;
                border-bottom: none;
            }

        .sri-cell-stack {
            display: flex;
            flex-direction: column;
            gap: 6px;
        }

        .sri-cell-caption {
            display: block;
            font-size: 0.68rem;
            font-weight: 700;
            color: #5b7082;
            text-transform: uppercase;
        }

        .sri-cell-value {
            display: block;
            font-weight: 600;
            color: #1f3342;
        }

        .sri-cell-inline {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
        }

            .sri-cell-inline .sri-cell-value {
                text-align: right;
                min-width: 70px;
            }

        .sri-doc-card {
            border: 1px solid #d7e4ec;
            border-radius: 14px;
            overflow: hidden;
            background: #ffffff;
            box-shadow: 0 10px 24px rgba(15, 23, 42, 0.05);
        }

        .sri-table > tbody > tr:nth-child(odd) .sri-doc-card {
            border-color: #bcd6ea;
            background: #f6fbff;
        }

        .sri-table > tbody > tr:nth-child(odd) .sri-doc-head-cell {
            background: #dfeef9;
        }

        .sri-table > tbody > tr:nth-child(odd) .sri-doc-line-label {
            background: #eef7fd;
        }

        .sri-table > tbody > tr:nth-child(odd) .sri-doc-value-cell.selector,
        .sri-table > tbody > tr:nth-child(odd) .sri-doc-line-activity .sri-doc-line-value {
            background: #eef8ff;
        }

        .sri-table > tbody > tr:nth-child(even) .sri-doc-card {
            border-color: #c8dfc4;
            background: #f7fcf5;
        }

        .sri-table > tbody > tr:nth-child(even) .sri-doc-head-cell {
            background: #e3f3df;
        }

        .sri-table > tbody > tr:nth-child(even) .sri-doc-line-label {
            background: #f0f9ec;
        }

        .sri-table > tbody > tr:nth-child(even) .sri-doc-value-cell.selector,
        .sri-table > tbody > tr:nth-child(even) .sri-doc-line-activity .sri-doc-line-value {
            background: #eff9eb;
        }

        .sri-doc-grid {
            display: grid;
            grid-template-columns: 1.4fr 3.7fr 1.4fr 1.9fr 1.5fr 1fr 1fr 1fr 1fr 0.9fr 1fr;
        }

        .sri-doc-head-cell {
            padding: 8px 6px;
            background: #edf4f8;
            border-right: 1px solid #d7e4ec;
            color: #375267;
            font-size: 0.7rem;
            font-weight: 800;
            text-transform: uppercase;
            text-align: center;
        }

            .sri-doc-head-cell:last-child {
                border-right: none;
            }

        .sri-doc-value-cell {
            padding: 10px 6px;
            border-top: 1px solid #d7e4ec;
            border-right: 1px solid #edf2f7;
            color: #123246;
            font-size: 0.8rem;
            font-weight: 400;
            display: flex;
            align-items: center;
            justify-content: center;
            text-align: center;
            min-height: 52px;
        }

            .sri-doc-value-cell:last-child {
                border-right: none;
            }

            .sri-doc-value-cell.align-left {
                justify-content: flex-start;
                text-align: left;
            }

            .sri-doc-value-cell.money {
                justify-content: flex-end;
                text-align: right;
                font-weight: 400;
            }

            .sri-doc-value-cell.selector {
                background: #f2faed;
            }

        .sri-doc-line {
            display: grid;
            grid-template-columns: 135px 1fr;
            border-top: 1px solid #d7e4ec;
        }

        .sri-doc-line-label {
            padding: 10px 12px;
            background: #f8fbfd;
            color: #355064;
            font-size: 0.75rem;
            font-weight: 800;
            text-transform: uppercase;
            border-right: 1px solid #d7e4ec;
        }

        .sri-doc-line-value {
            padding: 10px 12px;
            color: #123246;
            font-size: 0.82rem;
            font-weight: 400;
            word-break: break-word;
        }

        .sri-doc-line-activity .sri-doc-line-value {
            background: #f2faed;
        }

        .sri-doc-line .sri-grid-select {
            width: 100%;
            border: 1px solid #c8dcc1;
            background: #ffffff;
            font-weight: 400;
        }

        .sri-doc-value-cell .sri-grid-select {
            width: 100%;
            border: 1px solid #c8dcc1;
            background: #ffffff;
            font-weight: 400;
            min-height: 34px;
        }

        @media (max-width: 1400px) {
            .sri-doc-grid {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }

            .sri-doc-head-cell,
            .sri-doc-value-cell {
                justify-content: flex-start;
                text-align: left;
            }
        }

        .sri-select {
            border: 0;
            border-radius: 6px;
            padding: 7px 12px;
            background: #0f766e;
            color: #fff;
            font-weight: 700;
            cursor: pointer;
        }

        @media (max-width: 1100px) {
            .sri-grid {
                grid-template-columns: 1fr 1fr;
            }
        }

        @media (max-width: 680px) {
            .sri-grid {
                grid-template-columns: 1fr;
            }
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
            text-align: right;
            border-radius: 6px;
            border: 1px solid #cbd5e0;
            padding: 5px;
        }

        .sri-grid-select {
            min-width: 100%;
            font-size: 0.72rem;
            padding: 6px 6px;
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
    </style>
    <style>
        .medical-container {
            display: flex !important;
            align-items: flex-start !important;
            gap: 0 !important;
            background-color: #f8f9fa;
            padding: 20px;
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
        }

        .section-tabs-wrap {
            width: 100%;
            min-width: 0;
        }

        .section-top-tabs,
        .section-top-tabs.RadTabStrip {
            width: 100% !important;
            border: 1px solid #d5e0ea !important;
            border-radius: 8px !important;
            background: #ffffff !important;
            box-shadow: 0 8px 22px rgba(13, 37, 56, 0.07);
            padding: 8px !important;
            box-sizing: border-box;
        }


            .section-top-tabs .rtsLevel,
            .section-top-tabs .rtsUL {
                width: 100% !important;
                background: transparent !important;
                border: 0 !important;
            }

            .section-top-tabs .rtsUL {
                display: flex !important;
                flex-wrap: wrap !important;
                gap: 8px !important;
            }

            .section-top-tabs .rtsLI {
                flex: 0 1 150px !important;
                margin: 0 !important;
            }

            .section-top-tabs .rtsLink {
                display: flex !important;
                align-items: center !important;
                justify-content: center !important;
                width: 100% !important;
                min-height: 40px !important;
                margin: 0 !important;
                border: 1px solid #d6e3ec !important;
                border-radius: 7px !important;
                background: #f7fafc !important;
                color: #334155 !important;
                box-shadow: none !important;
                transition: background 0.15s ease, border-color 0.15s ease, color 0.15s ease;
            }

            .section-top-tabs .rtsTxt {
                display: block !important;
                padding: 0 12px !important;
                color: inherit !important;
                font-size: 12px !important;
                font-weight: 850 !important;
                letter-spacing: 0;
                text-align: center;
                text-transform: uppercase;
                white-space: nowrap;
            }

            .section-top-tabs .rtsSelected .rtsLink,
            .section-top-tabs .rtsLink:hover {
                border-color: #125b7c !important;
                background: #125b7c !important;
                color: #ffffff !important;
            }
        /* ====== MULTIPAGE (DERECHA) ====== */
        .innerMultiPage {
            flex-grow: 1 !important;
            background: #ffffff !important;
            border: 2px solid #3498db !important;
            border-radius: 0 15px 15px 15px !important;
            min-height: 80vh;
            padding: 20px;
            box-shadow: 5px 5px 20px rgba(0,0,0,0.05);
        }

        .RadPageView {
            overflow: visible !important;
        }

        /* Contenedor del iframe */
        .iframe-wrapper {
            width: 100%;
            overflow: visible !important;
        }

        iframe {
            width: 100%;
            height: 80vh;
            border: none;
            overflow: auto;
        }
    </style>
    <style>
        /* 1. QUITAMOS EL SCROLL DEL NAVEGADOR (El de más afuera) */
        html, body {
            overflow: auto !important;
            min-height: 100%;
            margin: 0;
        }

        /* 2. AJUSTE DEL CONTENEDOR PRINCIPAL */
        .medical-container {
            display: flex !important;
            flex-direction: column !important;
            gap: 14px !important;
            min-height: calc(100vh - 120px) !important;
            overflow: visible !important;
            padding: 0 0 18px !important;
            box-sizing: border-box;
        }

        /* 3. EL ÚNICO SCROLL (Contenedor de la derecha) */
        .iframe-scroll-container {
            flex: 1 !important;
            width: 100% !important;
            min-width: 0 !important;
            height: calc(100vh - 176px) !important; /* Pantalla menos cabecera y tabs */
            overflow-y: auto !important; /* AQUÍ está tu único scroll */
            overflow-x: hidden;
            border: 1px solid #d5e0ea;
            border-top: 4px solid #125b7c;
            border-radius: 8px;
            background: #fff;
            position: relative;
        }

        /* 4. ELIMINAMOS EL SCROLL DEL IFRAME Y DEL MULTIPAGE */
        /* Forzamos que el contenido interno sea muy largo para que el scroll de arriba lo maneje */
        .fixed-page-height {
            height: 3000px !important; /* Si tus páginas son muy largas, sube este valor */
            width: 100% !important;
            overflow: hidden !important;
        }

        .inicio-page-view {
            height: auto !important;
            width: 100% !important;
            overflow: visible !important;
        }

        /* Matamos el scroll del iframe que Telerik inyecta */
        .innerMultiPage iframe,
        .RadPageView iframe {
            height: 100% !important;
            width: 100% !important;
            overflow: hidden !important; /* Bloquea el scroll interno del iframe */
            border: none !important;
        }

        /* Aseguramos que Telerik no cree scrolls intermedios */
        .RadMultiPage, .rmpView {
            overflow: hidden !important;
        }
    </style>
    <style>
        .dashboard-shell {
            margin-top: 24px;
            display: grid;
            gap: 18px;
        }

        .dashboard-kpis {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
            gap: 14px;
        }

        .dashboard-kpi {
            min-height: 112px;
            padding: 16px;
            border: 1px solid #d9e4ec;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
            border-left: 5px solid #125b7c;
        }

            .dashboard-kpi strong {
                display: block;
                color: #607282;
                font-size: 11px;
                font-weight: 800;
                text-transform: uppercase;
                letter-spacing: 0;
                margin-bottom: 8px;
            }

            .dashboard-kpi span {
                display: block;
                color: #102a43;
                font-size: 28px;
                font-weight: 850;
                line-height: 1.1;
            }

            .dashboard-kpi small {
                display: block;
                color: #71869a;
                margin-top: 8px;
                font-size: 12px;
            }

        .dashboard-grid {
            display: grid;
            grid-template-columns: minmax(0, 2fr) minmax(280px, 1fr);
            gap: 18px;
        }

        .dashboard-panel {
            min-width: 0;
            padding: 16px;
            border: 1px solid #d9e4ec;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
        }

            .dashboard-panel h4 {
                margin: 0 0 12px;
                color: #18364a;
                font-size: 15px;
                font-weight: 850;
                letter-spacing: 0;
            }

        .movement-table-wrap {
            margin-top: 18px;
            overflow-x: auto;
        }

        .movement-table {
            min-width: 1050px;
            border-collapse: collapse;
        }

            .movement-table th,
            .movement-table td {
                padding: 9px 10px;
                border-bottom: 1px solid #edf2f7;
                text-align: center;
                white-space: nowrap;
            }

                .movement-table th:first-child,
                .movement-table td:first-child {
                    text-align: left;
                    font-weight: 800;
                    color: #334155;
                    background: #f8fafc;
                }

            .movement-table tr:first-child td,
            .movement-table tr:first-child th {
                background: #f1f6f9;
                color: #18364a;
                font-weight: 850;
            }

        @media (max-width: 980px) {
            .dashboard-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div style="height: 12px"></div>
    <div class="medical-container">

        <div style="display: flex; flex-wrap: wrap; gap: 8px; justify-content: space-between; align-items: center; padding: 10px 0; border-bottom: 1px solid #e2e8f0; margin-bottom: 20px;">
            <div style="font-size: 0.85rem; color: #64748b;">
                Declaraciones &nbsp;&gt;&nbsp;
                <asp:Label ID="lblServicio" runat="server"></asp:Label>
                &nbsp;&gt;&nbsp; <span style="color: #0f172a; font-weight: 500;">Nueva declaración</span>
            </div>
            <div style="display: flex; flex-wrap: wrap; gap: 10px;">
                <uc:BorradoresDeclaracion ID="panelBorradoresDeclaracion" runat="server" DesdeAnalisis="true" />
                <asp:LinkButton ID="btnFinalizarInicio" runat="server" CssClass="btn-help-link" OnClick="btnFinalizarInicio_Click" OnClientClick="return confirm('¿Está seguro de finalizar este servicio?');" style="background: #e8f2ff; color: #1e527a; border-color: #b7d3f2; padding:10px 10px 10px 10px">Finalizar Servicio</asp:LinkButton>
                <a href="PrincipalFlujo.aspx" class="btn-help-link" style="text-decoration:none; display:flex; align-items:center;">&larr; Volver a Bandeja</a>
            </div>
        </div>

        <header class="header-minimalist" style="margin-bottom: 20px; border: none; box-shadow: none; background: transparent; padding: 0; text-align: left; align-items: flex-start; margin-left: 0;">
            <div style="text-align: left;">
                <h1 style="font-size: 1.85rem; font-weight: 700; color: #0f172a; margin: 0 0 4px 0;">
                    <asp:Label ID="lblServicio_Header" runat="server"></asp:Label></h1>
                <p style="color: #64748b; font-size: 0.95rem; margin: 0;">Complete la información inicial para comenzar su declaración.</p>
            </div>
        </header>

        <!-- Custom HTML Wizard Steps selection bar linked to client-side API -->
        <div class="step-wizard-container">
            <div class="wizard-step" onclick="selectTab(0);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 0 ? "": "opacity: 0.6;" %>">
                <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 0 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 0 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">1</span>
                <div style="display: flex; flex-direction: column;">
                    <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 0 ? "#3182ce" : "#4a5568" %>;">Información inicial</span>
                    <span style="font-size: 0.75rem; color: #718096;">Datos básicos e iniciales</span>
                </div>
            </div>
            <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>

            <div class="wizard-step" onclick="selectTab(1);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 1 ? "": "opacity: 0.6;" %>">
                <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 1 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 1 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">2</span>
                <div style="display: flex; flex-direction: column;">
                    <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 1 ? "#3182ce" : "#4a5568" %>;">Información de ventas</span>
                    <span style="font-size: 0.75rem; color: #718096;">Ventas y comprobantes</span>
                </div>
            </div>
            <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>

            <div class="wizard-step" onclick="selectTab(2);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 2 ? "": "opacity: 0.6;" %>">
                <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 2 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 2 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">3</span>
                <div style="display: flex; flex-direction: column;">
                    <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 2 ? "#3182ce" : "#4a5568" %>;">Información de compras</span>
                    <span style="font-size: 0.75rem; color: #718096;">Compras y retenciones</span>
                </div>
            </div>
            <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>

            <div class="wizard-step" onclick="selectTab(3);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 3 ? "": "opacity: 0.6;" %>">
                <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 3 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 3 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">4</span>
                <div style="display: flex; flex-direction: column;">
                    <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 3 ? "#3182ce" : "#4a5568" %>;">Resumen y envío</span>
                    <span style="font-size: 0.75rem; color: #718096;">Validación y envío</span>
                </div>
            </div>
            <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>

            <div class="wizard-step" onclick="selectTab(4);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 4 ? "": "opacity: 0.6;" %>">
                <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 4 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 4 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">5</span>
                <div style="display: flex; flex-direction: column;">
                    <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 4 ? "#3182ce" : "#4a5568" %>;">Reportes</span>
                    <span style="font-size: 0.75rem; color: #718096;">Resúmenes y reportes</span>
                </div>
            </div>
              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(5);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 5 ? "" : "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 5 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 5 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">6</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 5 ? "#3182ce" : "#4a5568" %>;">Resumen IVA</span>
                      <span style="font-size: 0.75rem; color: #718096;">Resumen de declaración</span>
                  </div>
              </div>
              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(6);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 6 ? "" : "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 6 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 6 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">7</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 6 ? "#3182ce" : "#4a5568" %>;">Reporte Ing./Ret./Gas.</span>
                      <span style="font-size: 0.75rem; color: #718096;">Reporte general</span>
                  </div>
              </div>
        </div>

        <div class="section-tabs-wrap">
            <div style="position: absolute; left: -9999px; top: -9999px;">
                <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1"
                    MultiPageID="paginas" Skin="Bootstrap" SelectedIndex="0"
                    CausesValidation="False" OnTabClick="RadTabStrip1_TabClick1"
                    Orientation="HorizontalTop" Width="100%" CssClass="section-top-tabs">
                    <Tabs>
                        <telerik:RadTab Text="INICIO" Width="150px" Height="40px" Selected="true"></telerik:RadTab>
                        <telerik:RadTab Text="VENTAS" Width="150px" Height="40px"></telerik:RadTab>
                        <telerik:RadTab Text="COMPRAS" Width="150px" Height="40px"></telerik:RadTab>
                        <telerik:RadTab Text="DECLARACIÓN" Width="150px" Height="40px"></telerik:RadTab>
                        <telerik:RadTab Text="REPORTES" Width="150px" Height="40px"></telerik:RadTab>
                        <telerik:RadTab Text="RESUMEN IVA" Width="150px" Height="40px"></telerik:RadTab>
                        <telerik:RadTab Text="REPORTE IRG" Width="150px" Height="40px"></telerik:RadTab>
                    </Tabs>
                </telerik:RadTabStrip>
            </div>
        </div>
        <div class="iframe-scroll-container">
            <telerik:RadMultiPage runat="server" ID="paginas" CssClass="innerMultiPage" SelectedIndex="0">

                <telerik:RadPageView ID="INICIO" runat="server" CssClass="inicio-page-view" Selected="true">
                    <asp:UpdatePanel ID="UpdatePanel1" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
                        <ContentTemplate>
                            <div class="main-container-modern">


                                <div class="main-card-service">
                                    <div class="section-header-modern">
                                        <div style="display: flex; align-items: center; gap: 10px;">
                                            <span class="card-icon-modern" style="font-size: 1.25rem;">👤</span>
                                            <h3 style="margin: 0; font-size: 1.1rem; font-weight: 700; color: #0f172a; text-transform: uppercase;">Datos del Cliente</h3>
                                        </div>
                                    </div>

                                    <div class="client-info-grid" style="display: grid; grid-template-columns: 1fr 1fr; gap: 40px; padding: 25px 35px;">
                                        <!-- Column 1 -->
                                        <div style="display: flex; flex-direction: column; gap: 14px;">
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Cliente</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem; text-transform: uppercase;">
                                                    <asp:Label ID="lblNombre" runat="server"></asp:Label></span>
                                            </div>
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">RUC</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;">
                                                    <asp:Label ID="lblRuc" runat="server"></asp:Label></span>
                                            </div>
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Clase</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;">
                                                    <asp:TextBox ID="txtClase" runat="server" CssClass="input-modern" Style="width: 100%; max-width: 220px; font-size: 0.9rem; padding: 4px 8px; height: auto;"></asp:TextBox></span>
                                            </div>
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Tipo declaración</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;">
                                                    <asp:TextBox ID="txtTipoDeclaracion" runat="server" CssClass="input-modern" Style="width: 100%; max-width: 220px; font-size: 0.9rem; padding: 4px 8px; height: auto;"></asp:TextBox></span>
                                            </div>
                                        </div>

                                        <!-- Column 2 -->
                                        <div style="display: flex; flex-direction: column; gap: 14px;">
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Periodicidad</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;">
                                                    <asp:Label ID="lblPeriodicidadText" runat="server"></asp:Label></span>
                                            </div>
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Mes de declaración</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;"><asp:TextBox ID="txtMesDeclaracion" runat="server" CssClass="input-modern" style="width:100%; max-width:220px; font-size:0.9rem; padding:4px 8px; height:auto;" Enabled="False"></asp:TextBox></span>
                                            </div>
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Año</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;"><asp:TextBox ID="txtAnioDeclaracion" runat="server" CssClass="input-modern" style="width:100%; max-width:220px; font-size:0.9rem; padding:4px 8px; height:auto;"></asp:TextBox></span>
                                            </div>
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Actividades RUC</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;">
                                                    <asp:Label ID="lblActividadesRuc" runat="server"></asp:Label></span>
                                            </div>
                                            <div style="display: flex; justify-content: space-between; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                                <span style="font-weight: 600; color: #64748b; font-size: 0.9rem;">Act. Empresarial</span>
                                                <span style="color: #0f172a; font-weight: 700; font-size: 0.9rem;">
                                                    <asp:Label ID="lblActEmpresarial" runat="server"></asp:Label></span>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                                <!-- Closes Card 1 (DATOS DEL CLIENTE) -->

                                <div class="main-card-service">
                                    <div class="section-header-modern">
                                        <div style="display: flex; align-items: center; gap: 10px;">
                                            <span class="card-icon-modern" style="font-size: 1.25rem;">📊</span>
                                            <h3 style="margin: 0; font-size: 1.1rem; font-weight: 700; color: #0f172a; text-transform: uppercase;">Información Inicial</h3>
                                        </div>
                                    </div>

                                    <div class="service-grid-layout" style="padding-bottom: 40px;">
                                        <!-- Left Column: Crédito tributario inicial (Título) -->
                                        <div class="price-summary-card" style="border-left-color: #3182ce;">
                                            <label class="label-modern" style="font-size: 0.95rem; font-weight: 700; color: #0f172a; margin-bottom: 12px;">Crédito tributario inicial</label>
                                            <div class="price-row" style="margin-bottom: 10px;">
                                                <span style="font-weight: 550; color: #4a5568;">Compras:</span>
                                                <span>$<asp:TextBox ID="txtCompras" runat="server" CssClass="input-price"></asp:TextBox></span>
                                            </div>
                                            <div class="price-row" style="margin-bottom: 10px;">
                                                <span style="font-weight: 550; color: #4a5568;">Retenciones:</span>
                                                <span>$
                                                    <asp:TextBox ID="txtRetencionesSemestral" runat="server" CssClass="input-price"></asp:TextBox>
                                                </span>
                                            </div>
                                            <div class="price-row">
                                                <span style="font-weight: 550; color: #4a5568;">Ventas a crédito a pagar este mes:</span>
                                                <span>$<asp:TextBox ID="txtIva" runat="server" CssClass="input-price"></asp:TextBox></span>
                                            </div>
                                            <div class="price-row">
                                                <span style="font-weight: 550; color: #4a5568;">Baja de crédito tributario por devolución de IVA:</span>
                                                <span>$<asp:TextBox ID="txtRebaja" runat="server" CssClass="input-price"></asp:TextBox></span>
                                            </div>
                                            <div class="price-row">
                                                <span style="font-weight: 550; color: #4a5568;">Prescripción de crédito tributario:</span>
                                                <span>$<asp:TextBox ID="txtPrescipcion" runat="server" CssClass="input-price"></asp:TextBox></span>
                                            </div>
                                        </div>

                                        <!-- Right Column: Pago previo -->
                                        <div class="price-summary-card" style="border-left-color: #38a169;">
                                            <label class="label-modern" style="font-size: 0.95rem; font-weight: 700; color: #0f172a; margin-bottom: 12px;">Pago previo</label>
                                            <div class="price-row" style="margin-bottom: 10px;">
                                                <span style="font-weight: 550; color: #4a5568;">Interés:</span>
                                                <span>$<asp:TextBox ID="txtInteres" runat="server" CssClass="input-price"></asp:TextBox></span>
                                            </div>
                                            <div class="price-row" style="margin-bottom: 10px;">
                                                <span style="font-weight: 550; color: #4a5568;">Impuesto:</span>
                                                <span>$<asp:TextBox ID="txtImpuesto" runat="server" CssClass="input-price"></asp:TextBox></span>
                                            </div>
                                            <div class="price-row" style="margin-bottom: 10px;">
                                                <span style="font-weight: 550; color: #4a5568;">Multa:</span>
                                                <span>$<asp:TextBox ID="txtMulta" runat="server" CssClass="input-price"></asp:TextBox></span>
                                            </div>
                                            <div class="price-row">
                                                <span style="font-weight: 550; color: #4a5568;">Tiene ventas a crédito este mes?:</span>
                                                <span>
                                                    <asp:DropDownList ID="ddlMesesCredito" runat="server" CssClass="input-modern-mid">
                                                        <asp:ListItem Value="0">0</asp:ListItem>
                                                        <asp:ListItem Value="1">1</asp:ListItem>
                                                        <asp:ListItem Value="2">2</asp:ListItem>
                                                        <asp:ListItem Value="3">3</asp:ListItem>
                                                    </asp:DropDownList></span>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                                <!-- Closes Card 2 (INFORMACIÓN INICIAL) -->

                                <!-- Contenedor oculto para preservar los controles originales del formulario y evitar romper la compilación o el code-behind -->
                                <div style="display: none;">

                                    <div>
                                        <div class="form-group">
                                            <label class="label-modern">Tipo</label>
                                            <asp:DropDownList ID="ddlTipo" runat="server" CssClass="input-modern-full">
                                                <asp:ListItem>MANEJO</asp:ListItem>
                                                <asp:ListItem>GENERAL</asp:ListItem>
                                                <asp:ListItem>NUEVO</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Declaración / Régimen</label>
                                            <asp:DropDownList ID="ddlDeclaracion" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                            <asp:DropDownList ID="ddlRegimen" runat="server" Visible="False" CssClass="input-modern-full" Style="margin-top: 5px;"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Periodicidad</label>
                                            <asp:DropDownList ID="ddlPeriodicidad" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlPeriodicidad_SelectedIndexChanged" CssClass="input-modern-full">
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <div>
                                        <div class="form-group">
                                            <label class="label-modern">Tipo Actividad 1</label>
                                            <asp:DropDownList ID="ddlActividad1" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlActividad1_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Tipo Actividad 2</label>
                                            <asp:DropDownList ID="ddlActividad2" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlActividad2_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                            <asp:Label ID="lblMensajeTipoAct" runat="server" ForeColor="Red"></asp:Label>
                                        </div>
                                        <div class="form-group">
                                            <asp:Label ID="lblTipoPeriodicidad" runat="server" Text="Mes / Semestre" CssClass="label-modern" Visible="False"></asp:Label>
                                            <asp:DropDownList ID="ddlMes" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlMes_SelectedIndexChanged" Visible="False" CssClass="input-modern-full">
                                                <asp:ListItem Value="0">AGREGAR MES</asp:ListItem>
                                                <asp:ListItem Value="1">ENERO</asp:ListItem>
                                                <asp:ListItem Value="2">FEBRERO</asp:ListItem>
                                                <asp:ListItem Value="3">MARZO</asp:ListItem>
                                                <asp:ListItem Value="4">ABRIL</asp:ListItem>
                                                <asp:ListItem Value="5">MAYO</asp:ListItem>
                                                <asp:ListItem Value="6">JUNIO</asp:ListItem>
                                                <asp:ListItem Value="7">JULIO</asp:ListItem>
                                                <asp:ListItem Value="8">AGOSTO</asp:ListItem>
                                                <asp:ListItem Value="9">SEPTIEMBRE</asp:ListItem>
                                                <asp:ListItem Value="10">OCTUBRE</asp:ListItem>
                                                <asp:ListItem Value="11">NOVIEMBRE</asp:ListItem>
                                                <asp:ListItem Value="12">DICIEMBRE</asp:ListItem>
                                            </asp:DropDownList>
                                            <asp:DropDownList ID="ddlSemestre" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlSemestre_SelectedIndexChanged" Visible="False" CssClass="input-modern-full">
                                                <asp:ListItem Value="0">AGREGAR SEMESTRE</asp:ListItem>
                                                <asp:ListItem>PRIMERO</asp:ListItem>
                                                <asp:ListItem>SEGUNDO</asp:ListItem>
                                            </asp:DropDownList>

                                        </div>
                                        <!-- Closes form-group of ddlMes -->
                                    </div>
                                    <!-- Closes Column 2 wrapper of INFORMACION PERSONAL -->
                                    <div class="service-grid-layout" style="grid-template-columns: 1fr; padding-bottom: 0;">

                                        <div class="form-group">
                                            <label class="label-modern">Cliente Seleccionado</label>
                                            <div style="display: flex; gap: 10px; align-items: center;">
                                                <h2 style="margin: 0; color: #0f172a;">
                                                    <asp:Label ID="lblNombre_Hidden" runat="server"></asp:Label>
                                                </h2>
                                                <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                                                <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                                                <asp:Label ID="lblIdMovimiento" runat="server" Visible="false"></asp:Label>
                                            </div>

                                            <div style="margin-top: 10px;">
                                                <asp:DropDownList ID="cbx_opcion" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cbx_opcion_SelectedIndexChanged" CssClass="input-modern-full" Visible="False">
                                                    <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                                                    <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                                                </asp:DropDownList>

                                                <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Visible="False" Width="100%">
                                                </telerik:RadAutoCompleteBox>
                                                <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>

                                            </div>
                                            <!-- Closes margin-top wrapper of DATOS DEL CLIENTE -->
                                        </div>
                                        <!-- Closes form-group of DATOS DEL CLIENTE -->
                                    </div>
                                    <!-- Closes service-grid-layout -->
                                    <div class="price-summary-card" style="margin: 0 25px 25px 25px;">

                                        <label class="label-modern">
                                            <asp:Label ID="Label1" runat="server" Text="Rango de Periodo"></asp:Label></label>
                                        <div class="flex-row-wrap">
                                            <asp:Label ID="lblDesde" runat="server" Text="Desde:" Visible="False" CssClass="text-help"></asp:Label>
                                            <asp:Label ID="lblAnioInicio" runat="server" Text="Año:" Visible="False"></asp:Label>
                                            <asp:TextBox ID="txtAnioInicio" runat="server" CssClass="input-modern-small" Visible="False" Enabled="False"></asp:TextBox>

                                            <asp:Label ID="lblMesInicio" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                            <asp:DropDownList ID="ddlMesInicio" runat="server" Visible="False" Enabled="False" CssClass="input-modern-mid"></asp:DropDownList>

                                            <span style="margin: 0 10px; color: #cbd5e0;">|</span>

                                            <asp:Label ID="lblHasta" runat="server" Text="Hasta:" Visible="False" CssClass="text-help"></asp:Label>
                                            <asp:Label ID="lblAnioHasta" runat="server" Text="Año:" Visible="False"></asp:Label>
                                            <asp:TextBox ID="txtAnioFinal" runat="server" Visible="False" CssClass="input-modern-small" Enabled="False"></asp:TextBox>

                                            <asp:Label ID="lblMesHasta" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                            <asp:DropDownList ID="ddlMesFinal" runat="server" Visible="False" Enabled="False" CssClass="input-modern-mid"></asp:DropDownList>

                                        </div>
                                        <!-- Closes flex-row-wrap of Rango de Periodo -->
                                    </div>
                                    <!-- Closes price-summary-card of Rango de Periodo -->
                                    <!-- txtRetencionesSemestral is moved here as a hidden field -->


                                    <asp:CheckBox ID="CheckBox1" runat="server" AutoPostBack="True" OnCheckedChanged="CheckBox1_CheckedChanged" Text=" &nbsp;Realizar ventas a crédito" Font-Bold="true" />
                                    <asp:Panel ID="pnlVentas" runat="server" CssClass="requirements-panel">
                                        <asp:Label ID="lblMesAPagar" runat="server" Text="Mes a pagar:" CssClass="label-modern"></asp:Label>
                                        <asp:DropDownList ID="ddlMesAPagar" runat="server" CssClass="input-modern-mid">
                                            <asp:ListItem>0</asp:ListItem>
                                            <asp:ListItem>1</asp:ListItem>
                                            <asp:ListItem>2</asp:ListItem>
                                            <asp:ListItem>3</asp:ListItem>
                                        </asp:DropDownList>
                                        <asp:Label ID="lblCOPCI" runat="server" Text="Tamaño COPCI:" CssClass="label-modern"></asp:Label>
                                        <asp:DropDownList ID="ddlCopci" runat="server" CssClass="input-modern-mid">
                                            <asp:ListItem>NO APLICA</asp:ListItem>
                                            <asp:ListItem>MICRO</asp:ListItem>
                                            <asp:ListItem>PEQUEÑA</asp:ListItem>
                                            <asp:ListItem>MEDIANA</asp:ListItem>
                                        </asp:DropDownList>
                                    </asp:Panel>
                                    <asp:CheckBox ID="CheckBox2" runat="server" AutoPostBack="True" OnCheckedChanged="CheckBox2_CheckedChanged" Text=" &nbsp;Fuente agente de retención" Font-Bold="true" />
                                    <asp:Panel ID="pnlPorcentaje" runat="server" CssClass="requirements-panel">
                                        <asp:TextBox ID="txt10" runat="server" CssClass="input-price"></asp:TextBox>
                                        <asp:TextBox ID="txt20" runat="server" CssClass="input-price"></asp:TextBox>
                                        <asp:TextBox ID="txt30" runat="server" CssClass="input-price"></asp:TextBox>
                                        <asp:TextBox ID="txt50" runat="server" CssClass="input-price"></asp:TextBox>
                                        <asp:TextBox ID="txt70" runat="server" CssClass="input-price"></asp:TextBox>
                                        <asp:TextBox ID="txt100" runat="server" CssClass="input-price"></asp:TextBox>
                                    </asp:Panel>
                                    <asp:Label ID="lblEdad" runat="server" Visible="False" CssClass="text-help"></asp:Label>
                                    <asp:Label ID="lblTerceraEdad" runat="server" Visible="False" CssClass="status-badge"></asp:Label>
                                    <asp:DropDownList ID="ddlDiscapacidad" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlDiscapacidad_SelectedIndexChanged" Visible="False" CssClass="input-modern-full">
                                        <asp:ListItem>NO</asp:ListItem>
                                        <asp:ListItem>SI</asp:ListItem>
                                    </asp:DropDownList>
                                    <asp:Label ID="lblPorcDis" runat="server" Text="Porcentaje discapacidad:" Visible="False" CssClass="label-modern"></asp:Label>
                                    <asp:TextBox ID="txtPorcDiscapacidad" runat="server" Visible="False" CssClass="input-modern-full"></asp:TextBox>
                                    <asp:TextBox ID="txtFactor" runat="server" Visible="False"></asp:TextBox>
                                    <asp:CheckBoxList ID="chkActividades" runat="server" RepeatColumns="3" CssClass="flex-row-wrap" Visible="False" Width="100%"></asp:CheckBoxList>
                                </div>
                                <!-- Note: We close the original localized UpdatePanel1 here, exactly wrapping the contents of INICIO page view -->
                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="cbx_opcion" EventName="SelectedIndexChanged" />
                            <asp:AsyncPostBackTrigger ControlID="ddlActividad1" EventName="SelectedIndexChanged" />
                            <asp:AsyncPostBackTrigger ControlID="ddlActividad2" EventName="SelectedIndexChanged" />
                            <asp:AsyncPostBackTrigger ControlID="ddlSemestre" EventName="SelectedIndexChanged" />
                            <asp:AsyncPostBackTrigger ControlID="ddlPeriodicidad" EventName="SelectedIndexChanged" />
                            <asp:AsyncPostBackTrigger ControlID="CheckBox1" EventName="CheckedChanged" />
                            <asp:AsyncPostBackTrigger ControlID="CheckBox2" EventName="CheckedChanged" />
                            <asp:AsyncPostBackTrigger ControlID="ddlDiscapacidad" EventName="SelectedIndexChanged" />
                            <asp:AsyncPostBackTrigger ControlID="ddlMes" EventName="SelectedIndexChanged" />
                        </Triggers>
                    </asp:UpdatePanel>

                    <div class="main-card-service" style="display: none">
                        <div class="section-header-modern" style="background-color: #4b6d80;">
                            <h3>CRÉDITO TRIBUTARIO IVA INICIAL</h3>
                        </div>
                        <div style="padding: 25px;">
                            <!-- IVA MENSUAL -->
                            <div style="background-color: #e2e8f0; padding: 6px 12px; margin-bottom: 12px; font-weight: bold; color: #1e293b; font-size: 0.85rem; border-radius: 4px;">
                                IVA MENSUAL
                            </div>
                            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 20px; margin-bottom: 20px;">
                                <div style="display: flex; justify-content: space-between; align-items: center;">
                                    <span class="label-modern" style="margin-bottom: 0;">COMPRAS IVA</span>
                                    <asp:TextBox ID="txtCompras_Hidden" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                                </div>
                                <div style="display: flex; justify-content: space-between; align-items: center;">
                                    <span class="label-modern" style="margin-bottom: 0;">RETENCIONES IVA</span>
                                    <asp:TextBox ID="txtRetenciones" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                                </div>
                            </div>

                            <!-- IVA SEMESTRAL -->
                            <div style="background-color: #e2e8f0; padding: 6px 12px; margin-bottom: 12px; font-weight: bold; color: #1e293b; font-size: 0.85rem; border-radius: 4px;">
                                IVA SEMESTRAL
                            </div>
                            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 20px; margin-bottom: 20px;">
                                <div style="display: flex; justify-content: space-between; align-items: center;">
                                    <span class="label-modern" style="margin-bottom: 0;">COMPRAS IVA</span>
                                    <asp:TextBox ID="txtComprasSemestral" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                                </div>
                                <div style="display: flex; justify-content: space-between; align-items: center;">
                                    <span class="label-modern" style="margin-bottom: 0;">RETENCIONES IVA</span>
                                    <asp:TextBox ID="txtRetencionesSemestral_Hidden" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                                </div>
                            </div>

                            <!-- IMPUESTO A LA RENTA -->
                            <div style="background-color: #e2e8f0; padding: 6px 12px; margin-bottom: 12px; font-weight: bold; color: #1e293b; font-size: 0.85rem; border-radius: 4px;">
                                IMPUESTO A LA RENTA
                            </div>
                            <div style="display: grid; grid-template-columns: 1.5fr 1fr; gap: 20px; margin-bottom: 20px;">
                                <div style="display: flex; justify-content: space-between; align-items: center;">
                                    <span class="label-modern" style="margin-bottom: 0;">CREDITO TRIBUTARIO RENTA AÑOS ANT</span>
                                    <asp:TextBox ID="txtRentaAniosAnt" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                                </div>
                                <div style="display: flex; justify-content: flex-end; align-items: center; gap: 10px;">
                                    <span class="label-modern" style="margin-bottom: 0;">AÑO</span>
                                    <asp:TextBox ID="txtRentaAnio" runat="server" CssClass="input-modern" Style="width: 100px; text-align: center;"></asp:TextBox>
                                </div>
                            </div>

                            <!-- IMPUESTO SALIDA DE DIVISAS & APORTE SEGURIDAD SOCIAL -->
                            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 20px; margin-bottom: 20px;">
                                <div>
                                    <div style="background-color: #e2e8f0; padding: 6px 12px; margin-bottom: 12px; font-weight: bold; color: #1e293b; font-size: 0.85rem; border-radius: 4px;">
                                        IMPUESTO SALIDA DE DIVISAS
                                    </div>
                                    <div style="display: flex; justify-content: space-between; align-items: center;">
                                        <span class="label-modern" style="margin-bottom: 0;">ACUMULADO POR IMPORTACIONES</span>
                                        <asp:TextBox ID="txtIsdAcumulado" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                                    </div>
                                </div>
                                <div>
                                    <div style="background-color: #e2e8f0; padding: 6px 12px; margin-bottom: 12px; font-weight: bold; color: #1e293b; font-size: 0.85rem; border-radius: 4px;">
                                        APORTE SEGURIDAD SOCIAL (LEY ALIVIO FINANCIERO)
                                    </div>
                                    <div style="display: flex; justify-content: flex-end; align-items: center;">
                                        <asp:TextBox ID="txtAporteSegSocial" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                                    </div>
                                </div>
                            </div>

                            <!-- (-) Crédito tributario para la liquidación del impuesto a la Renta Único -->
                            <div style="background-color: #e2e8f0; padding: 6px 12px; margin-bottom: 12px; font-weight: bold; color: #1e293b; font-size: 0.85rem; border-radius: 4px;">
                                (-) Crédito tributario para la liquidación del impuesto a la Renta Único (valor acumulado de los pagos realizados por el contribuyente)
                            </div>
                            <div style="display: flex; justify-content: flex-end; align-items: center; margin-top: 10px;">
                                <asp:TextBox ID="txtCredRentaUnico" runat="server" CssClass="input-modern" Style="width: 150px; text-align: right;"></asp:TextBox>
                            </div>
                        </div>
                    </div>

                    <div class="main-card-service" style="display: none">
                        <div class="section-header-modern">
                            <h3>DASHBOARD DE MOVIMIENTOS</h3>
                        </div>
                        <div class="dashboard-shell" style="padding: 20px;">
                            <div class="dashboard-kpis">
                                <div class="dashboard-kpi">
                                    <strong>Total anual</strong>
                                    <span>
                                        <asp:Label ID="lblDashboardTotal" runat="server" Text="0"></asp:Label></span>
                                    <small>Ingresos, compras y retenciones</small>
                                </div>
                                <div class="dashboard-kpi">
                                    <strong>Promedio mensual</strong>
                                    <span>
                                        <asp:Label ID="lblDashboardPromedio" runat="server" Text="0"></asp:Label></span>
                                    <small>Meses con movimiento</small>
                                </div>
                                <div class="dashboard-kpi">
                                    <strong>Mes con mayor carga</strong>
                                    <span>
                                        <asp:Label ID="lblDashboardMesMayor" runat="server" Text="-"></asp:Label></span>
                                    <small>
                                        <asp:Label ID="lblDashboardMesMayorDetalle" runat="server" Text="0 movimientos"></asp:Label></small>
                                </div>
                                <div class="dashboard-kpi">
                                    <strong>Alertas de incremento</strong>
                                    <span>
                                        <asp:Label ID="lblDashboardAlertas" runat="server" Text="0"></asp:Label></span>
                                    <small>Meses por encima del 25%</small>
                                </div>
                            </div>

                            <div class="dashboard-grid">
                                <div class="dashboard-panel">
                                    <h4>Evolución mensual por tipo</h4>
                                    <telerik:RadHtmlChart ID="chartMovimientosMensuales" runat="server" Width="100%" Height="330px" Skin="Bootstrap" Transitions="true">
                                        <PlotArea>
                                            <Series>
                                                <telerik:ColumnSeries DataFieldY="Ingresos" Name="Ingresos">
                                                    <LabelsAppearance Visible="false"></LabelsAppearance>
                                                    <TooltipsAppearance DataFormatString="{0} ingresos"></TooltipsAppearance>
                                                </telerik:ColumnSeries>
                                                <telerik:ColumnSeries DataFieldY="Compras" Name="Compras">
                                                    <LabelsAppearance Visible="false"></LabelsAppearance>
                                                    <TooltipsAppearance DataFormatString="{0} compras"></TooltipsAppearance>
                                                </telerik:ColumnSeries>
                                                <telerik:LineSeries DataFieldY="Retenciones" Name="Retenciones">
                                                    <LabelsAppearance Visible="false"></LabelsAppearance>
                                                    <TooltipsAppearance DataFormatString="{0} retenciones"></TooltipsAppearance>
                                                </telerik:LineSeries>
                                            </Series>
                                            <XAxis DataLabelsField="Mes">
                                                <LabelsAppearance RotationAngle="-45"></LabelsAppearance>
                                            </XAxis>
                                            <YAxis>
                                                <LabelsAppearance DataFormatString="{0}"></LabelsAppearance>
                                            </YAxis>
                                        </PlotArea>
                                        <Legend>
                                            <Appearance Position="Bottom"></Appearance>
                                        </Legend>
                                    </telerik:RadHtmlChart>
                                </div>
                                <div class="dashboard-panel">
                                    <h4>Composición anual</h4>
                                    <telerik:RadHtmlChart ID="chartMovimientosTipo" runat="server" Width="100%" Height="330px" Skin="Bootstrap" Transitions="true">
                                        <PlotArea>
                                            <Series>
                                                <telerik:PieSeries DataFieldY="Total" NameField="Tipo" StartAngle="90">
                                                    <LabelsAppearance DataFormatString="{0}" Position="OutsideEnd"></LabelsAppearance>
                                                    <TooltipsAppearance DataFormatString="{0} movimientos"></TooltipsAppearance>
                                                </telerik:PieSeries>
                                            </Series>
                                        </PlotArea>
                                        <Legend>
                                            <Appearance Position="Bottom"></Appearance>
                                        </Legend>
                                    </telerik:RadHtmlChart>
                                </div>
                            </div>
                        </div>

                        <div class="movement-table-wrap">
                            <table class="movement-table" style="width: 100%">
                                <tr>
                                    <td colspan="13" class="text-center">
                                        <div class="section-header-modern">
                                            <h3>MOVIMIENTOS</h3>
                                        </div>
                                    </td>
                                </tr>
                                <tr>
                                    <td class="auto-style8"><strong>CANTIDAD DE MOVIMIENTOS</strong></td>
                                    <td class="auto-style8"><strong>ENERO</strong></td>
                                    <td class="auto-style8"><strong>FEBRERO</strong></td>
                                    <td class="auto-style8"><strong>MARZO</strong></td>
                                    <td class="auto-style8"><strong>ABRIL</strong></td>
                                    <td class="auto-style8"><strong>MAYO</strong></td>
                                    <td class="auto-style8"><strong>JUNIO</strong></td>
                                    <td class="auto-style8"><strong>JULIO</strong></td>
                                    <td class="auto-style8"><strong>AGOSTO</strong></td>
                                    <td class="auto-style8"><strong>SEPTIEMBRE</strong></td>
                                    <td class="auto-style8"><strong>OCTUBRE</strong></td>
                                    <td class="auto-style8"><strong>NOVIEMBRE</strong></td>
                                    <td class="auto-style8"><strong>DICIEMBRE</strong></td>
                                </tr>
                                <tr>
                                    <th class="auto-style6">Ingresos:</th>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl1" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl2" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl3" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl4" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl5" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl6" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl7" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl8" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl9" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl10" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl11" runat="server"></asp:Label>
                                    </td>
                                    <td class="auto-style6">
                                        <asp:Label ID="lbl12" runat="server"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <th>Compras:</th>
                                    <td>
                                        <asp:Label ID="lbl13" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl14" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl15" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl16" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl17" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl18" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl19" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl20" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl21" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl22" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl23" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl24" runat="server"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <th>Retenciones:</th>
                                    <td>
                                        <asp:Label ID="lbl25" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl26" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl27" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl28" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl29" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl30" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl31" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl32" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl33" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl34" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl35" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lbl36" runat="server"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <th>Total:</th>
                                    <td>
                                        <asp:Label ID="lblTotal1" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal2" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal3" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal4" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal5" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal6" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal7" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal8" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal9" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal10" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal11" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblTotal12" runat="server"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <th>Incremento mas del 25%</th>
                                    <td></td>
                                    <td>
                                        <asp:Label ID="lblPor1" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor2" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor3" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor4" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor5" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor6" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor7" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor8" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor9" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor10" runat="server"></asp:Label>
                                    </td>
                                    <td>
                                        <asp:Label ID="lblPor11" runat="server"></asp:Label>
                                    </td>
                                </tr>
                                <tr>
                                    <th>Promedio:</th>
                                    <td>
                                        <asp:Label ID="lblPromedio" runat="server"></asp:Label>
                                    </td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                </tr>
                            </table>
                        </div>
                    </div>
        </div>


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
        <table style="width: 100%">
            <tr>
                <td style="text-align: center">
                    <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton1_Click" Width="45px" />
                </td>
            </tr>
        </table>
        </telerik:RadPageView>

                <telerik:RadPageView runat="server" ID="VENTAS" CssClass="fixed-page-height">
                    <asp:Literal ID="ltrVentas" runat="server"></asp:Literal>
                </telerik:RadPageView>

        <telerik:RadPageView runat="server" ID="COMPRAS" CssClass="fixed-page-height">
            <asp:Panel ID="pnlConsultaSriCompras" runat="server" Visible="false" CssClass="sri-card sri-card-wide" Style="margin: 0 auto 20px auto;">
                <h2 class="sri-title">Consulta SRI</h2>
                <p class="sri-copy">Consulte documentos recibidos por mes o semestre, asigne actividad y casillas a los que correspondan, y guarde en lote para reflejarlos en declaración.</p>
                <div class="sri-grid">
                    <div class="form-group">
                        <label class="label-modern">Credencial guardada</label>
                        <asp:DropDownList ID="ddlSriCredencial" runat="server" CssClass="input-modern-full" AutoPostBack="true" OnSelectedIndexChanged="ddlSriCredencial_SelectedIndexChanged"></asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Usuario SRI</label>
                        <asp:TextBox ID="txtSriUsuario" runat="server" CssClass="input-modern-full"></asp:TextBox>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Clave SRI</label>
                        <asp:TextBox ID="txtSriClave" runat="server" CssClass="input-modern-full" TextMode="Password"></asp:TextBox>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Año</label>
                        <asp:DropDownList ID="ddlSriAnioConsulta" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Periodo</label>
                        <asp:DropDownList ID="ddlSriPeriodoConsulta" runat="server" CssClass="input-modern-full" AutoPostBack="true" OnSelectedIndexChanged="ddlSriPeriodoConsulta_SelectedIndexChanged">
                            <asp:ListItem Value="DIARIO">Diario</asp:ListItem>
                            <asp:ListItem Value="MENSUAL" Selected="True">Mensual</asp:ListItem>
                            <asp:ListItem Value="SEMESTRAL">Semestral</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Mes</label>
                        <asp:DropDownList ID="ddlSriMesConsulta" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Día</label>
                        <asp:DropDownList ID="ddlSriDiaConsulta" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Semestre</label>
                        <asp:DropDownList ID="ddlSriSemestreConsulta" runat="server" CssClass="input-modern-full">
                            <asp:ListItem Value="1">Enero - Junio</asp:ListItem>
                            <asp:ListItem Value="2">Julio - Diciembre</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label class="label-modern">Tipo comprobante</label>
                        <asp:DropDownList ID="ddlSriTipoComprobante" runat="server" CssClass="input-modern-full">
                            <asp:ListItem Value="0">Seleccione comprobante</asp:ListItem>
                            <asp:ListItem Value="1">Factura</asp:ListItem>
                            <asp:ListItem Value="2">Liquidacion de compra</asp:ListItem>
                            <asp:ListItem Value="3">Nota de credito</asp:ListItem>
                            <asp:ListItem Value="4">Nota de debito</asp:ListItem>
                            <asp:ListItem Value="5">Guia de remision</asp:ListItem>
                            <asp:ListItem Value="6">Comprobante de retencion</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="form-group" style="display: none;">
                        <label class="label-modern">Descargar</label>
                        <asp:DropDownList ID="ddlSriContenido" runat="server" CssClass="input-modern-full">
                            <asp:ListItem Value="XML" Selected="True">Solo XML</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                </div>
                <div class="sri-actions">
                    <asp:Button ID="btnSriConsultar" runat="server" Text="Consultar SRI" CssClass="sri-button" OnClick="btnSriConsultar_Click" />
                </div>
                <asp:Label ID="lblSriMensaje" runat="server" CssClass="sri-message"></asp:Label>
                <asp:Panel ID="pnlSriResultados" runat="server" Visible="False" CssClass="sri-results">
                    <asp:Panel ID="pnlSriFiltroMes" runat="server" Visible="False">
                        <div class="sri-actions" style="margin-bottom: 12px;">
                            <div class="form-group" style="min-width: 240px; margin-bottom: 0;">
                                <label class="label-modern">Filtrar mes</label>
                                <asp:DropDownList ID="ddlSriMesFiltro" runat="server" CssClass="input-modern-full" AutoPostBack="true" OnSelectedIndexChanged="ddlSriMesFiltro_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                        </div>
                    </asp:Panel>
                    <asp:GridView ID="gvSriResultados" runat="server" AutoGenerateColumns="False" CssClass="sri-table" GridLines="None" ShowHeader="False" OnRowCommand="gvSriResultados_RowCommand" OnRowDataBound="gvSriResultados_RowDataBound">
                        <Columns>
                            <asp:TemplateField>
                                <ItemTemplate>
                                    <div class="sri-doc-card">
                                        <asp:HiddenField ID="hfSriAutorizacion" runat="server" Value='<%# Eval("NumeroAutorizacion") %>' />

                                        <div class="sri-doc-grid">
                                            <div class="sri-doc-head-cell">RUC</div>
                                            <div class="sri-doc-head-cell">RAZON SOCIAL</div>
                                            <div class="sri-doc-head-cell">COMPROBANTE</div>
                                            <div class="sri-doc-head-cell">NRO. COMPROBANTE</div>
                                            <div class="sri-doc-head-cell">FECHA EMISION</div>
                                            <div class="sri-doc-head-cell">CASILLA</div>
                                            <div class="sri-doc-head-cell">SIN IVA</div>
                                            <div class="sri-doc-head-cell">CASILLA</div>
                                            <div class="sri-doc-head-cell">CON IVA</div>
                                            <div class="sri-doc-head-cell">IVA</div>
                                            <div class="sri-doc-head-cell">TOTAL</div>

                                            <div class="sri-doc-value-cell align-left"><%# Eval("RucEmisor") %></div>
                                            <div class="sri-doc-value-cell align-left"><%# Eval("RazonSocial") %></div>
                                            <div class="sri-doc-value-cell align-left"><%# Eval("TipoDocumento") %></div>
                                            <div class="sri-doc-value-cell align-left"><%# Eval("NumeroFacturaVisible") %></div>
                                            <div class="sri-doc-value-cell"><%# Eval("FechaEmision") %></div>
                                            <div class="sri-doc-value-cell selector">
                                                <asp:DropDownList ID="ddlSriCasillaSinFila" runat="server" CssClass="input-modern-full sri-grid-select"></asp:DropDownList>
                                            </div>
                                            <div class="sri-doc-value-cell money"><%# string.Format("{0:N2}", Eval("BaseCero")) %></div>
                                            <div class="sri-doc-value-cell selector">
                                                <asp:DropDownList ID="ddlSriCasillaConFila" runat="server" CssClass="input-modern-full sri-grid-select"></asp:DropDownList>
                                            </div>
                                            <div class="sri-doc-value-cell money"><%# string.Format("{0:N2}", Eval("BaseIva")) %></div>
                                            <div class="sri-doc-value-cell money"><%# string.Format("{0:N2}", Eval("Iva")) %></div>
                                            <div class="sri-doc-value-cell money"><%# string.Format("{0:N2}", Eval("Total")) %></div>
                                        </div>

                                        <div class="sri-doc-line">
                                            <div class="sri-doc-line-label">Concepto</div>
                                            <div class="sri-doc-line-value"><%# Eval("Concepto") %></div>
                                        </div>

                                        <div class="sri-doc-line sri-doc-line-activity">
                                            <div class="sri-doc-line-label">Actividad</div>
                                            <div class="sri-doc-line-value">
                                                <asp:DropDownList ID="ddlSriActividadFila" runat="server" CssClass="input-modern-full sri-grid-select"></asp:DropDownList>
                                            </div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                    <div class="sri-actions">
                        <asp:Button ID="btnSriGuardarSeleccionados" runat="server" Text="Guardar en declaración" CssClass="sri-button" OnClick="btnSriGuardarSeleccionados_Click" CausesValidation="False" UseSubmitBehavior="False" />
                    </div>
                </asp:Panel>
            </asp:Panel>
            <asp:Literal ID="ltrCompras" runat="server"></asp:Literal>
        </telerik:RadPageView>

        <telerik:RadPageView runat="server" ID="DECLARACION" CssClass="fixed-page-height">
            <asp:Literal ID="ltrDdeclaracion" runat="server"></asp:Literal>
        </telerik:RadPageView>

        <telerik:RadPageView runat="server" ID="REPORTES" CssClass="fixed-page-height" ContentUrl="ReportesCliente.aspx">
        </telerik:RadPageView>

          <telerik:RadPageView runat="server" ID="RESUMEN_IVA" CssClass="fixed-page-height" ContentUrl="ResumenDeclaracionIva.aspx"></telerik:RadPageView>

        <telerik:RadPageView runat="server" ID="REPORTE_IRG" CssClass="fixed-page-height" ContentUrl="ReporteIngresosRetencionesGastos.aspx"></telerik:RadPageView>
</telerik:RadMultiPage>
    </div>
    </div>

</asp:Content>
