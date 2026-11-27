<%@ Page Language="C#" AutoEventWireup="true" MasterPageFile="~/Site.Master" CodeBehind="AsistenciaAdmin.aspx.cs" Inherits="AspxMvc.rrhh.AsistenciaAdmin" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <style>
        body.rrhh-fullwidth-page .app-sidebar,
        body.rrhh-fullwidth-page .app-sidebar-toggle {
            display: none !important;
        }

        body.rrhh-fullwidth-page .app-workspace {
            display: block !important;
        }

        body.rrhh-fullwidth-page .app-main-panel {
            width: 100% !important;
            max-width: none !important;
            margin: 0 !important;
        }

        .admin-shell {
            display: grid;
            grid-template-columns: 284px minmax(0, 1fr);
            grid-template-rows: max-content 1fr;
            align-items: start;
            gap: 18px;
            padding-bottom: 18px;
        }

        .admin-hero {
            grid-column: 2;
            position: relative;
            overflow: hidden;
            border: 1px solid #d8e6f0;
            border-radius: 24px;
            padding: 28px 30px;
            background:
                radial-gradient(circle at top right, rgba(14, 102, 135, 0.18), transparent 28%),
                radial-gradient(circle at bottom left, rgba(22, 163, 74, 0.14), transparent 24%),
                linear-gradient(135deg, #fbfdff 0%, #eef8fb 52%, #ffffff 100%);
            box-shadow: 0 16px 34px rgba(15, 23, 42, 0.07);
        }

        .admin-hero h1 {
            margin: 0 0 8px 0;
            color: #0f3a4b;
            font-size: 2rem;
            font-weight: 900;
            letter-spacing: -.03em;
        }

        .admin-hero p {
            margin: 0;
            max-width: 820px;
            color: #516273;
            font-size: .95rem;
            line-height: 1.55;
        }

        .admin-modules {
            grid-column: 1;
            grid-row: 1 / span 2;
            position: sticky;
            top: 18px;
            display: flex;
            flex-direction: column;
            gap: 10px;
            min-height: 0;
            max-height: calc(100vh - 36px);
            padding: 16px 14px 22px;
            border: 1px solid #d8e6f0;
            border-radius: 24px;
            background: linear-gradient(180deg, #0f2f44 0%, #123a52 55%, #0f2537 100%);
            box-shadow: 0 18px 36px rgba(15, 23, 42, 0.18);
            align-self: start;
            overflow-y: auto;
            overflow-x: visible;
            z-index: 25;
        }

        .module-dropdown {
            position: relative;
        }

        .admin-modules-title {
            color: #f8fafc;
            font-size: 1.1rem;
            font-weight: 900;
            letter-spacing: -.02em;
        }

        .admin-modules-subtitle {
            margin-top: -4px;
            margin-bottom: 8px;
            color: rgba(226, 232, 240, 0.78);
            font-size: .78rem;
            line-height: 1.45;
        }

        .module-trigger,
        .module-direct {
            width: 100%;
            display: flex;
            align-items: center;
            justify-content: flex-start;
            gap: 8px;
            min-height: 52px;
            padding: 0 16px;
            border: 1px solid rgba(148, 163, 184, 0.22);
            border-radius: 16px;
            background: rgba(255, 255, 255, 0.07);
            color: #f8fafc;
            font-size: .84rem;
            font-weight: 900;
            text-align: left;
            box-shadow: none;
            cursor: pointer;
            transition: transform .18s ease, border-color .18s ease, box-shadow .18s ease, background .18s ease;
        }

        .module-trigger:hover,
        .module-direct:hover,
        .module-trigger.active,
        .module-direct.active {
            transform: translateY(-1px);
            border-color: rgba(125, 211, 252, 0.4);
            background: linear-gradient(90deg, rgba(37, 99, 235, 0.96) 0%, rgba(14, 165, 233, 0.88) 100%);
            box-shadow: 0 12px 24px rgba(8, 47, 73, 0.28);
        }

        .module-menu {
            position: fixed;
            top: 0;
            left: 0;
            display: none;
            padding: 12px;
            border: 1px solid rgba(203, 213, 225, 0.18);
            border-radius: 18px;
            background: rgba(248, 250, 252, 0.96);
            box-shadow: 0 18px 34px rgba(15, 23, 42, 0.22), inset 0 1px 0 rgba(255, 255, 255, 0.65);
            width: 340px;
            max-height: min(72vh, 560px);
            overflow-y: auto;
            z-index: 120;
        }

        .module-menu.open {
            display: block;
        }

        .module-menu-group + .module-menu-group {
            margin-top: 12px;
            padding-top: 12px;
            border-top: 1px solid #edf2f7;
        }

        .module-menu-title {
            display: block;
            margin-bottom: 8px;
            color: #64748b;
            font-size: .72rem;
            font-weight: 900;
            letter-spacing: .08em;
            text-transform: uppercase;
        }

        .module-menu-link {
            width: 100%;
            display: block;
            padding: 9px 10px;
            border: 0;
            border-radius: 10px;
            background: transparent;
            color: #0f172a;
            font-size: .84rem;
            font-weight: 700;
            text-align: left;
            cursor: pointer;
            transition: background .15s ease, color .15s ease;
        }

        .module-menu-link:hover {
            background: #edf8fc;
            color: #0e6687;
        }

        .module-menu-link.disabled {
            color: #94a3b8;
            cursor: default;
            pointer-events: none;
        }

        .admin-section {
            display: none;
            flex-direction: column;
            gap: 18px;
            grid-column: 2;
        }

        .admin-grid {
            display: grid;
            grid-template-columns: repeat(12, minmax(0, 1fr));
            gap: 18px;
        }

        .admin-card {
            background: #ffffff;
            border: 1px solid #dbe7f0;
            border-radius: 22px;
            padding: 22px;
            box-shadow: 0 14px 30px rgba(15, 23, 42, 0.06);
        }

        .span-12 { grid-column: span 12; }
        .span-8 { grid-column: span 8; }
        .span-7 { grid-column: span 7; }
        .span-6 { grid-column: span 6; }
        .span-5 { grid-column: span 5; }
        .span-4 { grid-column: span 4; }
        .span-3 { grid-column: span 3; }
        .span-2 { grid-column: span 2; }

        .card-header {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 14px;
            margin-bottom: 16px;
        }

        .card-header h3,
        .card-header h2 {
            margin: 0;
            color: #142c39;
            font-size: 1rem;
            font-weight: 900;
        }

        .card-header p {
            margin: 6px 0 0 0;
            color: #64748b;
            font-size: .82rem;
            line-height: 1.45;
        }

        .kpi-grid {
            display: grid;
            grid-template-columns: repeat(5, minmax(0, 1fr));
            gap: 14px;
        }

        .kpi-card {
            position: relative;
            overflow: hidden;
            min-height: 120px;
            border: 1px solid #dce8ef;
            border-radius: 18px;
            padding: 18px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbfd 100%);
        }

        .kpi-card::after {
            content: "";
            position: absolute;
            inset: auto -22px -28px auto;
            width: 84px;
            height: 84px;
            border-radius: 50%;
            background: rgba(14, 102, 135, 0.08);
        }

        .kpi-label {
            display: block;
            color: #64748b;
            font-size: .77rem;
            font-weight: 900;
            text-transform: uppercase;
            letter-spacing: .05em;
        }

        .kpi-value {
            display: block;
            margin-top: 10px;
            color: #0f172a;
            font-size: 1.9rem;
            font-weight: 900;
            letter-spacing: -.03em;
        }

        .kpi-help {
            display: block;
            margin-top: 6px;
            color: #64748b;
            font-size: .8rem;
            line-height: 1.4;
        }

        .chart-wrap {
            position: relative;
            min-height: 280px;
        }

        .chart-wrap.small {
            min-height: 210px;
        }

        .stats-list {
            display: grid;
            gap: 10px;
        }

        .stats-item {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 10px 14px;
            border: 1px solid #e6edf3;
            border-radius: 14px;
            background: #fbfdff;
            color: #334155;
            font-size: .85rem;
        }

        .stats-item strong {
            color: #0f172a;
            font-size: .95rem;
        }

        .toolbar {
            display: flex;
            align-items: end;
            justify-content: space-between;
            gap: 14px;
            flex-wrap: wrap;
            margin-bottom: 16px;
        }

        .toolbar-group {
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
        }

        .field {
            display: flex;
            flex-direction: column;
            gap: 6px;
            min-width: 180px;
        }

        .field label,
        .label-like {
            color: #64748b;
            font-size: .78rem;
            font-weight: 900;
        }

        .form-control,
        .admin-textarea,
        select,
        input[type="text"],
        input[type="email"],
        input[type="date"],
        input[type="time"],
        input[type="number"] {
            width: 100%;
            min-height: 42px;
            padding: 9px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 12px;
            background: #ffffff;
            color: #0f172a;
            font-size: .88rem;
            outline: 0;
            box-sizing: border-box;
            transition: border-color .18s ease, box-shadow .18s ease;
        }

        .admin-textarea {
            min-height: 110px;
            resize: vertical;
        }

        .form-control:focus,
        .admin-textarea:focus,
        select:focus,
        input:focus,
        textarea:focus {
            border-color: #0e6687;
            box-shadow: 0 0 0 3px rgba(14, 102, 135, 0.12);
        }

        .btn-primary-soft,
        .btn-action {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 8px;
            min-height: 40px;
            padding: 0 16px;
            border: 1px solid #0e6687;
            border-radius: 12px;
            background: #0e6687;
            color: #ffffff;
            font-size: .84rem;
            font-weight: 900;
            text-decoration: none;
            cursor: pointer;
            transition: transform .18s ease, box-shadow .18s ease, background .18s ease;
        }

        .btn-primary-soft:hover,
        .btn-action:hover {
            transform: translateY(-1px);
            background: #0c5873;
            color: #ffffff;
        }

        .btn-action.btn-reject {
            border-color: #ef4444;
            background: #ffffff;
            color: #ef4444;
        }

        .btn-action.btn-reject:hover {
            background: #fff4f4;
            color: #dc2626;
        }

        .btn-action.btn-approve {
            border-color: #2563eb;
            background: #ffffff;
            color: #1d4ed8;
        }

        .btn-action.btn-approve:hover {
            background: #eff6ff;
            color: #1d4ed8;
        }

        .table-wrap {
            overflow-x: auto;
        }

        .admin-table,
        .rrhh-table {
            width: 100%;
            border-collapse: collapse;
            font-size: .84rem;
        }

        .admin-table th,
        .rrhh-table th {
            padding: 12px 14px;
            background: #f8fafc;
            border-bottom: 1px solid #dfe7ee;
            color: #475569;
            font-size: .76rem;
            font-weight: 900;
            text-transform: uppercase;
            letter-spacing: .05em;
            text-align: left;
        }

        .admin-table td,
        .rrhh-table td {
            padding: 13px 14px;
            border-bottom: 1px solid #edf2f7;
            color: #0f172a;
            vertical-align: middle;
        }

        .admin-table tr:hover td,
        .rrhh-table tr:hover td {
            background: #fbfdff;
        }

        .empty-box,
        .rrhh-empty {
            padding: 18px;
            border: 1px dashed #cbd5e1;
            border-radius: 14px;
            background: #fbfdff;
            color: #64748b;
            font-size: .84rem;
        }

        .summary-panel {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 14px;
        }

        .summary-block {
            padding: 14px 16px;
            border: 1px solid #e4edf3;
            border-radius: 16px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbfd 100%);
        }

        .summary-block .small-label {
            display: block;
            color: #64748b;
            font-size: .75rem;
            font-weight: 900;
            text-transform: uppercase;
        }

        .summary-block .big-value {
            display: block;
            margin-top: 8px;
            color: #0f172a;
            font-size: 1.2rem;
            font-weight: 900;
        }

        .summary-block .muted-copy {
            display: block;
            margin-top: 4px;
            color: #64748b;
            font-size: .8rem;
        }

        .sheet-box {
            padding: 16px;
            border: 1px solid #e2e8f0;
            border-radius: 18px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbfd 100%);
        }

        .sheet-box + .sheet-box {
            margin-top: 14px;
        }

        .sheet-box h4 {
            margin: 0 0 12px 0;
            color: #123244;
            font-size: .92rem;
            font-weight: 900;
        }

        .sheet-box .admin-grid {
            align-items: start;
            grid-auto-flow: row dense;
        }

        @media (max-width: 1550px) {
            .sheet-box .span-4,
            .sheet-box .span-6 {
                grid-column: span 12 !important;
            }
        }

        .sheet-box .field {
            min-width: 0;
        }

        .sheet-box .field label {
            min-height: 34px;
            display: flex;
            align-items: flex-end;
            line-height: 1.25;
            word-break: break-word;
        }

        .sheet-inline-check {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            min-height: 42px;
            padding: 0 12px;
            border: 1px solid #dbe7f0;
            border-radius: 12px;
            background: #fbfdff;
            color: #334155;
            font-size: .84rem;
            font-weight: 700;
        }

        .sheet-inline-check input {
            width: auto;
            min-height: 0;
            margin: 0;
            padding: 0;
            box-shadow: none;
        }

        .sheet-box .sheet-inline-check {
            width: 100%;
            min-height: 42px;
            justify-content: flex-start;
            box-sizing: border-box;
        }

        .vestimenta-users-field {
            width: 100%;
            min-width: 0;
        }

        .vestimenta-users-tools {
            display: flex;
            gap: 10px;
            flex-wrap: wrap;
            margin-bottom: 10px;
        }

        #sec-vestimenta button.btn-action,
        #sec-vestimenta button.btn-primary-soft,
        #sec-vestimenta .vestimenta-users-tools button {
            background: #1D4ED8 !important;
            border-color: #1D4ED8 !important;
            color: #ffffff !important;
            background-image: none !important;
        }

        #sec-vestimenta button.btn-action:hover,
        #sec-vestimenta button.btn-primary-soft:hover,
        #sec-vestimenta .vestimenta-users-tools button:hover {
            background: #1E40AF !important;
            border-color: #1E40AF !important;
        }

        .vestimenta-users-panel {
            width: 100%;
            max-height: 260px;
            overflow-y: auto;
            padding: 12px;
            border: 1px solid #dbe7f0;
            border-radius: 16px;
            background: #fbfdff;
            box-sizing: border-box;
        }

        .vestimenta-users-list {
            display: block;
            width: 100%;
        }

        .vestimenta-users-list table {
            width: 100%;
            table-layout: fixed;
            border-collapse: separate;
            border-spacing: 8px;
        }

        .vestimenta-users-list td {
            width: 20%;
            min-width: 0;
            vertical-align: top;
        }

        .vestimenta-users-list input[type="checkbox"] {
            margin-right: 8px;
        }

        .vestimenta-users-list label {
            display: inline-flex;
            align-items: center;
            width: 100%;
            min-height: 40px;
            padding: 8px 12px;
            border: 1px solid transparent;
            border-radius: 12px;
            color: #334155;
            font-size: .82rem;
            font-weight: 700;
            line-height: 1.35;
            box-sizing: border-box;
            transition: background-color .18s ease, border-color .18s ease, color .18s ease;
        }

        .vestimenta-users-list input[type="checkbox"]:checked + label {
            background: #e8f3f8;
            border-color: #bfd8e6;
            color: #1e3a4a;
        }

        .vestimenta-users-help {
            margin: 10px 0 0 0;
            color: #64748b;
            font-size: .78rem;
            line-height: 1.4;
        }

        .richtext {
            display: grid;
            gap: 14px;
        }

        .rich-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 12px;
        }

        .rich-item {
            padding: 12px 14px;
            border: 1px solid #e6edf3;
            border-radius: 14px;
            background: #fbfdff;
        }

        .rich-item span {
            display: block;
        }

        .rich-item .name {
            color: #64748b;
            font-size: .73rem;
            font-weight: 900;
            text-transform: uppercase;
        }

        .rich-item .value {
            margin-top: 6px;
            color: #0f172a;
            font-size: .9rem;
            font-weight: 700;
            line-height: 1.45;
        }

        .calendar-box {
            display: inline-block;
            border: 1px solid #dbe7f0;
            border-radius: 16px;
            padding: 12px;
            background: #f8fbfd;
        }

        .selected-dates {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            margin-top: 14px;
        }

        .selected-chip {
            display: inline-flex;
            align-items: center;
            padding: 6px 10px;
            border-radius: 999px;
            background: #e0f2fe;
            color: #0f172a;
            font-size: .78rem;
            font-weight: 700;
        }

        .rrhh-date-selected a {
            background: #0e6687 !important;
            border-color: #0e6687 !important;
            color: #ffffff !important;
        }

        .horarios-subtabs {
            display: flex;
            flex-wrap: wrap;
            gap: 10px;
            margin-bottom: 6px;
        }

        .horarios-subtabs button {
            min-height: 40px;
            padding: 0 14px;
            border: 1px solid #d4e3ec;
            border-radius: 12px;
            background: #ffffff;
            color: #334155;
            font-size: .82rem;
            font-weight: 900;
            cursor: pointer;
        }

        .horarios-subtabs button.active,
        .horarios-subtabs button:hover {
            border-color: #0e6687;
            background: #edf8fc;
            color: #0e6687;
        }

        .horarios-pane {
            display: none;
        }

        .note-box {
            padding: 14px 16px;
            border-left: 4px solid #0e6687;
            border-radius: 14px;
            background: #f8fbfd;
            color: #475569;
            font-size: .84rem;
            line-height: 1.55;
        }

        .muted-note {
            margin: 0 0 12px;
            color: #64748b;
            font-size: .88rem;
            line-height: 1.45;
        }

        #modalRechazar .rrhh-modal-body > p.muted-note:first-of-type {
            display: none;
        }

        .quick-actions {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 10px;
        }

        .personal-quick-view {
            display: none;
        }

        .rrhh-pager {
            padding: 16px 8px 4px;
            text-align: right;
        }

        .rrhh-pager a,
        .rrhh-pager span {
            display: inline-block;
            min-width: 34px;
            padding: 7px 10px;
            margin-left: 6px;
            border-radius: 10px;
            border: 1px solid #dbe7f0;
            text-decoration: none;
            color: #334155;
            background: #ffffff;
        }

        .rrhh-modal {
            display: none;
            position: fixed;
            inset: 0;
            z-index: 60;
            background: rgba(15, 23, 42, 0.42);
            align-items: center;
            justify-content: center;
            padding: 18px;
        }

        .rrhh-modal-content {
            width: min(520px, 100%);
            border-radius: 18px;
            overflow: hidden;
            background: #ffffff;
            box-shadow: 0 24px 52px rgba(15, 23, 42, 0.18);
        }

        .rrhh-modal-header,
        .rrhh-modal-footer {
            padding: 16px 20px;
            background: #f8fafc;
            border-bottom: 1px solid #e5edf3;
        }

        .rrhh-modal-footer {
            border-top: 1px solid #e5edf3;
            border-bottom: 0;
            display: flex;
            justify-content: flex-end;
            gap: 10px;
        }

        .rrhh-modal-header h3 {
            margin: 0;
            color: #142c39;
            font-size: 1rem;
            font-weight: 900;
        }

        .rrhh-modal-body {
            padding: 18px 20px;
            display: grid;
            gap: 12px;
        }

        .rrhh-close {
            float: right;
            color: #64748b;
            font-size: 1.2rem;
            cursor: pointer;
        }

        /* Compact Premium Overrides */
        .summary-panel.compact-panel {
            grid-template-columns: repeat(auto-fit, minmax(130px, 1fr));
            gap: 10px;
        }

        .summary-block.compact-block {
            padding: 10px 12px;
            border-radius: 12px;
            background: linear-gradient(135deg, rgba(255,255,255,0.95) 0%, rgba(248,251,253,0.95) 100%);
            border: 1px solid rgba(220, 232, 239, 0.8);
            box-shadow: 0 4px 10px rgba(15, 23, 42, 0.03);
            transition: transform .18s ease, box-shadow .18s ease, border-color .18s ease;
        }

        .summary-block.compact-block:hover {
            transform: translateY(-2px);
            box-shadow: 0 8px 16px rgba(15, 23, 42, 0.06);
            border-color: rgba(14, 102, 135, 0.3);
        }

        .summary-block.compact-block .small-label {
            font-size: .72rem;
            color: #64748b;
        }

        .summary-block.compact-block .big-value {
            margin-top: 4px;
            font-size: 1.15rem;
            color: #0f172a;
        }

        .stats-list.compact-list {
            gap: 8px;
        }

        .stats-item.compact-item {
            padding: 8px 12px;
            border-radius: 10px;
            font-size: .8rem;
            background: linear-gradient(90deg, #fbfdff 0%, #f4f8fb 100%);
            border: 1px solid #e2edf5;
            transition: transform .18s ease, border-color .18s ease;
        }

        .stats-item.compact-item:hover {
            transform: translateX(3px);
            border-color: rgba(20, 184, 166, 0.3);
        }
        
        .admin-card {
            padding: 20px;
            border-radius: 20px;
            box-shadow: 0 10px 30px rgba(15, 23, 42, 0.05);
            background: rgba(255, 255, 255, 0.97);
            backdrop-filter: blur(12px);
            border: 1px solid rgba(219, 231, 240, 0.8);
            transition: box-shadow .2s ease;
        }
        
        .admin-card:hover {
            box-shadow: 0 14px 40px rgba(15, 23, 42, 0.08);
        }


        /* Ficha personal: diseño compacto, legible y por colores */
        .ficha-section .admin-grid.ficha-layout {
            gap: 14px;
        }

        .ficha-selector-card {
            padding: 18px 20px;
            background:
                radial-gradient(circle at top right, rgba(14, 102, 135, 0.12), transparent 24%),
                linear-gradient(135deg, #ffffff 0%, #f5fbfd 100%);
        }

        .ficha-selector-card .card-header,
        .ficha-editor-card .card-header {
            margin-bottom: 12px;
        }

        .ficha-section-tag {
            display: inline-flex;
            align-items: center;
            min-height: 24px;
            margin-top: 8px;
            padding: 0 10px;
            border-radius: 999px;
            background: #e0f2fe;
            color: #0e6687;
            font-size: .72rem;
            font-weight: 900;
            letter-spacing: .02em;
        }

        .ficha-toolbar {
            margin-bottom: 0;
            align-items: center;
        }

        .ficha-toolbar .toolbar-group {
            width: 100%;
        }

        .ficha-user-field {
            width: min(520px, 100%);
            min-width: 260px;
        }

        .ficha-user-field select {
            min-height: 40px;
            font-weight: 800;
            background: #ffffff;
        }

        .ficha-editor-card {
            padding: 18px;
            overflow: hidden;
        }

        .ficha-editor-card > .card-header {
            padding: 2px 2px 10px;
            border-bottom: 1px solid #edf2f7;
        }

        .ficha-form-shell {
            display: grid;
            gap: 12px;
        }

        .ficha-form-grid {
            display: grid;
            grid-template-columns: repeat(12, minmax(0, 1fr));
            gap: 12px;
            align-items: start;
        }

        .ficha-card {
            position: relative;
            overflow: hidden;
            padding: 16px;
            border-radius: 18px;
            border: 1px solid transparent;
            box-shadow: 0 10px 24px rgba(15, 23, 42, 0.055);
        }

        .ficha-card::before {
            content: "";
            position: absolute;
            inset: 0 auto 0 0;
            width: 6px;
            opacity: .95;
        }

        .ficha-card::after {
            content: "";
            position: absolute;
            right: -28px;
            top: -34px;
            width: 96px;
            height: 96px;
            border-radius: 50%;
            background: rgba(255,255,255,.42);
            pointer-events: none;
        }

        .ficha-card-heading {
            position: relative;
            z-index: 1;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            margin-bottom: 12px;
            padding-bottom: 10px;
            border-bottom: 1px solid rgba(255,255,255,.56);
        }

        .ficha-card-title {
            display: flex;
            align-items: center;
            gap: 10px;
            min-width: 0;
        }

        .ficha-card-icon {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 34px;
            height: 34px;
            border-radius: 12px;
            background: rgba(255,255,255,.72);
            box-shadow: inset 0 0 0 1px rgba(255,255,255,.45);
            font-size: 1rem;
            flex: 0 0 auto;
        }

        .ficha-card h4 {
            margin: 0;
            color: #0f172a;
            font-size: .95rem;
            font-weight: 950;
            letter-spacing: -.01em;
        }

        .ficha-card small {
            display: block;
            margin-top: 2px;
            color: rgba(15, 23, 42, .62);
            font-size: .74rem;
            font-weight: 700;
            line-height: 1.25;
        }

        .ficha-chip {
            flex: 0 0 auto;
            padding: 5px 9px;
            border-radius: 999px;
            background: rgba(255,255,255,.78);
            color: rgba(15, 23, 42, .7);
            font-size: .68rem;
            font-weight: 950;
            text-transform: uppercase;
            letter-spacing: .06em;
        }

        .ficha-card .admin-grid {
            position: relative;
            z-index: 1;
            gap: 10px;
            grid-auto-flow: row dense;
        }

        .ficha-card .field {
            min-width: 0;
            gap: 4px;
        }

        .ficha-card .field label {
            min-height: 0;
            color: rgba(15, 23, 42, .72);
            font-size: .72rem;
            font-weight: 950;
            line-height: 1.2;
            align-items: flex-start;
        }

        .ficha-card .form-control,
        .ficha-card .admin-textarea,
        .ficha-card input[type="text"],
        .ficha-card input[type="email"],
        .ficha-card input[type="date"],
        .ficha-card input[type="number"],
        .ficha-card select {
            min-height: 38px;
            padding: 8px 10px;
            border-radius: 11px;
            border-color: rgba(148, 163, 184, .46);
            background: rgba(255,255,255,.86);
            font-size: .84rem;
            box-shadow: inset 0 1px 0 rgba(255,255,255,.7);
        }

        .ficha-card .admin-textarea {
            min-height: 78px;
        }

        .ficha-card .span-12 { grid-column: span 12; }
        .ficha-card .span-8 { grid-column: span 8; }
        .ficha-card .span-6 { grid-column: span 6; }
        .ficha-card .span-5 { grid-column: span 5; }
        .ficha-card .span-4 { grid-column: span 4; }
        .ficha-card .span-3 { grid-column: span 3; }
        .ficha-card .span-2 { grid-column: span 2; }

        .ficha-form-grid > .ficha-card.span-12 { grid-column: span 12; }
        .ficha-form-grid > .ficha-card.span-6 { grid-column: span 6; }

        .ficha-card-basicos {
            background: linear-gradient(135deg, #e0f2fe 0%, #f8fbff 100%);
            border-color: #93c5fd;
        }
        .ficha-card-basicos::before { background: #0ea5e9; }

        .ficha-card-laboral {
            background: linear-gradient(135deg, #dcfce7 0%, #f7fff9 100%);
            border-color: #86efac;
        }
        .ficha-card-laboral::before { background: #16a34a; }

        .ficha-card-academica {
            background: linear-gradient(135deg, #ede9fe 0%, #fbf9ff 100%);
            border-color: #c4b5fd;
        }
        .ficha-card-academica::before { background: #7c3aed; }

        .ficha-card-emergencia {
            background: linear-gradient(135deg, #ffe4e6 0%, #fff8fb 100%);
            border-color: #fda4af;
        }
        .ficha-card-emergencia::before { background: #e11d48; }

        .ficha-card-familia {
            background: linear-gradient(135deg, #fef3c7 0%, #fffdf5 100%);
            border-color: #fcd34d;
        }
        .ficha-card-familia::before { background: #f59e0b; }

        .ficha-family-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 10px;
        }

        .ficha-family-item {
            padding: 10px;
            border-radius: 14px;
            border: 1px solid rgba(245, 158, 11, .28);
            background: rgba(255,255,255,.62);
        }

        .ficha-family-item-title {
            display: inline-flex;
            margin-bottom: 8px;
            color: #92400e;
            font-size: .72rem;
            font-weight: 950;
            text-transform: uppercase;
            letter-spacing: .04em;
        }

        .ficha-family-item .admin-grid {
            gap: 8px;
        }

        .ficha-savebar {
            position: sticky;
            bottom: 0;
            z-index: 3;
            margin: 14px -18px -18px;
            padding: 12px 18px;
            border-top: 1px solid #e2e8f0;
            background: rgba(255,255,255,.92);
            backdrop-filter: blur(10px);
            justify-content: flex-end;
        }

        .ficha-related-card {
            min-height: 100%;
        }

        .ficha-related-card .card-header {
            margin-bottom: 10px;
        }

        .ficha-related-card .richtext,
        .ficha-related-card .stats-list {
            gap: 8px;
        }

        .ficha-related-vacaciones { border-top: 4px solid #0ea5e9; }
        .ficha-related-vestimenta { border-top: 4px solid #7c3aed; }
        .ficha-related-multas { border-top: 4px solid #ef4444; }

        .ficha-history-card {
            margin-top: 0;
        }

        @media (max-width: 1100px) {
            .ficha-form-grid > .ficha-card.span-6 {
                grid-column: span 12;
            }

            .ficha-card .span-8,
            .ficha-card .span-6,
            .ficha-card .span-5,
            .ficha-card .span-4,
            .ficha-card .span-3,
            .ficha-card .span-2 {
                grid-column: span 6;
            }

            .ficha-family-grid {
                grid-template-columns: 1fr;
            }
        }

        @media (max-width: 720px) {
            .ficha-card .span-8,
            .ficha-card .span-6,
            .ficha-card .span-5,
            .ficha-card .span-4,
            .ficha-card .span-3,
            .ficha-card .span-2 {
                grid-column: span 12;
            }

            .ficha-card-heading {
                align-items: flex-start;
                flex-direction: column;
            }

            .ficha-chip {
                align-self: flex-start;
            }

            .ficha-savebar {
                position: static;
                margin: 12px 0 0;
                padding: 12px 0 0;
            }
        }


        /* Horarios: rediseño visual sin tocar funcionalidad */
        .horarios-section {
            gap: 14px;
        }

        .horarios-page-head {
            position: relative;
            overflow: hidden;
            display: grid;
            grid-template-columns: minmax(0, 1fr) auto;
            align-items: center;
            gap: 18px;
            padding: 20px 22px;
            border: 1px solid rgba(191, 219, 254, .72);
            border-radius: 22px;
            background:
                radial-gradient(circle at top right, rgba(37, 99, 235, .12), transparent 28%),
                radial-gradient(circle at bottom left, rgba(20, 184, 166, .12), transparent 30%),
                linear-gradient(135deg, #ffffff 0%, #f5fbff 100%);
            box-shadow: 0 14px 34px rgba(15, 23, 42, .07);
        }

        .horarios-page-head::after {
            content: "";
            position: absolute;
            right: -45px;
            top: -55px;
            width: 170px;
            height: 170px;
            border-radius: 50%;
            background: radial-gradient(circle, rgba(14, 165, 233, .14), transparent 66%);
            pointer-events: none;
        }

        .horarios-title-wrap {
            position: relative;
            z-index: 1;
            display: flex;
            align-items: center;
            gap: 14px;
        }

        .horarios-title-icon,
        .horarios-card-icon,
        .horarios-kpi-icon {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            flex: 0 0 auto;
            border-radius: 16px;
            font-weight: 950;
        }

        .horarios-title-icon {
            width: 58px;
            height: 58px;
            background: #dbeafe;
            color: #1d4ed8;
            font-size: 1.55rem;
            box-shadow: inset 0 0 0 1px rgba(96, 165, 250, .45);
        }

        .horarios-page-head h2 {
            margin: 0;
            color: #0f2f44;
            font-size: 1.45rem;
            font-weight: 950;
            letter-spacing: -.03em;
        }

        .horarios-page-head p {
            margin: 5px 0 0;
            max-width: 780px;
            color: #587083;
            font-size: .86rem;
            line-height: 1.45;
        }

        .horarios-head-actions {
            position: relative;
            z-index: 1;
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
            justify-content: flex-end;
        }

        .horarios-subtabs {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            margin: 0;
            padding: 6px;
            border: 1px solid #dbeafe;
            border-radius: 16px;
            background: rgba(255,255,255,.84);
            box-shadow: inset 0 1px 0 rgba(255,255,255,.85);
        }

        .horarios-subtabs button {
            min-height: 38px;
            padding: 0 14px;
            border: 1px solid transparent;
            border-radius: 12px;
            background: transparent;
            color: #475569;
            font-size: .8rem;
            font-weight: 950;
            cursor: pointer;
            transition: background .16s ease, color .16s ease, border-color .16s ease, box-shadow .16s ease, transform .16s ease;
        }

        .horarios-subtabs button.active,
        .horarios-subtabs button:hover {
            transform: translateY(-1px);
            border-color: rgba(37, 99, 235, .18);
            background: linear-gradient(135deg, #2563eb 0%, #0ea5e9 100%);
            color: #ffffff;
            box-shadow: 0 10px 22px rgba(37, 99, 235, .22);
        }

        .horarios-pane {
            display: none;
        }

        .horarios-card {
            position: relative;
            overflow: hidden;
            padding: 18px;
            border: 1px solid rgba(203, 213, 225, .78);
            border-radius: 20px;
            background: rgba(255,255,255,.97);
            box-shadow: 0 12px 30px rgba(15, 23, 42, .055);
        }

        .horarios-card-blue { border-top: 4px solid #2563eb; }
        .horarios-card-green { border-top: 4px solid #16a34a; }
        .horarios-card-orange { border-top: 4px solid #f97316; }
        .horarios-card-purple { border-top: 4px solid #7c3aed; }
        .horarios-card-red { border-top: 4px solid #ef4444; }
        .horarios-card-teal { border-top: 4px solid #14b8a6; }

        .horarios-card-head {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 12px;
            margin-bottom: 14px;
        }

        .horarios-card-title {
            display: flex;
            align-items: flex-start;
            gap: 10px;
            min-width: 0;
        }

        .horarios-card-icon {
            width: 36px;
            height: 36px;
            background: #eff6ff;
            color: #2563eb;
            font-size: 1rem;
        }

        .horarios-card-green .horarios-card-icon { background:#dcfce7; color:#15803d; }
        .horarios-card-orange .horarios-card-icon { background:#ffedd5; color:#c2410c; }
        .horarios-card-purple .horarios-card-icon { background:#ede9fe; color:#6d28d9; }
        .horarios-card-red .horarios-card-icon { background:#fee2e2; color:#dc2626; }
        .horarios-card-teal .horarios-card-icon { background:#ccfbf1; color:#0f766e; }

        .horarios-card h3 {
            margin: 0;
            color: #0f2f44;
            font-size: .98rem;
            font-weight: 950;
            letter-spacing: -.01em;
        }

        .horarios-card p {
            margin: 4px 0 0;
            color: #64748b;
            font-size: .78rem;
            line-height: 1.35;
        }

        .horarios-badge {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            min-height: 30px;
            padding: 0 10px;
            border-radius: 999px;
            background: #eff6ff;
            color: #1d4ed8;
            font-size: .74rem;
            font-weight: 950;
            white-space: nowrap;
        }

        .horarios-card-actions {
            display: flex;
            align-items: flex-end;
            gap: 10px;
        }

        .horarios-filter-field label {
            display: block;
            margin-bottom: 4px;
            color: #64748b;
            font-size: .68rem;
            font-weight: 900;
            letter-spacing: .04em;
            text-transform: uppercase;
        }

        .horarios-filter-field .form-control {
            min-width: 180px !important;
            width: auto !important;
            flex-shrink: 0;
            min-height: 30px;
            padding-top: 3px;
            padding-bottom: 3px;
            font-size: .78rem;
        }

        .horarios-work-grid {
            display: grid;
            grid-template-columns: minmax(0, 1.12fr) minmax(300px, .56fr);
            gap: 14px;
        }

        .horarios-report-shell,
        .horarios-audit-shell {
            display: grid;
            gap: 14px;
        }

        .horarios-config-grid {
            display: grid;
            grid-template-columns: minmax(340px, .8fr) minmax(0, 1.05fr) minmax(280px, .55fr);
            gap: 14px;
            align-items: start;
        }

        .horarios-week-grid {
            display: grid;
            grid-template-columns: minmax(360px, .72fr) minmax(0, 1fr);
            gap: 14px;
            align-items: start;
            margin-top: 14px;
        }

        .horarios-form-grid {
            display: grid;
            grid-template-columns: repeat(12, minmax(0, 1fr));
            gap: 10px;
            align-items: end;
        }

        .horarios-form-grid .field,
        .horarios-card .field {
            min-width: 0;
            gap: 5px;
        }

        .horarios-form-grid .span-12 { grid-column: span 12; }
        .horarios-form-grid .span-8 { grid-column: span 8; }
        .horarios-form-grid .span-6 { grid-column: span 6; }
        .horarios-form-grid .span-4 { grid-column: span 4; }
        .horarios-form-grid .span-3 { grid-column: span 3; }

        .horarios-card label,
        .horarios-card .field label,
        .horarios-card .label-like {
            color: #52677d;
            font-size: .72rem;
            font-weight: 950;
            line-height: 1.2;
            text-transform: none;
        }

        .horarios-card .form-control,
        .horarios-card select,
        .horarios-card input[type="text"],
        .horarios-card input[type="email"],
        .horarios-card input[type="date"],
        .horarios-card input[type="time"],
        .horarios-card input[type="number"] {
            min-height: 38px;
            padding: 8px 10px;
            border-radius: 11px;
            border-color: #cbdff0;
            background: #ffffff;
            font-size: .84rem;
            font-weight: 700;
        }

        .horarios-card .toolbar {
            margin-bottom: 0;
        }

        .horarios-actions-row {
            display: flex;
            justify-content: flex-end;
            gap: 10px;
            flex-wrap: wrap;
            margin-top: 14px;
            padding-top: 14px;
            border-top: 1px solid #edf2f7;
        }

        .horarios-metrics-grid,
        .horarios-bottom-kpis {
            display: grid;
            gap: 10px;
        }

        .horarios-metrics-grid {
            grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        .horarios-bottom-kpis {
            grid-template-columns: repeat(5, minmax(0, 1fr));
            margin-top: 14px;
        }

        .horarios-kpi,
        .horarios-summary-row {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            border: 1px solid #e2e8f0;
            border-radius: 16px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
        }

        .horarios-kpi {
            padding: 12px;
        }

        .horarios-kpi-main {
            display: flex;
            align-items: center;
            gap: 10px;
            min-width: 0;
        }

        .horarios-kpi-icon {
            width: 34px;
            height: 34px;
            background: #eff6ff;
            color: #2563eb;
            font-size: .96rem;
        }

        .horarios-kpi.kpi-green .horarios-kpi-icon { background:#dcfce7; color:#15803d; }
        .horarios-kpi.kpi-orange .horarios-kpi-icon { background:#ffedd5; color:#c2410c; }
        .horarios-kpi.kpi-red .horarios-kpi-icon { background:#fee2e2; color:#dc2626; }
        .horarios-kpi.kpi-purple .horarios-kpi-icon { background:#ede9fe; color:#6d28d9; }
        .horarios-kpi.kpi-teal .horarios-kpi-icon { background:#ccfbf1; color:#0f766e; }

        .horarios-kpi strong {
            display: block;
            color: #0f172a;
            font-size: 1.1rem;
            font-weight: 950;
            line-height: 1;
        }

        .horarios-kpi span {
            display: block;
            margin-top: 3px;
            color: #64748b;
            font-size: .74rem;
            font-weight: 800;
            line-height: 1.2;
        }

        .horarios-summary-list {
            display: grid;
            gap: 9px;
            margin-top: 12px;
        }

        .horarios-summary-row {
            padding: 10px 12px;
        }

        .horarios-summary-row span {
            color: #334155;
            font-size: .8rem;
            font-weight: 900;
        }

        .horarios-summary-row strong {
            color: #0f172a;
            font-size: .82rem;
            font-weight: 950;
            white-space: nowrap;
        }

        .horarios-inline-note {
            display: grid;
            grid-template-columns: auto minmax(0, 1fr);
            gap: 10px;
            padding: 13px;
            border-radius: 16px;
            border: 1px solid #bfdbfe;
            background: linear-gradient(135deg, #eff6ff 0%, #f8fbff 100%);
            color: #42566b;
            font-size: .8rem;
            line-height: 1.45;
        }

        .horarios-inline-note strong {
            color: #1d4ed8;
        }

        .horarios-calendar-layout {
            display: grid;
            grid-template-columns: minmax(220px, .9fr) minmax(0, 1fr);
            gap: 12px;
            align-items: start;
        }

        .horarios-calendar-box {
            width: 100%;
            display: block;
            border-radius: 16px;
            padding: 10px;
            background: #ffffff;
            box-shadow: inset 0 0 0 1px #dbeafe;
        }

        .horarios-calendar-box .ui-datepicker {
            width: 100%;
            border: 0 !important;
            background: transparent !important;
            font-size: .82rem;
        }

        .horarios-selected-panel {
            margin-top: 10px;
            padding: 10px;
            border-radius: 14px;
            background: #f8fafc;
            border: 1px dashed #cbd5e1;
        }

        .horarios-toggle-line {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            margin-bottom: 12px;
            padding: 10px 12px;
            border-radius: 16px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
        }

        .horarios-toggle-line .label-like {
            display: block;
            color: #334155;
            font-size: .78rem;
            font-weight: 950;
        }

        .horarios-toggle-line input[type="checkbox"] {
            width: 18px;
            height: 18px;
            accent-color: #16a34a;
        }

        .horarios-check-line {
            display: flex;
            align-items: center;
            gap: 9px;
            min-height: 42px;
            padding: 10px 12px;
            border-radius: 14px;
            border: 1px solid #e2e8f0;
            background: #f8fafc;
            color: #334155;
            font-size: .8rem;
            font-weight: 850;
        }

        .horarios-check-line input[type="checkbox"] {
            width: 16px;
            height: 16px;
            accent-color: #2563eb;
        }

        .horarios-table-card {
            overflow: hidden;
        }

        #sec-horarios .table-wrap {
            border: 1px solid #e2e8f0;
            border-radius: 16px;
            background: #ffffff;
        }

        #sec-horarios .rrhh-table th,
        #sec-horarios .admin-table th {
            padding: 10px 12px;
            background: #f8fbff;
            color: #475569;
            font-size: .72rem;
        }

        #sec-horarios .rrhh-table td,
        #sec-horarios .admin-table td {
            padding: 10px 12px;
            font-size: .8rem;
        }

        #sec-horarios .btn-primary-soft,
        #sec-horarios .btn-action {
            min-height: 38px;
            border-radius: 11px;
        }

        .horarios-primary-save {
            background: #2563eb !important;
            border-color: #2563eb !important;
            color: #ffffff !important;
        }

        .horarios-panel-split {
            display: grid;
            grid-template-columns: minmax(0, .9fr) minmax(0, 1.1fr);
            gap: 14px;
            align-items: start;
        }

        .horarios-empty-gap {
            display: grid;
            gap: 12px;
        }

        @media (max-width: 1500px) {
            .horarios-config-grid,
            .horarios-work-grid,
            .horarios-week-grid,
            .horarios-panel-split {
                grid-template-columns: 1fr;
            }

            .horarios-bottom-kpis {
                grid-template-columns: repeat(3, minmax(0, 1fr));
            }
        }

        @media (max-width: 800px) {
            .horarios-page-head {
                grid-template-columns: 1fr;
            }

            .horarios-title-wrap {
                align-items: flex-start;
            }

            .horarios-head-actions {
                justify-content: flex-start;
            }

            .horarios-form-grid .span-8,
            .horarios-form-grid .span-6,
            .horarios-form-grid .span-4,
            .horarios-form-grid .span-3 {
                grid-column: span 12;
            }

            .horarios-metrics-grid,
            .horarios-bottom-kpis,
            .horarios-calendar-layout {
                grid-template-columns: 1fr;
            }
        }


        @media (max-width: 1400px) {
            .admin-shell {
                grid-template-columns: 1fr;
            }

            .admin-hero,
            .admin-modules,
            .admin-section {
                grid-column: auto;
                grid-row: auto;
            }

            .admin-modules {
                position: static;
                min-height: 0;
                overflow: visible;
            }

            .kpi-grid {
                grid-template-columns: repeat(3, minmax(0, 1fr));
            }

            .span-8,
            .span-7,
            .span-6,
            .span-5,
            .span-4,
            .span-3 {
                grid-column: span 12;
            }
        }

        @media (max-width: 900px) {
            .admin-modules,
            .kpi-grid,
            .summary-panel,
            .rich-grid,
            .quick-actions {
                grid-template-columns: 1fr;
            }

            .module-menu {
                position: static;
                width: auto;
                max-height: 320px;
                margin-top: 8px;
            }
        }


        /* =========================================================
           Rediseño general RRHH - solo presentación / no cambia IDs ni eventos
           ========================================================= */
        :root {
            --rrhh-navy: #0f2f44;
            --rrhh-blue: #2563eb;
            --rrhh-sky: #0ea5e9;
            --rrhh-teal: #0f766e;
            --rrhh-green: #16a34a;
            --rrhh-orange: #f97316;
            --rrhh-red: #ef4444;
            --rrhh-purple: #7c3aed;
            --rrhh-border: #dbe7f0;
            --rrhh-soft: #f6faff;
            --rrhh-muted: #64748b;
        }

        body.rrhh-fullwidth-page .app-main-panel {
            overflow-x: hidden !important;
        }

        .admin-shell {
            grid-template-columns: 238px minmax(0, 1fr);
            gap: 16px;
        }

        .admin-section {
            min-width: 0;
        }

        .admin-hero {
            padding: 24px 28px;
            border-radius: 22px;
        }

        .admin-hero h1 {
            font-size: clamp(1.45rem, 2vw, 1.9rem);
        }

        .admin-modules {
            border-radius: 22px;
            padding: 16px 12px;
            gap: 8px;
        }

        .module-trigger,
        .module-direct {
            min-height: 44px;
            border-radius: 13px;
            padding: 0 13px;
        }

        .section-polished .admin-grid {
            gap: 16px;
            align-items: start;
        }

        .section-polished .admin-card,
        #sec-personal .admin-card,
        #sec-vacaciones .admin-card,
        #sec-vestimenta .admin-card,
        #sec-multas .admin-card,
        #sec-reportes .admin-card,
        #sec-parametros .admin-card,
        #sec-gerencial .admin-card {
            position: relative;
            overflow: hidden;
            border-radius: 20px;
            border: 1px solid rgba(203, 213, 225, .82);
            background: linear-gradient(180deg, #ffffff 0%, #fbfdff 100%);
            box-shadow: 0 14px 32px rgba(15, 23, 42, .055);
        }

        .section-polished .admin-card::before,
        #sec-personal .admin-card::before,
        #sec-vacaciones .admin-card::before,
        #sec-vestimenta .admin-card::before,
        #sec-multas .admin-card::before,
        #sec-reportes .admin-card::before,
        #sec-parametros .admin-card::before,
        #sec-gerencial .admin-card::before {
            content: "";
            position: absolute;
            inset: 0 0 auto 0;
            height: 4px;
            background: var(--rrhh-blue);
        }

        #sec-personal .admin-card:nth-child(2n)::before { background: var(--rrhh-teal); }
        #sec-personal .admin-card:nth-child(3n)::before { background: var(--rrhh-green); }
        #sec-personal .admin-card:nth-child(4n)::before { background: var(--rrhh-orange); }
        #sec-personal .admin-card:nth-child(5n)::before { background: var(--rrhh-purple); }
        #sec-vacaciones .admin-card::before { background: #0284c7; }
        #sec-vestimenta .admin-card::before { background: #7c3aed; }
        #sec-multas .admin-card::before { background: #dc2626; }
        #sec-reportes .admin-card::before { background: #2563eb; }
        #sec-parametros .admin-card::before { background: #0f766e; }
        #sec-gerencial .admin-card::before { background: #f97316; }

        .section-polished .card-header,
        #sec-personal .card-header,
        #sec-vacaciones .card-header,
        #sec-vestimenta .card-header,
        #sec-multas .card-header,
        #sec-reportes .card-header,
        #sec-parametros .card-header,
        #sec-gerencial .card-header {
            margin-bottom: 14px;
            padding-bottom: 12px;
            border-bottom: 1px solid #eef3f8;
        }

        .section-polished .card-header h3,
        .section-polished .card-header h2,
        #sec-personal .card-header h3,
        #sec-vacaciones .card-header h3,
        #sec-vestimenta .card-header h3,
        #sec-multas .card-header h3,
        #sec-reportes .card-header h3,
        #sec-parametros .card-header h3,
        #sec-gerencial .card-header h3 {
            color: #0f2f44;
            font-size: 1rem;
            letter-spacing: -.015em;
        }

        .section-polished .toolbar,
        #sec-vacaciones .toolbar,
        #sec-vestimenta .toolbar,
        #sec-multas .toolbar,
        #sec-reportes .toolbar,
        #sec-parametros .toolbar,
        #sec-gerencial .toolbar {
            align-items: flex-end;
            gap: 12px;
            padding: 12px;
            border: 1px solid #e6eef6;
            border-radius: 16px;
            background: #f8fbff;
        }

        .section-polished .toolbar + .field,
        #sec-multas .toolbar + .field {
            margin-top: 12px;
        }

        .section-polished .field,
        #sec-vacaciones .field,
        #sec-vestimenta .field,
        #sec-multas .field,
        #sec-reportes .field,
        #sec-parametros .field,
        #sec-gerencial .field {
            min-width: 170px;
        }

        .section-polished .field label,
        #sec-vacaciones .field label,
        #sec-vestimenta .field label,
        #sec-multas .field label,
        #sec-reportes .field label,
        #sec-parametros .field label,
        #sec-gerencial .field label {
            color: #475569;
            font-size: .74rem;
            text-transform: uppercase;
            letter-spacing: .04em;
        }

        .section-polished .form-control,
        .section-polished select,
        .section-polished input[type="text"],
        .section-polished input[type="email"],
        .section-polished input[type="date"],
        .section-polished input[type="time"],
        .section-polished input[type="number"],
        #sec-vacaciones .form-control,
        #sec-vestimenta .form-control,
        #sec-multas .form-control,
        #sec-reportes .form-control,
        #sec-parametros .form-control,
        #sec-gerencial .form-control {
            min-height: 40px;
            border-radius: 12px;
            border-color: #cbdff0;
            background: #ffffff;
        }

        .table-wrap {
            border: 1px solid #e5edf5;
            border-radius: 16px;
            background: #ffffff;
        }

        .admin-table th,
        .rrhh-table th {
            background: #f8fbff;
            color: #475569;
            font-size: .72rem;
            white-space: nowrap;
        }

        .admin-table td,
        .rrhh-table td {
            font-size: .82rem;
        }

        .btn-primary-soft,
        .btn-action {
            border-radius: 11px;
            font-weight: 900;
        }

        /* Dashboard: lectura más rápida */
        #sec-personal .kpi-grid {
            grid-template-columns: repeat(5, minmax(150px, 1fr));
            gap: 12px;
        }

        #sec-personal .kpi-card {
            min-height: 104px;
            border-radius: 18px;
            padding: 16px;
            border: 1px solid #e2edf5;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
            box-shadow: 0 10px 24px rgba(15, 23, 42, .045);
        }

        #sec-personal .kpi-card::before {
            content: "";
            position: absolute;
            left: 0;
            top: 0;
            bottom: 0;
            width: 5px;
            background: var(--rrhh-blue);
        }

        #sec-personal .kpi-card:nth-child(2)::before { background: var(--rrhh-orange); }
        #sec-personal .kpi-card:nth-child(3)::before { background: var(--rrhh-green); }
        #sec-personal .kpi-card:nth-child(4)::before { background: var(--rrhh-purple); }
        #sec-personal .kpi-card:nth-child(5)::before { background: var(--rrhh-red); }

        #sec-personal .kpi-value {
            font-size: 1.55rem;
            margin-top: 8px;
        }

        #sec-personal .quick-actions {
            grid-template-columns: repeat(2, minmax(0, 1fr));
        }

        #sec-personal .quick-actions .btn-primary-soft {
            justify-content: flex-start;
            min-height: 42px;
        }

        /* Horarios: limpio, sin tarjetas innecesarias ni columnas que se pisan */
        #sec-horarios.horarios-section {
            gap: 14px;
        }

        #sec-horarios .horarios-page-head {
            grid-template-columns: minmax(0, 1fr);
            gap: 14px;
            padding: 20px;
            border-radius: 22px;
        }

        #sec-horarios .horarios-title-wrap {
            align-items: flex-start;
        }

        #sec-horarios .horarios-title-icon {
            width: 48px;
            height: 48px;
            border-radius: 15px;
        }

        #sec-horarios .horarios-head-actions {
            justify-content: flex-start;
        }

        #sec-horarios .horarios-subtabs {
            width: 100%;
            display: grid;
            grid-template-columns: repeat(4, minmax(120px, 1fr));
            gap: 8px;
            padding: 8px;
            border-radius: 18px;
            background: #eef6ff;
        }

        #sec-horarios .horarios-subtabs button {
            width: 100%;
            min-height: 42px;
            border-radius: 13px;
            background: #ffffff;
            color: #334155;
            box-shadow: 0 4px 12px rgba(15,23,42,.04);
        }

        #sec-horarios .horarios-subtabs button.active,
        #sec-horarios .horarios-subtabs button:hover {
            background: linear-gradient(135deg, #1d4ed8 0%, #0ea5e9 100%);
            border-color: transparent;
            color: #ffffff;
            box-shadow: 0 10px 22px rgba(37, 99, 235, .22);
        }

        #sec-horarios .horarios-work-grid {
            grid-template-columns: 1fr;
            gap: 16px;
        }

        #sec-horarios .horarios-pending-stack {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 16px;
            align-items: start;
        }

        #sec-horarios .horarios-daily-summary {
            display: none;
        }

        #sec-horarios .horarios-config-grid {
            grid-template-columns: minmax(340px, .85fr) minmax(0, 1.15fr);
            gap: 16px;
            align-items: start;
        }

        #sec-horarios .horarios-card {
            border-radius: 20px;
            padding: 18px;
            overflow: visible;
        }

        #sec-horarios .horarios-card-head {
            padding-bottom: 12px;
            margin-bottom: 14px;
            border-bottom: 1px solid #edf2f7;
        }

        #sec-horarios .horarios-calendar-layout,
        #sec-horarios .horarios-panel-split {
            grid-template-columns: minmax(220px, 300px) minmax(240px, 1fr);
            gap: 12px;
        }

        #sec-horarios .calendar-box,
        #sec-horarios .horarios-calendar-box {
            max-width: 100%;
            min-width: 0;
            box-sizing: border-box;
        }

        #sec-horarios .horarios-selected-panel {
            min-height: 44px;
            box-sizing: border-box;
        }

        #sec-horarios .horarios-week-grid {
            grid-template-columns: minmax(320px, .58fr) minmax(0, 1fr);
            gap: 16px;
        }

        #sec-horarios .horarios-form-grid {
            gap: 10px;
        }

        #sec-horarios .table-wrap {
            overflow-x: auto;
        }

        #sec-horarios .horarios-inline-note {
            border-color: #cfe3ff;
        }

        #sec-horarios .horarios-primary-save {
            min-width: 230px;
        }

        /* Secciones de formularios laterales: form a la izquierda, historial a la derecha */
        .record-split-layout {
            grid-template-columns: minmax(320px, .78fr) minmax(0, 1.22fr);
        }

        .record-split-layout > .span-5 { grid-column: auto; }

        .record-split-layout > .span-7 { grid-column: auto; }

        .vestimenta-layout {
            grid-template-columns: 1fr;
        }

        #sec-vacaciones .admin-card:first-child,
        #sec-vestimenta .admin-card:first-child,
        #sec-multas .admin-card:first-child {
            background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
        }

        #sec-vacaciones .admin-card:first-child::after,
        #sec-vestimenta .admin-card:first-child::after,
        #sec-multas .admin-card:first-child::after,
        #sec-reportes .admin-card:first-child::after,
        #sec-gerencial .admin-card:first-child::after {
            content: "";
            position: absolute;
            right: -44px;
            top: -44px;
            width: 120px;
            height: 120px;
            border-radius: 50%;
            background: rgba(14, 165, 233, .08);
            pointer-events: none;
        }

        #sec-vestimenta .admin-card:first-child::after { background: rgba(124, 58, 237, .08); }
        #sec-multas .admin-card:first-child::after { background: rgba(239, 68, 68, .08); }
        #sec-gerencial .admin-card:first-child::after { background: rgba(249, 115, 22, .08); }

        #sec-multas .admin-card:first-child > .field,
        #sec-multas .admin-card:first-child > .field + .field {
            margin-top: 12px;
        }

        #sec-reportes .admin-card,
        #sec-gerencial .admin-card {
            overflow-x: hidden;
        }

        #sec-reportes .toolbar,
        #sec-gerencial .toolbar {
            margin-bottom: 14px;
        }



        @media (max-width: 1600px) {
            #sec-horarios .horarios-calendar-layout,
            #sec-horarios .horarios-panel-split {
                grid-template-columns: 1fr;
            }

            #sec-horarios .horarios-config-grid {
                grid-template-columns: minmax(320px, .78fr) minmax(0, 1.22fr);
            }
        }

        @media (max-width: 1280px) {
            #sec-personal .kpi-grid {
                grid-template-columns: repeat(3, minmax(0, 1fr));
            }

            #sec-horarios .horarios-config-grid,
            #sec-horarios .horarios-work-grid,
            #sec-horarios .horarios-pending-stack,
            #sec-horarios .horarios-week-grid,
            .record-split-layout,
            .vestimenta-layout {
                grid-template-columns: 1fr;
            }

            #sec-horarios .horarios-subtabs {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }

            .vestimenta-users-list td {
                width: 25%;
            }
        }

        @media (max-width: 760px) {
            #sec-personal .kpi-grid,
            #sec-horarios .horarios-subtabs,
            #sec-horarios .horarios-metrics-grid,
            #sec-horarios .horarios-pending-stack,
            .record-split-layout,
            .vestimenta-layout {
                grid-template-columns: 1fr;
            }

            .vestimenta-users-list td {
                display: block;
                width: 100%;
            }

            .section-polished .toolbar,
            #sec-horarios .toolbar,
            #sec-vacaciones .toolbar,
            #sec-vestimenta .toolbar,
            #sec-multas .toolbar,
            #sec-reportes .toolbar,
            #sec-parametros .toolbar,
            #sec-gerencial .toolbar {
                padding: 10px;
            }
        }



        /* Selección de colaboradores: ancho completo, lectura clara y selección sin tapar nombres */
        #sec-vestimenta .toolbar,
        #sec-vestimenta .toolbar-group,
        #sec-vestimenta .vestimenta-users-field {
            width: 100%;
            min-width: 0;
            box-sizing: border-box;
        }

        #sec-vestimenta .vestimenta-users-panel {
            width: 100%;
            max-height: 360px;
            padding: 14px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
            border-color: #d7e6f2;
        }

        #sec-vestimenta .vestimenta-users-list table,
        .people-check-list table {
            width: 100%;
            table-layout: fixed;
            border-collapse: separate;
            border-spacing: 10px;
        }

        #sec-vestimenta .vestimenta-users-list td,
        .people-check-list td {
            width: 25%;
            min-width: 0;
            vertical-align: top;
            padding: 0 !important;
        }

        #sec-vestimenta .vestimenta-users-list input[type="checkbox"],
        .people-check-list input[type="checkbox"] {
            width: 16px;
            height: 16px;
            margin: 0 8px 0 0;
            accent-color: #0e6687;
            flex: 0 0 auto;
        }

        #sec-vestimenta .vestimenta-users-list label,
        .people-check-list label {
            display: inline-flex;
            align-items: center;
            width: calc(100% - 26px);
            min-height: 44px;
            padding: 9px 12px;
            border: 1px solid #cbdff0;
            border-radius: 13px;
            background: #ffffff;
            color: #243447 !important;
            font-size: .82rem;
            font-weight: 900;
            line-height: 1.25;
            white-space: normal;
            overflow-wrap: anywhere;
            box-sizing: border-box;
            box-shadow: 0 4px 12px rgba(15, 23, 42, .035);
            transition: background-color .18s ease, border-color .18s ease, box-shadow .18s ease, transform .18s ease;
        }

        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:checked + label,
        .people-check-list input[type="checkbox"]:checked + label {
            background: #eaf7f4 !important;
            border-color: #5eead4 !important;
            color: #0f2f44 !important;
            box-shadow: 0 0 0 3px rgba(20, 184, 166, .12), 0 8px 18px rgba(15, 23, 42, .06);
            transform: translateY(-1px);
        }

        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:focus + label,
        .people-check-list input[type="checkbox"]:focus + label {
            outline: 2px solid rgba(14, 102, 135, .24);
            outline-offset: 2px;
        }

        .horarios-users-field {
            grid-column: span 12;
            margin-top: 4px;
            padding: 14px;
            border: 1px solid #dbeafe;
            border-radius: 16px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
        }

        .horarios-users-head {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 12px;
            flex-wrap: wrap;
            margin-bottom: 10px;
        }

        .horarios-users-head p {
            margin: 3px 0 0;
            color: #64748b;
            font-size: .76rem;
            line-height: 1.35;
        }

        .horarios-users-tools {
            display: flex;
            gap: 8px;
            flex-wrap: wrap;
        }

        .horarios-users-panel {
            width: 100%;
            max-height: 320px;
            overflow-y: auto;
            padding: 12px;
            border: 1px solid #d7e6f2;
            border-radius: 14px;
            background: #ffffff;
            box-sizing: border-box;
        }

        .horarios-users-list {
            display: block;
            width: 100%;
        }

        @media (max-width: 1280px) {
            #sec-vestimenta .vestimenta-users-list td,
            .people-check-list td {
                width: 33.333%;
            }
        }

        @media (max-width: 820px) {
            #sec-vestimenta .vestimenta-users-list table,
            .people-check-list table,
            #sec-vestimenta .vestimenta-users-list tbody,
            .people-check-list tbody,
            #sec-vestimenta .vestimenta-users-list tr,
            .people-check-list tr,
            #sec-vestimenta .vestimenta-users-list td,
            .people-check-list td {
                display: block;
                width: 100%;
            }
        }


        /* Corrección final: colaboradores ocupan todo el ancho y el check no pisa el nombre */
        #sec-vestimenta .vestimenta-users-field,
        #sec-vestimenta .vestimenta-users-panel,
        #sec-horarios .horarios-users-field,
        #sec-horarios .horarios-users-panel {
            width: 100% !important;
            max-width: none !important;
            box-sizing: border-box;
        }

        #sec-horarios .horarios-users-field.horarios-users-wide {
            margin-top: 16px;
            padding: 16px;
            border: 1px solid #d7e6f2;
            border-radius: 18px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbff 100%);
        }

        #sec-horarios .horarios-users-head,
        #sec-vestimenta .vestimenta-users-tools {
            width: 100%;
        }

        #sec-horarios .horarios-users-panel,
        #sec-vestimenta .vestimenta-users-panel,
        .people-check-panel {
            overflow-x: hidden !important;
            padding: 14px !important;
            border-radius: 16px !important;
            background: #fbfdff !important;
        }

        #sec-horarios .horarios-users-list,
        #sec-vestimenta .vestimenta-users-list,
        .people-check-list {
            display: block !important;
            width: 100% !important;
            max-width: none !important;
        }

        #sec-horarios .horarios-users-list table,
        #sec-vestimenta .vestimenta-users-list table,
        .people-check-list table {
            width: 100% !important;
            max-width: none !important;
            table-layout: fixed !important;
            border-collapse: separate !important;
            border-spacing: 12px !important;
        }

        #sec-horarios .horarios-users-list td,
        #sec-vestimenta .vestimenta-users-list td,
        .people-check-list td {
            position: relative !important;
            width: 16.666% !important;
            min-width: 0 !important;
            padding: 0 !important;
            vertical-align: top !important;
        }

        #sec-horarios .horarios-users-list input[type="checkbox"],
        #sec-vestimenta .vestimenta-users-list input[type="checkbox"],
        .people-check-list input[type="checkbox"] {
            position: static !important;
            width: 17px !important;
            height: 17px !important;
            margin: 0 10px 0 12px !important;
            vertical-align: middle !important;
            accent-color: #0e6687;
            cursor: pointer;
        }

        #sec-horarios .horarios-users-list label,
        #sec-vestimenta .vestimenta-users-list label,
        .people-check-list label {
            display: inline-flex !important;
            align-items: center !important;
            width: calc(100% - 43px) !important;
            min-height: 50px !important;
            padding: 10px 12px 10px 0 !important;
            border: 1px solid #bfd2e4 !important;
            border-radius: 13px !important;
            background: #ffffff !important;
            color: #1f3347 !important;
            font-size: .82rem !important;
            font-weight: 900 !important;
            line-height: 1.22 !important;
            white-space: normal !important;
            overflow-wrap: anywhere !important;
            box-sizing: border-box !important;
            box-shadow: 0 4px 12px rgba(15, 23, 42, .035) !important;
            cursor: pointer;
        }

        #sec-horarios .horarios-users-list label::before,
        #sec-horarios .horarios-users-list label::after,
        #sec-vestimenta .vestimenta-users-list label::before,
        #sec-vestimenta .vestimenta-users-list label::after,
        .people-check-list label::before,
        .people-check-list label::after {
            content: none !important;
            display: none !important;
        }

        #sec-horarios .horarios-users-list input[type="checkbox"]:checked + label,
        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:checked + label,
        .people-check-list input[type="checkbox"]:checked + label {
            background: #e8fff8 !important;
            border-color: #2dd4bf !important;
            color: #0f2f44 !important;
            box-shadow: 0 0 0 3px rgba(45, 212, 191, .13), 0 8px 18px rgba(15, 23, 42, .06) !important;
        }

        #sec-horarios .horarios-users-list input[type="checkbox"]:focus + label,
        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:focus + label,
        .people-check-list input[type="checkbox"]:focus + label {
            outline: 2px solid rgba(14, 102, 135, .22) !important;
            outline-offset: 2px !important;
        }

        @media (max-width: 1280px) {
            #sec-horarios .horarios-users-list td,
            #sec-vestimenta .vestimenta-users-list td,
            .people-check-list td {
                width: 25% !important;
            }
        }

        @media (max-width: 900px) {
            #sec-horarios .horarios-users-list table,
            #sec-vestimenta .vestimenta-users-list table,
            .people-check-list table,
            #sec-horarios .horarios-users-list tbody,
            #sec-vestimenta .vestimenta-users-list tbody,
            .people-check-list tbody,
            #sec-horarios .horarios-users-list tr,
            #sec-vestimenta .vestimenta-users-list tr,
            .people-check-list tr,
            #sec-horarios .horarios-users-list td,
            #sec-vestimenta .vestimenta-users-list td,
            .people-check-list td {
                display: block !important;
                width: 100% !important;
            }
        }



        /* === RRHH administrativo azul empresarial + alertas operativas === */
        :root {
            --corp-navy: #0B1F3A;
            --corp-blue: #1D4ED8;
            --corp-blue-dark: #1E3A8A;
            --corp-blue-hover: #1E40AF;
            --corp-sky: #0EA5E9;
            --corp-soft: #EFF6FF;
            --corp-soft-2: #F8FAFC;
            --corp-border: #D6E3F3;
            --corp-text: #0F172A;
            --corp-muted: #64748B;
            --danger: #DC2626;
            --warning: #F59E0B;
            --success: #16A34A;
        }

        .admin-shell {
            grid-template-columns: 284px minmax(0, 1fr);
            gap: 18px;
        }

        .admin-modules {
            gap: 0;
            padding: 16px 14px 22px;
            border-color: rgba(255, 255, 255, 0.16) !important;
            border-radius: 0 !important;
            background: linear-gradient(180deg, #0F4FD8 0%, #0B42BF 42%, #07308F 100%) !important;
            box-shadow: 0 20px 36px rgba(5, 23, 77, 0.28) !important;
        }

        .admin-sidebar-title {
            margin: 0 0 13px;
            padding: 2px 2px 11px;
            border-bottom: 1px solid rgba(255, 255, 255, 0.14);
            color: rgba(255, 255, 255, 0.72);
            font-size: 12px;
            font-weight: 850;
            letter-spacing: .04em;
            text-transform: uppercase;
        }

        .admin-menu-section {
            position: relative;
            min-height: 39px;
            padding: 9px 28px 9px 10px;
            border: 1px solid #D6E4EE;
            border-radius: 8px;
            background: #FFFFFF;
            color: #2D4156;
            font-size: 12px;
            font-weight: 820;
            text-transform: uppercase;
        }

        .admin-menu-section::after {
            content: "";
            position: absolute;
            top: 50%;
            right: 10px;
            width: 5px;
            height: 5px;
            border-radius: 50%;
            background: #BFDBFE;
            transform: translateY(-50%);
        }

        .admin-menu-items {
            display: flex;
            flex-direction: column;
            gap: 5px;
            margin-top: 6px;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules .admin-menu-items button.module-trigger,
        body.rrhh-fullwidth-page .app-content .admin-modules .admin-menu-items button.module-direct {
            min-height: 34px !important;
            padding: 8px 10px !important;
            border: 1px solid rgba(255, 255, 255, 0.08) !important;
            border-radius: 10px !important;
            background: rgba(255, 255, 255, 0.08) !important;
            color: rgba(255, 255, 255, 0.92) !important;
            font-size: 11px !important;
            font-weight: 700 !important;
            text-transform: uppercase !important;
            text-shadow: none !important;
            box-shadow: none !important;
            transform: none !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules .admin-menu-items button.module-trigger:hover,
        body.rrhh-fullwidth-page .app-content .admin-modules .admin-menu-items button.module-direct:hover,
        body.rrhh-fullwidth-page .app-content .admin-modules .admin-menu-items button.module-trigger.active,
        body.rrhh-fullwidth-page .app-content .admin-modules .admin-menu-items button.module-direct.active {
            border-color: rgba(255, 255, 255, 0.20) !important;
            background: rgba(255, 255, 255, 0.16) !important;
            color: #ffffff !important;
            box-shadow: none !important;
            transform: none !important;
        }

        .btn-primary-soft,
        .btn-action {
            border-color: #1D4ED8 !important;
            background: linear-gradient(135deg, #1D4ED8 0%, #2563EB 100%) !important;
            color: #ffffff !important;
        }

        @media (max-width: 1400px) {
            .admin-shell {
                grid-template-columns: 1fr;
            }
        }

        .btn-primary-soft:hover,
        .btn-action:hover {
            background: linear-gradient(135deg, #1E40AF 0%, #1D4ED8 100%) !important;
            box-shadow: 0 10px 20px rgba(29, 78, 216, 0.22) !important;
            color: #ffffff !important;
        }

        .btn-action.btn-reject {
            border-color: #EF4444 !important;
            background: #ffffff !important;
            color: #EF4444 !important;
        }

        .btn-action.btn-reject:hover {
            background: #FEF2F2 !important;
            color: #DC2626 !important;
        }

        .btn-action.btn-approve {
            border-color: #1D4ED8 !important;
            background: #ffffff !important;
            color: #1D4ED8 !important;
        }

        .btn-action.btn-approve:hover {
            background: #EFF6FF !important;
            color: #1E40AF !important;
        }

        .form-control:focus,
        .admin-textarea:focus,
        select:focus,
        input:focus,
        textarea:focus {
            border-color: #1D4ED8 !important;
            box-shadow: 0 0 0 3px rgba(29, 78, 216, 0.14) !important;
        }

        .kpi-card::after {
            background: rgba(29, 78, 216, 0.08) !important;
        }

        .rrhh-date-selected a {
            background: #1D4ED8 !important;
            border-color: #1D4ED8 !important;
        }

        #sec-horarios .horarios-users-list input[type="checkbox"],
        #sec-vestimenta .vestimenta-users-list input[type="checkbox"],
        .people-check-list input[type="checkbox"] {
            accent-color: #1D4ED8 !important;
        }

        #sec-horarios .horarios-users-list input[type="checkbox"]:checked + label,
        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:checked + label,
        .people-check-list input[type="checkbox"]:checked + label {
            background: #EFF6FF !important;
            border-color: #93C5FD !important;
            color: #0B1F3A !important;
            box-shadow: 0 0 0 3px rgba(29, 78, 216, .13), 0 8px 18px rgba(15, 23, 42, .06) !important;
        }

        .module-menu-link-alert {
            display: flex !important;
            align-items: center !important;
            justify-content: space-between !important;
            gap: 10px !important;
        }

        .nav-alert-badge,
        .subtab-alert-badge {
            min-width: 22px;
            height: 22px;
            padding: 0 7px;
            border-radius: 999px;
            background: #DC2626;
            color: #ffffff;
            font-size: .72rem;
            font-weight: 900;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            box-shadow: 0 0 0 4px rgba(220, 38, 38, 0.14);
        }

        .horarios-subtabs button {
            position: relative;
            display: inline-flex;
            align-items: center;
            gap: 8px;
        }

        .horarios-subtabs button.has-pending {
            border-color: rgba(220, 38, 38, 0.35) !important;
            background: #FEF2F2 !important;
            color: #991B1B !important;
        }

        .dashboard-alert-main {
            border-color: rgba(29, 78, 216, 0.22) !important;
            background: linear-gradient(180deg, #ffffff 0%, #F8FAFC 100%) !important;
        }

        .alert-center-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 14px;
        }

        .alert-card {
            position: relative;
            overflow: hidden;
            padding: 16px;
            border-radius: 18px;
            border: 1px solid var(--corp-border);
            background: #ffffff;
            box-shadow: 0 12px 26px rgba(15, 23, 42, 0.06);
        }

        .alert-card::after {
            content: "";
            position: absolute;
            right: -24px;
            bottom: -28px;
            width: 84px;
            height: 84px;
            border-radius: 999px;
            background: rgba(29, 78, 216, 0.08);
        }

        .alert-card-title {
            display: block;
            color: var(--corp-muted);
            font-size: .76rem;
            font-weight: 900;
            text-transform: uppercase;
            letter-spacing: .05em;
        }

        .alert-card-value {
            display: block;
            margin-top: 8px;
            color: var(--corp-text);
            font-size: 1.8rem;
            font-weight: 950;
            letter-spacing: -.03em;
        }

        .alert-card-help {
            display: block;
            margin-top: 4px;
            color: var(--corp-muted);
            font-size: .8rem;
            line-height: 1.35;
            max-width: 88%;
        }

        .alert-card-danger { border-left: 5px solid #DC2626; }
        .alert-card-warning { border-left: 5px solid #F59E0B; }
        .alert-card-info { border-left: 5px solid #1D4ED8; }
        .alert-card-success { border-left: 5px solid #16A34A; }

        .alert-list {
            display: grid;
            gap: 10px;
        }

        .alert-list-row {
            display: grid;
            grid-template-columns: minmax(0, 1fr) auto;
            gap: 12px;
            align-items: center;
            padding: 11px 13px;
            border-radius: 14px;
            border: 1px solid #E2E8F0;
            background: #F8FAFC;
        }

        .alert-list-row strong {
            color: var(--corp-text);
            font-weight: 900;
        }

        .alert-list-row span {
            color: var(--corp-muted);
            font-size: .82rem;
            line-height: 1.35;
        }

        .mini-chart-wrap {
            position: relative;
            min-height: 190px;
            margin-bottom: 12px;
        }

        @media (max-width: 1200px) {
            .alert-center-grid {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }
        }

        @media (max-width: 720px) {
            .alert-center-grid {
                grid-template-columns: 1fr;
            }
        }

    

        /* Dashboard compacto con más gráficos y menos recuadros inútiles */
        .dashboard-compact {
            gap: 12px;
        }

        .dashboard-filter {
            display: flex;
            align-items: end;
            justify-content: flex-end;
            gap: 10px;
            margin-bottom: 12px;
        }

        .dashboard-filter label {
            margin: 0;
            color: #475569;
            font-size: .78rem;
            font-weight: 800;
        }

        .dashboard-filter .form-control {
            min-width: 260px;
        }

        .dashboard-kpi-row {
            display: grid;
            grid-template-columns: repeat(6, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 2px;
        }

        .compact-kpi {
            min-height: 72px;
            display: grid;
            grid-template-columns: 42px minmax(0, 1fr);
            align-items: center;
            gap: 10px;
            padding: 12px 14px;
            border-radius: 16px;
            border: 1px solid var(--corp-border);
            background: #ffffff;
            box-shadow: 0 10px 22px rgba(15, 23, 42, 0.055);
            overflow: hidden;
        }

        .compact-kpi .kpi-icon {
            width: 40px;
            height: 40px;
            border-radius: 14px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            font-size: 1.25rem;
            color: #1D4ED8;
            background: #EFF6FF;
        }

        .compact-kpi small,
        .compact-kpi em {
            display: block;
            color: #64748B;
            font-style: normal;
            font-size: .72rem;
            line-height: 1.2;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }

        .compact-kpi strong {
            display: block;
            margin: 1px 0;
            color: #0F172A;
            font-size: 1.25rem;
            line-height: 1.1;
            font-weight: 950;
        }

        .compact-kpi.danger .kpi-icon { color: #DC2626; background: #FEF2F2; }
        .compact-kpi.warning .kpi-icon { color: #D97706; background: #FFF7ED; }
        .compact-kpi.info .kpi-icon { color: #1D4ED8; background: #EFF6FF; }

        .dashboard-chart-grid {
            gap: 12px;
            align-items: stretch;
            grid-auto-flow: dense;
        }

        .dashboard-chart-grid .admin-card.chart-card {
            padding: 14px 16px;
            min-height: 258px;
            border-radius: 18px;
        }

        .dashboard-nav-card {
            cursor: pointer;
            transition: transform .18s ease, box-shadow .18s ease, border-color .18s ease;
        }

        .dashboard-nav-card:hover {
            transform: translateY(-1px);
            border-color: rgba(37, 99, 235, .28);
            box-shadow: 0 14px 28px rgba(37, 99, 235, .12);
        }

        .dashboard-nav-card:focus-visible {
            outline: 2px solid rgba(37, 99, 235, .38);
            outline-offset: 2px;
        }

        .compact-header {
            margin-bottom: 8px;
        }

        .compact-header h3 {
            font-size: .92rem;
            letter-spacing: -.01em;
        }

        .compact-header p {
            margin-top: 3px;
            font-size: .74rem;
        }

        .chart-wrap.compact-chart {
            min-height: 0;
            height: 178px;
        }

        .chart-foot {
            min-height: 24px;
            margin-top: 8px;
            padding-top: 8px;
            border-top: 1px solid #E7EEF7;
            color: #64748B;
            font-size: .76rem;
            font-weight: 700;
        }

        .chart-foot strong {
            color: #0F172A;
            font-weight: 900;
        }

        .events-card .stats-list,
        .events-card .alert-list {
            gap: 7px;
        }

        .events-card .stats-item,
        .events-card .alert-list-row {
            padding: 7px 9px;
            border-radius: 10px;
            font-size: .76rem;
        }

        .events-card .empty-box,
        .dashboard-chart-grid .empty-box {
            padding: 12px;
            border-radius: 12px;
            font-size: .78rem;
        }

        .dashboard-chart-grid .span-3 { grid-column: span 3; }
        .dashboard-chart-grid .span-4 { grid-column: span 4; }
        .dashboard-chart-grid .span-6 { grid-column: span 6; }
        .dashboard-chart-grid .span-12 { grid-column: span 12; }

        @media (max-width: 1400px) {
            .dashboard-kpi-row { grid-template-columns: repeat(3, minmax(0, 1fr)); }
            .dashboard-chart-grid .span-3 { grid-column: span 6; }
            .dashboard-chart-grid .span-4 { grid-column: span 6; }
        }

        @media (max-width: 900px) {
            .dashboard-filter {
                justify-content: stretch;
            }

            .dashboard-filter > div,
            .dashboard-filter .form-control {
                width: 100%;
                min-width: 0;
            }

            .dashboard-kpi-row { grid-template-columns: 1fr; }
            .dashboard-chart-grid .span-3,
            .dashboard-chart-grid .span-4,
            .dashboard-chart-grid .span-6 { grid-column: span 12; }
            .chart-wrap.compact-chart { height: 210px; }
        }



        /* === Sidebar administrativo v2: acordeón integrado, sin cajas blancas === */
        body.rrhh-fullwidth-page .app-main-panel {
            padding-top: 0 !important;
        }

        .admin-shell {
            grid-template-columns: 286px minmax(0, 1fr);
            align-items: start;
        }

        .admin-modules.admin-sidebar-v2 {
            position: sticky !important;
            top: 0 !important;
            display: flex !important;
            gap: 0 !important;
            width: 100% !important;
            max-height: 100vh !important;
            padding: 18px 14px 20px !important;
            border: 1px solid rgba(113, 161, 222, .24) !important;
            border-radius: 20px !important;
            background:
                radial-gradient(circle at 86% 0%, rgba(26, 111, 232, .20), transparent 34%),
                linear-gradient(180deg, #071f46 0%, #041735 100%) !important;
            box-shadow: 0 22px 46px rgba(4, 23, 53, .25) !important;
            overflow-x: hidden !important;
            overflow-y: auto !important;
            scrollbar-width: thin;
            scrollbar-color: rgba(173, 205, 245, .32) transparent;
        }

        .admin-modules.admin-sidebar-v2::-webkit-scrollbar {
            width: 5px;
        }

        .admin-modules.admin-sidebar-v2::-webkit-scrollbar-thumb {
            border-radius: 99px;
            background: rgba(173, 205, 245, .32);
        }

        .admin-sidebar-v2 .admin-sidebar-heading {
            display: grid;
            gap: 3px;
            margin: 0 3px 14px;
            padding: 2px 3px 15px;
            border-bottom: 1px solid rgba(190, 216, 249, .15);
        }

        .admin-sidebar-v2 .admin-sidebar-eyebrow {
            color: #a9c1df;
            font-size: 10px;
            font-weight: 800;
            line-height: 1.3;
            letter-spacing: .11em;
            text-transform: uppercase;
        }

        .admin-sidebar-v2 .admin-sidebar-module {
            color: #ffffff;
            font-size: 18px;
            font-weight: 780;
            line-height: 1.25;
            letter-spacing: -.015em;
            text-transform: uppercase !important;
        }

        .admin-sidebar-v2 .admin-sidebar-hint {
            color: rgba(199, 219, 245, .67);
            font-size: 11px;
            line-height: 1.35;
        }

        .admin-sidebar-v2 .admin-menu-section {
            min-height: 0 !important;
            margin: 0 0 5px !important;
            padding: 8px 10px !important;
            border: 0 !important;
            border-left: 3px solid #3a91f1 !important;
            border-radius: 8px !important;
            background: rgba(24, 91, 185, .18) !important;
            color: #f7fbff !important;
            font-size: 12px !important;
            font-weight: 800 !important;
            letter-spacing: .02em !important;
            text-transform: uppercase !important;
        }

        .admin-sidebar-v2 .admin-menu-section::after {
            display: none !important;
        }

        .admin-sidebar-v2 .admin-menu-items {
            display: flex !important;
            flex-direction: column !important;
            gap: 2px !important;
            margin: 0 !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-direct {
            position: relative !important;
            display: flex !important;
            align-items: center !important;
            width: 100% !important;
            min-height: 40px !important;
            margin: 0 !important;
            padding: 8px 34px 8px 11px !important;
            border: 1px solid transparent !important;
            border-left: 3px solid transparent !important;
            border-radius: 9px !important;
            background: transparent !important;
            background-image: none !important;
            color: rgba(235, 244, 255, .89) !important;
            font-size: 12px !important;
            font-weight: 680 !important;
            line-height: 1.3 !important;
            text-align: left !important;
            text-transform: uppercase !important;
            text-shadow: none !important;
            box-shadow: none !important;
            transform: none !important;
            appearance: none !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger::before,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-direct::before {
            content: "" !important;
            width: 8px !important;
            height: 8px !important;
            flex: 0 0 8px !important;
            margin-right: 10px !important;
            border: 1.5px solid rgba(176, 207, 246, .88) !important;
            border-radius: 50% !important;
            background: transparent !important;
            box-shadow: none !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger::after {
            content: "" !important;
            position: absolute !important;
            top: 50% !important;
            right: 15px !important;
            width: 7px !important;
            height: 7px !important;
            margin-top: -5px !important;
            border: 0 solid rgba(218, 233, 253, .9) !important;
            border-right-width: 1.5px !important;
            border-bottom-width: 1.5px !important;
            background: transparent !important;
            transform: rotate(45deg) !important;
            transition: transform .18s ease, margin .18s ease !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger.active::after {
            margin-top: -1px !important;
            transform: rotate(225deg) !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger:hover,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-direct:hover,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger:focus-visible,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-direct:focus-visible {
            border-color: rgba(119, 174, 238, .42) !important;
            border-left-color: #58a6f4 !important;
            background: rgba(43, 112, 199, .18) !important;
            background-image: none !important;
            color: #eef6ff !important;
            outline: none !important;
            box-shadow: none !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger.active,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-trigger.current,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .admin-menu-items button.module-direct.current {
            border-color: rgba(99, 157, 232, .34) !important;
            border-left-color: #79c8ff !important;
            background: rgba(16, 103, 218, .38) !important;
            color: #ffffff !important;
            box-shadow: none !important;
        }

        .admin-sidebar-v2 .module-dropdown {
            position: static !important;
            display: block !important;
        }

        .admin-sidebar-v2 .module-menu,
        .admin-sidebar-v2 .module-menu.open {
            position: static !important;
            inset: auto !important;
            width: auto !important;
            max-width: none !important;
            max-height: 300px !important;
            margin: 2px 0 8px 18px !important;
            padding: 3px 0 3px 11px !important;
            border: 0 !important;
            border-left: 1px solid rgba(184, 211, 247, .22) !important;
            border-radius: 0 !important;
            background: transparent !important;
            box-shadow: none !important;
            overflow-x: hidden !important;
            overflow-y: auto !important;
            transform: none !important;
        }

        .admin-sidebar-v2 .module-menu {
            display: none !important;
        }

        .admin-sidebar-v2 .module-menu.open {
            display: block !important;
        }

        .admin-sidebar-v2 .module-menu-group + .module-menu-group {
            margin-top: 8px !important;
            padding-top: 8px !important;
            border-top: 1px solid rgba(184, 211, 247, .15) !important;
        }

        .admin-sidebar-v2 .module-menu-title {
            display: block !important;
            margin: 4px 8px 5px !important;
            color: rgba(184, 208, 239, .72) !important;
            font-size: 9px !important;
            font-weight: 800 !important;
            letter-spacing: .08em !important;
            text-transform: uppercase !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .module-menu .module-menu-link {
            display: flex !important;
            align-items: center !important;
            justify-content: flex-start !important;
            width: 100% !important;
            min-height: 34px !important;
            margin: 1px 0 !important;
            padding: 7px 8px !important;
            border: 1px solid transparent !important;
            border-left: 2px solid transparent !important;
            border-radius: 7px !important;
            background: transparent !important;
            background-image: none !important;
            color: rgba(223, 236, 252, .88) !important;
            font-size: 10.5px !important;
            font-weight: 650 !important;
            line-height: 1.25 !important;
            text-align: left !important;
            text-transform: uppercase !important;
            text-shadow: none !important;
            box-shadow: none !important;
            appearance: none !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .module-menu .module-menu-link:hover,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .module-menu .module-menu-link:focus-visible,
        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .module-menu .module-menu-link.current {
            border-color: rgba(119, 174, 238, .35) !important;
            border-left-color: #58a6f4 !important;
            background: rgba(43, 112, 199, .16) !important;
            background-image: none !important;
            color: #ffffff !important;
            outline: none !important;
            box-shadow: none !important;
        }

        body.rrhh-fullwidth-page .app-content .admin-modules.admin-sidebar-v2 .module-menu .module-menu-link.disabled {
            color: rgba(169, 193, 223, .52) !important;
            background: transparent !important;
        }

        .admin-sidebar-v2 .nav-alert-badge {
            margin-left: auto !important;
        }

        @media (max-width: 1400px) {
            .admin-shell {
                grid-template-columns: 1fr;
            }

            .admin-modules.admin-sidebar-v2 {
                position: static !important;
                max-height: none !important;
            }
        }

        body.rrhh-sidebar-page .admin-shell {
            grid-template-columns: minmax(0, 1fr);
            min-width: 0;
        }
        body.rrhh-sidebar-page .admin-hero,
        body.rrhh-sidebar-page .admin-section {
            grid-column: 1;
            grid-row: auto;
        }

        /* === ETAPA 1: MODERNIZACION VISUAL MODULO ADMINISTRATIVO === */
        .kpi-icon,
        .horarios-card-icon,
        .horarios-kpi-icon {
            flex-shrink: 0;
            display: inline-flex;
            align-items: center;
            justify-content: center;
        }

        .kpi-icon svg,
        .horarios-card-icon svg,
        .horarios-kpi-icon svg {
            width: 18px;
            height: 18px;
            stroke: currentColor;
            fill: none;
            stroke-width: 1.9;
            stroke-linecap: round;
            stroke-linejoin: round;
            display: block;
        }

        .compact-kpi .kpi-icon svg {
            width: 20px;
            height: 20px;
        }

        /* Evita recorte horizontal de tablas en Panel de Horarios */
        #sec-horarios .horarios-pending-stack {
            grid-template-columns: 1fr;
            gap: 18px;
        }

        #sec-horarios .horarios-card,
        #sec-horarios .horarios-pending-stack > * {
            min-width: 0;
        }

        #sec-horarios .horarios-table-card {
            overflow: hidden;
        }

        #sec-horarios .table-wrap {
            width: 100%;
            max-width: 100%;
            overflow-x: auto;
            -webkit-overflow-scrolling: touch;
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.8);
        }

        #sec-horarios .horarios-card-head {
            align-items: center;
            gap: 14px;
            flex-wrap: wrap;
        }

        .horarios-badge {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            white-space: nowrap;
            font-variant-numeric: tabular-nums;
            border: 1px solid rgba(37, 99, 235, 0.16);
        }

        /* Tarjetas e indicadores con transiciones y sombras discretas */
        .horarios-card,
        .admin-card,
        .compact-kpi {
            transition: transform 0.18s ease, box-shadow 0.2s ease, border-color 0.2s ease;
        }

        .horarios-card:hover,
        .admin-card:hover {
            box-shadow: 0 14px 30px rgba(15, 23, 42, 0.07);
        }

        .compact-kpi:hover {
            transform: translateY(-2px);
            box-shadow: 0 14px 28px rgba(15, 23, 42, 0.08);
            border-color: #cbd5e1;
        }

        /* Tablas con mejor legibilidad */
        .rrhh-table th,
        .admin-table th {
            background: #f1f5f9;
            color: #334155;
            font-weight: 800;
            white-space: nowrap;
        }

        .rrhh-table td,
        .admin-table td {
            transition: background-color 0.15s ease;
            line-height: 1.4;
        }

        .rrhh-table tbody tr:hover td,
        .admin-table tbody tr:hover td {
            background: #f8fafc;
        }

        /* Modernizacion de botones, estados y microinteracciones */
        .btn-primary-soft,
        .btn-action {
            min-height: 38px;
            padding: 0 15px;
            border-radius: 10px;
            font-size: 0.82rem;
            font-weight: 700;
            letter-spacing: 0.01em;
            line-height: 1.2;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.06);
            transition: background 0.18s ease, border-color 0.18s ease, color 0.18s ease, box-shadow 0.18s ease, transform 0.14s ease, opacity 0.18s ease;
        }

        .btn-primary-soft:hover,
        .btn-action:hover {
            transform: translateY(-1px);
        }

        .btn-primary-soft:active:not(:disabled),
        .btn-action:active:not(:disabled) {
            transform: translateY(0) scale(0.98);
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.08) !important;
        }

        .btn-primary-soft:focus-visible,
        .btn-action:focus-visible {
            outline: none;
            box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.24) !important;
        }

        .btn-primary-soft:disabled,
        .btn-primary-soft[disabled],
        .btn-primary-soft.aspNetDisabled,
        .btn-action:disabled,
        .btn-action[disabled],
        .btn-action.aspNetDisabled {
            opacity: 0.52;
            cursor: not-allowed;
            pointer-events: none;
            transform: none !important;
            box-shadow: none !important;
        }

        .btn-action.btn-approve {
            border-color: #059669 !important;
            background: #ffffff !important;
            color: #047857 !important;
        }

        .btn-action.btn-approve:hover {
            border-color: #047857 !important;
            background: #ecfdf5 !important;
            color: #065f46 !important;
            box-shadow: 0 6px 14px rgba(5, 150, 105, 0.16) !important;
        }

        .btn-action.btn-approve:focus-visible {
            box-shadow: 0 0 0 3px rgba(5, 150, 105, 0.24) !important;
        }

        .btn-action.btn-reject {
            border-color: #e11d48 !important;
            background: #ffffff !important;
            color: #be123c !important;
        }

        .btn-action.btn-reject:hover {
            border-color: #be123c !important;
            background: #fff1f2 !important;
            color: #9f1239 !important;
            box-shadow: 0 6px 14px rgba(225, 29, 72, 0.15) !important;
        }

        .btn-action.btn-reject:focus-visible {
            box-shadow: 0 0 0 3px rgba(225, 29, 72, 0.22) !important;
        }

        /* Botones compactos y alineados dentro de tablas */
        .rrhh-table .btn-action,
        .admin-table .btn-action,
        #sec-horarios .rrhh-table .btn-action {
            min-height: 31px;
            padding: 0 11px;
            border-radius: 8px;
            font-size: 0.76rem;
            font-weight: 700;
            white-space: nowrap;
        }

        /* === ETAPA 2: MODERNIZACION VISUAL PANEL DE VESTIMENTA === */
        #sec-vestimenta .vestimenta-users-tools {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
            margin-bottom: 12px;
        }

        #sec-vestimenta .vestimenta-users-tools button svg {
            width: 15px;
            height: 15px;
            stroke: currentColor;
            fill: none;
            stroke-width: 2;
            stroke-linecap: round;
            stroke-linejoin: round;
            flex-shrink: 0;
        }

        #sec-vestimenta .vestimenta-users-tools button.btn-vest-select-all {
            background: linear-gradient(135deg, #1D4ED8 0%, #2563EB 100%) !important;
            border-color: #1D4ED8 !important;
            color: #ffffff !important;
        }

        #sec-vestimenta .vestimenta-users-tools button.btn-vest-select-all:hover {
            background: linear-gradient(135deg, #1E40AF 0%, #1D4ED8 100%) !important;
            border-color: #1E40AF !important;
            box-shadow: 0 8px 18px rgba(29, 78, 216, 0.22) !important;
        }

        #sec-vestimenta .vestimenta-users-tools button.btn-vest-clear {
            background: #ffffff !important;
            border: 1px solid #cbd5e1 !important;
            color: #475569 !important;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.05) !important;
        }

        #sec-vestimenta .vestimenta-users-tools button.btn-vest-clear:hover {
            background: #f8fafc !important;
            border-color: #94a3b8 !important;
            color: #0f172a !important;
            box-shadow: 0 4px 10px rgba(15, 23, 42, 0.08) !important;
        }

        #sec-vestimenta .vestimenta-users-panel {
            padding: 14px;
            border: 1px solid #e2e8f0;
            border-radius: 16px;
            background: #f8fafc;
            max-height: 290px;
            overflow-y: auto;
        }

        /* Cuadricula fluida para tarjetas de colaboradores (sin romper CheckBoxList) */
        #sec-vestimenta .vestimenta-users-list table,
        #sec-vestimenta .vestimenta-users-list tbody {
            display: block !important;
            width: 100% !important;
            border-collapse: collapse !important;
            border-spacing: 0 !important;
        }

        #sec-vestimenta .vestimenta-users-list tbody {
            display: grid !important;
            grid-template-columns: repeat(auto-fill, minmax(215px, 1fr)) !important;
            gap: 10px !important;
        }

        #sec-vestimenta .vestimenta-users-list tr {
            display: contents !important;
        }

        #sec-vestimenta .vestimenta-users-list td {
            display: block !important;
            width: 100% !important;
            min-width: 0 !important;
            padding: 0 !important;
            position: relative !important;
        }

        #sec-vestimenta .vestimenta-users-list td:empty {
            display: none !important;
        }

        /* Checkbox ASP.NET preservado pero integrado visualmente dentro de la tarjeta */
        #sec-vestimenta .vestimenta-users-list input[type="checkbox"] {
            position: absolute !important;
            left: 13px !important;
            top: 50% !important;
            transform: translateY(-50%) !important;
            width: 18px !important;
            height: 18px !important;
            margin: 0 !important;
            opacity: 0 !important;
            z-index: 2 !important;
            cursor: pointer !important;
        }

        #sec-vestimenta .vestimenta-users-list label {
            position: relative !important;
            display: flex !important;
            align-items: center !important;
            width: 100% !important;
            min-height: 46px !important;
            padding: 9px 12px 9px 40px !important;
            border: 1px solid #dbe4ee !important;
            border-radius: 12px !important;
            background: #ffffff !important;
            color: #1e293b !important;
            font-size: 0.79rem !important;
            font-weight: 700 !important;
            line-height: 1.25 !important;
            letter-spacing: 0.01em !important;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04) !important;
            transition: border-color 0.18s ease, background-color 0.18s ease, color 0.18s ease, box-shadow 0.18s ease, transform 0.14s ease !important;
            cursor: pointer !important;
            user-select: none;
        }

        #sec-vestimenta .vestimenta-users-list label:hover {
            border-color: #a78bfa !important;
            background: #faf5ff !important;
            transform: translateY(-1px);
            box-shadow: 0 6px 14px rgba(124, 58, 237, 0.08) !important;
        }

        #sec-vestimenta .vestimenta-users-list label::before {
            content: "" !important;
            display: block !important;
            position: absolute !important;
            left: 12px !important;
            top: 50% !important;
            transform: translateY(-50%) !important;
            width: 18px !important;
            height: 18px !important;
            border-radius: 6px !important;
            border: 1.5px solid #94a3b8 !important;
            background: #ffffff !important;
            box-sizing: border-box !important;
            transition: border-color 0.18s ease, background-color 0.18s ease, box-shadow 0.18s ease !important;
        }

        #sec-vestimenta .vestimenta-users-list label::after {
            content: "" !important;
            display: block !important;
            position: absolute !important;
            left: 18px !important;
            top: 50% !important;
            width: 5px !important;
            height: 9px !important;
            border: solid #ffffff !important;
            border-width: 0 2px 2px 0 !important;
            transform: translateY(-62%) rotate(45deg) scale(0.4) !important;
            opacity: 0 !important;
            transition: transform 0.16s ease, opacity 0.16s ease !important;
        }

        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:checked + label {
            background: #f5f3ff !important;
            border-color: #7c3aed !important;
            color: #3b0764 !important;
            box-shadow: 0 0 0 3px rgba(124, 58, 237, 0.12), 0 6px 14px rgba(15, 23, 42, 0.05) !important;
        }

        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:checked + label::before {
            background: #7c3aed !important;
            border-color: #7c3aed !important;
        }

        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:checked + label::after {
            opacity: 1 !important;
            transform: translateY(-62%) rotate(45deg) scale(1) !important;
        }

        #sec-vestimenta .vestimenta-users-list input[type="checkbox"]:focus-visible + label {
            outline: none !important;
            box-shadow: 0 0 0 3px rgba(124, 58, 237, 0.28) !important;
        }

        /* Formulario de Estado del uniforme y botones inferiores */
        #sec-vestimenta .sheet-box {
            margin-top: 16px;
            padding: 18px 20px;
            border: 1px solid #e2e8f0;
            border-radius: 16px;
            background: #f8fafc;
        }

        #sec-vestimenta .sheet-box h4 {
            margin: 0 0 14px 0;
            padding-bottom: 10px;
            border-bottom: 1px solid #e2e8f0;
            color: #0f2f44;
            font-size: 0.96rem;
            font-weight: 800;
            letter-spacing: -0.01em;
        }

        #sec-vestimenta .sheet-box .field label {
            display: block;
            margin-bottom: 5px;
            color: #475569;
            font-size: 0.72rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }

        #sec-vestimenta .sheet-box .form-control,
        #sec-vestimenta .sheet-box select.form-control,
        #sec-vestimenta .sheet-box input.form-control {
            min-height: 40px;
            padding: 8px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 10px;
            background: #ffffff;
            color: #0f172a;
            font-size: 0.84rem;
            transition: border-color 0.18s ease, box-shadow 0.18s ease, background-color 0.18s ease;
        }

        #sec-vestimenta .sheet-box textarea.form-control,
        #sec-vestimenta .sheet-box textarea.admin-textarea {
            min-height: 78px;
            padding: 10px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 10px;
            background: #ffffff;
            color: #0f172a;
            font-size: 0.84rem;
            transition: border-color 0.18s ease, box-shadow 0.18s ease;
        }

        #sec-vestimenta .sheet-box .form-control:hover:not(:disabled),
        #sec-vestimenta .sheet-box textarea:hover:not(:disabled) {
            border-color: #94a3b8;
        }

        #sec-vestimenta .sheet-box .form-control:disabled,
        #sec-vestimenta .sheet-box .form-control[readonly] {
            background: #f1f5f9;
            color: #64748b;
            cursor: not-allowed;
        }

        #sec-vestimenta input[type="submit"].btn-action,
        #sec-vestimenta button.btn-action:not(.btn-reject):not(.btn-vest-select-all):not(.btn-vest-clear) {
            background: #ffffff !important;
            border: 1px solid #cbd5e1 !important;
            color: #1e293b !important;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.05) !important;
        }

        #sec-vestimenta input[type="submit"].btn-action:hover,
        #sec-vestimenta button.btn-action:not(.btn-reject):not(.btn-vest-select-all):not(.btn-vest-clear):hover {
            background: #f8fafc !important;
            border-color: #94a3b8 !important;
            color: #0f172a !important;
            box-shadow: 0 4px 10px rgba(15, 23, 42, 0.08) !important;
        }

        #sec-vestimenta input[type="submit"].btn-action.btn-reject {
            border-color: #e11d48 !important;
            background: #ffffff !important;
            color: #be123c !important;
        }

        #sec-vestimenta input[type="submit"].btn-action.btn-reject:hover {
            border-color: #be123c !important;
            background: #fff1f2 !important;
            color: #9f1239 !important;
        }

        /* === ETAPA 3: MODERNIZACION VISUAL PANEL DE EVENTOS === */
        .admin-hero .dashboard-filter .form-control {
            min-height: 38px;
            border: 1px solid #cbd5e1;
            border-radius: 10px;
            background: #ffffff;
            color: #0f172a;
            font-size: 0.84rem;
            font-weight: 600;
            transition: border-color 0.18s ease, box-shadow 0.18s ease;
        }

        .admin-hero .dashboard-filter .form-control:hover {
            border-color: #94a3b8;
        }

        #sec-eventos .record-split-layout {
            gap: 18px;
            align-items: start;
        }

        #sec-eventos .admin-card {
            min-width: 0;
            padding: 20px 22px;
        }

        #sec-eventos .admin-card::before {
            background: linear-gradient(90deg, #1d4ed8 0%, #0ea5e9 100%);
        }

        #sec-eventos .card-header {
            display: flex;
            align-items: center;
            gap: 12px;
            margin-bottom: 16px;
            padding-bottom: 12px;
            border-bottom: 1px solid #e2e8f0;
        }

        .eventos-card-icon {
            width: 38px;
            height: 38px;
            border-radius: 12px;
            background: #eff6ff;
            color: #1d4ed8;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            flex-shrink: 0;
        }

        .eventos-card-icon.is-history {
            background: #f0f9ff;
            color: #0284c7;
        }

        .eventos-card-icon svg {
            width: 19px;
            height: 19px;
            stroke: currentColor;
            fill: none;
            stroke-width: 1.9;
            stroke-linecap: round;
            stroke-linejoin: round;
        }

        #sec-eventos .toolbar:first-of-type {
            padding: 14px;
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            background: #f8fafc;
            margin-bottom: 14px;
        }

        #sec-eventos .toolbar:first-of-type .toolbar-group {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 12px;
            width: 100%;
        }

        #sec-eventos .toolbar:first-of-type .field {
            min-width: 0;
            width: 100%;
        }

        #sec-eventos .field label {
            display: block;
            margin-bottom: 5px;
            color: #475569;
            font-size: 0.72rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }

        #sec-eventos .form-control,
        #sec-eventos select.form-control,
        #sec-eventos input.form-control {
            width: 100%;
            min-height: 40px;
            padding: 8px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 10px;
            background: #ffffff;
            color: #0f172a;
            font-size: 0.84rem;
            box-sizing: border-box;
            transition: border-color 0.18s ease, box-shadow 0.18s ease;
        }

        #sec-eventos .form-control:hover:not(:disabled),
        #sec-eventos .admin-textarea:hover:not(:disabled) {
            border-color: #94a3b8;
        }

        #sec-eventos .admin-textarea {
            width: 100%;
            min-height: 92px;
            max-height: 180px;
            padding: 10px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 12px;
            background: #ffffff;
            color: #0f172a;
            font-size: 0.84rem;
            line-height: 1.45;
            resize: vertical;
            box-sizing: border-box;
            transition: border-color 0.18s ease, box-shadow 0.18s ease;
        }

        #sec-eventos .eventos-actions-bar {
            margin-top: 14px !important;
            padding: 0 !important;
            border: none !important;
            background: transparent !important;
            display: flex;
            justify-content: flex-start;
        }

        #sec-eventos input[type="submit"].btn-primary-soft {
            min-height: 40px;
            padding: 0 20px;
            border-radius: 10px;
            border: 1px solid #1d4ed8 !important;
            background: linear-gradient(135deg, #1d4ed8 0%, #2563eb 100%) !important;
            color: #ffffff !important;
            font-size: 0.84rem;
            font-weight: 700;
            box-shadow: 0 4px 12px rgba(29, 78, 216, 0.2) !important;
            transition: transform 0.14s ease, box-shadow 0.18s ease, background 0.18s ease;
        }

        #sec-eventos input[type="submit"].btn-primary-soft:hover {
            transform: translateY(-1px);
            background: linear-gradient(135deg, #1e40af 0%, #1d4ed8 100%) !important;
            box-shadow: 0 8px 18px rgba(29, 78, 216, 0.26) !important;
        }

        #sec-eventos input[type="submit"].btn-primary-soft:active:not(:disabled) {
            transform: translateY(0) scale(0.98);
        }

        #sec-eventos .table-wrap {
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            background: #ffffff;
            overflow-x: auto;
        }

        #sec-eventos .admin-table th:nth-child(1),
        #sec-eventos .admin-table td:nth-child(1),
        #sec-eventos .admin-table th:nth-child(2),
        #sec-eventos .admin-table td:nth-child(2) {
            white-space: nowrap;
        }

        #sec-eventos .admin-table td:nth-child(3) {
            white-space: normal;
            word-break: break-word;
            overflow-wrap: anywhere;
            min-width: 210px;
            line-height: 1.45;
        }

        #sec-eventos .admin-table th:nth-child(4),
        #sec-eventos .admin-table td:nth-child(4) {
            width: 1%;
            white-space: nowrap;
            text-align: right;
        }

        @media (max-width: 640px) {
            #sec-eventos .toolbar:first-of-type .toolbar-group {
                grid-template-columns: 1fr;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="admin-shell">
        <section class="admin-hero" style="display: flex; justify-content: space-between; align-items: flex-end; flex-wrap: wrap; gap: 20px;">
            <div>
                <h1>Panel Administrativo y Horarios</h1>
            </div>
            <asp:PlaceHolder ID="panelFiltroDashboard" runat="server">
            <div class="dashboard-filter" style="margin-bottom: 0;">
                <div>
                    <label for="<%= ddlDashboardUsuario.ClientID %>">Filtrar por colaborador</label>
                    <asp:DropDownList ID="ddlDashboardUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlDashboardUsuario_SelectedIndexChanged"></asp:DropDownList>
                </div>
            </div>
            </asp:PlaceHolder>
        </section>

        <asp:HiddenField ID="hfSelectedNovedadId" runat="server" />
        <asp:HiddenField ID="hfAprobacionComentario" runat="server" />
        <asp:HiddenField ID="hfAprobacionMinutos" runat="server" />
        <asp:HiddenField ID="hfRechazoMotivo" runat="server" />
        <asp:HiddenField ID="hfRechazoValorMulta" runat="server" />
        <asp:HiddenField ID="hfShortcutUserId" runat="server" ClientIDMode="Static" />
        <asp:HiddenField ID="hfShortcutTab" runat="server" ClientIDMode="Static" />
        <asp:HiddenField ID="hfActiveTab" runat="server" ClientIDMode="Static" Value="tab-personal" />
        <asp:HiddenField ID="hfHorariosTab" runat="server" ClientIDMode="Static" Value="horarios-diario" />
        <asp:HiddenField ID="hfFechasVacaciones" runat="server" ClientIDMode="Static" />
        <asp:Button ID="btnShortcutSelect" runat="server" Text="shortcut" OnClick="btnShortcutSelect_Click" Style="display:none;" UseSubmitBehavior="false" />

        <asp:PlaceHolder ID="panelPersonal" runat="server">
        <section id="sec-personal" class="admin-section section-polished section-dashboard dashboard-compact">
            <div class="dashboard-kpi-row">
                <div class="compact-kpi danger dashboard-nav-card" data-dashboard-tab="tab-horarios" data-dashboard-subtab="horarios-diario" role="button" tabindex="0">
                    <span class="kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/><line x1="10" y1="9" x2="8" y2="9"/></svg></span>
                    <div>
                        <small>Solicitudes pendientes</small>
                        <strong><%= TotalSolicitudesPendientes %></strong>
                        <em>Por aprobar o rechazar</em>
                    </div>
                </div>
                <div class="compact-kpi info dashboard-nav-card" data-dashboard-tab="tab-gerencial" role="button" tabindex="0">
                    <span class="kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg></span>
                    <div>
                        <small>Personal operativo</small>
                        <strong><%= IndTrabajando %></strong>
                        <em>Trabajando ahora</em>
                    </div>
                </div>
                <div class="compact-kpi warning dashboard-nav-card" data-dashboard-tab="tab-gerencial" role="button" tabindex="0">
                    <span class="kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg></span>
                    <div>
                        <small>Personal ausente</small>
                        <strong><%= IndAusente %></strong>
                        <em>Ausencias detectadas</em>
                    </div>
                </div>
                <div class="compact-kpi warning dashboard-nav-card" data-dashboard-tab="tab-gerencial" role="button" tabindex="0">
                    <span class="kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><circle cx="12" cy="13" r="8"/><path d="M12 9v4l2 2"/><path d="M5 3 2 6"/><path d="m22 6-3-3"/><path d="M10 2h4"/></svg></span>
                    <div>
                        <small>Mayor atraso</small>
                        <strong><%= DashboardMayorAtrasoMin %> min</strong>
                        <em>Ingreso / almuerzo</em>
                    </div>
                </div>
                <div class="compact-kpi danger dashboard-nav-card" data-dashboard-tab="topbar-mensajes" role="button" tabindex="0">
                    <span class="kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><rect x="2" y="4" width="20" height="16" rx="2"/><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"/></svg></span>
                    <div>
                        <small>Mensajes pendientes</small>
                        <strong><%= DashboardMensajesPendientesTotal %></strong>
                        <em>Por revisar</em>
                    </div>
                </div>
                <div class="compact-kpi info dashboard-nav-card" data-dashboard-tab="tab-eventos" role="button" tabindex="0">
                    <span class="kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg></span>
                    <div>
                        <small>Eventos próximos</small>
                        <strong><%= DashboardEventosProximosTotal %></strong>
                        <em>Agenda administrativa</em>
                    </div>
                </div>
            </div>

            <div class="admin-grid dashboard-chart-grid">
                <div class="admin-card chart-card span-3 dashboard-nav-card" data-dashboard-tab="tab-gerencial" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Estado del personal</h3>
                            <p>Asistencia actual.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartPersonalState"></canvas></div>
                    <div class="chart-foot">Total activo: <strong><%= TotalPersonalActivo %></strong></div>
                </div>

                <div class="admin-card chart-card span-3 dashboard-nav-card" data-dashboard-tab="tab-gerencial" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Resumen operativo</h3>
                            <p>Lectura diaria con radar.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartRadarOperativo"></canvas></div>
                    <div class="chart-foot">Periodo: <strong><%= NombrePeriodoReporte %></strong></div>
                </div>

                <div class="admin-card chart-card span-3 dashboard-nav-card" data-dashboard-tab="tab-horarios" data-dashboard-subtab="horarios-diario" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Solicitudes por tipo</h3>
                            <p>Pendientes agrupadas.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartSolicitudesTipo"></canvas></div>
                    <div class="chart-foot"><strong><%= TotalSolicitudesEmpleadoPendientes %></strong> solicitudes + <strong><%= TotalAusenciasAutomaticasPendientes %></strong> automáticas</div>
                </div>

                <div class="admin-card chart-card span-3 dashboard-nav-card" data-dashboard-tab="tab-horarios" data-dashboard-subtab="horarios-auditoria" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Incidencias</h3>
                            <p>Último periodo activo.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartIncidencias"></canvas></div>
                    <div class="chart-foot">Se priorizan alertas accionables.</div>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="tab-horarios" data-dashboard-subtab="horarios-reportes" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Marcaciones de hoy</h3>
                            <p>Entradas por franja horaria.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartMarcacionesHoy"></canvas></div>
                    <div class="chart-foot">Timbraron: <strong><%= DashboardTimbraronEntrada %></strong> · Sin timbrar: <strong><%= DashboardSinTimbrarEntrada %></strong></div>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="tab-vacaciones" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Vacaciones, reposos y ausencias</h3>
                            <p>Situaciones fuera de jornada.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartAusencias"></canvas></div>
                    <div class="chart-foot">Vacaciones: <strong><%= DashboardVacacionesActivas %></strong> · Reposos: <strong><%= DashboardRepososPendientes %></strong></div>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="tab-reportes" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Resumen mensual</h3>
                            <p>Control general del mes.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartReportSummary"></canvas></div>
                    <div class="chart-foot">Gráfico polar de focos administrativos.</div>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="tab-rol-pagos" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Horas extra por colaborador</h3>
                            <p>Solo personal con horas extra.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartHorasExtra"></canvas></div>
                    <div class="chart-foot"><%= DashboardHorasExtraResumenHtml %></div>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="tab-gerencial" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Minutos atrasados</h3>
                            <p>Solo colaboradores con atraso.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartAtrasos"></canvas></div>
                    <div class="chart-foot"><%= DashboardAtrasosResumenHtml %></div>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="tab-multas" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Multas por colaborador</h3>
                            <p>Solo personal con multa.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartMultas"></canvas></div>
                    <div class="chart-foot"><%= DashboardMultasResumenHtml %></div>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="topbar-mensajes" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Mensajes pendientes</h3>
                            <p>ToDo y revisión interna.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartMensajes"></canvas></div>
                    <div class="chart-foot"><%= DashboardMensajesResumenHtml %></div>
                </div>

                <div class="admin-card chart-card span-4 events-card dashboard-nav-card" data-dashboard-tab="tab-eventos" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Próximos eventos</h3>
                            <p>Agenda operativa.</p>
                        </div>
                    </div>
                    <%= DashboardEventosHtml %>
                </div>

                <div class="admin-card chart-card span-4 dashboard-nav-card" data-dashboard-tab="tab-ficha" role="button" tabindex="0">
                    <div class="card-header compact-header">
                        <div>
                            <h3>Distribución por área</h3>
                            <p>Equipo configurado.</p>
                        </div>
                    </div>
                    <div class="chart-wrap compact-chart"><canvas id="chartAreaDistribution"></canvas></div>
                    <div class="chart-foot">Vista de composición interna.</div>
                </div>

                <div class="admin-card span-12 personal-quick-view">
                    <div class="card-header">
                        <div>
                            <h3>Vista rápida por colaborador</h3>
                            <p>Se mantiene solo como apoyo interno del code-behind.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlPersonalUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlPersonalUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                        </div>
                    </div>
                    <asp:Literal ID="litPersonalResumen" runat="server"></asp:Literal>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelHorarios" runat="server">
        <section id="sec-horarios" class="admin-section horarios-section">


            <asp:PlaceHolder ID="panelHorarioDiario" runat="server">
            <div id="horarios-diario" class="horarios-pane">
                <div class="horarios-work-grid">
                    <div class="horarios-pending-stack">
                        <div class="horarios-card horarios-card-orange horarios-table-card">
                            <div class="horarios-card-head">
                                <div class="horarios-card-title">
                                    <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/><line x1="10" y1="9" x2="8" y2="9"/></svg></span>
                                    <div>
                                        <h3>Solicitudes del personal</h3>
                                        <p>Permisos, atrasos y novedades enviadas por cada colaborador para aprobar o rechazar.</p>
                                    </div>
                                </div>
                                <div class="horarios-card-actions">
                                    <div class="horarios-filter-field">
                                        <label for="<%= ddlTipoSolicitud.ClientID %>">Tipo</label>
                                        <asp:DropDownList ID="ddlTipoSolicitud" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlTipoSolicitud_SelectedIndexChanged"></asp:DropDownList>
                                    </div>
                                    <span class="horarios-badge"><asp:Label ID="lblSolicitudesCount" runat="server" Text="0"></asp:Label> pendientes</span>
                                </div>
                            </div>
                            <div class="table-wrap">
                                <asp:GridView ID="gridSolicitudes" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" ShowHeaderWhenEmpty="true" OnRowCommand="gridSolicitudes_RowCommand" OnRowDataBound="gridSolicitudes_RowDataBound" OnPageIndexChanging="gridSolicitudes_PageIndexChanging" DataKeyNames="IdNovedad,MinutosSolicitados" AllowPaging="true" PageSize="10">
                                    <Columns>
                                        <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                        <asp:BoundField DataField="SubTipo" HeaderText="Tipo" />
                                        <asp:BoundField DataField="FechaInicio" HeaderText="Inicio" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                        <asp:BoundField DataField="FechaFin" HeaderText="Fin" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                        <asp:BoundField DataField="MinutosSolicitados" HeaderText="Min." />
                                        <asp:BoundField DataField="Observacion" HeaderText="Motivo" />
                                        <asp:TemplateField HeaderText="Acciones">
                                            <ItemTemplate>
                                                <div style="display:flex; gap:6px; flex-wrap:nowrap; align-items:center;">
                                                    <asp:Button ID="btnAprobarDirecto" runat="server" CommandName="AprobarRapido" CommandArgument='<%# ((GridViewRow)Container).RowIndex %>' CssClass="btn-action btn-approve" Text="Aprobar" OnClientClick="mostrarLoadingOverlay('Aprobando...');" />
                                                    <asp:Button ID="btnRechazarDirecto" runat="server" CommandName="RechazarRapido" CommandArgument='<%# ((GridViewRow)Container).RowIndex %>' CssClass="btn-action btn-reject" Text="Rechazar" OnClientClick="mostrarLoadingOverlay('Rechazando...');" />
                                                    <asp:Button ID="btnCompletarEvento" runat="server" CommandName="CompletarRapido" CommandArgument='<%# ((GridViewRow)Container).RowIndex %>' CssClass="btn-action btn-approve" Text="Completar" OnClientClick="mostrarLoadingOverlay('Completando...');" />
                                                </div>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <PagerStyle CssClass="rrhh-pager" />
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No hay solicitudes del personal pendientes.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </div>

                        <div class="horarios-card horarios-card-blue horarios-table-card">
                            <div class="horarios-card-head">
                                <div class="horarios-card-title">
                                    <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M10.29 3.86 1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg></span>
                                    <div>
                                        <h3>Ausencias automáticas</h3>
                                        <p>Inactividad detectada por el sistema para revisión rápida sin mezclarla con las solicitudes del colaborador.</p>
                                    </div>
                                </div>
                                <span class="horarios-badge"><%= TotalAusenciasAutomaticasPendientes %> automáticas</span>
                            </div>
                            <div class="table-wrap">
                                <asp:GridView ID="gridAusenciasAutomaticas" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" ShowHeaderWhenEmpty="true" OnRowCommand="gridSolicitudes_RowCommand" OnRowDataBound="gridSolicitudes_RowDataBound" OnPageIndexChanging="gridSolicitudes_PageIndexChanging" DataKeyNames="IdNovedad,MinutosSolicitados" AllowPaging="true" PageSize="10">
                                    <Columns>
                                        <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                        <asp:BoundField DataField="SubTipo" HeaderText="Tipo" />
                                        <asp:BoundField DataField="FechaInicio" HeaderText="Inicio" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                        <asp:BoundField DataField="FechaFin" HeaderText="Fin" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                        <asp:BoundField DataField="MinutosSolicitados" HeaderText="Min." />
                                        <asp:BoundField DataField="Observacion" HeaderText="Motivo" />
                                        <asp:TemplateField HeaderText="Acciones">
                                            <ItemTemplate>
                                                <div style="display:flex; gap:6px; flex-wrap:nowrap; align-items:center;">
                                                    <asp:Button ID="btnAprobarDirecto" runat="server" CommandName="AprobarRapido" CommandArgument='<%# ((GridViewRow)Container).RowIndex %>' CssClass="btn-action btn-approve" Text="Aprobar" OnClientClick="mostrarLoadingOverlay('Aprobando...');" />
                                                    <asp:Button ID="btnRechazarDirecto" runat="server" CommandName="RechazarRapido" CommandArgument='<%# ((GridViewRow)Container).RowIndex %>' CssClass="btn-action btn-reject" Text="Rechazar" OnClientClick="mostrarLoadingOverlay('Rechazando...');" />
                                                    <asp:Button ID="btnCompletarEvento" runat="server" CommandName="CompletarRapido" CommandArgument='<%# ((GridViewRow)Container).RowIndex %>' CssClass="btn-action btn-approve" Text="Completar" OnClientClick="mostrarLoadingOverlay('Completando...');" />
                                                </div>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <PagerStyle CssClass="rrhh-pager" />
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No hay ausencias automáticas por revisar.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <div class="horarios-card horarios-card-blue horarios-daily-summary">
                        <div class="horarios-card-head">
                            <div class="horarios-card-title">
                                <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/></svg></span>
                                <div>
                                    <h3>Resumen del control diario</h3>
                                    <p>Indicadores para saber si el módulo está al día.</p>
                                </div>
                            </div>
                        </div>
                        <div class="horarios-metrics-grid">
                            <div class="horarios-kpi">
                                <div class="horarios-kpi-main"><span class="horarios-kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg></span><div><strong><%= TotalPersonalConHorario %></strong><span>Horarios configurados</span></div></div>
                            </div>
                            <div class="horarios-kpi kpi-green">
                                <div class="horarios-kpi-main"><span class="horarios-kpi-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/><circle cx="12" cy="10" r="3"/></svg></span><div><strong><%= TotalMarcacionesMes %></strong><span>Marcaciones del mes</span></div></div>
                            </div>
                        </div>
                        <div class="horarios-summary-list">
                            <div class="horarios-summary-row"><span>Periodo de análisis</span><strong><%= NombrePeriodoReporte %></strong></div>
                            <div class="horarios-summary-row"><span>Solicitudes del personal</span><strong><%= TotalSolicitudesEmpleadoPendientes %></strong></div>
                            <div class="horarios-summary-row"><span>Ausencias automáticas</span><strong><%= TotalAusenciasAutomaticasPendientes %></strong></div>
                            <div class="horarios-summary-row"><span>Acción recomendada</span><strong>Revisar novedades</strong></div>
                        </div>
                        <div class="horarios-inline-note" style="margin-top:12px;">
                            <strong>i</strong>
                            <div>Este panel conserva la lógica actual de aprobación rápida, auditoría y recarga de reportes. Solo está mejor ordenado para revisar más rápido.</div>
                        </div>
                    </div>
                </div>
            </div>
            </asp:PlaceHolder>

            <asp:PlaceHolder ID="panelHorarioConfig" runat="server">
            <div id="horarios-config" class="horarios-pane">
                <div class="horarios-config-grid">
                    <div class="horarios-card horarios-card-teal">
                        <div class="horarios-card-head">
                            <div class="horarios-card-title">
                                <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/></svg></span>
                                <div>
                                    <h3>Fin de semana global</h3>
                                    <p>Fechas habilitadas para marcar fuera de semana.</p>
                                </div>
                            </div>
                        </div>

                        <label class="horarios-toggle-line">
                            <span>
                                <span class="label-like">Permiso global</span>
                                <small style="display:block;color:#64748b;font-weight:700;margin-top:2px;">Activa el uso de sábados autorizados.</small>
                            </span>
                            <asp:CheckBox ID="chkPermiteFinSemana" runat="server" />
                        </label>

                        <div class="horarios-inline-note" style="margin:12px 0;">
                            <strong>i</strong>
                            <div><b>Regla de lunch para fin de semana:</b> con una jornada bruta de 4 horas o m&aacute;s se requieren 30 min; con menos de 4 horas, 15 min. En la auditor&iacute;a de horas extra se descuenta el mayor valor entre el lunch registrado y el requerido.</div>
                        </div>

                        <div id="panelFinSemanaGlobal">
                            <div class="horarios-calendar-layout">
                                <div>
                                    <div class="calendar-box horarios-calendar-box" id="calendarFinSemanaGlobal"></div>
                                    <div id="finSemanaGlobalSeleccionada" class="selected-dates horarios-selected-panel"></div>
                                </div>
                                <div class="horarios-empty-gap">
                                    <div class="horarios-inline-note">
                                        <strong>i</strong>
                                        <div>Solo los sábados listados aquí estarán habilitados para timbrar. Si una fecha no aparece en la lista, queda bloqueada.</div>
                                    </div>
                                    <div class="toolbar" style="margin-top:0;">
                                        <div class="toolbar-group">
                                            <asp:TextBox ID="txtFechaFinSemanaGlobal" runat="server" CssClass="form-control" Style="display:none;"></asp:TextBox>
                                            <asp:Button ID="btnAgregarFinSemanaGlobal" runat="server" CssClass="btn-primary-soft" Text="Agregar sábados seleccionados" OnClick="btnAgregarFinSemanaGlobal_Click" />
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <div class="table-wrap" style="margin-top:12px;">
                                <asp:GridView ID="gridFinSemanaGlobal" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" DataKeyNames="IdFechaFinSemana" OnRowDeleting="gridFinSemanaGlobal_RowDeleting">
                                    <Columns>
                                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                        <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                        <asp:TemplateField HeaderText="Acción">
                                            <ItemTemplate>
                                                <asp:Button ID="btnEliminarFinSemana" runat="server" CommandName="Delete" Text="Quitar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Quitar esta fecha de fin de semana habilitada?');" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No hay fines de semana habilitados todavía.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <div class="horarios-card horarios-card-green">
                        <div class="horarios-card-head">
                            <div class="horarios-card-title">
                                <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg></span>
                                <div>
                                    <h3>Configuración del colaborador</h3>
                                    <p>Sueldo base, entradas tempranas y tipo de horario asignado.</p>
                                </div>
                            </div>
                        </div>

                        <div class="horarios-form-grid">
                            <div class="field span-12">
                                <label>Seleccione colaborador</label>
                                <asp:DropDownList ID="ddlUsuariosHorario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlUsuariosHorario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                            <div class="field span-6">
                                <label>Sueldo base</label>
                                <asp:TextBox ID="txtSueldoColaborador" runat="server" CssClass="form-control" placeholder="0.00"></asp:TextBox>
                            </div>
                            <div class="field span-6">
                                <label>Tipo de horario</label>
                                <asp:DropDownList ID="ddlTipoHorarioColaborador" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlTipoHorarioColaborador_SelectedIndexChanged">
                                    <asp:ListItem Value="REGULAR">Regular</asp:ListItem>
                                    <asp:ListItem Value="ESPECIAL">Especial</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="span-12">
                                <label class="horarios-check-line">
                                    <asp:CheckBox ID="chkPermitirEntradaTemprana" runat="server" />
                                    <span>Permitir acceso antes de la hora por fechas</span>
                                </label>
                            </div>
                        </div>

                        <div id="panelEntradaTemprana" style="margin-top:14px;">
                            <asp:HiddenField ID="hfFechasEntradaTemprana" runat="server" />
                            <div class="horarios-panel-split">
                                <div>
                                    <div class="calendar-box horarios-calendar-box" id="calendarEntradaTemprana"></div>
                                    <div id="entradaTempranaSeleccionadas" class="selected-dates horarios-selected-panel"></div>
                                </div>
                                <div class="horarios-empty-gap">
                                    <div class="horarios-inline-note">
                                        <strong>i</strong>
                                        <div>Selecciona las fechas en las que el colaborador puede registrar entrada antes de su horario normal.</div>
                                    </div>
                                    <div class="toolbar" style="margin-top:0;">
                                        <div class="toolbar-group">
                                            <asp:TextBox ID="txtFechaEntradaTemprana" runat="server" CssClass="form-control" Style="display:none;"></asp:TextBox>
                                            <asp:Button ID="btnAgregarEntradaTemprana" runat="server" CssClass="btn-primary-soft" Text="Agregar fechas seleccionadas" OnClick="btnAgregarEntradaTemprana_Click" />
                                        </div>
                                    </div>
                                </div>
                            </div>
                            <div class="table-wrap" style="margin-top:12px;">
                                <asp:GridView ID="gridEntradaTemprana" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" DataKeyNames="IdFechaEntradaTemprana" OnRowDeleting="gridEntradaTemprana_RowDeleting">
                                    <Columns>
                                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                        <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                        <asp:TemplateField HeaderText="Acción">
                                            <ItemTemplate>
                                                <asp:Button ID="btnEliminarEntradaTemprana" runat="server" CommandName="Delete" Text="Quitar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Quitar esta fecha de entrada temprana?');" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No hay fechas especiales de entrada anticipada para este colaborador.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </div>

                        <div id="panelHorarioEspecial" style="margin-top:14px; display:none;">
                            <asp:HiddenField ID="hfFechasHorarioEspecial" runat="server" />
                            <div class="horarios-panel-split">
                                <div>
                                    <div class="calendar-box horarios-calendar-box" id="calendarHorarioEspecial"></div>
                                    <div id="horarioEspecialSeleccionadas" class="selected-dates horarios-selected-panel"></div>
                                </div>
                                <div class="horarios-empty-gap">
                                    <div class="horarios-inline-note">
                                        <strong>i</strong>
                                        <div>Selecciona las fechas en las que el colaborador sí debe trabajar. Las fechas no activadas se consideran descanso.</div>
                                    </div>
                                    <div class="toolbar" style="margin-top:0;">
                                        <div class="toolbar-group">
                                            <asp:TextBox ID="txtFechaHorarioEspecial" runat="server" CssClass="form-control" Style="display:none;"></asp:TextBox>
                                            <asp:Button ID="btnAgregarHorarioEspecial" runat="server" CssClass="btn-primary-soft" Text="Guardar fechas especiales" OnClick="btnAgregarHorarioEspecial_Click" />
                                        </div>
                                    </div>
                                </div>
                            </div>
                            <div class="table-wrap" style="margin-top:12px;">
                                <asp:GridView ID="gridHorarioEspecial" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" DataKeyNames="IdCalendario" OnRowDeleting="gridHorarioEspecial_RowDeleting">
                                    <Columns>
                                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                        <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                        <asp:TemplateField HeaderText="Acción">
                                            <ItemTemplate>
                                                <asp:Button ID="btnEliminarHorarioEspecial" runat="server" CommandName="Delete" Text="Quitar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Quitar esta fecha especial?');" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No hay fechas configuradas para horario especial.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </div>

                        <div class="horarios-actions-row">
                            <asp:Button ID="btnGuardarConfiguracionUsuario" runat="server" CssClass="btn-primary-soft horarios-primary-save" Text="Guardar configuración del colaborador" OnClick="btnGuardarConfiguracionUsuario_Click" />
                        </div>
                    </div>
                </div>

                <div id="cardHorarioSemanal" class="horarios-card horarios-card-purple">
                    <div class="horarios-card-head">
                        <div class="horarios-card-title">
                            <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg></span>
                            <div>
                                <h3>Horario semanal del colaborador</h3>
                                <p>Configura el horario regular por día o aplica el mismo horario de lunes a viernes.</p>
                            </div>
                        </div>
                    </div>
                    <div class="horarios-week-grid">
                        <div class="horarios-card" style="box-shadow:none; background:#fbfdff;">
                            <div class="horarios-form-grid">
                                <div class="field span-12">
                                    <label>Día de la semana</label>
                                    <asp:DropDownList ID="ddlDiaSemana" runat="server" CssClass="form-control">
                                        <asp:ListItem Value="0">Todos (lunes a viernes)</asp:ListItem>
                                        <asp:ListItem Value="1">Lunes</asp:ListItem>
                                        <asp:ListItem Value="2">Martes</asp:ListItem>
                                        <asp:ListItem Value="3">Miércoles</asp:ListItem>
                                        <asp:ListItem Value="4">Jueves</asp:ListItem>
                                        <asp:ListItem Value="5">Viernes</asp:ListItem>
                                        <asp:ListItem Value="6">Sábado</asp:ListItem>
                                        <asp:ListItem Value="7">Domingo</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                                <div class="field span-6">
                                    <label>Hora entrada</label>
                                    <asp:TextBox ID="txtHoraEntrada" runat="server" Text="09:00" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                                <div class="field span-6">
                                    <label>Hora salida</label>
                                    <asp:TextBox ID="txtHoraSalida" runat="server" Text="18:00" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                                <div class="field span-6">
                                    <label>Salida almuerzo</label>
                                    <asp:TextBox ID="txtSalidaAlmuerzo" runat="server" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                                <div class="field span-6">
                                    <label>Entrada almuerzo</label>
                                    <asp:TextBox ID="txtEntradaAlmuerzo" runat="server" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                            </div>
                        </div>
                        <div class="table-wrap">
                            <asp:GridView ID="gridHorarios" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" DataKeyNames="IdHorario" OnRowDeleting="gridHorarios_RowDeleting" OnRowCommand="gridHorarios_RowCommand">
                                <Columns>
                                    <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                    <asp:TemplateField HeaderText="Entrada">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraEntrada")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Salida almuerzo">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraSalidaAlmuerzo")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Entrada almuerzo">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraEntradaAlmuerzo")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Salida">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraSalida")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Acción">
                                        <ItemTemplate>
                                            <div style="display:flex; gap:6px; flex-wrap:wrap;">
                                                <asp:Button ID="btnEditarHorario" runat="server" CommandName="EditarHorario" CommandArgument='<%# Eval("IdHorario") %>' Text="Editar" CssClass="btn-action btn-approve" />
                                                <asp:Button ID="btnEliminarHorario" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Seguro que deseas eliminar este horario?');" />
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                                <EmptyDataTemplate>
                                    <div class="rrhh-empty">Este colaborador no tiene horarios específicos configurados todavía.</div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </div>
                            <div class="horarios-users-field horarios-users-wide">
                                <div class="horarios-users-head">
                                    <div>
                                        <span class="label-like">Aplicar horario a colaboradores</span>
                                        <p>Marca los colaboradores que recibirán este horario. Si no marcas ninguno, se usará el colaborador seleccionado arriba.</p>
                                    </div>
                                    <div class="horarios-users-tools">
                                        <button type="button" class="btn-action" onclick="toggleHorarioChecks(true); return false;">Marcar todos</button>
                                        <button type="button" class="btn-action btn-reject" onclick="toggleHorarioChecks(false); return false;">Limpiar</button>
                                    </div>
                                </div>
                                <div class="horarios-users-panel people-check-panel">
                                    <asp:CheckBoxList ID="cblHorarioUsuarios" runat="server" CssClass="horarios-users-list people-check-list" RepeatColumns="6" RepeatDirection="Horizontal" RepeatLayout="Table"></asp:CheckBoxList>
                                </div>
                            </div>

                            <div class="horarios-actions-row">
                                <asp:Button ID="btnGuardarHorario" runat="server" CssClass="btn-primary-soft" Text="Guardar horario" OnClick="btnGuardarHorario_Click" />
                            </div>

                </div>
            </div>
            </asp:PlaceHolder>

            <asp:PlaceHolder ID="panelHorarioReportes" runat="server">
            <div id="horarios-reportes" class="horarios-pane">
                <div class="horarios-report-shell">
                    <div class="horarios-card horarios-card-blue">
                        <div class="horarios-card-head">
                            <div class="horarios-card-title">
                                <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><polyline points="23 6 13.5 15.5 8.5 10.5 1 18"/><polyline points="17 6 23 6 23 12"/></svg></span>
                                <div>
                                    <h3>Reportes de jornadas y diferencias</h3>
                                    <p>Genera reportes diarios o mensuales y exporta a Excel sin cambiar el flujo actual.</p>
                                </div>
                            </div>
                        </div>
                        <div class="toolbar" data-filtros-auto="1">
                            <div class="toolbar-group">
                                <div class="field">
                                    <label>Tipo de reporte</label>
                                    <asp:DropDownList ID="ddlTipoReporte" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlTipoReporte_SelectedIndexChanged">
                                        <asp:ListItem Value="Diario">Reporte diario detallado</asp:ListItem>
                                        <asp:ListItem Value="Mensual">Reporte mensual acumulado</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                                <asp:PlaceHolder ID="phFiltroDiario" runat="server" Visible="true">
                                    <div class="field">
                                        <label>Fecha</label>
                                        <asp:TextBox ID="txtFechaReporte" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                                    </div>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder ID="phFiltroMensual" runat="server" Visible="false">
                                    <div class="field">
                                        <label>Año</label>
                                        <asp:DropDownList ID="ddlAnio" runat="server" CssClass="form-control">
                                            <asp:ListItem>2026</asp:ListItem>
                                            <asp:ListItem>2025</asp:ListItem>
                                            <asp:ListItem>2024</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>
                                    <div class="field">
                                        <label>Mes</label>
                                        <asp:DropDownList ID="ddlMes" runat="server" CssClass="form-control">
                                            <asp:ListItem Value="1">Enero</asp:ListItem>
                                            <asp:ListItem Value="2">Febrero</asp:ListItem>
                                            <asp:ListItem Value="3">Marzo</asp:ListItem>
                                            <asp:ListItem Value="4">Abril</asp:ListItem>
                                            <asp:ListItem Value="5">Mayo</asp:ListItem>
                                            <asp:ListItem Value="6">Junio</asp:ListItem>
                                            <asp:ListItem Value="7">Julio</asp:ListItem>
                                            <asp:ListItem Value="8">Agosto</asp:ListItem>
                                            <asp:ListItem Value="9">Septiembre</asp:ListItem>
                                            <asp:ListItem Value="10">Octubre</asp:ListItem>
                                            <asp:ListItem Value="11">Noviembre</asp:ListItem>
                                            <asp:ListItem Value="12">Diciembre</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>
                                </asp:PlaceHolder>
                            </div>
                            <div class="toolbar-group">
                                <asp:Button ID="btnFiltrar" runat="server" CssClass="btn-primary-soft" Text="Generar" OnClick="btnFiltrar_Click" data-consultar-auto="1" CausesValidation="false" />
                                <asp:Button ID="btnExportar" runat="server" CssClass="btn-primary-soft" Text="Exportar Excel" OnClick="btnExportar_Click" OnClientClick="return exportarReporteExcel();" CausesValidation="false" UseSubmitBehavior="false" />
                            </div>
                        </div>
                    </div>

                    <div class="horarios-card horarios-card-teal horarios-table-card">
                        <asp:PlaceHolder ID="phGridDiario" runat="server">
                            <div class="table-wrap">
                                <asp:GridView ID="gridReporteDiario" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None">
                                    <Columns>
                                        <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                        <asp:BoundField DataField="HoraEntrada" HeaderText="Ingreso" DataFormatString="{0:HH:mm}" />
                                        <asp:BoundField DataField="HoraSalidaAlmuerzo" HeaderText="Sal. Almuerzo" DataFormatString="{0:HH:mm}" />
                                        <asp:BoundField DataField="HoraEntradaAlmuerzo" HeaderText="Reg. Almuerzo" DataFormatString="{0:HH:mm}" />
                                        <asp:BoundField DataField="HoraSalida" HeaderText="Salida" DataFormatString="{0:HH:mm}" />
                                        <asp:TemplateField HeaderText="Almuerzo">
                                            <ItemTemplate>
                                                <%# Eval("MinutosAlmuerzo") != DBNull.Value ? Eval("MinutosAlmuerzo") + " min" : "--" %>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="Total lab.">
                                            <ItemTemplate>
                                                <%# Eval("MinutosTrabajados") != DBNull.Value ? Math.Round(Convert.ToInt32(Eval("MinutosTrabajados"))/60.0, 1) + " hrs" : "--" %>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="MinutosConcedidos" HeaderText="Min. concedidos" />
                                        <asp:BoundField DataField="MinutosUtilizados" HeaderText="Min. usados" />
                                        <asp:TemplateField HeaderText="Diferencia">
                                            <ItemTemplate>
                                                <span style='<%# ObtenerEstiloMinutosReporte(Eval("MinutosDiferencia")) %>'><%# FormatearMinutosReporte(Eval("MinutosDiferencia")) %></span>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="JustificacionesPendientes" HeaderText="Just. pend." />
                                        <asp:BoundField DataField="JustificacionesAprobadas" HeaderText="Just. aprob." />
                                        <asp:BoundField DataField="AusenciasLaborales" HeaderText="Aus. lab." />
                                        <asp:BoundField DataField="AusenciasAutomaticas" HeaderText="Aus. auto." />
                                    </Columns>
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No se encontraron registros para la fecha seleccionada.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder ID="phGridMensual" runat="server" Visible="false">
                            <div class="table-wrap">
                                <asp:GridView ID="gridReporteMensual" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None">
                                    <Columns>
                                        <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                        <asp:BoundField DataField="DiasLaborados" HeaderText="Días laborados" />
                                        <asp:TemplateField HeaderText="Horas trabajadas">
                                            <ItemTemplate>
                                                <%# FormatearHorasReporte(Eval("HorasTrabajadas")) %>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="NumeroPermisos" HeaderText="N° permisos" />
                                        <asp:TemplateField HeaderText="Horas autorizadas">
                                            <ItemTemplate>
                                                <%# FormatearHorasReporte(Eval("HorasAutorizadas")) %>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="AusenciasLaborales" HeaderText="Aus. lab." />
                                        <asp:BoundField DataField="AusenciasDetectadas" HeaderText="Aus. auto." />
                                        <asp:BoundField DataField="MinutosConcedidos" HeaderText="Min. concedidos" />
                                        <asp:BoundField DataField="MinutosUtilizados" HeaderText="Min. usados" />
                                        <asp:TemplateField HeaderText="Diferencia acumulada">
                                            <ItemTemplate>
                                                <span style='<%# ObtenerEstiloMinutosReporte(Eval("DiferenciaAcumulada")) %>'><%# FormatearMinutosReporte(Eval("DiferenciaAcumulada")) %></span>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="JustificacionesPendientes" HeaderText="Just. pend." />
                                        <asp:BoundField DataField="JustificacionesAprobadas" HeaderText="Just. aprob." />
                                    </Columns>
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No se encontraron registros para el mes y año seleccionados.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </asp:PlaceHolder>
                    </div>
                </div>
            </div>
            </asp:PlaceHolder>

            <asp:PlaceHolder ID="panelHorarioAuditoria" runat="server">
            <div id="horarios-auditoria" class="horarios-pane">
                <div class="horarios-audit-shell">
                    <div class="horarios-card horarios-card-red">
                        <div class="horarios-card-head">
                            <div class="horarios-card-title">
                                <span class="horarios-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/><path d="m9 12 2 2 4-4"/></svg></span>
                                <div>
                                    <h3>Auditoría e historial de modificaciones</h3>
                                    <p>Traza de cambios en horarios, configuraciones y aprobaciones.</p>
                                </div>
                            </div>
                        </div>
                        <div class="toolbar" data-filtros-auto="1">
                            <div class="toolbar-group">
                                <div class="field">
                                    <label>Colaborador</label>
                                    <asp:DropDownList ID="ddlAuditoriaUsuario" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                                <div class="field">
                                    <label>Fecha desde</label>
                                    <asp:TextBox ID="txtAuditoriaDesde" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                                </div>
                                <div class="field">
                                    <label>Fecha hasta</label>
                                    <asp:TextBox ID="txtAuditoriaHasta" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                                </div>
                            </div>
                            <div class="toolbar-group">
                                <asp:Button ID="btnFiltrarAuditoria" runat="server" CssClass="btn-primary-soft" Text="Filtrar" OnClick="btnFiltrarAuditoria_Click" data-consultar-auto="1" CausesValidation="false" />
                                <asp:Button ID="btnLimpiarAuditoria" runat="server" CssClass="btn-primary-soft" Text="Limpiar" OnClick="btnLimpiarAuditoria_Click" />
                                <button type="button" class="btn-primary-soft" onclick="return exportarAuditoria('excel');">Excel</button>
                                <button type="button" class="btn-primary-soft" onclick="return exportarAuditoria('pdf');">PDF</button>
                            </div>
                        </div>
                    </div>

                    <div class="horarios-card horarios-card-orange horarios-table-card">
                        <div class="table-wrap">
                            <asp:GridView ID="gridAuditoria" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" AllowPaging="true" PageSize="10" OnPageIndexChanging="gridAuditoria_PageIndexChanging">
                                <Columns>
                                    <asp:BoundField DataField="FechaHora" HeaderText="Fecha y hora" DataFormatString="{0:dd/MM/yyyy HH:mm:ss}" />
                                    <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                    <asp:BoundField DataField="AccionRealizada" HeaderText="Acción auditada" />
                                    <asp:BoundField DataField="Motivo" HeaderText="Detalle / justificación" />
                                    <asp:BoundField DataField="NombreAprobador" HeaderText="Administrador / aprobador" NullDisplayText="Sistema / Usuario" />
                                </Columns>
                                <PagerStyle CssClass="rrhh-pager" />
                                <EmptyDataTemplate>
                                    <div class="rrhh-empty">No hay registros de auditoría almacenados.</div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </div>
            </asp:PlaceHolder>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelVacaciones" runat="server">
        <section id="sec-vacaciones" class="admin-section section-polished section-vacaciones">
            <div class="admin-grid record-split-layout">
                <div class="admin-card span-5">
                    <div class="card-header">
                        <div>
                            <h3>Control de vacaciones</h3>
                            <p>Registro alineado al archivo de control y su cálculo por periodo.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlVacacionesUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlVacacionesUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                            <div class="field">
                                <label>Fecha de Ingreso</label>
                                <asp:Label ID="lblFechaIngresoVacaciones" runat="server" CssClass="form-control" style="background-color: #f8fafc; border: 1px solid #cbd5e1; padding: 0 12px; display: inline-flex; align-items: center; min-width: 140px; color: #1e293b; font-weight: 500; height: 36px; white-space: nowrap;"></asp:Label>
                            </div>
                        </div>
                    </div>
                    <asp:Literal ID="litVacacionesFormulario" runat="server"></asp:Literal>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:TextBox ID="txtFechaVacaciones" runat="server" CssClass="form-control" Style="display:none;"></asp:TextBox>
                            <asp:Button ID="btnGuardarVacaciones" runat="server" CssClass="btn-primary-soft" Text="Guardar solicitud de vacaciones" OnClick="btnGuardarVacaciones_Click" />
                        </div>
                    </div>
                </div>
                <div class="admin-card span-7">
                    <div class="card-header">
                        <div>
                            <h3>Historial de vacaciones</h3>
                            <p>Solicitud, retorno, saldo y estado del periodo.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridVacaciones" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="IdVacacion" OnRowDeleting="gridVacaciones_RowDeleting">
                            <Columns>
                                <asp:BoundField DataField="FechaInicio" HeaderText="Inicio" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="FechaRetorno" HeaderText="Retorno" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="DiasSolicitados" HeaderText="Días" DataFormatString="{0:0.##}" />
                                <asp:BoundField DataField="HorasSolicitadas" HeaderText="Horas" DataFormatString="{0:0.##}" />
                                <asp:BoundField DataField="EstadoSolicitud" HeaderText="Estado" />
                                <asp:BoundField DataField="SaldoAcumulado" HeaderText="Saldo" DataFormatString="{0:0.##}" />
                                <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnEliminarVacacion" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Eliminar este registro de vacaciones?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay solicitudes de vacaciones registradas para este colaborador.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelVestimenta" runat="server">
        <section id="sec-vestimenta" class="admin-section section-polished section-vestimenta">
            <div class="admin-grid vestimenta-layout">
                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Control de uniformes</h3>
                            <p>Estado, renovación, pedido y costo como en la hoja de uniformes.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field vestimenta-users-field">
                                <label>Colaboradores</label>
                                <div class="vestimenta-users-tools">
                                    <button type="button" class="btn-action btn-vest-select-all" onclick="toggleVestimentaChecks(true); return false;">
                                        <svg viewBox="0 0 24 24" aria-hidden="true"><polyline points="9 11 12 14 22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/></svg>
                                        <span>Marcar todos</span>
                                    </button>
                                    <button type="button" class="btn-action btn-vest-clear" onclick="toggleVestimentaChecks(false); return false;">
                                        <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="10"/><line x1="15" y1="9" x2="9" y2="15"/><line x1="9" y1="9" x2="15" y2="15"/></svg>
                                        <span>Limpiar</span>
                                    </button>
                                </div>
                                <div class="vestimenta-users-panel">
                                    <asp:CheckBoxList ID="cblVestimentaUsuarios" runat="server" CssClass="vestimenta-users-list people-check-list" RepeatColumns="6" RepeatDirection="Horizontal" RepeatLayout="Table"></asp:CheckBoxList>
                                </div>
                                <p class="vestimenta-users-help">La configuración se guardará para todos los colaboradores marcados.</p>
                            </div>
                        </div>
                    </div>
                    <asp:Literal ID="litVestimentaFormulario" runat="server"></asp:Literal>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnActualizarVestimentaSeleccion" runat="server" CssClass="btn-action" Text="Ver seleccionados" OnClick="btnActualizarVestimentaSeleccion_Click" />
                            <asp:Button ID="btnGuardarVestimenta" runat="server" CssClass="btn-primary-soft" Text="Guardar registro de uniforme" OnClick="btnGuardarVestimenta_Click" />
                        </div>
                    </div>
                </div>
                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Historial de uniformes</h3>
                            <p>Seguimiento de estado, renovación y saldo pendiente.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridVestimenta" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="IdVestimenta" OnRowDeleting="gridVestimenta_RowDeleting">
                            <Columns>
                                <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                <asp:BoundField DataField="FechaRegistro" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="TipoPrenda" HeaderText="Prenda" />
                                <asp:BoundField DataField="EstadoPrenda" HeaderText="Estado" />
                                <asp:BoundField DataField="DiaUso" HeaderText="Uso" />
                                <asp:BoundField DataField="FechaRenovacion" HeaderText="Renovación" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="SaldoPendiente" HeaderText="Saldo" DataFormatString="{0:0.00}" />
                                <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnEliminarVestimenta" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Eliminar esta observación?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay observaciones de vestimenta registradas.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelEventos" runat="server">
        <section id="sec-eventos" class="admin-section section-polished section-eventos">
            <div class="admin-grid record-split-layout">
                <div class="admin-card span-5">
                    <div class="card-header">
                        <span class="eventos-card-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/><line x1="12" y1="14" x2="12" y2="18"/><line x1="10" y1="16" x2="14" y2="16"/></svg></span>
                        <div>
                            <h3>Eventos administrativos</h3>
                            <p>Registra eventos simples para que aparezcan en el dashboard.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Tipo de evento</label>
                                <asp:DropDownList ID="ddlTipoEvento" runat="server" CssClass="form-control">
                                    <asp:ListItem Value="Cumpleaños">Cumpleaños</asp:ListItem>
                                    <asp:ListItem Value="Salida">Salida</asp:ListItem>
                                    <asp:ListItem Value="Reunión">Reunión</asp:ListItem>
                                    <asp:ListItem Value="Capacitación">Capacitación</asp:ListItem>
                                    <asp:ListItem Value="Integración">Integración</asp:ListItem>
                                    <asp:ListItem Value="Cita médica">Cita médica</asp:ListItem>
                                    <asp:ListItem Value="Comunicado">Comunicado</asp:ListItem>
                                    <asp:ListItem Value="Otro">Otro</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="field">
                                <label>Colaboradores</label>
                                <asp:DropDownList ID="ddlEventosUsuario" runat="server" CssClass="form-control"></asp:DropDownList>
                            </div>
                            <div class="field">
                                <label>Fecha</label>
                                <asp:TextBox ID="txtFechaEvento" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                            </div>
                            <div class="field">
                                <label>Ausencia (horas)</label>
                                <asp:TextBox ID="txtHorasAusenciaEvento" runat="server" TextMode="Number" step="0.5" min="0" max="24" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                    </div>
                    <div class="field">
                        <label>Motivo</label>
                        <asp:TextBox ID="txtMotivoEvento" runat="server" CssClass="admin-textarea" TextMode="MultiLine"></asp:TextBox>
                    </div>
                    <div class="toolbar eventos-actions-bar">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarEvento" runat="server" CssClass="btn-primary-soft" Text="Guardar evento" OnClick="btnGuardarEvento_Click" />
                        </div>
                    </div>
                </div>
                <div class="admin-card span-7">
                    <div class="card-header">
                        <span class="eventos-card-icon is-history" aria-hidden="true"><svg viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/><path d="m9 16 2 2 4-4"/></svg></span>
                        <div>
                            <h3>Historial de eventos</h3>
                            <p>Eventos registrados manualmente desde administrativo.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridEventos" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="IdEvento" OnRowDeleting="gridEventos_RowDeleting">
                            <Columns>
                                <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="TipoEvento" HeaderText="Evento" />
                                <asp:BoundField DataField="Motivo" HeaderText="Motivo" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnEliminarEvento" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Eliminar este evento?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay eventos administrativos registrados.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelMultas" runat="server">
        <section id="sec-multas" class="admin-section section-polished section-multas">
            <div class="admin-grid record-split-layout">
                <div class="admin-card span-5">
                    <div class="card-header">
                        <div>
                            <h3>Registro de multas</h3>
                            <p>Guarda fecha, valor y observación de cada multa.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlMultasUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlMultasUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                            <div class="field">
                                <label>Fecha</label>
                                <asp:TextBox ID="txtFechaMulta" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                    </div>
                    <div class="field">
                        <label>Valor</label>
                        <asp:TextBox ID="txtValorMulta" runat="server" TextMode="Number" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="field" style="margin-top:12px;">
                        <label>Observación</label>
                        <asp:TextBox ID="txtObservacionMulta" runat="server" CssClass="admin-textarea" TextMode="MultiLine"></asp:TextBox>
                    </div>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarMulta" runat="server" CssClass="btn-primary-soft" Text="Guardar multa" OnClick="btnGuardarMulta_Click" />
                        </div>
                    </div>
                </div>
                <div class="admin-card span-7">
                    <div class="card-header">
                        <div>
                            <h3>Historial de multas</h3>
                            <p>Detalle registrado para el colaborador seleccionado.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridMultas" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="IdMulta" OnRowDeleting="gridMultas_RowDeleting">
                            <Columns>
                                <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="Valor" HeaderText="Valor" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnEliminarMulta" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Eliminar esta multa?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay multas registradas para este colaborador.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelRolPagos" runat="server">
        <section id="sec-rol-pagos" class="admin-section section-polished">
            <div class="kpi-grid">
                <div class="kpi-card">
                    <span class="kpi-label">Total ingresos</span>
                    <span class="kpi-value"><%= RolPagosTotalIngresos.ToString("0.00") %></span>
                    <span class="kpi-help">Sueldo y rubros del rol.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Total egresos</span>
                    <span class="kpi-value"><%= RolPagosTotalEgresos.ToString("0.00") %></span>
                    <span class="kpi-help">IESS, multas y descuentos.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Total a recibir</span>
                    <span class="kpi-value"><%= RolPagosTotalRecibir.ToString("0.00") %></span>
                    <span class="kpi-help">Valor final a pagar.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Multas y sanciones</span>
                    <span class="kpi-value"><%= RolPagosTotalMultas.ToString("0.00") %></span>
                    <span class="kpi-help">Manual + cálculo por atraso.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Aporte IESS 9.45%</span>
                    <span class="kpi-value"><%= RolPagosTotalIess.ToString("0.00") %></span>
                    <span class="kpi-help">Calculado sobre la base aportable.</span>
                </div>
            </div>

            <div class="admin-grid">
                <div class="admin-card span-4">
                    <div class="card-header">
                        <div>
                            <h3>Datos base del colaborador</h3>
                            <p>Centro de costo y datos bancarios editables desde el mismo módulo.</p>
                        </div>
                    </div>
                    <div class="field">
                        <label>Colaborador</label>
                        <asp:DropDownList ID="ddlRolPagoUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlRolPagoUsuario_SelectedIndexChanged"></asp:DropDownList>
                    </div>
                    <div class="field" style="margin-top:12px;">
                        <label>Centro costo</label>
                        <asp:TextBox ID="txtRolPagoCentroCosto" runat="server" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="field" style="margin-top:12px;">
                        <label>Banco</label>
                        <asp:TextBox ID="txtRolPagoBanco" runat="server" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="field" style="margin-top:12px;">
                        <label># Cuenta</label>
                        <asp:TextBox ID="txtRolPagoNumeroCuenta" runat="server" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarRolPagoDatos" runat="server" CssClass="btn-primary-soft" Text="Guardar datos base" OnClick="btnGuardarRolPagoDatos_Click" />
                        </div>
                    </div>
                </div>

                <div class="admin-card span-5">
                    <div class="card-header">
                        <div>
                            <h3>Rubros manuales del período</h3>
                            <p>Valores que todavía no salen de forma automática se guardan por colaborador y mes.</p>
                        </div>
                    </div>
                    <div class="admin-grid" style="gap:12px;">
                        <div class="field span-6">
                            <label>Alimentación</label>
                            <asp:TextBox ID="txtRolPagoAlimentacion" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Bono de incentivo</label>
                            <asp:TextBox ID="txtRolPagoBonoIncentivo" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Anticipo</label>
                            <asp:TextBox ID="txtRolPagoAnticipo" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Descuentos varios</label>
                            <asp:TextBox ID="txtRolPagoDescuentosVarios" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Otros descuentos</label>
                            <asp:TextBox ID="txtRolPagoOtrosDescuentos" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Préstamo empleado</label>
                            <asp:TextBox ID="txtRolPagoPrestamoEmpleado" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                        </div>
                    </div>
                    <p class="muted-note" style="margin-top:12px;">Comisiones, décimo tercero, fondos de reserva y préstamo quirografario quedan pendientes de definición y por ahora se reflejan en 0.</p>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarRolPagoAjustes" runat="server" CssClass="btn-primary-soft" Text="Guardar rubros manuales" OnClick="btnGuardarRolPagoAjustes_Click" />
                        </div>
                    </div>
                </div>

                <div class="admin-card span-3">
                    <div class="card-header">
                        <div>
                            <h3>Parámetros nómina</h3>
                            <p>Base global para décimo cuarto mensualizado.</p>
                        </div>
                    </div>
                    <div class="field">
                        <label>SBU vigente</label>
                        <asp:TextBox ID="txtRolPagoSbu" runat="server" CssClass="form-control" TextMode="Number"></asp:TextBox>
                    </div>
                    <p class="muted-note" style="margin-top:12px;">El décimo cuarto se calcula como `SBU / 12`, proporcional a días trabajados sobre 30.</p>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarRolPagoParametros" runat="server" CssClass="btn-primary-soft" Text="Guardar SBU" OnClick="btnGuardarRolPagoParametros_Click" />
                        </div>
                    </div>
                </div>

                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h2>Rol de pagos</h2>
                            <p>Vista tabular basada en el formato de Excel de la empresa, con cálculo automático de sueldo, horas suplementarias, horas extraordinarias, multas, IESS y total a recibir.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Fecha de inicio</label>
                                <asp:TextBox ID="txtFechaInicioRolPagos" runat="server" Type="date" CssClass="form-control"></asp:TextBox>
                            </div>
                            <div class="field">
                                <label>Fecha de fin</label>
                                <asp:TextBox ID="txtFechaFinRolPagos" runat="server" Type="date" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="toolbar-group">
                            <asp:Button ID="btnFiltrarRolPagos" runat="server" CssClass="btn-primary-soft" Text="Actualizar rol" OnClick="btnFiltrarRolPagos_Click" />
                        </div>
                    </div>
                    <p class="muted-note" style="margin:0 0 14px 0;">El rol se genera por período mensual. Los rubros pendientes de definición se mantienen en 0 hasta completar su mapeo.</p>
                    <div class="table-wrap">
                        <asp:GridView ID="gridRolPagos" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="Cedula" HeaderText="Cédula" />
                                <asp:BoundField DataField="Empleado" HeaderText="Empleado" />
                                <asp:BoundField DataField="Cargo" HeaderText="Cargo" />
                                <asp:BoundField DataField="Departamento" HeaderText="Departamento" />
                                <asp:BoundField DataField="CentroCosto" HeaderText="Centro costo" />
                                <asp:BoundField DataField="Banco" HeaderText="Banco" />
                                <asp:BoundField DataField="NumeroCuenta" HeaderText="# Cuenta" />
                                <asp:BoundField DataField="FechaRegistro" HeaderText="Fecha registro" />
                                <asp:BoundField DataField="DiasTrabajados" HeaderText="Días trabajados" />
                                <asp:BoundField DataField="Alimentacion" HeaderText="Alimentación" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="BonoIncentivo" HeaderText="Bono de incentivo" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Comisiones" HeaderText="Comisiones" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="DecimoCuarto" HeaderText="Décimo cuarto" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="DecimoTercero" HeaderText="Décimo tercero" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="FondosReserva" HeaderText="Fondos de reserva" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="HorasExtraordinarias" HeaderText="Horas extraordinarias" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="HorasSuplementarias" HeaderText="Horas suplementarias" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Sueldo" HeaderText="Sueldo" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="TotalIngresos" HeaderText="Total ingresos" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Anticipo" HeaderText="Anticipo" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="AportePersonalIess" HeaderText="Aporte personal IESS 9.45%" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="DescuentosVarios" HeaderText="Descuentos varios" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="MultasYSanciones" HeaderText="Multas y sanciones" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="OtrosDescuentos" HeaderText="Otros descuentos" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="PrestamoEmpleado" HeaderText="Préstamo empleado" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="PrestamoQuirografario" HeaderText="Préstamo quirografario" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="TotalEgresos" HeaderText="Total egresos" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="TotalRecibir" HeaderText="Total recibir" DataFormatString="{0:N2}" />
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay registros generados para el rango seleccionado.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelReportes" runat="server">
        <section id="sec-reportes" class="admin-section section-polished section-reportes">
            <div class="admin-card span-12">
                <div class="card-header">
                    <div>
                        <h2>Reportes generales</h2>
                        <p>Visión consolidada del módulo administrativo con asistencia, vacaciones, multas y observaciones.</p>
                    </div>
                </div>
                <div class="toolbar">
                    <div class="toolbar-group">
                        <div class="field">
                            <label>Año</label>
                            <asp:DropDownList ID="ddlReporteGeneralAnio" runat="server" CssClass="form-control">
                                <asp:ListItem>2026</asp:ListItem>
                                <asp:ListItem>2025</asp:ListItem>
                                <asp:ListItem>2024</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="field">
                            <label>Mes</label>
                            <asp:DropDownList ID="ddlReporteGeneralMes" runat="server" CssClass="form-control">
                                <asp:ListItem Value="1">Enero</asp:ListItem>
                                <asp:ListItem Value="2">Febrero</asp:ListItem>
                                <asp:ListItem Value="3">Marzo</asp:ListItem>
                                <asp:ListItem Value="4">Abril</asp:ListItem>
                                <asp:ListItem Value="5">Mayo</asp:ListItem>
                                <asp:ListItem Value="6">Junio</asp:ListItem>
                                <asp:ListItem Value="7">Julio</asp:ListItem>
                                <asp:ListItem Value="8">Agosto</asp:ListItem>
                                <asp:ListItem Value="9">Septiembre</asp:ListItem>
                                <asp:ListItem Value="10">Octubre</asp:ListItem>
                                <asp:ListItem Value="11">Noviembre</asp:ListItem>
                                <asp:ListItem Value="12">Diciembre</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>
                    <div class="toolbar-group">
                        <asp:Button ID="btnActualizarReportesGenerales" runat="server" CssClass="btn-primary-soft" Text="Actualizar reportes" OnClick="btnActualizarReportesGenerales_Click" />
                    </div>
                </div>
            </div>

            <div class="kpi-grid">
                <div class="kpi-card">
                    <span class="kpi-label">Horas / marcaciones</span>
                    <span class="kpi-value"><%= TotalMarcacionesMes %></span>
                    <span class="kpi-help">Marcaciones registradas durante el periodo.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Vacaciones</span>
                    <span class="kpi-value"><%= TotalVacacionesMes %></span>
                    <span class="kpi-help">Días cargados en el mes seleccionado.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Vestimenta</span>
                    <span class="kpi-value"><%= TotalVestimentaMes %></span>
                    <span class="kpi-help">Observaciones administrativas del mes.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Multas</span>
                    <span class="kpi-value"><%= TotalMultasMes %></span>
                    <span class="kpi-help">Registros con impacto económico o disciplinario.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Valor multas</span>
                    <span class="kpi-value"><%= ValorMultasMes.ToString("0.00") %></span>
                    <span class="kpi-help">Total monetario acumulado del mes.</span>
                </div>
            </div>

            <div class="admin-grid">
                <div class="admin-card span-6">
                    <div class="card-header">
                        <div>
                            <h3>Top multas del mes</h3>
                            <p>Colaboradores con mayor número o valor acumulado.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridTopMultas" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                <asp:BoundField DataField="TotalMultas" HeaderText="Multas" />
                                <asp:BoundField DataField="ValorAcumulado" HeaderText="Valor" DataFormatString="{0:N2}" />
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay multas registradas para el periodo consultado.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>

                <div class="admin-card span-6">
                    <div class="card-header">
                        <div>
                            <h3>Top observaciones de vestimenta</h3>
                            <p>Resumen de incidencias por colaborador.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridTopVestimenta" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                <asp:BoundField DataField="Observaciones" HeaderText="Observaciones" />
                                <asp:BoundField DataField="UltimaFecha" HeaderText="Última fecha" DataFormatString="{0:dd/MM/yyyy}" />
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay observaciones de vestimenta en el periodo consultado.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelFicha" runat="server">
        <section id="sec-ficha" class="admin-section ficha-section">
            <div class="admin-grid ficha-layout">
                <div class="admin-card span-12 ficha-selector-card">
                    <div class="card-header">
                        <div>
                            <h2>Ficha personal</h2>
                            <p>Selecciona un colaborador y edita su información por bloques compactos. Cada recuadro tiene un color propio para que la vista no se vuelva una sopa de campos.</p>
                            <span class="ficha-section-tag">Lectura clara por secciones</span>
                        </div>
                    </div>
                    <div class="toolbar ficha-toolbar">
                        <div class="toolbar-group">
                            <div class="field ficha-user-field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlFichaUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlFichaUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="admin-card span-5" style="display:none;">
                    <div class="card-header">
                        <div>
                            <h3>Resumen del colaborador</h3>
                            <p>Información general consolidada.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaResumen" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-12 ficha-editor-card">
                    <div class="card-header">
                        <div>
                            <h3>Ficha estructurada</h3>
                            <p>Información distribuida por bloques visuales, con menos aire muerto y campos más fáciles de ubicar.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaFormulario" runat="server"></asp:Literal>
                    <div class="toolbar ficha-savebar">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarFicha" runat="server" CssClass="btn-primary-soft" Text="Guardar ficha personal" OnClick="btnGuardarFicha_Click" />
                        </div>
                    </div>
                </div>

                <div class="admin-card span-4 ficha-related-card ficha-related-vacaciones">
                    <div class="card-header">
                        <div>
                            <h3>Vacaciones</h3>
                            <p>Próximas fechas registradas.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaVacaciones" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-4 ficha-related-card ficha-related-vestimenta">
                    <div class="card-header">
                        <div>
                            <h3>Vestimenta</h3>
                            <p>Últimas observaciones cargadas.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaVestimenta" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-4 ficha-related-card ficha-related-multas">
                    <div class="card-header">
                        <div>
                            <h3>Multas</h3>
                            <p>Resumen disciplinario y económico.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaMultas" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-12 ficha-history-card">
                    <div class="card-header">
                        <div>
                            <h3>Historial salarial</h3>
                            <p>Cambios registrados del sueldo base del colaborador.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridHistorialSalarial" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="FechaVigencia" HeaderText="Fecha de vigencia" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="SueldoAnterior" HeaderText="Sueldo anterior" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="NuevoSueldo" HeaderText="Nuevo sueldo" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Motivo" HeaderText="Motivo" />
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">Todavía no hay cambios salariales registrados para este colaborador.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelParametros" runat="server">
        <section id="sec-parametros" class="admin-section section-polished section-parametros">
            <div class="admin-grid">
                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Parametros globales de RRHH</h3>
                            <p>Configuracion general usada en reportes y calculo de atrasos.</p>
                        </div>
                    </div>
                    <div class="admin-grid" style="gap:12px; max-width:540px;">
                        <div class="field span-12">
                            <label>Porcentaje de descuento por llegar tarde (%)</label>
                            <asp:TextBox ID="txtDescuentoAtraso" runat="server" CssClass="form-control" Type="number" step="0.01" min="0" max="100" placeholder="Ej. 10.00"></asp:TextBox>
                        </div>
                    </div>
                    <div class="toolbar" style="margin-top:16px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarParametros" runat="server" CssClass="btn-primary-soft" Text="Guardar parametros" OnClick="btnGuardarParametros_Click" />
                        </div>
                    </div>
                </div>
            </div>
        </section>
        </asp:PlaceHolder>

        <asp:PlaceHolder ID="panelGerencial" runat="server">
        <section id="sec-gerencial" class="admin-section section-polished section-gerencial">
            <div class="admin-grid">
                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Dashboard gerencial - reporte de nomina</h3>
                            <p>Consolidado por colaborador con detalle diario y decision sobre dias de descanso.</p>
                        </div>
                    </div>
                    <div class="toolbar" data-filtros-auto="1">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Fecha de inicio</label>
                                <asp:TextBox ID="txtFechaInicioGerencial" runat="server" Type="date" CssClass="form-control"></asp:TextBox>
                            </div>
                            <div class="field">
                                <label>Fecha de fin</label>
                                <asp:TextBox ID="txtFechaFinGerencial" runat="server" Type="date" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="toolbar-group">
                            <asp:Button ID="btnFiltrarGerencial" runat="server" CssClass="btn-primary-soft" Text="Generar reporte" OnClick="btnFiltrarGerencial_Click" data-consultar-auto="1" CausesValidation="false" />
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridReporteGerencial" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" OnRowCommand="gridReporteGerencial_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="NombreCompleto" HeaderText="Colaborador" />
                                <asp:BoundField DataField="TipoHorario" HeaderText="Tipo horario" />
                                <asp:BoundField DataField="Sueldo" HeaderText="Sueldo base" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="DiasLaborados" HeaderText="Días trab." />
                                <asp:BoundField DataField="AtrasoMinutos" HeaderText="Min. tarde" />
                                <asp:BoundField DataField="AtrasoAlmuerzoMinutos" HeaderText="Min. almuerzo" />
                                <asp:BoundField DataField="EventosAtrasoIngreso" HeaderText="Eventos tarde" />
                                <asp:BoundField DataField="EventosAtrasoAlmuerzo" HeaderText="Retornos tarde" />
                                <asp:BoundField DataField="LunchFinSemanaRequeridoMinutos" HeaderText="Lunch fin sem. req. (min)" />
                                <asp:BoundField DataField="LunchFinSemanaRegistradoMinutos" HeaderText="Lunch fin sem. real (min)" />
                                <asp:BoundField DataField="IncumplimientosLunchFinSemana" HeaderText="Lunch fin sem. pend." />
                                <asp:BoundField DataField="HorasExtras50Horas" HeaderText="H.E. 50% hrs" DataFormatString="{0:N1}" />
                                <asp:BoundField DataField="HorasExtras100Horas" HeaderText="H.E. 100% hrs" DataFormatString="{0:N1}" />
                                <asp:BoundField DataField="MultaAtraso" HeaderText="Multa tarde" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="HorasExtras50Val" HeaderText="H.Extras 50%" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="HorasExtras100Val" HeaderText="H.Extras 100%" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="NetoPagar" HeaderText="Neto a pagar" DataFormatString="{0:N2}" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnVerDetalle" runat="server" CommandName="VerDetalle" CommandArgument='<%# Eval("UsuarioId") %>' Text="Ver detalle" CssClass="btn-action btn-approve" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay registros generados para el rango seleccionado.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>

                <asp:PlaceHolder ID="phDetalleEmpleadoGerencial" runat="server" Visible="false">
                    <div class="admin-card span-12">
                        <div class="card-header">
                            <div>
                                <h3>Detalle diario de asistencia: <asp:Label ID="lblDetalleEmpleadoNombre" runat="server"></asp:Label></h3>
                                <p>Revision diaria del periodo seleccionado.</p>
                            </div>
                        </div>
                        <asp:HiddenField ID="hfSelectedGerencialUsuarioId" runat="server" />
                        <div class="table-wrap">
                            <asp:GridView ID="gridDetalleMarcacionesGerencial" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="Fecha" OnRowDataBound="gridDetalleMarcacionesGerencial_RowDataBound">
                                <Columns>
                                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                    <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                    <asp:BoundField DataField="TipoDia" HeaderText="Tipo de día" />
                                    <asp:BoundField DataField="HoraEntrada" HeaderText="Ingreso" DataFormatString="{0:HH:mm}" NullDisplayText="--" />
                                    <asp:BoundField DataField="HoraSalida" HeaderText="Salida" DataFormatString="{0:HH:mm}" NullDisplayText="--" />
                                    <asp:BoundField DataField="AtrasoMinutos" HeaderText="Atraso (min)" NullDisplayText="--" />
                                    <asp:BoundField DataField="LunchFinSemanaRequerido" HeaderText="Lunch fin sem. req. (min)" NullDisplayText="--" />
                                    <asp:BoundField DataField="LunchFinSemanaRegistrado" HeaderText="Lunch fin sem. real (min)" NullDisplayText="--" />
                                    <asp:BoundField DataField="EstadoLunchFinSemana" HeaderText="Estado lunch" />
                                    <asp:BoundField DataField="MinutosPagables" HeaderText="Min. pagables" NullDisplayText="--" />
                                    <asp:BoundField DataField="HorasExtras50" HeaderText="H.Extras 50%" NullDisplayText="--" />
                                    <asp:BoundField DataField="HorasExtras100" HeaderText="H.Extras 100%" NullDisplayText="--" />
                                    <asp:TemplateField HeaderText="Decision dia descanso">
                                        <ItemTemplate>
                                            <asp:DropDownList ID="ddlDecisionDiaDescanso" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlDecisionDiaDescanso_SelectedIndexChanged" CssClass="form-control" style="padding:4px; font-size:0.85rem;" Visible='<%# Convert.ToString(Eval("TipoDia")) == "Descanso" && Eval("HoraEntrada") != DBNull.Value %>'>
                                                <asp:ListItem Value="PENDIENTE">Pendiente</asp:ListItem>
                                                <asp:ListItem Value="PAGAR">Pagar (H.E. 100%)</asp:ListItem>
                                                <asp:ListItem Value="COMPENSAR">Compensar</asp:ListItem>
                                            </asp:DropDownList>
                                            <asp:Label ID="lblNoAplica" runat="server" Text="No aplica" ForeColor="#94a3b8" Visible='<%# Convert.ToString(Eval("TipoDia")) == "Laborable" || Eval("HoraEntrada") == DBNull.Value %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                                <EmptyDataTemplate>
                                    <div class="empty-box">No hay marcaciones registradas para este colaborador en el periodo.</div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </div>
                </asp:PlaceHolder>
            </div>
        </section>
        </asp:PlaceHolder>
    </div>

    <div id="modalAprobar" class="rrhh-modal">
        <div class="rrhh-modal-content">
            <div class="rrhh-modal-header">
                <h3>Confirmar aprobación</h3>
                <span class="rrhh-close" onclick="document.getElementById('modalAprobar').style.display='none'">&times;</span>
            </div>
            <div class="rrhh-modal-body">
                <p>Vas a aprobar la solicitud para <strong id="lblAprobarUsuario">--</strong>.</p>
                <p style="font-size:.84rem; color:#64748b;">Tipo de solicitud: <span id="lblAprobarTipo">--</span></p>
                <div class="field">
                    <label for="txtMinutosAprobados">Minutos aprobados de ausencia</label>
                    <input type="number" id="txtMinutosAprobados" class="form-control" min="0" />
                </div>
                <div class="field">
                    <label for="txtComentariosAprobacion">Comentarios</label>
                    <textarea id="txtComentariosAprobacion" class="admin-textarea"></textarea>
                </div>
            </div>
            <div class="rrhh-modal-footer">
                <button type="button" class="btn-action btn-reject" onclick="document.getElementById('modalAprobar').style.display='none'">Cancelar</button>
                <button type="button" class="btn-primary-soft" onclick="prepararAprobacion()">Aprobar solicitud</button>
                <asp:Button ID="btnPostAprobarServer" runat="server" OnClick="btnPostAprobar_Click" Style="display:none;" />
            </div>
        </div>
    </div>

    <div id="modalRechazar" class="rrhh-modal">
        <div class="rrhh-modal-content">
            <div class="rrhh-modal-header">
                <h3>Rechazar solicitud</h3>
                <span class="rrhh-close" onclick="document.getElementById('modalRechazar').style.display='none'">&times;</span>
            </div>
            <div class="rrhh-modal-body">
                <p>Vas a rechazar la solicitud de <strong id="lblRechazarUsuario">--</strong>.</p>
                <p class="muted-note">Si la solicitud tiene minutos registrados, la multa se calculará automáticamente con el sueldo del colaborador y el porcentaje definido en parámetros globales.</p>
                <p class="muted-note" id="lblRechazoCalculo">Si la solicitud tiene minutos registrados, la multa se calcular&aacute; autom&aacute;ticamente con el sueldo del colaborador y el porcentaje definido en par&aacute;metros globales.</p>
                <div class="field">
                    <label for="txtValorMultaRechazo">Valor de multa</label>
                    <input id="txtValorMultaRechazo" type="number" step="0.01" min="0" class="form-control" />
                </div>
                <div class="field">
                    <label for="txtMotivoRechazo">Motivo del rechazo</label>
                    <textarea id="txtMotivoRechazo" class="admin-textarea"></textarea>
                </div>
            </div>
            <div class="rrhh-modal-footer">
                <button type="button" class="btn-action btn-reject" onclick="document.getElementById('modalRechazar').style.display='none'">Cancelar</button>
                <button type="button" class="btn-action btn-reject" onclick="prepararRechazo()">Confirmar rechazo</button>
                <asp:Button ID="btnPostRechazarServer" runat="server" OnClick="btnPostRechazar_Click" Style="display:none;" />
            </div>
        </div>
    </div>

    <div id="loadingOverlay" style="display:none; position:fixed; inset:0; z-index:200; background:rgba(15,23,42,0.5); align-items:center; justify-content:center;">
        <div style="padding:28px 36px; border-radius:18px; background:#fff; box-shadow:0 18px 40px rgba(15,23,42,0.2); text-align:center;">
            <div style="width:40px; height:40px; border:4px solid #e2e8f0; border-top-color:#0e6687; border-radius:50%; animation:spin 0.8s linear infinite; margin:0 auto 14px;"></div>
            <p id="loadingMessage" style="margin:0; color:#0f172a; font-size:.92rem; font-weight:700;">Procesando...</p>
        </div>
    </div>
    <style>@keyframes spin { to { transform: rotate(360deg); } }</style>

    <script>
        function mostrarLoadingOverlay(mensaje) {
            var overlay = document.getElementById('loadingOverlay');
            var msg = document.getElementById('loadingMessage');
            if (msg) msg.textContent = mensaje || 'Procesando...';
            if (overlay) overlay.style.display = 'flex';
        }

        var accesosAdministrativos = <%= AccesosAdministrativosJson %>;

        function accesoAdministrativoPermitido(tabId, subtab) {
            var clave = tabId === 'tab-horarios' ? tabId + '/' + (subtab || 'horarios-diario') : tabId;
            return accesosAdministrativos.indexOf(clave) >= 0;
        }

        function switchTab(tabId) {
            var horarioActual = document.getElementById('hfHorariosTab');
            if (tabId === 'tab-horarios' && !accesoAdministrativoPermitido(tabId, horarioActual ? horarioActual.value : '')) {
                var horarioPermitido = accesosAdministrativos.filter(function (a) { return a.indexOf('tab-horarios/') === 0; })[0];
                if (!horarioPermitido) return;
                switchHorarioTab(horarioPermitido.split('/')[1]);
            } else if (!accesoAdministrativoPermitido(tabId, horarioActual ? horarioActual.value : '')) {
                return;
            }
            var sections = document.querySelectorAll('.admin-section');
            for (var i = 0; i < sections.length; i++) {
                sections[i].style.display = 'none';
            }

            var target = document.getElementById('sec-' + tabId.replace('tab-', ''));
            if (target) {
                target.style.display = 'flex';
            }

            var hidden = document.getElementById('hfActiveTab');
            if (hidden) {
                hidden.value = tabId;
            }

            var heroTitle = document.querySelector('.admin-hero h1');
            if (heroTitle) {
                switch(tabId) {
                    case 'tab-personal': heroTitle.innerText = "Panel de Personal"; break;
                    case 'tab-horarios': heroTitle.innerText = "Panel de Horarios"; break;
                    case 'tab-vacaciones': heroTitle.innerText = "Panel de Vacaciones"; break;
                    case 'tab-vestimenta': heroTitle.innerText = "Panel de Vestimenta"; break;
                    case 'tab-eventos': heroTitle.innerText = "Panel de Eventos"; break;
                    case 'tab-multas': heroTitle.innerText = "Panel de Multas"; break;
                    case 'tab-rol-pagos': heroTitle.innerText = "Rol de Pagos"; break;
                    case 'tab-reportes': heroTitle.innerText = "Panel de Reportes"; break;
                    case 'tab-auditoria': heroTitle.innerText = "Panel de Auditoría"; break;
                    case 'tab-gerencial': heroTitle.innerText = "Dashboard Gerencial"; break;
                    case 'tab-parametros': heroTitle.innerText = "Parámetros Globales"; break;
                    default: heroTitle.innerText = "Panel Administrativo y Horarios"; break;
                }
            }

            marcarModuloAdministrativoActual(tabId);
        }

        function marcarModuloAdministrativoActual(tabId) {
            var links = document.querySelectorAll('.custom-side-menu a[href]');
            var subtab = document.getElementById('hfHorariosTab').value;
            for (var i = 0; i < links.length; i++) {
                var url = new URL(links[i].href, window.location.href);
                var actual = url.pathname.toLowerCase().endsWith('/rrhh/asistenciaadmin.aspx')
                    && url.searchParams.get('tab') === tabId
                    && (tabId !== 'tab-horarios' || (url.searchParams.get('subtab') || 'horarios-diario') === subtab);
                links[i].classList.toggle('is-current', actual);
                var item = links[i].closest('.rmItem');
                if (item) item.classList.toggle('is-current', actual);
                if (actual) links[i].setAttribute('aria-current', 'page');
                else links[i].removeAttribute('aria-current');
            }
        }

        function switchHorarioTab(tabId) {
            if (!accesoAdministrativoPermitido('tab-horarios', tabId)) return;
            var panes = document.querySelectorAll('.horarios-pane');
            var buttons = document.querySelectorAll('.horarios-subtabs button');
            for (var i = 0; i < panes.length; i++) {
                panes[i].style.display = 'none';
            }
            for (var j = 0; j < buttons.length; j++) {
                buttons[j].classList.remove('active');
            }

            var target = document.getElementById(tabId);
            if (target) {
                target.style.display = 'block';
            }

            var button = document.querySelector('.horarios-subtabs button[data-horarios="' + tabId + '"]');
            if (button) {
                button.classList.add('active');
            }

            var hidden = document.getElementById('hfHorariosTab');
            if (hidden) {
                hidden.value = tabId;
            }
        }

        function seleccionarModulo(tabId, userId) {
            var tab = document.getElementById('hfShortcutTab');
            var user = document.getElementById('hfShortcutUserId');
            if (tab) {
                tab.value = tabId;
            }
            if (user) {
                user.value = userId || '';
            }
            var btn = document.getElementById('<%= btnShortcutSelect.ClientID %>');
            if (btn) {
                btn.click();
            }
        }

        function seleccionarHorarioSubtab(tabInterno) {
            if (!accesoAdministrativoPermitido('tab-horarios', tabInterno)) return;
            document.getElementById('hfActiveTab').value = 'tab-horarios';
            document.getElementById('hfHorariosTab').value = tabInterno;
            switchTab('tab-horarios');
            switchHorarioTab(tabInterno);
        }

        function abrirMensajesTopbar() {
            try {
                if (window.parent && window.parent !== window) {
                    var parentButton = window.parent.document.getElementById('btnMensajes');
                    if (parentButton) {
                        parentButton.click();
                        return;
                    }

                    if (window.parent.$) {
                        var parentModal = window.parent.$('#modalMensajes');
                        if (parentModal.length) {
                            parentModal.fadeIn(200);
                            if (typeof window.parent.cargarListaMensajes === 'function') {
                                window.parent.cargarListaMensajes(5);
                            }
                            return;
                        }
                    }
                }
            } catch (error) {
            }

            window.top.location.href = '<%= ResolveUrl("~/Mensajes") %>';
        }

        function abrirDashboardDestino(tabId, horarioSubtab) {
            if (!tabId) {
                return;
            }

            if (tabId === 'topbar-mensajes') {
                abrirMensajesTopbar();
                return;
            }

            if (horarioSubtab) {
                seleccionarHorarioSubtab(horarioSubtab);
                return;
            }

            switchTab(tabId);
        }

        function initDashboardLinks() {
            var cards = document.querySelectorAll('.dashboard-nav-card[data-dashboard-tab]');
            for (var i = 0; i < cards.length; i++) {
                var card = cards[i];
                if (card.getAttribute('data-dashboard-bound') === '1') {
                    continue;
                }

                card.setAttribute('data-dashboard-bound', '1');
                card.addEventListener('click', function (event) {
                    if (event.target.closest('a, button, input, select, textarea, label')) {
                        return;
                    }

                    abrirDashboardDestino(this.getAttribute('data-dashboard-tab'), this.getAttribute('data-dashboard-subtab'));
                });

                card.addEventListener('keydown', function (event) {
                    if (event.key !== 'Enter' && event.key !== ' ') {
                        return;
                    }

                    event.preventDefault();
                    abrirDashboardDestino(this.getAttribute('data-dashboard-tab'), this.getAttribute('data-dashboard-subtab'));
                });
            }
        }

        function abrirModalAprobacion(novedadId, usuario, tipo, minutos) {
            document.getElementById('<%= hfSelectedNovedadId.ClientID %>').value = novedadId;
            document.getElementById('lblAprobarUsuario').textContent = usuario;
            document.getElementById('lblAprobarTipo').textContent = tipo;
            document.getElementById('txtMinutosAprobados').value = minutos;
            document.getElementById('txtComentariosAprobacion').value = 'Solicitud aprobada correctamente.';
            document.getElementById('modalAprobar').style.display = 'flex';
        }

        function abrirModalAprobacionDesdeBoton(button) {
            abrirModalAprobacion(
                button.getAttribute('data-novedad-id') || '',
                button.getAttribute('data-usuario') || '',
                button.getAttribute('data-tipo') || '',
                button.getAttribute('data-minutos') || '0'
            );
        }

        function prepararAprobacion() {
            try {
                var min = document.getElementById('txtMinutosAprobados').value;
                if (!min || parseInt(min, 10) < 0) {
                    alert('Indique una cantidad de minutos válida.');
                    return;
                }
                document.getElementById('<%= hfAprobacionMinutos.ClientID %>').value = min;
                document.getElementById('<%= hfAprobacionComentario.ClientID %>').value = document.getElementById('txtComentariosAprobacion').value;
                mostrarLoadingOverlay('Procesando aprobación...');
                __doPostBack('<%= btnPostAprobarServer.UniqueID %>', '');
            } catch(e) {
                ocultarLoadingOverlay();
                alert('Error al procesar: ' + e.message);
            }
        }

        function abrirModalRechazo(novedadId, usuario, minutos, valorMulta) {
            document.getElementById('<%= hfSelectedNovedadId.ClientID %>').value = novedadId;
            document.getElementById('lblRechazarUsuario').textContent = usuario;
            document.getElementById('txtMotivoRechazo').value = '';
            document.getElementById('txtValorMultaRechazo').value = valorMulta || '';
            document.getElementById('<%= hfRechazoValorMulta.ClientID %>').value = valorMulta || '';
            document.getElementById('lblRechazoCalculo').textContent = minutos && parseInt(minutos, 10) > 0
                ? 'La multa sugerida para ' + minutos + ' minutos es USD ' + (valorMulta || '0.00') + '. Puedes ajustarla antes de rechazar.'
                : 'Esta solicitud no tiene minutos registrados. Puedes dejar la multa en 0 o ajustarla manualmente.';
            document.getElementById('modalRechazar').style.display = 'flex';
        }

        function abrirModalRechazoDesdeBoton(button) {
            abrirModalRechazo(
                button.getAttribute('data-novedad-id') || '',
                button.getAttribute('data-usuario') || '',
                button.getAttribute('data-minutos') || '0',
                button.getAttribute('data-multa') || ''
            );
        }

        function prepararRechazo() {
            try {
                var motivo = document.getElementById('txtMotivoRechazo').value.trim();
                if (!motivo) {
                    alert('Debe justificar el motivo del rechazo.');
                    return;
                }
                var valorMulta = document.getElementById('txtValorMultaRechazo').value.trim();
                if (valorMulta && isNaN(Number(valorMulta))) {
                    alert('El valor de la multa no es válido.');
                    return;
                }
                document.getElementById('<%= hfRechazoMotivo.ClientID %>').value = motivo;
                document.getElementById('<%= hfRechazoValorMulta.ClientID %>').value = valorMulta;
                mostrarLoadingOverlay('Procesando rechazo...');
                __doPostBack('<%= btnPostRechazarServer.UniqueID %>', '');
            } catch(e) {
                ocultarLoadingOverlay();
                alert('Error al procesar: ' + e.message);
            }
        }

        function exportarAuditoria(formato) {
            var usuario = document.getElementById('<%= ddlAuditoriaUsuario.ClientID %>');
            var desde = document.getElementById('<%= txtAuditoriaDesde.ClientID %>');
            var hasta = document.getElementById('<%= txtAuditoriaHasta.ClientID %>');
            var url = '<%= ResolveUrl("~/rrhh/AsistenciaAdmin.aspx") %>?auditExport=' + encodeURIComponent(formato);

            if (usuario && usuario.value) {
                url += '&auditUsuarioId=' + encodeURIComponent(usuario.value);
            }
            if (desde && desde.value) {
                url += '&auditDesde=' + encodeURIComponent(desde.value);
            }
            if (hasta && hasta.value) {
                url += '&auditHasta=' + encodeURIComponent(hasta.value);
            }

            window.open(url, '_blank');
            return false;
        }

        function exportarReporteExcel() {
            var tipo = document.getElementById('<%= ddlTipoReporte.ClientID %>');
            var fecha = document.getElementById('<%= txtFechaReporte.ClientID %>');
            var anio = document.getElementById('<%= ddlAnio.ClientID %>');
            var mes = document.getElementById('<%= ddlMes.ClientID %>');
            var url = '<%= ResolveUrl("~/rrhh/AsistenciaAdmin.aspx") %>?reportExport=excel';

            if (tipo && tipo.value) {
                url += '&reportType=' + encodeURIComponent(tipo.value);
            }
            if (fecha && fecha.value) {
                url += '&reportFecha=' + encodeURIComponent(fecha.value);
            }
            if (anio && anio.value) {
                url += '&reportAnio=' + encodeURIComponent(anio.value);
            }
            if (mes && mes.value) {
                url += '&reportMes=' + encodeURIComponent(mes.value);
            }

            window.open(url, '_blank');
            return false;
        }

        function buildCalendar(calendarId, hiddenId, selectedId, onlySaturday) {
            var hidden = document.getElementById(hiddenId);
            var $calendar = $('#' + calendarId);
            var $selected = $('#' + selectedId);

            if (!hidden || !$calendar.length || !$selected.length || !window.jQuery || !$.datepicker) {
                return;
            }

            var selectedDates = hidden.value ? hidden.value.split(',').filter(Boolean) : [];

            function sync() {
                selectedDates.sort();
                hidden.value = selectedDates.join(',');
                $selected.empty();
                if (!selectedDates.length) {
                    $selected.append('<span class="selected-chip">No hay fechas seleccionadas</span>');
                    return;
                }
                for (var i = 0; i < selectedDates.length; i++) {
                    var parts = selectedDates[i].split('-');
                    var text = parts.length === 3 ? (parts[2] + '/' + parts[1] + '/' + parts[0]) : selectedDates[i];
                    $selected.append('<span class="selected-chip">' + text + '</span>');
                }
            }

            $calendar.datepicker('destroy');
            $calendar.datepicker({
                dateFormat: 'yy-mm-dd',
                beforeShowDay: function (date) {
                    var key = $.datepicker.formatDate('yy-mm-dd', date);
                    if (onlySaturday && date.getDay() !== 6) {
                        return [false, ''];
                    }
                    return [true, selectedDates.indexOf(key) >= 0 ? 'rrhh-date-selected' : ''];
                },
                onSelect: function (dateText) {
                    var index = selectedDates.indexOf(dateText);
                    if (index >= 0) {
                        selectedDates.splice(index, 1);
                    } else {
                        selectedDates.push(dateText);
                    }
                    sync();
                    $calendar.datepicker('refresh');
                }
            });

            sync();
        }

        function initEntradaTempranaCalendar() {
            var hidden = document.getElementById('<%= hfFechasEntradaTemprana.ClientID %>');
            var legacy = document.getElementById('<%= txtFechaEntradaTemprana.ClientID %>');
            buildCalendar('calendarEntradaTemprana', '<%= hfFechasEntradaTemprana.ClientID %>', 'entradaTempranaSeleccionadas', false);
            if (hidden && legacy) {
                legacy.value = hidden.value;
                hidden.addEventListener('change', function () {
                    legacy.value = hidden.value;
                });
            }
        }

        function initFinSemanaGlobalCalendar() {
            buildCalendar('calendarFinSemanaGlobal', '<%= txtFechaFinSemanaGlobal.ClientID %>', 'finSemanaGlobalSeleccionada', true);
        }

        function initVacacionesCalendar() {
            buildCalendar('calendarVacaciones', 'hfFechasVacaciones', 'vacacionesSeleccionadas', false);
            var hidden = document.getElementById('hfFechasVacaciones');
            var legacy = document.getElementById('<%= txtFechaVacaciones.ClientID %>');
            if (hidden && legacy) {
                legacy.value = hidden.value;
                hidden.addEventListener('change', function () {
                    legacy.value = hidden.value;
                });
            }
        }

        function toggleVestimentaChecks(markChecked) {
            var container = document.getElementById('<%= cblVestimentaUsuarios.ClientID %>');
            if (!container) {
                return;
            }

            var checks = container.querySelectorAll('input[type="checkbox"]');
            for (var i = 0; i < checks.length; i++) {
                checks[i].checked = markChecked;
            }
        }

        function toggleHorarioChecks(markChecked) {
            var container = document.getElementById('<%= cblHorarioUsuarios.ClientID %>');
            if (!container) {
                return;
            }

            var checks = container.querySelectorAll('input[type="checkbox"]');
            for (var i = 0; i < checks.length; i++) {
                checks[i].checked = markChecked;
            }
        }

        function togglePolicyPanels() {
            var finSemanaCheck = document.getElementById('<%= chkPermiteFinSemana.ClientID %>');
            var entradaCheck = document.getElementById('<%= chkPermitirEntradaTemprana.ClientID %>');
            var finSemanaPanel = document.getElementById('panelFinSemanaGlobal');
            var entradaPanel = document.getElementById('panelEntradaTemprana');

            if (finSemanaCheck && finSemanaPanel) {
                finSemanaPanel.style.display = finSemanaCheck.checked ? 'block' : 'none';
            }
            if (entradaCheck && entradaPanel) {
                entradaPanel.style.display = entradaCheck.checked ? 'block' : 'none';
            }
        }

        function initHorarioEspecialCalendar() {
            var hidden = document.getElementById('<%= hfFechasHorarioEspecial.ClientID %>');
            var legacy = document.getElementById('<%= txtFechaHorarioEspecial.ClientID %>');
            buildCalendar('calendarHorarioEspecial', '<%= hfFechasHorarioEspecial.ClientID %>', 'horarioEspecialSeleccionadas', false);
            if (hidden && legacy) {
                legacy.value = hidden.value;
                hidden.addEventListener('change', function () {
                    legacy.value = hidden.value;
                });
            }
        }

        function toggleScheduleTypeUI() {
            var ddl = document.getElementById('<%= ddlTipoHorarioColaborador.ClientID %>');
            var panelEspecial = document.getElementById('panelHorarioEspecial');
            var cardHorarioSemanal = document.getElementById('cardHorarioSemanal');
            if (ddl && panelEspecial) {
                var isEspecial = ddl.value === 'ESPECIAL';
                panelEspecial.style.display = isEspecial ? 'block' : 'none';
                if (cardHorarioSemanal) {
                    cardHorarioSemanal.style.display = isEspecial ? 'none' : 'block';
                }
            }
        }

        window.rrhhCharts = window.rrhhCharts || {};

        function renderChart(id, config) {
            var canvas = document.getElementById(id);
            if (!canvas || !window.Chart) {
                return;
            }

            if (window.rrhhCharts[id]) {
                window.rrhhCharts[id].destroy();
            }

            window.rrhhCharts[id] = new Chart(canvas.getContext('2d'), config);
        }

        function chartHasData(values) {
            if (!values || !values.length) return false;
            return values.some(function(v) { return Number(v) > 0; });
        }

        function safeChartValues(values) {
            return chartHasData(values) ? values : [1];
        }

        function safeChartLabels(labels, values, emptyLabel) {
            return chartHasData(values) ? labels : [emptyLabel || 'Sin datos'];
        }

        function initCharts() {
            if (!window.Chart) {
                return;
            }

            var colors = ['#1D4ED8', '#0EA5E9', '#6366F1', '#F59E0B', '#DC2626', '#64748B', '#16A34A', '#8B5CF6', '#EA580C', '#14B8A6'];
            var dangerColors = ['#DC2626', '#F97316', '#F59E0B', '#EF4444', '#B91C1C', '#64748B'];
            var gridColor = 'rgba(148, 163, 184, 0.22)';
            var textColor = '#475569';

            var estadoLabels = <%= DashboardJson(ChartEstadoPersonalLabelsJson) %>;
            var estadoData = <%= DashboardJson(ChartEstadoPersonalDataJson) %>;
            renderChart('chartPersonalState', {
                type: 'doughnut',
                data: {
                    labels: safeChartLabels(estadoLabels, estadoData, 'Sin personal'),
                    datasets: [{
                        data: safeChartValues(estadoData),
                        backgroundColor: chartHasData(estadoData) ? ['#16A34A', '#0EA5E9', '#6366F1', '#F59E0B', '#DC2626'] : ['#E2E8F0'],
                        borderColor: '#ffffff',
                        borderWidth: 2
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    cutout: '66%',
                    plugins: { legend: { position: 'right', labels: { boxWidth: 10, color: textColor } } }
                }
            });

            var radarLabels = <%= DashboardJson(ChartRadarOperativoLabelsJson) %>;
            var radarData = <%= DashboardJson(ChartRadarOperativoDataJson) %>;
            renderChart('chartRadarOperativo', {
                type: 'radar',
                data: {
                    labels: radarLabels,
                    datasets: [{
                        label: 'Índice operativo',
                        data: radarData,
                        backgroundColor: 'rgba(29, 78, 216, 0.16)',
                        borderColor: '#1D4ED8',
                        pointBackgroundColor: '#1D4ED8',
                        borderWidth: 2
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    scales: { r: { beginAtZero: true, max: 100, ticks: { display: false }, grid: { color: gridColor }, pointLabels: { color: textColor, font: { size: 10 } } } },
                    plugins: { legend: { display: false } }
                }
            });

            var solicitudesLabels = <%= DashboardJson(ChartSolicitudesTipoLabelsJson) %>;
            var solicitudesData = <%= DashboardJson(ChartSolicitudesTipoDataJson) %>;
            renderChart('chartSolicitudesTipo', {
                type: 'doughnut',
                data: {
                    labels: safeChartLabels(solicitudesLabels, solicitudesData, 'Sin pendientes'),
                    datasets: [{ data: safeChartValues(solicitudesData), backgroundColor: chartHasData(solicitudesData) ? colors : ['#E2E8F0'], borderColor: '#fff', borderWidth: 2 }]
                },
                options: { responsive: true, maintainAspectRatio: false, cutout: '62%', plugins: { legend: { position: 'right', labels: { boxWidth: 10, color: textColor } } } }
            });

            var incidenciasLabels = <%= DashboardJson(ChartIncidenciasLabelsJson) %>;
            var incidenciasData = <%= DashboardJson(ChartIncidenciasDataJson) %>;
            renderChart('chartIncidencias', {
                type: 'polarArea',
                data: {
                    labels: safeChartLabels(incidenciasLabels, incidenciasData, 'Sin incidencias'),
                    datasets: [{ data: safeChartValues(incidenciasData), backgroundColor: chartHasData(incidenciasData) ? ['rgba(220,38,38,.78)', 'rgba(245,158,11,.78)', 'rgba(99,102,241,.78)', 'rgba(29,78,216,.78)', 'rgba(100,116,139,.72)'] : ['#E2E8F0'] }]
                },
                options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'right', labels: { boxWidth: 10, color: textColor } } }, scales: { r: { ticks: { display: false }, grid: { color: gridColor } } } }
            });

            var marcLabels = <%= DashboardJson(ChartMarcacionesDiaLabelsJson) %>;
            var marcData = <%= DashboardJson(ChartMarcacionesDiaDataJson) %>;
            renderChart('chartMarcacionesHoy', {
                type: 'line',
                data: { labels: marcLabels, datasets: [{ label: 'Marcaciones', data: marcData, borderColor: '#1D4ED8', backgroundColor: 'rgba(29,78,216,.12)', tension: .35, fill: true, pointRadius: 2 }] },
                options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { x: { grid: { color: gridColor }, ticks: { color: textColor } }, y: { beginAtZero: true, grid: { color: gridColor }, ticks: { precision: 0, color: textColor } } } }
            });

            var ausLabels = <%= DashboardJson(ChartAusenciasLabelsJson) %>;
            var ausData = <%= DashboardJson(ChartAusenciasDataJson) %>;
            renderChart('chartAusencias', {
                type: 'bar',
                data: { labels: ausLabels, datasets: [{ label: 'Personas', data: ausData, backgroundColor: ['#1D4ED8', '#6366F1', '#F59E0B', '#DC2626'], borderRadius: 8 }] },
                options: { indexAxis: 'y', responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { x: { beginAtZero: true, ticks: { precision: 0, color: textColor }, grid: { color: gridColor } }, y: { ticks: { color: textColor }, grid: { display: false } } } }
            });

            var horasLabels = <%= DashboardJson(ChartHorasExtraLabelsJson) %>;
            var horasData = <%= DashboardJson(ChartHorasExtraDataJson) %>;
            renderChart('chartHorasExtra', {
                type: 'bar',
                data: { labels: safeChartLabels(horasLabels, horasData, 'Sin horas extra'), datasets: [{ label: 'Horas', data: safeChartValues(horasData), backgroundColor: chartHasData(horasData) ? '#1D4ED8' : '#E2E8F0', borderRadius: 8 }] },
                options: { indexAxis: 'y', responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { x: { beginAtZero: true, grid: { color: gridColor }, ticks: { color: textColor } }, y: { ticks: { color: textColor, autoSkip: false }, grid: { display: false } } } }
            });

            var atrasoLabels = <%= DashboardJson(ChartAtrasosLabelsJson) %>;
            var atrasoData = <%= DashboardJson(ChartAtrasosDataJson) %>;
            renderChart('chartAtrasos', {
                type: 'bar',
                data: { labels: safeChartLabels(atrasoLabels, atrasoData, 'Sin atrasos'), datasets: [{ label: 'Minutos', data: safeChartValues(atrasoData), backgroundColor: chartHasData(atrasoData) ? '#F59E0B' : '#E2E8F0', borderRadius: 8 }] },
                options: { indexAxis: 'y', responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { x: { beginAtZero: true, grid: { color: gridColor }, ticks: { color: textColor } }, y: { ticks: { color: textColor, autoSkip: false }, grid: { display: false } } } }
            });

            var multasLabels = <%= DashboardJson(ChartMultasLabelsJson) %>;
            var multasData = <%= DashboardJson(ChartMultasDataJson) %>;
            renderChart('chartMultas', {
                type: 'bar',
                data: { labels: safeChartLabels(multasLabels, multasData, 'Sin multas'), datasets: [{ label: 'USD', data: safeChartValues(multasData), backgroundColor: chartHasData(multasData) ? '#DC2626' : '#E2E8F0', borderRadius: 8 }] },
                options: { indexAxis: 'y', responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { x: { beginAtZero: true, grid: { color: gridColor }, ticks: { color: textColor } }, y: { ticks: { color: textColor, autoSkip: false }, grid: { display: false } } } }
            });

            var mensajesLabels = <%= DashboardJson(ChartMensajesLabelsJson) %>;
            var mensajesData = <%= DashboardJson(ChartMensajesDataJson) %>;
            renderChart('chartMensajes', {
                type: 'pie',
                data: { labels: safeChartLabels(mensajesLabels, mensajesData, 'Sin mensajes'), datasets: [{ data: safeChartValues(mensajesData), backgroundColor: chartHasData(mensajesData) ? ['#1D4ED8', '#0EA5E9', '#F59E0B', '#6366F1', '#64748B'] : ['#E2E8F0'], borderColor: '#fff', borderWidth: 2 }] },
                options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'right', labels: { boxWidth: 10, color: textColor } } } }
            });

            renderChart('chartAreaDistribution', {
                type: 'bar',
                data: {
                    labels: <%= DashboardJson(ChartAreasLabelsJson) %>,
                    datasets: [{ label: 'Colaboradores', data: <%= DashboardJson(ChartAreasDataJson) %>, backgroundColor: '#1D4ED8', borderRadius: 8 }]
                },
                options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { x: { ticks: { color: textColor }, grid: { display: false } }, y: { beginAtZero: true, ticks: { precision: 0, color: textColor }, grid: { color: gridColor } } } }
            });

            renderChart('chartReportSummary', {
                type: 'polarArea',
                data: {
                    labels: <%= DashboardJson(ChartResumenLabelsJson) %>,
                    datasets: [{ data: <%= DashboardJson(ChartResumenDataJson) %>, backgroundColor: ['rgba(29,78,216,.78)', 'rgba(14,165,233,.78)', 'rgba(245,158,11,.78)', 'rgba(220,38,38,.76)', 'rgba(99,102,241,.74)'] }]
                },
                options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'right', labels: { boxWidth: 10, color: textColor } } }, scales: { r: { ticks: { display: false }, grid: { color: gridColor } } } }
            });
        }

        document.addEventListener('DOMContentLoaded', function () {
            document.body.classList.add('rrhh-sidebar-page');
            document.addEventListener('click', function (event) {
                if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
                var link = event.target.closest('.custom-side-menu a[href]');
                if (!link) return;
                var url = new URL(link.href, window.location.href);
                if (url.origin !== window.location.origin || !url.pathname.toLowerCase().endsWith('/rrhh/asistenciaadmin.aspx')) return;
                var tab = url.searchParams.get('tab') || 'tab-personal';
                var subtab = url.searchParams.get('subtab') || 'horarios-diario';
                if (!accesoAdministrativoPermitido(tab, subtab)) return;
                if (new URL(window.location.href).searchParams.get('embedded') === '1') url.searchParams.set('embedded', '1');
                event.preventDefault();
                event.stopImmediatePropagation();
                if (tab === 'tab-horarios') switchHorarioTab(subtab);
                switchTab(tab);
                window.history.replaceState(null, '', url.pathname + url.search);
            }, true);
            var activeTab = document.getElementById('hfActiveTab') ? document.getElementById('hfActiveTab').value : 'tab-personal';
            switchTab(activeTab || 'tab-personal');
            switchHorarioTab(document.getElementById('hfHorariosTab') ? document.getElementById('hfHorariosTab').value : 'horarios-diario');
            togglePolicyPanels();
            initEntradaTempranaCalendar();
            initFinSemanaGlobalCalendar();
            initHorarioEspecialCalendar();
            toggleScheduleTypeUI();
            initVacacionesCalendar();
            initCharts();
            initDashboardLinks();

            var finSemanaCheck = document.getElementById('<%= chkPermiteFinSemana.ClientID %>');
            var entradaCheck = document.getElementById('<%= chkPermitirEntradaTemprana.ClientID %>');
            var ddlSchedule = document.getElementById('<%= ddlTipoHorarioColaborador.ClientID %>');
            if (finSemanaCheck) {
                finSemanaCheck.addEventListener('change', togglePolicyPanels);
            }
            if (entradaCheck) {
                entradaCheck.addEventListener('change', togglePolicyPanels);
            }
            if (ddlSchedule) {
                ddlSchedule.addEventListener('change', toggleScheduleTypeUI);
            }
        });
    </script>
</asp:Content>
