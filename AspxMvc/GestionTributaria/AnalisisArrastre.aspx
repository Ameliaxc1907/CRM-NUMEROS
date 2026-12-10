<%@ Page Title="An&aacute;lisis de Arrastre de IVA" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AnalisisArrastre.aspx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisArrastre" MaintainScrollPositionOnPostback="true" ResponseEncoding="utf-8" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        #arrastrePage {
            max-width: 1420px;
            margin: 0 auto;
            padding: 16px 12px 40px;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
            color: #1e293b;
        }
        .aa-card {
            background: #ffffff;
            border: 1px solid #cbdbe9;
            border-radius: 10px;
            box-shadow: 0 2px 10px rgba(15, 23, 42, 0.05);
            overflow: hidden;
            margin-bottom: 20px;
        }
        
        /* Ficha Compacta de Referencia del Trámite */
        .aa-ficha-bar {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 12px 16px;
            padding: 14px 20px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            font-size: 0.84rem;
        }
        .aa-ficha-col {
            display: flex;
            flex-direction: column;
        }
        .aa-ficha-lbl {
            font-size: 0.70rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.05em;
            color: #64748b;
            margin-bottom: 2px;
        }
        .aa-ficha-val {
            font-size: 0.88rem;
            font-weight: 600;
            color: #0f172a;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }

        /* Pestañas Estilo Libro de Trabajo Excel */
        .aa-excel-tabs {
            display: flex;
            background: #e2e8f0;
            padding: 6px 8px 0;
            border-bottom: 2px solid #0284c7;
            overflow-x: auto;
            gap: 4px;
        }
        .aa-tab-btn {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 9px 16px;
            font-size: 0.82rem;
            font-weight: 700;
            color: #475569;
            text-decoration: none;
            border: 1px solid #cbd5e1;
            border-bottom: none;
            border-radius: 6px 6px 0 0;
            background: #f1f5f9;
            cursor: pointer;
            transition: all 0.12s ease;
            white-space: nowrap;
        }
        .aa-tab-btn:hover {
            background: #ffffff;
            color: #0369a1;
        }
        .aa-tab-btn.active {
            background: #0284c7;
            color: #ffffff;
            border-color: #0284c7;
            box-shadow: 0 -2px 6px rgba(2, 132, 199, 0.2);
        }

        /* Secciones y Contenedores */
        .aa-sheet-body {
            padding: 18px 22px 28px;
            min-width: 0;
        }
        .aa-sheet-header {
            margin-bottom: 14px;
        }
        .aa-sheet-title {
            margin: 0 0 4px 0;
            font-size: 1.15rem;
            font-weight: 800;
            color: #0c4a6e;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .aa-sheet-desc {
            margin: 0;
            font-size: 0.84rem;
            color: #64748b;
        }

        /* Barras de Herramientas y Filtros */
        .aa-toolbar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 10px 14px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            margin-bottom: 14px;
        }
        .aa-toolbar-group {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }

        /* Tablas Estilo Planilla Excel */
        .aa-table-wrap {
            width: 100%;
            overflow-x: auto;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            background: #ffffff;
            margin-bottom: 14px;
            box-sizing: border-box;
        }
        .aa-mayor-mes-bloque {
            margin-bottom: 12px;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            background: #ffffff;
            width: 100%;
            max-width: 100%;
            box-sizing: border-box;
        }
        .aa-mayor-mes-bloque > summary {
            border-radius: 8px;
        }
        .aa-mayor-mes-bloque[open] > summary {
            border-radius: 8px 8px 0 0;
        }
        .aa-mayor-table-scroll {
            width: 100%;
            max-width: 100%;
            max-height: 380px;
            overflow-x: auto;
            overflow-y: auto;
            scrollbar-gutter: stable;
            -webkit-overflow-scrolling: touch;
            box-sizing: border-box;
        }
        .aa-mayor-table-scroll .aa-excel-table {
            width: max-content;
            min-width: 100%;
            margin: 0;
        }
        .aa-mayor-table-scroll .aa-excel-table thead th {
            position: sticky;
            top: 0;
            z-index: 2;
        }
        /* Checkboxes nativos limpios en toda la sección 4.1 (neutraliza RadFormDecorator Telerik) */
        th.aa-chk-th,
        td.aa-chk-cell {
            width: 36px;
            min-width: 36px;
            text-align: center !important;
            vertical-align: middle !important;
            padding: 6px 4px !important;
        }
        #divSeccionRetenciones41 .aa-chk-comp,
        #divSeccionRetenciones41 .rfdCheckbox {
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            width: auto !important;
            height: auto !important;
            min-width: 0 !important;
            min-height: 0 !important;
            margin: 0 !important;
            padding: 0 !important;
            background: none !important;
            border: none !important;
            box-shadow: none !important;
            position: static !important;
        }
        #divSeccionRetenciones41 .rfdCheckbox::before,
        #divSeccionRetenciones41 .rfdCheckbox::after,
        #divSeccionRetenciones41 .rfdCheckboxUnchecked,
        #divSeccionRetenciones41 .rfdCheckboxChecked,
        .RadForm_Silk #divSeccionRetenciones41 .rfdCheckboxUnchecked,
        .RadForm_Silk #divSeccionRetenciones41 .rfdCheckboxChecked,
        th.aa-chk-th .aa-chk-comp::before,
        th.aa-chk-th .aa-chk-comp::after,
        td.aa-chk-cell .aa-chk-comp::before,
        td.aa-chk-cell .aa-chk-comp::after,
        th.aa-chk-th label,
        td.aa-chk-cell label,
        #divSeccionRetenciones41 label.rfdInputLabel,
        #divSeccionRetenciones41 .rfdToggle {
            display: none !important;
            content: none !important;
        }
        #divSeccionRetenciones41 input[type="checkbox"] {
            position: static !important;
            opacity: 1 !important;
            visibility: visible !important;
            display: inline-block !important;
            -webkit-appearance: checkbox !important;
            -moz-appearance: checkbox !important;
            appearance: checkbox !important;
            width: 16px !important;
            height: 16px !important;
            min-width: 16px !important;
            min-height: 16px !important;
            margin: 0 !important;
            padding: 0 !important;
            vertical-align: middle !important;
            accent-color: #0284c7 !important;
            cursor: pointer !important;
            pointer-events: auto !important;
            background: transparent !important;
            border: none !important;
            box-shadow: none !important;
            outline-offset: 2px;
        }
        #divSeccionRetenciones41 input[type="checkbox"]:disabled {
            opacity: 0.45 !important;
            cursor: not-allowed !important;
        }
        /* Checkbox limpio para "Aplicar Criterio Contable de Sociedades" en Hoja 6 */
        .aa-chk-sociedades-wrap,
        .aa-chk-sociedades-wrap > span {
            display: inline-flex !important;
            align-items: center !important;
            gap: 8px !important;
            background: transparent !important;
            background-color: transparent !important;
            border: none !important;
            box-shadow: none !important;
            padding: 0 !important;
            margin: 0 !important;
        }
        .aa-chk-sociedades-wrap .rfdCheckbox,
        .aa-chk-sociedades-wrap .rfdCheckboxUnchecked,
        .aa-chk-sociedades-wrap .rfdCheckboxChecked {
            background: transparent !important;
            background-color: transparent !important;
            border: none !important;
            border-radius: 0 !important;
            box-shadow: none !important;
            padding: 0 !important;
            margin: 0 !important;
            width: auto !important;
            height: auto !important;
            position: static !important;
        }
        .aa-chk-sociedades-wrap .rfdCheckbox::before,
        .aa-chk-sociedades-wrap .rfdCheckbox::after,
        .aa-chk-sociedades-wrap .rfdCheckboxUnchecked::before,
        .aa-chk-sociedades-wrap .rfdCheckboxUnchecked::after,
        .aa-chk-sociedades-wrap .rfdCheckboxChecked::before,
        .aa-chk-sociedades-wrap .rfdCheckboxChecked::after,
        .aa-chk-sociedades-wrap label::before,
        .aa-chk-sociedades-wrap label::after,
        .aa-chk-sociedades-wrap .rfdToggle {
            display: none !important;
            content: none !important;
        }
        .aa-chk-sociedades-wrap input[type="checkbox"] {
            position: static !important;
            opacity: 1 !important;
            visibility: visible !important;
            display: inline-block !important;
            -webkit-appearance: checkbox !important;
            -moz-appearance: checkbox !important;
            appearance: checkbox !important;
            width: 16px !important;
            height: 16px !important;
            min-width: 16px !important;
            min-height: 16px !important;
            margin: 0 !important;
            padding: 0 !important;
            vertical-align: middle !important;
            accent-color: #0e6687 !important;
            cursor: pointer !important;
            background: transparent !important;
            border: none !important;
            box-shadow: none !important;
            outline-offset: 2px;
            flex-shrink: 0;
        }
        .aa-chk-sociedades-wrap label {
            display: inline-block !important;
            background: transparent !important;
            background-color: transparent !important;
            border: none !important;
            border-radius: 0 !important;
            box-shadow: none !important;
            padding: 0 !important;
            margin: 0 !important;
            color: #1e293b !important;
            font-size: 0.85rem !important;
            font-weight: 600 !important;
            text-transform: none !important;
            letter-spacing: normal !important;
            line-height: 1.35 !important;
            cursor: pointer !important;
            user-select: none;
        }
        .aa-excel-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 0.80rem;
            text-align: left;
        }
        .aa-excel-table th {
            background: #f1f5f9;
            color: #334155;
            font-weight: 700;
            padding: 8px 10px;
            border: 1px solid #cbd5e1;
            white-space: nowrap;
        }
        .aa-excel-table th.grp {
            background: #e2e8f0;
            text-align: center;
            font-size: 0.76rem;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .aa-excel-table td {
            padding: 7px 10px;
            border: 1px solid #e2e8f0;
            color: #1e293b;
            white-space: nowrap;
        }
        .aa-excel-table tr:hover td {
            background: #f8fafc;
        }
        .aa-excel-table tfoot td {
            background: #f1f5f9;
            font-weight: 800;
            border-top: 2px solid #94a3b8;
            border-bottom: 3px double #94a3b8;
        }
        .aa-excel-table .num {
            text-align: right;
            font-variant-numeric: tabular-nums;
            font-family: Consolas, "Liberation Mono", Menlo, Courier, monospace;
        }
        .aa-excel-table .center {
            text-align: center;
        }

        /* Badges de Diferencias y Estados */
        .diff-zero {
            color: #166534;
            font-weight: 600;
        }
        .diff-warn {
            color: #b45309;
            font-weight: 700;
            background: #fef3c7;
            padding: 2px 6px;
            border-radius: 4px;
        }
        .diff-danger {
            color: #b91c1c;
            font-weight: 700;
            background: #fee2e2;
            padding: 2px 6px;
            border-radius: 4px;
        }
        .aa-badge {
            display: inline-flex;
            align-items: center;
            padding: 2px 8px;
            border-radius: 9999px;
            font-size: 0.74rem;
            font-weight: 700;
            width: fit-content;
        }
        .aa-badge-state { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        .aa-badge-success { background: #dcfce7; color: #166534; border: 1px solid #bbf7d0; }
        .aa-badge-warn { background: #fef9c3; color: #854d0e; border: 1px solid #fef08a; }
        .aa-badge-danger { background: #fee2e2; color: #991b1b; border: 1px solid #fecaca; }
        .aa-badge-info { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }

        /* Botones y Formularios */
        .aa-btn {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            height: 34px;
            padding: 0 14px;
            border-radius: 6px;
            font-size: 0.82rem;
            font-weight: 700;
            cursor: pointer;
            text-decoration: none;
            border: 1px solid transparent;
            transition: all 0.12s ease;
        }
        .aa-btn-primary { background: #0284c7; color: #ffffff; border-color: #0284c7; }
        .aa-btn-primary:hover { background: #0369a1; color: #ffffff; }
        .aa-btn-secondary { background: #ffffff; border-color: #cbd5e1; color: #334155; }
        .aa-btn-secondary:hover { background: #f8fafc; color: #0f172a; }
        .aa-input {
            height: 34px;
            padding: 4px 10px;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            font-size: 0.82rem;
            color: #1e293b;
        }

        /* Alertas */
        .aa-alert {
            padding: 12px 16px;
            border-radius: 8px;
            margin-bottom: 14px;
            font-size: 0.84rem;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
        }
        .aa-alert-error { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; }
        .aa-alert-success { background: #f0fdf4; border: 1px solid #bbf7d0; color: #166534; }
        .aa-alert-info { background: #f0f9ff; border: 1px solid #bae6fd; color: #0369a1; }
        .aa-alert-warn { background: #fffbeb; border: 1px solid #fde68a; color: #92400e; }

        /* Cuadros de Liquidación Resumen */
        .aa-kpi-summary-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
            gap: 12px;
            margin-bottom: 18px;
        }
        .aa-kpi-box {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 12px 14px;
        }
        .aa-kpi-box.highlight {
            background: #f0fdf4;
            border-color: #86efac;
        }
        .aa-kpi-box-lbl {
            font-size: 0.72rem;
            font-weight: 700;
            text-transform: uppercase;
            color: #64748b;
            margin-bottom: 4px;
        }
        .aa-kpi-box-val {
            font-size: 1.15rem;
            font-weight: 800;
            color: #0f172a;
        }

        /* Guía Metodológica de Secuencia de Trabajo */
        .aa-workflow-guide {
            padding: 10px 18px 12px;
            background: #ffffff;
            border-bottom: 1px solid #e2e8f0;
        }
        .aa-guide-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 8px;
            flex-wrap: wrap;
            gap: 8px;
        }
        .aa-guide-title {
            font-size: 0.78rem;
            font-weight: 700;
            color: #0369a1;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .aa-guide-hint {
            font-size: 0.74rem;
            color: #64748b;
        }
        .aa-guide-steps {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            overflow-x: auto;
            padding-bottom: 2px;
        }
        .aa-step-item {
            display: flex;
            align-items: center;
            gap: 8px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 6px 10px;
            min-width: 155px;
            flex: 1;
        }
        .aa-step-badge {
            width: 24px;
            height: 24px;
            border-radius: 50%;
            background: #0284c7;
            color: #fff;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.75rem;
            font-weight: 800;
            flex-shrink: 0;
        }
        .aa-step-info {
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }
        .aa-step-title {
            font-size: 0.76rem;
            font-weight: 700;
            color: #1e293b;
            white-space: nowrap;
        }
        .aa-step-sub {
            font-size: 0.68rem;
            color: #64748b;
            white-space: nowrap;
        }
        .aa-step-arrow {
            color: #94a3b8;
            font-size: 0.90rem;
            flex-shrink: 0;
        }
        .step-status-badge {
            display: inline-block;
            font-size: 0.66rem;
            font-weight: 700;
            padding: 1px 6px;
            border-radius: 4px;
            margin-top: 2px;
            width: fit-content;
        }
        .step-status-badge.ok {
            background: #dcfce7;
            color: #166534;
        }
        .step-status-badge.warn {
            background: #fef3c7;
            color: #92400e;
        }
        .step-status-badge.pending {
            background: #f1f5f9;
            color: #64748b;
        }

        /* ========================================================================= */
        /* ESTILOS NATIVOS MATRIZ DE INGRESO (HOJA 1 - RÉPLICA FIEL EXCEL)           */
        /* ========================================================================= */
        .aa-matriz-table {
            border-collapse: collapse;
            width: 100%;
            background: #ffffff;
            font-size: 0.80rem;
        }
        .aa-matriz-table th, .aa-matriz-table td {
            border: 1px solid #cbd5e1;
            padding: 5px 8px;
            vertical-align: middle;
        }
        /* Columna de concepto fija a la izquierda (sticky) */
        .aa-col-sticky {
            position: sticky;
            left: 0;
            background: #ffffff;
            z-index: 10;
            min-width: 380px;
            max-width: 420px;
            box-shadow: 2px 0 5px rgba(0,0,0,0.06);
            white-space: normal;
            word-break: break-word;
        }
        .aa-matriz-table thead th.aa-col-sticky {
            z-index: 20;
            background: #0e6687;
            color: #ffffff;
        }
        /* Fila de totales tipo Excel (Ámbar / Dorado) */
        .aa-row-total {
            background: #fef3c7 !important;
            font-weight: 700 !important;
        }
        .aa-row-total td {
            background: #fef3c7 !important;
            border-top: 2px solid #f59e0b !important;
            border-bottom: 2px solid #f59e0b !important;
            font-weight: 700 !important;
        }
        .aa-row-total td.aa-col-sticky {
            background: #fef3c7 !important;
        }
        /* Fila de saldo de retenciones 617 (Verde esmeralda destacado) */
        .aa-row-ret617 {
            background: #dcfce7 !important;
            font-weight: 800 !important;
        }
        .aa-row-ret617 td {
            background: #dcfce7 !important;
            color: #14532d !important;
            border-top: 2px solid #16a34a !important;
            border-bottom: 2px solid #16a34a !important;
            font-weight: 800 !important;
        }
        .aa-row-ret617 td.aa-col-sticky {
            background: #dcfce7 !important;
        }
        /* Celdas editables */
        .aa-cell-input {
            width: 100%;
            border: 1px solid transparent;
            background: transparent;
            text-align: right;
            font-family: Consolas, monospace;
            font-size: 0.80rem;
            font-weight: 600;
            color: #0f172a;
            padding: 3px 5px;
            border-radius: 4px;
            transition: all 0.15s ease;
        }
        .aa-cell-input:hover {
            border-color: #94a3b8;
            background: #ffffff;
        }
        .aa-cell-input:focus {
            border-color: #0284c7;
            background: #ffffff;
            outline: none;
            box-shadow: 0 0 0 2px rgba(2, 132, 199, 0.2);
        }
        .aa-cell-modificada {
            background: #fef08a !important;
            border: 1px dashed #ca8a04 !important;
            font-weight: 700 !important;
        }
        /* Celdas calculadas (readonly) */
        .aa-cell-calc {
            font-family: Consolas, monospace;
            font-size: 0.80rem;
            text-align: right;
        }
        /* Columna DIF */
        .aa-dif-cell {
            font-family: Consolas, monospace;
            font-size: 0.78rem;
            text-align: right;
            background: #f8fafc;
        }
        .aa-dif-cell.aa-dif-alert {
            background: #fef2f2 !important;
            color: #dc2626 !important;
            font-weight: 700;
        }
        .aa-dif-cell.aa-dif-ok {
            background: #f0fdf4 !important;
            color: #15803d !important;
        }

        /* ========================================================================= */
        /* ESTILOS HOJA 3: ANÁLISIS AUT. (RÉPLICA FIEL EXCEL & SCROLL HORIZONTAL)    */
        /* ========================================================================= */
        .aa-matriz-scroll-hoja3 {
            overflow-x: auto !important;
            overflow-y: hidden !important;
            max-width: 100% !important;
            width: 100% !important;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            box-shadow: 0 2px 8px rgba(0,0,0,0.06);
            background: #ffffff;
            margin-bottom: 24px;
            -webkit-overflow-scrolling: touch;
            scrollbar-width: thin;
            scrollbar-color: #0284c7 #f1f5f9;
        }
        .aa-matriz-scroll-hoja3::-webkit-scrollbar {
            height: 10px;
        }
        .aa-matriz-scroll-hoja3::-webkit-scrollbar-track {
            background: #f1f5f9;
            border-radius: 4px;
        }
        .aa-matriz-scroll-hoja3::-webkit-scrollbar-thumb {
            background: #0284c7;
            border-radius: 4px;
        }
        .aa-matriz-scroll-hoja3::-webkit-scrollbar-thumb:hover {
            background: #0369a1;
        }
        .aa-matriz-scroll-hoja3 .aa-matriz-table {
            width: max-content !important;
            min-width: 100% !important;
            border-collapse: separate !important;
            border-spacing: 0 !important;
        }
        .aa-matriz-scroll-hoja3 .aa-aut-header-mes {
            min-width: 360px !important;
            white-space: nowrap !important;
        }
        .aa-matriz-scroll-hoja3 .aa-aut-subcol {
            min-width: 90px !important;
            white-space: nowrap !important;
        }
        .aa-matriz-scroll-hoja3 .aa-col-sticky {
            position: sticky !important;
            left: 0 !important;
            z-index: 10 !important;
            min-width: 380px !important;
            max-width: 420px !important;
            box-shadow: 2px 0 5px rgba(0,0,0,0.06) !important;
            background: #ffffff;
        }
        .aa-matriz-scroll-hoja3 thead th.aa-col-sticky {
            z-index: 20 !important;
            background: #0e6687 !important;
            color: #ffffff !important;
        }
        .aa-aut-header-mes {
            background: #0070c0 !important;
            color: #ffffff !important;
            text-align: center;
            font-size: 0.82rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.5px;
            border: 1px solid #005a9c !important;
        }
        .aa-aut-subcol {
            background: #f8fafc;
            color: #334155;
            font-size: 0.72rem;
            font-weight: 700;
            text-align: center;
            border: 1px solid #cbd5e1;
        }
        .aa-aut-cadena-col {
            background: #e0f2fe !important;
            color: #0369a1 !important;
            font-weight: 800 !important;
        }
        .aa-row-ret-devolver td {
            background-color: #0070c0 !important;
            color: #ffffff !important;
            font-weight: 800 !important;
            border-top: 2px solid #004c82 !important;
            border-bottom: 2px solid #004c82 !important;
        }
        .aa-row-ret-devolver td.aa-col-sticky {
            background-color: #005a9c !important;
            color: #ffffff !important;
        }
        /* Contraste de encabezados de sección en Formulario 104 */
        html body #aaPage table tr.aa-grp-row td,
        html body #aaPage table tr.aa-grp-row td i,
        html body tr.aa-grp-row td,
        html body tr.aa-grp-row td i {
            color: #ffffff !important;
            -webkit-text-fill-color: #ffffff !important;
        }
        /* Mejora visual: Registro de Comprobante de Retención Físico (Preimpreso) */
        .aa-manual-ret-box {
            margin-top: 10px;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 10px 14px;
            background: #f8fafc;
        }
        .aa-manual-ret-summary {
            font-size: 0.84rem;
            font-weight: 700;
            color: #0369a1;
            cursor: pointer;
            display: flex;
            align-items: center;
            gap: 6px;
            user-select: none;
        }
        .aa-manual-ret-grid {
            display: flex;
            flex-direction: column;
            gap: 10px;
            margin-top: 10px;
            padding-top: 10px;
            border-top: 1px solid #e2e8f0;
        }
        .aa-manual-ret-row-1 {
            display: grid;
            grid-template-columns: 1fr 1.6fr 1.15fr 1.35fr;
            gap: 10px;
            align-items: end;
        }
        .aa-manual-ret-row-2 {
            display: grid;
            grid-template-columns: 1fr 1fr 1.15fr 1fr 150px;
            gap: 10px;
            align-items: end;
        }
        .aa-manual-ret-field {
            display: flex;
            flex-direction: column;
            min-width: 0;
        }
        .aa-manual-ret-field label {
            font-size: 0.72rem;
            font-weight: 700;
            color: #334155;
            margin: 0 0 4px 0;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }
        .aa-manual-ret-field .aa-input {
            width: 100%;
            height: 34px;
            box-sizing: border-box;
            font-size: 0.80rem;
        }
        .aa-manual-ret-actions .aa-btn-primary {
            width: 100%;
            height: 34px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            font-size: 0.80rem;
            font-weight: 600;
            white-space: nowrap;
        }
        @media (max-width: 960px) {
            .aa-manual-ret-row-1,
            .aa-manual-ret-row-2 {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }
            .aa-manual-ret-actions {
                grid-column: 1 / -1;
            }
        }
        @media (max-width: 560px) {
            .aa-manual-ret-row-1,
            .aa-manual-ret-row-2 {
                grid-template-columns: 1fr;
            }
        }
        /* Unificación visual de botones (estilo celeste CRM) — Gestión mensual unificada */
        html body #divToolbarGlobal41 .aa-btn,
        html body #divToolbarGlobal41 input.aa-btn,
        html body #divToolbarGlobal41 button.aa-btn,
        html body .aa-mes-actions-row .aa-btn,
        html body .aa-mes-actions-row button.aa-btn {
            background: #e0f2fe !important;
            background-image: none !important;
            border: 1px solid #7dd3fc !important;
            color: #0369a1 !important;
            border-radius: 6px !important;
            height: 34px !important;
            padding: 0 14px !important;
            font-size: 12px !important;
            font-weight: 600 !important;
            line-height: 1 !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            box-shadow: 0 1px 2px rgba(3, 105, 161, 0.10) !important;
            cursor: pointer !important;
            transition: background-color .15s ease, border-color .15s ease !important;
        }
        html body #divToolbarGlobal41 .aa-btn:hover,
        html body #divToolbarGlobal41 input.aa-btn:hover,
        html body #divToolbarGlobal41 button.aa-btn:hover,
        html body .aa-mes-actions-row .aa-btn:hover,
        html body .aa-mes-actions-row button.aa-btn:hover {
            background: #bae6fd !important;
            border-color: #38bdf8 !important;
            color: #0c4a6e !important;
        }
        html body #divToolbarGlobal41 .aa-btn:focus-visible,
        html body .aa-mes-actions-row .aa-btn:focus-visible {
            outline: 2px solid rgba(2, 132, 199, 0.35) !important;
            outline-offset: 2px !important;
        }
        html body #divToolbarGlobal41 .aa-btn:disabled,
        html body .aa-mes-actions-row .aa-btn:disabled {
            opacity: 0.55 !important;
            cursor: not-allowed !important;
        }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div id="arrastrePage">
        
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="aa-alert aa-alert-error">
            <div><i class="fa fa-exclamation-triangle" style="margin-right:6px;"></i><asp:Label ID="lblError" runat="server" /></div>
            <div><asp:HyperLink ID="lnkVolverError" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" Text="&larr; Volver a Bandeja" /></div>
        </asp:Panel>

        <asp:Panel ID="pnlExito" runat="server" Visible="false" CssClass="aa-alert aa-alert-success">
            <div><i class="fa fa-check-circle" style="margin-right:8px; font-size:1.15rem; vertical-align:middle;"></i><asp:Label ID="lblExito" runat="server" /></div>
            <div>
                <asp:HyperLink ID="lnkIrAnalisis" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" Text="Ir a Bandeja de Análisis &rarr;" CssClass="aa-btn aa-btn-primary" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlContenido" runat="server" CssClass="aa-card">
            
            <!-- FICHA COMPACTA DEL TRÁMITE (Referencia Secundaria Permanente) -->
            <div class="aa-ficha-bar">
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Contribuyente</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblClienteNombre" runat="server" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">RUC / Cédula &middot; Tipo</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblClienteIdentificacion" runat="server" /> &middot; <asp:Label ID="lblClienteTipo" runat="server" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Venta &middot; Orden &middot; Proceso</span>
                    <span class="aa-ficha-val">Venta #<asp:Label ID="lblVentaId" runat="server" /> &middot; Orden #<asp:Label ID="lblOrdenId" runat="server" /> &middot; Proc: <asp:Label ID="lblProceso" runat="server" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Período registrado en la venta</span>
                    <span class="aa-ficha-val" style="color:#0284c7; font-weight:700;">
                        <asp:Label ID="lblPeriodoDesde" runat="server" /> &mdash; <asp:Label ID="lblPeriodoHasta" runat="server" />
                    </span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Obligación Contabilidad</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblObligacionContable" runat="server" CssClass="aa-badge aa-badge-info" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Estado &middot; Servicio</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblOrdenEstado" runat="server" CssClass="aa-badge aa-badge-state" /> &middot; <asp:Label ID="lblServicio" runat="server" /></span>
                </div>
            </div>

            <!-- CONTROLES COMERCIALES COMPATIBILIDAD OCULTOS -->
            <div style="display:none;">
                <asp:Label ID="lblCotizacion" runat="server" />
                <asp:Label ID="lblFechaVenta" runat="server" />
                <asp:Label ID="lblValorReclamo" runat="server" />
                <asp:Label ID="lblPrecio" runat="server" />
                <asp:Label ID="lblTasa" runat="server" />
                <asp:Label ID="lblIva" runat="server" />
                <asp:Label ID="lblTotal" runat="server" />
                <asp:Label ID="lblAnticipo" runat="server" />
                <asp:Label ID="lblCondicionPago" runat="server" />
                <asp:Label ID="lblOrdenFecha" runat="server" />
                <asp:Label ID="lblEtapaSriEstado" runat="server" />
                <asp:Label ID="lblEtapaMayoresEstado" runat="server" />
                <asp:Label ID="lblEtapaConcilEstado" runat="server" />
                <asp:Label ID="lblEtapaResumenEstado" runat="server" />
            </div>

            <!-- GUÍA VISUAL DE SECUENCIA Y ESTADO DEL EXPEDIENTE (NO BLOQUEANTE) -->
            <div class="aa-workflow-guide">
                <div class="aa-guide-header">
                    <span class="aa-guide-title"><i class="fa fa-compass"></i> Secuencia Metodológica del Análisis &middot; Modelo Cadena de IVA</span>
                    <span class="aa-guide-hint">Navegue libremente por los 9 pasos &middot; El cálculo se actualiza conforme se incorporan insumos</span>
                </div>
                <div class="aa-guide-steps">
                    <div class="aa-step-item">
                        <div class="aa-step-badge">1</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">1. INGRESO</span>
                            <span class="aa-step-sub">Declaraciones 104</span>
                            <asp:Label ID="lblStatusPasoIngreso" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">2</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">4. LEVANTAMIENTO</span>
                            <span class="aa-step-sub">Comprobantes y Mayores</span>
                            <asp:Label ID="lblStatusPasoLevantamiento" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">3</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">2 &middot; 3. COTEJO</span>
                            <span class="aa-step-sub">Diferencias y Auditoría</span>
                            <asp:Label ID="lblStatusPasoCotejo" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">4</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">6 &middot; 7. CADENA</span>
                            <span class="aa-step-sub">Arrastre y Saldo Real</span>
                            <asp:Label ID="lblStatusPasoCadena" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">5</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">8 &middot; 5. LIQUIDACIÓN</span>
                            <span class="aa-step-sub">Sustitutiva y Resumen</span>
                            <asp:Label ID="lblStatusPasoResumen" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">6</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">9. ENTREGABLES Y CIERRE</span>
                            <span class="aa-step-sub">Documentos y cierre</span>
                        </div>
                    </div>
                </div>
            </div>

            <!-- BARRA DE PESTAÑAS: LAS 8 HOJAS DEL EXCEL CADENA DE IVA -->
            <div class="aa-excel-tabs">
                <asp:LinkButton ID="lnkTabIngreso" runat="server" CssClass="aa-tab-btn active" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="INGRESO">
                    <i class="fa fa-table"></i> 1. INGRESO
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabDiferencias" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="DIFERENCIAS">
                    <i class="fa fa-exchange"></i> 2. DIFERENCIAS
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabAnalisisAut" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="ANALISIS_AUT">
                    <i class="fa fa-cogs"></i> 3. ANÁLISIS AUT.
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabLevantamiento" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="LEVANTAMIENTO">
                    <i class="fa fa-folder-open"></i> 4. LEVANTAMIENTO
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabResumen" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="RESUMEN">
                    <i class="fa fa-bar-chart"></i> 5. RESUMEN
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabTablas" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="TABLAS">
                    <i class="fa fa-th-list"></i> 6. TABLAS
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabCalculoReal" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="CALCULO_REAL">
                    <i class="fa fa-calculator"></i> 7. CÁLCULO REAL
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabDecRecalculada" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="DEC_RECALCULADA">
                    <i class="fa fa-refresh"></i> 8. DEC. RECALCULADA
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabEntregables" runat="server" CssClass="aa-tab-btn" CausesValidation="false" OnClick="CambiarPestana_Click" OnClientClick="if (typeof verificarCambiosPendientesMatriz === 'function') { if (!verificarCambiosPendientesMatriz()) return false; }" CommandArgument="ENTREGABLES">
                    <i class="fa fa-briefcase"></i> 9. ENTREGABLES Y CIERRE
                </asp:LinkButton>
            </div>

            <!-- CONTROLES LEGADOS INVISIBLES DE COMPATIBILIDAD -->
            <asp:Panel ID="pnlTabTramite" runat="server" Visible="false" />
            <asp:Panel ID="pnlTabDocumentos" runat="server" Visible="false" />
            <asp:Panel ID="pnlTabMayores" runat="server" Visible="false" />
            <asp:Panel ID="pnlTabCadena" runat="server" Visible="false" />
            <asp:LinkButton ID="lnkTabTramite" runat="server" Visible="false" />
            <asp:LinkButton ID="lnkTabDocumentos" runat="server" Visible="false" />
            <asp:LinkButton ID="lnkTabCadena" runat="server" Visible="false" />

            <!-- ========================================================================================= -->
            <!-- HOJA 1: INGRESO (Matriz Mensual de Declaraciones Formulario 104)                           -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabIngreso" runat="server" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-table"></i> Hoja 1: INGRESO &middot; Matriz Mensual Formulario 104 Declarado</h2>
                    <p class="aa-sheet-desc">Reflejo exacto de las casillas declaradas por el contribuyente ante el SRI mes a mes. Base oficial declarativa del trámite.</p>
                </div>

                <div class="aa-toolbar">
                    <div class="aa-toolbar-group">
                        <label style="font-weight:700; font-size:0.80rem; color:#475569;">Cargar Declaraci&oacute;n(es) 104 (PDF Oficial SRI, XML o Excel - Selecci&oacute;n M&uacute;ltiple permitida):</label>
                        <asp:FileUpload ID="fuFormulario104" runat="server" AllowMultiple="true" CssClass="aa-input" style="padding-top:4px;" />
                        <asp:Button ID="btnCargarForm104" runat="server" Text="Analizar y Validar Declaración 104" CssClass="aa-btn aa-btn-primary" OnClick="btnCargarForm104_Click" OnClientClick="return validarTamanoLoteArchivos();" ToolTip="Analiza la declaración (PDF oficial SRI, XML o Excel), valida el contribuyente y muestra la vista previa para su posterior incorporación a la matriz." />
                    </div>
                    <div>
                        <asp:Label ID="lblMensajeForm104" runat="server" style="font-size:0.82rem; font-weight:600;" />
                    </div>
                </div>
                <div style="font-size:0.75rem; color:#64748b; margin:-8px 0 14px 4px;">
                    <i class="fa fa-info-circle" style="color:#0284c7;"></i> Suba el archivo PDF oficial descargado del SRI (Formulario 104), XML oficial o libro Excel (plantilla <em>Cadena de IVA Contabilidad</em>). El sistema validará los datos y habilitará la confirmación para incorporar a la matriz.
                </div>

                <!-- PANEL VISTA PREVIA Y VALIDACIÓN DE DECLARACIÓN FORMULARIO 104 (COMPACTO, SUPERIOR A LA MATRIZ) -->
                <asp:Panel ID="pnlVistaPreviaDeclaracion" runat="server" Visible="false" style="background:#ffffff; border:1px solid #bfdbfe; border-radius:8px; padding:12px 18px; margin-bottom:14px; box-shadow:0 2px 4px rgba(0,0,0,0.04);">
                    <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; border-bottom:1px solid #e2e8f0; padding-bottom:8px; margin-bottom:10px;">
                        <div style="display:flex; align-items:center; gap:8px;">
                            <i class="fa fa-file-pdf-o" style="color:#ef4444; font-size:1.2rem;"></i>
                            <h3 style="font-size:0.95rem; font-weight:700; color:#0369a1; margin:0;">
                                <asp:Label ID="lblPrevTitulo" runat="server" Text="Declaración Formulario 104 Analizada" />
                            </h3>
                            <asp:Label ID="lblPrevBadgeEstado" runat="server" CssClass="aa-badge aa-badge-info" />
                        </div>
                        <div style="display:flex; gap:8px;">
                            <asp:Button ID="btnCancelarVistaPrevia" runat="server" Text="Descartar / Cancelar" CssClass="aa-btn aa-btn-secondary" OnClick="btnCancelarVistaPrevia_Click" />
                            <asp:Button ID="btnConfirmarIncorporar" runat="server" Text="Confirmar e Incorporar a la Matriz" CssClass="aa-btn aa-btn-primary" OnClick="btnConfirmarIncorporar_Click" OnClientClick="if (!confirmarIncorporacion(this)) return false;" />
                        </div>
                    </div>

                    <!-- Cuadro de Alertas de Validación (Bloqueo por RUC o Período) -->
                    <asp:Panel ID="pnlAlertaValidacion" runat="server" Visible="false" style="margin-bottom:10px; padding:8px 12px; border-radius:6px;">
                        <asp:Label ID="lblMensajeValidacionPrev" runat="server" style="font-size:0.82rem; font-weight:600;" />
                    </asp:Panel>

                    <!-- Ficha Resumen de Identificación Compacta -->
                    <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(180px, 1fr)); gap:8px; background:#f8fafc; padding:10px 14px; border-radius:6px; margin-bottom:8px; border:1px solid #e2e8f0;">
                        <div>
                            <span style="font-size:0.68rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">RUC / Identificación</span>
                            <asp:Label ID="lblPrevRuc" runat="server" style="font-size:0.82rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.68rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Razón Social Contribuyente</span>
                            <asp:Label ID="lblPrevRazon" runat="server" style="font-size:0.82rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.68rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Período Fiscal Extraído</span>
                            <asp:Label ID="lblPrevPeriodo" runat="server" style="font-size:0.82rem; font-weight:700; color:#0369a1;" />
                        </div>
                        <div>
                            <span style="font-size:0.68rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Tipo / Estado Declaración</span>
                            <asp:Label ID="lblPrevTipoEstado" runat="server" style="font-size:0.82rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.68rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">N° Serial / Formulario</span>
                            <asp:Label ID="lblPrevSerial" runat="server" style="font-size:0.82rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.68rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Fecha Recaudación / Páginas</span>
                            <asp:Label ID="lblPrevFechaPaginas" runat="server" style="font-size:0.82rem; font-weight:700; color:#1e293b;" />
                        </div>
                    </div>

                    <div style="font-size:0.75rem; color:#475569; margin-top:4px;">
                        <asp:Label ID="lblComprobacionFormula" runat="server" />
                    </div>

                    <!-- Panel de Auditoría Detallada Individual de Archivos del Lote -->
                    <div style="margin-top:10px;">
                        <asp:Literal ID="litAuditoriaArchivos" runat="server" />
                    </div>

                    <!-- Controles preservados para binding seguro de code-behind -->
                    <div style="display:none;">
                        <asp:Label ID="lblCas411" runat="server" />
                        <asp:Label ID="lblCas419" runat="server" />
                        <asp:Label ID="lblCas482" runat="server" />
                        <asp:Label ID="lblCas499" runat="server" />
                        <asp:Label ID="lblCas510" runat="server" />
                        <asp:Label ID="lblCas519" runat="server" />
                        <asp:Label ID="lblCas563" runat="server" />
                        <asp:Label ID="lblCas564" runat="server" />
                        <asp:Label ID="lblCas601" runat="server" />
                        <asp:Label ID="lblCas602" runat="server" />
                        <asp:Label ID="lblCas605" runat="server" />
                        <asp:Label ID="lblCas606" runat="server" />
                        <asp:Label ID="lblCas609" runat="server" />
                        <asp:Label ID="lblCas613" runat="server" />
                        <asp:Label ID="lblCas615" runat="server" />
                        <asp:Label ID="lblCas617" runat="server" />
                        <asp:Label ID="lblCas620" runat="server" />
                        <asp:HiddenField ID="hfDeclaracionPendienteJson" runat="server" />
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlSinDeclaraciones104" runat="server" Visible="false">
                    <div style="padding:40px 24px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:10px;">
                        <i class="fa fa-folder-open-o" style="font-size:2.8rem; color:#94a3b8; display:block; margin-bottom:12px;"></i>
                        <h4 style="font-size:1.1rem; font-weight:700; color:#334155; margin:0 0 6px 0;">No se registran declaraciones de Formulario 104 para este trámite</h4>
                        <p style="font-size:0.875rem; color:#64748b; max-width:680px; margin:0 auto 16px auto; line-height:1.5;">
                            <asp:Label ID="lblPeriodoRangoGuia" runat="server" />
                            Para poblar la matriz tributaria e iniciar el análisis de arrastre:
                        </p>
                        <div style="display:inline-block; text-align:left; font-size:0.85rem; color:#475569; background:#ffffff; padding:16px 24px; border-radius:8px; border:1px solid #e2e8f0; box-shadow:0 1px 3px rgba(0,0,0,0.05);">
                            <div style="margin-bottom:8px;"><i class="fa fa-check-circle" style="color:#0284c7; margin-right:6px;"></i><strong>Paso 1:</strong> Seleccione arriba el archivo (PDF oficial del SRI, XML o Excel <em>Cadena de IVA Contabilidad</em>).</div>
                            <div style="margin-bottom:8px;"><i class="fa fa-check-circle" style="color:#0284c7; margin-right:6px;"></i><strong>Paso 2:</strong> Haga clic en <strong>Analizar y Validar Declaración 104</strong> y confirme en la vista previa para persistir en la matriz mensual.</div>
                            <div><i class="fa fa-check-circle" style="color:#0284c7; margin-right:6px;"></i><strong>Paso 3:</strong> La matriz se poblará automáticamente y habilitará el cotejo en <em>Diferencias</em>, <em>Análisis Aut.</em> y demás hojas.</div>
                        </div>
                    </div>
                </asp:Panel>

                <div id="tblIngresoDeclaraciones" runat="server" class="aa-table-wrap" style="overflow-x:visible; margin-top:12px;">
                    <!-- ALERTA / RETROALIMENTACIÓN DE ACCIONES DE MATRIZ DE INGRESO -->
                    <asp:Panel ID="pnlMensajeMatrizIngreso" runat="server" Visible="false" style="margin-bottom:12px; padding:10px 16px; border-radius:8px; font-size:0.83rem; font-weight:600; display:flex; align-items:center; gap:8px;">
                        <asp:Literal ID="litIconoMensajeMatriz" runat="server" />
                        <asp:Label ID="lblMensajeMatrizIngreso" runat="server" />
                    </asp:Panel>

                    <!-- BARRA DE HERRAMIENTAS Y PERSISTENCIA DE MATRIZ DE INGRESO -->
                    <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; background:#f8fafc; border:1px solid #cbd5e1; border-radius:8px; padding:10px 14px; margin-bottom:12px;">
                        <div style="display:flex; align-items:center; gap:8px;">
                            <span style="font-weight:700; color:#0e6687; font-size:0.85rem;"><i class="fa fa-pencil-square-o"></i> Edición Manual y Cotejo</span>
                            <span style="font-size:0.75rem; color:#64748b;">(Haga clic en las casillas editables para ajustar valores; los totales y la columna DIF se recalculan automáticamente)</span>
                        </div>
                        <div style="display:flex; gap:8px; align-items:center; flex-wrap:wrap;">
                            <asp:HiddenField ID="hfCambiosManualesIngreso" runat="server" />
                            <asp:Button ID="btnRestaurarDeclaracionSri" runat="server" Text="Restaurar Valores SRI" CssClass="aa-btn aa-btn-secondary" OnClick="btnRestaurarDeclaracionSri_Click" OnClientClick="return confirmarRestauracionSri();" ToolTip="Restaura todas las casillas de la matriz a sus valores originales importados del SRI sin eliminar la declaración." style="font-size:0.75rem; padding:6px 12px;" />
                            <asp:Button ID="btnRetirarDeclaracion" runat="server" Text="Retirar Declaración" CssClass="aa-btn aa-btn-secondary" OnClick="btnRetirarDeclaracion_Click" ToolTip="Permite retirar y desasociar una declaración de la matriz mensual volviendo al estado 'Sin declaración'." style="font-size:0.75rem; padding:6px 12px; color:#b91c1c; border-color:#fca5a5;" />
                            <asp:Button ID="btnGuardarModificacionesMatriz" runat="server" Text="Guardar Modificaciones de Matriz" CssClass="aa-btn aa-btn-success" OnClick="btnGuardarModificacionesMatriz_Click" OnClientClick="return prepararGuardadoMatriz(this);" ToolTip="Persiste exclusivamente las casillas modificadas manualmente y actualiza la cadena de arrastre para todas las hojas del análisis." style="font-size:0.78rem; font-weight:700; padding:6px 14px; background:#16a34a; border-color:#15803d; color:#ffffff;" />
                            <asp:Button ID="btnDescargarMatrizIngresoExcel" runat="server" Text="Descargar matriz de declaraciones 104 (.xlsx)" CssClass="aa-btn aa-btn-primary" OnClick="btnDescargarMatrizIngresoExcel_Click" ToolTip="Exporta a Excel (.xlsx) la matriz de declaraciones Formulario 104 vigentes con filtros y totales." style="font-size:0.78rem; font-weight:700; padding:6px 14px;" />
                        </div>
                    </div>

                    <!-- MODAL DE CONFIRMACIÓN PARA RETIRAR DECLARACIÓN -->
                    <asp:Panel ID="pnlModalRetirarDeclaracion" runat="server" Visible="false" style="position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(15,23,42,0.6); z-index:99999; display:flex; align-items:center; justify-content:center; backdrop-filter:blur(2px);">
                        <div style="background:#ffffff; border-radius:10px; max-width:520px; width:92%; padding:24px; box-shadow:0 20px 25px -5px rgba(0,0,0,0.25); border:1px solid #cbd5e1;">
                            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:14px; border-bottom:1px solid #f1f5f9; padding-bottom:10px;">
                                <h4 style="margin:0; font-size:1.05rem; font-weight:800; color:#b91c1c;"><i class="fa fa-exclamation-triangle" style="margin-right:8px;"></i>Retirar Declaración de la Matriz</h4>
                                <asp:LinkButton ID="lnkCerrarModalRetirar" runat="server" OnClick="btnCancelarRetiro_Click" style="font-size:1.3rem; color:#94a3b8; text-decoration:none; line-height:1;">&times;</asp:LinkButton>
                            </div>
                            <p style="font-size:0.85rem; color:#475569; line-height:1.5; margin-bottom:16px;">
                                Esta acción desasociará el período seleccionado de la matriz mensual del trámite y devolverá ese mes al estado <em>«Sin declaración»</em>. Se recalcularán las dependencias tributarias sin ese período.
                            </p>
                            <div style="margin-bottom:18px;">
                                <label style="display:block; font-size:0.80rem; font-weight:700; color:#334155; margin-bottom:6px;">Seleccione el Período a Desasociar:</label>
                                <asp:DropDownList ID="ddlPeriodoRetirar" runat="server" CssClass="form-control" style="width:100%; font-size:0.85rem; padding:8px 10px; border-radius:6px; border:1px solid #cbd5e1;" />
                            </div>
                            <div style="display:flex; justify-content:flex-end; gap:10px;">
                                <asp:Button ID="btnCancelarRetiro" runat="server" Text="Cancelar" CssClass="aa-btn aa-btn-secondary" OnClick="btnCancelarRetiro_Click" style="font-size:0.8rem; padding:7px 16px;" />
                                <asp:Button ID="btnConfirmarRetiro" runat="server" Text="Confirmar y Retirar" CssClass="aa-btn aa-btn-danger" OnClick="btnConfirmarRetiro_Click" style="font-size:0.8rem; font-weight:700; padding:7px 16px; background:#dc2626; border-color:#b91c1c; color:#ffffff;" />
                            </div>
                        </div>
                    </asp:Panel>

                    <div class="aa-matriz-scroll" style="overflow-x:auto; max-width:100%; border:1px solid #cbd5e1; border-radius:8px; box-shadow:0 2px 4px rgba(0,0,0,0.04);">
                        <asp:Literal ID="litMatrizIngresoHorizontal" runat="server" />
                    </div>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 2: DIFERENCIAS (Comparativo Declarado vs. Recalculado Auditado)                        -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabDiferencias" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header" style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:12px;">
                    <div>
                        <h2 class="aa-sheet-title"><i class="fa fa-exchange"></i> Hoja 2: DIFERENCIAS &middot; Resumen de Diferencias</h2>
                        <p class="aa-sheet-desc">Cotejo fiel del Formulario 104 vs. Declaración Verificada Recalculada según la estructura oficial de la hoja <em>Diferencias</em> del Excel.</p>
                    </div>
                    <div style="display:flex; align-items:center; gap:12px; background:#f8fafc; border:1px solid #cbd5e1; border-radius:6px; padding:6px 14px;">
                        <span style="font-size:0.75rem; font-weight:700; color:#475569; text-transform:uppercase;">Visualización:</span>
                        <label style="font-size:0.80rem; font-weight:600; color:#0e6687; cursor:pointer; margin:0; display:flex; align-items:center; gap:4px;">
                            <input type="radio" name="rdModoDiferencias" value="comp" checked="checked" onchange="cambiarModoVisualizacionDiferencias('comp');" /> Cotejo Completo (Dec &middot; Rec &middot; Dif)
                        </label>
                        <label style="font-size:0.80rem; font-weight:600; color:#475569; cursor:pointer; margin:0; display:flex; align-items:center; gap:4px;">
                            <input type="radio" name="rdModoDiferencias" value="resumen" onchange="cambiarModoVisualizacionDiferencias('resumen');" /> Fiel Excel (Solo DIF)
                        </label>
                    </div>
                </div>

                <asp:Panel ID="pnlSinDiferencias" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-exchange" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 2 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            Para cotejar las diferencias entre las casillas declaradas ante el SRI y los valores recalculados, incorpore primero las declaraciones de Formulario 104 en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblDiferencias" runat="server" class="aa-table-wrap" style="overflow-x:visible; margin-top:12px;">
                    <div class="aa-matriz-scroll" style="overflow-x:auto; max-width:100%; border:1px solid #cbd5e1; border-radius:8px; box-shadow:0 2px 4px rgba(0,0,0,0.04);">
                        <asp:Literal ID="litMatrizDiferenciasHorizontal" runat="server" />
                    </div>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 3: ANÁLISIS AUT. (Criterios Prudenciales y Conciliación Tripartita)                  -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabAnalisisAut" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-cogs"></i> Hoja 3: ANÁLISIS AUT. &middot; Criterios Prudenciales y Conciliación</h2>
                    <p class="aa-sheet-desc">Comparativa tripartita (Declarado vs Mayor vs Físico). Reglas prudenciales: Débito = MAX, Compras = MIN, Retenciones = MIN.</p>
                </div>

                <asp:Panel ID="pnlSinAnalisisAut" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-cogs" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 3 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            Para ejecutar el análisis automático de reglas prudenciales y conciliación tripartita, incorpore primero las declaraciones en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblAnalisisAut" runat="server">
                    <!-- Ayuda Contextual Hoja 3 -->
                    <asp:Literal ID="litAyudaContextualAnalisisAut" runat="server" />

                    <!-- Matriz Horizontal Hoja 3 (Réplica Fiel Excel Analisis aut con Scroll Horizontal Exclusivo) -->
                    <div class="aa-matriz-scroll-hoja3">
                        <asp:Literal ID="litMatrizAnalisisAutHorizontal" runat="server" />
                    </div>

                    <!-- Bloque de Consideraciones (Filas 20 a 24 del Excel) -->
                    <div style="background:#f8fafc; border:1px solid #cbd5e1; border-radius:8px; padding:16px 20px; margin-bottom:24px; max-width:850px;">
                        <h4 style="font-size:0.95rem; font-weight:700; color:#0f172a; margin:0 0 12px 0; display:flex; align-items:center; gap:8px;">
                            <i class="fa fa-sliders" style="color:#0284c7;"></i> Consideraciones:
                        </h4>

                        <!-- Soporte de Antecedente Contable para Saldo Inicial -->
                        <asp:Literal ID="litAntecedenteSaldoInicialSoporte" runat="server" />

                        <div style="display:flex; flex-wrap:wrap; gap:20px; align-items:flex-end;">
                            <div style="min-width:260px;">
                                <label style="display:block; font-size:0.80rem; font-weight:600; color:#475569; margin-bottom:4px;">
                                    Ingreso de crédito tributario inicial (manual):
                                </label>
                                <asp:DropDownList ID="ddlIngresoCreditoInicialManual" runat="server" CssClass="aa-input" style="width:140px; font-weight:700;">
                                    <asp:ListItem Value="NO" Text="NO" />
                                    <asp:ListItem Value="SI" Text="SI" />
                                </asp:DropDownList>
                            </div>
                            <div style="min-width:220px;">
                                <label style="display:block; font-size:0.80rem; font-weight:600; color:#475569; margin-bottom:4px;">
                                    Valor a considerar ($):
                                </label>
                                <asp:TextBox ID="txtValorCreditoInicialConsiderar" runat="server" CssClass="aa-input" style="width:160px; text-align:right; font-family:Consolas, monospace; font-weight:700;" placeholder="0.00" />
                            </div>
                            <div>
                                <asp:Button ID="btnGuardarConsideraciones" runat="server" Text="Actualizar Consideraciones" CssClass="aa-btn aa-btn-primary" OnClick="btnGuardarConsideraciones_Click" />
                            </div>
                        </div>
                    </div>

                    <!-- Resumen de Retenciones que le han sido efectuadas compensadas y no compensadas (Filas 28 a 39 del Excel) -->
                    <div style="margin-bottom:24px;">
                        <h3 style="font-size:0.95rem; font-weight:700; color:#0e6687; text-transform:uppercase; letter-spacing:0.5px; margin-bottom:10px;">
                            <i class="fa fa-list-alt"></i> Resumen de Retenciones que le han sido efectuadas compensadas y no compensadas con el IVA ventas
                        </h3>
                        <div class="aa-table-wrap" style="max-width:900px; box-shadow: 0 2px 6px rgba(0,0,0,0.05); border-radius: 6px; overflow-x: auto; border: 1px solid #cbd5e1;">
                            <asp:Literal ID="litResumenRetencionesHorizontal" runat="server" />
                        </div>
                    </div>
                </div>

                <div class="aa-toolbar" style="display:block; margin-top:16px;">
                    <h3 style="font-size:0.95rem;">Revisión y justificación de diferencias</h3>
                    <p>Revise los rubros del período antes de validarlo. Si cambian las declaraciones, los mayores o los comprobantes, deberá revisar nuevamente las diferencias.</p>
                    <label>Período <asp:DropDownList ID="ddlPeriodoValidar" runat="server" CssClass="aa-input" /></label>
                    <asp:TextBox ID="txtJustificacionAsesor" runat="server" TextMode="MultiLine" Rows="3" CssClass="aa-input" style="width:100%; margin:8px 0;" placeholder="Justificación técnica del período (máximo 1000 caracteres)" />
                    <asp:Button ID="btnValidarPeriodo" runat="server" Text="Validar período con justificación" CssClass="aa-btn aa-btn-primary" OnClick="btnValidarPeriodo_Click" CausesValidation="false" />
                    <asp:Label ID="lblMensajeValidacion" runat="server" style="display:block; margin-top:8px;" />
                    <details style="margin-top:12px;">
                        <summary>Ver conciliación por rubro</summary>
                        <div class="aa-table-wrap" style="max-height:320px; overflow:auto;">
                            <asp:Repeater ID="rptConciliacionDetalle" runat="server">
                                <HeaderTemplate><table class="aa-excel-table"><thead><tr><th>Período</th><th>Rubro</th><th>Declarado</th><th>Soporte</th><th>Mayor</th><th>Dif. declarado/mayor</th><th>Estado</th></tr></thead><tbody></HeaderTemplate>
                                <ItemTemplate><tr><td><%#: Eval("NombrePeriodo") %></td><td><%#: Eval("Rubro") %></td><td><%# Eval("ValorDeclarado", "{0:N2}") %></td><td><%# Eval("ValorLevantadoSri", "{0:N2}") %></td><td><%# Eval("ValorMayor", "{0:N2}") %></td><td><%# Eval("DiferenciaDeclaradoVsMayor", "{0:N2}") %></td><td><%#: Eval("EstadoConciliacion") %></td></tr></ItemTemplate>
                                <FooterTemplate></tbody></table></FooterTemplate>
                            </asp:Repeater>
                        </div>
                    </details>
                </div>
                <div style="display:none;"><asp:Repeater ID="rptAnalisisAut" runat="server" /></div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 4: LEVANTAMIENTO (Centralización Documental SRI y Mayores Contables)                  -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabLevantamiento" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-folder-open"></i> Hoja 4: LEVANTAMIENTO &middot; Centralización Documental</h2>
                    <p class="aa-sheet-desc">Carga, revisión y auditoría de comprobantes electrónicos/físicos del SRI y los 5 mayores contables.</p>
                </div>

                <!-- Ayuda Contextual Hoja 4 -->
                <asp:Literal ID="litAyudaContextualLevantamiento" runat="server" />

                <!-- SECCIÓN 4.1: COMPROBANTES DE RETENCIÓN SRI (UNIFICADA) -->
                <div id="divSeccionRetenciones41" style="margin-bottom:20px;">
                    <h3 style="font-size:0.96rem; font-weight:700; color:#0c4a6e; margin-bottom:10px;">
                        <i class="fa fa-file-text-o"></i> 4.1 Comprobantes de Retención del SRI (XML / Listado Digital / Físico)
                    </h3>
                    <asp:UpdatePanel ID="upRetenciones41" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
                        <ContentTemplate>
                            <asp:HiddenField ID="hdnIdsSeleccionados41" runat="server" />
                            <asp:HiddenField ID="hdnMesesAbiertos41" runat="server" />
                            <asp:HiddenField ID="hdnScrollPos41" runat="server" />
                            <asp:FileUpload ID="fuCargaMensualBridge" runat="server" AllowMultiple="true" style="display:none;" />
                            <asp:HiddenField ID="hdnMapaCargaMensual" runat="server" />
                            <asp:Button ID="btnProcesarCargaMensual" runat="server" Text="Procesar" style="display:none;" OnClick="btnProcesarCargaMensual_Click" CausesValidation="false" />
                            <asp:HiddenField ID="hdnPeriodoVaciarCola" runat="server" />
                            <asp:Button ID="btnVaciarColaMensual" runat="server" Text="Vaciar" style="display:none;" OnClick="btnVaciarColaMensual_Click" CausesValidation="false" />
                            <asp:Timer ID="tmrConsultaSriIva" runat="server" Interval="2000" Enabled="false" OnTick="tmrConsultaSriIva_Tick" />

                            <!-- Zona 1: Consulta Automática al SRI -->
                            <div style="background:#f0f9ff; border:1px solid #bae6fd; border-radius:8px; padding:12px 14px; margin-bottom:12px;">
                                <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:12px;">
                                    <div>
                                        <div style="font-size:0.88rem; font-weight:700; color:#0c4a6e;">
                                            <i class="fa fa-cloud-download"></i> Consulta automática al SRI (Retenciones de IVA)
                                        </div>
                                        <div style="font-size:0.75rem; color:#475569; margin-top:2px;">
                                            Descarga comprobantes electrónicos de retención de IVA desde el SRI y los distribuye automáticamente en los meses de la orden.
                                        </div>
                                    </div>
                                    <div style="display:flex; align-items:center; gap:8px;">
                                        <span id="spnCargandoSriIva" style="display:none; color:#0369a1; font-size:0.85rem;" aria-hidden="true">
                                            <i class="fa fa-spinner fa-spin"></i>
                                        </span>
                                        <asp:Button ID="btnConsultarRetencionesSriIva" runat="server" Text="Consultar retenciones del SRI"
                                            CssClass="aa-btn aa-btn-primary"
                                            style="font-weight:700; padding:7px 14px; min-width:215px; text-align:center;"
                                            OnClick="btnConsultarRetencionesSriIva_Click"
                                            OnClientClick="return iniciarConsultaSriIvaCliente(this);"
                                            CausesValidation="false" />
                                    </div>
                                    <script type="text/javascript">
                                        function iniciarConsultaSriIvaCliente(btn) {
                                            if (!btn) return true;
                                            if (btn.getAttribute('data-consultando') === '1' || btn.disabled) {
                                                return false;
                                            }
                                            if (typeof window.prepararEnvioHoja4 === 'function') {
                                                window.prepararEnvioHoja4();
                                            }
                                            btn.setAttribute('data-consultando', '1');
                                            btn.value = 'Consultando SRI...';
                                            btn.style.opacity = '0.72';
                                            btn.style.cursor = 'wait';
                                            var spn = document.getElementById('spnCargandoSriIva');
                                            if (spn) spn.style.display = 'inline-block';
                                            setTimeout(function () {
                                                try { btn.disabled = true; } catch (e) { }
                                            }, 0);
                                            return true;
                                        }
                                    </script>
                                </div>
                                <asp:Panel ID="pnlEstadoConsultaSriIva" runat="server" Visible="false"
                                    style="margin-top:8px; padding:8px 10px; border-radius:6px; background:#ffffff; border:1px solid #bae6fd; font-size:0.78rem; color:#0f172a;">
                                    <asp:Literal ID="litEstadoConsultaSriIva" runat="server" />
                                </asp:Panel>
                            </div>

                            <!-- Zona 2: Carga Manual y Masiva de Archivos / Comprobantes Físicos -->
                            <div style="background:#ffffff; border:1px solid #e2e8f0; border-radius:8px; padding:12px 14px; margin-bottom:12px;">
                                <div style="font-size:0.82rem; font-weight:700; color:#334155; margin-bottom:8px;">
                                    <i class="fa fa-folder-open-o"></i> Carga manual y masiva de respaldos
                                </div>
                                <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(260px, 1fr)); gap:10px; align-items:end;">
                                    <div style="background:#f8fafc; border:1px solid #e2e8f0; border-radius:6px; padding:8px 10px;">
                                        <label style="font-weight:700; font-size:0.74rem; color:#334155; display:block; margin-bottom:4px;">LISTADO SRI (EXCEL / CSV / TXT):</label>
                                        <div style="display:flex; gap:6px; align-items:center;">
                                            <asp:FileUpload ID="fuExcelSri" runat="server" CssClass="aa-input" accept=".xlsx,.xls,.csv,.txt" style="padding-top:4px; flex:1; min-width:0;" />
                                            <asp:Button ID="btnCargarExcelSri" runat="server" Text="Importar SRI" CssClass="aa-btn aa-btn-primary" OnClick="btnCargarExcelSri_Click" OnClientClick="prepararEnvioHoja4();" />
                                        </div>
                                    </div>
                                    <div style="background:#f8fafc; border:1px solid #e2e8f0; border-radius:6px; padding:8px 10px;">
                                        <label style="font-weight:700; font-size:0.74rem; color:#334155; display:block; margin-bottom:4px;">ARCHIVOS XML / ZIP MASIVOS:</label>
                                        <div style="display:flex; gap:6px; align-items:center;">
                                            <asp:FileUpload ID="fuXmlRetenciones" runat="server" AllowMultiple="true" CssClass="aa-input" style="padding-top:4px; flex:1; min-width:0;" />
                                            <asp:Button ID="btnCargarXml" runat="server" Text="Cargar XMLs" CssClass="aa-btn aa-btn-secondary" OnClick="btnCargarXml_Click" OnClientClick="prepararEnvioHoja4();" />
                                        </div>
                                    </div>
                                    <div style="background:#f8fafc; border:1px solid #e2e8f0; border-radius:6px; padding:8px 10px;">
                                        <label style="font-weight:700; font-size:0.74rem; color:#334155; display:block; margin-bottom:4px;">COMPROBANTES PDF (RIDE / FÍSICOS):</label>
                                        <div style="display:flex; gap:6px; align-items:center;">
                                            <asp:FileUpload ID="fuPdfRetenciones" runat="server" AllowMultiple="true" CssClass="aa-input" style="padding-top:4px; flex:1; min-width:0;" />
                                            <asp:Button ID="btnCargarPdf" runat="server" Text="Cargar PDFs" CssClass="aa-btn aa-btn-secondary" OnClick="btnCargarPdf_Click" OnClientClick="prepararEnvioHoja4();" ToolTip="Procesa comprobantes PDF digitales RIDE o físicos escaneados" />
                                        </div>
                                    </div>
                                </div>

                                <!-- Ingreso Manual de Comprobante Físico -->
                                <details class="aa-manual-ret-box">
                                    <summary class="aa-manual-ret-summary">+ Registrar Comprobante de Retención Físico (Preimpreso)</summary>
                                    <div class="aa-manual-ret-grid">
                                        <div class="aa-manual-ret-row-1">
                                            <div class="aa-manual-ret-field"><label for="<%= txtManRuc.ClientID %>">RUC emisor:</label><asp:TextBox ID="txtManRuc" runat="server" CssClass="aa-input" MaxLength="13" /></div>
                                            <div class="aa-manual-ret-field"><label for="<%= txtManRazon.ClientID %>">Razón social:</label><asp:TextBox ID="txtManRazon" runat="server" CssClass="aa-input" /></div>
                                            <div class="aa-manual-ret-field"><label for="<%= txtManRetencion.ClientID %>">N.º de retención (001-001-...):</label><asp:TextBox ID="txtManRetencion" runat="server" CssClass="aa-input" placeholder="001-001-000000000" /></div>
                                            <div class="aa-manual-ret-field"><label for="<%= txtManAutorizacion.ClientID %>">N.º de autorización:</label><asp:TextBox ID="txtManAutorizacion" runat="server" CssClass="aa-input" /></div>
                                        </div>
                                        <div class="aa-manual-ret-row-2">
                                            <div class="aa-manual-ret-field"><label for="<%= txtManFecha.ClientID %>">Fecha de emisión:</label><asp:TextBox ID="txtManFecha" runat="server" CssClass="aa-input" placeholder="dd/MM/yyyy" /></div>
                                            <div class="aa-manual-ret-field"><label for="<%= txtManBase.ClientID %>">Base imponible:</label><asp:TextBox ID="txtManBase" runat="server" CssClass="aa-input" /></div>
                                            <div class="aa-manual-ret-field">
                                                <label for="<%= ddlManPorc.ClientID %>">Porcentaje de retención:</label>
                                                <asp:DropDownList ID="ddlManPorc" runat="server" CssClass="aa-input">
                                                    <asp:ListItem Value="30" Text="30 % (Bienes)" />
                                                    <asp:ListItem Value="70" Text="70 % (Servicios)" />
                                                    <asp:ListItem Value="100" Text="100 % (Honorarios/Liq)" />
                                                    <asp:ListItem Value="20" Text="20 %" />
                                                    <asp:ListItem Value="10" Text="10 %" />
                                                </asp:DropDownList>
                                            </div>
                                            <div class="aa-manual-ret-field"><label for="<%= txtManValor.ClientID %>">Valor de retención:</label><asp:TextBox ID="txtManValor" runat="server" CssClass="aa-input" /></div>
                                            <div class="aa-manual-ret-actions">
                                                <asp:Button ID="btnAgregarManual" runat="server" Text="Guardar Físico" CssClass="aa-btn aa-btn-primary" OnClick="btnAgregarManual_Click" OnClientClick="prepararEnvioHoja4();" />
                                            </div>
                                        </div>
                                    </div>
                                </details>

                                <div style="margin-top:6px;">
                                    <asp:Label ID="lblMensajeExcelSri" runat="server" style="font-size:0.80rem; font-weight:600; display:block;" />
                                    <asp:Label ID="lblMensajeCargaXml" runat="server" style="font-size:0.80rem; font-weight:600; display:block;" />
                                    <asp:Label ID="lblMensajeCargaPdf" runat="server" style="font-size:0.80rem; font-weight:600; display:block;" />
                                    <asp:Label ID="lblMensajeCargaMensual" runat="server" style="font-size:0.80rem; font-weight:600; display:block;" />
                                    <asp:Label ID="lblMensajeRevisionComprobantes" runat="server" style="font-size:0.82rem; font-weight:700; display:block;" />
                                </div>
                            </div>

                            <!-- Zona 3: Acciones Globales, Cotejo y Gestión Mensual Unificada -->
                            <div id="divToolbarGlobal41" style="background:#f8fafc; border:1px solid #cbd5e1; border-radius:8px; padding:12px 14px; margin-bottom:12px;">
                                <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:8px;">
                                    <div>
                                        <h4 style="font-size:0.88rem; font-weight:700; color:#0f172a; margin:0;">
                                            <i class="fa fa-calendar"></i> Gestión mensual unificada por período fiscal
                                        </h4>
                                        <span style="font-size:0.75rem; color:#475569;">Coteje fuentes, incorpore archivos por mes, guarde avances y apruebe los comprobantes elegibles.</span>
                                    </div>
                                    <div style="display:flex; flex-wrap:wrap; gap:6px; align-items:center;">
                                        <asp:Button ID="btnConciliarMultiFuente" runat="server" Text="Revisar cotejo de fuentes" CssClass="aa-btn aa-btn-secondary" style="font-size:0.76rem;" OnClick="btnConciliarMultiFuente_Click" OnClientClick="prepararEnvioHoja4();" CausesValidation="false" />
                                        <button type="button" class="aa-btn aa-btn-secondary" onclick="procesarCargaMensualTodos();" style="font-size:0.76rem;">
                                            <i class="fa fa-upload"></i> Incorporar todos los meses con archivos
                                        </button>
                                        <asp:Button ID="btnGuardarIncompleto" runat="server" Text="GUARDAR INCOMPLETO" CssClass="aa-btn aa-btn-secondary"
                                            style="font-size:0.76rem; font-weight:700; border-color:#0284c7; color:#0369a1;"
                                            OnClick="btnGuardarIncompleto_Click" OnClientClick="prepararEnvioHoja4();" CausesValidation="false"
                                            ToolTip="Guarda el avance actual, selecciones y observaciones sin aprobar comprobantes pendientes" />
                                        <asp:Button ID="btnAprobarTodo" runat="server" Text="APROBAR TODO" CssClass="aa-btn aa-btn-primary"
                                            style="font-size:0.76rem; font-weight:700; background:#15803d; border-color:#15803d;"
                                            OnClick="btnAprobarTodo_Click" OnClientClick="return confirmarAprobarTodo41(this);" CausesValidation="false"
                                            ToolTip="Aprueba en todos los meses únicamente los comprobantes elegibles que cumplen validaciones" />
                                        <asp:Button ID="btnLimpiarRetenciones" runat="server" Text="Limpiar" CssClass="aa-btn"
                                            style="font-size:0.76rem; background:#fff1f2; border:1px solid #fecdd3; color:#be123c; font-weight:700;"
                                            OnClick="btnLimpiarRetenciones_Click"
                                            OnClientClick="return confirmarLimpiarRetenciones(this);"
                                            CausesValidation="false"
                                            ToolTip="Retira los archivos seleccionados y los comprobantes pendientes sin auditar de esta sección" />
                                    </div>
                                </div>
                                <div style="display:flex; flex-wrap:wrap; justify-content:space-between; align-items:center; gap:8px; padding-top:8px; border-top:1px solid #e2e8f0; font-size:0.78rem;">
                                    <div style="display:flex; flex-wrap:wrap; align-items:center; gap:10px;">
                                        <span style="display:inline-flex; align-items:center; gap:6px; font-weight:700; color:#0c4a6e; cursor:pointer; margin:0;">
                                            <input type="checkbox" id="chkSeleccionarGlobal41" data-rfd-skip="true" />
                                            <label for="chkSeleccionarGlobal41" style="margin:0; cursor:pointer; font-weight:700; color:#0c4a6e;">Seleccionar todos los elegibles (todos los meses)</label>
                                        </span>
                                        <button type="button" class="aa-btn aa-btn-secondary" style="font-size:0.74rem; padding:4px 10px;" onclick="limpiarSeleccionGlobal41(); return false;">
                                            Limpiar selección global
                                        </button>
                                    </div>
                                    <div style="color:#334155;">
                                        Importados: <strong id="lblGlobalImportados41" style="color:#0f172a;">0</strong>
                                        &nbsp;|&nbsp;
                                        Pendientes: <strong id="lblGlobalPendientes41" style="color:#b45309;">0</strong>
                                        &nbsp;|&nbsp;
                                        Con respaldo: <strong id="lblGlobalRespaldo41" style="color:#0369a1;">0</strong>
                                        &nbsp;|&nbsp;
                                        Elegibles: <strong id="lblGlobalElegibles41" style="color:#15803d;"><asp:Literal ID="litTotalElegiblesGlobal41" runat="server" Text="0" /></strong>
                                        &nbsp;|&nbsp;
                                        Seleccionados: <strong id="lblGlobalSel41" style="color:#0c4a6e;">0</strong>
                                        &nbsp;|&nbsp;
                                        Válidos en selección: <strong id="lblGlobalValidos41" style="color:#1d4ed8;">0</strong>
                                    </div>
                                </div>
                                <div style="font-size:0.73rem; color:#64748b; margin-top:6px;">
                                    El cotejo técnico y la aprobación del asesor son estados distintos. Para aprobar con discrepancias o rechazar/justificar, ingrese el motivo en la fila.
                                </div>
                            </div>
                            <asp:Label ID="lblMensajeRevisionTabla" runat="server" EnableViewState="false" style="display:block; margin:4px 0 8px 0; font-size:0.80rem; font-weight:700;" />

                            <div style="width:100%; max-width:100%; margin-bottom:14px;">
                                <asp:Panel ID="pnlSinComprobantes" runat="server" Visible="false" style="padding:14px; text-align:center; color:#64748b; border:1px solid #cbd5e1; border-radius:8px; background:#fff; margin-bottom:10px;">
                                    <i class="fa fa-info-circle"></i> No existen comprobantes de retención operativos cargados aún en los períodos de este trámite.
                                </asp:Panel>
                                <asp:Repeater ID="rptComprobantesPorMes" runat="server" OnItemCommand="rptComprobantesPorMes_ItemCommand" OnItemDataBound="rptComprobantesPorMes_ItemDataBound">
                                    <ItemTemplate>
                                        <details class="aa-mayor-mes-bloque aa-mes-card" data-periodo='<%# Eval("ClavePeriodo") %>' <%# Convert.ToBoolean(Eval("AbrirDetalle")) ? "open='open'" : "" %>>
                                            <summary style="padding:9px 12px; background:#f8fafc; cursor:pointer; font-weight:700; font-size:0.82rem; color:#0f172a; display:flex; align-items:center; justify-content:space-between; flex-wrap:wrap; gap:8px; border-bottom:1px solid #e2e8f0;">
                                                <span class="aa-mes-titulo"><i class="fa fa-calendar-o"></i> <%#: Eval("NombreMes") %></span>
                                                <span style="display:flex; gap:6px; align-items:center; flex-wrap:wrap; font-size:0.74rem; font-weight:600;">
                                                    <span class="aa-badge aa-badge-secondary"><%# Eval("CantidadComprobantes") %> cargado(s) &bull; $<%# string.Format("{0:N2}", Eval("TotalRetenido")) %></span>
                                                    <span class="aa-badge aa-badge-warn"><%# Eval("CantidadPendientes") %> pend.</span>
                                                    <span class="aa-badge aa-badge-info"><%# Eval("CantidadAprobables") %> válido(s)</span>
                                                    <span class="aa-badge aa-badge-success"><%# Eval("CantidadAprobados") %> aprob.</span>
                                                    <%# Convert.ToInt32(Eval("CantidadObservadosRechazados")) > 0 ? "<span class=\"aa-badge aa-badge-error\">" + Eval("CantidadObservadosRechazados") + " obs./rech.</span>" : "" %>
                                                    <span class="aa-badge aa-badge-info aa-mes-cola-badge" data-periodo='<%# Eval("ClavePeriodo") %>'>0 en cola</span>
                                                </span>
                                            </summary>
                                            <div style="padding:10px 12px; background:#ffffff; border-bottom:1px solid #e2e8f0;">
                                                <div class="aa-mes-actions-row" style="display:flex; flex-wrap:wrap; gap:8px; align-items:center;">
                                                    <input type="file" multiple="multiple" accept=".xml,.zip,.pdf" class="aa-input aa-mes-file-input" data-periodo='<%# Eval("ClavePeriodo") %>' onchange="agregarArchivosAColaMensual(this);" style="padding-top:4px; max-width:340px;" />
                                                    <button type="button" class="aa-btn aa-btn-primary" data-periodo='<%# Eval("ClavePeriodo") %>' onclick="procesarCargaMensualMes(this);" style="font-size:0.76rem;">
                                                        <i class="fa fa-check"></i> Incorporar archivos de <%# Eval("NombreMes") %>
                                                    </button>
                                                    <button type="button" class="aa-btn aa-btn-secondary" data-periodo='<%# Eval("ClavePeriodo") %>' onclick="limpiarColaMensual(this);" style="font-size:0.76rem;">
                                                        Vaciar cola
                                                    </button>
                                                </div>
                                                <div class="aa-mes-cola-list" data-periodo='<%# Eval("ClavePeriodo") %>' style="font-size:0.76rem; color:#334155; margin-top:6px;"></div>
                                                <div class="aa-mes-resultado" style="font-size:0.76rem; margin-top:6px;"><%# Eval("ResultadoCargaHtml") %></div>
                                            </div>
                                            <asp:PlaceHolder ID="phToolbarMasivoMes" runat="server" Visible='<%# Convert.ToInt32(Eval("CantidadComprobantes")) > 0 %>'>
                                                <div class="aa-mes-masivo-bar" style="display:flex; flex-wrap:wrap; align-items:center; justify-content:space-between; gap:8px; padding:8px 12px; background:#f1f5f9; border-bottom:1px solid #cbd5e1; font-size:0.76rem;">
                                                    <div style="display:flex; align-items:center; gap:10px; flex-wrap:wrap;">
                                                        <span style="display:inline-flex; align-items:center; gap:5px; font-weight:700; color:#0f172a; cursor:pointer; margin:0;">
                                                            <input type="checkbox" id='<%# "chkSelMes_" + Eval("ClavePeriodo") %>' class="aa-chk-all-mes" data-periodo='<%# Eval("ClavePeriodo") %>' data-rfd-skip="true" />
                                                            <label for='<%# "chkSelMes_" + Eval("ClavePeriodo") %>' style="margin:0; cursor:pointer; font-weight:700; color:#0f172a;">Seleccionar mes</label>
                                                        </span>
                                                        <span style="color:#334155;">
                                                            Importados: <strong class="aa-imp-count" style="color:#0f172a;"><%# Eval("CantidadComprobantes") %></strong>
                                                            &nbsp;|&nbsp;
                                                            Pendientes: <strong class="aa-pend-count" style="color:#b45309;"><%# Eval("CantidadPendientes") %></strong>
                                                            &nbsp;|&nbsp;
                                                            Con respaldo: <strong class="aa-resp-count" style="color:#0369a1;">0</strong>
                                                            &nbsp;|&nbsp;
                                                            Elegibles: <strong class="aa-aprobables-count" style="color:#15803d;"><%# Eval("CantidadAprobables") %></strong>
                                                            &nbsp;|&nbsp;
                                                            Seleccionados: <strong class="aa-sel-count" style="color:#0c4a6e;">0</strong>
                                                            &nbsp;|&nbsp;
                                                            Válidos en selección: <strong class="aa-sel-validos-count" style="color:#1d4ed8;">0</strong>
                                                        </span>
                                                    </div>
                                                    <div>
                                                        <asp:LinkButton ID="btnAprobarSeleccionadosMes" runat="server" Text="Aprobar seleccionados" CssClass="aa-btn aa-btn-primary" style="font-size:0.75rem; padding:5px 12px;" CommandName="AprobarSeleccionados" CommandArgument='<%# Eval("ClavePeriodo") %>' OnClientClick="return confirmarAprobarSeleccionadosMes(this);" CausesValidation="false" />
                                                    </div>
                                                </div>
                                            </asp:PlaceHolder>
                                            <div class="aa-mayor-table-scroll">
                                                <table class="aa-excel-table">
                                                    <thead>
                                                        <tr>
                                                            <th class="center aa-chk-th" style="width:36px;">Sel.</th>
                                                            <th>RUC Emisor</th>
                                                            <th>Razón Social Emisor</th>
                                                            <th>N° Comprobante</th>
                                                            <th>Clave de Acceso / Autorización</th>
                                                            <th>Emisión</th>
                                                            <th class="num">Base Imp.</th>
                                                            <th class="center">%</th>
                                                            <th class="num">Valor Retenido</th>
                                                            <th class="center">Fuente</th>
                                                            <th class="center">Estado Validación</th>
                                                            <th class="center">Aprobación</th>
                                                            <th>Revisión del asesor / Acciones</th>
                                                        </tr>
                                                    </thead>
                                                    <tbody>
                                                        <asp:Repeater ID="rptComprobantesMes" runat="server" DataSource='<%# Eval("Comprobantes") %>' OnItemCommand="rptComprobantes_ItemCommand" OnItemDataBound="rptComprobantesMes_ItemDataBound">
                                                            <ItemTemplate>
                                                                <tr>
                                                                    <td class="center aa-chk-cell"
                                                                        data-comp-id='<%# Eval("Id") %>'
                                                                        data-periodo='<%# string.Format("{0:0000}-{1:00}", Eval("PeriodoFiscalAnio"), Eval("PeriodoFiscalMes")) %>'
                                                                        data-respaldo='<%# (Convert.ToBoolean(Eval("ExisteEnXml")) || Convert.ToBoolean(Eval("ExisteEnPdf")) || !Convert.ToBoolean(Eval("EsElectronico"))) ? "1" : "0" %>'
                                                                        data-aprobable='<%# EsComprobanteAprobableMasivo(Container.DataItem) ? "1" : "0" %>'
                                                                        data-estado='<%# HttpUtility.HtmlAttributeEncode(Convert.ToString(Eval("EstadoAprobacion"))) %>'
                                                                        data-numero='<%# HttpUtility.HtmlAttributeEncode(Convert.ToString(Eval("NumeroComprobanteRetencionFormateado"))) %>'
                                                                        data-motivo-excl='<%# HttpUtility.HtmlAttributeEncode(ObtenerMotivoNoAprobableMasivo(Container.DataItem)) %>'>
                                                                        <asp:HiddenField ID="hdnComprobanteId" runat="server" Value='<%# Eval("Id") %>' />
                                                                        <asp:CheckBox ID="chkSeleccionarComprobante" runat="server" CssClass="aa-chk-comp" />
                                                                    </td>
                                                                    <td><%#: Eval("RucEmisor") %></td>
                                                                    <td><%#: Eval("RazonSocialEmisor") %></td>
                                                                    <td><%#: Eval("NumeroComprobanteRetencionFormateado") %></td>
                                                                    <td style="font-size:0.72rem;"><%#: Eval("NumeroAutorizacionSRI") %></td>
                                                                    <td><%# string.Format("{0:dd/MM/yyyy}", Eval("FechaEmisionRetencion")) %></td>
                                                                    <td class="num"><%# FormatearDatoEconomicoComprobante(Container.DataItem, "BASE") %></td>
                                                                    <td class="center"><%# FormatearDatoEconomicoComprobante(Container.DataItem, "PORC") %></td>
                                                                    <td class="num" style="font-weight:700; color:#166534;"><%# FormatearDatoEconomicoComprobante(Container.DataItem, "RET") %></td>
                                                                    <td class="center"><span class="aa-badge aa-badge-info"><%#: Eval("FuentesRegistradas") %></span></td>
                                                                    <td><span class='<%# ObtenerClaseBadgeConciliacion(Eval("EstadoConciliacion")) %>'><%#: Eval("EstadoConciliacion") %></span><div style="font-size:0.75rem;"><%#: Eval("ObservacionConciliacion") %></div></td>
                                                                    <td class="center"><span class='<%# ObtenerClaseBadgeAprobacion(Eval("EstadoAprobacion")) %>'><%#: Eval("EstadoAprobacion") %></span></td>
                                                                    <td style="min-width:260px;">
                                                                        <asp:TextBox ID="txtJustificacionComprobante" runat="server" TextMode="MultiLine" Rows="2" CssClass="aa-input" style="width:100%;" placeholder="Motivo o justificación (máximo 450 caracteres)" />
                                                                        <asp:LinkButton ID="btnAprobarComprobante" runat="server" Text="Aprobar" CssClass="aa-btn aa-btn-primary" CommandName="Aprobar" CommandArgument='<%# Eval("Id") %>' Enabled='<%# !Convert.ToBoolean(Eval("EsAprobado")) %>' OnClientClick="return confirmarAprobarComprobante(this);" CausesValidation="false" />
                                                                        <asp:LinkButton ID="btnRechazarComprobante" runat="server" Text="Rechazar" CssClass="aa-btn aa-btn-secondary" CommandName="Rechazar" CommandArgument='<%# Eval("Id") %>' Enabled='<%# !string.Equals(Convert.ToString(Eval("EstadoAprobacion")), "RECHAZADO", StringComparison.OrdinalIgnoreCase) %>' OnClientClick="return confirmarRechazarComprobante(this);" CausesValidation="false" />
                                                                        <asp:LinkButton ID="btnJustificarComprobante" runat="server" Text="Justificar cotejo" CssClass="aa-btn aa-btn-secondary" CommandName="Justificar" CommandArgument='<%# Eval("Id") %>' OnClientClick="prepararEnvioHoja4();" CausesValidation="false" />
                                                                    </td>
                                                                </tr>
                                                            </ItemTemplate>
                                                        </asp:Repeater>
                                                        <asp:PlaceHolder ID="phSinComprobantesMes" runat="server" Visible='<%# Convert.ToInt32(Eval("CantidadComprobantes")) == 0 %>'>
                                                            <tr><td colspan="13" style="padding:8px 10px; text-align:center; color:#64748b; font-size:0.76rem;">Sin comprobantes operativos en este período fiscal.</td></tr>
                                                        </asp:PlaceHolder>
                                                    </tbody>
                                                </table>
                                            </div>
                                        </details>
                                    </ItemTemplate>
                                </asp:Repeater>

                                <asp:Panel ID="pnlHistorialRechazados" runat="server" Visible="false" style="margin-top:12px;">
                                    <asp:Literal ID="litHistorialRechazados" runat="server" />
                                </asp:Panel>
                            </div>
                        </ContentTemplate>
                        <Triggers>
                            <asp:PostBackTrigger ControlID="btnCargarExcelSri" />
                            <asp:PostBackTrigger ControlID="btnCargarXml" />
                            <asp:PostBackTrigger ControlID="btnCargarPdf" />
                            <asp:PostBackTrigger ControlID="btnProcesarCargaMensual" />
                            <asp:PostBackTrigger ControlID="btnVaciarColaMensual" />
                        </Triggers>
                    </asp:UpdatePanel>
                </div>

                <!-- SECCIÓN 4.2: MAYORES CONTABLES (5 CUENTAS) -->
                <asp:Panel ID="pnlAlertaMayoresPnIndeterminada" runat="server" Visible="false" CssClass="aa-alert aa-alert-warn" style="margin-bottom:14px; background:#fffbeb; border:1px solid #fef08a; color:#92400e; border-radius:8px; padding:12px 16px;">
                    <i class="fa fa-exclamation-triangle" style="margin-right:6px;"></i>
                    <strong>Condición contable no determinada en la venta:</strong> No se ha registrado si el contribuyente Persona Natural (Servicio 67) está obligado o no a llevar contabilidad. Verifique este campo en la venta original; mientras tanto se mantiene visible el apartado 4.2 bajo manejo seguro sin asumir exención.
                </asp:Panel>

                <asp:Panel ID="pnlSeccionMayoresContables" runat="server">
                    <h3 style="font-size:0.96rem; font-weight:700; color:#0c4a6e; margin-bottom:6px;">
                        <i class="fa fa-book"></i> 4.2 Mayores Contables (Las 5 Cuentas de Auditoría)
                    </h3>
                    <p style="font-size:0.80rem; color:#64748b; margin-bottom:10px;">
                        Soporte contable para empresas y personas naturales obligadas a llevar contabilidad (Resolución NAC-DGERCGC18-00000070).
                    </p>

                    <div class="aa-toolbar">
                        <div class="aa-toolbar-group">
                            <label style="font-weight:700; font-size:0.78rem;">Rubro de Mayor:</label>
                            <asp:DropDownList ID="ddlTipoMayor" runat="server" CssClass="aa-input">
                                <asp:ListItem Value="AUTO" Text="-- Detección Automática por Cuenta / Nombre --" Selected="True" />
                                <asp:ListItem Value="RETENCIONES_IVA" Text="1. Retenciones en la Fuente de IVA (Activo)" />
                                <asp:ListItem Value="IVA_VENTAS" Text="2. IVA Ventas (Débito Fiscal)" />
                                <asp:ListItem Value="IVA_COMPRAS" Text="3. IVA Compras (Crédito Adquisiciones)" />
                                <asp:ListItem Value="CREDITO_ADQUISICIONES" Text="4. Crédito Tributario Adquisiciones" />
                                <asp:ListItem Value="CREDITO_RETENCIONES" Text="5. Crédito Tributario Retenciones" />
                            </asp:DropDownList>
                            <asp:TextBox ID="txtCodigoCuentaMapeo" runat="server" CssClass="aa-input" placeholder="Código Cuenta (ej. 1.01.05)" style="width:140px;" />
                            <asp:TextBox ID="txtNombreCuentaMapeo" runat="server" CssClass="aa-input" placeholder="Nombre Cuenta (ej. Retenciones IVA)" style="width:160px;" />
                            <asp:FileUpload ID="fuMayorContable" runat="server" AllowMultiple="true" CssClass="aa-input" accept=".xlsx,.xls,.xlsm,.csv,.txt,.tsv,.pdf" style="padding-top:4px;" />
                            <asp:Button ID="btnCargarMayor" runat="server" Text="Cargar Mayor" CssClass="aa-btn aa-btn-primary" OnClick="btnCargarMayor_Click" />
                        </div>
                        <span style="font-size:0.75rem; color:#64748b; margin-top:3px; display:block;">Formatos soportados: Excel (.xlsx, .xls binario/HTML, .xlsm con macros), Texto (.csv, .tsv, .txt), PDF Digital</span>
                    </div>
                    <div>
                        <asp:Label ID="lblMensajeMayor" runat="server" style="font-size:0.82rem; font-weight:600; display:block; margin-bottom:6px;" />
                    </div>

                    <!-- Panel de Vista Previa y Homologación de Mayores Contables -->
                    <asp:Panel ID="pnlPreviewMayor" runat="server" Visible="false" style="background:#f8fafc; border:1px solid #93c5fd; border-radius:8px; padding:16px 20px; margin-bottom:18px; box-shadow:0 4px 12px rgba(2,132,199,0.08);">
                        <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:12px; border-bottom:1px solid #e2e8f0; padding-bottom:8px;">
                            <div>
                                <h4 style="font-size:0.95rem; font-weight:700; color:#0369a1; margin:0 0 4px 0;">
                                    <i class="fa fa-search"></i> Vista Previa y Homologación de Mayor Contable
                                </h4>
                                <asp:Label ID="lblPreviewArchivoInfo" runat="server" style="font-size:0.80rem; color:#475569;" />
                            </div>
                            <div style="display:flex; gap:8px;">
                                <asp:Button ID="btnConfirmarIncorporarMayor" runat="server" Text="Confirmar e Incorporar a la Cadena" CssClass="aa-btn aa-btn-success" OnClick="btnConfirmarIncorporarMayor_Click" />
                                <asp:Button ID="btnDescartarPreviewMayor" runat="server" Text="Descartar" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescartarPreviewMayor_Click" />
                            </div>
                        </div>

                        <!-- Resumen KPI de Vista Previa -->
                        <asp:Literal ID="litPreviewKpiResumen" runat="server" />

                        <!-- Guía Visual de Certeza y Rango -->
                        <asp:Literal ID="litGuiaCertezaYRango" runat="server" />

                        <!-- Impacto de Confirmación -->
                        <asp:Literal ID="litConfirmacionImpacto" runat="server" />

                        <!-- Mapeo Manual de Columnas Opcional -->
                        <div style="background:#f1f5f9; border:1px solid #cbd5e1; border-radius:6px; padding:10px 14px; margin-bottom:14px;">
                            <div style="display:flex; justify-content:space-between; align-items:center; cursor:pointer;" onclick="var d=document.getElementById('divMapeoManualCols'); if(d){ d.style.display=(d.style.display==='none'?'flex':'none'); }">
                                <span style="font-size:0.80rem; font-weight:700; color:#334155;">
                                    <i class="fa fa-sliders"></i> Ajuste Manual de Columnas (Opcional si la estructura del archivo difiere de la autodetección)
                                </span>
                                <span style="font-size:0.75rem; color:#0284c7; font-weight:600;"><i class="fa fa-chevron-down"></i> Modificar Mapeo</span>
                            </div>
                            <div id="divMapeoManualCols" style="display:none; margin-top:10px; flex-wrap:wrap; gap:10px; align-items:flex-end;">
                                <div>
                                    <label style="font-size:0.72rem; color:#475569; display:block; font-weight:600;">Col. Fecha:</label>
                                    <asp:DropDownList ID="ddlColFecha" runat="server" CssClass="aa-input" style="width:115px; font-size:0.75rem;" />
                                </div>
                                <div>
                                    <label style="font-size:0.72rem; color:#475569; display:block; font-weight:600;">Col. Detalle:</label>
                                    <asp:DropDownList ID="ddlColDetalle" runat="server" CssClass="aa-input" style="width:115px; font-size:0.75rem;" />
                                </div>
                                <div>
                                    <label style="font-size:0.72rem; color:#475569; display:block; font-weight:600;">Col. Debe:</label>
                                    <asp:DropDownList ID="ddlColDebe" runat="server" CssClass="aa-input" style="width:115px; font-size:0.75rem;" />
                                </div>
                                <div>
                                    <label style="font-size:0.72rem; color:#475569; display:block; font-weight:600;">Col. Haber:</label>
                                    <asp:DropDownList ID="ddlColHaber" runat="server" CssClass="aa-input" style="width:115px; font-size:0.75rem;" />
                                </div>
                                <div>
                                    <label style="font-size:0.72rem; color:#475569; display:block; font-weight:600;">Col. Saldo:</label>
                                    <asp:DropDownList ID="ddlColSaldo" runat="server" CssClass="aa-input" style="width:115px; font-size:0.75rem;" />
                                </div>
                                <div>
                                    <label style="font-size:0.72rem; color:#475569; display:block; font-weight:600;">Col. Código Cta:</label>
                                    <asp:DropDownList ID="ddlColCodigo" runat="server" CssClass="aa-input" style="width:115px; font-size:0.75rem;" />
                                </div>
                                <div>
                                    <label style="font-size:0.72rem; color:#475569; display:block; font-weight:600;">Col. Nombre Cta:</label>
                                    <asp:DropDownList ID="ddlColNombre" runat="server" CssClass="aa-input" style="width:115px; font-size:0.75rem;" />
                                </div>
                                <div>
                                    <asp:Button ID="btnRehomologarColumnas" runat="server" Text="Re-procesar con Columnas" CssClass="aa-btn aa-btn-secondary" style="font-size:0.75rem; padding:6px 14px;" OnClick="btnRehomologarColumnas_Click" />
                                </div>
                            </div>
                        </div>

                        <div style="width:100%; max-width:100%; margin-bottom:10px;">
                            <asp:Literal ID="litTablaCuentasPreview" runat="server" />
                        </div>
                    </asp:Panel>

                    <div class="aa-table-wrap">
                        <table class="aa-excel-table">
                            <thead>
                                <tr>
                                    <th>Rubro Contable</th>
                                    <th>Tipo de Requisito</th>
                                    <th>Cuenta Mapeada</th>
                                    <th>Períodos</th>
                                    <th class="num">Total Débitos</th>
                                    <th class="num">Total Créditos</th>
                                    <th class="num">Saldo Final</th>
                                    <th>Archivo Origen</th>
                                    <th class="center">Estado</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptResumen5Mayores" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td style="font-weight:700;"><%# Eval("RubroNombre") %></td>
                                            <td style="font-size:0.75rem; color:#64748b;"><%# Eval("TipoRequisito") %></td>
                                            <td><%# Eval("CuentaIdentificada") %></td>
                                            <td><%# Eval("PeriodosDetectados") %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("TotalDebitos")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("TotalCreditos")) %></td>
                                            <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("SaldoFinal")) %></td>
                                            <td style="font-size:0.72rem;"><%# Eval("ArchivoOrigen") %></td>
                                            <td class="center">
                                                <span class='<%# Convert.ToBoolean(Eval("EstaCargado")) ? "aa-badge aa-badge-success" : (Convert.ToBoolean(Eval("EsRequisitoObligatorio")) ? "aa-badge aa-badge-warn" : "aa-badge aa-badge-secondary") %>'>
                                                    <%# Convert.ToBoolean(Eval("EstaCargado")) ? "CARGADO" : (Convert.ToBoolean(Eval("EsRequisitoObligatorio")) ? "PENDIENTE" : "OPCIONAL") %>
                                                </span>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>

                    <asp:Panel ID="pnlDetalleMayoresMensuales" runat="server" Visible="false" style="margin-top:16px;">
                        <h4 style="font-size:0.86rem; font-weight:700; color:#0f172a; margin:0 0 8px 0;">
                            <i class="fa fa-calendar"></i> Mayores Contables Organizados por Período Mensual
                        </h4>
                        <div style="width:100%; max-width:100%;">
                            <asp:Literal ID="litDetalleMayoresMensuales" runat="server" />
                        </div>
                    </asp:Panel>

                    <asp:Panel ID="pnlHistorialMayoresFueraRango" runat="server" Visible="false" style="margin-top:16px; background:#fffbeb; border:1px solid #fef08a; border-radius:8px; padding:12px 16px;">
                        <h4 style="font-size:0.88rem; font-weight:700; color:#92400e; margin:0 0 6px 0;">
                            <i class="fa fa-history"></i> Movimientos Contables Históricos Fuera del Rango de la Orden (Antecedentes)
                        </h4>
                        <p style="font-size:0.78rem; color:#78350f; margin-bottom:8px;">
                            Estos períodos se conservan como soporte documental e histórico sin mezclarse con la liquidación ni alterar la cadena activa del trámite.
                        </p>
                        <div class="aa-table-wrap">
                            <asp:Literal ID="litMayoresFueraRango" runat="server" />
                        </div>
                    </asp:Panel>

                    <div style="display:none;">
                        <asp:Panel ID="pnlSinMayores" runat="server" />
                        <asp:Repeater ID="rptMayoresCargados" runat="server" />
                        <asp:Repeater ID="rptPeriodos104Resumen" runat="server" />
                    </div>
                </asp:Panel>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 5: RESUMEN (Liquidación Global del Trámite)                                           -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabResumen" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-bar-chart"></i> Hoja 5: RESUMEN &middot; Liquidación Global del Trámite</h2>
                    <p class="aa-sheet-desc">Determinación del crédito respaldado, disponible, potencialmente elegible y remanente al cierre del análisis.</p>
                </div>

                <div class="aa-kpi-summary-grid">
                    <div class="aa-kpi-box highlight">
                        <div class="aa-kpi-box-lbl">Saldo Auditado Recuperable</div>
                        <div class="aa-kpi-box-val" style="color:#166534;"><asp:Label ID="lblKpiRecuperable" runat="server" Text="$0.00" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Crédito Elegible (Art. 69 LRTI)</div>
                        <div class="aa-kpi-box-val" style="color:#0284c7;"><asp:Label ID="lblKpiElegible" runat="server" Text="$0.00" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">En Proceso de Maduración</div>
                        <div class="aa-kpi-box-val" style="color:#b45309;"><asp:Label ID="lblKpiMaduracion" runat="server" Text="$0.00" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Presunción de 6 Meses</div>
                        <div class="aa-kpi-box-val" style="font-size:0.95rem;"><asp:Label ID="lblKpiPresuncion" runat="server" Text="EN EVALUACIÓN" /></div>
                    </div>
                </div>

                <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(360px, 1fr)); gap:16px; margin-bottom:16px;">
                    <!-- Comparativa Declarado vs Auditado -->
                    <div class="aa-card" style="padding:16px;">
                        <h4 style="margin:0 0 10px 0; font-size:0.88rem; color:#0c4a6e; font-weight:700;">
                            Comparativa Fin de Cadena: Declarado vs. Auditado
                        </h4>
                        <table class="aa-excel-table">
                            <tr>
                                <td>Saldo Tributario Declarado al Cierre (Casilla 617):</td>
                                <td class="num" style="font-weight:700;"><asp:Label ID="lblSaldoDeclaradoFin" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>Saldo Tributario Auditado (Criterio Prudencial):</td>
                                <td class="num" style="font-weight:700; color:#166534;"><asp:Label ID="lblSaldoAuditadoFin" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>Ajuste / Desviación Prudencial Total:</td>
                                <td class="num" style="font-weight:700; color:#b91c1c;"><asp:Label ID="lblAjustePrudencialFin" runat="server" Text="$0.00" /></td>
                            </tr>
                        </table>
                    </div>

                    <!-- Cuadro de Liquidación Global -->
                    <div class="aa-card" style="padding:16px;">
                        <h4 style="margin:0 0 10px 0; font-size:0.88rem; color:#0c4a6e; font-weight:700;">
                            Determinación de la Liquidación
                        </h4>
                        <table class="aa-excel-table">
                            <tr>
                                <td>(+) Saldo Inicial Apertura de Retenciones (Casilla 606):</td>
                                <td class="num"><asp:Label ID="lblResumenSaldoInicial" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>(+) Retenciones Recibidas Válidas (Casilla 609):</td>
                                <td class="num"><asp:Label ID="lblResumenRetencionesValidas" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>(-) Débito Fiscal Consumido por Ventas:</td>
                                <td class="num"><asp:Label ID="lblResumenImpuestoResultante" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr style="background:#f0fdf4;">
                                <td style="font-weight:800; color:#166534;">(=) Total Recomendado a Solicitar:</td>
                                <td class="num" style="font-weight:800; color:#166534;"><asp:Label ID="lblResumenTotalSolicitar" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>(=) Saldo Remanente para Próximo Ejercicio:</td>
                                <td class="num"><asp:Label ID="lblResumenRemanenteProximo" runat="server" Text="$0.00" /></td>
                            </tr>
                        </table>
                    </div>
                </div>

                <div class="aa-toolbar">
                    <div>
                        <asp:Label ID="lblAdvertenciaFinal" runat="server" CssClass="aa-badge aa-badge-info" style="font-size:0.82rem;" />
                    </div>
                    <div class="aa-toolbar-group">
                        <asp:Button ID="btnDescargarEstructura" runat="server" Text="Exportar Estructura (CSV)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarEstructura_Click" />
                        <asp:Button ID="btnContinuarFlujo" runat="server" Text="Ir a Trámite SRI (requiere cierre del paso 9)" CssClass="aa-btn aa-btn-primary" OnClick="btnContinuarFlujo_Click" />
                        <asp:HyperLink ID="lnkVolver" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" Text="Volver a Bandeja" CssClass="aa-btn aa-btn-secondary" />
                    </div>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 6: TABLAS (Matriz Cronológica Mensual de la Cadena de Arrastre)                       -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabTablas" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-th-list"></i> Hoja 6: TABLAS &middot; Matriz Mensual de Cadena de Arrastre</h2>
                    <p class="aa-sheet-desc">Evolución secuencial mensual del IVA separando estrictamente el fondo de adquisiciones (615) del fondo de retenciones (617).</p>
                </div>

                <div class="aa-toolbar">
                    <div class="aa-toolbar-group" style="display:flex; align-items:center; gap:8px;">
                        <span class="aa-chk-sociedades-wrap">
                            <asp:CheckBox ID="chkObligadoContabilidad" runat="server" Text=" Aplicar criterio contable de sociedades" Visible="false" AutoPostBack="true" OnCheckedChanged="chkObligadoContabilidad_CheckedChanged" CssClass="rfdIgnore" ToolTip="Compara el Formulario 104 contra los Mayores Contables de Hoja 4.2 (Ventas, Compras y Retenciones) aplicando criterio prudencial sobre los fondos 615 y 617." />
                        </span>
                    </div>
                    <div>
                        <asp:Button ID="btnRecalcularCadena" runat="server" Text="Recalcular Cadena" CssClass="aa-btn aa-btn-primary" OnClick="btnRecalcularCadena_Click" />
                    </div>
                </div>

                <asp:Panel ID="pnlEstadoCriterioContable" runat="server" Visible="false" CssClass="aa-alert aa-alert-info" style="margin-bottom:12px;">
                    <asp:Literal ID="litEstadoCriterioContable" runat="server" />
                </asp:Panel>

                <asp:Panel ID="pnlSinCadena" runat="server" Visible="false" CssClass="aa-alert aa-alert-info">
                    <asp:Label ID="lblSinCadenaMensaje" runat="server" />
                </asp:Panel>

                <asp:Panel ID="pnlCadenaConDatos" runat="server">
                    <div class="aa-table-wrap">
                        <table class="aa-excel-table">
                            <thead>
                                <tr>
                                    <th rowspan="2">Período</th>
                                    <th colspan="5" class="grp" style="background:#e0f2fe;">Fondo de Adquisiciones &middot; Casilla 615</th>
                                    <th colspan="6" class="grp" style="background:#dcfce7;">Fondo de Retenciones &middot; Casilla 617</th>
                                    <th rowspan="2">620 Pagar</th>
                                </tr>
                                <tr>
                                    <th>Saldo Ant (605)</th>
                                    <th>Débito Mes</th>
                                    <th>Crédito Adq</th>
                                    <th>Compensación</th>
                                    <th>Saldo Prox (615)</th>
                                    <th>Saldo Ant (606)</th>
                                    <th>Déb Remanente</th>
                                    <th>Ret Mes (609)</th>
                                    <th>Compensación</th>
                                    <th>Ret No Comp</th>
                                    <th>Saldo Prox (617)</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptCadenaPeriodos" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td style="font-weight:700;"><%# Eval("NombrePeriodo") %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("SaldoAnteriorAdquisicionesAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("BaseDebitoAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("BaseCreditoAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Math.Min(Convert.ToDecimal(Eval("SaldoAnteriorAdquisicionesAjustado")), Convert.ToDecimal(Eval("ImpuestoCausadoAjustado")))) %></td>
                                            <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("SaldoProxAdquisicionesAjustado")) %></td>

                                            <td class="num"><%# string.Format("{0:N2}", Eval("SaldoAnteriorRetencionesAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Math.Max(0, Convert.ToDecimal(Eval("ImpuestoCausadoAjustado")) - Convert.ToDecimal(Eval("SaldoAnteriorAdquisicionesAjustado")))) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("RetencionAuditada")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Convert.ToDecimal(Eval("RetencionAuditada")) - Convert.ToDecimal(Eval("RetencionesNoCompensadasMes"))) %></td>
                                            <td class="num" style="font-weight:700; color:#166534;"><%# string.Format("{0:N2}", Eval("RetencionesNoCompensadasMes")) %></td>
                                            <td class="num" style="font-weight:800; color:#0c4a6e; background:#f0fdf4;"><%# string.Format("{0:N2}", Eval("SaldoProxRetencionesAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("SubtotalPagarAjustado")) %></td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>
                </asp:Panel>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 7: CÁLCULO REAL (Escenario Tributario Puro sin Desviaciones de Mayores)               -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabCalculoReal" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-calculator"></i> Hoja 7: CÁLCULO REAL &middot; Escenario Tributario Puro</h2>
                    <p class="aa-sheet-desc">Cálculo alternativo basado exclusivamente en declaraciones Formulario 104 y retenciones válidas ante el SRI, sin penalización contable.</p>
                </div>

                <div class="aa-alert aa-alert-info">
                    <div>
                        <i class="fa fa-info-circle" style="margin-right:6px;"></i>
                        <strong>Criterio Legal para Personas Naturales:</strong> Para personas naturales no obligadas a llevar contabilidad,
                        la Resoluci&oacute;n NAC-DGERCGC18-00000070 reformada por NAC-DGERCGC24-00000016 <strong>no exige mayores contables</strong> como requisito de devoluci&oacute;n. 
                        Este escenario cuantifica el 100% del cr&eacute;dito generado ante el SRI sin castigo contable.
                    </div>
                </div>

                <asp:Panel ID="pnlAlertaComprobantesCalculoReal" runat="server" Visible="false" CssClass="aa-alert aa-alert-warn" style="margin-top:10px; background:#fffbeb; border:1px solid #fef3c7; color:#92400e; border-radius:8px; padding:12px 16px;">
                    <div>
                        <i class="fa fa-exclamation-triangle" style="margin-right:6px;"></i>
                        <asp:Literal ID="litAlertaComprobantesCalculoReal" runat="server" />
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlSinCalculoReal" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-calculator" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 7 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            El c&aacute;lculo del saldo real puro requiere declaraciones de Formulario 104 incorporadas en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblCalculoReal" runat="server" class="aa-table-wrap">
                    <table class="aa-excel-table">
                        <thead>
                            <tr>
                                <th style="min-width:140px; text-align:left;">Per&iacute;odo Fiscal</th>
                                <th class="num">Retenciones Dec (609)</th>
                                <th class="num">Retenciones Validadas SRI</th>
                                <th class="num">Saldo Dec (617)</th>
                                <th class="num">Saldo Auditado Prudencial</th>
                                <th class="num" style="background:#f0fdf4; color:#166534;">Saldo C&aacute;lculo Real (Puro)</th>
                                <th class="num">Desviaci&oacute;n / Impacto Contable</th>
                                <th class="center">Aplicabilidad T&eacute;cnica</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptCalculoReal" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td style="font-weight:700; text-align:left;"><%# Eval("NombrePeriodo") %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("RetDeclaradas")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("RetValidadas")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("SaldoDeclarado617")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("SaldoAuditado617")) %></td>
                                        <td class="num" style="font-weight:800; color:#166534; background:#f0fdf4;"><%# string.Format("{0:N2}", Eval("SaldoReal617")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("DesviacionContable")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("DesviacionContable")) %></span></td>
                                        <td class="center"><span class="aa-badge aa-badge-info"><%# Eval("Aplicabilidad") %></span></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 8: DEC. RECALCULADA (Reconstrucción del Formulario 104)                               -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabDecRecalculada" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-refresh"></i> Hoja 8: DEC. RECALCULADA &middot; Reconstrucción del Formulario 104</h2>
                    <p class="aa-sheet-desc">Proyección de cada casilla del Formulario 104 con los valores resultantes de la auditoría y fórmulas oficiales aplicadas.</p>
                </div>

                <asp:Panel ID="pnlSinDecRecalculada" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-refresh" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 8 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            La proyección del Formulario 104 sustitutivo requiere declaraciones cargadas en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblDecRecalculada" runat="server">
                    <div class="aa-toolbar">
                        <div class="aa-toolbar-group">
                            <label style="font-weight:700; font-size:0.80rem;">Seleccionar Período a Inspeccionar:</label>
                            <asp:DropDownList ID="ddlPeriodoDecRecalculada" runat="server" CssClass="aa-input" AutoPostBack="true" OnSelectedIndexChanged="ddlPeriodoDecRecalculada_SelectedIndexChanged" />
                        </div>
                        <div>
                            <span class="aa-badge aa-badge-warn">Reconstrucción interna para expediente &middot; No es declaración presentada al SRI</span>
                        </div>
                    </div>

                    <div class="aa-table-wrap">
                        <table class="aa-excel-table">
                            <thead>
                                <tr>
                                    <th>Casilla</th>
                                    <th>Descripción de la Casilla</th>
                                    <th class="num">Importe Original Declarado</th>
                                    <th class="num">Importe Recalculado Auditado</th>
                                    <th class="num">Diferencia / Ajuste</th>
                                    <th>Fórmula Aplicada / Criterio</th>
                                    <th>Fuente de Información</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptDecRecalculada" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td class="center" style="font-weight:800; color:#0c4a6e;"><%# Eval("Casilla") %></td>
                                            <td style="font-weight:600;"><%# Eval("Descripcion") %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("ValorOriginal")) %></td>
                                            <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("ValorRecalculado")) %></td>
                                            <td class="num"><span class='<%# Convert.ToDecimal(Eval("Diferencia")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("Diferencia")) %></span></td>
                                            <td style="font-size:0.75rem; color:#475569;"><%# Eval("FormulaAplicada") %></td>
                                            <td><span class="aa-badge aa-badge-info"><%# Eval("FuenteOrigen") %></span></td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 9: ENTREGABLES Y CIERRE DE EXPEDIENTE (Consolidación, Archivos Oficiales y Cierre)     -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabEntregables" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header" style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px;">
                    <div>
                        <h2 class="aa-sheet-title"><i class="fa fa-briefcase"></i> Hoja 9: ENTREGABLES Y CIERRE DE EXPEDIENTE</h2>
                        <p class="aa-sheet-desc">Consolidaci&oacute;n metodol&oacute;gica del an&aacute;lisis, generaci&oacute;n de entregables oficiales para el SRI y cierre auditable del expediente.</p>
                    </div>
                    <div>
                        <asp:Label ID="lblBadgeEstadoValidacion" runat="server" CssClass="aa-badge" />
                        <asp:Label ID="lblBadgeEstadoExpediente" runat="server" CssClass="aa-badge" />
                    </div>
                </div>

                <!-- ALERTAS / BLOQUEOS -->
                <asp:Panel ID="pnlBloqueosCierre" runat="server" Visible="false" CssClass="aa-alert aa-alert-danger" style="display:block; margin-bottom:14px; background:#fef2f2; border:1px solid #fecaca; color:#991b1b; border-radius:8px; padding:12px 16px;">
                    <strong><i class="fa fa-times-circle"></i> Bloqueos para el Cierre del Expediente:</strong>
                    <ul style="margin:6px 0 0 20px; padding:0; font-size:0.84rem;">
                        <asp:Repeater ID="rptBloqueos" runat="server">
                            <ItemTemplate>
                                <li><%# Container.DataItem %></li>
                            </ItemTemplate>
                        </asp:Repeater>
                    </ul>
                </asp:Panel>

                <asp:Panel ID="pnlAdvertenciasCierre" runat="server" Visible="false" CssClass="aa-alert aa-alert-warn" style="display:block; margin-bottom:14px;">
                    <strong><i class="fa fa-exclamation-triangle"></i> Observaciones / Advertencias del An&aacute;lisis:</strong>
                    <ul style="margin:6px 0 0 20px; padding:0; font-size:0.84rem;">
                        <asp:Repeater ID="rptAdvertencias" runat="server">
                            <ItemTemplate>
                                <li><%# Container.DataItem %></li>
                            </ItemTemplate>
                        </asp:Repeater>
                    </ul>
                </asp:Panel>

                <!-- RESUMEN EJECUTIVO CONSOLIDADO -->
                <div class="aa-kpi-summary-grid">
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Per&iacute;odos Analizados</div>
                        <div class="aa-kpi-box-val"><asp:Label ID="lblPeriodosAnalizados" runat="server" Text="0" /></div>
                        <div style="font-size:0.72rem; color:#64748b; margin-top:2px;"><asp:Label ID="lblRangoPeriodos" runat="server" Text="-" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Retenciones Aprobadas</div>
                        <div class="aa-kpi-box-val" style="color:#0369a1;"><asp:Label ID="lblRetencionesAprobadasTotal" runat="server" Text=".00" /></div>
                        <div style="font-size:0.72rem; color:#64748b; margin-top:2px;"><asp:Label ID="lblComprobantesAprobadosConteo" runat="server" Text="0 comprobantes" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Saldo Final Fondo 615 (Adq.)</div>
                        <div class="aa-kpi-box-val"><asp:Label ID="lblSaldoFinalFondo615" runat="server" Text=".00" /></div>
                        <div style="font-size:0.72rem; color:#64748b; margin-top:2px;">Fin de la Cadena de Arrastre</div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Saldo Final Fondo 617 (Ret.)</div>
                        <div class="aa-kpi-box-val"><asp:Label ID="lblSaldoFinalFondo617" runat="server" Text=".00" /></div>
                        <div style="font-size:0.72rem; color:#64748b; margin-top:2px;">Total Retenciones no Compensadas</div>
                    </div>
                    <div class="aa-kpi-box highlight">
                        <div class="aa-kpi-box-lbl">Cr&eacute;dito Elegible Devoluci&oacute;n (Art. 69)</div>
                        <div class="aa-kpi-box-val" style="color:#15803d; font-size:1.3rem;"><asp:Label ID="lblCreditoElegibleDevolucion" runat="server" Text=".00" /></div>
                        <div style="font-size:0.72rem; color:#166534; margin-top:2px;">Monto M&aacute;ximo Cuantificado</div>
                    </div>
                </div>

                <!-- ========================================================================================= -->
                <!-- BLOQUE 1: SOLICITUD OFICIAL SRI DE DEVOLUCI&Oacute;N DE RETENCIONES IVA                  -->
                <!-- ========================================================================================= -->
                <div style="background:#ffffff; border:1px solid #e2e8f0; border-radius:8px; padding:18px; margin-bottom:18px;">
                    <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:12px;">
                        <div>
                            <h3 style="font-size:0.95rem; font-weight:700; color:#1e293b; margin:0 0 4px 0;">
                                <i class="fa fa-file-text-o" style="color:#0284c7; margin-right:6px;"></i> 1. Solicitud Oficial SRI (Formato Word .docx)
                            </h3>
                            <p style="font-size:0.8rem; color:#64748b; margin:0;">
                                Generaci&oacute;n de la solicitud oficial para presentaci&oacute;n f&iacute;sica ante el SRI, con campos de identificaci&oacute;n, acreditaci&oacute;n bancaria y cuantificaci&oacute;n.
                            </p>
                        </div>
                    </div>

                    <!-- Consulta de Condición Contable y Formato SRI Seleccionado -->
                    <div style="background:#f1f5f9; border:1px solid #cbd5e1; border-radius:6px; padding:10px 14px; margin-bottom:12px; display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px;">
                        <div>
                            <span style="font-size:0.75rem; font-weight:700; color:#475569; text-transform:uppercase; margin-right:6px;">Condici&oacute;n Contable en Venta:</span>
                            <asp:Label ID="lblSolCondicionContable" runat="server" CssClass="aa-badge aa-badge-info" style="font-size:0.8rem; font-weight:700;" Text="Consultando..." />
                        </div>
                        <div>
                            <span style="font-size:0.75rem; font-weight:700; color:#475569; text-transform:uppercase; margin-right:6px;">Plantilla Oficial SRI:</span>
                            <asp:Label ID="lblSolFormatoSeleccionado" runat="server" CssClass="aa-badge" style="font-size:0.8rem; font-weight:600;" Text="Autom&aacute;tica" />
                        </div>
                    </div>

                    <!-- Alerta de Condición No Determinada (Bloqueo de generación) -->
                    <asp:Panel ID="pnlAlertaPnCondicionNoDeterminada" runat="server" Visible="false" CssClass="aa-alert aa-alert-danger" style="display:block; margin-bottom:14px; background:#fef2f2; border:1px solid #fecaca; color:#991b1b; border-radius:8px; padding:12px 16px;">
                        <div style="font-weight:700; margin-bottom:4px;">
                            <i class="fa fa-exclamation-circle"></i> Condici&oacute;n Contable No Determinada en la Venta Original
                        </div>
                        <div style="font-size:0.82rem; line-height:1.4;">
                            No se ha podido recuperar la condici&oacute;n contable (Obligado / No obligado a llevar contabilidad) de la venta original (#<asp:Literal ID="litVentaIdAlerta" runat="server" />). Por seguridad y consistencia tributaria, la generaci&oacute;n de la solicitud SRI se encuentra bloqueada. Verifique la venta en el m&oacute;dulo de Ventas Devoluciones.
                        </div>
                    </asp:Panel>

                    <!-- Información de Formato PN No Obligada -->
                    <asp:Panel ID="pnlInfoPnNoObligada" runat="server" Visible="false" CssClass="aa-alert aa-alert-info" style="display:block; margin-bottom:14px; background:#f0fdf4; border:1px solid #bbf7d0; color:#166534; border-radius:8px; padding:12px 16px;">
                        <div style="font-weight:700; margin-bottom:4px;">
                            <i class="fa fa-info-circle"></i> Formato Oficial SRI: Personas Naturales No Obligadas a Llevar Contabilidad
                        </div>
                        <div style="font-size:0.82rem; line-height:1.4;">
                            Conforme a la venta original, el contribuyente no est&aacute; obligado a llevar contabilidad. Se generar&aacute; autom&aacute;ticamente la solicitud oficial del SRI seg&uacute;n Tr&aacute;mite Clase 26 / Tipo 32 / Subtipo 1.
                        </div>
                    </asp:Panel>

                    <!-- Formulario de Parámetros de la Solicitud -->
                    <div style="background:#f8fafc; border:1px solid #cbd5e1; border-radius:6px; padding:14px; margin-bottom:14px;">
                        <div style="font-size:0.82rem; font-weight:700; color:#334155; margin-bottom:10px;">
                            <i class="fa fa-sliders"></i> Par&aacute;metros del Contribuyente y Solicitud:
                        </div>
                        <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(220px, 1fr)); gap:10px; margin-bottom:10px;">
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">RUC Sujeto Pasivo:</label>
                                <asp:TextBox ID="txtSolRucSujeto" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Raz&oacute;n Social / Nombres:</label>
                                <asp:TextBox ID="txtSolRazonSocial" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">C&eacute;dula Representante Legal:</label>
                                <asp:TextBox ID="txtSolCedulaRepresentante" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Nombre Representante Legal:</label>
                                <asp:TextBox ID="txtSolNombreRepresentante" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                        </div>

                        <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(220px, 1fr)); gap:10px; margin-bottom:10px;">
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">RUC Contador:</label>
                                <asp:TextBox ID="txtSolRucContador" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Nombre Contador:</label>
                                <asp:TextBox ID="txtSolNombreContador" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Correo Notificaciones:</label>
                                <asp:TextBox ID="txtSolEmail" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Tel&eacute;fono / Celular:</label>
                                <asp:TextBox ID="txtSolTelefono" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                        </div>

                        <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(220px, 1fr)); gap:10px; margin-bottom:10px;">
                            <div style="grid-column: span 2;">
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Direcci&oacute;n Matriz / Fiscal:</label>
                                <asp:TextBox ID="txtSolDireccion" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Ciudad de Emisi&oacute;n:</label>
                                <asp:TextBox ID="txtSolCiudad" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" Text="Quito" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Fecha Estimada de Presentaci&oacute;n:</label>
                                <asp:TextBox ID="txtSolFechaPresentacion" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                        </div>

                        <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(200px, 1fr)); gap:10px; margin-bottom:10px;">
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Instituci&oacute;n Financiera (Acreditaci&oacute;n):</label>
                                <asp:TextBox ID="txtSolBanco" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Tipo de Cuenta:</label>
                                <asp:DropDownList ID="ddlSolTipoCuenta" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem; height:34px;">
                                    <asp:ListItem Value="CORRIENTE" Text="Cuenta Corriente" Selected="True" />
                                    <asp:ListItem Value="AHORROS" Text="Cuenta de Ahorros" />
                                </asp:DropDownList>
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">N&uacute;mero de Cuenta:</label>
                                <asp:TextBox ID="txtSolNumeroCuenta" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" />
                            </div>
                            <div>
                                <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Monto Solicitado ($):</label>
                                <asp:TextBox ID="txtSolMontoSolicitado" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem; font-weight:700; color:#15803d;" />
                            </div>
                        </div>

                        <div style="margin-bottom:10px;">
                            <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Monto en Letras (Autom&aacute;tico seg&uacute;n monto solicitado):</label>
                            <asp:Label ID="lblSolMontoLetras" runat="server" CssClass="aa-input" style="display:block; width:100%; background:#f1f5f9; font-weight:600; font-size:0.8rem; color:#1e293b; padding:6px 10px; border-radius:4px; border:1px solid #cbd5e1;" Text="CERO DÓLARES CON 00/100 CTVS." />
                        </div>

                        <div>
                            <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Explicaci&oacute;n de la Presunci&oacute;n / Motivo de No Compensaci&oacute;n (Art. 69 LRTI):</label>
                            <asp:TextBox ID="txtSolExplicacion" runat="server" CssClass="aa-input" style="width:100%; height:55px; font-size:0.8rem;" TextMode="MultiLine" Text="Las retenciones en la fuente de IVA efectuadas a nuestra favor no han sido compensadas con el impuesto causado, generando un saldo acumulado a favor del contribuyente sujeto a devolución de acuerdo con el Art. 69 de la Ley de Régimen Tributario Interno." />
                        </div>
                    </div>

                    <asp:Panel ID="pnlSolAlertaValidacion" runat="server" Visible="false" CssClass="aa-alert aa-alert-warn" style="margin-top:12px; margin-bottom:12px;">
                        <div style="display:flex; align-items:flex-start; gap:8px;">
                            <i class="fa fa-info-circle" style="margin-top:3px; color:#d97706; font-size:1.05rem;"></i>
                            <asp:Label ID="lblSolAlertaValidacion" runat="server" style="font-size:0.83rem; line-height:1.45; color:#92400e; font-weight:500;" />
                        </div>
                    </asp:Panel>

                    <div style="display:flex; justify-content:flex-end; gap:10px; align-items:center;">
                        <asp:Button ID="btnDescargarSolicitudOficialDocx" runat="server" Text="Descargar Solicitud Oficial SRI (.docx)" CssClass="aa-btn aa-btn-primary" OnClick="btnDescargarSolicitudOficialDocx_Click" />
                    </div>
                </div>

                <!-- ========================================================================================= -->
                <!-- BLOQUE 2: DOCUMENTOS PROBATORIOS Y REPORTES DE SOPORTE                                   -->
                <!-- ========================================================================================= -->
                <div style="background:#ffffff; border:1px solid #e2e8f0; border-radius:8px; padding:18px; margin-bottom:18px;">
                    <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:12px;">
                        <div>
                            <h3 style="font-size:0.95rem; font-weight:700; color:#1e293b; margin:0 0 4px 0;">
                                <i class="fa fa-folder-open-o" style="color:#0284c7; margin-right:6px;"></i> 2. Documentos Probatorios y Reportes de Soporte
                            </h3>
                            <p style="font-size:0.8rem; color:#64748b; margin:0;">
                                Generaci&oacute;n y descarga de los archivos de soporte cuantitativo y contable que respaldan la solicitud.
                            </p>
                        </div>
                        <div>
                            <asp:Button ID="btnGenerarPersistirArchivos" runat="server" Text="Generar y Persistir Archivos en el Servidor" CssClass="aa-btn aa-btn-secondary" OnClick="btnGenerarPersistirArchivos_Click" />
                        </div>
                    </div>

                    <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(280px, 1fr)); gap:14px;">
                        <!-- Reporte Consolidado 8 Hojas -->
                        <div style="border:1px solid #cbd5e1; border-radius:6px; padding:14px; background:#f8fafc; display:flex; flex-direction:column; justify-content:space-between;">
                            <div>
                                <div style="font-weight:700; font-size:0.88rem; color:#0f172a; margin-bottom:4px;">
                                    <i class="fa fa-file-excel-o" style="color:#16a34a; margin-right:4px;"></i> Reporte Consolidado Integral (8 Hojas)
                                </div>
                                <div style="font-size:0.78rem; color:#475569; margin-bottom:12px;">
                                    Libro Excel con Hoja 0 (Expediente) y las 8 hojas del modelo: Ingreso, Diferencias, An&aacute;lisis aut, Levantamiento, Resumen, Tablas, C&aacute;lculo real y Dec. Recalculada.
                                </div>
                            </div>
                            <asp:Button ID="btnDescargarReporteConsolidadoExcel" runat="server" Text="Descargar Excel (.xlsx)" CssClass="aa-btn aa-btn-primary" OnClick="btnDescargarReporteConsolidadoExcel_Click" />
                        </div>

                        <!-- Listado Retenciones Oficial SRI Excel -->
                        <div style="border:1px solid #cbd5e1; border-radius:6px; padding:14px; background:#f8fafc; display:flex; flex-direction:column; justify-content:space-between;">
                            <div>
                                <div style="font-weight:700; font-size:0.88rem; color:#0f172a; margin-bottom:4px;">
                                    <i class="fa fa-table" style="color:#0284c7; margin-right:4px;"></i> Listado Oficial Retenciones SRI (Excel)
                                </div>
                                <div style="font-size:0.78rem; color:#475569; margin-bottom:12px;">
                                    Medio magn&eacute;tico en formato oficial del SRI con comprobantes aprobados no caducados y hoja de control de comprobantes excluidos.
                                </div>
                            </div>
                            <asp:Button ID="btnDescargarListadoRetencionesExcel" runat="server" Text="Descargar Excel (.xlsx)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarListadoRetencionesExcel_Click" />
                        </div>

                        <!-- Listado Retenciones Oficial SRI CSV -->
                        <div style="border:1px solid #cbd5e1; border-radius:6px; padding:14px; background:#f8fafc; display:flex; flex-direction:column; justify-content:space-between;">
                            <div>
                                <div style="font-weight:700; font-size:0.88rem; color:#0f172a; margin-bottom:4px;">
                                    <i class="fa fa-file-text-o" style="color:#475569; margin-right:4px;"></i> Listado Retenciones Delimitado (CSV)
                                </div>
                                <div style="font-size:0.78rem; color:#475569; margin-bottom:12px;">
                                    Archivo CSV delimitado por punto y coma (;) en codificaci&oacute;n UTF-8 con BOM, listo para carga directa en el aplicativo DIMM / SRI.
                                </div>
                            </div>
                            <asp:Button ID="btnDescargarListadoRetencionesCsv" runat="server" Text="Descargar CSV (.csv)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarListadoRetencionesCsv_Click" />
                        </div>

                        <!-- Declaraciones Formulario 104 CSV -->
                        <div style="border:1px solid #cbd5e1; border-radius:6px; padding:14px; background:#f8fafc; display:flex; flex-direction:column; justify-content:space-between;">
                            <div>
                                <div style="font-weight:700; font-size:0.88rem; color:#0f172a; margin-bottom:4px;">
                                    <i class="fa fa-file-code-o" style="color:#0891b2; margin-right:4px;"></i> Declaraciones Formulario 104 (CSV)
                                </div>
                                <div style="font-size:0.78rem; color:#475569; margin-bottom:12px;">
                                    Consolidado cronol&oacute;gico de las declaraciones mensuales del Formulario 104 con casillas tributarias analizadas y codificaci&oacute;n UTF-8 con BOM.
                                </div>
                            </div>
                            <asp:Button ID="btnDescargarDeclaraciones104Csv" runat="server" Text="Descargar CSV (.csv)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarDeclaraciones104Csv_Click" />
                        </div>

                        <!-- Libros Mayores Contables Excel -->
                        <div style="border:1px solid #cbd5e1; border-radius:6px; padding:14px; background:#f8fafc; display:flex; flex-direction:column; justify-content:space-between;">
                            <div>
                                <div style="font-weight:700; font-size:0.88rem; color:#0f172a; margin-bottom:4px;">
                                    <i class="fa fa-book" style="color:#7c3aed; margin-right:4px;"></i> Libros Mayores Contables de IVA (Excel)
                                </div>
                                <div style="font-size:0.78rem; color:#475569; margin-bottom:12px;">
                                    Libro mayor de las 5 cuentas del IVA registradas para sustento de la conciliaci&oacute;n contable exigida en ventanilla del SRI.
                                </div>
                            </div>
                            <asp:Button ID="btnDescargarMayoresContablesExcel" runat="server" Text="Descargar Excel (.xlsx)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarMayoresContablesExcel_Click" />
                        </div>

                        <!-- Borrador Técnico Solicitud SRI -->
                        <div style="border:1px solid #cbd5e1; border-radius:6px; padding:14px; background:#f8fafc; display:flex; flex-direction:column; justify-content:space-between;">
                            <div>
                                <div style="font-weight:700; font-size:0.88rem; color:#0f172a; margin-bottom:4px;">
                                    <i class="fa fa-pencil-square-o" style="color:#d97706; margin-right:4px;"></i> Borrador T&eacute;cnico Solicitud
                                </div>
                                <div style="font-size:0.78rem; color:#475569; margin-bottom:12px;">
                                    Documento t&eacute;cnico interno para revisi&oacute;n del asesor con cuadros de contraste y casillas de liquidaci&oacute;n previa al tr&aacute;mite.
                                </div>
                            </div>
                            <asp:Button ID="btnDescargarBorradorSolicitudExcel" runat="server" Text="Descargar Borrador (.xlsx)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarBorradorSolicitudExcel_Click" />
                        </div>
                    </div>
                </div>

                <!-- ========================================================================================= -->
                <!-- BLOQUE 3: PREPARACI&Oacute;N DEL MEDIO MAGN&Eacute;TICO (CD) Y CARTA DE RESPONSABILIDAD CD  -->
                <!-- ========================================================================================= -->
                <div style="background:#ffffff; border:1px solid #e2e8f0; border-radius:8px; padding:18px; margin-bottom:18px;">
                    <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:12px;">
                        <div>
                            <h3 style="font-size:0.95rem; font-weight:700; color:#1e293b; margin:0 0 4px 0;">
                                <i class="fa fa-dot-circle-o" style="color:#0284c7; margin-right:6px;"></i> 3. Preparaci&oacute;n del Medio Magn&eacute;tico (CD) y Carta de Responsabilidad CD
                            </h3>
                            <p style="font-size:0.8rem; color:#64748b; margin:0;">
                                Inventario digital de los archivos del expediente que van al CD f&iacute;sico, con c&aacute;lculo real de hashes MD5 y emisi&oacute;n de la Carta CD seg&uacute;n Res. NAC-DGERCGC16-00000152.
                            </p>
                        </div>
                        <div>
                            <asp:Button ID="btnRecalcularMd5" runat="server" Text="Recalcular Hashes MD5" CssClass="aa-btn aa-btn-secondary" OnClick="btnRecalcularMd5_Click" />
                        </div>
                    </div>

                    <!-- Datos del Soporte Magnético (CD) -->
                    <div style="background:#f8fafc; border:1px solid #cbd5e1; border-radius:6px; padding:12px; margin-bottom:14px; display:grid; grid-template-columns:repeat(auto-fit, minmax(200px, 1fr)); gap:12px;">
                        <div>
                            <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Marca del CD/Medio:</label>
                            <asp:TextBox ID="txtCdMarca" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" Text="Maxell" />
                        </div>
                        <div>
                            <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">Tipo de Medio Magn&eacute;tico:</label>
                            <asp:TextBox ID="txtCdTipo" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" Text="CD-R" />
                        </div>
                        <div>
                            <label style="font-size:0.73rem; font-weight:600; color:#475569; display:block; margin-bottom:2px;">N&uacute;mero de Serie del CD (Grabado en el disco):</label>
                            <asp:TextBox ID="txtCdSerie" runat="server" CssClass="aa-input" style="width:100%; font-size:0.82rem;" placeholder="Ej: 140924 1234..." />
                        </div>
                    </div>

                    <!-- Tabla del Inventario Digital para el CD -->
                    <div class="aa-table-wrap" style="margin-bottom:14px;">
                        <table class="aa-excel-table">
                            <thead>
                                <tr>
                                    <th>Tipo de Documento</th>
                                    <th>Descripci&oacute;n</th>
                                    <th>Nombre del Archivo</th>
                                    <th>Formato</th>
                                    <th class="num">Tama&ntilde;o</th>
                                    <th style="font-family:monospace; text-align:center;">C&oacute;digo Hash MD5 (32 caracteres)</th>
                                    <th class="center">Estado F&iacute;sico</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptInventarioArchivosCd" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td style="font-weight:600;"><%# Eval("TipoDocumento") %></td>
                                            <td><%# Eval("Descripcion") %></td>
                                            <td style="font-family:monospace; font-size:0.78rem; font-weight:600; color:#0369a1;"><%# Eval("NombreArchivo") %></td>
                                            <td><span class="aa-badge aa-badge-info"><%# Eval("Formato") %></span></td>
                                            <td class="num"><%# Eval("TamanoBytes", "{0:N0} B") %></td>
                                            <td style="text-align:center;">
                                                <code style="font-size:0.74rem; background:#f1f5f9; padding:2px 6px; border-radius:4px; font-weight:600; color:#0f172a;"><%# Eval("HashMd5") %></code>
                                            </td>
                                            <td class="center">
                                                <span class='<%# (bool)Eval("ExisteFisicamente") ? "aa-badge aa-badge-success" : "aa-badge aa-badge-warn" %>'>
                                                    <%# (bool)Eval("ExisteFisicamente") ? "DISPONIBLE" : "PENDIENTE" %>
                                                </span>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>

                    <!-- Acciones del CD -->
                    <div style="display:flex; justify-content:flex-end; gap:12px; flex-wrap:wrap;">
                        <asp:Button ID="btnDescargarCartaCdDocx" runat="server" Text="Descargar Carta CD (.docx)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarCartaCdDocx_Click" />
                        <asp:Button ID="btnDescargarPaqueteZip" runat="server" Text="Descargar Paquete para Quemar CD (.zip)" CssClass="aa-btn aa-btn-primary" OnClick="btnDescargarPaqueteZip_Click" />
                    </div>
                </div>

                <!-- ========================================================================================= -->
                <!-- BLOQUE 4: CIERRE Y AUDITOR&Iacute;A DEL AN&Aacute;LISIS CON CONTINUIDAD A VENTAS           -->
                <!-- ========================================================================================= -->
                <div style="background:#ffffff; border:1px solid #e2e8f0; border-radius:8px; padding:18px;">
                    <h3 style="font-size:0.95rem; font-weight:700; color:#1e293b; margin:0 0 12px 0;">
                        <i class="fa fa-lock" style="color:#64748b; margin-right:6px;"></i> 4. Cierre y Auditor&iacute;a del Expediente de An&aacute;lisis
                    </h3>

                    <!-- Nota de Continuidad al Flujo Existente de Ventas Devoluciones -->
                    <div style="background:#eff6ff; border:1px solid #bfdbfe; border-radius:6px; padding:12px 16px; margin-bottom:14px; color:#1e40af; font-size:0.82rem; line-height:1.45;">
                        <strong><i class="fa fa-info-circle"></i> Continuidad del Tr&aacute;mite en Ventas Devoluciones:</strong>
                        <p style="margin:4px 0 0 0;">
                            El An&aacute;lisis de Arrastre de IVA concluye la cuantificaci&oacute;n metodol&oacute;gica y la conformaci&oacute;n documental probatoria. Al cerrar este an&aacute;lisis, contin&uacute;e el tr&aacute;mite desde la bandeja principal de <strong>Ventas Devoluciones</strong>. En dicha etapa posterior ya existen las funcionalidades para radicar ante el SRI, registrar el n&uacute;mero de tr&aacute;mite f&iacute;sico oficial, fecha de recepci&oacute;n y seguimiento de resoluciones tributarias.
                        </p>
                    </div>

                    <!-- Si está abierto -->
                    <asp:Panel ID="pnlExpedienteAbierto" runat="server">
                        <p style="font-size:0.8rem; color:#475569; margin-bottom:12px;">
                            El cierre congela el an&aacute;lisis de arrastre, registra trazabilidad con hash de control SHA-256 y marca la orden como sellada para entrega final.
                        </p>
                        <div style="display:flex; flex-direction:column; gap:10px; max-width:650px;">
                            <div>
                                <label style="font-size:0.75rem; font-weight:700; color:#475569; text-transform:uppercase;">Observaciones de Cierre (Opcional):</label>
                                <asp:TextBox ID="txtObservacionesCierre" runat="server" CssClass="aa-input" style="width:100%; height:60px;" TextMode="MultiLine" placeholder="Ej: Análisis validado con cliente, listo para ingreso formal ante el SRI..." />
                            </div>
                            <div>
                                <asp:Button ID="btnCerrarExpediente" runat="server" Text="Cerrar Expediente de An&aacute;lisis" CssClass="aa-btn aa-btn-primary" OnClick="btnCerrarExpediente_Click" OnClientClick="return confirm('&iquest;Est&aacute; seguro de cerrar el expediente de an&aacute;lisis de arrastre? Se registrar&aacute; la trazabilidad completa en la orden.');" />
                            </div>
                        </div>
                    </asp:Panel>

                    <!-- Si está cerrado -->
                    <asp:Panel ID="pnlExpedienteCerrado" runat="server" Visible="false">
                        <div class="aa-alert aa-alert-info" style="display:block; margin-bottom:14px;">
                            <div style="font-weight:700; margin-bottom:6px;"><i class="fa fa-check-circle" style="color:#16a34a;"></i> Este expediente se encuentra CERRADO.</div>
                            <div style="font-size:0.8rem; color:#334155; line-height:1.5;">
                                <strong>Fecha de Cierre:</strong> <asp:Label ID="lblFechaCierreExp" runat="server" /><br />
                                <strong>Usuario:</strong> <asp:Label ID="lblUsuarioCierreExp" runat="server" /><br />
                                <strong>Observaciones:</strong> <asp:Label ID="lblObservacionesCierreExp" runat="server" /><br />
                                <strong>Hash de Control Consolidado:</strong> <code style="font-size:0.75rem; background:#e2e8f0; padding:2px 6px; border-radius:4px;"><asp:Label ID="lblHashControlCierreExp" runat="server" /></code>
                            </div>
                        </div>

                        <div style="margin-top:14px; max-width:650px;">
                            <label style="font-size:0.75rem; font-weight:700; color:#475569; text-transform:uppercase;">Motivo de Reapertura (Requerido):</label>
                            <asp:TextBox ID="txtObservacionesReapertura" runat="server" CssClass="aa-input" style="width:100%; height:60px;" TextMode="MultiLine" placeholder="Especifique el motivo para reabrir el expediente..." />
                            <div style="margin-top:10px;">
                                <asp:Button ID="btnReabrirExpediente" runat="server" Text="Reabrir Expediente de An&aacute;lisis" CssClass="aa-btn aa-btn-secondary" OnClick="btnReabrirExpediente_Click" OnClientClick="return confirm('&iquest;Est&aacute; seguro de reabrir el expediente? Se registrar&aacute; la reapertura en el historial de auditor&iacute;a.');" />
                            </div>
                        </div>
                    </asp:Panel>
                </div>
            </asp:Panel>

        </asp:Panel>
    </div>

    <script type="text/javascript">
        var _cambiosMatriz = {};
        var _guardandoMatriz = false;

        function contarCambiosPendientesMatriz() {
            if (typeof _cambiosMatriz === 'undefined' || !_cambiosMatriz) return 0;
            var cnt = 0;
            for (var per in _cambiosMatriz) {
                if (_cambiosMatriz.hasOwnProperty(per) && _cambiosMatriz[per]) {
                    cnt += Object.keys(_cambiosMatriz[per]).length;
                }
            }
            return cnt;
        }

        function verificarCambiosPendientesMatriz() {
            try {
                var cantidad = contarCambiosPendientesMatriz();
                if (cantidad > 0) {
                    var msg = 'Tiene ' + cantidad + ' modificación(es) manual(es) pendiente(s) de guardar en la matriz de la Hoja 1.\n\n' +
                              '• Presione ACEPTAR para descartar las modificaciones y cambiar de pestaña.\n' +
                              '• Presione CANCELAR para permanecer en esta hoja y guardar sus cambios con "Guardar Modificaciones de Matriz".\n\n' +
                              '¿Desea descartar los cambios no guardados y cambiar de pestaña?';
                    var descartar = confirm(msg);
                    if (descartar) {
                        _cambiosMatriz = {};
                        var hf = document.getElementById('<%= hfCambiosManualesIngreso.ClientID %>');
                        if (hf) hf.value = '';
                        return true;
                    } else {
                        return false;
                    }
                }
                return true;
            } catch (e) {
                return true;
            }
        }

        function parseMonto(txt) {
            if (txt === null || txt === undefined) return 0;
            var s = txt.toString().replace(/[\$\s]/g, "").trim();
            if (!s) return 0;
            var hasDot = s.indexOf('.') !== -1;
            var hasComma = s.indexOf(',') !== -1;
            if (hasDot && hasComma) {
                if (s.lastIndexOf(',') > s.lastIndexOf('.')) {
                    s = s.replace(/\./g, "").replace(',', '.');
                } else {
                    s = s.replace(/,/g, "");
                }
            } else if (hasComma) {
                s = s.replace(',', '.');
            }
            var val = parseFloat(s);
            return isNaN(val) ? 0 : val;
        }

        function registrarCambioMatriz(input) {
            if (!input) return;
            var periodo = input.getAttribute("data-periodo");
            var casilla = input.getAttribute("data-casilla");
            var val = parseMonto(input.value);
            var origStr = input.getAttribute("data-orig-val");
            var valOrig = origStr !== null ? parseMonto(origStr) : null;

            if (!_cambiosMatriz[periodo]) _cambiosMatriz[periodo] = {};

            if (valOrig !== null && Math.abs(val - valOrig) < 0.0001) {
                delete _cambiosMatriz[periodo][casilla];
                if (Object.keys(_cambiosMatriz[periodo]).length === 0) {
                    delete _cambiosMatriz[periodo];
                }
                input.classList.remove("aa-cell-modificada");
                input.removeAttribute("title");
            } else {
                _cambiosMatriz[periodo][casilla] = val;
                input.classList.add("aa-cell-modificada");
                input.setAttribute("title", "Modificado manualmente: " + val.toFixed(2) + " (Original SRI: " + (valOrig !== null ? valOrig.toFixed(2) : "-") + ")");
            }

            // Actualizar campo oculto para el servidor
            var hf = document.getElementById('<%= hfCambiosManualesIngreso.ClientID %>');
            if (hf) {
                hf.value = JSON.stringify(_cambiosMatriz);
            }

            // Recalcular en vivo totales dependientes de ese mes
            recalcularTotalesMesEnCliente(periodo);

            var lblMsg = document.getElementById('<%= lblMensajeMatrizIngreso.ClientID %>');
            var pnlMsg = document.getElementById('<%= pnlMensajeMatrizIngreso.ClientID %>');
            if (lblMsg) {
                if (Object.keys(_cambiosMatriz).length > 0) {
                    lblMsg.innerHTML = 'Hay modificaciones pendientes de guardar. Presione <strong>"Guardar Modificaciones de Matriz"</strong> para persistir.';
                    if (pnlMsg) {
                        pnlMsg.style.display = 'flex';
                        pnlMsg.style.background = '#fffbeb';
                        pnlMsg.style.border = '1px solid #fde68a';
                        pnlMsg.style.color = '#92400e';
                    }
                }
            }
        }

        function prepararGuardadoMatriz(btn) {
            // Cosechar todos los inputs editables para garantizar que no queden valores sin capturar
            var inputs = document.querySelectorAll('input.aa-cell-input');
            for (var i = 0; i < inputs.length; i++) {
                var inp = inputs[i];
                var periodo = inp.getAttribute("data-periodo");
                var casilla = inp.getAttribute("data-casilla");
                if (!periodo || !casilla) continue;
                var val = parseMonto(inp.value);
                var origStr = inp.getAttribute("data-orig-val");
                var valOrig = origStr !== null ? parseMonto(origStr) : null;
                if (valOrig !== null && Math.abs(val - valOrig) >= 0.0001) {
                    if (!_cambiosMatriz[periodo]) _cambiosMatriz[periodo] = {};
                    _cambiosMatriz[periodo][casilla] = val;
                }
            }

            var hf = document.getElementById('<%= hfCambiosManualesIngreso.ClientID %>');
            if (hf) {
                hf.value = JSON.stringify(_cambiosMatriz);
            }

            if (btn && btn.getAttribute('data-saving') !== '1') {
                btn.setAttribute('data-saving', '1');
                _guardandoMatriz = true;
            }
            return true;
        }

        function confirmarRestauracionSri() {
            return confirm('¿Está seguro de restaurar todas las casillas a los valores oficiales del Formulario 104 declarados ante el SRI? Se restablecerán las casillas modificadas manualmente.');
        }

        function obtenerValInput(periodo, casilla) {
            var el = document.querySelector('input[data-periodo="' + periodo + '"][data-casilla="' + casilla + '"]');
            if (!el) {
                var lbl = document.getElementById('lbl_' + casilla + '_' + periodo);
                if (lbl) {
                    return parseMonto(lbl.innerText);
                }
                return 0;
            }
            return parseMonto(el.value);
        }

        function setValEtiqueta(periodo, casilla, valor, decimales) {
            var dec = (typeof decimales !== 'undefined') ? decimales : 2;
            var lbl = document.getElementById('lbl_' + casilla + '_' + periodo);
            if (lbl) {
                lbl.innerText = valor.toLocaleString('en-US', { minimumFractionDigits: dec, maximumFractionDigits: dec });
            }
        }

        function recalcularTotalesMesEnCliente(periodo) {
            // 1. Totales Ventas
            var v411 = obtenerValInput(periodo, '411');
            var v412 = obtenerValInput(periodo, '412');
            var v413 = obtenerValInput(periodo, '413');
            var v415 = obtenerValInput(periodo, '415');
            var v417 = obtenerValInput(periodo, '417');
            var v418 = obtenerValInput(periodo, '418');
            var totVentas419 = v411 + v412 + v413 + v415 + v417 + v418;
            setValEtiqueta(periodo, '419', totVentas419);

            var v421 = obtenerValInput(periodo, '421');
            var v422 = obtenerValInput(periodo, '422');
            var totImpVentas429 = v421 + v422;
            setValEtiqueta(periodo, '429', totImpVentas429);

            // 2. Liquidación
            var v482 = totImpVentas429 > 0 ? totImpVentas429 : obtenerValInput(periodo, '482');
            setValEtiqueta(periodo, '482', v482);
            setValEtiqueta(periodo, '484', v482);

            var v483 = obtenerValInput(periodo, '483');
            var totLiq499 = v483 + v482;
            setValEtiqueta(periodo, '499', totLiq499);

            // 3. Adquisiciones
            var v510 = obtenerValInput(periodo, '510');
            var v511 = obtenerValInput(periodo, '511');
            var v533 = obtenerValInput(periodo, '533');
            var v512 = obtenerValInput(periodo, '512');
            var v513 = obtenerValInput(periodo, '513');
            var v514 = obtenerValInput(periodo, '514');
            var v515 = obtenerValInput(periodo, '515');
            var v516 = obtenerValInput(periodo, '516');
            var v517 = obtenerValInput(periodo, '517');
            var v518 = obtenerValInput(periodo, '518');
            var totCompras519 = v510 + v511 + v533 + v512 + v513 + v514 + v515 + v516 + v517 + v518;
            setValEtiqueta(periodo, '519', totCompras519);

            var v520 = obtenerValInput(periodo, '520');
            var v521 = obtenerValInput(periodo, '521');
            var v534 = obtenerValInput(periodo, '534');
            var v522 = obtenerValInput(periodo, '522');
            var v523 = obtenerValInput(periodo, '523');
            var v524 = obtenerValInput(periodo, '524');
            var v525 = obtenerValInput(periodo, '525');
            var v526 = obtenerValInput(periodo, '526');
            var v527 = obtenerValInput(periodo, '527');
            var totImpCompras529 = v520 + v521 + v534 + v522 + v523 + v524 + v525 + v526 - v527;
            setValEtiqueta(periodo, '529', totImpCompras529);

            // 4. Factor y Crédito
            var factor563 = 1.0;
            if (totVentas419 > 0) {
                factor563 = (v411 + v412 + v415 + v417 + v418) / totVentas419;
            }
            setValEtiqueta(periodo, '563', factor563, 4);

            var credito564 = Math.round(totImpCompras529 * factor563 * 100) / 100;
            setValEtiqueta(periodo, '564', credito564);

            // 5. Resumen Impositivo
            var impCausado601 = 0;
            var credMes602 = 0;
            if (totLiq499 > credito564) {
                impCausado601 = totLiq499 - credito564;
            } else {
                credMes602 = credito564 - totLiq499;
            }
            setValEtiqueta(periodo, '601', impCausado601);
            setValEtiqueta(periodo, '602', credMes602);
        }

        function validarTamanoLoteArchivos() {
            var fu = document.getElementById('<%= fuFormulario104.ClientID %>');
            if (!fu || !fu.files || fu.files.length === 0) return true;
            var totalBytes = 0;
            for (var i = 0; i < fu.files.length; i++) {
                totalBytes += fu.files[i].size;
            }
            if (totalBytes > 10 * 1024 * 1024) {
                var mb = (totalBytes / (1024 * 1024)).toFixed(2);
                alert('El lote de archivos seleccionado suma ' + mb + ' MB, lo que excede el límite máximo de 10 MB por lote. Por favor cargue los archivos en bloques menores (ej. 12 meses por carga).');
                return false;
            }
            return true;
        }

        function confirmarIncorporacion(btn) {
            if (!btn) return true;
            if (btn.getAttribute('data-submitting') === '1') return false;
            btn.setAttribute('data-submitting', '1');
            btn.value = 'Incorporando a la Matriz...';
            btn.style.opacity = '0.7';
            btn.style.pointerEvents = 'none';
            return true;
        }

        function cambiarModoVisualizacionDiferencias(modo) {
            var tabla = document.getElementById('tblMatrizDiferenciasHorizontal');
            if (!tabla) return;
            var esResumen = (modo === 'resumen');
            var colsDec = tabla.querySelectorAll('.aa-dif-col-dec');
            var colsRec = tabla.querySelectorAll('.aa-dif-col-rec');
            var thsMes = tabla.querySelectorAll('.aa-dif-th-mes');
            var tdsSub = tabla.querySelectorAll('.aa-dif-td-sub');

            for (var i = 0; i < colsDec.length; i++) {
                colsDec[i].style.display = esResumen ? 'none' : '';
            }
            for (var i = 0; i < colsRec.length; i++) {
                colsRec[i].style.display = esResumen ? 'none' : '';
            }
            for (var i = 0; i < thsMes.length; i++) {
                thsMes[i].colSpan = esResumen ? 1 : 3;
            }
            for (var i = 0; i < tdsSub.length; i++) {
                var baseCols = parseInt(tdsSub[i].getAttribute('data-meses') || '1', 10);
                tdsSub[i].colSpan = esResumen ? baseCols : (baseCols * 3);
            }
        }

        (function initKeepAlive() {
            var keepAliveInterval = 3 * 60 * 1000;
            function pingSession() {
                var url = window.location.pathname + '?accion=keepalive&_t=' + new Date().getTime();
                fetch(url, { method: 'GET', credentials: 'same-origin' })
                    .then(function (res) { return res.json(); })
                    .then(function (data) {
                        if (!data || !data.ok) {
                            var aviso = document.getElementById('aaSessionWarning');
                            if (!aviso) {
                                aviso = document.createElement('div');
                                aviso.id = 'aaSessionWarning';
                                aviso.style.cssText = 'position:fixed;bottom:16px;right:16px;background:#fff1f2;border:1px solid #fecdd3;color:#9f1239;padding:12px 18px;border-radius:8px;font-size:12px;font-weight:700;box-shadow:0 10px 15px -3px rgba(0,0,0,0.1);z-index:99999;';
                                aviso.innerHTML = '⚠️ Atención: Su sesión ha expirado en segundo plano. Los datos validados en pantalla se conservan, pero confirme o guarde su trabajo para sincronizar con el servidor.';
                                document.body.appendChild(aviso);
                            }
                        }
                    })
                    .catch(function (err) { });
            }
            setInterval(pingSession, keepAliveInterval);
        })();

        // Soporte de desplazamiento horizontal para Hoja 3 (Shift + rueda del ratón y touch)
        (function initHoja3ScrollSupport() {
            function bindScrollContainers() {
                var containers = document.querySelectorAll('.aa-matriz-scroll-hoja3');
                for (var i = 0; i < containers.length; i++) {
                    (function (c) {
                        if (c.getAttribute('data-scroll-bound') === '1') return;
                        c.setAttribute('data-scroll-bound', '1');
                        c.addEventListener('wheel', function (e) {
                            if (e.shiftKey) {
                                c.scrollLeft += e.deltaY;
                                e.preventDefault();
                            } else if (Math.abs(e.deltaX) === 0 && Math.abs(e.deltaY) > 0 && c.scrollWidth > c.clientWidth) {
                                if (e.altKey || e.ctrlKey) return;
                                c.scrollLeft += e.deltaY;
                                e.preventDefault();
                            }
                        }, { passive: false });
                    })(containers[i]);
                }
            }
            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', bindScrollContainers);
            } else {
                bindScrollContainers();
            }
            if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(bindScrollContainers);
            }
        })();

        (function () {
            if (!window._colaArchivosPorMes) window._colaArchivosPorMes = {};

            function actualizarVistaColaMes(periodo) {
                var lista = window._colaArchivosPorMes[periodo] || [];
                var badge = document.querySelector('.aa-mes-cola-badge[data-periodo="' + periodo + '"]');
                if (badge) badge.textContent = lista.length + ' en cola';

                var cont = document.querySelector('.aa-mes-cola-list[data-periodo="' + periodo + '"]');
                if (!cont) return;
                if (lista.length === 0) {
                    cont.innerHTML = '<span style="color:#94a3b8;">Sin archivos seleccionados en espera.</span>';
                    return;
                }
                var html = '<ul style="margin:4px 0 0 0; padding:0; list-style:none; display:flex; flex-direction:column; gap:4px;">';
                for (var i = 0; i < lista.length; i++) {
                    var f = lista[i];
                    var kb = Math.max(1, Math.round((f.size || 0) / 1024));
                    var safeName = String(f.name || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
                    html += '<li style="display:flex; justify-content:space-between; align-items:center; background:#f1f5f9; padding:4px 8px; border-radius:4px;">' +
                        '<span><i class="fa fa-file-o"></i> ' + safeName + ' <small style="color:#64748b;">(' + kb + ' KB)</small></span>' +
                        '<button type="button" onclick="retirarArchivoColaMensual(\'' + periodo + '\',' + i + ');" style="border:none; background:transparent; color:#be123c; font-weight:700; cursor:pointer;">&times; Retirar</button>' +
                        '</li>';
                }
                html += '</ul>';
                cont.innerHTML = html;
            }

            window.agregarArchivosAColaMensual = function (input) {
                var periodo = input.getAttribute('data-periodo');
                if (!periodo || !input.files || input.files.length === 0) return;
                if (!window._colaArchivosPorMes[periodo]) window._colaArchivosPorMes[periodo] = [];
                var cola = window._colaArchivosPorMes[periodo];
                for (var i = 0; i < input.files.length; i++) {
                    var f = input.files[i];
                    var existe = cola.some(function (x) { return x.name === f.name && x.size === f.size && x.lastModified === f.lastModified; });
                    if (!existe) cola.push(f);
                }
                input.value = '';
                actualizarVistaColaMes(periodo);
            };

            window.retirarArchivoColaMensual = function (periodo, idx) {
                var cola = window._colaArchivosPorMes[periodo];
                if (!cola) return;
                cola.splice(idx, 1);
                actualizarVistaColaMes(periodo);
            };

            window.limpiarColaMensual = function (btn) {
                var el = btn && btn.getAttribute ? btn : null;
                var periodo = el ? (el.getAttribute('data-periodo') || (el.closest && el.closest('[data-periodo]') ? el.closest('[data-periodo]').getAttribute('data-periodo') : '')) : '';
                if (!periodo) return;
                window._colaArchivosPorMes[periodo] = [];
                var fileInput = document.querySelector('.aa-mes-file-input[data-periodo="' + periodo + '"]');
                if (fileInput) {
                    try { fileInput.value = ''; } catch (e) {}
                }
                actualizarVistaColaMes(periodo);
                var hdnPeriodo = document.getElementById('<%= hdnPeriodoVaciarCola.ClientID %>');
                var btnVaciar = document.getElementById('<%= btnVaciarColaMensual.ClientID %>');
                if (hdnPeriodo && btnVaciar) {
                    if (typeof window.prepararEnvioHoja4 === 'function') window.prepararEnvioHoja4();
                    hdnPeriodo.value = periodo;
                    btnVaciar.click();
                }
            };

            function enviarArchivosCola(periodos) {
                var dt = new DataTransfer();
                var mapa = [];
                for (var p = 0; p < periodos.length; p++) {
                    var per = periodos[p];
                    var cola = window._colaArchivosPorMes[per] || [];
                    for (var i = 0; i < cola.length; i++) {
                        dt.items.add(cola[i]);
                        mapa.push(cola[i].name + '|' + per);
                    }
                }
                if (dt.files.length === 0) {
                    alert('Seleccione al menos un archivo XML, ZIP o PDF antes de incorporar.');
                    return;
                }
                window.prepararEnvioHoja4();
                var bridge = document.getElementById('<%= fuCargaMensualBridge.ClientID %>');
                var hdn = document.getElementById('<%= hdnMapaCargaMensual.ClientID %>');
                var btnPost = document.getElementById('<%= btnProcesarCargaMensual.ClientID %>');
                if (!bridge || !hdn || !btnPost) return;
                bridge.files = dt.files;
                hdn.value = mapa.join('\n');
                btnPost.click();
            }

            window.procesarCargaMensualMes = function (btn) {
                enviarArchivosCola([btn.getAttribute('data-periodo')]);
            };

            window.procesarCargaMensualTodos = function () {
                enviarArchivosCola(Object.keys(window._colaArchivosPorMes || {}));
            };

            window.refrescarTodasColasMensuales = function () {
                var badges = document.querySelectorAll('.aa-mes-cola-badge[data-periodo]');
                for (var i = 0; i < badges.length; i++) {
                    actualizarVistaColaMes(badges[i].getAttribute('data-periodo'));
                }
            };
        })();

        // ====================================================================
        // PRESERVACIÓN DE DESPLAZAMIENTO Y ACORDEONES + SELECCIÓN 3 NIVELES (HOJA 4)
        // ====================================================================
        (function () {
            var keySuffix = window.location.search || window.location.pathname;
            var SK_SCROLL = 'aa_scroll41_' + keySuffix;
            var SK_MESES = 'aa_meses41_' + keySuffix;

            function obtenerContenedoresScroll() {
                var list = [];
                var sels = ['.app-content', '.app-workspace', 'main', '.main-content'];
                for (var i = 0; i < sels.length; i++) {
                    var els = document.querySelectorAll(sels[i]);
                    for (var j = 0; j < els.length; j++) {
                        if (els[j].scrollHeight > els[j].clientHeight + 2) list.push(els[j]);
                    }
                }
                return list;
            }

            function capturarScrollActual() {
                var yWin = window.pageYOffset || document.documentElement.scrollTop || document.body.scrollTop || 0;
                var contenedores = obtenerContenedoresScroll().map(function (c, idx) { return { idx: idx, top: c.scrollTop || 0 }; });
                return { win: yWin, cont: contenedores, ts: Date.now() };
            }

            function capturarMesesAbiertos() {
                var bloques = document.querySelectorAll('#divSeccionRetenciones41 details.aa-mayor-mes-bloque[data-periodo]');
                var abiertos = [];
                for (var i = 0; i < bloques.length; i++) {
                    if (bloques[i].open) abiertos.push(bloques[i].getAttribute('data-periodo'));
                }
                return abiertos;
            }

            window.guardarEstadoScroll41 = function () {
                if (!document.getElementById('divSeccionRetenciones41')) return;
                try {
                    var s = capturarScrollActual();
                    sessionStorage.setItem(SK_SCROLL, JSON.stringify(s));
                    var hScroll = document.getElementById('<%= hdnScrollPos41.ClientID %>');
                    if (hScroll) hScroll.value = String(Math.round(s.win || 0));

                    var meses = capturarMesesAbiertos();
                    sessionStorage.setItem(SK_MESES, JSON.stringify(meses));
                    var hMeses = document.getElementById('<%= hdnMesesAbiertos41.ClientID %>');
                    if (hMeses) hMeses.value = meses.join(',');
                } catch (e) { }
            };

            window.prepararEnvioHoja4 = function () {
                window.sincronizarSeleccionHidden41();
                window.guardarEstadoScroll41();
            };

            function aplicarRestauracionScrollYMeses() {
                if (!document.getElementById('divSeccionRetenciones41')) return;
                try {
                    var hMeses = document.getElementById('<%= hdnMesesAbiertos41.ClientID %>');
                    if (hMeses) {
                        var setM = {};
                        (hMeses.value || '').split(',').forEach(function (k) { if (k) setM[k] = true; });
                        sessionStorage.setItem(SK_MESES, JSON.stringify(Object.keys(setM)));
                        var bloques = document.querySelectorAll('#divSeccionRetenciones41 details.aa-mayor-mes-bloque[data-periodo]');
                        for (var i = 0; i < bloques.length; i++) {
                            var per = bloques[i].getAttribute('data-periodo');
                            if (per) bloques[i].open = !!setM[per];
                        }
                    }

                    var rawS = sessionStorage.getItem(SK_SCROLL);
                    if (rawS) {
                        var obj = JSON.parse(rawS);
                        if (obj && (Date.now() - (obj.ts || 0)) < 120000) {
                            var restoreFn = function () {
                                if (typeof obj.win === 'number' && obj.win > 0) window.scrollTo(0, obj.win);
                                if (Array.isArray(obj.cont)) {
                                    var curConts = obtenerContenedoresScroll();
                                    obj.cont.forEach(function (item) {
                                        if (curConts[item.idx] && item.top > 0) curConts[item.idx].scrollTop = item.top;
                                    });
                                }
                            };
                            restoreFn();
                            if (window.requestAnimationFrame) {
                                window.requestAnimationFrame(function () { restoreFn(); setTimeout(restoreFn, 40); });
                            } else {
                                setTimeout(restoreFn, 40);
                            }
                        }
                    }
                } catch (e) { }
            }

            document.addEventListener('toggle', function (ev) {
                var t = ev && ev.target;
                if (t && t.classList && t.classList.contains('aa-mayor-mes-bloque')) {
                    window.guardarEstadoScroll41();
                }
            }, true);

            document.addEventListener('submit', function () {
                window.prepararEnvioHoja4();
            }, true);

            if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                var prm = Sys.WebForms.PageRequestManager.getInstance();
                prm.add_beginRequest(function () {
                    window.prepararEnvioHoja4();
                });
                prm.add_endRequest(function () {
                    if (window.ejecutarLimpiezaYReengancheHoja4) window.ejecutarLimpiezaYReengancheHoja4();
                    if (window.refrescarTodasColasMensuales) window.refrescarTodasColasMensuales();
                    window.restaurarSeleccionesDesdeHidden41();
                    window.sincronizarTodosContadores41();
                    aplicarRestauracionScrollYMeses();
                });
            }

            function onDomReadyHoja4() {
                if (window.ejecutarLimpiezaYReengancheHoja4) window.ejecutarLimpiezaYReengancheHoja4();
                if (window.refrescarTodasColasMensuales) window.refrescarTodasColasMensuales();
                window.sincronizarTodosContadores41();
                aplicarRestauracionScrollYMeses();
            }

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', onDomReadyHoja4);
            } else {
                onDomReadyHoja4();
            }
        })();

        function obtenerBloqueMes(el) {
            return el ? el.closest('.aa-mayor-mes-bloque') : null;
        }

        window.sincronizarSeleccionHidden41 = function () {
            var hdn = document.getElementById('<%= hdnIdsSeleccionados41.ClientID %>');
            if (!hdn) return;
            var celdas = document.querySelectorAll('#divSeccionRetenciones41 td.aa-chk-cell');
            var ids = [];
            for (var i = 0; i < celdas.length; i++) {
                var chk = celdas[i].querySelector('input[type="checkbox"]');
                var cid = celdas[i].getAttribute('data-comp-id');
                if (chk && chk.checked && cid) ids.push(cid);
            }
            hdn.value = ids.join(',');
        };

        window.restaurarSeleccionesDesdeHidden41 = function () {
            var hdn = document.getElementById('<%= hdnIdsSeleccionados41.ClientID %>');
            if (!hdn) return;
            var setIds = {};
            (hdn.value || '').split(',').forEach(function (v) { if (v && v.trim()) setIds[v.trim()] = true; });
            var celdas = document.querySelectorAll('#divSeccionRetenciones41 td.aa-chk-cell');
            for (var i = 0; i < celdas.length; i++) {
                var cid = celdas[i].getAttribute('data-comp-id');
                var est = (celdas[i].getAttribute('data-estado') || '').toUpperCase();
                var chk = celdas[i].querySelector('input[type="checkbox"]');
                if (!chk) continue;
                if (est === 'APROBADO' || est === 'RECHAZADO') {
                    chk.checked = false;
                    continue;
                }
                chk.checked = !!(cid && setIds[cid]);
            }
        };

        function actualizarContadoresMes(bloque) {
            if (!bloque) return;
            var celdas = bloque.querySelectorAll('td.aa-chk-cell');
            var totalImportados = celdas.length;
            var totalPendientes = 0;
            var totalRespaldo = 0;
            var selTotal = 0;
            var selValidos = 0;
            var totalAprobables = 0;
            var aprobablesMarcados = 0;
            for (var i = 0; i < celdas.length; i++) {
                var td = celdas[i];
                var chk = td.querySelector('input[type="checkbox"]');
                var est = (td.getAttribute('data-estado') || '').toUpperCase();
                var tieneResp = td.getAttribute('data-respaldo') === '1';
                var esAprobable = td.getAttribute('data-aprobable') === '1';
                if (est !== 'APROBADO' && est !== 'RECHAZADO') totalPendientes++;
                if (tieneResp) totalRespaldo++;
                if (esAprobable) totalAprobables++;
                if (chk && chk.checked) {
                    selTotal++;
                    if (esAprobable) {
                        selValidos++;
                        aprobablesMarcados++;
                    }
                }
            }
            var lblImp = bloque.querySelector('.aa-imp-count');
            var lblPend = bloque.querySelector('.aa-pend-count');
            var lblResp = bloque.querySelector('.aa-resp-count');
            var lblAprob = bloque.querySelector('.aa-aprobables-count');
            var lblSel = bloque.querySelector('.aa-sel-count');
            var lblVal = bloque.querySelector('.aa-sel-validos-count');
            if (lblImp) lblImp.textContent = totalImportados;
            if (lblPend) lblPend.textContent = totalPendientes;
            if (lblResp) lblResp.textContent = totalRespaldo;
            if (lblAprob) lblAprob.textContent = totalAprobables;
            if (lblSel) lblSel.textContent = selTotal;
            if (lblVal) lblVal.textContent = selValidos;

            var masters = bloque.querySelectorAll('.aa-chk-all-mes');
            for (var m = 0; m < masters.length; m++) {
                masters[m].checked = (totalAprobables > 0 && aprobablesMarcados === totalAprobables);
                masters[m].indeterminate = (aprobablesMarcados > 0 && aprobablesMarcados < totalAprobables);
            }
        }

        window.sincronizarTodosContadores41 = function () {
            var bloques = document.querySelectorAll('#divSeccionRetenciones41 details.aa-mayor-mes-bloque');
            for (var b = 0; b < bloques.length; b++) {
                actualizarContadoresMes(bloques[b]);
            }

            var celdas = document.querySelectorAll('#divSeccionRetenciones41 td.aa-chk-cell');
            var totImp = celdas.length, totPend = 0, totResp = 0, totSel = 0, totEleg = 0, totVal = 0, elegMarcados = 0;
            for (var i = 0; i < celdas.length; i++) {
                var td = celdas[i];
                var chk = td.querySelector('input[type="checkbox"]');
                var est = (td.getAttribute('data-estado') || '').toUpperCase();
                var resp = td.getAttribute('data-respaldo') === '1';
                var aprob = td.getAttribute('data-aprobable') === '1';
                if (est !== 'APROBADO' && est !== 'RECHAZADO') totPend++;
                if (resp) totResp++;
                if (aprob) totEleg++;
                if (chk && chk.checked) {
                    totSel++;
                    if (aprob) { totVal++; elegMarcados++; }
                }
            }
            var eImp = document.getElementById('lblGlobalImportados41');
            var ePend = document.getElementById('lblGlobalPendientes41');
            var eResp = document.getElementById('lblGlobalRespaldo41');
            var eSel = document.getElementById('lblGlobalSel41');
            var eEleg = document.getElementById('lblGlobalElegibles41');
            var eVal = document.getElementById('lblGlobalValidos41');
            if (eImp) eImp.textContent = totImp;
            if (ePend) ePend.textContent = totPend;
            if (eResp) eResp.textContent = totResp;
            if (eSel) eSel.textContent = totSel;
            if (eEleg) eEleg.textContent = totEleg;
            if (eVal) eVal.textContent = totVal;

            var gChk = document.getElementById('chkSeleccionarGlobal41');
            if (gChk) {
                gChk.checked = (totEleg > 0 && elegMarcados === totEleg);
                gChk.indeterminate = (elegMarcados > 0 && elegMarcados < totEleg);
            }
            window.sincronizarSeleccionHidden41();
        };

        function actualizarContadoresMesDesdeEl(el) {
            actualizarContadoresMes(obtenerBloqueMes(el));
            window.sincronizarTodosContadores41();
        }

        function mostrarAvisoSeleccion41(mensaje) {
            var lbl = document.getElementById('<%= lblMensajeRevisionTabla.ClientID %>')
                || document.getElementById('<%= lblMensajeRevisionComprobantes.ClientID %>');
            if (lbl) {
                lbl.textContent = mensaje;
                lbl.style.color = '#b45309';
            }
        }

        function togglePendientesMes(chkAll) {
            if (!chkAll) return;
            var clavePeriodo = chkAll.getAttribute('data-periodo') || '';
            var bloque = (clavePeriodo
                ? document.querySelector('#divSeccionRetenciones41 details.aa-mayor-mes-bloque[data-periodo="' + clavePeriodo + '"]')
                : null) || obtenerBloqueMes(chkAll);
            if (!bloque) return;
            var marcar = !!chkAll.checked;
            var celdas = bloque.querySelectorAll('td.aa-chk-cell');
            var totalMes = 0, pendientesMes = 0, elegiblesMes = 0;
            for (var i = 0; i < celdas.length; i++) {
                var td = celdas[i];
                var tdPer = td.getAttribute('data-periodo') || '';
                if (clavePeriodo && tdPer && tdPer !== clavePeriodo) continue;
                var chk = td.querySelector('input[type="checkbox"]');
                if (!chk) continue;
                totalMes++;
                var est = (td.getAttribute('data-estado') || '').toUpperCase();
                if (est !== 'APROBADO' && est !== 'RECHAZADO') pendientesMes++;
                var esAprob = (td.getAttribute('data-aprobable') === '1');
                if (esAprob) elegiblesMes++;
                if (marcar) {
                    // Unión aditiva: nunca desmarca selecciones individuales previas
                    if (esAprob) chk.checked = true;
                } else {
                    chk.checked = false;
                }
            }
            if (marcar && elegiblesMes === 0) {
                chkAll.checked = false;
                chkAll.indeterminate = false;
                if (pendientesMes > 0) {
                    mostrarAvisoSeleccion41('Este período tiene ' + pendientesMes + ' comprobante(s) importado(s) pendiente(s) sin respaldo XML/PDF (' + totalMes + ' en total). Ninguno es elegible para aprobación masiva hasta cargar su XML o PDF; sus selecciones individuales se conservan intactas.');
                } else {
                    mostrarAvisoSeleccion41('Este período no tiene comprobantes pendientes elegibles para aprobación masiva (' + totalMes + ' comprobante(s) registrado(s)).');
                }
            }
            window.sincronizarTodosContadores41();
        }

        function toggleSeleccionGlobal41(chkGlobal) {
            var marcar = !!(chkGlobal && chkGlobal.checked);
            var celdas = document.querySelectorAll('#divSeccionRetenciones41 td.aa-chk-cell');
            var totalImportados = celdas.length, totalPendientes = 0, totalElegibles = 0;
            for (var i = 0; i < celdas.length; i++) {
                var td = celdas[i];
                var chk = td.querySelector('input[type="checkbox"]');
                if (!chk) continue;
                var est = (td.getAttribute('data-estado') || '').toUpperCase();
                if (est !== 'APROBADO' && est !== 'RECHAZADO') totalPendientes++;
                var esAprob = (td.getAttribute('data-aprobable') === '1');
                if (esAprob) totalElegibles++;
                if (marcar) {
                    // Unión aditiva: conserva selecciones individuales previas en todos los meses
                    if (esAprob) chk.checked = true;
                } else {
                    chk.checked = false;
                }
            }
            if (marcar && totalElegibles === 0) {
                if (chkGlobal) {
                    chkGlobal.checked = false;
                    chkGlobal.indeterminate = false;
                }
                if (totalPendientes > 0) {
                    mostrarAvisoSeleccion41('Existen ' + totalPendientes + ' comprobante(s) importado(s) pendiente(s) sin respaldo XML/PDF (' + totalImportados + ' importados en total). Ninguno es elegible para aprobación masiva hasta cargar su XML o PDF; sus selecciones individuales se conservan intactas.');
                } else {
                    mostrarAvisoSeleccion41('No existen comprobantes pendientes elegibles para aprobación masiva (' + totalImportados + ' comprobante(s) importado(s)).');
                }
            }
            window.sincronizarTodosContadores41();
        }

        function limpiarSeleccionGlobal41() {
            var celdas = document.querySelectorAll('#divSeccionRetenciones41 td.aa-chk-cell');
            for (var i = 0; i < celdas.length; i++) {
                var chk = celdas[i].querySelector('input[type="checkbox"]');
                if (chk) chk.checked = false;
            }
            window.sincronizarTodosContadores41();
        }

        (function registrarDelegacionCheckboxesHoja4() {
            if (window._hoja4ChkEventsBound) return;
            window._hoja4ChkEventsBound = true;
            document.addEventListener('change', function (ev) {
                var t = ev && ev.target;
                if (!t || t.tagName !== 'INPUT' || t.type !== 'checkbox') return;
                var sec = document.getElementById('divSeccionRetenciones41');
                if (!sec || !sec.contains(t)) return;

                if (t.id === 'chkSeleccionarGlobal41') {
                    toggleSeleccionGlobal41(t);
                } else if (t.classList && t.classList.contains('aa-chk-all-mes')) {
                    togglePendientesMes(t);
                } else if (t.closest && t.closest('td.aa-chk-cell')) {
                    actualizarContadoresMesDesdeEl(t);
                }
            }, false);
        })();

        function confirmarAprobarTodo41(btn) {
            if (!btn || btn.getAttribute('data-submitting') === '1') return false;
            window.prepararEnvioHoja4();
            var celdas = document.querySelectorAll('#divSeccionRetenciones41 td.aa-chk-cell');
            var elegibles = 0, yaAprobados = 0, excluidos = 0;
            for (var i = 0; i < celdas.length; i++) {
                var est = (celdas[i].getAttribute('data-estado') || '').toUpperCase();
                if (est === 'APROBADO') yaAprobados++;
                else if (celdas[i].getAttribute('data-aprobable') === '1') elegibles++;
                else excluidos++;
            }
            if (elegibles === 0) {
                alert('No existen comprobantes elegibles pendientes por aprobar en los períodos de la orden (Ya aprobados: ' + yaAprobados + ', Excluidos/Observados/Sin respaldo: ' + excluidos + ').');
                return false;
            }
            var msg = 'APROBAR TODO (ALCANCE COMPLETO DE LA ORDEN)\n\n' +
                '• Comprobantes elegibles a aprobar: ' + elegibles + '\n' +
                '• Ya aprobados (se conservan intactos): ' + yaAprobados + '\n' +
                '• Excluidos / observados / sin respaldo XML-PDF: ' + excluidos + '\n\n' +
                'Se aplicarán todas las validaciones tributarias vigentes.\n¿Confirma ejecutar la aprobación masiva?';
            if (!confirm(msg)) return false;

            btn.setAttribute('data-submitting', '1');
            btn.style.opacity = '0.6';
            btn.style.pointerEvents = 'none';
            return true;
        }

        function confirmarAprobarSeleccionadosMes(btn) {
            if (!btn || btn.getAttribute('data-submitting') === '1') return false;
            window.prepararEnvioHoja4();
            var bloque = obtenerBloqueMes(btn);
            if (!bloque) return false;
            var tituloEl = bloque.querySelector('.aa-mes-titulo');
            var nombreMes = tituloEl ? (tituloEl.innerText || tituloEl.textContent || '').trim() : 'este período';
            var celdas = bloque.querySelectorAll('td.aa-chk-cell');
            var selTotal = 0;
            var validos = [];
            var excluidos = [];
            for (var i = 0; i < celdas.length; i++) {
                var td = celdas[i];
                var chk = td.querySelector('input[type="checkbox"]');
                if (!chk || !chk.checked) continue;
                selTotal++;
                var num = td.getAttribute('data-numero') || ('#' + (i + 1));
                if (td.getAttribute('data-aprobable') === '1') {
                    validos.push(num);
                } else {
                    var mot = td.getAttribute('data-motivo-excl') || 'No cumple validaciones de aprobación masiva.';
                    excluidos.push('• ' + num + ': ' + mot);
                }
            }
            if (selTotal === 0) {
                alert('Seleccione al menos un comprobante dentro de ' + nombreMes + '.');
                return false;
            }
            if (validos.length === 0) {
                alert('Ninguno de los ' + selTotal + ' comprobante(s) seleccionado(s) cumple las reglas para aprobación masiva en ' + nombreMes + ':\n\n' + excluidos.slice(0, 6).join('\n') + (excluidos.length > 6 ? '\n... y ' + (excluidos.length - 6) + ' más.' : ''));
                return false;
            }
            var resumen = 'APROBACIÓN MASIVA — ' + nombreMes + '\n' +
                'Seleccionados: ' + selTotal + '\n' +
                'Válidos para aprobar: ' + validos.length + '\n' +
                'Excluidos: ' + excluidos.length + '\n';
            if (excluidos.length > 0) {
                resumen += '\nComprobantes excluidos (no se aprobarán):\n' + excluidos.slice(0, 5).join('\n') + (excluidos.length > 5 ? '\n... y ' + (excluidos.length - 5) + ' más.' : '') + '\n';
            }
            resumen += '\nCada comprobante válido se aprobará individualmente conservando su estado de conciliación.\n¿Confirma ejecutar la aprobación?';
            if (!confirm(resumen)) return false;

            btn.setAttribute('data-submitting', '1');
            btn.style.opacity = '0.6';
            btn.style.pointerEvents = 'none';
            return true;
        }

        function confirmarAprobarComprobante(btn) {
            if (!btn || btn.getAttribute('data-submitting') === '1') return false;
            var fila = btn.closest('tr');
            var celda = btn.closest('td');
            var txt = celda ? celda.querySelector('textarea') : null;
            var textoFila = fila ? (fila.innerText || fila.textContent || '') : '';
            var requiereJustificacion =
                textoFila.indexOf('DIFERENCIA_VALOR') >= 0 ||
                textoFila.indexOf('SIN_RESPALDO') >= 0 ||
                textoFila.indexOf('PERIODO_POR_VERIFICAR') >= 0 ||
                textoFila.indexOf('RECHAZADO') >= 0;

            if (requiereJustificacion && txt && (!txt.value || txt.value.trim() === '')) {
                var justif = prompt('Este comprobante presenta observaciones o fue rechazado. Ingrese la justificación técnica para aprobarlo:', 'Validado con soporte documental del expediente.');
                if (justif === null) return false;
                if (justif.trim() === '') {
                    alert('Debe ingresar una justificación técnica para aprobar este comprobante.');
                    return false;
                }
                txt.value = justif.trim().substring(0, 450);
            }
            window.prepararEnvioHoja4();
            btn.setAttribute('data-submitting', '1');
            btn.style.opacity = '0.6';
            btn.style.pointerEvents = 'none';
            return true;
        }

        function sincronizarRubroCuenta(sel) {
            if (!sel) return;
            var idx = sel.getAttribute('data-cta-idx') || sel.getAttribute('data-sync-cta');
            if (!idx) return;
            var selectores = document.querySelectorAll('select[data-cta-idx="' + idx + '"], select[data-sync-cta="' + idx + '"]');
            for (var i = 0; i < selectores.length; i++) {
                if (selectores[i] !== sel) {
                    selectores[i].value = sel.value;
                }
            }
        }

        function confirmarRechazarComprobante(btn) {
            if (!btn || btn.getAttribute('data-submitting') === '1') return false;
            var celda = btn.closest('td');
            var txt = celda ? celda.querySelector('textarea') : null;
            if (txt && (!txt.value || txt.value.trim() === '')) {
                var motivo = prompt('Ingrese el motivo del rechazo del comprobante:', 'Rechazado por el asesor en revisión.');
                if (motivo === null) return false;
                if (motivo.trim() === '') {
                    alert('Debe especificar un motivo para rechazar el comprobante.');
                    return false;
                }
                txt.value = motivo.trim().substring(0, 450);
            } else {
                if (!confirm('¿Confirma rechazar este comprobante de retención?')) return false;
            }
            window.prepararEnvioHoja4();
            btn.setAttribute('data-submitting', '1');
            btn.style.opacity = '0.6';
            btn.style.pointerEvents = 'none';
            return true;
        }

        function confirmarLimpiarRetenciones(btn) {
            if (!btn || btn.getAttribute('data-submitting') === '1') return false;
            var ok = confirm('¿Está seguro de limpiar la sección de retenciones? Se retirarán todos los archivos seleccionados y los comprobantes pendientes sin auditar de esta orden, conservando intactos los registros históricos aprobados o rechazados.');
            if (!ok) return false;

            window.prepararEnvioHoja4();
            var ids = ['<%= fuExcelSri.ClientID %>', '<%= fuXmlRetenciones.ClientID %>', '<%= fuPdfRetenciones.ClientID %>'];
            for (var i = 0; i < ids.length; i++) {
                var el = document.getElementById(ids[i]);
                if (el) el.value = '';
            }
            btn.setAttribute('data-submitting', '1');
            return true;
        }

        function limpiarDecoracionTelerikCheckboxes() {
            var clonesTelerik = document.querySelectorAll(
                '#divSeccionRetenciones41 label.rfdCheckboxUnchecked, #divSeccionRetenciones41 label.rfdCheckboxChecked, ' +
                '#divSeccionRetenciones41 span.rfdCheckboxUnchecked, #divSeccionRetenciones41 span.rfdCheckboxChecked, ' +
                '#divSeccionRetenciones41 .rfdToggle, #divSeccionRetenciones41 label.rfdInputLabel'
            );
            for (var k = 0; k < clonesTelerik.length; k++) {
                var clon = clonesTelerik[k];
                if (clon && clon.parentNode) clon.parentNode.removeChild(clon);
            }

            var nodos = document.querySelectorAll('#divSeccionRetenciones41 input[type="checkbox"], #divSeccionRetenciones41 .rfdCheckbox, th.aa-chk-th label, td.aa-chk-cell label, .aa-chk-sociedades-wrap input[type="checkbox"], .aa-chk-sociedades-wrap span, .aa-chk-sociedades-wrap label');
            for (var j = 0; j < nodos.length; j++) {
                var el = nodos[j];
                if (el.tagName === 'LABEL') {
                    var txtL = (el.textContent || '').replace(/\u00a0/g, '').trim();
                    if (txtL === '') {
                        if (el.parentNode) el.parentNode.removeChild(el);
                        continue;
                    }
                }
                if (el.className && typeof el.className === 'string' && el.className.indexOf('rfd') >= 0) {
                    el.className = el.className.replace(/\brfd\S*/g, '').replace(/\s+/g, ' ').trim();
                }
                if (el.tagName === 'INPUT' && el.type === 'checkbox') {
                    el.setAttribute('data-rfd-skip', 'true');
                    el.style.position = 'static';
                    el.style.opacity = '1';
                    el.style.visibility = 'visible';
                    el.style.display = 'inline-block';
                    el.style.pointerEvents = 'auto';
                }
            }
        }

        window.ejecutarLimpiezaYReengancheHoja4 = function () {
            limpiarDecoracionTelerikCheckboxes();
            setTimeout(limpiarDecoracionTelerikCheckboxes, 0);
        };

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', window.ejecutarLimpiezaYReengancheHoja4);
        } else {
            window.ejecutarLimpiezaYReengancheHoja4();
        }
        if (window.Sys && Sys.Application && Sys.Application.add_load) {
            Sys.Application.add_load(window.ejecutarLimpiezaYReengancheHoja4);
        }
    </script>
</asp:Content>
