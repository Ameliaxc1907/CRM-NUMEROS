<%@ Page Title="Biblioteca Jurídica - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <script src="LegalImportModal.js?v=20261215-drag"></script>
    <script src="https://unpkg.com/lucide@latest"></script>
    <style>
        .bj-scope button,
        .bj-scope input[type="button"],
        .bj-scope input[type="submit"] {
            background-image: none !important;
            box-shadow: none !important;
            text-shadow: none !important;
        }
        .bj-scope input[type="text"],
        .bj-scope input[type="url"],
        .bj-scope input[type="date"],
        .bj-scope input[type="file"],
        .bj-scope select,
        .bj-scope textarea {
            width: 100% !important;
            max-width: 100% !important;
            box-sizing: border-box !important;
            background-color: #ffffff !important;
            background-image: none !important;
            box-shadow: none !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 10px !important;
            padding: 7px 12px !important;
            font-size: 13px !important;
            color: #0f172a !important;
            transition: border-color 0.15s ease, box-shadow 0.15s ease;
        }
        .bj-scope input[type="text"],
        .bj-scope input[type="url"],
        .bj-scope input[type="date"],
        .bj-scope select {
            height: 36px !important;
        }
        .bj-scope input:focus,
        .bj-scope select:focus,
        .bj-scope textarea:focus {
            outline: none !important;
            border-color: #0f4c81 !important;
            box-shadow: 0 0 0 3px rgba(15, 76, 129, 0.12) !important;
        }
        .bj-scope .bj-search-box input[type="text"] { padding-left: 36px !important; }
        .bj-scope select.bj-sel { width: 175px !important; flex: 0 0 auto; }
        .bj-ico { width: 15px; height: 15px; stroke-width: 2; flex-shrink: 0; display: inline-block; vertical-align: middle; }
        .bj-ico-lg { width: 22px; height: 22px; stroke-width: 1.9; }
        .bj-predict-wrap { position: relative; width: 100%; }
        .bj-predict-ghost {
            position: absolute; inset: 0; pointer-events: none;
            display: flex; align-items: center;
            padding: 7px 12px; font-size: 13px; font-family: inherit;
            font-weight: 400; letter-spacing: normal; line-height: normal;
            color: #94a3b8; white-space: pre; overflow: hidden;
            border: 1px solid transparent; border-radius: 10px;
            z-index: 5;
        }
        .bj-predict-ghost .bj-g-typed { color: transparent; }
        .bj-scope .bj-predict-wrap input.bj-inp[type="text"] {
            position: relative; z-index: 2;
            font-weight: 400 !important; letter-spacing: normal !important;
        }
        .bj-predict-bg { display: none; }
        .bj-wrap {
            width: 100%;
            background: #F4F7FB;
            padding: 20px 24px 40px;
            box-sizing: border-box;
            color: #0F172A;
            min-height: calc(100vh - 60px);
        }

        /* Reset overrides from global theme-polish.css inside .bj-wrap */
        .bj-wrap button {
            font-family: inherit;
            transition: all .16s ease;
        }

        /* Header */
        .bj-head {
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 16px;
            flex-wrap: wrap;
            margin-bottom: 18px;
            background: linear-gradient(135deg, #FFFFFF 0%, #F8FBFF 100%);
            border: 1px solid #DCE6F2;
            padding: 18px 22px;
            border-radius: 18px;
            box-shadow: 0 6px 24px rgba(15, 49, 95, .04);
        }
        .bj-head-left { display: flex; align-items: center; gap: 14px; }
        .bj-logo-badge {
            width: 46px; height: 46px; border-radius: 13px;
            background: linear-gradient(135deg, #0F315F 0%, #1D4ED8 100%);
            color: #fff; display: flex; align-items: center; justify-content: center;
            box-shadow: 0 6px 16px rgba(29, 78, 216, .22); flex-shrink: 0;
        }
        .bj-head h1 { margin: 0; font-size: 1.45rem; font-weight: 800; color: #0F172A !important; letter-spacing: -.01em; }
        .bj-head p { margin: 3px 0 0; font-size: 12.5px; color: #64748B !important; }
        .bj-actions { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }

        /* Buttons with high specificity across entire .bj-scope (view + drawer + modals) */
        .bj-scope button.bj-btn-primary, .bj-scope a.bj-btn-primary {
            display: inline-flex; align-items: center; gap: 7px;
            padding: 9px 18px !important; border-radius: 9999px !important;
            background-color: #0f4c81 !important; background-image: none !important;
            color: #ffffff !important; font-size: 12.5px; font-weight: 700 !important;
            cursor: pointer; border: none !important;
            box-shadow: none !important;
            text-decoration: none;
        }
        .bj-scope button.bj-btn-primary:hover, .bj-scope a.bj-btn-primary:hover {
            background-color: #0b3a63 !important;
        }
        .bj-scope button.bj-btn-sec, .bj-scope a.bj-btn-sec {
            display: inline-flex; align-items: center; gap: 6px;
            padding: 8px 14px !important; border-radius: 9999px !important;
            background-color: #ffffff !important; background-image: none !important;
            border: 1px solid #cbd5e1 !important;
            color: #0f172a !important; font-size: 12.5px; font-weight: 600 !important;
            cursor: pointer; text-decoration: none; box-shadow: none !important;
        }
        .bj-scope button.bj-btn-sec:hover, .bj-scope a.bj-btn-sec:hover {
            border-color: #0f4c81 !important; color: #0f4c81 !important; background-color: #f8fafc !important;
        }
        .bj-scope button.bj-btn-warn { background-color: #FEF3C7 !important; background-image: none !important; border: 1px solid #F59E0B !important; color: #92400E !important; box-shadow: none !important; }
        .bj-scope button.bj-btn-warn:hover { background-color: #FDE68A !important; }
        .bj-scope button.bj-btn-ok { background-color: #047857 !important; background-image: none !important; border: 1px solid #047857 !important; color: #FFFFFF !important; box-shadow: none !important; }
        .bj-scope button.bj-btn-ok:hover { background-color: #065F46 !important; }
        .bj-scope button.bj-btn-danger { background-color: #FEF2F2 !important; background-image: none !important; border: 1px solid #FECACA !important; color: #B91C1C !important; box-shadow: none !important; }
        .bj-scope button.bj-btn-danger:hover { background-color: #FEE2E2 !important; }

        /* Segmented Country Control + Searchable Country Picker */
        .bj-country-bar { display: inline-flex; align-items: center; gap: 8px; flex-wrap: wrap; }
        .bj-country-pills {
            display: inline-flex; align-items: center;
            background: #EFF4FA; border: 1px solid #D5E0EE;
            border-radius: 12px; padding: 3px; gap: 3px;
        }
        .bj-wrap button.bj-cpill {
            display: inline-flex; align-items: center; gap: 5px;
            padding: 6px 13px; border-radius: 9px; font-size: 12px; font-weight: 700;
            cursor: pointer; color: #475569 !important; border: none !important;
            background: transparent !important; box-shadow: none !important;
        }
        .bj-wrap button.bj-cpill:hover { color: #0F172A !important; background: rgba(255,255,255,.65) !important; }
        .bj-wrap button.bj-cpill.active {
            background: #FFFFFF !important; color: #0F315F !important;
            box-shadow: 0 2px 8px rgba(15, 49, 95, .10) !important;
        }

        .bj-country-picker-wrap { position: relative; }
        .bj-country-popover {
            position: absolute; top: calc(100% + 6px); right: 0; width: 270px;
            background: #fff; border: 1px solid #CBD5E1; border-radius: 14px;
            box-shadow: 0 14px 36px rgba(15, 49, 95, .16); z-index: 200;
            display: none; overflow: hidden;
        }
        .bj-country-popover.open { display: block; }
        .bj-country-pop-head { padding: 10px; border-bottom: 1px solid #F1F5F9; background: #F8FAFC; }
        .bj-country-pop-list { max-height: 186px; overflow-y: auto; padding: 4px; display: flex; flex-direction: column; gap: 1px; }
        .bj-country-opt {
            display: flex; align-items: center; gap: 8px;
            padding: 7px 12px; border-radius: 6px; cursor: pointer;
            font-size: 13px; font-weight: 600; color: #1E293B;
            user-select: none;
        }
        .bj-country-opt:hover { background: #F1F5F9; color: #0F4C81; }
        .bj-country-opt.active { background: #E0ECF8; color: #0F4C81; font-weight: 700; }
        .bj-country-cnt { font-size: 11px; color: #64748B; background: #F1F5F9; padding: 1px 7px; border-radius: 9999px; }

        /* KPIs */
        .bj-kpis { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 18px; }
        @media (max-width: 980px) { .bj-kpis { grid-template-columns: repeat(2, 1fr); } }
        .bj-kpi {
            background: #fff; border: 1px solid #E2E8F0; border-radius: 16px;
            padding: 15px 18px; cursor: pointer; transition: all .16s ease; user-select: none;
            position: relative; overflow: hidden; display: flex; justify-content: space-between; align-items: center; gap: 10px;
            box-shadow: 0 2px 10px rgba(15, 49, 95, .03);
        }
        .bj-kpi::before { content: ""; position: absolute; left: 0; top: 0; bottom: 0; width: 4px; background: #0A54A9; }
        .bj-kpi.is-ok::before { background: #047857; }
        .bj-kpi.is-alert::before { background: #F59E0B; }
        .bj-kpi.is-purple::before { background: #4F46E5; }
        .bj-kpi:hover { transform: translateY(-2px); box-shadow: 0 8px 22px rgba(15, 49, 95, .08); border-color: #CBD5E1; }
        .bj-kpi-lbl { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .bj-kpi-num { font-size: 26px; font-weight: 800; margin-top: 3px; line-height: 1.1; color: #0F172A; }
        .bj-kpi-sub { font-size: 11.5px; color: #64748B; margin-top: 3px; }
        .bj-kpi-ico {
            width: 40px; height: 40px; border-radius: 12px; background: #F1F5F9;
            display: flex; align-items: center; justify-content: center; font-size: 18px; flex-shrink: 0;
        }
        .bj-kpi.is-alert { background: linear-gradient(135deg, #FFFBEB 0%, #FFFFFF 100%); border-color: #FDE68A; }
        .bj-kpi.is-alert .bj-kpi-num { color: #B45309; }
        .bj-kpi.is-alert .bj-kpi-ico { background: #FEF3C7; }
        .bj-kpi.is-ok .bj-kpi-num { color: #047857; }
        .bj-kpi.is-ok .bj-kpi-ico { background: #ECFDF5; }
        .bj-kpi.is-purple .bj-kpi-ico { background: #EEF2FF; }

        /* Pill Tabs Bar matching Tareas.aspx style */
        .bj-tabs-wrap {
            background: #ffffff !important; border: 1px solid #e2e8f0 !important;
            border-radius: 16px !important;
            padding: 10px 14px !important; margin-bottom: 16px;
            display: flex; gap: 8px; flex-wrap: wrap; align-items: center;
            box-shadow: 0 2px 10px rgba(15, 49, 95, .03) !important;
        }
        .bj-scope .bj-tabs-wrap button.bj-tab {
            display: inline-flex !important; align-items: center !important; gap: 7px !important;
            padding: 7px 15px !important; border-radius: 9999px !important;
            font-size: 12.5px !important; font-weight: 700 !important; cursor: pointer !important;
            border: 1px solid #e2e8f0 !important;
            background-color: #f8fafc !important; background-image: none !important;
            color: #334155 !important; box-shadow: none !important; white-space: nowrap !important;
            transition: all .15s ease !important;
        }
        .bj-scope .bj-tabs-wrap button.bj-tab:hover {
            background-color: #eff6ff !important;
            border-color: #93c5fd !important;
            color: #084298 !important;
        }
        .bj-scope .bj-tabs-wrap button.bj-tab.active {
            background-color: #084298 !important;
            border-color: #084298 !important;
            color: #ffffff !important;
            font-weight: 700 !important;
        }
        .bj-tab-cnt {
            font-size: 11px; font-weight: 700; padding: 1px 7px; border-radius: 9999px;
            background: #e2e8f0; color: #334155;
        }
        .bj-scope .bj-tabs-wrap button.bj-tab.active .bj-tab-cnt { background: rgba(255,255,255,.22); color: #ffffff; }
        .bj-tab-badge { background: #F59E0B; color: #fff; font-size: 10.5px; font-weight: 800; padding: 1px 7px; border-radius: 9999px; }

        /* Main Card & Search Toolbar */
        .bj-card {
            background: #fff; border: 1px solid #E2E8F0; border-radius: 16px;
            box-shadow: 0 6px 24px rgba(15, 49, 95, .04); overflow: hidden;
        }
        .bj-card-head {
            padding: 14px 18px; border-bottom: 1px solid #F1F5F9; background: #FAFBFD;
            display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap;
        }
        .bj-toolbar { display: flex; align-items: center; gap: 12px; width: 100%; }
        @media (max-width: 640px) { .bj-toolbar { flex-wrap: wrap; } }
        .bj-search-box { position: relative; flex: 1; min-width: 280px; }
        .bj-search-ico { position: absolute; left: 12px; top: 50%; transform: translateY(-50%); color: #94A3B8; pointer-events: none; font-size: 13px; }
        .bj-inp {
            padding: 8px 12px; border: 1px solid #CBD5E1 !important; border-radius: 10px;
            font-size: 12.5px; color: #0F172A; background: #fff !important;
            box-sizing: border-box; outline: none !important; width: 100%;
        }
        .bj-search-box .bj-inp { padding-left: 34px; }
        .bj-inp:focus { border-color: #0A54A9 !important; box-shadow: 0 0 0 3px rgba(10, 84, 169, .10) !important; }
        .bj-sel, select.bj-sel { width: 175px !important; flex: 0 0 auto; }

        .bj-active-filter-chip {
            display: inline-flex; align-items: center; gap: 5px;
            padding: 4px 8px 4px 10px; border-radius: 9999px; background: #EFF6FF;
            border: 1px solid #BFDBFE; color: #1E40AF; font-size: 12px; font-weight: 700;
            line-height: 1.2;
        }
        .bj-scope button.bj-chip-x {
            border: none !important; background: transparent !important; color: #1E40AF !important;
            cursor: pointer !important; font-weight: 700 !important;
            padding: 0 !important; margin: 0 !important;
            width: 18px !important; height: 18px !important; min-width: 0 !important; min-height: 0 !important;
            border-radius: 9999px !important; display: inline-flex !important;
            align-items: center !important; justify-content: center !important;
            font-size: 11px !important; line-height: 1 !important;
            box-shadow: none !important; background-image: none !important;
        }
        .bj-scope button.bj-chip-x:hover { background: #DBEAFE !important; color: #0F4C81 !important; }

        /* Table */
        .bj-table-wrap { overflow-x: auto; }
        .bj-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .bj-table th {
            text-align: left; padding: 11px 18px; background: #F8FAFC; color: #64748B;
            font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em;
            border-bottom: 1px solid #E2E8F0;
        }
        .bj-table td { padding: 14px 18px; border-bottom: 1px solid #F1F5F9; vertical-align: middle; }
        .bj-table tbody tr { cursor: pointer; transition: background .12s; }
        .bj-table tbody tr:hover { background: #F8FAFF; }

        .bj-doc-title { font-weight: 700; color: #0F172A; font-size: 13.5px; margin-bottom: 3px; line-height: 1.3; }
        .bj-doc-sub { font-size: 11.5px; color: #64748B; }
        .bj-pill { display: inline-flex; align-items: center; gap: 5px; padding: 3px 10px; border-radius: 9999px; font-size: 11px; font-weight: 700; white-space: nowrap; }
        .bj-st-vigente { background: #ECFDF5; color: #047857; border: 1px solid #A7F3D0; }
        .bj-st-reformada { background: #EFF6FF; color: #1D4ED8; border: 1px solid #BFDBFE; }
        .bj-st-derogada { background: #FEF2F2; color: #B91C1C; border: 1px solid #FECACA; }
        .bj-alert-tag { background: #FEF3C7; color: #92400E; border: 1px solid #FCD34D; font-size: 11px; font-weight: 700; padding: 2px 8px; border-radius: 9999px; display: inline-flex; align-items: center; gap: 4px; margin-top: 5px; }
        .bj-cat-tag { background: #F1F5F9; color: #334155; font-size: 11px; font-weight: 700; padding: 3px 9px; border-radius: 8px; display: inline-flex; align-items: center; gap: 4px; }

        .bj-empty { padding: 54px 20px; text-align: center; color: #64748B; }
        .bj-empty-ico { font-size: 32px; margin-bottom: 8px; opacity: .75; }
        .bj-empty-title { font-size: 14px; font-weight: 700; color: #334155; margin-bottom: 4px; }

        /* Bases comerciales */
        .bj-bases-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(310px, 1fr)); gap: 16px; padding: 20px; }
        .bj-base-card {
            border: 1px solid #E2E8F0; border-radius: 16px; padding: 18px; background: #fff;
            display: flex; flex-direction: column; justify-content: space-between; gap: 12px;
            box-shadow: 0 3px 12px rgba(15, 49, 95, .03);
        }
        .bj-base-card:hover { border-color: #CBD5E1; box-shadow: 0 8px 22px rgba(15, 49, 95, .07); }
        .bj-base-card h3 { margin: 0; font-size: 15px; font-weight: 800; color: #0F315F; }
        .bj-license-box { background: #F8FAFC; border: 1px dashed #CBD5E1; border-radius: 10px; padding: 10px 12px; font-size: 11.5px; color: #475569; line-height: 1.45; }

        /* Drawer & Modals (above Site1.Master topbar, below SweetAlert2 .swal2-container) */
        .swal2-container { z-index: 20000 !important; }
        .bj-drawer-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, .45); backdrop-filter: blur(2px); z-index: 10040; display: none; justify-content: flex-end; }
        .bj-drawer-backdrop.open { display: flex; }
        .bj-drawer { width: min(560px, 100vw); height: 100%; background: #fff; box-shadow: -12px 0 38px rgba(15, 23, 42, .2); display: flex; flex-direction: column; overflow: hidden; }
        .bj-drawer-head { padding: 18px 22px; border-bottom: 1px solid #E2E8F0; display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; background: #F8FAFC; flex-shrink: 0; }
        .bj-drawer-body { padding: 20px 22px; overflow-y: auto; flex: 1 1 auto; min-height: 0; display: flex; flex-direction: column; gap: 15px; }
        .bj-drawer-foot { padding: 14px 22px; border-top: 1px solid #E2E8F0; display: flex; justify-content: space-between; align-items: center; gap: 8px; flex-wrap: wrap; background: #F8FAFC; flex-shrink: 0; }

        .bj-section-box { border: 1px solid #E2E8F0; border-radius: 12px; padding: 14px 16px; background: #fff; }
        .bj-section-title { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; margin-bottom: 8px; }
        .bj-meta-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 10px; font-size: 12.5px; }
        .bj-meta-item label { display: block; font-size: 11px; color: #64748B; font-weight: 600; }
        .bj-meta-item span { font-weight: 700; color: #0F172A; }

        .bj-alert-banner { background: #FFFBEB; border: 1.5px solid #F59E0B; border-radius: 12px; padding: 13px 15px; }
        .bj-asunto-chip { display: inline-flex; align-items: center; gap: 6px; padding: 5px 10px; border-radius: 8px; background: #EFF6FF; border: 1px solid #BFDBFE; color: #1E40AF; font-size: 12px; font-weight: 700; text-decoration: none; margin: 2px 4px 2px 0; }
        .bj-asunto-chip:hover { background: #DBEAFE; }

        .bj-modal-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, .5); backdrop-filter: blur(2px); z-index: 10050; display: none; align-items: center; justify-content: center; padding: 24px 16px; box-sizing: border-box; }
        .bj-modal-backdrop.open { display: flex; }
        .bj-modal { width: min(760px, 100%); max-height: calc(100vh - 48px); background: #fff; border-radius: 18px; box-shadow: 0 24px 56px rgba(15, 23, 42, .26); display: flex; flex-direction: column; overflow: hidden; }
        .bj-scope .bj-modal-head { padding: 16px 22px; border-bottom: none; display: flex; justify-content: space-between; align-items: center; background-color: #0f4c81 !important; color: #ffffff !important; flex-shrink: 0; }
        .bj-scope .bj-modal-head h3, #modalDocTitle, #modalBaseTitle, #modalConsultaTitle { margin: 0; font-size: 16px; font-weight: 800; color: #ffffff !important; }
        .bj-scope .bj-modal-head button.bj-btn-sec { background-color: rgba(255, 255, 255, 0.16) !important; color: #ffffff !important; border: none !important; padding: 6px 10px !important; }
        .bj-scope .bj-modal-head button.bj-btn-sec:hover { background-color: rgba(255, 255, 255, 0.28) !important; color: #ffffff !important; }
        .bj-modal-body { padding: 18px 22px; overflow-y: auto; flex: 1 1 auto; min-height: 0; display: flex; flex-direction: column; gap: 13px; }
        .bj-modal-foot { padding: 14px 22px; border-top: 1px solid #E2E8F0; display: flex; justify-content: space-between; align-items: center; gap: 8px; background: #F8FAFC; flex-shrink: 0; }

        .bj-form-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; }
        @media (max-width: 640px) { .bj-form-grid { grid-template-columns: 1fr; } }
        .bj-field { min-width: 0; }
        .bj-field label { display: block; font-size: 11.5px; font-weight: 700; color: #334155; margin-bottom: 4px; }
        .bj-span-2 { grid-column: span 2; }
        @media (max-width: 640px) { .bj-span-2 { grid-column: span 1; } }

        .bj-asuntos-picker { max-height: 140px; overflow-y: auto; border: 1px solid #CBD5E1; border-radius: 10px; padding: 6px 10px; display: flex; flex-direction: column; gap: 4px; background: #F8FAFC; }
        .bj-asunto-opt { display: flex; align-items: center; gap: 8px; font-size: 12px; cursor: pointer; padding: 3px 4px; border-radius: 6px; }
        .bj-asunto-opt:hover { background: #E2E8F0; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="bj-scope">
<div class="bj-wrap">
    <!-- Header -->
    <div class="bj-head">
        <div class="bj-head-left">
            <div class="bj-logo-badge" aria-hidden="true">
                <i data-lucide="scale" class="bj-ico-lg"></i>
            </div>
            <div>
                <h1>Biblioteca Jurídica</h1>
                <p>Normativa vigente e histórica, jurisprudencia, tratados, material interno y bases comerciales por país.</p>
            </div>
        </div>
        <div class="bj-actions">
            <div class="bj-country-picker-wrap">
                <button type="button" class="bj-btn-sec" id="btnCountryPicker" onclick="toggleCountryPopover(event)">
                    <span id="lblCountryPicker" style="display:inline-flex;align-items:center;gap:6px;"><i data-lucide="globe" class="bj-ico"></i> País: Todos</span> <i data-lucide="chevron-down" class="bj-ico" style="width:13px;height:13px;"></i>
                </button>
                <div class="bj-country-popover" id="countryPopover">
                    <div class="bj-country-pop-head">
                        <input type="text" id="txtBuscarPaisPop" class="bj-inp" placeholder="Buscar país (ej. Ecuador, Brasil)..." oninput="renderizarListaPaisesPop()" />
                    </div>
                    <div class="bj-country-pop-list" id="listPaisesPop"></div>
                </div>
            </div>
            <button type="button" class="bj-btn-secondary" onclick="LegalImport.abrir({ modulo: 'BIBLIOTECA', onSuccess: function(){ location.reload(); } })">Importar</button>
            <button type="button" class="bj-btn-primary" onclick="abrirModalDocumento(null)"><i data-lucide="plus" class="bj-ico"></i> Nuevo documento</button>
        </div>
    </div>

    <!-- KPIs -->
    <div class="bj-kpis">
        <div class="bj-kpi" onclick="irATab('NORMATIVA_VIGENTE')">
            <div>
                <div class="bj-kpi-lbl">Total biblioteca</div>
                <div class="bj-kpi-num" id="kpiTotal">0</div>
                <div class="bj-kpi-sub">Documentos catalogados</div>
            </div>
            <div class="bj-kpi-ico" style="color:#0f4c81;"><i data-lucide="book-open" class="bj-ico-lg"></i></div>
        </div>
        <div class="bj-kpi is-ok" onclick="filtrarEstadoRapido('Vigente')">
            <div>
                <div class="bj-kpi-lbl">Vigentes</div>
                <div class="bj-kpi-num" id="kpiVigentes">0</div>
                <div class="bj-kpi-sub">Verificados y aplicables</div>
            </div>
            <div class="bj-kpi-ico" style="color:#047857;"><i data-lucide="check-circle-2" class="bj-ico-lg"></i></div>
        </div>
        <div class="bj-kpi is-alert" onclick="irATab('AVISOS')">
            <div>
                <div class="bj-kpi-lbl">Avisos de reforma</div>
                <div class="bj-kpi-num" id="kpiAvisos">0</div>
                <div class="bj-kpi-sub">Pendientes de verificación</div>
            </div>
            <div class="bj-kpi-ico" style="color:#B45309;"><i data-lucide="bell-ring" class="bj-ico-lg"></i></div>
        </div>
        <div class="bj-kpi is-purple" onclick="irATab('MATERIAL_INTERNO')">
            <div>
                <div class="bj-kpi-lbl">Matrices y Tratados</div>
                <div class="bj-kpi-num" id="kpiInternos">0</div>
                <div class="bj-kpi-sub">Material propio y convenios</div>
            </div>
            <div class="bj-kpi-ico" style="color:#4F46E5;"><i data-lucide="scale" class="bj-ico-lg"></i></div>
        </div>
    </div>

    <!-- Tabs -->
    <div class="bj-tabs-wrap" id="bjTabs">
        <button type="button" class="bj-tab active" data-tab="NORMATIVA_VIGENTE" onclick="irATab('NORMATIVA_VIGENTE')"><i data-lucide="scroll-text" class="bj-ico"></i> Normativa vigente <span class="bj-tab-cnt" id="cnt_NORMATIVA_VIGENTE">0</span></button>
        <button type="button" class="bj-tab" data-tab="NORMATIVA_HISTORICA" onclick="irATab('NORMATIVA_HISTORICA')"><i data-lucide="history" class="bj-ico"></i> Normativa histórica <span class="bj-tab-cnt" id="cnt_NORMATIVA_HISTORICA">0</span></button>
        <button type="button" class="bj-tab" data-tab="JURISPRUDENCIA" onclick="irATab('JURISPRUDENCIA')"><i data-lucide="landmark" class="bj-ico"></i> Jurisprudencia <span class="bj-tab-cnt" id="cnt_JURISPRUDENCIA">0</span></button>
        <button type="button" class="bj-tab" data-tab="TRATADOS_CONVENIOS" onclick="irATab('TRATADOS_CONVENIOS')"><i data-lucide="globe" class="bj-ico"></i> Tratados y convenios <span class="bj-tab-cnt" id="cnt_TRATADOS_CONVENIOS">0</span></button>
        <button type="button" class="bj-tab" data-tab="MATERIAL_INTERNO" onclick="irATab('MATERIAL_INTERNO')"><i data-lucide="table-2" class="bj-ico"></i> Material interno <span class="bj-tab-cnt" id="cnt_MATERIAL_INTERNO">0</span></button>
        <button type="button" class="bj-tab" data-tab="CONSULTAS" onclick="irATab('CONSULTAS')"><i data-lucide="lightbulb" class="bj-ico"></i> Consultas y criterios <span class="bj-tab-cnt" id="cnt_CONSULTAS">0</span></button>
        <button type="button" class="bj-tab" data-tab="AVISOS" onclick="irATab('AVISOS')"><i data-lucide="bell-ring" class="bj-ico"></i> Avisos de reforma <span class="bj-tab-badge" id="badgeAvisos" style="display:none;">0</span></button>
        <button type="button" class="bj-tab" data-tab="BASES" onclick="irATab('BASES')"><i data-lucide="link-2" class="bj-ico"></i> Bases comerciales <span class="bj-tab-cnt" id="cnt_BASES">0</span></button>
    </div>

    <!-- Main Card -->
    <div class="bj-card" id="panelDocumentos">
        <div class="bj-card-head">
            <div class="bj-toolbar">
                <div class="bj-search-box">
                    <span class="bj-search-ico"><i data-lucide="search" class="bj-ico"></i></span>
                    <input type="text" id="txtBuscar" class="bj-inp" placeholder="Buscar por título, Registro Oficial, sentencia o asunto..." oninput="renderizar()" />
                </div>
                <div id="wrapFechaHechos" style="display:none;align-items:center;gap:6px;flex:0 0 auto;">
                    <label for="txtFechaHechos" style="font-size:11.5px;font-weight:700;color:#475569;white-space:nowrap;margin:0;">Fecha de hechos:</label>
                    <input type="date" id="txtFechaHechos" class="bj-inp" style="width:150px !important;" title="Muestra normas históricas vigentes en esta fecha" onchange="renderizar()" />
                </div>
                <div id="chipPaisActivoWrap" style="display:none;"></div>
                <select id="selEstadoFiltro" class="bj-inp bj-sel" onchange="renderizar()">
                    <option value="">Estado: Todos</option>
                    <option value="Vigente">Vigente</option>
                    <option value="Reformada">Reformada</option>
                    <option value="Derogada">Derogada</option>
                </select>
            </div>
        </div>
        <div class="bj-table-wrap">
            <table class="bj-table">
                <thead>
                    <tr>
                        <th style="width:38%;">Documento y Fuente Oficial</th>
                        <th style="width:18%;">País / Detalle</th>
                        <th style="width:14%;">Estado</th>
                        <th style="width:16%;">Última Verificación</th>
                        <th style="width:14%;text-align:right;">Asuntos</th>
                    </tr>
                </thead>
                <tbody id="tbodyDocs"></tbody>
            </table>
        </div>
    </div>

    <!-- Panel Consultas y Criterios Jurídicos (4.4) -->
    <div class="bj-card" id="panelConsultas" style="display:none;">
        <div class="bj-card-head">
            <div class="bj-toolbar">
                <div class="bj-search-box">
                    <span class="bj-search-ico"><i data-lucide="search" class="bj-ico"></i></span>
                    <input type="text" id="txtBuscarConsulta" class="bj-inp" placeholder="Buscar por consulta, problema jurídico, materia, análisis o conclusión..." oninput="renderizarConsultas()" />
                </div>
                <button type="button" class="bj-btn-primary" id="btnNuevaConsultaTop" style="display:none;" onclick="abrirModalConsulta(null)"><i data-lucide="plus" class="bj-ico"></i> Nueva consulta</button>
            </div>
        </div>
        <div class="bj-table-wrap">
            <table class="bj-table">
                <thead>
                    <tr>
                        <th style="width:36%;">Consulta y Problema Jurídico</th>
                        <th style="width:16%;">País / Materia</th>
                        <th style="width:18%;">Normativa Consultada</th>
                        <th style="width:16%;">Elaboración / Revisión</th>
                        <th style="width:14%;text-align:right;">Abogada</th>
                    </tr>
                </thead>
                <tbody id="tbodyConsultas"></tbody>
            </table>
        </div>
    </div>

    <!-- Panel Bases Comerciales -->
    <div class="bj-card" id="panelBases" style="display:none;">
        <div class="bj-card-head">
            <div>
                <strong style="font-size:14.5px;color:#0F315F;">Bases Jurídicas Comerciales Contratadas</strong>
                <div style="font-size:12px;color:#64748B;">Accesos directos respetando los términos de licencia y usuarios autorizados de la firma.</div>
            </div>
            <button type="button" class="bj-btn-sec" id="btnAgregarBaseTop" style="display:none;" onclick="abrirModalBase(null)">+ Agregar base</button>
        </div>
        <div class="bj-bases-grid" id="gridBases"></div>
    </div>
</div>

<!-- Drawer Detalle de Documento -->
<div class="bj-drawer-backdrop" id="drawerBackdrop" onclick="if(event.target===this)cerrarDrawer()">
    <div class="bj-drawer">
        <div class="bj-drawer-head">
            <div>
                <span class="bj-cat-tag" id="drwCategoria">-</span>
                <h2 id="drwTitulo" style="margin:6px 0 2px;font-size:16px;font-weight:800;color:#0F172A;">-</h2>
                <div id="drwPaisEstado" style="display:flex;gap:6px;align-items:center;flex-wrap:wrap;margin-top:4px;"></div>
            </div>
            <button type="button" class="bj-btn-sec" onclick="cerrarDrawer()">✕</button>
        </div>
        <div class="bj-drawer-body" id="drwBody"></div>
        <div class="bj-drawer-foot" id="drwFoot"></div>
    </div>
</div>

<!-- Modal Documento -->
<div class="bj-modal-backdrop" id="modalDocBackdrop">
    <div class="bj-modal">
        <div class="bj-modal-head">
            <h3 id="modalDocTitle">Nuevo documento</h3>
            <button type="button" class="bj-btn-sec" onclick="cerrarModalDocumento()">✕</button>
        </div>
        <div class="bj-modal-body">
            <div id="docFormError" style="display:none;background:#FEF2F2;border:1px solid #FECACA;color:#B91C1C;padding:10px 13px;border-radius:10px;font-size:12.5px;font-weight:600;"></div>
            <input type="hidden" id="docId" />
            <div class="bj-form-grid">
                <div class="bj-field">
                    <label>País *</label>
                    <div class="bj-predict-wrap">
                        <div class="bj-predict-bg"></div>
                        <div class="bj-predict-ghost" id="ghostDocPais"></div>
                        <input type="text" id="docPais" class="bj-inp" autocomplete="off" value="Ecuador" />
                    </div>
                </div>
                <div class="bj-field">
                    <label>Sección / Categoría *</label>
                    <select id="docCategoria" class="bj-inp" onchange="actualizarCamposContextuales()">
                        <option value="NORMATIVA_VIGENTE">Normativa vigente</option>
                        <option value="NORMATIVA_HISTORICA">Normativa histórica (fecha de hechos)</option>
                        <option value="JURISPRUDENCIA">Jurisprudencia</option>
                        <option value="TRATADOS_CONVENIOS">Tratados y convenios</option>
                        <option value="MATERIAL_INTERNO">Material interno (matrices / modelos)</option>
                    </select>
                </div>
                <div class="bj-field bj-span-2">
                    <label>Título de la norma, sentencia, tratado o matriz *</label>
                    <input type="text" id="docTitulo" class="bj-inp" placeholder="Ej. Ley de Régimen Tributario Interno / Matriz de Retenciones" />
                </div>
                <div class="bj-field bj-span-2">
                    <label>Resumen / Alcance práctico</label>
                    <textarea id="docResumen" class="bj-inp" rows="2" placeholder="Breve descripción de aplicación"></textarea>
                </div>

                <!-- Fuente Oficial -->
                <div class="bj-field" id="wrapFuenteEcuador">
                    <label>Fuente oficial (Ecuador)</label>
                    <select id="docFuenteTipo" class="bj-inp" onchange="actualizarCamposContextuales()">
                        <option value="Registro Oficial">Registro Oficial</option>
                        <option value="Corte Constitucional">Corte Constitucional</option>
                        <option value="Corte Nacional de Justicia">Corte Nacional de Justicia</option>
                        <option value="Función Judicial">Función Judicial</option>
                        <option value="Entidad Emisora">Otra entidad emisora</option>
                        <option value="Material Interno de la Firma">Material Interno de la Firma</option>
                    </select>
                </div>
                <div class="bj-field" id="wrapFuenteOtro" style="display:none;">
                    <label>Fuente oficial extranjera</label>
                    <input type="text" id="docFuenteDetalle" class="bj-inp" placeholder="Ej. Diário Oficial da União / Gaceta local" />
                </div>
                <div class="bj-field" id="wrapProfLocal" style="display:none;">
                    <label>Profesional local que la validó</label>
                    <div class="bj-predict-wrap">
                        <div class="bj-predict-bg"></div>
                        <div class="bj-predict-ghost" id="ghostProfLocal"></div>
                        <input type="text" id="docProfesionalLocal" class="bj-inp" autocomplete="off" placeholder="Escribe para predecir corresponsal..." />
                    </div>
                </div>
                <div class="bj-field">
                    <label>Entidad emisora</label>
                    <input type="text" id="docEntidad" class="bj-inp" placeholder="Ej. Asamblea Nacional, SRI, Corte Constitucional" />
                </div>

                <div class="bj-field" id="wrapRoNum">
                    <label>N.º de Registro Oficial</label>
                    <input type="text" id="docRoNum" class="bj-inp" placeholder="Ej. Suplemento R.O. 463" />
                </div>
                <div class="bj-field" id="wrapRoFecha">
                    <label>Fecha Registro Oficial</label>
                    <input type="date" id="docRoFecha" class="bj-inp" />
                </div>

                <div class="bj-field">
                    <label>Fecha de publicación</label>
                    <input type="date" id="docFechaPub" class="bj-inp" />
                </div>
                <div class="bj-field">
                    <label>Estado</label>
                    <select id="docEstado" class="bj-inp">
                        <option value="Vigente">Vigente</option>
                        <option value="Reformada">Reformada</option>
                        <option value="Derogada">Derogada</option>
                    </select>
                    <div id="notaEstadoBloqueado" style="display:none;font-size:11px;color:#B45309;margin-top:4px;font-weight:600;">
                        ⚠ Tiene aviso de reforma pendiente: el estado solo cambia al confirmar la verificación.
                    </div>
                </div>

                <!-- Campos contextuales: Histórica -->
                <div class="bj-field" id="wrapVigDesde" style="display:none;">
                    <label>Rango en que rigió — Desde (fecha de hechos)</label>
                    <input type="date" id="docVigDesde" class="bj-inp" />
                </div>
                <div class="bj-field" id="wrapVigHasta" style="display:none;">
                    <label>Rango en que rigió — Hasta (litigios / glosas)</label>
                    <input type="date" id="docVigHasta" class="bj-inp" />
                </div>

                <!-- Campos contextuales: Tratados -->
                <div class="bj-field" id="wrapPaisesTratado" style="display:none;">
                    <label>Países involucrados</label>
                    <input type="text" id="docPaisesTratado" class="bj-inp" placeholder="Ej. EC ↔ BR" />
                </div>
                <div class="bj-field" id="wrapVigTratado" style="display:none;">
                    <label>Vigencia bilateral</label>
                    <input type="text" id="docVigTratado" class="bj-inp" placeholder="Ej. EC ↔ BR · Vigente" />
                </div>

                <!-- Campos contextuales: Material interno -->
                <div class="bj-field" id="wrapVersionInt" style="display:none;">
                    <label>Versión de la matriz / modelo</label>
                    <input type="text" id="docVersionInt" class="bj-inp" placeholder="Ej. v4.2" />
                </div>
                <div class="bj-field" id="wrapFechaVersionInt" style="display:none;">
                    <label>Fecha de versión</label>
                    <input type="date" id="docFechaVersionInt" class="bj-inp" />
                </div>

                <!-- Verificación -->
                <div class="bj-field">
                    <label>Fecha de verificación</label>
                    <input type="date" id="docFechaVerif" class="bj-inp" />
                </div>
                <div class="bj-field">
                    <label>Verificado por</label>
                    <div class="bj-predict-wrap">
                        <div class="bj-predict-bg"></div>
                        <div class="bj-predict-ghost" id="ghostDocVerifPor"></div>
                        <input type="text" id="docVerifPor" class="bj-inp" autocomplete="off" placeholder="Escribe nombre de responsable..." />
                    </div>
                </div>

                <!-- Archivo / URL -->
                <div class="bj-field">
                    <label>Enlace oficial (URL)</label>
                    <input type="url" id="docUrl" class="bj-inp" placeholder="https://..." />
                </div>
                <div class="bj-field">
                    <label style="display:flex;align-items:center;gap:5px;"><i data-lucide="upload-cloud" class="bj-ico"></i> Adjuntar documento (PDF / Word / Excel)</label>
                    <input type="file" id="docArchivo" class="bj-inp" accept=".pdf,.doc,.docx,.xls,.xlsx" />
                </div>

                <!-- Asuntos vinculados -->
                <div class="bj-field bj-span-2" style="position:relative;">
                    <label>Vincular a Asuntos donde se utiliza</label>
                    <button type="button" class="bj-btn-sec" id="btnAsuntosDropdown" style="width:100%;justify-content:space-between;border-radius:10px !important;" onclick="toggleAsuntosDropdown(event)">
                        <span id="lblAsuntosDropdown">Seleccionar asuntos...</span>
                        <i data-lucide="chevron-down" class="bj-ico"></i>
                    </button>
                    <div id="asuntosDropdownMenu" style="display:none;margin-top:6px;border:1px solid #CBD5E1;border-radius:10px;background:#fff;padding:8px;box-shadow:0 10px 25px rgba(15,49,95,.12);">
                        <input type="text" id="txtBuscarAsuntoPicker" class="bj-inp" style="margin-bottom:6px;" placeholder="Filtrar asuntos por código o título..." oninput="renderizarPickerAsuntos()" />
                        <div class="bj-asuntos-picker" id="asuntosPicker" style="border:none;padding:2px;background:#fff;max-height:150px;"></div>
                    </div>
                    <div id="asuntosSeleccionadosChips" style="display:flex;flex-wrap:wrap;gap:6px;margin-top:6px;"></div>
                </div>
            </div>
        </div>
        <div class="bj-modal-foot">
            <button type="button" class="bj-btn-sec bj-btn-warn" id="btnModalReportarReforma" style="display:none;" onclick="reportarReformaDesdeModal()">⚠ Registrar aviso de reforma</button>
            <div style="display:flex;gap:8px;margin-left:auto;">
                <button type="button" class="bj-btn-sec" onclick="cerrarModalDocumento()">Cancelar</button>
                <button type="button" class="bj-btn-primary" onclick="guardarDocumento()">Guardar documento</button>
            </div>
        </div>
    </div>
</div>

<!-- Modal Verificar Reforma -->
<div class="bj-modal-backdrop" id="modalVerifBackdrop">
    <div class="bj-modal" style="width:min(480px,100%);">
        <div class="bj-modal-head">
            <h3>Confirmar verificación de reforma</h3>
            <button type="button" class="bj-btn-sec" onclick="cerrarModalVerif()">✕</button>
        </div>
        <div class="bj-modal-body">
            <input type="hidden" id="verifDocId" />
            <div style="font-size:12.5px;color:#475569;background:#FFFBEB;border:1px solid #FDE68A;padding:10px 12px;border-radius:10px;">
                El estado de la norma solo cambia cuando una integrante del equipo verifica el texto oficial.
            </div>
            <div class="bj-field">
                <label>Nuevo estado verificado</label>
                <select id="verifNuevoEstado" class="bj-inp">
                    <option value="Reformada">Reformada</option>
                    <option value="Derogada">Derogada</option>
                    <option value="Vigente">Se mantiene Vigente (falsa alarma / sin cambio sustancial)</option>
                </select>
            </div>
            <div class="bj-field">
                <label>Verificado por</label>
                <div class="bj-predict-wrap">
                    <div class="bj-predict-bg"></div>
                    <div class="bj-predict-ghost" id="ghostVerifModal"></div>
                    <input type="text" id="verifVerificadoPor" class="bj-inp" autocomplete="off" placeholder="Escribe quien verificó..." />
                </div>
            </div>
            <div class="bj-field">
                <label>Nota de verificación</label>
                <textarea id="verifNota" class="bj-inp" rows="3" placeholder="Ej. Revisado en Suplemento del Registro Oficial N°..."></textarea>
            </div>
        </div>
        <div class="bj-modal-foot">
            <button type="button" class="bj-btn-sec" onclick="cerrarModalVerif()">Cancelar</button>
            <button type="button" class="bj-btn-primary bj-btn-ok" onclick="confirmarVerificacionReforma()">Confirmar verificación</button>
        </div>
    </div>
</div>

<!-- Modal Consulta / Criterio Jurídico (4.4) -->
<div class="bj-modal-backdrop" id="modalConsultaBackdrop">
    <div class="bj-modal">
        <div class="bj-modal-head">
            <h3 id="modalConsultaTitle">Nueva consulta y criterio jurídico</h3>
            <button type="button" class="bj-btn-sec" onclick="cerrarModalConsulta()">✕</button>
        </div>
        <div class="bj-modal-body">
            <div id="conFormError" style="display:none;background:#FEF2F2;border:1px solid #FECACA;color:#B91C1C;padding:10px 13px;border-radius:10px;font-size:12.5px;font-weight:600;"></div>
            <input type="hidden" id="conId" />
            <div class="bj-form-grid">
                <div class="bj-field bj-span-2">
                    <label>Consulta formulada *</label>
                    <input type="text" id="conConsulta" class="bj-inp" placeholder="Ej. ¿Aplica retención en la fuente por servicios técnicos prestados desde el exterior?" />
                </div>
                <div class="bj-field">
                    <label>País *</label>
                    <div class="bj-predict-wrap">
                        <div class="bj-predict-ghost" id="ghostConPais"></div>
                        <input type="text" id="conPais" class="bj-inp" autocomplete="off" placeholder="Escribe un país..." />
                    </div>
                </div>
                <div class="bj-field">
                    <label>Jurisdicción</label>
                    <input type="text" id="conJurisdiccion" class="bj-inp" placeholder="Ej. Nacional / SRI / Contencioso Tributario" />
                </div>
                <div class="bj-field bj-span-2">
                    <label>Materia *</label>
                    <input type="text" id="conMateria" class="bj-inp" placeholder="Ej. Tributario, Societario, Laboral, Civil" />
                </div>
                <div class="bj-field bj-span-2">
                    <label>Problema jurídico *</label>
                    <textarea id="conProblema" class="bj-inp" rows="2" placeholder="Define el punto jurídico controvertido o duda central"></textarea>
                </div>

                <div class="bj-field bj-span-2">
                    <label>Normativa y jurisprudencia consultada (Biblioteca Jurídica)</label>
                    <button type="button" class="bj-btn-sec" style="width:100%;justify-content:space-between;border-radius:10px !important;" onclick="toggleConDocsDropdown(event)">
                        <span id="lblConDocsDropdown">Seleccionar normas o sentencias...</span>
                        <i data-lucide="chevron-down" class="bj-ico"></i>
                    </button>
                    <div id="conDocsDropdownMenu" style="display:none;margin-top:6px;border:1px solid #CBD5E1;border-radius:10px;background:#fff;padding:8px;box-shadow:0 10px 25px rgba(15,49,95,.12);">
                        <input type="text" id="txtBuscarConDoc" class="bj-inp" style="margin-bottom:6px;" placeholder="Filtrar normas o sentencias..." oninput="renderizarPickerConDocs()" />
                        <div class="bj-asuntos-picker" id="conDocsPicker" style="border:none;padding:2px;background:#fff;max-height:140px;"></div>
                    </div>
                    <div id="conDocsChips" style="display:flex;flex-wrap:wrap;gap:6px;margin-top:6px;"></div>
                </div>
                <div class="bj-field bj-span-2">
                    <label>Normativa / jurisprudencia adicional (texto libre)</label>
                    <input type="text" id="conNormativaAd" class="bj-inp" placeholder="Artículos específicos, oficios o resoluciones adicionales" />
                </div>
                <div class="bj-field bj-span-2">
                    <label>Análisis realizado *</label>
                    <textarea id="conAnalisis" class="bj-inp" rows="3" placeholder="Razonamiento jurídico, interpretación de normas y precedentes"></textarea>
                </div>
                <div class="bj-field bj-span-2">
                    <label>Conclusión *</label>
                    <textarea id="conConclusion" class="bj-inp" rows="3" placeholder="Criterio concreto adoptado por la firma para futuras consultas"></textarea>
                </div>

                <div class="bj-field">
                    <label>Fecha de elaboración *</label>
                    <input type="date" id="conFechaElab" class="bj-inp" />
                </div>
                <div class="bj-field">
                    <label>Fecha de última revisión</label>
                    <input type="date" id="conFechaRev" class="bj-inp" />
                </div>
                <div class="bj-field bj-span-2">
                    <label>Abogada responsable *</label>
                    <div class="bj-predict-wrap">
                        <div class="bj-predict-ghost" id="ghostConAbogada"></div>
                        <input type="text" id="conAbogada" class="bj-inp" autocomplete="off" placeholder="Escribe nombre de abogada responsable..." />
                    </div>
                </div>
            </div>
        </div>
        <div class="bj-modal-foot" style="justify-content:flex-end;">
            <button type="button" class="bj-btn-sec" onclick="cerrarModalConsulta()">Cancelar</button>
            <button type="button" class="bj-btn-primary" onclick="guardarConsulta()">Guardar consulta</button>
        </div>
    </div>
</div>

<!-- Modal Base Comercial -->
<div class="bj-modal-backdrop" id="modalBaseBackdrop">
    <div class="bj-modal" style="width:min(480px,100%);">
        <div class="bj-modal-head">
            <h3 id="modalBaseTitle">Base comercial externa</h3>
            <button type="button" class="bj-btn-sec" onclick="cerrarModalBase()">✕</button>
        </div>
        <div class="bj-modal-body">
            <input type="hidden" id="baseId" />
            <div class="bj-field">
                <label>Nombre de la plataforma *</label>
                <input type="text" id="baseNombre" class="bj-inp" placeholder="Ej. Lexis / Fiel Web" />
            </div>
            <div class="bj-field">
                <label>Proveedor</label>
                <input type="text" id="baseProveedor" class="bj-inp" placeholder="Ej. Ediciones Legales" />
            </div>
            <div class="bj-field">
                <label>Cobertura de países</label>
                <input type="text" id="basePais" class="bj-inp" placeholder="Ej. Ecuador / Regional" />
            </div>
            <div class="bj-field">
                <label>URL de acceso</label>
                <input type="url" id="baseUrl" class="bj-inp" placeholder="https://..." />
            </div>
            <div class="bj-field">
                <label>Condición de licencia</label>
                <textarea id="baseLicencia" class="bj-inp" rows="2" placeholder="Recordatorio de uso autorizado y límites de licencia"></textarea>
            </div>
        </div>
        <div class="bj-modal-foot">
            <button type="button" class="bj-btn-sec" onclick="cerrarModalBase()">Cancelar</button>
            <button type="button" class="bj-btn-primary" onclick="guardarBase()">Guardar</button>
        </div>
    </div>
</div>

</div>
<!-- /.bj-scope -->

<script>
(function () {
    var API = 'BibliotecaOperacion.ashx';
    var state = {
        usuarioActual: 'Equipo Legal',
        documentos: [],
        consultas: [],
        basesComerciales: [],
        asuntos: [],
        paises: [],
        corresponsales: [],
        responsables: [],
        tabActual: 'NORMATIVA_VIGENTE',
        paisRapido: 'TODOS',
        paisExacto: '',
        docSeleccionadoId: null,
        consultaSeleccionadaId: null,
        asuntosSeleccionados: [],
        conDocsSeleccionados: []
    };

    var CATEGORIA_LBL = {
        NORMATIVA_VIGENTE: 'Normativa vigente',
        NORMATIVA_HISTORICA: 'Normativa histórica',
        JURISPRUDENCIA: 'Jurisprudencia',
        TRATADOS_CONVENIOS: 'Tratados y convenios',
        MATERIAL_INTERNO: 'Material interno'
    };

    function esc(s) {
        return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    function banderaHtml(pais) {
        if (!pais) return '';
        if (window.getLegalFlagHtml) return window.getLegalFlagHtml(pais);
        return '';
    }

    function refrescarIconos() {
        if (window.lucide && window.lucide.createIcons) {
            window.lucide.createIcons();
        }
    }

    function cargarDatos() {
        fetch(API + '?accion=listar', { credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.ok) return;
                state.usuarioActual = res.usuarioActual || 'Equipo Legal';
                state.documentos = res.documentos || [];
                state.consultas = res.consultas || [];
                state.basesComerciales = res.basesComerciales || [];
                state.asuntos = res.asuntos || [];
                state.paises = res.paises || ['Ecuador'];
                state.corresponsales = res.corresponsales || [];
                state.responsables = res.responsables || [];
                renderizarListaPaisesPop();
                renderizar();
                if (state.docSeleccionadoId) {
                    var existe = state.documentos.find(function (d) { return d.Id === state.docSeleccionadoId; });
                    if (existe) abrirDrawer(state.docSeleccionadoId);
                } else if (state.consultaSeleccionadaId) {
                    var existeCon = state.consultas.find(function (c) { return c.Id === state.consultaSeleccionadaId; });
                    if (existeCon) abrirDrawerConsulta(state.consultaSeleccionadaId);
                }
            })
            .catch(function (err) { console.error(err); });
    }

    function obtenerListaPaises() {
        var lista = [];
        var seen = {};
        (state.paises || []).forEach(function (p) {
            if (p && !seen[p.toLowerCase()]) { seen[p.toLowerCase()] = true; lista.push(p); }
        });
        (state.documentos || []).forEach(function (d) {
            if (d.Pais && !seen[d.Pais.toLowerCase()]) { seen[d.Pais.toLowerCase()] = true; lista.push(d.Pais); }
        });
        return lista;
    }

    function vincularPredictorTab(inputId, ghostId, getItemsFn, onUpdateFn) {
        var inp = document.getElementById(inputId);
        var ghost = document.getElementById(ghostId);
        if (!inp || !ghost) return;

        function actualizarGhost() {
            var val = inp.value || '';
            if (!val) { ghost.innerHTML = ''; inp.dataset.prediccion = ''; return; }
            var low = val.toLowerCase();
            var items = getItemsFn() || [];
            var match = items.find(function (it) {
                return it && it.toLowerCase().indexOf(low) === 0 && it.length > val.length;
            });
            if (match) {
                inp.dataset.prediccion = match;
                ghost.innerHTML = '<span class="bj-g-typed">' + esc(val) + '</span><span>' + esc(match.slice(val.length)) + '</span>';
            } else {
                inp.dataset.prediccion = '';
                ghost.innerHTML = '';
            }
        }

        inp.addEventListener('input', function () {
            actualizarGhost();
            if (onUpdateFn) onUpdateFn();
        });
        inp.addEventListener('keydown', function (ev) {
            if ((ev.key === 'Tab' || ev.key === 'ArrowRight') && inp.dataset.prediccion) {
                if (ev.key === 'ArrowRight' && inp.selectionStart !== inp.value.length) return;
                ev.preventDefault();
                inp.value = inp.dataset.prediccion;
                actualizarGhost();
                if (onUpdateFn) onUpdateFn();
            }
        });
        inp.addEventListener('blur', function () {
            ghost.innerHTML = '';
        });
        inp.addEventListener('focus', actualizarGhost);
        inp._actualizarGhost = actualizarGhost;
    }

    function obtenerNombresCorresponsalesPais() {
        var pLow = (document.getElementById('docPais').value || '').trim().toLowerCase();
        return (state.corresponsales || []).filter(function (c) {
            return !pLow || (c.pais || '').toLowerCase() === pLow;
        }).map(function (c) { return c.nombre; });
    }

    function obtenerNombresResponsables() {
        return (state.responsables || []).map(function (r) { return r.nombre; });
    }

    window.toggleCountryPopover = function (ev) {
        if (ev) ev.stopPropagation();
        var pop = document.getElementById('countryPopover');
        pop.classList.toggle('open');
        if (pop.classList.contains('open')) {
            document.getElementById('txtBuscarPaisPop').value = '';
            renderizarListaPaisesPop();
            setTimeout(function () { document.getElementById('txtBuscarPaisPop').focus(); }, 30);
        }
    };

    document.addEventListener('click', function (ev) {
        var wrap = document.querySelector('.bj-country-picker-wrap');
        var pop = document.getElementById('countryPopover');
        if (pop && pop.classList.contains('open') && wrap && !wrap.contains(ev.target)) {
            pop.classList.remove('open');
        }
    });

    window.renderizarListaPaisesPop = function () {
        var q = (document.getElementById('txtBuscarPaisPop').value || '').toLowerCase().trim();
        var lista = obtenerListaPaises().filter(function (p) {
            return !q || p.toLowerCase().indexOf(q) !== -1;
        });
        var counts = {};
        state.documentos.forEach(function (d) {
            var p = d.Pais || 'Ecuador';
            counts[p] = (counts[p] || 0) + 1;
        });

        var html = '';
        if (!q) {
            html += '<div role="option" class="bj-country-opt ' + (!state.paisExacto ? 'active' : '') + '" onclick="seleccionarPaisExacto(\'\')">' +
                '<span style="display:inline-flex;align-items:center;gap:6px;"><i data-lucide="globe" class="bj-ico"></i> Todos los países</span></div>';
        }
        html += lista.map(function (p) {
            var act = state.paisExacto.toLowerCase() === p.toLowerCase() ? 'active' : '';
            return '<div role="option" class="bj-country-opt ' + act + '" onclick="seleccionarPaisExacto(\'' + esc(p).replace(/'/g, "\\'") + '\')">' +
                '<span style="display:inline-flex;align-items:center;">' + banderaHtml(p) + esc(p) + '</span></div>';
        }).join('');

        if (!lista.length) html = '<div style="padding:12px;text-align:center;font-size:12px;color:#64748B;">Sin coincidencias</div>';
        document.getElementById('listPaisesPop').innerHTML = html;
        refrescarIconos();
    };

    window.seleccionarPaisExacto = function (pais) {
        state.paisExacto = pais;
        document.getElementById('countryPopover').classList.remove('open');
        document.getElementById('lblCountryPicker').innerHTML = pais
            ? (banderaHtml(pais) + esc(pais))
            : '<i data-lucide="globe" class="bj-ico"></i> País: Todos';
        renderizar();
    };

    window.irATab = function (tab) {
        state.tabActual = tab;
        document.querySelectorAll('#bjTabs .bj-tab').forEach(function (b) {
            b.classList.toggle('active', b.getAttribute('data-tab') === tab);
        });
        document.getElementById('panelDocumentos').style.display = (tab === 'BASES' || tab === 'CONSULTAS') ? 'none' : 'block';
        document.getElementById('panelConsultas').style.display = (tab === 'CONSULTAS') ? 'block' : 'none';
        document.getElementById('panelBases').style.display = (tab === 'BASES') ? 'block' : 'none';
        var wfh = document.getElementById('wrapFechaHechos');
        if (wfh) wfh.style.display = (tab === 'NORMATIVA_HISTORICA') ? 'inline-flex' : 'none';
        renderizar();
    };

    window.filtrarEstadoRapido = function (estado) {
        document.getElementById('selEstadoFiltro').value = estado;
        if (state.tabActual === 'BASES' || state.tabActual === 'AVISOS') irATab('NORMATIVA_VIGENTE');
        else renderizar();
    };

    window.renderizar = function () {
        var docs = state.documentos || [];
        var avisosCount = docs.filter(function (d) { return d.TieneAvisoReforma; }).length;
        var vigentesCount = docs.filter(function (d) { return (d.Estado || '').toLowerCase() === 'vigente'; }).length;
        var internosCount = docs.filter(function (d) { return d.Categoria === 'MATERIAL_INTERNO' || d.Categoria === 'TRATADOS_CONVENIOS'; }).length;

        document.getElementById('kpiTotal').textContent = docs.length;
        document.getElementById('kpiVigentes').textContent = vigentesCount;
        document.getElementById('kpiAvisos').textContent = avisosCount;
        document.getElementById('kpiInternos').textContent = internosCount;

        ['NORMATIVA_VIGENTE', 'NORMATIVA_HISTORICA', 'JURISPRUDENCIA', 'TRATADOS_CONVENIOS', 'MATERIAL_INTERNO'].forEach(function (cat) {
            var el = document.getElementById('cnt_' + cat);
            if (el) el.textContent = docs.filter(function (d) { return d.Categoria === cat; }).length;
        });
        document.getElementById('cnt_BASES').textContent = (state.basesComerciales || []).length;
        var elCon = document.getElementById('cnt_CONSULTAS');
        if (elCon) elCon.textContent = (state.consultas || []).length;

        var badge = document.getElementById('badgeAvisos');
        if (avisosCount > 0) {
            badge.style.display = 'inline-block';
            badge.textContent = avisosCount;
        } else {
            badge.style.display = 'none';
        }

        // Chip país exacto activo
        var chipWrap = document.getElementById('chipPaisActivoWrap');
        if (state.paisExacto) {
            chipWrap.style.display = 'inline-flex';
            chipWrap.innerHTML = '<span class="bj-active-filter-chip">' + banderaHtml(state.paisExacto) + esc(state.paisExacto) +
                '<button type="button" class="bj-chip-x" onclick="seleccionarPaisExacto(\'\')" title="Quitar filtro">✕</button></span>';
        } else {
            chipWrap.style.display = 'none';
            chipWrap.innerHTML = '';
        }

        if (state.tabActual === 'BASES') {
            renderizarBases();
            return;
        }
        if (state.tabActual === 'CONSULTAS') {
            renderizarConsultas();
            return;
        }

        var q = (document.getElementById('txtBuscar').value || '').toLowerCase().trim();
        var estSel = document.getElementById('selEstadoFiltro').value;
        var fechaHechos = (state.tabActual === 'NORMATIVA_HISTORICA' && document.getElementById('txtFechaHechos'))
            ? document.getElementById('txtFechaHechos').value : '';

        var filtrados = docs.filter(function (d) {
            if (state.tabActual === 'AVISOS') {
                if (!d.TieneAvisoReforma) return false;
            } else if (d.Categoria !== state.tabActual) {
                return false;
            }

            if (fechaHechos) {
                var desde = d.VigenciaDesde || '';
                var hasta = d.VigenciaHasta || '';
                if (!desde && !hasta) return false;
                if (desde && fechaHechos < desde) return false;
                if (hasta && fechaHechos > hasta) return false;
            }

            if (state.paisExacto && (d.Pais || '').toLowerCase() !== state.paisExacto.toLowerCase()) return false;
            if (estSel && (d.Estado || '').toLowerCase() !== estSel.toLowerCase()) return false;

            if (q) {
                var asuntosStr = (d.AsuntosVinculados || []).map(function (a) { return a.Codigo + ' ' + a.Titulo; }).join(' ');
                var blob = [d.Titulo, d.Resumen, d.Pais, d.FuenteTipo, d.FuenteDetalle, d.ProfesionalLocal, d.RegistroOficialNumero, d.EntidadEmisora, d.PaisesInvolucrados, asuntosStr].join(' ').toLowerCase();
                if (blob.indexOf(q) === -1) return false;
            }
            return true;
        });

        var tbody = document.getElementById('tbodyDocs');
        if (!filtrados.length) {
            var emptyMeta = {
                NORMATIVA_VIGENTE: { ico: 'scroll-text', tit: 'Sin normativa vigente registrada', desc: 'Registra leyes, reglamentos y resoluciones actualmente aplicables.', btn: '+ Agregar normativa vigente' },
                NORMATIVA_HISTORICA: { ico: 'history', tit: 'Sin normativa histórica registrada', desc: 'Cataloga textos anteriores con su rango de vigencia a la fecha de los hechos (litigios y glosas).', btn: '+ Agregar normativa histórica' },
                JURISPRUDENCIA: { ico: 'landmark', tit: 'Sin jurisprudencia registrada', desc: 'Guarda sentencias y precedentes relevantes de Cortes y tribunales.', btn: '+ Agregar sentencia' },
                TRATADOS_CONVENIOS: { ico: 'globe', tit: 'Sin tratados o convenios registrados', desc: 'Registra convenios internacionales (ej. doble imposición) con los países involucrados y su vigencia bilateral.', btn: '+ Agregar tratado o convenio' },
                MATERIAL_INTERNO: { ico: 'table-2', tit: 'Sin material interno registrado', desc: 'Sube matrices propias de la firma (retenciones, convenios, obligaciones) con versión y fecha.', btn: '+ Cargar matriz o modelo' },
                AVISOS: { ico: 'bell-ring', tit: 'Sin avisos de reforma pendientes', desc: 'Cuando se reporte una reforma sobre una norma catalogada, aparecerá aquí hasta que una abogada la verifique.', btn: '' }
            }[state.tabActual] || { ico: 'scale', tit: 'Sin documentos en esta sección', desc: 'No hay registros con los filtros actuales.', btn: '+ Agregar en esta sección' };

            tbody.innerHTML = '<tr><td colspan="5" class="bj-empty">' +
                '<div style="display:inline-flex;align-items:center;justify-content:center;width:52px;height:52px;border-radius:14px;background:#eef4fb;color:#0f4c81;margin-bottom:10px;">' +
                '<i data-lucide="' + emptyMeta.ico + '" class="bj-ico-lg"></i></div>' +
                '<div class="bj-empty-title">' + emptyMeta.tit + '</div>' +
                '<div style="font-size:12.5px;color:#64748B;margin-bottom:14px;max-width:480px;margin-left:auto;margin-right:auto;">' + emptyMeta.desc + '</div>' +
                (emptyMeta.btn ? '<button type="button" class="bj-btn-primary" onclick="abrirModalDocumento(null)"><i data-lucide="plus" class="bj-ico"></i> ' + emptyMeta.btn + '</button>' : '') +
                '</td></tr>';
            refrescarIconos();
            return;
        }

        tbody.innerHTML = filtrados.map(function (d) {
            var estCls = d.Estado === 'Vigente' ? 'bj-st-vigente' : (d.Estado === 'Derogada' ? 'bj-st-derogada' : 'bj-st-reformada');
            var paisNombre = d.Pais || 'Ecuador';
            var fuenteTxt = paisNombre.toLowerCase() === 'ecuador'
                ? [d.FuenteTipo, d.RegistroOficialNumero, d.EntidadEmisora].filter(Boolean).join(' · ')
                : [d.FuenteDetalle || 'Fuente local', d.ProfesionalLocal ? ('Validado por: ' + d.ProfesionalLocal) : '', d.EntidadEmisora].filter(Boolean).join(' · ');

            var detalleCol = '<span style="display:inline-flex;align-items:center;font-weight:700;">' + banderaHtml(paisNombre) + esc(paisNombre) + '</span>';
            if (d.Categoria === 'MATERIAL_INTERNO' && d.VersionInterna) {
                detalleCol += '<div class="bj-doc-sub">Versión ' + esc(d.VersionInterna) + (d.FechaVersionInterna ? ' (' + esc(d.FechaVersionInterna) + ')' : '') + '</div>';
            } else if (d.Categoria === 'TRATADOS_CONVENIOS' && d.PaisesInvolucrados) {
                detalleCol += '<div class="bj-doc-sub">' + esc(d.PaisesInvolucrados) + '</div>';
            } else if (d.Categoria === 'NORMATIVA_HISTORICA' && (d.VigenciaDesde || d.VigenciaHasta)) {
                detalleCol += '<div class="bj-doc-sub">' + esc(d.VigenciaDesde || '?') + ' → ' + esc(d.VigenciaHasta || '?') + '</div>';
            }

            var alertaHtml = d.TieneAvisoReforma
                ? '<div><span class="bj-alert-tag"><i data-lucide="bell-ring" class="bj-ico" style="width:12px;height:12px;"></i> Reforma reportada</span></div>'
                : '';

            var asuntosCount = (d.AsuntosVinculados || []).length;
            var asuntosHtml = asuntosCount > 0
                ? '<span class="bj-cat-tag">' + asuntosCount + ' asunto(s)</span>'
                : '<span style="color:#94A3B8;font-size:11.5px;">Sin vincular</span>';

            return '<tr onclick="abrirDrawer(\'' + esc(d.Id) + '\')">' +
                '<td><div class="bj-doc-title">' + esc(d.Titulo) + '</div><div class="bj-doc-sub">' + esc(fuenteTxt || 'Sin fuente registrada') + '</div></td>' +
                '<td>' + detalleCol + '</td>' +
                '<td><span class="bj-pill ' + estCls + '">' + esc(d.Estado || 'Vigente') + '</span>' + alertaHtml + '</td>' +
                '<td><div style="font-weight:700;color:#0F172A;">' + esc(d.VerificadoPor || '-') + '</div><div class="bj-doc-sub">' + esc(d.FechaVerificacion || 'Sin fecha') + '</div></td>' +
                '<td style="text-align:right;">' + asuntosHtml + '</td>' +
                '</tr>';
        }).join('');
        refrescarIconos();
    };

    window.renderizarConsultas = function () {
        var tbody = document.getElementById('tbodyConsultas');
        var btnTop = document.getElementById('btnNuevaConsultaTop');
        if (btnTop) btnTop.style.display = (state.consultas && state.consultas.length) ? 'inline-flex' : 'none';
        var q = (document.getElementById('txtBuscarConsulta').value || '').toLowerCase().trim();
        var lista = (state.consultas || []).filter(function (c) {
            if (state.paisExacto && (c.Pais || '').toLowerCase() !== state.paisExacto.toLowerCase()) return false;
            if (q) {
                var docsTxt = (c.DocumentosVinculados || []).map(function (d) { return d.Titulo; }).join(' ');
                var blob = [c.ConsultaFormulada, c.Pais, c.Jurisdiccion, c.Materia, c.ProblemaJuridico, c.NormativaAdicional, c.Analisis, c.Conclusion, c.AbogadaResponsable, docsTxt].join(' ').toLowerCase();
                if (blob.indexOf(q) === -1) return false;
            }
            return true;
        });

        if (!lista.length) {
            tbody.innerHTML = '<tr><td colspan="5" class="bj-empty">' +
                '<div style="display:inline-flex;align-items:center;justify-content:center;width:52px;height:52px;border-radius:14px;background:#eef4fb;color:#0f4c81;margin-bottom:10px;"><i data-lucide="lightbulb" class="bj-ico-lg"></i></div>' +
                '<div class="bj-empty-title">Sin consultas ni criterios registrados</div>' +
                '<div style="font-size:12.5px;color:#64748B;margin-bottom:14px;max-width:480px;margin-left:auto;margin-right:auto;">Guarda aquí investigaciones legales ya resueltas para recuperar su análisis y conclusión sin empezar de cero.</div>' +
                '<button type="button" class="bj-btn-primary" onclick="abrirModalConsulta(null)"><i data-lucide="plus" class="bj-ico"></i> Registrar consulta o criterio</button>' +
                '</td></tr>';
            refrescarIconos();
            return;
        }

        tbody.innerHTML = lista.map(function (c) {
            var docsCnt = (c.DocumentosVinculados || []).length;
            var normTxt = docsCnt > 0 ? (docsCnt + ' norma(s) vinculada(s)') : (c.NormativaAdicional ? 'Referencia externa' : 'Sin vincular');
            return '<tr onclick="abrirDrawerConsulta(\'' + esc(c.Id) + '\')">' +
                '<td><div class="bj-doc-title">' + esc(c.ConsultaFormulada) + '</div><div class="bj-doc-sub">' + esc((c.ProblemaJuridico || '').slice(0, 110)) + ((c.ProblemaJuridico || '').length > 110 ? '...' : '') + '</div></td>' +
                '<td><span style="display:inline-flex;align-items:center;font-weight:700;">' + banderaHtml(c.Pais) + esc(c.Pais) + '</span><div class="bj-doc-sub">' + esc(c.Materia) + (c.Jurisdiccion ? ' · ' + esc(c.Jurisdiccion) : '') + '</div></td>' +
                '<td><span class="bj-cat-tag">' + esc(normTxt) + '</span></td>' +
                '<td><div style="font-weight:700;color:#0F172A;">' + esc(c.FechaElaboracion || '-') + '</div><div class="bj-doc-sub">Rev: ' + esc(c.FechaUltimaRevision || 'Pendiente') + '</div></td>' +
                '<td style="text-align:right;font-weight:700;color:#0F315F;">' + esc(c.AbogadaResponsable) + '</td>' +
                '</tr>';
        }).join('');
        refrescarIconos();
    };

    window.abrirDrawerConsulta = function (id) {
        var c = (state.consultas || []).find(function (x) { return x.Id === id; });
        if (!c) return;
        state.consultaSeleccionadaId = id;
        state.docSeleccionadoId = null;

        document.getElementById('drwCategoria').textContent = 'Consulta y Criterio · ' + (c.Materia || '');
        document.getElementById('drwTitulo').textContent = c.ConsultaFormulada;
        document.getElementById('drwPaisEstado').innerHTML =
            '<span class="bj-cat-tag">' + banderaHtml(c.Pais) + esc(c.Pais) + '</span>' +
            (c.Jurisdiccion ? '<span class="bj-cat-tag">' + esc(c.Jurisdiccion) + '</span>' : '');

        var docsHtml = (c.DocumentosVinculados && c.DocumentosVinculados.length)
            ? c.DocumentosVinculados.map(function (d) {
                return '<span role="button" tabindex="0" class="bj-asunto-chip" style="cursor:pointer;" onclick="cerrarDrawer();irATab(\'NORMATIVA_VIGENTE\');abrirDrawer(\'' + d.Id + '\')">' + banderaHtml(d.Pais) + esc(d.Titulo) + '</span>';
            }).join('')
            : '';

        var html = '' +
            '<div class="bj-section-box"><div class="bj-section-title">1. Problema jurídico</div><div style="font-size:13px;color:#0F172A;line-height:1.5;">' + esc(c.ProblemaJuridico) + '</div></div>' +
            '<div class="bj-section-box"><div class="bj-section-title">2. Normativa y jurisprudencia consultada</div>' +
            (docsHtml ? '<div style="margin-bottom:6px;">' + docsHtml + '</div>' : '') +
            (c.NormativaAdicional ? '<div style="font-size:12.5px;color:#334155;">' + esc(c.NormativaAdicional) + '</div>' : (!docsHtml ? '<span style="font-size:12px;color:#64748B;">Sin normativa vinculada.</span>' : '')) +
            '</div>' +
            '<div class="bj-section-box"><div class="bj-section-title">Análisis realizado</div><div style="font-size:12.5px;color:#334155;white-space:pre-line;line-height:1.55;">' + esc(c.Analisis) + '</div></div>' +
            '<div class="bj-section-box" style="background:#F0F7FF;border-color:#BFDBFE;">' +
            '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">' +
            '<div class="bj-section-title" style="margin:0;color:#0F4C81;">Conclusión / Criterio adoptado</div>' +
            '<button type="button" class="bj-btn-sec" style="padding:4px 10px !important;font-size:11.5px !important;" onclick="copiarConclusionConsulta(\'' + esc(c.Id) + '\')">Copiar</button>' +
            '</div>' +
            '<div style="font-size:13px;font-weight:600;color:#0F172A;white-space:pre-line;line-height:1.55;">' + esc(c.Conclusion) + '</div></div>' +
            '<div class="bj-section-box"><div class="bj-section-title">3. Control y trazabilidad</div><div class="bj-meta-grid">' +
            '<div class="bj-meta-item"><label>Fecha de elaboración</label><span>' + esc(c.FechaElaboracion || '-') + '</span></div>' +
            '<div class="bj-meta-item"><label>Última revisión</label><span>' + esc(c.FechaUltimaRevision || 'Sin revisión posterior') + '</span></div>' +
            '<div class="bj-meta-item bj-span-2"><label>Abogada responsable</label><span>' + esc(c.AbogadaResponsable || '-') + '</span></div>' +
            '</div></div>';

        document.getElementById('drwBody').innerHTML = html;
        document.getElementById('drwFoot').innerHTML =
            '<div style="display:flex;gap:6px;">' +
            '<button type="button" class="bj-btn-sec bj-btn-ok" onclick="marcarConsultaRevisada(\'' + esc(c.Id) + '\')">✓ Revisada hoy</button>' +
            '<button type="button" class="bj-btn-sec bj-btn-danger" onclick="eliminarConsulta(\'' + esc(c.Id) + '\')">Eliminar</button>' +
            '</div>' +
            '<button type="button" class="bj-btn-primary" onclick="abrirModalConsulta(\'' + esc(c.Id) + '\')">Editar consulta</button>';

        document.getElementById('drawerBackdrop').classList.add('open');
        refrescarIconos();
    };

    window.copiarConclusionConsulta = function (id) {
        var c = (state.consultas || []).find(function (x) { return x.Id === id; });
        if (!c || !navigator.clipboard) return;
        navigator.clipboard.writeText(c.Conclusion || '').then(function () {
            Swal.fire({ icon: 'success', title: 'Conclusión copiada', timer: 1300, showConfirmButton: false });
        });
    };

    window.marcarConsultaRevisada = function (id) {
        fetch(API, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'same-origin',
            body: JSON.stringify({ accion: 'marcar_consulta_revisada', id: id })
        })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (res && res.ok) {
                Swal.fire({ icon: 'success', title: 'Revisión actualizada', timer: 1400, showConfirmButton: false });
                cargarDatos();
            }
        });
    };

    window.abrirModalConsulta = function (id) {
        var c = id ? (state.consultas || []).find(function (x) { return x.Id === id; }) : null;
        document.getElementById('modalConsultaTitle').textContent = c ? 'Editar consulta y criterio' : 'Nueva consulta y criterio jurídico';
        document.getElementById('conId').value = c ? c.Id : '';
        document.getElementById('conConsulta').value = c ? (c.ConsultaFormulada || '') : '';
        document.getElementById('conPais').value = c ? (c.Pais || '') : '';
        document.getElementById('conJurisdiccion').value = c ? (c.Jurisdiccion || '') : '';
        document.getElementById('conMateria').value = c ? (c.Materia || '') : '';
        document.getElementById('conProblema').value = c ? (c.ProblemaJuridico || '') : '';
        document.getElementById('conNormativaAd').value = c ? (c.NormativaAdicional || '') : '';
        document.getElementById('conAnalisis').value = c ? (c.Analisis || '') : '';
        document.getElementById('conConclusion').value = c ? (c.Conclusion || '') : '';
        document.getElementById('conFechaElab').value = c ? (c.FechaElaboracion || '') : '';
        document.getElementById('conFechaRev').value = c ? (c.FechaUltimaRevision || '') : '';
        document.getElementById('conAbogada').value = c ? (c.AbogadaResponsable || '') : '';
        var hoyIso = new Date().toISOString().slice(0, 10);
        document.getElementById('conFechaElab').setAttribute('max', hoyIso);
        document.getElementById('conFechaRev').setAttribute('max', hoyIso);

        state.conDocsSeleccionados = c && c.DocumentosVinculados
            ? c.DocumentosVinculados.map(function (d) { return { id: d.Id, titulo: d.Titulo, pais: d.Pais }; })
            : [];
        document.getElementById('conDocsDropdownMenu').style.display = 'none';
        document.getElementById('txtBuscarConDoc').value = '';
        renderizarPickerConDocs();
        renderizarChipsConDocs();
        mostrarErrorCon('');
        ['conPais', 'conAbogada'].forEach(function (fid) {
            var el = document.getElementById(fid);
            if (el && el._actualizarGhost) el._actualizarGhost();
        });
        document.getElementById('modalConsultaBackdrop').classList.add('open');
    };

    window.cerrarModalConsulta = function () {
        document.getElementById('modalConsultaBackdrop').classList.remove('open');
    };

    function mostrarErrorCon(msg) {
        var box = document.getElementById('conFormError');
        if (!box) return;
        if (!msg) { box.style.display = 'none'; box.textContent = ''; return; }
        box.textContent = msg;
        box.style.display = 'block';
        box.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }

    window.toggleConDocsDropdown = function (ev) {
        if (ev) ev.stopPropagation();
        var m = document.getElementById('conDocsDropdownMenu');
        var open = m.style.display === 'none';
        m.style.display = open ? 'block' : 'none';
        if (open) setTimeout(function () { document.getElementById('txtBuscarConDoc').focus(); }, 30);
    };

    window.renderizarPickerConDocs = function () {
        var q = (document.getElementById('txtBuscarConDoc').value || '').toLowerCase().trim();
        var wrap = document.getElementById('conDocsPicker');
        if (!state.documentos.length) {
            wrap.innerHTML = '<div style="font-size:12px;color:#64748B;padding:4px;">No hay normas en Biblioteca Jurídica todavía.</div>';
            return;
        }
        var filtrados = state.documentos.filter(function (d) {
            if (!q) return true;
            return (d.Titulo + ' ' + d.Pais + ' ' + (d.RegistroOficialNumero || '')).toLowerCase().indexOf(q) !== -1;
        }).slice(0, 40);

        wrap.innerHTML = filtrados.map(function (d) {
            var did = parseInt(d.Id, 10);
            var checked = state.conDocsSeleccionados.some(function (s) { return s.id === did; });
            return '<label class="bj-asunto-opt">' +
                '<input type="checkbox" ' + (checked ? 'checked' : '') + ' onchange="toggleConDoc(' + did + ', \'' + esc(d.Titulo).replace(/'/g, '') + '\', \'' + esc(d.Pais).replace(/'/g, '') + '\', this.checked)" />' +
                '<span>' + banderaHtml(d.Pais) + esc(d.Titulo) + '</span>' +
                '</label>';
        }).join('');
    };

    window.toggleConDoc = function (id, titulo, pais, checked) {
        if (checked) {
            if (!state.conDocsSeleccionados.some(function (s) { return s.id === id; }))
                state.conDocsSeleccionados.push({ id: id, titulo: titulo, pais: pais });
        } else {
            state.conDocsSeleccionados = state.conDocsSeleccionados.filter(function (s) { return s.id !== id; });
        }
        renderizarChipsConDocs();
    };

    window.quitarConDoc = function (id) {
        state.conDocsSeleccionados = state.conDocsSeleccionados.filter(function (s) { return s.id !== id; });
        renderizarPickerConDocs();
        renderizarChipsConDocs();
    };

    window.renderizarChipsConDocs = function () {
        var lbl = document.getElementById('lblConDocsDropdown');
        var chips = document.getElementById('conDocsChips');
        var n = state.conDocsSeleccionados.length;
        lbl.textContent = n > 0 ? (n + ' norma(s) seleccionada(s)') : 'Seleccionar normas o sentencias...';
        chips.innerHTML = state.conDocsSeleccionados.map(function (s) {
            return '<span class="bj-active-filter-chip">' + banderaHtml(s.pais) + esc(s.titulo) +
                '<button type="button" class="bj-chip-x" onclick="quitarConDoc(' + s.id + ')">✕</button></span>';
        }).join('');
    };

    window.guardarConsulta = function () {
        mostrarErrorCon('');
        var consulta = document.getElementById('conConsulta').value.trim();
        var pais = document.getElementById('conPais').value.trim();
        var juris = document.getElementById('conJurisdiccion').value.trim();
        var materia = document.getElementById('conMateria').value.trim();
        var problema = document.getElementById('conProblema').value.trim();
        var normAd = document.getElementById('conNormativaAd').value.trim();
        var analisis = document.getElementById('conAnalisis').value.trim();
        var conclusion = document.getElementById('conConclusion').value.trim();
        var fechaElab = document.getElementById('conFechaElab').value;
        var fechaRev = document.getElementById('conFechaRev').value;
        var abogada = document.getElementById('conAbogada').value.trim();

        var rxNombre = /^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ.\s'-]{3,}$/;
        var rxLetras = /[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ]/;
        var hoy = new Date().toISOString().slice(0, 10);

        if (consulta.length < 10 || !rxLetras.test(consulta)) return mostrarErrorCon('La consulta formulada debe tener al menos 10 caracteres y contener letras.');
        if (!rxNombre.test(pais)) return mostrarErrorCon('Ingresa un país válido (solo letras, mínimo 3 caracteres).');
        if (juris && (juris.length < 3 || !rxLetras.test(juris))) return mostrarErrorCon('La jurisdicción debe ser un texto válido (mínimo 3 caracteres y con letras).');
        if (materia.length < 3 || !rxLetras.test(materia)) return mostrarErrorCon('La materia es obligatoria y debe contener letras (mínimo 3 caracteres).');
        if (problema.length < 10 || !rxLetras.test(problema)) return mostrarErrorCon('El problema jurídico debe tener al menos 10 caracteres y contener letras.');
        if (state.conDocsSeleccionados.length === 0 && (!normAd || !rxLetras.test(normAd))) return mostrarErrorCon('Debes seleccionar al menos una norma de la Biblioteca o indicar normativa/jurisprudencia adicional.');
        if (analisis.length < 15 || !rxLetras.test(analisis)) return mostrarErrorCon('El análisis realizado debe tener al menos 15 caracteres y contener letras.');
        if (conclusion.length < 10 || !rxLetras.test(conclusion)) return mostrarErrorCon('La conclusión debe tener al menos 10 caracteres y contener letras.');
        if (!fechaElab) return mostrarErrorCon('La fecha de elaboración es obligatoria.');
        if (fechaElab < '1950-01-01') return mostrarErrorCon('La fecha de elaboración no es válida.');
        if (fechaElab > hoy) return mostrarErrorCon('La fecha de elaboración no puede ser futura.');
        if (fechaRev && fechaRev > hoy) return mostrarErrorCon('La fecha de última revisión no puede ser futura.');
        if (fechaRev && fechaRev < fechaElab) return mostrarErrorCon('La fecha de última revisión no puede ser anterior a la fecha de elaboración.');
        if (!rxNombre.test(abogada)) return mostrarErrorCon('La abogada responsable debe ser un nombre válido (solo letras, sin números).');

        fetch(API, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'same-origin',
            body: JSON.stringify({
                accion: 'guardar_consulta',
                id: document.getElementById('conId').value,
                consultaFormulada: consulta,
                pais: pais,
                jurisdiccion: juris,
                materia: materia,
                problemaJuridico: problema,
                normativaAdicional: normAd,
                analisis: analisis,
                conclusion: conclusion,
                fechaElaboracion: fechaElab,
                fechaUltimaRevision: fechaRev,
                abogadaResponsable: abogada,
                documentoIds: state.conDocsSeleccionados.map(function (d) { return d.id; })
            })
        })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (!res || !res.ok) { mostrarErrorCon((res && res.mensaje) || 'Error al guardar.'); return; }
            cerrarModalConsulta();
            Swal.fire({ icon: 'success', title: 'Consulta guardada', timer: 1500, showConfirmButton: false });
            irATab('CONSULTAS');
            cargarDatos();
        });
    };

    window.eliminarConsulta = function (id) {
        Swal.fire({
            title: '¿Eliminar consulta?',
            text: 'Se eliminará este criterio jurídico de la biblioteca.',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Sí, eliminar',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#b91c1c'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            fetch(API, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'eliminar_consulta', id: id })
            })
            .then(function (resp) { return resp.json(); })
            .then(function (res) {
                if (res && res.ok) {
                    cerrarDrawer();
                    Swal.fire({ icon: 'success', title: 'Consulta eliminada', timer: 1400, showConfirmButton: false });
                    cargarDatos();
                }
            });
        });
    };

    function renderizarBases() {
        var grid = document.getElementById('gridBases');
        var btnTop = document.getElementById('btnAgregarBaseTop');
        if (btnTop) btnTop.style.display = state.basesComerciales.length ? 'inline-flex' : 'none';
        if (!state.basesComerciales.length) {
            grid.innerHTML = '<div class="bj-empty" style="grid-column:1/-1;">' +
                '<div style="display:inline-flex;align-items:center;justify-content:center;width:52px;height:52px;border-radius:14px;background:#eef4fb;color:#0f4c81;margin-bottom:10px;"><i data-lucide="link-2" class="bj-ico-lg"></i></div>' +
                '<div class="bj-empty-title">No hay bases comerciales registradas</div>' +
                '<div style="font-size:12px;margin-bottom:14px;">Agrega las plataformas contratadas por la firma (ej. Lexis, vLex) con su nota de licencia.</div>' +
                '<button type="button" class="bj-btn-primary" onclick="abrirModalBase(null)"><i data-lucide="plus" class="bj-ico"></i> Agregar base comercial</button>' +
                '</div>';
            refrescarIconos();
            return;
        }
        grid.innerHTML = state.basesComerciales.map(function (b) {
            return '<div class="bj-base-card">' +
                '<div>' +
                '<div style="display:flex;justify-content:space-between;align-items:flex-start;gap:8px;">' +
                '<h3>' + esc(b.Nombre) + '</h3>' +
                '<span class="bj-cat-tag">' + banderaHtml(b.PaisCobertura) + esc(b.PaisCobertura || 'General') + '</span>' +
                '</div>' +
                '<div style="font-size:12px;color:#64748B;margin-top:3px;">' + esc(b.Proveedor || '') + '</div>' +
                '<div class="bj-license-box" style="margin-top:10px;"><strong>Licencia:</strong> ' + esc(b.NotaLicencia || 'Respetar términos de suscripción.') + '</div>' +
                '</div>' +
                '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;">' +
                (b.Url ? '<a href="' + esc(b.Url) + '" target="_blank" rel="noopener" class="bj-btn-primary" style="padding:7px 14px;">Abrir plataforma <i data-lucide="external-link" class="bj-ico"></i></a>' : '<span></span>') +
                '<div style="display:flex;gap:6px;">' +
                '<button type="button" class="bj-btn-sec" onclick="abrirModalBase(\'' + esc(b.Id) + '\')">Editar</button>' +
                '<button type="button" class="bj-btn-sec bj-btn-danger" onclick="eliminarBase(\'' + esc(b.Id) + '\')"><i data-lucide="trash-2" class="bj-ico"></i></button>' +
                '</div>' +
                '</div>' +
                '</div>';
        }).join('');
        refrescarIconos();
    }

    window.abrirDrawer = function (id) {
        var d = state.documentos.find(function (x) { return x.Id === id; });
        if (!d) return;
        state.docSeleccionadoId = id;

        document.getElementById('drwCategoria').textContent = CATEGORIA_LBL[d.Categoria] || d.Categoria;
        document.getElementById('drwTitulo').textContent = d.Titulo;

        var estCls = d.Estado === 'Vigente' ? 'bj-st-vigente' : (d.Estado === 'Derogada' ? 'bj-st-derogada' : 'bj-st-reformada');
        document.getElementById('drwPaisEstado').innerHTML =
            '<span class="bj-cat-tag">' + banderaHtml(d.Pais) + esc(d.Pais) + '</span>' +
            '<span class="bj-pill ' + estCls + '">' + esc(d.Estado) + '</span>' +
            (d.TieneAvisoReforma ? '<span class="bj-alert-tag">⚠ Pendiente de verificación</span>' : '');

        var html = '';
        if (d.TieneAvisoReforma) {
            html += '<div class="bj-alert-banner">' +
                '<div style="font-weight:800;color:#92400E;font-size:13px;">⚠ Aviso de reforma pendiente</div>' +
                '<div style="font-size:12px;color:#78350F;margin-top:4px;">' + esc(d.DetalleAvisoReforma) + '</div>' +
                '<div style="font-size:11px;color:#92400E;margin-top:4px;">Reportado: ' + esc(d.FechaAvisoReforma) + ' por ' + esc(d.ReportadoPor) + ' · <strong>El estado no cambia hasta verificación manual.</strong></div>' +
                '<div style="margin-top:10px;"><button type="button" class="bj-btn-sec bj-btn-ok" onclick="abrirModalVerif(\'' + esc(d.Id) + '\')">✓ Verificar y actualizar estado</button></div>' +
                '</div>';
        }

        if (d.Resumen) {
            html += '<div class="bj-section-box"><div class="bj-section-title">Resumen</div><div style="font-size:12.5px;color:#334155;">' + esc(d.Resumen) + '</div></div>';
        }

        var esEc = (d.Pais || '').toLowerCase() === 'ecuador';
        html += '<div class="bj-section-box"><div class="bj-section-title">Fuente oficial y trazabilidad</div><div class="bj-meta-grid">' +
            '<div class="bj-meta-item"><label>' + (esEc ? 'Fuente oficial (Ecuador)' : 'Fuente oficial extranjera') + '</label><span>' + esc(esEc ? (d.FuenteTipo || '-') : (d.FuenteDetalle || '-')) + '</span></div>' +
            (!esEc && d.ProfesionalLocal ? '<div class="bj-meta-item"><label>Profesional local que validó</label><span>' + esc(d.ProfesionalLocal) + '</span></div>' : '') +
            '<div class="bj-meta-item"><label>Entidad emisora</label><span>' + esc(d.EntidadEmisora || '-') + '</span></div>' +
            (d.RegistroOficialNumero ? '<div class="bj-meta-item"><label>Registro Oficial</label><span>' + esc(d.RegistroOficialNumero) + (d.RegistroOficialFecha ? ' (' + esc(d.RegistroOficialFecha) + ')' : '') + '</span></div>' : '') +
            '<div class="bj-meta-item"><label>Fecha publicación</label><span>' + esc(d.FechaPublicacion || '-') + '</span></div>' +
            '<div class="bj-meta-item"><label>Última verificación</label><span>' + esc(d.FechaVerificacion || '-') + '</span></div>' +
            '<div class="bj-meta-item"><label>Verificado por</label><span>' + esc(d.VerificadoPor || '-') + '</span></div>' +
            (d.VigenciaDesde || d.VigenciaHasta ? '<div class="bj-meta-item bj-span-2"><label>Rango en que rigió (fecha de hechos)</label><span>' + esc(d.VigenciaDesde || '?') + ' hasta ' + esc(d.VigenciaHasta || '?') + '</span></div>' : '') +
            (d.PaisesInvolucrados ? '<div class="bj-meta-item"><label>Países involucrados</label><span>' + esc(d.PaisesInvolucrados) + '</span></div>' : '') +
            (d.VigenciaTratado ? '<div class="bj-meta-item"><label>Vigencia bilateral</label><span>' + esc(d.VigenciaTratado) + '</span></div>' : '') +
            (d.VersionInterna ? '<div class="bj-meta-item"><label>Versión interna</label><span>' + esc(d.VersionInterna) + (d.FechaVersionInterna ? ' (' + esc(d.FechaVersionInterna) + ')' : '') + '</span></div>' : '') +
            '</div></div>';

        var asuntosHtml = (d.AsuntosVinculados && d.AsuntosVinculados.length)
            ? d.AsuntosVinculados.map(function (a) {
                return '<a class="bj-asunto-chip" href="FichaAsunto.aspx?id=' + a.Id + '" target="_blank">' + esc(a.Codigo || ('#' + a.Id)) + ' · ' + esc(a.Titulo) + ' ↗</a>';
            }).join('')
            : '<span style="font-size:12px;color:#64748B;">No vinculado a ningún asunto todavía.</span>';
        html += '<div class="bj-section-box"><div class="bj-section-title">Asuntos donde se utiliza</div><div>' + asuntosHtml + '</div></div>';

        if (d.ArchivoNombre || d.UrlExterna) {
            html += '<div class="bj-section-box"><div class="bj-section-title">Documento y enlace</div><div style="display:flex;gap:8px;flex-wrap:wrap;">' +
                (d.ArchivoNombre ? '<a class="bj-btn-sec" href="' + API + '?accion=descargar&id=' + esc(d.Id) + '">⬇ ' + esc(d.ArchivoNombre) + '</a>' : '') +
                (d.UrlExterna ? '<a class="bj-btn-sec" href="' + esc(d.UrlExterna) + '" target="_blank" rel="noopener">Abrir enlace oficial ↗</a>' : '') +
                '</div></div>';
        }

        if (d.HistorialVerificaciones && d.HistorialVerificaciones.length) {
            html += '<div class="bj-section-box"><div class="bj-section-title">Historial de verificaciones</div>' +
                d.HistorialVerificaciones.slice(0, 5).map(function (h) {
                    return '<div style="font-size:11.5px;padding:5px 0;border-bottom:1px solid #F1F5F9;">' +
                        '<strong>' + esc(h.Usuario) + '</strong> · ' + esc(h.Fecha) + ' (' + esc(h.EstadoAnterior) + ' → <strong>' + esc(h.EstadoNuevo) + '</strong>)' +
                        (h.Nota ? '<div style="color:#64748B;">' + esc(h.Nota) + '</div>' : '') +
                        '</div>';
                }).join('') + '</div>';
        }

        document.getElementById('drwBody').innerHTML = html;
        document.getElementById('drwFoot').innerHTML =
            '<div style="display:flex;gap:6px;">' +
            (!d.TieneAvisoReforma ? '<button type="button" class="bj-btn-sec bj-btn-warn" onclick="reportarReformaPrompt(\'' + esc(d.Id) + '\')">⚠ Reportar reforma</button>' : '') +
            '<button type="button" class="bj-btn-sec bj-btn-danger" onclick="eliminarDocumento(\'' + esc(d.Id) + '\')">Eliminar</button>' +
            '</div>' +
            '<button type="button" class="bj-btn-primary" onclick="abrirModalDocumento(\'' + esc(d.Id) + '\')">Editar ficha</button>';

        document.getElementById('drawerBackdrop').classList.add('open');
        refrescarIconos();
    };

    window.cerrarDrawer = function () {
        document.getElementById('drawerBackdrop').classList.remove('open');
        state.docSeleccionadoId = null;
    };

    window.actualizarCamposContextuales = function () {
        var paisRaw = (document.getElementById('docPais').value || '').trim();
        var pais = paisRaw.toLowerCase();
        var cat = document.getElementById('docCategoria').value;
        var tienePais = pais.length > 0;
        var esEcuador = (pais === 'ecuador');
        var esExtranjero = tienePais && !esEcuador;

        document.getElementById('wrapFuenteEcuador').style.display = esEcuador ? 'block' : 'none';
        document.getElementById('wrapFuenteOtro').style.display = esExtranjero ? 'block' : 'none';
        document.getElementById('wrapProfLocal').style.display = esExtranjero ? 'block' : 'none';

        var esRO = esEcuador && document.getElementById('docFuenteTipo').value === 'Registro Oficial';
        document.getElementById('wrapRoNum').style.display = esRO ? 'block' : 'none';
        document.getElementById('wrapRoFecha').style.display = esRO ? 'block' : 'none';

        // Adaptar placeholders y limpiar campos cruzados según el país escrito
        var entInp = document.getElementById('docEntidad');
        var profInp = document.getElementById('docProfesionalLocal');
        if (esEcuador) {
            entInp.placeholder = 'Ej. Asamblea Nacional, SRI, Corte Constitucional';
        } else if (esExtranjero) {
            entInp.placeholder = 'Ej. Entidad emisora de ' + paisRaw;
            var corr = obtenerNombresCorresponsalesPais();
            profInp.placeholder = corr.length
                ? ('Sugerido (' + paisRaw + '): ' + corr[0])
                : ('Profesional local que validó en ' + paisRaw);
        } else {
            entInp.placeholder = 'Entidad emisora de la norma';
        }

        document.getElementById('wrapVigDesde').style.display = (cat === 'NORMATIVA_HISTORICA') ? 'block' : 'none';
        document.getElementById('wrapVigHasta').style.display = (cat === 'NORMATIVA_HISTORICA') ? 'block' : 'none';

        document.getElementById('wrapPaisesTratado').style.display = (cat === 'TRATADOS_CONVENIOS') ? 'block' : 'none';
        document.getElementById('wrapVigTratado').style.display = (cat === 'TRATADOS_CONVENIOS') ? 'block' : 'none';

        document.getElementById('wrapVersionInt').style.display = (cat === 'MATERIAL_INTERNO') ? 'block' : 'none';
        document.getElementById('wrapFechaVersionInt').style.display = (cat === 'MATERIAL_INTERNO') ? 'block' : 'none';
    };

    window.abrirModalDocumento = function (id, categoriaPreset) {
        var d = id ? state.documentos.find(function (x) { return x.Id === id; }) : null;
        document.getElementById('modalDocTitle').textContent = d ? 'Editar documento' : 'Nuevo documento en Biblioteca';
        document.getElementById('docId').value = d ? d.Id : '';
        document.getElementById('docPais').value = d ? (d.Pais || '') : '';
        document.getElementById('docPais').placeholder = 'Escribe un país (ej. Ecuador, Argentina)...';
        document.getElementById('docCategoria').value = d ? d.Categoria : (categoriaPreset || (state.tabActual !== 'AVISOS' && state.tabActual !== 'BASES' ? state.tabActual : 'NORMATIVA_VIGENTE'));
        document.getElementById('docTitulo').value = d ? (d.Titulo || '') : '';
        document.getElementById('docResumen').value = d ? (d.Resumen || '') : '';
        document.getElementById('docFuenteTipo').value = d ? (d.FuenteTipo || 'Registro Oficial') : 'Registro Oficial';
        document.getElementById('docFuenteDetalle').value = d ? (d.FuenteDetalle || '') : '';
        document.getElementById('docProfesionalLocal').value = d ? (d.ProfesionalLocal || '') : '';
        document.getElementById('docEntidad').value = d ? (d.EntidadEmisora || '') : '';
        document.getElementById('docRoNum').value = d ? (d.RegistroOficialNumero || '') : '';
        document.getElementById('docRoFecha').value = d ? (d.RegistroOficialFecha || '') : '';
        document.getElementById('docFechaPub').value = d ? (d.FechaPublicacion || '') : '';
        document.getElementById('docEstado').value = d ? (d.Estado || 'Vigente') : 'Vigente';
        document.getElementById('docEstado').disabled = !!(d && d.TieneAvisoReforma);
        document.getElementById('notaEstadoBloqueado').style.display = (d && d.TieneAvisoReforma) ? 'block' : 'none';
        document.getElementById('btnModalReportarReforma').style.display = (d && !d.TieneAvisoReforma) ? 'inline-flex' : 'none';
        document.getElementById('docVigDesde').value = d ? (d.VigenciaDesde || '') : '';
        document.getElementById('docVigHasta').value = d ? (d.VigenciaHasta || '') : '';
        document.getElementById('docPaisesTratado').value = d ? (d.PaisesInvolucrados || '') : '';
        document.getElementById('docVigTratado').value = d ? (d.VigenciaTratado || '') : '';
        document.getElementById('docVersionInt').value = d ? (d.VersionInterna || '') : '';
        document.getElementById('docFechaVersionInt').value = d ? (d.FechaVersionInterna || '') : '';
        document.getElementById('docFechaVerif').value = d ? (d.FechaVerificacion || '') : '';
        document.getElementById('docVerifPor').value = d ? (d.VerificadoPor || '') : '';
        document.getElementById('docUrl').value = d ? (d.UrlExterna || '') : '';
        document.getElementById('docArchivo').value = '';

        state.asuntosSeleccionados = d && d.AsuntosVinculados
            ? d.AsuntosVinculados.map(function (a) { return { id: a.Id, codigo: a.Codigo, titulo: a.Titulo }; })
            : [];

        document.getElementById('asuntosDropdownMenu').style.display = 'none';
        document.getElementById('txtBuscarAsuntoPicker').value = '';
        renderizarPickerAsuntos();
        renderizarChipsAsuntos();
        actualizarCamposContextuales();
        var hoyIso = new Date().toISOString().slice(0, 10);
        ['docRoFecha', 'docFechaPub', 'docFechaVerif', 'docVigDesde', 'docFechaVersionInt'].forEach(function (fid) {
            var el = document.getElementById(fid);
            if (el) el.setAttribute('max', hoyIso);
        });
        mostrarErrorDoc('');
        ['docPais', 'docProfesionalLocal', 'docVerifPor'].forEach(function (fid) {
            var el = document.getElementById(fid);
            if (el && el._actualizarGhost) el._actualizarGhost();
        });
        document.getElementById('modalDocBackdrop').classList.add('open');
    };

    function mostrarErrorDoc(msg) {
        var box = document.getElementById('docFormError');
        if (!box) return;
        if (!msg) { box.style.display = 'none'; box.textContent = ''; return; }
        box.textContent = msg;
        box.style.display = 'block';
        box.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }

    window.cerrarModalDocumento = function () {
        document.getElementById('modalDocBackdrop').classList.remove('open');
    };

    window.renderizarPickerAsuntos = function () {
        var q = (document.getElementById('txtBuscarAsuntoPicker').value || '').toLowerCase().trim();
        var wrap = document.getElementById('asuntosPicker');
        if (!state.asuntos.length) {
            wrap.innerHTML = '<div style="font-size:12px;color:#64748B;padding:4px;">No se encontraron asuntos activos.</div>';
            return;
        }
        var filtrados = state.asuntos.filter(function (a) {
            if (!q) return true;
            return (a.Codigo + ' ' + a.Titulo).toLowerCase().indexOf(q) !== -1;
        }).slice(0, 40);

        wrap.innerHTML = filtrados.map(function (a) {
            var checked = state.asuntosSeleccionados.some(function (s) { return s.id === a.Id; });
            return '<label class="bj-asunto-opt">' +
                '<input type="checkbox" ' + (checked ? 'checked' : '') + ' onchange="toggleAsuntoPicker(' + a.Id + ', \'' + esc(a.Codigo).replace(/'/g, '') + '\', \'' + esc(a.Titulo).replace(/'/g, '') + '\', this.checked)" />' +
                '<span><strong>' + esc(a.Codigo) + '</strong> · ' + esc(a.Titulo) + '</span>' +
                '</label>';
        }).join('');
    };

    window.toggleAsuntosDropdown = function (ev) {
        if (ev) ev.stopPropagation();
        var menu = document.getElementById('asuntosDropdownMenu');
        var open = menu.style.display === 'none';
        menu.style.display = open ? 'block' : 'none';
        if (open) setTimeout(function () { document.getElementById('txtBuscarAsuntoPicker').focus(); }, 30);
    };

    window.renderizarChipsAsuntos = function () {
        var lbl = document.getElementById('lblAsuntosDropdown');
        var chips = document.getElementById('asuntosSeleccionadosChips');
        var n = state.asuntosSeleccionados.length;
        lbl.textContent = n > 0 ? (n + ' asunto(s) seleccionado(s)') : 'Seleccionar asuntos...';
        chips.innerHTML = state.asuntosSeleccionados.map(function (s) {
            return '<span class="bj-active-filter-chip">' + esc(s.codigo || ('#' + s.id)) + ' · ' + esc(s.titulo) +
                '<button type="button" class="bj-chip-x" onclick="quitarAsuntoSeleccionado(' + s.id + ')">✕</button></span>';
        }).join('');
    };

    window.quitarAsuntoSeleccionado = function (id) {
        state.asuntosSeleccionados = state.asuntosSeleccionados.filter(function (s) { return s.id !== id; });
        renderizarPickerAsuntos();
        renderizarChipsAsuntos();
    };

    window.toggleAsuntoPicker = function (id, codigo, titulo, checked) {
        if (checked) {
            if (!state.asuntosSeleccionados.some(function (s) { return s.id === id; }))
                state.asuntosSeleccionados.push({ id: id, codigo: codigo, titulo: titulo });
        } else {
            state.asuntosSeleccionados = state.asuntosSeleccionados.filter(function (s) { return s.id !== id; });
        }
        renderizarChipsAsuntos();
    };

    window.guardarDocumento = function () {
        mostrarErrorDoc('');
        var pais = document.getElementById('docPais').value.trim();
        var cat = document.getElementById('docCategoria').value;
        var titulo = document.getElementById('docTitulo').value.trim();
        var entidad = document.getElementById('docEntidad').value.trim();
        var fuenteTipo = document.getElementById('docFuenteTipo').value;
        var fuenteDet = document.getElementById('docFuenteDetalle').value.trim();
        var profLocal = document.getElementById('docProfesionalLocal').value.trim();
        var roNum = document.getElementById('docRoNum').value.trim();
        var roFecha = document.getElementById('docRoFecha').value;
        var fechaPub = document.getElementById('docFechaPub').value;
        var fechaVerif = document.getElementById('docFechaVerif').value;
        var verifPor = document.getElementById('docVerifPor').value.trim();
        var vigDesde = document.getElementById('docVigDesde').value;
        var vigHasta = document.getElementById('docVigHasta').value;
        var paisesTrat = document.getElementById('docPaisesTratado').value.trim();
        var versionInt = document.getElementById('docVersionInt').value.trim();
        var fechaVerInt = document.getElementById('docFechaVersionInt').value;
        var urlExt = document.getElementById('docUrl').value.trim();
        var fileInp = document.getElementById('docArchivo');

        var rxNombre = /^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ.\s'-]{3,}$/;
        var rxLetras = /[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ]/;
        var hoy = new Date().toISOString().slice(0, 10);

        if (!rxNombre.test(pais)) return mostrarErrorDoc('Ingresa un país válido (solo letras, mínimo 3 caracteres).');
        if (titulo.length < 4 || !rxLetras.test(titulo)) return mostrarErrorDoc('El título debe tener al menos 4 caracteres y contener letras.');
        if (entidad && !rxLetras.test(entidad)) return mostrarErrorDoc('La entidad emisora debe ser un nombre válido (no solo números).');

        var esEc = pais.toLowerCase() === 'ecuador';
        if (!esEc && profLocal && !rxNombre.test(profLocal)) return mostrarErrorDoc('El profesional local debe ser un nombre válido (solo letras, sin números).');
        if (verifPor && !rxNombre.test(verifPor)) return mostrarErrorDoc('El campo "Verificado por" debe ser un nombre válido (solo letras, sin números).');

        if (fechaPub && fechaPub > hoy) return mostrarErrorDoc('La fecha de publicación no puede ser futura.');
        if (roFecha && roFecha > hoy) return mostrarErrorDoc('La fecha de Registro Oficial no puede ser futura.');
        if (fechaVerif && fechaVerif > hoy) return mostrarErrorDoc('La fecha de verificación no puede ser futura.');
        if (fechaPub && fechaVerif && fechaVerif < fechaPub) return mostrarErrorDoc('La fecha de verificación no puede ser anterior a la fecha de publicación.');
        if (fechaVerInt && fechaVerInt > hoy) return mostrarErrorDoc('La fecha de versión interna no puede ser futura.');

        if (cat === 'NORMATIVA_HISTORICA') {
            if (!vigDesde || !vigHasta) return mostrarErrorDoc('En Normativa histórica debes ingresar el rango Desde y Hasta.');
            if (vigDesde > hoy) return mostrarErrorDoc('La fecha "Desde" de vigencia histórica no puede ser futura.');
            if (vigDesde > vigHasta) return mostrarErrorDoc('La fecha "Desde" no puede ser mayor que la fecha "Hasta".');
        }
        if (cat === 'TRATADOS_CONVENIOS' && !paisesTrat) return mostrarErrorDoc('En Tratados y convenios debes indicar los países involucrados.');
        if (cat === 'MATERIAL_INTERNO' && !versionInt) return mostrarErrorDoc('En Material interno debes indicar la versión de la matriz o modelo.');

        if (urlExt && !/^https?:\/\/.+\..+/i.test(urlExt)) return mostrarErrorDoc('El enlace oficial debe ser una URL válida (http:// o https://).');
        if (fileInp.files && fileInp.files[0]) {
            var fn = fileInp.files[0].name.toLowerCase();
            if (!/\.(pdf|doc|docx|xls|xlsx)$/.test(fn)) return mostrarErrorDoc('Solo se permiten archivos PDF, Word (.doc/.docx) o Excel (.xls/.xlsx).');
        }

        // Limpiar campos contextuales que no aplican al país/fuente seleccionado
        if (!esEc || fuenteTipo !== 'Registro Oficial') { roNum = ''; roFecha = ''; }

        var payload = {
            id: document.getElementById('docId').value,
            pais: pais,
            categoria: cat,
            titulo: titulo,
            resumen: document.getElementById('docResumen').value.trim(),
            fuenteTipo: fuenteTipo,
            fuenteDetalle: fuenteDet,
            profesionalLocal: profLocal,
            entidadEmisora: entidad,
            registroOficialNumero: roNum,
            registroOficialFecha: roFecha,
            fechaPublicacion: fechaPub,
            estado: document.getElementById('docEstado').value,
            vigenciaDesde: vigDesde,
            vigenciaHasta: vigHasta,
            paisesInvolucrados: paisesTrat,
            vigenciaTratado: document.getElementById('docVigTratado').value.trim(),
            versionInterna: versionInt,
            fechaVersionInterna: fechaVerInt,
            fechaVerificacion: fechaVerif,
            verificadoPor: verifPor,
            urlExterna: urlExt,
            asuntosVinculados: state.asuntosSeleccionados
        };

        var fd = new FormData();
        fd.append('accion', 'guardar_documento');
        fd.append('payload', JSON.stringify(payload));
        if (fileInp.files && fileInp.files[0]) fd.append('archivo', fileInp.files[0]);

        fetch(API, { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.ok) { mostrarErrorDoc((res && res.mensaje) || 'Error al guardar.'); return; }
                cerrarModalDocumento();
                irATab(payload.categoria);
                cargarDatos();
            });
    };

    window.reportarReformaDesdeModal = function () {
        var id = document.getElementById('docId').value;
        if (!id) return;
        cerrarModalDocumento();
        reportarReformaPrompt(id);
    };

    window.reportarReformaPrompt = function (id) {
        Swal.fire({
            title: 'Registrar aviso de reforma',
            text: 'El estado de la norma NO cambiará hasta que una abogada confirme la verificación.',
            input: 'textarea',
            inputPlaceholder: 'Describe brevemente la reforma o suplemento reportado...',
            showCancelButton: true,
            confirmButtonText: 'Registrar aviso',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#0f4c81'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            fetch(API, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'reportar_reforma', id: id, detalleAviso: (r.value || '').trim() || 'Reforma reportada pendiente de verificación.' })
            })
            .then(function (resp) { return resp.json(); })
            .then(function (res) {
                if (res && res.ok) {
                    Swal.fire({ icon: 'success', title: 'Aviso registrado', text: 'Quedó pendiente de verificación manual.', timer: 1800, showConfirmButton: false });
                    cargarDatos();
                }
            });
        });
    };

    window.abrirModalVerif = function (id) {
        document.getElementById('verifDocId').value = id;
        var vInp = document.getElementById('verifVerificadoPor');
        vInp.value = state.responsables && state.responsables.length ? state.responsables[0].nombre : state.usuarioActual;
        if (vInp._actualizarGhost) vInp._actualizarGhost();
        document.getElementById('verifNota').value = '';
        document.getElementById('modalVerifBackdrop').classList.add('open');
    };

    window.cerrarModalVerif = function () {
        document.getElementById('modalVerifBackdrop').classList.remove('open');
    };

    window.confirmarVerificacionReforma = function () {
        var id = document.getElementById('verifDocId').value;
        var nuevoEstado = document.getElementById('verifNuevoEstado').value;
        var verificadoPor = document.getElementById('verifVerificadoPor').value.trim();
        var nota = document.getElementById('verifNota').value.trim();
        fetch(API, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'same-origin',
            body: JSON.stringify({ accion: 'verificar_reforma', id: id, nuevoEstado: nuevoEstado, verificadoPor: verificadoPor, nota: nota })
        })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (res && res.ok) {
                cerrarModalVerif();
                Swal.fire({ icon: 'success', title: 'Verificación confirmada', timer: 1600, showConfirmButton: false });
                cargarDatos();
            }
        });
    };

    window.eliminarDocumento = function (id) {
        Swal.fire({
            title: '¿Eliminar documento?',
            text: 'Se eliminará este registro de la Biblioteca Jurídica.',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Sí, eliminar',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#b91c1c'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            fetch(API, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'eliminar_documento', id: id })
            })
            .then(function (resp) { return resp.json(); })
            .then(function (res) {
                if (res && res.ok) {
                    cerrarDrawer();
                    Swal.fire({ icon: 'success', title: 'Documento eliminado', timer: 1500, showConfirmButton: false });
                    cargarDatos();
                }
            });
        });
    };

    window.abrirModalBase = function (id) {
        var b = id ? state.basesComerciales.find(function (x) { return x.Id === id; }) : null;
        document.getElementById('baseId').value = b ? b.Id : '';
        document.getElementById('baseNombre').value = b ? (b.Nombre || '') : '';
        document.getElementById('baseProveedor').value = b ? (b.Proveedor || '') : '';
        document.getElementById('basePais').value = b ? (b.PaisCobertura || '') : '';
        document.getElementById('baseUrl').value = b ? (b.Url || '') : '';
        document.getElementById('baseLicencia').value = b ? (b.NotaLicencia || '') : '';
        document.getElementById('modalBaseBackdrop').classList.add('open');
    };

    window.cerrarModalBase = function () {
        document.getElementById('modalBaseBackdrop').classList.remove('open');
    };

    window.guardarBase = function () {
        var nombre = document.getElementById('baseNombre').value.trim();
        var paisCob = document.getElementById('basePais').value.trim();
        var url = document.getElementById('baseUrl').value.trim();
        var rxLetras = /[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ]/;
        if (!nombre || nombre.length < 2 || !rxLetras.test(nombre)) {
            Swal.fire({ icon: 'warning', title: 'Nombre inválido', text: 'El nombre de la plataforma es obligatorio y debe contener letras.', confirmButtonColor: '#0f4c81' });
            return;
        }
        if (paisCob && !rxLetras.test(paisCob)) {
            Swal.fire({ icon: 'warning', title: 'Cobertura inválida', text: 'La cobertura de países debe contener letras.', confirmButtonColor: '#0f4c81' });
            return;
        }
        if (url && !/^https?:\/\/.+\..+/i.test(url)) {
            Swal.fire({ icon: 'warning', title: 'URL inválida', text: 'La URL debe iniciar con http:// o https://.', confirmButtonColor: '#0f4c81' });
            return;
        }
        fetch(API, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'same-origin',
            body: JSON.stringify({
                accion: 'guardar_base',
                id: document.getElementById('baseId').value,
                nombre: nombre,
                proveedor: document.getElementById('baseProveedor').value.trim(),
                paisCobertura: document.getElementById('basePais').value.trim(),
                url: document.getElementById('baseUrl').value.trim(),
                notaLicencia: document.getElementById('baseLicencia').value.trim()
            })
        })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (res && res.ok) {
                cerrarModalBase();
                Swal.fire({ icon: 'success', title: 'Base comercial guardada', timer: 1500, showConfirmButton: false });
                cargarDatos();
            }
        });
    };

    window.eliminarBase = function (id) {
        Swal.fire({
            title: '¿Quitar base comercial?',
            text: 'Se eliminará este acceso directo de la lista.',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Sí, quitar',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#b91c1c'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            fetch(API, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'eliminar_base', id: id })
            })
            .then(function (resp) { return resp.json(); })
            .then(function (res) {
                if (res && res.ok) {
                    Swal.fire({ icon: 'success', title: 'Base eliminada', timer: 1500, showConfirmButton: false });
                    cargarDatos();
                }
            });
        });
    };

    vincularPredictorTab('docPais', 'ghostDocPais', obtenerListaPaises, actualizarCamposContextuales);
    vincularPredictorTab('docProfesionalLocal', 'ghostProfLocal', obtenerNombresCorresponsalesPais);
    vincularPredictorTab('docVerifPor', 'ghostDocVerifPor', obtenerNombresResponsables);
    vincularPredictorTab('verifVerificadoPor', 'ghostVerifModal', obtenerNombresResponsables);
    vincularPredictorTab('conPais', 'ghostConPais', obtenerListaPaises);
    vincularPredictorTab('conAbogada', 'ghostConAbogada', obtenerNombresResponsables);
    var tabParam = new URLSearchParams(window.location.search || '').get('tab');
    if (tabParam && (CATEGORIA_LBL[tabParam] || tabParam === 'AVISOS' || tabParam === 'BASES' || tabParam === 'CONSULTAS')) {
        irATab(tabParam);
    }
    refrescarIconos();
    cargarDatos();
})();
</script>
</asp:Content>
