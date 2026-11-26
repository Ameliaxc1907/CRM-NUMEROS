<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="VentasConsultas.aspx.cs" Inherits="AspxMvc.GestionTributaria.VentasConsultas" %>
<%@ Register Src="~/GestionTributaria/VentasBaja.ascx" TagPrefix="uc" TagName="VentasBaja" %>
<%@ Register Src="~/Controls/BorradoresDeclaracionPanel.ascx" TagPrefix="uc" TagName="BorradoresDeclaracion" %>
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
        .report-filters-grid { display: grid; grid-template-columns: minmax(210px, 1.5fr) minmax(165px, .9fr) minmax(145px, .72fr) minmax(125px, .62fr) minmax(125px, .62fr) auto; align-items: end; gap: 12px; }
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
        .sale-status { display: inline-flex; align-items: center; justify-content: center; min-width: 86px; padding: 4px 9px; border-radius: 999px; font-size: 10px; font-weight: 800; letter-spacing: .03em; }
        .sale-status-active { border: 1px solid #86d5a1; background: #e9f9ef; color: #16733a; }
        .sale-status-inactive { border: 1px solid #f2adb3; background: #fff0f1; color: #b4232d; }
        .modern-radgrid tr.sale-inactive-grid-row > td { background-color: #fff8f8 !important; color: #6d5960; }
        .sale-grid-action { display: inline-flex; align-items: center; justify-content: center; min-width: 74px; padding: 5px 9px; border: 1px solid #c9d8e7; border-radius: 7px; background: #fff; color: #244763; font-size: 11px; font-weight: 700; text-decoration: none; }
        .sale-grid-action:hover { background: #f3f7fb; color: #143c62; text-decoration: none; }
        .sale-grid-action-reactivate { border-color: #73c991; background: #e9f9ef; color: #126333; }
        .sale-grid-action-reactivate:hover { background: #d9f3e2; color: #0c5429; }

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

        /* Estilos para botón de Anexo Patrimonial en la columna SERVICIO */
        .patrimonial-service-btn {
            background: transparent !important;
            border: none !important;
            padding: 3px 6px !important;
            color: #0056b3 !important;
            font-weight: 700 !important;
            text-align: left;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            text-decoration: underline !important;
            border-radius: 6px;
            transition: all 0.2s ease;
        }
        .patrimonial-service-btn:hover {
            color: #003d82 !important;
            background-color: #f0f7ff !important;
        }
        .patrimonial-service-badge {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 20px;
            height: 20px;
            border-radius: 50%;
            background: #ebf8ff;
            color: #2b6cb0;
            border: 1px solid #bee3f8;
            font-size: 10px;
            text-decoration: none !important;
            transition: transform 0.2s ease;
        }
        .patrimonial-service-btn:hover .patrimonial-service-badge {
            background: #bee3f8;
            color: #2c5282;
            transform: scale(1.1);
        }
        .patrimonial-service-btn.is-active-service {
            background-color: #ebf8ff !important;
            color: #1a365d !important;
        }
        .patrimonial-service-btn.is-active-service .patrimonial-service-badge {
            background: #3182ce;
            color: #ffffff;
            border-color: #2b6cb0;
        }

        /* Resaltado de fila activa en RadGrid */
        .modern-radgrid .patrimonial-active-grid-row > td {
            background-color: #f0f7ff !important;
            border-top: 1px solid #bee3f8 !important;
            border-bottom: 1px solid #bee3f8 !important;
        }
        .modern-radgrid .patrimonial-active-grid-row > td:first-child {
            border-left: 4px solid #3182ce !important;
        }

        /* Encabezado del panel de consulta de Anexo Patrimonial */
        .patrimonial-consulta-panel {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 4px 16px -2px rgba(0, 0, 0, 0.08);
            margin-top: 24px;
            padding: 24px;
            animation: fadeInPatrimonial 0.3s ease-in-out;
        }
        @keyframes fadeInPatrimonial {
            from { opacity: 0; transform: translateY(-8px); }
            to { opacity: 1; transform: translateY(0); }
        }
        .patrimonial-consulta-header-box {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            flex-wrap: wrap;
            gap: 16px;
            padding-bottom: 18px;
            margin-bottom: 20px;
            border-bottom: 1px solid #e2e8f0;
        }
        .patrimonial-consulta-title {
            margin: 4px 0 10px 0;
            font-size: 1.35rem;
            font-weight: 800;
            color: #0f172a;
            display: flex;
            align-items: center;
            letter-spacing: -0.01em;
        }
        .patrimonial-consulta-meta-chips {
            display: flex;
            flex-wrap: wrap;
            gap: 10px;
        }
        .patrimonial-meta-chip {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 4px 12px;
            font-size: 0.82rem;
            color: #334155;
        }
        .patrimonial-meta-chip strong {
            color: #0f172a;
        }
        .btn-cerrar-patrimonial {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 8px 16px;
            font-size: 0.85rem;
            font-weight: 600;
            color: #475569;
            background: #f1f5f9;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            text-decoration: none;
            transition: all 0.2s ease;
        }
        .btn-cerrar-patrimonial:hover {
            background: #e2e8f0;
            color: #0f172a;
            text-decoration: none;
        }

        /* En modo consulta: ocultar botones de creación y edición */
        .patrimonial-consulta-panel .patrimonial-actions-col,
        .patrimonial-consulta-panel .patrimonial-row-actions,
        .patrimonial-consulta-panel .patrimonial-add-button,
        .patrimonial-consulta-panel [data-patrimonial-add],
        .patrimonial-consulta-panel [data-patrimonial-add-pasivo],
        .patrimonial-consulta-panel [data-patrimonial-save-patrimonio],
        .patrimonial-consulta-panel #btnAutoCuadrarIndividual {
            display: none !important;
        }
        .patrimonial-consulta-panel .patrimonial-calc-input:not([readonly]) {
            background-color: #f8fafc !important;
            pointer-events: none;
        }
        .baja-tabs-bar { display: flex; gap: 8px; flex-wrap: wrap; margin: 0 0 16px; border-bottom: 2px solid #d6e4f2; padding-bottom: 10px; }
        .baja-tab-btn { display: inline-flex; align-items: center; gap: 7px; padding: 8px 16px; border-radius: 8px; border: 1px solid #c8d7e7; background: #fff; color: #244763; font-size: 13px; font-weight: 700; text-decoration: none; cursor: pointer; }
        .baja-tab-btn:hover { background: #f3f7fb; color: #1d5fd1; text-decoration: none; }
        .baja-tab-btn.is-active { background: #1d5fd1; border-color: #1d5fd1; color: #fff; }
        .baja-tab-badge { display: inline-flex; align-items: center; justify-content: center; min-width: 20px; height: 20px; padding: 0 6px; border-radius: 999px; font-size: 11px; font-weight: 700; background: rgba(29,95,209,.12); color: #1d5fd1; }
        .baja-tab-btn.is-active .baja-tab-badge { background: rgba(255,255,255,.22); color: #fff; }
        .baja-modal-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); z-index: 9999; display: flex; align-items: center; justify-content: center; padding: 16px; }
        .baja-modal-card { width: 100%; max-width: 520px; background: #fff; border-radius: 12px; box-shadow: 0 20px 45px rgba(15, 23, 42, 0.25); overflow: hidden; border: 1px solid #d6e4f2; }
        .baja-modal-head { display: flex; align-items: center; justify-content: space-between; padding: 14px 18px; background: #f8fbff; border-bottom: 1px solid #d6e4f2; }
        .baja-modal-head h4 { margin: 0; font-size: 16px; font-weight: 700; color: #183653; }
        .baja-modal-body { padding: 18px; font-size: 13px; color: #334155; }
        .baja-modal-meta { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 10px 12px; margin: 12px 0; font-size: 12px; line-height: 1.6; }
        .baja-modal-foot { display: flex; justify-content: flex-end; gap: 8px; padding: 12px 18px; background: #f8fbff; border-top: 1px solid #d6e4f2; }
        .baja-btn { display: inline-flex; align-items: center; gap: 6px; padding: 8px 14px; border-radius: 7px; font-size: 12px; font-weight: 700; text-decoration: none; border: 1px solid transparent; cursor: pointer; }
        .baja-btn-primary { background: #1d5fd1; color: #fff; border-color: #1d5fd1; }
        .baja-btn-primary:hover { background: #174da9; color: #fff; text-decoration: none; }
        .baja-btn-danger { background: #dc2626; color: #fff; border-color: #dc2626; }
        .baja-btn-danger:hover { background: #b91c1c; color: #fff; text-decoration: none; }
        .baja-btn-secondary { background: #fff; color: #334155; border-color: #cbd5e1; }
        .baja-btn-secondary:hover { background: #f1f5f9; color: #0f172a; text-decoration: none; }
        .baja-status-pill { display: inline-block; padding: 3px 8px; border-radius: 999px; font-size: 11px; font-weight: 700; }
        .baja-status-pend { background: #fef3c7; color: #92400e; }
        .baja-status-resp { background: #ffedd5; color: #9a3412; }
        .baja-status-aprob { background: #dbeafe; color: #1e40af; }
        .baja-status-ejec { background: #dcfce7; color: #166534; }
        .baja-status-rech { background: #fee2e2; color: #991b1b; }
    </style>
    <link rel="stylesheet" href="../Content/ventas-servicios.css?v=20260909-consultapat" />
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
    <div class="baja-tabs-bar" role="tablist" aria-label="Vistas de Consulta y Bajas">
        <asp:LinkButton ID="btnTabVentas" runat="server" CssClass="baja-tab-btn is-active" OnClick="btnTabVentas_Click" CausesValidation="false">
            <i class="fas fa-table" aria-hidden="true"></i> Consulta de Ventas
        </asp:LinkButton>
        <asp:LinkButton ID="btnTabSolicitudesBaja" runat="server" CssClass="baja-tab-btn" OnClick="btnTabSolicitudesBaja_Click" Visible="False" CausesValidation="false">
            <i class="fas fa-user-shield" aria-hidden="true"></i> Solicitudes de Baja
            <asp:Label ID="lblBadgePendientesBaja" runat="server" CssClass="baja-tab-badge" Text="0" />
        </asp:LinkButton>
        <asp:LinkButton ID="btnTabMisSolicitudes" runat="server" CssClass="baja-tab-btn" OnClick="btnTabMisSolicitudes_Click" CausesValidation="false">
            <i class="fas fa-clipboard-list" aria-hidden="true"></i> Mis Solicitudes de Baja
        </asp:LinkButton>
    </div>

    <asp:Panel ID="pnlConsultaVentas" runat="server">
    <uc:BorradoresDeclaracion ID="panelBorradoresDeclaracion" runat="server" OnRespuestaRegistrada="PanelBorradores_RespuestaRegistrada" />
    <section class="table-search-card report-filters" aria-label="Filtros de ventas">
        <div class="report-filters-heading">
            <h3><i class="fas fa-filter" aria-hidden="true"></i> Filtrar ventas</h3>
            <span>Encuentre transacciones por cliente, servicio o fecha de registro.</span>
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
            <label>Servicio</label>
            <asp:TextBox ID="txtFiltroServicio" runat="server" CssClass="report-filter-input" placeholder="Ej. Declaración IVA" />
        </div>
        <div class="report-filter-field">
            <label>Estado</label>
            <asp:DropDownList ID="ddlFiltroEstadoVenta" runat="server" CssClass="report-filter-input"
                AutoPostBack="true" OnSelectedIndexChanged="ddlFiltroEstadoVenta_SelectedIndexChanged">
                <asp:ListItem Value="ACTIVAS" Selected="True">Ventas activas</asp:ListItem>
                <asp:ListItem Value="DESACTIVADAS">Servicios dados de baja</asp:ListItem>
                <asp:ListItem Value="TODAS">Todas las ventas</asp:ListItem>
            </asp:DropDownList>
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
            <asp:LinkButton ID="btnBuscarNombre" runat="server" CssClass="table-search-button" OnClick="btnBuscarNombre_Click" ToolTip="Buscar por nombre" data-consultar-auto="1" CausesValidation="false"><i class="fas fa-search" aria-hidden="true"></i><span class="visually-hidden-local">Buscar</span></asp:LinkButton>
            <asp:LinkButton ID="btnLimpiarNombre" runat="server" CssClass="table-search-button secondary" OnClick="btnLimpiarNombre_Click" ToolTip="Limpiar búsqueda"><i class="fas fa-times" aria-hidden="true"></i><span class="visually-hidden-local">Limpiar</span></asp:LinkButton>
        </div>
        </div>
        <p class="report-filter-hint">Para un filtro puntual, escriba debajo del encabezado de la columna y presione Enter.</p>
    </section>

    <div class="summary-container-modern crm-table-panel" aria-labelledby="crmConsultaResultadosTitulo">
        <div class="section-divider-center crm-section-header">
            <span id="crmConsultaResultadosTitulo">Resultados de Venta</span>
        </div>
        
        <uc:VentasBaja ID="bandejaBajas" runat="server" Visible="false" />
        <div id="resultadosVentas" runat="server" class="grid-box crm-section-body crm-scroll-region" role="region" aria-label="Resultados de la consulta de ventas">
            <div class="grid-filter-toolbar">
                <span>Use filtros por columna para una búsqueda más específica.</span>
                <button type="button" class="grid-filter-toggle" style="background: #0056b3 !important; background-color: #0056b3 !important; background-image: none !important; border-color: #004494 !important; color: #ffffff !important;" aria-expanded="false" onclick="toggleGridFilters(this)"><i class="fas fa-filter" aria-hidden="true" style="color: #ffffff !important;"></i><span style="color: #ffffff !important;">Mostrar filtros</span></button>
            </div>
            <telerik:RadGrid ID="RadGrid1" runat="server" ShowFooter="true" CssClass="modern-radgrid" RenderMode="Lightweight"
                AllowPaging="True" PageSize="20"
                AllowFilteringByColumn="True" AllowSorting="True" FilterType="Classic"
                EnableHeaderContextMenu="false" EnableHeaderContextFilterMenu="false"
                OnNeedDataSource="RadGrid1_NeedDataSource" OnItemCommand="RadGrid1_ItemCommand"
                OnItemDataBound="RadGrid1_ItemDataBound">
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
                        <telerik:GridTemplateColumn DataField="SERVICIO" HeaderText="SERVICIO" UniqueName="SERVICIO" SortExpression="SERVICIO" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por servicio" FilterControlToolTip="Escriba y presione Enter">
                            <ItemTemplate>
                                <asp:LinkButton ID="lnkServicioPatrimonial" runat="server" CommandName="VerPatrimonial"
                                    Visible='<%# EsAnexoPatrimonial(Eval("SERVICIO")) %>'
                                    CssClass='<%# "patrimonial-service-btn" + (EstaAbiertoPatrimonial(Eval("COD")) ? " is-active-service" : "") %>'
                                    ToolTip="Haga clic para desplegar la información registrada del Anexo Patrimonial">
                                    <i class="fas fa-landmark" style="color:#0056b3; margin-right:4px;"></i>
                                    <span><%# Eval("SERVICIO") %></span>
                                    <span class="patrimonial-service-badge"><i class='<%# "fas " + (EstaAbiertoPatrimonial(Eval("COD")) ? "fa-chevron-up" : "fa-chevron-down") %>' style="font-size:10px;"></i></span>
                                </asp:LinkButton>
                                <asp:Label ID="lblServicioNormal" runat="server"
                                    Text='<%# Eval("SERVICIO") %>'
                                    Visible='<%# !EsAnexoPatrimonial(Eval("SERVICIO")) %>'></asp:Label>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>
                        
                        <telerik:GridBoundColumn DataField="tiempo" HeaderText="DETALLE" UniqueName="tiempo" AllowFiltering="false"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="fechaIngreso" HeaderText="REGISTRO" UniqueName="fechaIngreso" DataType="System.DateTime" DataFormatString="{0:dd/MM/yyyy}" AllowFiltering="false"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="VENDEDOR" HeaderText="VENDEDOR" UniqueName="VENDEDOR" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por vendedor" FilterControlToolTip="Escriba y presione Enter"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="origen" HeaderText="P. VENTA" UniqueName="origen" CurrentFilterFunction="Contains" AutoPostBackOnFilter="true" ShowFilterIcon="false" FilterControlAltText="Filtrar por punto de venta" FilterControlToolTip="Escriba y presione Enter"></telerik:GridBoundColumn>

                        <telerik:GridTemplateColumn DataField="ESTADO_VENTA" HeaderText="ESTADO" UniqueName="ESTADO_VENTA" AllowFiltering="false">
                            <HeaderStyle Width="110px" />
                            <ItemTemplate>
                                <asp:Label ID="lblEstadoVenta" runat="server"
                                    CssClass='<%# ObtenerClaseEstadoVenta(Eval("ESTADO_VENTA")) %>'
                                    Text='<%# Eval("ESTADO_VENTA") %>'></asp:Label>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn DataField="EstadoBorrador" HeaderText="BORRADOR" UniqueName="EstadoBorrador" AllowFiltering="false">
                            <HeaderStyle Width="120px" />
                            <ItemTemplate>
                                <span class="declaration-drafts-grid-status"><%#: TextoEstadoBorrador(Eval("EstadoBorrador")) %></span>
                                <asp:Button ID="btnVerBorradores" runat="server" Text="Ver borradores" CommandName="VerBorradores"
                                    CausesValidation="false" UseSubmitBehavior="false" CssClass="declaration-drafts-trigger declaration-drafts-trigger--grid"
                                    aria-haspopup="dialog" data-draft-grid-sale='<%# Convert.ToString(Eval("COD")) %>'
                                    Visible='<%# Convert.ToBoolean(Eval("TieneBorradores")) %>' />
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="ARCHIVOS" UniqueName="ArchivosServicio" AllowFiltering="false">
                            <HeaderStyle Width="110px" />
                            <ItemTemplate>
                                <asp:HyperLink runat="server" Text="PDF / ZIP" Target="_blank"
                                    Visible='<%# TieneArchivosServicio(Eval("ServicioId")) %>'
                                    NavigateUrl='<%# "~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + Eval("COD") %>' />
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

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
                        <telerik:GridTemplateColumn UniqueName="DesactivarVenta" AllowFiltering="false">
                            <HeaderStyle Width="110px" />
                            <ItemTemplate>
                                <asp:LinkButton ID="btnDesactivarVenta" runat="server"
                                    CommandName="DesactivarVenta" Text="Desactivar"
                                    CssClass="sale-grid-action"
                                    Visible='<%# !EsVentaDesactivada(Eval("ESTADO_VENTA")) %>'></asp:LinkButton>
                                <asp:LinkButton ID="btnReactivarVenta" runat="server"
                                    CommandName="ReactivarVenta" Text="Reactivar"
                                    CssClass="sale-grid-action sale-grid-action-reactivate"
                                    Visible='<%# PuedeConsultarBajas() && EsVentaDesactivada(Eval("ESTADO_VENTA")) %>'
                                    OnClientClick="return confirm('¿Reactivar esta venta?');"></asp:LinkButton>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>
                    </Columns>
                    <PagerStyle PageSizes="10,20,50" AlwaysVisible="True" />
                </MasterTableView>
            </telerik:RadGrid>
        </div>

        <!-- PANEL DESPLEGABLE DE INFORMACIÓN REGISTRADA (ANEXO PATRIMONIAL) -->
        <asp:Panel ID="pnlDetallePatrimonial" runat="server" Visible="False" CssClass="patrimonial-panel patrimonial-consulta-panel crm-section">
            <asp:HiddenField ID="hfPatrimonialData" runat="server" Value="[]" />
            <asp:HiddenField ID="hfPatrimonialSec" runat="server" Value="" />
            <asp:HiddenField ID="hfPatrimonialLoadedFor" runat="server" Value="" />
            <asp:Button ID="btnPatrimonialRecalcular" runat="server" Text="Recalcular anexo" CssClass="patrimonial-server-trigger" UseSubmitBehavior="False" style="display:none;" />

            <!-- ENCABEZADO DE CONSULTA DEL SERVICIO -->
            <div class="patrimonial-consulta-header-box">
                <div class="patrimonial-consulta-title-wrap">
                    <span class="patrimonial-grid-kicker">INFORMACIÓN REGISTRADA DEL SERVICIO</span>
                    <h3 class="patrimonial-consulta-title">
                        <i class="fas fa-landmark text-primary me-2"></i>
                        Anexo Patrimonial — Proceso <asp:Label ID="lblPatProceso" runat="server" CssClass="text-primary font-bold" />
                    </h3>
                    <div class="patrimonial-consulta-meta-chips">
                        <span class="patrimonial-meta-chip"><i class="fas fa-user text-muted"></i> <strong>Cliente:</strong> <asp:Label ID="lblPatCliente" runat="server" /></span>
                        <span class="patrimonial-meta-chip"><i class="fas fa-id-card text-muted"></i> <strong>RUC / CI:</strong> <asp:Label ID="lblPatRuc" runat="server" /></span>
                        <span class="patrimonial-meta-chip"><i class="fas fa-calendar-alt text-muted"></i> <strong>Año fiscal:</strong> <asp:Label ID="lblPatAnio" runat="server" /></span>
                        <span class="patrimonial-meta-chip"><i class="fas fa-dollar-sign text-muted"></i> <strong>Total venta:</strong> <asp:Label ID="lblPatTotal" runat="server" /></span>
                    </div>
                </div>
                <div class="patrimonial-consulta-actions-wrap">
                    <asp:LinkButton ID="btnCerrarPatrimonial" runat="server" OnClick="btnCerrarPatrimonial_Click" CssClass="btn-cerrar-patrimonial" ToolTip="Cerrar y colapsar detalle">
                        <i class="fas fa-times me-1"></i> Cerrar detalle
                    </asp:LinkButton>
                </div>
            </div>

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

            <!-- CONTENIDO 1: ACTIVOS -->
            <div class="patrimonial-section-view" data-tab-view="activos">
                <div class="patrimonial-header">
                    <div>
                        <span class="patrimonial-eyebrow">Activos del declarante</span>
                        <h4>Categorías de Activos (A – H)</h4>
                        <p>Seleccione una categoría para revisar los bienes y derechos registrados.</p>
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
                        <span class="patrimonial-dimm-hint">Haga clic en una categoría para consultar los registros detallados</span>
                    </div>
                    <div class="patrimonial-grid-wrap patrimonial-dimm-table-wrap">
                        <table class="patrimonial-dimm-summary-table">
                            <thead>
                                <tr>
                                    <th style="width: 44px; text-align: center;">Cód</th>
                                    <th>Tipo de activo</th>
                                    <th style="width: 100px; text-align: center;">Registros</th>
                                    <th style="width: 160px; text-align: right;">Valor</th>
                                    <th style="width: 110px; text-align: center;">Acción</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr data-cat-row="A" class="is-selected">
                                    <td class="text-center"><span class="dimm-cat-tag">A</span></td>
                                    <td class="patrimonial-cat-name-cell">Dinero en efectivo e inversiones en instituciones financieras y otras del país y del exterior</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="A">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="A">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="A">Ver registros</button></td>
                                </tr>
                                <tr data-cat-row="B">
                                    <td class="text-center"><span class="dimm-cat-tag">B</span></td>
                                    <td class="patrimonial-cat-name-cell">Derechos representativos de capital</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="B">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="B">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="B">Ver registros</button></td>
                                </tr>
                                <tr data-cat-row="C">
                                    <td class="text-center"><span class="dimm-cat-tag">C</span></td>
                                    <td class="patrimonial-cat-name-cell">Cuentas y documentos por cobrar</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="C">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="C">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="C">Ver registros</button></td>
                                </tr>
                                <tr data-cat-row="D">
                                    <td class="text-center"><span class="dimm-cat-tag">D</span></td>
                                    <td class="patrimonial-cat-name-cell">Bienes muebles</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="D">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="D">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="D">Ver registros</button></td>
                                </tr>
                                <tr data-cat-row="E">
                                    <td class="text-center"><span class="dimm-cat-tag">E</span></td>
                                    <td class="patrimonial-cat-name-cell">Vehículos motorizados terrestres, naves y aeronaves</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="E">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="E">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="E">Ver registros</button></td>
                                </tr>
                                <tr data-cat-row="F">
                                    <td class="text-center"><span class="dimm-cat-tag">F</span></td>
                                    <td class="patrimonial-cat-name-cell">Derechos</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="F">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="F">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="F">Ver registros</button></td>
                                </tr>
                                <tr data-cat-row="G">
                                    <td class="text-center"><span class="dimm-cat-tag">G</span></td>
                                    <td class="patrimonial-cat-name-cell">Bienes inmuebles</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="G">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="G">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="G">Ver registros</button></td>
                                </tr>
                                <tr data-cat-row="H">
                                    <td class="text-center"><span class="dimm-cat-tag">H</span></td>
                                    <td class="patrimonial-cat-name-cell">Otros activos</td>
                                    <td class="text-center"><span class="dimm-count-badge" data-summary-count="H">0</span></td>
                                    <td class="text-right font-bold patrimonial-val-cell"><span data-summary-val="H">$ 0,00</span></td>
                                    <td class="text-center"><button type="button" class="patrimonial-mini-btn" data-select-category="H">Ver registros</button></td>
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
                    </div>
                    <div class="patrimonial-grid-wrap">
                        <table class="patrimonial-grid">
                            <thead></thead>
                            <tbody></tbody>
                        </table>
                    </div>
                    <div class="patrimonial-empty">
                        <span class="patrimonial-empty-icon" aria-hidden="true">ℹ</span>
                        <strong>No hay registros ingresados en esta categoría</strong>
                        <span>Esta categoría no cuenta con bienes registrados para este periodo fiscal.</span>
                    </div>
                </section>

                <div class="patrimonial-nav-row">
                    <span></span>
                    <button type="button" class="patrimonial-primary-button patrimonial-nav-button" data-nav-to="pasivos">
                        Ver información de pasivos →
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
                                </tr>
                            </thead>
                            <tbody></tbody>
                        </table>
                    </div>
                    <div class="patrimonial-empty patrimonial-pasivos-empty">
                        <span class="patrimonial-empty-icon" aria-hidden="true">ℹ</span>
                        <strong>No hay pasivos registrados</strong>
                        <span>No se ingresaron obligaciones o deudas pendientes para este periodo.</span>
                    </div>

                    <!-- BARRA INFERIOR DE PASIVOS AL ESTILO DIMM -->
                    <div class="patrimonial-dimm-table-footer">
                        <div class="patrimonial-dimm-total-inline">
                            <label>Total Pasivos:</label>
                            <span class="patrimonial-dimm-total-box" data-summary-pasivos-footer-val>$ 0,00</span>
                        </div>
                    </div>
                </section>

                <div class="patrimonial-nav-row">
                    <button type="button" class="patrimonial-secondary-button" data-nav-to="activos">
                        ← Volver a Activos
                    </button>
                    <button type="button" class="patrimonial-primary-button patrimonial-nav-button" data-nav-to="patrimonio">
                        Ver información del patrimonio →
                    </button>
                </div>
            </div>

            <!-- CONTENIDO 3: PATRIMONIO -->
            <div class="patrimonial-section-view" data-tab-view="patrimonio" hidden>
                <div class="patrimonial-header">
                    <div>
                        <span class="patrimonial-eyebrow">Declaración Patrimonial SRI</span>
                        <h4>Patrimonio Neto, Distribución y Declaración DIMM</h4>
                        <p>Resumen de cálculos patrimoniales y distribución oficial para el SRI.</p>
                    </div>
                </div>

                <!-- PANELES OFICIALES DIMM SRI -->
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
                                    <input type="text" id="patCalcTotalActivo" class="patrimonial-calc-input is-readonly" readonly="readonly" value="$ 0,00" />
                                </div>
                                <div class="patrimonial-calc-item">
                                    <label>Total pasivo (B):</label>
                                    <input type="text" id="patCalcTotalPasivo" class="patrimonial-calc-input is-readonly" readonly="readonly" value="$ 0,00" />
                                </div>
                                <div class="patrimonial-calc-item patrimonial-calc-item--highlight">
                                    <label>Total patrimonio (A - B):</label>
                                    <input type="text" id="patCalcTotalPatrimonio" class="patrimonial-calc-input is-highlight is-readonly" readonly="readonly" value="$ 0,00" />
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
                                    <input type="number" step="0.01" min="0" id="patAtribuibleHijos" name="atribuibleHijos" class="patrimonial-calc-input is-readonly" readonly="readonly" value="0.00" />
                                </div>
                                <div class="patrimonial-calc-item">
                                    <label for="patSociedadConyugal">Patrimonio de la sociedad conyugal o unión de hecho:</label>
                                    <input type="number" step="0.01" min="0" id="patSociedadConyugal" name="sociedadConyugal" class="patrimonial-calc-input is-readonly" readonly="readonly" value="0.00" />
                                </div>
                                <div class="patrimonial-calc-item">
                                    <label for="patIndividual">Patrimonio individual del declarante:</label>
                                    <input type="number" step="0.01" min="0" id="patIndividual" name="individual" class="patrimonial-calc-input is-readonly" readonly="readonly" value="0.00" />
                                </div>
                            </div>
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
                                    <input type="text" id="patVarActual" class="patrimonial-calc-input is-readonly" readonly="readonly" value="$ 0,00" />
                                </div>
                                <div class="patrimonial-calc-item">
                                    <label for="patAnioAnterior">Patrimonio del año anterior:</label>
                                    <input type="number" step="0.01" min="0" id="patAnioAnterior" name="anioAnterior" class="patrimonial-calc-input is-readonly" readonly="readonly" value="0.00" />
                                </div>
                                <div class="patrimonial-calc-item">
                                    <label>Crecimiento patrimonial:</label>
                                    <input type="text" id="patVarCrecimiento" class="patrimonial-calc-input is-readonly" readonly="readonly" value="$ 0,00" />
                                </div>
                                <div class="patrimonial-calc-item">
                                    <label>Decrecimiento patrimonial:</label>
                                    <input type="text" id="patVarDecrecimiento" class="patrimonial-calc-input is-readonly" readonly="readonly" value="$ 0,00" />
                                </div>
                            </div>
                        </div>
                    </div>

                    <!-- BLOQUE 4: IDENTIFICACIÓN DE LA DECLARACIÓN SRI DIMM -->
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
                                    <span class="patrimonial-meta-label">Cónyuge / Conviviente:</span>
                                    <strong class="patrimonial-meta-val" id="patXmlPreviewConyuge">—</strong>
                                </div>
                            </div>
                            <p class="patrimonial-dimm-note">✓ Los datos del declarante corresponden a la información registrada al momento de la venta.</p>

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
                            <h4 id="patrimonialModalTitle" class="patrimonial-modal-title">Detalle del registro</h4>
                        </div>
                        <button type="button" class="patrimonial-modal-close" data-patrimonial-close aria-label="Cerrar">×</button>
                    </div>
                    <div class="patrimonial-modal-form"></div>
                    <div class="patrimonial-modal-footer">
                        <button type="button" class="patrimonial-secondary-button app-dialog-close" data-patrimonial-close aria-label="Cerrar" title="Cerrar">&times;</button>
                    </div>
                </div>
            </div>
        </asp:Panel>
    </div>
    </asp:Panel>

    <asp:Panel ID="pnlSolicitudesBaja" runat="server" Visible="False" CssClass="summary-container-modern crm-table-panel">
        <div class="section-divider-center crm-section-header">
            <span>Solicitudes de Desactivación Asignadas</span>
        </div>
        <div class="grid-box crm-section-body">
            <div style="display:flex; align-items:center; justify-content:space-between; gap:12px; margin-bottom:12px; flex-wrap:wrap;">
                <div style="display:flex; align-items:center; gap:8px;">
                    <label for="ddlFiltroEstadoSolicitud" style="font-weight:700; font-size:12px; color:#183653; margin:0;">Estado:</label>
                    <asp:DropDownList ID="ddlFiltroEstadoSolicitud" runat="server" CssClass="report-filter-input" style="width:auto; min-width:210px;" AutoPostBack="True" OnSelectedIndexChanged="ddlFiltroEstadoSolicitud_SelectedIndexChanged">
                        <asp:ListItem Value="PENDIENTES" Selected="True">Pendientes / Por ejecutar</asp:ListItem>
                        <asp:ListItem Value="PENDIENTE_APROBACION">Pendiente de aprobación</asp:ListItem>
                        <asp:ListItem Value="PENDIENTE_RESPONSABLE">Pendiente de responsable</asp:ListItem>
                        <asp:ListItem Value="APROBADA">Aprobada (pendiente ejecución)</asp:ListItem>
                        <asp:ListItem Value="EJECUTADA">Ejecutada</asp:ListItem>
                        <asp:ListItem Value="RECHAZADA">Rechazada</asp:ListItem>
                        <asp:ListItem Value="TODAS">Todas</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <asp:LinkButton ID="btnRefrescarSolicitudes" runat="server" CssClass="baja-btn baja-btn-secondary" OnClick="btnRefrescarSolicitudes_Click" CausesValidation="false">
                    <i class="fas fa-sync-alt" aria-hidden="true"></i> Actualizar
                </asp:LinkButton>
            </div>
            <telerik:RadGrid ID="RadGridSolicitudesBaja" runat="server" CssClass="modern-radgrid" RenderMode="Lightweight"
                AllowSorting="True" AutoGenerateColumns="False" OnNeedDataSource="RadGridSolicitudesBaja_NeedDataSource"
                OnItemCommand="RadGridSolicitudesBaja_ItemCommand">
                <MasterTableView DataKeyNames="IdSolicitud" NoMasterRecordsText="No hay solicitudes de baja para mostrar.">
                    <Columns>
                        <telerik:GridBoundColumn DataField="IdSolicitud" HeaderText="N° SOL." UniqueName="IdSolicitud"><HeaderStyle Width="75px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="ClienteNombre" HeaderText="CLIENTE" UniqueName="ClienteNombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="ClienteIdentificacion" HeaderText="IDENTIFICACIÓN" UniqueName="ClienteIdentificacion"><HeaderStyle Width="120px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="ServicioNombre" HeaderText="SERVICIO" UniqueName="ServicioNombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Proceso" HeaderText="VENTA / PROCESO" UniqueName="Proceso"><HeaderStyle Width="115px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="AreaCodigo" HeaderText="ÁREA" UniqueName="AreaCodigo"><HeaderStyle Width="105px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="SolicitanteNombre" HeaderText="SOLICITANTE" UniqueName="SolicitanteNombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="FechaSolicitud" HeaderText="FECHA" UniqueName="FechaSolicitud" DataFormatString="{0:dd/MM/yyyy HH:mm}"><HeaderStyle Width="130px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="MotivoSolicitud" HeaderText="MOTIVO" UniqueName="MotivoSolicitud"></telerik:GridBoundColumn>
                        <telerik:GridTemplateColumn HeaderText="ESTADO" UniqueName="EstadoSol">
                            <HeaderStyle Width="145px" />
                            <ItemTemplate>
                                <span class='<%# ObtenerClaseEstadoSolicitud(Eval("Estado")) %>'><%# Eval("Estado") %></span>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>
                        <telerik:GridTemplateColumn HeaderText="ACCIONES" UniqueName="AccionesSol">
                            <HeaderStyle Width="190px" />
                            <ItemTemplate>
                                <div style="display:flex; gap:6px; flex-wrap:wrap;">
                                    <asp:LinkButton ID="btnAprobarSol" runat="server" CommandName="AbrirAprobar" CommandArgument='<%# Eval("IdSolicitud") %>'
                                        CssClass="baja-btn baja-btn-primary" style="padding:4px 9px;"
                                        Visible='<%# PuedeAprobarORechazarFila(Eval("Estado"), Eval("UsuarioSolicitanteId")) %>' CausesValidation="false">Aprobar</asp:LinkButton>
                                    <asp:LinkButton ID="btnRechazarSol" runat="server" CommandName="AbrirRechazar" CommandArgument='<%# Eval("IdSolicitud") %>'
                                        CssClass="baja-btn baja-btn-danger" style="padding:4px 9px;"
                                        Visible='<%# PuedeAprobarORechazarFila(Eval("Estado"), Eval("UsuarioSolicitanteId")) %>' CausesValidation="false">Rechazar</asp:LinkButton>
                                    <asp:LinkButton ID="btnReintentarBaja" runat="server" CommandName="ReintentarEjecucion" CommandArgument='<%# Eval("IdSolicitud") %>'
                                        CssClass="baja-btn baja-btn-primary" style="padding:4px 9px;"
                                        Visible='<%# string.Equals(Convert.ToString(Eval("Estado")), "APROBADA", StringComparison.OrdinalIgnoreCase) %>' CausesValidation="false">Reintentar baja</asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlMisSolicitudesBaja" runat="server" Visible="False" CssClass="summary-container-modern crm-table-panel">
        <div class="section-divider-center crm-section-header">
            <span>Mis Solicitudes de Desactivación</span>
        </div>
        <div class="grid-box crm-section-body">
            <telerik:RadGrid ID="RadGridMisSolicitudes" runat="server" CssClass="modern-radgrid" RenderMode="Lightweight"
                AllowSorting="True" AutoGenerateColumns="False" OnNeedDataSource="RadGridMisSolicitudes_NeedDataSource">
                <MasterTableView DataKeyNames="IdSolicitud" NoMasterRecordsText="No ha generado solicitudes de desactivación.">
                    <Columns>
                        <telerik:GridBoundColumn DataField="IdSolicitud" HeaderText="N° SOL." UniqueName="IdSolicitud"><HeaderStyle Width="75px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="ClienteNombre" HeaderText="CLIENTE" UniqueName="ClienteNombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="ServicioNombre" HeaderText="SERVICIO" UniqueName="ServicioNombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Proceso" HeaderText="PROCESO" UniqueName="Proceso"><HeaderStyle Width="110px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="AreaCodigo" HeaderText="ÁREA" UniqueName="AreaCodigo"><HeaderStyle Width="105px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="FechaSolicitud" HeaderText="FECHA" UniqueName="FechaSolicitud" DataFormatString="{0:dd/MM/yyyy HH:mm}"><HeaderStyle Width="130px" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="MotivoSolicitud" HeaderText="MOTIVO SOLICITUD" UniqueName="MotivoSolicitud"></telerik:GridBoundColumn>
                        <telerik:GridTemplateColumn HeaderText="ESTADO" UniqueName="EstadoMiSol">
                            <HeaderStyle Width="145px" />
                            <ItemTemplate>
                                <span class='<%# ObtenerClaseEstadoSolicitud(Eval("Estado")) %>'><%# Eval("Estado") %></span>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>
                        <telerik:GridBoundColumn DataField="ResolutorNombre" HeaderText="RESUELTO POR" UniqueName="ResolutorNombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="MotivoResolucion" HeaderText="OBSERVACIÓN / MOTIVO RESOLUCIÓN" UniqueName="MotivoResolucion"></telerik:GridBoundColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlModalSolicitudBaja" runat="server" Visible="False" CssClass="baja-modal-backdrop">
        <div class="baja-modal-card" role="dialog" aria-modal="true" aria-labelledby="lblTituloModalBaja">
            <div class="baja-modal-head">
                <h4 id="lblTituloModalBaja"><i class="fas fa-shield-alt text-primary" aria-hidden="true"></i> Autorización requerida</h4>
            </div>
            <div class="baja-modal-body">
                <asp:HiddenField ID="hfBajaVentaId" runat="server" Value="" />
                <p style="margin:0 0 8px;">Para desactivar este servicio se necesita la confirmación de Gerencia General o Administración. ¿Deseas generar una solicitud de autorización?</p>
                <div class="baja-modal-meta">
                    <div><strong>Proceso / Venta:</strong> <asp:Label ID="lblBajaProceso" runat="server" /></div>
                    <div><strong>Cliente:</strong> <asp:Label ID="lblBajaCliente" runat="server" /></div>
                    <div><strong>Servicio:</strong> <asp:Label ID="lblBajaServicio" runat="server" /></div>
                    <div><strong>Área detectada:</strong> <asp:Label ID="lblBajaArea" runat="server" /></div>
                </div>
                <label for="txtMotivoSolicitudBaja" style="display:block; font-weight:700; font-size:12px; color:#183653; margin-bottom:4px;">Motivo de la solicitud *</label>
                <asp:TextBox ID="txtMotivoSolicitudBaja" runat="server" TextMode="MultiLine" Rows="3" MaxLength="500" CssClass="report-filter-input" style="height:auto; padding:8px 10px;" placeholder="Explique brevemente el motivo de la desactivación" />
            </div>
            <div class="baja-modal-foot">
                <asp:LinkButton ID="btnCancelarModalBaja" runat="server" CssClass="baja-btn baja-btn-secondary" OnClick="btnCancelarModalBaja_Click" CausesValidation="false">Cancelar</asp:LinkButton>
                <asp:LinkButton ID="btnConfirmarGenerarSolicitud" runat="server" CssClass="baja-btn baja-btn-primary" OnClick="btnConfirmarGenerarSolicitud_Click" OnClientClick="if(this.dataset.submitted==='1'){return false;}this.dataset.submitted='1';this.style.opacity='0.6';this.style.pointerEvents='none';" CausesValidation="false">Generar solicitud</asp:LinkButton>
            </div>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlModalResolucionBaja" runat="server" Visible="False" CssClass="baja-modal-backdrop">
        <div class="baja-modal-card" role="dialog" aria-modal="true" aria-labelledby="lblTituloModalResolucion">
            <div class="baja-modal-head">
                <h4 id="lblTituloModalResolucion"><asp:Label ID="lblTituloResolucionBaja" runat="server" Text="Confirmar resolución" /></h4>
            </div>
            <div class="baja-modal-body">
                <asp:HiddenField ID="hfResolucionSolicitudId" runat="server" Value="" />
                <asp:HiddenField ID="hfResolucionAccion" runat="server" Value="" />
                <p style="margin:0 0 8px;"><asp:Label ID="lblMensajeResolucionBaja" runat="server" /></p>
                <label for="txtMotivoResolucionBaja" style="display:block; font-weight:700; font-size:12px; color:#183653; margin-bottom:4px;">
                    <asp:Label ID="lblEtiquetaMotivoResolucion" runat="server" Text="Comentario / Motivo" />
                </label>
                <asp:TextBox ID="txtMotivoResolucionBaja" runat="server" TextMode="MultiLine" Rows="3" MaxLength="500" CssClass="report-filter-input" style="height:auto; padding:8px 10px;" placeholder="Ingrese el motivo o comentario de resolución" />
            </div>
            <div class="baja-modal-foot">
                <asp:LinkButton ID="btnCancelarResolucionBaja" runat="server" CssClass="baja-btn baja-btn-secondary" OnClick="btnCancelarResolucionBaja_Click" CausesValidation="false">Cancelar</asp:LinkButton>
                <asp:LinkButton ID="btnConfirmarResolucionBaja" runat="server" CssClass="baja-btn baja-btn-primary" OnClick="btnConfirmarResolucionBaja_Click" OnClientClick="if(this.dataset.submitted==='1'){return false;}this.dataset.submitted='1';this.style.opacity='0.6';this.style.pointerEvents='none';" CausesValidation="false">Confirmar</asp:LinkButton>
            </div>
        </div>
    </asp:Panel>
</div>

<asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
<asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
    </telerik:RadAjaxPanel>
    <script type="text/javascript" src="../Scripts/ventas-anexo-patrimonial.js?v=20260909-consultapat"></script>
    <script type="text/javascript">
        function toggleGridFilters(button) {
            var grid = button.closest('.grid-box').querySelector('.modern-radgrid');
            var visible = grid.classList.toggle('grid-filters-visible');
            button.setAttribute('aria-expanded', visible ? 'true' : 'false');
            button.querySelector('span').textContent = visible ? 'Ocultar filtros' : 'Mostrar filtros';
        }
    </script>
</asp:Content>
