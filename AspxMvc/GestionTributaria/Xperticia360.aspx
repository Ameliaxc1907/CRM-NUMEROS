<%@ Page Title="Cliente 360" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Xperticia360.aspx.cs" Inherits="AspxMvc.GestionTributaria.Xperticia360" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }
        .x360 { padding:28px; background:#f7f9ff; min-height:calc(100vh - 60px); color:#10237d; font-family:Arial,sans-serif; }
        .x360 h2,.x360 h3,.x360 h4,.x360 p { margin-top:0; }
        .x360-header,.x360-title-line,.x360-actions,.x360-steps,.x360-contact,.x360-panel-head,.x360-timeline-head,.x360-tags { display:flex; align-items:center; }
        .x360-header { justify-content:space-between; margin-bottom:20px; }
        .x360-title-line { gap:14px; } .x360-title-icon { width:58px;height:58px;border-radius:12px;background:#eaf0ff;display:flex;align-items:center;justify-content:center;font-size:28px; }
        .x360 h2 { font-size:28px; margin-bottom:5px; } .x360-subtitle { color:#273b8f; margin-bottom:0; }
        .x360-actions { gap:10px; } .x360-btn { border:1px solid #b8c3ea; border-radius:6px; padding:11px 16px; background:#fff; color:#1230a8; font-weight:600; cursor:pointer; text-decoration:none; font-size:13px; }
        .x360-btn-primary { background:#1237e8; border-color:#1237e8; color:#fff; } .x360-btn:hover { opacity:.9; }
        .x360-card { background:#fff; border:1px solid #dfe5f5; border-radius:11px; padding:20px; margin-bottom:16px; box-shadow:0 2px 8px rgba(18,55,232,.03); }
        .x360-steps { justify-content:center; gap:18px; margin-bottom:18px; font-size:12px; font-weight:bold; } .x360-step { display:flex; align-items:center; gap:9px; } .x360-step-number { width:28px;height:28px;border:1px solid #cbd5f1;border-radius:50%;display:inline-flex;align-items:center;justify-content:center; } .x360-step-active .x360-step-number { background:#1237e8;color:#fff;border-color:#1237e8; } .x360-step-line { width:120px;border-top:2px dashed #bfcbed; }
        .x360-search-row { display:grid; grid-template-columns:minmax(280px,470px) 1fr; gap:25px; align-items:end; } .x360-label { display:block;margin-bottom:7px;font-size:13px;font-weight:bold;color:#122472; } .x360-required { color:#e3342f; }
        .x360-search-field .RadComboBox { display:block !important; width:100% !important; max-width:none !important; overflow:visible !important; }
        .x360-search-field .RadComboBox table { width:100% !important; table-layout:fixed !important; }
        .x360-search-field .RadComboBox .rcbInputCell { width:auto !important; }
        .x360-search-field .RadComboBox .rcbInput { width:100% !important; min-width:0 !important; box-sizing:border-box !important; }
        .x360-search-field .RadComboBox .rcbArrowCell { width:48px !important; min-width:48px !important; }
        .x360-client-dropdown { border-radius:10px !important;box-shadow:0 14px 28px rgba(24,53,139,.16) !important; }
        .x360,.x360-header,.x360-search-row,.x360-search-field { min-width:0; box-sizing:border-box; }
        .x360-search-field { width:100%; }
        .x360-search-field .RadComboBox,.x360-search-field .RadComboBox .rcbInner { max-width:100% !important; min-width:0 !important; box-sizing:border-box !important; }
        .x360-input { width:100%;box-sizing:border-box;border:1px solid #aebce5;border-radius:7px;padding:10px;font-size:14px;color:#14256f; } .x360-info { background:#eef1ff;border-radius:8px;padding:15px 18px;color:#233a99;font-size:13px; }
        .x360-grid { display:grid;grid-template-columns:46% 1fr;gap:16px; } .x360-panel-head { justify-content:space-between;margin-bottom:17px; } .x360-panel-title { font-size:18px;margin:0;color:#10237d; }
        .x360-client { display:flex;align-items:center;gap:16px;margin-bottom:18px; } .x360-avatar,.x360-user-avatar { border-radius:50%;background:#e6edff;color:#1237e8;display:flex;align-items:center;justify-content:center;font-weight:bold; } .x360-avatar { width:64px;height:64px;font-size:29px; } .x360-client-name { font-size:18px;font-weight:bold;margin-bottom:5px; }.x360-muted { color:#40528f;font-size:13px; }
        .x360-contact { flex-wrap:wrap;gap:16px;margin-bottom:17px;font-size:13px;color:#1d3185; } .x360-contact span { word-break:break-word; } .x360-stats { display:grid;grid-template-columns:repeat(3,1fr);gap:10px; } .x360-stat { background:#f3f6ff;text-align:center;border-radius:8px;padding:13px 5px; } .x360-stat strong { display:block;font-size:18px; }.x360-stat span { font-size:12px;color:#32458e; }
        .x360-form-group { margin-bottom:14px; } .x360-textarea { min-height:115px;resize:vertical; } .x360-file { width:100%;color:#314388; } .x360-help { font-size:12px;color:#53649c;margin:6px 0 0; } .x360-notice,.x360-message { border-radius:7px;padding:12px 14px;font-size:13px;margin-bottom:14px; }.x360-notice { background:#eef3ff;color:#1739ae; }.x360-message-ok { background:#e7f8ed;color:#137333; }.x360-message-error { background:#ffeded;color:#ad2020; }
        .x360-filter { width:150px;padding:7px; }.x360-empty { color:#5b6a9d;text-align:center;padding:35px 10px; }.x360-timeline { position:relative;padding-left:26px; }.x360-timeline:before { content:'';position:absolute;left:7px;top:12px;bottom:12px;width:2px;background:#ced8fb; }.x360-timeline-item { position:relative;margin-bottom:14px; }.x360-timeline-dot { position:absolute;width:13px;height:13px;border-radius:50%;background:#fff;border:3px solid #1237e8;left:-25px;top:18px; }.x360-timeline-content { border:1px solid #dbe3f8;border-radius:10px;padding:15px; }.x360-timeline-head { justify-content:space-between;gap:10px; }.x360-user { display:flex;align-items:center;gap:10px; }.x360-user-avatar { width:39px;height:39px;flex:none; }.x360-user-name { color:#10237d;font-weight:bold;font-size:14px; }.x360-user-area { display:block;margin-top:3px;color:#6576a9;font-size:11px; }.x360-date { color:#3f5190;font-size:12px;white-space:nowrap; }.x360-tags { gap:8px;margin:12px 0 9px; }.x360-tag { background:#e9eeff;color:#1739ae;border-radius:14px;padding:5px 10px;font-size:12px;font-weight:bold; }.x360-comment { color:#1d3185;font-size:14px;line-height:1.45;white-space:normal;word-break:break-word; }
        .x360-comment p,.x360-modal-comment p,.x360-rich-editor p { margin:0 0 6px; }.x360-comment p:last-child,.x360-modal-comment p:last-child { margin-bottom:0; }
        .x360-comment h3,.x360-modal-comment h3,.x360-rich-editor h3 { margin:6px 0 4px;font-size:15px;color:#10237d;font-weight:700; }
        .x360-comment h4,.x360-modal-comment h4,.x360-rich-editor h4 { margin:5px 0 3px;font-size:14px;color:#1b3695;font-weight:700; }
        .x360-comment ul,.x360-comment ol,.x360-modal-comment ul,.x360-modal-comment ol,.x360-rich-editor ul,.x360-rich-editor ol { margin:4px 0 6px 18px;padding:0; }
        .x360-comment table,.x360-modal-comment table,.x360-rich-editor table { width:100%;border-collapse:collapse;margin:6px 0;font-size:12px;background:#fff; }
        .x360-comment th,.x360-comment td,.x360-modal-comment th,.x360-modal-comment td,.x360-rich-editor th,.x360-rich-editor td { border:1px solid #cbd7f5;padding:5px 7px;text-align:left;vertical-align:top; }
        .x360-comment th,.x360-modal-comment th,.x360-rich-editor th { background:#eef3ff;color:#102b7d;font-weight:700; }
        .x360-template-bar { display:flex;gap:6px;align-items:center;margin-bottom:6px; }
        .x360-template-bar .x360-input { flex:1;padding:6px 8px;font-size:12px; }
        .x360-editor-wrap { border:1px solid #c7d4f6;border-radius:8px;background:#fff;overflow:hidden; }
        .x360-editor-toolbar { display:flex;flex-wrap:wrap;gap:4px;padding:6px 8px;background:#f4f7ff;border-bottom:1px solid #dce5fb; }
        .x360-editor-btn { border:1px solid #cdd9f8;background:#fff;color:#17347d;border-radius:5px;padding:3px 8px;font-size:12px;font-weight:700;cursor:pointer;line-height:1.3; }
        .x360-editor-btn:hover { background:#e7efff;border-color:#9bb6f5; }
        .x360-rich-editor { min-height:110px;max-height:240px;overflow-y:auto;padding:9px 10px;font-size:13px;line-height:1.45;color:#1d3185;outline:none; }
        .x360-rich-editor:empty:before { content:attr(data-placeholder);color:#7e8eb8;pointer-events:none; }
        .x360-editor-counter { display:flex;justify-content:space-between;align-items:center;font-size:11px;color:#5a6c9e;margin-top:4px; }
        .x360-editor-counter.is-over { color:#b91c1c;font-weight:700; }
        .x360-summary-subkpis { display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px;margin:10px 0 12px; }
        .x360-timeline-content,.x360-summary-panel,.x360-action-row { overflow-wrap:anywhere;word-break:break-word; }
        @media(max-width:900px) { .x360-summary-subkpis { grid-template-columns:repeat(2,minmax(0,1fr)); } }
        @media(max-width:560px) { .x360-summary-subkpis { grid-template-columns:1fr; } }.x360-attachment { display:inline-block;margin-top:10px;color:#1237e8;font-size:13px;text-decoration:none;font-weight:bold; }
        .x360-table-wrap { overflow-x:auto; }.x360-table { width:100%;border-collapse:collapse;min-width:650px; }.x360-table th { text-align:left;background:#edf1ff;padding:10px;font-size:13px; }.x360-table td { padding:11px 10px;border-bottom:1px solid #e3e8f5;color:#1c3185;font-size:13px;vertical-align:top; }
        .x360-status { border-radius:14px;padding:5px 10px;font-size:12px;font-weight:bold;white-space:nowrap; }.x360-status-resuelto { background:#d9f8e4;color:#14713a; }.x360-status-seguimiento { background:#fff1bd;color:#8a5a00; }.x360-icon-button { appearance:none !important;width:34px !important;height:34px !important;display:inline-flex !important;align-items:center !important;justify-content:center !important;padding:0 !important;border:1px solid #b7c8ff !important;border-radius:7px !important;background:#e8efff !important;color:#1237e8 !important;box-shadow:none !important;cursor:pointer; }.x360-icon-button:hover { background:#1237e8 !important;color:#fff !important; }.x360-eye-svg { display:block !important;width:20px !important;height:20px !important;overflow:visible !important; }
        .x360-modal { display:none;position:fixed;z-index:10050;inset:0;box-sizing:border-box;background:rgba(8,20,68,.48);padding:72px 20px 20px; }.x360-modal.is-open { display:flex;align-items:center;justify-content:center; }.x360-modal-content { margin:0;background:#fff;border-radius:12px;width:min(660px,calc(100vw - 32px));max-height:calc(100vh - 96px);box-sizing:border-box;display:flex;flex-direction:column;overflow:hidden;padding:0;box-shadow:0 18px 50px rgba(0,0,0,.25);position:relative;left:auto !important;top:auto !important;transform:none !important;color:#14256f; }.x360-modal-body { overflow-y:auto;flex:1;min-height:0;padding:18px 22px; }.x360-modal-close { position:absolute;right:14px;top:12px;border:0;background:#1237e8;color:#fff;width:30px;height:30px;border-radius:7px;font-size:20px;line-height:1;cursor:pointer;display:inline-flex;align-items:center;justify-content:center; }.x360-modal-detail { margin:7px 0;color:#40528f;font-size:13px; }.x360-modal-comment { border-top:1px solid #e2e7f6;margin-top:10px;padding-top:10px;white-space:normal;word-break:break-word;line-height:1.5;color:#1d3185; }
        .x360-date-groups { display:flex;flex-direction:column;gap:10px; }
        .x360-date-group { border:1px solid #dbe4f7;border-radius:10px;background:#fff;overflow:hidden; }
        .x360-date-group-head { width:100%;display:flex;align-items:center;justify-content:space-between;gap:10px;padding:10px 14px;background:#f4f7ff;border:0;border-bottom:1px solid transparent;cursor:pointer;text-align:left;color:#10237d;font-family:inherit;transition:background .15s ease; }
        .x360-date-group-head:hover { background:#eaf0ff; }
        .x360-date-group.is-open .x360-date-group-head { border-bottom-color:#dbe4f7;background:#edf2ff; }
        .x360-date-group-left { display:flex;align-items:center;gap:10px;min-width:0; }
        .x360-date-group-cal { width:28px;height:28px;border-radius:7px;background:#e0e9ff;color:#1237e8;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;font-size:13px; }
        .x360-date-group-title { font-size:13.5px;font-weight:700;color:#10237d; }
        .x360-date-group-right { display:flex;align-items:center;gap:8px;flex-shrink:0; }
        .x360-date-group-count { display:inline-flex;align-items:center;padding:2px 9px;border-radius:999px;background:#fff;border:1px solid #c7d6fa;color:#1d45b8;font-size:11px;font-weight:700; }
        .x360-date-group-chevron { font-size:12px;color:#33508e;transition:transform .18s ease; }
        .x360-date-group.is-open .x360-date-group-chevron { transform:rotate(180deg); }
        .x360-date-group-body { display:none;padding:10px 12px 6px;background:#fff; }
        .x360-date-group.is-open .x360-date-group-body { display:block; }
        .x360-date-group-body .x360-timeline { margin:0;padding-left:18px; }
        .x360-date-group-body .x360-timeline-item { margin-bottom:10px; }
        .x360-date-group-body .x360-timeline-content { padding:11px 13px; }
        .x360-documents-view { display:none;background:#fff;border:1px solid #dbe3f8;border-radius:12px;padding:18px 20px;margin-bottom:18px; }
        .x360-documents-head,.x360-documents-pager { display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap; }
        .x360-documents-head { padding-bottom:12px;border-bottom:1px solid #e4eafb;margin-bottom:12px; }
        .x360-documents-title-wrap { display:flex;align-items:center;gap:12px; }
        .x360-documents-icon { width:38px;height:38px;border-radius:9px;background:#eef3ff;color:#1237e8;display:inline-flex;align-items:center;justify-content:center;flex:none; }
        .x360-documents-icon svg,.x360-doc-svg { width:18px;height:18px;fill:none;stroke:currentColor;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round;display:block; }
        .x360-documents-head h3 { margin:0;color:#10237d;font-size:19px;display:flex;align-items:center;gap:8px;flex-wrap:wrap; }
        .x360-documents-head p { color:#53649c;margin:3px 0 0;font-size:12.5px; }
        .x360-docs-count-pill { display:inline-flex;align-items:center;padding:2px 9px;border-radius:999px;background:#eef2ff;color:#1739ae;font-size:11.5px;font-weight:700; }
        .x360-docs-summary { display:flex;align-items:center;gap:16px;flex-wrap:wrap;margin-bottom:12px;font-size:12px;color:#40528f; }
        .x360-docs-kpi { display:inline-flex;align-items:center;gap:6px;padding:4px 10px;border-radius:999px;background:#f4f7ff;border:1px solid #e2e9fb; }
        .x360-docs-kpi small { font-size:11.5px;font-weight:600;color:#53649c; }
        .x360-docs-kpi strong { font-size:12.5px;color:#10237d;font-weight:700; }
        .x360-docs-toolbar { display:grid;gap:8px;margin-bottom:12px; }
        .x360-docs-search-row { display:flex;align-items:center;gap:8px;flex-wrap:wrap; }
        .x360-docs-search-wrap { position:relative;flex:1;min-width:240px; }
        .x360-docs-search-wrap svg { position:absolute;left:10px;top:50%;transform:translateY(-50%);width:15px;height:15px;stroke:#64748b;fill:none;stroke-width:2;stroke-linecap:round;stroke-linejoin:round;pointer-events:none; }
        .x360-docs-search-input { width:100%;box-sizing:border-box;border:1px solid #c4d0ed;border-radius:8px;padding:7px 10px 7px 32px;font-size:13px;color:#14256f;background:#fff;height:36px; }
        .x360-docs-search-input:focus { outline:none;border-color:#1237e8;box-shadow:0 0 0 3px rgba(18,55,232,.10); }
        .x360-docs-filters-extra { display:none;grid-template-columns:repeat(3,minmax(160px,1fr));gap:8px;padding:10px 12px;background:#f8faff;border:1px solid #dfe7fb;border-radius:8px; }
        .x360-docs-filters-extra.is-open { display:grid; }
        .x360-docs-filter-field label { display:block;font-size:11px;font-weight:700;color:#40528f;margin-bottom:4px; }
        .x360-docs-filter-input { width:100%;box-sizing:border-box;border:1px solid #c4d0ed;border-radius:7px;padding:6px 9px;font-size:12.5px;color:#14256f;background:#fff;height:34px; }
        .x360-docs-filter-count { font-size:12px;font-weight:600;color:#53649c;white-space:nowrap; }
        .x360-docs-clear-link { background:none;border:0;padding:4px 8px;color:#1237e8;font-size:12px;font-weight:600;cursor:pointer;text-decoration:underline;display:none; }
        .x360-docs-btn-sm { min-height:36px !important;padding:6px 12px !important;font-size:12px !important;display:inline-flex;align-items:center;gap:6px;box-shadow:none !important; }
        .x360-docs-btn-sm svg { width:14px;height:14px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .x360-documents-table { overflow-x:auto;border:1px solid #e2e8f6;border-radius:10px; }
        .x360-documents-table table { width:100%;min-width:1060px;border-collapse:collapse; }
        .x360-document-service { min-width:170px;max-width:240px;overflow-wrap:anywhere; }
        .x360-documents-table th { text-align:left;background:#f4f7ff;padding:10px 12px;color:#334a8a;font-size:11px;text-transform:uppercase;letter-spacing:.03em;border-bottom:1px solid #dbe3f8;white-space:nowrap; }
        .x360-documents-table td { border-bottom:1px solid #e8eef8;padding:11px 12px;vertical-align:middle;font-size:13px;color:#18324b; }
        .x360-documents-table tbody tr:nth-child(even) td { background:#fbfcff; }
        .x360-documents-table tbody tr:hover td { background:#f0f5ff; }
        .x360-documents-table small { display:block;color:#64748b;margin-top:2px;font-size:11.5px; }
        .x360-doc-cell { display:flex;align-items:flex-start;gap:10px;max-width:340px; }
        .x360-doc-type-icon { width:30px;height:30px;border-radius:7px;display:inline-flex;align-items:center;justify-content:center;flex:none;background:#eef2ff;color:#1d4ed8;margin-top:1px; }
        .x360-doc-type-icon.is-pdf { background:#fef2f2;color:#dc2626; }
        .x360-doc-type-icon.is-img { background:#ecfdf5;color:#059669; }
        .x360-doc-type-icon.is-xls { background:#f0fdf4;color:#15803d; }
        .x360-doc-type-icon.is-doc { background:#eff6ff;color:#2563eb; }
        .x360-doc-info { min-width:0;flex:1; }
        .x360-doc-title-row { display:flex;align-items:center;gap:6px;flex-wrap:wrap; }
        .x360-doc-ext { display:inline-block;padding:1px 5px;border-radius:4px;font-size:10px;font-weight:700;background:#e2e8f0;color:#334155;text-transform:uppercase; }
        .x360-doc-filename { display:block;max-width:285px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;color:#475569;font-size:11.5px;margin-top:2px; }
        .x360-doc-badge { display:inline-flex;align-items:center;padding:3px 9px;border-radius:999px;font-size:11px;font-weight:700;letter-spacing:.02em;white-space:nowrap; }
        .x360-doc-badge.is-validado { background:#dcfce7;color:#166534;border:1px solid #86efac; }
        .x360-doc-badge.is-registrado { background:#e0f2fe;color:#075985;border:1px solid #7dd3fc; }
        .x360-doc-badge.is-asignado { background:#eef2ff;color:#3730a3;border:1px solid #c7d2fe; }
        .x360-doc-badge.is-resuelto { background:#d1fae5;color:#065f46;border:1px solid #6ee7b7; }
        .x360-doc-badge.is-standby { background:#fef3c7;color:#92400e;border:1px solid #fcd34d; }
        .x360-doc-badge.is-neutral { background:#f1f5f9;color:#475569;border:1px solid #cbd5e1; }
        .x360-doc-preview-btn { min-height:32px !important;padding:5px 11px !important;font-size:12px !important;display:inline-flex;align-items:center;gap:6px;white-space:nowrap;border-radius:7px;box-shadow:none !important; }
        .x360-doc-preview-btn svg { width:14px;height:14px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .x360-doc-preview-btn.is-disabled { opacity:.5;pointer-events:none;cursor:not-allowed; }
        .x360-documents-pager { margin-top:14px; }
        .x360-document-modal { display:none;position:fixed;inset:0;z-index:10050;background:rgba(8,20,68,.55);padding:24px; }
        .x360-document-modal.is-open { display:flex;align-items:center;justify-content:center; }
        .x360-document-preview { background:#fff;border-radius:12px;width:min(1200px,95vw);height:88vh;display:flex;flex-direction:column;overflow:hidden; }
        .x360-document-preview header { display:flex;align-items:center;justify-content:space-between;padding:14px 20px;border-bottom:1px solid #dbe3f8;gap:16px; }
        .x360-document-preview h3 { font-size:16px;margin:0;overflow-wrap:anywhere; }
        .x360-document-preview iframe { width:100%;flex:1;border:0;min-height:0; }
        @media(max-width:768px) { .x360-docs-filters-extra { grid-template-columns:1fr; } }
        /* Refinamiento visual exclusivo de Cliente 360. */
        .x360 { background:linear-gradient(145deg,#f8faff 0%,#f1f5ff 55%,#f7f9ff 100%); }
        .x360-header { padding:18px 20px;border:1px solid #dce5fa;border-radius:16px;background:rgba(255,255,255,.82);box-shadow:0 10px 26px rgba(31,67,153,.06); }
        .x360-title-icon { color:#1237e8;background:linear-gradient(135deg,#edf2ff,#dfe9ff);box-shadow:0 10px 22px rgba(31,72,180,.10); }
        .x360 h2 { letter-spacing:-.4px; }.x360-subtitle { font-size:14px; }
        .x360-btn { min-height:42px;border-radius:9px;box-shadow:0 4px 11px rgba(24,53,139,.08);transition:transform .18s ease,box-shadow .18s ease,background .18s ease; }
        .x360-btn:hover { opacity:1;transform:translateY(-2px);box-shadow:0 9px 18px rgba(24,53,139,.16); }.x360-btn-primary { box-shadow:0 8px 16px rgba(18,55,232,.22); }
        .x360-card { border-color:#dbe5fb;border-radius:14px;box-shadow:0 10px 25px rgba(31,67,153,.06); }
        .x360-title-line > div:last-child:after { content:'Historial de atención';display:inline-flex;margin-top:7px;padding:4px 9px;border-radius:99px;background:#edf2ff;color:#2948af;font-size:11px;font-weight:bold;letter-spacing:.02em; }
        .x360-search-card { position:relative;overflow:visible;border-top:3px solid #1237e8;background:linear-gradient(145deg,#fff 0%,#f8faff 100%); }
        .x360-steps { justify-content:flex-start;gap:10px;padding:0 0 17px;border-bottom:1px solid #edf1fb; }.x360-step { flex:1;color:#31447f;padding:8px 10px;border:1px solid transparent;border-radius:9px; }.x360-step-active { color:#1237e8;background:#edf2ff;border-color:#d7e2ff; }.x360-step-number { flex:none;background:#fff;box-shadow:0 3px 7px rgba(36,63,146,.08); }.x360-step-active .x360-step-number { box-shadow:0 5px 12px rgba(18,55,232,.22); }.x360-step-line { width:36px;flex:none; }
        .x360-search-row { padding-top:2px; }.x360-search-field { padding:12px;border:1px solid #e2e9fb;border-radius:11px;background:linear-gradient(135deg,#fbfcff,#f5f8ff); }.x360-search-field:focus-within { border-color:#9aafea;box-shadow:0 0 0 4px rgba(18,55,232,.08); }
        .x360-info { min-height:48px;display:flex;align-items:center;border:1px solid #dfe7ff;background:linear-gradient(90deg,#f0f3ff,#e9edff); }.x360-panel-title { display:flex;align-items:center;gap:5px; }
        .x360-stat { border:1px solid #e4eafb;background:linear-gradient(145deg,#f8faff,#eef3ff);box-shadow:0 5px 12px rgba(38,65,144,.04); }.x360-timeline-content { border-color:#dce5fa;box-shadow:0 5px 14px rgba(35,66,151,.045);transition:transform .18s ease,box-shadow .18s ease; }.x360-timeline-content:hover { transform:translateX(3px);box-shadow:0 9px 20px rgba(35,66,151,.09); }
        .x360-table { overflow:hidden;border:1px solid #e0e7f6;border-radius:9px; }.x360-table th { background:linear-gradient(90deg,#edf2ff,#f3f6ff);color:#18317f; }.x360-table tr:hover td { background:#f8faff; }
        @media(max-width:1180px) { .x360-header { align-items:flex-start;gap:16px; }.x360-actions { flex-wrap:wrap;justify-content:flex-end; }.x360-grid { grid-template-columns:1fr; }.x360-search-row { grid-template-columns:minmax(260px,1fr) minmax(280px,1.2fr);gap:16px; } }
        @media(max-width:720px) { .x360 { padding:14px; }.x360-header { display:block;padding:16px; }.x360-actions { margin-top:16px; }.x360-btn { flex:1;text-align:center; }.x360-search-card { padding:14px; }.x360-steps { display:grid;grid-template-columns:1fr;gap:6px; }.x360-step { min-height:42px; }.x360-step-line { display:none; }.x360-search-row { display:block; }.x360-info { margin-top:12px; }.x360-stats { grid-template-columns:1fr; }.x360-panel-head { align-items:flex-start;gap:10px; }.x360-timeline-head { align-items:flex-start;flex-direction:column; }.x360-table { min-width:610px; } }
        /* Tratamiento visual de las áreas de información, formulario e historial. */
        .app-workspace { width:calc(100% - 20px) !important; max-width:none !important; padding:12px 0 28px !important; gap:14px !important; }
        .app-content .x360 { width:100%; max-width:none !important; margin:0 !important; padding:14px 16px !important; }
        @media(max-width:720px) { .app-content .x360 { padding:10px !important; } }
        .app-content .x360-grid { align-items:start;gap:20px; }.app-content .x360-grid > div { display:grid;gap:20px;align-content:start; }.app-content .x360-grid .x360-card { margin:0; }
        .app-content .x360-panel-head { padding-bottom:14px;border-bottom:1px solid #e4eafb; }.app-content .x360-panel-title { font-size:19px;color:#102b7d;letter-spacing:-.2px; }.app-content .x360-panel-title i { display:inline-flex;align-items:center;justify-content:center;width:31px;height:31px;border-radius:8px;background:#ebf1ff;color:#1237e8;font-size:15px; }
        .app-content .x360-client { padding:15px;border:1px solid #e3eafb;border-radius:12px;background:linear-gradient(135deg,#fbfcff,#f2f6ff); }.app-content .x360-avatar { border:5px solid #fff;box-shadow:0 8px 18px rgba(32,66,157,.12); }.app-content .x360-client-name { font-size:19px;color:#0e2975; }
        .app-content .x360-contact { gap:8px; }.app-content .x360-contact span { display:inline-flex;align-items:center;gap:5px;padding:7px 9px;border-radius:7px;background:#f5f8ff;color:#344a90; }.app-content .x360-contact i { color:#1237e8; }
        .app-content .x360-stat { min-height:84px;display:flex;flex-direction:column;justify-content:center; }.app-content .x360-stat strong { color:#103487; }
        .app-content .x360-form-group { padding:13px 14px 2px;border:1px solid #e4eafb;border-radius:10px;background:#fbfcff; }.app-content .x360-form-group:focus-within { border-color:#b5c7f5;box-shadow:0 0 0 3px rgba(18,55,232,.06); }.app-content .x360-form-group .x360-input { border-color:#c4d0ed;background:#fff; }.app-content .x360-notice { border:1px solid #d8e4ff;background:linear-gradient(90deg,#eff4ff,#e9efff); }.app-content .x360-file { padding:8px 0; }
        .app-content .x360-timeline { padding-left:31px; }.app-content .x360-timeline:before { left:9px;background:linear-gradient(#1237e8,#cbd7fa); }.app-content .x360-timeline-dot { left:-27px;box-shadow:0 0 0 4px #f4f7ff; }.app-content .x360-user-avatar { background:linear-gradient(135deg,#dce7ff,#f0f4ff);box-shadow:0 4px 10px rgba(31,63,150,.10); }.app-content .x360-tags { margin-top:10px; }.app-content .x360-tag { background:#eaf0ff; }
        .app-content .x360-table-wrap { margin-top:14px;border-radius:10px;box-shadow:0 5px 15px rgba(38,65,144,.04); }.app-content .x360-table th { padding:12px 10px; }.app-content .x360-table td { padding:12px 10px; }.app-content .x360-status { display:inline-flex;align-items:center;min-height:25px; }
        .x360-symbol { width:20px;height:20px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }.x360-title-icon .x360-symbol { width:29px;height:29px; }
        .app-content .x360-panel-title .x360-symbol { display:inline-flex;align-items:center;justify-content:center;width:31px;height:31px;padding:7px;border-radius:8px;background:#ebf1ff;color:#1237e8;box-sizing:border-box; }
        .app-content .x360-contact { display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:9px; }.app-content .x360-contact .x360-contact-item { display:flex;align-items:flex-start;gap:9px;min-width:0;padding:10px;border:1px solid #e3eafb;border-radius:9px;background:#f7f9ff; }.app-content .x360-contact .x360-contact-icon { display:flex;flex:none;align-items:center;justify-content:center;width:30px;height:30px;padding:0;border:0;background:#e9f0ff;color:#1237e8;border-radius:8px; }.app-content .x360-contact .x360-contact-data { min-width:0;display:flex;flex-direction:column;gap:2px;color:#263d87;font-size:12px;word-break:break-word; }.app-content .x360-contact .x360-contact-data small { color:#6879ad;font-size:10px;font-weight:bold;text-transform:uppercase;letter-spacing:.04em; }
        .x360-overview { margin:-2px 0 20px; }.x360-metrics { display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin-bottom:16px; }.x360-metric { padding:15px;border:1px solid #dfe7fb;border-radius:12px;background:#fff;box-shadow:0 7px 16px rgba(31,67,153,.05); }.x360-metric small { display:block;color:#6072a9;font-weight:bold;text-transform:uppercase;font-size:10px;letter-spacing:.04em; }.x360-metric strong { display:block;color:#103487;font-size:24px;margin-top:6px; }.x360-dashboard { display:grid;grid-template-columns:minmax(0,1.55fr) minmax(280px,.8fr);gap:16px; }.x360-dashboard-card { border:1px solid #dfe7fb;border-radius:13px;background:#fff;padding:17px;box-shadow:0 7px 16px rgba(31,67,153,.05); }.x360-dashboard-title { display:flex;justify-content:space-between;align-items:center;margin:0 0 12px;color:#102b7d;font-size:15px;font-weight:bold; }.x360-service-row { display:grid;grid-template-columns:1.4fr .8fr .7fr;gap:10px;padding:10px 0;border-top:1px solid #edf1fa;color:#29417f;font-size:12px; }.x360-service-row:first-of-type { border-top:0; }.x360-service-status { display:inline-block;width:max-content;border-radius:99px;padding:4px 8px;background:#e8efff;color:#2346ac;font-size:10px;font-weight:bold; }.x360-finance { display:grid;gap:9px; }.x360-finance-row { display:flex;justify-content:space-between;padding:10px;border-radius:8px;background:#f7f9ff;color:#42558e;font-size:13px; }.x360-finance-row strong { color:#12327e; }.x360-finance-row.x360-finance-pending { background:#fff5dc; }.x360-finance-row.x360-finance-pending strong { color:#916000; }
        .x360-client-hero { display:grid;grid-template-columns:1fr;gap:14px;padding:20px 22px; }.x360-client-hero .x360-panel-head { margin:0;padding-bottom:12px; }.x360-client-hero .x360-client { margin:0;padding:18px 20px; }.x360-client-hero .x360-contact { margin:0;grid-template-columns:repeat(3,minmax(0,1fr));align-content:stretch; }.x360-client-hero .x360-contact .x360-contact-item { min-height:86px;height:100%;box-sizing:border-box;align-items:center; }.x360-client-hero .x360-contact .x360-contact-data { justify-content:center; }.x360-client-hero .x360-stats { border-top:1px solid #e7edfb;padding-top:14px; }.x360-client-hero .x360-stat { min-height:72px; }
        .x360-client-hero .x360-avatar { font-size:0;background-color:#e6edff;background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%231237e8' stroke-width='2' stroke-linecap='round'%3E%3Ccircle cx='12' cy='8' r='4'/%3E%3Cpath d='M4 21c0-4.4 3.6-8 8-8s8 3.6 8 8'/%3E%3C/svg%3E");background-size:32px;background-position:center;background-repeat:no-repeat; }
        .x360-metric { position:relative;overflow:hidden;min-height:82px;padding-left:18px; }.x360-metric:before { content:'';position:absolute;left:0;top:0;bottom:0;width:4px;background:#1237e8; }.x360-metric:after { content:'';position:absolute;right:15px;top:14px;width:30px;height:30px;border-radius:9px;background:#edf2ff url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%231237e8' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Crect x='3' y='7' width='18' height='13' rx='2'/%3E%3Cpath d='M8 7V5a4 4 0 0 1 8 0v2m-5 5h2'/%3E%3C/svg%3E") center/18px no-repeat; }.x360-metric:nth-child(2):before { background:#7b4ce0; }.x360-metric:nth-child(2):after { background-color:#f1ebff;background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%237b4ce0' stroke-width='2' stroke-linecap='round'%3E%3Cpath d='M7 7h10l-2-2m2 2-2 2M17 17H7l2 2m-2-2 2-2'/%3E%3C/svg%3E"); }.x360-metric:nth-child(3):before { background:#11a06c; }.x360-metric:nth-child(3):after { background-color:#e7f8ef;background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%2311a06c' stroke-width='2' stroke-linecap='round'%3E%3Cpath d='M21 11.5a8 8 0 0 1-8.5 8A9 9 0 0 1 8 18l-5 2 1.7-4A8 8 0 1 1 21 11.5Z'/%3E%3C/svg%3E"); }.x360-metric:nth-child(4):before { background:#d99000; }.x360-metric:nth-child(4):after { background-color:#fff5dc;background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%23d99000' stroke-width='2' stroke-linecap='round'%3E%3Cpath d='M12 3v18m4-14.5c-.8-.8-2.1-1.3-4-1.3-2.7 0-4.2 1.3-4.2 3.1 0 4.7 8.4 1.9 8.4 6.5 0 1.8-1.5 3.1-4.2 3.1-1.9 0-3.3-.5-4.1-1.3'/%3E%3C/svg%3E"); }.x360-service-head { color:#7182b2;font-size:10px;font-weight:bold;text-transform:uppercase;letter-spacing:.04em;background:#f5f8ff;margin:0 -5px;padding:9px 5px;border-radius:6px; }.x360-dashboard-card { border-top:3px solid #d8e4ff; }.x360-finance-row:before { content:'•';color:#1237e8;font-size:20px;line-height:12px;margin-right:7px; }.x360-finance-row span { flex:1; }
        @media(max-width:900px) { .x360-metrics { grid-template-columns:1fr 1fr; }.x360-dashboard { grid-template-columns:1fr; } }.@media(max-width:520px) { .x360-metrics { grid-template-columns:1fr; }.x360-service-row { grid-template-columns:1fr;gap:5px; } }
        @media(max-width:900px) { .app-content .x360-contact { grid-template-columns:1fr; } }
        @media(max-width:900px) { .x360{padding:16px}.x360-header,.x360-search-row,.x360-grid { display:block; }.x360-actions{margin-top:15px;flex-wrap:wrap}.x360-search-field{margin-bottom:14px}.x360-grid{grid-template-columns:1fr}.x360-step-line{width:30px}.x360-steps{gap:6px}.x360-step{font-size:10px}.x360-stats{grid-template-columns:1fr 1fr 1fr} }
        /* Diseño compacto: selección e información del cliente. */
        .x360-client-command { padding:20px 22px; border-top:3px solid #1237e8; background:linear-gradient(135deg,#fff,#f7f9ff); }
        .x360-client-command .x360-header { margin:0 0 15px;padding:0 0 15px;border:0;border-radius:0;border-bottom:1px solid #e3eafb;box-shadow:none;background:transparent; }
        .x360-client-command .x360-title-line > div:last-child:after { display:none; }
        .x360-client-command .x360-search-row { padding:0; }
        .x360-client-command .x360-search-field { margin:0; }
        .x360-client-info-toggle { display:inline-flex;align-items:center;gap:7px;border:1px solid #1237e8 !important;border-radius:8px;padding:8px 11px;background:#1237e8 !important;color:#fff !important;font-size:12px;font-weight:bold;cursor:pointer; }
        .x360-client-info-toggle:hover { background:#0d2dbd !important;border-color:#0d2dbd !important; }
        .x360-client-info-details { display:none; }.x360-client-info-details.is-open { display:grid;gap:14px; }
        .x360-client-summary-head { margin:0 !important; }.x360-client-summary-actions { display:flex;align-items:center;gap:9px; }
        .x360-finance-visual { display:grid;grid-template-columns:120px minmax(0,1fr);gap:16px;align-items:center;min-height:175px; }
        .x360-finance-donut { width:112px;height:112px;border-radius:50%;background:conic-gradient(#1237e8 0 33%,#12a16f 33% 66%,#e6a318 66% 100%);position:relative;box-shadow:0 7px 17px rgba(31,67,153,.1); }.x360-finance-donut:after { content:'';position:absolute;inset:22px;border-radius:50%;background:#fff; }.x360-finance-donut span { position:absolute;z-index:1;inset:0;display:flex;align-items:center;justify-content:center;color:#5870aa;font-size:10px;font-weight:bold;text-transform:uppercase; }
        .x360-finance-legend { display:grid;gap:8px; }.x360-finance-item { display:flex;justify-content:space-between;gap:10px;padding:9px 10px;border-radius:8px;background:#f7f9ff;color:#41558e;font-size:12px; }.x360-finance-item strong { color:#102f7c;white-space:nowrap; }.x360-finance-item span:first-child:before { content:'';display:inline-block;width:8px;height:8px;border-radius:50%;margin-right:6px;background:#1237e8; }.x360-finance-item-paid span:first-child:before { background:#12a16f; }.x360-finance-item-pending { background:#fff5dc; }.x360-finance-item-pending span:first-child:before { background:#e6a318; }.x360-finance-item-pending strong { color:#916000; }
        .x360-timeline-actions { display:flex;align-items:center;gap:9px; }.x360-activity-detail { flex:none; }
        .x360-summary-hidden { display:none !important; }
        .app-content .x360 button.x360-client-info-toggle { background:#1237e8 !important;color:#fff !important;border:1px solid #1237e8 !important;box-shadow:0 8px 16px rgba(18,55,232,.22) !important; }
        .app-content .x360 button.x360-client-info-toggle:hover { background:#0d2dbd !important;border-color:#0d2dbd !important; }
        .app-content .x360 button.x360-icon-button { background:#e8efff !important;color:#1237e8 !important;border:1px solid #b7c8ff !important;box-shadow:none !important; }
        .app-content .x360 button.x360-icon-button:hover { background:#1237e8 !important;color:#fff !important;border-color:#1237e8 !important; }
        .x360-modal-content { padding:0;overflow:hidden;border:1px solid #d7e2ff; }.x360-modal-top { display:flex;align-items:flex-start;justify-content:space-between;gap:16px;padding:20px 22px;background:linear-gradient(135deg,#f7f9ff,#eaf0ff);border-bottom:1px solid #dbe5fb; }.x360-modal-kicker { display:block;margin-bottom:4px;color:#5871b2;font-size:11px;font-weight:bold;text-transform:uppercase;letter-spacing:.07em; }.x360-modal-title { margin:0;color:#102b7d;font-size:21px; }.x360-modal-close { position:static !important;flex:none;width:36px;height:36px;border-radius:9px !important;background:#1237e8 !important;color:#fff !important;font-size:21px !important;line-height:1;box-shadow:0 6px 12px rgba(18,55,232,.2); }.x360-modal-body { padding:20px 22px 22px; }.x360-modal-user { display:flex;align-items:center;gap:10px;margin-bottom:16px; }.x360-modal-avatar { display:flex;align-items:center;justify-content:center;width:40px;height:40px;border-radius:50%;background:#e7eeff;color:#1237e8;font-size:15px;font-weight:bold; }.x360-modal-user small,.x360-modal-meta small,.x360-modal-section-label { display:block;color:#6a7cac;font-size:10px;font-weight:bold;text-transform:uppercase;letter-spacing:.05em; }.x360-modal-user strong { display:block;margin-top:3px;color:#12317d;font-size:15px; }.x360-modal-meta { display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:9px;margin:14px 0 17px; }.x360-modal-meta > div { min-width:0;padding:10px;border:1px solid #e0e8fa;border-radius:9px;background:#f9fbff; }.x360-modal-meta span { display:block;margin-top:4px;color:#213b88;font-size:13px;font-weight:600;word-break:break-word; }.x360-modal-comment { margin-top:7px;padding:13px 14px;border:1px solid #e0e8fa;border-radius:9px;background:#fbfcff;min-height:42px; }.x360-modal-file { display:none;align-items:center;gap:8px;margin-top:13px;padding:10px 12px;border-radius:8px;background:#edf3ff; }.x360-modal-file i { color:#1237e8; }.x360-modal-file .x360-attachment { margin:0; }.x360-modal-body .x360-attachment { font-size:12px; }.x360-modal-body .x360-modal-detail { margin:0; }
        @media(max-width:520px) { .x360-modal-top,.x360-modal-body { padding:16px; }.x360-modal-meta { grid-template-columns:1fr; }.x360-modal-title { font-size:18px; } }
        @media(max-width:720px) { .x360-client-command { padding:16px; }.x360-client-command .x360-header { display:block; }.x360-finance-visual { grid-template-columns:1fr;justify-items:center; }.x360-finance-legend { width:100%; }.x360-client-summary-actions { align-items:flex-end;flex-direction:column; } }
        /* Navegación y flujo compacto del portal Cliente 360. */
        .x360-portal-tabs { display:flex;align-items:center;gap:4px;overflow-x:auto;margin:-5px 0 17px;padding:7px 9px;border:1px solid #dfe7fb;border-radius:11px;background:#fff;box-shadow:0 5px 15px rgba(31,67,153,.04); }
        .x360-portal-tab { appearance:none;border:0;background:transparent;color:#4d629d;font-size:12px;font-weight:600;padding:9px 12px;border-radius:7px;white-space:nowrap;cursor:pointer;transition:.18s ease; }.x360-portal-tab i { color:#1237e8;margin-right:6px; }.x360-portal-tab:hover,.x360-portal-tab-active { color:#1237e8;background:#edf2ff; }
        .x360-tags .x360-status { display:none !important; }
        .x360-context-badge { display:flex;align-items:center;justify-content:space-between;gap:8px;margin-bottom:12px;padding:8px 11px;border:1px solid #dbe4fb;border-radius:8px;background:#f5f8ff;color:#17357d;font-size:12px; }
        .x360-radio-group { display:flex;flex-direction:column;gap:8px;margin-top:6px; }
        .RadForm_Silk .x360-radio-group .rfdRadioChecked,
        .RadForm_Silk .x360-radio-group .rfdRadioUnchecked,
        .x360-radio-group label { display:inline-block !important;background-color:transparent !important;color:#233d83 !important;font-size:12px !important;font-weight:600 !important;padding:2px 0 2px 24px !important;border:0 !important;border-radius:0 !important;box-shadow:none !important;text-decoration:none !important;height:auto !important;width:auto !important;line-height:1.4 !important;cursor:pointer;margin:0 0 4px 0 !important; }
        .x360-venta-meta { margin-top:8px;padding:9px 11px;border:1px solid #d7e2ff;border-radius:8px;background:#f8faff;font-size:12px;color:#1f3b83; }
        .x360-venta-meta strong { display:block;color:#102b7d;margin-bottom:2px; }
        .x360-form-row { display:grid;grid-template-columns:1fr 1fr;gap:10px; }
        @media(max-width:640px) { .x360-form-row { grid-template-columns:1fr; } }
        .x360-readonly-field { padding:9px 11px;border:1px solid #dce4f5;border-radius:7px;background:#f4f7fc;color:#415584;font-size:12px; }
        .x360-is-hidden { display:none !important; }
        .x360-timeline-tabs { display:flex;flex-wrap:wrap;gap:6px;margin:0 0 12px;padding-bottom:10px;border-bottom:1px solid #e6ecf8; }
        .x360-timeline-tab { border:1px solid #d5e0fa;border-radius:999px;background:#f7f9ff;color:#33508e;font-size:11px;font-weight:700;padding:6px 12px;cursor:pointer;text-decoration:none !important; }
        .x360-timeline-tab.is-active { background:#1237e8;border-color:#1237e8;color:#fff; }
        .x360-nature-badge { display:inline-flex;align-items:center;padding:3px 8px;border-radius:999px;font-size:10px;font-weight:700;background:#eef3ff;color:#1d45b8; }
        .x360-nature-sistema { background:#f1f5f9;color:#475569; }
        .x360-nature-documento { background:#ecfdf5;color:#0f766e; }
        .x360-pagination { display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;margin-top:14px;padding-top:12px;border-top:1px solid #e6ecf8;font-size:12px;color:#4b5f91; }
        .x360-pagination-btns { display:flex;gap:8px; }
        .x360-docs-picker { max-height:260px;overflow-y:auto;padding:8px;border:1px solid #dce4f5;border-radius:8px;background:#f8faff;display:flex;flex-direction:column;gap:8px; }
        .x360-doc-pick-item { display:flex;align-items:flex-start;justify-content:space-between;gap:10px;padding:9px 10px;border:1px solid #dce5f8;border-radius:8px;background:#fff;transition:border-color .15s ease,box-shadow .15s ease; }
        .x360-doc-pick-item:hover { border-color:#9db7f5;box-shadow:0 2px 8px rgba(18,55,232,.07); }
        .x360-doc-pick-left { display:flex;align-items:flex-start;gap:9px;min-width:0;flex:1; }
        .x360-doc-pick-chk { margin-top:3px;flex-shrink:0; }
        .x360-doc-pick-chk input[type="checkbox"] { width:16px;height:16px;cursor:pointer;accent-color:#1237e8; }
        .x360-doc-pick-body { min-width:0;flex:1; }
        .x360-doc-pick-title { font-size:12.5px;font-weight:700;color:#122472;line-height:1.35;overflow-wrap:anywhere;word-break:break-word;margin-bottom:4px; }
        .x360-doc-pick-meta { display:flex;flex-wrap:wrap;gap:5px 7px;align-items:center;font-size:11px;color:#46598f;line-height:1.35; }
        .x360-doc-origin-badge { display:inline-flex;align-items:center;padding:2px 7px;border-radius:999px;font-size:10px;font-weight:700;border:1px solid transparent; }
        .x360-origin-cobranza { background:#fff7ed;color:#9a3412;border-color:#fed7aa; }
        .x360-origin-tributaria { background:#ecfdf5;color:#065f46;border-color:#a7f3d0; }
        .x360-origin-comercial { background:#eff6ff;color:#1e40af;border-color:#bfdbfe; }
        .x360-origin-servicio { background:#f5f3ff;color:#5b21b6;border-color:#ddd6fe; }
        .x360-origin-otro { background:#f1f5f9;color:#334155;border-color:#cbd5e1; }
        .x360-doc-ext-badge { display:inline-flex;align-items:center;padding:1px 6px;border-radius:5px;font-size:10px;font-weight:700;background:#eef2ff;color:#1e3a8a;border:1px solid #c7d2fe; }
        .x360-doc-pick-sub { font-size:11px;color:#5b6da3;margin-top:3px;overflow-wrap:anywhere; }
        .x360-doc-pick-actions { flex-shrink:0;display:flex;align-items:center; }
        .RadForm_Silk .x360-docs-checklist .rfdCheckboxChecked,
        .RadForm_Silk .x360-docs-checklist .rfdCheckboxUnchecked,
        .x360-docs-checklist label { display:inline-block !important;background-color:transparent !important;color:#233d83 !important;font-size:11px !important;font-weight:600 !important;padding:2px 0 2px 24px !important;border:0 !important;border-radius:0 !important;box-shadow:none !important;text-decoration:none !important;height:auto !important;width:auto !important;line-height:1.4 !important;cursor:pointer;margin:0 0 4px 0 !important; }
        .x360-docs-links { display:flex;flex-wrap:wrap;gap:6px;margin-top:8px; }
        .x360-doc-chip { display:inline-flex;align-items:center;gap:5px;padding:4px 9px;border:1px solid #cfe0ff;border-radius:999px;background:#f3f7ff;color:#1237e8;font-size:11px;font-weight:600;text-decoration:none !important;cursor:pointer; }
        .x360-doc-chip:hover { background:#e5eeff; }
        .x360-btn-mini { display:inline-flex;align-items:center;gap:4px;padding:5px 10px;border:1px solid #cad7fb;border-radius:7px;background:#fff;color:#1b45b8;font-size:11px;font-weight:700;text-decoration:none !important;cursor:pointer;white-space:nowrap;flex-shrink:0;line-height:1.2; }
        .x360-btn-mini:hover { background:#edf2ff; }
        .RadForm_Silk .x360-btn-primary, input.x360-btn-primary { background:#1237e8 !important;border-color:#1237e8 !important;color:#fff !important;font-weight:700 !important; }
        .RadForm_Silk .x360-btn-primary:hover, input.x360-btn-primary:hover { background:#0e2cc2 !important;border-color:#0e2cc2 !important; }
        .x360-context-strip { display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:16px;margin-bottom:18px;align-items:start; }
        .x360-context-strip > .x360-card { margin-top:0 !important;display:flex;flex-direction:column;min-width:0;padding:14px 16px; }
        .x360-context-strip > :nth-child(3) { grid-column:1 / -1; }
        .x360-context-strip .x360-panel-head { flex-wrap:wrap;gap:8px;align-items:center;margin-bottom:10px; }
        .x360-context-strip .x360-panel-title { font-size:13px;gap:7px;margin:0; }
        .x360-context-strip .x360-btn-mini { padding:4px 9px;font-size:11px;line-height:1.25; }
        .x360-auto-alerts-grid { display:grid;grid-template-columns:repeat(auto-fill,minmax(260px,1fr));gap:10px; }
        .x360-auto-alerts-grid .x360-change-item { margin-bottom:0; }
        @media(max-width:760px) { .x360-context-strip { grid-template-columns:1fr; } }
        .x360-panel-title i { display:inline-flex;align-items:center;justify-content:center;width:28px;height:28px;border-radius:8px;background:#eef3ff;color:#1237e8;font-size:13px;flex:none; }
        .x360-card-actions { display:flex;flex-wrap:wrap;gap:6px;margin-top:10px;padding-top:8px;border-top:1px dashed #e6ecf8; }
        .x360-tags { display:flex;flex-wrap:wrap;gap:6px;margin:8px 0; }
        .x360-tag { line-height:1.35; }
        .x360-modal-wide { width:min(720px,calc(100vw - 24px)) !important;max-height:88vh;overflow-y:auto;position:fixed !important;top:50% !important;left:50% !important;transform:translate(-50%,-50%) !important; }
        .x360-change-item { padding:9px 11px;border:1px solid #e1e8f8;border-radius:8px;background:#f8faff;margin-bottom:8px;font-size:12px;color:#233d83; }
        .x360-change-head { display:flex;justify-content:space-between;gap:8px;flex-wrap:wrap;margin-bottom:5px; }
        .x360-change-diff { display:grid;grid-template-columns:1fr 1fr;gap:8px;margin-top:6px; }
        @media(max-width:640px) { .x360-change-diff { grid-template-columns:1fr; } }
        .x360-change-box { padding:7px 9px;border-radius:6px;background:#fff;border:1px solid #e4eaf8;font-size:11px; }
        .x360-task-chip { display:inline-flex;align-items:center;gap:6px;padding:5px 10px;border:1px solid #d5e3ff;border-radius:8px;background:#f7faff;color:#17357d;font-size:11px;font-weight:600;text-decoration:none !important; }
        .x360-task-chip:hover { background:#ebf2ff; }
        .x360-task-overdue { border-color:#f6c0c4;background:#fff5f6;color:#a82431; }
        .x360-search-bar { margin:10px 0 18px;padding:14px;border:1px solid #e1e8f8;border-radius:10px;background:#f8faff; }
        .x360-search-grid { display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px;margin-top:10px; }
        .x360-search-grid .x360-input { min-width:0;width:100%;box-sizing:border-box; }
        @media(max-width:980px) { .x360-search-grid { grid-template-columns:repeat(2,minmax(0,1fr)); } }
        @media(max-width:560px) { .x360-search-grid { grid-template-columns:1fr; } }
        .x360-tag-label { background:#fef3c7;color:#92400e;border:1px solid #fde68a; }
        .x360-dashboard { grid-template-columns:minmax(0,1.55fr) minmax(300px,.85fr); }.x360-dashboard-card { min-height:220px; }
        .x360-hub-alert { display:flex;align-items:center;gap:10px;margin:-2px 0 16px;padding:11px 14px;border:1px solid #ffe1a1;border-radius:9px;background:linear-gradient(90deg,#fff8df,#fff2cb);color:#7a5600;font-size:12px; }.x360-hub-alert i { display:flex;align-items:center;justify-content:center;width:24px;height:24px;border-radius:50%;background:#fff0b7;color:#d18a00;font-size:13px; }
        .x360-client-compact { display:flex !important;align-items:center;gap:12px;margin:0 0 14px !important;padding:14px 16px !important;border:1px solid #dfe8fb !important;border-radius:11px !important;background:linear-gradient(105deg,#f8faff,#eef3ff) !important; }.x360-client-compact .x360-avatar { width:46px;height:46px;flex:none;border-width:3px;box-shadow:none; }.x360-client-compact .x360-client-name { font-size:16px;margin:0 0 3px; }.x360-client-compact .x360-muted { font-size:11px; }
        .x360-overview { padding:0 2px; }.x360-metrics { grid-template-columns:repeat(4,minmax(0,1fr));gap:10px;margin:0 0 14px; }.x360-metric { min-height:88px;padding:14px 42px 13px 16px;border-radius:10px;box-shadow:0 6px 16px rgba(18,55,125,.06); }.x360-metric strong { font-size:22px;margin-top:5px; }.x360-dashboard { gap:14px; }.x360-dashboard-card { padding:16px;border-radius:12px;box-shadow:0 7px 18px rgba(18,55,125,.05); }.x360-dashboard-title { padding-bottom:10px;border-bottom:1px solid #e7ecf8; }
        .app-content .x360-grid { grid-template-columns:minmax(330px,.76fr) minmax(0,1.24fr);gap:22px;align-items:start; }
        .app-content .x360-grid > div { min-width:0;display:grid;gap:18px;align-content:start; }
        .app-content .x360-grid .x360-card { border-radius:12px;box-shadow:0 7px 18px rgba(18,55,125,.05);min-width:0;box-sizing:border-box; }
        .x360-template-bar { min-width:0; }.x360-template-bar .x360-input { min-width:0; }
        .x360-grid > div:nth-child(2) .x360-card { border-top:3px solid #1237e8; }
        @media(max-width:1050px) { .x360-metrics { grid-template-columns:repeat(2,minmax(0,1fr)); }.app-content .x360-grid,.x360-grid { grid-template-columns:1fr; } }
        .x360-legacy-tabs,.x360-portal-tabs { display:none !important; } #x360GestionesClienteVista { display:none; } .x360-hub-alert { display:none; }
        .x360-client-summary-actions { width:100%; }.x360-section-tabs { display:flex;align-items:center;gap:0;width:100%;overflow-x:auto;padding:8px 0 0;border-top:1px solid #e4eafb; }.x360-section-tab { flex:none;display:inline-flex;align-items:center;color:#5b6f9d;font-size:13px;font-weight:700;padding:9px 13px;border-bottom:2px solid transparent;text-decoration:none;white-space:nowrap;cursor:pointer; }.x360-section-tab i { color:#4164c8;margin-right:6px;font-size:14px; }.x360-section-tab:hover,.x360-section-tab-active { color:#1237e8;border-bottom-color:#1237e8;background:transparent; }.x360-client-summary-head { align-items:flex-start !important;flex-wrap:wrap;gap:8px; }.x360-client-summary-head .x360-panel-title { flex:1;min-width:190px; }.x360-client-summary-actions .x360-tag { position:absolute;right:20px;top:20px; }
        .x360-overview { display:none !important; }
        .x360-summary-board { display:block;margin:0 0 18px; }.x360-summary-kpis { display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px;margin-bottom:10px; }.x360-summary-kpi { display:flex;align-items:flex-start;gap:10px;min-height:90px;padding:13px;border:1px solid #e4eaf8;border-radius:9px;background:#fff;box-shadow:0 4px 12px rgba(27,55,121,.04); }.x360-summary-kpi > i { display:flex;align-items:center;justify-content:center;width:31px;height:31px;border-radius:50%;font-size:14px; }.x360-kpi-services > i { color:#0ea86f;background:#ddf7eb; }.x360-kpi-process > i { color:#ef8b21;background:#fff0dd; }.x360-kpi-attention > i { color:#e65254;background:#ffe5e6; }.x360-kpi-balance > i { color:#315ce3;background:#e9edff; }.x360-summary-kpi small { display:block;color:#51658e;font-size:10px; }.x360-summary-kpi strong { display:block;color:#102b7d;font-size:20px;line-height:1.2;margin:2px 0 5px; }.x360-summary-kpi a,.x360-summary-panel-head a { color:#164fe3;font-size:10px;font-weight:bold;text-decoration:none; }.x360-summary-followup { display:flex;align-items:center;gap:10px;margin-bottom:11px;padding:9px 12px;border-radius:7px;background:#fff4d8;color:#755102;font-size:11px; }.x360-summary-followup > i { color:#e49a00;font-size:15px; }.x360-summary-followup button { margin-left:auto;padding:5px 11px;border:1px solid #cad7fb;border-radius:4px;background:#fff;color:#1237a1;font-size:10px;font-weight:bold;cursor:pointer; }.x360-summary-grid { display:grid;grid-template-columns:1fr 1.15fr 1fr;gap:11px; }.x360-summary-panel { min-width:0;border:1px solid #e4eaf8;border-radius:9px;background:#fff;padding:12px;box-shadow:0 4px 12px rgba(27,55,121,.04); }.x360-summary-panel-head { display:flex;align-items:center;justify-content:space-between;gap:8px;padding-bottom:9px;border-bottom:1px solid #eef2fa; }.x360-summary-panel-head h3 { margin:0;color:#132b73;font-size:11px;text-transform:uppercase; }.x360-summary-panel-head h3 i { color:#2154dd;margin-right:5px; }.x360-action-row { display:flex;align-items:center;gap:8px;padding:10px 0;border-bottom:1px solid #f0f3fa; }.x360-action-row:last-child { border-bottom:0; }.x360-action-row > i { width:17px;font-size:14px;text-align:center; }.x360-action-phone { color:#12a46d; }.x360-action-money { color:#ef5260; }.x360-action-search { color:#2d68ed; }.x360-action-row div { min-width:0;flex:1; }.x360-action-row strong,.x360-action-row span { display:block; }.x360-action-row strong { color:#18357d;font-size:10px; }.x360-action-row span { margin-top:2px;color:#7180a2;font-size:9px; }.x360-action-row em { flex:none;padding:4px 6px;border-radius:5px;background:#fff0cb;color:#9b6500;font-size:8px;font-style:normal; }.x360-action-row .x360-action-danger { background:#ffe4e7;color:#d43e4d; }.x360-action-row .x360-action-info { background:#e8edff;color:#3458cf; }.x360-summary-service-head,.x360-summary-service-row { display:grid;grid-template-columns:1.25fr .75fr .8fr .9fr;gap:6px;align-items:center; }.x360-summary-service-head { padding:9px 0 6px;color:#61729d;font-size:8px;font-weight:bold;text-transform:uppercase; }.x360-summary-service-row { padding:8px 0;border-top:1px solid #eff2f9;color:#334b85;font-size:9px; }.x360-summary-service-row strong { color:#17347d;font-size:10px; }.x360-summary-service-row .x360-service-status { font-size:8px;padding:3px 5px; }.x360-summary-panel-footer { padding-top:9px;color:#174fe4;font-size:9px;text-align:center; }.x360-summary-finance > div { display:grid;grid-template-columns:18px 1fr auto;align-items:center;gap:7px;padding:10px 0;border-bottom:1px solid #f0f3fa;color:#53668f;font-size:10px; }.x360-summary-finance > div:last-child { border-bottom:0; }.x360-summary-finance i { color:#1e60d9; }.x360-summary-finance strong { color:#112f78;font-size:11px; }.x360-summary-finance-pending i,.x360-summary-finance-pending strong { color:#ec4b4f !important; }.x360-management-row { display:grid;grid-template-columns:14px 1fr auto;gap:7px;align-items:start;padding:9px 0;border-bottom:1px solid #f0f3fa; }.x360-management-row:last-of-type { border-bottom:0; }.x360-management-row > i { color:#195ce6;font-size:8px;margin-top:3px; }.x360-management-row strong,.x360-management-row span { display:block; }.x360-management-row strong { color:#233d83;font-size:9px; }.x360-management-row span { margin-top:2px;color:#62759e;font-size:9px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;max-width:145px; }.x360-management-row small { color:#64769c;font-size:8px;text-align:right; }.x360-summary-empty { padding:11px 0;color:#7685a5;font-size:10px;text-align:center; }.x360-summary-alert { display:flex;gap:8px;margin-top:9px;padding:9px;border-radius:6px;font-size:9px; }.x360-summary-alert i { margin-top:2px; }.x360-summary-alert strong,.x360-summary-alert span { display:block; }.x360-summary-alert span { margin-top:2px; }.x360-summary-alert-warning { color:#bd443d;background:#fff0ef; }.x360-summary-alert-info { color:#3458a6;background:#eef3ff; }
        @media(max-width:1050px) { .x360-summary-kpis { grid-template-columns:repeat(2,minmax(0,1fr)); }.x360-summary-grid { grid-template-columns:repeat(2,minmax(0,1fr)); } }.x360-summary-grid .x360-summary-panel:nth-child(3) { grid-column:auto; } @media(max-width:680px) { .x360-summary-kpis,.x360-summary-grid { grid-template-columns:1fr; }.x360-summary-followup { align-items:flex-start;flex-wrap:wrap; }.x360-summary-followup button { margin-left:0; }.x360-summary-service-head,.x360-summary-service-row { grid-template-columns:1.2fr .8fr .8fr; }.x360-summary-service-head span:nth-child(2),.x360-summary-service-row > span:nth-child(2) { display:none; } }
        .x360-summary-kpi { position:relative;min-height:104px;padding:18px 54px 14px 16px;border-left:5px solid #1b45ed; }.x360-summary-kpi > i { position:absolute;right:15px;top:14px;width:37px;height:37px;border-radius:10px; }.x360-summary-kpi small { font-size:11px;text-transform:uppercase;letter-spacing:.03em; }.x360-summary-kpi strong { font-size:27px;margin-top:8px;white-space:nowrap; }.x360-kpi-process { border-left-color:#7e48ef; }.x360-kpi-attention { border-left-color:#0fa976; }.x360-kpi-balance { border-left-color:#e9a000; }.x360-summary-kpi a { font-size:10px; }.x360-summary-kpi a i { margin-left:4px; }
        .x360-summary-filters { display:grid;grid-template-columns:1fr 1fr;gap:7px;padding:9px 0 6px; }.x360-summary-filters label { color:#536a9b;font-size:8px;font-weight:bold;text-transform:uppercase; }.x360-summary-filters select { display:block;width:100%;margin-top:3px;padding:6px 7px;border:1px solid #cbd8f2;border-radius:5px;background:#fbfdff;color:#18377d;font-size:10px;outline:none; }.x360-summary-finance-visual { display:grid;grid-template-columns:112px 1fr;align-items:center;gap:10px;padding:12px 0 3px; }.x360-summary-finance-visual .x360-finance-donut { width:105px;height:105px; }.x360-summary-finance-visual .x360-finance-donut:after { width:65px;height:65px; }.x360-summary-finance-visual .x360-finance-donut span { font-size:9px; }.x360-summary-finance { min-width:0; }.x360-summary-finance > div { grid-template-columns:15px 1fr auto;padding:8px 0; }.x360-summary-finance strong { white-space:nowrap; }
        @media(max-width:680px) { .x360-summary-filters,.x360-summary-finance-visual { grid-template-columns:1fr; }.x360-summary-finance-visual .x360-finance-donut { margin:auto; } }
        .x360-summary-panel { border-radius:11px;box-shadow:0 8px 20px rgba(18,55,125,.07); }.x360-summary-panel-head { min-height:29px; }.x360-summary-panel-head h3 { display:flex;align-items:center;font-size:12px; }.x360-summary-panel-head h3 > i { display:inline-flex;align-items:center;justify-content:center;width:23px;height:23px;margin-right:7px;border-radius:6px;background:#edf2ff;color:#1548dc;font-size:12px; }.x360-summary-panel-head h3 > i.fa-calendar-check-o { background:#e8f0ff;color:#2557d9; }.x360-action-row { min-height:47px;padding:9px 2px; }.x360-action-row > i { display:inline-flex;align-items:center;justify-content:center;width:25px;height:25px;border-radius:50%;background:#edf4ff;font-size:12px; }.x360-action-row strong { font-size:11px; }.x360-action-row span { font-size:9px; }.x360-summary-followup > i { display:inline-flex;align-items:center;justify-content:center;width:25px;height:25px;border-radius:50%;background:#ffebad; }.x360-summary-service-head,.x360-summary-service-row { grid-template-columns:1.35fr .8fr .9fr; }.x360-summary-filters { padding:10px 0 8px; }.x360-summary-filters label { color:#34528e;font-size:9px; }.x360-summary-filters label > i { margin-right:4px;color:#1f56dd; }.x360-summary-filters select { min-height:30px;border-color:#b9caee;background:#fff;font-size:10px; }.x360-summary-service-row { font-size:10px; }.x360-summary-service-row strong { font-size:11px; }.x360-summary-service-row .x360-service-status { justify-self:start; }.x360-summary-panel-footer i { margin-right:4px;color:#1851df; }.x360-management-row > i { display:flex;align-items:center;justify-content:center;width:18px;height:18px;border-radius:50%;background:#edf3ff;color:#1c58e0;font-size:7px; }.x360-summary-alert > i { display:inline-flex;align-items:center;justify-content:center;width:22px;height:22px;border-radius:50%;background:rgba(255,255,255,.65);font-size:11px; }
        @media(max-width:680px) { .x360-summary-service-head,.x360-summary-service-row { grid-template-columns:1.25fr .85fr .9fr; } }
        .x360-summary-service-head,.x360-summary-service-row { grid-template-columns:.85fr 1.35fr .75fr 1.05fr;gap:8px; }
        .x360-summary-service-head span { display:flex;align-items:center;gap:4px; }.x360-summary-service-head i { color:#4e73d5;font-size:9px; }
        .x360-summary-service-row { min-height:39px;padding:9px 2px;transition:background .16s ease; }.x360-summary-service-row:hover { background:#f6f8ff; }
        .x360-summary-service-row strong:before { content:'\f0b1';font-family:FontAwesome;color:#1f57dd;margin-right:5px;font-size:9px; }.x360-service-line { display:inline-flex;align-items:center;gap:4px;color:#526b9f;font-size:9px;font-weight:600;text-transform:uppercase; }.x360-service-line i { color:#7356e7;font-size:9px; }.x360-summary-service-row > span:last-child { color:#536a9c;font-size:9px;white-space:nowrap; }.x360-summary-service-row > span:last-child i { color:#5b79d5;margin-right:3px; }
        @media(max-width:680px) { .x360-summary-service-head,.x360-summary-service-row { grid-template-columns:.85fr 1.25fr .8fr; }.x360-summary-service-head span:nth-child(4),.x360-summary-service-row > span:last-child { display:none; }.x360-summary-service-head span:nth-child(2),.x360-summary-service-row > span:nth-child(2) { display:block; } }
        .x360-summary-followup button { min-width:136px;border-color:#1237e8 !important;background:#1237e8 !important;color:#fff !important;box-shadow:0 7px 15px rgba(18,55,232,.22); }.x360-summary-followup button:hover { background:#0d2bc3 !important; }
        .x360-summary-icon,.x360-action-icon { fill:none;stroke:currentColor;stroke-width:1.8;stroke-linecap:round;stroke-linejoin:round; }.x360-summary-icon { width:23px;height:23px;margin-right:7px;padding:5px;box-sizing:border-box;border-radius:6px;background:#edf2ff;color:#1548dc; }.x360-summary-panel-head h3 > .x360-summary-icon { display:inline-flex; }
        .x360-action-row > .x360-action-icon { flex:none;width:25px;height:25px;padding:5px;box-sizing:border-box;border-radius:50%;background:#edf4ff; }.x360-action-phone { color:#12a46d; }.x360-action-money { color:#e1545a; }.x360-action-search { color:#2d68ed; }
        .x360-gestion-actions { margin-bottom:14px;padding:14px;border:1px solid #dce6fb;border-radius:12px;background:linear-gradient(145deg,#fff,#f5f8ff);box-shadow:0 7px 18px rgba(18,55,125,.06); }.x360-gestion-actions-head { display:flex;align-items:center;gap:9px;margin-bottom:11px; }.x360-gestion-actions-head strong,.x360-gestion-actions-head small { display:block; }.x360-gestion-actions-head strong { color:#112f78;font-size:13px; }.x360-gestion-actions-head small { margin-top:2px;color:#7080a6;font-size:10px; }.x360-gestion-actions-icon { display:inline-flex;align-items:center;justify-content:center;width:28px;height:28px;border-radius:8px;background:#eaf0ff;color:#1237e8;font-weight:bold; }.x360-gestion-actions button { display:flex;align-items:center;gap:8px;width:100%;margin-top:7px;padding:8px;border:1px solid #e4eafb;border-radius:8px;background:#fff;color:#163780;font-size:11px;font-weight:600;text-align:left;cursor:pointer;transition:background .16s ease,border-color .16s ease; }.x360-gestion-actions button:hover { border-color:#aebff0;background:#f0f4ff; }.x360-gestion-actions button span { display:inline-flex;align-items:center;justify-content:center;width:23px;height:23px;border-radius:50%;font-size:13px; }.x360-gestion-phone { color:#0aa26c;background:#e1f8ed; }.x360-gestion-money { color:#e45156;background:#ffe9ea; }.x360-gestion-review { color:#225ce2;background:#e9efff;font-weight:bold; }
        /* Las acciones se registran desde Gestiones; no se duplican como botones. */
        .x360-gestion-actions,#x360AccionesCliente { display:none !important; }
        #x360GestionesCliente .x360-management-row { grid-template-columns:30px 1fr auto;min-height:46px;padding:9px 2px; }.x360-management-icon { display:inline-flex;align-items:center;justify-content:center;width:27px;height:27px;border-radius:50%;font-size:13px;font-weight:bold; }.x360-management-icon:before { line-height:1; }.x360-gestion-icon-phone { color:#0b9d69;background:#dff8eb; }.x360-gestion-icon-phone:before { content:'☎'; }.x360-gestion-icon-money { color:#e25359;background:#ffe7e9; }.x360-gestion-icon-money:before { content:'$'; }.x360-gestion-icon-review { color:#2760df;background:#e8eeff; }.x360-gestion-icon-review:before { content:'⌕'; }.x360-gestion-icon-help { color:#7154d9;background:#f0ebff; }.x360-gestion-icon-help:before { content:'?'; }.x360-gestion-icon-report { color:#e0891b;background:#fff0da; }.x360-gestion-icon-report:before { content:'▤'; }.x360-gestion-icon-tax { color:#1978a7;background:#e2f4fb; }.x360-gestion-icon-tax:before { content:'§'; }.x360-gestion-icon-other { color:#64759c;background:#edf1f8; }.x360-gestion-icon-other:before { content:'•'; }
        .x360-summary-grid > :nth-child(4) { order:1; }.x360-summary-grid > :nth-child(2) { order:2; }.x360-summary-grid > :nth-child(3) { order:3; }.x360-summary-grid > :nth-child(5) { order:4; }
        .x360-summary-service-row strong:before { content:none !important;display:none !important; }
        .x360-management-icon:before { content:none !important; }.x360-management-icon { line-height:27px !important;text-align:center; }
        .x360-summary-followup { display:none !important; }
        .x360-summary-board { font-size:12px; }.x360-summary-kpi small { font-size:12px; }.x360-summary-kpi strong { font-size:29px; }.x360-summary-kpi a,.x360-summary-panel-head a { font-size:11px; }
        .x360-summary-panel-head h3 { font-size:14px; }.x360-summary-service-head { font-size:10px; }.x360-summary-service-row { font-size:12px;min-height:42px; }.x360-summary-service-row strong { font-size:12px; }.x360-summary-service-row > span:last-child,.x360-service-line { font-size:10px; }.x360-summary-service-row .x360-service-status { font-size:10px;padding:4px 7px; }
        .x360-management-row strong { font-size:12px; }.x360-management-row span { font-size:11px;max-width:190px; }.x360-management-row small { font-size:10px; }.x360-summary-finance > div { font-size:12px; }.x360-summary-finance strong { font-size:13px; }.x360-summary-panel-footer,.x360-summary-empty { font-size:10px; }
        .x360-summary-kpi > i { font-family:Arial,sans-serif !important;font-style:normal;font-size:20px !important;font-weight:bold; }.x360-kpi-services > i:before { content:'▣'; }.x360-kpi-process > i:before { content:'↔'; }.x360-kpi-attention > i:before { content:'✦'; }.x360-kpi-balance > i:before { content:'$'; }
        .x360-summary-grid > :nth-child(2) .x360-summary-panel-head h3 > i,.x360-summary-grid > :nth-child(3) .x360-summary-panel-head h3 > i,.x360-summary-grid > :nth-child(5) .x360-summary-panel-head h3 > i { font-family:Arial,sans-serif !important;font-style:normal;font-size:13px; }.x360-summary-grid > :nth-child(2) .x360-summary-panel-head h3 > i:before { content:'▣'; }.x360-summary-grid > :nth-child(3) .x360-summary-panel-head h3 > i:before { content:'$'; }.x360-summary-grid > :nth-child(5) .x360-summary-panel-head h3 > i:before { content:'!'; }
        #x360AlertasCliente .x360-summary-alert { align-items:center;min-height:52px;margin-top:8px;padding:10px;border:1px solid transparent;font-size:11px; }.x360-alert-symbol { display:inline-flex;align-items:center;justify-content:center;flex:none;width:27px;height:27px;border-radius:50%;font-family:FontAwesome !important;font-size:14px;font-style:normal;line-height:1; }.x360-summary-alert strong { color:inherit;font-size:11px; }.x360-summary-alert span { font-size:10px;line-height:1.35; }.x360-summary-alert a { margin-left:auto;flex:none;color:inherit;font-size:10px;font-weight:bold;text-decoration:none;white-space:nowrap; }.x360-summary-alert-warning { border-color:#ffd9d5 !important; }.x360-summary-alert-warning .x360-alert-symbol { background:#ffe1de;color:#e44742; }.x360-summary-alert-info { border-color:#dce6ff !important; }.x360-summary-alert-info .x360-alert-symbol { background:#e2ebff;color:#2458dc; }.x360-summary-alert-success { color:#168353;background:#e8f8ef;border-color:#ccefdc !important; }.x360-summary-alert-success .x360-alert-symbol { background:#d3f3e1;color:#128354; }.x360.x360-view-datos #x360ResumenCliente,.x360.x360-view-gestiones #x360ResumenCliente,.x360.x360-view-seccion #x360ResumenCliente { display:none !important; }
        /* El panel de resumen no forma parte de Datos generales ni Gestiones. */
        #x360AlertasCliente .x360-summary-alert { cursor:pointer; }
        .x360.x360-view-datos .x360-summary-board,.x360.x360-view-gestiones .x360-summary-board,.x360.x360-view-seccion .x360-summary-board { display:none !important; }
        /* Símbolos independientes de Font Awesome para evitar glifos incompletos. */
        #x360AlertasCliente .x360-alert-symbol { font-family:Arial,sans-serif !important;font-weight:bold;font-size:0 !important; }
        #x360AlertasCliente .x360-alert-symbol:before { display:block;font-size:15px;line-height:27px; }
        #x360AlertasCliente .x360-alert-symbol.fa-money:before { content:'$'; }
        #x360AlertasCliente .x360-alert-symbol.fa-clock-o:before { content:'◷'; }
        #x360AlertasCliente .x360-alert-symbol.fa-refresh:before { content:'↻'; }
        #x360AlertasCliente .x360-alert-symbol.fa-file-text-o:before { content:'▤'; }
        #x360AlertasCliente .x360-alert-symbol.fa-check:before { content:'✓'; }
        #x360ServiciosTramitesCliente { display:none;margin:0 0 18px; }
        /* Resumen: cuatro paneles alineados en una cuadrícula de dos columnas. */
        .x360-summary-grid { grid-template-columns:repeat(2,minmax(0,1fr));gap:12px;align-items:stretch; }
        .x360-summary-grid > :nth-child(4) { order:1; }
        .x360-summary-grid > :nth-child(2) { order:2; }
        .x360-summary-grid > :nth-child(5) { order:3; }
        .x360-summary-grid > :nth-child(3) { order:4; }
        .x360-summary-grid > .x360-summary-panel { height:100%;box-sizing:border-box; }
        @media(max-width:680px) { .x360-summary-grid { grid-template-columns:1fr; } }
        /* El detalle completo es exclusivo de la pestaña Servicios y trámites. */
        .x360 #x360ServiciosTramitesCliente { display:none !important; }
        .x360.x360-view-servicios #x360ServiciosTramitesCliente { display:block !important; }
        .x360-services-view { display:none !important;background:#fff;border:1px solid #dfe7fb;border-radius:12px;box-shadow:0 8px 22px rgba(27,55,121,.06);overflow:visible; }
        .x360.x360-view-servicios .x360-services-view { display:block !important; }
        .x360-quotes-view { display:none !important;margin:0 0 18px;background:#fff;border:1px solid #dfe7fb;border-radius:12px;box-shadow:0 8px 22px rgba(27,55,121,.06);overflow:visible; }
        .x360.x360-view-cotizaciones .x360-quotes-view { display:block !important; }
        .x360-payments-view { display:none !important;margin:0 0 18px;background:#fff;border:1px solid #dfe7fb;border-radius:12px;box-shadow:0 8px 22px rgba(27,55,121,.06);overflow:hidden; }
        .x360.x360-view-pagos .x360-payments-view { display:block !important; }
        .x360-payments-head { display:flex;justify-content:space-between;align-items:flex-start;gap:16px;padding:19px 21px 15px;border-bottom:1px solid #e9eef9;background:linear-gradient(110deg,#fff 0%,#f4f7ff 100%); }
        .x360-payments-head h3 { margin:0;color:#102b73;font-size:19px; }.x360-payments-head p { margin:5px 0 0;color:#677ba6;font-size:12px; }.x360-payments-count { padding:7px 10px;border-radius:999px;background:#e8efff;color:#174fe4;font-size:11px;font-weight:bold;white-space:nowrap; }.x360-payments-title-icon { display:inline-flex;align-items:center;justify-content:center;width:30px;height:30px;margin-right:8px;border-radius:8px;background:#e8efff;color:#174fe4;font-family:Arial,sans-serif;font-size:17px;font-weight:bold;line-height:1;vertical-align:middle; }
        .x360-payments-summary { display:grid;grid-template-columns:1.2fr 1fr 1fr;gap:12px;padding:17px 21px; }.x360-payment-summary-card { position:relative;min-height:96px;padding:16px 18px;border:1px solid #dfe7fb;border-left:4px solid #1a5be8;border-radius:10px;background:#fff; }.x360-payment-summary-card:nth-child(2) { border-left-color:#13a878;background:#fbfffd; }.x360-payment-summary-card:nth-child(3) { border-left-color:#e49000;background:#fffdf8; }.x360-payment-summary-card small { display:block;color:#6076a4;font-size:10px;font-weight:bold;letter-spacing:.06em;text-transform:uppercase; }.x360-payment-summary-card strong { display:block;margin-top:13px;color:#102b73;font-size:23px;line-height:1.15; }.x360-payment-icon { position:absolute;right:16px;top:15px;width:36px;height:36px;border-radius:10px;display:flex;align-items:center;justify-content:center;background:#e7efff;color:#1855dc; }.x360-payment-icon svg { width:19px;height:19px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }.x360-payment-summary-card:nth-child(2) .x360-payment-icon { background:#dcf7ed;color:#0a9b6b; }.x360-payment-summary-card:nth-child(3) .x360-payment-icon { background:#fff0d4;color:#d78000; }
        .x360-payment-documents { padding:0 21px 16px;overflow-x:auto; }.x360-payment-row { display:grid;grid-template-columns:.8fr 1fr 1fr 1.15fr 1.15fr .7fr;gap:12px;align-items:center;min-width:850px;padding:13px 9px;border-bottom:1px solid #edf1fa;color:#415b93;font-size:12px; }.x360-payment-row-head { padding-top:12px;color:#6478aa;text-transform:uppercase;font-size:10px;font-weight:bold;letter-spacing:.04em; }.x360-payment-row strong { color:#102b73; }.x360-payment-money { color:#00895d;font-weight:bold; }.x360-payment-state { display:inline-flex;width:max-content;padding:5px 8px;border-radius:999px;background:#e8efff;color:#164fe3;font-size:10px;font-weight:bold; }.x360-payment-overdue { color:#d97400;font-weight:bold; }.x360-payment-empty { padding:35px;color:#7685a5;text-align:center;font-size:13px; }
        .x360-quotes-head { display:flex;justify-content:space-between;align-items:center;gap:16px;padding:16px 21px 14px;border-bottom:1px solid #e9eef9;background:linear-gradient(110deg,#fff 0%,#f7f9ff 100%);border-radius:12px 12px 0 0; }
        .x360-quotes-title-wrap { display:flex;align-items:center;gap:12px; }
        .x360-quotes-title-icon { display:inline-flex;align-items:center;justify-content:center;width:36px;height:36px;border-radius:9px;background:#e8efff;color:#174fe4;flex:none; }
        .x360-quotes-title-icon svg { width:18px;height:18px;fill:none;stroke:currentColor;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round; }
        .x360-quotes-head h3 { margin:0;color:#102b73;font-size:18px;line-height:1.2; }.x360-quotes-head p { margin:4px 0 0;color:#677ba6;font-size:12px; }
        .x360-quotes-count { padding:6px 11px;border-radius:999px;background:#e8efff;color:#174fe4;font-size:11px;font-weight:bold;white-space:nowrap; }
        .x360-quotes-table { padding:0 21px 14px;overflow-x:auto; }
        .x360-quotes-row { display:grid;grid-template-columns:.85fr .95fr 1.8fr .85fr .8fr .9fr .9fr .85fr .95fr;gap:12px;align-items:center;min-width:960px;padding:12px 10px;border-bottom:1px solid #edf1fa;color:#415b93;font-size:12px;transition:background-color .15s ease; }
        .x360-quotes-row:not(.x360-quotes-row-head):nth-child(even) { background:#fafcff; }
        .x360-quotes-row:not(.x360-quotes-row-head):hover { background:#f3f7ff; }
        .x360-quotes-row:last-of-type { border-bottom:0; }
        .x360-quotes-row-head { padding:12px 10px 10px;color:#6478aa;text-transform:uppercase;font-size:10px;font-weight:bold;letter-spacing:.04em;background:transparent; }
        .x360-quotes-row-head .x360-quotes-col-right { text-align:right; }
        .x360-quotes-row strong { color:#102b73; }
        .x360-quote-num { font-weight:700;color:#102b73;letter-spacing:.01em;white-space:nowrap; }
        .x360-quote-line { display:inline-flex;width:max-content;max-width:100%;padding:3px 8px;border-radius:6px;background:#f1f5fe;color:#35538d;font-size:11px;font-weight:600; }
        .x360-quote-service { font-weight:600;color:#17347d;white-space:normal;word-break:break-word;line-height:1.35; }
        .x360-quote-period { color:#4a6091;white-space:nowrap; }
        .x360-quote-type { display:inline-flex;width:max-content;padding:4px 8px;border-radius:999px;background:#eef3ff;color:#2452c9;font-size:10px;font-weight:bold;white-space:nowrap; }
        .x360-quote-date { display:inline-flex;align-items:center;gap:5px;color:#536995;white-space:nowrap; }
        .x360-quote-date svg { width:13px;height:13px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round;color:#7a90bd;flex:none; }
        .x360-quote-money { text-align:right;color:#0f8a5a;font-weight:700;font-variant-numeric:tabular-nums;white-space:nowrap; }
        .x360-quote-state { display:inline-flex;width:max-content;padding:4px 9px;border-radius:999px;background:#e8efff;color:#164fe3;font-size:10px;font-weight:bold;white-space:nowrap; }
        .x360-quote-approval { display:inline-flex;width:max-content;padding:4px 9px;border-radius:999px;background:#f1f5f9;color:#475569;font-size:10px;font-weight:600;white-space:nowrap; }
        .x360-quotes-empty { display:flex;flex-direction:column;align-items:center;justify-content:center;gap:8px;padding:44px 24px;color:#475569;text-align:center;font-size:14px;font-weight:600; }
        .x360-quotes-empty::before { content:"";width:44px;height:44px;border-radius:12px;background-color:#94a3b8;-webkit-mask:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='black' stroke-width='1.75' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z'/%3E%3Cpolyline points='14 2 14 8 20 8'/%3E%3Ccircle cx='11.5' cy='14.5' r='2.5'/%3E%3Cpath d='M13.25 16.25 15 18'/%3E%3C/svg%3E") center/24px 24px no-repeat;mask:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='black' stroke-width='1.75' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z'/%3E%3Cpolyline points='14 2 14 8 20 8'/%3E%3Ccircle cx='11.5' cy='14.5' r='2.5'/%3E%3Cpath d='M13.25 16.25 15 18'/%3E%3C/svg%3E") center/24px 24px no-repeat;margin-bottom:4px; }
        .x360-quotes-empty::after { content:"Las cotizaciones asociadas a este cliente aparecerán aquí cuando existan.";font-size:12px;font-weight:400;color:#7685a5;max-width:420px;line-height:1.45; }
        .x360-services-head { display:flex;justify-content:space-between;align-items:flex-start;gap:16px;padding:19px 21px 15px;border-bottom:1px solid #e9eef9;background:linear-gradient(110deg,#fff 0%,#f4f7ff 100%); }
        .x360-services-head h3 { margin:0;color:#102b73;font-size:19px; }.x360-services-head p { margin:5px 0 0;color:#677ba6;font-size:12px; }
        .x360-services-title-icon { display:inline-flex;align-items:center;justify-content:center;width:30px;height:30px;margin-right:8px;border-radius:8px;background:#e8efff;color:#174fe4;font-size:16px;line-height:1;vertical-align:middle; }
        .x360-services-count { padding:7px 10px;border-radius:999px;background:#e8efff;color:#174fe4;font-size:11px;font-weight:bold;white-space:nowrap; }
        .x360-services-toolbar { display:flex;align-items:center;gap:8px;padding:12px 21px;border-bottom:1px solid #edf1fa;overflow:auto; }.x360-services-filter { border:1px solid #d6e1fa;border-radius:999px;background:#fff;color:#35538d;padding:6px 10px;font-size:11px;font-weight:bold;cursor:pointer;white-space:nowrap; }.x360-services-filter:hover,.x360-services-filter.is-active { background:#174fe4;border-color:#174fe4;color:#fff; }
        .x360-services-table { padding:0 21px 12px;overflow-x:auto; }.x360-services-row { display:grid;grid-template-columns:.9fr 1.65fr .9fr .85fr .85fr 1.15fr .8fr .8fr 1fr 1fr .9fr;gap:11px;align-items:center;min-width:1320px;padding:13px 7px;border-bottom:1px solid #edf1fa;color:#415b93;font-size:12px; }.x360-services-row[hidden] { display:none !important; }.x360-services-row:last-of-type { border-bottom:0; }.x360-services-row-head { padding:12px 7px 9px;color:#6a7ead;font-size:10px;font-weight:bold;text-transform:uppercase;letter-spacing:.04em; }.x360-services-row strong { color:#17347d;font-size:13px; }.x360-service-line-detail { display:inline-flex;align-items:center;gap:6px;font-weight:bold;color:#35538d; }.x360-service-line-detail i { color:#1b55df; }.x360-service-kind { display:inline-flex;width:max-content;padding:4px 7px;border-radius:999px;background:#e9efff;color:#2452c9;font-size:10px;font-weight:bold; }.x360-services-date { white-space:nowrap;color:#536995; }.x360-services-money { color:#0f8a5a;font-weight:bold;white-space:nowrap; }.x360-service-result { display:inline-flex;width:max-content;max-width:120px;overflow:hidden;text-overflow:ellipsis;padding:4px 7px;border-radius:999px;background:#e9f8ef;color:#168353;font-size:10px;font-weight:bold;white-space:nowrap; }.x360-services-empty { padding:35px;color:#7685a5;text-align:center;font-size:13px; }
        #x360ServiciosTramitesCliente .x360-services-filter { display:inline-flex !important;align-items:center;justify-content:center;background:#2864e8 !important;border-color:#2864e8 !important;color:#fff !important;box-shadow:none !important;text-decoration:none !important; }.x360-services-filter:hover,#x360ServiciosTramitesCliente .x360-services-filter.is-active { background:#164fe3 !important;border-color:#164fe3 !important;color:#fff !important;box-shadow:0 4px 10px rgba(22,79,227,.22) !important; }
        @media(max-width:760px) { .x360-services-head { padding:15px; }.x360-services-table { padding:0 15px 10px; }.x360-services-toolbar { padding:10px 15px; } }
        /* Refinamiento visual Servicios y trámites (solo presentación). */
        .x360-services-head { align-items:center;padding:16px 21px 14px;background:#fff;border-radius:12px 12px 0 0; }
        .x360-services-title-wrap { display:flex;align-items:center;gap:12px; }
        .x360-services-head h3 { font-size:18px;line-height:1.2; }
        .x360-services-title-icon { margin-right:0;width:36px;height:36px;border-radius:9px;flex:none; }
        .x360-services-title-icon svg { width:18px;height:18px;fill:none;stroke:currentColor;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round; }
        .x360-services-toolbar { padding:10px 21px;gap:0; }
        .x360-services-view .x360-services-toolbar { display:inline-flex;margin:10px 21px;padding:3px;gap:2px;border:1px solid #dbe4fa;border-radius:9px;background:#f4f7ff;overflow:visible; }
        .x360-services-view .x360-services-filter { background:transparent !important;border:0 !important;border-radius:7px !important;color:#40528f !important;padding:6px 14px !important;font-size:12px !important;font-weight:600 !important;box-shadow:none !important;transition:background .15s ease,color .15s ease; }
        .x360-services-view .x360-services-filter:hover { background:#e6edff !important;color:#10237d !important;box-shadow:none !important; }
        .x360-services-view .x360-services-filter:focus-visible { outline:2px solid #1237e8;outline-offset:1px; }
        .x360-services-view .x360-services-filter.is-active,.x360-services-view .x360-services-filter.is-active:hover { background:#fff !important;color:#1237e8 !important;font-weight:700 !important;box-shadow:0 1px 3px rgba(18,55,232,.18) !important; }
        .x360-services-table { padding:0 16px 16px;overflow-x:auto; }
        .x360-services-row { grid-template-columns:.95fr .72fr 1.9fr .95fr 1.05fr 1.4fr .95fr .85fr .75fr .75fr 1.08fr .75fr .75fr .85fr 1fr;min-width:1840px;padding:13px 10px;gap:12px;border-bottom:1px solid #eef2fb;transition:background .15s ease; }
        .x360-services-row:not(.x360-services-row-head):hover { background:#f6f9ff; }
        .x360-services-row-head { font-size:10.5px;font-weight:700;color:#3b5284;background:#f4f7ff;border-top:1px solid #e2e8f5;border-bottom:1px solid #d5e0f5;border-radius:8px 8px 0 0;margin-top:10px;padding:11px 10px;letter-spacing:.04em; }
        .x360-service-line-detail { font-size:11px;font-weight:700;color:#53649c;letter-spacing:.04em;text-transform:uppercase; }
        .x360-service-name { font-size:13px;font-weight:700;line-height:1.38;overflow-wrap:break-word;word-break:normal;hyphens:manual;color:#10237d; }
        .x360-service-area, .x360-stage-prefix, .x360-area-filter-dot { --area-accent:#2563c9; --area-soft:#e8f1ff; --area-border:#bfd4fa; }
        .is-area-comercial { --area-accent:#2563c9; --area-soft:#e8f1ff; --area-border:#bfd4fa; }
        .is-area-servicio-cliente { --area-accent:#15847e; --area-soft:#ddf4f1; --area-border:#a8e1da; }
        .is-area-analisis { --area-accent:#7551bc; --area-soft:#eee8fb; --area-border:#d3c3f4; }
        .is-area-contable { --area-accent:#cc6d18; --area-soft:#fff0de; --area-border:#f7d0a3; }
        .is-area-administrativo { --area-accent:#485bb4; --area-soft:#e9ecfb; --area-border:#c4ccf3; }
        .is-area-legal { --area-accent:#b77a13; --area-soft:#fff2d6; --area-border:#f3d89b; }
        .is-area-cobranza { --area-accent:#168254; --area-soft:#def4e9; --area-border:#ade2c8; }
        .is-area-empresa { --area-accent:#4b6986; --area-soft:#e8f0f7; --area-border:#c3d4e4; }
        .x360-service-area { display:inline-flex;width:max-content;max-width:100%;align-items:center;gap:6px;padding:4px 10px;border-radius:999px;background:var(--area-soft);color:var(--area-accent);border:1px solid var(--area-border);font-size:11px;font-weight:700;line-height:1.2;white-space:nowrap; }
        .x360-area-dot { width:7px;height:7px;border-radius:50%;background:var(--area-accent);flex:none; }
        .x360-area-filter-dot { display:none;width:9px;height:9px;border-radius:50%;background:var(--area-accent);vertical-align:middle;margin-left:5px;box-shadow:0 0 0 2px var(--area-soft); }
        .x360-area-filter-dot.is-visible { display:inline-block; }
        .x360-service-stage { font-size:12px;color:#334155;line-height:1.35; }
        .x360-stage-wrap { display:inline-flex;flex-wrap:wrap;align-items:center;gap:4px 6px; }
        .x360-stage-prefix { display:inline-flex;align-items:center;padding:1px 7px;border-radius:6px;background:var(--area-soft);color:var(--area-accent);font-size:11px;font-weight:700;line-height:1.35; }
        .x360-stage-detail { font-size:12px;font-weight:600;color:#1e293b; }
        .x360-srv-filters { position:relative;z-index:20;padding:14px 16px;background:#f8faff;border-top:1px solid #e8eefb;border-bottom:1px solid #e8eefb;display:grid;gap:12px;overflow:visible; }
        .x360-srv-filters-grid { display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px;align-items:end; }
        .x360-srv-filters .x360-docs-filter-field { min-width:0; }
        .x360-srv-filters .x360-docs-filter-input { width:100% !important;max-width:100% !important;min-width:0;height:38px;padding:6px 10px;box-sizing:border-box; }
        .x360-srv-filter-actions { display:flex;gap:8px;align-items:center;justify-content:flex-end; }
        .x360-srv-btn { height:36px;padding:0 16px;border-radius:8px;border:1px solid #cbd5e1;background:#fff;color:#334155;font-size:12.5px;font-weight:700;cursor:pointer; }
        .x360-srv-btn.primary { background:#2864e8;border-color:#2864e8;color:#fff; }
        .x360-srv-btn:hover { filter:brightness(.96); }
        @media(max-width:1024px) { .x360-srv-filters-grid { grid-template-columns:repeat(2,minmax(0,1fr)); } }
        @media(max-width:600px) { .x360-srv-filters-grid { grid-template-columns:1fr; } }
        .x360-period { display:inline-flex;flex-direction:column;gap:1px;line-height:1.25; }
        .x360-period-main { font-size:12.5px;font-weight:700;color:#17347d; }
        .x360-period-year { font-size:11px;color:#64748b; }
        .x360-period-year.is-solo { font-size:12.5px;font-weight:700;color:#17347d; }
        .x360-period-empty { color:#94a3b8;font-size:11.5px; }
        .x360-service-kind { background:#eef2ff;color:#3340a8;border:1px solid #dbe3ff;font-weight:600;letter-spacing:.02em; }
        .x360-services-money { text-align:right;font-variant-numeric:tabular-nums;justify-self:end; }
        .x360-services-row-head > span:nth-child(10),.x360-services-row-head > span:nth-child(12),.x360-services-row-head > span:nth-child(13) { text-align:right;justify-self:end; }
        .x360-services-balance { color:#0f8a5a; }
        .x360-services-balance.is-due { color:#b45309; }
        .x360-services-date { display:inline-flex;align-items:center;gap:6px; }
        .x360-services-date svg { width:13px;height:13px;flex:none;fill:none;stroke:#64748b;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .x360-service-result { font-family:Consolas,'Courier New',monospace;font-size:11px;background:#f1f5f9;color:#334155;border:1px solid #e2e8f0;border-radius:6px;padding:3px 8px; }
        .x360-service-status { display:inline-flex;width:max-content;align-items:center;padding:3px 9px;border-radius:999px;font-size:10.5px;font-weight:700;letter-spacing:.03em;text-transform:uppercase;border:1px solid transparent; }
        .x360-service-status.is-info { background:#e8f1ff;color:#2563c9;border-color:#bfd4fa; }
        .x360-service-status.is-returned { background:#fff0de;color:#cc6d18;border-color:#f7d0a3; }
        .x360-service-status.is-pending { background:#fff2d6;color:#b77a13;border-color:#f3d89b; }
        .x360-service-status.is-ok { background:#dcfce7;color:#166534;border-color:#86efac; }
        .x360-service-status.is-danger { background:#fee2e2;color:#991b1b;border-color:#fca5a5; }
        .x360-service-status.is-neutral { background:#f1f5f9;color:#475569;border-color:#cbd5e1; }
        .x360-service-baja { display:inline-flex !important;align-items:center;gap:6px;white-space:nowrap;border-radius:7px;text-decoration:none; }
        .x360-service-baja svg { width:14px;height:14px;flex:none;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .x360-service-baja:hover { border-color:#dc2626 !important;color:#b91c1c !important; }
        .x360-service-baja:focus-visible { outline:2px solid #1237e8;outline-offset:2px; }
        .x360-service-baja[disabled],.x360-service-baja.aspNetDisabled { opacity:.5;cursor:not-allowed; }
        /* Refinamiento visual Pagos y cobranzas (solo presentación). */
        .x360-payments-head { align-items:center;padding:16px 21px 14px;background:#fff; }
        .x360-payments-title-wrap { display:flex;align-items:center;gap:12px; }
        .x360-payments-head h3 { font-size:18px;line-height:1.2; }
        .x360-payments-title-icon { margin-right:0;width:36px;height:36px;border-radius:9px;flex:none; }
        .x360-payments-title-icon svg { width:18px;height:18px;fill:none;stroke:currentColor;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round; }
        .x360-payments-summary { gap:14px;padding:16px 21px; }
        .x360-payment-summary-card { min-height:88px;padding:14px 18px;display:flex;flex-direction:column;justify-content:center;box-shadow:none; }
        .x360-payment-summary-card small { font-size:10.5px; }
        .x360-payment-summary-card strong { margin-top:8px;font-size:22px;padding-right:46px;overflow-wrap:anywhere;line-height:1.2; }
        .x360-payment-summary-card:first-child strong { font-size:17px; }
        .x360-payment-documents { padding:0 21px 18px; }
        .x360-payment-row { grid-template-columns:.8fr 1.1fr 1.1fr 1.1fr 1.1fr .8fr;min-width:880px;padding:12px 10px;font-size:12.5px; }
        .x360-payment-row:not(.x360-payment-row-head):nth-of-type(even) { background:#fbfcff; }
        .x360-payment-row:not(.x360-payment-row-head):hover { background:#f2f6ff; }
        .x360-payment-row-head { padding:10px;font-size:10.5px;border-bottom:1px solid #dbe3f8; }
        .x360-payment-row-head > span:nth-child(4) { text-align:right;justify-self:end; }
        .x360-payment-doc { font-variant-numeric:tabular-nums; }
        .x360-payment-date { color:#40528f;white-space:nowrap; }
        .x360-payment-money { text-align:right;justify-self:end;font-variant-numeric:tabular-nums;font-weight:700; }
        .x360-payment-state { padding:4px 10px;font-size:10.5px;letter-spacing:.03em;text-transform:uppercase;border:1px solid transparent; }
        .x360-payment-state.is-pending { background:#fef3c7;color:#92400e;border-color:#fcd34d; }
        .x360-payment-state.is-partial { background:#e0f2fe;color:#075985;border-color:#7dd3fc; }
        .x360-payment-state.is-paid { background:#dcfce7;color:#166534;border-color:#86efac; }
        .x360-payment-state.is-overdue { background:#fee2e2;color:#991b1b;border-color:#fca5a5; }
        .x360-payment-state.is-neutral { background:#f1f5f9;color:#475569;border-color:#cbd5e1; }
        .x360-payment-overdue { display:inline-flex;align-items:center;gap:5px;font-variant-numeric:tabular-nums; }
        .x360-payment-overdue svg { width:13px;height:13px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .x360-payment-overdue.is-late { color:#b45309;font-weight:700; }
        .x360-payment-overdue.is-none { color:#64748b;font-weight:500; }
        .x360-payment-empty { display:block;padding:32px 20px;color:#64748b;text-align:center;font-size:13px; }
        .x360-payment-empty.x360-payment-error { color:#991b1b;background:#fef2f2;border:1px solid #fecaca;border-radius:8px;margin-top:8px; }
        /* Refinamiento visual Últimas conversaciones (Resumen). */
        #x360GestionesCliente { height:auto !important;align-self:start; }
        #x360GestionesCliente .x360-summary-panel-head { margin-bottom:6px;padding-bottom:10px;border-bottom:1px solid #e8eefb; }
        .x360-conv-count { display:inline-flex;align-items:center;padding:2px 8px;border-radius:999px;background:#eef2ff;color:#1739ae;font-size:11px;font-weight:700;margin-left:6px; }
        .x360-conv-history-link { font-size:12px;font-weight:600;color:#1237e8;text-decoration:none;white-space:nowrap; }
        .x360-conv-history-link:hover { text-decoration:underline; }
        .x360-conv-list { display:grid; }
        .x360-conv-item { padding:10px 4px;border-bottom:1px solid #edf1fa;transition:background .15s ease; }
        .x360-conv-item:last-child { border-bottom:0; }
        .x360-conv-item:hover { background:#f8faff; }
        .x360-conv-top { display:flex;align-items:flex-start;gap:10px; }
        .x360-conv-icon { width:28px;height:28px;border-radius:8px;background:#eef2ff;color:#174fe4;display:inline-flex;align-items:center;justify-content:center;flex:none;margin-top:1px; }
        .x360-conv-icon svg { width:14px;height:14px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .x360-conv-body { min-width:0;flex:1;display:grid;gap:3px; }
        .x360-conv-title-row { display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap; }
        .x360-conv-title-row strong { font-size:12.5px;color:#10237d;line-height:1.3; }
        .x360-conv-badge { display:inline-flex;align-items:center;padding:2px 7px;border-radius:999px;font-size:10px;font-weight:700;text-transform:uppercase;letter-spacing:.02em;border:1px solid transparent;white-space:nowrap; }
        .x360-conv-badge.is-ok { background:#dcfce7;color:#166534;border-color:#86efac; }
        .x360-conv-badge.is-pending { background:#fef3c7;color:#92400e;border-color:#fcd34d; }
        .x360-conv-badge.is-neutral { background:#f1f5f9;color:#475569;border-color:#cbd5e1; }
        .x360-conv-desc { margin:0;font-size:12px;color:#475569;line-height:1.35;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden; }
        .x360-conv-meta { font-size:11px;color:#64748b;line-height:1.3; }
        .x360-conv-empty { display:block;padding:18px 12px;text-align:center;color:#64748b;font-size:12.5px;background:#f8fafc;border:1px dashed #cbd5e1;border-radius:8px;margin-top:6px; }
        .x360-conv-empty.x360-conv-error { color:#991b1b;background:#fef2f2;border-color:#fecaca; }
        /* Modernización visual de controles — Registrar interacción */
        .x360 .x360-radio-group { display:flex;flex-direction:column;gap:8px; }
        .x360 .x360-radio-group label { display:inline-flex;align-items:center;gap:8px;margin:0;font-size:12px;font-weight:500;color:#1e3a8a;cursor:pointer;line-height:1.35; }
        .x360 .x360-radio-group input[type="radio"] { accent-color:#174fe4;width:16px;height:16px;margin:0;cursor:pointer;flex:none; }
        .x360 .x360-docs-checklist input[type="checkbox"] { accent-color:#174fe4;width:15px;height:15px;margin:0;cursor:pointer;flex:none; }
        .x360 .x360-editor-toolbar { display:flex;flex-wrap:wrap;align-items:center;gap:4px;padding:6px 8px;background:#f8faff !important;border-bottom:1px solid #dfe7fb !important; }
        .x360 .x360-editor-btn { display:inline-flex !important;align-items:center !important;justify-content:center !important;gap:4px !important;height:30px !important;min-width:30px !important;padding:0 8px !important;border:1px solid #dbe4f5 !important;border-radius:6px !important;background:#fff !important;color:#1e3a8a !important;font-size:12px !important;font-weight:700 !important;line-height:1 !important;box-shadow:none !important;cursor:pointer !important;transition:background-color .15s ease,color .15s ease,border-color .15s ease; }
        .x360 .x360-editor-btn:hover,.x360 .x360-editor-btn:focus-visible { background:#e8efff !important;color:#174fe4 !important;border-color:#93c5fd !important;outline:2px solid rgba(23,79,228,.2) !important;outline-offset:1px !important; }
        .x360 .x360-editor-btn.is-active { background:#dbeafe !important;color:#1d4ed8 !important;border-color:#3b82f6 !important;box-shadow:inset 0 0 0 1px rgba(59,130,246,.25) !important; }
        .x360 .x360-editor-btn:active { background:#dbe7ff !important; }
        .x360 .x360-editor-btn svg { width:15px !important;height:15px !important;min-width:15px !important;min-height:15px !important;display:block !important;fill:none !important;stroke:currentColor !important;stroke-width:2 !important;stroke-linecap:round !important;stroke-linejoin:round !important;flex:none !important; }
        .x360 .x360-template-bar .x360-btn-mini { height:34px !important;padding:0 12px !important;border-radius:8px !important;border:1px solid #cbd5e1 !important;background:#f8fafc !important;color:#1e3a8a !important;font-size:12px !important;font-weight:600 !important;box-shadow:none !important; }
        .x360 .x360-template-bar .x360-btn-mini:hover { background:#eef3ff !important;border-color:#93c5fd !important;color:#174fe4 !important; }
        .x360 .x360-file-wrap { position:relative;display:flex;align-items:center;gap:10px;flex-wrap:wrap;padding:8px 10px;border:1px dashed #cbd5e1;border-radius:8px;background:#f8fafc; }
        .x360 .x360-file-native { position:absolute;width:1px;height:1px;opacity:0;overflow:hidden;pointer-events:none; }
        .x360 .x360-file-trigger { display:inline-flex !important;align-items:center !important;gap:6px !important;height:30px !important;padding:0 12px !important;border:1px solid #cbd5e1 !important;border-radius:6px !important;background:#fff !important;color:#1e3a8a !important;font-size:12px !important;font-weight:600 !important;box-shadow:none !important;cursor:pointer !important; }
        .x360 .x360-file-trigger:hover { background:#eef3ff !important;border-color:#93c5fd !important;color:#174fe4 !important; }
        .x360 .x360-file-trigger svg { width:14px !important;height:14px !important;fill:none !important;stroke:currentColor !important;stroke-width:2 !important;stroke-linecap:round !important;stroke-linejoin:round !important; }
        .x360 .x360-file-name { font-size:12px;color:#64748b;word-break:break-word; }
        .x360 .x360-docs-picker { border:1px solid #dbe4f5 !important;border-radius:8px !important;background:#fbfdff !important;padding:6px !important; }
        .x360 .x360-docs-checklist label { display:flex !important;align-items:flex-start !important;gap:8px !important;padding:5px 7px !important;border-radius:6px !important;font-size:11.5px !important;line-height:1.35 !important;color:#1e3a8a !important;word-break:break-word !important;cursor:pointer !important; }
        .x360 .x360-docs-checklist label:hover { background:#eef3ff !important; }
        .x360 .x360-btn-primary { height:38px !important;border-radius:8px !important;background:#174fe4 !important;border:1px solid #174fe4 !important;color:#fff !important;font-size:13px !important;font-weight:600 !important;box-shadow:0 2px 6px rgba(23,79,228,.22) !important;cursor:pointer !important;transition:background-color .15s ease,box-shadow .15s ease; }
        .x360 .x360-btn-primary:hover,.x360 .x360-btn-primary:focus-visible { background:#123fc2 !important;border-color:#123fc2 !important;box-shadow:0 4px 10px rgba(23,79,228,.28) !important; }
        .x360 .x360-btn-primary:disabled { opacity:.6 !important;cursor:not-allowed !important; }
    </style>
    <script>
        var x360DetalleOrigen = null;
        function x360ToggleGrupoFecha(btn) {
            var grupo = btn && btn.closest ? btn.closest('.x360-date-group') : null;
            if (!grupo) return;
            var abierto = grupo.classList.toggle('is-open');
            btn.setAttribute('aria-expanded', abierto ? 'true' : 'false');
        }
        function mostrarAtencion(boton) {
            x360DetalleOrigen = boton;
            var tarjeta = boton.closest('.x360-timeline-content');
            var area = tarjeta ? tarjeta.querySelector('.x360-user-area') : null;
            document.getElementById('x360DetalleUsuario').textContent = boton.getAttribute('data-usuario') || 'No registrado';
            document.getElementById('x360DetalleFecha').textContent = boton.getAttribute('data-fecha') || '';
            document.getElementById('x360DetalleTipo').textContent = boton.getAttribute('data-tipo') || '';
            document.getElementById('x360DetalleEstado').textContent = boton.getAttribute('data-estado') || '';
            document.getElementById('x360DetalleNaturaleza').textContent = boton.getAttribute('data-naturaleza') || '';
            document.getElementById('x360DetalleContexto').textContent = boton.getAttribute('data-contexto') || 'Sin venta vinculada';
            document.getElementById('x360DetalleContacto').textContent = boton.getAttribute('data-contacto') || 'Sin contacto específico';
            var titulo = boton.getAttribute('data-titulo') || '';
            var lblTitulo = document.getElementById('x360DetalleTitulo');
            lblTitulo.textContent = titulo;
            lblTitulo.style.display = titulo ? 'block' : 'none';
            var mHtml = boton.getAttribute('data-tiene-html') === '1';
            var cDetalle = document.getElementById('x360DetalleComentario');
            var cOrigen = tarjeta ? tarjeta.querySelector('.x360-comment') : null;
            if (mHtml && cOrigen) {
                cDetalle.innerHTML = cOrigen.innerHTML;
            } else {
                cDetalle.textContent = boton.getAttribute('data-comentario') || '';
            }
            var acuerdos = boton.getAttribute('data-acuerdos') || '';
            var boxAcuerdos = document.getElementById('x360DetalleAcuerdosBox');
            document.getElementById('x360DetalleAcuerdos').textContent = acuerdos;
            boxAcuerdos.style.display = acuerdos ? 'block' : 'none';
            document.getElementById('x360DetalleArea').textContent = area ? area.textContent.replace('Área:', '').trim() : 'No registrada';
            var archivo = document.getElementById('x360DetalleArchivo'), contenedorArchivo = document.getElementById('x360DetalleArchivoContenedor'), ruta = boton.getAttribute('data-archivo-ruta');
            var docsLista = document.getElementById('x360DetalleDocsLista');
            docsLista.innerHTML = '';
            var chips = tarjeta ? tarjeta.querySelectorAll('.x360-doc-chip') : [];
            if (chips.length > 0) {
                contenedorArchivo.style.display = 'flex';
                archivo.style.display = 'none';
                for (var c = 0; c < chips.length; c++) {
                    var cl = chips[c].cloneNode(true);
                    cl.onclick = function (ev) { ev.preventDefault(); previsualizarDocumento(this); };
                    docsLista.appendChild(cl);
                }
            } else {
                archivo.style.display = ruta ? 'inline-flex' : 'none';
                contenedorArchivo.style.display = ruta ? 'flex' : 'none';
                archivo.href = ruta || '#';
                archivo.setAttribute('data-nombre', boton.getAttribute('data-archivo-nombre') || 'Documento');
                archivo.textContent = boton.getAttribute('data-archivo-nombre') || '';
                archivo.onclick = function (ev) { if (!ruta) return; ev.preventDefault(); previsualizarDocumento(this); };
            }
            var modal = document.getElementById('x360Modal');
            if (modal.parentNode !== document.body) document.body.appendChild(modal);
            var cerrar = modal.querySelector('.x360-modal-close');
            modal.className = 'x360-modal is-open';
            var bodyModal = modal.querySelector('.x360-modal-body');
            if (bodyModal) bodyModal.scrollTop = 0;
            if (cerrar) cerrar.focus();
        }
        function cerrarDetalleAtencion() {
            var modal = document.getElementById('x360Modal');
            if (!modal || !modal.classList.contains('is-open')) return;
            modal.className = 'x360-modal';
            if (x360DetalleOrigen) { x360DetalleOrigen.focus({ preventScroll: true }); x360DetalleOrigen = null; }
        }
        function alternarInformacionCliente() {
            var detalle = document.getElementById('x360ClientInfoDetails'), boton = document.getElementById('x360ClientInfoToggle');
            if (!detalle || !boton) return;
            var abierto = detalle.classList.toggle('is-open');
            boton.innerHTML = abierto ? '<i class="fa fa-chevron-up"></i> Ocultar información completa' : '<i class="fa fa-chevron-down"></i> Ver información completa del cliente';
            boton.setAttribute('aria-expanded', abierto ? 'true' : 'false');
        }
        function x360IrA(selector) {
            var destino = document.querySelector(selector);
            if (destino) destino.scrollIntoView({ behavior: 'smooth', block: 'start' });
        }
        function prepararClienteHub() {
            var details = document.getElementById('x360ClientInfoDetails'), head = document.querySelector('.x360-client-summary-head');
            if (!details || !head || document.getElementById('x360ClientCompact')) return;
            var original = details.querySelector('.x360-client');
            if (!original) return;
            var compact = original.cloneNode(true);
            compact.id = 'x360ClientCompact';
            compact.className += ' x360-client-compact';
            var ids = compact.querySelectorAll('[id]');
            for (var i = 0; i < ids.length; i++) ids[i].removeAttribute('id');
            head.parentNode.insertBefore(compact, details);
        }
        function actualizarGraficoFinanciero() {
            var grafico = document.getElementById('x360FinanceDonut');
            if (!grafico) return;
            var items = document.querySelectorAll('.x360-finance-value'), valores = [], total = 0;
            for (var i = 0; i < items.length; i++) { var texto = (items[i].textContent || '').replace(/[^0-9,.-]/g, ''), coma = texto.lastIndexOf(','), punto = texto.lastIndexOf('.'); if (coma > punto) texto = texto.replace(/\./g, '').replace(',', '.'); else texto = texto.replace(/,/g, ''); var n = parseFloat(texto) || 0; valores.push(n); total += n; }
            if (!total) { grafico.style.background = 'conic-gradient(#dfe7f8 0 100%)'; return; }
            var a = Math.round((valores[0] || 0) * 100 / total), b = Math.round((valores[1] || 0) * 100 / total);
            grafico.style.background = 'conic-gradient(#1237e8 0 ' + a + '%,#12a16f ' + a + '% ' + (a + b) + '%,#e6a318 ' + (a + b) + '% 100%)';
        }
        function actualizarGraficoResumen() {
            var grafico = document.getElementById('x360FinanceDonutResumen');
            if (!grafico) return;
            var items = grafico.parentNode.querySelectorAll('.x360-summary-finance-value'), valores = [], total = 0;
            for (var i = 0; i < items.length; i++) { var texto = (items[i].textContent || '').replace(/[^0-9,.-]/g, ''), coma = texto.lastIndexOf(','), punto = texto.lastIndexOf('.'); if (coma > punto) texto = texto.replace(/\./g, '').replace(',', '.'); else texto = texto.replace(/,/g, ''); var n = parseFloat(texto) || 0; valores.push(n); total += n; }
            if (!total) { grafico.style.background = 'conic-gradient(#dfe7f8 0 100%)'; return; }
            var a = Math.round((valores[0] || 0) * 100 / total), b = Math.round((valores[1] || 0) * 100 / total);
            grafico.style.background = 'conic-gradient(#1237e8 0 ' + a + '%,#12a16f ' + a + '% ' + (a + b) + '%,#e6a318 ' + (a + b) + '% 100%)';
        }
        function prepararResumenDashboard() {
            var board = document.getElementById('x360ResumenCliente');
            if (!board) return;
            var valores = board.querySelectorAll('[data-x360-value]');
            for (var i = 0; i < valores.length; i++) {
                var origen = document.querySelector('[id$="' + valores[i].getAttribute('data-x360-value') + '"]');
                valores[i].textContent = origen ? origen.textContent : '0';
            }
            var vacio = board.querySelector('.x360-summary-empty');
            if (vacio) vacio.style.display = board.querySelectorAll('.x360-management-row').length ? 'none' : 'block';
        }
        function abrirActividadCliente() { abrirGestionesCliente(); }
        function abrirServiciosCliente() {
            var serviciosTab = document.querySelector('[data-x360-section="servicios"]');
            if (serviciosTab) navegarSeccionCliente(serviciosTab, 'servicios');
        }
        function abrirGestionesCliente() {
            var gestionTab = document.querySelector('[data-x360-section="gestiones"]');
            if (gestionTab) navegarSeccionCliente(gestionTab, 'gestiones');
        }
        function abrirAlertaCliente(tipoGestion, destino, clienteId, vendedorId, vendedorNombre, mensaje, documentoId) {
            if (destino === 'informar-cobranza') {
                if (typeof window.abrirBandejaConMensaje === 'function') {
                    window.abrirBandejaConMensaje(vendedorId, vendedorNombre, mensaje);
                }
                return;
            }
            if (destino === 'agenda-todo') {
                window.location.href = '<%= ResolveUrl("~/GestionTributaria/gtToDo.aspx") %>';
                return;
            }
            if (destino === 'registro-pagos') {
                clienteId = parseInt(clienteId, 10) || <%= ClienteActualId %>;
                if (clienteId > 0) {
                    var url = '<%= ResolveUrl("~/GestionTributaria/Cobranza/RegistroPago.aspx") %>?idCli=' + encodeURIComponent(clienteId);
                    if (documentoId > 0) url += '&idDoc=' + encodeURIComponent(documentoId);
                    window.location.href = url;
                    return;
                }
            }
            seleccionarTipoGestion(tipoGestion);
        }
        var x360MotivosPorCanal = {
            WHATSAPP: ['SEGUIMIENTO_GENERAL', 'COBRANZA', 'SERVICIO_TRAMITE', 'CONSULTA_SOPORTE', 'ENTREGA_INFORMACION', 'DOCUMENTOS', 'OTRO'],
            LLAMADA: ['SEGUIMIENTO_GENERAL', 'COBRANZA', 'SERVICIO_TRAMITE', 'CONSULTA_SOPORTE', 'RECLAMO', 'OTRO'],
            REUNION: ['SEGUIMIENTO_GENERAL', 'SERVICIO_TRAMITE', 'ENTREGA_INFORMACION', 'RECLAMO', 'OTRO'],
            CORREO: ['SEGUIMIENTO_GENERAL', 'COBRANZA', 'SERVICIO_TRAMITE', 'CONSULTA_SOPORTE', 'ENTREGA_INFORMACION', 'DOCUMENTOS', 'RECLAMO', 'OTRO'],
            VISITA: ['SEGUIMIENTO_GENERAL', 'COBRANZA', 'SERVICIO_TRAMITE', 'ENTREGA_INFORMACION', 'DOCUMENTOS', 'RECLAMO', 'OTRO'],
            OTRO: ['SEGUIMIENTO_GENERAL', 'COBRANZA', 'SERVICIO_TRAMITE', 'CONSULTA_SOPORTE', 'ENTREGA_INFORMACION', 'DOCUMENTOS', 'RECLAMO', 'OTRO']
        };
        var x360PlantillasPorCanal = {
            WHATSAPP: ['devolucion', 'reclamo'],
            LLAMADA: ['llamada', 'devolucion', 'reclamo'],
            REUNION: ['reunion', 'devolucion', 'reclamo'],
            CORREO: ['devolucion', 'reclamo'],
            VISITA: ['reunion', 'devolucion', 'reclamo'],
            OTRO: ['llamada', 'reunion', 'devolucion', 'reclamo']
        };
        function x360FiltrarSelect(selectEl, permitidos, placeholderReset) {
            if (!selectEl) return false;
            var actual = selectEl.value;
            var cambio = false;
            for (var i = 0; i < selectEl.options.length; i++) {
                var opt = selectEl.options[i];
                if (!opt.value) { opt.hidden = false; opt.disabled = false; continue; }
                var ok = !permitidos || permitidos.indexOf(opt.value) >= 0;
                opt.hidden = !ok;
                opt.disabled = !ok;
            }
            if (actual && permitidos && permitidos.indexOf(actual) < 0) {
                selectEl.value = '';
                cambio = true;
            }
            return cambio;
        }
        function x360ActualizarOpcionesPorCanal(limpiarIncompatibles) {
            var canal = document.querySelector('[id$="ddlCanalInteraccion"]');
            var motivo = document.querySelector('[id$="ddlMotivoInteraccion"]');
            var plantilla = document.getElementById('x360PlantillaNota');
            var cVal = canal ? (canal.value || '').toUpperCase() : '';
            var permitidos = cVal && x360MotivosPorCanal[cVal] ? x360MotivosPorCanal[cVal] : null;
            var motivoReseteado = x360FiltrarSelect(motivo, permitidos);
            if (limpiarIncompatibles && motivoReseteado) {
                var txtMotOtro = document.querySelector('[id$="txtMotivoOtro"]');
                if (txtMotOtro) txtMotOtro.value = '';
            }
            var plantPermitidas = cVal && x360PlantillasPorCanal[cVal] ? x360PlantillasPorCanal[cVal] : null;
            x360FiltrarSelect(plantilla, plantPermitidas);
            x360ActualizarOtros(limpiarIncompatibles);
        }
        function seleccionarTipoGestion(tipo) {
            abrirGestionesCliente();
            setTimeout(function () {
                var canal = document.querySelector('[id$="ddlCanalInteraccion"]');
                var motivo = document.querySelector('[id$="ddlMotivoInteraccion"]');
                if (canal && tipo === 'Llamada de seguimiento') canal.value = 'LLAMADA';
                x360ActualizarOpcionesPorCanal(true);
                if (motivo) {
                    if (tipo === 'Llamada de seguimiento') motivo.value = 'SEGUIMIENTO_GENERAL';
                    else if (tipo === 'Seguimiento de cobranza') motivo.value = 'COBRANZA';
                    else if (tipo === 'Revisión de servicios activos') motivo.value = 'SERVICIO_TRAMITE';
                }
                x360ActualizarOtros(true);
                var titulo = document.querySelector('[id$="txtTituloInteraccion"]');
                if (titulo) titulo.focus();
            }, 80);
        }
        function x360ActualizarContexto() {
            var rbVenta = document.querySelector('input[name$="rblContextoInteraccion"][value="VENTA"]');
            var grupoVenta = document.getElementById('x360GrupoVenta');
            var ddlVenta = document.querySelector('[id$="ddlVentaInteraccion"]');
            var meta = document.getElementById('x360VentaMeta');
            var lblProceso = document.getElementById('x360VentaProceso');
            var lblServicio = document.getElementById('x360VentaServicio');
            var esVenta = rbVenta && rbVenta.checked;
            if (grupoVenta) grupoVenta.classList.toggle('x360-is-hidden', !esVenta);
            if (!esVenta || !ddlVenta || !ddlVenta.value) {
                if (meta) meta.classList.add('x360-is-hidden');
                return;
            }
            var opt = ddlVenta.options[ddlVenta.selectedIndex];
            var proceso = opt ? (opt.getAttribute('data-proceso') || 'Sin número de proceso') : '';
            var servicio = opt ? (opt.getAttribute('data-servicio') || 'Sin servicio') : '';
            if (lblProceso) lblProceso.textContent = proceso;
            if (lblServicio) lblServicio.textContent = servicio;
            if (meta) meta.classList.remove('x360-is-hidden');
        }
        function x360ActualizarOtros(limpiarOcultos) {
            var canal = document.querySelector('[id$="ddlCanalInteraccion"]');
            var grupoCanalOtro = document.getElementById('x360GrupoCanalOtro');
            var esCanalOtro = canal && canal.value === 'OTRO';
            if (grupoCanalOtro) grupoCanalOtro.classList.toggle('x360-is-hidden', !esCanalOtro);
            if (limpiarOcultos && !esCanalOtro) {
                var txtCanalOtro = document.querySelector('[id$="txtCanalOtro"]');
                if (txtCanalOtro) txtCanalOtro.value = '';
            }
            var motivo = document.querySelector('[id$="ddlMotivoInteraccion"]');
            var grupoMotivoOtro = document.getElementById('x360GrupoMotivoOtro');
            var esMotivoOtro = motivo && motivo.value === 'OTRO';
            if (grupoMotivoOtro) grupoMotivoOtro.classList.toggle('x360-is-hidden', !esMotivoOtro);
            if (limpiarOcultos && !esMotivoOtro) {
                var txtMotivoOtro = document.querySelector('[id$="txtMotivoOtro"]');
                if (txtMotivoOtro) txtMotivoOtro.value = '';
            }
            var estado = document.querySelector('[id$="ddlEstado"]');
            var reqAcuerdos = document.getElementById('x360AcuerdosReq');
            if (reqAcuerdos) reqAcuerdos.style.display = (estado && estado.value === 'EN_SEGUIMIENTO') ? 'inline' : 'none';
        }
        function x360ActualizarCorregirContexto() {
            var rbVenta = document.querySelector('input[name$="rblCorregirContexto"][value="VENTA"]');
            var grupoVenta = document.getElementById('x360CorregirGrupoVenta');
            var ddlVenta = document.querySelector('[id$="ddlCorregirVenta"]');
            var meta = document.getElementById('x360CorregirVentaMeta');
            var lblProceso = document.getElementById('x360CorregirVentaProceso');
            var lblServicio = document.getElementById('x360CorregirVentaServicio');
            var esVenta = rbVenta && rbVenta.checked;
            if (grupoVenta) grupoVenta.classList.toggle('x360-is-hidden', !esVenta);
            if (!esVenta || !ddlVenta || !ddlVenta.value) {
                if (meta) meta.classList.add('x360-is-hidden');
                return;
            }
            var opt = ddlVenta.options[ddlVenta.selectedIndex];
            if (lblProceso) lblProceso.textContent = opt ? (opt.getAttribute('data-proceso') || 'Sin número de proceso') : '';
            if (lblServicio) lblServicio.textContent = opt ? (opt.getAttribute('data-servicio') || 'Sin servicio') : '';
            if (meta) meta.classList.remove('x360-is-hidden');
        }
        function x360ActualizarCorregirPorCanal(limpiarIncompatibles) {
            var canal = document.querySelector('[id$="ddlCorregirCanal"]');
            var motivo = document.querySelector('[id$="ddlCorregirMotivo"]');
            var cVal = canal ? (canal.value || '').toUpperCase() : '';
            var permitidos = cVal && x360MotivosPorCanal[cVal] ? x360MotivosPorCanal[cVal] : null;
            var reseteado = x360FiltrarSelect(motivo, permitidos);
            if (limpiarIncompatibles && reseteado) {
                var txtMotOtro = document.querySelector('[id$="txtCorregirMotivoOtro"]');
                if (txtMotOtro) txtMotOtro.value = '';
            }
            x360ActualizarCorregirOtros(limpiarIncompatibles);
        }
        function x360ActualizarCorregirOtros(limpiarOcultos) {
            var canal = document.querySelector('[id$="ddlCorregirCanal"]');
            var gCanal = document.getElementById('x360CorregirGrupoCanalOtro');
            var esCanalOtro = canal && canal.value === 'OTRO';
            if (gCanal) gCanal.classList.toggle('x360-is-hidden', !esCanalOtro);
            if (limpiarOcultos && !esCanalOtro) {
                var txtCO = document.querySelector('[id$="txtCorregirCanalOtro"]');
                if (txtCO) txtCO.value = '';
            }
            var motivo = document.querySelector('[id$="ddlCorregirMotivo"]');
            var gMotivo = document.getElementById('x360CorregirGrupoMotivoOtro');
            var esMotivoOtro = motivo && motivo.value === 'OTRO';
            if (gMotivo) gMotivo.classList.toggle('x360-is-hidden', !esMotivoOtro);
            if (limpiarOcultos && !esMotivoOtro) {
                var txtMO = document.querySelector('[id$="txtCorregirMotivoOtro"]');
                if (txtMO) txtMO.value = '';
            }
        }
        function cerrarModalesEdicion() {
            var m1 = document.getElementById('x360CorregirModal');
            if (m1) m1.className = 'x360-modal';
            var m2 = document.getElementById('x360CambiosModal');
            if (m2) m2.className = 'x360-modal';
            var m3 = document.getElementById('x360TareaModal');
            if (m3) m3.className = 'x360-modal';
            var m4 = document.getElementById('x360PreferenciaModal');
            if (m4) m4.className = 'x360-modal';
            var m5 = document.getElementById('x360AlertaModal');
            if (m5) m5.className = 'x360-modal';
        }
        function x360ActualizarModoTarea() {
            var rbVincular = document.querySelector('input[name$="rblTareaModo"][value="VINCULAR"]');
            var esVincular = rbVincular && rbVincular.checked;
            var gNueva = document.getElementById('x360TareaGrupoNueva');
            var gVinc = document.getElementById('x360TareaGrupoVincular');
            if (gNueva) gNueva.classList.toggle('x360-is-hidden', esVincular);
            if (gVinc) gVinc.classList.toggle('x360-is-hidden', !esVincular);
            x360ValidarFechaTarea();
        }
        function x360ValidarFechaTarea() {
            var venc = document.querySelector('[id$="txtTareaVencimiento"]');
            var aviso = document.getElementById('x360TareaFechaAviso');
            if (!venc || !aviso || !venc.value) { if (aviso) aviso.classList.add('x360-is-hidden'); return; }
            var f = new Date(venc.value);
            aviso.classList.toggle('x360-is-hidden', isNaN(f.getTime()) || f.getTime() >= Date.now());
        }
        var x360EnviandoTarea = false;
        function x360PrepararTarea(boton) {
            if (x360EnviandoTarea) return false;
            x360EnviandoTarea = true;
            if (boton) { boton.value = 'Guardando tarea...'; boton.style.opacity = '0.75'; }
            return true;
        }
        var x360PlantillasNota = {
            llamada: '<h4>Objetivo de la llamada</h4><p><br /></p><h4>Puntos tratados</h4><ul><li></li></ul><h4>Compromisos del cliente / equipo</h4><p><br /></p>',
            reunion: '<h4>Participantes</h4><p><br /></p><h4>Temas revisados</h4><ul><li></li></ul><h4>Conclusiones</h4><p><br /></p>',
            devolucion: '<h4>Estado del trámite de devolución</h4><p><br /></p><table><thead><tr><th>Concepto</th><th>Detalle confirmado</th></tr></thead><tbody><tr><td>Observación</td><td></td></tr><tr><td>Pendiente</td><td></td></tr></tbody></table>',
            reclamo: '<h4>Motivo del reclamo</h4><p><br /></p><h4>Hechos confirmados</h4><ul><li></li></ul><h4>Respuesta / siguiente paso</h4><p><br /></p>'
        };
        function x360LimpiarHtmlCliente(html) {
            var tmp = document.createElement('div');
            tmp.innerHTML = (html || '').replace(/<!--[\s\S]*?-->/g, '');
            var malas = tmp.querySelectorAll('script,style,iframe,object,embed,svg,img,form,input,button,select,textarea,link,meta,base');
            for (var i = 0; i < malas.length; i++) malas[i].parentNode.removeChild(malas[i]);
            var permitidas = { P:1, BR:1, H3:1, H4:1, STRONG:1, B:1, EM:1, I:1, U:1, UL:1, OL:1, LI:1, TABLE:1, THEAD:1, TBODY:1, TR:1, TH:1, TD:1 };
            function limpiarNodo(nodo) {
                var hijos = Array.prototype.slice.call(nodo.childNodes);
                for (var j = 0; j < hijos.length; j++) {
                    var h = hijos[j];
                    if (h.nodeType !== 1) continue;
                    var tag = h.tagName.toUpperCase();
                    if (tag === 'H1' || tag === 'H2') tag = 'H3';
                    else if (tag === 'H5' || tag === 'H6') tag = 'H4';
                    else if (tag === 'DIV') tag = 'P';
                    limpiarNodo(h);
                    if (tag !== h.tagName.toUpperCase() && permitidas[tag]) {
                        var nuevo = document.createElement(tag);
                        while (h.firstChild) nuevo.appendChild(h.firstChild);
                        h.parentNode.replaceChild(nuevo, h);
                    } else if (!permitidas[tag]) {
                        while (h.firstChild) h.parentNode.insertBefore(h.firstChild, h);
                        h.parentNode.removeChild(h);
                    } else {
                        var attrs = Array.prototype.slice.call(h.attributes);
                        for (var k = 0; k < attrs.length; k++) {
                            var n = attrs[k].name.toLowerCase();
                            if ((tag === 'TD' || tag === 'TH') && (n === 'colspan' || n === 'rowspan')) continue;
                            h.removeAttribute(attrs[k].name);
                        }
                    }
                }
            }
            limpiarNodo(tmp);
            return tmp.innerHTML;
        }
        function x360SincronizarEditor(editorId, hiddenId, textId, counterId) {
            var ed = document.getElementById(editorId);
            var hf = document.getElementById(hiddenId);
            var txt = document.getElementById(textId);
            var cnt = document.getElementById(counterId);
            if (!ed || !hf || !txt) return;
            var html = ed.innerHTML.trim();
            if (html === '<br>' || html === '<p><br></p>') html = '';
            hf.value = html;
            var plano = (ed.innerText || ed.textContent || '').replace(/\u00A0/g, ' ').replace(/\r\n/g, '\n').replace(/\n{3,}/g, '\n\n').trim();
            txt.value = (html && /<[a-zA-Z!\/?]/.test(plano)) ? plano.replace(/</g, '&lt;').replace(/>/g, '&gt;') : plano;
            if (cnt) {
                cnt.textContent = plano.length + ' / 2.000 caracteres';
                cnt.className = plano.length > 2000 ? 'x360-editor-counter is-over' : 'x360-editor-counter';
            }
        }
        function x360ActualizarEstadoToolbar(editorId) {
            var ed = document.getElementById(editorId);
            if (!ed) return;
            var wrap = ed.closest ? ed.closest('.x360-editor-wrap') : ed.parentNode;
            if (!wrap) return;
            var btns = wrap.querySelectorAll('.x360-editor-btn[data-cmd]');
            var sel = window.getSelection ? window.getSelection() : null;
            var blockTag = '';
            if (sel && sel.rangeCount > 0 && ed.contains(sel.anchorNode)) {
                var node = sel.anchorNode.nodeType === 3 ? sel.anchorNode.parentNode : sel.anchorNode;
                while (node && node !== ed) {
                    var t = (node.tagName || '').toLowerCase();
                    if (t === 'h3' || t === 'h4') { blockTag = t; break; }
                    node = node.parentNode;
                }
            }
            if (!blockTag) {
                try { blockTag = (document.queryCommandValue('formatBlock') || '').toLowerCase().replace(/[<>]/g, ''); } catch (e) {}
            }
            for (var i = 0; i < btns.length; i++) {
                var b = btns[i];
                var c = b.getAttribute('data-cmd');
                var v = (b.getAttribute('data-val') || '').toLowerCase();
                var active = false;
                if (c === 'formatBlock') {
                    active = (blockTag === v);
                } else if (c === 'bold' || c === 'italic' || c === 'underline' || c === 'insertUnorderedList' || c === 'insertOrderedList') {
                    try { active = !!document.queryCommandState(c); } catch (e) { active = false; }
                }
                if (active) {
                    if (b.className.indexOf('is-active') === -1) b.className += ' is-active';
                    b.setAttribute('aria-pressed', 'true');
                } else {
                    b.className = b.className.replace(/\bis-active\b/g, '').trim();
                    b.setAttribute('aria-pressed', 'false');
                }
            }
        }
        function x360AplicarFormato(editorId, cmd, val, hiddenId, textId, counterId) {
            var ed = document.getElementById(editorId);
            if (!ed) return;
            ed.focus();
            if (cmd === 'TABLE') {
                var tbl = '<table><thead><tr><th>Columna 1</th><th>Columna 2</th></tr></thead><tbody><tr><td></td><td></td></tr></tbody></table><p><br /></p>';
                document.execCommand('insertHTML', false, tbl);
            } else if (cmd === 'CLEAR') {
                var sel = window.getSelection ? window.getSelection() : null;
                if (sel && sel.rangeCount > 0 && sel.isCollapsed && ed.contains(sel.anchorNode)) {
                    var blk = sel.anchorNode.nodeType === 3 ? sel.anchorNode.parentNode : sel.anchorNode;
                    while (blk && blk !== ed && !/^(p|div|h3|h4|li|td|th)$/i.test(blk.tagName || '')) {
                        blk = blk.parentNode;
                    }
                    if (blk && blk !== ed) {
                        var r = document.createRange();
                        r.selectNodeContents(blk);
                        sel.removeAllRanges();
                        sel.addRange(r);
                    }
                }
                document.execCommand('removeFormat', false, null);
                document.execCommand('formatBlock', false, 'p');
                if (sel && sel.rangeCount > 0) sel.collapseToEnd();
            } else if (cmd === 'formatBlock') {
                document.execCommand('formatBlock', false, val);
            } else {
                document.execCommand(cmd, false, val || null);
            }
            x360SincronizarEditor(editorId, hiddenId, textId, counterId);
            x360ActualizarEstadoToolbar(editorId);
        }
        function x360InsertarPlantilla(editorId, selectId, hiddenId, textId, counterId) {
            var sel = document.getElementById(selectId);
            var ed = document.getElementById(editorId);
            if (!sel || !ed || !sel.value) return;
            var plantilla = x360PlantillasNota[sel.value];
            if (!plantilla) return;
            var aplicar = function () {
                ed.innerHTML = plantilla;
                ed.focus();
                x360SincronizarEditor(editorId, hiddenId, textId, counterId);
            };
            var actual = (ed.innerText || ed.textContent || '').trim();
            if (actual.length > 0 && window.Swal) {
                Swal.fire({
                    icon: 'question',
                    title: '¿Reemplazar contenido?',
                    text: '¿Reemplazar el contenido actual de la nota con la plantilla seleccionada?',
                    showCancelButton: true,
                    confirmButtonText: 'Sí, reemplazar',
                    cancelButtonText: 'Cancelar'
                }).then(function (r) { if (r.isConfirmed) aplicar(); });
                return;
            }
            aplicar();
        }
        function x360InicializarEditor(editorId, hiddenId, textId, counterId) {
            var ed = document.getElementById(editorId);
            var hf = document.getElementById(hiddenId);
            var txt = document.getElementById(textId);
            if (!ed || !hf || !txt) return;
            if (hf.value && hf.value.trim().length > 0) {
                ed.innerHTML = x360LimpiarHtmlCliente(hf.value);
            } else if (txt.value && txt.value.trim().length > 0) {
                ed.textContent = txt.value;
            }
            x360SincronizarEditor(editorId, hiddenId, textId, counterId);
            if (ed.getAttribute('data-x360-bound') === '1') return;
            ed.setAttribute('data-x360-bound', '1');
            ed.addEventListener('input', function () { x360SincronizarEditor(editorId, hiddenId, textId, counterId); });
            ed.addEventListener('paste', function (e) {
                var cd = e.clipboardData || window.clipboardData;
                if (!cd) return;
                var html = cd.getData('text/html');
                if (html) {
                    e.preventDefault();
                    document.execCommand('insertHTML', false, x360LimpiarHtmlCliente(html));
                    x360SincronizarEditor(editorId, hiddenId, textId, counterId);
                }
            });
        }
        function x360AlertaValidacion(mensaje, elemento) {
            if (window.Swal) {
                Swal.fire({ icon: 'warning', title: 'Complete los datos', text: mensaje, confirmButtonText: 'Entendido' })
                    .then(function () { if (elemento && elemento.focus) elemento.focus(); });
            }
            return false;
        }
        var x360EnviandoInteraccion = false;
        function x360PrepararGuardado(boton) {
            x360SincronizarEditor('x360EditorNota', '<%= hfResumenHtml.ClientID %>', '<%= txtComentario.ClientID %>', 'x360ContadorNota');
            if (x360EnviandoInteraccion) return false;
            var rbVenta = document.querySelector('input[name$="rblContextoInteraccion"][value="VENTA"]');
            var ddlVenta = document.querySelector('[id$="ddlVentaInteraccion"]');
            if (rbVenta && rbVenta.checked && (!ddlVenta || !ddlVenta.value))
                return x360AlertaValidacion('Seleccione la venta del cliente a la que corresponde la conversación.', ddlVenta);
            var canal = document.querySelector('[id$="ddlCanalInteraccion"]');
            if (!canal || !canal.value)
                return x360AlertaValidacion('Seleccione el canal de la interacción.', canal);
            var txtCanalOtro = document.querySelector('[id$="txtCanalOtro"]');
            if (canal.value === 'OTRO' && (!txtCanalOtro || !txtCanalOtro.value.trim()))
                return x360AlertaValidacion('Especifique el otro canal utilizado.', txtCanalOtro);
            var motivo = document.querySelector('[id$="ddlMotivoInteraccion"]');
            if (!motivo || !motivo.value)
                return x360AlertaValidacion('Seleccione el motivo de la interacción.', motivo);
            var permitidos = x360MotivosPorCanal[(canal.value || '').toUpperCase()];
            if (permitidos && permitidos.indexOf(motivo.value) < 0)
                return x360AlertaValidacion('El motivo seleccionado no corresponde al canal elegido.', motivo);
            var txtMotivoOtro = document.querySelector('[id$="txtMotivoOtro"]');
            if (motivo.value === 'OTRO' && (!txtMotivoOtro || !txtMotivoOtro.value.trim()))
                return x360AlertaValidacion('Especifique el otro motivo de la conversación.', txtMotivoOtro);
            var titulo = document.querySelector('[id$="txtTituloInteraccion"]');
            if (!titulo || !titulo.value.trim())
                return x360AlertaValidacion('Ingrese el título o asunto de la interacción.', titulo);
            var txtCom = document.getElementById('<%= txtComentario.ClientID %>');
            var plano = txtCom ? txtCom.value.trim() : '';
            if (!plano)
                return x360AlertaValidacion('Ingrese el resumen de la conversación.', document.getElementById('x360EditorNota'));
            if (plano.length > 2000)
                return x360AlertaValidacion('El resumen supera el límite de 2.000 caracteres de texto.', document.getElementById('x360EditorNota'));
            var estado = document.querySelector('[id$="ddlEstado"]');
            var acuerdos = document.querySelector('[id$="txtAcuerdosInteraccion"]');
            if (estado && estado.value === 'EN_SEGUIMIENTO' && (!acuerdos || !acuerdos.value.trim()))
                return x360AlertaValidacion('Indique los acuerdos o próxima acción cuando el estado es En seguimiento.', acuerdos);
            x360EnviandoInteraccion = true;
            if (boton) {
                boton.value = 'Guardando...';
                boton.style.opacity = '0.75';
            }
            return true;
        }
        var x360EnviandoCorreccion = false;
        function x360PrepararCorreccion(boton) {
            x360SincronizarEditor('x360EditorCorregir', '<%= hfCorregirResumenHtml.ClientID %>', '<%= txtCorregirResumen.ClientID %>', 'x360ContadorCorregir');
            if (x360EnviandoCorreccion) return false;
            x360EnviandoCorreccion = true;
            if (boton) { boton.value = 'Guardando...'; boton.style.opacity = '0.75'; }
            return true;
        }
        function navegarSeccionCliente(boton, destino) {
            var tabs = boton && boton.parentNode ? boton.parentNode.querySelectorAll('.x360-section-tab') : document.querySelectorAll('.x360-section-tab');
            for (var i = 0; i < tabs.length; i++) tabs[i].className = tabs[i].className.replace(' x360-section-tab-active', '');
            if (boton) boton.className += ' x360-section-tab-active';
            var actividad = document.getElementById('x360GestionesClienteVista');
            var detalles = document.getElementById('x360ClientInfoDetails');
            var resumen = document.getElementById('x360ResumenCliente');
            var serviciosDetalle = document.getElementById('x360ServiciosTramitesCliente') || document.querySelector('.x360-services-view');
            var cotizacionesDetalle = document.querySelector('.x360-quotes-view');
            var pagosDetalle = document.getElementById('x360PagosCobranzaCliente') || document.querySelector('.x360-payments-view');
            var documentosDetalle = document.getElementById('pnlDocumentosCliente');
            var aviso = document.querySelector('.x360-hub-alert');
            var esDatos = destino === 'datos';
            var esActividad = destino === 'gestiones' || destino === '#nueva-atencion';
            var esServicios = destino === 'servicios';
            var esCotizaciones = destino === 'cotizaciones';
            var esPagos = destino === 'pagos';
            var esDocumentos = destino === 'documentos';
            if (actividad) actividad.style.display = esActividad ? 'grid' : 'none';
            var panelesServicios = document.querySelectorAll('.x360-services-view');
            for (var p = 0; p < panelesServicios.length; p++) {
                panelesServicios[p].setAttribute('data-x360-open', esServicios ? '1' : '0');
                panelesServicios[p].style.setProperty('display', esServicios ? 'block' : 'none', 'important');
            }
            if (cotizacionesDetalle) cotizacionesDetalle.style.setProperty('display', esCotizaciones ? 'block' : 'none', 'important');
            if (pagosDetalle) pagosDetalle.style.setProperty('display', esPagos ? 'block' : 'none', 'important');
            if (documentosDetalle) documentosDetalle.style.display = esDocumentos ? 'block' : 'none';
            var raiz = document.querySelector('.x360');
            if (raiz) {
                raiz.className = raiz.className.replace(/\s*x360-view-(datos|gestiones|servicios|cotizaciones|pagos|seccion|resumen)/g, '');
                raiz.className += esDatos ? ' x360-view-datos' : (esActividad ? ' x360-view-gestiones' : (esServicios ? ' x360-view-servicios' : (esCotizaciones ? ' x360-view-cotizaciones' : (esPagos ? ' x360-view-pagos' : (destino === '#x360ResumenCliente' ? ' x360-view-resumen' : ' x360-view-seccion')))));
            }
            var tableros = document.querySelectorAll('.x360-summary-board, .x360-overview');
            for (var j = 0; j < tableros.length; j++) {
                if (destino === '#x360ResumenCliente') tableros[j].style.removeProperty('display');
                else tableros[j].style.setProperty('display', 'none', 'important');
            }
            if (resumen) {
                if (destino === '#x360ResumenCliente') resumen.style.removeProperty('display');
                else resumen.style.setProperty('display', 'none', 'important');
            }
            if (detalles) detalles.style.display = esDatos ? 'grid' : 'none';
            if (aviso) aviso.style.display = esActividad ? 'flex' : 'none';
            var target;
            if (destino === 'datos') {
                if (detalles) detalles.className = detalles.className.replace(' is-open', '') + ' is-open';
                target = document.querySelector('.x360-client-hero');
            } else target = esDocumentos ? documentosDetalle : (destino === 'gestiones' ? actividad : (esCotizaciones ? cotizacionesDetalle : (esPagos ? pagosDetalle : document.querySelector(destino))));
            if (target) setTimeout(function () { target.scrollIntoView({ behavior: 'smooth', block: 'start' }); }, 20);
        }
        function prepararNavegacionCliente() {
            var actions = document.querySelector('.x360-client-summary-actions');
            if (!actions || actions.getAttribute('data-tabs-ready') === '1') return;
            actions.setAttribute('data-tabs-ready', '1');
            actions.innerHTML = '<nav class="x360-section-tabs" aria-label="Secciones del cliente">' +
                '<a href="#" class="x360-section-tab x360-section-tab-active" onclick="navegarSeccionCliente(this,\'#x360ResumenCliente\');return false;"><i class="fa fa-home"></i>Resumen</a>' +
                '<a href="#" class="x360-section-tab" onclick="navegarSeccionCliente(this,\'datos\');return false;"><i class="fa fa-user"></i>Datos generales</a>' +
                '<a href="#" class="x360-section-tab" data-x360-section="cotizaciones" onclick="navegarSeccionCliente(this,\'cotizaciones\');return false;"><i class="fa fa-file-text-o"></i>Cotizaciones</a>' +
                '<a href="#" class="x360-section-tab" data-x360-section="servicios" onclick="navegarSeccionCliente(this,\'servicios\');return false;"><i class="fa fa-briefcase"></i>Servicios y trámites</a>' +
                '<a href="#" class="x360-section-tab" data-x360-section="pagos" onclick="navegarSeccionCliente(this,\'pagos\');return false;"><i class="fa fa-money"></i>Pagos y cobranzas</a>' +
                '<a href="#" class="x360-section-tab" data-x360-section="gestiones" onclick="navegarSeccionCliente(this,\'gestiones\');return false;"><i class="fa fa-history"></i>Gestiones</a>' +
                '<a href="#" class="x360-section-tab" data-x360-section="documentos" onclick="navegarSeccionCliente(this,\'documentos\');return false;"><i class="fa fa-folder-open-o"></i>Documentos</a>' +
                '</nav><span class="x360-tag">Activo</span>';
            var nuevaAtencion = document.querySelector('.x360-actions a[href="#nueva-atencion"]');
            if (nuevaAtencion) nuevaAtencion.onclick = function () { navegarSeccionCliente(actions.querySelector('[data-x360-section="gestiones"]'), 'gestiones'); return false; };
        }
        function claveLineaServicio(valor) {
            valor = (valor || '').toUpperCase().replace(/Á/g, 'A').replace(/É/g, 'E').replace(/Í/g, 'I').replace(/Ó/g, 'O').replace(/Ú/g, 'U');
            if (valor.indexOf('LEGAL') >= 0) return 'LEGALES';
            if (valor.indexOf('CONTAB') >= 0) return 'CONTABILIDAD';
            if (valor.indexOf('TRIBUT') >= 0) return 'TRIBUTARIA';
            if (valor.indexOf('COMPLEMENT') >= 0) return 'COMPLEMENTARIOS';
            return valor;
        }
        function pintarFiltroServicios(boton, activo) {
            ['background', 'border-color', 'color', 'box-shadow'].forEach(function (p) { boton.style.removeProperty(p); });
            boton.setAttribute('aria-pressed', activo ? 'true' : 'false');
        }
        function x360ContenedorServicios() {
            return document.getElementById('pnlServiciosTramitesCliente') || document.getElementById('x360ServiciosTramitesCliente') || document.querySelector('.x360-services-view');
        }
        function filtrarServiciosCliente(boton) {
            var contenedor = x360ContenedorServicios();
            if (!contenedor || !boton) return false;
            var linea = boton.getAttribute('data-linea') || '';
            var filtros = contenedor.querySelectorAll('.x360-services-filter');
            for (var i = 0; i < filtros.length; i++) { filtros[i].className = filtros[i].className.replace(' is-active', ''); pintarFiltroServicios(filtros[i], false); }
            boton.className += ' is-active'; pintarFiltroServicios(boton, true);
            x360AplicarFiltrosServicios();
            return false;
        }
        function prepararFiltrosServicios() {
            var contenedor = x360ContenedorServicios();
            if (!contenedor) return;
            var filtros = contenedor.querySelectorAll('.x360-services-filter');
            var filas = contenedor.querySelectorAll('.x360-services-row[data-linea]');
            for (var i = 0; i < filtros.length; i++) {
                var linea = filtros[i].getAttribute('data-linea') || '';
                var existe = !linea;
                for (var j = 0; j < filas.length && !existe; j++) {
                    var lineaFila = filas[j].getAttribute('data-linea') || ((filas[j].querySelector('.x360-service-line-detail') || {}).textContent || '');
                    existe = claveLineaServicio(lineaFila) === claveLineaServicio(linea);
                }
                filtros[i].style.setProperty('display', existe ? 'inline-flex' : 'none', 'important');
                pintarFiltroServicios(filtros[i], filtros[i].className.indexOf('is-active') >= 0);
            }
        }
        function x360PoblarFiltrosServicios() {
            var contenedor = x360ContenedorServicios();
            if (!contenedor) return;
            var filas = contenedor.querySelectorAll('.x360-services-row[data-linea]');
            var selServ = document.getElementById('x360SrvServicio');
            var selArea = document.getElementById('x360SrvArea');
            var selEstado = document.getElementById('x360SrvEstado');
            var selPeriodo = document.getElementById('x360SrvPeriodo');
            if (!selServ || !selArea || !selEstado || !selPeriodo) return;
            function llenarSelect(sel, etiquetaTodos, mapa) {
                var actual = sel.value;
                sel.innerHTML = '<option value="">' + etiquetaTodos + '</option>';
                Object.keys(mapa).sort().forEach(function (k) {
                    var opt = document.createElement('option');
                    opt.value = k; opt.textContent = k;
                    sel.appendChild(opt);
                });
                if (actual && mapa[actual]) sel.value = actual;
            }
            var mServ = {}, mArea = {}, mEst = {}, mPer = {};
            for (var i = 0; i < filas.length; i++) {
                var f = filas[i];
                var sv = f.getAttribute('data-servicio') || ''; if (sv) mServ[sv] = 1;
                var ar = f.getAttribute('data-area') || ''; if (ar) mArea[ar] = 1;
                var es = f.getAttribute('data-estado') || ''; if (es) mEst[es] = 1;
                var pe = f.getAttribute('data-periodo') || ''; if (pe) mPer[pe] = 1;
            }
            llenarSelect(selServ, 'Todos', mServ);
            llenarSelect(selArea, 'Todas', mArea);
            llenarSelect(selEstado, 'Todos', mEst);
            llenarSelect(selPeriodo, 'Todos', mPer);
            x360ActualizarEtapasPorArea();
        }
        function x360ClaseAreaCss(area) {
            var k = (area || '').toUpperCase().replace(/Á/g, 'A').replace(/É/g, 'E').replace(/Í/g, 'I').replace(/Ó/g, 'O').replace(/Ú/g, 'U').trim();
            if (k === 'COMERCIAL') return 'is-area-comercial';
            if (k === 'SERVICIO AL CLIENTE') return 'is-area-servicio-cliente';
            if (k === 'ANALISIS') return 'is-area-analisis';
            if (k === 'CONTABLE' || k === 'CONTABILIDAD') return 'is-area-contable';
            if (k === 'ADMINISTRATIVO') return 'is-area-administrativo';
            if (k === 'LEGAL' || k === 'LEGALES') return 'is-area-legal';
            if (k === 'COBRANZA') return 'is-area-cobranza';
            return 'is-area-empresa';
        }
        function x360ActualizarEtapasPorArea() {
            var contenedor = x360ContenedorServicios();
            var selArea = document.getElementById('x360SrvArea');
            var selEtapa = document.getElementById('x360SrvEtapa');
            var dotArea = document.getElementById('x360SrvAreaDot');
            if (!contenedor || !selArea || !selEtapa) return;
            var areaSel = selArea.value || '';
            if (dotArea) {
                dotArea.className = 'x360-area-filter-dot' + (areaSel ? ' is-visible ' + x360ClaseAreaCss(areaSel) : '');
            }
            var actual = selEtapa.value;
            var filas = contenedor.querySelectorAll('.x360-services-row[data-linea]');
            var mEtapa = {};
            for (var i = 0; i < filas.length; i++) {
                var ar = filas[i].getAttribute('data-area') || '';
                var et = filas[i].getAttribute('data-etapa') || '';
                if (et && (!areaSel || ar === areaSel)) mEtapa[et] = 1;
            }
            selEtapa.innerHTML = '<option value="">Todas las etapas</option>';
            Object.keys(mEtapa).sort().forEach(function (k) {
                var opt = document.createElement('option');
                opt.value = k; opt.textContent = k;
                selEtapa.appendChild(opt);
            });
            if (actual && mEtapa[actual]) selEtapa.value = actual;
        }
        function x360AplicarFiltrosServicios() {
            var contenedor = x360ContenedorServicios();
            if (!contenedor) return false;
            var activePill = contenedor.querySelector('.x360-services-filter.is-active');
            var linea = activePill ? (activePill.getAttribute('data-linea') || '') : '';
            var proc = (document.getElementById('x360SrvProceso') ? document.getElementById('x360SrvProceso').value : '').toLowerCase().trim();
            var sv = document.getElementById('x360SrvServicio') ? document.getElementById('x360SrvServicio').value : '';
            var ar = document.getElementById('x360SrvArea') ? document.getElementById('x360SrvArea').value : '';
            var et = document.getElementById('x360SrvEtapa') ? document.getElementById('x360SrvEtapa').value : '';
            var es = document.getElementById('x360SrvEstado') ? document.getElementById('x360SrvEstado').value : '';
            var pe = document.getElementById('x360SrvPeriodo') ? document.getElementById('x360SrvPeriodo').value : '';
            var fDesde = document.getElementById('x360SrvDesde') ? document.getElementById('x360SrvDesde').value : '';
            var fHasta = document.getElementById('x360SrvHasta') ? document.getElementById('x360SrvHasta').value : '';
            var filas = contenedor.querySelectorAll('.x360-services-row[data-linea]');
            var visibles = 0;
            for (var j = 0; j < filas.length; j++) {
                var f = filas[j];
                var ok = true;
                if (linea && claveLineaServicio(f.getAttribute('data-linea') || '') !== claveLineaServicio(linea)) ok = false;
                if (ok && sv && (f.getAttribute('data-servicio') || '') !== sv) ok = false;
                if (ok && ar && (f.getAttribute('data-area') || '') !== ar) ok = false;
                if (ok && et && (f.getAttribute('data-etapa') || '') !== et) ok = false;
                if (ok && es && (f.getAttribute('data-estado') || '') !== es) ok = false;
                if (ok && pe && (f.getAttribute('data-periodo') || '') !== pe) ok = false;
                var fi = f.getAttribute('data-fecha-ingreso') || '';
                if (ok && fDesde && (!fi || fi < fDesde)) ok = false;
                if (ok && fHasta && (!fi || fi > fHasta)) ok = false;
                if (ok && proc && (f.getAttribute('data-proceso') || '').toLowerCase().indexOf(proc) < 0) ok = false;
                if (ok) { f.removeAttribute('hidden'); visibles++; } else { f.setAttribute('hidden', 'hidden'); }
            }
            var lblTotal = contenedor.querySelector('.x360-services-count span');
            if (lblTotal) lblTotal.textContent = visibles;
            var emptyJs = document.getElementById('x360SrvEmptyFiltro');
            if (emptyJs) emptyJs.style.display = visibles === 0 ? 'block' : 'none';
            return false;
        }
        function x360LimpiarFiltrosServicios() {
            ['x360SrvProceso', 'x360SrvServicio', 'x360SrvArea', 'x360SrvEtapa', 'x360SrvEstado', 'x360SrvPeriodo', 'x360SrvDesde', 'x360SrvHasta'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) el.value = '';
            });
            x360ActualizarEtapasPorArea();
            x360AplicarFiltrosServicios();
            return false;
        }
        function cargarCliente360() {
            actualizarGraficoFinanciero(); actualizarGraficoResumen(); prepararResumenDashboard(); prepararNavegacionCliente(); prepararFiltrosServicios(); x360PoblarFiltrosServicios();
            x360EnviandoInteraccion = false; x360EnviandoTarea = false; x360ActualizarContexto(); x360ActualizarOpcionesPorCanal(false); x360ActualizarCorregirContexto(); x360ActualizarCorregirPorCanal(false); x360ActualizarModoTarea();
            var detalleServicios = document.getElementById('x360ServiciosTramitesCliente') || document.querySelector('.x360-services-view');
            var abrirServicios = detalleServicios && detalleServicios.getAttribute('data-x360-open') === '1';
            var documentos = document.getElementById('pnlDocumentosCliente');
            var abrirDocumentos = documentos && documentos.getAttribute('data-x360-open') === '1';
            var gestiones = document.getElementById('<%= pnlAgregarComentario.ClientID %>');
            var abrirGestiones = gestiones && gestiones.getAttribute('data-x360-open') === '1';
            var seccion = abrirDocumentos ? 'documentos' : (abrirServicios ? 'servicios' : (abrirGestiones ? 'gestiones' : '#x360ResumenCliente'));
            var pestana = (abrirDocumentos || abrirServicios || abrirGestiones) ? document.querySelector('[data-x360-section="' + seccion + '"]') : document.querySelector('.x360-section-tab');
            navegarSeccionCliente(pestana, seccion);
            var formRaiz = document.forms[0] || document.body;
            var pnlCorregir = document.getElementById('<%= pnlCorregirInteraccion.ClientID %>');
            if (pnlCorregir && pnlCorregir.getAttribute('data-x360-open') === '1') {
                var mc = document.getElementById('x360CorregirModal');
                if (mc) { if (mc.parentNode !== formRaiz) formRaiz.appendChild(mc); mc.className = 'x360-modal is-open'; }
            }
            var pnlCambios = document.getElementById('<%= pnlHistorialCambios.ClientID %>');
            if (pnlCambios && pnlCambios.getAttribute('data-x360-open') === '1') {
                var mh = document.getElementById('x360CambiosModal');
                if (mh) { if (mh.parentNode !== formRaiz) formRaiz.appendChild(mh); mh.className = 'x360-modal is-open'; }
            }
            var pnlTarea = document.getElementById('<%= pnlTareaInteraccion.ClientID %>');
            if (pnlTarea && pnlTarea.getAttribute('data-x360-open') === '1') {
                var mt = document.getElementById('x360TareaModal');
                if (mt) { if (mt.parentNode !== formRaiz) formRaiz.appendChild(mt); mt.className = 'x360-modal is-open'; }
            }
            var pnlPref = document.getElementById('<%= pnlPreferenciaModal.ClientID %>');
            if (pnlPref && pnlPref.getAttribute('data-x360-open') === '1') {
                var mp = document.getElementById('x360PreferenciaModal');
                if (mp) { if (mp.parentNode !== formRaiz) formRaiz.appendChild(mp); mp.className = 'x360-modal is-open'; }
            }
            var pnlAlerta = document.getElementById('<%= pnlAlertaModal.ClientID %>');
            if (pnlAlerta && pnlAlerta.getAttribute('data-x360-open') === '1') {
                var ma = document.getElementById('x360AlertaModal');
                if (ma) { if (ma.parentNode !== formRaiz) formRaiz.appendChild(ma); ma.className = 'x360-modal is-open'; }
            }
            x360InicializarEditor('x360EditorNota', '<%= hfResumenHtml.ClientID %>', '<%= txtComentario.ClientID %>', 'x360ContadorNota');
            x360InicializarEditor('x360EditorCorregir', '<%= hfCorregirResumenHtml.ClientID %>', '<%= txtCorregirResumen.ClientID %>', 'x360ContadorCorregir');
        }
        var documentoOrigen;
        function previsualizarDocumento(enlace) {
            documentoOrigen = enlace;
            document.getElementById('x360DocumentoTitulo').textContent = enlace.getAttribute('data-nombre') || 'Documento';
            document.getElementById('x360DocumentoVisor').src = enlace.href;
            document.getElementById('x360DocumentoModal').classList.add('is-open');
            document.getElementById('x360DocumentoCerrar').focus();
        }
        function cerrarDocumentoCliente() {
            document.getElementById('x360DocumentoModal').classList.remove('is-open');
            document.getElementById('x360DocumentoVisor').src = 'about:blank';
            if (documentoOrigen) documentoOrigen.focus();
        }
        document.addEventListener('keydown', function (e) { if (e.key === 'Escape') { cerrarDocumentoCliente(); cerrarDetalleAtencion(); cerrarModalesEdicion(); } });
        function prepararDescargaCliente360() {
            function ocultarCarga() {
                if (window.AppGlobalLoader) window.AppGlobalLoader.hide();
            }
            setTimeout(ocultarCarga, 350);
            setTimeout(ocultarCarga, 1500);
        }
        function x360ExtensionArchivo(nombre) {
            if (!nombre) return '';
            var limpio = nombre.split('?')[0].trim();
            var idx = limpio.lastIndexOf('.');
            if (idx <= 0 || idx === limpio.length - 1) return '';
            var ext = limpio.substring(idx + 1).toUpperCase();
            return ext.length <= 5 ? ext : '';
        }
        function x360DecorarFilaDocumento(tr) {
            var nombre = tr.getAttribute('data-nombre') || '';
            var ext = x360ExtensionArchivo(nombre);
            var extBadge = tr.querySelector('.x360-doc-ext');
            var iconBox = tr.querySelector('.x360-doc-type-icon');
            if (extBadge && ext) {
                extBadge.textContent = ext;
                extBadge.style.display = 'inline-block';
            }
            if (iconBox) {
                iconBox.classList.remove('is-pdf', 'is-img', 'is-xls', 'is-doc');
                var svg = iconBox.querySelector('svg');
                if (ext === 'PDF') {
                    iconBox.classList.add('is-pdf');
                    if (svg) svg.innerHTML = '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><path d="M9 15h1.5a1.5 1.5 0 0 0 0-3H9v5"></path>';
                } else if (ext === 'PNG' || ext === 'JPG' || ext === 'JPEG' || ext === 'WEBP' || ext === 'GIF') {
                    iconBox.classList.add('is-img');
                    if (svg) svg.innerHTML = '<rect x="3" y="3" width="18" height="18" rx="2" ry="2"></rect><circle cx="8.5" cy="8.5" r="1.5"></circle><polyline points="21 15 16 10 5 21"></polyline>';
                } else if (ext === 'XLS' || ext === 'XLSX' || ext === 'CSV') {
                    iconBox.classList.add('is-xls');
                    if (svg) svg.innerHTML = '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="8" y1="13" x2="16" y2="13"></line><line x1="8" y1="17" x2="16" y2="17"></line><line x1="12" y1="11" x2="12" y2="19"></line>';
                } else if (ext === 'DOC' || ext === 'DOCX') {
                    iconBox.classList.add('is-doc');
                    if (svg) svg.innerHTML = '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line>';
                }
            }
            var estado = (tr.getAttribute('data-estado') || '').trim().toUpperCase();
            var badge = tr.querySelector('.x360-doc-badge');
            if (badge) {
                badge.classList.remove('is-validado', 'is-registrado', 'is-asignado', 'is-resuelto', 'is-standby', 'is-neutral');
                if (estado === 'VALIDADO') badge.classList.add('is-validado');
                else if (estado === 'REGISTRADO') badge.classList.add('is-registrado');
                else if (estado === 'ASIGNADO') badge.classList.add('is-asignado');
                else if (estado === 'RESUELTO') badge.classList.add('is-resuelto');
                else if (estado === 'STAND_BY') badge.classList.add('is-standby');
                else badge.classList.add('is-neutral');
            }
        }
        function x360PoblarSelectDocs(idSelect, valores) {
            var sel = document.getElementById(idSelect);
            if (!sel) return;
            var prev = sel.value;
            sel.innerHTML = '<option value="">Todos</option>';
            valores.sort(function (a, b) { return a.localeCompare(b, 'es'); });
            for (var i = 0; i < valores.length; i++) {
                var opt = document.createElement('option');
                opt.value = valores[i];
                opt.textContent = valores[i];
                sel.appendChild(opt);
            }
            if (prev && valores.indexOf(prev) >= 0) sel.value = prev;
        }
        function x360RenderizarResumenDocs(filas) {
            var cont = document.getElementById('x360DocsSummary');
            var pill = document.getElementById('x360DocsTotalPill');
            if (!cont) return;
            var total = filas.length;
            if (pill) pill.textContent = total + (total === 1 ? ' documento en página' : ' documentos en página');
            if (total === 0) {
                cont.style.display = 'none';
                cont.innerHTML = '';
                return;
            }
            cont.style.display = 'flex';
            var validados = 0, pendientes = 0;
            for (var i = 0; i < filas.length; i++) {
                var est = (filas[i].getAttribute('data-estado') || '').trim().toUpperCase();
                if (est === 'VALIDADO') validados++;
                else if (est.indexOf('PENDIENTE') >= 0) pendientes++;
            }
            var cards = [{ lbl: 'Total', val: total }];
            if (pendientes > 0) cards.push({ lbl: 'Pendientes de revisión', val: pendientes });
            cards.push({ lbl: 'Validados', val: validados });
            cont.innerHTML = cards.slice(0, 3).map(function (c) {
                return '<span class="x360-docs-kpi"><small>' + c.lbl + ':</small><strong>' + c.val + '</strong></span>';
            }).join('');
        }
        function x360AplicarFiltrosDocs() {
            var tbody = document.getElementById('x360DocsTbody');
            if (!tbody) return;
            var filas = Array.prototype.slice.call(tbody.querySelectorAll('tr'));
            var q = ((document.getElementById('x360DocSearch') || {}).value || '').trim().toLowerCase();
            var fTipo = ((document.getElementById('x360DocTipo') || {}).value || '');
            var fEst = ((document.getElementById('x360DocEstado') || {}).value || '');
            var fSrv = ((document.getElementById('x360DocServicio') || {}).value || '');
            var visibles = 0;
            for (var i = 0; i < filas.length; i++) {
                var tr = filas[i];
                var tipo = tr.getAttribute('data-tipo') || '';
                var nombre = tr.getAttribute('data-nombre') || '';
                var venta = tr.getAttribute('data-venta') || '';
                var proceso = tr.getAttribute('data-proceso') || '';
                var servicio = tr.getAttribute('data-servicio') || '';
                var origen = tr.getAttribute('data-origen') || '';
                var estado = tr.getAttribute('data-estado') || '';
                var ok = true;
                if (q) {
                    var texto = (tipo + ' ' + nombre + ' ' + venta + ' ' + proceso + ' ' + servicio + ' ' + origen).toLowerCase();
                    if (texto.indexOf(q) < 0) ok = false;
                }
                if (ok && fTipo && tipo !== fTipo) ok = false;
                if (ok && fEst && estado !== fEst) ok = false;
                if (ok && fSrv && servicio !== fSrv) ok = false;
                tr.style.display = ok ? '' : 'none';
                if (ok) visibles++;
            }
            var cnt = document.getElementById('x360DocFilterCount');
            if (cnt) {
                cnt.textContent = filas.length === 0
                    ? ''
                    : (visibles === filas.length
                        ? visibles + ' documento(s)'
                        : visibles + ' de ' + filas.length);
            }
            var clearBtn = document.getElementById('x360DocClear');
            if (clearBtn) {
                clearBtn.style.display = (q || fTipo || fEst || fSrv) ? 'inline-block' : 'none';
            }
            var vacio = document.getElementById('x360DocFilterEmpty');
            if (vacio) vacio.style.display = (filas.length > 0 && visibles === 0) ? 'block' : 'none';
        }
        function x360LimpiarFiltrosDocs() {
            ['x360DocSearch', 'x360DocTipo', 'x360DocEstado', 'x360DocServicio'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) el.value = '';
            });
            x360AplicarFiltrosDocs();
        }
        function x360ToggleFiltrosDocs() {
            var extra = document.getElementById('x360DocsFiltersExtra');
            var btn = document.getElementById('btnToggleFiltrosDocs');
            if (!extra) return;
            var abierto = extra.classList.toggle('is-open');
            if (btn) btn.setAttribute('aria-expanded', abierto ? 'true' : 'false');
        }
        function x360InitDocumentosUI() {
            var panel = document.getElementById('pnlDocumentosCliente');
            var tbody = document.getElementById('x360DocsTbody');
            if (!panel || !tbody) return;
            var filas = Array.prototype.slice.call(tbody.querySelectorAll('tr'));
            var tipos = {}, estados = {}, servicios = {};
            for (var i = 0; i < filas.length; i++) {
                var tr = filas[i];
                x360DecorarFilaDocumento(tr);
                var t = (tr.getAttribute('data-tipo') || '').trim();
                var e = (tr.getAttribute('data-estado') || '').trim();
                var s = (tr.getAttribute('data-servicio') || '').trim();
                if (t) tipos[t] = true;
                if (e) estados[e] = true;
                if (s) servicios[s] = true;
            }
            x360PoblarSelectDocs('x360DocTipo', Object.keys(tipos));
            x360PoblarSelectDocs('x360DocEstado', Object.keys(estados));
            x360PoblarSelectDocs('x360DocServicio', Object.keys(servicios));
            x360RenderizarResumenDocs(filas);
            var filtrosBox = document.getElementById('x360DocsFilters');
            if (filtrosBox && !filtrosBox.getAttribute('data-bound')) {
                filtrosBox.setAttribute('data-bound', '1');
                var qEl = document.getElementById('x360DocSearch');
                if (qEl) { qEl.addEventListener('input', x360AplicarFiltrosDocs); qEl.addEventListener('change', x360AplicarFiltrosDocs); }
                ['x360DocTipo', 'x360DocEstado', 'x360DocServicio'].forEach(function (id) {
                    var el = document.getElementById(id);
                    if (el) el.addEventListener('change', x360AplicarFiltrosDocs);
                });
            }
            x360AplicarFiltrosDocs();
        }
        if (window.Sys && Sys.Application) Sys.Application.add_load(cargarCliente360); else window.addEventListener('load', cargarCliente360);
        if (window.Sys && Sys.Application) Sys.Application.add_load(x360InitDocumentosUI); else window.addEventListener('load', x360InitDocumentosUI);
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="x360">
        <div class="x360-card x360-client-command">
            <div class="x360-header">
                <div class="x360-title-line"><div class="x360-title-icon"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><circle cx="9" cy="8" r="3"></circle><path d="M3 20c0-3.3 2.7-6 6-6s6 2.7 6 6"></path><path d="M16 5.5a3 3 0 0 1 0 5.7M21 20c0-2.7-1.8-5-4.3-5.7"></path></svg></div><div><h2>Cliente 360</h2><p class="x360-subtitle">Consulta el historial de atención y registra comentarios del cliente.</p></div></div>
                <div class="x360-actions"><asp:Button ID="btnExportarPdf" runat="server" Text="Reporte PDF" CssClass="x360-btn" Visible="false" OnClick="btnExportarPdf_Click" OnClientClick="prepararDescargaCliente360();" /><asp:Button ID="btnExportarExcel" runat="server" Text="Reporte Excel" CssClass="x360-btn" Visible="false" OnClick="btnExportarExcel_Click" OnClientClick="prepararDescargaCliente360();" /><asp:Button ID="btnLimpiar" runat="server" Text="Limpiar selección" CssClass="x360-btn" OnClick="btnLimpiar_Click" /><a class="x360-btn x360-btn-primary" href="#nueva-atencion">Nueva atención&nbsp; <i class="fa fa-plus"></i></a></div>
            </div>
            <div class="x360-search-row"><div class="x360-search-field"><label class="x360-label">Cliente <span class="x360-required">*</span></label><telerik:RadComboBox ID="txtBusquedaCliente" runat="server" EmptyMessage="Escribe nombre, apellido o identificación..." Width="100%" DropDownWidth="520" MaxHeight="320px" DropDownCssClass="x360-client-dropdown" ExpandDirection="Down" Filter="Contains" EnableLoadOnDemand="true" EnableItemCaching="false" ItemsPerRequest="50" MarkFirstMatch="false" AllowCustomText="true" AutoPostBack="true" OnItemsRequested="txtBusquedaCliente_ItemsRequested" OnSelectedIndexChanged="txtBusquedaCliente_SelectedIndexChanged"></telerik:RadComboBox></div><asp:Panel ID="pnlInstruccion" runat="server" CssClass="x360-info"><i class="fa fa-info-circle"></i>&nbsp; Selecciona un cliente para consultar su historial completo de atenciones.</asp:Panel></div>
        </div>

        <asp:Panel ID="pnlClienteInfo" runat="server" CssClass="x360-card x360-client-hero" Visible="false"><div class="x360-panel-head x360-client-summary-head"><h3 class="x360-panel-title"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="4" width="18" height="16" rx="2"></rect><circle cx="9" cy="10" r="2"></circle><path d="M6 16c.8-1.8 4.2-1.8 5 0m3-5h4m-4 3h4"></path></svg>Información del cliente</h3><div class="x360-client-summary-actions"><button id="x360ClientInfoToggle" type="button" class="x360-client-info-toggle" aria-expanded="false" onclick="alternarInformacionCliente()"><i class="fa fa-chevron-down"></i> Ver información completa del cliente</button><span class="x360-tag">Activo</span></div></div><div id="x360ClientInfoDetails" class="x360-client-info-details"><div class="x360-client"><div class="x360-avatar"><i class="fa fa-user"></i></div><div><div class="x360-client-name"><asp:Label ID="lblNombreCliente" runat="server" /></div><div class="x360-muted">Cédula/RUC: <asp:Label ID="lblCedulaCliente" runat="server" /></div></div></div><div class="x360-contact"><div class="x360-contact-item"><span class="x360-contact-icon"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="5" width="18" height="14" rx="2"></rect><path d="m3 7 9 6 9-6"></path></svg></span><div class="x360-contact-data"><small>Correo electrónico</small><asp:Label ID="lblCorreo" runat="server" /></div></div><div class="x360-contact-item"><span class="x360-contact-icon"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><path d="M5 4h3l2 5-2 1.5a15 15 0 0 0 5.5 5.5L15 14l5 2v3c0 1-1 2-2 2C10.3 21 3 13.7 3 6c0-1.1.9-2 2-2Z"></path></svg></span><div class="x360-contact-data"><small>Teléfono</small><asp:Label ID="lblTelefono" runat="server" /></div></div><div class="x360-contact-item"><span class="x360-contact-icon"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><path d="m3 10 9-7 9 7v10H3Z"></path><path d="M9 20v-6h6v6"></path></svg></span><div class="x360-contact-data"><small>Dirección</small><asp:Label ID="lblDireccion" runat="server" /></div></div></div><div class="x360-stats"><div class="x360-stat"><strong><asp:Label ID="lblTotalAtenciones" runat="server" /></strong><span>Atenciones totales</span></div><div class="x360-stat"><strong><asp:Label ID="lblUsuariosDiferentes" runat="server" /></strong><span>Usuarios diferentes</span></div><div class="x360-stat"><strong style="font-size:13px"><asp:Label ID="lblUltimaAtencion" runat="server" /></strong><span>Última atención</span></div></div></div></asp:Panel>
        <asp:Panel ID="pnlResumenCliente" runat="server" CssClass="x360-overview" Visible="false"><div class="x360-metrics"><div class="x360-metric"><small>Servicios activos</small><strong><asp:Label ID="lblServiciosActivos" runat="server" /></strong></div><div class="x360-metric"><small>Trámites en proceso</small><strong><asp:Label ID="lblTramitesProceso" runat="server" /></strong></div><div class="x360-metric"><small>Atenciones registradas</small><strong><asp:Label ID="lblAtencionesResumen" runat="server" /></strong></div><div class="x360-metric"><small>Saldo pendiente</small><strong><asp:Label ID="lblSaldoPendiente" runat="server" /></strong></div></div><div class="x360-dashboard"><div class="x360-dashboard-card"><h3 class="x360-dashboard-title">Servicios y trámites activos <span class="x360-tag">Actual</span></h3><div class="x360-service-row x360-service-head"><span>Servicio / trámite</span><span>Estado</span><span>Actualización</span></div><asp:Repeater ID="rptServiciosActivos" runat="server"><ItemTemplate><div class="x360-service-row"><strong><%# Encode(Eval("Servicio")) %></strong><span class="x360-service-status"><%# Encode(Eval("Estado")) %></span><span><%# FormatearFecha(Eval("Fecha")) %></span></div></ItemTemplate></asp:Repeater><asp:Label ID="lblSinServiciosActivos" runat="server" CssClass="x360-empty" Text="Sin servicios o trámites activos." /></div><div class="x360-dashboard-card"><h3 class="x360-dashboard-title">Estado financiero</h3><div class="x360-finance-visual"><div id="x360FinanceDonut" class="x360-finance-donut" aria-label="Distribución financiera"><span>Resumen</span></div><div class="x360-finance-legend"><div class="x360-finance-item"><span>Total facturado</span><strong class="x360-finance-value"><asp:Label ID="lblTotalFacturado" runat="server" /></strong></div><div class="x360-finance-item x360-finance-item-paid"><span>Total pagado</span><strong class="x360-finance-value"><asp:Label ID="lblTotalPagado" runat="server" /></strong></div><div class="x360-finance-item x360-finance-item-pending"><span>Pendiente de cobro</span><strong class="x360-finance-value"><asp:Label ID="lblPendienteCobro" runat="server" /></strong></div></div></div></div></div></asp:Panel>
        <asp:Panel ID="pnlNavegacionCliente" runat="server" CssClass="x360-portal-tabs" Visible="false"><button type="button" class="x360-portal-tab x360-portal-tab-active" onclick="x360IrA('.x360-overview')"><i class="fa fa-home"></i>Resumen</button><button type="button" class="x360-portal-tab" onclick="x360IrA('.x360-client-hero')"><i class="fa fa-user"></i>Datos generales</button><button type="button" class="x360-portal-tab" onclick="x360IrA('.x360-dashboard')"><i class="fa fa-briefcase"></i>Servicios y trámites</button><button type="button" class="x360-portal-tab" onclick="x360IrA('.x360-grid > div:nth-child(2)')"><i class="fa fa-history"></i>Actividad</button><button type="button" class="x360-portal-tab" onclick="x360IrA('#nueva-atencion')"><i class="fa fa-plus-circle"></i>Registrar atención</button></asp:Panel>
        <asp:Panel ID="pnlResumenDashboard" runat="server" ClientIDMode="Static" CssClass="x360-summary-board" Visible="false">
            <div class="x360-summary-kpis">
                <div class="x360-summary-kpi x360-kpi-services"><i class="fa fa-briefcase"></i><div><small>Servicios activos</small><strong><asp:Label ID="lblServiciosActivosDashboard" runat="server" /></strong><a href="#" onclick="abrirServiciosCliente();return false;">Ver detalle <i class="fa fa-angle-right"></i></a></div></div>
                <div class="x360-summary-kpi x360-kpi-process"><i class="fa fa-refresh"></i><div><small>Trámites en proceso</small><strong><asp:Label ID="lblTramitesProcesoDashboard" runat="server" /></strong><a href="#" onclick="abrirServiciosCliente();return false;">Ver detalle <i class="fa fa-angle-right"></i></a></div></div>
                <div class="x360-summary-kpi x360-kpi-attention"><i class="fa fa-comment-o"></i><div><small>Conversaciones</small><strong><asp:Label ID="lblAtencionesResumenDashboard" runat="server" /></strong><asp:LinkButton ID="lnkKpiConversaciones" runat="server" OnClick="lnkKpiConversaciones_Click">Ver conversaciones <i class="fa fa-angle-right"></i></asp:LinkButton></div></div>
                <div class="x360-summary-kpi x360-kpi-balance"><i class="fa fa-dollar"></i><div><small>Saldo pendiente</small><strong><asp:Label ID="lblSaldoPendienteDashboard" runat="server" /></strong><a href="#" onclick="abrirServiciosCliente();return false;">Ver detalle <i class="fa fa-angle-right"></i></a></div></div>
            </div>
            <div class="x360-summary-subkpis">
                <asp:LinkButton ID="lnkKpiDocumentales" runat="server" OnClick="lnkKpiDocumentales_Click" CssClass="x360-summary-panel" style="padding:10px 12px;text-decoration:none;display:flex;justify-content:space-between;align-items:center;margin:0;"><span style="font-size:12px;color:#3a4f8d;">Eventos doc. / sistema</span><strong style="font-size:14px;color:#102b7d;"><asp:Label ID="lblEventosResumenDashboard" runat="server" Text="0" /></strong></asp:LinkButton>
                <asp:LinkButton ID="lnkKpiCompromisos" runat="server" OnClick="lnkKpiCompromisos_Click" CssClass="x360-summary-panel" style="padding:10px 12px;text-decoration:none;display:flex;justify-content:space-between;align-items:center;margin:0;"><span style="font-size:12px;color:#3a4f8d;">Compromisos (vig./venc.)</span><strong style="font-size:14px;color:#102b7d;"><asp:Label ID="lblCompromisosDashboard" runat="server" Text="0 / 0" /></strong></asp:LinkButton>
                <asp:LinkButton ID="lnkKpiAlertas" runat="server" OnClick="lnkKpiAlertas_Click" CssClass="x360-summary-panel" style="padding:10px 12px;text-decoration:none;display:flex;justify-content:space-between;align-items:center;margin:0;"><span style="font-size:12px;color:#3a4f8d;">Alertas abiertas</span><strong style="font-size:14px;color:#b91c1c;"><asp:Label ID="lblAlertasAbiertasDashboard" runat="server" Text="0" /></strong></asp:LinkButton>
                <asp:LinkButton ID="lnkKpiPreferencias" runat="server" OnClick="lnkKpiPreferencias_Click" CssClass="x360-summary-panel" style="padding:10px 12px;text-decoration:none;display:flex;justify-content:space-between;align-items:center;margin:0;"><span style="font-size:12px;color:#3a4f8d;">Preferencias activas</span><strong style="font-size:14px;color:#102b7d;"><asp:Label ID="lblPreferenciasResumenDashboard" runat="server" Text="0" /></strong></asp:LinkButton>
            </div>
            <div class="x360-summary-followup"><i class="fa fa-exclamation-triangle"></i><span>Cliente con seguimiento pendiente: existen tareas o trámites que requieren atención.</span><button type="button" onclick="abrirGestionesCliente()">Ver seguimiento</button></div>
            <div class="x360-summary-grid">
                <section id="x360AccionesCliente" class="x360-summary-panel"><div class="x360-summary-panel-head"><h3><svg class="x360-summary-icon" viewBox="0 0 24 24" aria-hidden="true"><rect x="4" y="5" width="16" height="15" rx="2"></rect><path d="M8 3v4m8-4v4M8 11h8m-8 4h4"></path></svg> Qué hay que hacer</h3><asp:LinkButton ID="lnkVerTodasAcciones" runat="server" OnClick="lnkKpiCompromisos_Click">Ver todas</asp:LinkButton></div><asp:Repeater ID="rptAccionesResumen" runat="server"><ItemTemplate><div class="x360-action-row"><div><strong><%# Encode(Eval("Titulo")) %></strong><span><%# Encode(Eval("Detalle")) %></span></div><em class='<%# Atributo(Eval("ClaseEstado")) %>'><%# Encode(Eval("Estado")) %></em></div></ItemTemplate></asp:Repeater><asp:Label ID="lblSinAccionesResumen" runat="server" CssClass="x360-summary-empty" Text="Sin compromisos pendientes ni alertas abiertas." Visible="false" /></section>
                <section class="x360-summary-panel"><div class="x360-summary-panel-head"><h3><i class="fa fa-briefcase"></i> Servicios y trámites activos</h3><a href="#" onclick="abrirServiciosCliente();return false;">Ver todos</a></div><div class="x360-summary-service-head"><span><i class="fa fa-sitemap"></i> Línea de servicio</span><span><i class="fa fa-briefcase"></i> Servicio / trámite</span><span><i class="fa fa-flag"></i> Estado</span><span><i class="fa fa-clock-o"></i> Actualización</span></div><asp:Repeater ID="rptServiciosResumen" runat="server"><ItemTemplate><div class="x360-summary-service-row"><span class="x360-service-line"><i class="fa fa-sitemap"></i><%# Encode(Eval("Linea")) %></span><strong><%# Encode(Eval("Servicio")) %></strong><span class="x360-service-status"><%# Encode(Eval("Estado")) %></span><span><i class="fa fa-clock-o"></i> <%# FormatearFecha(Eval("Fecha")) %></span></div></ItemTemplate></asp:Repeater><div class="x360-summary-panel-footer"><i class="fa fa-refresh"></i> Información actualizada desde los servicios del cliente</div></section>
                <section class="x360-summary-panel"><div class="x360-summary-panel-head"><h3><i class="fa fa-bar-chart"></i> Estado financiero</h3><a href="#" onclick="abrirServiciosCliente();return false;">Ver detalle financiero</a></div><div class="x360-summary-finance-visual"><div id="x360FinanceDonutResumen" class="x360-finance-donut" aria-label="Distribución financiera"><span>Resumen</span></div><div class="x360-summary-finance"><div><i class="fa fa-file-text-o"></i><span>Total facturado</span><strong class="x360-summary-finance-value"><asp:Label ID="lblTotalFacturadoDashboard" runat="server" /></strong></div><div><i class="fa fa-check-circle-o"></i><span>Total pagado</span><strong class="x360-summary-finance-value"><asp:Label ID="lblTotalPagadoDashboard" runat="server" /></strong></div><div class="x360-summary-finance-pending"><i class="fa fa-briefcase"></i><span>Pendiente de cobro</span><strong class="x360-summary-finance-value"><asp:Label ID="lblPendienteCobroDashboard" runat="server" /></strong></div></div></div></section>
                <section id="x360GestionesCliente" class="x360-summary-panel"><div class="x360-summary-panel-head"><h3><svg class="x360-summary-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"></path></svg> Últimas conversaciones <span class="x360-conv-count"><asp:Label ID="lblUltimasConvCount" runat="server" Text="0" /></span></h3><asp:LinkButton ID="lnkVerConversacionesResumen" runat="server" OnClick="lnkKpiConversaciones_Click" CssClass="x360-conv-history-link">Ver historial completo</asp:LinkButton></div><div class="x360-conv-list"><asp:Repeater ID="rptUltimasGestiones" runat="server"><ItemTemplate><div class="x360-conv-item"><div class="x360-conv-top"><span class="x360-conv-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8v.5z"></path></svg></span><div class="x360-conv-body"><div class="x360-conv-title-row"><strong><%# Encode(FormatearTituloConversacion(Eval("NaturalezaVisible"), Eval("EtiquetaVisible"), Eval("Titulo"))) %></strong><span class='<%# ClaseEstadoConversacion(Eval("Estado")) %>'><%# Encode(Eval("Estado")) %></span></div><p class="x360-conv-desc" title='<%# Atributo(FormatearDetalleConversacion(Eval("ModuloOrigen"), Eval("Comentario"))) %>'><%# Encode(FormatearDetalleConversacion(Eval("ModuloOrigen"), Eval("Comentario"))) %></p><div class="x360-conv-meta"><%# Encode(FormatearMetaConversacion(Eval("FechaOrden"), Eval("UsuarioNombre"))) %></div></div></div></div></ItemTemplate></asp:Repeater></div><asp:Label ID="lblSinGestionesResumen" runat="server" CssClass="x360-conv-empty" Text="No hay conversaciones registradas para este cliente." Visible="false" /></section>
                <section id="x360AlertasCliente" class="x360-summary-panel"><div class="x360-summary-panel-head"><h3><i class="fa fa-exclamation-circle"></i> Alertas importantes</h3></div><asp:Repeater ID="rptAlertasCliente" runat="server"><ItemTemplate><div class='x360-summary-alert <%# Atributo(Eval("Clase")) %>' role="button" tabindex="0" onclick="abrirAlertaCliente('<%# Atributo(Eval("TipoGestion")) %>','<%# Atributo(Eval("Destino")) %>','<%# Eval("ClienteId") %>','<%# Eval("VendedorId") %>','<%# JavaScript(Eval("VendedorNombre")) %>','<%# JavaScript(Eval("Mensaje")) %>','<%# Eval("DocumentoId") %>');" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();abrirAlertaCliente('<%# Atributo(Eval("TipoGestion")) %>','<%# Atributo(Eval("Destino")) %>','<%# Eval("ClienteId") %>','<%# Eval("VendedorId") %>','<%# JavaScript(Eval("VendedorNombre")) %>','<%# JavaScript(Eval("Mensaje")) %>','<%# Eval("DocumentoId") %>');}"><i class='x360-alert-symbol fa <%# Atributo(Eval("Icono")) %>' aria-hidden="true"></i><div><strong><%# Encode(Eval("Titulo")) %></strong><span><%# Encode(Eval("Detalle")) %></span></div><a href="#" onclick="abrirAlertaCliente('<%# Atributo(Eval("TipoGestion")) %>','<%# Atributo(Eval("Destino")) %>','<%# Eval("ClienteId") %>','<%# Eval("VendedorId") %>','<%# JavaScript(Eval("VendedorNombre")) %>','<%# JavaScript(Eval("Mensaje")) %>','<%# Eval("DocumentoId") %>');return false;"><%# Encode(Eval("Accion")) %> &rsaquo;</a></div></ItemTemplate></asp:Repeater><asp:Label ID="lblSinAlertasCliente" runat="server" CssClass="x360-summary-empty" Text="No hay alertas activas para este cliente." Visible="false" /></section>
            </div>
        </asp:Panel>
        <asp:Panel ID="pnlServiciosTramitesCliente" runat="server" ClientIDMode="Static" CssClass="x360-services-view" Visible="false">
            <div class="x360-services-head"><div class="x360-services-title-wrap"><span class="x360-services-title-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M16 20V4a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16"></path><rect width="20" height="14" x="2" y="6" rx="2"></rect></svg></span><div><h3>Servicios y trámites</h3><p>Consulta los servicios y trámites activos registrados para este cliente.</p></div></div><span class="x360-services-count"><asp:Label ID="lblServiciosDetalleTotal" runat="server" /> registros</span></div>
            <div class="x360-services-toolbar" aria-label="Filtrar por línea de servicio"><asp:LinkButton ID="lnkFiltroServiciosTodos" runat="server" CssClass="x360-services-filter" CommandArgument="" OnClick="lnkFiltroServicios_Click">Todos</asp:LinkButton><asp:LinkButton ID="lnkFiltroServiciosTributaria" runat="server" CssClass="x360-services-filter" CommandArgument="TRIBUTARIA" OnClick="lnkFiltroServicios_Click">Tributaria</asp:LinkButton><asp:LinkButton ID="lnkFiltroServiciosLegales" runat="server" CssClass="x360-services-filter" CommandArgument="LEGALES" OnClick="lnkFiltroServicios_Click">Legales</asp:LinkButton><asp:LinkButton ID="lnkFiltroServiciosContabilidad" runat="server" CssClass="x360-services-filter" CommandArgument="CONTABILIDAD" OnClick="lnkFiltroServicios_Click">Contabilidad</asp:LinkButton><asp:LinkButton ID="lnkFiltroServiciosLaboral" runat="server" CssClass="x360-services-filter" CommandArgument="LABORAL" OnClick="lnkFiltroServicios_Click">Laboral</asp:LinkButton><asp:LinkButton ID="lnkFiltroServiciosMunicipal" runat="server" CssClass="x360-services-filter" CommandArgument="MUNICIPAL" OnClick="lnkFiltroServicios_Click">Municipal</asp:LinkButton><asp:LinkButton ID="lnkFiltroServiciosComplementarios" runat="server" CssClass="x360-services-filter" CommandArgument="COMPLEMENTARIOS" OnClick="lnkFiltroServicios_Click">Complementarios</asp:LinkButton><asp:LinkButton ID="lnkFiltroServiciosOtros" runat="server" CssClass="x360-services-filter" CommandArgument="OTROS" OnClick="lnkFiltroServicios_Click">Otros</asp:LinkButton></div>
            <div id="x360SrvFilters" class="x360-srv-filters">
                <div class="x360-srv-filters-grid">
                    <div class="x360-docs-filter-field"><label for="x360SrvProceso">N° de proceso</label><input id="x360SrvProceso" type="text" class="x360-docs-filter-input" placeholder="Ej. 10243" onkeydown="if(event.key==='Enter'){event.preventDefault();x360AplicarFiltrosServicios();}" /></div>
                    <div class="x360-docs-filter-field"><label for="x360SrvServicio">Servicio</label><select id="x360SrvServicio" class="x360-docs-filter-input"><option value="">Todos</option></select></div>
                    <div class="x360-docs-filter-field"><label for="x360SrvArea">Área actual<span id="x360SrvAreaDot" class="x360-area-filter-dot" aria-hidden="true"></span></label><select id="x360SrvArea" class="x360-docs-filter-input" onchange="x360ActualizarEtapasPorArea();"><option value="">Todas</option></select></div>
                    <div class="x360-docs-filter-field"><label for="x360SrvEtapa">Etapa o proceso</label><select id="x360SrvEtapa" class="x360-docs-filter-input"><option value="">Todas las etapas</option></select></div>
                    <div class="x360-docs-filter-field"><label for="x360SrvEstado">Estado</label><select id="x360SrvEstado" class="x360-docs-filter-input"><option value="">Todos</option></select></div>
                    <div class="x360-docs-filter-field"><label for="x360SrvPeriodo">Período</label><select id="x360SrvPeriodo" class="x360-docs-filter-input"><option value="">Todos</option></select></div>
                    <div class="x360-docs-filter-field"><label for="x360SrvDesde">Fecha de ingreso desde</label><input id="x360SrvDesde" type="date" class="x360-docs-filter-input" /></div>
                    <div class="x360-docs-filter-field"><label for="x360SrvHasta">Fecha de ingreso hasta</label><input id="x360SrvHasta" type="date" class="x360-docs-filter-input" /></div>
                </div>
                <div class="x360-srv-filter-actions">
                    <button type="button" class="x360-srv-btn" onclick="return x360LimpiarFiltrosServicios();">Limpiar</button>
                    <button type="button" class="x360-srv-btn primary" onclick="return x360AplicarFiltrosServicios();">Buscar</button>
                </div>
            </div>
            <div class="x360-services-table"><div class="x360-services-row x360-services-row-head"><span>N.º de proceso</span><span>Línea</span><span>Servicio / trámite</span><span>Período</span><span>Área actual</span><span>Etapa actual</span><span>Fecha de ingreso</span><span>Estado</span><span>Tipo</span><span>Tarifa</span><span>Fecha</span><span>Valor</span><span>Saldo</span><span>Solicitud</span><span>Acción</span></div><asp:Repeater ID="rptServiciosDetalle" runat="server" OnItemCommand="rptServiciosDetalle_ItemCommand"><ItemTemplate><div class='x360-services-row' data-linea='<%# Atributo(Eval("Linea")) %>' data-servicio='<%# Atributo(Eval("Servicio")) %>' data-area='<%# Atributo(Eval("AreaActual")) %>' data-etapa='<%# Atributo(Eval("EtapaActual")) %>' data-estado='<%# Atributo(Eval("EstadoGestion")) %>' data-periodo='<%# Atributo(Eval("Periodo")) %>' data-fecha-ingreso='<%# FechaIso(Eval("FechaIngresoArea")) %>' data-proceso='<%# Atributo(Eval("NumeroProceso")) %>'><span class="x360-service-result" title='<%# Atributo(Eval("NumeroProceso")) %>'><%# Encode(Eval("NumeroProceso")) %></span><span class="x360-service-line-detail"><%# Encode(Eval("Linea")) %></span><strong class="x360-service-name"><%# Encode(Eval("Servicio")) %></strong><span class="x360-service-period"><%# PeriodoHtml(Eval("Periodo")) %></span><span class='<%# ClaseAreaServicio(Eval("AreaActual")) %>'><span class="x360-area-dot" aria-hidden="true"></span><%# Encode(Eval("AreaActual")) %></span><span class="x360-service-stage"><%# EtapaHtml(Eval("EtapaActual"), Eval("AreaActual")) %></span><span class="x360-services-date"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M8 2v4M16 2v4"></path><rect width="18" height="18" x="3" y="4" rx="2"></rect><path d="M3 10h18"></path></svg><%# FormatearFechaIngreso(Eval("FechaIngresoArea")) %></span><span><span class='<%# ClaseEstadoGestion(Eval("EstadoGestion")) %>'><%# Encode(Eval("EstadoGestion")) %></span></span><span class="x360-service-kind"><%# Encode(Eval("Periodicidad")) %></span><span class="x360-services-money"><%# Moneda(Eval("Honorarios")) %></span><span class="x360-services-date"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M8 2v4M16 2v4"></path><rect width="18" height="18" x="3" y="4" rx="2"></rect><path d="M3 10h18"></path></svg><%# FormatearFecha(Eval("Fecha")) %></span><span class="x360-services-money"><%# Moneda(Eval("Valor")) %></span><span class='<%# ClaseSaldoServicio(Eval("Saldo")) %>'><%# Moneda(Eval("Saldo")) %></span><span class='<%# ClaseSolicitudServicio(Eval("EstadoSolicitud")) %>'><%# Encode(Eval("EstadoSolicitud")) %></span><span><asp:LinkButton ID="btnSolicitarBajaX360" runat="server" CssClass="x360-btn-mini x360-service-baja" CommandName="SolicitarBaja" CommandArgument='<%# Eval("VentaId") %>' Visible='<%# PuedeSolicitarBajaFilaX360(Eval("VentaId")) %>' CausesValidation="false" ToolTip="Solicitar baja de este servicio"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><path d="m9.5 12.5 5 5M14.5 12.5l-5 5"></path></svg>Solicitar baja</asp:LinkButton></span></div></ItemTemplate></asp:Repeater><div id="x360SrvEmptyFiltro" class="x360-services-empty" style="display:none;">No existen servicios que coincidan con los filtros seleccionados.</div><asp:Label ID="lblSinServiciosDetalle" runat="server" CssClass="x360-services-empty" Text="Este cliente no registra servicios ni trámites activos." Visible="false" /></div>
        </asp:Panel>
        <asp:Panel ID="pnlCotizacionesCliente" runat="server" CssClass="x360-quotes-view" Visible="false">
            <div class="x360-quotes-head"><div class="x360-quotes-title-wrap"><span class="x360-quotes-title-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line><polyline points="10 9 9 9 8 9"></polyline></svg></span><div><h3>Cotizaciones</h3><p>Consulta las cotizaciones registradas para este cliente.</p></div></div><span class="x360-quotes-count"><asp:Label ID="lblCotizacionesDetalleTotal" runat="server" /> registros</span></div>
            <div class="x360-quotes-table"><div class="x360-quotes-row x360-quotes-row-head"><span>N.º cotización</span><span>Línea</span><span>Servicio</span><span>Período</span><span>Tipo</span><span>Fecha</span><span class="x360-quotes-col-right">Valor</span><span>Estado</span><span>Aprobación</span></div><asp:Repeater ID="rptCotizacionesCliente" runat="server"><ItemTemplate><div class="x360-quotes-row"><strong class="x360-quote-num"><%# Encode(Eval("Numero")) %></strong><span class="x360-quote-line"><%# Encode(Eval("Linea")) %></span><strong class="x360-quote-service"><%# Encode(Eval("Servicio")) %></strong><span class="x360-quote-period"><%# Encode(Eval("Periodo")) %></span><span><span class="x360-quote-type"><%# Encode(Eval("Tipo")) %></span></span><span class="x360-quote-date"><svg viewBox="0 0 24 24" aria-hidden="true"><rect width="18" height="18" x="3" y="4" rx="2" ry="2"></rect><line x1="16" y1="2" x2="16" y2="6"></line><line x1="8" y1="2" x2="8" y2="6"></line><line x1="3" y1="10" x2="21" y2="10"></line></svg><%# FormatearFecha(Eval("Fecha")) %></span><strong class="x360-quote-money"><%# Moneda(Eval("Valor")) %></strong><span><span class="x360-quote-state"><%# Encode(Eval("Estado")) %></span></span><span><span class="x360-quote-approval"><%# Encode(Eval("Aprobacion")) %></span></span></div></ItemTemplate></asp:Repeater><asp:Label ID="lblSinCotizacionesCliente" runat="server" CssClass="x360-quotes-empty" Text="Este cliente no registra cotizaciones." Visible="false" /></div>
        </asp:Panel>
        <asp:Panel ID="pnlPagosCobranzaCliente" runat="server" ClientIDMode="Static" CssClass="x360-payments-view" Visible="false">
            <div class="x360-payments-head"><div class="x360-payments-title-wrap"><span class="x360-payments-title-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M19 7V4a1 1 0 0 0-1-1H5a2 2 0 0 0 0 4h15a1 1 0 0 1 1 1v4h-3a2 2 0 0 0 0 4h3a1 1 0 0 0 1-1v-2a1 1 0 0 0-1-1"></path><path d="M3 5v14a2 2 0 0 0 2 2h15a1 1 0 0 0 1-1v-4"></path></svg></span><div><h3>Pagos y cobranzas</h3><p>Consulta el estado de cuenta y los documentos pendientes del cliente.</p></div></div><span class="x360-payments-count"><asp:Label ID="lblPagosCobranzaTotal" runat="server" /> documentos</span></div>
            <div class="x360-payments-summary"><div class="x360-payment-summary-card"><small>Cliente</small><strong><asp:Label ID="lblPagosCobranzaCliente" runat="server" /></strong><span class="x360-payment-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><circle cx="12" cy="8" r="3.5"></circle><path d="M4.5 20c.8-4 3.4-6 7.5-6s6.7 2 7.5 6"></path></svg></span></div><div class="x360-payment-summary-card"><small>Total pendiente</small><strong><asp:Label ID="lblPagosCobranzaPendiente" runat="server" /></strong><span class="x360-payment-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M12 3v18M16 7.5c0-1.6-1.8-2.5-4-2.5S8 5.9 8 7.5 9.8 10 12 10s4 1 4 2.5S14.2 15 12 15s-4-.9-4-2.5"></path></svg></span></div><div class="x360-payment-summary-card"><small>Documentos vencidos</small><strong><asp:Label ID="lblPagosCobranzaVencidos" runat="server" /></strong><span class="x360-payment-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M12 4 21 20H3L12 4Z"></path><path d="M12 9v5m0 3h.01"></path></svg></span></div></div>
            <div class="x360-payment-documents"><div class="x360-payment-row x360-payment-row-head"><span>Documento</span><span>Emisión</span><span>Vencimiento</span><span>Saldo pendiente</span><span>Estado</span><span>Días mora</span></div><asp:Repeater ID="rptPagosCobranzaCliente" runat="server"><ItemTemplate><div class="x360-payment-row"><strong class="x360-payment-doc"><%# Encode(Eval("NumeroDocumento")) %></strong><span class="x360-payment-date"><%# FormatearFecha(Eval("FechaEmision")) %></span><span class="x360-payment-date"><%# FormatearFecha(Eval("FechaVencimiento")) %></span><span class="x360-payment-money"><%# Moneda(Eval("SaldoPendiente")) %></span><span><span class='<%# ClaseEstadoCobranza(Eval("EstadoCobranza")) %>'><%# Encode(Eval("EstadoCobranza")) %></span></span><%# MoraHtml(Eval("DiasMora")) %></div></ItemTemplate></asp:Repeater><asp:Label ID="lblSinPagosCobranzaCliente" runat="server" CssClass="x360-payment-empty" Text="Este cliente no registra documentos pendientes." Visible="false" /></div>
        </asp:Panel>
        <asp:Panel ID="pnlDocumentosCliente" runat="server" ClientIDMode="Static" CssClass="x360-documents-view" Visible="false">
            <div class="x360-documents-head">
                <div class="x360-documents-title-wrap">
                    <span class="x360-documents-icon" aria-hidden="true">
                        <svg viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line></svg>
                    </span>
                    <div>
                        <h3>Documentos <span id="x360DocsTotalPill" class="x360-docs-count-pill"></span></h3>
                        <p>Archivos de <asp:Label ID="lblDocumentosCliente" runat="server" />. Consulta su origen, venta y estado en modo de solo lectura.</p>
                    </div>
                </div>
                <asp:Button ID="btnActualizarDocumentos" runat="server" Text="Actualizar documentos" CssClass="x360-btn x360-docs-btn-sm" OnClick="ActualizarDocumentos_Click" />
            </div>

            <div id="x360DocsSummary" class="x360-docs-summary"></div>

            <div id="x360DocsFilters" class="x360-docs-toolbar">
                <div class="x360-docs-search-row">
                    <div class="x360-docs-search-wrap">
                        <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="11" cy="11" r="8"></circle><line x1="21" y1="21" x2="16.65" y2="16.65"></line></svg>
                        <input id="x360DocSearch" type="search" class="x360-docs-search-input" placeholder="Buscar por documento, archivo, venta o proceso..." />
                    </div>
                    <span id="x360DocFilterCount" class="x360-docs-filter-count"></span>
                    <button type="button" id="x360DocClear" class="x360-docs-clear-link" onclick="x360LimpiarFiltrosDocs()">Limpiar</button>
                    <button type="button" id="btnToggleFiltrosDocs" class="x360-btn x360-docs-btn-sm" onclick="x360ToggleFiltrosDocs()" aria-expanded="false">
                        <svg viewBox="0 0 24 24" aria-hidden="true"><polygon points="22 3 2 3 10 12.46 10 19 14 21 14 12.46 22 3"></polygon></svg>
                        Filtros
                    </button>
                </div>
                <div id="x360DocsFiltersExtra" class="x360-docs-filters-extra">
                    <div class="x360-docs-filter-field">
                        <label for="x360DocTipo">Tipo de documento</label>
                        <select id="x360DocTipo" class="x360-docs-filter-input"><option value="">Todos</option></select>
                    </div>
                    <div class="x360-docs-filter-field">
                        <label for="x360DocEstado">Estado</label>
                        <select id="x360DocEstado" class="x360-docs-filter-input"><option value="">Todos</option></select>
                    </div>
                    <div class="x360-docs-filter-field">
                        <label for="x360DocServicio">Servicio</label>
                        <select id="x360DocServicio" class="x360-docs-filter-input"><option value="">Todos</option></select>
                    </div>
                </div>
            </div>

            <div class="x360-documents-table"><table><thead><tr><th>Documento</th><th>Venta</th><th>Proceso de la venta</th><th>Servicio</th><th>Origen / registro</th><th>Fecha / registrado por</th><th>Estado</th><th>Consulta</th></tr></thead><tbody id="x360DocsTbody">
                <asp:Repeater ID="rptDocumentosCliente" runat="server"><ItemTemplate><tr
                    data-tipo='<%# Atributo(Eval("TipoVisible")) %>'
                    data-nombre='<%# Atributo(Eval("NombreVisible")) %>'
                    data-venta='<%# Atributo(Eval("VentaVisible")) %>'
                    data-proceso='<%# Atributo(Eval("ProcesoVisible")) %>'
                    data-servicio='<%# Atributo(Eval("ServicioVisible")) %>'
                    data-origen='<%# Atributo(Eval("OrigenVisible")) %>'
                    data-estado='<%# Atributo(Eval("Estado")) %>'>
                    <td><div class="x360-doc-cell"><span class="x360-doc-type-icon" aria-hidden="true"><svg class="x360-doc-svg" viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline></svg></span><div class="x360-doc-info"><div class="x360-doc-title-row"><strong><%# Encode(Eval("TipoVisible")) %></strong><span class="x360-doc-ext" style="display:none;"></span></div><span class="x360-doc-filename" title='<%# Atributo(Eval("NombreVisible")) %>'><%# Encode(Eval("NombreVisible")) %></span></div></div></td>
                    <td><%# Encode(Eval("VentaVisible")) %></td>
                    <td><strong><%# Encode(Eval("ProcesoVisible")) %></strong></td>
                    <td class="x360-document-service"><%# Encode(Eval("ServicioVisible")) %></td>
                    <td><%# Encode(Eval("OrigenVisible")) %><small>Registro #<%# Encode(Eval("DocumentoId")) %></small></td>
                    <td><%# FormatearFecha(Eval("Fecha")) %><small><%# Encode(Eval("Usuario")) %></small></td>
                    <td><span class="x360-doc-badge is-neutral"><%# Encode(Eval("Estado")) %></span></td>
                    <td><a class='<%# String.IsNullOrWhiteSpace(Convert.ToString(Eval("VistaUrl"))) ? "x360-btn x360-doc-preview-btn is-disabled" : "x360-btn x360-doc-preview-btn" %>' href='<%# Atributo(Eval("VistaUrl")) %>' data-nombre='<%# Atributo(Eval("NombreVisible")) %>' title='<%# "Previsualizar " + Atributo(Eval("NombreVisible")) %>' target="_blank" rel="noopener" onclick="if(this.classList.contains('is-disabled'))return false;previsualizarDocumento(this);return false;"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path><circle cx="12" cy="12" r="3"></circle></svg> Previsualizar</a></td>
                </tr></ItemTemplate></asp:Repeater>
            </tbody></table>
            <div id="x360DocFilterEmpty" class="x360-empty" style="display:none;">No se encontraron documentos que coincidan con los filtros seleccionados.</div>
            <asp:Label ID="lblSinDocumentosCliente" runat="server" CssClass="x360-empty" Visible="false" Text="Este cliente no tiene documentos registrados." /></div>
            <div class="x360-documents-pager"><asp:Label ID="lblPaginaDocumentos" runat="server" /><div><asp:Button ID="btnDocumentosAnterior" runat="server" Text="Anterior" CssClass="x360-btn" OnClick="CambiarPaginaDocumentos_Click" CommandArgument="-1" /> <asp:Button ID="btnDocumentosSiguiente" runat="server" Text="Siguiente" CssClass="x360-btn" OnClick="CambiarPaginaDocumentos_Click" CommandArgument="1" /></div></div>
        </asp:Panel>
        <div id="x360DocumentoModal" class="x360-document-modal" role="dialog" aria-modal="true" aria-labelledby="x360DocumentoTitulo" onclick="if(event.target===this) cerrarDocumentoCliente()"><div class="x360-document-preview"><header><h3 id="x360DocumentoTitulo">Documento</h3><button id="x360DocumentoCerrar" type="button" class="x360-btn" onclick="cerrarDocumentoCliente()">Cerrar</button></header><iframe id="x360DocumentoVisor" title="Vista de documento en solo lectura" src="about:blank" referrerpolicy="no-referrer"></iframe></div></div>
        <asp:Panel ID="pnlAvisoCliente" runat="server" CssClass="x360-hub-alert" Visible="false"><i class="fa fa-info"></i><span>Registra y consulta las gestiones, servicios, trámites y estado financiero de este cliente.</span></asp:Panel>
        <asp:Panel ID="pnlMensaje" runat="server" Visible="false"></asp:Panel>
        <div id="x360GestionesClienteVista" class="x360-grid">
            <div>
                <div class="x360-gestion-actions"><div class="x360-gestion-actions-head"><span class="x360-gestion-actions-icon">✓</span><div><strong>Acciones pendientes</strong><small>Selecciona una acción para registrarla como gestión.</small></div></div><button type="button" onclick="seleccionarTipoGestion('Llamada de seguimiento')"><span class="x360-gestion-phone">☎</span>Llamar para seguimiento</button><button type="button" onclick="seleccionarTipoGestion('Seguimiento de cobranza')"><span class="x360-gestion-money">$</span>Seguimiento de cobranza</button><button type="button" onclick="seleccionarTipoGestion('Revisión de servicios activos')"><span class="x360-gestion-review">⌕</span>Revisar servicios activos</button></div>
                <asp:Panel ID="pnlAgregarComentario" runat="server" CssClass="x360-card" Visible="false">
                    <h3 id="nueva-atencion" class="x360-panel-title"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><path d="M21 11.5a8 8 0 0 1-8.5 8A9 9 0 0 1 8 18l-5 2 1.7-4A8 8 0 1 1 21 11.5Z"></path><path d="M8 11h8m-8 3h5"></path></svg>Registrar interacción</h3>
                    <asp:HiddenField ID="hfOperacionId" runat="server" />
                    <div class="x360-context-badge">
                        <span><strong>Cliente:</strong> <asp:Label ID="lblClienteFormulario" runat="server" /></span>
                        <span class="x360-muted"><strong>Área:</strong> <asp:Label ID="lblAreaRegistro" runat="server" /></span>
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label">Contexto de la conversación <span class="x360-required">*</span></label>
                        <asp:RadioButtonList ID="rblContextoInteraccion" runat="server" RepeatLayout="Flow" CssClass="x360-radio-group" onchange="x360ActualizarContexto()">
                            <asp:ListItem Value="GENERAL" Text="Conversación general del cliente (sin venta)" Selected="True" />
                            <asp:ListItem Value="VENTA" Text="Conversación sobre una venta del cliente" />
                        </asp:RadioButtonList>
                    </div>
                    <div id="x360GrupoVenta" class="x360-form-group x360-is-hidden">
                        <label class="x360-label" for="<%= ddlVentaInteraccion.ClientID %>">Venta del cliente <span class="x360-required">*</span></label>
                        <asp:DropDownList ID="ddlVentaInteraccion" runat="server" CssClass="x360-input" onchange="x360ActualizarContexto()" />
                        <div id="x360VentaMeta" class="x360-venta-meta x360-is-hidden">
                            <strong>Contexto derivado de la venta</strong>
                            <div>Proceso: <span id="x360VentaProceso"></span></div>
                            <div>Servicio: <span id="x360VentaServicio"></span></div>
                        </div>
                    </div>
                    <div class="x360-form-row">
                        <div class="x360-form-group">
                            <label class="x360-label" for="<%= ddlContactoInteraccion.ClientID %>">Contacto <span class="x360-muted">(opcional)</span></label>
                            <asp:DropDownList ID="ddlContactoInteraccion" runat="server" CssClass="x360-input" />
                        </div>
                        <div class="x360-form-group">
                            <label class="x360-label" for="<%= txtFechaConversacion.ClientID %>">Fecha y hora de conversación</label>
                            <asp:TextBox ID="txtFechaConversacion" runat="server" TextMode="DateTimeLocal" CssClass="x360-input" />
                        </div>
                    </div>
                    <div class="x360-form-row">
                        <div class="x360-form-group">
                            <label class="x360-label" for="<%= ddlCanalInteraccion.ClientID %>">Canal <span class="x360-required">*</span></label>
                            <asp:DropDownList ID="ddlCanalInteraccion" runat="server" CssClass="x360-input" onchange="x360ActualizarOpcionesPorCanal(true)" />
                        </div>
                        <div class="x360-form-group">
                            <label class="x360-label" for="<%= ddlMotivoInteraccion.ClientID %>">Motivo <span class="x360-required">*</span></label>
                            <asp:DropDownList ID="ddlMotivoInteraccion" runat="server" CssClass="x360-input" onchange="x360ActualizarOtros(true)" />
                        </div>
                    </div>
                    <div id="x360GrupoCanalOtro" class="x360-form-group x360-is-hidden">
                        <label class="x360-label" for="<%= txtCanalOtro.ClientID %>">Especifique otro canal <span class="x360-required">*</span></label>
                        <asp:TextBox ID="txtCanalOtro" runat="server" MaxLength="100" CssClass="x360-input" placeholder="Ej. Telegram, presencial en sucursal..." />
                    </div>
                    <div id="x360GrupoMotivoOtro" class="x360-form-group x360-is-hidden">
                        <label class="x360-label" for="<%= txtMotivoOtro.ClientID %>">Especifique otro motivo <span class="x360-required">*</span></label>
                        <asp:TextBox ID="txtMotivoOtro" runat="server" MaxLength="200" CssClass="x360-input" placeholder="Describe el motivo de la conversación..." />
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label" for="<%= txtTituloInteraccion.ClientID %>">Título / asunto <span class="x360-required">*</span></label>
                        <asp:TextBox ID="txtTituloInteraccion" runat="server" MaxLength="120" CssClass="x360-input" placeholder="Resumen breve de hasta 120 caracteres" />
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label" for="x360EditorNota">Resumen de la conversación <span class="x360-required">*</span></label>
                        <div class="x360-template-bar">
                            <select id="x360PlantillaNota" class="x360-input" aria-label="Plantilla de nota">
                                <option value="">Plantilla opcional...</option>
                                <option value="llamada">Llamada</option>
                                <option value="reunion">Reunión</option>
                                <option value="devolucion">Seguimiento de devolución</option>
                                <option value="reclamo">Reclamo</option>
                            </select>
                            <button type="button" class="x360-btn-mini" onclick="x360InsertarPlantilla('x360EditorNota','x360PlantillaNota','<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')">Insertar</button>
                        </div>
                        <div class="x360-editor-wrap">
                            <div class="x360-editor-toolbar" role="toolbar" aria-label="Formato de nota" onmousedown="if(event.target&&event.target.closest&&event.target.closest('.x360-editor-btn'))event.preventDefault();">
                                <button type="button" class="x360-editor-btn" data-cmd="formatBlock" data-val="h3" aria-pressed="false" aria-label="Título H3" title="Título (H3)" onclick="x360AplicarFormato('x360EditorNota','formatBlock','h3','<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')">H3</button>
                                <button type="button" class="x360-editor-btn" data-cmd="formatBlock" data-val="h4" aria-pressed="false" aria-label="Subtítulo H4" title="Subtítulo (H4)" onclick="x360AplicarFormato('x360EditorNota','formatBlock','h4','<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')">H4</button>
                                <button type="button" class="x360-editor-btn" data-cmd="bold" aria-pressed="false" aria-label="Negrita" title="Negrita" onclick="x360AplicarFormato('x360EditorNota','bold',null,'<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')">B</button>
                                <button type="button" class="x360-editor-btn" data-cmd="italic" aria-pressed="false" aria-label="Cursiva" title="Cursiva" onclick="x360AplicarFormato('x360EditorNota','italic',null,'<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')"><em>I</em></button>
                                <button type="button" class="x360-editor-btn" data-cmd="underline" aria-pressed="false" aria-label="Subrayado" title="Subrayado" onclick="x360AplicarFormato('x360EditorNota','underline',null,'<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')"><u>U</u></button>
                                <button type="button" class="x360-editor-btn" data-cmd="insertUnorderedList" aria-pressed="false" aria-label="Lista con viñetas" title="Lista con viñetas" onclick="x360AplicarFormato('x360EditorNota','insertUnorderedList',null,'<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')"><svg viewBox="0 0 24 24" aria-hidden="true"><line x1="8" y1="6" x2="21" y2="6"></line><line x1="8" y1="12" x2="21" y2="12"></line><line x1="8" y1="18" x2="21" y2="18"></line><line x1="3" y1="6" x2="3.01" y2="6"></line><line x1="3" y1="12" x2="3.01" y2="12"></line><line x1="3" y1="18" x2="3.01" y2="18"></line></svg></button>
                                <button type="button" class="x360-editor-btn" data-cmd="insertOrderedList" aria-pressed="false" aria-label="Lista numerada" title="Lista numerada" onclick="x360AplicarFormato('x360EditorNota','insertOrderedList',null,'<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')"><svg viewBox="0 0 24 24" aria-hidden="true"><line x1="10" y1="6" x2="21" y2="6"></line><line x1="10" y1="12" x2="21" y2="12"></line><line x1="10" y1="18" x2="21" y2="18"></line><path d="M4 6h1v4"></path><path d="M4 10h2"></path><path d="M6 18H4c0-1 2-2 2-3s-1-1.5-2-1"></path></svg></button>
                                <button type="button" class="x360-editor-btn" aria-label="Insertar tabla" title="Insertar tabla sencilla" onclick="x360AplicarFormato('x360EditorNota','TABLE',null,'<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 3v18"></path><rect width="18" height="18" x="3" y="3" rx="2"></rect><path d="M3 9h18"></path><path d="M3 15h18"></path></svg></button>
                                <button type="button" class="x360-editor-btn" aria-label="Limpiar formato" title="Limpiar formato" onclick="x360AplicarFormato('x360EditorNota','CLEAR',null,'<%= hfResumenHtml.ClientID %>','<%= txtComentario.ClientID %>','x360ContadorNota')"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="m7 21-4.3-4.3c-1-1-1-2.5 0-3.4l9.6-9.6c1-1 2.5-1 3.4 0l5.6 5.6c1 1 1 2.5 0 3.4L13 21"></path><path d="M22 21H7"></path><path d="m5 11 9 9"></path></svg></button>
                            </div>
                            <div id="x360EditorNota" class="x360-rich-editor" contenteditable="true" data-placeholder="Escribe aquí los detalles relevantes de la conversación..." onkeyup="x360ActualizarEstadoToolbar('x360EditorNota')" onmouseup="x360ActualizarEstadoToolbar('x360EditorNota')" onfocus="x360ActualizarEstadoToolbar('x360EditorNota')" oninput="x360ActualizarEstadoToolbar('x360EditorNota')"></div>
                        </div>
                        <asp:HiddenField ID="hfResumenHtml" runat="server" ValidateRequestMode="Disabled" />
                        <asp:TextBox ID="txtComentario" runat="server" TextMode="MultiLine" style="display:none;" />
                        <div class="x360-editor-counter"><span id="x360ContadorNota">0 / 2.000 caracteres</span><span>Máximo 2.000 caracteres de texto</span></div>
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label" for="<%= ddlEstado.ClientID %>">Estado de seguimiento <span class="x360-required">*</span></label>
                        <asp:DropDownList ID="ddlEstado" runat="server" CssClass="x360-input" onchange="x360ActualizarOtros(false)" />
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label" for="<%= txtAcuerdosInteraccion.ClientID %>">Acuerdos / próxima acción <span id="x360AcuerdosReq" class="x360-required">*</span></label>
                        <asp:TextBox ID="txtAcuerdosInteraccion" runat="server" TextMode="MultiLine" MaxLength="1000" CssClass="x360-input x360-textarea" placeholder="Obligatorio cuando queda En seguimiento..." />
                        <p class="x360-help">Máximo 1.000 caracteres.</p>
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label" for="<%= fuAdjunto.ClientID %>">Subir respaldo nuevo <span class="x360-muted">(opcional)</span></label>
                        <div class="x360-file-wrap">
                            <asp:FileUpload ID="fuAdjunto" runat="server" CssClass="x360-file x360-file-native" onchange="var n=this.files&&this.files.length?this.files[0].name:'Ningún archivo seleccionado';var el=document.getElementById('x360FileSelectedName');if(el)el.textContent=n;" />
                            <button type="button" class="x360-file-trigger" onclick="document.getElementById('<%= fuAdjunto.ClientID %>').click()"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"></path><polyline points="17 8 12 3 7 8"></polyline><line x1="12" y1="3" x2="12" y2="15"></line></svg>Seleccionar archivo</button>
                            <span id="x360FileSelectedName" class="x360-file-name">Ningún archivo seleccionado</span>
                        </div>
                        <p class="x360-help">PDF, Word, Excel, imagen o ZIP. Máximo 10 MB. Se conservará también en Documentos.</p>
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label">Vincular documentos existentes del cliente <span class="x360-muted">(opcional)</span></label>
                        <div class="x360-docs-picker">
                            <asp:Repeater ID="rptDocumentosVincular" runat="server">
                                <ItemTemplate>
                                    <div class="x360-doc-pick-item">
                                        <div class="x360-doc-pick-left">
                                            <div class="x360-doc-pick-chk">
                                                <asp:CheckBox ID="chkDoc" runat="server" />
                                                <asp:HiddenField ID="hfDocKey" runat="server" Value='<%# Eval("Clave") %>' />
                                            </div>
                                            <div class="x360-doc-pick-body">
                                                <div class="x360-doc-pick-title"><%# Encode(Eval("NombreVisible")) %></div>
                                                <div class="x360-doc-pick-meta">
                                                    <span class='<%# "x360-doc-origin-badge " + Eval("ClaseOrigen") %>'><%# Encode(Eval("OrigenVisible")) %></span>
                                                    <span class="x360-doc-ext-badge"><%# Encode(Eval("ExtensionBadge")) %></span>
                                                    <span><strong><%# Encode(Eval("TipoVisible")) %></strong></span>
                                                    <span>&middot; <%# Encode(Eval("ProcesoVisible")) %></span>
                                                    <span>&middot; <%# Encode(Eval("FechaVisible")) %></span>
                                                </div>
                                                <asp:PlaceHolder ID="phDocExtra" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("ServicioVisible"))) || !String.IsNullOrEmpty(Convert.ToString(Eval("UsuarioVisible"))) %>'>
                                                    <div class="x360-doc-pick-sub"><%# Encode(Eval("ServicioVisible")) %><%# (!String.IsNullOrEmpty(Convert.ToString(Eval("ServicioVisible"))) && !String.IsNullOrEmpty(Convert.ToString(Eval("UsuarioVisible")))) ? " · " : "" %><%# !String.IsNullOrEmpty(Convert.ToString(Eval("UsuarioVisible"))) ? "Cargado por: " + Encode(Eval("UsuarioVisible")) : "" %></div>
                                                </asp:PlaceHolder>
                                            </div>
                                        </div>
                                        <div class="x360-doc-pick-actions">
                                            <a class="x360-btn x360-doc-preview-btn" href='<%# Atributo(Eval("VistaUrl")) %>' data-nombre='<%# Atributo(Eval("NombreVisible")) %>' onclick="previsualizarDocumento(this);return false;" title="Previsualizar documento">
                                                <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Z"></path><circle cx="12" cy="12" r="3"></circle></svg>
                                                Ver
                                            </a>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <asp:Label ID="lblSinDocumentosVincular" runat="server" CssClass="x360-help" Visible="false" Text="Este cliente aún no tiene documentos en el catálogo." />
                        </div>
                    </div>
                    <div class="x360-form-group">
                        <label class="x360-label">Etiquetas <span class="x360-muted">(opcional)</span></label>
                        <div class="x360-docs-picker" style="max-height:105px;">
                            <asp:CheckBoxList ID="cblEtiquetasInteraccion" runat="server" CssClass="x360-docs-checklist" RepeatLayout="Flow" />
                            <asp:Label ID="lblSinEtiquetasCatalogo" runat="server" CssClass="x360-help" Visible="false" Text="Sin etiquetas configuradas." />
                        </div>
                    </div>
                    <asp:DropDownList ID="ddlTipoAtencion" runat="server" Visible="false" />
                    <asp:Button ID="btnGuardar" runat="server" Text="Guardar interacción" CssClass="x360-btn x360-btn-primary" style="width:100%" OnClientClick="return x360PrepararGuardado(this);" OnClick="btnGuardar_Click" />
                </asp:Panel>
            </div>
            <div>
                <asp:Panel ID="pnlHistorial" runat="server" CssClass="x360-card" Visible="false">
                    <div class="x360-panel-head"><h3 class="x360-panel-title"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><path d="M3 12a9 9 0 1 0 3-6.7"></path><path d="M3 4v5h5m4-5v8l5 3"></path></svg>Línea de tiempo</h3><div><label class="x360-label" style="display:inline;margin-right:6px">Filtrar:</label><asp:DropDownList ID="ddlFiltroHistorial" runat="server" CssClass="x360-input x360-filter" AutoPostBack="true" OnSelectedIndexChanged="ddlFiltroHistorial_SelectedIndexChanged" /></div></div>
                    <div class="x360-timeline-tabs" role="tablist" aria-label="Vistas del historial">
                        <asp:LinkButton ID="lnkVistaConversaciones" runat="server" CssClass="x360-timeline-tab is-active" CommandArgument="CONVERSACIONES" OnClick="lnkVistaHistorial_Click">Conversaciones</asp:LinkButton>
                        <asp:LinkButton ID="lnkVistaActividadCompleta" runat="server" CssClass="x360-timeline-tab" CommandArgument="TODAS" OnClick="lnkVistaHistorial_Click">Actividad completa</asp:LinkButton>
                        <asp:LinkButton ID="lnkVistaDocumentales" runat="server" CssClass="x360-timeline-tab" CommandArgument="DOCUMENTALES" OnClick="lnkVistaHistorial_Click">Eventos documentales</asp:LinkButton>
                    </div>
                    <div class="x360-search-bar">
                        <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                            <asp:TextBox ID="txtFiltroTexto" runat="server" CssClass="x360-input" style="flex:1;min-width:200px;" placeholder="Buscar en título, resumen, acuerdos o nombre de documentos..." />
                            <asp:Button ID="btnAplicarFiltros" runat="server" Text="Buscar" CssClass="x360-btn x360-btn-primary" OnClick="btnAplicarFiltros_Click" />
                            <asp:LinkButton ID="lnkLimpiarFiltros" runat="server" CssClass="x360-btn-mini" OnClick="lnkLimpiarFiltros_Click">Limpiar filtros</asp:LinkButton>
                        </div>
                        <div class="x360-search-grid">
                            <asp:TextBox ID="txtFiltroDesde" runat="server" TextMode="Date" CssClass="x360-input" title="Desde fecha" />
                            <asp:TextBox ID="txtFiltroHasta" runat="server" TextMode="Date" CssClass="x360-input" title="Hasta fecha" />
                            <asp:DropDownList ID="ddlFiltroCanal" runat="server" CssClass="x360-input" />
                            <asp:DropDownList ID="ddlFiltroMotivo" runat="server" CssClass="x360-input" />
                            <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="x360-input" />
                            <asp:DropDownList ID="ddlFiltroAutor" runat="server" CssClass="x360-input" />
                            <asp:DropDownList ID="ddlFiltroVenta" runat="server" CssClass="x360-input" />
                            <asp:DropDownList ID="ddlFiltroEtiqueta" runat="server" CssClass="x360-input" />
                        </div>
                        <asp:Label ID="lblFiltrosActivos" runat="server" CssClass="x360-help" Visible="false" style="margin-top:6px;display:block;" />
                    </div>
                    <asp:Repeater ID="rptGruposFecha" runat="server" OnItemDataBound="rptGruposFecha_ItemDataBound">
                        <HeaderTemplate><div class="x360-date-groups"></HeaderTemplate>
                        <ItemTemplate>
                            <div class='<%# Convert.ToBoolean(Eval("ExpandidoPorDefecto")) ? "x360-date-group is-open" : "x360-date-group" %>'>
                                <button type="button" class="x360-date-group-head" aria-expanded='<%# Convert.ToBoolean(Eval("ExpandidoPorDefecto")) ? "true" : "false" %>' onclick="x360ToggleGrupoFecha(this)">
                                    <span class="x360-date-group-left">
                                        <span class="x360-date-group-cal" aria-hidden="true"><i class="fa fa-calendar"></i></span>
                                        <span class="x360-date-group-title"><%# Encode(Eval("FechaTitulo")) %></span>
                                    </span>
                                    <span class="x360-date-group-right">
                                        <span class="x360-date-group-count"><%# Encode(Eval("CantidadTexto")) %></span>
                                        <i class="fa fa-chevron-down x360-date-group-chevron" aria-hidden="true"></i>
                                    </span>
                                </button>
                                <div class="x360-date-group-body">
                                    <asp:Repeater ID="rptHistorial" runat="server" OnItemDataBound="rptHistorial_ItemDataBound" OnItemCommand="rptHistorial_ItemCommand"><HeaderTemplate><div class="x360-timeline"></HeaderTemplate><ItemTemplate><div class="x360-timeline-item"><div class="x360-timeline-dot"></div><div class="x360-timeline-content"><div class="x360-timeline-head"><div class="x360-user"><div class="x360-user-avatar"><%# Iniciales(Eval("UsuarioNombre")) %></div><div><div class="x360-user-name"><%# Encode(Eval("UsuarioNombre")) %></div><span class="x360-user-area">Área: <%# Encode(Eval("UsuarioArea")) %></span></div></div><div class="x360-timeline-actions"><div class="x360-date"><i class="fa fa-clock-o"></i> <%# FormatearFecha(Eval("FechaOrden")) %></div><button type="button" class="x360-icon-button x360-activity-detail" title="Ver detalle" aria-label="Ver detalle" onclick="mostrarAtencion(this)" data-usuario='<%# Atributo(Eval("UsuarioNombre")) %>' data-fecha='<%# Atributo(FormatearFecha(Eval("FechaOrden"))) %>' data-tipo='<%# Atributo(Eval("EtiquetaVisible")) %>' data-estado='<%# Atributo(EstadoTexto(Eval("Estado"))) %>' data-naturaleza='<%# Atributo(Eval("NaturalezaVisible")) %>' data-contexto='<%# Atributo(Eval("ContextoVentaVisible")) %>' data-contacto='<%# Atributo(Eval("ContactoVisible")) %>' data-titulo='<%# Atributo(Eval("Titulo")) %>' data-comentario='<%# Atributo(Eval("Comentario")) %>' data-tiene-html='<%# String.IsNullOrWhiteSpace(Convert.ToString(Eval("ResumenHtml"))) ? "0" : "1" %>' data-acuerdos='<%# Atributo(Eval("Acuerdos")) %>' data-archivo-nombre='<%# Atributo(Eval("ArchivoNombre")) %>' data-archivo-ruta='<%# Atributo(Eval("DocumentoVisorUrl")) %>'><svg class="x360-eye-svg" viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Z" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"></path><circle cx="12" cy="12" r="3" fill="currentColor"></circle></svg></button></div></div><div class="x360-tags"><span class='<%# Eval("ClaseNaturaleza") %>'><%# Encode(Eval("NaturalezaVisible")) %></span><span class="x360-tag"><%# Encode(Eval("EtiquetaVisible")) %></span><asp:PlaceHolder ID="phContextoVenta" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("ContextoVentaVisible"))) %>'><span class="x360-tag"><%# Encode(Eval("ContextoVentaVisible")) %></span></asp:PlaceHolder><asp:PlaceHolder ID="phContacto" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("ContactoVisible"))) %>'><span class="x360-tag">Contacto: <%# Encode(Eval("ContactoVisible")) %></span></asp:PlaceHolder><span class='<%# ClaseEstado(Eval("Estado")) %>'><%# EstadoTexto(Eval("Estado")) %></span><asp:Repeater ID="rptEtiquetasInteraccion" runat="server"><ItemTemplate><span class="x360-tag x360-tag-label"><%# Encode(Eval("Nombre")) %></span></ItemTemplate></asp:Repeater></div><asp:PlaceHolder ID="phTitulo" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("Titulo"))) %>'><strong style="display:block;color:#102b7d;margin-bottom:4px;"><%# Encode(Eval("Titulo")) %></strong></asp:PlaceHolder><div class="x360-comment"><%# RenderizarNota(Eval("ResumenHtml"), Eval("Comentario")) %></div><asp:PlaceHolder ID="phAcuerdos" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("Acuerdos"))) %>'><div class="x360-help" style="margin-top:6px;"><strong>Acuerdos:</strong> <%# Encode(Eval("Acuerdos")) %></div></asp:PlaceHolder><asp:Repeater ID="rptDocsVinculados" runat="server"><HeaderTemplate><div class="x360-docs-links"></HeaderTemplate><ItemTemplate><a class="x360-doc-chip" href='<%# Atributo(Eval("VistaUrl")) %>' data-nombre='<%# Atributo(Eval("NombreVisible")) %>' onclick="previsualizarDocumento(this);return false;"><i class="fa fa-paperclip"></i> <%# Encode(Eval("NombreVisible")) %> <span class="x360-muted">(<%# Encode(Eval("OrigenVisible")) %>)</span></a></ItemTemplate><FooterTemplate></div></FooterTemplate></asp:Repeater><asp:Repeater ID="rptTareasVinculadas" runat="server"><HeaderTemplate><div class="x360-docs-links"></HeaderTemplate><ItemTemplate><a class='<%# Convert.ToBoolean(Eval("EstaVencida")) ? "x360-task-chip x360-task-overdue" : "x360-task-chip" %>' href='<%# ResolveUrl("~/GestionTributaria/gtToDo.aspx") %>' title="Abrir en Agenda / ToDo"><i class="fa fa-check-square-o"></i> <%# Encode(Eval("tar_asunto")) %> · <%# Encode(Eval("ResponsableNombre")) %> · <%# FormatearFecha(Eval("tar_fin")) %> (<%# Encode(Eval("EstadoVisible")) %>)</a></ItemTemplate><FooterTemplate></div></FooterTemplate></asp:Repeater><asp:PlaceHolder ID="phAdjunto" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("DocumentoVisorUrl"))) %>'><a class="x360-attachment" href='<%# Atributo(Eval("DocumentoVisorUrl")) %>' data-nombre='<%# Atributo(Eval("ArchivoNombre")) %>' onclick="previsualizarDocumento(this);return false;"><i class="fa fa-paperclip"></i> <%# Encode(Eval("ArchivoNombre")) %></a></asp:PlaceHolder><asp:PlaceHolder ID="phCardActions" runat="server" Visible='<%# Convert.ToInt32(Eval("TieneExtension")) == 1 || Convert.ToInt32(Eval("CantidadCambios")) > 0 %>'><div class="x360-card-actions"><asp:LinkButton ID="lnkTareaInteraccion" runat="server" CssClass="x360-btn-mini" CommandName="Tarea" CommandArgument='<%# Eval("Id") %>' Visible='<%# Convert.ToInt32(Eval("TieneExtension")) == 1 %>'>+ Tarea</asp:LinkButton><asp:LinkButton ID="lnkAlertaInteraccion" runat="server" CssClass="x360-btn-mini" CommandName="Alerta" CommandArgument='<%# Eval("Id") %>' Visible='<%# Convert.ToInt32(Eval("TieneExtension")) == 1 %>'>+ Alerta</asp:LinkButton><asp:LinkButton ID="lnkCorregirInteraccion" runat="server" CssClass="x360-btn-mini" CommandName="Corregir" CommandArgument='<%# Eval("Id") %>' Visible='<%# Convert.ToBoolean(Eval("PuedeCorregir")) %>'>Corregir</asp:LinkButton><asp:LinkButton ID="lnkVerCambiosInteraccion" runat="server" CssClass="x360-btn-mini" CommandName="Historial" CommandArgument='<%# Eval("Id") %>' Visible='<%# Convert.ToInt32(Eval("CantidadCambios")) > 0 %>'>Versiones (<%# Eval("CantidadCambios") %>)</asp:LinkButton></div></asp:PlaceHolder></div></div></ItemTemplate><FooterTemplate></div></FooterTemplate></asp:Repeater>
                                </div>
                            </div>
                        </ItemTemplate>
                        <FooterTemplate></div></FooterTemplate>
                    </asp:Repeater>
                    <asp:Label ID="lblSinHistorial" runat="server" CssClass="x360-empty" Visible="false" Text="No hay registros para la vista o filtro seleccionado." />
                    <asp:Panel ID="pnlPaginacionHistorial" runat="server" CssClass="x360-pagination" Visible="false">
                        <asp:Label ID="lblPaginaHistorial" runat="server" />
                        <div class="x360-pagination-btns">
                            <asp:Button ID="btnHistorialAnterior" runat="server" Text="Anterior" CssClass="x360-btn" OnClick="btnHistorialAnterior_Click" />
                            <asp:Button ID="btnHistorialSiguiente" runat="server" Text="Siguiente" CssClass="x360-btn" OnClick="btnHistorialSiguiente_Click" />
                        </div>
                    </asp:Panel>
                </asp:Panel>
                <div class="x360-context-strip" style="margin-top:14px;">
                <asp:Panel ID="pnlProximasAccionesCliente" runat="server" CssClass="x360-card" Visible="false">
                    <div class="x360-panel-head"><h3 class="x360-panel-title"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="4" width="18" height="17" rx="2"></rect><path d="M16 2v4M8 2v4M3 10h18M9 15l2 2 4-4"></path></svg>Próximas acciones</h3></div>
                    <asp:Repeater ID="rptProximasAcciones" runat="server" OnItemCommand="rptProximasAcciones_ItemCommand">
                        <ItemTemplate>
                            <div class='<%# Convert.ToBoolean(Eval("EstaVencida")) ? "x360-change-item x360-task-overdue" : "x360-change-item" %>'>
                                <div class="x360-change-head">
                                    <strong><%# Encode(Eval("tar_asunto")) %></strong>
                                    <span class="x360-tag"><%# Encode(Eval("EstadoVisible")) %></span>
                                </div>
                                <div class="x360-muted">Responsable: <%# Encode(Eval("ResponsableNombre")) %> · Vence: <%# FormatearFecha(Eval("tar_fin")) %></div>
                                <div style="display:flex;gap:6px;margin-top:6px;flex-wrap:wrap;">
                                    <a class="x360-btn-mini" href='<%# ResolveUrl("~/GestionTributaria/gtToDo.aspx") %>'>Ir a Agenda</a>
                                    <asp:LinkButton ID="lnkHistorialTarea" runat="server" CssClass="x360-btn-mini" CommandName="HistorialTarea" CommandArgument='<%# Eval("TareaId") %>' Visible='<%# Convert.ToInt32(Eval("CantidadCambios")) > 0 %>'>Cambios (<%# Eval("CantidadCambios") %>)</asp:LinkButton>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Label ID="lblSinProximasAcciones" runat="server" CssClass="x360-help" Visible="false" Text="No hay tareas pendientes vinculadas a este cliente." />
                </asp:Panel>
                <asp:Panel ID="pnlPreferenciasCliente" runat="server" CssClass="x360-card" Visible="false">
                    <div class="x360-panel-head">
                        <h3 class="x360-panel-title"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><path d="M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M1 14h6M9 8h6M17 16h6"></path></svg>Preferencias</h3>
                        <div style="display:flex;gap:6px;flex-wrap:wrap;">
                            <asp:LinkButton ID="lnkNuevaPreferencia" runat="server" CssClass="x360-btn-mini" OnClick="lnkNuevaPreferencia_Click">+ Preferencia</asp:LinkButton>
                            <asp:LinkButton ID="lnkHistorialPreferencias" runat="server" CssClass="x360-btn-mini" OnClick="lnkHistorialPreferencias_Click">Historial</asp:LinkButton>
                        </div>
                    </div>
                    <asp:Repeater ID="rptPreferenciasVigentes" runat="server" OnItemCommand="rptPreferenciasVigentes_ItemCommand">
                        <ItemTemplate>
                            <div class="x360-change-item">
                                <div class="x360-change-head">
                                    <strong><%# Encode(Eval("AlcanceNombre")) %></strong>
                                    <span class="x360-tag"><%# Encode(Eval("CanalVisible")) %></span>
                                </div>
                                <div class="x360-muted">
                                    <%# String.IsNullOrEmpty(Convert.ToString(Eval("HorarioVisible"))) ? "" : Encode(Eval("HorarioVisible")) + " · " %>Confirmado por <%# Encode(Eval("ConfirmadoPor")) %> (<%# FormatearFecha(Eval("FechaConfirmacion")) %>)
                                </div>
                                <asp:PlaceHolder ID="phCondPref" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("Condiciones"))) %>'>
                                    <div style="margin-top:4px;"><%# Encode(Eval("Condiciones")) %></div>
                                </asp:PlaceHolder>
                                <div class="x360-help" style="margin-top:3px;">Procedencia: <%# Encode(Eval("Procedencia")) %></div>
                                <asp:PlaceHolder ID="phAccionesPref" runat="server" Visible='<%# Convert.ToBoolean(Eval("PuedeModificar")) %>'>
                                    <div style="display:flex;gap:6px;margin-top:6px;">
                                        <asp:LinkButton ID="lnkRetirarPref" runat="server" CssClass="x360-btn-mini" CommandName="Retirar" CommandArgument='<%# Eval("Id") %>'>Retirar</asp:LinkButton>
                                    </div>
                                </asp:PlaceHolder>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Label ID="lblSinPreferencias" runat="server" CssClass="x360-help" Visible="false" Text="Sin preferencias registradas para este cliente." />
                </asp:Panel>
                <asp:Panel ID="pnlAlertasManualesCliente" runat="server" CssClass="x360-card" Visible="false">
                    <div class="x360-panel-head">
                        <h3 class="x360-panel-title"><svg class="x360-symbol" viewBox="0 0 24 24" aria-hidden="true"><path d="M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9"></path><path d="M13.73 21a2 2 0 0 1-3.46 0"></path></svg>Alertas y avisos</h3>
                        <div style="display:flex;gap:6px;flex-wrap:wrap;">
                            <asp:LinkButton ID="lnkNuevaAlertaCliente" runat="server" CssClass="x360-btn-mini" OnClick="lnkNuevaAlertaCliente_Click">+ Alerta</asp:LinkButton>
                            <asp:LinkButton ID="lnkToggleAlertasResueltas" runat="server" CssClass="x360-btn-mini" OnClick="lnkToggleAlertasResueltas_Click">Ver resueltas</asp:LinkButton>
                        </div>
                    </div>
                    <asp:Repeater ID="rptAlertasManuales" runat="server" OnItemCommand="rptAlertasManuales_ItemCommand">
                        <ItemTemplate>
                            <div class='<%# Convert.ToString(Eval("Prioridad")) == "ALTA" && Convert.ToString(Eval("Estado")) != "RESUELTA" ? "x360-change-item x360-task-overdue" : "x360-change-item" %>'>
                                <div class="x360-change-head">
                                    <strong><%# Encode(Eval("Titulo")) %></strong>
                                    <span class="x360-tag">Prioridad <%# Encode(Eval("Prioridad")) %> · <%# Encode(Eval("EstadoVisible")) %></span>
                                </div>
                                <div style="margin-top:3px;"><%# Encode(Eval("Motivo")) %></div>
                                <div class="x360-muted" style="margin-top:4px;">
                                    Resp: <%# Encode(Eval("ResponsableNombre")) %><%# Eval("FechaObjetivo") == DBNull.Value ? "" : " · Objetivo: " + FormatearFecha(Eval("FechaObjetivo")) %><%# Eval("AtencionId") == DBNull.Value ? "" : " · Interacción #" + Eval("AtencionId") %>
                                </div>
                                <asp:PlaceHolder ID="phResolucionAlerta" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("ExplicacionResolucion"))) %>'>
                                    <div class="x360-help" style="margin-top:4px;"><strong>Resolución:</strong> <%# Encode(Eval("ExplicacionResolucion")) %></div>
                                </asp:PlaceHolder>
                                <div style="display:flex;gap:6px;flex-wrap:wrap;margin-top:6px;">
                                    <asp:LinkButton ID="lnkAtenderAlerta" runat="server" CssClass="x360-btn-mini" CommandName="Atender" CommandArgument='<%# Eval("Id") %>' Visible='<%# Convert.ToBoolean(Eval("PuedeAtender")) %>'>Atender</asp:LinkButton>
                                    <asp:LinkButton ID="lnkResolverAlerta" runat="server" CssClass="x360-btn-mini" CommandName="Resolver" CommandArgument='<%# Eval("Id") %>' Visible='<%# Convert.ToBoolean(Eval("PuedeResolver")) %>'>Resolver</asp:LinkButton>
                                    <asp:LinkButton ID="lnkReabrirAlerta" runat="server" CssClass="x360-btn-mini" CommandName="Reabrir" CommandArgument='<%# Eval("Id") %>' Visible='<%# Convert.ToBoolean(Eval("PuedeReabrir")) %>'>Reabrir</asp:LinkButton>
                                    <asp:LinkButton ID="lnkHistorialAlerta" runat="server" CssClass="x360-btn-mini" CommandName="Historial" CommandArgument='<%# Eval("Id") %>'>Historial (<%# Eval("CantidadCambios") %>)</asp:LinkButton>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Label ID="lblSinAlertasManuales" runat="server" CssClass="x360-help" Visible="false" Text="No hay alertas manuales activas para este cliente." />
                    <div style="margin-top:10px;padding-top:10px;border-top:1px solid #e6ecf8;">
                        <div class="x360-label" style="margin-bottom:8px;">Avisos automáticos del sistema</div>
                        <div class="x360-auto-alerts-grid">
                        <asp:Repeater ID="rptAlertasAutomaticas" runat="server">
                            <ItemTemplate>
                                <div class="x360-change-item" style="background:#fffdf6;border-color:#f6df9d;">
                                    <div class="x360-change-head">
                                        <strong><%# Encode(Eval("Titulo")) %></strong>
                                        <span class="x360-tag">Automática · <%# Encode(Eval("ModuloOrigen")) %></span>
                                    </div>
                                    <div class="x360-muted" style="margin-top:2px;"><%# Encode(Eval("Detalle")) %></div>
                                    <div style="margin-top:6px;">
                                        <button type="button" class="x360-btn-mini" onclick="ejecutarAccionAlerta(this)"
                                            data-tipo='<%# Atributo(Eval("TipoGestion")) %>'
                                            data-destino='<%# Atributo(Eval("Destino")) %>'
                                            data-cliente='<%# Eval("ClienteId") %>'
                                            data-vendedor='<%# Eval("VendedorId") %>'
                                            data-vendedor-nombre='<%# Atributo(Eval("VendedorNombre")) %>'
                                            data-mensaje='<%# Atributo(Eval("Mensaje")) %>'
                                            data-documento='<%# Eval("DocumentoId") %>'><%# Encode(Eval("Accion")) %></button>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        </div>
                        <asp:Label ID="lblSinAlertasAutomaticas" runat="server" CssClass="x360-help" Visible="false" Text="Sin avisos automáticos vigentes." />
                    </div>
                </asp:Panel>
                </div>
            </div>
        </div>

        <asp:Panel ID="pnlResumen" runat="server" CssClass="x360-card x360-summary-hidden" Visible="false"><asp:GridView ID="gvResumen" runat="server" AutoGenerateColumns="false" CssClass="x360-table" GridLines="None"><Columns><asp:BoundField DataField="FechaAtencion" /></Columns></asp:GridView></asp:Panel>
        <div id="x360Modal" class="x360-modal" role="dialog" aria-modal="true" aria-labelledby="x360ModalTitle" onclick="if(event.target===this) cerrarDetalleAtencion()"><div class="x360-modal-content"><div class="x360-modal-top"><div><span class="x360-modal-kicker">Historial del cliente</span><h3 id="x360ModalTitle" class="x360-modal-title">Detalle de registro</h3></div><button type="button" class="x360-modal-close" aria-label="Cerrar detalle" onclick="cerrarDetalleAtencion()">&times;</button></div><div class="x360-modal-body"><div class="x360-modal-user"><div class="x360-modal-avatar" aria-hidden="true"><i class="fa fa-user"></i></div><div><small>Registrado por</small><strong id="x360DetalleUsuario"></strong></div></div><div class="x360-modal-meta"><div><small>Naturaleza</small><span id="x360DetalleNaturaleza"></span></div><div><small>Área</small><span id="x360DetalleArea"></span></div><div><small>Fecha y hora</small><span id="x360DetalleFecha"></span></div><div><small>Canal / Motivo / Tipo</small><span id="x360DetalleTipo"></span></div><div><small>Contexto de venta</small><span id="x360DetalleContexto"></span></div><div><small>Contacto</small><span id="x360DetalleContacto"></span></div><div><small>Estado</small><span id="x360DetalleEstado"></span></div></div><strong id="x360DetalleTitulo" style="display:none;color:#102b7d;margin-bottom:6px;"></strong><span class="x360-modal-section-label">Contenido registrado</span><div id="x360DetalleComentario" class="x360-modal-comment"></div><div id="x360DetalleAcuerdosBox" style="display:none;margin-top:10px;"><span class="x360-modal-section-label">Acuerdos / próxima acción</span><div id="x360DetalleAcuerdos" class="x360-modal-comment"></div></div><div id="x360DetalleArchivoContenedor" class="x360-modal-file"><i class="fa fa-paperclip"></i><a id="x360DetalleArchivo" class="x360-attachment" href="#"></a><div id="x360DetalleDocsLista" class="x360-docs-links"></div></div></div></div></div>

        <div id="x360CorregirModal" class="x360-modal" role="dialog" aria-modal="true" aria-labelledby="x360CorregirTitle" onclick="if(event.target===this) cerrarModalesEdicion()">
            <asp:Panel ID="pnlCorregirInteraccion" runat="server" CssClass="x360-modal-content x360-modal-wide">
                <div class="x360-modal-top">
                    <div><span class="x360-modal-kicker">Corrección auditable</span><h3 id="x360CorregirTitle" class="x360-modal-title">Corregir interacción</h3></div>
                    <button type="button" class="x360-modal-close" aria-label="Cerrar corrección" onclick="cerrarModalesEdicion()">&times;</button>
                </div>
                <div class="x360-modal-body">
                    <asp:HiddenField ID="hfCorregirAtencionId" runat="server" />
                    <asp:HiddenField ID="hfCorregirVersion" runat="server" />
                    <asp:HiddenField ID="hfCorregirOperacionId" runat="server" />
                    <div class="x360-context-badge"><asp:Label ID="lblCorregirOrigen" runat="server" /></div>
                    <asp:Label ID="lblCorregirError" runat="server" CssClass="x360-hub-alert" Visible="false" style="display:flex;background:#fff0ef;border-color:#f8b4b4;color:#991b1b;margin:0 0 10px;" />
                    <div class="x360-form-group">
                        <label class="x360-label">Contexto</label>
                        <asp:RadioButtonList ID="rblCorregirContexto" runat="server" RepeatLayout="Flow" CssClass="x360-radio-group" onchange="x360ActualizarCorregirContexto()">
                            <asp:ListItem Value="GENERAL" Text="Conversación general (sin venta)" />
                            <asp:ListItem Value="VENTA" Text="Conversación sobre una venta del cliente" />
                        </asp:RadioButtonList>
                    </div>
                    <div id="x360CorregirGrupoVenta" class="x360-form-group x360-is-hidden">
                        <label class="x360-label">Venta del cliente <span class="x360-required">*</span></label>
                        <asp:DropDownList ID="ddlCorregirVenta" runat="server" CssClass="x360-input" onchange="x360ActualizarCorregirContexto()" />
                        <div id="x360CorregirVentaMeta" class="x360-venta-meta x360-is-hidden">
                            <div>Proceso: <span id="x360CorregirVentaProceso"></span></div>
                            <div>Servicio: <span id="x360CorregirVentaServicio"></span></div>
                        </div>
                    </div>
                    <div class="x360-form-row">
                        <div class="x360-form-group"><label class="x360-label">Contacto</label><asp:DropDownList ID="ddlCorregirContacto" runat="server" CssClass="x360-input" /></div>
                        <div class="x360-form-group"><label class="x360-label">Fecha y hora</label><asp:TextBox ID="txtCorregirFecha" runat="server" TextMode="DateTimeLocal" CssClass="x360-input" /></div>
                    </div>
                    <div class="x360-form-row">
                        <div class="x360-form-group"><label class="x360-label">Canal <span class="x360-required">*</span></label><asp:DropDownList ID="ddlCorregirCanal" runat="server" CssClass="x360-input" onchange="x360ActualizarCorregirPorCanal(true)" /></div>
                        <div class="x360-form-group"><label class="x360-label">Motivo <span class="x360-required">*</span></label><asp:DropDownList ID="ddlCorregirMotivo" runat="server" CssClass="x360-input" onchange="x360ActualizarCorregirOtros(true)" /></div>
                    </div>
                    <div id="x360CorregirGrupoCanalOtro" class="x360-form-group x360-is-hidden"><label class="x360-label">Otro canal <span class="x360-required">*</span></label><asp:TextBox ID="txtCorregirCanalOtro" runat="server" MaxLength="100" CssClass="x360-input" /></div>
                    <div id="x360CorregirGrupoMotivoOtro" class="x360-form-group x360-is-hidden"><label class="x360-label">Otro motivo <span class="x360-required">*</span></label><asp:TextBox ID="txtCorregirMotivoOtro" runat="server" MaxLength="200" CssClass="x360-input" /></div>
                    <div class="x360-form-group"><label class="x360-label">Título <span class="x360-required">*</span></label><asp:TextBox ID="txtCorregirTitulo" runat="server" MaxLength="120" CssClass="x360-input" /></div>
                    <div class="x360-form-group">
                        <label class="x360-label" for="x360EditorCorregir">Resumen <span class="x360-required">*</span></label>
                        <div class="x360-editor-wrap">
                            <div class="x360-editor-toolbar" role="toolbar" aria-label="Formato de nota en corrección">
                                <button type="button" class="x360-editor-btn" title="Título" onclick="x360AplicarFormato('x360EditorCorregir','formatBlock','h3','<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')">H3</button>
                                <button type="button" class="x360-editor-btn" title="Subtítulo" onclick="x360AplicarFormato('x360EditorCorregir','formatBlock','h4','<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')">H4</button>
                                <button type="button" class="x360-editor-btn" title="Negrita" onclick="x360AplicarFormato('x360EditorCorregir','bold',null,'<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')">B</button>
                                <button type="button" class="x360-editor-btn" title="Cursiva" onclick="x360AplicarFormato('x360EditorCorregir','italic',null,'<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')"><em>I</em></button>
                                <button type="button" class="x360-editor-btn" title="Subrayado" onclick="x360AplicarFormato('x360EditorCorregir','underline',null,'<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')"><u>U</u></button>
                                <button type="button" class="x360-editor-btn" title="Lista con viñetas" onclick="x360AplicarFormato('x360EditorCorregir','insertUnorderedList',null,'<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')">&bull; Lista</button>
                                <button type="button" class="x360-editor-btn" title="Lista numerada" onclick="x360AplicarFormato('x360EditorCorregir','insertOrderedList',null,'<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')">1. Lista</button>
                                <button type="button" class="x360-editor-btn" title="Tabla" onclick="x360AplicarFormato('x360EditorCorregir','TABLE',null,'<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')">Tabla</button>
                                <button type="button" class="x360-editor-btn" title="Limpiar formato" onclick="x360AplicarFormato('x360EditorCorregir','CLEAR',null,'<%= hfCorregirResumenHtml.ClientID %>','<%= txtCorregirResumen.ClientID %>','x360ContadorCorregir')">Limpiar</button>
                            </div>
                            <div id="x360EditorCorregir" class="x360-rich-editor" contenteditable="true" data-placeholder="Resumen de la interacción..."></div>
                        </div>
                        <asp:HiddenField ID="hfCorregirResumenHtml" runat="server" ValidateRequestMode="Disabled" />
                        <asp:TextBox ID="txtCorregirResumen" runat="server" TextMode="MultiLine" style="display:none;" />
                        <div class="x360-editor-counter"><span id="x360ContadorCorregir">0 / 2.000 caracteres</span><span>Máximo 2.000 caracteres de texto</span></div>
                    </div>
                    <div class="x360-form-row">
                        <div class="x360-form-group"><label class="x360-label">Estado <span class="x360-required">*</span></label><asp:DropDownList ID="ddlCorregirEstado" runat="server" CssClass="x360-input" /></div>
                        <div class="x360-form-group"><label class="x360-label">Acuerdos</label><asp:TextBox ID="txtCorregirAcuerdos" runat="server" MaxLength="1000" CssClass="x360-input" /></div>
                    </div>
                    <div class="x360-form-group"><label class="x360-label">Motivo de la corrección <span class="x360-required">*</span></label><asp:TextBox ID="txtCorregirMotivoCambio" runat="server" TextMode="MultiLine" MaxLength="1000" CssClass="x360-input x360-textarea" placeholder="Explique qué se corrige y por qué (queda registrado en auditoría)..." /></div>
                    <div style="display:flex;gap:8px;flex-wrap:wrap;justify-content:flex-end;">
                        <asp:Button ID="btnRecargarCorreccion" runat="server" Text="Recargar versión vigente" CssClass="x360-btn" Visible="false" OnClick="btnRecargarCorreccion_Click" />
                        <asp:Button ID="btnGuardarCorreccion" runat="server" Text="Guardar corrección" CssClass="x360-btn x360-btn-primary" OnClientClick="return x360PrepararCorreccion(this);" OnClick="btnGuardarCorreccion_Click" />
                    </div>
                </div>
            </asp:Panel>
        </div>

        <div id="x360CambiosModal" class="x360-modal" role="dialog" aria-modal="true" aria-labelledby="x360CambiosTitle" onclick="if(event.target===this) cerrarModalesEdicion()">
            <asp:Panel ID="pnlHistorialCambios" runat="server" CssClass="x360-modal-content x360-modal-wide">
                <div class="x360-modal-top">
                    <div><span class="x360-modal-kicker">Auditoría de versiones</span><h3 id="x360CambiosTitle" class="x360-modal-title"><asp:Label ID="lblCambiosTitulo" runat="server" Text="Historial de cambios" /></h3></div>
                    <button type="button" class="x360-modal-close" aria-label="Cerrar historial" onclick="cerrarModalesEdicion()">&times;</button>
                </div>
                <div class="x360-modal-body">
                    <asp:Repeater ID="rptHistorialCambios" runat="server">
                        <ItemTemplate>
                            <div class="x360-change-item">
                                <div class="x360-change-head">
                                    <strong><%# Encode(Eval("AccionVisible")) %> · <%# Encode(Eval("ActorNombre")) %></strong>
                                    <span class="x360-muted"><%# Encode(Eval("FechaLocal")) %></span>
                                </div>
                                <asp:PlaceHolder ID="phMotivo" runat="server" Visible='<%# !String.IsNullOrEmpty(Convert.ToString(Eval("Motivo"))) %>'>
                                    <div><strong>Motivo:</strong> <%# Encode(Eval("Motivo")) %></div>
                                </asp:PlaceHolder>
                                <div class="x360-change-diff">
                                    <div class="x360-change-box"><strong>Antes:</strong><br /><%# Encode(Eval("ResumenAntes")) %></div>
                                    <div class="x360-change-box"><strong>Después:</strong><br /><%# Encode(Eval("ResumenDespues")) %></div>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
            </asp:Panel>
        </div>
        <div id="x360TareaModal" class="x360-modal" role="dialog" aria-modal="true" aria-labelledby="x360TareaTitle" onclick="if(event.target===this) cerrarModalesEdicion()">
            <asp:Panel ID="pnlTareaInteraccion" runat="server" CssClass="x360-modal-content x360-modal-wide">
                <div class="x360-modal-top">
                    <div><span class="x360-modal-kicker">Agenda / ToDo</span><h3 id="x360TareaTitle" class="x360-modal-title">Crear o vincular tarea</h3></div>
                    <button type="button" class="x360-modal-close" aria-label="Cerrar tarea" onclick="cerrarModalesEdicion()">&times;</button>
                </div>
                <div class="x360-modal-body">
                    <asp:HiddenField ID="hfTareaAtencionId" runat="server" />
                    <asp:HiddenField ID="hfTareaOperacionId" runat="server" />
                    <div class="x360-context-badge"><asp:Label ID="lblTareaOrigen" runat="server" /></div>
                    <asp:Label ID="lblTareaError" runat="server" CssClass="x360-hub-alert" Visible="false" style="display:flex;background:#fff0ef;border-color:#f8b4b4;color:#991b1b;margin:0 0 10px;" />
                    <div class="x360-form-group">
                        <label class="x360-label">Acción sobre Agenda</label>
                        <asp:RadioButtonList ID="rblTareaModo" runat="server" RepeatLayout="Flow" CssClass="x360-radio-group" onchange="x360ActualizarModoTarea()">
                            <asp:ListItem Value="NUEVA" Text="Crear tarea nueva en Agenda" Selected="True" />
                            <asp:ListItem Value="VINCULAR" Text="Vincular tarea existente autorizada" />
                        </asp:RadioButtonList>
                    </div>
                    <div id="x360TareaGrupoNueva">
                        <div class="x360-form-group"><label class="x360-label">Asunto <span class="x360-required">*</span></label><asp:TextBox ID="txtTareaAsunto" runat="server" MaxLength="500" CssClass="x360-input" /></div>
                        <div class="x360-form-group"><label class="x360-label">Responsable activo <span class="x360-required">*</span></label><asp:DropDownList ID="ddlTareaResponsable" runat="server" CssClass="x360-input" /></div>
                        <div class="x360-form-row">
                            <div class="x360-form-group"><label class="x360-label">Inicio <span class="x360-required">*</span></label><asp:TextBox ID="txtTareaInicio" runat="server" TextMode="DateTimeLocal" CssClass="x360-input" /></div>
                            <div class="x360-form-group"><label class="x360-label">Vencimiento <span class="x360-required">*</span></label><asp:TextBox ID="txtTareaVencimiento" runat="server" TextMode="DateTimeLocal" CssClass="x360-input" onchange="x360ValidarFechaTarea()" /></div>
                        </div>
                        <div id="x360TareaFechaAviso" class="x360-hub-alert x360-is-hidden" style="display:flex;margin:0 0 10px;"><span>El vencimiento seleccionado ya pasó; la tarea se creará como vencida en Agenda.</span></div>
                        <div class="x360-form-group"><label class="x360-label">Descripción / detalle <span class="x360-required">*</span></label><asp:TextBox ID="txtTareaDescripcion" runat="server" TextMode="MultiLine" MaxLength="1800" CssClass="x360-input x360-textarea" /></div>
                    </div>
                    <div id="x360TareaGrupoVincular" class="x360-form-group x360-is-hidden">
                        <label class="x360-label">Tarea existente autorizada <span class="x360-required">*</span></label>
                        <asp:DropDownList ID="ddlTareaExistente" runat="server" CssClass="x360-input" />
                    </div>
                    <div style="display:flex;gap:8px;justify-content:flex-end;">
                        <asp:Button ID="btnGuardarTarea" runat="server" Text="Guardar tarea" CssClass="x360-btn x360-btn-primary" OnClientClick="return x360PrepararTarea(this);" OnClick="btnGuardarTarea_Click" />
                    </div>
                </div>
            </asp:Panel>
        </div>
        <div id="x360PreferenciaModal" class="x360-modal" role="dialog" aria-modal="true" aria-labelledby="x360PrefTitle" onclick="if(event.target===this) cerrarModalesEdicion()">
            <asp:Panel ID="pnlPreferenciaModal" runat="server" CssClass="x360-modal-content x360-modal-wide">
                <div class="x360-modal-top">
                    <div><span class="x360-modal-kicker">Preferencias de contacto</span><h3 id="x360PrefTitle" class="x360-modal-title"><asp:Label ID="lblPrefModalTitulo" runat="server" Text="Registrar preferencia" /></h3></div>
                    <button type="button" class="x360-modal-close" aria-label="Cerrar preferencias" onclick="cerrarModalesEdicion()">&times;</button>
                </div>
                <div class="x360-modal-body">
                    <asp:HiddenField ID="hfPrefAccion" runat="server" Value="ALTA" />
                    <asp:HiddenField ID="hfPrefRetirarId" runat="server" />
                    <asp:Label ID="lblPrefError" runat="server" CssClass="x360-hub-alert" Visible="false" style="display:flex;background:#fff0ef;border-color:#f8b4b4;color:#991b1b;margin:0 0 10px;" />
                    <asp:Panel ID="pnlPrefCamposAlta" runat="server">
                        <div class="x360-form-row">
                            <div class="x360-form-group"><label class="x360-label">Aplica a</label><asp:DropDownList ID="ddlPrefContacto" runat="server" CssClass="x360-input" /></div>
                            <div class="x360-form-group"><label class="x360-label">Canal preferido <span class="x360-required">*</span></label><asp:DropDownList ID="ddlPrefCanal" runat="server" CssClass="x360-input" /></div>
                        </div>
                        <div class="x360-form-row">
                            <div class="x360-form-group"><label class="x360-label">Días de atención</label><asp:TextBox ID="txtPrefDias" runat="server" MaxLength="120" CssClass="x360-input" placeholder="Ej. Lunes a Viernes" /></div>
                            <div class="x360-form-group"><label class="x360-label">Franja horaria</label><asp:TextBox ID="txtPrefFranja" runat="server" MaxLength="120" CssClass="x360-input" placeholder="Ej. 09:00 a 12:30" /></div>
                        </div>
                        <div class="x360-form-group"><label class="x360-label">Condiciones acordadas</label><asp:TextBox ID="txtPrefCondiciones" runat="server" TextMode="MultiLine" MaxLength="500" CssClass="x360-input x360-textarea" placeholder="Ej. No llamar en horario de almuerzo; copiar a asistente..." /></div>
                        <div class="x360-form-row">
                            <div class="x360-form-group"><label class="x360-label">Procedencia <span class="x360-required">*</span></label><asp:TextBox ID="txtPrefProcedencia" runat="server" MaxLength="120" CssClass="x360-input" placeholder="Ej. Llamada de seguimiento, correo..." /></div>
                            <div class="x360-form-group"><label class="x360-label">Confirmado por <span class="x360-required">*</span></label><asp:TextBox ID="txtPrefConfirmadoPor" runat="server" MaxLength="150" CssClass="x360-input" placeholder="Nombre de quien confirmó" /></div>
                        </div>
                        <div class="x360-form-group"><label class="x360-label">Fecha de confirmación <span class="x360-required">*</span></label><asp:TextBox ID="txtPrefFechaConfirmacion" runat="server" TextMode="DateTimeLocal" CssClass="x360-input" /></div>
                    </asp:Panel>
                    <asp:Panel ID="pnlPrefMotivoCambio" runat="server" Visible="false">
                        <div class="x360-form-group"><label class="x360-label">Motivo de retiro <span class="x360-required">*</span></label><asp:TextBox ID="txtPrefMotivoRetiro" runat="server" TextMode="MultiLine" MaxLength="500" CssClass="x360-input x360-textarea" /></div>
                    </asp:Panel>
                    <div style="display:flex;gap:8px;justify-content:flex-end;">
                        <asp:Button ID="btnGuardarPreferencia" runat="server" Text="Guardar preferencia" CssClass="x360-btn x360-btn-primary" OnClick="btnGuardarPreferencia_Click" />
                    </div>
                </div>
            </asp:Panel>
        </div>
        <div id="x360AlertaModal" class="x360-modal" role="dialog" aria-modal="true" aria-labelledby="x360AlertaTitle" onclick="if(event.target===this) cerrarModalesEdicion()">
            <asp:Panel ID="pnlAlertaModal" runat="server" CssClass="x360-modal-content x360-modal-wide">
                <div class="x360-modal-top">
                    <div><span class="x360-modal-kicker">Señalamiento de situación</span><h3 id="x360AlertaTitle" class="x360-modal-title"><asp:Label ID="lblAlertaModalTitulo" runat="server" Text="Nueva alerta manual" /></h3></div>
                    <button type="button" class="x360-modal-close" aria-label="Cerrar alerta" onclick="cerrarModalesEdicion()">&times;</button>
                </div>
                <div class="x360-modal-body">
                    <asp:HiddenField ID="hfAlertaAccion" runat="server" Value="ALTA" />
                    <asp:HiddenField ID="hfAlertaId" runat="server" />
                    <asp:HiddenField ID="hfAlertaAtencionId" runat="server" />
                    <div class="x360-context-badge"><asp:Label ID="lblAlertaOrigen" runat="server" /></div>
                    <asp:Label ID="lblAlertaError" runat="server" CssClass="x360-hub-alert" Visible="false" style="display:flex;background:#fff0ef;border-color:#f8b4b4;color:#991b1b;margin:0 0 10px;" />
                    <asp:Panel ID="pnlAlertaCamposAlta" runat="server">
                        <div class="x360-form-group"><label class="x360-label">Título de la alerta <span class="x360-required">*</span></label><asp:TextBox ID="txtAlertaTitulo" runat="server" MaxLength="120" CssClass="x360-input" /></div>
                        <div class="x360-form-row">
                            <div class="x360-form-group"><label class="x360-label">Prioridad <span class="x360-required">*</span></label><asp:DropDownList ID="ddlAlertaPrioridad" runat="server" CssClass="x360-input"><asp:ListItem Value="ALTA" Text="Alta" /><asp:ListItem Value="MEDIA" Text="Media" Selected="True" /><asp:ListItem Value="BAJA" Text="Baja" /></asp:DropDownList></div>
                            <div class="x360-form-group"><label class="x360-label">Responsable <span class="x360-required">*</span></label><asp:DropDownList ID="ddlAlertaResponsable" runat="server" CssClass="x360-input" /></div>
                        </div>
                        <div class="x360-form-row">
                            <div class="x360-form-group"><label class="x360-label">Venta relacionada <span class="x360-muted">(opcional)</span></label><asp:DropDownList ID="ddlAlertaVenta" runat="server" CssClass="x360-input" /></div>
                            <div class="x360-form-group"><label class="x360-label">Fecha objetivo <span class="x360-muted">(opcional)</span></label><asp:TextBox ID="txtAlertaFechaObjetivo" runat="server" TextMode="Date" CssClass="x360-input" /></div>
                        </div>
                        <div class="x360-form-group"><label class="x360-label">Motivo / situación <span class="x360-required">*</span></label><asp:TextBox ID="txtAlertaMotivo" runat="server" TextMode="MultiLine" MaxLength="1000" CssClass="x360-input x360-textarea" /></div>
                    </asp:Panel>
                    <asp:Panel ID="pnlAlertaDetalleEstado" runat="server" Visible="false">
                        <div class="x360-form-group"><label class="x360-label"><asp:Label ID="lblAlertaDetalleLabel" runat="server" Text="Explicación / nota" /></label><asp:TextBox ID="txtAlertaDetalleEstado" runat="server" TextMode="MultiLine" MaxLength="1000" CssClass="x360-input x360-textarea" /></div>
                    </asp:Panel>
                    <div style="display:flex;gap:8px;justify-content:flex-end;">
                        <asp:Button ID="btnGuardarAlerta" runat="server" Text="Guardar alerta" CssClass="x360-btn x360-btn-primary" OnClick="btnGuardarAlerta_Click" />
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>

    <asp:Panel ID="pnlModalSolicitudBajaX360" runat="server" Visible="false" style="position:fixed;inset:0;background:rgba(15,23,42,.55);z-index:9999;display:flex;align-items:center;justify-content:center;padding:16px;">
        <div style="width:100%;max-width:500px;background:#fff;border-radius:12px;border:1px solid #d6e4f2;box-shadow:0 20px 45px rgba(15,23,42,.25);overflow:hidden;" role="dialog" aria-modal="true">
            <div style="padding:14px 18px;background:#f8fbff;border-bottom:1px solid #d6e4f2;">
                <h4 style="margin:0;font-size:16px;font-weight:700;color:#183653;"><i class="fa fa-shield" aria-hidden="true"></i> Autorización requerida</h4>
            </div>
            <div style="padding:18px;font-size:13px;color:#334155;">
                <asp:HiddenField ID="hfBajaVentaIdX360" runat="server" Value="" />
                <p style="margin:0 0 10px;">Para desactivar este servicio se necesita la confirmación de Gerencia General o Administración. ¿Deseas generar una solicitud de autorización?</p>
                <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;margin-bottom:12px;font-size:12px;line-height:1.6;">
                    <div><strong>Proceso / Venta:</strong> <asp:Label ID="lblBajaProcesoX360" runat="server" /></div>
                    <div><strong>Cliente:</strong> <asp:Label ID="lblBajaClienteX360" runat="server" /></div>
                    <div><strong>Servicio:</strong> <asp:Label ID="lblBajaServicioX360" runat="server" /></div>
                    <div><strong>Área detectada:</strong> <asp:Label ID="lblBajaAreaX360" runat="server" /></div>
                </div>
                <label class="x360-label">Motivo de la solicitud <span class="x360-required">*</span></label>
                <asp:TextBox ID="txtMotivoBajaX360" runat="server" TextMode="MultiLine" Rows="3" MaxLength="500" CssClass="x360-input x360-textarea" placeholder="Explique brevemente el motivo de la desactivación" />
            </div>
            <div style="display:flex;justify-content:flex-end;gap:8px;padding:12px 18px;background:#f8fbff;border-top:1px solid #d6e4f2;">
                <asp:LinkButton ID="btnCancelarBajaX360" runat="server" CssClass="x360-btn" OnClick="btnCancelarBajaX360_Click" CausesValidation="false">Cancelar</asp:LinkButton>
                <asp:LinkButton ID="btnConfirmarBajaX360" runat="server" CssClass="x360-btn x360-btn-primary" OnClick="btnConfirmarBajaX360_Click" OnClientClick="if(this.dataset.submitted==='1'){return false;}this.dataset.submitted='1';this.style.opacity='0.6';this.style.pointerEvents='none';" CausesValidation="false">Generar solicitud</asp:LinkButton>
            </div>
        </div>
    </asp:Panel>
</asp:Content>
