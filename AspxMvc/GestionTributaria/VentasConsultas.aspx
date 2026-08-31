<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="VentasConsultas.aspx.cs" Inherits="AspxMvc.GestionTributaria.VentasConsultas" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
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

        /* Ajustes de compactación para filtros (Interfaz más limpia e intuitiva) */
        .report-filter-grid {
            display: grid !important;
            grid-template-columns: repeat(4, 1fr) !important;
            gap: 12px 16px !important;
            align-items: start;
        }

        .report-filter-grid .form-group {
            display: flex !important;
            flex-direction: column !important;
            justify-content: flex-start !important;
            gap: 4px !important; /* Espacio reducido entre label e input */
            min-height: auto !important;
            margin: 0 !important;
            grid-column: span 1 !important; /* 4 filtros por fila para aprovechar el espacio */
        }

        /* Buscadores principales ocupan el 50% cada uno */
        .report-filter-grid .commercial-filter-primary,
        .report-filter-grid .report-span-all {
            grid-column: span 2 !important;
        }

        .report-filter-grid .label-modern {
            min-height: auto !important;
            margin: 0 !important;
            line-height: 1.2 !important;
            font-size: 0.8rem !important;
        }

        .report-filter-grid .RadAutoCompleteBox,
        .report-filter-grid .RadPicker,
        .report-filter-grid .RadDatePicker,
        .report-filter-grid .RadDateTimePicker {
            width: 100% !important;
            max-width: 100% !important;
            margin: 0 !important;
        }

        /* Reducción de altura en inputs para hacer el formulario menos invasivo */
        .report-filter-grid .RadPicker table,
        .report-filter-grid .RadDatePicker table,
        .report-filter-grid .RadDateTimePicker table {
            width: 100% !important;
            height: 34px !important;
            margin: 0 !important;
        }

        .report-filter-grid .input-modern-full,
        .report-filter-grid .RadAutoCompleteBox .racInput {
            min-height: 34px !important;
            height: 34px !important;
        }

        /* Responsividad: en pantallas pequeñas todo se apila a 1 columna */
        @media (max-width: 900px) {
            .report-filter-grid {
                grid-template-columns: 1fr !important;
            }
            .report-filter-grid .form-group,
            .report-filter-grid .commercial-filter-primary,
            .report-filter-grid .report-span-all {
                grid-column: span 1 !important;
            }
        }

        .report-checkbox-line {
            display: flex;
            align-items: center;
            min-height: 42px;
            padding: 0 4px;
        }

        .report-actions {
            display: flex;
            justify-content: center;
            margin: 24px 0 6px;
        }

        @media (max-width: 1000px) {
            .report-span-2,
            .report-span-3 {
                grid-column: span 3;
            }
        }

        @media (max-width: 720px) {
            .report-filter-grid {
                grid-template-columns: 1fr;
            }

            .report-span-all,
            .report-span-2,
            .report-span-3 {
                grid-column: 1 / -1;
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
            /*max-width: 1000px;*/
            overflow-x: auto;
         /*   margin:0 auto;*/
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
            background: #38a169;
            color: white;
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

        /* Ajustes de compactación para filtros avanzados (Interfaz limpia e intuitiva) */
        .report-filter-grid {
            display: grid !important;
            grid-template-columns: repeat(4, 1fr) !important;
            gap: 12px 16px !important;
            align-items: start;
        }

        .report-filter-grid .form-group {
            display: flex !important;
            flex-direction: column !important;
            justify-content: flex-start !important;
            gap: 4px !important; 
            min-height: auto !important;
            margin: 0 !important;
            grid-column: span 1 !important; 
        }

        /* Buscadores principales ocupan el 50% cada uno */
        .report-filter-grid > .commercial-filter-primary {
            grid-column: span 2 !important;
        }

        .report-filter-grid .report-span-all {
            grid-column: 1 / -1 !important;
        }

        .report-filter-grid .label-modern {
            min-height: auto !important;
            margin: 0 !important;
            line-height: 1.2 !important;
            font-size: 0.8rem !important;
        }

        .report-filter-grid .RadAutoCompleteBox,
        .report-filter-grid .RadPicker,
        .report-filter-grid .RadDatePicker,
        .report-filter-grid .RadDateTimePicker {
            width: 100% !important;
            max-width: 100% !important;
            margin: 0 !important;
        }

        .report-filter-grid .RadPicker table,
        .report-filter-grid .RadDatePicker table,
        .report-filter-grid .RadDateTimePicker table {
            width: 100% !important;
            height: 34px !important;
            margin: 0 !important;
        }

        .report-filter-grid .input-modern-full,
        .report-filter-grid .RadAutoCompleteBox .racInput {
            min-height: 34px !important;
            height: 34px !important;
        }

        /* Estilos para el panel de Filtros Avanzados */
        .advanced-filters-wrapper {
            margin-top: 5px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 15px 20px;
        }

        .advanced-filters-summary {
            font-weight: 700;
            color: #4B6D80;
            cursor: pointer;
            list-style: none;
            display: inline-flex;
            align-items: center;
            gap: 8px;
            font-size: 0.95rem;
            outline: none;
            user-select: none;
        }

        .advanced-filters-summary::-webkit-details-marker {
            display: none;
        }

        .advanced-filters-summary i {
            transition: transform 0.3s;
        }

        details[open] > .advanced-filters-summary i {
            transform: rotate(180deg);
        }

        .filter-category-title {
            font-size: 0.75rem;
            text-transform: uppercase;
            font-weight: 800;
            color: #64748b;
            margin: 15px 0 10px 0;
            letter-spacing: 0.05em;
            border-bottom: 1px dashed #cbd5e1;
            padding-bottom: 5px;
        }

        .filter-category-title:first-of-type {
            margin-top: 15px;
        }

        @media (max-width: 900px) {
            .report-filter-grid {
                grid-template-columns: 1fr !important;
            }
            .report-filter-grid .form-group,
            .report-filter-grid > .commercial-filter-primary {
                grid-column: span 1 !important;
            }
        }

        .report-checkbox-line {
            display: flex;
            align-items: center;
            min-height: 34px;
            padding: 0 4px;
        }

        .table-search-card { display: flex; align-items: center; gap: 7px; padding: 0 0 12px; }
        .table-search-field { position: relative; flex: 0 1 470px; min-width: 240px; }
        .table-search-field > i { position: absolute; left: 12px; top: 50%; transform: translateY(-50%); color: #7890aa; pointer-events: none; }
        .table-search-input { width: 100%; height: 36px; box-sizing: border-box; padding: 0 12px 0 35px; border: 1px solid #c8d6e5; border-radius: 7px; color: #183653; background: #fff; outline: none; }
        .table-search-input:focus { border-color: #1d5fd1; box-shadow: 0 0 0 3px rgba(29, 95, 209, .11); background: #fff; }
        .table-search-actions { display: flex; gap: 6px; }
        .table-search-button { display: inline-flex; width: 36px; height: 36px; min-width: 36px; align-items: center; justify-content: center; border: 1px solid #1d5fd1; border-radius: 7px; padding: 0; background: #1d5fd1; color: #fff; text-decoration: none; }
        .table-search-button:hover { background: #174da9; color: #fff; text-decoration: none; }
        .table-search-button.secondary { border-color: #c8d7e7; background: #fff; color: #607791; }
        .table-search-button.secondary:hover { background: #f3f7fb; color: #244763; }
        .report-filters.table-search-card { display: block; margin: 0 0 16px; padding: 17px 18px; border: 1px solid #d6e4f2; border-radius: 10px; background: linear-gradient(135deg, #f8fbff, #eef6fb); }
        .report-filters-heading { display: flex; align-items: baseline; gap: 10px; margin-bottom: 14px; }
        .report-filters-heading h3 { margin: 0; color: #143c62; font-size: 15px; font-weight: 700; }
        .report-filters-heading span { color: #63809a; font-size: 12px; }
        .report-filters-grid { display: grid; grid-template-columns: minmax(220px, 1.65fr) minmax(175px, 1fr) minmax(135px, .72fr) minmax(135px, .72fr) auto; align-items: end; gap: 12px; }
        .report-filter-field { min-width: 0; }
        .report-filter-field label { display: block; margin: 0 0 6px; color: #456582; font-size: 12px; font-weight: 700; }
        .report-filters .table-search-field { min-width: 0; max-width: none; }
        .report-filters .table-search-input, .report-filter-input { width: 100%; height: 38px; box-sizing: border-box; padding: 0 11px; border: 1px solid #bfd2e5; border-radius: 7px; color: #183653; background: #fff; outline: none; }
        .report-filters .table-search-input { padding-left: 35px; }
        .report-filters .table-search-input:focus, .report-filter-input:focus { border-color: #1d5fd1; box-shadow: 0 0 0 3px rgba(29, 95, 209, .11); }
        .report-filters .client-search-autocomplete { display: block; width: 100% !important; }
        .report-filters .table-search-field > i { z-index: 2; }
        .report-filters .client-search-autocomplete .racTokenList { min-height: 38px; box-sizing: border-box; padding: 2px 10px 2px 31px !important; border: 1px solid #bfd2e5; border-radius: 7px; background: #fff; }
        .report-filters .client-search-autocomplete .racInput { min-height: 30px !important; height: 30px !important; color: #183653; }
        .report-filters .client-search-autocomplete:focus-within .racTokenList { border-color: #1d5fd1; box-shadow: 0 0 0 3px rgba(29, 95, 209, .11); }
        .report-filters .table-search-actions { gap: 7px; }
        .report-filters .table-search-button { width: auto; min-width: 0; height: 38px; padding: 0 14px; gap: 6px; font-size: 12px; font-weight: 700; }
        .report-filters .visually-hidden-local { position: static !important; width: auto !important; height: auto !important; padding: 0 !important; margin: 0 !important; overflow: visible !important; clip: auto !important; white-space: nowrap !important; }
        .report-filter-hint { margin: 11px 0 0; color: #6b849b; font-size: 11px; }

        .modern-radgrid .rgHeader .rgActionButton {
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            width: 24px !important;
            height: 24px !important;
            min-width: 24px !important;
            margin: 0 0 0 4px !important;
            padding: 0 !important;
            border: 0 !important;
            border-radius: 5px !important;
            background: transparent !important;
            box-shadow: none !important;
        }
        .modern-radgrid .rgHeader .rgActionButton:hover { background: #e7effb !important; }
        .modern-radgrid .rgHeader .rgActionButton .rgIcon { margin: 0 !important; font-size: 12px !important; }
        .modern-radgrid .rgHeader .rgSortAsc,
        .modern-radgrid .rgHeader .rgSortDesc { color: #1d5fd1 !important; }
        .modern-radgrid .rgFilterRow > td { padding: 7px 6px !important; background: #f8fbfe !important; border-bottom: 1px solid #d8e5ef !important; }
        .modern-radgrid .rgFilterRow input.rgFilterBox { width: 100% !important; height: 31px !important; box-sizing: border-box !important; padding: 0 8px !important; border: 1px solid #c5d6e6 !important; border-radius: 5px !important; color: #183653 !important; background: #fff !important; }
        .modern-radgrid .rgFilterRow input.rgFilterBox:focus { border-color: #1d5fd1 !important; box-shadow: 0 0 0 2px rgba(29, 95, 209, .12) !important; outline: 0 !important; }
        .modern-radgrid .rgFilterRow .rgFilter { margin-left: 4px !important; }
        .modern-radgrid .rgFilterRow { display: none; }
        .modern-radgrid.grid-filters-visible .rgFilterRow { display: table-row; }
        .grid-filter-toolbar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 12px; border-bottom: 1px solid #d8e5ef; background: #f8fbfe; }
        .grid-filter-toolbar span { color: #58738d; font-size: 12px; }
        button.grid-filter-toggle,
        .grid-filter-toggle { display: inline-flex !important; align-items: center !important; gap: 6px !important; min-height: 34px !important; padding: 0 14px !important; border: 1px solid #004494 !important; border-radius: 7px !important; background: #0056b3 !important; background-color: #0056b3 !important; background-image: none !important; color: #fff !important; font-size: 12px !important; font-weight: 700 !important; cursor: pointer !important; box-shadow: 0 2px 4px rgba(0, 86, 179, 0.25) !important; }
        button.grid-filter-toggle span, button.grid-filter-toggle i,
        .grid-filter-toggle span, .grid-filter-toggle i { color: #fff !important; }
        button.grid-filter-toggle:hover, button.grid-filter-toggle:focus, button.grid-filter-toggle[aria-expanded="true"],
        .grid-filter-toggle:hover, .grid-filter-toggle[aria-expanded="true"] { border-color: #003366 !important; background: #004494 !important; background-color: #004494 !important; background-image: none !important; color: #fff !important; }

        @media (max-width: 780px) {
            .table-search-card { align-items: center; }
            .table-search-field { flex: 1 1 auto; min-width: 0; }
            .report-filters-grid { grid-template-columns: 1fr 1fr; }
            .report-filters .table-search-actions { grid-column: 1 / -1; }
        }
        @media (max-width: 520px) {
            .report-filters-grid { grid-template-columns: 1fr; }
            .report-filters .table-search-actions { grid-column: auto; }
            .grid-filter-toolbar { align-items: flex-start; flex-direction: column; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server"></telerik:RadAjaxManager>
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1" CssClass="commercial-workflow crm-reference-layout commercial-workflow--report">
      <div class="header-minimalist tw-admin-header crm-page-header">
    <div class="header-content">
        <span class="header-subtitle crm-page-kicker">Reportes y Auditor&iacute;a</span>
        <h2 class="main-title">Consulta de Ventas</h2>
        <p class="crm-page-description">Filtre el historial comercial y compare cantidades, totales y saldos en una sola vista.</p>
        <div class="status-badge">Historial de Transacciones</div>
    </div>
</div>

<div class="main-container-modern tw-admin-shell">
    <section class="table-search-card report-filters" aria-label="Filtros de ventas">
        <div class="report-filters-heading">
            <h3><i class="fas fa-filter" aria-hidden="true"></i> Filtrar ventas</h3>
            <span>Encuentre transacciones por cliente, servicio o fecha de registro.</span>
        </div>
        <div class="report-filters-grid">
        <div class="report-filter-field">
            <label>Cliente</label>
        <div class="table-search-field">
            <i class="fas fa-search" aria-hidden="true"></i>
            <telerik:RadAutoCompleteBox ID="txtBusquedaPrincipal" runat="server"
                CssClass="client-search-autocomplete" Width="100%" Culture="es-ES"
                DataSourceID="SqlClientesBusqueda" DataTextField="nombreRazonSocial" DataValueField="codCliente"
                EmptyMessage="Escriba el nombre o razón social del cliente" Filter="Contains"
                MinFilterLength="1" MaxResultCount="20" AllowCustomEntry="True" InputType="Token"
                AutoPostBack="True" OnDataSourceSelect="txtBusquedaPrincipal_DataSourceSelect"
                OnEntryAdded="txtBusquedaPrincipal_EntryAdded" OnEntryRemoved="txtBusquedaPrincipal_EntryRemoved" />
            <asp:SqlDataSource ID="SqlClientesBusqueda" runat="server"
                ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                SelectCommand="SELECT TOP 20 codCliente, nombreRazonSocial FROM CLIENTES WHERE nombreRazonSocial LIKE @filtro ORDER BY nombreRazonSocial">
                <SelectParameters>
                    <asp:Parameter Name="filtro" Type="String" DefaultValue="%" />
                </SelectParameters>
            </asp:SqlDataSource>
        </div>
        </div>
        <div class="report-filter-field">
            <label>Servicio</label>
            <asp:TextBox ID="txtFiltroServicio" runat="server" CssClass="report-filter-input" placeholder="Ej. Declaración IVA" />
        </div>
        <div class="report-filter-field">
            <label>Desde</label>
            <asp:TextBox ID="txtFechaDesde" runat="server" CssClass="report-filter-input" TextMode="Date" />
        </div>
        <div class="report-filter-field">
            <label>Hasta</label>
            <asp:TextBox ID="txtFechaHasta" runat="server" CssClass="report-filter-input" TextMode="Date" />
        </div>
        <div class="table-search-actions">
            <asp:LinkButton ID="btnBuscarNombre" runat="server" CssClass="table-search-button" OnClick="btnBuscarNombre_Click" ToolTip="Buscar por nombre"><i class="fas fa-search" aria-hidden="true"></i><span class="visually-hidden-local">Buscar</span></asp:LinkButton>
            <asp:LinkButton ID="btnLimpiarNombre" runat="server" CssClass="table-search-button secondary" OnClick="btnLimpiarNombre_Click" ToolTip="Limpiar búsqueda"><i class="fas fa-times" aria-hidden="true"></i><span class="visually-hidden-local">Limpiar</span></asp:LinkButton>
        </div>
        </div>
        <p class="report-filter-hint">Para un filtro puntual, escriba debajo del encabezado de la columna y presione Enter.</p>
    </section>

    <div class="summary-container-modern crm-table-panel" aria-labelledby="crmConsultaResultadosTitulo">
        <div class="section-divider-center crm-section-header">
            <span id="crmConsultaResultadosTitulo">Resultados de Venta</span>
        </div>
        
        <div class="grid-box crm-section-body crm-scroll-region" role="region" aria-label="Resultados de la consulta de ventas">
            <div class="grid-filter-toolbar">
                <span>Use filtros por columna para una búsqueda más específica.</span>
                <button type="button" class="grid-filter-toggle" style="background: #0056b3 !important; background-color: #0056b3 !important; background-image: none !important; border-color: #004494 !important; color: #ffffff !important;" aria-expanded="false" onclick="toggleGridFilters(this)"><i class="fas fa-filter" aria-hidden="true" style="color: #ffffff !important;"></i><span style="color: #ffffff !important;">Mostrar filtros</span></button>
            </div>
            <telerik:RadGrid ID="RadGrid1" runat="server" ShowFooter="true" CssClass="modern-radgrid" RenderMode="Lightweight"
                AllowFilteringByColumn="True" AllowSorting="True" FilterType="Classic"
                EnableHeaderContextMenu="false" EnableHeaderContextFilterMenu="false"
                OnNeedDataSource="RadGrid1_NeedDataSource" OnItemCommand="RadGrid1_ItemCommand">
                <GroupingSettings CollapseAllTooltip="Colapsar grupos" />
                <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD" TableLayout="Fixed">
                    <Columns>
                        <%-- Columnas Ocultas --%>
                        <telerik:GridBoundColumn DataField="COD" Display="false" UniqueName="COD" AllowFiltering="false"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="codcliente" Display="false" UniqueName="codcliente" AllowFiltering="false"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="PROCESO" HeaderText="NÚMERO DEL PROCESO" UniqueName="PROCESO" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por proceso" FilterControlToolTip="Escriba y presione Enter"></telerik:GridBoundColumn>
                        
                        <%-- Columnas Principales --%>
                        <telerik:GridBoundColumn DataField="CLIENTE" HeaderText="CLIENTE" UniqueName="CLIENTE" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por cliente" FilterControlToolTip="Escriba y presione Enter">
                            <HeaderStyle Width="200px" />
                        </telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="SERVICIO" UniqueName="SERVICIO" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por servicio" FilterControlToolTip="Escriba y presione Enter"></telerik:GridBoundColumn>
                        
                        <telerik:GridBoundColumn DataField="tiempo" HeaderText="DETALLE" UniqueName="tiempo" AllowFiltering="false"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="fechaIngreso" HeaderText="REGISTRO" UniqueName="fechaIngreso" DataType="System.DateTime" DataFormatString="{0:dd/MM/yyyy}" AllowFiltering="false"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="VENDEDOR" HeaderText="VENDEDOR" UniqueName="VENDEDOR" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por vendedor" FilterControlToolTip="Escriba y presione Enter"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="origen" HeaderText="P. VENTA" UniqueName="origen" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por punto de venta" FilterControlToolTip="Escriba y presione Enter"></telerik:GridBoundColumn>

                        <%-- Columnas Numéricas con Totales --%>
                        <telerik:GridBoundColumn DataField="cantidad" HeaderText="CANT." UniqueName="cantidad" Aggregate="Sum" FooterText="Tot: " AllowFiltering="false">
                            <HeaderStyle HorizontalAlign="Right" Width="70px" />
                            <ItemStyle HorizontalAlign="Right" />
                            <FooterStyle Font-Bold="true" ForeColor="#e53e3e" HorizontalAlign="Right" />
                        </telerik:GridBoundColumn>

                        <telerik:GridBoundColumn DataField="total" HeaderText="TOTAL" UniqueName="total" Aggregate="Sum" DataFormatString="$ {0:N2}" FooterText="Total: " AllowFiltering="false">
                            <HeaderStyle HorizontalAlign="Right" Width="100px" />
                            <ItemStyle HorizontalAlign="Right" Font-Bold="true" />
                            <FooterStyle Font-Bold="true" ForeColor="#e53e3e" HorizontalAlign="Right" />
                        </telerik:GridBoundColumn>

                        <telerik:GridBoundColumn DataField="saldo" HeaderText="SALDO" UniqueName="saldo" Aggregate="Sum" DataFormatString="$ {0:N2}" FooterText="Saldo:" AllowFiltering="false">
                            <HeaderStyle HorizontalAlign="Right" Width="100px" />
                            <ItemStyle HorizontalAlign="Right" ForeColor="#3182ce" />
                            <FooterStyle Font-Bold="true" ForeColor="#e53e3e" HorizontalAlign="Right" />
                        </telerik:GridBoundColumn>
                                            <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="DesactivarVenta" Text="Desactivar" UniqueName="DesactivarVenta" ConfirmText="Desactivar venta?">
                            <HeaderStyle Width="110px" />
                        </telerik:GridButtonColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
    </div>
</div>

<asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
<asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
    </telerik:RadAjaxPanel>
    <script type="text/javascript">
        function toggleGridFilters(button) {
            var grid = button.closest('.grid-box').querySelector('.modern-radgrid');
            var visible = grid.classList.toggle('grid-filters-visible');
            button.setAttribute('aria-expanded', visible ? 'true' : 'false');
            button.querySelector('span').textContent = visible ? 'Ocultar filtros' : 'Mostrar filtros';
        }
    </script>
</asp:Content>
