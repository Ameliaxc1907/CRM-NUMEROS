<%@ Page Title="Servicio al Cliente" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="InicioServicioCliente.aspx.cs" Inherits="AspxMvc.GestionTributaria.InicioServicioCliente" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
    <style>
        /* BASE & RESET - ESTÉTICA FLUJO DE ANÁLISIS */
        #scPage {
            width: 100%;
            max-width: 1560px;
            margin: 10px auto 40px;
            padding: 0 16px;
            box-sizing: border-box;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            color: #0f172a;
            text-align: left;
        }

        #scPage * { box-sizing: border-box; }

        /* DESTRUCTOR TOTAL RADFORMDECORATOR / BOTONES VERDES DE TELERIK */
        #scPage .radPreventDecorate,
        .RadForm_Default.rfdButton button,
        .RadForm_Default.rfdButton input[type="button"],
        .RadForm_Default.rfdButton input[type="submit"] {
            background-image: none !important;
            filter: none !important;
        }

        #scPage button,
        #scPage input[type="button"],
        #scPage input[type="submit"],
        #scPage .h-btn,
        #scPage .h-btn-secondary,
        #scPage .h-tab-btn {
            appearance: none !important;
            -webkit-appearance: none !important;
            background-image: none !important;
            box-shadow: none !important;
            text-shadow: none !important;
            float: none !important;
            position: static !important;
            text-indent: 0 !important;
            line-height: normal !important;
            border-radius: 6px !important;
            cursor: pointer !important;
        }

        /* BOTONES ESTILO FLUJO DE ANÁLISIS */
        #scPage .h-btn {
            min-height: 34px !important;
            height: auto !important;
            font-family: 'Segoe UI', sans-serif !important;
            font-weight: 700 !important;
            letter-spacing: 0 !important;
            box-shadow: 0 1px 3px rgba(2, 132, 199, 0.12) !important;
            background: #0284c7 !important;
            color: #fff !important;
            border: 1px solid #0369a1 !important;
            padding: 6px 16px !important;
            font-size: 0.84rem !important;
            text-decoration: none !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            transition: background 0.16s, box-shadow 0.16s !important;
        }

        #scPage .h-btn:hover {
            background: #0369a1 !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.25) !important;
            color: #fff !important;
        }

        #scPage .h-btn-secondary {
            min-height: 32px !important;
            height: auto !important;
            font-family: 'Segoe UI', sans-serif !important;
            font-weight: 700 !important;
            background: #fff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            padding: 5px 14px !important;
            font-size: 0.82rem !important;
            text-decoration: none !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            transition: all 0.16s ease !important;
        }

        #scPage .h-btn-secondary:hover {
            background: #f0f9ff !important;
            border-color: #38bdf8 !important;
            color: #0284c7 !important;
        }

        /* TABS ESTILO ANÁLISIS */
        #scPage .h-tabs-group {
            display: inline-flex !important;
            gap: 6px !important;
            align-items: center !important;
        }

        #scPage .h-tab-btn {
            background: #fff !important;
            color: #0369a1 !important;
            border: 1px solid #cbd5e1 !important;
            padding: 5px 14px !important;
            font-size: 0.80rem !important;
            font-weight: 700 !important;
            display: inline-flex !important;
            align-items: center !important;
            gap: 6px !important;
            transition: all 0.16s ease !important;
            text-decoration: none !important;
        }

        #scPage .h-tab-btn:hover:not(.is-active) {
            background: #f0f9ff !important;
            border-color: #0284c7 !important;
            color: #0284c7 !important;
        }

        #scPage .h-tab-btn.is-active {
            background: #0284c7 !important;
            border-color: #0369a1 !important;
            color: #fff !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.25) !important;
        }

        /* ENCABEZADO SUPERIOR */
        #scPage .sc-header {
            background: #fff;
            border: 1px solid #cce4f5;
            border-top: 4px solid #0284c7;
            border-radius: 8px;
            margin-bottom: 14px;
            box-shadow: 0 3px 12px rgba(2, 132, 199, 0.05);
            padding: 14px 20px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 14px;
            flex-wrap: wrap;
        }

        #scPage .sc-header-left h1 {
            font-size: 1.35rem;
            color: #075985;
            font-weight: 800;
            margin: 0 0 4px;
            letter-spacing: -0.01em;
        }

        #scPage .sc-header-subtitle {
            color: #0284c7;
            font-size: 0.74rem;
            font-weight: 700;
            letter-spacing: 0.08em;
            text-transform: uppercase;
        }

        #scPage .sc-header-right {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
        }

        #scPage .sc-scope-badge {
            display: inline-flex;
            align-items: center;
            padding: 4px 11px;
            background: #f0f9ff;
            color: #0369a1;
            border-radius: 6px;
            font-size: 0.78rem;
            font-weight: 700;
            border: 1px solid #bae6fd;
        }

        #scPage .sc-updated-text {
            color: #64748b;
            font-size: 0.80rem;
            font-weight: 500;
        }

        /* ALERTA ERROR */
        #scPage .sc-alert {
            margin-bottom: 14px;
            padding: 10px 14px;
            border: 1px solid #fca5a5;
            border-radius: 8px;
            color: #b91c1c;
            background: #fee2e2;
            font-size: 0.84rem;
            font-weight: 600;
        }

        /* BÚSQUEDA Y FILTROS */
        #scPage .sc-search-panel {
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.04);
            margin-bottom: 14px;
            padding: 10px 16px;
        }

        #scPage .sc-search-row {
            display: flex;
            gap: 8px;
            align-items: center;
        }

        #scPage .sc-search-wrap {
            position: relative;
            flex: 1 1 auto;
            display: flex;
            align-items: center;
        }

        #scPage .sc-search-icon {
            position: absolute;
            left: 12px;
            color: #0284c7;
            pointer-events: none;
            width: 16px;
            height: 16px;
        }

        #scPage .sc-search-input {
            width: 100%;
            height: 36px;
            padding: 6px 12px 6px 36px;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            color: #0f172a;
            background: #fff;
            font-size: 0.88rem;
            font-family: inherit;
            outline: none;
            transition: border-color 0.16s, box-shadow 0.16s;
        }

        #scPage .sc-search-input:focus {
            border-color: #0284c7;
            box-shadow: 0 0 0 3px rgba(2, 132, 199, 0.15);
        }

        #scPage .sc-advanced-filters {
            margin-top: 8px;
            border-top: 1px solid #f1f5f9;
            padding-top: 8px;
        }

        #scPage .sc-advanced-filters summary {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 4px 2px;
            cursor: pointer;
            list-style: none;
            user-select: none;
            font-size: 0.80rem;
            font-weight: 700;
            color: #075985;
        }

        #scPage .sc-advanced-filters summary::-webkit-details-marker { display: none; }

        #scPage .sc-filter-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)) auto;
            gap: 10px;
            align-items: end;
            padding: 10px 2px 2px;
        }

        #scPage .sc-field label {
            display: block;
            margin-bottom: 4px;
            color: #475569;
            font-size: 0.74rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.03em;
        }

        #scPage .sc-control {
            width: 100%;
            height: 34px;
            padding: 5px 9px;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            color: #075985;
            background: #fff;
            font-size: 0.82rem;
            font-family: inherit;
            outline: none;
        }

        #scPage .sc-control:focus {
            border-color: #0284c7;
            outline: 2px solid #0284c7;
        }

                /* ALERTA SALDO A FAVOR EMERGENTE */
        #scPage .sc-alert-saldo-favor {
            margin-bottom: 14px;
            padding: 12px 18px;
            border: 1px solid #7dd3fc;
            border-left: 5px solid #0284c7;
            border-radius: 8px;
            color: #0369a1;
            background: #f0f9ff;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 14px;
            box-shadow: 0 4px 14px rgba(2, 132, 199, 0.08);
        }
        #scPage .sc-alert-content {
            display: flex;
            align-items: center;
            gap: 12px;
        }
        #scPage .sc-alert-icon {
            display: flex;
            align-items: center;
            justify-content: center;
            width: 34px;
            height: 34px;
            border-radius: 50%;
            background: #e0f2fe;
            color: #0284c7;
            flex-shrink: 0;
        }
        #scPage .sc-alert-text {
            font-size: 0.88rem;
            line-height: 1.4;
            color: #0c4a6e;
        }
        #scPage .sc-alert-actions {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-shrink: 0;
        }
        #scPage .sc-alert-btn {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            background: #0284c7;
            color: #fff;
            padding: 6px 14px;
            border-radius: 6px;
            font-size: 0.80rem;
            font-weight: 600;
            text-decoration: none;
            transition: background 0.15s;
        }
        #scPage .sc-alert-btn:hover {
            background: #0369a1;
            color: #fff;
        }
        #scPage .sc-alert-close {
            background: transparent;
            border: none;
            font-size: 1.3rem;
            color: #64748b;
            cursor: pointer;
            line-height: 1;
            padding: 2px 6px;
            text-decoration: none;
        }
        #scPage .sc-alert-close:hover {
            color: #0f172a;
        }
        #scPage .h-kpi-icon.icon-emerald { background: #dcfce7; color: #16a34a; }
        #scPage .h-kpi-card--saldo-favor:hover {
            border-color: #38bdf8;
            box-shadow: 0 4px 14px rgba(2, 132, 199, 0.12);
        }

        /* 1. TOP TIER: 5 KPI METRIC CARDS (FILA SUPERIOR DE INDICADORES) */
        #scPage .h-kpi-grid {
            display: grid;
            grid-template-columns: repeat(6, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 14px;
        }

        #scPage .h-kpi-card {
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            padding: 12px 14px;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.04);
            display: flex;
            flex-direction: column;
            justify-content: space-between;
            min-height: 98px;
            transition: transform 0.15s, box-shadow 0.15s;
        }

        #scPage .h-kpi-card:hover {
            transform: translateY(-1px);
            box-shadow: 0 4px 12px rgba(2, 132, 199, 0.08);
            border-color: #93c5fd;
        }

        #scPage .h-kpi-top {
            display: flex;
            align-items: center;
            gap: 10px;
        }

        #scPage .h-kpi-icon {
            width: 32px;
            height: 32px;
            min-width: 32px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-weight: 850;
            font-size: 0.76rem;
            letter-spacing: 0.02em;
        }

        .icon-blue { background: #e0f2fe; color: #0284c7; border: 1px solid #bae6fd; }
        .icon-purple { background: #f3e8ff; color: #7e22ce; border: 1px solid #e9d5ff; }
        .icon-red { background: #fee2e2; color: #b91c1c; border: 1px solid #fca5a5; }
        .icon-amber { background: #fef3c7; color: #d97706; border: 1px solid #fde68a; }
        .icon-cyan { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }
        .icon-pink { background: #fce7f3; color: #be185d; border: 1px solid #fbcfe8; }

        #scPage .h-kpi-title {
            font-size: 0.78rem;
            font-weight: 750;
            color: #475569;
            line-height: 1.25;
        }

        #scPage .h-kpi-value {
            font-size: 1.45rem;
            font-weight: 850;
            color: #075985;
            margin: 6px 0 2px 42px;
            line-height: 1;
            font-variant-numeric: tabular-nums;
        }

        #scPage .h-kpi-link {
            font-size: 0.74rem;
            font-weight: 700;
            color: #0284c7;
            text-decoration: none;
            margin-left: 42px;
            display: inline-block;
        }

        #scPage .h-kpi-link:hover { text-decoration: underline; color: #0369a1; }

        /* 2. MIDDLE TIER: 3-COLUMN GRID (FILA INTERMEDIA DE 3 COLUMNAS) */
        #scPage .h-three-col-grid {
            display: grid;
            grid-template-columns: 1.15fr 0.95fr 1fr;
            gap: 14px;
            margin-bottom: 14px;
            align-items: start;
        }

        /* TARJETAS COMUNES */
        #scPage .h-card {
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.04);
            overflow: hidden;
        }

        #scPage .h-card-header {
            padding: 10px 16px;
            background: linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%);
            border-bottom: 1px solid #bae6fd;
            border-left: 4px solid #0284c7;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            flex-wrap: wrap;
            color: #075985;
        }

        #scPage .h-card-title {
            margin: 0;
            color: #075985;
            font-size: 1.02rem;
            font-weight: 800;
            letter-spacing: -0.01em;
        }

        #scPage .h-header-link {
            color: #0284c7;
            font-size: 0.80rem;
            font-weight: 700;
            text-decoration: none;
            display: inline-flex;
            align-items: center;
            gap: 3px;
        }

        #scPage .h-header-link:hover {
            color: #0369a1;
            text-decoration: underline;
        }

        /* COLUMNA 1: TAREAS PENDIENTES (GESTIONES) */
        #scPage .h-gest-list {
            padding: 12px 14px;
            display: flex;
            flex-direction: column;
            gap: 10px;
        }

        #scPage .h-gest-row {
            background: #fff;
            border: 1px solid #cce4f5;
            border-left: 3px solid #0284c7;
            border-radius: 6px;
            padding: 10px 12px;
            transition: box-shadow 0.15s;
        }

        #scPage .h-gest-row:hover {
            box-shadow: 0 3px 10px rgba(2, 132, 199, 0.08);
            border-color: #93c5fd;
        }

        #scPage .h-gest-top {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 8px;
        }

        #scPage .h-gest-client-wrap {
            display: flex;
            align-items: center;
            gap: 8px;
        }

        #scPage .h-avatar {
            width: 32px;
            height: 32px;
            min-width: 32px;
            border-radius: 50%;
            background: linear-gradient(135deg, #e0f2fe 0%, #bae6fd 100%);
            color: #0369a1;
            font-weight: 800;
            font-size: 0.76rem;
            border: 1px solid #bae6fd;
            display: flex;
            align-items: center;
            justify-content: center;
        }

        #scPage .h-client-name {
            font-size: 0.90rem;
            font-weight: 800;
            color: #075985;
            line-height: 1.25;
        }

        #scPage .h-service-tag {
            background: #0284c7;
            color: #fff;
            border-radius: 4px;
            font-size: 0.68rem;
            font-weight: 800;
            padding: 1px 6px;
            letter-spacing: 0.02em;
        }

        #scPage .h-badge-warning {
            background: #fef3c7;
            color: #92400e;
            border: 1px solid #fde68a;
            border-radius: 999px;
            font-size: 0.70rem;
            font-weight: 750;
            padding: 2px 7px;
            white-space: nowrap;
        }

        #scPage .h-gest-msg {
            margin: 6px 0;
            padding: 6px 10px;
            background: #f8fafc;
            border-left: 3px solid #0284c7;
            border-radius: 0 4px 4px 0;
            font-size: 0.80rem;
            color: #1e293b;
            font-style: italic;
            line-height: 1.4;
        }

        #scPage .h-gest-meta-row {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            font-size: 0.74rem;
            color: #64748b;
            margin-top: 4px;
        }

        /* COLUMNA 2: AGENDA DE LA SEMANA */
        #scPage .h-agenda-list {
            padding: 12px 14px;
            display: flex;
            flex-direction: column;
            gap: 8px;
        }

        #scPage .h-agenda-item {
            display: grid;
            grid-template-columns: auto 1fr auto;
            gap: 8px;
            align-items: center;
            padding: 8px 10px;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            background: #fff;
            transition: background 0.12s;
        }

        #scPage .h-agenda-item:hover {
            background: #f0f9ff;
            border-color: #bae6fd;
        }

        #scPage .h-agenda-time {
            min-width: 52px;
            text-align: center;
            padding: 3px 5px;
            background: #e0f2fe;
            border: 1px solid #bae6fd;
            border-radius: 5px;
            font-size: 0.72rem;
            font-weight: 750;
            color: #0369a1;
            line-height: 1.2;
        }

        #scPage .h-agenda-subject {
            font-size: 0.82rem;
            font-weight: 750;
            color: #075985;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }

        #scPage .h-agenda-detail {
            font-size: 0.74rem;
            color: #64748b;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
            margin-top: 1px;
        }

        /* COLUMNA 3: PENDIENTES POR CLIENTE */
        #scPage .h-clients-list {
            padding: 12px 14px;
            display: flex;
            flex-direction: column;
            gap: 8px;
        }

        #scPage .h-client-card {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            padding: 9px 12px;
            border: 1px solid #cce4f5;
            border-radius: 6px;
            background: #fff;
            transition: background 0.12s;
        }

        #scPage .h-client-card:hover {
            background: #f0f9ff;
            border-color: #93c5fd;
        }

        #scPage .h-client-title {
            font-size: 0.84rem;
            font-weight: 800;
            color: #075985;
        }

        #scPage .h-client-service {
            font-size: 0.74rem;
            color: #64748b;
            margin-top: 2px;
        }

        #scPage .h-client-count {
            padding: 3px 8px;
            background: #e0f2fe;
            border: 1px solid #bae6fd;
            border-radius: 999px;
            color: #0369a1;
            font-size: 0.72rem;
            font-weight: 800;
            white-space: nowrap;
        }

        /* 3. BOTTOM TIER: 2-COLUMN GRID (FILA INFERIOR DE 2 COLUMNAS) */
        #scPage .h-two-col-grid {
            display: grid;
            grid-template-columns: 1.35fr 1fr;
            gap: 14px;
            margin-bottom: 14px;
            align-items: start;
        }

        /* TABLA ACTIVIDAD / CONVERSACIONES */
        #scPage .h-table-wrap { overflow-x: auto; }

        #scPage .h-table {
            width: 100%;
            min-width: 580px;
            border-collapse: collapse;
            font-size: 0.80rem;
        }

        #scPage .h-table th {
            background: #f1f5f9;
            color: #334155;
            text-align: left;
            white-space: nowrap;
            font-size: 0.72rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            border-bottom: 2px solid #cbd5e1 !important;
            padding: 8px 10px;
        }

        #scPage .h-table td {
            padding: 8px 10px;
            border-bottom: 1px solid #e2e8f0;
            color: #1e293b;
            vertical-align: middle;
        }

        #scPage .h-table tbody tr:hover td {
            background: #f8fafc;
        }

        #scPage .sc-value-priority {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            min-width: 62px;
            padding: 4px 9px;
            border-radius: 999px;
            font-size: 0.69rem;
            font-weight: 850;
            line-height: 1;
        }

        #scPage .sc-value-priority--bajo { background: #dcfce7; color: #15803d; }
        #scPage .sc-value-priority--medio { background: #fef3c7; color: #a16207; }
        #scPage .sc-value-priority--alto { background: #fee2e2; color: #b91c1c; }
        #scPage .sc-value-priority--critico { background: #f3e8ff; color: #7e22ce; }
        #scPage .sc-value-amount { display: block; margin-top: 4px; color: #64748b; font-size: 0.69rem; font-weight: 750; white-space: nowrap; }
        #scPage .sc-value-row td:first-child { border-left: 4px solid transparent; }
        #scPage .sc-value-row--bajo td:first-child { border-left-color: #22c55e; }
        #scPage .sc-value-row--medio td:first-child { border-left-color: #eab308; }
        #scPage .sc-value-row--alto td:first-child { border-left-color: #ef4444; }
        #scPage .sc-value-row--critico td:first-child { border-left-color: #8b5cf6; }

        /* INDICADORES DEL ÁREA: CUADRÍCULA 3x2 */
        #scPage .h-area-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 12px;
            padding: 14px;
        }

        #scPage .h-area-metric {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 10px;
            display: flex;
            flex-direction: column;
            justify-content: space-between;
            min-height: 85px;
        }

        #scPage .h-area-metric-lbl {
            font-size: 0.74rem;
            color: #475569;
            font-weight: 700;
            line-height: 1.25;
        }

        #scPage .h-area-metric-val {
            font-size: 1.35rem;
            font-weight: 850;
            color: #075985;
            margin: 4px 0 2px;
            font-variant-numeric: tabular-nums;
        }

        #scPage .h-area-metric-sub {
            font-size: 0.70rem;
            color: #64748b;
        }

        #scPage .h-progress-wrap {
            height: 5px;
            background: #e2e8f0;
            border-radius: 999px;
            overflow: hidden;
            margin-top: 4px;
        }

        #scPage .h-progress-wrap > span {
            display: block;
            height: 100%;
            border-radius: inherit;
            background: #0284c7;
        }

        /* BANDEJA PRIORITARIA COMPLETA (ACORDEÓN) */
        #scPage .h-full-queue {
            margin-bottom: 14px;
            overflow: hidden;
        }

        #scPage .h-full-queue summary {
            padding: 12px 18px;
            background: linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%);
            border-left: 4px solid #0284c7;
            border-bottom: 1px solid #bae6fd;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            cursor: pointer;
            list-style: none;
            user-select: none;
            color: #075985;
            font-size: 0.96rem;
            font-weight: 800;
        }

        #scPage .h-full-queue summary::-webkit-details-marker { display: none; }

        /* ACCIONES RÁPIDAS */
        #scPage .h-actions-card {
            padding: 12px 16px;
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.04);
        }

        #scPage .h-actions-title {
            font-size: 0.74rem;
            font-weight: 850;
            color: #0284c7;
            text-transform: uppercase;
            letter-spacing: 0.06em;
            margin-bottom: 8px;
        }

        #scPage .h-quick-actions {
            display: flex;
            gap: 8px;
            flex-wrap: wrap;
        }

        /* EMPTY STATES */
        #scPage .h-empty-state {
            text-align: center;
            padding: 20px 14px;
            color: #64748b;
            font-size: 0.80rem;
            background: #f8fafc;
            border-radius: 6px;
            border: 1px dashed #cbd5e1;
            margin: 6px 0;
        }

        #scPage .h-empty-compact {
            padding: 14px 12px;
            text-align: center;
            color: #64748b;
            font-size: 0.80rem;
            background: #f8fafc;
            border-radius: 6px;
            border: 1px dashed #bae6fd;
            margin: 6px 0;
        }

        /* BADGES GENERALES */
        #scPage .sc-badge {
            display: inline-flex;
            align-items: center;
            padding: 2px 7px;
            border-radius: 999px;
            font-size: 0.72rem;
            font-weight: 700;
            white-space: nowrap;
        }

        #scPage .sc-badge--warning { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        #scPage .sc-badge--ok { background: #f0fdf4; color: #166534; border: 1px solid #bbf7d0; }
        #scPage .sc-badge--danger { background: #fee2e2; color: #991b1b; border: 1px solid #fca5a5; }
        #scPage .sc-badge--today { background: #ffedd5; color: #c2410c; border: 1px solid #fed7aa; }
        #scPage .sc-badge--muted { background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; }

        /* RESPONSIVE */
        @media (max-width: 1200px) {
            #scPage .h-kpi-grid { grid-template-columns: repeat(3, minmax(0, 1fr)); }
            #scPage .h-three-col-grid { grid-template-columns: 1fr; }
            #scPage .h-two-col-grid { grid-template-columns: 1fr; }
        }

        @media (max-width: 768px) {
            #scPage { padding: 0 8px 24px; }
            #scPage .h-kpi-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            #scPage .h-area-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            #scPage .sc-header { flex-direction: column; align-items: flex-start; }
            #scPage .sc-search-row { flex-direction: column; align-items: stretch; }
            #scPage .sc-filter-grid { grid-template-columns: 1fr; }
        }
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <div id="scPage">
        <!-- ENCABEZADO MINIMALISTA LUMINOSO -->
        <header class="sc-header">
            <div class="sc-header-left">
                <div class="sc-header-subtitle">Servicio al Cliente</div>
                <h1>Bandeja Operativa y de Seguimiento</h1>
            </div>
            <div class="sc-header-right">
                <asp:Label ID="lblActualizacion" runat="server" CssClass="sc-updated-text"></asp:Label>
                <asp:Label ID="lblAlcance" runat="server" CssClass="sc-scope-badge"></asp:Label>
            </div>
        </header>

        <asp:Panel ID="pnlError" runat="server" CssClass="sc-alert" Visible="false" role="alert">
            <asp:Label ID="lblError" runat="server"></asp:Label>
        </asp:Panel>

        <!-- NOTIFICACION EMERGENTE: SERVICIOS CON SALDO A FAVOR -->
        <asp:Panel ID="pnlAlertaSaldoFavor" runat="server" CssClass="sc-alert-saldo-favor" Visible="false" role="alert">
            <div class="sc-alert-content">
                <div class="sc-alert-icon">
                    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"></path>
                        <path d="M13.73 21a2 2 0 0 1-3.46 0"></path>
                    </svg>
                </div>
                <div class="sc-alert-text">
                    <strong>Notificaci&oacute;n de Servicio al Cliente:</strong>
                    <asp:Label ID="lblMensajeAlertaSaldoFavor" runat="server"></asp:Label>
                </div>
            </div>
            <div class="sc-alert-actions">
                <a href="<%= ResolveUrl("~/GestionTributaria/ServiciosSaldoFavor.aspx") %>" class="sc-alert-btn">
                    Ver bandeja &rarr;
                </a>
                <asp:LinkButton ID="btnCerrarAlertaSaldoFavor" runat="server" CssClass="sc-alert-close" OnClick="btnCerrarAlertaSaldoFavor_Click" ToolTip="Descartar aviso">&times;</asp:LinkButton>
            </div>
        </asp:Panel>

        <!-- BÚSQUEDA Y FILTROS AVANZADOS -->
        <section class="sc-search-panel">
            <div class="sc-search-row" data-filtros-auto="1">
                <div class="sc-search-wrap">
                    <svg class="sc-search-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="11" cy="11" r="8"></circle><line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                    </svg>
                    <asp:TextBox ID="txtBusqueda" runat="server" CssClass="sc-search-input" MaxLength="120" placeholder="Buscar por cliente, RUC, c&eacute;dula, proceso o servicio..."></asp:TextBox>
                </div>
                <asp:Button ID="btnFiltrar" runat="server" Text="Buscar" CssClass="radPreventDecorate h-btn" OnClick="btnFiltrar_Click" CausesValidation="false"  data-consultar-auto="1"/>
            </div>

            <details class="sc-advanced-filters" data-filtros-auto="1">
                <summary>
                    <div style="display:inline-flex;align-items:center;gap:6px;">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                            <polygon points="22 3 2 3 10 12.46 10 19 14 21 14 12.46 22 3"></polygon>
                        </svg>
                        <span>Filtros avanzados</span>
                    </div>
                    <asp:Label ID="lblFiltrosActivos" runat="server" CssClass="sc-filter-active"></asp:Label>
                </summary>
                <div class="sc-filter-grid">
                    <div class="sc-field">
                        <label for="<%= ddlEstado.ClientID %>">Estado</label>
                        <asp:DropDownList ID="ddlEstado" runat="server" CssClass="sc-control"></asp:DropDownList>
                    </div>
                    <div class="sc-field">
                        <label for="<%= ddlServicio.ClientID %>">Servicio</label>
                        <asp:DropDownList ID="ddlServicio" runat="server" CssClass="sc-control"></asp:DropDownList>
                    </div>
                    <div class="sc-field">
                        <label for="<%= ddlResponsable.ClientID %>">Responsable</label>
                        <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="sc-control"></asp:DropDownList>
                    </div>
                    <div class="sc-field">
                        <label for="<%= txtFechaDesde.ClientID %>">Venta desde</label>
                        <asp:TextBox ID="txtFechaDesde" runat="server" CssClass="sc-control" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="sc-field">
                        <label for="<%= txtFechaHasta.ClientID %>">Venta hasta</label>
                        <asp:TextBox ID="txtFechaHasta" runat="server" CssClass="sc-control" TextMode="Date"></asp:TextBox>
                    </div>
                    <div class="sc-filter-actions">
                        <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="radPreventDecorate h-btn-secondary" OnClick="btnLimpiar_Click" CausesValidation="false" />
                        <asp:Button ID="btnFiltrarAvanzado" runat="server" Text="Aplicar" CssClass="radPreventDecorate h-btn" OnClick="btnFiltrar_Click" CausesValidation="false" data-consultar-auto="1" />
                    </div>
                </div>
            </details>
        </section>

        <!-- 1. FILA SUPERIOR: 6 TARJETAS KPI (METRICS TIER) -->
        <section class="h-kpi-grid">
            <!-- 1. Tareas pendientes (Gestiones) -->
            <div class="h-kpi-card">
                <div class="h-kpi-top">
                    <span class="h-kpi-icon icon-purple">
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2"></path><rect x="8" y="2" width="8" height="4" rx="1" ry="1"></rect><path d="m9 14 2 2 4-4"></path></svg>
                    </span>
                    <span class="h-kpi-title">Tareas pendientes</span>
                </div>
                <div class="h-kpi-value"><asp:Label ID="lblTareasPendientes" runat="server" Text="0"></asp:Label></div>
                <a href="#gestiones-row" class="h-kpi-link">Ver detalle &rarr;</a>
            </div>

            <!-- 2. Clientes que requieren atención -->
            <div class="h-kpi-card">
                <div class="h-kpi-top">
                    <span class="h-kpi-icon icon-blue">
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"></path><circle cx="9" cy="7" r="4"></circle><path d="M23 21v-2a4 4 0 0 0-3-3.87"></path><path d="M16 3.13a4 4 0 0 1 0 7.75"></path></svg>
                    </span>
                    <span class="h-kpi-title">Clientes que requieren atenci&oacute;n</span>
                </div>
                <div class="h-kpi-value"><asp:Label ID="lblClientesAtencion" runat="server" Text="0"></asp:Label></div>
                <a href="#gestiones-row" class="h-kpi-link">Ver detalle &rarr;</a>
            </div>

            <!-- 3. Casos vencidos -->
            <div class="h-kpi-card">
                <div class="h-kpi-top">
                    <span class="h-kpi-icon icon-red">
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3Z"></path><line x1="12" y1="9" x2="12" y2="13"></line><line x1="12" y1="17" x2="12.01" y2="17"></line></svg>
                    </span>
                    <span class="h-kpi-title">Casos vencidos</span>
                </div>
                <div class="h-kpi-value"><asp:Label ID="lblVencidos" runat="server" Text="0"></asp:Label></div>
                <a href="#area-indicadores" class="h-kpi-link">Ver detalle &rarr;</a>
            </div>

            <!-- 4. Vencimientos próximos -->
            <div class="h-kpi-card">
                <div class="h-kpi-top">
                    <span class="h-kpi-icon icon-amber">
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"></circle><polyline points="12 6 12 12 16 14"></polyline></svg>
                    </span>
                    <span class="h-kpi-title">Vencimientos pr&oacute;ximos</span>
                </div>
                <div class="h-kpi-value"><asp:Label ID="lblProximos" runat="server" Text="0"></asp:Label></div>
                <a href="#area-indicadores" class="h-kpi-link">Ver detalle &rarr;</a>
            </div>

            <!-- 5. Mensajes sin atender -->
            <div class="h-kpi-card">
                <div class="h-kpi-top">
                    <span class="h-kpi-icon icon-cyan">
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"></path></svg>
                    </span>
                    <span class="h-kpi-title">Mensajes por responder</span>
                </div>
                <div class="h-kpi-value"><asp:Label ID="lblMensajes" runat="server" Text="0"></asp:Label></div>
                <a href="#conversaciones-section" class="h-kpi-link">Ver detalle &rarr;</a>
            </div>

            
            <!-- 6. Servicios con saldo a favor -->
            <div class="h-kpi-card h-kpi-card--saldo-favor" onclick="window.location='<%= ResolveUrl("~/GestionTributaria/ServiciosSaldoFavor.aspx") %>';" style="cursor:pointer;">
                <div class="h-kpi-top">
                    <span class="h-kpi-icon icon-emerald">
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"></circle><path d="M16 8h-6a2 2 0 1 0 0 4h4a2 2 0 1 1 0 4H8"></path><path d="M12 18V6"></path></svg>
                    </span>
                    <span class="h-kpi-title">Servicios con saldo a favor</span>
                </div>
                <div class="h-kpi-value"><asp:Label ID="lblServiciosSaldoFavor" runat="server" Text="0"></asp:Label></div>
                <a href="<%= ResolveUrl("~/GestionTributaria/ServiciosSaldoFavor.aspx") %>" class="h-kpi-link">Ver detalle &rarr;</a>
            </div>

            <asp:Label ID="lblPeriodicos" runat="server" Text="0" Visible="false"></asp:Label>
        </section>

        <!-- 2. FILA INTERMEDIA: 3 COLUMNAS (TAREAS PENDIENTES | AGENDA DE LA SEMANA | PENDIENTES POR CLIENTE) -->
        <section id="gestiones-row" class="h-three-col-grid">
            <!-- COLUMNA 1: TAREAS PENDIENTES (GESTIONES OPERATIVAS) -->
            <article class="h-card">
                <div class="h-card-header">
                    <h2 class="h-card-title">Tareas pendientes</h2>
                    <a class="h-header-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE") %>">
                        Abrir bandeja &rarr;
                    </a>
                </div>
                <div class="h-gest-list sc-gestiones-list">
                    <asp:Repeater ID="rptTareasPendientes" runat="server">
                        <ItemTemplate>
                            <div class="h-gest-row sc-attention-item" data-cliente-id='<%# Eval("IdCliente") %>'>
                                <div class="h-gest-top">
                                    <div class="h-gest-client-wrap">
                                        <span class="h-avatar"><%# Server.HtmlEncode(GetInitials(Eval("Cliente"))) %></span>
                                        <div>
                                            <div class="h-client-name"><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></div>
                                            <div style="display:flex;gap:6px;align-items:center;margin-top:2px;">
                                                <span class="h-service-tag"><%# Server.HtmlEncode(Convert.ToString(Eval("Servicio"))) %></span>
                                                <span style="font-size:.74rem;color:#64748b;">Proceso <%# Server.HtmlEncode(Convert.ToString(Eval("Proceso"))) %></span>
                                            </div>
                                        </div>
                                    </div>
                                    <span class="h-badge-warning">Por gestionar</span>
                                </div>
                                <div class="h-gest-msg">
                                    <%# Server.HtmlEncode(AspxMvc.GestionTributaria.HistorialDevueltasService.MensajeVisible(Convert.ToString(Eval("Solicitud")))) %>
                                </div>
                                <div class="h-gest-meta-row">
                                    <span>Recibida: <%# Eval("FechaSolicitud", "{0:dd/MM/yyyy HH:mm}") %> &middot; Para: <%# Server.HtmlEncode(Convert.ToString(Eval("Destinatario"))) %></span>
                                    <a class="radPreventDecorate h-btn" style="padding:4px 12px!important;min-height:26px!important;font-size:.76rem!important;" href='<%# ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE&servicio=" + Eval("COD")) %>'>
                                        Abrir &rarr;
                                    </a>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <!-- Fallback empty state -->
                    <div class="h-empty-state sc-empty-gestiones" style="display:none;">
                        No hay tareas pendientes en este momento.
                    </div>
                </div>
            </article>

            <!-- COLUMNA 2: AGENDA DE LA SEMANA -->
            <article class="h-card">
                <div class="h-card-header">
                    <h2 class="h-card-title">Agenda de la semana</h2>
                    <a class="h-header-link" href="<%= ResolveUrl("~/GestionTributaria/gtToDo.aspx") %>">
                        Ver agenda completa &rarr;
                    </a>
                </div>
                <asp:UpdatePanel ID="upAgenda" runat="server" UpdateMode="Conditional">
                    <ContentTemplate>
                        <asp:Timer ID="tmrAgenda" runat="server" Interval="10000" OnTick="tmrAgenda_Tick" />
                        <div style="padding:6px 14px;background:#f8fafc;border-bottom:1px solid #e2e8f0;font-size:.76rem;font-weight:700;color:#0369a1;">
                            <asp:Label ID="lblAgendaResumen" runat="server" Text="0 hoy · 0 otras de la semana"></asp:Label>
                        </div>
                        <div class="h-agenda-list sc-agenda-list">
                            <asp:Repeater ID="rptTareas" runat="server">
                                <ItemTemplate>
                                    <div class="h-agenda-item">
                                        <div class="h-agenda-time" title='<%# Eval("FechaAgenda", "{0:dd/MM/yyyy HH:mm}") %>'>
                                            <div><%# Eval("FechaAgenda", "{0:dd/MM}") %></div>
                                            <div style="font-weight:800;color:#0284c7;"><%# Eval("FechaAgenda", "{0:HH:mm}") %></div>
                                        </div>
                                        <div style="min-width:0;">
                                            <div class="h-agenda-subject"><%# Server.HtmlEncode(Convert.ToString(Eval("Asunto"))) %></div>
                                            <div class="h-agenda-detail"><%# Server.HtmlEncode(Convert.ToString(Eval("Detalle"))) %></div>
                                        </div>
                                        <span class='<%# GetStatusCss(Eval("Estado")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>

                            <!-- Fallback empty state agenda -->
                            <div class="h-empty-compact sc-empty-agenda" style="display:none;">
                                No tienes actividades pendientes para esta semana.
                            </div>
                        </div>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </article>

            <!-- COLUMNA 3: PENDIENTES POR CLIENTE -->
            <article class="h-card">
                <div class="h-card-header">
                    <h2 class="h-card-title">Pendientes por cliente</h2>
                    <a class="h-header-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE") %>">
                        Ver todos &rarr;
                    </a>
                </div>
                <div class="h-clients-list sc-pending-list">
                    <asp:Repeater ID="rptPendientesCliente" runat="server">
                        <ItemTemplate>
                            <div class="h-client-card">
                                <div>
                                    <div class="h-client-title"><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></div>
                                    <div class="h-client-service"><%# Server.HtmlEncode(Convert.ToString(Eval("Servicios"))) %> &middot; <%# Server.HtmlEncode(Convert.ToString(Eval("FechaTexto"))) %></div>
                                </div>
                                <span class="h-client-count"><%# Eval("Total") %> <%# Convert.ToInt32(Eval("Total")) == 1 ? "gesti\u00f3n por atender" : "gestiones por atender" %></span>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <!-- Fallback empty state clientes -->
                    <div class="h-empty-compact sc-empty-clientes" style="display:none;">
                        No hay gestiones pendientes por cliente.
                    </div>
                </div>
            </article>
        </section>

        <!-- 3. FILA INFERIOR: 2 COLUMNAS (ÚLTIMAS CONVERSACIONES | INDICADORES DEL ÁREA) -->
        <section id="conversaciones-section" class="h-two-col-grid">
            <!-- COLUMNA 1: COMUNICACIONES DEL FLUJO / ÚLTIMAS CONVERSACIONES -->
            <article class="h-card">
                <div class="h-card-header">
                    <div style="display:flex;align-items:center;gap:10px;">
                        <h2 class="h-card-title">&Uacute;ltimas conversaciones</h2>
                        <div class="h-tabs-group" role="tablist">
                            <button type="button" class="radPreventDecorate h-tab-btn is-active" data-sc-comunicacion="pendientes" role="tab" aria-selected="true">
                                Por responder
                            </button>
                            <button type="button" class="radPreventDecorate h-tab-btn" data-sc-comunicacion="recientes" role="tab" aria-selected="false">
                                Actividad reciente
                            </button>
                        </div>
                    </div>
                    <a class="h-header-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">
                        Ver todas &rarr;
                    </a>
                </div>

                <!-- TABLA 1: POR RESPONDER -->
                <div class="sc-comunicaciones-pendientes h-table-wrap">
                    <table class="h-table">
                        <thead>
                            <tr>
                                <th>Fecha / hora</th>
                                <th>Cliente</th>
                                <th>&Uacute;ltimo mensaje</th>
                                <th>Destinatario</th>
                                <th>Estado</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptMensajesPendientes" runat="server">
                                <ItemTemplate>
                                    <tr class="sc-comm-row <%# Container.ItemIndex >= 5 ? "sc-comm-item--hidden" : "" %>" style='<%# Container.ItemIndex >= 5 ? "display:none;" : "" %>'>
                                        <td style="white-space:nowrap;font-weight:700;"><%# Eval("Fecha", "{0:dd/MM/yyyy HH:mm}") %></td>
                                        <td><strong><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></strong></td>
                                        <td style="max-width:280px;white-space:normal;" title='<%# Server.HtmlEncode(AspxMvc.GestionTributaria.HistorialDevueltasService.MensajeVisible(Convert.ToString(Eval("Mensaje")))) %>'>
                                            <%# Server.HtmlEncode(AspxMvc.GestionTributaria.HistorialDevueltasService.MensajeVisible(Convert.ToString(Eval("Mensaje")))) %>
                                        </td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("Destinatario"))) %></td>
                                        <td><span class="sc-badge sc-badge--warning">Por responder</span></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>

                    <!-- Fallback empty state por responder -->
                    <div class="h-empty-state sc-empty-comm" style="display:none;margin:10px 14px;">
                        No hay comunicaciones pendientes de respuesta para este alcance.
                    </div>

                    <!-- BOTÓN MOSTRAR MÁS EN CONVERSACIONES -->
                    <div style="padding:8px 14px;background:#f8fafc;border-top:1px solid #e2e8f0;display:flex;justify-content:space-between;align-items:center;">
                        <button type="button" id="btnToggleComm" class="radPreventDecorate h-btn-secondary" style="display:none;padding:4px 12px!important;min-height:26px!important;font-size:.76rem!important;">
                            <span id="lblToggleCommText">Mostrar m&aacute;s &darr;</span>
                        </button>
                        <a class="h-header-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">Ir al flujo de comunicaciones &rarr;</a>
                    </div>
                </div>

                <!-- TABLA 2: ACTIVIDAD RECIENTE (TOP 5) -->
                <div class="sc-comunicaciones-recientes h-table-wrap" hidden>
                    <table class="h-table">
                        <thead>
                            <tr>
                                <th>Fecha / hora</th>
                                <th>Cliente</th>
                                <th>Canal</th>
                                <th>&Uacute;ltimo mensaje</th>
                                <th>Responsable</th>
                                <th>Estado</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptMensajes" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td style="white-space:nowrap;font-weight:700;"><%# Eval("Fecha", "{0:dd/MM/yyyy HH:mm}") %></td>
                                        <td><strong><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></strong></td>
                                        <td><span class="sc-badge sc-badge--muted">Flujo</span></td>
                                        <td style="max-width:260px;white-space:normal;"><%# Server.HtmlEncode(AspxMvc.GestionTributaria.HistorialDevueltasService.MensajeVisible(Convert.ToString(Eval("Mensaje")))) %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("Responsable"))) %></td>
                                        <td><span class='<%# GetStatusCss(Eval("Estado")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span></td>
                                    </tr>
                                </ItemTemplate>
                                <FooterTemplate>
                                    <asp:Literal ID="litSinConversaciones" runat="server" Visible='<%# rptMensajes.Items.Count == 0 %>' Text='<tr><td colspan="6" class="h-empty-state">No hay actividad reciente del flujo.</td></tr>'></asp:Literal>
                                </FooterTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </article>

            <!-- COLUMNA 2: INDICADORES DEL ÁREA (CUADRÍCULA 3x2) -->
            <article id="area-indicadores" class="h-card">
                <div class="h-card-header">
                    <h2 class="h-card-title">Indicadores del &aacute;rea</h2>
                    <span style="font-size:.76rem;font-weight:700;color:#0284c7;">Resumen actual</span>
                </div>
                <div class="h-area-grid">
                    <!-- 1. Casos ingresados hoy -->
                    <div class="h-area-metric">
                        <span class="h-area-metric-lbl">Casos ingresados hoy</span>
                        <asp:Label ID="lblCasosHoy" runat="server" Text="0" CssClass="h-area-metric-val"></asp:Label>
                        <span class="h-area-metric-sub">Actividad del d&iacute;a</span>
                    </div>

                    <!-- 2. Conversaciones atendidas hoy -->
                    <div class="h-area-metric">
                        <span class="h-area-metric-lbl">Conversaciones atendidas hoy</span>
                        <asp:Label ID="lblAtendidosHoy" runat="server" Text="0" CssClass="h-area-metric-val"></asp:Label>
                        <span class="h-area-metric-sub">Respuestas registradas</span>
                    </div>

                    <!-- 3. Tiempo promedio de respuesta -->
                    <div class="h-area-metric">
                        <span class="h-area-metric-lbl">Tiempo promedio de respuesta</span>
                        <asp:Label ID="lblTiempoRespuesta" runat="server" Text="-" CssClass="h-area-metric-val"></asp:Label>
                        <span class="h-area-metric-sub">&Uacute;ltimos 90 d&iacute;as</span>
                    </div>

                    <!-- 4. Casos sin asignar -->
                    <div class="h-area-metric">
                        <span class="h-area-metric-lbl">Casos sin asignar</span>
                        <asp:Label ID="lblSinAsignar" runat="server" Text="0" CssClass="h-area-metric-val" ForeColor="#0284c7"></asp:Label>
                        <span class="h-area-metric-sub">Requieren responsable</span>
                    </div>

                    <!-- 5. Clientes con casos activos -->
                    <div class="h-area-metric">
                        <span class="h-area-metric-lbl">Clientes con casos activos</span>
                        <asp:Label ID="lblClientesActivos" runat="server" Text="0" CssClass="h-area-metric-val"></asp:Label>
                        <span class="h-area-metric-sub">Cartera en atenci&oacute;n</span>
                    </div>

                    <!-- 6. Casos abiertos dentro de fecha de entrega (SLA) -->
                    <div class="h-area-metric">
                        <span class="h-area-metric-lbl">Casos dentro de fecha l&iacute;mite</span>
                        <asp:Label ID="lblNivelServicio" runat="server" Text="0%" CssClass="h-area-metric-val" ForeColor="#16a34a"></asp:Label>
                        <div class="h-progress-wrap"><span id="barNivelServicio" runat="server"></span></div>
                    </div>
                </div>
            </article>
        </section>

        <!-- 4. BANDEJA PRIORITARIA COMPLETA (TODOS LOS CASOS ABIERTOS) -->
        <details id="todos-casos-abiertos" class="h-card h-full-queue">
            <summary>
                <div style="display:flex;align-items:center;gap:10px;">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
                        <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline>
                        <line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line><polyline points="10 9 9 9 8 9"></polyline>
                    </svg>
                    <span>Bandeja prioritaria completa</span>
                    <span style="font-size:.76rem;color:#0369a1;background:#e0f2fe;padding:2px 8px;border-radius:999px;border:1px solid #bae6fd;">
                        <asp:Label ID="lblResultados" runat="server"></asp:Label>
                    </span>
                </div>
                <span style="font-size:.78rem;font-weight:700;color:#0284c7;">Abrir bandeja &darr;</span>
            </summary>
            <div class="h-table-wrap">
                <asp:GridView ID="gvCasos" runat="server" AutoGenerateColumns="false" CssClass="h-table" GridLines="None" AllowPaging="true" PageSize="15" OnPageIndexChanging="gvCasos_PageIndexChanging" OnRowDataBound="gvCasos_RowDataBound">
                    <Columns>
                        <asp:TemplateField HeaderText="Prioridad">
                            <ItemTemplate>
                                <span class='<%# GetValuePriorityCss(Eval("NivelPrioridadValor")) %>'><%# GetValuePriorityText(Eval("NivelPrioridadValor")) %></span>
                                <span class="sc-value-amount"><%# FormatClientValue(Eval("ValorCliente")) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Proceso">
                            <ItemTemplate>
                                <asp:HyperLink ID="lnkProceso" runat="server" Text='<%# Eval("Proceso") %>' NavigateUrl='<%# "~/GestionTributaria/PrincipalFlujo.aspx?servicio=" + Eval("COD") %>' Font-Bold="true" ForeColor="#0284c7"></asp:HyperLink>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                        <asp:BoundField DataField="EstadoProceso" HeaderText="Estado" />
                        
                        <asp:BoundField DataField="FechaLimite" HeaderText="Entrega del servicio" DataFormatString="{0:dd/MM/yyyy}" HtmlEncode="false" />
                        <asp:TemplateField HeaderText="Estado de entrega">
                            <ItemTemplate>
                                <span class='<%# GetRiskCss(Eval("Riesgo")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Riesgo"))) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acción">
                            <ItemTemplate>
                                <asp:HyperLink ID="lnkAbrir" runat="server" Text="Abrir caso &rarr;" NavigateUrl='<%# "~/GestionTributaria/PrincipalFlujo.aspx?servicio=" + Eval("COD") %>' CssClass="h-header-link"></asp:HyperLink>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate>
                        <div class="h-empty-state">No hay casos abiertos que coincidan con los filtros seleccionados.</div>
                    </EmptyDataTemplate>
                </asp:GridView>
            </div>
        </details>

        <!-- 5. ACCIONES RÁPIDAS -->
        <nav class="h-actions-card" aria-label="Acciones rápidas">
            <div class="h-actions-title">Acciones r&aacute;pidas</div>
            <div class="h-quick-actions">
                <a class="radPreventDecorate h-btn-secondary" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE") %>">
                    + Gestiones devueltas
                </a>
                <a class="radPreventDecorate h-btn-secondary" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">
                    + Bandeja de casos
                </a>
                <a class="radPreventDecorate h-btn-secondary" href="<%= ResolveUrl("~/GestionTributaria/gtToDo.aspx") %>">
                    + Nueva tarea
                </a>
                <a class="radPreventDecorate h-btn-secondary" href="<%= ResolveUrl("~/GestionTributaria/Oportunidades.aspx?vista=crear") %>">
                    + Nuevo cliente
                </a>
                <a class="radPreventDecorate h-btn-secondary" href="<%= ResolveUrl("~/GestionTributaria/Oportunidades.aspx") %>">
                    + Nueva venta
                </a>
            </div>
        </nav>
    </div>

    <script>
        (function () {
            var dashboard = document.getElementById('scPage');
            if (!dashboard) return;

            // 1. Asegurar visualización correcta de Empty States
            function asegurarEmptyStates() {
                var check = function (parentSel, itemSel, emptySel) {
                    var parent = dashboard.querySelector(parentSel);
                    var empty = dashboard.querySelector(emptySel);
                    if (parent && empty) {
                        var items = parent.querySelectorAll(itemSel);
                        empty.style.display = (items.length === 0) ? 'block' : 'none';
                    }
                };
                check('.sc-gestiones-list', '.h-gest-row', '.sc-empty-gestiones');
                check('.sc-pending-list', '.h-client-card', '.sc-empty-clientes');
                check('.sc-agenda-list', '.h-agenda-item', '.sc-empty-agenda');
                check('.sc-comunicaciones-pendientes', '.sc-comm-row', '.sc-empty-comm');
            }
            asegurarEmptyStates();

            // 2. Conmutación de pestañas en Últimas Conversaciones (Por responder vs Recientes)
            dashboard.addEventListener('click', function (event) {
                var btnComm = event.target.closest('[data-sc-comunicacion]');
                if (btnComm) {
                    var recientes = btnComm.getAttribute('data-sc-comunicacion') === 'recientes';
                    var pnlPendientes = dashboard.querySelector('.sc-comunicaciones-pendientes');
                    var pnlRecientes = dashboard.querySelector('.sc-comunicaciones-recientes');

                    if (pnlPendientes) pnlPendientes.hidden = recientes;
                    if (pnlRecientes) pnlRecientes.hidden = !recientes;

                    dashboard.querySelectorAll('[data-sc-comunicacion]').forEach(function (btn) {
                        var activo = (btn === btnComm);
                        btn.classList.toggle('is-active', activo);
                        btn.setAttribute('aria-selected', activo ? 'true' : 'false');
                    });
                }
            });

            // 3. Control de "Mostrar más / Mostrar menos" en Conversaciones
            var commRows = dashboard.querySelectorAll('.sc-comunicaciones-pendientes tbody tr.sc-comm-row');
            var btnToggleComm = document.getElementById('btnToggleComm');
            var lblToggleText = document.getElementById('lblToggleCommText');

            if (btnToggleComm && commRows.length > 5) {
                btnToggleComm.style.display = 'inline-flex';
                var hiddenCount = commRows.length - 5;
                lblToggleText.innerHTML = 'Mostrar ' + hiddenCount + ' m&aacute;s &darr;';
                var commExpanded = false;

                btnToggleComm.addEventListener('click', function () {
                    commExpanded = !commExpanded;
                    for (var i = 5; i < commRows.length; i++) {
                        commRows[i].style.display = commExpanded ? '' : 'none';
                    }
                    lblToggleText.innerHTML = commExpanded
                        ? 'Mostrar menos &uarr;'
                        : 'Mostrar ' + hiddenCount + ' m&aacute;s &darr;';
                });
            }

            // 4. Actualización de Agenda en foco
            function actualizarAgenda() {
                if (document.hidden || typeof __doPostBack !== 'function') return;
                if (typeof Sys !== 'undefined' && Sys.WebForms &&
                    Sys.WebForms.PageRequestManager.getInstance().get_isInAsyncPostBack()) return;
                __doPostBack('<%= tmrAgenda.UniqueID %>', '');
            }
            window.addEventListener('focus', actualizarAgenda);
            document.addEventListener('visibilitychange', actualizarAgenda);
        })();
    </script>
</asp:Content>
