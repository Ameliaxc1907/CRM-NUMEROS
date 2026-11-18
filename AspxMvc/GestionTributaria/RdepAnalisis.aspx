<%@ Page Title="Análisis - Anexo Relación Dependencia" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="RdepAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.RdepAnalisis" MaintainScrollPositionOnPostBack="true" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="../css/font-awesome.css" />
    <style>
        .rdep-page-container {
            width: 100%;
            max-width: 1580px;
            margin: 10px auto 40px auto;
            padding: 0 16px;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            color: #0f172a;
            box-sizing: border-box;
        }

        /* Barra superior DIMM */
        .dimm-top-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 12px;
            padding: 4px 2px;
            margin-bottom: 8px;
        }
        .dimm-title-meta {
            display: flex;
            align-items: center;
            gap: 12px;
            font-size: 1.25rem;
            font-weight: 800;
            color: #075985;
        }
        .dimm-title-meta .badge-anio {
            background: #0284c7;
            color: #ffffff;
            font-size: 0.88rem;
            padding: 3px 10px;
            border-radius: 6px;
            font-weight: 700;
        }

        /* Encabezado Corporativo Flujo */
        .header-minimalist {
            background-color: #ffffff;
            padding: 14px 20px;
            border-radius: 8px;
            border: 1px solid #cce4f5;
            border-top: 4px solid #0284c7;
            box-shadow: 0 3px 12px rgba(2, 132, 199, 0.05);
            margin-bottom: 16px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 14px;
            flex-wrap: wrap;
        }
        .header-subtitle {
            display: block;
            color: #0284c7;
            font-size: 0.74rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.08em;
            margin-bottom: 2px;
        }
        .main-title {
            color: #075985;
            font-weight: 800;
            font-size: 1.4rem;
            margin: 0;
            letter-spacing: -0.01em;
        }

        /* Botones estilo Flujo de Análisis */
        .btn-action-primary,
        input[type="submit"].btn-action-primary,
        input[type="button"].btn-action-primary {
            background: #0284c7 !important;
            color: #ffffff !important;
            border: 1px solid #0369a1 !important;
            border-radius: 6px !important;
            padding: 6px 15px !important;
            font-weight: 600 !important;
            font-size: 0.84rem !important;
            cursor: pointer !important;
            transition: all 0.16s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            text-decoration: none !important;
            min-height: 32px !important;
            height: 32px !important;
            box-shadow: 0 1px 3px rgba(2, 132, 199, 0.2) !important;
            line-height: normal !important;
        }
        .btn-action-primary:hover:not(:disabled) {
            background: #0369a1 !important;
            border-color: #075985 !important;
            color: #ffffff !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.3) !important;
        }

        .btn-action-secondary,
        input[type="submit"].btn-action-secondary,
        input[type="button"].btn-action-secondary,
        a.btn-action-secondary {
            background: #ffffff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            padding: 6px 13px !important;
            font-weight: 600 !important;
            font-size: 0.83rem !important;
            cursor: pointer !important;
            transition: all 0.16s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            text-decoration: none !important;
            min-height: 32px !important;
            height: 32px !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            white-space: nowrap !important;
            line-height: normal !important;
        }
        .btn-action-secondary:hover {
            background: #f0f9ff !important;
            border-color: #38bdf8 !important;
            color: #0284c7 !important;
        }

        .rdep-page-container a.rdep-nomina-open,
        .rdep-page-container a.rdep-nomina-cancel {
            appearance: none !important;
            background-image: none !important;
            filter: none !important;
            text-shadow: none !important;
            border-radius: 6px !important;
            padding: 7px 14px !important;
            min-height: 36px !important;
            box-sizing: border-box;
            font: 700 0.83rem 'Segoe UI', Arial, sans-serif !important;
            line-height: 1.2 !important;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            text-decoration: none !important;
        }
        .rdep-page-container a.rdep-nomina-open {
            background: #0284c7 !important;
            border: 1px solid #0369a1 !important;
            color: #fff !important;
            box-shadow: 0 1px 3px rgba(2, 132, 199, 0.18) !important;
        }
        .rdep-page-container a.rdep-nomina-open:hover {
            background: #0369a1 !important;
            color: #fff !important;
        }
        .rdep-page-container a.rdep-nomina-cancel {
            background: #fff6f6 !important;
            border: 1px solid #efb7bc !important;
            color: #b42332 !important;
            box-shadow: 0 1px 2px rgba(180, 35, 50, 0.08) !important;
        }
        .rdep-page-container a.rdep-nomina-cancel:hover {
            background: #ffe8eb !important;
            border-color: #d98792 !important;
            color: #992030 !important;
        }
        .rdep-page-container a.rdep-nomina-open:focus-visible,
        .rdep-page-container a.rdep-nomina-cancel:focus-visible {
            outline: 2px solid #0284c7;
            outline-offset: 2px;
        }
        #rdepNominaModal .rdep-nomina-select-all {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            font-weight: 700;
            color: #475569;
            cursor: pointer;
        }
        #rdepNominaModal input[type="checkbox"] {
            appearance: auto !important;
            -webkit-appearance: checkbox !important;
            accent-color: #0284c7;
            display: inline-block !important;
            position: static !important;
            width: 17px !important;
            height: 17px !important;
            margin: 0 !important;
            padding: 0 !important;
            vertical-align: middle;
            opacity: 1 !important;
            visibility: visible !important;
            clip: auto !important;
        }
        #rdepNominaModal input[type="checkbox"]:focus-visible {
            outline: 2px solid #0284c7;
            outline-offset: 2px;
        }
        #rdepNominaModal .dimm-grid-table th:first-child,
        #rdepNominaModal .dimm-grid-table td:first-child {
            width: 120px;
            text-align: center;
        }

        .btn-action-danger {
            background: #fee2e2 !important;
            color: #b91c1c !important;
            border: 1px solid #fca5a5 !important;
            border-radius: 4px !important;
            padding: 2px 7px !important;
            font-size: 11px !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            height: 26px !important;
            min-height: 26px !important;
            text-decoration: none !important;
        }
        .btn-action-danger:hover {
            background: #fecaca !important;
            color: #991b1b !important;
        }

        /* Cards corporativas */
        .rdep-card {
            background: #ffffff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            box-shadow: 0 3px 10px rgba(2, 132, 199, 0.04);
            margin-bottom: 18px;
            overflow: hidden;
        }
        .rdep-card-header {
            padding: 10px 18px;
            background: linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%);
            border-bottom: 1px solid #bae6fd;
            border-left: 4px solid #0284c7;
            display: flex;
            align-items: center;
            justify-content: space-between;
            font-weight: 700;
            color: #075985;
            font-size: 0.88rem;
        }

        /* Buscador DIMM */
        .dimm-search-bar {
            padding: 10px 18px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            align-items: center;
            gap: 14px;
            flex-wrap: wrap;
        }
        .dimm-search-group {
            display: flex;
            align-items: center;
            gap: 6px;
            font-size: 0.8rem;
            font-weight: 700;
            color: #475569;
        }

        /* Tabla de Retenciones */
        .dimm-grid-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 0.82rem;
            text-align: left;
        }
        .dimm-grid-table thead th {
            background: #f1f5f9;
            color: #334155;
            font-weight: 700;
            padding: 9px 12px;
            border-bottom: 2px solid #cbd5e1;
            white-space: nowrap;
            font-size: 0.78rem;
            text-transform: uppercase;
            letter-spacing: 0.02em;
        }
        .dimm-grid-table tbody tr {
            border-bottom: 1px solid #f1f5f9;
            transition: background-color 0.15s;
        }
        .dimm-grid-table tbody tr:hover {
            background-color: #f8fafc;
        }
        .dimm-grid-table tbody tr.row-active {
            background-color: #e0f2fe !important;
            border-left: 4px solid #0284c7;
        }
        .dimm-grid-table tbody td {
            padding: 8px 12px;
            color: #1e293b;
            vertical-align: middle;
        }

        /* Ficha del Trabajador (En página, sin pop-up) */
        .worker-form-card {
            background: #ffffff;
            border: 1px solid #cce4f5;
            border-top: 4px solid #0284c7;
            border-radius: 8px;
            box-shadow: 0 4px 14px rgba(2, 132, 199, 0.06);
            margin-bottom: 20px;
        }
        .worker-form-header {
            padding: 12px 18px;
            background: #ffffff;
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 12px;
        }
        .worker-form-title {
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .worker-form-title h3 {
            margin: 0;
            font-size: 1.05rem;
            font-weight: 800;
            color: #075985;
        }
        .badge-status {
            font-size: 0.72rem;
            font-weight: 700;
            padding: 2px 8px;
            border-radius: 4px;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .badge-status-new {
            background: #dcfce7;
            color: #15803d;
            border: 1px solid #86efac;
        }
        .badge-status-edit {
            background: #e0f2fe;
            color: #0369a1;
            border: 1px solid #bae6fd;
        }

        /* Pestañas (Tabs) corporativas del Flujo de Análisis */
        .rdep-nav-tabs {
            display: flex;
            gap: 8px;
            background: #f8fafc;
            padding: 10px 14px;
            border-bottom: 2px solid #e2e8f0;
            flex-wrap: wrap;
        }
        .rdep-nav-tab {
            padding: 8px 16px !important;
            font-size: 0.83rem !important;
            font-weight: 700 !important;
            color: #475569 !important;
            background: #ffffff !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 6px !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            gap: 8px !important;
            text-decoration: none !important;
            transition: all 0.15s ease !important;
        }
        .rdep-nav-tab:hover {
            color: #0284c7 !important;
            border-color: #0284c7 !important;
            background: #f0f9ff !important;
        }
        .rdep-nav-tab.active {
            background: #0284c7 !important;
            color: #ffffff !important;
            border-color: #0369a1 !important;
            box-shadow: 0 2px 5px rgba(2, 132, 199, 0.25) !important;
        }
        .rdep-nav-tab .tab-num {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 20px;
            height: 20px;
            border-radius: 50%;
            font-size: 0.74rem;
            font-weight: 800;
            background: #e2e8f0;
            color: #334155;
        }
        .rdep-nav-tab.active .tab-num {
            background: #ffffff;
            color: #0284c7;
        }

        .rdep-tab-pane {
            padding: 18px 24px;
        }

        /* Estructura oficial DIMM: Grid Horizontal de 2 Columnas */
        .dimm-sheet-panel {
            width: 100%;
            max-width: 1200px;
            margin: 0 auto;
            background: #ffffff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.04);
            overflow: hidden;
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 1px;
            background-color: #e2e8f0;
        }
        @media (max-width: 960px) {
            .dimm-sheet-panel {
                grid-template-columns: 1fr;
            }
        }
        .dimm-field-row {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 9px 14px;
            background-color: #ffffff;
            gap: 12px;
            min-height: 44px;
            box-sizing: border-box;
        }
        .dimm-field-row:hover {
            background-color: #f0f9ff;
        }
        .dimm-field-row.col-span-2,
        .dimm-red-subheading.col-span-2,
        .dimm-blue-subheading.col-span-2 {
            grid-column: 1 / -1;
        }
        .dimm-field-label {
            flex: 1 1 auto;
            font-size: 0.81rem;
            font-weight: 700;
            color: #334155;
            line-height: 1.35;
        }
        .dimm-field-control {
            flex: 0 0 auto;
            display: flex;
            align-items: center;
            justify-content: flex-end;
            gap: 6px;
        }
        .dimm-field-control .ctrl-input {
            width: 220px;
            height: 34px;
            border: 1px solid #cbd5e1;
            border-radius: 5px;
            padding: 4px 8px;
            font-size: 0.84rem;
            color: #0f172a;
            background: #ffffff;
            box-sizing: border-box;
        }
        .dimm-field-control .ctrl-input:focus {
            border-color: #0284c7;
            outline: none;
            box-shadow: 0 0 0 3px rgba(2, 132, 199, 0.15);
        }
        .dimm-field-control .ctrl-lg {
            width: 340px !important;
            max-width: 100%;
        }
        .dimm-field-control .ctrl-md {
            width: 280px !important;
            max-width: 100%;
        }
        .dimm-field-control .ctrl-sm {
            width: 160px !important;
        }
        .dimm-field-control .ctrl-xs {
            width: 80px !important;
        }
        .dimm-field-control .ctrl-num {
            width: 140px !important;
            text-align: right;
            font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
            font-weight: 600;
        }
        .dimm-field-control .ctrl-readonly {
            background-color: #f1f5f9 !important;
            color: #075985 !important;
            font-weight: 700 !important;
            border-color: #e2e8f0 !important;
            cursor: not-allowed;
        }

        .dimm-field-control select.ctrl-dimm-disabled,
        .dimm-field-control input.ctrl-dimm-disabled,
        .dimm-field-control select:disabled,
        .dimm-field-control input:disabled {
            background: #f1f5f9 !important;
            background-color: #f1f5f9 !important;
            color: #94a3b8 !important;
            border-color: #cbd5e1 !important;
            cursor: not-allowed !important;
        }

        .dimm-field-control select:not([disabled]):not(.ctrl-dimm-disabled):not(.ctrl-readonly),
        .dimm-field-control input[type="text"]:not([disabled]):not(.ctrl-dimm-disabled):not(.ctrl-readonly),
        .dimm-field-control input:not([disabled]):not(.ctrl-dimm-disabled):not(.ctrl-readonly) {
            background: #ffffff !important;
            background-color: #ffffff !important;
            color: #0f172a !important;
        }

        /* Subtítulos en rojo exactos de DIMM */
        .dimm-red-subheading {
            font-size: 0.82rem;
            font-weight: 800;
            color: #dc2626;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            padding: 8px 14px;
            background: #fef2f2;
            border-left: 4px solid #dc2626;
            grid-column: 1 / -1;
            box-sizing: border-box;
        }

        .dimm-blue-subheading {
            font-size: 0.88rem;
            font-weight: 800;
            color: #075985;
            padding: 8px 14px;
            background: #f0f9ff;
            border-left: 4px solid #0284c7;
            grid-column: 1 / -1;
            box-sizing: border-box;
            display: flex;
            align-items: center;
            justify-content: space-between;
        }

        /* Barra de navegación al final de la ficha */
        .worker-form-footer {
            padding: 12px 20px;
            background: #f8fafc;
            border-top: 1px solid #e2e8f0;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            flex-wrap: wrap;
        }

        /* Modales Asistentes Décimo 3ro y 4to - Estilo Corporativo CRM */
        .rdep-modal-backdrop {
            position: fixed;
            top: 0;
            left: 0;
            right: 0;
            bottom: 0;
            background: rgba(15, 23, 42, 0.45);
            backdrop-filter: blur(3px);
            z-index: 99999;
            display: none;
            align-items: center;
            justify-content: center;
            padding: 20px;
            box-sizing: border-box;
        }
        .rdep-modal-backdrop.active {
            display: flex !important;
        }
        html body .app-content .rdep-modal-dialog {
            background: #ffffff !important;
            border-radius: 12px !important;
            box-shadow: 0 20px 25px -5px rgba(15, 23, 42, 0.15), 0 8px 10px -6px rgba(15, 23, 42, 0.1) !important;
            width: 100% !important;
            max-width: 600px !important;
            border: 1px solid #cbd5e1 !important;
            border-top: 4px solid #0284c7 !important;
            overflow: hidden !important;
            animation: rdepModalFadeIn 0.18s ease-out !important;
        }
        @keyframes rdepModalFadeIn {
            from { opacity: 0; transform: translateY(-8px) scale(0.99); }
            to { opacity: 1; transform: translateY(0) scale(1); }
        }
        html body .app-content .rdep-modal-header {
            background: #ffffff !important;
            padding: 16px 22px !important;
            display: flex !important;
            align-items: center !important;
            justify-content: space-between !important;
            border-bottom: 1px solid #f1f5f9 !important;
        }
        html body .app-content .rdep-modal-header .modal-title-wrap {
            display: flex !important;
            align-items: center !important;
            gap: 10px !important;
            color: #075985 !important;
            font-size: 1.08rem !important;
            font-weight: 700 !important;
            letter-spacing: -0.01em !important;
            margin: 0 !important;
            border: none !important;
            text-decoration: none !important;
        }
        html body .app-content .rdep-modal-header .modal-title-icon {
            width: 32px !important;
            height: 32px !important;
            background: #e0f2fe !important;
            color: #0284c7 !important;
            border-radius: 8px !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            font-size: 0.95rem !important;
        }
        html body .app-content .rdep-modal-header button.btn-close-modal {
            background: transparent !important;
            border: none !important;
            color: #64748b !important;
            font-size: 1.45rem !important;
            line-height: 1 !important;
            width: 32px !important;
            height: 32px !important;
            min-height: 32px !important;
            padding: 0 !important;
            border-radius: 8px !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            box-shadow: none !important;
            transition: all 0.15s ease !important;
        }
        html body .app-content .rdep-modal-header button.btn-close-modal:hover {
            background: #f1f5f9 !important;
            color: #0f172a !important;
        }
        html body .app-content .rdep-modal-body {
            padding: 18px 22px !important;
            color: #1e293b !important;
            background: #ffffff !important;
            max-height: none !important;
            overflow-y: visible !important;
        }
        html body .app-content .rdep-modal-worker-info {
            background: #f8fafc !important;
            border: 1px solid #e2e8f0 !important;
            border-left: 3px solid #0284c7 !important;
            border-radius: 8px !important;
            padding: 10px 14px !important;
            margin-bottom: 14px !important;
            font-size: 0.84rem !important;
            color: #0f172a !important;
            display: flex !important;
            align-items: center !important;
            justify-content: space-between !important;
            flex-wrap: wrap !important;
            gap: 8px !important;
        }
        html body .app-content .rdep-modal-table-box {
            background: #ffffff !important;
            border: 1px solid #e2e8f0 !important;
            border-radius: 8px !important;
            overflow: hidden !important;
            margin-bottom: 14px !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-row {
            display: flex !important;
            align-items: center !important;
            justify-content: space-between !important;
            padding: 9px 16px !important;
            border-bottom: 1px solid #f1f5f9 !important;
            gap: 16px !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-row:nth-child(even) {
            background: #fafcff !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-row:last-child {
            border-bottom: none !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-label {
            font-size: 0.84rem !important;
            font-weight: 700 !important;
            color: #334155 !important;
            flex: 1 !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-label small {
            display: block !important;
            font-size: 0.73rem !important;
            color: #64748b !important;
            font-weight: normal !important;
            margin-top: 1px !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-control {
            width: 170px !important;
            display: flex !important;
            align-items: center !important;
            justify-content: flex-end !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-control .ctrl-input {
            border: 1px solid #cbd5e1 !important;
            border-radius: 6px !important;
            padding: 6px 10px !important;
            font-size: 0.86rem !important;
            background: #ffffff !important;
            color: #0f172a !important;
            height: 32px !important;
            box-sizing: border-box !important;
            transition: border-color 0.15s ease, box-shadow 0.15s ease !important;
        }
        html body .app-content .rdep-modal-table-box .modal-field-control .ctrl-input:focus {
            border-color: #0284c7 !important;
            box-shadow: 0 0 0 3px rgba(2, 132, 199, 0.15) !important;
            outline: none !important;
        }
        html body .app-content .rdep-modal-result-box {
            background: #f0f9ff !important;
            border: 1px solid #bae6fd !important;
            border-left: 4px solid #0284c7 !important;
            border-radius: 8px !important;
            padding: 12px 18px !important;
            display: flex !important;
            align-items: center !important;
            justify-content: space-between !important;
            margin-top: 4px !important;
        }
        html body .app-content .rdep-modal-result-box .res-label {
            font-size: 0.86rem !important;
            font-weight: 800 !important;
            color: #075985 !important;
            text-transform: uppercase !important;
            letter-spacing: 0.02em !important;
        }
        html body .app-content .rdep-modal-result-box .res-val {
            font-size: 1.45rem !important;
            font-weight: 800 !important;
            color: #0284c7 !important;
            font-family: ui-monospace, SFMono-Regular, Consolas, monospace !important;
        }
        html body .app-content .rdep-modal-footer {
            padding: 12px 22px !important;
            background: #f8fafc !important;
            border-top: 1px solid #e2e8f0 !important;
            display: flex !important;
            align-items: center !important;
            justify-content: flex-end !important;
            gap: 10px !important;
        }
        html body .app-content .rdep-modal-dialog button.btn-modal-secondary {
            background: #ffffff !important;
            border: 1px solid #cbd5e1 !important;
            color: #475569 !important;
            font-weight: 600 !important;
            border-radius: 6px !important;
            padding: 6px 16px !important;
            font-size: 0.84rem !important;
            min-height: 34px !important;
            height: 34px !important;
            cursor: pointer !important;
            box-shadow: 0 1px 2px rgba(0, 0, 0, 0.05) !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            transition: all 0.15s ease !important;
        }
        html body .app-content .rdep-modal-dialog button.btn-modal-secondary:hover {
            background: #f1f5f9 !important;
            border-color: #94a3b8 !important;
            color: #0f172a !important;
        }
        html body .app-content .rdep-modal-dialog button.btn-modal-primary {
            background: #0284c7 !important;
            border: 1px solid #0369a1 !important;
            color: #ffffff !important;
            font-weight: 600 !important;
            border-radius: 6px !important;
            padding: 6px 18px !important;
            font-size: 0.84rem !important;
            min-height: 34px !important;
            height: 34px !important;
            cursor: pointer !important;
            box-shadow: 0 1px 3px rgba(2, 132, 199, 0.25) !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            transition: all 0.15s ease !important;
        }
        html body .app-content .rdep-modal-dialog button.btn-modal-primary:hover {
            background: #0369a1 !important;
            border-color: #075985 !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.35) !important;
        }
    </style>

    <script type="text/javascript">
        function switchRdepTab(tabName) {
            var tabs = ['tab1', 'tab2', 'tab3', 'tab4'];
            tabs.forEach(function (t) {
                var btn = document.getElementById('tab_btn_' + t);
                var pane = document.getElementById('pane_' + t);
                if (btn) btn.classList.remove('active');
                if (pane) pane.style.display = 'none';
            });

            var activeBtn = document.getElementById('tab_btn_' + tabName);
            var activePane = document.getElementById('pane_' + tabName);
            if (activeBtn) activeBtn.classList.add('active');
            if (activePane) activePane.style.display = 'block';

            var hf = document.getElementById('<%= hfTabActiva.ClientID %>');
            if (hf) hf.value = tabName;
        }

        function onTipoEmpleadorChange() {
            var ddlTipo = document.getElementById('<%= ddlTipoEmpleador.ClientID %>');
            var ddlEnte = document.getElementById('<%= ddlEnteSegSocial.ClientID %>');
            if (!ddlTipo || !ddlEnte) return;
            if (ddlTipo.value === 'PRIVADO_MIXTO') {
                ddlEnte.innerHTML = '<option value="IESS">IESS</option>';
                ddlEnte.value = 'IESS';
                ddlEnte.disabled = true;
                ddlEnte.classList.add('ctrl-readonly');
            } else {
                ddlEnte.disabled = false;
                ddlEnte.classList.remove('ctrl-readonly');
                var cur = ddlEnte.value;
                ddlEnte.innerHTML = '<option value="IESS">IESS</option><option value="ISSFA/ISSPOL">ISSFA/ISSPOL</option>';
                if (cur === 'ISSFA/ISSPOL') ddlEnte.value = 'ISSFA/ISSPOL';
                else ddlEnte.value = 'IESS';
            }
        }

        function onResidenciaTrabChange() {
            var ddlRes = document.getElementById('<%= ddlResidenciaTrab.ClientID %>');
            var txtPais = document.getElementById('<%= txtPaisResidencia.ClientID %>');
            var ddlConv = document.getElementById('<%= ddlAplicaConvenio.ClientID %>');
            if (!ddlRes || !txtPais || !ddlConv) return;

            if (ddlRes.value === '01') {
                txtPais.value = '';
                txtPais.disabled = true;
                txtPais.classList.add('ctrl-readonly');
                txtPais.classList.add('ctrl-dimm-disabled');
                txtPais.style.setProperty('background', '#f1f5f9', 'important');
                txtPais.style.setProperty('background-color', '#f1f5f9', 'important');
                txtPais.style.setProperty('color', '#94a3b8', 'important');
                txtPais.style.cursor = 'not-allowed';

                ddlConv.value = '';
                ddlConv.disabled = true;
                ddlConv.classList.add('ctrl-readonly');
                ddlConv.classList.add('ctrl-dimm-disabled');
                ddlConv.style.setProperty('background', '#f1f5f9', 'important');
                ddlConv.style.setProperty('background-color', '#f1f5f9', 'important');
                ddlConv.style.setProperty('color', '#94a3b8', 'important');
                ddlConv.style.cursor = 'not-allowed';
            } else {
                txtPais.disabled = false;
                txtPais.classList.remove('ctrl-readonly');
                txtPais.classList.remove('ctrl-dimm-disabled');
                txtPais.classList.remove('aspNetDisabled');
                txtPais.style.setProperty('background', '#ffffff', 'important');
                txtPais.style.setProperty('background-color', '#ffffff', 'important');
                txtPais.style.setProperty('color', '#0f172a', 'important');
                txtPais.style.cursor = 'text';

                ddlConv.disabled = false;
                ddlConv.classList.remove('ctrl-readonly');
                ddlConv.classList.remove('ctrl-dimm-disabled');
                ddlConv.classList.remove('aspNetDisabled');
                ddlConv.style.setProperty('background', '#ffffff', 'important');
                ddlConv.style.setProperty('background-color', '#ffffff', 'important');
                ddlConv.style.setProperty('color', '#0f172a', 'important');
                ddlConv.style.cursor = 'pointer';
            }
        }

        /* Helper para análisis robusto de montos en formato ecuatoriano / latino */
        function parseMoneda(v) {
            if (v === null || v === undefined) return 0;
            var s = String(v).trim().replace(/\$/g, '').trim();
            if (!s) return 0;
            if (s.indexOf('.') !== -1 && s.indexOf(',') !== -1) {
                if (s.lastIndexOf(',') > s.lastIndexOf('.')) {
                    s = s.replace(/\./g, '').replace(',', '.');
                } else {
                    s = s.replace(/,/g, '');
                }
            } else if (s.indexOf(',') !== -1) {
                var parts = s.split(',');
                if (parts.length === 2 && parts[1].length === 3 && parts[0].length >= 1) {
                    s = s.replace(',', '');
                } else {
                    s = s.replace(',', '.');
                }
            } else if (s.indexOf('.') !== -1) {
                var parts = s.split('.');
                if (parts.length > 2) {
                    s = s.replace(/\./g, '');
                } else if (parts.length === 2 && parts[1].length === 3) {
                    s = parts[0] + parts[1];
                }
            }
            var num = parseFloat(s);
            return isNaN(num) ? 0 : num;
        }

        /* Funciones de Asistente de Cálculo: Décimo Tercer Sueldo (Basado en Excel / SUT) */
        function abrirModalDecimo3ro() {
            var txtId = document.getElementById('<%= txtIdRet.ClientID %>');
            var txtApe = document.getElementById('<%= txtApellidoTrab.ClientID %>');
            var txtNom = document.getElementById('<%= txtNombreTrab.ClientID %>');
            var cedula = (txtId && txtId.value) ? txtId.value.trim() : 'Sin ID';
            var nombre = ((txtApe ? txtApe.value.trim() : '') + ' ' + (txtNom ? txtNom.value.trim() : '')).trim();
            if (!nombre) nombre = 'Trabajador en edición';

            var elCed = document.getElementById('m13_lblCedula');
            var elNom = document.getElementById('m13_lblNombre');
            if (elCed) elCed.innerText = cedula;
            if (elNom) elNom.innerText = nombre;

            var txtSueldo = document.getElementById('<%= txtSuelSal.ClientID %>');
            var txtSobresueldo = document.getElementById('<%= txtSobSuelComRemu.ClientID %>');
            var txtPartUtil = document.getElementById('<%= txtPartUtil.ClientID %>');
            var totalGanado = 0;
            if (txtSueldo) totalGanado += parseMoneda(txtSueldo.value);
            if (txtSobresueldo) totalGanado += parseMoneda(txtSobresueldo.value);
            if (txtPartUtil) totalGanado += parseMoneda(txtPartUtil.value);

            var inpDias = document.getElementById('m13_dias');
            if (inpDias) inpDias.value = '360';

            var inpTotal = document.getElementById('m13_totalGanado');
            if (inpTotal) inpTotal.value = (totalGanado > 0 ? totalGanado.toFixed(2) : '0.00');

            var inpRet = document.getElementById('m13_retencion');
            if (inpRet) inpRet.value = '0.00';

            calcular13roEnModal();
            var m = document.getElementById('modalDecimo3ro');
            if (m) m.classList.add('active');
        }

        function cerrarModalDecimo3ro() {
            var m = document.getElementById('modalDecimo3ro');
            if (m) m.classList.remove('active');
        }

        function calcular13roEnModal() {
            var inpDias = document.getElementById('m13_dias');
            var dias = inpDias ? Math.max(1, Math.min(360, parseInt(inpDias.value) || 0)) : 360;

            var inpTotal = document.getElementById('m13_totalGanado');
            var totalGanado = inpTotal ? parseMoneda(inpTotal.value) : 0;

            var inpRet = document.getElementById('m13_retencion');
            var retencion = inpRet ? parseMoneda(inpRet.value) : 0;

            // Fórmula oficial legal Ecuador / Excel SUT: ((TOTAL GANADO / 360) * DÍAS) - RETENCIÓN
            var valorDecimo = Math.max(0, ((totalGanado / 360) * dias) - retencion);

            var elRes = document.getElementById('m13_lblResultado');
            if (elRes) elRes.innerText = '$ ' + valorDecimo.toFixed(2);

            window._ultimoDecimo3roCalc = valorDecimo.toFixed(2);
        }

        function actualizarVisibilidadDecimos() {
            var txt13 = document.getElementById('<%= txtDecimTer.ClientID %>');
            if (txt13) txt13.style.display = 'inline-block';
            var txt14 = document.getElementById('<%= txtDecimCuar.ClientID %>');
            if (txt14) txt14.style.display = 'inline-block';
        }

        function aplicarModalDecimo3ro() {
            var txt = document.getElementById('<%= txtDecimTer.ClientID %>');
            if (txt && window._ultimoDecimo3roCalc !== undefined) {
                txt.value = window._ultimoDecimo3roCalc;
            }
            cerrarModalDecimo3ro();
            actualizarVisibilidadDecimos();
        }

        /* Funciones de Asistente de Cálculo: Décimo Cuarto Sueldo (Basado en Excel / SUT) */
        function abrirModalDecimo4to() {
            var txtId = document.getElementById('<%= txtIdRet.ClientID %>');
            var txtApe = document.getElementById('<%= txtApellidoTrab.ClientID %>');
            var txtNom = document.getElementById('<%= txtNombreTrab.ClientID %>');
            var cedula = (txtId && txtId.value) ? txtId.value.trim() : 'Sin ID';
            var nombre = ((txtApe ? txtApe.value.trim() : '') + ' ' + (txtNom ? txtNom.value.trim() : '')).trim();
            if (!nombre) nombre = 'Trabajador en edición';

            var elCed = document.getElementById('m14_lblCedula');
            var elNom = document.getElementById('m14_lblNombre');
            if (elCed) elCed.innerText = cedula;
            if (elNom) elNom.innerText = nombre;

            var hfSbu = document.getElementById('<%= hfSbu.ClientID %>');
            var sbu = hfSbu ? parseMoneda(hfSbu.value) : 482.00;
            if (sbu <= 0) sbu = 482.00;
            var ddlReg = document.getElementById('<%= ddlRegionDecimo4to.ClientID %>');

            var inpSbu = document.getElementById('m14_sbu');
            if (inpSbu) inpSbu.value = sbu.toFixed(2);

            var selReg = document.getElementById('m14_region');
            if (selReg && ddlReg) selReg.value = ddlReg.value;

            var inpDias = document.getElementById('m14_dias');
            if (inpDias) inpDias.value = '360';

            var inpH = document.getElementById('m14_horas');
            if (inpH) inpH.value = '40';

            var inpRet = document.getElementById('m14_retencion');
            if (inpRet) inpRet.value = '0.00';

            calcular14toEnModal();
            var m = document.getElementById('modalDecimo4to');
            if (m) m.classList.add('active');
        }

        function cerrarModalDecimo4to() {
            var m = document.getElementById('modalDecimo4to');
            if (m) m.classList.remove('active');
        }

        function calcular14toEnModal() {
            var inpSbu = document.getElementById('m14_sbu');
            var sbu = inpSbu ? parseMoneda(inpSbu.value) : 482.00;
            if (sbu <= 0) sbu = 482.00;

            var inpDias = document.getElementById('m14_dias');
            var dias = inpDias ? Math.max(1, Math.min(360, parseInt(inpDias.value) || 0)) : 360;

            var inpH = document.getElementById('m14_horas');
            var horas = inpH ? Math.max(1, Math.min(40, parseFloat(inpH.value) || 40)) : 40;
            var factorJornada = horas / 40;

            var inpRet = document.getElementById('m14_retencion');
            var retencion = inpRet ? parseMoneda(inpRet.value) : 0;

            // Fórmula SUT Ecuador: ((SBU / 360) * Días * (Horas / 40)) - Retención
            var valorDecimo = Math.max(0, ((sbu / 360) * dias * factorJornada) - retencion);

            var elRes = document.getElementById('m14_lblResultado');
            if (elRes) elRes.innerText = '$ ' + valorDecimo.toFixed(2);

            window._ultimoDecimo4toCalc = valorDecimo.toFixed(2);
            var selReg = document.getElementById('m14_region');
            window._regionSeleccionada14to = selReg ? selReg.value : 'SIERRA_AMAZONICA';
        }

        function aplicarModalDecimo4to() {
            var txt = document.getElementById('<%= txtDecimCuar.ClientID %>');
            var ddl = document.getElementById('<%= ddlRegionDecimo4to.ClientID %>');
            if (txt && window._ultimoDecimo4toCalc !== undefined) {
                txt.value = window._ultimoDecimo4toCalc;
            }
            if (ddl && window._regionSeleccionada14to) {
                ddl.value = window._regionSeleccionada14to;
            }
            cerrarModalDecimo4to();
            actualizarVisibilidadDecimos();
        }

        document.addEventListener('DOMContentLoaded', function () {
            var hf = document.getElementById('<%= hfTabActiva.ClientID %>');
            var currentTab = (hf && hf.value) ? hf.value : 'tab1';
            switchRdepTab(currentTab);
            onTipoEmpleadorChange();
            onResidenciaTrabChange();
            actualizarVisibilidadDecimos();
        });

        if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                var hf = document.getElementById('<%= hfTabActiva.ClientID %>');
                var currentTab = (hf && hf.value) ? hf.value : 'tab1';
                switchRdepTab(currentTab);
                onTipoEmpleadorChange();
                onResidenciaTrabChange();
                actualizarVisibilidadDecimos();
            });
        }
        // Descarga de archivos por iframe sin congelar la pantalla ni bloquear el loader
        function descargarArchivoEnIframe(url) {
            if (window.AppGlobalLoader) {
                window.AppGlobalLoader.hide(true);
            }
            var iframe = document.getElementById('iframeDescargaRdep');
            if (!iframe) {
                iframe = document.createElement('iframe');
                iframe.id = 'iframeDescargaRdep';
                iframe.style.display = 'none';
                document.body.appendChild(iframe);
            }
            iframe.src = url;
            setTimeout(function () {
                if (window.AppGlobalLoader) {
                    window.AppGlobalLoader.hide(true);
                }
            }, 500);
            setTimeout(function () {
                if (window.AppGlobalLoader) {
                    window.AppGlobalLoader.hide(true);
                }
            }, 1500);
            setTimeout(function () {
                if (window.AppGlobalLoader) {
                    window.AppGlobalLoader.hide(true);
                }
            }, 3000);
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <section class="panel panel-default" style="margin:16px;padding:16px">
        <h3>Archivos del servicio</h3>
        <p>Consulte los documentos y sus versiones, descargue PDF individuales o todos los archivos en ZIP. Disponible también después de finalizar.</p>
        <a class="btn btn-primary" target="_blank" rel="noopener" href='<%= ResolveUrl("~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + IdClienteServicio) %>'>Ver archivos PDF y ZIP</a>
    </section>

    <div class="rdep-page-container">

        <!-- ENCABEZADO CORPORATIVO CON BOTONES DE ACCIÓN DEL FLUJO -->
        <div class="header-minimalist">
            <div>
                <span class="header-subtitle">Gestión de Procesos &bull; Flujo de Análisis</span>
                <h1 class="main-title">Anexo Relación Dependencia (RDEP)</h1>
                <div style="font-size: 0.79rem; color: #64748b; margin-top: 2px;">
                    Estructura 1:1 de campos del software DIMM del SRI para emisión del Formulario 107
                </div>
            </div>
            <div style="display: flex; align-items: center; gap: 8px; flex-wrap: wrap;">
                <asp:LinkButton ID="btnVolverFlujo" runat="server" CssClass="btn-action-secondary" OnClick="btnVolverFlujo_Click" Style="display: inline-flex; align-items: center; gap: 6px; padding: 6px 12px; font-weight: 600;">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><line x1="19" y1="12" x2="5" y2="12"></line><polyline points="12 19 5 12 12 5"></polyline></svg>
                    <span>Volver a Bandeja</span>
                </asp:LinkButton>
                <span style="height: 24px; width: 1px; background: #cbd5e1; margin: 0 4px;"></span>
                <asp:LinkButton ID="btnGuardarAvance" runat="server" CssClass="btn-action-secondary" OnClick="btnGuardarAvance_Click" Style="display: inline-flex; align-items: center; gap: 6px; padding: 6px 12px; font-weight: 600;">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"></path><polyline points="17 21 17 13 7 13 7 21"></polyline><polyline points="7 3 7 8 15 8"></polyline></svg>
                    <span>Guardar Avance</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnValidarRdep" runat="server" CssClass="btn-action-secondary" OnClick="btnValidarRdep_Click" Style="display: inline-flex; align-items: center; gap: 6px; padding: 6px 12px; font-weight: 600;">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"></path><polyline points="22 4 12 14.01 9 11.01"></polyline></svg>
                    <span>Validar RDEP</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnGenerarXml" runat="server" CssClass="btn-action-primary" OnClick="btnGenerarXml_Click" OnClientClick="setTimeout(function () { if (window.AppGlobalLoader) { window.AppGlobalLoader.hide(true); } }, 2500);" Style="display: inline-flex; align-items: center; gap: 6px; padding: 6px 14px; font-weight: 700;">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"></path><polyline points="7 10 12 15 17 10"></polyline><line x1="12" y1="15" x2="12" y2="3"></line></svg>
                    <span>Generar XML para DIMM</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnFinalizarTop" runat="server" CssClass="btn-action-primary" style="background: #e8f2ff !important; border-color: #b7d3f2 !important; display: inline-flex; align-items: center; gap: 6px; padding: 6px 14px; font-weight: 700; color: #1e527a;" OnClick="btnFinalizarServicio_Click" OnClientClick="return confirm('¿Está seguro de finalizar este servicio de Relación de Dependencia? Esta acción registrará el cierre en el flujo de análisis.');" Visible="false">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M4 15s1-1 4-1 5 2 8 2 4-1 4-1V3s-1 1-4 1-5-2-8-2-4 1-4 1z"></path><line x1="4" y1="22" x2="4" y2="15"></line></svg>
                    <span>Finalizar Servicio</span>
                </asp:LinkButton>
            </div>
        </div>

        <!-- ALERTAS / MENSAJES -->
        <asp:Panel ID="pnlMensajes" runat="server" Visible="false" Style="margin-bottom: 16px;">
            <asp:Label ID="lblMensajes" runat="server"></asp:Label>
        </asp:Panel>

        <!-- PARÁMETROS GENERALES DEL EMPLEADOR (DENTRO DEL RECUADRO, EXTRAÍDOS DE LA VENTA) -->
        <div class="rdep-card" style="margin-bottom: 18px;">
            <div class="rdep-card-header">
                <span><i class="fa fa-building-o"></i> Parámetros de la Declaración RDEP</span>
                <span style="font-size: 0.8rem; font-weight: 600; color: #0284c7;">
                    Servicio Flujo: <strong><asp:Label ID="lblCodVenta" runat="server"></asp:Label></strong>
                </span>
            </div>
            <div style="padding: 16px 20px; background: #ffffff;">
                
                <!-- FILA 1: INFORMACIÓN DEL CLIENTE (EXTRAÍDA DE LA VENTA, SOLO LECTURA) -->
                <div style="display: grid; grid-template-columns: 2fr 1fr 140px; gap: 16px; margin-bottom: 16px;">
                    <div>
                        <label style="font-size: 0.76rem; font-weight: 700; color: #475569; display: block; margin-bottom: 4px; text-transform: uppercase; letter-spacing: 0.03em;">
                            Nombre / Razón Social del Empleador (Cliente)
                        </label>
                        <asp:TextBox ID="txtRazonSocial" runat="server" CssClass="ctrl-input ctrl-readonly" ReadOnly="true" Style="width: 100%; height: 36px; font-weight: 700; color: #075985; font-size: 0.88rem;"></asp:TextBox>
                    </div>
                    <div>
                        <label style="font-size: 0.76rem; font-weight: 700; color: #475569; display: block; margin-bottom: 4px; text-transform: uppercase; letter-spacing: 0.03em;">
                            RUC Empleador (Extraído de Venta)
                        </label>
                        <asp:TextBox ID="txtNumRuc" runat="server" CssClass="ctrl-input ctrl-readonly" ReadOnly="true" MaxLength="13" Style="width: 100%; height: 36px; font-family: monospace; font-weight: 700; font-size: 0.88rem;"></asp:TextBox>
                    </div>
                    <div>
                        <label style="font-size: 0.76rem; font-weight: 700; color: #475569; display: block; margin-bottom: 4px; text-transform: uppercase; letter-spacing: 0.03em;">
                            Año Fiscal
                        </label>
                        <asp:TextBox ID="txtAnioFiscal" runat="server" CssClass="ctrl-input ctrl-readonly" ReadOnly="true" Style="width: 100%; height: 36px; font-weight: 800; text-align: center; font-size: 0.92rem; color: #0284c7;"></asp:TextBox>
                    </div>
                </div>

                <!-- FILA 2: PARÁMETROS DIMM (TIPO EMPLEADOR, ENTE SEGURIDAD SOCIAL, ANTICIPADA) -->
                <div style="display: grid; grid-template-columns: 1fr 1fr 180px; gap: 16px; align-items: flex-end; border-top: 1px solid #e2e8f0; padding-top: 14px;">
                    <div>
                        <label style="font-size: 0.76rem; font-weight: 700; color: #475569; display: block; margin-bottom: 4px; text-transform: uppercase; letter-spacing: 0.03em;">
                            Tipo empleador: *
                        </label>
                        <asp:DropDownList ID="ddlTipoEmpleador" runat="server" CssClass="ctrl-input" AutoPostBack="true" OnSelectedIndexChanged="ddlTipoEmpleador_SelectedIndexChanged" onchange="onTipoEmpleadorChange();" Style="width: 100%; height: 36px; font-size: 0.86rem; font-weight: 600;">
                            <asp:ListItem Value="PRIVADO_MIXTO" Selected="True">Privado o Mixto</asp:ListItem>
                            <asp:ListItem Value="PUBLICO">Público o IFIS</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div>
                        <label style="font-size: 0.76rem; font-weight: 700; color: #475569; display: block; margin-bottom: 4px; text-transform: uppercase; letter-spacing: 0.03em;">
                            Ente Seguridad Social: *
                        </label>
                        <asp:DropDownList ID="ddlEnteSegSocial" runat="server" CssClass="ctrl-input ctrl-readonly" Enabled="false" Style="width: 100%; height: 36px; font-size: 0.86rem; font-weight: 600;">
                            <asp:ListItem Value="IESS" Selected="True">IESS</asp:ListItem>
                            <asp:ListItem Value="ISSFA/ISSPOL">ISSFA/ISSPOL</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div>
                        <label style="font-size: 0.76rem; font-weight: 700; color: #475569; display: block; margin-bottom: 4px; text-transform: uppercase; letter-spacing: 0.03em;">
                            Declaración Anticipada:
                        </label>
                        <div style="height: 36px; display: flex; align-items: center; background: #f8fafc; border: 1px solid #cbd5e1; border-radius: 5px; padding: 0 12px; box-sizing: border-box;">
                            <asp:CheckBox ID="chkAnticipada" runat="server" Text=" Anticipada" Font-Bold="true" ForeColor="#1e293b" Font-Size="Small" />
                        </div>
                    </div>
                </div>

                <!-- Campo Oculto SBU Vigente para backend -->
                <asp:HiddenField ID="hfSbu" runat="server" Value="482.00" />
            </div>
        </div>

        <!-- ========================================================================= -->
        <!-- TABLA SUPERIOR DE RETENCIONES (EXACTAMENTE COMO EN DIMM)                  -->
        <!-- ========================================================================= -->
        <div class="rdep-card">
            <div class="rdep-card-header">
                <span>&#9660; RDEP &bull; Retenciones en la Fuente de Impuesto a la Renta</span>
            </div>
            <asp:Panel ID="pnlNomina" runat="server" Style="padding:12px 16px; border-bottom:1px solid #d7e6f5;">
                <a href="#" role="button" class="rdep-nomina-open" onclick="document.getElementById('rdepNominaModal').hidden=false;return false;" onkeydown="if(event.key===' '){event.preventDefault();this.click();}">↓ Agregar desde Nómina</a>
                <span style="margin-left:8px;color:#64748b;font-size:12px;">Solo se incorpora la identidad. Guarde el avance para conservarla.</span>
                <div id="rdepNominaModal" hidden="hidden" style="position:fixed;inset:0;z-index:2000;background:rgba(15,35,57,.58);padding:5vh 12px;overflow:auto;">
                    <div style="max-width:760px;margin:auto;background:white;border:1px solid #c9deed;border-radius:10px;box-shadow:0 18px 45px rgba(12,35,56,.25);overflow:hidden;">
                        <div style="padding:15px 18px;background:#f0f8ff;color:#075985;font-weight:800;">TRABAJADORES DISPONIBLES DESDE NÓMINA</div>
                        <div style="padding:15px 18px;overflow:auto;max-height:55vh;">
                            <label class="rdep-nomina-select-all radPreventDecorate"><input class="radPreventDecorate" type="checkbox" onchange="var elegido=this.checked;document.querySelectorAll('#rdepNominaModal input[name=nominaSeleccion]').forEach(function(c){if(!c.disabled)c.checked=elegido;})" /> Seleccionar todos los disponibles</label>
                            <table class="dimm-grid-table" style="width:100%;margin-top:10px;"><thead><tr><th>Seleccionar</th><th>Identificación</th><th>Trabajador</th><th>Estado</th></tr></thead><tbody><asp:Literal ID="litNomina" runat="server" /></tbody></table>
                        </div>
                        <div style="padding:12px 18px;border-top:1px solid #d7e6f5;display:flex;justify-content:flex-end;gap:8px;">
                            <a href="#" role="button" class="rdep-nomina-cancel" onclick="document.getElementById('rdepNominaModal').hidden=true;return false;" onkeydown="if(event.key===' '){event.preventDefault();this.click();}">Cancelar</a>
                            <asp:LinkButton ID="btnImportarNomina" runat="server" CssClass="btn-action-primary" OnClick="btnImportarNomina_Click">Agregar seleccionados</asp:LinkButton>
                        </div>
                    </div>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlProyeccionSinAnio" runat="server" Visible="false" Style="padding:9px 16px;color:#8b5207;background:#fff8ea;border-bottom:1px solid #efd29a;font-size:12px;">
                No se puede buscar trabajadores de Proyección de Gastos: este caso RDEP no tiene año fiscal registrado en la venta.
            </asp:Panel>

            <asp:Panel ID="pnlProyeccion" runat="server" Style="padding:12px 16px; border-bottom:1px solid #d7e6f5;" Visible="false">
                <a href="#" role="button" class="rdep-nomina-open" onclick="document.getElementById('rdepProyeccionModal').hidden=false;return false;" onkeydown="if(event.key===' '){event.preventDefault();this.click();}">↓ Agregar desde Proyección de Gastos</a>
                <span style="margin-left:8px;color:#64748b;font-size:12px;">Se precargan identidad y seis gastos como borrador. Revise los valores; las cargas requieren selección expresa y debe guardar el avance.</span>
                <div id="rdepProyeccionModal" hidden="hidden" style="position:fixed;inset:0;z-index:2000;background:rgba(15,35,57,.58);padding:5vh 12px;overflow:auto;">
                    <div style="max-width:820px;margin:auto;background:white;border:1px solid #c9deed;border-radius:10px;box-shadow:0 18px 45px rgba(12,35,56,.25);overflow:hidden;">
                        <div style="padding:15px 18px;background:#f0f8ff;color:#075985;font-weight:800;">TRABAJADORES DISPONIBLES DESDE PROYECCIÓN DE GASTOS</div>
                        <div style="padding:15px 18px;overflow:auto;max-height:55vh;">
                            <label class="rdep-nomina-select-all radPreventDecorate"><input class="radPreventDecorate" type="checkbox" onchange="var elegido=this.checked;document.querySelectorAll('#rdepProyeccionModal input[name=proyeccionSeleccion]').forEach(function(c){if(!c.disabled&amp;&amp;c.getAttribute('data-conflict')!=='1'&amp;&amp;c.getAttribute('data-existing')!=='1')c.checked=elegido;})" /> Seleccionar todos los disponibles sin origen duplicado</label>
                            <p style="font-size:12px;color:#64748b;">Si un trabajador ya está registrado, selecciónelo individualmente para actualizar solo sus seis gastos. Los ingresos proyectados no se convierten en sueldo de RDEP.</p>
                            <table class="dimm-grid-table" style="width:100%;margin-top:10px;"><thead><tr><th>Seleccionar</th><th>Identificación</th><th>Trabajador</th><th>Origen</th><th>Cargas disponibles</th><th>Estado</th></tr></thead><tbody><asp:Literal ID="litProyeccion" runat="server" /></tbody></table>
                        </div>
                        <div style="padding:12px 18px;border-top:1px solid #d7e6f5;display:flex;justify-content:flex-end;gap:8px;">
                            <a href="#" role="button" class="rdep-nomina-cancel" onclick="document.getElementById('rdepProyeccionModal').hidden=true;return false;" onkeydown="if(event.key===' '){event.preventDefault();this.click();}">Cancelar</a>
                            <asp:LinkButton ID="btnImportarProyeccion" runat="server" CssClass="btn-action-primary" OnClick="btnImportarProyeccion_Click" OnClientClick="if (!document.querySelector('#rdepProyeccionModal input[name=proyeccionSeleccion]:checked, #rdepProyeccionModal input[name=proyeccionCargas]:checked')) { alert('Seleccione un trabajador.'); return false; }">Agregar / actualizar seleccionados</asp:LinkButton>
                        </div>
                    </div>
                </div>
            </asp:Panel>

            <!-- BUSCADOR EXACTO DEL DIMM -->
            <div class="dimm-search-bar" data-filtros-auto="1">
                <div class="dimm-search-group">
                    <label>Identificación</label>
                    <asp:TextBox ID="txtFiltroIdentificacion" runat="server" CssClass="ctrl-input" Style="width: 150px;"></asp:TextBox>
                </div>
                <div class="dimm-search-group">
                    <label>Establecimiento</label>
                    <asp:TextBox ID="txtFiltroEstablecimiento" runat="server" CssClass="ctrl-input" Style="width: 70px;" MaxLength="3"></asp:TextBox>
                </div>
                <asp:LinkButton ID="btnBuscarTrabajadores" runat="server" data-consultar-auto="1" CausesValidation="false" CssClass="btn-action-secondary" OnClick="btnBuscarTrabajadores_Click">
                    <i class="fa fa-search"></i> Buscar
                </asp:LinkButton>
                <asp:LinkButton ID="btnLimpiarFiltro" runat="server" CssClass="btn-action-secondary" OnClick="btnLimpiarFiltro_Click" Visible="false">
                    Limpiar Filtro
                </asp:LinkButton>
                <span style="font-size: 0.81rem; color: #64748b; font-weight: 600; margin-left: 8px;">
                    <asp:Label ID="lblCoincidencias" runat="server" Text="0 coincidencias encontradas."></asp:Label>
                </span>
                <asp:LinkButton ID="btnNuevoTrabajadorBar" runat="server" CssClass="btn-action-primary" OnClick="btnNuevoTrabajador_Click" Style="margin-left: auto;">
                    <i class="fa fa-user-plus"></i> + Nuevo Trabajador
                </asp:LinkButton>
            </div>

            <!-- TABLA SUPERIOR CON COLUMNAS EXACTAS DEL DIMM -->
            <div style="overflow-x: auto;">
                <table class="dimm-grid-table">
                    <thead>
                        <tr>
                            <th style="width: 60px; text-align: center;">Tipo Id</th>
                            <th style="width: 125px;">Identificación</th>
                            <th>Apellidos y Nombres</th>
                            <th style="width: 80px; text-align: center;">Estab</th>
                            <th style="text-align: right; width: 135px;">Sueldos y Salarios</th>
                            <th style="text-align: right; width: 130px;">Base Imponible</th>
                            <th style="text-align: right; width: 115px;">IR Causado</th>
                            <th style="text-align: right; width: 115px;">Valor Retenido</th>
                            <th style="text-align: center; width: 140px;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="rptRetenciones" runat="server" OnItemCommand="rptRetenciones_ItemCommand">
                            <ItemTemplate>
                                <tr class='<%# IsFilaActiva(Eval("id")) ? "row-active" : "" %>'>
                                    <td style="font-weight: 700; text-align: center;"><%# Eval("empleado.tipIdRet") %></td>
                                    <td style="font-weight: 700; color: #0284c7; font-family: monospace;"><%# Eval("empleado.idRet") %></td>
                                    <td><strong><%# Eval("empleado.apellidoTrab") %></strong> <%# Eval("empleado.nombreTrab") %></td>
                                    <td style="text-align: center;"><%# Eval("empleado.estab") %></td>
                                    <td style="text-align: right; font-family: monospace;"><%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}", Eval("suelSal")) %></td>
                                    <td style="text-align: right; font-family: monospace;"><%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}", Eval("basImp")) %></td>
                                    <td style="text-align: right; font-family: monospace;"><%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}", Eval("impRentCaus")) %></td>
                                    <td style="text-align: right; font-family: monospace; font-weight: 700; color: #075985;"><%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}", Eval("valRet")) %></td>
                                    <td style="text-align: center; white-space: nowrap;">
                                        <asp:LinkButton ID="btnEditar" runat="server" CommandName="Editar" CommandArgument='<%# Eval("id") %>' CssClass="btn-action-secondary" Style="padding: 2px 8px; font-size: 11px; height: 26px; min-height: 26px; display: inline-flex; align-items: center; gap: 4px;">
                                            <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"></path><path d="M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z"></path></svg>
                                            <span>Editar</span>
                                        </asp:LinkButton>
                                        <asp:LinkButton ID="btnEliminar" runat="server" CommandName="Eliminar" CommandArgument='<%# Eval("id") %>' CssClass="btn-action-danger" Style="padding: 2px 8px; font-size: 11px; height: 26px; min-height: 26px; display: inline-flex; align-items: center; gap: 4px;" OnClientClick="return confirm('¿Está seguro de eliminar este trabajador de la nómina?');" title="Eliminar trabajador">
                                            <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><polyline points="3 6 5 6 21 6"></polyline><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"></path><line x1="10" y1="11" x2="10" y2="17"></line><line x1="14" y1="11" x2="14" y2="17"></line></svg>
                                            <span>Eliminar</span>
                                        </asp:LinkButton>
                                    </td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:PlaceHolder ID="phSinTrabajadores" runat="server" Visible="false">
                            <tr>
                                <td colspan="9" style="text-align: center; padding: 34px 20px; color: #64748b; background: #f8fafc;">
                                    <i class="fa fa-users" style="font-size: 32px; display: block; margin-bottom: 8px; color: #94a3b8;"></i>
                                    <div style="font-size: 0.95rem; font-weight: 700; color: #334155; margin-bottom: 4px;">
                                        0 trabajadores en la nómina
                                    </div>
                                    <div style="font-size: 0.82rem; color: #64748b; margin-bottom: 14px;">
                                        Aún no hay registros en la nómina. Complete la ficha a continuación o presione:
                                    </div>
                                    <asp:LinkButton ID="btnNuevoTrabajador" runat="server" CssClass="btn-action-primary" OnClick="btnNuevoTrabajador_Click">
                                        <i class="fa fa-user-plus"></i> + Nuevo Trabajador
                                    </asp:LinkButton>
                                </td>
                            </tr>
                        </asp:PlaceHolder>
                    </tbody>
                </table>
            </div>
        </div>

        <!-- ========================================================================= -->
        <!-- FICHA DEL TRABAJADOR INTEGRADA (ORDEN ESTRICTO 1 A 15 DE DIMM)            -->
        <!-- ========================================================================= -->
        <div class="worker-form-card">
            
            <asp:HiddenField ID="hfTrabajadorId" runat="server" />
            <asp:HiddenField ID="hfTabActiva" runat="server" Value="tab1" />
            <asp:HiddenField ID="hfGestionTerminada" runat="server" Value="0" />

            <!-- ENCABEZADO DE LA FICHA -->
            <div class="worker-form-header">
                <div class="worker-form-title">
                    <span style="font-size: 11px; font-weight: 800; color: #0284c7; background: #f0f9ff; padding: 2px 7px; border-radius: 4px; border: 1px solid #bae6fd;">DIMM RDEP</span>
                    <h3><asp:Label ID="lblTituloFicha" runat="server" Text="Ficha del Trabajador"></asp:Label></h3>
                    <asp:Label ID="lblBadgeEstadoFicha" runat="server" CssClass="badge-status badge-status-new" Text="Nuevo Registro"></asp:Label>
                </div>
                <div style="display: flex; gap: 8px; align-items: center;">
                    <asp:LinkButton ID="btnLimpiarFichaTop" runat="server" CssClass="btn-action-secondary" OnClick="btnLimpiarFicha_Click" Style="display: inline-flex; align-items: center; gap: 5px;">
                        <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><line x1="12" y1="5" x2="12" y2="19"></line><line x1="5" y1="12" x2="19" y2="12"></line></svg>
                        <span>Limpiar / Nuevo</span>
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnRecalcularFichaTop" runat="server" CssClass="btn-action-secondary" OnClick="btnRecalcularFicha_Click" Style="display: inline-flex; align-items: center; gap: 5px;">
                        <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><rect x="4" y="2" width="16" height="20" rx="2"></rect><line x1="8" y1="6" x2="16" y2="6"></line><line x1="16" y1="14" x2="16" y2="18"></line><path d="M8 10h.01M12 10h.01M16 10h.01M8 14h.01M12 14h.01M8 18h.01M12 18h.01"></path></svg>
                        <span>Recalcular Ficha</span>
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnGuardarTrabajadorTop" runat="server" CssClass="btn-action-primary" OnClick="btnGuardarTrabajador_Click" Style="display: inline-flex; align-items: center; gap: 5px;">
                        <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"></polyline></svg>
                        <span>Guardar Trabajador en Nómina</span>
                    </asp:LinkButton>
                </div>
            </div>

            <!-- PESTAÑAS (TABS) CORPORATIVAS DEL FLUJO (SIN TELERIK) -->
            <div class="rdep-nav-tabs">
                <a href="javascript:void(0);" id="tab_btn_tab1" class="rdep-nav-tab active" onclick="switchRdepTab('tab1')">
                    <span class="tab-num">1</span> DATOS DEL TRABAJADOR
                </a>
                <a href="javascript:void(0);" id="tab_btn_tab2" class="rdep-nav-tab" onclick="switchRdepTab('tab2')">
                    <span class="tab-num">2</span> INGRESOS
                </a>
                <a href="javascript:void(0);" id="tab_btn_tab3" class="rdep-nav-tab" onclick="switchRdepTab('tab3')">
                    <span class="tab-num">3</span> GASTOS Y EXONERACIONES
                </a>
                <a href="javascript:void(0);" id="tab_btn_tab4" class="rdep-nav-tab" onclick="switchRdepTab('tab4')">
                    <span class="tab-num">4</span> RESUMEN IMPOSITIVO
                </a>
            </div>

            <!-- ========================================================================= -->
            <!-- PESTAÑA 1: DATOS DEL TRABAJADOR (ORDEN EXACTO 1 A 15 DEL DIMM)            -->
            <!-- ========================================================================= -->
            <div id="pane_tab1" class="rdep-tab-pane">
                <div class="dimm-sheet-panel">

                    <!-- 1. Beneficio provincia de Galápagos -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">1. Beneficio provincia de Galápagos *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlBenGalpg" runat="server" CssClass="ctrl-input ctrl-sm">
                                <asp:ListItem Value="NO" Selected="True">NO</asp:ListItem>
                                <asp:ListItem Value="SI">SI</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 2. Trabajador con o a cargo de personas con discapacidad, enfermedades catastróficas, raras y/o huérfanas -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">2. Trabajador con o a cargo de personas con discapacidad, enfermedades catastróficas, raras y/o huérfanas *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlEnfcatastro" runat="server" CssClass="ctrl-input ctrl-sm">
                                <asp:ListItem Value="NO" Selected="True">NO</asp:ListItem>
                                <asp:ListItem Value="SI">SI</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 3. Número de cargas familiares para rebaja de gastos personales -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">3. Número de cargas familiares para rebaja de gastos personales *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlNumCargRebGastPers" runat="server" CssClass="ctrl-input ctrl-sm">
                                <asp:ListItem Value="0">0</asp:ListItem>
                                <asp:ListItem Value="1" Selected="True">1</asp:ListItem>
                                <asp:ListItem Value="2">2</asp:ListItem>
                                <asp:ListItem Value="3">3</asp:ListItem>
                                <asp:ListItem Value="4">4</asp:ListItem>
                                <asp:ListItem Value="5">5 o más</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 4. Tipo de Identificación del trabajador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">4. Tipo de Identificación del trabajador *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlTipIdRet" runat="server" CssClass="ctrl-input ctrl-md">
                                <asp:ListItem Value="C" Selected="True">C - Cédula</asp:ListItem>
                                <asp:ListItem Value="P">P - Pasaporte</asp:ListItem>
                                <asp:ListItem Value="R">R - RUC</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 5. Número de Identificación del trabajador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">5. Número de Identificación del trabajador *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtIdRet" runat="server" CssClass="ctrl-input ctrl-md" MaxLength="13" placeholder="Ej: 1712345678"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 6. Apellidos del trabajador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">6. Apellidos del trabajador *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtApellidoTrab" runat="server" CssClass="ctrl-input ctrl-lg" MaxLength="100" placeholder="APELLIDOS"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 7. Nombres del trabajador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">7. Nombres del trabajador *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtNombreTrab" runat="server" CssClass="ctrl-input ctrl-lg" MaxLength="100" placeholder="NOMBRES"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 8. Código del establecimiento (ORDEN DIMM: Inmediatamente después de nombres) -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">8. Código del establecimiento *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtEstab" runat="server" CssClass="ctrl-input ctrl-xs" MaxLength="3" Text="001" placeholder="001"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 9. Residencia del trabajador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">9. Residencia del trabajador *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlResidenciaTrab" runat="server" CssClass="ctrl-input ctrl-md" onchange="onResidenciaTrabChange();">
                                <asp:ListItem Value="01" Selected="True">01 - RESIDENTE LOCAL</asp:ListItem>
                                <asp:ListItem Value="02">02 - RESIDENTE EN EL EXTERIOR</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 10. País de residencia del trabajador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">10. País de residencia del trabajador *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtPaisResidencia" runat="server" CssClass="ctrl-input ctrl-lg" list="dlPaises" autocomplete="off" placeholder="Escriba o seleccione un país..."></asp:TextBox>
                            <datalist id="dlPaises">
                                <option value="AFGANISTÁN"></option>
                                <option value="ALBANIA"></option>
                                <option value="ALEMANIA"></option>
                                <option value="ANDORRA"></option>
                                <option value="ANGOLA"></option>
                                <option value="ANTIGUA Y BARBUDA"></option>
                                <option value="ARABIA SAUDITA"></option>
                                <option value="ARGELIA"></option>
                                <option value="ARGENTINA"></option>
                                <option value="ARMENIA"></option>
                                <option value="ARUBA"></option>
                                <option value="AUSTRALIA"></option>
                                <option value="AUSTRIA"></option>
                                <option value="AZERBAYÁN"></option>
                                <option value="BAHAMAS"></option>
                                <option value="BAHREIN"></option>
                                <option value="BANGLADESH"></option>
                                <option value="BARBADOS"></option>
                                <option value="BÉLGICA"></option>
                                <option value="BELICE"></option>
                                <option value="BENIN"></option>
                                <option value="BERMUDAS"></option>
                                <option value="BIELORRUSIA"></option>
                                <option value="BOLIVIA"></option>
                                <option value="BOSNIA Y HERZEGOVINA"></option>
                                <option value="BOTSWANA"></option>
                                <option value="BRASIL"></option>
                                <option value="BRUNEI"></option>
                                <option value="BULGARIA"></option>
                                <option value="BURKINA FASO"></option>
                                <option value="BURUNDI"></option>
                                <option value="BUTÁN"></option>
                                <option value="CABO VERDE"></option>
                                <option value="CAMBOYA"></option>
                                <option value="CAMERÚN"></option>
                                <option value="CANADÁ"></option>
                                <option value="CHAD"></option>
                                <option value="CHILE"></option>
                                <option value="CHINA"></option>
                                <option value="CHIPRE"></option>
                                <option value="COLOMBIA"></option>
                                <option value="COMORAS"></option>
                                <option value="CONGO"></option>
                                <option value="COREA DEL NORTE"></option>
                                <option value="COREA DEL SUR"></option>
                                <option value="COSTA DE MARFIL"></option>
                                <option value="COSTA RICA"></option>
                                <option value="CROACIA"></option>
                                <option value="CUBA"></option>
                                <option value="CURAZAO"></option>
                                <option value="DINAMARCA"></option>
                                <option value="DOMINICA"></option>
                                <option value="ECUADOR"></option>
                                <option value="EGIPTO"></option>
                                <option value="EL SALVADOR"></option>
                                <option value="EMIRATOS ÁRABES UNIDOS"></option>
                                <option value="ERITREA"></option>
                                <option value="ESLOVAQUIA"></option>
                                <option value="ESLOVENIA"></option>
                                <option value="ESPAÑA"></option>
                                <option value="ESTADOS UNIDOS"></option>
                                <option value="ESTONIA"></option>
                                <option value="ETIOPÍA"></option>
                                <option value="FILIPINAS"></option>
                                <option value="FINLANDIA"></option>
                                <option value="FIYI"></option>
                                <option value="FRANCIA"></option>
                                <option value="GABÓN"></option>
                                <option value="GAMBIA"></option>
                                <option value="GEORGIA"></option>
                                <option value="GHANA"></option>
                                <option value="GIBRALTAR"></option>
                                <option value="GRANADA"></option>
                                <option value="GRECIA"></option>
                                <option value="GROENLANDIA"></option>
                                <option value="GUATEMALA"></option>
                                <option value="GUINEA"></option>
                                <option value="GUINEA ECUATORIAL"></option>
                                <option value="GUINEA-BISSAU"></option>
                                <option value="GUYANA"></option>
                                <option value="HAITÍ"></option>
                                <option value="HONDURAS"></option>
                                <option value="HONG KONG"></option>
                                <option value="HUNGRÍA"></option>
                                <option value="INDIA"></option>
                                <option value="INDONESIA"></option>
                                <option value="IRAK"></option>
                                <option value="IRÁN"></option>
                                <option value="IRLANDA"></option>
                                <option value="ISLANDIA"></option>
                                <option value="ISLAS CAIMÁN"></option>
                                <option value="ISLAS VÍRGENES BRITÁNICAS"></option>
                                <option value="ISLAS VÍRGENES DE EE.UU."></option>
                                <option value="ISRAEL"></option>
                                <option value="ITALIA"></option>
                                <option value="JAMAICA"></option>
                                <option value="JAPÓN"></option>
                                <option value="JORDANIA"></option>
                                <option value="KAZAJISTÁN"></option>
                                <option value="KENIA"></option>
                                <option value="KIRGUISTÁN"></option>
                                <option value="KUWAIT"></option>
                                <option value="LAOS"></option>
                                <option value="LESOTO"></option>
                                <option value="LETONIA"></option>
                                <option value="LÍBANO"></option>
                                <option value="LIBERIA"></option>
                                <option value="LIBIA"></option>
                                <option value="LIECHTENSTEIN"></option>
                                <option value="LITUANIA"></option>
                                <option value="LUXEMBURGO"></option>
                                <option value="MACAO"></option>
                                <option value="MACEDONIA DEL NORTE"></option>
                                <option value="MADAGASCAR"></option>
                                <option value="MALASIA"></option>
                                <option value="MALAWI"></option>
                                <option value="MALDIVAS"></option>
                                <option value="MALÍ"></option>
                                <option value="MALTA"></option>
                                <option value="MARRUECOS"></option>
                                <option value="MAURICIO"></option>
                                <option value="MAURITANIA"></option>
                                <option value="MÉXICO"></option>
                                <option value="MÓNACO"></option>
                                <option value="MONGOLIA"></option>
                                <option value="MONTENEGRO"></option>
                                <option value="MOZAMBIQUE"></option>
                                <option value="MYANMAR"></option>
                                <option value="NAMIBIA"></option>
                                <option value="NEPAL"></option>
                                <option value="NICARAGUA"></option>
                                <option value="NÍGER"></option>
                                <option value="NIGERIA"></option>
                                <option value="NORUEGA"></option>
                                <option value="NUEVA ZELANDA"></option>
                                <option value="OMÁN"></option>
                                <option value="PAÍSES BAJOS"></option>
                                <option value="PAKISTÁN"></option>
                                <option value="PALESTINA"></option>
                                <option value="PANAMÁ"></option>
                                <option value="PAPÚA NUEVA GUINEA"></option>
                                <option value="PARAGUAY"></option>
                                <option value="PERÚ"></option>
                                <option value="POLONIA"></option>
                                <option value="PORTUGAL"></option>
                                <option value="PUERTO RICO"></option>
                                <option value="QATAR"></option>
                                <option value="REINO UNIDO"></option>
                                <option value="REPÚBLICA CHECA"></option>
                                <option value="REPÚBLICA DOMINICANA"></option>
                                <option value="RUMANÍA"></option>
                                <option value="RUSIA"></option>
                                <option value="RUANDA"></option>
                                <option value="SAN MARINO"></option>
                                <option value="SENEGAL"></option>
                                <option value="SERBIA"></option>
                                <option value="SINGAPUR"></option>
                                <option value="SIRIA"></option>
                                <option value="SOMALIA"></option>
                                <option value="SRI LANKA"></option>
                                <option value="SUDÁFRICA"></option>
                                <option value="SUDÁN"></option>
                                <option value="SUECIA"></option>
                                <option value="SUIZA"></option>
                                <option value="SURINAM"></option>
                                <option value="TAILANDIA"></option>
                                <option value="TAIWÁN"></option>
                                <option value="TANZANIA"></option>
                                <option value="TAYIKISTÁN"></option>
                                <option value="TOGO"></option>
                                <option value="TRINIDAD Y TOBAGO"></option>
                                <option value="TÚNEZ"></option>
                                <option value="TURQUÍA"></option>
                                <option value="UCRANIA"></option>
                                <option value="UGANDA"></option>
                                <option value="URUGUAY"></option>
                                <option value="UZBEKISTÁN"></option>
                                <option value="VATICANO"></option>
                                <option value="VENEZUELA"></option>
                                <option value="VIETNAM"></option>
                                <option value="YEMEN"></option>
                                <option value="ZAMBIA"></option>
                                <option value="ZIMBABWE"></option>
                            </datalist>
                        </div>
                    </div>

                    <!-- 11. Aplica convenio para evitar doble imposición -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">11. Aplica convenio para evitar doble imposición *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlAplicaConvenio" runat="server" CssClass="ctrl-input ctrl-sm">
                                <asp:ListItem Value="" Selected="True"></asp:ListItem>
                                <asp:ListItem Value="SI">SI</asp:ListItem>
                                <asp:ListItem Value="NO">NO</asp:ListItem>
                                <asp:ListItem Value="NA">NA - No Aplica</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 12. Condición del trabajador respecto a discapacidades -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">12. Condición del trabajador respecto a discapacidades *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlTipoTrabajDiscap" runat="server" CssClass="ctrl-input ctrl-lg">
                                <asp:ListItem Value="01" Selected="True">01 - Sin discapacidad / No aplica</asp:ListItem>
                                <asp:ListItem Value="02">02 - Persona con discapacidad</asp:ListItem>
                                <asp:ListItem Value="03">03 - Sustituto de persona con discapacidad</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 13. Porcentaje de discapacidad -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">13. Porcentaje de discapacidad (%)</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtPorcentajeDiscap" runat="server" CssClass="ctrl-input ctrl-xs ctrl-num" Text="0"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 14. Tipo de identificación de la persona con discapacidad a quien sustituye o representa -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">14. Tipo de identificación de la persona a quien sustituye o representa</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlTipIdDiscap" runat="server" CssClass="ctrl-input ctrl-sm">
                                <asp:ListItem Value="N" Selected="True">N - No Aplica</asp:ListItem>
                                <asp:ListItem Value="C">C - Cédula</asp:ListItem>
                                <asp:ListItem Value="P">P - Pasaporte</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 15. Número de Identificación de la persona con discapacidad a quien sustituye o representa -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">15. Número de Identificación de la persona a quien sustituye o representa</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtIdDiscap" runat="server" CssClass="ctrl-input ctrl-md" Text=""></asp:TextBox>
                        </div>
                    </div>

                    <!-- Celda de balance visual -->
                    <div class="dimm-field-row" style="background: #ffffff;"></div>

                    <div class="dimm-field-row col-span-2" style="font-size: 0.74rem; color: #64748b; font-style: italic; padding: 10px 14px; background: #f8fafc;">
                        * NOTA OFICIAL DIMM: Se registrará el código de establecimiento (conforme al RUC del empleador) en el que el trabajador habitualmente presta sus servicios.
                    </div>
                </div>

                <!-- BOTÓN AVANZAR AL FINAL DEL PASO 1 -->
                <div class="worker-form-footer" style="margin-top: 18px;">
                    <div>
                        <asp:LinkButton ID="btnLimpiarPaso1" runat="server" CssClass="btn-action-secondary" OnClick="btnLimpiarFicha_Click">
                            <i class="fa fa-times"></i> Limpiar Formulario
                        </asp:LinkButton>
                    </div>
                    <div style="display: flex; gap: 8px;">
                        <a href="javascript:void(0);" class="btn-action-primary" onclick="switchRdepTab('tab2')">
                            Avanzar a 2. Ingresos <i class="fa fa-arrow-right"></i>
                        </a>
                    </div>
                </div>
            </div>

            <!-- ========================================================================= -->
            <!-- PESTAÑA 2: INGRESOS (ORDEN EXACTO 1 A 11 DEL DIMM)                        -->
            <!-- ========================================================================= -->
            <div id="pane_tab2" class="rdep-tab-pane" style="display: none;">
                <div class="dimm-sheet-panel">
                    
                    <!-- 1. Sueldos, salarios y otros ingresos gravados de impuesto a la renta (materia gravada de la seguridad social) -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">1. Sueldos, salarios y otros ingresos gravados (materia gravada de la seguridad social) *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtSuelSal" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 2. Otros ingresos gravados de impuesto a la renta (materia no gravada de la seguridad social) -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">2. Otros ingresos gravados (materia no gravada de la seguridad social) *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtSobSuelComRemu" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 3. Participación utilidades -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">3. Participación utilidades *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtPartUtil" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 4. Ingresos gravados generados con otros empleadores -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">4. Ingresos gravados generados con otros empleadores *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtIntGrabGen" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 5. Impuesto a la renta asumido por este empleador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">5. Impuesto a la renta asumido por este empleador *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtImpRentEmpl" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 6. Décimo tercer sueldo (con asistente 01/dic al 30/nov) -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">
                            6. Décimo tercer sueldo *
                            <div style="font-size: 0.72rem; color: #64748b; font-weight: normal;">Período oficial: 01/dic al 30/nov</div>
                        </div>
                        <div class="dimm-field-control" style="display: flex; align-items: center; gap: 8px;">
                            <asp:TextBox ID="txtDecimTer" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                            <asp:LinkButton ID="btnAuto13ro" runat="server" CssClass="btn-action-secondary" OnClientClick="abrirModalDecimo3ro(); return false;" Style="white-space: nowrap;">
                                <i class="fa fa-calculator"></i> Asistente / Calcular
                            </asp:LinkButton>
                        </div>
                    </div>

                    <!-- 7. Décimo cuarto sueldo (asistente de cálculo SBU) -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">
                            7. Décimo cuarto sueldo *
                            <div style="font-size: 0.72rem; color: #64748b; font-weight: normal;">Calculado sobre 1 SBU vigente</div>
                        </div>
                        <div class="dimm-field-control" style="display: flex; align-items: center; gap: 8px;">
                            <asp:DropDownList ID="ddlRegionDecimo4to" runat="server" CssClass="ctrl-input" Style="width: 140px;">
                                <asp:ListItem Value="SIERRA_AMAZONICA" Selected="True">Sierra/Amazonía</asp:ListItem>
                                <asp:ListItem Value="COSTA_INSULAR">Costa/Insular</asp:ListItem>
                            </asp:DropDownList>
                            <asp:TextBox ID="txtDecimCuar" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                            <asp:LinkButton ID="btnAuto14to" runat="server" CssClass="btn-action-secondary" OnClientClick="abrirModalDecimo4to(); return false;" Style="white-space: nowrap;">
                                <i class="fa fa-calculator"></i> Asistente / Calcular
                            </asp:LinkButton>
                        </div>
                    </div>

                    <!-- 8. Fondo de reserva -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">8. Fondo de reserva *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtFondoReserva" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 9. Compensación Económica Salario Digno -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">9. Compensación Económica Salario Digno *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtSalarioDigno" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 10. Otros ingresos en relación de dependencia no materia gravada de IR -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">10. Otros ingresos en relación de dependencia que no constituyen materia gravada de IR *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtOtrosIngRenGrav" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 11. Ingresos gravados con este empleador (Informativo) -->
                    <div class="dimm-field-row col-span-2" style="background: #f0f9ff; border-left: 4px solid #0284c7;">
                        <div class="dimm-field-label" style="color: #075985;">11. Ingresos gravados con este empleador (Informativo)</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtIngGravConEsteEmpl" runat="server" CssClass="ctrl-input ctrl-num ctrl-readonly" ReadOnly="true" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                </div>

                <!-- BOTONES DE NAVEGACIÓN PASO 2 -->
                <div class="worker-form-footer" style="margin-top: 18px;">
                    <div>
                        <a href="javascript:void(0);" class="btn-action-secondary" onclick="switchRdepTab('tab1')">
                            <i class="fa fa-arrow-left"></i> Regresar a 1. Datos
                        </a>
                    </div>
                    <div style="display: flex; gap: 8px;">
                        <a href="javascript:void(0);" class="btn-action-primary" onclick="switchRdepTab('tab3')">
                            Avanzar a 3. Gastos y Exoneraciones <i class="fa fa-arrow-right"></i>
                        </a>
                    </div>
                </div>
            </div>

            <!-- ========================================================================= -->
            <!-- PESTAÑA 3: GASTOS, DEDUCCIONES Y EXONERACIONES                            -->
            <!-- ========================================================================= -->
            <div id="pane_tab3" class="rdep-tab-pane" style="display: none;">
                <div class="dimm-sheet-panel">

                    <!-- 1. Sistema de salario neto -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">1. Sistema de salario neto *</div>
                        <div class="dimm-field-control">
                            <asp:DropDownList ID="ddlSisSalNet" runat="server" CssClass="ctrl-input ctrl-lg">
                                <asp:ListItem Value="1" Selected="True">1 - Sin sistema de salario neto</asp:ListItem>
                                <asp:ListItem Value="2">2 - Con sistema de salario neto</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <!-- 2. Aporte personal a la seguridad social con este empleador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">2. Aporte personal a la seguridad social con este empleador (pagado por trabajador) *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtApoPerIess" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                            <asp:LinkButton ID="btnAutoIess" runat="server" CssClass="btn-action-secondary" OnClick="btnAutoAporteIess_Click" Style="white-space: nowrap;">
                                <i class="fa fa-magic"></i> 9.45%
                            </asp:LinkButton>
                        </div>
                    </div>

                    <!-- 3. Aporte personal a la seguridad social con otros empleadores -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">3. Aporte personal a la seguridad social con otros empleadores (pagado por trabajador) *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtAporPerIessConOtrosEmpls" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Celda de balance visual -->
                    <div class="dimm-field-row" style="background: #ffffff;"></div>

                    <!-- SUBSECCIÓN: GASTOS PERSONALES (EN ROJO COMO EN DIMM) -->
                    <div class="dimm-red-subheading col-span-2">GASTOS PERSONALES</div>

                    <!-- 4. Vivienda -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">4. Vivienda</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtDeducVivienda" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 5. Salud -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">5. Salud</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtDeducSalud" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 6. Educación Arte y Cultura -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">6. Educación Arte y Cultura</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtDeducEducartcult" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 7. Alimentación -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">7. Alimentación</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtDeducAliement" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 8. Vestimenta -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">8. Vestimenta</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtDeducVestim" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 9. Turismo -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">9. Turismo</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtDeduccionTurismo" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- SUBSECCIÓN: EXONERACIONES (EN ROJO COMO EN DIMM) -->
                    <div class="dimm-red-subheading col-span-2">EXONERACIONES</div>

                    <!-- 10. Discapacidad -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">10. Discapacidad</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtExoDiscap" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- 11. Tercera Edad -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">11. Tercera Edad</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtExoTerEd" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                </div>

                <!-- BOTONES DE NAVEGACIÓN PASO 3 -->
                <div class="worker-form-footer" style="margin-top: 18px;">
                    <div>
                        <a href="javascript:void(0);" class="btn-action-secondary" onclick="switchRdepTab('tab2')">
                            <i class="fa fa-arrow-left"></i> Regresar a 2. Ingresos
                        </a>
                    </div>
                    <div style="display: flex; gap: 8px;">
                        <a href="javascript:void(0);" class="btn-action-primary" onclick="switchRdepTab('tab4')">
                            Avanzar a 4. Resumen Impositivo <i class="fa fa-arrow-right"></i>
                        </a>
                    </div>
                </div>
            </div>

            <!-- ========================================================================= -->
            <!-- PESTAÑA 4: RESUMEN IMPOSITIVO (EXACTO COMO EN CAPTURA DIMM)               -->
            <!-- ========================================================================= -->
            <div id="pane_tab4" class="rdep-tab-pane" style="display: none;">
                <div class="dimm-sheet-panel">
                    
                    <div class="dimm-blue-subheading col-span-2">
                        <span>RESUMEN IMPOSITIVO</span>
                        <span style="font-size: 0.74rem; color: #64748b; font-weight: 600;">Cálculo oficial de retenciones del ejercicio</span>
                    </div>

                    <!-- Base Imponible gravada -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">Base Imponible gravada</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtBasImp" runat="server" CssClass="ctrl-input ctrl-num ctrl-readonly" ReadOnly="true" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Impuesto a la renta causado -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">Impuesto a la renta causado</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtImpRentCaus" runat="server" CssClass="ctrl-input ctrl-num ctrl-readonly" ReadOnly="true" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Rebaja por gastos personales -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">Rebaja por gastos personales</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtRebajaGastosPersonales" runat="server" CssClass="ctrl-input ctrl-num ctrl-readonly" ReadOnly="true" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Impuesto a la renta después de la rebaja -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">Impuesto a la renta después de la rebaja</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtImpuestoRentaRebajaGastosPersonales" runat="server" CssClass="ctrl-input ctrl-num ctrl-readonly" ReadOnly="true" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Valor del impuesto retenido y asumido por otros empleadores durante el periodo declarado -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">Valor del impuesto retenido y asumido por otros empleadores durante el periodo declarado *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtValRetAsuOtrosEmpls" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Valor del impuesto asumido por este empleador -->
                    <div class="dimm-field-row">
                        <div class="dimm-field-label">Valor del impuesto asumido por este empleador *</div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtValImpAsuEsteEmpl" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Valor del impuesto retenido al trabajador por este empleador -->
                    <div class="dimm-field-row col-span-2" style="background: #f0f9ff; border: 2px solid #0284c7; border-radius: 6px; margin: 4px;">
                        <div class="dimm-field-label" style="color: #075985; font-size: 0.9rem; font-weight: 800;">
                            Valor del impuesto retenido al trabajador por este empleador *
                        </div>
                        <div class="dimm-field-control">
                            <asp:TextBox ID="txtValRet" runat="server" CssClass="ctrl-input ctrl-num" Text="0.00" Style="font-size: 1.05rem; font-weight: 800; color: #0284c7; height: 36px; border-color: #0284c7;"></asp:TextBox>
                        </div>
                    </div>

                </div>

                <!-- BOTONES DE NAVEGACIÓN Y GUARDAR AL FINAL DEL RESUMEN -->
                <div class="worker-form-footer" style="margin-top: 20px;">
                    <div>
                        <a href="javascript:void(0);" class="btn-action-secondary" onclick="switchRdepTab('tab3')">
                            <i class="fa fa-arrow-left"></i> Regresar a 3. Gastos
                        </a>
                    </div>
                    <div style="display: flex; gap: 8px;">
                        <asp:LinkButton ID="btnRecalcularFicha" runat="server" CssClass="btn-action-secondary" OnClick="btnRecalcularFicha_Click">
                            <i class="fa fa-calculator"></i> Recalcular Ficha
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnLimpiarFicha" runat="server" CssClass="btn-action-secondary" OnClick="btnLimpiarFicha_Click">
                            <i class="fa fa-times"></i> Limpiar / Nuevo
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnGuardarTrabajador" runat="server" CssClass="btn-action-primary" OnClick="btnGuardarTrabajador_Click">
                            <i class="fa fa-check"></i> Guardar Trabajador en Nómina
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnFinalizarDesdeTab4" runat="server" CssClass="btn-action-primary" style="background: #e8f2ff !important; border-color: #b7d3f2 !important; color: #1e527a;" OnClick="btnFinalizarServicio_Click" OnClientClick="return confirm('¿Está seguro de finalizar este servicio de Relación de Dependencia? Esta acción registrará el cierre en el flujo de análisis.');" Visible="false">
                            <i class="fa fa-flag-checkered"></i> Finalizar Servicio
                        </asp:LinkButton>
                    </div>
                </div>
            </div>

        </div>

        <!-- ========================================================================= -->
        <!-- SECCIÓN AL FINAL: FINALIZACIÓN DEL SERVICIO / AVANZAR PROCESO EN FLUJO     -->
        <!-- (Solo visible al final de la gestión, no interrumpe el registro)           -->
        <!-- ========================================================================= -->
        <asp:Panel ID="pnlCierreServicio" runat="server" Visible="false">
            <div class="rdep-card" style="margin-top: 24px; border-top: 4px solid #16a34a;">
                <div class="rdep-card-header" style="background: #f0fdf4; border-left-color: #16a34a; color: #166534;">
                    <span><i class="fa fa-flag-checkered"></i> Cierre y Finalización del Servicio RDEP</span>
                    <asp:Label ID="lblEstadoServicioBadge" runat="server" CssClass="badge-status badge-status-new" Text="En Análisis"></asp:Label>
                </div>
                <div style="padding: 16px 20px; display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 14px; background: #ffffff;">
                    <div>
                        <div style="font-weight: 700; color: #0f172a; font-size: 0.95rem;">Avanzar Proceso en el Flujo de Análisis</div>
                        <div style="font-size: 0.82rem; color: #64748b; margin-top: 2px;">
                            Una vez registrada la nómina de trabajadores y generado el archivo XML para DIMM, avance el servicio para cerrar la etapa de análisis.
                        </div>
                    </div>
                    <div>
                        <asp:LinkButton ID="btnFinalizarServicio" runat="server" CssClass="btn-action-primary" style="background: #e8f2ff !important; border-color: #b7d3f2 !important; height: 36px !important; min-height: 36px !important; font-size: 0.88rem !important; color: #1e527a;" OnClick="btnFinalizarServicio_Click" OnClientClick="return confirm('¿Está seguro de finalizar este servicio de Relación de Dependencia? Esta acción registrará el cierre en el flujo de análisis.');">
                            <i class="fa fa-check-circle"></i> Finalizar Servicio y Avanzar Proceso
                        </asp:LinkButton>
                    </div>
                </div>
            </div>
        </asp:Panel>

    </div>

    <!-- MODAL POP-UP: ASISTENTE DE CÁLCULO DÉCIMO TERCER SUELDO -->
    <div id="modalDecimo3ro" class="rdep-modal-backdrop">
        <div class="rdep-modal-dialog">
            <div class="rdep-modal-header">
                <div class="modal-title-wrap">
                    <span class="modal-title-icon"><i class="fa fa-calculator"></i></span>
                    <span>Cálculo de Décimo Tercera Remuneración</span>
                </div>
                <button type="button" class="btn-close-modal" onclick="cerrarModalDecimo3ro();" title="Cerrar">&times;</button>
            </div>
            <div class="rdep-modal-body">
                <!-- Información del Trabajador -->
                <div class="rdep-modal-worker-info">
                    <div><span style="color: #64748b; font-size: 0.78rem; font-weight: 600;">CÉDULA:</span> <strong id="m13_lblCedula" style="color: #0284c7; font-family: monospace;">-</strong></div>
                    <div><span style="color: #64748b; font-size: 0.78rem; font-weight: 600;">TRABAJADOR:</span> <strong id="m13_lblNombre" style="color: #0f172a;">-</strong></div>
                </div>

                <!-- Tabla de Campos -->
                <div class="rdep-modal-table-box">
                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            DÍAS TRABAJADOS *
                            <small>360 para año completo o días efectivamente laborados (ej. 209, 194)</small>
                        </div>
                        <div class="modal-field-control">
                            <input type="number" id="m13_dias" class="ctrl-input ctrl-num" style="width: 140px;" min="1" max="360" value="360" oninput="calcular13roEnModal();" />
                        </div>
                    </div>

                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            TOTAL GANADO EN EL PERÍODO ($) *
                            <small>Sueldos, sobretiempos, comisiones y utilidades del período (01/dic - 30/nov)</small>
                        </div>
                        <div class="modal-field-control">
                            <input type="text" id="m13_totalGanado" class="ctrl-input ctrl-num" style="width: 140px;" value="0.00" oninput="calcular13roEnModal();" />
                        </div>
                    </div>

                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            RETENCIÓN / ANTICIPOS ($)
                            <small>Valores retenidos o pagados de forma anticipada (opcional)</small>
                        </div>
                        <div class="modal-field-control">
                            <input type="text" id="m13_retencion" class="ctrl-input ctrl-num" style="width: 140px;" value="0.00" oninput="calcular13roEnModal();" />
                        </div>
                    </div>
                </div>

                <!-- Resultado Final -->
                <div class="rdep-modal-result-box">
                    <div class="res-label">VALOR DÉCIMO TERCERO:</div>
                    <div class="res-val" id="m13_lblResultado">$ 0.00</div>
                </div>
            </div>
            <div class="rdep-modal-footer">
                <button type="button" class="btn-modal-secondary" onclick="cerrarModalDecimo3ro();">Cancelar</button>
                <button type="button" class="btn-modal-primary" onclick="aplicarModalDecimo3ro();">
                    <i class="fa fa-check"></i> Aplicar al Formulario
                </button>
            </div>
        </div>
    </div>

    <!-- MODAL POP-UP: ASISTENTE DE CÁLCULO DÉCIMO CUARTO SUELDO -->
    <div id="modalDecimo4to" class="rdep-modal-backdrop">
        <div class="rdep-modal-dialog">
            <div class="rdep-modal-header">
                <div class="modal-title-wrap">
                    <span class="modal-title-icon"><i class="fa fa-calculator"></i></span>
                    <span>Cálculo de Décimo Cuarta Remuneración</span>
                </div>
                <button type="button" class="btn-close-modal" onclick="cerrarModalDecimo4to();" title="Cerrar">&times;</button>
            </div>
            <div class="rdep-modal-body">
                <!-- Información del Trabajador -->
                <div class="rdep-modal-worker-info">
                    <div><span style="color: #64748b; font-size: 0.78rem; font-weight: 600;">CÉDULA:</span> <strong id="m14_lblCedula" style="color: #0284c7; font-family: monospace;">-</strong></div>
                    <div><span style="color: #64748b; font-size: 0.78rem; font-weight: 600;">TRABAJADOR:</span> <strong id="m14_lblNombre" style="color: #0f172a;">-</strong></div>
                </div>

                <!-- Tabla de Campos -->
                <div class="rdep-modal-table-box">
                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            REGIÓN ESCOLAR *
                            <small>Sierra/Amazonía (01/ago al 31/jul) o Costa/Insular (01/mar al 28-29/feb)</small>
                        </div>
                        <div class="modal-field-control">
                            <select id="m14_region" class="ctrl-input" style="width: 170px;" onchange="calcular14toEnModal();">
                                <option value="SIERRA_AMAZONICA" selected="selected">Sierra/Amazonía</option>
                                <option value="COSTA_INSULAR">Costa/Insular</option>
                            </select>
                        </div>
                    </div>

                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            SALARIO BÁSICO UNIFICADO (SBU) *
                            <small>SBU oficial vigente del año fiscal</small>
                        </div>
                        <div class="modal-field-control">
                            <input type="text" id="m14_sbu" class="ctrl-input ctrl-num" style="width: 140px;" value="482.00" oninput="calcular14toEnModal();" />
                        </div>
                    </div>

                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            DÍAS TRABAJADOS *
                            <small>360 para año completo o días efectivamente laborados (ej. 209, 194)</small>
                        </div>
                        <div class="modal-field-control">
                            <input type="number" id="m14_dias" class="ctrl-input ctrl-num" style="width: 140px;" min="1" max="360" value="360" oninput="calcular14toEnModal();" />
                        </div>
                    </div>

                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            JORNADA SEMANAL (HORAS) *
                            <small>Jornada completa: 40 horas semanales | Parcial: horas semanales</small>
                        </div>
                        <div class="modal-field-control">
                            <input type="number" id="m14_horas" class="ctrl-input ctrl-num" style="width: 140px;" min="1" max="40" value="40" oninput="calcular14toEnModal();" />
                        </div>
                    </div>

                    <div class="modal-field-row">
                        <div class="modal-field-label">
                            RETENCIÓN / ANTICIPOS ($)
                            <small>Valores retenidos o pagados de forma anticipada (opcional)</small>
                        </div>
                        <div class="modal-field-control">
                            <input type="text" id="m14_retencion" class="ctrl-input ctrl-num" style="width: 140px;" value="0.00" oninput="calcular14toEnModal();" />
                        </div>
                    </div>
                </div>

                <!-- Resultado Final -->
                <div class="rdep-modal-result-box">
                    <div class="res-label">VALOR DÉCIMO CUARTO:</div>
                    <div class="res-val" id="m14_lblResultado">$ 0.00</div>
                </div>
            </div>
            <div class="rdep-modal-footer">
                <button type="button" class="btn-modal-secondary" onclick="cerrarModalDecimo4to();">Cancelar</button>
                <button type="button" class="btn-modal-primary" onclick="aplicarModalDecimo4to();">
                    <i class="fa fa-check"></i> Aplicar al Formulario
                </button>
            </div>
        </div>
    </div>
</asp:Content>
