<%@ Page Title="Facturación electrónica" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" Async="true" CodeBehind="FacturacionElectronica.aspx.cs" Inherits="AspxMvc.GestionTributaria.FacturacionElectronica" %>

<%@ Register Src="~/GestionTributaria/HistorialCliente.ascx" TagPrefix="crm" TagName="HistorialCliente" %>
<%@ Register Src="~/Controls/EfactIntegracionPanel.ascx" TagPrefix="efact" TagName="Integracion" %>
<%@ Register Src="~/GestionTributaria/VentaElectronicaDatos.ascx" TagPrefix="crm" TagName="VentaElectronicaDatos" %>
<%@ Register Src="~/GestionTributaria/DatosAccesoEfact.ascx" TagPrefix="crm" TagName="DatosAccesoEfact" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/servicio-cliente-gestion.css?v=20261020-botones") %>" />
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/venta-electronica-datos.css?v=20261019-requisitos") %>" />
    <style>
        #fePage {
            width: 100%;
            max-width: 1560px;
            margin: 18px auto 36px;
            padding: 0 24px;
            box-sizing: border-box;
            color: #0f172a;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            text-align: left;
        }

        #fePage * { box-sizing: border-box; }

        #fePage .fe-header,
        #fePage .fe-panel {
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 10px;
            box-shadow: 0 3px 12px rgba(2, 132, 199, 0.06);
        }

        #fePage .fe-header {
            border-top: 4px solid #0284c7;
            padding: 14px 18px;
            margin-bottom: 14px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 18px;
            flex-wrap: wrap;
        }

        #fePage .fe-kicker {
            color: #0284c7;
            font-size: .72rem;
            font-weight: 800;
            letter-spacing: .09em;
            text-transform: uppercase;
        }

        #fePage h1 {
            margin: 3px 0 4px;
            color: #0c4a6e;
            font-size: 1.35rem;
            line-height: 1.2;
        }

        #fePage .fe-subtitle {
            margin: 0;
            color: #64748b;
            font-size: .88rem;
        }

        #fePage .fe-system {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            padding: 8px 12px;
            border: 1px solid #bae6fd;
            border-radius: 999px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .8rem;
            font-weight: 800;
        }

        #fePage .fe-system-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            background: #0ea5e9;
            box-shadow: 0 0 0 4px rgba(14, 165, 233, .12);
        }

        #fePage .fe-metrics {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 14px;
        }

        #fePage .fe-metric {
            padding: 10px 14px;
            border: 1px solid #dbeafe;
            border-radius: 9px;
            background: #fff;
            box-shadow: 0 2px 8px rgba(15, 23, 42, .04);
        }

        #fePage .fe-metric-label {
            color: #64748b;
            font-size: .75rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: .04em;
        }

        #fePage .fe-metric-value {
            display: block;
            margin-top: 3px;
            color: #075985;
            font-size: 1.2rem;
            font-weight: 850;
        }

        #fePage .fe-panel { overflow: hidden; }

        #fePage .fe-provider-link {
            margin-left: 12px;
            color: #0369a1;
            font-size: .82rem;
            font-weight: 750;
            text-decoration: underline;
        }

        #fePage .fe-panel-title {
            padding: 14px 18px;
            border-bottom: 1px solid #cce4f5;
            background: #f8fcff;
            color: #0c4a6e;
            font-size: .95rem;
            font-weight: 800;
        }

        #fePage .fe-table-wrap { width: 100%; min-width: 0; }

        #fePage table {
            width: 100%;
            min-width: 900px;
            border-collapse: collapse;
        }

        #fePage th {
            padding: 11px 14px;
            background: #eaf6fc;
            color: #075985;
            font-size: .72rem;
            font-weight: 800;
            text-align: left;
            text-transform: uppercase;
            letter-spacing: .03em;
        }

        #fePage .fe-empty {
            padding: 42px 18px 46px;
            text-align: center;
        }

        #fePage .fe-empty-icon {
            width: 46px;
            height: 46px;
            margin: 0 auto 12px;
            display: flex;
            align-items: center;
            justify-content: center;
            border-radius: 14px;
            background: #e0f2fe;
            color: #0284c7;
            font-size: 1.35rem;
            font-weight: 900;
        }

        #fePage .fe-empty strong {
            display: block;
            margin-bottom: 5px;
            color: #0c4a6e;
            font-size: .95rem;
        }

        #fePage .fe-empty span {
            color: #64748b;
            font-size: .82rem;
        }

        #fePage .fe-comercial-box {
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            background: #fff;
            padding: 0;
            overflow: hidden;
        }

        #fePage .fe-fact-hero {
            background: #fff;
            padding: 14px 18px;
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            flex-wrap: wrap;
        }

        #fePage .fe-fact-hero-title {
            margin: 0;
            font-size: .95rem;
            font-weight: 700;
            color: #0f172a;
        }

        #fePage .fe-fact-hero-sub {
            margin: 2px 0 0;
            font-size: .78rem;
            color: #64748b;
        }

        #fePage .fe-fact-summary-inline {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
            font-size: .82rem;
            color: #475569;
        }

        #fePage .fe-fact-summary-inline strong {
            color: #0f2d6b;
            font-weight: 700;
            font-variant-numeric: tabular-nums;
        }

        #fePage .fe-fact-list {
            display: flex;
            flex-direction: column;
            gap: 8px;
            padding: 12px 16px 14px;
            background: #f8fafc;
        }

        #fePage .fe-fact-card {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            overflow: hidden;
            transition: border-color .15s ease;
        }

        #fePage .fe-fact-card.is-open {
            border-color: #cbd5e1;
        }

        #fePage .fe-fact-card-head {
            width: 100%;
            border: 0;
            background: #fff;
            padding: 11px 14px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            flex-wrap: wrap;
            cursor: pointer;
            text-align: left;
            font-family: inherit;
        }

        #fePage .fe-fact-card.is-open .fe-fact-card-head {
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
        }

        #fePage .fe-fact-card-head:hover {
            background: #f8fafc;
        }

        #fePage .fe-fact-card-left {
            display: flex;
            flex-direction: column;
            gap: 3px;
            min-width: 0;
            flex: 1;
        }

        #fePage .fe-fact-card-top {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }

        #fePage .fe-fact-num {
            font-size: .84rem;
            font-weight: 700;
            color: #0f2d6b;
        }

        #fePage .fe-fact-comp {
            font-size: .74rem;
            color: #64748b;
        }

        #fePage .fe-fact-card-meta {
            display: flex;
            align-items: center;
            gap: 6px;
            flex-wrap: wrap;
            font-size: .79rem;
            color: #334155;
        }

        #fePage .fe-fact-card-right {
            display: flex;
            align-items: center;
            gap: 12px;
            flex-shrink: 0;
        }

        #fePage .fe-fact-card-total {
            text-align: right;
            font-size: .92rem;
            font-weight: 700;
            color: #0f172a;
            font-variant-numeric: tabular-nums;
        }

        #fePage .fe-fact-chevron {
            color: #1d4ed8;
            font-size: .7rem;
            transition: transform .18s ease;
        }

        #fePage .fe-fact-card.is-open .fe-fact-chevron {
            transform: rotate(180deg);
        }

        #fePage .fe-fact-card-body {
            display: none;
            padding: 14px 16px;
            background: #fff;
        }

        #fePage .fe-fact-card.is-open .fe-fact-card-body {
            display: block;
        }

        #fePage .fe-fact-sec {
            margin-bottom: 14px;
        }

        #fePage .fe-fact-sec:last-child {
            margin-bottom: 0;
        }

        #fePage .fe-fact-sec-title {
            margin: 0 0 8px;
            font-size: .76rem;
            font-weight: 700;
            color: #1e3a8a;
            padding-bottom: 4px;
            border-bottom: 1px solid #f1f5f9;
        }

        #fePage .fe-fact-kv {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 7px 18px;
        }

        #fePage .fe-fact-kv-item {
            display: flex;
            flex-direction: column;
            gap: 1px;
            min-width: 0;
        }

        #fePage .fe-fact-kv-item span {
            font-size: .71rem;
            color: #64748b;
        }

        #fePage .fe-fact-kv-item strong {
            font-size: .81rem;
            font-weight: 600;
            color: #0f172a;
            overflow-wrap: anywhere;
        }

        #fePage .fe-fact-table {
            width: 100%;
            border-collapse: collapse;
            table-layout: fixed;
            font-size: .81rem;
        }

        #fePage .fe-fact-table th {
            padding: 7px 8px;
            background: #f8fafc;
            color: #475569;
            font-size: .72rem;
            font-weight: 700;
            text-align: left;
            border-top: 1px solid #e2e8f0;
            border-bottom: 1px solid #e2e8f0;
        }

        #fePage .fe-fact-table td {
            padding: 8px;
            border-bottom: 1px solid #f1f5f9;
            color: #0f172a;
            vertical-align: top;
            overflow-wrap: anywhere;
        }

        #fePage .fe-fact-concept-sub {
            display: block;
            font-size: .74rem;
            color: #64748b;
            margin-top: 2px;
        }

        #fePage .fe-fact-num {
            text-align: right !important;
            white-space: nowrap;
            font-variant-numeric: tabular-nums;
        }

        #fePage .fe-fact-trib {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            background: #f8fafc;
            overflow: hidden;
        }

        #fePage .fe-fact-trib-item {
            padding: 8px 12px;
            border-right: 1px solid #e2e8f0;
        }

        #fePage .fe-fact-trib-item:last-child {
            border-right: 0;
            background: #f1f5f9;
        }

        #fePage .fe-fact-trib-item span {
            display: block;
            font-size: .7rem;
            color: #64748b;
            margin-bottom: 2px;
        }

        #fePage .fe-fact-trib-item strong {
            font-size: .88rem;
            font-weight: 700;
            color: #0f172a;
            font-variant-numeric: tabular-nums;
        }

        #fePage .fe-fact-trib-item:last-child strong {
            color: #0f2d6b;
        }

        #fePage .fe-fact-empty {
            padding: 20px 16px;
            text-align: center;
            color: #64748b;
            font-size: .82rem;
        }

        #fePage .fe-fact-empty strong {
            display: block;
            color: #0f172a;
            font-size: .88rem;
            margin-bottom: 3px;
        }

        @media (max-width: 768px) {
            #fePage .fe-fact-kv,
            #fePage .fe-fact-trib {
                grid-template-columns: 1fr;
            }

            #fePage .fe-fact-trib-item {
                border-right: 0;
                border-bottom: 1px solid #e2e8f0;
            }

            #fePage .fe-fact-trib-item:last-child {
                border-bottom: 0;
            }

            #fePage .fe-fact-table {
                table-layout: auto;
            }
        }

        #fePage .fe-comercial-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            flex-wrap: wrap;
            margin-bottom: 12px;
            padding-bottom: 10px;
            border-bottom: 1px solid #e2ecfb;
        }

        #fePage .fe-comercial-subgrid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 12px;
        }

        #fePage .fe-comercial-card {
            background: #fff;
            border: 1px solid #e1eaf7;
            border-radius: 10px;
            padding: 11px 13px;
        }

        #fePage .fe-comercial-card-title {
            margin: 0 0 8px;
            font-size: .74rem;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: .04em;
            color: #1e3a8a;
        }

        #fePage .fe-comercial-kv {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 7px 12px;
        }

        #fePage .fe-comercial-kv-item span {
            display: block;
            font-size: .68rem;
            font-weight: 700;
            text-transform: uppercase;
            color: #64748b;
            margin-bottom: 1px;
        }

        #fePage .fe-comercial-kv-item strong {
            display: block;
            font-size: .82rem;
            font-weight: 600;
            color: #0f172a;
            overflow-wrap: anywhere;
        }

        #fePage .fe-comercial-table-wrap {
            background: #fff;
            border: 1px solid #e1eaf7;
            border-radius: 10px;
            overflow-x: auto;
            margin-bottom: 12px;
        }

        #fePage .fe-comercial-table {
            width: 100%;
            border-collapse: collapse;
            font-size: .81rem;
        }

        #fePage .fe-comercial-table th {
            background: #eef4fd;
            color: #1e3a8a;
            font-size: .71rem;
            font-weight: 800;
            text-transform: uppercase;
            padding: 8px 10px;
            text-align: left;
            border-bottom: 1px solid #dbe6f6;
        }

        #fePage .fe-comercial-table td {
            padding: 8px 10px;
            border-bottom: 1px solid #f1f5f9;
            color: #0f172a;
            vertical-align: top;
        }

        #fePage .fe-comercial-table tr:last-child td {
            border-bottom: 0;
        }

        #fePage .fe-comercial-num {
            text-align: right !important;
            white-space: nowrap;
            font-variant-numeric: tabular-nums;
        }

        #fePage .fe-comercial-totals {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 10px;
        }

        #fePage .fe-comercial-total-item {
            background: #fff;
            border: 1px solid #e1eaf7;
            border-radius: 9px;
            padding: 9px 11px;
        }

        #fePage .fe-comercial-total-item span {
            display: block;
            font-size: .69rem;
            font-weight: 700;
            text-transform: uppercase;
            color: #64748b;
            margin-bottom: 2px;
        }

        #fePage .fe-comercial-total-item strong {
            font-size: .92rem;
            font-weight: 800;
            color: #0f172a;
            font-variant-numeric: tabular-nums;
        }

        #fePage .fe-comercial-total-item.is-total {
            background: #eff6ff;
            border-color: #bfdbfe;
        }

        #fePage .fe-comercial-total-item.is-total strong {
            color: #1d4ed8;
        }

        #fePage .fe-comercial-empty {
            background: #fff;
            border: 1px dashed #cbd5e1;
            border-radius: 10px;
            padding: 16px;
            text-align: center;
            color: #475569;
            font-size: .83rem;
        }

        @media (max-width: 900px) {
            #fePage .fe-comercial-subgrid,
            #fePage .fe-comercial-kv,
            #fePage .fe-comercial-totals {
                grid-template-columns: 1fr;
            }
        }

        #fePage .fe-filters {
            display: grid;
            grid-template-columns: minmax(220px, 1.6fr) repeat(3, minmax(150px, 1fr)) auto;
            gap: 12px;
            align-items: end;
            padding: 15px 18px;
            margin-bottom: 14px;
        }

        #fePage .fe-field label {
            display: block;
            margin-bottom: 6px;
            color: #334155;
            font-size: .7rem;
            font-weight: 800;
            text-transform: uppercase;
        }

        #fePage .fe-input,
        #fePage .fe-select {
            width: 100%;
            min-height: 39px;
            padding: 8px 11px;
            border: 1px solid #bfd5e5;
            border-radius: 7px;
            background: #fff;
            color: #0f172a;
            font: inherit;
            font-size: .82rem;
        }

        #fePage .fe-input:focus,
        #fePage .fe-select:focus {
            outline: 2px solid rgba(14, 165, 233, .18);
            border-color: #0284c7;
        }

        #fePage .fe-actions {
            display: flex;
            gap: 8px;
        }

        #fePage .fe-btn {
            min-height: 39px;
            padding: 8px 14px;
            border: 1px solid #0284c7;
            border-radius: 7px;
            background: #0284c7;
            color: #fff;
            font-size: .8rem;
            font-weight: 800;
            cursor: pointer;
        }

        #fePage .fe-btn--secondary {
            background: #fff;
            color: #0369a1;
            border-color: #bfd5e5;
        }

        #fePage .fe-panel-heading {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 14px 18px;
            border-bottom: 1px solid #cce4f5;
            background: #f8fcff;
        }

        #fePage .fe-panel-heading .fe-panel-title { padding: 0; border: 0; background: transparent; }

        #fePage .fe-heading-group {
            display: inline-flex;
            align-items: center;
            gap: 14px;
            flex-wrap: wrap;
        }

        #fePage .fe-count {
            padding: 4px 9px;
            border-radius: 999px;
            background: #e0f2fe;
            color: #0369a1;
            font-size: .72rem;
            font-weight: 800;
        }

        #fePage .fe-grid {
            width: 100%;
            min-width: 0;
            border-collapse: collapse;
            table-layout: fixed;
        }

        #fePage .fe-grid th {
            padding: 11px 8px;
            white-space: normal;
            overflow-wrap: anywhere;
        }

        #fePage .fe-grid td {
            padding: 11px 8px;
            border-bottom: 1px solid #e2e8f0;
            color: #334155;
            font-size: .78rem;
            line-height: 1.4;
            vertical-align: top;
            overflow-wrap: anywhere;
        }

        #fePage .fe-grid th, #fePage .fe-grid td { box-sizing: border-box; }
        #fePage .fe-grid tr:hover td { background: #f8fcff; }
        #fePage .fe-grid .fe-process { color: #0369a1; font-weight: 800; white-space: normal; }
        #fePage .fe-grid .fe-client { color: #0f172a; font-weight: 700; }
        #fePage .fe-grid .fe-detail { white-space: normal; }
        #fePage .fe-grid .fe-money { white-space: normal; font-weight: 800; color: #0f766e; }

        #fePage .fe-grid th:nth-child(1), #fePage .fe-grid td:nth-child(1) { width: 7%; }
        #fePage .fe-grid th:nth-child(2), #fePage .fe-grid td:nth-child(2) { width: 17%; }
        #fePage .fe-grid th:nth-child(3), #fePage .fe-grid td:nth-child(3) { width: 10%; }
        #fePage .fe-grid th:nth-child(4), #fePage .fe-grid td:nth-child(4) { width: 13%; }
        #fePage .fe-grid th:nth-child(5), #fePage .fe-grid td:nth-child(5) { width: 7%; }
        #fePage .fe-grid th:nth-child(6), #fePage .fe-grid td:nth-child(6) { width: 7%; }
        #fePage .fe-grid th:nth-child(7), #fePage .fe-grid td:nth-child(7) { width: 10%; }
        #fePage .fe-grid th:nth-child(8), #fePage .fe-grid td:nth-child(8) { width: 12%; }
        #fePage .fe-grid th:nth-child(9), #fePage .fe-grid td:nth-child(9) { width: 8%; }
        #fePage .fe-grid th:nth-child(10), #fePage .fe-grid td:nth-child(10) { width: 9%; }

        #fePage .fe-status {
            display: inline-block;
            max-width: 100%;
            box-sizing: border-box;
            white-space: normal;
            overflow-wrap: break-word;
            padding: 4px 8px;
            border: 1px solid #bae6fd;
            border-radius: 999px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .68rem;
            font-weight: 800;
        }

        #fePage .fe-status--done { border-color: #bbf7d0; background: #f0fdf4; color: #15803d; }
        #fePage .fe-status--returned { border-color: #fed7aa; background: #fff7ed; color: #c2410c; }

        #fePage .fe-badge {
            display: inline-block;
            padding: 3px 8px;
            border-radius: 999px;
            font-size: .68rem;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: .03em;
            white-space: nowrap;
        }
        #fePage .fe-badge--success { background: #dcfce7; color: #15803d; border: 1px solid #bbf7d0; }
        #fePage .fe-badge--warning { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        #fePage .fe-badge--danger { background: #fee2e2; color: #b91c1c; border: 1px solid #fecaca; }
        #fePage .fe-badge--info { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }
        #fePage .fe-badge--neutral { background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; }

        #fePage .fe-invoice-mono {
            font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
            font-size: .8rem;
            font-weight: 600;
            color: #0c4a6e;
            letter-spacing: .02em;
        }
        #fePage .fe-invoice-saldo-badge {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 4px 10px;
            border-radius: 999px;
            border: 1px solid #bae6fd;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .75rem;
            font-weight: 600;
            margin-top: 4px;
        }
        #fePage .fe-invoice-saldo-badge--warning { border-color: #fde68a; background: #fffbeb; color: #92400e; }
        #fePage .fe-invoice-saldo-badge--danger { border-color: #fecaca; background: #fef2f2; color: #b91c1c; }
        #fePage .fe-req { color: #dc2626; font-weight: 700; margin-left: 2px; }
        #fePage .fe-invoice-status-detail { font-size: .68rem; color: #64748b; margin-top: 3px; max-width: 140px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; cursor: help; }
        #fePage .fe-invoice-msg--warning {
            display: block;
            margin-bottom: 18px;
            padding: 12px 14px;
            border: 1px solid #fde68a;
            border-radius: 9px;
            background: #fffbeb;
            color: #92400e;
            font-size: .8rem;
        }
        #fePage .fe-invoice-msg--info {
            display: block;
            margin-bottom: 18px;
            padding: 12px 14px;
            border: 1px solid #bae6fd;
            border-radius: 9px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .8rem;
        }
        #fePage .fe-btn--loading {
            opacity: .75;
            cursor: wait !important;
            pointer-events: none;
        }

        #fePage .fe-row-action {
            display: inline-block;
            max-width: 100%;
            text-align: center;
            white-space: normal;
            overflow-wrap: anywhere;
            align-items: center;
            justify-content: center;
            min-height: 30px;
            padding: 5px 9px;
            border: 1px solid #7dd3fc;
            border-radius: 6px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .72rem;
            font-weight: 800;
            text-decoration: none;
        }

        #fePage .fe-return-alert {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            margin-bottom: 12px;
            padding: 13px 18px;
            border: 1.5px solid #fca5a5;
            border-left: 6px solid #dc2626;
            border-radius: 10px;
            background: linear-gradient(135deg, #fff5f5 0%, #fffbeb 100%);
            color: #7f1d1d;
            box-shadow: 0 6px 18px rgba(220, 38, 38, .12), 0 1px 3px rgba(0, 0, 0, .05);
            font-size: 13.5px;
            font-weight: 600;
        }

        #fePage .fe-return-alert strong {
            display: inline-block;
            margin-right: 8px;
            padding: 2px 7px;
            border-radius: 4px;
            background: #dc2626;
            color: #fff;
            font-size: 11px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: .04em;
        }

        #fePage .fe-return-alert .fe-row-action {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 7px 14px;
            border-radius: 7px;
            background: #dc2626;
            color: #fff;
            font-size: 12.5px;
            font-weight: 700;
            text-decoration: none;
            white-space: nowrap;
            border: none;
        }

        #fePage .fe-return-alert .fe-row-action:hover {
            background: #b91c1c;
            color: #fff;
        }

        #fePage .fe-message {
            display: block;
            margin-bottom: 14px;
            padding: 11px 14px;
            border: 1px solid #bae6fd;
            border-radius: 8px;
            background: #f0f9ff;
            color: #075985;
            font-size: .82rem;
            font-weight: 700;
        }

        #fePage .fe-message--error { border-color: #fecaca; background: #fef2f2; color: #b91c1c; }
        #fePage .fe-message--ok { border-color: #bbf7d0; background: #f0fdf4; color: #15803d; }

        #fePage .fe-management { margin-bottom: 14px; }
        #fePage .fe-management-body { padding: 18px; }
        #fePage .fe-management-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 14px;
        }
        #fePage .fe-field--wide { grid-column: span 2; }
        #fePage .fe-textarea { min-height: 86px; resize: vertical; }
        #fePage .fe-help { display: block; margin-top: 5px; color: #64748b; font-size: .72rem; }
        #fePage .fe-management-actions {
            display: flex;
            justify-content: flex-end;
            gap: 8px;
            margin-top: 16px;
            padding-top: 14px;
            border-top: 1px solid #e2e8f0;
        }
        #fePage .fe-contact-actions { display: flex; gap: 8px; margin-top: 10px; flex-wrap: wrap; }
        #fePage .fe-contact-actions .fe-contact-btn {
            min-width: 110px;
            border: 1px solid #0284c7 !important;
            background: #0284c7 !important;
            background-image: none !important;
            color: #fff !important;
            box-shadow: none !important;
            font-family: inherit !important;
            font-weight: 800 !important;
        }
        #fePage .fe-contact-actions .fe-contact-btn:hover {
            border-color: #0369a1 !important;
            background: #0369a1 !important;
            background-image: none !important;
        }
        #fePage .fe-evidence-section {
            grid-column: span 2;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 16px;
        }
        #fePage .fe-evidence-grid {
            display: grid;
            grid-template-columns: 1fr;
            max-width: 620px;
            margin: 10px auto 12px auto;
        }
        #fePage .fe-evidence-card {
            background: #ffffff;
            border: 1px solid #dbe4ef;
            border-radius: 10px;
            padding: 12px;
            display: flex;
            flex-direction: column;
            justify-content: space-between;
            box-shadow: 0 1px 3px rgba(0,0,0,0.04);
        }
        #fePage .fe-evidence-card-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            margin-bottom: 10px;
            padding-bottom: 8px;
            border-bottom: 1px solid #f1f5f9;
        }
        #fePage .fe-evidence-card-title {
            font-size: .84rem;
            font-weight: 700;
            color: #1e293b;
            margin: 0;
            flex: 1;
            text-align: right;
        }
        #fePage .fe-evidence-card-body {
            min-height: 120px;
            display: flex;
            flex-direction: column;
            justify-content: center;
        }
        #fePage .fe-evidence-preview {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 6px;
            padding: 6px 0;
        }
        #fePage .fe-evidence-img {
            max-width: 100%;
            max-height: 220px;
            border-radius: 8px;
            border: 1px solid #cbd5e1;
            box-shadow: 0 1px 4px rgba(0,0,0,0.06);
            object-fit: contain;
            background: #ffffff;
            cursor: pointer;
            transition: transform .15s ease;
        }
        #fePage .fe-evidence-img:hover {
            transform: scale(1.02);
        }
        #fePage .fe-evidence-name {
            font-size: .74rem;
            color: #64748b;
            word-break: break-all;
            text-align: center;
        }
        #fePage .fe-evidence-placeholder {
            min-height: 110px;
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            text-align: center;
            padding: 12px;
            background: #f8fafc;
            border: 1px dashed #cbd5e1;
            border-radius: 8px;
            gap: 6px;
        }
        #fePage .fe-evidence-placeholder p {
            margin: 0;
            font-size: .75rem;
            color: #64748b;
        }
        #fePage .fe-evidence-manual-box {
            margin-top: 10px;
            padding: 12px 14px;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
        }
        #fePage .fe-invoice-section { margin-top: 22px; overflow: hidden; border: 1px solid #dbe4ef; border-radius: 16px; background: #fff; }
        #fePage .fe-invoice-toolbar { display: flex; align-items: center; justify-content: space-between; gap: 18px; padding: 22px 24px; border-bottom: 1px solid #e2e8f0; }
        #fePage .fe-invoice-toolbar h3 { margin: 0; font-size: 1.05rem; color: #153657; }
        #fePage .fe-invoice-toolbar p { margin: 6px 0 0; color: #64748b; font-size: .82rem; }
        #fePage .fe-invoice-toolbar .fe-btn { flex: none; border-radius: 10px; background: #1d4ed8; border-color: #1d4ed8; padding: 11px 18px; white-space: nowrap; }
        #fePage .fe-invoice-scroll { width: 100%; max-height: 480px; overflow: auto; -webkit-overflow-scrolling: touch; }
        #fePage .fe-invoice-grid { width: 100%; min-width: 0; table-layout: fixed; border-collapse: separate; border-spacing: 0; }
        #fePage .fe-invoice-grid th { position: sticky; top: 0; z-index: 1; padding: 5px 6px; border-bottom: 1px solid #dbe4ef; background: #f1f5f9; color: #475569; font-size: .7rem; font-weight: 700; text-align: left; white-space: nowrap; }
        #fePage .fe-invoice-grid td { padding: 5px 6px; border-bottom: 1px solid #edf2f7; color: #334155; font-size: .75rem; line-height: 1.3; vertical-align: middle; white-space: nowrap; }
        #fePage .fe-invoice-grid tr:nth-child(even) td { background: #f8fafc; }
        #fePage .fe-invoice-grid tr:hover td { background: #eff6ff; }
        #fePage .fe-invoice-grid .fe-invoice-number { text-align: right; white-space: normal; overflow-wrap: anywhere; font-variant-numeric: tabular-nums; }
        #fePage .fe-invoice-grid .fe-invoice-text { min-width: 0; white-space: pre-line; overflow-wrap: anywhere; }
        #fePage .fe-invoice-grid .fe-select { width: auto; min-width: 96px; min-height: 30px; padding: 4px 6px; font-size: .75rem; }
        #fePage .fe-invoice-selectable { cursor: pointer; }
        #fePage .fe-invoice-selectable:focus { outline: 2px solid #0284c7; outline-offset: -2px; }
        #fePage .fe-invoice-grid tr.fe-invoice-selected td { background: #e0f2fe; }
        #fePage .fe-invoice-grid .fe-invoice-actions { position: sticky; right: 0; min-width: 180px; background: #fff; box-shadow: -8px 0 14px -12px #475569; }
        #fePage .fe-invoice-grid th.fe-invoice-actions { z-index: 2; background: #f1f5f9; }
        #fePage .fe-invoice-actions .fe-row-action { display: inline-block; margin: 7px 8px 0 0; padding: 5px 9px; border: 1px solid #dbe4ef; border-radius: 7px; background: #fff; color: #1d4ed8; font-size: .7rem; text-decoration: none; }
        #fePage .fe-invoice-status { display: block; width: fit-content; padding: 4px 10px; border-radius: 20px; background: #fff7ed; color: #9a3412; font-size: .7rem; font-weight: 700; }
        #fePage .fe-invoice-status--done { background: #eff6ff; color: #1d4ed8; }
        #fePage .fe-invoice-status-cell { display: flex; flex-direction: column; gap: 4px; align-items: flex-start; }
        #fePage .fe-invoice-alert-revisar { display: inline-flex; align-items: center; gap: 4px; padding: 3px 8px; border-radius: 6px; background: #fffbeb; color: #b45309; border: 1px solid #fde68a; font-size: .68rem; font-weight: 700; line-height: 1.2; margin-top: 2px; }
        #fePage .fe-invoice-alert-revisar .fe-alert-icon { font-size: .75rem; }
        #fePage .fe-btn-consultar-estado { display: inline-flex; align-items: center; gap: 3px; margin-top: 3px; padding: 2px 7px; border-radius: 5px; border: 1px solid #bae6fd; background: #f0f9ff; color: #0284c7; font-size: .68rem; font-weight: 600; text-decoration: none; transition: all .15s ease-in-out; }
        #fePage .fe-btn-consultar-estado:hover { background: #0284c7; color: #ffffff; border-color: #0284c7; text-decoration: none; }
        #fePage .fe-invoice-empty { padding: 40px 24px; color: #64748b; font-size: .85rem; text-align: center; background: #f8fafc; }
        #fePage .fe-invoice-modal { position: fixed; inset: 0; z-index: 13000; display: none; align-items: center; justify-content: center; padding: 20px; background: rgba(15, 23, 42, .58); backdrop-filter: blur(4px); box-sizing: border-box; }
        #fePage .fe-invoice-modal.is-open { display: flex; }
        #fePage .fe-invoice-dialog { display: flex; flex-direction: column; width: min(1000px, 100%); max-height: calc(100vh - 40px); overflow: hidden; border-radius: 20px; background: #fff; box-shadow: 0 28px 80px rgba(15, 23, 42, .3); }
        #fePage .fe-invoice-modal-header { display: flex; justify-content: space-between; align-items: flex-start; gap: 20px; padding: 24px 28px; border-bottom: 1px solid #e2e8f0; background: #f8fafc; }
        #fePage .fe-invoice-eyebrow { color: #1d4ed8; font-size: .65rem; font-weight: 800; letter-spacing: .12em; }
        #fePage .fe-invoice-modal-header h2 { margin: 6px 0; color: #0f2944; font-size: 1.5rem; }
        #fePage .fe-invoice-modal-header p { margin: 0; color: #64748b; font-size: .84rem; }
        #fePage .fe-invoice-close { display: grid; place-items: center; width: 36px; height: 36px; flex: none; border: 1px solid #e2e8f0; border-radius: 10px; background: #fff; color: #475569; font-size: 24px; cursor: pointer; }
        #fePage .fe-invoice-modal-body { overflow-y: auto; padding: 24px 28px; }
        #fePage .fe-invoice-form-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 16px; }
        #fePage .fe-invoice-field-full { grid-column: 1 / -1; }
        #fePage .fe-invoice-modal .fe-field label { margin-bottom: 7px; color: #475569; font-size: .73rem; font-weight: 600; text-transform: none; letter-spacing: 0; }
        #fePage .fe-invoice-modal .fe-input { width: 100%; min-height: 42px; padding: 10px 12px; border: 1px solid #d4deea; border-radius: 9px; background: #fff; color: #1e293b; font: inherit; font-size: .83rem; box-sizing: border-box; box-shadow: none; }
        #fePage .fe-invoice-modal .fe-input:focus { outline: 2px solid #bfdbfe; outline-offset: 1px; border-color: #3b82f6; }
        #fePage .fe-invoice-total .fe-input { border-color: #93c5fd; background: #eff6ff; color: #1d4ed8; font-weight: 700; }
        #fePage .fe-invoice-completion { display: flex; align-items: center; justify-content: space-between; gap: 14px; margin-top: 20px; color: #64748b; font-size: .75rem; }
        #fePage .fe-invoice-completion label { margin-left: 6px; color: #334155; font-weight: 600; }
        #fePage .fe-invoice-completion input { accent-color: #1d4ed8; }
        #fePage .fe-invoice-modal-footer { display: flex; justify-content: space-between; gap: 12px; padding: 18px 28px; border-top: 1px solid #e2e8f0; background: #f8fafc; }
        #fePage .fe-invoice-footer-actions { display: flex; gap: 10px; }
        #fePage .fe-invoice-modal .fe-btn { flex: none; padding: 10px 16px; border-radius: 9px; background: #1d4ed8; border-color: #1d4ed8; font-weight: 600; }
        #fePage .fe-invoice-modal .fe-btn--secondary { background: #fff; color: #475569; border-color: #d4deea; }
        #fePage .fe-invoice-error { display: block; margin-bottom: 18px; padding: 12px 14px; border: 1px solid #fecaca; border-radius: 9px; background: #fef2f2; color: #b91c1c; font-size: .8rem; }
        @media (max-width: 640px) {
            #fePage .fe-invoice-form-grid { grid-template-columns: 1fr; }
            #fePage .fe-invoice-toolbar { align-items: flex-start; flex-direction: column; padding: 18px; }
            #fePage .fe-invoice-modal { padding: 10px; }
            #fePage .fe-invoice-dialog { max-height: calc(100vh - 20px); border-radius: 14px; }
            #fePage .fe-invoice-modal-header, #fePage .fe-invoice-modal-body { padding: 18px; }
            #fePage .fe-invoice-completion, #fePage .fe-invoice-modal-footer { align-items: stretch; flex-direction: column; }
            #fePage .fe-invoice-modal-footer { padding: 14px 18px; }
            #fePage .fe-invoice-footer-actions .fe-btn { flex: 1; }
        }

        #fePage .fe-btn--danger { border-color: #dc2626; background: #fff; color: #b91c1c; }
        #fePage .fe-btn--success { border-color: #1d4ed8; background: #1d4ed8; }

        #fePage .fe-return-overlay {
            position: fixed;
            inset: 0;
            z-index: 12000;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 20px;
            background: rgba(15, 23, 42, .62);
            backdrop-filter: blur(3px);
        }

        #fePage .fe-return-dialog {
            width: min(620px, 100%);
            overflow: hidden;
            border: 1px solid #bfdbfe;
            border-radius: 16px;
            background: #fff;
            box-shadow: 0 24px 70px rgba(15, 23, 42, .28);
        }

        #fePage .fe-return-header {
            padding: 18px 20px;
            border-bottom: 1px solid #dbeafe;
            background: linear-gradient(135deg, #eff6ff, #e0f2fe);
        }

        #fePage .fe-return-header strong { display: block; color: #0c4a6e; font-size: 1.05rem; }
        #fePage .fe-return-header span { display: block; margin-top: 4px; color: #475569; font-size: .8rem; }
        #fePage .fe-return-body { display: grid; gap: 14px; padding: 20px; }
        #fePage .fe-return-commercial.is-hidden { display: none; }
        #fePage .fe-return-actions {
            display: flex;
            justify-content: flex-end;
            gap: 8px;
            padding: 15px 20px;
            border-top: 1px solid #e2e8f0;
            background: #f8fafc;
        }

        #fePage .fe-mail-addresses {
            display: grid;
            gap: 12px;
        }
        #fePage .fe-mail-list { min-height: 58px; resize: vertical; }
        #fePage .fe-mail-hint { margin: 0; color: #64748b; font-size: .73rem; }
        #fePage .fe-mail-option {
            padding: 11px 12px;
            border: 1px solid #dbeafe;
            border-radius: 8px;
            background: #f8fbff;
        }
        #fePage .fe-mail-option .fe-mail-check {
            display: inline-flex;
            align-items: center;
            gap: 8px;
        }
        #fePage .fe-mail-option .fe-mail-check input[type="checkbox"] {
            width: 16px !important;
            height: 16px !important;
            margin: 0 !important;
            padding: 0 !important;
            appearance: auto !important;
            accent-color: #0284c7;
            box-shadow: none !important;
        }
        #fePage .fe-mail-option .fe-mail-check label {
            display: inline !important;
            margin: 0 !important;
            padding: 0 !important;
            border: 0 !important;
            background: transparent !important;
            color: #334155 !important;
            font-size: .78rem;
            font-weight: 700;
            line-height: 1.3;
            text-transform: none;
            box-shadow: none !important;
            cursor: pointer;
        }
        #fePage .fe-mail-attachment {
            display: block;
            margin-top: 6px;
            color: #475569;
            font-size: .76rem;
        }
        #fePage .fe-mail-footer-manual { display: none; }
        #fePage .fe-mail-footer-manual.is-visible { display: block; }
        #fePage .fe-mail-footer-auto {
            padding: 10px;
            border: 1px solid #dbeafe;
            border-radius: 8px;
            background: #fff;
        }
        #fePage .fe-mail-footer-auto.is-hidden { display: none; }
        #fePage .fe-mail-footer-auto img { display: block; width: 100%; height: auto; }
        #fePage .fe-mail-footer-manual .fe-field + .fe-field { margin-top: 12px; }
        #fePage .fe-mail-footer-manual input[type="file"]::file-selector-button {
            margin-right: 10px;
            padding: 5px 9px;
            border: 1px solid #bfd5e5;
            border-radius: 5px;
            background: #f0f9ff;
            color: #0369a1;
            cursor: pointer;
        }
        #fePage .fe-mail-dialog {
            display: flex;
            max-height: calc(100vh - 40px);
            flex-direction: column;
        }
        #fePage .fe-mail-dialog .fe-return-body { overflow-y: auto; }
        #fePage .fe-mail-dialog .fe-message { margin: 0; }
        #fePage .fe-mail-dialog .fe-btn {
            border-color: #0284c7 !important;
            background: #0284c7 !important;
            background-image: none !important;
            color: #fff !important;
            text-indent: 0 !important;
        }
        #fePage .fe-mail-dialog .fe-btn--secondary {
            border-color: #bfd5e5 !important;
            background: #fff !important;
            color: #0369a1 !important;
        }

        #fePage .fe-grid .pagination table { width: auto; min-width: 0; table-layout: auto; }

        #fePage .fe-grid .pagination td {
            width: auto;
            padding: 12px;
            text-align: center;
        }

        #fePage .fe-grid .pagination a,
        #fePage .fe-grid .pagination span {
            display: inline-flex;
            min-width: 30px;
            min-height: 30px;
            margin: 0 2px;
            align-items: center;
            justify-content: center;
            border: 1px solid #bae6fd;
            border-radius: 6px;
            color: #0369a1;
            text-decoration: none;
        }

        #fePage .fe-grid .pagination span { background: #0284c7; color: #fff; }

        @media (max-width: 1280px) {
            #fePage .fe-grid th, #fePage .fe-grid td { padding: 9px 4px; font-size: .68rem; }
            #fePage .fe-grid td:nth-child(6), #fePage .fe-grid td:nth-child(7) { white-space: normal; overflow-wrap: anywhere; }
            #fePage .fe-status, #fePage .fe-row-action { padding: 4px; font-size: .65rem; }
        }

        @media (max-width: 800px) {
            #fePage { padding: 0 8px; }
            #fePage .fe-metrics { grid-template-columns: 1fr; }
            #fePage .fe-header { padding: 15px; }
            #fePage .fe-filters { grid-template-columns: 1fr; }
            #fePage .fe-management-grid { grid-template-columns: 1fr; }
            #fePage .fe-field--wide { grid-column: auto; }
            #fePage .fe-actions { justify-content: stretch; }
            #fePage .fe-btn { flex: 1; }
        }

        @media (min-width: 801px) and (max-width: 1280px) {
            #fePage .fe-filters { grid-template-columns: repeat(2, minmax(0, 1fr)); }
        }
        #fePage .fe-invoice-toolbar { flex-direction: column; align-items: flex-start; gap: 10px; }
        #fePage .fe-invoice-grid th { white-space: normal; overflow-wrap: anywhere; }
        #fePage .fe-invoice-grid th:nth-child(1) { width: 17%; }
        #fePage .fe-invoice-grid th:nth-child(2) { width: 13%; }
        #fePage .fe-invoice-grid th:nth-child(3) { width: 17%; }
        #fePage .fe-invoice-grid th:nth-child(4) { width: 17%; }
        #fePage .fe-invoice-grid th:nth-child(n+5) { width: 9%; }
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <main id="fePage">
        <asp:Panel ID="pnlRetornos" runat="server" CssClass="fe-return-alert" Visible="False">
            <div><strong>Urgente</strong><asp:Label ID="lblRetornos" runat="server"></asp:Label></div>
            <asp:LinkButton ID="btnVerRetornos" runat="server" CssClass="fe-row-action" Text="VER RESPUESTA →" OnClick="btnVerRetornos_Click" CausesValidation="False"></asp:LinkButton>
        </asp:Panel>

        <asp:Panel ID="pnlRespuestaRetorno" runat="server" CssClass="crm-return-modal-overlay" Visible="False">
            <asp:HiddenField ID="hfRespuestaVentaId" runat="server" />
            <div class="crm-return-modal-card" role="dialog" aria-modal="true" aria-labelledby="feResponseTitle">
                <div class="crm-return-modal-header">
                    <div class="crm-return-modal-badge">
                        <span class="crm-return-beacon" style="width:8px;height:8px;display:inline-block;"></span>
                        <span>Acción inmediata requerida</span>
                    </div>
                    <h2 id="feResponseTitle" class="crm-return-modal-title">Trámite Devuelto Pendiente</h2>
                </div>
                <div class="crm-return-modal-body">
                    <div class="crm-return-modal-banner">
                        <div class="crm-return-modal-icon">
                            <svg viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                <path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"></path>
                                <line x1="12" y1="9" x2="12" y2="13"></line>
                                <line x1="12" y1="17" x2="12.01" y2="17"></line>
                            </svg>
                        </div>
                        <div>
                            <div class="crm-return-modal-text-lead">Respuesta recibida para el proceso <asp:Label ID="lblRespuestaProceso" runat="server"></asp:Label></div>
                            <p class="crm-return-modal-text-desc"><asp:Label ID="lblRespuestaCliente" runat="server"></asp:Label> · <asp:Label ID="lblRespuestaFecha" runat="server"></asp:Label> · <asp:Label ID="lblRespuestaUsuario" runat="server"></asp:Label></p>
                        </div>
                    </div>
                    <p class="crm-return-modal-guidance"><asp:Label ID="lblRespuestaRetorno" runat="server"></asp:Label></p>
                    <a href="#" class="crm-history-link" onclick="return crmAbrirHistorial(document.getElementById('<%= hfRespuestaVentaId.ClientID %>').value)">Historial devoluciones</a>
                </div>
                <div class="crm-return-modal-footer">
                    <asp:LinkButton ID="btnGestionarRespuesta" runat="server" CssClass="crm-return-btn-manage" CausesValidation="False" OnClick="btnGestionarRespuesta_Click">⚡ CONTINUAR GESTIÓN</asp:LinkButton>
                    <asp:LinkButton ID="btnCerrarRespuestaRetorno" runat="server" CssClass="crm-return-btn-dismiss" CausesValidation="False" OnClick="btnCerrarRespuestaRetorno_Click">CERRAR Y RECORDAR LUEGO</asp:LinkButton>
                </div>
            </div>
        </asp:Panel>

        <section class="fe-panel fe-filters" aria-label="Filtros de búsqueda" data-filtros-auto="1">
            <div class="fe-field">
                <label for="<%= txtBuscar.ClientID %>">Cliente, identificación o proceso</label>
                <asp:TextBox ID="txtBuscar" runat="server" CssClass="fe-input" placeholder="Buscar venta..." autocomplete="off"></asp:TextBox>
                <datalist id="feSugerenciasBusqueda">
                    <asp:Repeater ID="rptSugerenciasBusqueda" runat="server">
                        <ItemTemplate><option value="<%#: Eval("Valor") %>"></option></ItemTemplate>
                    </asp:Repeater>
                </datalist>
            </div>
            <div class="fe-field">
                <label for="<%= ddlEstado.ClientID %>">Estado</label>
                <asp:DropDownList ID="ddlEstado" runat="server" CssClass="fe-select">
                    <asp:ListItem Value="ACTIVAS" Selected="True">Activas</asp:ListItem>
                    <asp:ListItem Value="10">En gestión</asp:ListItem>
                    <asp:ListItem Value="10-GESTION">Pendiente</asp:ListItem>
                    <asp:ListItem Value="6">Análisis</asp:ListItem>
                    <asp:ListItem Value="11">Cobranza</asp:ListItem>
                    <asp:ListItem Value="1">Finalizado</asp:ListItem>
                    <asp:ListItem Value="7">Comercial</asp:ListItem>
                    <asp:ListItem Value="">Todas</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="fe-field">
                <label for="<%= txtFechaDesde.ClientID %>">Desde</label>
                <asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
            </div>
            <div class="fe-field">
                <label for="<%= txtFechaHasta.ClientID %>">Hasta</label>
                <asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
            </div>
            <div class="fe-actions">
                <asp:Button ID="btnLimpiar" runat="server" Text="LIMPIAR" CssClass="fe-btn fe-btn--secondary radPreventDecorate" OnClick="btnLimpiar_Click" />
                <asp:Button ID="btnConsultar" runat="server" Text="CONSULTAR" CssClass="fe-btn radPreventDecorate" OnClick="btnConsultar_Click"  data-consultar-auto="1" CausesValidation="false"/>
            </div>
        </section>

        <asp:Panel ID="pnlMensaje" runat="server" Visible="False">
            <asp:Label ID="lblMensaje" runat="server"></asp:Label>
        </asp:Panel>

        <header class="fe-header"><asp:HyperLink ID="lnkAccesoProveedor" runat="server" CssClass="fe-btn radPreventDecorate" Target="_blank" rel="noopener noreferrer" Visible="false" NavigateUrl="https://efact.numericasoftware.com/" Text="Acceder a efact"></asp:HyperLink>
            <div>
                <div class="fe-kicker">Servicio al Cliente</div>
                <h1 class="fe-service-title"><asp:Label ID="lblTituloPagina" runat="server" Text="Facturación electrónica"></asp:Label><asp:Label ID="lblClienteTitulo" runat="server" CssClass="fe-title-client" Visible="false" /></h1>
                <p class="fe-subtitle">Bandeja exclusiva para ventas de facturación electrónica E-fact.</p>
            </div>
            <div class="fe-system"><span class="fe-system-dot"></span>FACTURADOR</div>
        </header>

        <asp:Panel ID="pnlHerramientasOrden" runat="server" CssClass="fe-service-tools" Visible="false">
            <crm:DatosAccesoEfact ID="datosAccesoEfact" runat="server" Visible="false" />
            <asp:Panel ID="pnlRequisitosPaquete" runat="server" Visible="false" CssClass="paquete-requisitos-launch">
                <button type="button" class="ve-boton radPreventDecorate" onclick="this.nextElementSibling.showModal();">Ver requisitos</button>
                <dialog class="paquete-ventana" aria-label="Requisitos del paquete de facturación">
                    <div class="ve-modal-titulo"><h3>Requisitos del paquete de facturación</h3><button type="button" class="app-dialog-close" aria-label="Cerrar" onclick="this.closest('dialog').close();">&times;</button></div>
                    <crm:VentaElectronicaDatos ID="datosPaquete" runat="server" OnArchivoActualizado="ReabrirRequisitosPaquete" />
                    <asp:Label ID="lblRequisitosPaqueteMensaje" runat="server" CssClass="fe-help" role="status" />
                    <asp:Button ID="btnGuardarRequisitosPaquete" runat="server" Text="Guardar requisitos" CssClass="ve-boton radPreventDecorate" CausesValidation="false" OnClick="GuardarRequisitosPaquete" />
                </dialog>
            </asp:Panel>
        </asp:Panel>

        <asp:Panel ID="pnlGestion" runat="server" CssClass="fe-panel fe-management" Visible="False">
            <asp:Label ID="lblClienteGestion" runat="server" Visible="false" />
            <div class="fe-panel-heading">
                <div class="fe-heading-group">
                    <asp:Label ID="lblGestionTitulo" runat="server" Text="Gestionar Orden" CssClass="fe-panel-title"></asp:Label>

                </div>
            </div>
            <div class="fe-management-body">
                <efact:Integracion ID="integracionEfact" runat="server" Visible="false" />
                <asp:HiddenField ID="hfVentaId" runat="server" />
                <asp:HiddenField ID="hfTelefonoCliente" runat="server" />
                <asp:HiddenField ID="hfCorreoCliente" runat="server" />
                <asp:HiddenField ID="hfNombreCliente" runat="server" />
                <div class="fe-management-grid">
                    <div class="fe-field">
                        <label for="<%= txtReferenciaEfact.ClientID %>">NRO PROCESO</label>
                        <asp:TextBox ID="txtReferenciaEfact" runat="server" CssClass="fe-input" MaxLength="100" ReadOnly="True"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtFechaVencimiento.ClientID %>">Fecha de vencimiento</label>
                        <asp:TextBox ID="txtFechaVencimiento" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtFechaFinalizacion.ClientID %>">Fecha de finalización *</label>
                        <asp:TextBox ID="txtFechaFinalizacion" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
                    </div>
                    <asp:Panel ID="pnlResumenEconomicoVenta" runat="server" Visible="false" CssClass="fe-field fe-field--wide fe-comercial-box">
                        <div class="fe-comercial-head">
                            <div>
                                <label class="fe-section-subtitle" style="font-weight:800;color:#1e3a8a;display:block;margin-bottom:2px;">RESUMEN ECONÓMICO DE LA VENTA</label>
                                <span class="fe-help" style="margin:0;">Valor comercial del servicio registrado desde Comercial y estado de cobro.</span>
                            </div>
                            <asp:Label ID="lblEcoEstadoPago" runat="server" CssClass="fe-badge fe-badge--neutral" />
                        </div>
                        <div class="fe-comercial-totals" style="grid-template-columns:repeat(5,minmax(0,1fr));">
                            <div class="fe-comercial-total-item"><span>Valor total del servicio</span><strong><asp:Label ID="lblEcoTotal" runat="server" /></strong></div>
                            <div class="fe-comercial-total-item"><span>Anticipo recibido</span><strong><asp:Label ID="lblEcoAnticipo" runat="server" /></strong></div>
                            <div class="fe-comercial-total-item"><span>Pagos registrados</span><strong><asp:Label ID="lblEcoPagado" runat="server" /></strong></div>
                            <div class="fe-comercial-total-item is-total"><span>Saldo pendiente</span><strong><asp:Label ID="lblEcoSaldo" runat="server" /></strong></div>
                            <div class="fe-comercial-total-item"><span>Condición de pago</span><strong><asp:Label ID="lblEcoCondicion" runat="server" /></strong></div>
                        </div>
                    </asp:Panel>
                    <div class="fe-field fe-field--wide fe-comercial-box">
                        <div class="fe-fact-hero">
                            <div>
                                <h3 class="fe-fact-hero-title">Facturación del servicio</h3>
                                <p class="fe-fact-hero-sub">Comprobantes registrados desde Comercial.</p>
                            </div>
                            <asp:Panel ID="pnlFacturacionResumenInline" runat="server" Visible="false" CssClass="fe-fact-summary-inline">
                                <span><asp:Label ID="lblFacKpiCantidad" runat="server" /></span>
                                <span>&middot; Total facturado: <strong><asp:Label ID="lblFacKpiTotal" runat="server" /></strong></span>
                            </asp:Panel>
                        </div>

                        <asp:Panel ID="pnlFacturacionComercialVacia" runat="server" CssClass="fe-fact-empty" Visible="false">
                            <strong>No hay facturas registradas</strong>
                            <span>Todavía no se han recibido comprobantes desde Comercial para esta orden.</span>
                        </asp:Panel>

                        <asp:Panel ID="pnlFacturacionComercialDatos" runat="server" Visible="false">
                            <div class="fe-fact-list">
                                <asp:Repeater ID="rptFacturasComercial" runat="server">
                                    <ItemTemplate>
                                        <div class='<%# Convert.ToBoolean(Eval("ExpandidaPorDefecto")) ? "fe-fact-card is-open" : "fe-fact-card" %>'>
                                            <button type="button" class="fe-fact-card-head" aria-expanded='<%# Convert.ToBoolean(Eval("ExpandidaPorDefecto")) ? "true" : "false" %>' onclick="feToggleFacturaCard(this)">
                                                <div class="fe-fact-card-left">
                                                    <div class="fe-fact-card-top">
                                                        <span class="fe-fact-num">Factura #<%# Eval("IdFactura") %></span>
                                                        <span class="fe-fact-comp"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("NumeroComprobanteVisible"))) %></span>
                                                        <span class='<%# Eval("EstadoClase") %>'><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("EstadoTexto"))) %></span>
                                                    </div>
                                                    <div class="fe-fact-card-meta">
                                                        <span><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("ClienteFactura"))) %></span>
                                                        <span>&middot; <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Ruc"))) %></span>
                                                        <span>&middot; <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("FechaEmision"))) %></span>
                                                    </div>
                                                </div>
                                                <div class="fe-fact-card-right">
                                                    <span class="fe-fact-card-total"><%# Eval("TotalFormateado") %></span>
                                                    <span class="fe-fact-chevron" aria-hidden="true">&#9660;</span>
                                                </div>
                                            </button>
                                            <div class="fe-fact-card-body">
                                                <div class="fe-fact-sec">
                                                    <h4 class="fe-fact-sec-title">1. Datos generales</h4>
                                                    <div class="fe-fact-kv">
                                                        <div class="fe-fact-kv-item"><span>Cliente de Números</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("ClienteNumeros"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Nombre del cliente</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("ClienteFactura"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Cédula / RUC</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Ruc"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Dirección</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Direccion"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Teléfono</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Telefono"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Correo electrónico</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Correo"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Asesor</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Asesor"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Sistema de facturación</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("SistemaFacturacion"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Fecha de emisión</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("FechaEmision"))) %></strong></div>
                                                        <div class="fe-fact-kv-item"><span>Forma de pago</span><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("FormaPagoDescripcion"))) %></strong></div>
                                                    </div>
                                                </div>

                                                <div class="fe-fact-sec">
                                                    <h4 class="fe-fact-sec-title">2. Conceptos facturados</h4>
                                                    <table class="fe-fact-table">
                                                        <thead>
                                                            <tr>
                                                                <th style="width:48%;">Concepto</th>
                                                                <th class="fe-fact-num" style="width:14%;">Cantidad</th>
                                                                <th class="fe-fact-num" style="width:19%;">Precio unitario</th>
                                                                <th class="fe-fact-num" style="width:19%;">Importe</th>
                                                            </tr>
                                                        </thead>
                                                        <tbody>
                                                            <tr>
                                                                <td>
                                                                    <strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Concepto"))) %></strong>
                                                                    <span class="fe-fact-concept-sub"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Detalle"))) %></span>
                                                                </td>
                                                                <td class="fe-fact-num"><%# Eval("CantidadFormateada") %></td>
                                                                <td class="fe-fact-num"><%# Eval("PrecioUnitarioFormateado") %></td>
                                                                <td class="fe-fact-num"><%# Eval("ImporteFormateado") %></td>
                                                            </tr>
                                                        </tbody>
                                                    </table>
                                                </div>

                                                <div class="fe-fact-sec">
                                                    <h4 class="fe-fact-sec-title">3. Resumen tributario</h4>
                                                    <div class="fe-fact-trib">
                                                        <div class="fe-fact-trib-item"><span>Base imponible 0%</span><strong><%# Eval("Base0Formateada") %></strong></div>
                                                        <div class="fe-fact-trib-item"><span>Base imponible 15%</span><strong><%# Eval("Base15Formateada") %></strong></div>
                                                        <div class="fe-fact-trib-item"><span>IVA 15%</span><strong><%# Eval("Iva15Formateado") %></strong></div>
                                                        <div class="fe-fact-trib-item"><span>Total de factura</span><strong><%# Eval("TotalFormateado") %></strong></div>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                        </asp:Panel>
                    </div>

                    <div class="fe-field fe-field--wide fe-evidence-section">
                        <label class="fe-section-subtitle" style="font-weight:800;color:#1e3a8a;display:block;margin-bottom:4px;">EVIDENCIA DE RESPALDO / FINALIZACIÓN</label>
                        <span class="fe-help" style="margin-bottom:10px;">Adjunte el comprobante de respaldo o finalización (PDF, JPG o PNG. Máximo 8 MB). Se conservará en Cliente 360 &rarr; Documentos.</span>

                        <div class="fe-evidence-grid" style="display:none;">
                            <!-- Cuadro de Aprobación de la operación Efact -->
                            <div class="fe-evidence-card">
                                <div class="fe-evidence-card-head">
                                    <span class="fe-badge fe-badge--success">Aprobación</span>
                                    <h4 class="fe-evidence-card-title">Aprobación de la operación</h4>
                                </div>
                                <div class="fe-evidence-card-body">
                                    <asp:PlaceHolder ID="phEvidenciaAprobacionDisponible" runat="server" Visible="false">
                                        <div class="fe-evidence-preview">
                                            <asp:Image ID="imgEvidenciaAprobacion" runat="server" CssClass="fe-evidence-img" AlternateText="Aprobación de la operación" onclick="feAbrirCompraModal(this.src, 'Comprobante oficial de aprobación Efact');" title="Clic para ampliar comprobante" />
                                            <asp:Label ID="lblEvidenciaAprobacionNombre" runat="server" CssClass="fe-evidence-name"></asp:Label>
                                            <asp:LinkButton ID="btnDescargarAprobacion" runat="server" Text="DESCARGAR" CssClass="fe-row-action" OnClick="btnDescargarAprobacion_Click" CausesValidation="False" OnClientClick="setTimeout(function(){if(window.AppGlobalLoader)window.AppGlobalLoader.hide();},600);"></asp:LinkButton>
                                        </div>
                                    </asp:PlaceHolder>
                                    <asp:PlaceHolder ID="phEvidenciaAprobacionPendiente" runat="server" Visible="true">
                                        <div class="fe-evidence-placeholder">
                                            <asp:Label ID="lblEstadoAprobacionTexto" runat="server" CssClass="fe-badge fe-badge--warning" Text="Pendiente de aprobación en Efact"></asp:Label>
                                            <p>Disponible tras validar el PurchaseId en Efact.</p>
                                        </div>
                                    </asp:PlaceHolder>
                                </div>
                            </div>
                        </div>

                        <asp:PlaceHolder ID="phEvidenciaConfirmacionDisponible" runat="server" Visible="false">
                            <asp:Image ID="imgEvidenciaConfirmacion" runat="server" Visible="false" />
                            <asp:Label ID="lblEvidenciaConfirmacionNombre" runat="server" Visible="false" />
                            <asp:LinkButton ID="btnDescargarConfirmacion" runat="server" Visible="false" OnClick="btnDescargarConfirmacion_Click" CausesValidation="False" />
                        </asp:PlaceHolder>
                        <asp:PlaceHolder ID="phEvidenciaConfirmacionPendiente" runat="server" Visible="false" />

                        <!-- Carga manual de respaldo / finalización -->
                        <div class="fe-evidence-manual-box">
                            <label for="<%= fuEvidencia.ClientID %>">Evidencia manual de respaldo / finalización *</label>
                            <asp:FileUpload ID="fuEvidencia" runat="server" CssClass="fe-input" accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png" onchange="feActualizarNombreEvidencia(this)" />
                            <span id="feEvidenciaSeleccionada" class="fe-help" style="display:block;font-weight:600;color:#1e3a8a;margin-top:6px;">Ningún archivo seleccionado</span>
                            <span id="feEvidenciaErrorCliente" class="fe-help" style="display:none;color:#b91c1c;font-weight:700;margin-top:4px;"></span>
                            <span class="fe-help">Adjunta o reemplaza la captura que demuestre la finalización (PDF, JPG o PNG. Máximo 8 MB).</span>
                            <asp:Label ID="lblEvidenciaActual" runat="server" CssClass="fe-help" style="font-weight:600;color:#0369a1;margin-top:6px;display:block;"></asp:Label>
                            <asp:LinkButton ID="btnDescargarEvidencia" runat="server" Text="DESCARGAR ARCHIVO REGISTRADO" CssClass="fe-row-action" Visible="False" OnClick="btnDescargarEvidencia_Click" CausesValidation="False" OnClientClick="setTimeout(function(){if(window.AppGlobalLoader)window.AppGlobalLoader.hide();},600);"></asp:LinkButton>
                        </div>

                        <asp:HiddenField ID="hfAprobacionRutaVirtual" runat="server" />
                        <asp:HiddenField ID="hfAprobacionTipo" runat="server" />
                        <asp:HiddenField ID="hfAprobacionNombre" runat="server" />

                        <div class="fe-contact-actions">
                            <button type="button" class="fe-btn fe-contact-btn radPreventDecorate" onclick="return feAbrirWhatsApp();">WHATSAPP</button>
                            <button type="button" class="fe-btn fe-contact-btn radPreventDecorate" onclick="return feAbrirCorreo();">CORREO</button>
                            <asp:Button ID="btnHistorialPaquetes" runat="server" Text="HISTORIAL" CssClass="fe-btn fe-contact-btn radPreventDecorate" CausesValidation="false" OnClick="btnHistorialPaquetes_Click" />
                            <asp:Button ID="btnHistorialCorreos" runat="server" Text="HISTORIAL DE CORREOS" CssClass="fe-btn fe-contact-btn radPreventDecorate" CausesValidation="false" OnClick="btnHistorialCorreos_Click" />
                        </div>
                    </div>
                </div>
                <section id="seccionFacturas" runat="server" visible="false" class="fe-invoice-section" aria-labelledby="feFacturasProcesoTitulo">
                    <div class="fe-invoice-toolbar">
                        <div>
                            <h3 id="feFacturasProcesoTitulo">Información registrada</h3>
                            <p>Consulta los registros de esta orden.</p>
                        </div>
                    </div>
                    <asp:HiddenField ID="hfFechaVentaOriginal" runat="server" />
                    <asp:HiddenField ID="hfFacturaModalAbierto" runat="server" Value="0" />
                    <asp:Panel ID="pnlNuevaFactura" runat="server" CssClass="fe-invoice-modal" role="dialog" aria-modal="true" aria-labelledby="feFacturaModalTitulo" aria-hidden="true">
                        <div class="fe-invoice-dialog">
                            <div class="fe-invoice-modal-header">
                                <div>
                                    <span class="fe-invoice-eyebrow">FACTURACIÓN ELECTRÓNICA</span>
                                    <h2 id="feFacturaModalTitulo">Información del cliente</h2>
                                    <p>Completa los datos de la factura y revisa sus importes.</p>
                                    <asp:Label ID="lblSaldoDocumentalModal" runat="server" CssClass="fe-invoice-saldo-badge" Text="Saldo disponible: Consultando..."></asp:Label>
                                </div>
                                <button type="button" class="fe-invoice-close radPreventDecorate" onclick="feCerrarFactura();" aria-label="Cerrar formulario">&#215;</button>
                            </div>
                            <div class="fe-invoice-modal-body">
                                <asp:HiddenField ID="hfFacturaId" runat="server" />
                                <asp:HiddenField ID="hfSaldoDocumentalValido" runat="server" Value="0" />
                                <asp:HiddenField ID="hfSaldoDocumentalMensaje" runat="server" Value="" />
                                <asp:Label ID="lblFacturaMensaje" runat="server" CssClass="fe-invoice-error" role="alert" tabindex="-1" Visible="False" />
                                <div id="feFacturaForm" class="fe-invoice-form-grid">
                            <div class="fe-field">
                                <label for="<%= txtFacturaAsesor.ClientID %>">Asesor</label>
                                <asp:TextBox ID="txtFacturaAsesor" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="300" ReadOnly="True"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaSistema.ClientID %>">Sistema de facturación</label>
                                <asp:TextBox ID="txtFacturaSistema" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="100" ReadOnly="True"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaClienteNumeros.ClientID %>">Cliente Números</label>
                                <asp:TextBox ID="txtFacturaClienteNumeros" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="300" ReadOnly="True"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaFecha.ClientID %>">Fecha de emisión <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaFecha" runat="server" CssClass="fe-input radPreventDecorate" TextMode="Date"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaRuc.ClientID %>">RUC del cliente a facturar <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaRuc" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="15"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaClienteFactura.ClientID %>">Cliente factura <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaClienteFactura" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="300"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaDireccion.ClientID %>">Dirección <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaDireccion" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="500"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaTelefono.ClientID %>">Teléfono <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaTelefono" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="50"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaCorreo.ClientID %>">Correo <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaCorreo" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="254" inputmode="email"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaConcepto.ClientID %>">Concepto <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaConcepto" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="1000"></asp:TextBox>
                            </div>
                            <div class="fe-field fe-invoice-field-full">
                                <label for="<%= txtFacturaDetalle.ClientID %>">Detalle</label>
                                <asp:TextBox ID="txtFacturaDetalle" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="2000" TextMode="MultiLine" Rows="2"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaCantidad.ClientID %>">Cantidad <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaCantidad" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="15" inputmode="decimal" data-factura="cantidad"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaUnitario.ClientID %>">Valor unitario <span class="fe-req">*</span></label>
                                <asp:TextBox ID="txtFacturaUnitario" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="15" inputmode="decimal" data-factura="unitario"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaIva0.ClientID %>">Facturación IVA 0 %</label>
                                <asp:TextBox ID="txtFacturaIva0" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="12" inputmode="decimal" data-factura="base0"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaIva15.ClientID %>">Facturación IVA 15 %</label>
                                <asp:TextBox ID="txtFacturaIva15" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="12" inputmode="decimal" data-factura="base15"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaIva.ClientID %>">IVA 15 %</label>
                                <asp:TextBox ID="txtFacturaIva" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="12" inputmode="decimal" data-factura="iva"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaTotal.ClientID %>">Total</label>
                                <asp:TextBox ID="txtFacturaTotal" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="12" inputmode="decimal" data-factura="total"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= ddlFacturaFormaPago.ClientID %>">Forma de pago (SRI)</label>
                                <asp:DropDownList ID="ddlFacturaFormaPago" runat="server" CssClass="fe-input radPreventDecorate"></asp:DropDownList>
                            </div>
                                </div>
                                <div class="fe-invoice-completion">
                                    <span>Usa coma o punto decimal, sin separadores de miles.</span>
                                </div>
                            </div>
                            <div class="fe-invoice-modal-footer">
                                <button type="button" class="fe-btn fe-btn--secondary radPreventDecorate" onclick="feRecalcularFactura();">Recalcular importes</button>
                                <div class="fe-invoice-footer-actions">
                                    <button type="button" class="fe-btn fe-btn--secondary radPreventDecorate" onclick="feCerrarFactura();">Cancelar</button>
                                    <asp:Button ID="btnAgregarFactura" runat="server" Text="Guardar factura" CssClass="fe-btn radPreventDecorate" CausesValidation="False" OnClick="btnAgregarFactura_Click" />
                                    <asp:Button ID="btnEmitirEfact" runat="server" Text="Emitir a Efact" CssClass="fe-btn fe-btn--primary radPreventDecorate" CausesValidation="False" OnClick="btnEmitirEfact_Click" OnClientClick="return feConfirmarYBloquearEmision(this);" />
                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                    <div class="fe-invoice-scroll">
                        <asp:GridView ID="gvFacturasProceso" runat="server" AutoGenerateColumns="False"
                            CssClass="fe-invoice-grid" GridLines="None" Visible="False" DataKeyNames="IdFactura"
                            OnRowCommand="gvFacturasProceso_RowCommand" OnRowDataBound="gvFacturasProceso_RowDataBound">
                            <Columns>
                                <asp:TemplateField HeaderText="N° Comprobante" ItemStyle-CssClass="fe-invoice-mono">
                                    <ItemTemplate>
                                        <%# FormatearNumeroComprobante(Eval("NumFactura")) %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Estado" ItemStyle-CssClass="fe-invoice-text">
                                    <ItemTemplate>
                                        <div class="fe-invoice-status-cell">
                                            <span class='<%# ObtenerClaseEstadoFactura(Container.DataItem) %>'>
                                            <%# ObtenerTextoEstadoFactura(Container.DataItem) %>
                                        </span>
                                            <%# ObtenerAlertaEstadoFactura(Container.DataItem) %>
                                            <%# ObtenerDetalleEstadoFactura(Container.DataItem) %>
                                            <asp:LinkButton ID="btnConsultarEstadoFactura" runat="server"
                                                CommandName="ConsultarEstado"
                                                CommandArgument='<%# Eval("IdFactura") %>'
                                                Visible='<%# AspxMvc.Clases.EfactApiFabrica.IntegracionHabilitada && TieneCodFactura(Container.DataItem) %>'
                                                CssClass="fe-btn-consultar-estado"
                                                ToolTip="Consultar estado actualizado en Efact">
                                                &#8635; Consultar estado
                                            </asp:LinkButton>
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="ClienteFactura" HeaderText="Cliente" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Ruc" HeaderText="RUC" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Concepto" HeaderText="Concepto" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Detalle" HeaderText="Detalle" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="FacturacionIva0" HeaderText="Tarifa 0%" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="FacturacionIva15" HeaderText="Tarifa 15%" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="Iva15" HeaderText="IVA 15%" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="FormaPagoDescripcion" HeaderText="Forma de pago" ItemStyle-CssClass="fe-invoice-text" />
                            </Columns>
                        </asp:GridView>
                    </div>
                    <asp:Panel ID="pnlFacturasVacio" runat="server" CssClass="fe-invoice-empty">
                        Aún no hay facturas registradas. La información se agrega al crear la venta.
                    </asp:Panel>
                </section>
                <div class="fe-management-actions">
                    <asp:Button ID="btnVerRespuestaGestion" runat="server" Text="VER RESPUESTA" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" Visible="False" OnClick="btnVerRespuestaGestion_Click" />
                    <button ID="btnObservaciones" runat="server" type="button" class="fe-btn fe-btn--secondary fe-observation-open radPreventDecorate">Observaciones</button>
                    <asp:Button ID="btnAbrirDevolucion" runat="server" Text="DEVOLVER" CssClass="fe-btn fe-btn--danger radPreventDecorate" CausesValidation="False" OnClientClick="return false;" />
                    <asp:Button ID="btnEditarServicio" runat="server" Text="EDITAR" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" OnClientClick="if (typeof feEditarFactura === 'function') return feEditarFactura();" OnClick="btnEditarServicio_Click" />
                    <asp:Button ID="btnFinalizarGestion" runat="server" Text="FINALIZADO" CssClass="fe-btn fe-btn--success radPreventDecorate" CausesValidation="False" OnClick="btnFinalizarGestion_Click" OnClientClick="return confirm('¿Confirma que el trabajo fue completado?');" />
                </div>
            </div>
        </asp:Panel>

        <asp:HiddenField ID="hfDevolucionAbierta" runat="server" Value="0" />
        <asp:Panel ID="pnlDevolucion" runat="server" CssClass="fe-return-overlay" Visible="False" Style="display:none;">
            <div class="fe-return-dialog" role="dialog" aria-modal="true" aria-labelledby="feReturnTitle">
                <div class="fe-return-header">
                    <strong id="feReturnTitle">Devolver orden</strong>
                    <span>Seleccione el departamento que debe continuar la gestión.</span>
                </div>
                <div class="fe-return-body">
                    <div class="fe-field">
                        <label for="<%= ddlDestinoDevolucion.ClientID %>">Departamento de destino *</label>
                        <asp:DropDownList ID="ddlDestinoDevolucion" runat="server" CssClass="fe-select" onchange="feActualizarDestinoComercial();">
                            <asp:ListItem Value="COMERCIAL">Comercial</asp:ListItem>
                            <asp:ListItem Value="ANALISIS">Análisis</asp:ListItem>
                            <asp:ListItem Value="COBRANZA">Cobranza</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div id="feDestinoComercial" class="fe-field fe-return-commercial">
                        <label for="<%= ddlComercialDevolucion.ClientID %>">Destinatario en Comercial</label>
                        <asp:DropDownList ID="ddlComercialDevolucion" runat="server" CssClass="fe-select"></asp:DropDownList>
                        <span class="fe-help">Seleccione una persona o deje “Todos” para enviarla a Comercial en general.</span>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtMotivoDevolucion.ClientID %>">Motivo de devolución *</label>
                        <asp:TextBox ID="txtMotivoDevolucion" runat="server" TextMode="MultiLine" CssClass="fe-input fe-textarea" MaxLength="1000" placeholder="Explique por qué se envía la orden al departamento seleccionado."></asp:TextBox>
                        <a href="#" class="crm-history-link" onclick="return crmAbrirHistorial(document.getElementById('<%= hfVentaId.ClientID %>').value)">Historial devoluciones</a>
                    </div>
                </div>
                <div class="fe-return-actions">
                    <asp:Button ID="btnCancelarDevolucion" runat="server" Text="CANCELAR" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" OnClientClick="var p=document.getElementById('<%= pnlDevolucion.ClientID %>')||document.querySelector('[id$=\'pnlDevolucion\']');if(p)p.style.display='none';var h=document.getElementById('<%= hfDevolucionAbierta.ClientID %>')||document.querySelector('[id$=\'hfDevolucionAbierta\']');if(h)h.value='0';if(window.AppGlobalLoader)window.AppGlobalLoader.hide();return false;" />
                    <asp:Button ID="btnConfirmarDevolucion" runat="server" Text="ENVIAR DEVOLUCIÓN" CssClass="fe-btn fe-btn--danger radPreventDecorate" CausesValidation="False" OnClick="btnConfirmarDevolucion_Click" />
                </div>
            </div>
        </asp:Panel>

        <div id="feCorreoModal" class="fe-return-overlay" style="display:none;" role="dialog" aria-modal="true" aria-labelledby="feCorreoTitulo">
            <div class="fe-return-dialog fe-mail-dialog">
                <div class="fe-return-header">
                    <strong id="feCorreoTitulo">ENVIAR CORREO</strong>
                    <span>Configure destinatarios, evidencia y pie de página antes de enviar.</span>
                </div>
                <div class="fe-return-body">
                    <div id="feCorreoError" class="fe-message fe-message--error" role="alert" style="display:none;"></div>
                    <div class="fe-field">
                        <label for="<%= txtCorreoPara.ClientID %>">Para</label>
                        <asp:TextBox ID="txtCorreoPara" runat="server" CssClass="fe-input"></asp:TextBox>
                    </div>
                    <div class="fe-mail-addresses">
                        <p class="fe-mail-hint">Para agregar varios destinatarios, escriba un correo por línea en cada campo.</p>
                        <div class="fe-field">
                            <label for="<%= txtCorreoCC.ClientID %>">Copia (CC)</label>
                            <asp:TextBox ID="txtCorreoCC" runat="server" CssClass="fe-input fe-mail-list" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="Un correo por línea"></asp:TextBox>
                        </div>
                        <div class="fe-field">
                            <label for="<%= txtCorreoCCO.ClientID %>">Copia oculta (CCO)</label>
                            <asp:TextBox ID="txtCorreoCCO" runat="server" CssClass="fe-input fe-mail-list" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="Un correo por línea"></asp:TextBox>
                        </div>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtCorreoAsunto.ClientID %>">Asunto</label>
                        <asp:TextBox ID="txtCorreoAsunto" runat="server" CssClass="fe-input" MaxLength="500" ReadOnly="True"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtCorreoMensaje.ClientID %>">Mensaje</label>
                        <asp:TextBox ID="txtCorreoMensaje" runat="server" CssClass="fe-input fe-textarea" TextMode="MultiLine" MaxLength="2000"></asp:TextBox>
                    </div>
                    <div class="fe-mail-option">
                        <asp:CheckBox ID="chkCorreoAdjuntarEvidencia" runat="server" CssClass="fe-mail-check" Checked="True" Text="Adjuntar evidencia de finalización" />
                        <span class="fe-mail-attachment"><strong>Archivo:</strong> <asp:Label ID="lblCorreoAdjunto" runat="server" Text="Evidencia pendiente de seleccionar"></asp:Label></span>
                    </div>
                    <div class="fe-field">
                        <label for="<%= ddlCorreoPie.ClientID %>">Pie de página</label>
                        <asp:DropDownList ID="ddlCorreoPie" runat="server" CssClass="fe-select" onchange="feActualizarPieCorreo();">
                            <asp:ListItem Value="AUTO" Text="Automático (imagen de prueba)"></asp:ListItem>
                            <asp:ListItem Value="MANUAL" Text="Manual"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div id="feCorreoPieAutomatico" class="fe-mail-footer-auto">
                        <img src='<%= ResolveUrl("~/imagenes/pie-correo-pruebas.png") %>' alt="Vista previa del pie de página automático" />
                    </div>
                    <div id="feCorreoPieManual" class="fe-mail-footer-manual">
                        <div class="fe-field">
                            <label for="<%= txtCorreoPieManual.ClientID %>">Texto del pie (opcional)</label>
                            <asp:TextBox ID="txtCorreoPieManual" runat="server" CssClass="fe-input fe-textarea" TextMode="MultiLine" MaxLength="1000" placeholder="Escriba el texto que se agregará al correo."></asp:TextBox>
                        </div>
                        <div class="fe-field">
                            <label for="<%= fuCorreoPieImagen.ClientID %>">Imagen del pie (opcional)</label>
                            <asp:FileUpload ID="fuCorreoPieImagen" runat="server" CssClass="fe-input radPreventDecorate" accept=".png,.jpg,.jpeg,image/png,image/jpeg" />
                            <small class="fe-mail-hint">PNG o JPG, máximo 2 MB. Ingrese texto o seleccione una imagen.</small>
                        </div>
                    </div>
                </div>
                <div class="fe-return-actions">
                    <button type="button" class="fe-btn fe-btn--secondary radPreventDecorate" onclick="feCerrarCorreo();">CANCELAR</button>
                    <asp:Button ID="btnEnviarCorreo" runat="server" Text="ENVIAR" CssClass="fe-btn radPreventDecorate" CausesValidation="False" OnClientClick="if (!fePrepararEnvioCorreo(this)) return false;" OnClick="btnEnviarCorreo_Click" />
                </div>
            </div>
        </div>

        <script type="text/javascript">
            function feActualizarDestinoComercial() {
                var destino = document.getElementById('<%= ddlDestinoDevolucion.ClientID %>');
                var comercial = document.getElementById('feDestinoComercial');
                if (destino && comercial)
                    comercial.className = destino.value === 'COMERCIAL'
                        ? 'fe-field fe-return-commercial'
                        : 'fe-field fe-return-commercial is-hidden';
            }

            function feAbrirWhatsApp() {
                var telefono = document.getElementById('<%= hfTelefonoCliente.ClientID %>').value;
                if (!telefono) {
                    alert('El cliente no tiene un número de teléfono registrado.');
                    return false;
                }
                var cliente = document.getElementById('<%= hfNombreCliente.ClientID %>').value;
                var referencia = document.getElementById('<%= txtReferenciaEfact.ClientID %>').value;
                var mensaje = 'Hola ' + cliente + ', compartimos la confirmación del proceso ' + referencia + '.';
                window.open('https://wa.me/' + telefono + '?text=' + encodeURIComponent(mensaje), '_blank', 'noopener');
                return false;
            }

            var feCorreoEnviando = false;

            function fePrepararEnvioCorreo(boton) {
                if (feCorreoEnviando) return false;
                feCorreoEnviando = true;
                boton.value = 'ENVIANDO...';
                return true;
            }

            function feMostrarErrorCorreo(mensaje) {
                var modal = document.getElementById('feCorreoModal');
                var error = document.getElementById('feCorreoError');
                error.textContent = mensaje;
                error.style.display = 'block';
                feCorreoEnviando = false;
                document.getElementById('<%= btnEnviarCorreo.ClientID %>').value = 'ENVIAR';
                feActualizarPieCorreo();
                modal.style.display = 'flex';
                modal.querySelector('.fe-return-body').scrollTop = 0;
                if (window.AppGlobalLoader) window.AppGlobalLoader.hide();
            }

            function feToggleFacturaCard(btn) {
                var card = btn && btn.closest ? btn.closest('.fe-fact-card') : null;
                if (!card) return;
                var open = card.classList.toggle('is-open');
                btn.setAttribute('aria-expanded', open ? 'true' : 'false');
            }

            function feActualizarNombreEvidencia(input) {
                var lbl = document.getElementById('feEvidenciaSeleccionada');
                var err = document.getElementById('feEvidenciaErrorCliente');
                if (err) { err.style.display = 'none'; err.textContent = ''; }
                if (!input || !input.files || !input.files.length) {
                    if (lbl) lbl.textContent = 'Ningún archivo seleccionado';
                    return;
                }
                var file = input.files[0];
                if (lbl) lbl.textContent = 'Archivo seleccionado: ' + file.name;
                var extOk = /\.(pdf|jpg|jpeg|png)$/i.test(file.name || '');
                if (!extOk && err) {
                    err.textContent = 'Formato no permitido. Seleccione un archivo PDF, JPG o PNG.';
                    err.style.display = 'block';
                    return;
                }
                if (file.size <= 0 || file.size > 8 * 1024 * 1024) {
                    if (err) {
                        err.textContent = 'El archivo está vacío o supera el límite de 8 MB.';
                        err.style.display = 'block';
                    }
                }
            }

            function feAbrirCorreo() {
                var correo = document.getElementById('<%= hfCorreoCliente.ClientID %>').value;
                if (!correo) {
                    alert('El cliente no tiene un correo electrónico registrado.');
                    return false;
                }
                document.getElementById('<%= txtCorreoPara.ClientID %>').value = correo;
                var archivo = document.getElementById('<%= fuEvidencia.ClientID %>');
                var adjunto = document.getElementById('<%= lblCorreoAdjunto.ClientID %>');
                var adjuntar = document.getElementById('<%= chkCorreoAdjuntarEvidencia.ClientID %>');
                if (archivo && archivo.files && archivo.files.length) {
                    adjunto.textContent = archivo.files[0].name;
                    if (adjuntar)
                        adjuntar.checked = true;
                }
                feActualizarPieCorreo();
                document.getElementById('feCorreoError').style.display = 'none';
                document.getElementById('feCorreoModal').style.display = 'flex';
                return false;
            }

            function feActualizarPieCorreo() {
                var tipo = document.getElementById('<%= ddlCorreoPie.ClientID %>');
                var manual = document.getElementById('feCorreoPieManual');
                var automatico = document.getElementById('feCorreoPieAutomatico');
                if (tipo && manual && automatico) {
                    manual.className = tipo.value === 'MANUAL'
                        ? 'fe-mail-footer-manual is-visible'
                        : 'fe-mail-footer-manual';
                    automatico.className = tipo.value === 'AUTO'
                        ? 'fe-mail-footer-auto'
                        : 'fe-mail-footer-auto is-hidden';
                }
            }

            function feCerrarCorreo() {
                document.getElementById('feCorreoModal').style.display = 'none';
                document.getElementById('feCorreoError').style.display = 'none';
                feCorreoEnviando = false;
                if (window.AppGlobalLoader) window.AppGlobalLoader.hide();
            }

            function feAbrirCompraModal(dataUrl, detalle) {
                var modal = document.getElementById('feCompraModal');
                var img = document.getElementById('imgCompraModal');
                var lnk = document.getElementById('lnkDescargarCompraModal');
                var txt = document.getElementById('lblCompraModalDetalle');
                if (img && dataUrl) img.src = dataUrl;
                if (lnk && dataUrl) lnk.href = dataUrl;
                if (txt && detalle) txt.textContent = detalle;
                if (modal) {
                    modal.classList.add('is-open');
                    modal.style.display = 'flex';
                }
                if (window.AppGlobalLoader) window.AppGlobalLoader.hide();
            }

            function feCerrarCompraModal() {
                var modal = document.getElementById('feCompraModal');
                if (modal) {
                    modal.classList.remove('is-open');
                    modal.style.display = 'none';
                }
                if (window.AppGlobalLoader) window.AppGlobalLoader.hide();
            }
        </script>

        <section class="fe-panel" aria-labelledby="feBandejaTitulo">
            <div class="fe-panel-heading">
                <div id="feBandejaTitulo" class="fe-panel-title">Bandeja de facturación electrónica</div>
                <asp:Label ID="lblResultados" runat="server" Text="0 ventas" CssClass="fe-count"></asp:Label>
            </div>
            <div class="fe-table-wrap">
                <asp:GridView ID="gvVentas" runat="server" AutoGenerateColumns="False" CssClass="fe-grid"
                    GridLines="None" AllowPaging="True" PageSize="25" DataKeyNames="sec"
                    OnPageIndexChanging="gvVentas_PageIndexChanging" OnRowCommand="gvVentas_RowCommand" OnRowDataBound="gvVentas_RowDataBound">
                    <Columns>
                        <asp:BoundField DataField="Proceso" HeaderText="N.º proceso" ItemStyle-CssClass="fe-process" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" ItemStyle-CssClass="fe-client" />
                        <asp:BoundField DataField="Identificacion" HeaderText="Identificación" />
                        <asp:TemplateField HeaderText="Servicio">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnServicio" runat="server" CssClass="fe-row-action"
                                    CommandName='<%# ObtenerComandoAccion(Eval("EstadoProceso"), Eval("AsignacionUsuario"), Eval("TieneGestion")) %>'
                                    CommandArgument='<%# Eval("sec") %>' Text='<%# Server.HtmlEncode(Convert.ToString(Eval("Servicio"))) %>'
                                    Visible='<%# PuedeMostrarAccion(Eval("EstadoProceso"), Eval("AsignacionUsuario"), Eval("TieneGestion")) %>' CausesValidation="False" />
                                <asp:Label runat="server" CssClass="fe-row-unavailable" Text='<%# Server.HtmlEncode(Convert.ToString(Eval("Servicio"))) %>'
                                    Visible='<%# !PuedeMostrarAccion(Eval("EstadoProceso"), Eval("AsignacionUsuario"), Eval("TieneGestion")) %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="FechaIngreso" HeaderText="Ingreso" DataFormatString="{0:dd/MM/yyyy}" />
                        <asp:BoundField DataField="FechaEntrega" HeaderText="Entrega" DataFormatString="{0:dd/MM/yyyy}" />

                        <asp:TemplateField HeaderText="Estado">
                            <ItemTemplate>
                                <asp:DropDownList ID="ddlEstadoGestion" runat="server" CssClass="fe-select radPreventDecorate" AutoPostBack="true"
                                    data-venta='<%# Eval("sec") %>' data-estado='<%# Eval("EstadoProceso") %>'
                                    SelectedValue='<%# ValorEstadoGestion(Eval("EstadoProceso"), Eval("AsignacionUsuario")) %>'
                                    Enabled='<%# PuedeCambiarEstado(Eval("EstadoProceso"), Eval("AsignacionUsuario"), Eval("TieneGestion")) %>'
                                    OnSelectedIndexChanged="EstadoGestion_Changed" aria-label="Estado del servicio">
                                    <asp:ListItem Value="10">En gestión</asp:ListItem><asp:ListItem Value="10-GESTION">Pendiente</asp:ListItem>
                                    <asp:ListItem Value="1">Finalizado</asp:ListItem><asp:ListItem Value="7">Comercial</asp:ListItem>
                                    <asp:ListItem Value="6">Análisis</asp:ListItem><asp:ListItem Value="11">Cobranza</asp:ListItem>
                                </asp:DropDownList>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Asignación"><ItemTemplate>
                            <asp:DropDownList ID="ddlAsignacionGestion" runat="server" CssClass="fe-select fe-assignment radPreventDecorate"
                                AutoPostBack="true" CausesValidation="False" OnSelectedIndexChanged="AsignacionGestion_Changed" aria-label="Asignación" />
                        </ItemTemplate></asp:TemplateField>
                    </Columns>
                    <PagerStyle CssClass="pagination" />
                </asp:GridView>
            </div>
            <asp:Panel ID="pnlVacio" runat="server" CssClass="fe-empty" Visible="False">
                <div class="fe-empty-icon">FE</div>
                <strong>No hay ventas que coincidan con los filtros.</strong>
                <span>Las nuevas ventas de facturación electrónica aparecerán automáticamente.</span>
            </asp:Panel>
        </section>
        <div id="feObservacionModal" class="fe-observation-modal" hidden>
            <div class="fe-observation-dialog" role="dialog" aria-modal="true" aria-labelledby="feObservacionTitulo">
                <div class="fe-observation-heading">
                    <h2 id="feObservacionTitulo">Observaciones</h2>
                    <button type="button" class="fe-observation-close fe-btn fe-btn--secondary radPreventDecorate app-dialog-close" aria-label="Cerrar" title="Cerrar">&times;</button>
                </div>
                <asp:UpdatePanel ID="upObservacionesVenta" runat="server" UpdateMode="Conditional">
                    <ContentTemplate>
                <div class="fe-observation-editor">
                    <asp:Label runat="server" AssociatedControlID="txtObservacionVenta" Text="Nueva observación" />
                    <asp:TextBox ID="txtObservacionVenta" runat="server" TextMode="MultiLine" Rows="5" MaxLength="500" CssClass="fe-input radPreventDecorate" />
                    <p class="fe-observation-help">Hasta 500 caracteres.</p>
                    <asp:HiddenField ID="hfObservacionVentaId" runat="server" />
                    <asp:Button ID="btnGuardarObservacionVenta" runat="server" Text="Guardar observación" CssClass="fe-btn radPreventDecorate" UseSubmitBehavior="False"
                        CausesValidation="False" OnClick="GuardarObservacionVenta_Click" />
                </div>
                <div class="fe-observation-history" aria-live="polite">
                    <asp:Label ID="lblObservacionVentaMensaje" runat="server" CssClass="fe-observation-status" role="status" />
                    <h3>Registro de observaciones</h3>
                    <asp:Label ID="lblObservacionesVacias" runat="server" Text="Aún no hay observaciones registradas." />
                    <asp:Repeater ID="rptObservacionesVenta" runat="server">
                        <ItemTemplate>
                            <article class="fe-observation-entry">
                                <div><time><%# Eval("Fecha", "{0:dd/MM/yyyy HH:mm}") %></time> · <%# Server.HtmlEncode(Convert.ToString(Eval("UsuarioNombre"))) %></div>
                                <p><%# Server.HtmlEncode(Convert.ToString(Eval("Motivo"))) %></p>
                            </article>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>
        </div>

        <!-- Modal Popup: Confirmación de compra realizada -->
        <div id="feCompraModal" class="fe-invoice-modal" role="dialog" aria-modal="true" aria-labelledby="feCompraModalTitulo" style="display:none;">
            <div class="fe-invoice-dialog" style="max-width: 600px;">
                <div class="fe-invoice-modal-header" style="background:#f0fdf4; border-bottom:1px solid #bbf7d0;">
                    <div>
                        <span class="fe-badge fe-badge--success" style="margin-bottom:4px; display:inline-block;">COMPRA REALIZADA</span>
                        <h2 id="feCompraModalTitulo" style="color:#166534; margin:4px 0;">¡Compra de recarga exitosa!</h2>
                        <p style="color:#15803d; margin:0;">Comprobante de compra generado en la transacción.</p>
                    </div>
                    <button type="button" class="fe-invoice-close radPreventDecorate app-dialog-close" onclick="feCerrarCompraModal();" aria-label="Cerrar">&times;</button>
                </div>
                <div class="fe-invoice-modal-body" style="text-align:center; padding: 20px;">
                    <div style="display:inline-block; max-width:100%; margin-bottom:10px;">
                        <img id="imgCompraModal" class="fe-evidence-img" src="" alt="Comprobante de compra realizada" style="max-height:260px; max-width:100%;" />
                    </div>
                    <p id="lblCompraModalDetalle" style="color:#475569; font-size:.88rem; margin:8px 0 0 0;">
                        La compra de recarga de documentos fue procesada correctamente en Efact.
                    </p>
                </div>
                <div class="fe-invoice-modal-footer">
                    <button type="button" class="fe-btn fe-btn--secondary radPreventDecorate app-dialog-close" onclick="feCerrarCompraModal();">Cerrar</button>
                    <a id="lnkDescargarCompraModal" href="#" download="comprobante_compra_efact.svg" class="fe-btn radPreventDecorate" style="text-decoration:none; display:inline-flex; align-items:center;">DESCARGAR COMPROBANTE</a>
                </div>
            </div>
        </div>
        <crm:HistorialCliente ID="historialCliente" runat="server" />
    </main>
    <script src="<%= ResolveUrl("~/Scripts/venta-electronica-datos.js?v=20261019-forma-pago") %>"></script>
    <script src="<%= ResolveUrl("~/Scripts/servicio-cliente-gestion.js?v=20261020-observaciones") %>"></script>

    <script src="<%= ResolveUrl("~/Scripts/facturacion-manual.js?v=20261019-forma-pago") %>"></script>

</asp:Content>
