<%@ Page Title="Firma electrónica" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" Async="true" CodeBehind="firmaelectronica.aspx.cs" Inherits="AspxMvc.GestionTributaria.FirmaElectronica" %>

<%@ Register Src="~/GestionTributaria/DatosAccesoEfact.ascx" TagPrefix="crm" TagName="DatosAccesoEfact" %>
<%@ Register Src="~/GestionTributaria/HistorialCliente.ascx" TagPrefix="crm" TagName="HistorialCliente" %>
<%@ Register Src="~/Controls/EfactIntegracionPanel.ascx" TagPrefix="efact" TagName="Integracion" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/servicio-cliente-gestion.css?v=20261020-botones") %>" />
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

        #fePage .fe-grid th:nth-child(1), #fePage .fe-grid td:nth-child(1) { width: 6%; }
        #fePage .fe-grid th:nth-child(2), #fePage .fe-grid td:nth-child(2) { width: 15%; }
        #fePage .fe-grid th:nth-child(3), #fePage .fe-grid td:nth-child(3) { width: 9%; }
        #fePage .fe-grid th:nth-child(4), #fePage .fe-grid td:nth-child(4) { width: 11%; }
        #fePage .fe-grid th:nth-child(5), #fePage .fe-grid td:nth-child(5) { width: 11%; }
        #fePage .fe-grid th:nth-child(6), #fePage .fe-grid td:nth-child(6) { width: 6%; }
        #fePage .fe-grid th:nth-child(7), #fePage .fe-grid td:nth-child(7) { width: 6%; }
        #fePage .fe-grid th:nth-child(8), #fePage .fe-grid td:nth-child(8) { width: 10%; }
        #fePage .fe-grid th:nth-child(9), #fePage .fe-grid td:nth-child(9) { width: 11%; }
        #fePage .fe-grid th:nth-child(10), #fePage .fe-grid td:nth-child(10) { width: 7%; }
        #fePage .fe-grid th:nth-child(11), #fePage .fe-grid td:nth-child(11) { width: 8%; }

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
        #fePage .fe-requirements { margin: 14px 0 20px; border: 1px solid #d8e6f2; border-radius: 12px; overflow: hidden; }
        #fePage .fe-requirements-head { padding: 18px 20px; background: #f7fbff; border-bottom: 1px solid #d8e6f2; }
        #fePage .fe-requirements-head h3 { margin: 0 0 7px; color: #12395b; font-size: 17px; }
        #fePage .fe-requirements-head span { color: #526b82; font-size: 12px; line-height: 1.6; }
        #fePage .fe-requirements-scroll { overflow-x: auto; }
        #fePage .fe-requirements-table { width: 100%; border-collapse: collapse; table-layout: fixed; min-width: 420px; }
        #fePage .fe-requirements-table th { padding: 12px 16px !important; background: #edf4fb !important; border-bottom: 1px solid #d8e6f2 !important; color: #234560 !important; font-size: 11px !important; text-align: left; }
        #fePage .fe-requirements-table td { padding: 14px 16px !important; border-bottom: 1px solid #e7edf4 !important; color: #263d53 !important; font-size: 13px !important; line-height: 1.6; vertical-align: middle; overflow-wrap: anywhere; }
        #fePage .fe-requirements-table th:nth-child(-n+2), #fePage .fe-requirements-table td:nth-child(-n+2) { width: 90px; text-align: center; }
        #fePage .fe-requirements-table tbody tr:nth-child(even) td { background: #f9fbfd !important; }
        #fePage .fe-requirements-table tbody tr:hover td { background: #edf6ff !important; }
        #fePage .fe-requirement-choice { display: inline-flex; align-items: center; gap: 7px; white-space: nowrap; }
        #fePage .fe-requirement-choice input[type=radio] { width: 19px !important; height: 19px !important; margin: 0 !important; accent-color: #087ca7; cursor: pointer; }
        #fePage .fe-requirement-choice label { margin: 0 !important; font-size: 12px !important; text-transform: none !important; cursor: pointer; }
        #fePage .fe-requirement-choice input:checked + label { color: #087ca7 !important; font-weight: 700; }
        #fePage .fe-requirement-choice input:disabled { cursor: default; }
        #fePage .fe-requirements-footer { padding: 14px 20px; background: #f7fbff; display: flex; justify-content: flex-end; }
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
        #fePage .fe-btn--danger { border-color: #dc2626; background: #fff; color: #b91c1c; }
        #fePage .fe-btn--success { border-color: #b7d3f2; background: #e8f2ff;  color: #1e527a;}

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

        #fePage .fe-mail-addresses { display: grid; gap: 12px; }
        #fePage .fe-mail-list { min-height: 58px; resize: vertical; }
        #fePage .fe-mail-hint { margin: 0; color: #64748b; font-size: .73rem; }
        #fePage .fe-mail-option {
            padding: 11px 12px;
            border: 1px solid #dbeafe;
            border-radius: 8px;
            background: #f8fbff;
        }
        #fePage .fe-mail-option .fe-mail-check { display: inline-flex; align-items: center; gap: 8px; }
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
        #fePage .fe-mail-attachment { display: block; margin-top: 6px; color: #475569; font-size: .76rem; }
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
        #fePage .fe-mail-dialog { display: flex; max-height: calc(100vh - 40px); flex-direction: column; }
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
                <datalist id="firmaSugerenciasBusqueda">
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
                    <asp:ListItem Value="ALERTAS">Alertas de vencimiento</asp:ListItem>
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
                <asp:Button ID="btnLimpiar" runat="server" Text="LIMPIAR" CssClass="fe-btn fe-btn--secondary" OnClick="btnLimpiar_Click" />
                <asp:Button ID="btnConsultar" runat="server" Text="CONSULTAR" CssClass="fe-btn" OnClick="btnConsultar_Click"  data-consultar-auto="1" CausesValidation="false"/>
            </div>
        </section>

        <asp:Panel ID="pnlMensaje" runat="server" Visible="False">
            <asp:Label ID="lblMensaje" runat="server"></asp:Label>
        </asp:Panel>

        <header class="fe-header"><% if (AspxMvc.Clases.EfactApiFabrica.IntegracionHabilitada) { %><a href="https://efact.numericasoftware.com/" target="_blank" rel="noopener noreferrer" class="fe-btn radPreventDecorate">Acceder a E-rubrica</a><% } %>
            <div>
                <div class="fe-kicker">Servicio al Cliente</div>
                <h1 class="fe-service-title">Firma electrónica<asp:Label ID="lblClienteTitulo" runat="server" CssClass="fe-title-client" Visible="false" /></h1>
                <p class="fe-subtitle">Bandeja exclusiva para ventas de firma electrónica.</p>
            </div>
            <div class="fe-system"><span class="fe-system-dot"></span>FIRMA ELECTRONICA</div>
        </header>

        <asp:Panel ID="pnlHerramientasOrden" runat="server" CssClass="fe-service-tools" Visible="false">
            <crm:DatosAccesoEfact ID="datosAccesoEfact" runat="server" />
        </asp:Panel>

        <asp:Panel ID="pnlGestion" runat="server" CssClass="fe-panel fe-management" Visible="False">
            <asp:Label ID="lblClienteGestion" runat="server" Visible="false" />
            <div class="fe-panel-heading">
                <div class="fe-heading-group">
                    <asp:Label ID="lblGestionTitulo" runat="server" Text="Gestionar firma electrónica" CssClass="fe-panel-title"></asp:Label>

                </div>
            </div>
            <div class="fe-management-body">
                <efact:Integracion ID="integracionEfact" runat="server" Visible="false" />
                <asp:HiddenField ID="hfVentaId" runat="server" />
                <asp:HiddenField ID="hfTelefonoCliente" runat="server" />
                <asp:HiddenField ID="hfCorreoCliente" runat="server" />
                <asp:HiddenField ID="hfNombreCliente" runat="server" />
                <section class="fe-requirements" aria-label="Requisitos de firma electrónica">
                    <div class="fe-requirements-head"><h3>Requisitos de firma electrónica</h3><asp:Label ID="lblRequisitosFirma" runat="server" /></div>
                    <div class="fe-requirements-scroll">
                    <table class="fe-requirements-table"><thead><tr><th scope="col">Sí</th><th scope="col">N/A</th><th scope="col">Descripción</th></tr></thead><tbody>
                    <asp:Repeater ID="rptRequisitosFirma" runat="server" OnItemDataBound="RequisitoFirma_ItemDataBound">
                        <ItemTemplate><tr>
                            <td><asp:RadioButton ID="rdgSI" runat="server" GroupName="requisito" Text="Sí" CssClass="fe-requirement-choice" Checked='<%# Convert.ToBoolean(Eval("Cumplido")) %>' /></td>
                            <td><asp:RadioButton ID="rdgNA" runat="server" GroupName="requisito" Text="N/A" CssClass="fe-requirement-choice" Checked='<%# !Convert.ToBoolean(Eval("Cumplido")) %>' /></td>
                            <td><asp:HiddenField ID="hfRequisitoId" runat="server" Value='<%# Eval("Id") %>' /><%# Server.HtmlEncode(Convert.ToString(Eval("Descripcion"))) %></td>
                        </tr></ItemTemplate>
                    </asp:Repeater>
                    </tbody></table></div>
                    <div class="fe-requirements-footer"><asp:Button ID="btnGuardarRequisitosFirma" runat="server" Text="GUARDAR REQUISITOS" CssClass="fe-btn" CausesValidation="false" OnClick="btnGuardarRequisitosFirma_Click" /></div>
                </section>
                <div class="fe-management-grid">
                    <div class="fe-field">
                        <label for="<%= txtReferenciaEfact.ClientID %>">NRO PROCESO</label>
                        <asp:TextBox ID="txtReferenciaEfact" runat="server" CssClass="fe-input" MaxLength="100" ReadOnly="True"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtFechaVencimiento.ClientID %>">Fecha de vencimiento *</label>
                        <asp:TextBox ID="txtFechaVencimiento" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtFechaFinalizacion.ClientID %>">Fecha de finalización *</label>
                        <asp:TextBox ID="txtFechaFinalizacion" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
                    </div>
                    <div class="fe-field fe-field--wide">
                        <label for="<%= fuEvidencia.ClientID %>">Evidencia de finalización *</label>
                        <asp:FileUpload ID="fuEvidencia" runat="server" CssClass="fe-input" accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png" />
                        <span class="fe-help">Adjunta una captura que evidencie la realización de la orden.</span>
                        <span class="fe-help">PDF, JPG o PNG. Máximo 8 MB.</span>
                        <asp:Label ID="lblEvidenciaActual" runat="server" CssClass="fe-help"></asp:Label>
                        <asp:LinkButton ID="btnDescargarEvidencia" runat="server" Text="DESCARGAR EVIDENCIA" CssClass="fe-row-action" Visible="False" OnClick="btnDescargarEvidencia_Click" CausesValidation="False"></asp:LinkButton>
                        <div class="fe-contact-actions">
                            <button type="button" class="fe-btn fe-contact-btn" onclick="return feAbrirWhatsApp();">WHATSAPP</button>
                            <button type="button" class="fe-btn fe-contact-btn" onclick="return feAbrirCorreo();">CORREO</button>
                            <asp:Button ID="btnHistorialCorreos" runat="server" Text="HISTORIAL DE CORREOS" CssClass="fe-btn fe-contact-btn radPreventDecorate" CausesValidation="false" OnClick="btnHistorialCorreos_Click" />
                        </div>
                    </div>
                </div>
                <div class="fe-management-actions">
                    <asp:Button ID="btnVerRespuestaGestion" runat="server" Text="VER RESPUESTA" CssClass="fe-btn fe-btn--secondary" CausesValidation="False" Visible="False" OnClick="btnVerRespuestaGestion_Click" />
                    <button ID="btnObservaciones" runat="server" type="button" class="fe-btn fe-btn--secondary fe-observation-open radPreventDecorate">Observaciones</button>
                    <asp:Button ID="btnAbrirDevolucion" runat="server" Text="DEVOLVER" CssClass="fe-btn fe-btn--danger radPreventDecorate" CausesValidation="False" OnClientClick="return false;" />
                    <asp:Button ID="btnEditarServicio" runat="server" Text="EDITAR" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" OnClick="btnEditarServicio_Click" />
                    <asp:Button ID="btnFinalizarGestion" runat="server" Text="FINALIZADO" CssClass="fe-btn fe-btn--success" CausesValidation="False" OnClientClick="return feAbrirVencimiento();" />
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
                    <asp:Button ID="btnCancelarDevolucion" runat="server" Text="CANCELAR" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" OnClientClick="return false;" />
                    <asp:Button ID="btnConfirmarDevolucion" runat="server" Text="ENVIAR DEVOLUCIÓN" CssClass="fe-btn fe-btn--danger" CausesValidation="False" OnClick="btnConfirmarDevolucion_Click" />
                </div>
            </div>
        </asp:Panel>

        <div id="feVencimientoModal" class="fe-return-overlay" style="display:none;" role="dialog" aria-modal="true" aria-labelledby="feVencimientoTitulo">
            <div class="fe-return-dialog">
                <div class="fe-return-header">
                    <strong id="feVencimientoTitulo">FECHA DE VENCIMIENTO DE LA FIRMA ELECTRÓNICA</strong>
                    <span>Ingresa la fecha exacta en la que caduca la firma electrónica del cliente.</span>
                </div>
                <div class="fe-return-body">
                    <div class="fe-field">
                        <label for="<%= txtFechaVencimientoConfirmacion.ClientID %>">FECHA DE VENCIMIENTO</label>
                        <asp:TextBox ID="txtFechaVencimientoConfirmacion" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
                    </div>
                </div>
                <div class="fe-return-actions">
                    <button type="button" class="fe-btn fe-btn--secondary" onclick="feCerrarVencimiento();">CANCELAR</button>
                    <asp:Button ID="btnConfirmarFinalizacion" runat="server" Text="CONFIRMAR Y FINALIZAR" CssClass="fe-btn fe-btn--success" CausesValidation="False" OnClick="btnFinalizarGestion_Click" />
                </div>
            </div>
        </div>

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

            function feAbrirVencimiento() {
                var fecha = document.getElementById('<%= txtFechaVencimiento.ClientID %>').value;
                var confirmacion = document.getElementById('<%= txtFechaVencimientoConfirmacion.ClientID %>');
                confirmacion.value = fecha;
                document.getElementById('feVencimientoModal').style.display = 'flex';
                confirmacion.focus();
                return false;
            }

            function feCerrarVencimiento() {
                document.getElementById('feVencimientoModal').style.display = 'none';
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
            }
        </script>

        <section class="fe-panel" aria-labelledby="feBandejaTitulo">
            <div class="fe-panel-heading">
                <div id="feBandejaTitulo" class="fe-panel-title">Bandeja de firma electrónica</div>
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
                        <asp:BoundField DataField="Detalle" HeaderText="Detalle / Plan" ItemStyle-CssClass="fe-detail" />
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
                <div class="fe-empty-icon">FI</div>
                <strong>No hay ventas que coincidan con los filtros.</strong>
                <span>Las nuevas ventas de firma electrónica aparecerán automáticamente.</span>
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
        <crm:HistorialCliente ID="historialCliente" runat="server" />
    </main>
    <script src="<%= ResolveUrl("~/Scripts/servicio-cliente-gestion.js?v=20261020-observaciones") %>"></script>
</asp:Content>
