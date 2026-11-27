<%@ Page Title="Liquidaciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Liquidaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.Liquidaciones" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css" />
    <style>
        .nn-liquidacion-resumen{width:100%;max-width:760px;border-collapse:collapse;font-size:13px}
        .nn-liquidacion-resumen td{padding:9px 12px;border-bottom:1px solid #e2e8f0}
        .nn-liquidacion-resumen td:last-child{text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}
        .nn-liquidacion-resumen tr:last-child{background:#eff6ff;font-size:17px;font-weight:800;color:#1d4ed8}
        /* Nuevo Documento Formal de Liquidación al Cliente */
        .nn-doc-sheet {
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-top: 5px solid #1e3a8a;
            border-radius: 10px;
            padding: 24px 26px;
            margin-bottom: 22px;
            box-shadow: 0 6px 20px rgba(15, 23, 42, 0.06);
        }
        .nn-doc-topbar {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 16px;
            flex-wrap: wrap;
            padding-bottom: 16px;
            border-bottom: 1px solid #e2e8f0;
            margin-bottom: 16px;
        }
        .nn-doc-brand {
            display: flex;
            align-items: center;
            gap: 14px;
            min-width: 0;
        }
        .nn-doc-logo {
            height: 44px;
            width: auto;
            object-fit: contain;
        }
        .nn-doc-title {
            margin: 0;
            font-size: 16px;
            font-weight: 800;
            color: #0f172a;
            letter-spacing: 0.01em;
        }
        .nn-doc-subtitle {
            margin: 2px 0 0;
            font-size: 11.5px;
            font-weight: 700;
            color: #1e40af;
            letter-spacing: 0.03em;
        }
        .nn-doc-actions-bar {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }
        .nn-btn-teal {
            background: #0f766e;
            color: #ffffff !important;
            border-color: #0f766e;
            box-shadow: 0 2px 6px rgba(15, 118, 110, 0.22);
        }
        .nn-btn-teal:hover {
            background: #0d9488;
            border-color: #0d9488;
            color: #ffffff !important;
            transform: translateY(-1px);
        }
        .nn-doc-meta-box {
            display: grid;
            grid-template-columns: minmax(0, 2fr) minmax(220px, 1fr);
            gap: 14px 20px;
            background: #f8fafc;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 14px 16px;
            margin-bottom: 18px;
        }
        @media (max-width: 768px) {
            .nn-doc-meta-box {
                grid-template-columns: 1fr;
            }
        }
        /* Vista previa documento estilo Imagen 1 */
        .nn-doc-toolbar-ext {
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px;
            padding: 10px 14px;
            background: #f8fafc;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            margin-bottom: 12px;
        }
        .nn-doc-paper {
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            padding: 20px 24px 22px;
            box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
        }
        .nn-doc-v1-head {
            display: flex;
            justify-content: space-between;
            align-items: baseline;
            flex-wrap: wrap;
            gap: 12px;
            padding-bottom: 8px;
            border-bottom: 2px solid #0f172a;
        }
        .nn-doc-v1-client {
            font-size: 16px;
            font-weight: 800;
            color: #0f172a;
        }
        .nn-doc-v1-num {
            font-size: 15px;
            font-weight: 700;
            color: #0f172a;
        }
        .nn-doc-v1-codrow {
            display: flex;
            gap: 90px;
            align-items: center;
            padding: 8px 12px;
            font-size: 13.5px;
            font-weight: 800;
            color: #0f172a;
        }
        .nn-doc-econ-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
            margin-bottom: 6px;
        }
        .nn-doc-econ-table td {
            padding: 7px 12px;
            color: #0f172a;
            border: none;
        }
        .nn-doc-econ-table tr:nth-child(even) td {
            background: #eef2f7;
        }
        .nn-doc-econ-table td:last-child {
            text-align: right;
            white-space: nowrap;
            font-variant-numeric: tabular-nums;
            font-weight: 500;
            width: 160px;
        }
        .nn-doc-econ-table tr.nn-doc-row-bold td {
            font-weight: 700;
            background: #ffffff !important;
        }
        .nn-doc-econ-table tr.nn-doc-row-subtotal td {
            background: #dfe5ed !important;
            color: #0f172a;
            font-weight: 800;
            font-size: 13.5px;
            border-top: 1.5px solid #475569;
            border-bottom: 1.5px solid #475569;
        }
        .nn-doc-services-wrap {
            overflow-x: auto;
            margin-top: 4px;
            margin-bottom: 8px;
        }
        .nn-doc-services-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 12.5px;
        }
        .nn-doc-services-table th {
            background: #f8fafc;
            color: #475569;
            font-size: 11px;
            font-weight: 700;
            padding: 6px 12px;
            border-bottom: 1px solid #cbd5e1;
            text-align: left;
            white-space: nowrap;
        }
        .nn-doc-services-table td {
            padding: 6px 12px;
            color: #0f172a;
            border: none;
        }
        .nn-doc-services-table tbody tr:nth-child(even) td {
            background: #eef2f7;
        }
        .nn-doc-services-table tfoot tr.nn-doc-srv-total td {
            border-top: 1.5px solid #334155;
            background: #ffffff !important;
            color: #0f172a;
            font-weight: 800;
            font-size: 13px;
            padding-top: 9px;
            padding-bottom: 8px;
        }
        .nn-doc-v1-liquido {
            background: #05a89b;
            color: #ffffff;
            padding: 12px 16px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 12px;
            margin-top: 4px;
        }
        .nn-doc-v1-liquido-title {
            font-size: 18px;
            font-weight: 800;
            letter-spacing: 0.02em;
        }
        .nn-doc-v1-liquido-val {
            font-size: 20px;
            font-weight: 800;
            font-variant-numeric: tabular-nums;
        }
        .nn-doc-v1-acceptance {
            margin-top: 10px;
            background: #fefce8;
            color: #1e293b;
            text-align: center;
            padding: 14px 16px 22px;
            font-size: 12.5px;
            font-style: italic;
        }
        /* Etapa 5: Resumen Económico y Control Operativo */
        .nn-ctrl-econ-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(220px, 1fr));
            gap: 14px;
            margin-bottom: 18px;
        }
        @media (max-width: 960px) {
            .nn-ctrl-econ-grid { grid-template-columns: 1fr; }
        }
        .nn-ctrl-econ-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 16px 18px;
            box-shadow: 0 1px 4px rgba(15, 23, 42, 0.05);
            border-top: 4px solid #1e3a8a;
            display: flex;
            flex-direction: column;
            gap: 6px;
        }
        .nn-ctrl-econ-card.card-transfer { border-top-color: #0f766e; }
        .nn-ctrl-econ-card.card-services { border-top-color: #2563eb; }
        .nn-ctrl-econ-card.card-sri { border-top-color: #b45309; }
        .nn-ctrl-econ-label {
            font-size: 11.5px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            color: #475569;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
        }
        .nn-ctrl-econ-val {
            font-size: 24px;
            font-weight: 800;
            color: #0f172a;
            font-variant-numeric: tabular-nums;
            line-height: 1.2;
        }
        .nn-ctrl-econ-card.card-transfer .nn-ctrl-econ-val { color: #0f766e; }
        .nn-ctrl-econ-card.card-services .nn-ctrl-econ-val { color: #1d4ed8; }
        .nn-ctrl-econ-card.card-sri .nn-ctrl-econ-val { color: #92400e; font-size: 18px; }
        .nn-ctrl-econ-sub {
            font-size: 12px;
            color: #475569;
            line-height: 1.4;
        }
        .nn-ctrl-split-list {
            display: flex;
            flex-direction: column;
            gap: 4px;
            margin-top: 4px;
            padding-top: 6px;
            border-top: 1px dashed #e2e8f0;
            font-size: 12px;
            color: #334155;
        }
        .nn-ctrl-split-item {
            display: flex;
            justify-content: space-between;
            gap: 8px;
            font-variant-numeric: tabular-nums;
        }
        .nn-badge-info {
            background: #e0f2fe;
            color: #0369a1;
        }
        .nn-badge-danger {
            background: #fee2e2;
            color: #991b1b;
        }
        .nn-num-col {
            text-align: right !important;
            white-space: nowrap;
            font-variant-numeric: tabular-nums;
        }
        .nn-pager td {
            padding: 10px 8px !important;
            background: #f8fafc !important;
            text-align: right !important;
        }
        .nn-pager table { display: inline-table; margin: 0; }
        .nn-pager a, .nn-pager span {
            display: inline-block;
            padding: 4px 10px;
            margin: 0 2px;
            border-radius: 6px;
            font-size: 12px;
            font-weight: 700;
            border: 1px solid #cbd5e1;
            text-decoration: none;
            color: #334155;
            background: #ffffff;
        }
        .nn-pager span {
            background: #1e3a8a;
            border-color: #1e3a8a;
            color: #ffffff;
        }
        .nn-grid th a {
            color: #1e293b;
            text-decoration: none;
        }
        .nn-grid th a:hover {
            color: #2563eb;
            text-decoration: underline;
        }
        .nn-doc-econ-table tr.nn-doc-row-neg td {
            color: #991b1b;
        }
        .nn-doc-econ-table tr.nn-doc-row-subtotal td {
            background: #eff6ff !important;
            color: #1d4ed8;
            font-weight: 800;
            font-size: 13.5px;
            border-top: 1.5px solid #93c5fd;
            border-bottom: 1.5px solid #93c5fd;
        }
        .nn-doc-services-wrap {
            overflow-x: auto;
            border: 1px solid #cbd5e1;
            border-top: none;
            border-radius: 0 0 6px 6px;
            margin-bottom: 16px;
        }
        .nn-doc-services-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 12.5px;
        }
        .nn-doc-services-table th {
            background: #f1f5f9;
            color: #1e3a8a;
            font-size: 11px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            padding: 8px 10px;
            border-bottom: 1.5px solid #cbd5e1;
            text-align: left;
            white-space: nowrap;
        }
        .nn-doc-services-table td {
            padding: 8px 10px;
            border-bottom: 1px solid #e2e8f0;
            vertical-align: middle;
            color: #0f172a;
        }
        .nn-doc-services-table tbody tr:nth-child(even) td {
            background: #f8fafc;
        }
        .nn-doc-services-table tbody tr.nn-doc-srv-principal td {
            background: #f0f9ff;
        }
        .nn-doc-srv-tag {
            display: inline-block;
            margin-top: 2px;
            font-size: 10.5px;
            color: #64748b;
            font-weight: 600;
        }
        .nn-doc-period-pill {
            display: inline-block;
            padding: 2px 8px;
            border-radius: 999px;
            background: #e0f2fe;
            color: #0369a1;
            font-size: 11px;
            font-weight: 700;
            white-space: nowrap;
        }
        .nn-doc-services-table tfoot td {
            background: #f8fafc;
            font-size: 12px;
            color: #475569;
            padding: 7px 10px;
            border-top: 1px solid #cbd5e1;
        }
        .nn-doc-services-table tfoot tr.nn-doc-srv-total td {
            background: #fef2f2;
            color: #991b1b;
            font-weight: 800;
            font-size: 13px;
            border-top: 1.5px solid #fca5a5;
        }
        .nn-doc-liquido-box {
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 16px;
            flex-wrap: wrap;
            background: linear-gradient(135deg, #0f766e 0%, #0d9488 100%);
            color: #ffffff;
            border-radius: 8px;
            padding: 16px 20px;
            margin-bottom: 14px;
            box-shadow: 0 4px 12px rgba(15, 118, 110, 0.22);
        }
        .nn-doc-liquido-title {
            font-size: 15px;
            font-weight: 800;
            letter-spacing: 0.03em;
            text-transform: uppercase;
        }
        .nn-doc-liquido-sub {
            font-size: 11.5px;
            color: #ccfbf1;
            margin-top: 2px;
        }
        .nn-doc-liquido-val {
            font-size: 22px;
            font-weight: 800;
            font-variant-numeric: tabular-nums;
            white-space: nowrap;
        }
        .nn-doc-bank-box {
            background: #f8fafc;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            padding: 10px 14px;
            font-size: 12px;
            color: #1e293b;
            margin-bottom: 12px;
        }
        .nn-doc-acceptance {
            background: #f0fdf4;
            border: 1px solid #86efac;
            color: #166534;
            border-radius: 6px;
            padding: 10px 14px;
            font-size: 12.5px;
            font-weight: 700;
            text-align: center;
        }
        .nn-doc-draft-warn {
            background: #fffbeb;
            border: 1px solid #fcd34d;
            color: #92400e;
            border-radius: 6px;
            padding: 8px 12px;
            font-size: 12px;
            font-weight: 600;
            margin-bottom: 12px;
        }
        /* Administración de servicios y modales Etapa 3 */
        .nn-principal-callout {
            background: #f0f9ff;
            border: 1px solid #bae6fd;
            border-left: 4px solid #0284c7;
            border-radius: 8px;
            padding: 12px 14px;
            margin-bottom: 14px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 12px;
        }
        .nn-principal-callout-tag {
            display: inline-block;
            font-size: 10px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            background: #e0f2fe;
            color: #0369a1;
            padding: 2px 8px;
            border-radius: 999px;
            margin-bottom: 4px;
        }
        .nn-badge-cartera {
            display: inline-block;
            padding: 2px 8px;
            border-radius: 999px;
            font-size: 10.5px;
            font-weight: 700;
            background: #dbeafe;
            color: #1e40af;
            white-space: nowrap;
        }
        .nn-badge-manual {
            display: inline-block;
            padding: 2px 8px;
            border-radius: 999px;
            font-size: 10.5px;
            font-weight: 700;
            background: #fef3c7;
            color: #92400e;
            white-space: nowrap;
        }
        .nn-btn-edit-outline {
            background: #ffffff;
            color: #0284c7 !important;
            border: 1px solid #7dd3fc;
        }
        .nn-btn-edit-outline:hover {
            background: #f0f9ff;
            border-color: #0284c7;
        }
        .nn-btn-danger-outline {
            background: #ffffff;
            color: #dc2626 !important;
            border: 1px solid #fca5a5;
        }
        .nn-btn-danger-outline:hover {
            background: #fef2f2;
            border-color: #dc2626;
        }
        .nn-btn-danger {
            background: #dc2626;
            color: #ffffff !important;
            border-color: #dc2626;
        }
        .nn-btn-danger:hover {
            background: #b91c1c;
            border-color: #b91c1c;
        }
        .nn-modal-backdrop {
            position: fixed;
            inset: 0;
            background: rgba(15, 23, 42, 0.58);
            backdrop-filter: blur(3px);
            z-index: 99990;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 16px;
        }
        .nn-modal-card {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #cbd5e1;
            box-shadow: 0 24px 60px rgba(15, 23, 42, 0.32);
            width: min(640px, 100%);
            max-height: calc(100vh - 32px);
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }
        .nn-modal-head {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 14px 20px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
        }
        .nn-modal-head h4 {
            margin: 0;
            font-size: 15px;
            font-weight: 800;
            color: #1e3a8a;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .nn-modal-close {
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            color: #475569;
            font-size: 16px;
            font-weight: 700;
            line-height: 1;
            padding: 4px 10px;
            cursor: pointer;
        }
        .nn-modal-close:hover {
            background: #f1f5f9;
            color: #0f172a;
        }
        .nn-modal-body {
            padding: 18px 20px;
            overflow-y: auto;
            display: grid;
            gap: 14px;
        }
        .nn-modal-info-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 10px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 12px;
            font-size: 12.5px;
        }
        @media (max-width: 560px) {
            .nn-modal-info-grid {
                grid-template-columns: 1fr;
            }
        }
        .nn-modal-foot {
            display: flex;
            justify-content: flex-end;
            gap: 10px;
            flex-wrap: wrap;
            padding: 12px 20px;
            background: #f8fafc;
            border-top: 1px solid #e2e8f0;
        }
        .nn-lock-banner {
            background: #fef2f2;
            border: 1px solid #fecaca;
            color: #991b1b;
            border-radius: 8px;
            padding: 10px 14px;
            font-size: 12.5px;
            font-weight: 600;
            margin-bottom: 12px;
        }
        /* Vista general modernizada Etapa 4 */
        .nn-page-shell {
            width: 100%;
            max-width: 1520px;
            margin: 0 auto;
        }
        .nn-hero-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 14px;
            background: linear-gradient(135deg, #ffffff 0%, #f8fafc 100%);
            border: 1px solid #cbd5e1;
            border-left: 5px solid #1e3a8a;
            border-radius: 12px;
            padding: 18px 22px;
            margin-bottom: 18px;
            box-shadow: 0 3px 10px rgba(15, 23, 42, 0.04);
        }
        .nn-hero-title {
            margin: 0;
            font-size: 20px;
            font-weight: 800;
            color: #1e3a8a;
            letter-spacing: -0.01em;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .nn-hero-sub {
            margin: 4px 0 0;
            font-size: 13px;
            color: #475569;
        }
        .nn-hero-meta {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
        }
        .nn-updated-pill {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 5px 12px;
            border-radius: 999px;
            background: #eff6ff;
            border: 1px solid #bfdbfe;
            color: #1e40af;
            font-size: 11.5px;
            font-weight: 700;
        }
        .nn-nav-tabs {
            display: flex;
            gap: 8px;
            flex-wrap: wrap;
            border-bottom: 2px solid #cbd5e1;
            margin-bottom: 18px;
        }
        .nn-nav-tab {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            padding: 10px 18px;
            font-size: 13.5px;
            font-weight: 700;
            color: #64748b;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-bottom: none;
            border-radius: 8px 8px 0 0;
            cursor: pointer;
            margin-bottom: -2px;
            transition: all 0.15s ease;
        }
        .nn-nav-tab:hover {
            color: #1e3a8a;
            background: #ffffff;
        }
        .nn-nav-tab.active {
            color: #1e3a8a;
            background: #ffffff;
            border-color: #cbd5e1;
            border-top: 3px solid #2563eb;
            border-bottom: 2px solid #ffffff;
        }
        .nn-tab-pill-soon {
            font-size: 10px;
            font-weight: 800;
            text-transform: uppercase;
            padding: 2px 7px;
            border-radius: 999px;
            background: #e2e8f0;
            color: #475569;
        }
        .nn-kpi-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 14px;
            margin-bottom: 18px;
        }
        @media (max-width: 1024px) {
            .nn-kpi-grid {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }
        }
        @media (max-width: 580px) {
            .nn-kpi-grid {
                grid-template-columns: 1fr;
            }
        }
        .nn-kpi-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-top: 4px solid #1e3a8a;
            border-radius: 10px;
            padding: 14px 16px;
            box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
            display: flex;
            flex-direction: column;
            gap: 4px;
        }
        .nn-kpi-card.kpi-pending { border-top-color: #d97706; }
        .nn-kpi-card.kpi-done { border-top-color: #15803d; }
        .nn-kpi-card.kpi-warn { border-top-color: #dc2626; }
        .nn-kpi-head {
            display: flex;
            justify-content: space-between;
            align-items: center;
            font-size: 11px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            color: #475569;
        }
        .nn-kpi-val {
            font-size: 26px;
            font-weight: 800;
            color: #0f172a;
            line-height: 1.15;
            font-variant-numeric: tabular-nums;
        }
        .nn-kpi-card.kpi-total .nn-kpi-val { color: #1e3a8a; }
        .nn-kpi-card.kpi-pending .nn-kpi-val { color: #b45309; }
        .nn-kpi-card.kpi-done .nn-kpi-val { color: #15803d; }
        .nn-kpi-card.kpi-warn .nn-kpi-val { color: #b91c1c; }
        .nn-kpi-sub {
            font-size: 11.5px;
            color: #64748b;
            line-height: 1.3;
        }
        .nn-selected-bar {
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px 18px;
            background: #f0f9ff;
            border: 1px solid #bae6fd;
            border-radius: 10px;
            padding: 12px 16px;
            margin-bottom: 18px;
        }
        .nn-collapsible-head {
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
            cursor: pointer;
            user-select: none;
            font-size: 13.5px;
            font-weight: 700;
            color: #1e40af;
            padding-bottom: 8px;
            border-bottom: 1px solid #e2e8f0;
        }
        .nn-collapsible-body {
            padding-top: 16px;
        }
        .nn-badge-warn {
            background: #fee2e2;
            color: #991b1b;
        }
        .nn-card {
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 4px 16px rgba(15, 23, 42, 0.06);
            border: 1px solid #e2e8f0;
            padding: 24px;
            margin-bottom: 24px;
        }
        .nn-card-title {
            font-size: 17px;
            font-weight: 700;
            color: #0f172a;
            margin-bottom: 18px;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .nn-filters {
            display: flex;
            flex-wrap: wrap;
            gap: 12px;
            align-items: flex-end;
            margin-bottom: 20px;
            padding: 16px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
        }
        .nn-grid {
            width: 100%;
            border-collapse: separate;
            border-spacing: 0;
            font-size: 12.5px;
        }
        .nn-grid th {
            background: #f1f5f9;
            color: #1e293b;
            font-weight: 700;
            text-align: left;
            padding: 9px 10px;
            border-bottom: 2px solid #e2e8f0;
            white-space: nowrap;
        }
        .nn-grid td {
            padding: 8px 10px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .nn-grid tr:hover td {
            background: #f8fafc;
        }
        /* Tabla principal liquidaciones */
        .nn-grid-scroll {
            width: 100%;
            overflow-x: auto;
            -webkit-overflow-scrolling: touch;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
        }
        .nn-grid-liq {
            width: 100%;
            min-width: 1560px;
            table-layout: auto;
        }
        .nn-grid-liq th {
            white-space: nowrap;
            font-size: 12px;
            padding: 10px 12px;
            vertical-align: middle;
        }
        .nn-grid-liq td {
            font-size: 12px;
            padding: 9px 12px;
            vertical-align: middle;
            white-space: nowrap;
            line-height: 1.35;
        }
        .nn-grid-liq td.wrap-cell {
            white-space: normal;
            word-break: normal;
            overflow-wrap: normal;
        }
        .nn-col-cliente { min-width: 220px; max-width: 280px; }
        .nn-col-servicio { min-width: 270px; max-width: 340px; }
        .nn-col-institucion { min-width: 145px; }
        .nn-col-periodo { min-width: 125px; }
        .nn-col-contestacion { min-width: 185px; }
        .nn-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 8px 18px;
            border-radius: 6px;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            border: 1px solid transparent;
            text-decoration: none;
            transition: all 0.15s ease;
            gap: 6px;
        }
        .nn-btn-primary {
            background: #2563eb;
            color: #ffffff;
            box-shadow: 0 2px 6px rgba(37,99,235,0.18);
        }
        .nn-btn-primary:hover {
            background: #1d4ed8;
            box-shadow: 0 4px 12px rgba(37,99,235,0.28);
            transform: translateY(-1px);
        }
        .nn-btn-secondary {
            background: #f1f5f9;
            color: #475569;
            border-color: #cbd5e1;
        }
        .nn-btn-secondary:hover {
            background: #e2e8f0;
            color: #1e293b;
        }
        .nn-btn-copy {
            background: #0284c7;
            color: #ffffff;
            box-shadow: 0 2px 6px rgba(2,132,199,0.18);
        }
        .nn-btn-copy:hover {
            background: #0369a1;
            color: #ffffff;
            transform: translateY(-1px);
        }
        .nn-btn-outline {
            background: #ffffff;
            color: #64748b;
            border-color: #cbd5e1;
        }
        .nn-btn-outline:hover {
            background: #f8fafc;
            color: #334155;
            border-color: #94a3b8;
        }
        .nn-btn-sm {
            padding: 4px 10px;
            font-size: 12px;
        }
        .nn-badge {
            display: inline-block;
            padding: 3px 8px;
            border-radius: 12px;
            font-size: 11px;
            font-weight: 700;
            text-align: center;
        }
        .nn-badge-ok {
            background: #dcfce7;
            color: #15803d;
        }
        .nn-badge-pending {
            background: #fef3c7;
            color: #b45309;
        }
        .nn-bandeja-toolbar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 10px 14px;
            margin-bottom: 12px;
            padding: 10px 14px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
        }
        .nn-chip-groups {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 10px 16px;
        }
        .nn-chip-group {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 6px;
        }
        .nn-chip-group-label {
            font-size: 10.5px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: .04em;
            color: #64748b;
            margin-right: 2px;
        }
        .nn-chip-divider {
            width: 1px;
            height: 22px;
            background: #cbd5e1;
        }
        .nn-chip-btn {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            padding: 4px 10px;
            border-radius: 999px;
            font-size: 12px;
            font-weight: 600;
            text-decoration: none;
            cursor: pointer;
            border: 1px solid transparent;
            transition: all .15s ease;
        }
        .nn-chip-btn:hover {
            filter: brightness(0.97);
            transform: translateY(-1px);
        }
        .nn-chip-muted {
            background: #f1f5f9;
            color: #475569;
            border-color: #cbd5e1;
        }
        .nn-chip-active {
            border-color: #1e3a8a !important;
            box-shadow: 0 0 0 2px rgba(30, 58, 138, 0.18);
        }
        .nn-bandeja-resumen {
            font-size: 11.5px;
            color: #475569;
            font-weight: 500;
        }
        .nn-alert {
            padding: 12px 16px;
            border-radius: 8px;
            margin-bottom: 16px;
            font-size: 13px;
            line-height: 1.4;
        }
        .nn-alert-success {
            background: #f0fdf4;
            color: #166534;
            border: 1px solid #bbf7d0;
        }
        .nn-alert-error {
            background: #fef2f2;
            color: #991b1b;
            border: 1px solid #fecaca;
        }
        .nn-form-grid {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 14px 18px;
            align-items: start;
        }
        @media (max-width: 1024px) {
            .nn-form-grid {
                grid-template-columns: repeat(2, 1fr);
            }
        }
        @media (max-width: 640px) {
            .nn-form-grid {
                grid-template-columns: 1fr;
            }
        }
        .nn-field {
            display: flex;
            flex-direction: column;
            min-width: 0;
        }
        .nn-field label {
            display: block;
            font-size: 11px;
            font-weight: 700;
            color: #1e3a8a;
            text-transform: uppercase;
            letter-spacing: 0.035em;
            margin-bottom: 5px;
            min-height: 16px;
            line-height: 16px;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }
        .nn-input {
            width: 100%;
            height: 38px;
            padding: 8px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            font-size: 13px;
            box-sizing: border-box;
            background: #fff;
            color: #0f172a;
            transition: border-color 0.15s ease, box-shadow 0.15s ease;
        }
        .nn-input:focus {
            border-color: #2563eb;
            box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.15);
            outline: none;
        }
        .nn-calc-hint {
            display: block;
            font-size: 11px;
            color: #64748b;
            margin-top: 4px;
            min-height: 14px;
            line-height: 14px;
            font-style: italic;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }
        .nn-calc-hint.nn-empty-hint {
            visibility: hidden;
        }
        .nn-section-box {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 20px;
            margin-bottom: 20px;
        }
        .nn-section-head {
            font-size: 13.5px;
            font-weight: 700;
            color: #1e40af;
            margin-bottom: 16px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            border-bottom: 1px solid #e2e8f0;
            padding-bottom: 8px;
        }
        .nn-actions {
            display: flex;
            justify-content: flex-end;
            gap: 12px;
            margin-top: 24px;
            padding-top: 18px;
            border-top: 1px solid #e2e8f0;
            align-items: center;
        }
        .nn-btn-cancel::before  { font-family: "bootstrap-icons"; content: "\F62A"; margin-right: 5px; font-size: 13px; }
        .nn-btn-draft::before   { font-family: "bootstrap-icons"; content: "\F4C3"; margin-right: 5px; font-size: 13px; }
        .nn-btn-save::before    { font-family: "bootstrap-icons"; content: "\F26E"; margin-right: 5px; font-size: 13px; }
        .nn-btn-search::before  { font-family: "bootstrap-icons"; content: "\F52A"; margin-right: 5px; font-size: 13px; }
        .nn-btn-clear::before   { font-family: "bootstrap-icons"; content: "\F659"; margin-right: 5px; font-size: 13px; }
        .nn-btn-manage::before  { font-family: "bootstrap-icons"; content: "\F4CA"; margin-right: 5px; font-size: 12px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<asp:UpdatePanel ID="upLiquidaciones" runat="server" UpdateMode="Conditional">
<ContentTemplate>
<div class="nn-page-shell">
    <!-- ENCABEZADO PRINCIPAL -->
    <div class="nn-hero-header">
        <div>
            <h2 class="nn-hero-title">
                <i class="bi bi-cash-coin" style="color:#2563eb;"></i> NÚMEROS ASESORES | GESTIÓN DE LIQUIDACIONES
            </h2>
            <p class="nn-hero-sub">
                Emisión de liquidaciones al cliente, deducción de servicios y cartera, descarga en PDF y control de transferencias.
            </p>
        </div>
        <div class="nn-hero-meta">
            <span class="nn-updated-pill">
                <i class="bi bi-clock"></i> <asp:Label ID="lblUltimaActualizacion" runat="server" Text="Actualizado: —" />
            </span>
            <asp:Button ID="btnActualizarVista" runat="server" Text="Actualizar" CssClass="nn-btn nn-btn-outline nn-btn-sm" CausesValidation="false" OnClick="btnBuscar_Click" />
        </div>
    </div>

    <!-- MENSAJES DE ALERTA -->
    <asp:Panel ID="pnlMensaje" runat="server" Visible="false">
        <div id="divAlert" runat="server" class="nn-alert">
            <asp:Literal ID="litMensaje" runat="server" />
        </div>
    </asp:Panel>

    <!-- NAVEGACIÓN POR PESTAÑAS -->
    <asp:HiddenField ID="hfTabActiva" runat="server" Value="emision" />
    <div class="nn-nav-tabs" role="tablist">
        <button type="button" id="tabBtnEmision" class="nn-nav-tab active" onclick="nnCambiarTab('emision');">
            <i class="bi bi-file-earmark-text"></i> Emisión y Documento de Liquidación
        </button>
        <button type="button" id="tabBtnControl" class="nn-nav-tab" onclick="nnCambiarTab('control');">
            <i class="bi bi-bar-chart-line"></i> Totales Pendientes y Control Operativo
            <asp:Label ID="lblTabControlBadge" runat="server" CssClass="nn-tab-pill-soon" Text="0" />
        </button>
    </div>

    <!-- PESTAÑA 1: EMISIÓN Y DOCUMENTO DE LIQUIDACIÓN -->
    <asp:Panel ID="pnlTabEmision" runat="server">
        <!-- TARJETAS DE INDICADORES GENERALES (CLICKEABLES PARA FILTRAR) -->
        <div class="nn-kpi-grid">
            <asp:LinkButton ID="btnKpiTotal" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="TODOS" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-kpi-card kpi-total" style="text-decoration:none; cursor:pointer; display:block;">
                <div class="nn-kpi-head">
                    <span>Total de Liquidaciones</span>
                    <i class="bi bi-collection" style="color:#1e3a8a; font-size:15px;"></i>
                </div>
                <div class="nn-kpi-val"><asp:Label ID="lblKpiTotal" runat="server" Text="0" /></div>
                <div class="nn-kpi-sub">Universo filtrado en bandeja</div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnKpiPendientes" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="PENDIENTES" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-kpi-card kpi-pending" style="text-decoration:none; cursor:pointer; display:block;">
                <div class="nn-kpi-head">
                    <span>Pendientes</span>
                    <i class="bi bi-hourglass-split" style="color:#d97706; font-size:15px;"></i>
                </div>
                <div class="nn-kpi-val"><asp:Label ID="lblKpiPendientes" runat="server" Text="0" /></div>
                <div class="nn-kpi-sub">Pendientes de transferencia / cierre</div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnKpiRealizadas" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="FINALIZADOS" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-kpi-card kpi-done" style="text-decoration:none; cursor:pointer; display:block;">
                <div class="nn-kpi-head">
                    <span>Realizadas</span>
                    <i class="bi bi-check-circle-fill" style="color:#15803d; font-size:15px;"></i>
                </div>
                <div class="nn-kpi-val"><asp:Label ID="lblKpiRealizadas" runat="server" Text="0" /></div>
                <div class="nn-kpi-sub">Finalizadas o acreditadas (F)</div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnKpiConNovedad" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="DEVUELTA_COBRANZAS" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-kpi-card kpi-warn" style="text-decoration:none; cursor:pointer; display:block;">
                <div class="nn-kpi-head">
                    <span>Con Novedad</span>
                    <i class="bi bi-exclamation-diamond-fill" style="color:#dc2626; font-size:15px;"></i>
                </div>
                <div class="nn-kpi-val"><asp:Label ID="lblKpiConNovedad" runat="server" Text="0" /></div>
                <div class="nn-kpi-sub"><asp:Label ID="lblKpiNovedadNota" runat="server" Text="Devoluciones u observaciones reales" /></div>
            </asp:LinkButton>
        </div>

        <!-- SELECCIÓN DE CLIENTE Y LIQUIDACIÓN -->
        <div class="nn-card">
            <div class="nn-card-title" style="justify-content:space-between; flex-wrap:wrap;">
                <span><i class="bi bi-wallet2"></i> Selección de Cliente y Liquidación</span>
                <button type="button" id="btnToggleHistoricoFinalizados" class="nn-btn nn-btn-secondary nn-btn-sm" onclick="toggleHistoricoFinalizados();" style="display:inline-flex; align-items:center; gap:6px;">
                    <i class="bi bi-clock-history"></i> Histórico Transferidas (<span id="lblCountFinalizadosSpan"><asp:Literal ID="litCountFinalizados" runat="server">0</asp:Literal></span>)
                </button>
            </div>

            <div class="nn-filters">
                <div class="nn-field" style="flex: 1.4; min-width: 240px;">
                    <label>Buscar por Cliente, Código, RUC, Trámite o Liquidación</label>
                    <asp:TextBox ID="txtFiltroTexto" runat="server" CssClass="nn-input" placeholder="Ej. AZURIAN, 22769, 117012026..." />
                </div>
                <div class="nn-field" style="min-width: 220px;">
                    <label>Estado / Situación</label>
                    <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="nn-input" AutoPostBack="true" OnSelectedIndexChanged="ddlFiltroEstado_SelectedIndexChanged">
                        <asp:ListItem Value="EN_COBRANZAS" Text="Pendientes en Cobranzas (bandeja activa)" Selected="True" />
                        <asp:ListItem Value="PENDIENTES" Text="Pendientes de cierre (incluye Comercial / Contabilidad)" />
                        <asp:ListItem Value="DEVUELTA_COBRANZAS" Text="Devueltas por Comercial (corregir)" />
                        <asp:ListItem Value="PENDIENTE_PREPARAR" Text="Pendientes de preparar (Cobranza)" />
                        <asp:ListItem Value="LISTA_REMITIR" Text="Preparadas / Listas p/ remitir" />
                        <asp:ListItem Value="ENVIADA_COMERCIAL" Text="Enviadas a Comercial (fuera de Cobranza)" />
                        <asp:ListItem Value="EN_PROCESO_POST" Text="Aceptadas / En Contabilidad (fuera de Cobranza)" />
                        <asp:ListItem Value="FINALIZADOS" Text="Transferidas / Finalizadas (F)" />
                        <asp:ListItem Value="TODOS" Text="Todas las liquidaciones" />
                    </asp:DropDownList>
                </div>
                <div class="nn-field" style="min-width: 220px;">
                    <label>Servicio</label>
                    <asp:DropDownList ID="ddlFiltroServicio" runat="server" CssClass="nn-input">
                        <asp:ListItem Value="" Text="Todos los servicios autorizados" />
                        <asp:ListItem Value="DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS" Text="1. Devolución de Retención en la Fuente de IVA Empresas" />
                        <asp:ListItem Value="DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES" Text="2. Devolución de Retención en la Fuente de IVA Naturales" />
                        <asp:ListItem Value="RECLAMO DE RENTA EMPRESAS" Text="3. Reclamo de Renta Empresas" />
                        <asp:ListItem Value="RECLAMO DE RENTA NATURALES" Text="4. Reclamo de Renta Naturales" />
                    </asp:DropDownList>
                </div>
                <div class="nn-field">
                    <asp:Button ID="btnBuscar" runat="server" Text="Filtrar" CssClass="nn-btn nn-btn-primary nn-btn-search" CausesValidation="false" OnClick="btnBuscar_Click" />
                </div>
                <div class="nn-field">
                    <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="nn-btn nn-btn-secondary nn-btn-clear" CausesValidation="false" OnClick="btnLimpiar_Click" />
                </div>
            </div>

            <div class="nn-filters" style="margin-top:-8px; padding:12px 16px; background:#ffffff;">
                <div class="nn-field" style="flex: 1; min-width: 280px;">
                    <label>Selector directo de liquidación</label>
                    <asp:DropDownList ID="ddlSelectorRapido" runat="server" CssClass="nn-input" AutoPostBack="true" OnSelectedIndexChanged="ddlSelectorRapido_SelectedIndexChanged" />
                </div>
            </div>

            <div class="nn-bandeja-toolbar">
                <div class="nn-chip-groups">
                    <div class="nn-chip-group">
                        <span class="nn-chip-group-label">En Cobranzas</span>
                        <asp:LinkButton ID="btnChipEnCobranzas" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="EN_COBRANZAS" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-chip-muted nn-chip-active" Text="Activas: <strong>0</strong>" />
                        <asp:LinkButton ID="btnChipPorPreparar" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="PENDIENTE_PREPARAR" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-badge-pending" Text="Por preparar: <strong>0</strong>" />
                        <asp:LinkButton ID="btnChipListasRemitir" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="LISTA_REMITIR" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-badge-info" Text="Listas p/ remitir: <strong>0</strong>" />
                        <asp:LinkButton ID="btnChipDevueltas" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="DEVUELTA_COBRANZAS" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-badge-danger" Text="Devueltas p/ corrección: <strong>0</strong>" />
                    </div>
                    <span class="nn-chip-divider"></span>
                    <div class="nn-chip-group">
                        <span class="nn-chip-group-label">Fuera de Cobranzas</span>
                        <asp:LinkButton ID="btnChipEnviadasComercial" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="ENVIADA_COMERCIAL" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-chip-muted" style="background:#f5f3ff; color:#5b21b6; border-color:#ddd6fe;" Text="Enviadas a Comercial: <strong>0</strong>" />
                        <asp:LinkButton ID="btnChipEnPost" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="EN_PROCESO_POST" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-chip-muted" Text="En Contabilidad / Aceptadas: <strong>0</strong>" />
                        <asp:LinkButton ID="btnChipFinalizados" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="FINALIZADOS" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-badge-ok" Text="Finalizadas: <strong>0</strong>" />
                        <asp:LinkButton ID="btnChipTodos" runat="server" CausesValidation="false" CommandName="FiltrarSituacion" CommandArgument="TODOS" OnCommand="FiltrarPorAccesoRapido_Command" CssClass="nn-chip-btn nn-chip-muted" Text="Todas" />
                    </div>
                </div>
                <asp:Label ID="lblResumenFiltroBandeja" runat="server" CssClass="nn-bandeja-resumen" Text="" />
            </div>

        <!-- PANEL DESPLEGABLE HISTÓRICO FINALIZADAS -->
        <div id="pnlHistoricoFinalizados" style="display:none; margin-bottom: 20px; border: 1.5px solid #86efac; border-radius: 10px; background: #f0fdf4; padding: 14px; box-shadow: 0 2px 6px rgba(22,101,52,0.06);">
            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:12px; flex-wrap:wrap; gap:8px;">
                <div style="display:flex; align-items:center; gap:8px;">
                    <i class="bi bi-check2-all" style="font-size:18px; color:#166534;"></i>
                    <strong style="color:#166534; font-size:14px;">Histórico de Liquidaciones Transferidas y Finalizadas</strong>
                </div>
                <span style="font-size:11px; color:#15803d;">Liquidaciones con acreditación o pagos registrados</span>
            </div>
            <div style="overflow-x: auto; background: #ffffff; border-radius: 8px; border: 1px solid #dcfce7;">
                <asp:GridView ID="gvHistoricoFinalizados" runat="server" AutoGenerateColumns="false" CssClass="nn-grid" EmptyDataText="No se registran liquidaciones finalizadas aún." OnRowCommand="gvLiquidaciones_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="CodigoCliente" HeaderText="Cód. Cliente" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" ItemStyle-Font-Bold="true" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:BoundField DataField="Ruc" HeaderText="RUC / C.I." />
                        <asp:BoundField DataField="TipoTramite" HeaderText="Servicio" />
                        <asp:BoundField DataField="Institucion" HeaderText="Institución" />
                        <asp:BoundField DataField="FechaIngreso" HeaderText="Fecha Ingreso" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="Periodo" HeaderText="Periodo" />
                        <asp:BoundField DataField="Contestacion" HeaderText="Contestación" ItemStyle-Font-Bold="true" />
                        <asp:BoundField DataField="ValorAprobado" HeaderText="Valor Aprobado ($)" DataFormatString="{0:N2}" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="ValorAprobadoIntereses" HeaderText="Total con Intereses ($)" DataFormatString="{0:N2}" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="FormaPago" HeaderText="Forma de Pago" />
                        <asp:BoundField DataField="FechaAcreditacion" HeaderText="Fecha Acreditación" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="LiquidoATransferir" HeaderText="Líquido a Transferir ($)" DataFormatString="{0:N2}" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Font-Bold="true" />
                        <asp:TemplateField HeaderText="Estado" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                            <ItemTemplate>
                                <span class="nn-badge nn-badge-ok">FINALIZADA</span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acción" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                            <ItemTemplate>
                                <asp:Button ID="btnSeleccionarFinalizado" runat="server" Text="Gestionar" CssClass="nn-btn nn-btn-sm nn-btn-primary nn-btn-manage"
                                    CommandName="SeleccionarLiquidacion" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <!-- GRILLA PRINCIPAL DE LIQUIDACIONES -->
        <div class="nn-grid-scroll">
            <asp:GridView ID="gvLiquidaciones" runat="server" AutoGenerateColumns="false"
                CssClass="nn-grid nn-grid-liq" EmptyDataText="No se encontraron liquidaciones negociadas."
                OnRowCommand="gvLiquidaciones_RowCommand"
                style="width:100%;">
                <Columns>
                    <asp:BoundField DataField="CodigoCliente" HeaderText="Cód. Cliente"
                        HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="78px"
                        ItemStyle-HorizontalAlign="Center" ItemStyle-Font-Bold="true" />
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente"
                        HeaderStyle-Width="230px" HeaderStyle-CssClass="nn-col-cliente"
                        ItemStyle-CssClass="wrap-cell nn-col-cliente" />
                    <asp:BoundField DataField="Ruc" HeaderText="RUC / C.I."
                        HeaderStyle-Width="115px" />
                    <asp:BoundField DataField="TipoTramite" HeaderText="Servicio"
                        HeaderStyle-Width="270px" HeaderStyle-CssClass="nn-col-servicio"
                        ItemStyle-CssClass="wrap-cell nn-col-servicio" />
                    <asp:BoundField DataField="Institucion" HeaderText="Institución"
                        HeaderStyle-Width="145px" HeaderStyle-HorizontalAlign="Center"
                        HeaderStyle-CssClass="nn-col-institucion"
                        ItemStyle-HorizontalAlign="Center" ItemStyle-CssClass="wrap-cell nn-col-institucion" />
                    <asp:BoundField DataField="FechaIngreso" HeaderText="Fecha Ingreso"
                        HeaderStyle-Width="95px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="Periodo" HeaderText="Periodo"
                        HeaderStyle-Width="125px" HeaderStyle-HorizontalAlign="Center"
                        HeaderStyle-CssClass="nn-col-periodo"
                        ItemStyle-HorizontalAlign="Center" ItemStyle-CssClass="nn-col-periodo" />
                    <asp:BoundField DataField="Contestacion" HeaderText="Contestación"
                        HeaderStyle-Width="185px" HeaderStyle-CssClass="nn-col-contestacion"
                        ItemStyle-Font-Bold="true" ItemStyle-CssClass="nn-col-contestacion" />
                    <asp:BoundField DataField="ValorAprobado" HeaderText="Val. Aprobado ($)"
                        DataFormatString="{0:N2}" HeaderStyle-Width="105px"
                        HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                    <asp:BoundField DataField="ValorAprobadoIntereses" HeaderText="Total + Int. ($)"
                        DataFormatString="{0:N2}" HeaderStyle-Width="100px"
                        HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                    <asp:BoundField DataField="FormaPago" HeaderText="Forma de Pago"
                        HeaderStyle-Width="100px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="FechaAcreditacion" HeaderText="Fecha Acreditación"
                        HeaderStyle-Width="95px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="LiquidoATransferir" HeaderText="Líquido ($)"
                        DataFormatString="{0:N2}" HeaderStyle-Width="90px"
                        HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right"
                        ItemStyle-Font-Bold="true" />
                    <asp:TemplateField HeaderText="Estado / Flujo" HeaderStyle-Width="185px"
                        HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                        <ItemTemplate>
                            <span class='<%# ObtenerCssSituacionBandeja(Eval("SituacionBandeja")) %>' title='<%# Server.HtmlEncode(Convert.ToString(Eval("MotivoDevolucion"))) %>'>
                                <%# Server.HtmlEncode(Convert.ToString(Eval("EstadoEtiquetaBandeja"))) %>
                            </span>
                            <div style="font-size:10.5px; color:#64748b; margin-top:3px; white-space:normal;">
                                Resp.: <strong><%# Server.HtmlEncode(Convert.ToString(Eval("AreaResponsable"))) %></strong>
                                <%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("FechaUltimaAccion"))) ? "" : " · " + Server.HtmlEncode(Convert.ToString(Eval("FechaUltimaAccion"))) %>
                            </div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Acción" HeaderStyle-Width="90px"
                        HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                        <ItemTemplate>
                            <asp:Button ID="btnSeleccionar" runat="server" Text="Gestionar" CssClass="nn-btn nn-btn-sm nn-btn-primary nn-btn-manage"
                                CommandName="SeleccionarLiquidacion" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </div>

    <!-- PANEL DE DETALLE Y GESTIÓN DE LIQUIDACIÓN -->
    <asp:Panel ID="pnlDetalleLiquidacion" runat="server" Visible="false" CssClass="nn-card" style="margin-top: 20px;">
        <div class="nn-card-title" style="justify-content:space-between; flex-wrap:wrap;">
            <span><i class="bi bi-pencil-square"></i> Gestión de Liquidación: <asp:Label ID="lblDetalleTitulo" runat="server" Text="—" /></span>
            <asp:HiddenField ID="hfTramiteId" runat="server" />
            <asp:HiddenField ID="hfIndiceDeudaEditar" runat="server" Value="-1" />
        </div>

        <!-- RESUMEN DE SELECCIÓN ACTUAL -->
        <asp:Panel ID="pnlResumenSeleccionado" runat="server" Visible="false" CssClass="nn-selected-bar">
            <div style="min-width:0; flex:1;">
                <div class="nn-doc-meta-label">Cliente seleccionado</div>
                <div style="font-size:14px; font-weight:800; color:#0f172a; word-break:break-word;">
                    <asp:Label ID="lblSelCliente" runat="server" />
                </div>
            </div>
            <div>
                <div class="nn-doc-meta-label">Código Cliente</div>
                <div style="font-size:13px; font-weight:700; color:#1e3a8a;"><asp:Label ID="lblSelCodigoCliente" runat="server" /></div>
            </div>
            <div>
                <div class="nn-doc-meta-label">Nro. Liquidación</div>
                <div style="font-size:13px; font-weight:700; color:#1e3a8a;"><asp:Label ID="lblSelNumeroLiq" runat="server" /></div>
            </div>
            <div>
                <div class="nn-doc-meta-label">Estado Actual</div>
                <asp:Label ID="lblSelEstadoBadge" runat="server" CssClass="nn-badge nn-badge-pending" />
            </div>
        </asp:Panel>

        <!-- DOCUMENTO FORMAL DE LIQUIDACIÓN AL CLIENTE (ESTILO IMAGEN 1) -->
        <asp:Panel ID="pnlDocumentoLiquidacion" runat="server" Visible="false" CssClass="nn-doc-sheet">
            <div class="nn-doc-toolbar-ext">
                <div style="font-size:12px; color:#475569; display:flex; align-items:center; gap:10px; flex-wrap:wrap;">
                    <span class="nn-badge nn-badge-pending"><asp:Label ID="lblDocEstado" runat="server" /></span>
                    <span>RUC / C.I.: <strong><asp:Label ID="lblDocClienteRuc" runat="server" /></strong></span>
                    <span>| Resolución SRI: <strong><asp:Label ID="lblDocResolucion" runat="server" /></strong></span>
                    <span>| Trámite SRI: <strong><asp:Label ID="lblDocTramiteSri" runat="server" /></strong></span>
                </div>
                <div class="nn-doc-actions-bar">
                    <asp:HyperLink ID="hlVerPdfDocumento" runat="server" Target="_blank" CssClass="nn-btn nn-btn-outline nn-btn-sm" Visible="false">
                        <i class="bi bi-eye"></i> Vista previa PDF
                    </asp:HyperLink>
                    <asp:HyperLink ID="hlDescargarPdfDocumento" runat="server" Target="_blank" CssClass="nn-btn nn-btn-teal nn-btn-sm" Visible="false">
                        <i class="bi bi-file-earmark-pdf-fill"></i> Descargar PDF
                    </asp:HyperLink>
                </div>
            </div>

            <asp:Panel ID="pnlAvisoCambiosSinGuardar" runat="server" Visible="false" CssClass="nn-doc-draft-warn">
                <i class="bi bi-exclamation-triangle-fill"></i> Existen cambios pendientes en la lista de deudas de esta sesión. La vista previa ya refleja los importes recalculados; guarde el borrador o prepare la liquidación para que el archivo PDF descargable incluya estos cambios.
            </asp:Panel>

            <div class="nn-doc-paper">
                <div class="nn-doc-v1-head">
                    <div class="nn-doc-v1-client"><asp:Label ID="lblDocClienteNombre" runat="server" /></div>
                    <div class="nn-doc-v1-num">Liquidación Nº <asp:Label ID="lblDocNumeroLiquidacion" runat="server" /></div>
                </div>
                <div class="nn-doc-v1-codrow">
                    <span>Cod</span>
                    <span><asp:Label ID="lblDocCodigoCliente" runat="server" /></span>
                </div>

                <table class="nn-doc-econ-table">
                    <tbody>
                        <tr>
                            <td>(+) Valor a favor aceptado por el SRI según resolución</td>
                            <td><asp:Label ID="lblDocValorFavorSri" runat="server" /></td>
                        </tr>
                        <tr>
                            <td>(+) Interés a favor</td>
                            <td><asp:Label ID="lblDocInteresAFavor" runat="server" /></td>
                        </tr>
                        <tr class="nn-doc-row-bold">
                            <td>(=) Valor de la nota de crédito</td>
                            <td><asp:Label ID="lblDocValorNotaCredito" runat="server" /></td>
                        </tr>
                        <tr id="trDocCompensacionSri" runat="server" visible="false">
                            <td><asp:Label ID="lblDocCompensacionEtiqueta" runat="server" Text="(-) Compensaciones oficiales aplicadas por el SRI" /></td>
                            <td><asp:Label ID="lblDocCompensacionSri" runat="server" /></td>
                        </tr>
                        <tr id="trDocNetoSri" runat="server" visible="false" class="nn-doc-row-bold">
                            <td>(=) Neto acreditado por el SRI</td>
                            <td><asp:Label ID="lblDocNetoSri" runat="server" /></td>
                        </tr>
                        <tr>
                            <td><asp:Label ID="lblDocDescuentoBolsaEtiqueta" runat="server" Text="(-) Descuento por el endoso Bolsa de Valores" /></td>
                            <td><asp:Label ID="lblDocDescuentoBolsa" runat="server" /></td>
                        </tr>
                        <tr class="nn-doc-row-subtotal">
                            <td>(=) Subtotal para reembolso</td>
                            <td><asp:Label ID="lblDocSubtotalReembolso" runat="server" /></td>
                        </tr>
                        <tr id="trDocSubtotalLegacy" runat="server" visible="false" class="nn-doc-row-subtotal">
                            <td>(=) Subtotal aplicado (regla mínima vigente del CRM)</td>
                            <td><asp:Label ID="lblDocSubtotalLegacy" runat="server" /></td>
                        </tr>
                    </tbody>
                </table>

                <div class="nn-doc-services-wrap">
                    <table class="nn-doc-services-table">
                        <thead>
                            <tr>
                                <th style="width:120px;">Código</th>
                                <th>Servicio</th>
                                <th style="width:130px; text-align:center;">Período</th>
                                <th style="width:130px; text-align:right;">Valor</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptDocumentoServicios" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td><%# Server.HtmlEncode(string.IsNullOrWhiteSpace(Convert.ToString(Eval("Codigo"))) ? "—" : Convert.ToString(Eval("Codigo"))) %></td>
                                        <td style="white-space:normal; word-break:normal; overflow-wrap:normal;">
                                            <%# Server.HtmlEncode(Convert.ToString(Eval("NombreServicio"))) %>
                                        </td>
                                        <td style="text-align:center;">
                                            <%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("Periodo"))) ? "—" : Server.HtmlEncode(Convert.ToString(Eval("Periodo"))) %>
                                        </td>
                                        <td style="text-align:right; font-variant-numeric:tabular-nums; white-space:nowrap;">
                                            <%# AspxMvc.GestionTributaria.LiquidacionClientePdfService.FormatearMoneda(Convert.ToDecimal(Eval("Valor"))) %>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                            <tr id="trDocSinServicios" runat="server" visible="false">
                                <td colspan="4" style="text-align:center; color:#64748b; padding:10px;">No se registran servicios ni deudas adicionales en esta liquidación.</td>
                            </tr>
                        </tbody>
                        <tfoot>
                            <tr class="nn-doc-srv-total">
                                <td colspan="3">(-) Detalle de servicios de NÚMEROS ASESORES (incluye impuestos)</td>
                                <td style="text-align:right; font-variant-numeric:tabular-nums;"><asp:Label ID="lblDocTotalServicios" runat="server" /></td>
                            </tr>
                        </tfoot>
                    </table>
                </div>

                <div class="nn-doc-v1-liquido">
                    <div class="nn-doc-v1-liquido-title">LÍQUIDO A TRANSFERIR</div>
                    <div class="nn-doc-v1-liquido-val"><asp:Label ID="lblDocLiquidoATransferir" runat="server" /></div>
                </div>

                <div class="nn-doc-v1-acceptance">
                    <asp:Label ID="lblDocTextoAceptacion" runat="server" />
                </div>
            </div>

            <div style="display:none;">
                <asp:Label ID="lblDocSubtotalServicioPrincipal" runat="server" />
                <asp:Label ID="lblDocSubtotalOtrasDeudas" runat="server" />
                <asp:Label ID="lblDocLiquidoSubtitulo" runat="server" />
            </div>

            <asp:Panel ID="pnlDocBanco" runat="server" Visible="false" CssClass="nn-doc-bank-box" style="margin-top:10px;">
                <strong>Cuenta bancaria registrada para transferencia:</strong>
                <asp:Label ID="lblDocDatosBancarios" runat="server" />
            </asp:Panel>

            <p class="nn-calc-hint" style="margin-top:8px; white-space:normal;">
                La diferencia entre lo solicitado (<asp:Label ID="lblDocSolicitadoInfo" runat="server" />) y lo aprobado por el SRI no es un cobro de Números. Preparar esta liquidación no confirma el ingreso del dinero ni registra pagos.
            </p>
        </asp:Panel>

        <!-- 1. ADMINISTRACIÓN DE SERVICIOS Y OTRAS DEUDAS EN CARTERA -->
        <asp:Panel ID="pnlSeccionDeudasWrapper" runat="server" CssClass="nn-section-box">
            <asp:HiddenField ID="hfModoEdicionLiquidacion" runat="server" Value="0" />
            <div class="nn-section-head">
                <span><i class="bi bi-wallet-fill"></i> Administración de Servicios y Deudas de Cartera</span>
                <div style="display:flex; align-items:center; gap:8px; flex-wrap:wrap;">
                    <span style="font-size:11px; font-weight:normal; color:#64748b;">Solo documentos reales en Cartera (CobranzaDocumento)</span>
                    <asp:LinkButton ID="btnAbrirModalAgregarDeuda" runat="server" Visible="false" CssClass="nn-btn nn-btn-primary nn-btn-sm" CausesValidation="false" OnClick="btnAbrirModalAgregarDeuda_Click">
                        <i class="bi bi-plus-circle"></i> + Agregar deuda de cartera
                    </asp:LinkButton>
                </div>
            </div>

            <!-- Información general de referencia en modo edición -->
            <asp:Panel ID="pnlModoEdicionInfoGeneral" runat="server" Visible="false" style="margin-bottom:14px; padding:12px 14px; background:#ffffff; border:1px solid #cbd5e1; border-radius:8px;">
                <div style="font-size:11.5px; font-weight:800; color:#1e3a8a; text-transform:uppercase; margin-bottom:8px;">
                    <i class="bi bi-pencil-square"></i> Modo Edición — Información General (solo referencia)
                </div>
                <div class="nn-modal-info-grid" style="grid-template-columns: repeat(auto-fit, minmax(175px, 1fr));">
                    <div><div class="nn-doc-meta-label">Cliente</div><strong><asp:Label ID="lblEditCliente" runat="server" /></strong></div>
                    <div><div class="nn-doc-meta-label">Identificación</div><strong><asp:Label ID="lblEditIdentificacion" runat="server" /></strong></div>
                    <div><div class="nn-doc-meta-label">Nro. Liquidación</div><strong><asp:Label ID="lblEditNumeroLiq" runat="server" /></strong></div>
                    <div><div class="nn-doc-meta-label">Servicio Principal</div><strong><asp:Label ID="lblEditServicioPrincipal" runat="server" /></strong></div>
                    <div><div class="nn-doc-meta-label">Resolución SRI</div><strong><asp:Label ID="lblEditResolucion" runat="server" /></strong></div>
                    <div><div class="nn-doc-meta-label">Período</div><strong><asp:Label ID="lblEditPeriodo" runat="server" /></strong></div>
                    <div><div class="nn-doc-meta-label">Estado Actual</div><strong><asp:Label ID="lblEditEstado" runat="server" /></strong></div>
                </div>
            </asp:Panel>

            <!-- Bloque A: Servicio Principal (solo lectura, descontado automáticamente) -->
            <asp:Panel ID="pnlServicioPrincipalResumen" runat="server" Visible="false" CssClass="nn-principal-callout">
                <div style="min-width:0; flex:1;">
                    <span class="nn-principal-callout-tag"><i class="bi bi-shield-check"></i> A. Servicio Principal del Trámite (descontado automáticamente)</span>
                    <div style="font-size:13.5px; font-weight:800; color:#0f172a; word-break:break-word;">
                        <asp:Label ID="lblPrincipalNombre" runat="server" />
                    </div>
                    <div style="font-size:12px; color:#475569; margin-top:3px;">
                        Código / Proceso: <strong><asp:Label ID="lblPrincipalCodigo" runat="server" /></strong>
                        &nbsp;|&nbsp; Período: <strong><asp:Label ID="lblPrincipalPeriodo" runat="server" /></strong>
                        <asp:Label ID="lblPrincipalDetallePagos" runat="server" />
                    </div>
                    <div style="font-size:11px; color:#0369a1; margin-top:4px;">
                        Este servicio ya se descuenta mediante la lógica principal de liquidación; no lo duplique en Otras deudas de cartera.
                    </div>
                </div>
                <div style="text-align:right; white-space:nowrap;">
                    <div style="font-size:10.5px; font-weight:700; color:#0369a1; text-transform:uppercase;">Valor descontado</div>
                    <div style="font-size:17px; font-weight:800; color:#0f172a; font-variant-numeric:tabular-nums;"><asp:Label ID="lblPrincipalValor" runat="server" /></div>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlBloqueoEdicionDeudas" runat="server" Visible="false" CssClass="nn-lock-banner">
                <i class="bi bi-lock-fill"></i> <asp:Label ID="lblMensajeBloqueoDeudas" runat="server" Text="La liquidación se encuentra enviada a Comercial, aceptada, compensada o finalizada; no se permiten modificaciones." />
            </asp:Panel>

            <div style="font-size:12px; font-weight:700; color:#1e3a8a; margin-bottom:8px;">
                B. Otras deudas de cartera incluidas en la liquidación (<span style="font-weight:500; color:#64748b;">origen CobranzaDocumento / ValorPendienteNumeros</span>)
            </div>

            <!-- Grilla compacta y responsive de otras deudas -->
            <div style="overflow-x: auto; margin-bottom: 6px; background:#ffffff; border:1px solid #e2e8f0; border-radius:8px;">
                <asp:GridView ID="gvDeudasCliente" runat="server" AutoGenerateColumns="false" CssClass="nn-grid"
                    EmptyDataText="No hay otras deudas de cartera incluidas en esta liquidación."
                    OnRowCommand="gvDeudasCliente_RowCommand" OnRowDataBound="gvDeudasCliente_RowDataBound">
                    <Columns>
                        <asp:TemplateField HeaderText="Documento" HeaderStyle-Width="165px">
                            <ItemTemplate>
                                <div>
                                    <span class='<%# Convert.ToInt32(Eval("IdDocumentoCartera")) > 0 ? "nn-badge-cartera" : "nn-badge-manual" %>'>
                                        <%# Convert.ToInt32(Eval("IdDocumentoCartera")) > 0 ? ("Cartera #" + Eval("IdDocumentoCartera")) : "Histórico" %>
                                    </span>
                                </div>
                                <strong style="display:block; margin-top:2px;"><%# Server.HtmlEncode(string.IsNullOrWhiteSpace(Convert.ToString(Eval("NumeroDocumento"))) ? "—" : Convert.ToString(Eval("NumeroDocumento"))) %></strong>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Servicio">
                            <ItemTemplate>
                                <div style="font-weight:700; color:#0f172a; white-space:normal; word-break:normal;">
                                    <%# Server.HtmlEncode(Convert.ToString(Eval("Servicio"))) %>
                                </div>
                                <%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("Periodo")))
                                    ? ""
                                    : "<div style='font-size:11px; color:#0369a1; margin-top:2px;'>Período: " + Server.HtmlEncode(Convert.ToString(Eval("Periodo"))) + "</div>" %>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="SaldoOriginal" HeaderText="Saldo original ($)" DataFormatString="{0:N2}" HeaderStyle-Width="135px" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="Monto" HeaderText="Valor incorporado ($)" DataFormatString="{0:N2}" HeaderStyle-Width="150px" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Font-Bold="true" />
                        <asp:TemplateField HeaderText="Acciones" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" HeaderStyle-Width="255px">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnConsultarDeuda" runat="server" CssClass="nn-btn nn-btn-sm nn-btn-outline"
                                    style="margin-right:4px;" CommandName="ConsultarDeuda" CommandArgument='<%# Container.DataItemIndex %>' CausesValidation="false" ToolTip="Consultar detalle en Cartera">
                                    <i class="bi bi-eye"></i> Consultar
                                </asp:LinkButton>
                                <asp:LinkButton ID="btnEditarDeuda" runat="server" CssClass="nn-btn nn-btn-sm nn-btn-edit-outline"
                                    style="margin-right:4px;" CommandName="EditarDeuda" CommandArgument='<%# Container.DataItemIndex %>' CausesValidation="false" ToolTip="Editar valor incorporado">
                                    <i class="bi bi-pencil-square"></i> Editar
                                </asp:LinkButton>
                                <asp:LinkButton ID="btnEliminarDeuda" runat="server" CssClass="nn-btn nn-btn-sm nn-btn-danger-outline"
                                    CommandName="SolicitarRetiroDeuda" CommandArgument='<%# Container.DataItemIndex %>' CausesValidation="false" ToolTip="Retirar de liquidación">
                                    <i class="bi bi-dash-circle"></i> Retirar
                                </asp:LinkButton>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>

        <!-- MODAL AGREGAR / EDITAR DEUDA DE CARTERA -->
        <asp:Panel ID="pnlModalDeuda" runat="server" Visible="false" CssClass="nn-modal-backdrop">
            <div class="nn-modal-card" role="dialog" aria-modal="true" aria-labelledby="tituloModalDeuda">
                <div class="nn-modal-head">
                    <h4 id="tituloModalDeuda"><i class="bi bi-pencil-square"></i> <asp:Label ID="lblTituloSeccionDeuda" runat="server" Text="Agregar deuda de cartera" /></h4>
                    <asp:Button ID="btnCancelarEdicionDeuda" runat="server" Text="×" CssClass="nn-modal-close" CausesValidation="false" OnClick="btnCancelarEdicionDeuda_Click" ToolTip="Cerrar" />
                </div>
                <div class="nn-modal-body">
                    <asp:HiddenField ID="hfModalIdDocOriginal" runat="server" Value="0" />
                    <asp:HiddenField ID="hfModalSaldoSnapshot" runat="server" Value="0" />
                    <asp:Panel ID="pnlErrorModalDeuda" runat="server" Visible="false" CssClass="nn-alert nn-alert-error" style="margin-bottom:0;">
                        <asp:Label ID="lblErrorModalDeuda" runat="server" />
                    </asp:Panel>

                    <asp:Panel ID="pnlModoOrigenDeuda" runat="server" Visible="false">
                        <asp:DropDownList ID="ddlModoOrigenDeuda" runat="server" Visible="false" />
                    </asp:Panel>

                    <asp:Panel ID="pnlSinDocsCartera" runat="server" Visible="false" class="nn-alert" style="background:#fffbeb; border:1px solid #fcd34d; color:#92400e; margin-bottom:0;">
                        <i class="bi bi-info-circle-fill"></i> No existen documentos de cartera con saldo pendiente disponibles para incorporar a esta liquidación.
                    </asp:Panel>

                    <asp:Panel ID="pnlModalCartera" runat="server" Visible="true" style="display:grid; gap:12px;">
                        <div class="nn-field">
                            <label>Documento en cartera del cliente (CobranzaDocumento):</label>
                            <asp:DropDownList ID="ddlDocumentoCarteraModal" runat="server" CssClass="nn-input" AutoPostBack="true" OnSelectedIndexChanged="ddlDocumentoCarteraModal_SelectedIndexChanged" />
                            <span class="nn-calc-hint" style="white-space:normal;">Solo se muestran documentos activos del cliente no incluidos y distintos al servicio principal.</span>
                        </div>
                        <div class="nn-modal-info-grid">
                            <div>
                                <div class="nn-doc-meta-label">Servicio</div>
                                <div style="font-weight:700; color:#0f172a;"><asp:Label ID="lblModalCarteraServicio" runat="server" Text="—" /></div>
                            </div>
                            <div>
                                <div class="nn-doc-meta-label">Número de documento</div>
                                <div style="font-weight:700; color:#0f172a;"><asp:Label ID="lblModalCarteraDocumento" runat="server" Text="—" /></div>
                            </div>
                            <div>
                                <div class="nn-doc-meta-label">Fecha emisión</div>
                                <div style="font-weight:700; color:#475569;"><asp:Label ID="lblModalCarteraFecha" runat="server" Text="—" /></div>
                            </div>
                            <div>
                                <div class="nn-doc-meta-label">Período fiscal</div>
                                <div style="font-weight:700; color:#0369a1;"><asp:Label ID="lblModalCarteraPeriodo" runat="server" Text="—" /></div>
                            </div>
                            <div>
                                <div class="nn-doc-meta-label">Valor original</div>
                                <div style="font-weight:700; color:#0f172a;"><asp:Label ID="lblModalCarteraOriginal" runat="server" Text="$ 0.00" /></div>
                            </div>
                            <div>
                                <div class="nn-doc-meta-label">Valor pagado</div>
                                <div style="font-weight:700; color:#475569;"><asp:Label ID="lblModalCarteraPagado" runat="server" Text="$ 0.00" /></div>
                            </div>
                            <div>
                                <div class="nn-doc-meta-label">Saldo pendiente (máximo)</div>
                                <div style="font-weight:800; color:#15803d;"><asp:Label ID="lblModalCarteraSaldoMax" runat="server" Text="$ 0.00" /></div>
                            </div>
                        </div>
                    </asp:Panel>

                    <asp:Panel ID="pnlModalManual" runat="server" Visible="false">
                        <asp:DropDownList ID="ddlServiciosDeuda" runat="server" Visible="false" />
                        <asp:TextBox ID="txtDetalleNuevaDeuda" runat="server" Visible="false" />
                    </asp:Panel>

                    <asp:Panel ID="pnlModalMontoInput" runat="server" CssClass="nn-field">
                        <label>Importe a incorporar en liquidación ($):</label>
                        <asp:TextBox ID="txtMontoNuevaDeuda" runat="server" CssClass="nn-input" placeholder="0.00" inputmode="decimal" />
                        <span class="nn-calc-hint" style="white-space:normal;"><asp:Label ID="lblHintMontoModal" runat="server" Text="Ingrese un monto positivo hasta el saldo pendiente del documento." /></span>
                    </asp:Panel>
                </div>
                <div class="nn-modal-foot">
                    <asp:Button ID="btnCancelarModalDeuda" runat="server" Text="Cancelar" CssClass="nn-btn nn-btn-outline" CausesValidation="false" OnClick="btnCancelarEdicionDeuda_Click" />
                    <asp:Button ID="btnAgregarDeuda" runat="server" Text="Incorporar a liquidación" CssClass="nn-btn nn-btn-primary" CausesValidation="false" OnClick="btnAgregarDeuda_Click" OnClientClick="return nnConfirmarModalDeuda(this);" />
                </div>
            </div>
        </asp:Panel>

        <!-- MODAL CONSULTA SOLO LECTURA DE DOCUMENTO EN CARTERA -->
        <asp:Panel ID="pnlModalConsultaCartera" runat="server" Visible="false" CssClass="nn-modal-backdrop">
            <div class="nn-modal-card" role="dialog" aria-modal="true" style="max-width:540px;">
                <div class="nn-modal-head">
                    <h4><i class="bi bi-file-earmark-text"></i> Consulta de Documento en Cartera</h4>
                    <asp:Button ID="btnCerrarConsultaCarteraX" runat="server" Text="×" CssClass="nn-modal-close" CausesValidation="false" OnClick="btnCerrarConsultaCartera_Click" />
                </div>
                <div class="nn-modal-body">
                    <div class="nn-modal-info-grid">
                        <div><div class="nn-doc-meta-label">Documento Cartera</div><strong><asp:Label ID="lblConDocId" runat="server" /></strong></div>
                        <div><div class="nn-doc-meta-label">Nro. Documento</div><strong><asp:Label ID="lblConNumero" runat="server" /></strong></div>
                        <div><div class="nn-doc-meta-label">Servicio</div><strong><asp:Label ID="lblConServicio" runat="server" /></strong></div>
                        <div><div class="nn-doc-meta-label">Fecha emisión</div><strong><asp:Label ID="lblConFecha" runat="server" /></strong></div>
                        <div><div class="nn-doc-meta-label">Valor original</div><strong><asp:Label ID="lblConOriginal" runat="server" /></strong></div>
                        <div><div class="nn-doc-meta-label">Valor pagado</div><strong><asp:Label ID="lblConPagado" runat="server" /></strong></div>
                        <div><div class="nn-doc-meta-label">Saldo pendiente</div><strong style="color:#15803d;"><asp:Label ID="lblConSaldo" runat="server" /></strong></div>
                        <div><div class="nn-doc-meta-label">Valor incorporado</div><strong style="color:#1e3a8a;"><asp:Label ID="lblConIncorporado" runat="server" /></strong></div>
                    </div>
                </div>
                <div class="nn-modal-foot">
                    <asp:Button ID="btnCerrarConsultaCartera" runat="server" Text="Cerrar" CssClass="nn-btn nn-btn-outline" CausesValidation="false" OnClick="btnCerrarConsultaCartera_Click" />
                </div>
            </div>
        </asp:Panel>

        <!-- MODAL CONFIRMACIÓN RETIRAR DEUDA -->
        <asp:Panel ID="pnlModalRetiroDeuda" runat="server" Visible="false" CssClass="nn-modal-backdrop">
            <div class="nn-modal-card" role="dialog" aria-modal="true" style="max-width:520px;">
                <div class="nn-modal-head" style="background:#fef2f2; border-bottom-color:#fecaca;">
                    <h4 style="color:#991b1b;"><i class="bi bi-exclamation-triangle-fill"></i> Retirar de liquidación</h4>
                    <asp:Button ID="btnCerrarRetiroX" runat="server" Text="×" CssClass="nn-modal-close" CausesValidation="false" OnClick="btnCancelarRetiroDeuda_Click" ToolTip="Cerrar" />
                </div>
                <div class="nn-modal-body">
                    <asp:HiddenField ID="hfIndiceRetiroDeuda" runat="server" Value="-1" />
                    <p style="margin:0; font-size:13px; color:#1e293b;">
                        Esta acción retirará el documento de la liquidación actual. El documento original continuará existiendo en Cartera y no se eliminarán sus registros históricos.
                    </p>
                    <div class="nn-modal-info-grid">
                        <div>
                            <div class="nn-doc-meta-label">Servicio</div>
                            <div style="font-weight:700; color:#0f172a;"><asp:Label ID="lblRetiroServicio" runat="server" /></div>
                        </div>
                        <div>
                            <div class="nn-doc-meta-label">Documento</div>
                            <div style="font-weight:700; color:#0f172a;"><asp:Label ID="lblRetiroDocumento" runat="server" /></div>
                        </div>
                        <div>
                            <div class="nn-doc-meta-label">Período</div>
                            <div style="font-weight:700; color:#0369a1;"><asp:Label ID="lblRetiroPeriodo" runat="server" /></div>
                        </div>
                        <div>
                            <div class="nn-doc-meta-label">Importe en liquidación</div>
                            <div style="font-weight:800; color:#dc2626;"><asp:Label ID="lblRetiroMonto" runat="server" /></div>
                        </div>
                    </div>
                </div>
                <div class="nn-modal-foot">
                    <asp:Button ID="btnCancelarRetiroDeuda" runat="server" Text="Cancelar" CssClass="nn-btn nn-btn-outline" CausesValidation="false" OnClick="btnCancelarRetiroDeuda_Click" />
                    <asp:Button ID="btnConfirmarRetiroDeuda" runat="server" Text="Retirar de liquidación" CssClass="nn-btn nn-btn-danger" CausesValidation="false" OnClick="btnConfirmarRetiroDeuda_Click" />
                </div>
            </div>
        </asp:Panel>

        <!-- 2. AJUSTES DE LIQUIDACIÓN, DATOS DEL CLIENTE Y CUENTA BANCARIA (DESPLEGABLE) -->
        <div class="nn-section-box">
            <asp:HiddenField ID="hfAjustesAbierto" runat="server" Value="1" />
            <div class="nn-collapsible-head" onclick="nnToggleAjustesPanel();">
                <span><i class="bi bi-sliders"></i> Ajustes de Liquidación, Datos del Cliente y Cuenta Bancaria</span>
                <div style="display:flex; align-items:center; gap:8px;">
                    <asp:Label ID="lblBadgeAjustesPendientes" runat="server" Visible="false" CssClass="nn-badge nn-badge-pending" Text="Cambios pendientes de guardar" />
                    <span id="lblIconoAjustesToggle" style="font-size:12px; color:#64748b;"><i class="bi bi-chevron-up"></i> Ocultar</span>
                </div>
            </div>
            <div id="pnlAjustesBody" class="nn-collapsible-body">
                <div class="nn-form-grid">
                <div class="nn-field">
                    <label>Banco:</label>
                    <asp:TextBox ID="txtBanco" runat="server" CssClass="nn-input" list="dlBancosEcuador" placeholder="Escriba o seleccione un banco..." autocomplete="off" />
                    <datalist id="dlBancosEcuador">
                        <option value="BANCO PICHINCHA" />
                        <option value="BANCO GUAYAQUIL" />
                        <option value="BANCO DEL PACÍFICO" />
                        <option value="PRODUBANCO - GRUPO PROMERICA" />
                        <option value="BANCO BOLIVARIANO" />
                        <option value="BANCO INTERNACIONAL" />
                        <option value="BANCO DEL AUSTRO" />
                        <option value="BANCO DE MACHALA" />
                        <option value="BANCO SOLIDARIO" />
                        <option value="BANCO PROCREDIT" />
                        <option value="BANCO GENERAL RUMIÑAHUI (BGR)" />
                        <option value="BANCO DE LOJA" />
                        <option value="BANCO D-MIRO" />
                        <option value="BANCO AMAZONAS" />
                        <option value="BANCO COOPNACIONAL" />
                        <option value="BANCO DEL LITORAL" />
                        <option value="BANCO CAPITAL" />
                        <option value="BANCO FINCA" />
                        <option value="BANCO VISIONFUND ECUADOR" />
                        <option value="BANCO DE DESARROLLO DEL ECUADOR (BDE)" />
                        <option value="BANECUADOR B.P." />
                        <option value="BIESS" />
                        <option value="MUTUALISTA PICHINCHA" />
                        <option value="MUTUALISTA AZUAY" />
                        <option value="MUTUALISTA IMBABURA" />
                        <option value="COOPERATIVA JEP" />
                        <option value="COOPERATIVA POLICÍA NACIONAL" />
                        <option value="COOPERATIVA 29 DE OCTUBRE" />
                        <option value="COOPERATIVA ALIANZA DEL VALLE" />
                        <option value="COOPERATIVA ANDALUCÍA" />
                        <option value="COOPERATIVA RIOBAMBA" />
                        <option value="COOPERATIVA CACPECO" />
                        <option value="COOPERATIVA OSCUS" />
                        <option value="COOPERATIVA SAN FRANCISCO" />
                        <option value="COOPERATIVA ATUNTAQUI" />
                        <option value="COOPERATIVA TULCÁN" />
                        <option value="COOPERATIVA PABLO MUÑOZ VEGA" />
                        <option value="COOPERATIVA 15 DE ABRIL" />
                        <option value="COOPERATIVA COOPROGRESO" />
                        <option value="COOPERATIVA CÁMARA DE COMERCIO DE AMBATO" />
                        <option value="COOPERATIVA CHIBULEO" />
                        <option value="COOPERATIVA KURIÑAN" />
                        <option value="COOPERATIVA SANTA ROSA" />
                    </datalist>
                </div>
                <div class="nn-field">
                    <label>Tipo:</label>
                    <asp:DropDownList ID="ddlTipoCuenta" runat="server" CssClass="nn-input">
                        <asp:ListItem Value="Ahorros" Text="Ahorros" />
                        <asp:ListItem Value="Corriente" Text="Corriente" />
                        <asp:ListItem Value="ah" Text="Ahorros (ah)" />
                        <asp:ListItem Value="cte" Text="Corriente (cte)" />
                    </asp:DropDownList>
                </div>
                <div class="nn-field">
                    <label>Número cuenta:</label>
                    <asp:TextBox ID="txtNumeroCuenta" runat="server" CssClass="nn-input" placeholder="Ej. 406021785209" />
                </div>
                <div class="nn-field">
                    <label>Nombre:</label>
                    <asp:TextBox ID="txtNombreCliente" runat="server" CssClass="nn-input" placeholder="Nombre / Razón Social" />
                </div>
                <div class="nn-field">
                    <label>RUC\identificación:</label>
                    <asp:TextBox ID="txtIdentificacion" runat="server" CssClass="nn-input" placeholder="RUC o Cédula" />
                </div>
                <div class="nn-field">
                    <label>Correo:</label>
                    <asp:TextBox ID="txtCorreo" runat="server" CssClass="nn-input" TextMode="Email" placeholder="cliente@correo.com" />
                </div>
                <div class="nn-field">
                    <label>Celular:</label>
                    <asp:TextBox ID="txtCelular" runat="server" CssClass="nn-input" placeholder="Ej. 0987470811" />
                </div>
                <div class="nn-field">
                    <label>Subtotal Negociado ($):</label>
                    <asp:TextBox ID="txtSubtotalRef" runat="server" CssClass="nn-input" ReadOnly="true" style="background:#f1f5f9; cursor:not-allowed;" />
                    <span class="nn-calc-hint">Base de la negociación</span>
                </div>
                <div class="nn-field">
                    <label>Fecha de acreditación:</label>
                    <asp:TextBox ID="txtFechaAcreditacionReferencia" runat="server" CssClass="nn-input" TextMode="Date" ReadOnly="true" />
                    <span class="nn-calc-hint">Registrada en Seguimiento de Trámites</span>
                </div>
                <div class="nn-field">
                    <label style="color:#b45309; font-weight:800;">VALOR PENDIENTE NÚMEROS ($):</label>
                    <asp:TextBox ID="txtValorPendienteNumeros" runat="server" ReadOnly="true" CssClass="nn-input liq-trigger" placeholder="0.00" style="border-color:#f59e0b; font-weight:700; background:#fffbeb;" />
                    <span class="nn-calc-hint">Suma del detalle de otras deudas</span>
                </div>
                <div class="nn-field">
                    <label style="color:#1d4ed8; font-weight:800;">LÍQUIDO A TRANSFERIR ($):</label>
                    <asp:TextBox ID="txtLiquidoTransferir" runat="server" CssClass="nn-input" ReadOnly="true" style="background:#eff6ff; border-color:#3b82f6; color:#1d4ed8; font-weight:700; cursor:not-allowed;" />
                    <span class="nn-calc-hint">Subtotal - Valor Pendiente</span>
                </div>
            </div>
            </div>
        </div>

        <asp:Panel ID="pnlFlujoIvaPost" runat="server" Visible="false" style="margin-top:12px; padding:12px 14px; border:1px solid #bfdbfe; border-radius:10px; background:#eff6ff;">
            <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:8px;">
                <div>
                    <strong style="color:#1e3a8a;">Flujo Post-Liquidación (IVA 66/67):</strong>
                    <asp:Label ID="lblEstadoFlujoIva" runat="server" style="font-weight:700; color:#0f172a; margin-left:6px;" />
                </div>
                <asp:HyperLink ID="hlVerPdfLiquidacion" runat="server" Target="_blank" CssClass="nn-btn nn-btn-secondary nn-btn-sm" Visible="false" Text="Ver PDF Liquidación" />
            </div>
            <asp:Label ID="lblMotivoFlujoIva" runat="server" Visible="false" style="display:block; margin-top:6px; color:#b91c1c; font-weight:600; font-size:12px;" />
        </asp:Panel>

        <div style="margin-top: 15px; min-height: 20px;">
            <asp:Label ID="lblDetalleMensaje" runat="server" CssClass="nn-calc-hint" style="display:block; font-size:13px; font-weight:600;" />
        </div>

        <div class="nn-actions">
            <asp:Button ID="btnCancelar" runat="server" Text="Cerrar detalle" CssClass="nn-btn nn-btn-outline nn-btn-cancel" CausesValidation="false" OnClick="btnCancelar_Click" />
            <asp:Button ID="btnEditarLiquidacion" runat="server" Text="Editar liquidación" CssClass="nn-btn nn-btn-primary" Visible="false" CausesValidation="false" OnClick="btnEditarLiquidacion_Click" />
            <asp:Button ID="btnCancelarEdicionLiquidacion" runat="server" Text="Cancelar edición" CssClass="nn-btn nn-btn-outline" Visible="false" CausesValidation="false" OnClick="btnCancelarEdicionLiquidacion_Click" />
            <asp:Button ID="btnGuardarBorrador" runat="server" Text="Guardar borrador" CssClass="nn-btn nn-btn-secondary nn-btn-draft" Visible="false" CausesValidation="false" OnClick="btnGuardarBorrador_Click" />
            <asp:Button ID="btnGuardarLiquidacion" runat="server" Text="Guardar cambios y preparar" CssClass="nn-btn nn-btn-primary nn-btn-save" Visible="false" CausesValidation="false" OnClick="btnGuardarLiquidacion_Click" />
            <asp:Button ID="btnRemitirAComercial" runat="server" Text="Remitir a Comercial" CssClass="nn-btn nn-btn-primary" style="background:#0f766e; border-color:#0f766e;" Visible="false" CausesValidation="false" UseSubmitBehavior="false" OnClientClick="if(this.dataset.enviando==='1')return false;this.dataset.enviando='1';this.value='Remitiendo...';" OnClick="btnRemitirAComercial_Click" />
        </div>
    </asp:Panel>
    </asp:Panel>

    <!-- PESTAÑA 2: TOTALES PENDIENTES Y CONTROL OPERATIVO -->
    <asp:Panel ID="pnlTabControlPlaceholder" runat="server" style="display:none;">
        <div class="nn-card" style="margin-bottom: 16px;">
            <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:14px;">
                <div>
                    <div class="nn-card-title" style="margin-bottom:4px;">
                        <i class="bi bi-graph-up-arrow"></i> A. Resumen Económico Operativo
                    </div>
                    <div style="font-size:12.5px; color:#64748b;">
                        Totales consolidados sobre valores guardados y fórmulas oficiales (no incluye cambios en borrador sin guardar).
                    </div>
                </div>
                <div style="display:flex; align-items:center; gap:8px; flex-wrap:wrap;">
                    <span class="nn-updated-pill" style="background:#f8fafc; color:#334155; border-color:#cbd5e1;">
                        <i class="bi bi-clock"></i> <asp:Label ID="lblCtrlUltimaActualizacion" runat="server" Text="Actualizado: —" />
                    </span>
                    <asp:Button ID="btnCtrlActualizar" runat="server" Text="Actualizar control" CssClass="nn-btn nn-btn-outline nn-btn-sm" CausesValidation="false" OnClick="btnCtrlActualizar_Click" />
                </div>
            </div>

            <div class="nn-ctrl-econ-grid">
                <!-- A. TOTAL POR TRANSFERIR (PENDIENTES) -->
                <div class="nn-ctrl-econ-card card-transfer">
                    <div class="nn-ctrl-econ-label">
                        <span>Total por Transferir (Pendientes)</span>
                        <i class="bi bi-cash-stack" style="color:#0f766e; font-size:16px;"></i>
                    </div>
                    <div class="nn-ctrl-econ-val"><asp:Label ID="lblCtrlTotalPorTransferir" runat="server" Text="$0.00" /></div>
                    <div class="nn-ctrl-econ-sub"><asp:Label ID="lblCtrlTotalPorTransferirSub" runat="server" Text="Solo liquidaciones habilitadas para transferencia y saldo > 0" /></div>
                    <div class="nn-ctrl-split-list">
                        <div class="nn-ctrl-split-item">
                            <span>Listas en Contabilidad / para pago:</span>
                            <strong><asp:Label ID="lblCtrlCantListasTransferir" runat="server" Text="0" /></strong>
                        </div>
                        <div class="nn-ctrl-split-item">
                            <span>En preparación / flujo previo:</span>
                            <strong><asp:Label ID="lblCtrlMontoEnPreparacion" runat="server" Text="0 ($0.00)" /></strong>
                        </div>
                    </div>
                </div>

                <!-- B. TOTAL SERVICIOS A DESCONTAR -->
                <div class="nn-ctrl-econ-card card-services">
                    <div class="nn-ctrl-econ-label">
                        <span>Total Servicios a Descontar</span>
                        <i class="bi bi-receipt-cutoff" style="color:#2563eb; font-size:16px;"></i>
                    </div>
                    <div class="nn-ctrl-econ-val"><asp:Label ID="lblCtrlTotalServicios" runat="server" Text="$0.00" /></div>
                    <div class="nn-ctrl-econ-sub"><asp:Label ID="lblCtrlTotalServiciosSub" runat="server" Text="Liquidaciones no finalizadas (sin duplicar principal)" /></div>
                    <div class="nn-ctrl-split-list">
                        <div class="nn-ctrl-split-item">
                            <span>Servicio principal (comisión / saldo):</span>
                            <strong><asp:Label ID="lblCtrlServicioPrincipal" runat="server" Text="$0.00" /></strong>
                        </div>
                        <div class="nn-ctrl-split-item">
                            <span>Otras deudas de cartera:</span>
                            <strong><asp:Label ID="lblCtrlOtrasDeudas" runat="server" Text="$0.00" /></strong>
                        </div>
                    </div>
                </div>

                <!-- C. MONTO TOTAL SRI (RESOLUCIONES PENDIENTES) -->
                <div class="nn-ctrl-econ-card card-sri">
                    <div class="nn-ctrl-econ-label">
                        <span>Monto Total SRI (Resoluciones)</span>
                        <i class="bi bi-bank2" style="color:#b45309; font-size:16px;"></i>
                    </div>
                    <div class="nn-ctrl-econ-val"><asp:Label ID="lblCtrlMontoSriPrincipal" runat="server" Text="Sin criterio único — Ver desglose" /></div>
                    <div class="nn-ctrl-econ-sub"><asp:Label ID="lblCtrlMontoSriSub" runat="server" Text="El CRM separa resoluciones validadas de trámites sin validar." /></div>
                    <div class="nn-ctrl-split-list">
                        <div class="nn-ctrl-split-item">
                            <span>Res. validadas (liq. pendiente):</span>
                            <strong><asp:Label ID="lblCtrlSriValidadasPend" runat="server" Text="0 ($0.00)" /></strong>
                        </div>
                        <div class="nn-ctrl-split-item">
                            <span>Sin res. validada (solicitado SRI):</span>
                            <strong><asp:Label ID="lblCtrlSriSinValidarSol" runat="server" Text="0 ($0.00)" /></strong>
                        </div>
                    </div>
                </div>
            </div>
        </div>

        <!-- B. CONTROL OPERATIVO DE LIQUIDACIONES -->
        <div class="nn-card">
            <div class="nn-card-title" style="justify-content:space-between; flex-wrap:wrap;">
                <span><i class="bi bi-table"></i> B. Control Operativo de Liquidaciones</span>
                <span style="font-size:12px; font-weight:600; color:#64748b;">
                    Mostrando <asp:Label ID="lblCtrlConteoFiltrado" runat="server" Text="0" /> registros
                </span>
            </div>

            <div class="nn-filters">
                <div class="nn-field" style="flex: 1.5; min-width: 240px;">
                    <label>Buscar por Cliente, Nro. Liquidación, Trámite o Cód. Cliente</label>
                    <asp:TextBox ID="txtCtrlBuscar" runat="server" CssClass="nn-input" placeholder="Ej. AMELIA, 22761, 117012026..." />
                </div>
                <div class="nn-field" style="min-width: 240px;">
                    <label>Estado Operativo Real</label>
                    <asp:DropDownList ID="ddlCtrlEstado" runat="server" CssClass="nn-input">
                        <asp:ListItem Value="TODOS" Text="Todos los estados" Selected="True" />
                        <asp:ListItem Value="PENDIENTE" Text="Pendientes (generales)" />
                        <asp:ListItem Value="LISTA_TRANSFERENCIA" Text="Listas para transferencia / Contabilidad" />
                        <asp:ListItem Value="CON_NOVEDAD" Text="Con novedad real" />
                        <asp:ListItem Value="PREPARADA" Text="Preparada (Cobranzas)" />
                        <asp:ListItem Value="PENDIENTE_COMERCIAL" Text="Remitida a Comercial" />
                        <asp:ListItem Value="ACEPTADA_CLIENTE" Text="Aceptada por cliente" />
                        <asp:ListItem Value="CRUCE_AUTORIZADO" Text="Cruce autorizado" />
                        <asp:ListItem Value="CORRECCION_SOLICITADA" Text="Corrección solicitada" />
                        <asp:ListItem Value="EN_CORRECCION_COBRANZAS" Text="En corrección Cobranzas" />
                        <asp:ListItem Value="COMPENSACION_ERROR" Text="Error de compensación" />
                        <asp:ListItem Value="PAGO_OBSERVADO" Text="Pago observado (Contabilidad)" />
                        <asp:ListItem Value="TRANSFERENCIA_FALLIDA" Text="Transferencia fallida (Contabilidad)" />
                        <asp:ListItem Value="FINALIZADA" Text="Finalizadas / Transferidas" />
                    </asp:DropDownList>
                </div>
                <div class="nn-field">
                    <asp:Button ID="btnCtrlFiltrar" runat="server" Text="Filtrar" CssClass="nn-btn nn-btn-primary nn-btn-search" CausesValidation="false" OnClick="btnCtrlFiltrar_Click" />
                </div>
                <div class="nn-field">
                    <asp:Button ID="btnCtrlLimpiar" runat="server" Text="Limpiar" CssClass="nn-btn nn-btn-secondary nn-btn-clear" CausesValidation="false" OnClick="btnCtrlLimpiar_Click" />
                </div>
            </div>

            <div style="overflow-x:auto;">
                <asp:GridView ID="gvControlOperativo" runat="server" AutoGenerateColumns="false"
                    CssClass="nn-grid nn-grid-liq" AllowPaging="true" PageSize="15" AllowSorting="true"
                    PagerStyle-CssClass="nn-pager"
                    EmptyDataText="No existen liquidaciones que coincidan con el criterio de control operativo."
                    OnPageIndexChanging="gvControlOperativo_PageIndexChanging"
                    OnSorting="gvControlOperativo_Sorting"
                    OnRowCommand="gvControlOperativo_RowCommand"
                    style="width:100%;">
                    <Columns>
                        <asp:BoundField DataField="CodigoCliente" HeaderText="Cód. Cliente" SortExpression="CodigoCliente"
                            HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="90px"
                            ItemStyle-HorizontalAlign="Center" ItemStyle-Font-Bold="true" />
                        <asp:BoundField DataField="NumeroLiquidacion" HeaderText="Nro. Liquidación" SortExpression="NumeroLiquidacion"
                            HeaderStyle-Width="140px" ItemStyle-Font-Bold="true" />
                        <asp:TemplateField HeaderText="Cliente" SortExpression="Cliente" HeaderStyle-Width="250px">
                            <ItemTemplate>
                                <div class="wrap-cell" style="font-weight:700; color:#0f172a;"><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></div>
                                <div class="wrap-cell" style="font-size:11px; color:#64748b;"><%# Server.HtmlEncode(Convert.ToString(Eval("TipoTramite"))) %></div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="ValorSri" HeaderText="Valor SRI" SortExpression="ValorSri"
                            DataFormatString="${0:N2}" HeaderStyle-Width="115px"
                            HeaderStyle-CssClass="nn-num-col" ItemStyle-CssClass="nn-num-col" />
                        <asp:TemplateField HeaderText="Servicios" SortExpression="TotalServicios" HeaderStyle-Width="150px"
                            HeaderStyle-CssClass="nn-num-col" ItemStyle-CssClass="nn-num-col">
                            <ItemTemplate>
                                <div style="font-weight:700;">$<%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N2}", Eval("TotalServicios")) %></div>
                                <div style="font-size:10.5px; color:#64748b;">
                                    Prin: $<%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N2}", Eval("ServicioPrincipal")) %>
                                    | Cart: $<%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N2}", Eval("OtrasDeudasCartera")) %>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Líquido a Transferir" SortExpression="LiquidoATransferir" HeaderStyle-Width="140px"
                            HeaderStyle-CssClass="nn-num-col" ItemStyle-CssClass="nn-num-col">
                            <ItemTemplate>
                                <div style="font-weight:800; color:#0f766e;">$<%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N2}", Eval("LiquidoATransferir")) %></div>
                                <asp:PlaceHolder ID="phSaldoParc" runat="server" Visible='<%# Convert.ToDecimal(Eval("TotalPagado")) > 0m && Convert.ToString(Eval("EstadoGeneral")) != "FINALIZADA" %>'>
                                    <div style="font-size:10.5px; color:#b45309;">
                                        Saldo pend.: $<%# string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N2}", Eval("SaldoPendienteTransferir")) %>
                                    </div>
                                </asp:PlaceHolder>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Estado Actual" SortExpression="EstadoOperativoEtiqueta" HeaderStyle-Width="195px">
                            <ItemTemplate>
                                <span class='<%# ObtenerCssBadgeControlOperativo(Container.DataItem as AspxMvc.GestionTributaria.ControlOperativoFilaDto) %>'>
                                    <%# Server.HtmlEncode(Convert.ToString(Eval("EstadoOperativoEtiqueta"))) %>
                                </span>
                                <asp:PlaceHolder ID="phListaPago" runat="server" Visible='<%# Convert.ToBoolean(Eval("ListaParaTransferencia")) && !Convert.ToBoolean(Eval("TieneNovedadReal")) %>'>
                                    <div style="font-size:10.5px; color:#0f766e; font-weight:700; margin-top:3px;">Habilitada para transferencia</div>
                                </asp:PlaceHolder>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acciones Permitidas" HeaderStyle-Width="185px"
                            HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                            <ItemTemplate>
                                <div style="display:flex; gap:6px; justify-content:center; flex-wrap:nowrap;">
                                    <asp:Button ID="btnCtrlVerLiq" runat="server" Text="Ver liquidación"
                                        CssClass="nn-btn nn-btn-sm nn-btn-primary"
                                        CommandName="IrALiquidacion" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                                    <asp:Button ID="btnCtrlSeguimiento" runat="server" Text="Seguimiento"
                                        CssClass="nn-btn nn-btn-sm nn-btn-secondary"
                                        CommandName="VerSeguimiento" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </asp:Panel>

    <!-- MODAL SOLO LECTURA: SEGUIMIENTO OPERATIVO -->
    <asp:Panel ID="pnlModalSeguimientoControl" runat="server" Visible="false" CssClass="nn-modal-backdrop">
        <div class="nn-modal-card" role="dialog" aria-modal="true" style="max-width:560px;">
            <div class="nn-modal-head">
                <h4><i class="bi bi-info-circle-fill"></i> Información de Seguimiento</h4>
                <asp:LinkButton ID="btnCerrarSegX" runat="server" CssClass="nn-modal-close" CausesValidation="false" OnClick="btnCerrarSeguimientoControl_Click">×</asp:LinkButton>
            </div>
            <div class="nn-modal-body" style="font-size:13px; color:#1e293b;">
                <div><strong>Cliente:</strong> <asp:Label ID="lblSegCliente" runat="server" /></div>
                <div><strong>Nro. Liquidación / Trámite:</strong> <asp:Label ID="lblSegNumeroLiq" runat="server" /></div>
                <div><strong>Estado General:</strong> <asp:Label ID="lblSegEstadoGeneral" runat="server" /></div>
                <div><strong>Estado Operativo Actual:</strong> <asp:Label ID="lblSegEstadoOperativo" runat="server" /></div>
                <asp:Panel ID="pnlSegFlujoIva" runat="server" Visible="false" CssClass="nn-modal-summary">
                    <div><strong>Flujo IVA 66/67 — Liquidación:</strong> <asp:Label ID="lblSegEstadoLiqIva" runat="server" /></div>
                    <div><strong>Compensación Cartera:</strong> <asp:Label ID="lblSegEstadoComp" runat="server" /></div>
                    <div><strong>Contabilidad:</strong> <asp:Label ID="lblSegEstadoConta" runat="server" /></div>
                </asp:Panel>
                <asp:Panel ID="pnlSegDetalleNovedad" runat="server" Visible="false" CssClass="nn-modal-error" style="display:block;">
                    <strong>Detalle de novedad / observación:</strong><br />
                    <asp:Label ID="lblSegDetalleNovedad" runat="server" />
                </asp:Panel>
                <div style="font-size:12px; color:#475569; background:#f8fafc; border:1px solid #e2e8f0; border-radius:6px; padding:8px 10px;">
                    <asp:Label ID="lblSegNotaArea" runat="server" />
                </div>
            </div>
            <div class="nn-modal-foot">
                <asp:HiddenField ID="hfSegTramiteId" runat="server" />
                <asp:Button ID="btnSegCerrar" runat="server" Text="Cerrar" CssClass="nn-btn nn-btn-outline" CausesValidation="false" OnClick="btnCerrarSeguimientoControl_Click" />
                <asp:Button ID="btnSegAbrirLiquidacion" runat="server" Text="Ir a liquidación" CssClass="nn-btn nn-btn-primary" CausesValidation="false" OnClick="btnSegAbrirLiquidacion_Click" />
            </div>
        </div>
    </asp:Panel>
</div>

</ContentTemplate>
</asp:UpdatePanel>

<!-- MODAL ADVERTENCIA PDF CON CAMBIOS SIN GUARDAR -->
<div id="nnModalPdfUnsaved" class="nn-modal-backdrop" style="display:none;">
    <div class="nn-modal-card" role="dialog" aria-modal="true" style="max-width:500px;">
        <div class="nn-modal-head" style="background:#fffbeb; border-bottom-color:#fde68a;">
            <h4 style="color:#92400e;"><i class="bi bi-exclamation-triangle-fill"></i> Cambios pendientes sin guardar</h4>
            <button type="button" class="nn-modal-close" onclick="nnCerrarModalPdfUnsaved();">×</button>
        </div>
        <div class="nn-modal-body" style="font-size:13px; color:#1e293b;">
            <p style="margin:0;">
                Ha modificado las deudas incluidas en esta liquidación, pero aún no ha guardado los cambios en el CRM.
            </p>
            <p style="margin:0; color:#475569;">
                El PDF se genera únicamente a partir de la información guardada en la base de datos. Puede guardar el borrador primero o abrir la última versión guardada.
            </p>
        </div>
        <div class="nn-modal-foot">
            <button type="button" class="nn-btn nn-btn-outline" onclick="nnCerrarModalPdfUnsaved();">Cancelar</button>
            <button type="button" class="nn-btn nn-btn-secondary" onclick="nnGuardarAntesDePdf();">Guardar borrador primero</button>
            <button type="button" class="nn-btn nn-btn-teal" onclick="nnContinuarPdfGuardado();">Descargar versión guardada</button>
        </div>
    </div>
</div>

<script type="text/javascript">
    function toggleHistoricoFinalizados() {
        var pnl = document.getElementById('pnlHistoricoFinalizados');
        var btn = document.getElementById('btnToggleHistoricoFinalizados');
        if (!pnl) return;
        var estaOculto = (pnl.style.display === 'none' || pnl.style.display === '');
        pnl.style.display = estaOculto ? 'block' : 'none';
        if (btn) {
            var cntEl = document.getElementById('lblCountFinalizadosSpan');
            var num = cntEl ? cntEl.innerText : '0';
            btn.innerHTML = estaOculto ? '<i class="bi bi-x-circle"></i> Ocultar Histórico' : ('<i class="bi bi-clock-history"></i> Histórico Transferidas (' + num + ')');
        }
    }

    function parseNum(val) {
        if (val === null || val === undefined) return 0;
        var str = val.toString().trim().replace(/[$ %]/g, '');
        if (!str) return 0;

        var hasDot = str.indexOf('.') !== -1;
        var hasComma = str.indexOf(',') !== -1;

        if (hasDot && hasComma) {
            if (str.lastIndexOf(',') > str.lastIndexOf('.')) {
                str = str.replace(/\./g, '').replace(',', '.');
            } else {
                str = str.replace(/,/g, '');
            }
        } else if (hasComma) {
            if (str.indexOf(',') !== str.lastIndexOf(',')) {
                str = str.replace(/,/g, '');
            } else {
                str = str.replace(',', '.');
            }
        } else if (hasDot) {
            if (str.indexOf('.') !== str.lastIndexOf('.')) {
                str = str.replace(/\./g, '');
            }
        }

        var num = parseFloat(str);
        return isNaN(num) ? 0 : num;
    }

    function formatNum(val) {
        if (val === null || val === undefined || isNaN(val)) return "0.00";
        return (Number(val) || 0).toFixed(2);
    }

    function recalcularLiquidacion() {
        // Los cálculos oficiales residen exclusivamente en NotasNegociacionesService.CalcularImportesLiquidacion (servidor).
    }

    var _nnPendingPdfUrl = '';

    function nnConfirmarModalDeuda(btn) {
        var montoEl = document.getElementById('<%= txtMontoNuevaDeuda.ClientID %>');
        if (montoEl) {
            var val = parseNum(montoEl.value);
            if (val <= 0) {
                montoEl.focus();
                montoEl.style.borderColor = '#dc2626';
            } else {
                montoEl.style.borderColor = '#cbd5e1';
            }
        }
        if (btn) {
            btn.dataset.originalText = btn.value;
            setTimeout(function () {
                btn.disabled = true;
                btn.value = 'Procesando...';
            }, 10);
        }
        return true;
    }

    function nnCerrarModalPdfUnsaved() {
        var m = document.getElementById('nnModalPdfUnsaved');
        if (m) m.style.display = 'none';
        _nnPendingPdfUrl = '';
    }

    function nnGuardarAntesDePdf() {
        nnCerrarModalPdfUnsaved();
        var btnBorrador = document.getElementById('<%= btnGuardarBorrador.ClientID %>');
        if (btnBorrador && !btnBorrador.disabled) {
            btnBorrador.click();
        }
    }

    function nnContinuarPdfGuardado() {
        var url = _nnPendingPdfUrl;
        nnCerrarModalPdfUnsaved();
        if (url) {
            window.open(url, '_blank');
        }
    }

    function nnCambiarTab(tab) {
        var hf = document.getElementById('<%= hfTabActiva.ClientID %>');
        var p1 = document.getElementById('<%= pnlTabEmision.ClientID %>');
        var p2 = document.getElementById('<%= pnlTabControlPlaceholder.ClientID %>');
        var b1 = document.getElementById('tabBtnEmision');
        var b2 = document.getElementById('tabBtnControl');
        if (hf) hf.value = tab;
        if (p1) p1.style.display = (tab === 'control') ? 'none' : 'block';
        if (p2) p2.style.display = (tab === 'control') ? 'block' : 'none';
        if (b1) b1.className = (tab === 'control') ? 'nn-nav-tab' : 'nn-nav-tab active';
        if (b2) b2.className = (tab === 'control') ? 'nn-nav-tab active' : 'nn-nav-tab';
    }

    function nnAplicarEstadoAjustes() {
        var hf = document.getElementById('<%= hfAjustesAbierto.ClientID %>');
        var body = document.getElementById('pnlAjustesBody');
        var lbl = document.getElementById('lblIconoAjustesToggle');
        if (!hf || !body) return;
        var abierto = hf.value !== '0';
        body.style.display = abierto ? 'block' : 'none';
        if (lbl) lbl.innerHTML = abierto ? '<i class="bi bi-chevron-up"></i> Ocultar' : '<i class="bi bi-chevron-down"></i> Mostrar';
    }

    function nnToggleAjustesPanel() {
        var hf = document.getElementById('<%= hfAjustesAbierto.ClientID %>');
        if (!hf) return;
        hf.value = (hf.value === '0') ? '1' : '0';
        nnAplicarEstadoAjustes();
    }

    function initLiquidacionesEvents() {
        var hfTab = document.getElementById('<%= hfTabActiva.ClientID %>');
        if (hfTab && hfTab.value) nnCambiarTab(hfTab.value);
        nnAplicarEstadoAjustes();
        var triggers = document.querySelectorAll(".liq-trigger");
        triggers.forEach(function (inp) {
            inp.removeEventListener("input", recalcularLiquidacion);
            inp.addEventListener("input", recalcularLiquidacion);
            inp.removeEventListener("change", recalcularLiquidacion);
            inp.addEventListener("change", recalcularLiquidacion);
            inp.removeEventListener("keyup", recalcularLiquidacion);
            inp.addEventListener("keyup", recalcularLiquidacion);
        });

        var pdfLinks = [
            document.getElementById('<%= hlDescargarPdfDocumento.ClientID %>'),
            document.getElementById('<%= hlVerPdfDocumento.ClientID %>')
        ];
        pdfLinks.forEach(function (lnk) {
            if (!lnk || lnk.dataset.nnPdfBound === '1') return;
            lnk.dataset.nnPdfBound = '1';
            lnk.addEventListener('click', function (ev) {
                if (lnk.getAttribute('data-unsaved') === '1') {
                    ev.preventDefault();
                    _nnPendingPdfUrl = lnk.getAttribute('href') || '';
                    var m = document.getElementById('nnModalPdfUnsaved');
                    if (m) m.style.display = 'flex';
                }
            });
        });
    }

    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
            initLiquidacionesEvents();
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        initLiquidacionesEvents();
    });
</script>
</asp:Content>
