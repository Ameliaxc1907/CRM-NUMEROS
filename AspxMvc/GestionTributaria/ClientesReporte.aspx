<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ClientesReporte.aspx.cs" Inherits="AspxMvc.GestionTributaria.ClientesReporte" %>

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
        .report-filters-grid { display: grid; grid-template-columns: minmax(220px, 1.55fr) minmax(160px, .9fr) minmax(150px, .75fr) auto; align-items: end; gap: 12px; }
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
        .modern-radgrid .rgHeader .rgActionButton { display: inline-flex !important; align-items: center !important; justify-content: center !important; width: 24px !important; height: 24px !important; min-width: 24px !important; margin: 0 0 0 4px !important; padding: 0 !important; border: 0 !important; border-radius: 5px !important; background: transparent !important; box-shadow: none !important; }
        .modern-radgrid .rgHeader .rgActionButton:hover { background: #e7effb !important; }
        .modern-radgrid .rgHeader .rgActionButton .rgIcon { margin: 0 !important; font-size: 12px !important; }
        .modern-radgrid .rgFilterRow > td { padding: 7px 6px !important; background: #f8fbfe !important; border-bottom: 1px solid #d8e5ef !important; }
        .modern-radgrid .rgFilterRow input.rgFilterBox { width: 100% !important; height: 31px !important; box-sizing: border-box !important; padding: 0 8px !important; border: 1px solid #c5d6e6 !important; border-radius: 5px !important; color: #183653 !important; background: #fff !important; }
        .modern-radgrid .rgFilterRow input.rgFilterBox:focus { border-color: #1d5fd1 !important; box-shadow: 0 0 0 2px rgba(29, 95, 209, .12) !important; outline: 0 !important; }
        .modern-radgrid .rgFilterRow .rgFilter { margin-left: 4px !important; }
        .modern-radgrid .rgFilterRow { display: none; }
        .modern-radgrid.grid-filters-visible .rgFilterRow { display: table-row; }
        .grid-filter-toolbar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 12px; border-bottom: 1px solid #d8e5ef; background: #f8fbfe; }
        .grid-filter-toolbar span { color: #58738d; font-size: 12px; }
        button.grid-filter-toggle,
        .grid-filter-toggle { display: inline-flex !important; align-items: center !important; gap: 6px !important; min-height: 34px !important; padding: 0 14px !important; border: 1px solid #004494 !important; border-radius: 7px !important; background: #0056b3 !important; background-color: #0056b3 !important; background-image: none !important; color: #ffffff !important; font-size: 12px !important; font-weight: 700 !important; cursor: pointer !important; box-shadow: 0 2px 4px rgba(0, 86, 179, 0.25) !important; }
        button.grid-filter-toggle span, button.grid-filter-toggle i,
        .grid-filter-toggle span, .grid-filter-toggle i { color: #ffffff !important; }
        button.grid-filter-toggle:hover, button.grid-filter-toggle:focus, button.grid-filter-toggle[aria-expanded="true"],
        .grid-filter-toggle:hover, .grid-filter-toggle[aria-expanded="true"] { border-color: #003366 !important; background: #004494 !important; background-color: #004494 !important; background-image: none !important; color: #ffffff !important; }

        /* Botones de Exportación (Excel y PDF) */
        .modern-radgrid .rgCommandRow button,
        .modern-radgrid .rgCommandRow input,
        .modern-radgrid .rgCommandRow a,
        .modern-radgrid .rgCommandCell .rgButton,
        .modern-radgrid .rgCommandCell button,
        .modern-radgrid .rgCommandCell input,
        .modern-radgrid .rgCommandTable input[type="submit"],
        .modern-radgrid .rgCommandTable input[type="button"],
        .modern-radgrid .rgCommandTable button,
        .modern-radgrid .rgExportToExcel,
        .modern-radgrid .rgExportToPdf,
        .modern-radgrid .rgExpXLS,
        .modern-radgrid .rgExpPDF {
            background: #0056b3 !important;
            background-color: #0056b3 !important;
            background-image: none !important;
            border: 1px solid #004494 !important;
            border-radius: 7px !important;
            color: #ffffff !important;
            box-shadow: 0 2px 4px rgba(0, 86, 179, 0.2) !important;
            cursor: pointer !important;
        }
        .modern-radgrid .rgCommandRow button:hover,
        .modern-radgrid .rgCommandRow input:hover,
        .modern-radgrid .rgCommandRow a:hover,
        .modern-radgrid .rgCommandCell .rgButton:hover,
        .modern-radgrid .rgCommandCell button:hover,
        .modern-radgrid .rgCommandTable input[type="submit"]:hover,
        .modern-radgrid .rgCommandTable input[type="button"]:hover,
        .modern-radgrid .rgCommandTable button:hover,
        .modern-radgrid .rgExportToExcel:hover,
        .modern-radgrid .rgExportToPdf:hover,
        .modern-radgrid .rgExpXLS:hover,
        .modern-radgrid .rgExpPDF:hover {
            background: #004494 !important;
            background-color: #004494 !important;
            border-color: #003366 !important;
            color: #ffffff !important;
        }

        /* Botones de Paginación */
        .modern-radgrid .rgPager button,
        .modern-radgrid .rgPager input[type="button"],
        .modern-radgrid .rgPager input[type="submit"],
        .modern-radgrid .rgPager .rgActionButton,
        .modern-radgrid .rgPager .rgPageFirst,
        .modern-radgrid .rgPager .rgPagePrev,
        .modern-radgrid .rgPager .rgPageNext,
        .modern-radgrid .rgPager .rgPageLast {
            background: #0056b3 !important;
            background-color: #0056b3 !important;
            background-image: none !important;
            border: 1px solid #004494 !important;
            border-radius: 6px !important;
            color: #ffffff !important;
            cursor: pointer !important;
        }
        .modern-radgrid .rgPager button:hover,
        .modern-radgrid .rgPager input:hover,
        .modern-radgrid .rgPager .rgActionButton:hover {
            background: #004494 !important;
            background-color: #004494 !important;
            border-color: #003366 !important;
        }
        .modern-radgrid .rgPager .RadComboBox .rcbArrowCell,
        .modern-radgrid .rgPager .RadComboBox .rcbArrowCell button,
        .modern-radgrid .rgPager .RadComboBox .rcbArrowCell a,
        .modern-radgrid .rgPager .RadComboBox .rcbArrow,
        .modern-radgrid .rgPager .RadComboBox button,
        .modern-radgrid .rgPager .RadComboBox input[type="button"],
        .modern-radgrid .rgPager .RadComboBox .rcbActionButton {
            background: #0056b3 !important;
            background-color: #0056b3 !important;
            background-image: none !important;
            border-color: #004494 !important;
            color: #ffffff !important;
        }

        /* Botones de acción en filas */
        .grid-actions-inline a {
            color: #0056b3 !important;
            border: 1px solid #cbd5e1 !important;
            background: #ffffff !important;
            font-weight: 700 !important;
            border-radius: 6px !important;
            transition: all .15s ease !important;
        }
        .grid-actions-inline a:hover {
            background: #0056b3 !important;
            color: #ffffff !important;
            border-color: #004494 !important;
        }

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
        .report-filter-grid .commercial-filter-primary {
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
            .report-filter-grid .commercial-filter-primary {
                grid-column: span 1 !important;
            }
        }

        .report-actions {
            display: flex;
            justify-content: center;
            margin: 20px 0 6px;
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

        .report-actions {
            display: flex;
            justify-content: center;
            margin: 20px 0 6px;
        }

        @media (max-width: 1000px) {
            .filters-grid,
            .commercial-workflow .crm-form-grid {
                grid-template-columns: 1fr;
            }

            .main-title {
                font-size: 1.8rem;
            }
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
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div class="commercial-workflow crm-reference-layout commercial-workflow--clients commercial-page commercial-page--client-report">

        <div class="header-minimalist tw-admin-header crm-page-header" role="banner" aria-labelledby="client-report-title">
            <div class="header-content">
                <nav class="commercial-breadcrumb crm-page-kicker" aria-label="Ruta de navegación">Comercial / Clientes / Consultas</nav>
                <span class="header-subtitle">Reportes y Auditoría</span>
                <h2 id="client-report-title" class="main-title">Consulta de Clientes</h2>
                <p class="commercial-page-description crm-page-description">Filtra la cartera, revisa su estado y accede a las acciones comerciales de cada cliente.</p>
                <div class="status-badge">Historial de Clientes</div>
            </div>
        </div>

        <div style="display:flex; gap:8px; margin:14px 0 12px; flex-wrap:wrap; border-bottom:1px solid #cbd5e1; padding-bottom:8px;">
            <asp:HyperLink ID="lnkTabClientes" runat="server" NavigateUrl="~/GestionTributaria/ClientesReporte.aspx" style="display:inline-flex; align-items:center; gap:6px; padding:8px 16px; border-radius:8px; font-size:13px; font-weight:700; text-decoration:none; background:#0369a1; color:#ffffff; border:1px solid #0369a1;"><i class="fa fa-users" aria-hidden="true"></i> Clientes</asp:HyperLink>
            <asp:HyperLink ID="lnkTabReferidos" runat="server" NavigateUrl="~/GestionTributaria/ReferidosBeneficios.aspx?origen=consultas" style="display:inline-flex; align-items:center; gap:6px; padding:8px 16px; border-radius:8px; font-size:13px; font-weight:600; text-decoration:none; background:#ffffff; color:#0f172a; border:1px solid #cbd5e1;"><i class="fa fa-gift" aria-hidden="true"></i> Referidos</asp:HyperLink>
        </div>

        <div class="main-container-modern tw-admin-shell">
            <section class="table-search-card report-filters" aria-label="Filtros de clientes">
                <div class="report-filters-heading">
                    <h3><i class="fas fa-filter" aria-hidden="true"></i> Filtrar clientes</h3>
                    <span>Busque por nombre, identificación o estado de la cartera.</span>
                </div>
                <div class="report-filters-grid" data-filtros-auto="1">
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
                    <label>Identificación</label>
                    <asp:TextBox ID="txtFiltroIdentificacion" runat="server" CssClass="report-filter-input" placeholder="Cédula o RUC" AutoPostBack="true" OnTextChanged="btnBuscarNombre_Click" />
                </div>
                <div class="report-filter-field">
                    <label>Estado</label>
                    <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="report-filter-input" AutoPostBack="true" OnSelectedIndexChanged="btnBuscarNombre_Click">
                        <asp:ListItem Value="">Todos los estados</asp:ListItem>
                        <asp:ListItem Value="A">Activo</asp:ListItem>
                        <asp:ListItem Value="I">Inactivo</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="table-search-actions">
                    <asp:LinkButton ID="btnBuscarNombre" runat="server" CssClass="table-search-button" OnClick="btnBuscarNombre_Click" ToolTip="Buscar" CausesValidation="false"><i class="fas fa-search" aria-hidden="true"></i><span class="visually-hidden-local">Buscar</span></asp:LinkButton>
                    <asp:LinkButton ID="btnLimpiarNombre" runat="server" CssClass="table-search-button secondary" OnClick="btnLimpiarNombre_Click" ToolTip="Limpiar búsqueda"><i class="fas fa-times" aria-hidden="true"></i><span class="visually-hidden-local">Limpiar</span></asp:LinkButton>
                </div>
                </div>
                <p class="report-filter-hint">Para un filtro puntual, escriba debajo del encabezado de la columna y presione Enter.</p>
            </section>

            <div class="summary-container-modern commercial-results crm-table-panel" role="region" aria-labelledby="client-report-results-title">
                <div class="section-divider-center crm-section-header">
                    <span id="client-report-results-title">Resultados de Clientes</span>
                </div>

                <div class="client-report-summary commercial-summary-panel crm-summary-panel" aria-label="Resumen de clientes">
                    <div class="client-report-card">
                        <strong>Total</strong>
                        <span><asp:Label ID="lblTotalClientes" runat="server" Text="0"></asp:Label></span>
                    </div>
                    <div class="client-report-card">
                        <strong>Activos</strong>
                        <span><asp:Label ID="lblClientesActivos" runat="server" Text="0"></asp:Label></span>
                    </div>
                    <div class="client-report-card">
                        <strong>Inactivos</strong>
                        <span><asp:Label ID="lblClientesInactivos" runat="server" Text="0"></asp:Label></span>
                    </div>
                    <div class="client-report-card">
                        <strong>Pendientes</strong>
                        <span><asp:Label ID="lblClientesPendientes" runat="server" Text="0"></asp:Label></span>
                    </div>
                </div>

                <style type="text/css">
                    /* Forzar botones de exportación y paginación a Azul Corporativo */
                    .modern-radgrid .rgCommandRow button,
                    .modern-radgrid .rgCommandRow input,
                    .modern-radgrid .rgCommandRow a,
                    .modern-radgrid .rgCommandCell button,
                    .modern-radgrid .rgCommandCell input,
                    .modern-radgrid .rgCommandCell a,
                    .modern-radgrid .rgCommandCell .rgButton,
                    .modern-radgrid .rgCommandTable button,
                    .modern-radgrid .rgCommandTable input,
                    .modern-radgrid .rgCommandTable a,
                    .modern-radgrid .rgExportToExcel,
                    .modern-radgrid .rgExportToPdf,
                    .modern-radgrid .rgExpXLS,
                    .modern-radgrid .rgExpPDF,
                    .modern-radgrid input[title*="Excel" i],
                    .modern-radgrid input[title*="Pdf" i],
                    .modern-radgrid button[title*="Excel" i],
                    .modern-radgrid button[title*="Pdf" i] {
                        background: #0056b3 !important;
                        background-color: #0056b3 !important;
                        background-image: none !important;
                        border: 1px solid #004494 !important;
                        border-radius: 7px !important;
                        color: #ffffff !important;
                        box-shadow: 0 4px 8px rgba(0, 86, 179, 0.25) !important;
                        cursor: pointer !important;
                    }
                    .modern-radgrid .rgCommandRow button:hover,
                    .modern-radgrid .rgCommandRow input:hover,
                    .modern-radgrid .rgCommandTable button:hover,
                    .modern-radgrid .rgCommandTable input:hover,
                    .modern-radgrid .rgExportToExcel:hover,
                    .modern-radgrid .rgExportToPdf:hover,
                    .modern-radgrid .rgExpXLS:hover,
                    .modern-radgrid .rgExpPDF:hover {
                        background: #004494 !important;
                        background-color: #004494 !important;
                        background-image: none !important;
                        border-color: #003366 !important;
                        color: #ffffff !important;
                    }
                </style>

                <div class="grid-box crm-scroll-region">
                    <div class="grid-filter-toolbar">
                        <span>Use filtros por columna para una búsqueda más específica.</span>
                        <button type="button" class="grid-filter-toggle" style="background: #0056b3 !important; background-color: #0056b3 !important; background-image: none !important; border-color: #004494 !important; color: #ffffff !important;" aria-expanded="false" onclick="toggleGridFilters(this)"><i class="fas fa-filter" aria-hidden="true" style="color: #ffffff !important;"></i><span style="color: #ffffff !important;">Mostrar filtros</span></button>
                    </div>
                    <telerik:RadGrid ID="RadGrid1" runat="server" CssClass="modern-radgrid" RenderMode="Lightweight"
                        AllowPaging="True" AllowSorting="True" AllowFilteringByColumn="True" FilterType="Classic"
                        EnableHeaderContextMenu="false" EnableHeaderContextFilterMenu="false" PageSize="20"
                        OnNeedDataSource="RadGrid1_NeedDataSource" OnPreRender="RadGrid1_PreRender">
                        <GroupingSettings CollapseAllTooltip="Colapsar grupos" />

                        <%-- Configuración de Exportación --%>
                        <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="true" FileName="ReporteClientes">
                            <Pdf PageHeight="210mm" PageWidth="297mm" DefaultFontFamily="Arial">
                            </Pdf>
                            <%-- Horizontal --%>
                            <Excel Format="Xlsx" />
                        </ExportSettings>

                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="codCliente" CommandItemDisplay="Top">

                            <%-- Habilita los botones de exportación --%>
                            <CommandItemSettings ShowExportToExcelButton="true" ShowExportToPdfButton="true" ShowAddNewRecordButton="false" ShowRefreshButton="false" />
                            <Columns>
                                <telerik:GridBoundColumn DataField="codcliente" Display="false" AllowFiltering="false" HeaderText="codcliente" SortExpression="codcliente" UniqueName="codcliente">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="CLIENTE" FilterControlAltText="Filtrar por cliente" FilterControlToolTip="Escriba y presione Enter" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="numeroIdentificacion" HeaderText="IDENTIFICACIÓN" SortExpression="numeroIdentificacion" UniqueName="numeroIdentificacion" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por identificación" FilterControlToolTip="Escriba y presione Enter">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="telefono" HeaderText="TELÉFONO" SortExpression="telefono" UniqueName="telefono" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por teléfono" FilterControlToolTip="Escriba y presione Enter">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="descripcion" Display="false" AllowFiltering="false" HeaderText="PUNTO DE VENTA" SortExpression="descripcion" UniqueName="descripcion">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaIngreso" Display="false" AllowFiltering="false" HeaderText="FECHA DE INGRESO" SortExpression="fechaIngreso" UniqueName="fechaIngreso">
                                </telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="ESTADO" HeaderText="ESTADO" SortExpression="ESTADO" UniqueName="ESTADO" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por estado" FilterControlToolTip="Escriba Activo o Inactivo y presione Enter">
                                    <ItemTemplate>
                                        <span class='<%# Eval("estadoCss") %>'><%# Eval("ESTADO") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="pendientesCliente" HeaderText="PENDIENTES" SortExpression="pendientesCliente" UniqueName="pendientesCliente" CurrentFilterFunction="EqualTo" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por pendientes" FilterControlToolTip="Escriba el número y presione Enter">
                                    <ItemTemplate>
                                        <span class='<%# Convert.ToInt32(Eval("pendientesCliente")) > 0 ? "status-chip status-chip-pending" : "status-chip" %>'><%# Eval("pendientesCliente") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridBoundColumn DataField="grupo" Display="false" AllowFiltering="false" HeaderText="GRUPO" SortExpression="grupo" UniqueName="grupo">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" AllowFiltering="false" HeaderText="VENDEDOR" SortExpression="VENDEDOR" UniqueName="VENDEDOR">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="ejecutivoCuenta" Display="false" AllowFiltering="false" HeaderText="EJECUTIVO DE CUENTA" SortExpression="ejecutivoCuenta" UniqueName="ejecutivoCuenta">
                                </telerik:GridBoundColumn>

                                <%-- Template Column para Periodicidad --%>
                                <telerik:GridTemplateColumn DataField="PERIODICIDAD" HeaderText="PERIODICIDAD" SortExpression="PERIODICIDAD" AllowFiltering="false">
                                    <ItemTemplate>
                                        <asp:Label ID="lblPeriodicidad" runat="server"></asp:Label>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridBoundColumn DataField="fechaDeclaracionSRI" Display="false" AllowFiltering="false" HeaderText="FECHA SRI" SortExpression="fechaDeclaracionSRI" UniqueName="fechaDeclaracionSRI">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaDeclaracionMun" Display="false" AllowFiltering="false" HeaderText="FECHA MUNICIPIO" SortExpression="fechaDeclaracionMun" UniqueName="fechaDeclaracionMun">
                                </telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn HeaderText="ACCIONES" AllowFiltering="false">
                                    <ItemTemplate>
                                        <div class="grid-actions-inline">
                                            <asp:HyperLink ID="lnkVer" runat="server" Text="Ver" NavigateUrl='<%# "~/GestionTributaria/GTCLIENTESEDICION.aspx?nhcl=" + Eval("codCliente") %>'></asp:HyperLink>
                                            <asp:HyperLink ID="lnkEditar" runat="server" Text="Editar" NavigateUrl='<%# "~/GestionTributaria/GTCLIENTESEDICION.aspx?nhcl=" + Eval("codCliente") %>'></asp:HyperLink>
                                            <asp:HyperLink ID="lnkVenta" runat="server" Text="Crear venta" NavigateUrl='<%# "~/GestionTributaria/GTVENTAS.aspx?idCli=" + Eval("codCliente") %>'></asp:HyperLink>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                            <PagerStyle PageSizes="10,20,50" AlwaysVisible="True" />
                        </MasterTableView>
                    </telerik:RadGrid>
                </div>
            </div>
        </div>
        </div>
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
