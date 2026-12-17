<%@ Page Title="Cotizador de Manejo Contable" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="CotizadorManejoContable.aspx.cs" Inherits="AspxMvc.GestionTributaria.CotizadorManejoContable" ResponseEncoding="utf-8" %>
<asp:Content ID="McHead" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }
        .mc-scope {
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
            color: #1e293b;
            max-width: 1260px;
            margin: 0 auto;
            padding: 8px 4px 44px;
        }
        .mc-scope *, .mc-scope *::before, .mc-scope *::after { box-sizing: border-box; }
        .mc-scope button, .mc-scope input, .mc-scope select, .mc-scope textarea {
            background-image: none !important;
            box-shadow: none !important;
            font-family: inherit;
        }
        .mc-scope input[type="number"]::-webkit-outer-spin-button,
        .mc-scope input[type="number"]::-webkit-inner-spin-button {
            -webkit-appearance: none;
            margin: 0;
        }
        html body .mc-scope input.mc-num-input,
        .RadForm_Silk .mc-scope input.mc-num-input,
        .RadForm_Silk.rfdTextbox .mc-scope input.mc-num-input,
        .mc-scope input.mc-num-input {
            -webkit-appearance: none !important;
            -moz-appearance: none !important;
            appearance: none !important;
            background: #ffffff !important;
            background-image: none !important;
            border: 1px solid #d1d5db !important;
            border-left: 1px solid #d1d5db !important;
            border-radius: 8px !important;
            box-shadow: none !important;
            height: 42px !important;
            min-height: 42px !important;
            padding: 8px 12px !important;
            font-size: 14px !important;
            font-weight: 600 !important;
            color: #0f172a !important;
            text-align: center !important;
            width: 100%;
            transition: border-color .15s ease, box-shadow .15s ease, background-color .15s ease !important;
        }
        html body .mc-scope input.mc-num-input:hover:not([readonly]),
        .RadForm_Silk.rfdTextbox .mc-scope input.mc-num-input:hover:not([readonly]),
        .mc-scope input.mc-num-input:hover:not([readonly]) {
            border-color: #9ca3af !important;
            background: #ffffff !important;
        }
        html body .mc-scope input.mc-num-input:focus:not([readonly]),
        .RadForm_Silk.rfdTextbox .mc-scope input.mc-num-input:focus:not([readonly]),
        .mc-scope input.mc-num-input:focus:not([readonly]) {
            outline: none !important;
            border-color: #3b82f6 !important;
            border-left-color: #3b82f6 !important;
            box-shadow: 0 0 0 3px rgba(59, 130, 246, 0.16) !important;
            background: #ffffff !important;
        }
        html body .mc-scope input.mc-num-input[readonly],
        .RadForm_Silk.rfdTextbox .mc-scope input.mc-num-input[readonly],
        .mc-scope input.mc-num-input[readonly] {
            background: #f1f5f9 !important;
            border: 1px dashed #93c5fd !important;
            border-left: 1px dashed #93c5fd !important;
            color: #0369a1 !important;
            font-weight: 700 !important;
            box-shadow: none !important;
            cursor: default !important;
        }
        .mc-header {
            display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 12px;
            margin-bottom: 14px; padding-bottom: 14px; border-bottom: 1px solid #e2e8f0;
        }
        .mc-header h1 { margin: 0; font-size: 22px; font-weight: 700; color: #0f172a; }
        .mc-header p { margin: 4px 0 0; font-size: 13px; color: #64748b; }
        .mc-actions { display: flex; flex-wrap: wrap; gap: 8px; }
        .mc-btn {
            display: inline-flex; align-items: center; gap: 6px; padding: 8px 14px; border-radius: 8px;
            border: 1px solid #cbd5e1; background: #fff; color: #1e293b; font-size: 13px; font-weight: 600;
            cursor: pointer; transition: all .15s ease; text-decoration: none;
        }
        .mc-btn:hover { background: #f8fafc; border-color: #94a3b8; }
        .mc-btn-primary { background: #0f4c81; border-color: #0f4c81; color: #fff; }
        .mc-btn-primary:hover { background: #0c3d68; border-color: #0c3d68; }
        .mc-btn-success { background: #15803d; border-color: #15803d; color: #fff; }
        .mc-btn-success:hover { background: #166534; }
        .mc-btn-sm { padding: 5px 10px; font-size: 12px; border-radius: 6px; }

        .mc-banner-warn {
            background: #fffbeb; border: 1px solid #fcd34d; color: #92400e; border-radius: 10px;
            padding: 11px 15px; margin-bottom: 14px; font-size: 13px; display: none;
        }

        /* Barra resumen en vivo */
        .mc-live-bar {
            display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)) auto; gap: 12px; align-items: center;
            background: linear-gradient(135deg, #0f4c81, #1e3a8a); color: #fff; border-radius: 12px;
            padding: 14px 18px; margin-bottom: 16px;
        }
        @media (max-width: 960px) { .mc-live-bar { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
        .mc-live-item .lbl { font-size: 11px; opacity: .82; text-transform: uppercase; letter-spacing: .03em; }
        .mc-live-item .val { font-size: 20px; font-weight: 800; margin-top: 2px; }
        .mc-live-item .val-sm { font-size: 14px; font-weight: 700; margin-top: 4px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }

        /* Pestañas */
        .mc-tabs {
            display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 16px;
            border-bottom: 2px solid #e2e8f0; padding-bottom: 10px;
        }
        .mc-tab-btn {
            display: inline-flex; align-items: center; gap: 8px; padding: 10px 18px; border-radius: 9px;
            border: 1px solid #cbd5e1; background: #f8fafc; color: #173B5C !important; font-size: 13.5px; font-weight: 700;
            cursor: pointer; transition: all .15s ease;
        }
        .mc-tab-btn:hover { background: #fff; color: #173B5C !important; }
        .mc-tab-btn.active { border-color: #173B5C !important; color: #173B5C !important; }
        .mc-tab-btn.standalone { margin-left: auto; border-style: dashed; border-color: #0284c7; color: #173B5C !important; background: #f0f9ff; }
        .mc-tab-btn.standalone.active { border-style: solid; border-color: #173B5C !important; color: #173B5C !important; }
        .mc-info-banner {
            background: #eff6ff; border: 1px solid #93c5fd; color: #1e40af; border-radius: 10px;
            padding: 11px 15px; margin-bottom: 16px; font-size: 13px; font-weight: 600;
        }
        .mc-excel-scroll { overflow-x: auto; margin-bottom: 18px; }
        .mc-excel-block { min-width: 540px; border: 1px solid #cbd5e1; background: #fff; }
        .mc-excel-bar {
            background: #635f7c; color: #fff; padding: 8px 14px; font-size: 13px;
            font-weight: 700; letter-spacing: .02em; text-transform: uppercase;
        }
        .mc-excel-bar.dark { background: #1e293b; }
        .mc-excel-period {
            text-align: center; font-size: 12px; font-weight: 700; color: #0f172a;
            padding: 8px 12px 4px; background: #fff; text-transform: uppercase;
        }
        .mc-excel-table {
            width: 100%; border-collapse: collapse; font-size: 13px; background: #fff;
            border: 1px solid #94a3b8;
        }
        .mc-excel-table th {
            background: #2b8cbe; color: #ffffff; padding: 8px 12px; font-weight: 700;
            border: 1px solid #1f6f99; text-align: left; font-size: 12px; text-transform: uppercase;
        }
        .mc-excel-table td {
            background: #ffffff; color: #0f172a; padding: 7px 12px;
            border: 1px solid #94a3b8; vertical-align: middle;
        }
        .mc-excel-table tr.mc-row-sel td { background: #e0f2fe; font-weight: 700; }
        .mc-excel-table tr.mc-row-clickable { cursor: pointer; }
        .mc-excel-table tr.mc-row-clickable:hover td { background: #f0f9ff; }
        .mc-excel-input-cell { background: #fefce8 !important; padding: 4px 6px !important; }
        .mc-excel-input {
            width: 100%; padding: 5px 8px; border: 1px solid #cbd5e1; border-radius: 4px;
            font-size: 13px; font-weight: 700; text-align: right; background: #fff; color: #0f172a;
        }
        .mc-excel-tarifa-cell {
            text-align: right; font-weight: 800; font-size: 14px; color: #0f4c81;
            background: #f8fafc !important; white-space: nowrap;
        }
        .mc-excel-foot { padding: 7px 14px 10px; font-size: 12px; color: #334155; font-weight: 600; background: #fff; }
        .mc-tab-pill {
            padding: 2px 7px; border-radius: 999px; font-size: 11px; font-weight: 700;
            background: #dbeafe !important; color: #173B5C !important;
        }
        .mc-tab-btn.active .mc-tab-pill { background: #bfdbfe !important; color: #173B5C !important; }
        .mc-tab-panel { display: none; }
        .mc-tab-panel.active { display: block; }

        .mc-card {
            position: relative; background: #fff; border: 1px solid #e2e8f0; border-radius: 12px;
            padding: 18px 20px; margin-bottom: 16px;
        }
        .mc-card-z1 { z-index: 45; }
        .mc-card-z2 { z-index: 35; }
        .mc-card-z3 { z-index: 25; }
        .mc-card-title {
            display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 10px;
            margin: 0 0 14px; font-size: 15px; font-weight: 700; color: #0f172a;
        }
        .mc-step-badge {
            display: inline-flex; align-items: center; justify-content: center; width: 24px; height: 24px;
            border-radius: 50%; background: #e0f2fe; color: #0369a1; font-size: 12px; font-weight: 700; margin-right: 8px;
        }
        .mc-modalities { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; }
        @media (max-width: 640px) { .mc-modalities { grid-template-columns: 1fr; } }
        .mc-mod-card {
            border: 2px solid #e2e8f0; border-radius: 10px; padding: 14px; cursor: pointer;
            transition: all .15s ease; background: #f8fafc;
        }
        .mc-mod-card:hover { border-color: #93c5fd; background: #fff; }
        .mc-mod-card.active { border-color: #0f4c81; background: #eff6ff; }
        .mc-mod-card h3 { margin: 0 0 6px; font-size: 14px; font-weight: 700; color: #0f172a; }
        .mc-mod-card p { margin: 0; font-size: 12.5px; color: #475569; line-height: 1.45; }

        .mc-form-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 12px; }
        @media (max-width: 760px) { .mc-form-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
        @media (max-width: 520px) { .mc-form-grid { grid-template-columns: 1fr; } }
        .mc-col-2 { grid-column: span 2; }
        @media (max-width: 520px) { .mc-col-2 { grid-column: span 1; } }
        .mc-field label { display: block; font-size: 12px; font-weight: 600; color: #475569; margin-bottom: 5px; }
        .mc-input, .mc-select, .mc-textarea {
            width: 100%; padding: 8px 10px; border: 1px solid #cbd5e1; border-radius: 8px;
            font-size: 13px; color: #0f172a; background: #fff;
        }
        .mc-input:focus, .mc-select:focus, .mc-textarea:focus { outline: none; border-color: #0f4c81; }
        .mc-input[readonly] { background: #f1f5f9; color: #475569; }
        .mc-period-row { display: grid; grid-template-columns: 1fr 100px; gap: 6px; }

        /* Predictor inline */
        .mc-predict-wrap { position: relative; }
        .mc-predict-ghost {
            position: absolute; inset: 0; padding: 8px 10px; border: 1px solid transparent;
            font-size: 13px; color: #94a3b8; pointer-events: none; white-space: nowrap; overflow: hidden;
        }
        .mc-predict-input { position: relative; background: transparent !important; }
        .mc-predict-list {
            position: absolute; left: 0; right: 0; top: calc(100% + 4px); background: #fff;
            border: 1px solid #cbd5e1; border-radius: 8px; max-height: 230px; overflow-y: auto;
            z-index: 60; display: none; box-shadow: 0 10px 25px rgba(15,23,42,.12);
        }
        .mc-predict-item { padding: 9px 12px; font-size: 12.5px; cursor: pointer; border-bottom: 1px solid #f1f5f9; }
        .mc-predict-item:hover, .mc-predict-item.active { background: #eff6ff; }
        .mc-predict-item-top { display: flex; justify-content: space-between; align-items: center; gap: 8px; }
        .mc-badge-reg {
            display: inline-block; padding: 2px 6px; border-radius: 4px; font-size: 10.5px;
            font-weight: 700; background: #dcfce7; color: #166534; white-space: nowrap;
        }
        .mc-predict-item small { display: block; color: #64748b; font-size: 11px; margin-top: 2px; }
        .mc-client-status {
            display: none; align-items: center; justify-content: space-between; gap: 10px; flex-wrap: wrap;
            padding: 9px 12px; border-radius: 8px; font-size: 12.5px; margin-bottom: 12px;
        }
        .mc-client-status.found { display: flex; background: #eff6ff; border: 1px solid #bfdbfe; color: #1e40af; }
        .mc-client-status.searching { display: flex; background: #f8fafc; border: 1px solid #cbd5e1; color: #475569; }
        .mc-client-status.registered { display: flex; background: #dcfce7; border: 1px solid #86efac; color: #166534; }
        .mc-client-status.notfound { display: flex; background: #fff7ed; border: 1px solid #fdba74; color: #9a3412; }
        .mc-client-status.error { display: flex; background: #fef2f2; border: 1px solid #fca5a5; color: #991b1b; }
        .mc-client-status.temporal { display: flex; background: #f1f5f9; border: 1px solid #cbd5e1; color: #334155; }

        /* Categorías y operaciones */
        .mc-cat-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px; }
        @media (max-width: 920px) { .mc-cat-grid { grid-template-columns: 1fr; } }
        .mc-cat-block { border: 1px solid #e2e8f0; border-radius: 10px; overflow: hidden; background: #fff; }
        .mc-cat-block.full { grid-column: 1 / -1; }
        .mc-cat-head {
            display: flex; justify-content: space-between; align-items: center; padding: 9px 14px;
            background: #f8fafc; border-bottom: 1px solid #e2e8f0; font-size: 12.5px; font-weight: 700; color: #334155;
        }
        .mc-op-row {
            display: grid; grid-template-columns: minmax(0, 1fr) 96px 76px; gap: 10px; align-items: center;
            padding: 9px 14px; border-bottom: 1px solid #f1f5f9; font-size: 13px;
        }
        .mc-op-row:last-child { border-bottom: 0; }
        .mc-op-row.auto { background: #f8fafc; }
        .mc-op-name { font-weight: 500; color: #1e293b; }
        .mc-op-meta { font-size: 11px; color: #64748b; margin-top: 2px; }
        .mc-badge-auto {
            display: inline-block; padding: 2px 6px; border-radius: 4px; font-size: 10.5px; font-weight: 700;
            background: #dbeafe; color: #1d4ed8; margin-left: 6px;
        }
        .mc-badge-warn {
            display: inline-block; padding: 2px 6px; border-radius: 4px; font-size: 10.5px; font-weight: 600;
            background: #fef3c7; color: #92400e; margin-left: 6px;
        }
        .mc-op-qty { text-align: center !important; width: 100%; }
        .mc-op-hrs { text-align: right; font-size: 12px; font-weight: 600; color: #0f4c81; background: #f1f5f9; padding: 5px 8px; border-radius: 6px; }

        /* Servicios adicionales */
        .mc-srv-group { margin-bottom: 16px; }
        .mc-srv-group-title {
            display: flex; justify-content: space-between; align-items: center;
            font-size: 12px; font-weight: 700; text-transform: uppercase; color: #475569;
            margin: 0 0 8px; padding-bottom: 4px; border-bottom: 1px solid #e2e8f0;
        }
        .mc-srv-row {
            display: grid; grid-template-columns: 24px minmax(0, 1fr) 180px 95px; gap: 12px; align-items: center;
            padding: 10px 12px; border: 1px solid #e2e8f0; border-radius: 8px; margin-bottom: 8px; background: #fff;
        }
        @media (max-width: 720px) { .mc-srv-row { grid-template-columns: 24px minmax(0, 1fr); } }
        .mc-srv-val { text-align: right; font-weight: 700; font-size: 13.5px; color: #0f4c81; }
        .mc-subtotals-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 12px; margin-top: 14px; }
        @media (max-width: 640px) { .mc-subtotals-grid { grid-template-columns: 1fr; } }
        .mc-sub-box { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 12px 14px; }
        .mc-sub-box .k { font-size: 12px; color: #64748b; font-weight: 600; }
        .mc-sub-box .v { font-size: 20px; font-weight: 800; color: #0f4c81; margin-top: 4px; }

        /* Resumen de Cotización — Rediseño en 3 niveles a ancho completo */
        .mc-res-stack { display: flex; flex-direction: column; gap: 18px; }
        .mc-kpi-strip {
            display: grid;
            grid-template-columns: 1.25fr 1fr 1fr;
            gap: 14px;
        }
        @media (max-width: 860px) { .mc-kpi-strip { grid-template-columns: 1fr; } }
        .mc-kpi-card {
            background: #ffffff;
            border: 1px solid #dbe3ed;
            border-radius: 12px;
            padding: 16px 20px;
            display: flex;
            flex-direction: column;
            justify-content: center;
        }
        .mc-kpi-card.hero {
            background: linear-gradient(135deg, #0f4c81, #1e3a8a);
            border-color: #0f4c81;
            color: #ffffff;
        }
        .mc-kpi-card .kpi-lbl { font-size: 12px; font-weight: 700; text-transform: uppercase; letter-spacing: .03em; color: #64748b; }
        .mc-kpi-card.hero .kpi-lbl { color: rgba(255, 255, 255, 0.85); }
        .mc-kpi-card .kpi-val { font-size: 26px; font-weight: 800; color: #0f172a; margin-top: 6px; font-variant-numeric: tabular-nums; }
        .mc-kpi-card.hero .kpi-val { font-size: 30px; color: #ffffff; }
        .mc-kpi-card .kpi-sub { font-size: 12px; color: #64748b; margin-top: 4px; }
        .mc-kpi-card.hero .kpi-sub { color: rgba(255, 255, 255, 0.85); }

        .mc-comercial-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 14px;
        }
        @media (max-width: 900px) { .mc-comercial-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
        @media (max-width: 520px) { .mc-comercial-grid { grid-template-columns: 1fr; } }
        .mc-comercial-item {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 10px 12px;
        }
        .mc-comercial-item .lbl { font-size: 11px; font-weight: 700; text-transform: uppercase; color: #64748b; margin-bottom: 4px; }
        .mc-comercial-item .val { font-size: 13.5px; font-weight: 700; color: #0f172a; word-break: break-word; }

        .mc-variantes-strip {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 12px;
        }
        @media (max-width: 760px) { .mc-variantes-strip { grid-template-columns: 1fr; } }
        .mc-var-box {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 10px 14px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 10px;
        }
        .mc-var-box .k { font-size: 12.5px; font-weight: 600; color: #475569; }
        .mc-var-box .v { font-size: 13.5px; font-weight: 700; color: #0f172a; text-align: right; }

        .mc-fin-pair {
            display: grid;
            grid-template-columns: minmax(0, 0.9fr) minmax(0, 1.1fr);
            gap: 18px;
            align-items: start;
        }
        @media (max-width: 960px) { .mc-fin-pair { grid-template-columns: 1fr; } }

        .mc-res-stack .mc-card {
            margin-bottom: 0;
            border: 1px solid #dbe3ed;
            border-radius: 12px;
        }
        .mc-res-stack .mc-card-title {
            padding-bottom: 10px;
            border-bottom: 1px solid #eef2f7;
            margin-bottom: 14px;
            font-size: 14px;
            letter-spacing: .01em;
            color: #0f172a;
        }
        .mc-kv-list { list-style: none; margin: 0; padding: 0; }
        .mc-kv-list li {
            display: flex; justify-content: space-between; align-items: center; gap: 12px;
            padding: 8px 2px; border-bottom: 1px solid #f1f5f9; font-size: 13px;
        }
        .mc-kv-list li:last-child { border-bottom: 0; }
        .mc-kv-list .k { color: #475569; }
        .mc-kv-list .v { font-weight: 700; color: #0f172a; text-align: right; font-variant-numeric: tabular-nums; }
        .mc-kv-highlight {
            background: #f0f9ff; border: 1px solid #bae6fd; border-radius: 8px;
            padding: 9px 12px !important; margin-top: 6px; border-bottom: 1px solid #bae6fd !important;
        }
        .mc-kv-highlight-green {
            background: #f0fdf4; border: 1px solid #bbf7d0; border-radius: 8px;
            padding: 9px 12px !important; margin: 6px 0; border-bottom: 1px solid #bbf7d0 !important;
        }
        .mc-save-cta {
            width: 100%; justify-content: center; padding: 12px 18px; font-size: 14px; font-weight: 700;
            background: #15803d !important; border-color: #15803d !important; color: #ffffff !important;
            border-radius: 9px !important;
        }
        .mc-save-cta:hover { background: #166534 !important; border-color: #166534 !important; }
        .mc-cat-res-table { width: 100%; border-collapse: collapse; font-size: 13px; font-variant-numeric: tabular-nums; table-layout: fixed; }
        .mc-cat-res-table th {
            background: #f8fafc; color: #475569; font-weight: 700; font-size: 12px;
            text-transform: uppercase; letter-spacing: .02em; padding: 10px 12px;
            border-bottom: 2px solid #e2e8f0; text-align: left;
        }
        .mc-cat-res-table td { padding: 8px 12px; border-bottom: 1px solid #f1f5f9; color: #1e293b; }
        .mc-cat-res-table tbody tr:hover td { background: #f8fafc; }
        .mc-cat-res-table .num { text-align: right; width: 16%; }
        .mc-cat-res-table .cat-name { font-weight: 500; width: 52%; }
        .mc-muted-note { display: block; font-size: 11px; font-weight: 500; color: #64748b; margin-top: 1px; }
        .mc-alert-box {
            background: #fff7ed; border: 1px solid #fdba74; color: #9a3412; border-radius: 8px;
            padding: 10px 12px; font-size: 12.5px; margin-bottom: 12px;
        }
        .mc-alert-box ul { margin: 4px 0 0; padding-left: 18px; }
        .mc-tab-footer { display: flex; justify-content: space-between; align-items: center; margin-top: 10px; gap: 10px; }

        /* Modales */
        .mc-modal-backdrop {
            position: fixed; inset: 0; background: rgba(15, 23, 42, .55); z-index: 10050;
            display: none; align-items: center; justify-content: center; padding: 16px;
        }
        .mc-modal-backdrop.open { display: flex; }
        .mc-modal {
            background: #fff; border-radius: 12px; width: 100%; max-width: 920px; max-height: 88vh;
            display: flex; flex-direction: column; overflow: hidden;
        }
        .mc-modal-head {
            display: flex; justify-content: space-between; align-items: center; padding: 14px 18px;
            border-bottom: 1px solid #e2e8f0; font-weight: 700; font-size: 15px;
        }
        .mc-modal-body { padding: 16px 18px; overflow-y: auto; }
        .mc-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .mc-table th, .mc-table td { padding: 8px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; }
        .mc-table th { background: #f8fafc; font-weight: 700; color: #475569; }
    </style>
</asp:Content>
<asp:Content ID="McBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="mc-scope" id="mcApp">
        <div class="mc-header">
            <div>
                <h1>Cotizador de Manejo Contable</h1>
                <p>Comercial &rarr; Cotizaciones &rarr; Manejo Contable &middot; Estándares, dependencias automáticas y rentabilidad</p>
            </div>
            <div class="mc-actions">
                <button type="button" class="mc-btn" id="btnAyudaCalculo">¿Cómo se calcula mi cotización?</button>
                <button type="button" class="mc-btn" id="btnNuevaMc">Nueva cotización</button>
                <button type="button" class="mc-btn" id="btnHistorialMc">Historial MC</button>
                <a class="mc-btn" href="<%= ResolveUrl("~/GestionTributaria/RepositorioCotizaciones.aspx") %>">Repositorio general</a>
                <button type="button" class="mc-btn" id="btnAdminMc" style="display:none;">Estándares y costos</button>
            </div>
        </div>

        <div class="mc-banner-warn" id="mcBannerTablas">
            <strong>Base de datos pendiente:</strong> Las tablas del Cotizador de Manejo Contable aún no existen en SQL Server. Puede simular cálculos con los valores del Excel, pero para guardar cotizaciones o editar estándares debe ejecutar los scripts en <code>db/</code>.
        </div>

        <!-- Barra resumen permanente (exclusiva de Manejo Contable) -->
        <div class="mc-live-bar">
            <div class="mc-live-item">
                <div class="lbl">Honorario Manejo Contable</div>
                <div class="val" id="liveHonorario">$0.00</div>
            </div>
            <div class="mc-live-item">
                <div class="lbl">Horas estimadas / mes</div>
                <div class="val" id="liveHoras">0.00 h</div>
            </div>
            <div class="mc-live-item">
                <div class="lbl">Modalidad / Tipo</div>
                <div class="val-sm" id="liveModalidadTipo">Integral &middot; Servicios</div>
            </div>
            <div class="mc-live-item">
                <div class="lbl">Cliente / Periodo</div>
                <div class="val-sm" id="liveClientePeriodo">Sin cliente &middot; -</div>
            </div>
            <div>
                <button type="button" class="mc-btn mc-btn-success" id="btnIrResumen">Ver resumen</button>
            </div>
        </div>

        <!-- Navegación: Flujo Manejo Contable (2 pasos) + Calculadora Independiente -->
        <div class="mc-tabs" role="tablist">
            <button type="button" class="mc-tab-btn active" data-tab="tabManejo">
                <span>1. Manejo Contable</span>
                <span class="mc-tab-pill" id="pillMod">Integral</span>
            </button>
            <button type="button" class="mc-tab-btn" data-tab="tabResumen">
                <span>2. Resumen de Cotización</span>
                <span class="mc-tab-pill" id="pillRes">$0.00</span>
            </button>
            <button type="button" class="mc-tab-btn standalone" data-tab="tabOtrosServicios">
                <span>Calculadora: Otros Servicios Contables</span>
            </button>
        </div>

        <!-- PESTAÑA 1: MANEJO CONTABLE -->
        <div class="mc-tab-panel active" id="tabManejo">
            <div class="mc-card mc-card-z1">
                <div class="mc-card-title">
                    <span><span class="mc-step-badge">1</span>Modalidad del servicio</span>
                    <small style="font-weight:400;color:#64748b;">Al cambiar de modalidad se conservan sus datos ingresados</small>
                </div>
                <div class="mc-modalities">
                    <div class="mc-mod-card active" data-mod="INTEGRAL" id="cardModIntegral">
                        <h3>A. Manejo Contable Integral</h3>
                        <p>NÚMEROS realiza los registros y la gestión operativa contable. El cliente no cuenta con asistente contable propio.</p>
                    </div>
                    <div class="mc-mod-card" data-mod="SUPERVISION" id="cardModSupervision">
                        <h3>B. Manejo Contable con Supervisión</h3>
                        <p>El cliente cuenta con asistente contable propio. NÚMEROS realiza revisión, control, supervisión y gestión especializada.</p>
                    </div>
                </div>
            </div>

            <div class="mc-card mc-card-z2">
                <div class="mc-card-title">
                    <span><span class="mc-step-badge">2</span>Datos generales del cliente</span>
                    <small style="font-weight:400;color:#64748b;">Busque por nombre, razón social o RUC (3+ caracteres)</small>
                </div>
                <div class="mc-client-status" id="clienteEstadoBar">
                    <span id="clienteEstadoTexto"></span>
                    <div style="display:flex;gap:6px;">
                        <button type="button" class="mc-btn mc-btn-sm" id="btnClienteTemporal" style="display:none;">Continuar con una cotización sin registrar al cliente</button>
                        <button type="button" class="mc-btn mc-btn-sm" id="btnCambiarCliente" style="display:none;">Cambiar cliente</button>
                    </div>
                </div>
                <div class="mc-form-grid">
                    <div class="mc-field mc-col-2">
                        <label for="txtCliente">Cliente (Nombre o Razón Social)</label>
                        <div class="mc-predict-wrap">
                            <div class="mc-predict-ghost" id="ghostCliente"></div>
                            <input type="text" id="txtCliente" class="mc-input mc-predict-input" placeholder="Buscar por razón social o RUC..." autocomplete="off" />
                            <div class="mc-predict-list" id="listaClientes"></div>
                        </div>
                    </div>
                    <div class="mc-field">
                        <label for="txtRuc">RUC / Identificación</label>
                        <input type="text" id="txtRuc" class="mc-input" placeholder="RUC del cliente" />
                    </div>
                    <div class="mc-field">
                        <label for="ddlTipoEmpresa">Tipo de empresa</label>
                        <select id="ddlTipoEmpresa" class="mc-select">
                            <option value="SERVICIOS">Servicios (0% recargo)</option>
                            <option value="BIENES">Bienes (+20% recargo)</option>
                        </select>
                    </div>
                    <div class="mc-field">
                        <label for="ddlAgenteRetencion">Agente de retención</label>
                        <select id="ddlAgenteRetencion" class="mc-select">
                            <option value="NO">No (0% recargo)</option>
                            <option value="SI">Sí (+10% recargo)</option>
                        </select>
                    </div>
                    <div class="mc-field">
                        <label>Periodo del servicio (<span id="lblPeriodoSeleccionado" style="color:#0f4c81;"></span>)</label>
                        <div class="mc-period-row">
                            <select id="ddlPeriodoMes" class="mc-select"></select>
                            <select id="ddlPeriodoAnio" class="mc-select"></select>
                        </div>
                    </div>
                    <div class="mc-field">
                        <label for="txtEmpleados">Número de empleados</label>
                        <input type="text" inputmode="numeric" pattern="[0-9]*" id="txtEmpleados" class="mc-num-input rfdSkip" data-min="0" value="0" autocomplete="off" />
                    </div>
                    <div class="mc-field">
                        <label for="txtCuentasBancarias">Cuentas bancarias</label>
                        <input type="text" inputmode="numeric" pattern="[0-9]*" id="txtCuentasBancarias" class="mc-num-input rfdSkip" data-min="0" value="0" autocomplete="off" />
                    </div>
                    <div class="mc-field">
                        <label for="txtSucursales">Número de sucursales</label>
                        <input type="text" inputmode="numeric" pattern="[0-9]*" id="txtSucursales" class="mc-num-input rfdSkip" data-min="0" value="0" autocomplete="off" />
                    </div>
                </div>
            </div>

            <div class="mc-card mc-card-z3">
                <div class="mc-card-title">
                    <span><span class="mc-step-badge">3</span>Operaciones mensuales (<span id="lblModOps">Integral</span>)</span>
                    <span style="font-size:12.5px;color:#0f4c81;font-weight:700;" id="lblResumenHorasTop">0.00 h/mes (0.0 min)</span>
                </div>
                <div class="mc-cat-grid" id="contenedorOperaciones"></div>
            </div>

            <div class="mc-tab-footer">
                <span></span>
                <button type="button" class="mc-btn mc-btn-primary" onclick="activarTab('tabResumen')">Siguiente: Resumen de Cotización &rarr;</button>
            </div>
        </div>

        <!-- CALCULADORA INDEPENDIENTE: OTROS SERVICIOS CONTABLES -->
        <div class="mc-tab-panel" id="tabOtrosServicios">
            <div class="mc-card">
                <div class="mc-card-title" style="margin-bottom:6px;">
                    <span>CALCULADORA DE OTROS SERVICIOS CONTABLES</span>
                    <span class="mc-badge-auto" style="margin:0;">Herramienta informativa independiente</span>
                </div>
                <p style="margin:0 0 12px;font-size:13px;color:#475569;">
                    Tarifario referencial para consulta de honorarios de servicios contables independientes.
                </p>
                <div class="mc-info-banner">
                    Los valores calculados en este apartado son informativos y no se incorporan a las cotizaciones de Manejo Contable.
                </div>

                <!-- 1. ATS -->
                <div class="mc-excel-scroll">
                    <div class="mc-excel-block">
                        <div class="mc-excel-bar">ANEXO TRANSACCIONAL SIMPLIFICADO</div>
                        <div class="mc-excel-period">MENSUAL</div>
                        <div style="padding:0 14px 10px;">
                            <table class="mc-excel-table">
                                <thead>
                                    <tr>
                                        <th>TIPO</th>
                                        <th style="width:180px;text-align:right;">MOVIMIENTOS</th>
                                        <th style="width:160px;text-align:right;">TARIFA</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr>
                                        <td>Movimientos</td>
                                        <td class="mc-excel-input-cell"><input type="text" inputmode="numeric" pattern="[0-9]*" id="calcAtsMov" class="mc-num-input rfdSkip" data-min="0" value="0" autocomplete="off" /></td>
                                        <td class="mc-excel-tarifa-cell" id="calcAtsTarifa">$20.00</td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                        <div class="mc-excel-foot">Movimientos: cantidad de facturas de venta, compra y retenciones.</div>
                    </div>
                </div>

                <!-- 2. REBEFICS -->
                <div class="mc-excel-scroll">
                    <div class="mc-excel-block">
                        <div class="mc-excel-bar">REPORTE DE BENEFICIARIOS FINALES Y DE COMPOSICIÓN SOCIETARIA REBEFICS ANUAL</div>
                        <div class="mc-excel-period">ANUAL · Haga clic en una fila para seleccionar el rango</div>
                        <div style="padding:0 14px 12px;">
                            <input type="hidden" id="calcRebeficsRango" value="" />
                            <table class="mc-excel-table" id="tblRebefics">
                                <thead>
                                    <tr>
                                        <th>TIPO</th>
                                        <th style="width:180px;text-align:right;">MOVIMIENTOS</th>
                                        <th style="width:160px;text-align:right;">TARIFA</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr class="mc-row-clickable" data-reb="1"><td>Socios - Accionistas</td><td style="text-align:right;">1</td><td class="mc-excel-tarifa-cell">$30.00</td></tr>
                                    <tr class="mc-row-clickable" data-reb="2-5"><td>Socios - Accionistas</td><td style="text-align:right;">2-5</td><td class="mc-excel-tarifa-cell">$40.00</td></tr>
                                    <tr class="mc-row-clickable" data-reb="6-10"><td>Socios - Accionistas</td><td style="text-align:right;">6-10</td><td class="mc-excel-tarifa-cell">$80.00</td></tr>
                                    <tr class="mc-row-clickable" data-reb="11-15"><td>Socios - Accionistas</td><td style="text-align:right;">11-15</td><td class="mc-excel-tarifa-cell">$160.00</td></tr>
                                    <tr class="mc-row-clickable" data-reb="16-20"><td>Socios - Accionistas</td><td style="text-align:right;">16-20</td><td class="mc-excel-tarifa-cell">$320.00</td></tr>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </div>

                <!-- 3. RETENCIONES EN LA FUENTE -->
                <div class="mc-excel-scroll">
                    <div class="mc-excel-block">
                        <div class="mc-excel-bar">DECLARACIÓN DE RETENCIONES EN LA FUENTE</div>
                        <div class="mc-excel-period">MENSUAL</div>
                        <div style="padding:0 14px 10px;">
                            <table class="mc-excel-table">
                                <thead>
                                    <tr>
                                        <th>TIPO</th>
                                        <th style="width:180px;text-align:right;">MOVIMIENTOS</th>
                                        <th style="width:160px;text-align:right;">TARIFA</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr>
                                        <td>Movimientos</td>
                                        <td class="mc-excel-input-cell"><input type="text" inputmode="numeric" pattern="[0-9]*" id="calcRetMov" class="mc-num-input rfdSkip" data-min="0" value="0" autocomplete="off" /></td>
                                        <td class="mc-excel-tarifa-cell" id="calcRetTarifa">$20.00</td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                        <div class="mc-excel-foot">Movimientos: cantidad de retenciones. <span id="calcRetAviso" style="color:#b45309;"></span></div>
                    </div>
                </div>

                <!-- 4. ADI -->
                <div class="mc-excel-scroll">
                    <div class="mc-excel-block">
                        <div class="mc-excel-bar">ANEXO DE DIVIDENDOS, UTILIDADES O BENEFICIOS - ADI</div>
                        <div class="mc-excel-period">MENSUAL · Haga clic en una fila para seleccionar el rango</div>
                        <div style="padding:0 14px 12px;">
                            <input type="hidden" id="calcAdiRango" value="0" />
                            <table class="mc-excel-table" id="tblAdi">
                                <thead>
                                    <tr>
                                        <th>TIPO</th>
                                        <th style="width:180px;text-align:right;">MOVIMIENTOS</th>
                                        <th style="width:160px;text-align:right;">TARIFA</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr class="mc-row-clickable mc-row-sel" data-adi="0"><td>Cero</td><td style="text-align:right;">0</td><td class="mc-excel-tarifa-cell">$20.00</td></tr>
                                    <tr class="mc-row-clickable" data-adi="1-5"><td>Socios - Accionistas</td><td style="text-align:right;">1-5</td><td class="mc-excel-tarifa-cell">$40.00</td></tr>
                                    <tr class="mc-row-clickable" data-adi="6-10"><td>Socios - Accionistas</td><td style="text-align:right;">6-10</td><td class="mc-excel-tarifa-cell">$80.00</td></tr>
                                    <tr class="mc-row-clickable" data-adi="11-15"><td>Socios - Accionistas</td><td style="text-align:right;">11-15</td><td class="mc-excel-tarifa-cell">$160.00</td></tr>
                                    <tr class="mc-row-clickable" data-adi="16-20"><td>Socios - Accionistas</td><td style="text-align:right;">16-20</td><td class="mc-excel-tarifa-cell">$320.00</td></tr>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </div>

                <!-- 5. CIERRE DE AÑO CONTABLE -->
                <div class="mc-excel-scroll">
                    <div class="mc-excel-block">
                        <div class="mc-excel-bar">CIERRE DE AÑO CONTABLE</div>
                        <div class="mc-excel-period">PUNTUAL</div>
                        <div style="padding:10px 14px 12px;">
                            <table class="mc-excel-table">
                                <thead>
                                    <tr>
                                        <th>SERVICIOS</th>
                                        <th style="width:160px;text-align:right;">PRECIO</th>
                                        <th>OBSERVACIÓN</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr>
                                        <td>Manejo contable en cero</td>
                                        <td class="mc-excel-tarifa-cell">$150.00</td>
                                        <td>Por cada año</td>
                                    </tr>
                                    <tr>
                                        <td>Manejo contable con movimiento</td>
                                        <td class="mc-excel-tarifa-cell">$200.00</td>
                                        <td>Manejo mensual tarifa de $150 en adelante</td>
                                    </tr>
                                    <tr>
                                        <td>Manejo contable con movimiento (&gt; $200)</td>
                                        <td class="mc-excel-input-cell">
                                            <input type="text" inputmode="numeric" pattern="[0-9]*" id="calcCierreTarifaMensual" class="mc-num-input rfdSkip" data-min="0" value="0" title="Tarifa mensual de referencia" autocomplete="off" />
                                        </td>
                                        <td>La tarifa de cierre corresponde a la misma tarifa del manejo mensual: <strong id="calcCierreTarifa">$0.00</strong></td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </div>

                <!-- 6. MUNICIPIO DE QUITO -->
                <div class="mc-excel-scroll" style="margin-bottom:0;">
                    <div class="mc-excel-block">
                        <div class="mc-excel-bar dark">MUNICIPIO DE QUITO</div>
                        <div class="mc-excel-period">ANUAL</div>
                        <div style="padding:10px 14px 12px;">
                            <table class="mc-excel-table">
                                <thead>
                                    <tr>
                                        <th>SERVICIOS</th>
                                        <th style="width:120px;text-align:right;">AÑOS</th>
                                        <th style="width:150px;text-align:right;">PRECIO</th>
                                        <th>OBSERVACIÓN</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr>
                                        <td>Patente y de 1.5 x mil sobre los activos totales en Quito.</td>
                                        <td class="mc-excel-input-cell"><input type="text" inputmode="numeric" pattern="[0-9]*" id="calcMuniAnios" class="mc-num-input rfdSkip" data-min="0" value="0" autocomplete="off" /></td>
                                        <td class="mc-excel-tarifa-cell" id="calcMuniTarifa">$0.00</td>
                                        <td>Por cada año ($50.00 / año)</td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </div>
            </div>
        </div>

        <!-- PESTAÑA 2: RESUMEN DE COTIZACIÓN (3 NIVELES) -->
        <div class="mc-tab-panel" id="tabResumen">
            <div class="mc-res-stack">
                <!-- NIVEL 1: INDICADORES PRINCIPALES -->
                <div class="mc-kpi-strip">
                    <div class="mc-kpi-card hero">
                        <div class="kpi-lbl">Honorario mensual sugerido</div>
                        <div class="kpi-val" id="resHonorario">$0.00</div>
                        <div class="kpi-sub" id="kpiSubDiag">Tarifa mensual de Manejo Contable</div>
                    </div>
                    <div class="mc-kpi-card">
                        <div class="kpi-lbl">Total de horas mensuales</div>
                        <div class="kpi-val" id="resHoras">0.00 h</div>
                        <div class="kpi-sub" id="kpiSubMinutos">0.0 minutos estimados</div>
                    </div>
                    <div class="mc-kpi-card" id="kpiResCostoOpCard">
                        <div class="kpi-lbl" id="kpiResCostoOpLbl">Costo operativo mensual real</div>
                        <div class="kpi-val" id="kpiResCostoOp">$0.00</div>
                        <div class="kpi-sub" id="kpiResCostoOpSub">Solo perfiles autorizados</div>
                    </div>
                </div>

                <!-- NIVEL 2: INFORMACIÓN COMERCIAL Y VARIANTES -->
                <div class="mc-card">
                    <div class="mc-card-title">
                        <span>Información Comercial y Alcance</span>
                        <span id="resDiagnosticoBadge" class="mc-diag mc-diag-ok" style="margin:0;padding:4px 10px;font-size:11.5px;border-radius:6px;font-weight:700;">Sin calcular</span>
                    </div>
                    <div class="mc-alert-box" id="resAlertasBox" style="display:none;">
                        <strong>Observaciones y alertas del modelo:</strong>
                        <ul id="resAlertasLista"></ul>
                    </div>
                    <div class="mc-comercial-grid">
                        <div class="mc-comercial-item">
                            <div class="lbl">Cliente</div>
                            <div class="val" id="resClienteNombre">Sin seleccionar</div>
                        </div>
                        <div class="mc-comercial-item">
                            <div class="lbl">RUC / Identificación</div>
                            <div class="val" id="resClienteRuc">-</div>
                        </div>
                        <div class="mc-comercial-item">
                            <div class="lbl">Periodo</div>
                            <div class="val" id="resPeriodoTxt">-</div>
                        </div>
                        <div class="mc-comercial-item">
                            <div class="lbl">Modalidad</div>
                            <div class="val" id="resModalidadTxt">Integral</div>
                        </div>
                    </div>
                    <div class="mc-field" style="margin-bottom:14px;">
                        <label for="txtObservaciones">Alcance / Observaciones de la cotización</label>
                        <textarea id="txtObservaciones" class="mc-textarea" rows="3" style="min-height:82px;resize:vertical;" placeholder="Notas comerciales, alcance específico o condiciones..."></textarea>
                    </div>
                    <div class="mc-res-actions" style="display:grid;grid-template-columns:1fr 1fr;gap:12px;">
                        <button type="button" class="mc-btn mc-save-cta" id="btnGuardarMc">
                            Guardar cotización
                        </button>
                        <button type="button" class="mc-btn mc-btn-primary" id="btnDescargarPdfMc" style="width:100%;justify-content:center;padding:12px 18px;font-size:14px;font-weight:700;border-radius:9px;">
                            Descargar PDF
                        </button>
                    </div>
                </div>

                <!-- 3. VARIANTES (bloque compacto horizontal) -->
                <div class="mc-card">
                    <div class="mc-card-title"><span>VARIANTES</span></div>
                    <div class="mc-variantes-strip">
                        <div class="mc-var-box">
                            <span class="k">Tipo de empresa</span>
                            <span class="v" id="resVarTipoEmpresa">Servicios · 0%</span>
                        </div>
                        <div class="mc-var-box">
                            <span class="k">Agente de retención</span>
                            <span class="v" id="resVarAgente">No · 0%</span>
                        </div>
                        <div class="mc-var-box">
                            <span class="k">Número de sucursales</span>
                            <span class="v" id="resVarSucursales">0</span>
                        </div>
                    </div>
                </div>

                <!-- NIVEL 3: INFORMACIÓN FINANCIERA (TABLA ANCHO COMPLETO SIN SCROLL) -->
                <div class="mc-card">
                    <div class="mc-card-title">
                        <span>DISTRIBUCIÓN DEL TIEMPO POR CATEGORÍA</span>
                    </div>
                    <table class="mc-cat-res-table">
                        <thead>
                            <tr>
                                <th class="cat-name">Categoría</th>
                                <th class="num">Horas mensuales</th>
                                <th class="num">% del tiempo total</th>
                                <th class="num mc-col-costo-cat" style="display:none;">Costo asociado ($)</th>
                            </tr>
                        </thead>
                        <tbody id="tbodyCategoriasResumen"></tbody>
                        <tfoot id="tfootCategoriasResumen"></tfoot>
                    </table>
                </div>

                <!-- SECCIONES 1 Y 4 EN PAR EQUILIBRADO -->
                <div class="mc-fin-pair">
                    <div class="mc-card" id="bloqueTiempoCostoOp" style="display:none;">
                        <div class="mc-card-title">
                            <span>TIEMPO Y COSTO OPERATIVO</span>
                            <small style="font-weight:500;color:#64748b;">Solo perfiles autorizados</small>
                        </div>
                        <ul class="mc-kv-list">
                            <li><span class="k">Total horas mensuales requeridas</span><span class="v" id="resSec1Horas">0.00</span></li>
                            <li><span class="k">Costo por hora del colaborador ($)</span><span class="v" id="resCostoHoraLab">$3.49</span></li>
                            <li><span class="k">Costos Fijos y Variables</span><span class="v" id="resCostoHoraFijo">$10.42</span></li>
                            <li class="mc-kv-highlight">
                                <span class="k" style="font-weight:700;color:#0f172a;">Costo operativo mensual real ($)</span>
                                <span class="v" id="resCostoOperativo" style="color:#0f4c81;font-size:16px;">$0.00</span>
                            </li>
                        </ul>
                    </div>

                    <div class="mc-card" id="bloqueRentabilidadInterna" style="display:none;">
                        <div class="mc-card-title">
                            <span>TARIFARIO MANEJO CONTABLE</span>
                            <small style="font-weight:500;color:#64748b;">Solo perfiles autorizados</small>
                        </div>
                        <ul class="mc-kv-list">
                            <li><span class="k">Costo operativo</span><span class="v" id="resSec4CostoOp">$0.00</span></li>
                            <li><span class="k" id="lblSec4RecargoTipo">Recargo por tipo de empresa (Servicios 0%)</span><span class="v" id="resRecargoBienes">$0.00</span></li>
                            <li><span class="k" id="lblSec4RecargoAgente">Recargo por agente de retención (No 0%)</span><span class="v" id="resRecargoRetencion">$0.00</span></li>
                            <li><span class="k">Costo total con recargos</span><span class="v" id="resCostoConRecargos">$0.00</span></li>
                            <li><span class="k">Margen configurado</span><span class="v" id="resMargenObj">30.0%</span></li>
                            <li><span class="k">Ganancia estimada</span><span class="v" id="resGanancia">$0.00</span></li>
                            <li><span class="k">Margen real</span><span class="v" id="resMargenReal">0.0%</span></li>
                            <li><span class="k">Tarifa implícita por hora</span><span class="v" id="resTarifaHora">$0.00</span></li>
                            <li class="mc-kv-highlight-green">
                                <span class="k" style="font-weight:700;color:#166534;">Honorario mensual sugerido</span>
                                <span class="v" id="resSec4Honorario" style="color:#166534;font-size:16px;">$0.00</span>
                            </li>
                            <li><span class="k">Diagnóstico del precio</span><span class="v" id="resSec4Diagnostico">-</span></li>
                        </ul>
                    </div>
                </div>
            </div>
            <div class="mc-tab-footer" style="margin-top:16px;">
                <button type="button" class="mc-btn" onclick="activarTab('tabManejo')">&larr; Volver a Manejo Contable</button>
                <span></span>
            </div>
        </div>
    </div>

    <!-- Modal Ayuda Contextual: ¿Cómo se calcula mi cotización? -->
    <div class="mc-modal-backdrop" id="modalAyuda">
        <div class="mc-modal" style="max-width:680px;">
            <div class="mc-modal-head">
                <span>¿Cómo se calcula mi cotización?</span>
                <button type="button" class="mc-btn" onclick="cerrarModal('modalAyuda')">Cerrar</button>
            </div>
            <div class="mc-modal-body" style="font-size:13.5px;line-height:1.55;">
                <ol style="padding-left:20px;margin:0 0 14px;">
                    <li><strong>Cantidades mensuales:</strong> Ingresas el volumen mensual de operaciones según la modalidad (Integral o Supervisión).</li>
                    <li><strong>Dependencias automáticas:</strong> El sistema sincroniza automáticamente <em>Registro de cobros</em> (= facturas de venta), <em>Registro de pagos</em> (= facturas de compra) y <em>Revisión de retenciones</em> (= revisión de facturas de compra).</li>
                    <li><strong>Tiempos estándar:</strong> Cada cantidad se multiplica por su tiempo estándar en minutos configurado por Contabilidad.</li>
                    <li><strong>Horas mensuales:</strong> Se suman los minutos totales y se dividen para 60.</li>
                    <li><strong>Costo operativo:</strong> Se multiplican las horas mensuales por el costo operativo por hora (laboral + costos fijos/variables).</li>
                    <li><strong>Recargos:</strong> Si la empresa es de <em>Bienes</em> se aplica +20% sobre el costo operativo; si es <em>Agente de retención</em> +10% sobre el costo operativo.</li>
                    <li><strong>Margen de rentabilidad:</strong> Se aplica la fórmula <code>(Costo operativo + Recargos) / (1 - Margen)</code> (margen base 30%).</li>
                    <li><strong>Otros Servicios Contables:</strong> Se consultan en su calculadora independiente y no alteran la cotización de Manejo Contable.</li>
                </ol>
                <div id="ayudaFormulaInterna" style="display:none;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;font-size:12.5px;">
                    <strong>Detalle técnico (perfiles autorizados):</strong><br />
                    Costo hora laboral base ($600): <code>$838.05 / 240 h = $3.491875/h</code><br />
                    Costos fijos y variables: <code>$2,500.00 / 240 h = $10.416667/h</code><br />
                    Margen real = <code>(Honorario - CostoOperativo - Recargos) / Honorario</code>
                </div>
            </div>
        </div>
    </div>

    <!-- Modal Historial -->
    <div class="mc-modal-backdrop" id="modalHistorial">
        <div class="mc-modal">
            <div class="mc-modal-head">
                <span>Historial de Cotizaciones — Manejo Contable</span>
                <button type="button" class="mc-btn" onclick="cerrarModal('modalHistorial')">Cerrar</button>
            </div>
            <div class="mc-modal-body">
                <table class="mc-table">
                    <thead>
                        <tr><th>Número</th><th>Cliente</th><th>Modalidad</th><th>Horas</th><th>Honorario</th><th>Estado</th><th>Fecha</th><th></th></tr>
                    </thead>
                    <tbody id="tbodyHistorial"></tbody>
                </table>
            </div>
        </div>
    </div>

    <!-- Modal Administración de Estándares y Parámetros -->
    <div class="mc-modal-backdrop" id="modalAdmin">
        <div class="mc-modal">
            <div class="mc-modal-head">
                <span>Administración de Estándares y Parámetros</span>
                <button type="button" class="mc-btn" onclick="cerrarModal('modalAdmin')">Cerrar</button>
            </div>
            <div class="mc-modal-body">
                <h4 style="margin:0 0 8px;">Parámetros de costo y rentabilidad</h4>
                <table class="mc-table" style="margin-bottom:18px;">
                    <thead><tr><th>Parámetro</th><th>Valor</th><th>Unidad</th><th></th></tr></thead>
                    <tbody id="tbodyParams"></tbody>
                </table>
                <h4 style="margin:0 0 8px;">Tiempos estándar por operación (minutos)</h4>
                <table class="mc-table">
                    <thead><tr><th>Modalidad</th><th>Operación</th><th>Minutos</th><th>Aprobado</th><th></th></tr></thead>
                    <tbody id="tbodyOpsAdmin"></tbody>
                </table>
            </div>
        </div>
    </div>

    <script>
        (function () {
            var initial = <%= InitialPayloadJson %>;
            var apiBaseUrl = '<%= ResolveUrl("~/GestionTributaria/CotizadorManejoContableApi.ashx") %>';
            var pdfBaseUrl = '<%= ResolveUrl("~/GestionTributaria/CotizadorManejoContablePdf.ashx") %>';
            var consultaIdUrl = '<%= ResolveUrl("~/GestionTributaria/ConsultaIdentificacion.ashx") %>';
            var mesesNombres = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];

            function generarClaveIdempotencia() {
                if (window.crypto && typeof window.crypto.randomUUID === 'function') {
                    return window.crypto.randomUUID();
                }
                return 'mc-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 12);
            }

            var state = {
                tablasInstaladas: !!initial.tablasInstaladas,
                permisos: initial.permisos || {},
                parametros: initial.parametros || [],
                operaciones: initial.operaciones || [],
                serviciosAdicionales: initial.serviciosAdicionales || [],
                modalidad: 'INTEGRAL',
                idCliente: 0,
                esClienteRegistrado: false,
                modoCliente: 'BUSQUEDA',
                ultimoTerminoBuscado: '',
                busquedaSeq: 0,
                idCotizacionActual: null,
                numeroCotizacionActual: '',
                saveRequestKey: generarClaveIdempotencia(),
                guardandoCotizacion: false,
                cotizacionGuardada: false,
                cantidades: {},
                serviciosSel: {},
                clientesSugeridos: [],
                clienteGhostMatch: null,
                calcTimer: null
            };

            function reiniciarOperacionGuardado(forzar) {
                if (forzar || state.cotizacionGuardada) {
                    state.idCotizacionActual = null;
                    state.numeroCotizacionActual = '';
                    state.cotizacionGuardada = false;
                    state.saveRequestKey = generarClaveIdempotencia();
                }
            }

            function money(v) {
                var n = Number(v || 0);
                return '$' + n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
            }

            function callWebMethod(accion, payload, signal) {
                var map = {
                    BuscarClientes: 'buscarClientes',
                    CalcularCotizacion: 'calcular',
                    GuardarCotizacion: 'guardar',
                    ListarHistorial: 'historial',
                    ObtenerCotizacionSnapshot: 'snapshot',
                    ActualizarParametro: 'actualizarParametro',
                    ActualizarEstandarOperacion: 'actualizarEstandar'
                };
                var act = map[accion] || accion;
                return fetch(apiBaseUrl + '?accion=' + encodeURIComponent(act), {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify(payload || {}),
                    signal: signal
                }).then(function (r) {
                    return r.text().then(function (txt) {
                        var data = null;
                        try { data = txt ? JSON.parse(txt) : null; } catch (e) { }
                        if (!r.ok || (data && data.ok === false)) {
                            var msg = (data && (data.mensaje || data.Message)) || ('Error HTTP ' + r.status + ' al comunicarse con el servidor.');
                            throw new Error(msg);
                        }
                        if (!data) throw new Error('Respuesta inválida del servidor.');
                        return data;
                    });
                });
            }

            window.cerrarModal = function (id) {
                document.getElementById(id).classList.remove('open');
            };

            window.activarTab = function (tabId) {
                document.querySelectorAll('.mc-tab-btn').forEach(function (b) {
                    b.classList.toggle('active', b.getAttribute('data-tab') === tabId);
                });
                document.querySelectorAll('.mc-tab-panel').forEach(function (p) {
                    p.classList.toggle('active', p.id === tabId);
                });
                window.scrollTo({ top: 0, behavior: 'smooth' });
            };

            document.querySelectorAll('.mc-tab-btn').forEach(function (btn) {
                btn.addEventListener('click', function () {
                    window.activarTab(btn.getAttribute('data-tab'));
                });
            });
            document.getElementById('btnIrResumen').addEventListener('click', function () {
                window.activarTab('tabResumen');
            });

            // Selector estructurado de Periodo (Mes + Año)
            var ddlMes = document.getElementById('ddlPeriodoMes');
            var ddlAnio = document.getElementById('ddlPeriodoAnio');
            function inicializarPeriodo() {
                var hoy = new Date();
                ddlMes.innerHTML = '';
                mesesNombres.forEach(function (m, i) {
                    var opt = document.createElement('option');
                    opt.value = m;
                    opt.textContent = m;
                    if (i === hoy.getMonth()) opt.selected = true;
                    ddlMes.appendChild(opt);
                });
                ddlAnio.innerHTML = '';
                var anioActual = hoy.getFullYear();
                for (var a = anioActual - 1; a <= anioActual + 4; a++) {
                    var optA = document.createElement('option');
                    optA.value = String(a);
                    optA.textContent = String(a);
                    if (a === anioActual) optA.selected = true;
                    ddlAnio.appendChild(optA);
                }
                actualizarLabelPeriodo();
            }
            function obtenerPeriodoTexto() {
                return ddlMes.value + ' ' + ddlAnio.value;
            }
            function actualizarLabelPeriodo() {
                document.getElementById('lblPeriodoSeleccionado').textContent = obtenerPeriodoTexto();
            }
            ddlMes.addEventListener('change', function () { actualizarLabelPeriodo(); ejecutarCalculo(); });
            ddlAnio.addEventListener('change', function () { actualizarLabelPeriodo(); ejecutarCalculo(); });

            // Dependencias automáticas (LLENAR!C9=C7, LLENAR!C12=C10, LLENAR!C16=C11)
            function sincronizarDependenciasEnUI() {
                var pares = [
                    { origen: 'INT_VTA_EMISION_FACT', destino: 'INT_VTA_REGISTRO_COBROS' },
                    { origen: 'INT_COM_INGRESO_FACT', destino: 'INT_COM_REGISTRO_PAGOS' },
                    { origen: 'SUP_COM_REVISION_FACT', destino: 'SUP_RET_REVISION' }
                ];
                pares.forEach(function (par) {
                    var val = Math.max(0, parseInt(state.cantidades[par.origen] || '0', 10) || 0);
                    state.cantidades[par.destino] = val;
                    var inpDest = document.querySelector('.mc-op-qty[data-op="' + par.destino + '"]');
                    if (inpDest) inpDest.value = val;
                });
            }

            function renderOperaciones() {
                var cont = document.getElementById('contenedorOperaciones');
                cont.innerHTML = '';
                var modTxt = state.modalidad === 'INTEGRAL' ? 'Integral' : 'Supervisión';
                document.getElementById('lblModOps').textContent = modTxt;
                document.getElementById('pillMod').textContent = modTxt;

                sincronizarDependenciasEnUI();

                var ops = state.operaciones.filter(function (o) { return o.Modalidad === state.modalidad; });
                var grupos = {};
                ops.forEach(function (o) {
                    if (!grupos[o.Categoria]) grupos[o.Categoria] = [];
                    grupos[o.Categoria].push(o);
                });

                Object.keys(grupos).forEach(function (cat) {
                    var block = document.createElement('div');
                    block.className = 'mc-cat-block';
                    var head = document.createElement('div');
                    head.className = 'mc-cat-head';
                    head.innerHTML = '<span>' + cat + '</span><span data-cat-hrs="' + cat + '">0.00 h</span>';
                    block.appendChild(head);

                    grupos[cat].forEach(function (op) {
                        var row = document.createElement('div');
                        row.className = 'mc-op-row' + (op.EsAutomatica ? ' auto' : '');
                        var qty = state.cantidades[op.Codigo] || 0;
                        var estTxt = op.TiempoEstandarMin != null ? (op.TiempoEstandarMin + ' min/u') : 'Sin estándar';
                        var badgeAuto = op.EsAutomatica ? '<span class="mc-badge-auto">Automático</span>' : '';
                        var warn = (!op.TieneEstandarAprobado)
                            ? '<span class="mc-badge-warn">Sin estándar</span>'
                            : (op.PendienteAprobacion ? '<span class="mc-badge-warn">Validar Contab.</span>' : '');
                        row.innerHTML =
                            '<div><div class="mc-op-name">' + op.Nombre + badgeAuto + warn + '</div><div class="mc-op-meta">Estándar: ' + estTxt + (op.EsAutomatica ? ' · Calculado automáticamente' : '') + '</div></div>' +
                            '<input type="text" inputmode="numeric" pattern="[0-9]*" autocomplete="off" class="mc-num-input mc-op-qty rfdSkip" data-min="0" data-op="' + op.Codigo + '" value="' + qty + '" ' + (op.EsAutomatica ? 'readonly title="Se calcula automáticamente desde la operación origen"' : '') + ' />' +
                            '<div class="mc-op-hrs" data-op-hrs="' + op.Codigo + '">0.00 h</div>';
                        block.appendChild(row);
                    });
                    cont.appendChild(block);
                });

                cont.querySelectorAll('.mc-op-qty:not([readonly])').forEach(function (inp) {
                    inp.addEventListener('input', function () {
                        var v = Math.max(0, parseInt(inp.value || '0', 10) || 0);
                        state.cantidades[inp.getAttribute('data-op')] = v;
                        sincronizarDependenciasEnUI();
                        programarCalculo();
                    });
                });
            }

            // Calculadora independiente: Otros Servicios Contables (no afecta Manejo Contable)
            function recalcularOtrosServicios() {
                var atsMov = Math.max(0, parseInt(document.getElementById('calcAtsMov').value || '0', 10) || 0);
                var atsTar = atsMov <= 10 ? 20 : ((atsMov - 10) * 0.8) + 20;
                document.getElementById('calcAtsTarifa').textContent = money(atsTar);

                var retMov = Math.max(0, parseInt(document.getElementById('calcRetMov').value || '0', 10) || 0);
                var retTar = Math.max(20, retMov * 0.50);
                document.getElementById('calcRetTarifa').textContent = money(retTar);
                document.getElementById('calcRetAviso').textContent = '';

                var muniAnios = Math.max(0, parseInt(document.getElementById('calcMuniAnios').value || '0', 10) || 0);
                document.getElementById('calcMuniTarifa').textContent = money(muniAnios * 50);

                var inpCierreRef = document.getElementById('calcCierreTarifaMensual');
                var cierreRef = Math.max(0, parseFloat(inpCierreRef.value || '0') || 0);
                document.getElementById('calcCierreTarifa').textContent = money(cierreRef);
            }

            document.querySelectorAll('#tblRebefics tbody tr').forEach(function (tr) {
                tr.addEventListener('click', function () {
                    document.querySelectorAll('#tblRebefics tbody tr').forEach(function (r) { r.classList.remove('mc-row-sel'); });
                    tr.classList.add('mc-row-sel');
                    document.getElementById('calcRebeficsRango').value = tr.getAttribute('data-reb');
                });
            });
            document.querySelectorAll('#tblAdi tbody tr').forEach(function (tr) {
                tr.addEventListener('click', function () {
                    document.querySelectorAll('#tblAdi tbody tr').forEach(function (r) { r.classList.remove('mc-row-sel'); });
                    tr.classList.add('mc-row-sel');
                    document.getElementById('calcAdiRango').value = tr.getAttribute('data-adi');
                });
            });

            ['calcAtsMov', 'calcRetMov', 'calcMuniAnios', 'calcCierreTarifaMensual'].forEach(function (id) {
                var el = document.getElementById(id);
                el.addEventListener('input', recalcularOtrosServicios);
                el.addEventListener('change', recalcularOtrosServicios);
            });

            function construirSolicitud() {
                sincronizarDependenciasEnUI();
                var ops = [];
                Object.keys(state.cantidades).forEach(function (cod) {
                    ops.push({ CodigoOperacion: cod, CantidadMensual: state.cantidades[cod] || 0 });
                });
                return {
                    IdCotizacion: state.idCotizacionActual || null,
                    ClaveIdempotencia: state.saveRequestKey,
                    IdCliente: state.esClienteRegistrado ? (state.idCliente || 0) : 0,
                    EsClienteRegistrado: !!state.esClienteRegistrado,
                    NombreCliente: document.getElementById('txtCliente').value.trim(),
                    Ruc: document.getElementById('txtRuc').value.trim(),
                    Modalidad: state.modalidad,
                    TipoEmpresa: document.getElementById('ddlTipoEmpresa').value,
                    EsAgenteRetencion: document.getElementById('ddlAgenteRetencion').value === 'SI',
                    NumeroEmpleados: parseInt(document.getElementById('txtEmpleados').value || '0', 10) || 0,
                    NumeroCuentasBancarias: parseInt(document.getElementById('txtCuentasBancarias').value || '0', 10) || 0,
                    NumeroSucursales: Math.max(0, parseInt(document.getElementById('txtSucursales').value || '0', 10) || 0),
                    PeriodoCotizacion: obtenerPeriodoTexto(),
                    Observaciones: document.getElementById('txtObservaciones').value.trim(),
                    Operaciones: ops,
                    ServiciosAdicionales: []
                };
            }

            function programarCalculo() {
                reiniciarOperacionGuardado(false);
                clearTimeout(state.calcTimer);
                state.calcTimer = setTimeout(ejecutarCalculo, 180);
            }

            function ejecutarCalculo() {
                var sol = construirSolicitud();
                document.getElementById('resClienteNombre').textContent = sol.NombreCliente || 'Sin seleccionar';
                document.getElementById('resClienteRuc').textContent = sol.Ruc || '-';
                document.getElementById('resPeriodoTxt').textContent = sol.PeriodoCotizacion || '-';
                document.getElementById('resModalidadTxt').textContent = sol.Modalidad === 'INTEGRAL' ? 'Integral' : 'Supervisión';
                document.getElementById('liveClientePeriodo').textContent = (sol.NombreCliente || 'Sin cliente') + ' · ' + sol.PeriodoCotizacion;

                callWebMethod('CalcularCotizacion', { solicitud: sol }).then(function (resp) {
                    if (!resp || !resp.ok) return;
                    pintarResultado(resp.resultado);
                }).catch(function () { });
            }

            function pintarResultado(r) {
                if (!r) return;
                document.getElementById('liveHonorario').textContent = money(r.HonorarioMensualSugerido);
                document.getElementById('liveHoras').textContent = Number(r.TotalHoras || 0).toFixed(2) + ' h';
                document.getElementById('liveModalidadTipo').textContent = (r.Modalidad === 'INTEGRAL' ? 'Integral' : 'Supervisión') + ' · ' + (r.TipoEmpresa === 'BIENES' ? 'Bienes' : 'Servicios');
                document.getElementById('pillRes').textContent = money(r.HonorarioMensualSugerido);

                document.getElementById('resHonorario').textContent = money(r.HonorarioMensualSugerido);
                document.getElementById('resHoras').textContent = Number(r.TotalHoras || 0).toFixed(2) + ' h';
                document.getElementById('kpiSubMinutos').textContent = Number(r.TotalMinutos || 0).toFixed(1) + ' minutos estimados';
                document.getElementById('lblResumenHorasTop').textContent = Number(r.TotalHoras || 0).toFixed(2) + ' h/mes (' + Number(r.TotalMinutos || 0).toFixed(1) + ' min)';

                var diagEl = document.getElementById('resDiagnosticoBadge');
                var diagTxt = r.DiagnosticoPrecio || 'Calculado';
                diagEl.textContent = diagTxt;
                var esBad = diagTxt.indexOf('INSUFICIENTE') >= 0;
                var esWarn = diagTxt.indexOf('BAJO') >= 0 || diagTxt.indexOf('SIN OPERACIONES') >= 0;
                diagEl.className = 'mc-diag ' + (esBad ? 'mc-diag-bad' : (esWarn ? 'mc-diag-warn' : 'mc-diag-ok'));

                document.getElementById('resVarTipoEmpresa').textContent = (r.TipoEmpresa === 'BIENES' ? 'Bienes · 20%' : 'Servicios · 0%');
                document.getElementById('resVarAgente').textContent = (r.EsAgenteRetencion ? 'Sí · 10%' : 'No · 0%');
                document.getElementById('resVarSucursales').innerHTML = (r.NumeroSucursales != null ? r.NumeroSucursales : 0) + '<span class="mc-muted-note">Dato informativo (sin impacto en fórmula)</span>';

                var catHoras = {};
                (r.Operaciones || []).forEach(function (op) {
                    var elHrs = document.querySelector('[data-op-hrs="' + op.CodigoOperacion + '"]');
                    if (elHrs) elHrs.textContent = Number(op.HorasTotales || 0).toFixed(2) + ' h';
                    if (op.EsAutomatica) {
                        var elInp = document.querySelector('.mc-op-qty[data-op="' + op.CodigoOperacion + '"]');
                        if (elInp) elInp.value = op.CantidadMensual;
                    }
                    catHoras[op.Categoria] = (catHoras[op.Categoria] || 0) + Number(op.HorasTotales || 0);
                });
                Object.keys(catHoras).forEach(function (cat) {
                    var el = document.querySelector('[data-cat-hrs="' + cat + '"]');
                    if (el) el.textContent = catHoras[cat].toFixed(2) + ' h';
                });

                var tieneInterno = typeof r.CostoOperativo !== 'undefined';
                document.querySelectorAll('.mc-col-costo-cat').forEach(function (el) { el.style.display = tieneInterno ? '' : 'none'; });

                var tbCat = document.getElementById('tbodyCategoriasResumen');
                var tfCat = document.getElementById('tfootCategoriasResumen');
                tbCat.innerHTML = '';
                tfCat.innerHTML = '';
                var sumHrsCat = 0, sumPctCat = 0, sumCostoCat = 0;
                (r.Categorias || []).forEach(function (c) {
                    sumHrsCat += Number(c.HorasMensuales || 0);
                    sumPctCat += Number(c.PorcentajeTiempo || 0);
                    sumCostoCat += Number(c.CostoAsociado || 0);
                    var tr = document.createElement('tr');
                    tr.innerHTML =
                        '<td class="cat-name">' + c.Categoria + '</td>' +
                        '<td class="num">' + Number(c.HorasMensuales || 0).toFixed(2) + ' h</td>' +
                        '<td class="num">' + (r.TotalHoras > 0 ? Number(c.PorcentajeTiempo || 0).toFixed(1) + '%' : '0.0%') + '</td>' +
                        (tieneInterno ? '<td class="num">' + money(c.CostoAsociado) + '</td>' : '');
                    tbCat.appendChild(tr);
                });
                tfCat.innerHTML =
                    '<tr style="font-weight:700;background:#f1f5f9;border-top:2px solid #cbd5e1;">' +
                    '<td>TOTAL</td>' +
                    '<td class="num">' + Number(r.TotalHoras || sumHrsCat).toFixed(2) + ' h</td>' +
                    '<td class="num">' + (r.TotalHoras > 0 ? '100.0%' : '0.0%') + '</td>' +
                    (tieneInterno ? '<td class="num">' + money(r.CostoOperativo) + '</td>' : '') +
                    '</tr>';

                var alertasBox = document.getElementById('resAlertasBox');
                var alertasUl = document.getElementById('resAlertasLista');
                alertasUl.innerHTML = '';
                if (r.Alertas && r.Alertas.length) {
                    r.Alertas.forEach(function (a) {
                        var li = document.createElement('li');
                        li.textContent = a;
                        alertasUl.appendChild(li);
                    });
                    alertasBox.style.display = 'block';
                } else {
                    alertasBox.style.display = 'none';
                }

                var bloqueTiempo = document.getElementById('bloqueTiempoCostoOp');
                var bloqueInt = document.getElementById('bloqueRentabilidadInterna');
                if (tieneInterno) {
                    bloqueTiempo.style.display = 'block';
                    bloqueInt.style.display = 'block';
                    document.getElementById('ayudaFormulaInterna').style.display = 'block';

                    document.getElementById('kpiResCostoOpLbl').textContent = 'Costo operativo mensual real';
                    document.getElementById('kpiResCostoOp').textContent = money(r.CostoOperativo);
                    document.getElementById('kpiResCostoOpSub').textContent = 'Margen real: ' + (Number(r.MargenReal || 0) * 100).toFixed(1) + '%';

                    document.getElementById('resSec1Horas').textContent = Number(r.TotalHoras || 0).toFixed(2);
                    document.getElementById('resCostoHoraLab').textContent = money(r.CostoHoraLaboral);
                    document.getElementById('resCostoHoraFijo').textContent = money(r.CostoHoraFijoVariable);
                    document.getElementById('resCostoOperativo').textContent = money(r.CostoOperativo);

                    document.getElementById('resSec4CostoOp').textContent = money(r.CostoOperativo);
                    document.getElementById('lblSec4RecargoTipo').textContent = 'Recargo por tipo de empresa (' + (r.TipoEmpresa === 'BIENES' ? 'Bienes 20%' : 'Servicios 0%') + ')';
                    document.getElementById('lblSec4RecargoAgente').textContent = 'Recargo por agente de retención (' + (r.EsAgenteRetencion ? 'Sí 10%' : 'No 0%') + ')';
                    document.getElementById('resRecargoBienes').textContent = money(r.RecargoBienes);
                    document.getElementById('resRecargoRetencion').textContent = money(r.RecargoRetencion);
                    document.getElementById('resCostoConRecargos').textContent = money(Number(r.CostoOperativo || 0) + Number(r.TotalRecargos || 0));
                    document.getElementById('resMargenObj').textContent = (Number(r.MargenObjetivo || 0) * 100).toFixed(1) + '%';
                    document.getElementById('resSec4Honorario').textContent = money(r.HonorarioMensualSugerido);
                    document.getElementById('resGanancia').textContent = money(r.GananciaEstimada);
                    document.getElementById('resMargenReal').textContent = (Number(r.MargenReal || 0) * 100).toFixed(1) + '%';
                    document.getElementById('resTarifaHora').textContent = money(r.TarifaImplicitaHora);
                    document.getElementById('resSec4Diagnostico').textContent = diagTxt;
                } else {
                    bloqueTiempo.style.display = 'none';
                    bloqueInt.style.display = 'none';
                    document.getElementById('ayudaFormulaInterna').style.display = 'none';
                    document.getElementById('kpiResCostoOpLbl').textContent = 'Diagnóstico comercial';
                    document.getElementById('kpiResCostoOp').textContent = r.Modalidad === 'INTEGRAL' ? 'Integral' : 'Supervisión';
                    document.getElementById('kpiResCostoOpSub').textContent = diagTxt;
                }
            }

            // Búsqueda y selección de clientes
            var txtCliente = document.getElementById('txtCliente');
            var txtRuc = document.getElementById('txtRuc');
            var ghostCliente = document.getElementById('ghostCliente');
            var listaClientes = document.getElementById('listaClientes');
            var clienteEstadoBar = document.getElementById('clienteEstadoBar');
            var clienteEstadoTexto = document.getElementById('clienteEstadoTexto');
            var btnClienteTemporal = document.getElementById('btnClienteTemporal');
            var btnCambiarCliente = document.getElementById('btnCambiarCliente');
            var buscarTimer = null;
            var busquedaAbort = null;
            var indiceActivo = -1;

            function actualizarEstadoClienteUI(tipo, mensaje) {
                clienteEstadoBar.className = 'mc-client-status' + (tipo ? ' ' + tipo : '');
                clienteEstadoTexto.textContent = mensaje || '';
                btnClienteTemporal.style.display = (tipo === 'notfound') ? 'inline-flex' : 'none';
                btnCambiarCliente.style.display = (tipo === 'registered' || tipo === 'temporal') ? 'inline-flex' : 'none';
                txtCliente.readOnly = (state.modoCliente === 'REGISTRADO');
            }

            function limpiarSeleccionCliente(limpiarTexto) {
                if (busquedaAbort) { try { busquedaAbort.abort(); } catch (e) { } busquedaAbort = null; }
                state.idCliente = 0;
                state.esClienteRegistrado = false;
                state.modoCliente = 'BUSQUEDA';
                state.clienteGhostMatch = null;
                state.clientesSugeridos = [];
                state.ultimoTerminoBuscado = '';
                indiceActivo = -1;
                ghostCliente.textContent = '';
                listaClientes.style.display = 'none';
                txtCliente.readOnly = false;
                if (limpiarTexto) {
                    txtCliente.value = '';
                    txtRuc.value = '';
                }
                document.getElementById('ddlAgenteRetencion').value = 'NO';
                document.getElementById('txtEmpleados').value = '0';
                actualizarEstadoClienteUI('', '');
                ejecutarCalculo();
            }

            function seleccionarCliente(c) {
                state.idCliente = c.CodCliente;
                state.esClienteRegistrado = true;
                state.modoCliente = 'REGISTRADO';
                txtCliente.value = c.NombreRazonSocial;
                ghostCliente.textContent = '';
                state.clienteGhostMatch = null;
                indiceActivo = -1;
                listaClientes.style.display = 'none';
                txtRuc.value = c.NumeroIdentificacion || '';
                document.getElementById('ddlAgenteRetencion').value = c.EsAgenteRetencion ? 'SI' : 'NO';
                document.getElementById('txtEmpleados').value = c.NumeroEmpleados > 0 ? c.NumeroEmpleados : 0;
                actualizarEstadoClienteUI('registered', 'Cliente registrado en NÚMEROS (#' + c.CodCliente + ' · RUC: ' + (c.NumeroIdentificacion || 'N/D') + ').');
                ejecutarCalculo();
            }

            function renderizarCoincidencias(arr, textoOriginal) {
                var vistos = {};
                var unicos = [];
                arr.forEach(function (c) {
                    if (!vistos[c.CodCliente]) {
                        vistos[c.CodCliente] = true;
                        unicos.push(c);
                    }
                });
                state.clientesSugeridos = unicos;
                indiceActivo = -1;
                listaClientes.innerHTML = '';

                if (unicos.length > 0) {
                    if (unicos.length === 1 && unicos[0].NombreRazonSocial.toLowerCase().indexOf(textoOriginal.toLowerCase()) === 0) {
                        state.clienteGhostMatch = unicos[0];
                        ghostCliente.textContent = textoOriginal + unicos[0].NombreRazonSocial.substring(textoOriginal.length);
                    }
                    unicos.forEach(function (c, idx) {
                        var extras = ['RUC: ' + (c.NumeroIdentificacion || 'N/D')];
                        if (c.Correo) extras.push(c.Correo);
                        if (c.Telefono) extras.push('Tel: ' + c.Telefono);
                        if (c.ActividadEconomica) extras.push(c.ActividadEconomica);
                        var item = document.createElement('div');
                        item.className = 'mc-predict-item';
                        item.setAttribute('data-idx', idx);
                        item.innerHTML =
                            '<div class="mc-predict-item-top"><strong>' + c.NombreRazonSocial + '</strong><span class="mc-badge-reg">Cliente registrado</span></div>' +
                            '<small>' + extras.join(' · ') + '</small>';
                        item.addEventListener('click', function () { seleccionarCliente(c); });
                        listaClientes.appendChild(item);
                    });
                    listaClientes.style.display = 'block';
                    actualizarEstadoClienteUI('found', 'Se encontraron ' + unicos.length + ' cliente(s) registrado(s). Seleccione una coincidencia.');
                } else {
                    listaClientes.style.display = 'none';
                    actualizarEstadoClienteUI('notfound', 'No encontramos clientes registrados con estos datos.');
                }
            }

            function ejecutarBusquedaClientes(textoRaw) {
                var q = (textoRaw || '').trim();
                ghostCliente.textContent = '';
                state.clienteGhostMatch = null;
                clearTimeout(buscarTimer);

                if (state.modoCliente !== 'BUSQUEDA') { programarCalculo(); return; }
                if (q.length < 3) {
                    if (busquedaAbort) { try { busquedaAbort.abort(); } catch (e) { } busquedaAbort = null; }
                    state.ultimoTerminoBuscado = '';
                    state.clientesSugeridos = [];
                    listaClientes.style.display = 'none';
                    actualizarEstadoClienteUI('', '');
                    programarCalculo();
                    return;
                }
                if (q === state.ultimoTerminoBuscado) { programarCalculo(); return; }

                buscarTimer = setTimeout(function () {
                    if (busquedaAbort) { try { busquedaAbort.abort(); } catch (e) { } }
                    busquedaAbort = typeof AbortController !== 'undefined' ? new AbortController() : null;
                    var seq = ++state.busquedaSeq;
                    state.ultimoTerminoBuscado = q;
                    actualizarEstadoClienteUI('searching', 'Buscando clientes registrados...');

                    callWebMethod('BuscarClientes', { termino: q }, busquedaAbort ? busquedaAbort.signal : undefined)
                        .then(function (resp) {
                            if (seq !== state.busquedaSeq || state.modoCliente !== 'BUSQUEDA') return;
                            var arr = (resp && resp.clientes) || [];
                            if (arr.length > 0) {
                                renderizarCoincidencias(arr, textoRaw);
                                return;
                            }
                            // Si no existe en CRM y es cédula (10) o RUC (13), reutilizar ConsultaIdentificacion.ashx
                            if (/^(?:\d{10}|\d{13})$/.test(q)) {
                                consultarContribuyenteExterno(q, seq);
                            } else {
                                renderizarCoincidencias([], textoRaw);
                            }
                        })
                        .catch(function (err) {
                            if (err && err.name === 'AbortError') return;
                            if (seq !== state.busquedaSeq) return;
                            state.ultimoTerminoBuscado = '';
                            listaClientes.style.display = 'none';
                            actualizarEstadoClienteUI('error', 'Error de comunicación con el servidor: ' + (err && err.message ? err.message : 'No se pudo consultar clientes.'));
                        });
                }, 280);
                programarCalculo();
            }

            function consultarContribuyenteExterno(identificacion, seq) {
                actualizarEstadoClienteUI('searching', 'No encontrado en CRM. Consultando identificación en SRI / Registro Civil...');
                fetch(consultaIdUrl + '?identificacion=' + encodeURIComponent(identificacion), {
                    method: 'GET',
                    signal: busquedaAbort ? busquedaAbort.signal : undefined
                }).then(function (r) {
                    return r.text().then(function (txt) {
                        var data = null;
                        try { data = txt ? JSON.parse(txt) : null; } catch (e) { }
                        return { ok: r.ok, status: r.status, data: data };
                    });
                }).then(function (res) {
                    if (seq !== state.busquedaSeq || state.modoCliente !== 'BUSQUEDA') return;
                    if (!res.ok) {
                        state.ultimoTerminoBuscado = '';
                        var errMsg = (res.data && res.data.Mensaje) || ('No se pudo consultar la identificación (HTTP ' + res.status + ').');
                        listaClientes.style.display = 'none';
                        actualizarEstadoClienteUI('error', errMsg);
                        btnClienteTemporal.style.display = 'inline-flex';
                        return;
                    }
                    var nombre = res.data && res.data.Nombre ? res.data.Nombre.trim() : '';
                    if (nombre) {
                        state.idCliente = 0;
                        state.esClienteRegistrado = false;
                        state.modoCliente = 'TEMPORAL';
                        txtCliente.value = nombre;
                        txtRuc.value = identificacion;
                        listaClientes.style.display = 'none';
                        actualizarEstadoClienteUI('temporal', 'Contribuyente encontrado en consulta externa (no registrado en CRM; se guardará solo en esta cotización).');
                        ejecutarCalculo();
                    } else {
                        listaClientes.style.display = 'none';
                        actualizarEstadoClienteUI('notfound', 'No se encontró información para la identificación ingresada. Puede corregir el dato o continuar manualmente.');
                    }
                }).catch(function (err) {
                    if (err && err.name === 'AbortError') return;
                    if (seq !== state.busquedaSeq) return;
                    state.ultimoTerminoBuscado = '';
                    listaClientes.style.display = 'none';
                    actualizarEstadoClienteUI('error', 'No se pudo conectar con el servicio de consulta de contribuyentes.');
                    btnClienteTemporal.style.display = 'inline-flex';
                });
            }

            btnClienteTemporal.addEventListener('click', function () {
                state.idCliente = 0;
                state.esClienteRegistrado = false;
                state.modoCliente = 'TEMPORAL';
                ghostCliente.textContent = '';
                listaClientes.style.display = 'none';
                actualizarEstadoClienteUI('temporal', 'Continuando con cotización sin registrar cliente (datos temporales exclusivos de esta cotización).');
                txtRuc.focus();
                ejecutarCalculo();
            });

            btnCambiarCliente.addEventListener('click', function () {
                limpiarSeleccionCliente(true);
                txtCliente.focus();
            });

            txtCliente.addEventListener('input', function () {
                if (state.modoCliente === 'REGISTRADO') return;
                if (state.modoCliente === 'TEMPORAL') { programarCalculo(); return; }
                ejecutarBusquedaClientes(txtCliente.value);
            });

            txtRuc.addEventListener('input', function () {
                if (state.modoCliente === 'REGISTRADO') { limpiarSeleccionCliente(false); return; }
                if (state.modoCliente === 'BUSQUEDA') ejecutarBusquedaClientes(txtRuc.value);
            });

            function actualizarItemActivo() {
                var items = listaClientes.querySelectorAll('.mc-predict-item');
                items.forEach(function (el, idx) { el.classList.toggle('active', idx === indiceActivo); });
                if (indiceActivo >= 0 && items[indiceActivo]) items[indiceActivo].scrollIntoView({ block: 'nearest' });
            }

            txtCliente.addEventListener('keydown', function (e) {
                var abierto = listaClientes.style.display === 'block' && state.clientesSugeridos.length > 0;
                if (e.key === 'ArrowDown' && abierto) {
                    e.preventDefault();
                    indiceActivo = Math.min(state.clientesSugeridos.length - 1, indiceActivo + 1);
                    actualizarItemActivo();
                } else if (e.key === 'ArrowUp' && abierto) {
                    e.preventDefault();
                    indiceActivo = Math.max(0, indiceActivo - 1);
                    actualizarItemActivo();
                } else if (e.key === 'Enter' && abierto) {
                    e.preventDefault();
                    if (indiceActivo >= 0) seleccionarCliente(state.clientesSugeridos[indiceActivo]);
                } else if (e.key === 'Escape' && abierto) {
                    e.preventDefault();
                    listaClientes.style.display = 'none';
                    indiceActivo = -1;
                } else if (e.key === 'Tab' && !e.shiftKey && state.modoCliente === 'BUSQUEDA' && abierto) {
                    e.preventDefault();
                    var idxTab = indiceActivo >= 0 ? indiceActivo : 0;
                    seleccionarCliente(state.clientesSugeridos[idxTab]);
                } else if (e.key === 'Tab' && !e.shiftKey && state.modoCliente === 'BUSQUEDA' && state.clienteGhostMatch) {
                    e.preventDefault();
                    seleccionarCliente(state.clienteGhostMatch);
                }
            });

            document.addEventListener('click', function (e) {
                if (!e.target.closest('.mc-predict-wrap')) listaClientes.style.display = 'none';
            });

            // Modalidad y campos generales
            var paresComunes = [
                ['INT_CTL_CONC_BANCARIA', 'SUP_CTL_CONC_BANCARIA'],
                ['INT_CTL_CONC_TARJETAS', 'SUP_CTL_CONC_TARJETAS'],
                ['INT_CTL_PROCESO_NOMINA', 'SUP_CTL_PROCESO_NOMINA'],
                ['INT_TRI_DECLARACIONES', 'SUP_TRI_DECLARACIONES'],
                ['INT_GES_REUNION_MENSUAL', 'SUP_GES_REUNION_MENSUAL'],
                ['INT_CTL_ELAB_BALANCES', 'SUP_CTL_ELAB_BALANCES'],
                ['INT_CTL_LIQ_VIAJES', 'SUP_CTL_LIQ_VIAJES'],
                ['INT_CTL_ORDENES_PAGO', 'SUP_CTL_ORDENES_PAGO'],
                ['INT_CTL_DEPRECIACION_AF', 'SUP_CTL_DEPRECIACION_AF'],
                ['INT_CTL_CAJA_CHICA', 'SUP_CTL_CAJA_CHICA']
            ];

            document.querySelectorAll('.mc-mod-card').forEach(function (card) {
                card.addEventListener('click', function () {
                    var modAnterior = state.modalidad;
                    var modNueva = card.getAttribute('data-mod');
                    if (modAnterior !== modNueva) {
                        paresComunes.forEach(function (par) {
                            var src = modAnterior === 'INTEGRAL' ? par[0] : par[1];
                            var dst = modNueva === 'INTEGRAL' ? par[0] : par[1];
                            if (typeof state.cantidades[src] !== 'undefined') {
                                state.cantidades[dst] = state.cantidades[src];
                            }
                        });
                    }
                    document.querySelectorAll('.mc-mod-card').forEach(function (c) { c.classList.remove('active'); });
                    card.classList.add('active');
                    state.modalidad = modNueva;
                    renderOperaciones();
                    ejecutarCalculo();
                });
            });

            ['ddlTipoEmpresa', 'ddlAgenteRetencion', 'txtEmpleados', 'txtCuentasBancarias', 'txtSucursales'].forEach(function (id) {
                var el = document.getElementById(id);
                el.addEventListener('change', ejecutarCalculo);
                el.addEventListener('input', programarCalculo);
            });

            document.getElementById('btnAyudaCalculo').addEventListener('click', function () {
                document.getElementById('modalAyuda').classList.add('open');
            });

            document.getElementById('btnNuevaMc').addEventListener('click', function () {
                state.cantidades = {};
                state.serviciosSel = {};
                reiniciarOperacionGuardado(true);
                document.getElementById('txtCuentasBancarias').value = '0';
                document.getElementById('txtSucursales').value = '0';
                document.getElementById('txtObservaciones').value = '';
                inicializarPeriodo();
                limpiarSeleccionCliente(true);
                renderOperaciones();
                ejecutarCalculo();
                window.activarTab('tabManejo');
            });

            document.getElementById('btnGuardarMc').addEventListener('click', function () {
                if (state.guardandoCotizacion) return;

                var sol = construirSolicitud();
                if (!sol.NombreCliente) {
                    Swal.fire({ icon: 'warning', title: 'Cliente requerido', text: 'Busque y seleccione un cliente registrado, o elija continuar sin registrar al cliente.' });
                    return;
                }
                if (!sol.EsClienteRegistrado && state.modoCliente !== 'TEMPORAL') {
                    Swal.fire({ icon: 'warning', title: 'Confirme el cliente', text: 'Seleccione un cliente de la lista o presione "Continuar con una cotización sin registrar al cliente".' });
                    return;
                }
                if (!sol.EsClienteRegistrado && (!sol.Ruc || sol.Ruc.length < 10)) {
                    Swal.fire({ icon: 'warning', title: 'RUC o identificación requerida', text: 'Ingrese un RUC o identificación válida (mínimo 10 caracteres) para la cotización temporal.' });
                    return;
                }

                var btnGuardar = document.getElementById('btnGuardarMc');
                var textoOriginal = btnGuardar.textContent;
                state.guardandoCotizacion = true;
                btnGuardar.disabled = true;
                btnGuardar.textContent = 'Guardando cotización...';

                callWebMethod('GuardarCotizacion', { solicitud: sol }).then(function (resp) {
                    if (resp && resp.ok && resp.cotizacion) {
                        state.idCotizacionActual = resp.cotizacion.Id || null;
                        state.numeroCotizacionActual = resp.cotizacion.NumCotizacion || '';
                        state.cotizacionGuardada = true;
                        Swal.fire({
                            icon: 'success',
                            title: 'Cotización guardada',
                            text: 'Número: ' + resp.cotizacion.NumCotizacion + ' · Honorario: ' + money(resp.cotizacion.HonorarioMensualSugerido)
                        });
                    } else {
                        throw new Error((resp && resp.mensaje) ? resp.mensaje : 'No se recibió confirmación del guardado.');
                    }
                }).catch(function (err) {
                    Swal.fire({ icon: 'error', title: 'No se pudo guardar', text: err.message });
                }).finally(function () {
                    state.guardandoCotizacion = false;
                    btnGuardar.disabled = false;
                    btnGuardar.textContent = textoOriginal;
                });
            });

            document.getElementById('btnDescargarPdfMc').addEventListener('click', function () {
                var sol = construirSolicitud();
                if (!sol.NombreCliente) {
                    Swal.fire({ icon: 'warning', title: 'Cliente requerido', text: 'Seleccione o ingrese un cliente antes de descargar el PDF.' });
                    return;
                }
                var btn = document.getElementById('btnDescargarPdfMc');
                var textoOrig = btn.textContent;
                btn.disabled = true;
                btn.textContent = 'Generando PDF...';

                fetch(pdfBaseUrl, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ solicitud: sol, numeroCotizacion: state.numeroCotizacionActual || '' })
                }).then(function (r) {
                    if (!r.ok) {
                        return r.text().then(function (msg) { throw new Error(msg || ('Error HTTP ' + r.status)); });
                    }
                    var disp = r.headers.get('Content-Disposition') || '';
                    var match = /filename="?([^";]+)"?/i.exec(disp);
                    var filename = match ? match[1] : 'Cotizacion_ManejoContable.pdf';
                    return r.blob().then(function (blob) { return { blob: blob, filename: filename }; });
                }).then(function (res) {
                    var url = URL.createObjectURL(res.blob);
                    var a = document.createElement('a');
                    a.href = url;
                    a.download = res.filename;
                    document.body.appendChild(a);
                    a.click();
                    document.body.removeChild(a);
                    setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
                }).catch(function (err) {
                    Swal.fire({ icon: 'error', title: 'No se pudo generar el PDF', text: err.message });
                }).finally(function () {
                    btn.disabled = false;
                    btn.textContent = textoOrig;
                });
            });

            document.getElementById('btnHistorialMc').addEventListener('click', function () {
                callWebMethod('ListarHistorial', {}).then(function (resp) {
                    var tbody = document.getElementById('tbodyHistorial');
                    tbody.innerHTML = '';
                    ((resp && resp.historial) || []).forEach(function (h) {
                        var tr = document.createElement('tr');
                        tr.innerHTML =
                            '<td><strong>' + h.NumCotizacion + '</strong></td>' +
                            '<td>' + h.NombreCliente + '</td>' +
                            '<td>' + h.Modalidad + '</td>' +
                            '<td>' + Number(h.TotalHoras).toFixed(2) + ' h</td>' +
                            '<td>' + money(h.HonorarioMensualSugerido) + '</td>' +
                            '<td>' + h.Estado + '</td>' +
                            '<td>' + new Date(parseInt((h.FechaRegistro || '').replace(/[^0-9]/g, ''), 10) || Date.now()).toLocaleDateString() + '</td>' +
                            '<td><button type="button" class="mc-btn mc-btn-sm" data-load-id="' + h.Id + '">Cargar</button></td>';
                        tbody.appendChild(tr);
                    });
                    tbody.querySelectorAll('[data-load-id]').forEach(function (btn) {
                        btn.addEventListener('click', function () {
                            cargarSnapshot(parseInt(btn.getAttribute('data-load-id'), 10));
                            cerrarModal('modalHistorial');
                        });
                    });
                    document.getElementById('modalHistorial').classList.add('open');
                }).catch(function (err) {
                    Swal.fire({ icon: 'error', title: 'Error', text: err.message });
                });
            });

            function cargarSnapshot(id) {
                callWebMethod('ObtenerCotizacionSnapshot', { idCotizacion: id }).then(function (resp) {
                    if (!resp || !resp.ok) return;
                    state.numeroCotizacionActual = (resp.solicitud && resp.solicitud.IdCotizacion) ? ('MC-' + resp.solicitud.IdCotizacion) : '';
                    aplicarSnapshot(resp.solicitud, resp.resultado);
                });
            }

            function aplicarPeriodoDesdeTexto(periodo) {
                if (!periodo) return;
                var partes = periodo.trim().split(/\s+/);
                if (partes.length >= 2) {
                    var mes = partes[0];
                    var anio = partes[partes.length - 1];
                    if (Array.from(ddlMes.options).some(function (o) { return o.value.toLowerCase() === mes.toLowerCase(); })) {
                        ddlMes.value = Array.from(ddlMes.options).find(function (o) { return o.value.toLowerCase() === mes.toLowerCase(); }).value;
                    }
                    if (!Array.from(ddlAnio.options).some(function (o) { return o.value === anio; })) {
                        var opt = document.createElement('option');
                        opt.value = anio; opt.textContent = anio;
                        ddlAnio.appendChild(opt);
                    }
                    ddlAnio.value = anio;
                    actualizarLabelPeriodo();
                }
            }

            function aplicarSnapshot(sol, res) {
                if (!sol) return;
                state.idCliente = sol.IdCliente || 0;
                state.esClienteRegistrado = !!sol.EsClienteRegistrado || (state.idCliente > 0);
                state.modoCliente = state.esClienteRegistrado ? 'REGISTRADO' : 'TEMPORAL';
                state.modalidad = sol.Modalidad || 'INTEGRAL';
                document.querySelectorAll('.mc-mod-card').forEach(function (c) {
                    c.classList.toggle('active', c.getAttribute('data-mod') === state.modalidad);
                });
                txtCliente.value = sol.NombreCliente || '';
                txtRuc.value = sol.Ruc || '';
                document.getElementById('ddlTipoEmpresa').value = sol.TipoEmpresa || 'SERVICIOS';
                document.getElementById('ddlAgenteRetencion').value = sol.EsAgenteRetencion ? 'SI' : 'NO';
                document.getElementById('txtEmpleados').value = sol.NumeroEmpleados || 0;
                document.getElementById('txtCuentasBancarias').value = sol.NumeroCuentasBancarias || 0;
                document.getElementById('txtSucursales').value = sol.NumeroSucursales != null ? sol.NumeroSucursales : 0;
                aplicarPeriodoDesdeTexto(sol.PeriodoCotizacion);
                document.getElementById('txtObservaciones').value = sol.Observaciones || '';
                if (state.esClienteRegistrado) {
                    actualizarEstadoClienteUI('registered', 'Cliente registrado en NÚMEROS (#' + state.idCliente + ' · RUC: ' + (sol.Ruc || 'N/D') + ').');
                } else {
                    actualizarEstadoClienteUI('temporal', 'Cotización histórica sin registro de cliente (datos temporales).');
                }

                state.cantidades = {};
                (sol.Operaciones || []).forEach(function (o) { state.cantidades[o.CodigoOperacion] = o.CantidadMensual; });
                state.serviciosSel = {};
                (sol.ServiciosAdicionales || []).forEach(function (s) {
                    state.serviciosSel[s.CodigoServicio] = { seleccionado: true, param: s.ParametroEntrada || '', cantidad: s.Cantidad || 1 };
                });

                renderOperaciones();
                if (res) pintarResultado(res);
                window.activarTab('tabResumen');
            }

            // Admin modal
            if (state.permisos.PuedeAdministrarEstandares || state.permisos.PuedeModificarCostos || state.permisos.PuedeModificarMargenes) {
                var btnAdmin = document.getElementById('btnAdminMc');
                btnAdmin.style.display = 'inline-flex';
                btnAdmin.addEventListener('click', function () {
                    var tbP = document.getElementById('tbodyParams');
                    tbP.innerHTML = '';
                    state.parametros.forEach(function (p) {
                        var tr = document.createElement('tr');
                        tr.innerHTML = '<td>' + p.Nombre + '</td>' +
                            '<td><input type="number" step="0.0001" class="mc-input" data-par-val="' + p.Codigo + '" value="' + p.ValorDecimal + '" /></td>' +
                            '<td>' + p.Unidad + '</td>' +
                            '<td><button type="button" class="mc-btn mc-btn-sm" data-save-par="' + p.Codigo + '">Guardar</button></td>';
                        tbP.appendChild(tr);
                    });
                    tbP.querySelectorAll('[data-save-par]').forEach(function (b) {
                        b.addEventListener('click', function () {
                            var cod = b.getAttribute('data-save-par');
                            var val = parseFloat(tbP.querySelector('[data-par-val="' + cod + '"]').value || '0');
                            callWebMethod('ActualizarParametro', { codigo: cod, valor: val }).then(function (r) {
                                state.parametros = r.parametros;
                                Swal.fire({ icon: 'success', text: 'Parámetro actualizado', timer: 1400, showConfirmButton: false });
                                ejecutarCalculo();
                            }).catch(function (e) { Swal.fire({ icon: 'error', text: e.message }); });
                        });
                    });

                    var tbO = document.getElementById('tbodyOpsAdmin');
                    tbO.innerHTML = '';
                    state.operaciones.forEach(function (o) {
                        var tr = document.createElement('tr');
                        tr.innerHTML = '<td>' + o.Modalidad + '</td><td>' + o.Nombre + '</td>' +
                            '<td><input type="number" step="0.5" class="mc-input" data-op-min="' + o.Codigo + '" value="' + (o.TiempoEstandarMin != null ? o.TiempoEstandarMin : '') + '" /></td>' +
                            '<td><input type="checkbox" data-op-ap="' + o.Codigo + '" ' + (o.TieneEstandarAprobado ? 'checked' : '') + ' /></td>' +
                            '<td><button type="button" class="mc-btn mc-btn-sm" data-save-op="' + o.Codigo + '">Guardar</button></td>';
                        tbO.appendChild(tr);
                    });
                    tbO.querySelectorAll('[data-save-op]').forEach(function (b) {
                        b.addEventListener('click', function () {
                            var cod = b.getAttribute('data-save-op');
                            var raw = tbO.querySelector('[data-op-min="' + cod + '"]').value;
                            var min = raw === '' ? null : parseFloat(raw);
                            var ap = tbO.querySelector('[data-op-ap="' + cod + '"]').checked;
                            callWebMethod('ActualizarEstandarOperacion', { codigoOperacion: cod, tiempoMin: min, aprobado: ap }).then(function (r) {
                                state.operaciones = r.operaciones;
                                renderOperaciones();
                                ejecutarCalculo();
                                Swal.fire({ icon: 'success', text: 'Estándar actualizado', timer: 1400, showConfirmButton: false });
                            }).catch(function (e) { Swal.fire({ icon: 'error', text: e.message }); });
                        });
                    });

                    document.getElementById('modalAdmin').classList.add('open');
                });
            }

            if (!state.tablasInstaladas) document.getElementById('mcBannerTablas').style.display = 'block';
            if (!state.permisos.PuedeCrear) document.getElementById('btnGuardarMc').style.display = 'none';

            // Componente numérico nativo reutilizable (input[type="text"][inputmode="numeric"])
            var mcAppEl = document.getElementById('mcApp');
            var justFocusedNum = null;

            function sanitizarNumerico(el, permitirVacio) {
                var soloDigitos = (el.value || '').replace(/[^0-9]/g, '');
                if (soloDigitos !== el.value) el.value = soloDigitos;
                if (!permitirVacio && el.value === '') {
                    el.value = el.getAttribute('data-min') || '0';
                }
            }

            mcAppEl.addEventListener('input', function (e) {
                if (e.target && e.target.classList && e.target.classList.contains('mc-num-input') && !e.target.readOnly) {
                    sanitizarNumerico(e.target, true);
                }
            }, true);

            mcAppEl.addEventListener('focusin', function (e) {
                if (e.target && e.target.classList && e.target.classList.contains('mc-num-input') && !e.target.readOnly) {
                    justFocusedNum = e.target;
                    try { e.target.select(); } catch (err) { }
                }
            });

            mcAppEl.addEventListener('focusout', function (e) {
                if (e.target && e.target.classList && e.target.classList.contains('mc-num-input') && !e.target.readOnly) {
                    sanitizarNumerico(e.target, false);
                }
            });

            mcAppEl.addEventListener('mouseup', function (e) {
                if (justFocusedNum && e.target === justFocusedNum) {
                    justFocusedNum = null;
                    e.preventDefault();
                } else {
                    justFocusedNum = null;
                }
            });

            inicializarPeriodo();
            renderOperaciones();
            recalcularOtrosServicios();
            if (initial.snapshotSolicitud) {
                aplicarSnapshot(initial.snapshotSolicitud, initial.snapshotResultado);
            } else {
                ejecutarCalculo();
            }
        })();
    </script>
</asp:Content>
