<%@ Page Title="Facturación electrónica" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="FacturacionElectronica.aspx.cs" Inherits="AspxMvc.GestionTributaria.FacturacionElectronica" %>

<%@ Register Src="~/GestionTributaria/HistorialCliente.ascx" TagPrefix="crm" TagName="HistorialCliente" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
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

        #fePage .fe-credentials-card {
            margin-bottom: 16px;
            padding: 14px 18px;
            border: 1px solid #bae6fd;
            border-radius: 9px;
            background: #f8fcff;
            box-shadow: 0 1px 4px rgba(14, 165, 233, .06);
        }

        #fePage .fe-credentials-header {
            margin-bottom: 12px;
            padding-bottom: 8px;
            border-bottom: 1px solid #e0f2fe;
        }

        #fePage .fe-credentials-title {
            color: #0369a1;
            font-size: .8rem;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: .05em;
        }

        #fePage .fe-credentials-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 16px;
            align-items: start;
        }

        @media (max-width: 768px) {
            #fePage .fe-credentials-grid {
                grid-template-columns: 1fr;
            }
        }

        #fePage .fe-credential-col {
            display: flex;
            flex-direction: column;
            gap: 4px;
        }

        #fePage .fe-credential-label {
            color: #64748b;
            font-size: .74rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: .03em;
        }

        #fePage .fe-credential-val-row {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            min-height: 28px;
        }

        #fePage .fe-credential-value {
            color: #0f172a;
            font-size: .88rem;
            font-weight: 600;
            word-break: break-all;
        }

        #fePage .fe-btn-toggle-pass {
            padding: 3px 9px;
            border: 1px solid #7dd3fc !important;
            border-radius: 5px;
            background: #ffffff !important;
            background-image: none !important;
            color: #0369a1 !important;
            box-shadow: none !important;
            font-family: inherit !important;
            font-size: .75rem;
            font-weight: 700;
            cursor: pointer;
            line-height: 1.2;
            transition: all .15s ease;
        }

        #fePage .fe-btn-toggle-pass:hover {
            background: #e0f2fe !important;
            border-color: #0284c7 !important;
        }

        #fePage .fe-credential-link {
            display: inline-flex;
            align-items: center;
            color: #0284c7;
            font-size: .88rem;
            font-weight: 700;
            text-decoration: underline;
            min-height: 28px;
        }

        #fePage .fe-credential-link:hover {
            color: #0369a1;
        }

        #fePage .fe-credentials-empty {
            color: #64748b;
            font-size: .85rem;
            font-style: italic;
            padding: 4px 0;
        }

        #fePage .fe-credentials-launch {
            margin-bottom: 16px;
        }

        #fePage .fe-credentials-open {
            display: inline-flex;
            align-items: center;
            gap: 9px;
            min-height: 39px;
            padding: 8px 14px;
            border: 1px solid #0284c7 !important;
            border-radius: 7px;
            background: #fff !important;
            background-image: none !important;
            color: #0369a1 !important;
            box-shadow: none !important;
            font-family: inherit !important;
            font-size: .8rem;
            font-weight: 800;
            cursor: pointer;
        }

        #fePage .fe-credentials-open:hover {
            background: #eaf6ff !important;
            border-color: #0369a1 !important;
        }

        #fePage .fe-credentials-overlay {
            position: fixed;
            inset: 0;
            z-index: 10050;
            display: none;
            align-items: center;
            justify-content: center;
            padding: 20px;
            background: rgba(15, 23, 42, .48);
        }

        #fePage .fe-credentials-dialog {
            width: min(820px, 100%);
            overflow: hidden;
            border: 1px solid #c5dceb;
            border-radius: 12px;
            background: #fff;
            box-shadow: 0 22px 60px rgba(15, 23, 42, .24);
        }

        #fePage .fe-credentials-modal-header {
            display: flex;
            align-items: center;
            gap: 12px;
            padding: 16px 20px;
            border-left: 4px solid #0ea5e9;
            border-bottom: 1px solid #b9d9ee;
            background: #eaf6ff;
        }

        #fePage .fe-credentials-modal-icon {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 38px;
            height: 38px;
            flex: 0 0 38px;
            border: 1px solid #bae6fd;
            border-radius: 8px;
            background: #fff;
            color: #0284c7;
            font-size: 1rem;
        }

        #fePage .fe-credentials-modal-heading {
            display: flex;
            min-width: 0;
            flex: 1;
            flex-direction: column;
            gap: 2px;
        }

        #fePage .fe-credentials-modal-heading .fe-credentials-title {
            color: #0b3553;
            font-size: 1rem;
        }

        #fePage .fe-credentials-modal-subtitle {
            color: #64748b;
            font-size: .76rem;
        }

        #fePage .fe-credentials-close {
            width: 32px;
            height: 32px;
            padding: 0;
            border: 0 !important;
            background: transparent !important;
            background-image: none !important;
            color: #64748b !important;
            box-shadow: none !important;
            font-family: inherit !important;
            font-size: 1.5rem;
            line-height: 1;
            cursor: pointer;
        }

        #fePage .fe-credentials-modal-body {
            padding: 20px;
        }

        #fePage .fe-credentials-modal-body .fe-credential-col {
            min-width: 0;
            padding: 13px 14px;
            border: 1px solid #d7e6f0;
            border-radius: 8px;
            background: #f8fbfd;
        }

        #fePage .fe-credentials-modal-footer {
            display: flex;
            justify-content: flex-end;
            padding: 12px 20px;
            border-top: 1px solid #d7e6f0;
            background: #f8fbfd;
        }

        #fePage .fe-credentials-footer-close {
            min-height: 36px;
            padding: 7px 14px;
            border: 1px solid #7dd3fc !important;
            border-radius: 6px;
            background: #fff !important;
            background-image: none !important;
            color: #0369a1 !important;
            box-shadow: none !important;
            font-family: inherit !important;
            font-size: .78rem;
            font-weight: 700;
            cursor: pointer;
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
        #fePage .fe-grid th:nth-child(5), #fePage .fe-grid td:nth-child(5) { width: 13%; }
        #fePage .fe-grid th:nth-child(6), #fePage .fe-grid td:nth-child(6),
        #fePage .fe-grid th:nth-child(7), #fePage .fe-grid td:nth-child(7) { width: 7%; }
        #fePage .fe-grid td:nth-child(6), #fePage .fe-grid td:nth-child(7) { white-space: normal; overflow-wrap: anywhere; }
        #fePage .fe-grid th:nth-child(8), #fePage .fe-grid td:nth-child(8) { width: 10%; }
        #fePage .fe-grid th:nth-child(9), #fePage .fe-grid td:nth-child(9) { width: 8%; }
        #fePage .fe-grid th:nth-child(10), #fePage .fe-grid td:nth-child(10) { width: 5%; }
        #fePage .fe-grid th:nth-child(11), #fePage .fe-grid td:nth-child(11) { width: 9%; }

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
            gap: 14px;
            margin-bottom: 14px;
            padding: 12px 16px;
            border: 1px solid #fca5a5;
            border-left: 6px solid #dc2626;
            border-radius: 9px;
            background: #fff7ed;
            color: #991b1b;
            box-shadow: 0 3px 10px rgba(220, 38, 38, .1);
            font-size: .82rem;
            font-weight: 700;
        }

        #fePage .fe-return-alert strong {
            margin-right: 6px;
            padding: 3px 7px;
            border-radius: 5px;
            background: #fee2e2;
            font-size: .68rem;
            text-transform: uppercase;
        }

        #fePage .fe-return-alert .fe-row-action { white-space: nowrap; }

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
        #fePage .fe-invoice-section { margin-top: 22px; overflow: hidden; border: 1px solid #dbe4ef; border-radius: 16px; background: #fff; }
        #fePage .fe-invoice-toolbar { display: flex; align-items: center; justify-content: space-between; gap: 18px; padding: 22px 24px; border-bottom: 1px solid #e2e8f0; }
        #fePage .fe-invoice-toolbar h3 { margin: 0; font-size: 1.05rem; color: #153657; }
        #fePage .fe-invoice-toolbar p { margin: 6px 0 0; color: #64748b; font-size: .82rem; }
        #fePage .fe-invoice-toolbar .fe-btn { flex: none; border-radius: 10px; background: #1d4ed8; border-color: #1d4ed8; padding: 11px 18px; white-space: nowrap; }
        #fePage .fe-invoice-scroll { width: 100%; max-height: 480px; overflow: auto; -webkit-overflow-scrolling: touch; }
        #fePage .fe-invoice-grid { width: max-content; min-width: 0; table-layout: auto; border-collapse: separate; border-spacing: 0; }
        #fePage .fe-invoice-grid th { position: sticky; top: 0; z-index: 1; padding: 5px 6px; border-bottom: 1px solid #dbe4ef; background: #f1f5f9; color: #475569; font-size: .7rem; font-weight: 700; text-align: left; white-space: nowrap; }
        #fePage .fe-invoice-grid td { padding: 5px 6px; border-bottom: 1px solid #edf2f7; color: #334155; font-size: .75rem; line-height: 1.3; vertical-align: middle; white-space: nowrap; }
        #fePage .fe-invoice-grid tr:nth-child(even) td { background: #f8fafc; }
        #fePage .fe-invoice-grid tr:hover td { background: #eff6ff; }
        #fePage .fe-invoice-grid .fe-invoice-number { text-align: right; white-space: nowrap; font-variant-numeric: tabular-nums; }
        #fePage .fe-invoice-grid .fe-invoice-text { min-width: 90px; max-width: 180px; white-space: pre-line; overflow-wrap: anywhere; }
        #fePage .fe-invoice-grid .fe-select { width: auto; min-width: 96px; min-height: 30px; padding: 4px 6px; font-size: .75rem; }
        #fePage .fe-invoice-selectable { cursor: pointer; }
        #fePage .fe-invoice-selectable:focus { outline: 2px solid #0284c7; outline-offset: -2px; }
        #fePage .fe-invoice-grid tr.fe-invoice-selected td { background: #e0f2fe; }
        #fePage .fe-invoice-grid .fe-invoice-actions { position: sticky; right: 0; min-width: 180px; background: #fff; box-shadow: -8px 0 14px -12px #475569; }
        #fePage .fe-invoice-grid th.fe-invoice-actions { z-index: 2; background: #f1f5f9; }
        #fePage .fe-invoice-actions .fe-row-action { display: inline-block; margin: 7px 8px 0 0; padding: 5px 9px; border: 1px solid #dbe4ef; border-radius: 7px; background: #fff; color: #1d4ed8; font-size: .7rem; text-decoration: none; }
        #fePage .fe-invoice-status { display: block; width: fit-content; padding: 4px 10px; border-radius: 20px; background: #fff7ed; color: #9a3412; font-size: .7rem; font-weight: 700; }
        #fePage .fe-invoice-status--done { background: #eff6ff; color: #1d4ed8; }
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
        #fePage .fe-invoice-form-section + .fe-invoice-form-section { margin-top: 24px; }
        #fePage .fe-invoice-form-section h3 { margin: 0 0 5px; font-size: .9rem; color: #153657; }
        #fePage .fe-invoice-form-section p { margin: 0 0 16px; font-size: .77rem; color: #64748b; line-height: 1.5; }
        #fePage .fe-invoice-form-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 16px; }
        #fePage .fe-invoice-order { padding: 18px; border: 1px solid #dbe4ef; border-radius: 12px; background: #f8fafc; }
        #fePage .fe-invoice-order .fe-invoice-form-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
        #fePage .fe-invoice-field-wide { grid-column: span 2; }
        #fePage .fe-invoice-field-full { grid-column: 1 / -1; }
        #fePage .fe-invoice-modal .fe-field label { margin-bottom: 7px; color: #475569; font-size: .73rem; font-weight: 600; text-transform: none; letter-spacing: 0; }
        #fePage .fe-invoice-modal .fe-input { width: 100%; min-height: 42px; padding: 10px 12px; border: 1px solid #d4deea; border-radius: 9px; background: #fff; color: #1e293b; font: inherit; font-size: .83rem; box-sizing: border-box; box-shadow: none; }
        #fePage .fe-invoice-modal .fe-input:focus { outline: 2px solid #bfdbfe; outline-offset: 1px; border-color: #3b82f6; }
        #fePage .fe-invoice-modal .fe-input[readonly] { background: #edf2f7; color: #475569; }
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
            #fePage .fe-invoice-toolbar { align-items: flex-start; flex-direction: column; padding: 18px; }
            #fePage .fe-invoice-modal { padding: 10px; }
            #fePage .fe-invoice-dialog { max-height: calc(100vh - 20px); border-radius: 14px; }
            #fePage .fe-invoice-modal-header, #fePage .fe-invoice-modal-body { padding: 18px; }
            #fePage .fe-invoice-form-grid, #fePage .fe-invoice-order .fe-invoice-form-grid { grid-template-columns: 1fr; }
            #fePage .fe-invoice-field-wide { grid-column: auto; }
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
        #fePage .fe-invoice-toolbar [id$="btnNuevaFactura"] { order: -1; }
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <main id="fePage">
        <header class="fe-header"><a href="https://efact.numericasoftware.com/" target="_blank" rel="noopener noreferrer" class="fe-btn radPreventDecorate">Acceder a efact</a>
            <div>
                <div class="fe-kicker">Servicio al Cliente</div>
                <h1><asp:Label ID="lblTituloPagina" runat="server" Text="Facturación electrónica"></asp:Label></h1>
                <p class="fe-subtitle">Bandeja exclusiva para ventas de facturación electrónica E-fact.</p>
            </div>
            <div class="fe-system"><span class="fe-system-dot"></span>FACTURADOR</div>
        </header>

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
                    <asp:ListItem Value="10">Pendiente</asp:ListItem>
                    <asp:ListItem Value="10-GESTION">En gestión</asp:ListItem>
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

        <asp:Panel ID="pnlGestion" runat="server" CssClass="fe-panel fe-management" Visible="False">
            <div class="fe-panel-heading">
                <div class="fe-heading-group">
                    <asp:Label ID="lblGestionTitulo" runat="server" Text="Gestionar Orden" CssClass="fe-panel-title"></asp:Label>
                    <asp:HyperLink ID="lnkAccesoProveedor" runat="server" CssClass="fe-btn radPreventDecorate" Target="_blank" rel="noopener noreferrer" Visible="False"></asp:HyperLink>
                </div>
            </div>
            <div class="fe-management-body">
                <asp:HiddenField ID="hfVentaId" runat="server" />
                <asp:HiddenField ID="hfTelefonoCliente" runat="server" />
                <asp:HiddenField ID="hfCorreoCliente" runat="server" />
                <asp:HiddenField ID="hfNombreCliente" runat="server" />
                <asp:Panel ID="pnlCredencialesProveedor" runat="server" CssClass="fe-credentials-launch" Visible="False">
                    <button type="button" class="fe-credentials-open" onclick="return feAbrirCredenciales();">
                        <span aria-hidden="true">&#128274;</span>
                        VER DATOS DE ACCESO
                    </button>

                    <div id="feCredentialsModal" class="fe-credentials-overlay" role="dialog" aria-modal="true" aria-labelledby="lblCredTitulo" onclick="feCerrarCredencialesFondo(event);">
                        <div class="fe-credentials-dialog">
                            <div class="fe-credentials-modal-header">
                                <span class="fe-credentials-modal-icon" aria-hidden="true">&#128274;</span>
                                <div class="fe-credentials-modal-heading">
                                    <asp:Label ID="lblCredTitulo" runat="server" ClientIDMode="Static" CssClass="fe-credentials-title" Text="ACCESO AL SERVICIO"></asp:Label>
                                    <span class="fe-credentials-modal-subtitle">Usuario, contraseña y enlace registrados para el cliente</span>
                                </div>
                                <button type="button" class="fe-credentials-close" aria-label="Cerrar" onclick="feCerrarCredenciales();">&times;</button>
                            </div>
                            <div class="fe-credentials-modal-body">
                                <div class="fe-credentials-grid">
                                    <div class="fe-credential-col">
                                        <span class="fe-credential-label">Usuario</span>
                                        <asp:Label ID="lblCredUsuario" runat="server" CssClass="fe-credential-value"></asp:Label>
                                    </div>
                                    <div class="fe-credential-col">
                                        <span class="fe-credential-label">Contraseña</span>
                                        <div class="fe-credential-val-row">
                                            <asp:Label ID="lblCredPassDisplay" runat="server" CssClass="fe-credential-value" data-masked="1" Text="••••••••"></asp:Label>
                                            <button type="button" id="btnToggleCredPass" runat="server" class="fe-btn-toggle-pass radPreventDecorate" onclick="toggleCredPassword(this);">VER</button>
                                        </div>
                                    </div>
                                    <div class="fe-credential-col">
                                        <span class="fe-credential-label">Link</span>
                                        <asp:HyperLink ID="lnkCredUrl" runat="server" CssClass="fe-credential-link" Target="_blank" rel="noopener noreferrer" Visible="False"></asp:HyperLink>
                                        <asp:Label ID="lblCredUrlNoRegistrado" runat="server" CssClass="fe-credentials-empty" Text="Link de acceso no registrado." Visible="False"></asp:Label>
                                    </div>
                                </div>
                            </div>
                            <div class="fe-credentials-modal-footer">
                                <button type="button" class="fe-credentials-footer-close" onclick="feCerrarCredenciales();">CERRAR</button>
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlCredencialesVacio" runat="server" CssClass="fe-credentials-card" Visible="False">
                    <div class="fe-credentials-header">
                        <asp:Label ID="lblCredVacioTitulo" runat="server" CssClass="fe-credentials-title" Text="ACCESO AL SERVICIO"></asp:Label>
                    </div>
                    <div class="fe-credentials-empty">
                        No existen credenciales registradas para este servicio.
                    </div>
                </asp:Panel>

                <a href="#" class="crm-history-link" onclick="return crmAbrirHistorial(document.getElementById('<%= hfVentaId.ClientID %>').value)">Historial devoluciones</a>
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
                    <div class="fe-field fe-field--wide">
                        <label for="<%= fuEvidencia.ClientID %>">Evidencia de finalización *</label>
                        <asp:FileUpload ID="fuEvidencia" runat="server" CssClass="fe-input" accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png" />
                        <span class="fe-help">Adjunta una captura que evidencie la realización de la orden.</span>
                        <span class="fe-help">PDF, JPG o PNG. Máximo 8 MB.</span>
                        <asp:Label ID="lblEvidenciaActual" runat="server" CssClass="fe-help"></asp:Label>
                        <asp:LinkButton ID="btnDescargarEvidencia" runat="server" Text="DESCARGAR EVIDENCIA" CssClass="fe-row-action" Visible="False" OnClick="btnDescargarEvidencia_Click" CausesValidation="False"></asp:LinkButton>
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
                            <p>Consulta los registros de esta orden o agrega una nueva factura.</p>
                        </div>
                        <asp:Button ID="btnNuevaFactura" runat="server" Text="Información del cliente" CssClass="fe-btn radPreventDecorate" CausesValidation="False" OnClientClick="if (typeof feNuevaFactura === 'function') return feNuevaFactura();" OnClick="btnNuevaFactura_Click" />
                    </div>
                    <asp:HiddenField ID="hfFacturaModalAbierto" runat="server" Value="0" />
                    <asp:Panel ID="pnlNuevaFactura" runat="server" CssClass="fe-invoice-modal" role="dialog" aria-modal="true" aria-labelledby="feFacturaModalTitulo" aria-hidden="true">
                        <div class="fe-invoice-dialog">
                            <div class="fe-invoice-modal-header">
                                <div>
                                    <span class="fe-invoice-eyebrow">FACTURACIÓN ELECTRÓNICA</span>
                                    <h2 id="feFacturaModalTitulo">Información del cliente</h2>
                                    <p>Completa los datos de la factura y revisa sus importes.</p>
                                </div>
                                <button type="button" class="fe-invoice-close radPreventDecorate" onclick="feCerrarFactura();" aria-label="Cerrar formulario">&#215;</button>
                            </div>
                            <div class="fe-invoice-modal-body">
                                <asp:HiddenField ID="hfFacturaId" runat="server" />
                                <asp:Label ID="lblFacturaMensaje" runat="server" CssClass="fe-invoice-error" role="alert" tabindex="-1" Visible="False" />
                                <div id="feFacturaForm">
                                    <section class="fe-invoice-form-section fe-invoice-order">
                                        <h3>Datos de la orden</h3>
                                        <p>Se completan automáticamente desde la venta.</p>
                                        <div class="fe-invoice-form-grid">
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
                                <label for="<%= txtFacturaRuc.ClientID %>">RUC del cliente a facturar</label>
                                <asp:TextBox ID="txtFacturaRuc" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="15"></asp:TextBox>
                            </div>
                                        </div>
                                    </section>
                                    <section class="fe-invoice-form-section ">
                                        <h3>Datos de la factura</h3>
                                        <p>Ingresa el destinatario y la información del servicio.</p>
                                        <div class="fe-invoice-form-grid">
                            <div class="fe-field">
                                <label for="<%= txtFacturaFecha.ClientID %>">Fecha de emisión *</label>
                                <asp:TextBox ID="txtFacturaFecha" runat="server" CssClass="fe-input radPreventDecorate" TextMode="Date"></asp:TextBox>
                            </div>
                            <div class="fe-field fe-invoice-field-wide">
                                <label for="<%= txtFacturaClienteFactura.ClientID %>">Cliente factura *</label>
                                <asp:TextBox ID="txtFacturaClienteFactura" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="300"></asp:TextBox>
                            </div>
                            <div class="fe-field fe-invoice-field-wide">
                                <label for="<%= txtFacturaDireccion.ClientID %>">Dirección</label>
                                <asp:TextBox ID="txtFacturaDireccion" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="500"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaTelefono.ClientID %>">Teléfono</label>
                                <asp:TextBox ID="txtFacturaTelefono" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="50"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaCorreo.ClientID %>">Correo</label>
                                <asp:TextBox ID="txtFacturaCorreo" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="254" inputmode="email"></asp:TextBox>
                            </div>
                            <div class="fe-field fe-invoice-field-wide">
                                <label for="<%= txtFacturaConcepto.ClientID %>">Concepto *</label>
                                <asp:TextBox ID="txtFacturaConcepto" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="1000"></asp:TextBox>
                            </div>
                            <div class="fe-field fe-invoice-field-full">
                                <label for="<%= txtFacturaDetalle.ClientID %>">Detalle</label>
                                <asp:TextBox ID="txtFacturaDetalle" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="2000" TextMode="MultiLine" Rows="2"></asp:TextBox>
                            </div>
                                        </div>
                                    </section>
                                    <section class="fe-invoice-form-section ">
                                        <h3>Importes</h3>
                                        <p>Cantidad × valor unitario sugiere la base al 15 %. Todos los importes se pueden editar.</p>
                                        <div class="fe-invoice-form-grid">
                            <div class="fe-field">
                                <label for="<%= txtFacturaCantidad.ClientID %>">Cantidad *</label>
                                <asp:TextBox ID="txtFacturaCantidad" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="15" inputmode="decimal" data-factura="cantidad"></asp:TextBox>
                            </div>
                            <div class="fe-field">
                                <label for="<%= txtFacturaUnitario.ClientID %>">Valor unitario *</label>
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
                            <div class="fe-field fe-invoice-total">
                                <label for="<%= txtFacturaTotal.ClientID %>">Total</label>
                                <asp:TextBox ID="txtFacturaTotal" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="12" inputmode="decimal" data-factura="total"></asp:TextBox>
                            </div>
                                        </div>
                                    </section>
                                    <section class="fe-invoice-form-section">
                            <div class="fe-field">
                                <label for="<%= txtFacturaObservacion.ClientID %>">Observación</label>
                                <asp:TextBox ID="txtFacturaObservacion" runat="server" CssClass="fe-input radPreventDecorate" MaxLength="2000" TextMode="MultiLine" Rows="2"></asp:TextBox>
                            </div>
                                    </section>
                                </div>
                                <div class="fe-invoice-completion">
                                    <asp:CheckBox ID="chkFacturaFinalizada" runat="server" Text="Marcar como finalizado" CssClass="radPreventDecorate" />
                                    <span>Usa coma o punto decimal, sin separadores de miles.</span>
                                </div>
                            </div>
                            <div class="fe-invoice-modal-footer">
                                <button type="button" class="fe-btn fe-btn--secondary radPreventDecorate" onclick="feRecalcularFactura();">Recalcular importes</button>
                                <div class="fe-invoice-footer-actions">
                                    <button type="button" class="fe-btn fe-btn--secondary radPreventDecorate" onclick="feCerrarFactura();">Cancelar</button>
                                    <asp:Button ID="btnAgregarFactura" runat="server" Text="Guardar factura" CssClass="fe-btn radPreventDecorate" CausesValidation="False" OnClick="btnAgregarFactura_Click" />
                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                    <div class="fe-invoice-scroll">
                        <asp:GridView ID="gvFacturasProceso" runat="server" AutoGenerateColumns="False"
                            CssClass="fe-invoice-grid" GridLines="None" Visible="False" DataKeyNames="IdFactura"
                            OnRowCommand="gvFacturasProceso_RowCommand" OnRowDataBound="gvFacturasProceso_RowDataBound">
                            <Columns>
                                <asp:BoundField DataField="Asesor" HeaderText="Asesor" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="SistemaFacturacion" HeaderText="Sistema" />
                                <asp:BoundField DataField="ClienteNumeros" HeaderText="Cliente Números" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="FechaEmision" HeaderText="Emisión" />
                                <asp:BoundField DataField="ClienteFactura" HeaderText="Cliente factura" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Ruc" HeaderText="RUC" />
                                <asp:BoundField DataField="Direccion" HeaderText="Dirección" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Telefono" HeaderText="Teléfono" />
                                <asp:BoundField DataField="Correo" HeaderText="Correo" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Concepto" HeaderText="Concepto" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Detalle" HeaderText="Detalle" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:BoundField DataField="Cantidad" HeaderText="Cantidad" DataFormatString="{0:0.####}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="ValorUnitario" HeaderText="P. unit." DataFormatString="{0:0.####}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="FacturacionIva0" HeaderText="Base IVA 0 %" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="FacturacionIva15" HeaderText="Base IVA 15 %" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="Iva15" HeaderText="IVA 15 %" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:N2}" ItemStyle-CssClass="fe-invoice-number" />
                                <asp:BoundField DataField="Observacion" HeaderText="Observación" ItemStyle-CssClass="fe-invoice-text" />
                                <asp:TemplateField HeaderText="Estado"><ItemTemplate>
                                    <asp:DropDownList ID="ddlEstadoFactura" runat="server" CssClass="fe-select radPreventDecorate" AutoPostBack="true"
                                        data-factura='<%# Eval("IdFactura") %>' SelectedValue='<%# Convert.ToBoolean(Eval("Finalizada")) ? "1" : "0" %>'
                                        Enabled='<%# !Convert.ToBoolean(ViewState["FacturaSoloLectura"]) %>' OnSelectedIndexChanged="EstadoFactura_Changed" aria-label="Estado de la factura">
                                        <asp:ListItem Value="0">Pendiente</asp:ListItem><asp:ListItem Value="1">Finalizado</asp:ListItem>
                                    </asp:DropDownList>
                                </ItemTemplate></asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                    <asp:Panel ID="pnlFacturasVacio" runat="server" CssClass="fe-invoice-empty">
                        Aún no hay facturas registradas. Usa «Información del cliente» para agregar la primera.
                    </asp:Panel>
                </section>
                <div class="fe-management-actions">
                    <asp:Button ID="btnVerRespuestaGestion" runat="server" Text="VER RESPUESTA" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" Visible="False" OnClick="btnVerRespuestaGestion_Click" />
                    <asp:Button ID="btnAbrirDevolucion" runat="server" Text="DEVOLVER" CssClass="fe-btn fe-btn--danger radPreventDecorate" CausesValidation="False" OnClick="btnAbrirDevolucion_Click" />
                    <asp:Button ID="btnEditarServicio" runat="server" Text="EDITAR" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" OnClientClick="if (typeof feEditarFactura === 'function') return feEditarFactura();" OnClick="btnEditarServicio_Click" />
                    <asp:Button ID="btnFinalizarGestion" runat="server" Text="FINALIZADO" CssClass="fe-btn fe-btn--success radPreventDecorate" CausesValidation="False" OnClick="btnFinalizarGestion_Click" OnClientClick="return confirm('¿Confirma que el trabajo fue completado?');" />
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlDevolucion" runat="server" CssClass="fe-return-overlay" Visible="False">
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
                        <label for="<%= txtMotivoDevolucion.ClientID %>">Motivo u observación *</label>
                        <asp:TextBox ID="txtMotivoDevolucion" runat="server" TextMode="MultiLine" CssClass="fe-input fe-textarea" MaxLength="1000" placeholder="Explique por qué se envía la orden al departamento seleccionado."></asp:TextBox>
                        <a href="#" class="crm-history-link" onclick="return crmAbrirHistorial(document.getElementById('<%= hfVentaId.ClientID %>').value)">Historial devoluciones</a>
                    </div>
                </div>
                <div class="fe-return-actions">
                    <asp:Button ID="btnCancelarDevolucion" runat="server" Text="CANCELAR" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="False" OnClick="btnCancelarDevolucion_Click" />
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
                <div id="feBandejaTitulo" class="fe-panel-title">Bandeja de facturación electrónica</div>
                <asp:Label ID="lblResultados" runat="server" Text="0 ventas" CssClass="fe-count"></asp:Label>
            </div>
            <div class="fe-table-wrap">
                <asp:GridView ID="gvVentas" runat="server" AutoGenerateColumns="False" CssClass="fe-grid"
                    GridLines="None" AllowPaging="True" PageSize="25" DataKeyNames="sec"
                    OnPageIndexChanging="gvVentas_PageIndexChanging" OnRowCommand="gvVentas_RowCommand">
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
                                <asp:Label runat="server" Text='<%# Server.HtmlEncode(Convert.ToString(Eval("Servicio"))) %>'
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
                                    <asp:ListItem Value="10">Pendiente</asp:ListItem><asp:ListItem Value="10-GESTION">En gestión</asp:ListItem>
                                    <asp:ListItem Value="1">Finalizado</asp:ListItem><asp:ListItem Value="7">Comercial</asp:ListItem>
                                    <asp:ListItem Value="6">Análisis</asp:ListItem><asp:ListItem Value="11">Cobranza</asp:ListItem>
                                </asp:DropDownList>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:C2}" ItemStyle-CssClass="fe-money" />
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
        <crm:HistorialCliente ID="historialCliente" runat="server" />
    </main>

    <script src="<%= ResolveUrl("~/Scripts/facturacion-manual.js?v=20261013-seleccion") %>"></script>
    <script type="text/javascript">
        function feAbrirCredenciales() {
            var modal = document.getElementById('feCredentialsModal');
            if (!modal) return false;
            modal.style.display = 'flex';
            var cerrar = modal.querySelector('.fe-credentials-close');
            if (cerrar) cerrar.focus();
            return false;
        }

        function feCerrarCredenciales() {
            var modal = document.getElementById('feCredentialsModal');
            if (!modal) return;
            modal.style.display = 'none';
            var span = modal.querySelector('.fe-credential-value[data-pass]');
            var boton = modal.querySelector('.fe-btn-toggle-pass');
            if (span && span.getAttribute('data-pass')) {
                span.textContent = '••••••••';
                span.setAttribute('data-masked', '1');
                if (boton) boton.textContent = 'VER';
            }
        }

        function feCerrarCredencialesFondo(evento) {
            if (evento && evento.target === evento.currentTarget)
                feCerrarCredenciales();
        }

        function toggleCredPassword(btn) {
            if (!btn) return;
            var wrap = btn.closest('.fe-credential-val-row');
            if (!wrap) return;
            var span = wrap.querySelector('.fe-credential-value');
            if (!span) return;
            var pass = span.getAttribute('data-pass') || '';
            var isMasked = span.getAttribute('data-masked') === '1';
            if (isMasked) {
                span.textContent = pass;
                span.setAttribute('data-masked', '0');
                btn.textContent = 'OCULTAR';
            } else {
                span.textContent = '••••••••';
                span.setAttribute('data-masked', '1');
                btn.textContent = 'VER';
            }
        }

        document.addEventListener('keydown', function (evento) {
            if (evento.key === 'Escape') feCerrarCredenciales();
        });
    </script>
</asp:Content>
