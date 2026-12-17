<%@ Page Title="Calendario, Plazos y Reuniones - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Calendario.aspx.cs" Inherits="AspxMvc.Legal.Calendario" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <script src="LegalImportModal.js?v=20261215-drag"></script>
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .cal-wrap { width: 100%; background: #F8FAFC; padding: 16px 20px 28px; box-sizing: border-box; color: #0F172A; }
        .cal-layout { display: grid; grid-template-columns: 275px 1fr; gap: 16px; align-items: start; }
        @media (max-width: 1040px) { .cal-layout { grid-template-columns: 1fr; } }

        /* COLUMNA IZQUIERDA */
        .cal-side { display: flex; flex-direction: column; gap: 12px; }
        .cal-card { background: #FFFFFF; border: 1.5px solid #E2E8F0; border-radius: 16px; box-shadow: 0 6px 20px rgba(11, 37, 69, .05); overflow: hidden; }
        .cal-mini-head { padding: 11px 14px; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #F1F5F9; font-weight: 800; font-size: 13px; color: #0b2545; }
        .cal-mini-nav { display: inline-flex; gap: 4px; }
        .cal-mini-btn { width: 24px; height: 24px; border-radius: 9999px; border: 1px solid #CBD5E1; background: #fff; color: #0b2545; cursor: pointer; display: inline-flex; align-items: center; justify-content: center; font-weight: 800; font-size: 12px; padding: 0; }
        .cal-mini-btn:hover { background: #EFF6FF; border-color: #0f4c81; }
        .cal-mini-grid { padding: 8px 10px 12px; display: grid; grid-template-columns: repeat(7, 1fr); gap: 4px 2px; text-align: center; justify-items: center; }
        .cal-mini-dow { font-size: 10px; font-weight: 800; color: #64748B; padding: 4px 0; }
        .cal-mini-day { width: 28px; height: 28px; border-radius: 9999px; display: inline-flex; align-items: center; justify-content: center; margin: 0 auto; font-size: 11.5px; font-weight: 600; color: #334155; cursor: pointer; position: relative; transition: background-color .12s, color .12s; }
        .cal-mini-day:hover { background-color: #EFF6FF; color: #0f4c81; }
        .cal-mini-day.muted { color: #CBD5E1; }
        .cal-mini-day.holiday { background-color: #ffe4e6; color: #be123c; font-weight: 700; }
        .cal-mini-day.today { outline: 1.5px solid #0f4c81; color: #0f4c81; font-weight: 800; }
        .cal-mini-day.sel { background-color: #0f4c81 !important; color: #ffffff !important; font-weight: 800; outline: none; }
        .cal-mini-day.has-ev::after { content: ''; position: absolute; bottom: 2px; left: 50%; transform: translateX(-50%); width: 4px; height: 4px; border-radius: 9999px; background: #F59E0B; }

        .cal-crit-card { background: linear-gradient(135deg, #0b2545 0%, #0f4c81 100%); color: #FFFFFF; border-radius: 16px; padding: 14px 16px; box-shadow: 0 10px 24px rgba(11, 37, 69, .22); cursor: pointer; }
        .cal-crit-eyebrow { font-size: 10px; font-weight: 800; letter-spacing: .06em; text-transform: uppercase; color: #BAE6FD; display: flex; justify-content: space-between; align-items: center; }
        .cal-crit-tit { font-size: 13.5px; font-weight: 800; color: #FFFFFF; margin: 6px 0 4px; line-height: 1.3; }
        .cal-crit-meta { font-size: 11.5px; color: #E0F2FE; margin-bottom: 9px; }
        .cal-av-pair { display: inline-flex; align-items: center; gap: 4px; }
        .cal-av { width: 24px; height: 24px; border-radius: 9999px; background: rgba(255,255,255,.2); border: 1.5px solid rgba(255,255,255,.55); color: #FFFFFF; font-size: 10px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center; }

        .cal-flt-box { padding: 12px 14px; display: flex; flex-direction: column; gap: 8px; }
        .cal-flt-title { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .cal-chk-row { display: flex; align-items: center; gap: 8px; font-size: 12px; font-weight: 600; color: #1E293B; cursor: pointer; user-select: none; }
        .cal-chk-row input { width: 15px; height: 15px; accent-color: #0f4c81; cursor: pointer; }
        .cal-dot { width: 9px; height: 9px; border-radius: 9999px; display: inline-block; flex-shrink: 0; }

        /* BOTONES E INPUTS */
        .cal-btn-hero { display: inline-flex; align-items: center; gap: 6px; padding: 7px 16px; border-radius: 9999px; background-color: #084298; background-image: none; color: #FFFFFF !important; font-size: 12.5px; font-weight: 700; cursor: pointer; user-select: none; border: 1px solid #084298; box-shadow: none; white-space: nowrap; transition: background-color .15s ease; }
        .cal-btn-hero:hover { background-color: #06357a; border-color: #06357a; }
        .cal-btn-sec { display: inline-flex; align-items: center; gap: 5px; padding: 6px 14px; border-radius: 9999px !important; background: #FFFFFF; background-image: none !important; border: 1px solid #CBD5E1; color: #0b2545; font-size: 12px; font-weight: 700; cursor: pointer; user-select: none; text-decoration: none; white-space: nowrap; box-shadow: none !important; }
        .cal-btn-sec:hover { background: #EFF6FF; border-color: #0f4c81; color: #0f4c81; }
        .app-content .cal-nav-circle,
        .app-content .cal-mini-btn,
        .app-content .cal-hoy-pill,
        .app-content .cal-view-btn,
        .app-content #miniMesBtn,
        .app-content #miniInpAnio {
            border-radius: 9999px !important;
            background-image: none !important;
            box-shadow: none !important;
        }
        .app-content #miniInpAnio { padding: 0 10px !important; text-align: center; }
        .app-content .cal-view-switch { border-radius: 9999px !important; overflow: hidden; }
        .cal-inp { height: 36px; padding: 0 12px; border: 1px solid #cbd5e1 !important; border-radius: 10px; font-size: 13px; color: #0F172A; background: #FFFFFF !important; box-sizing: border-box; box-shadow: none !important; outline: none !important; }
        .cal-inp:focus { border-color: #0f4c81 !important; }
        .cal-wrap .rfdCheckbox, .cal-wrap .rfdCheckboxChecked, .cal-wrap .rfdCheckboxUnchecked { display: none !important; }
        .cal-switch-lbl { display: inline-flex; align-items: center; gap: 9px; font-size: 12px; font-weight: 600; color: #1E293B; cursor: pointer; user-select: none; }
        .cal-switch-inp { position: absolute !important; opacity: 0 !important; width: 0 !important; height: 0 !important; pointer-events: none !important; margin: 0 !important; }
        .cal-switch-track { width: 38px; height: 21px; border-radius: 9999px; background: #CBD5E1; position: relative; transition: background-color .18s ease; flex-shrink: 0; display: inline-block; box-shadow: inset 0 1px 2px rgba(15,23,42,.15); }
        .cal-switch-thumb { position: absolute; top: 2px; left: 2px; width: 17px; height: 17px; border-radius: 9999px; background: #FFFFFF; box-shadow: 0 1px 3px rgba(15,23,42,.28); transition: transform .18s ease; }
        .cal-switch-inp:checked + .cal-switch-track { background: #0f4c81; }
        .cal-switch-inp:checked + .cal-switch-track .cal-switch-thumb { transform: translateX(17px); }

        /* BARRA SUPERIOR DE LA GRILLA */
        .cal-main { background: #FFFFFF; border: 1.5px solid #E2E8F0; border-radius: 16px; box-shadow: 0 6px 20px rgba(11, 37, 69, .05); overflow: hidden; }
        .cal-topbar { padding: 14px 18px; border-bottom: 1px solid #E2E8F0; display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; background: #FFFFFF; }
        .cal-nav-grp { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
        .cal-nav-circle { width: 32px; height: 32px; border-radius: 9999px; border: 1px solid #E2E8F0; background: #FFFFFF; color: #0f172a; font-size: 15px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center; cursor: pointer; padding: 0; transition: background .14s; }
        .cal-nav-circle:hover { background: #f1f5f9; border-color: #cbd5e1; }
        .cal-hoy-pill { padding: 6px 14px; border-radius: 9999px; background: #f1f5f9; border: 1px solid #e2e8f0; color: #0f172a; font-size: 12px; font-weight: 700; cursor: pointer; }
        .cal-hoy-pill:hover { background: #e2e8f0; }
        .cal-title-range { font-size: 18px; font-weight: 800; color: #0f172a; margin: 0 6px; letter-spacing: -.015em; }
        .cal-view-switch { display: inline-flex; background: #f1f5f9; border-radius: 9999px; padding: 4px; gap: 2px; }
        .cal-view-btn { padding: 6px 14px; border-radius: 9999px; font-size: 12px; font-weight: 700; color: #475569; cursor: pointer; border: none; background: transparent; transition: all .14s; }
        .cal-view-btn.active { background: #ffffff; color: #0f172a !important; box-shadow: 0 1px 3px rgba(15, 23, 42, 0.12); }
        .cal-btn-gold { display: inline-flex; align-items: center; gap: 6px; background-color: #f5b82e !important; color: #0f172a !important; font-size: 12.5px; font-weight: 800; border-radius: 9999px; padding: 8px 16px; border: none; cursor: pointer; user-select: none; box-shadow: 0 3px 10px rgba(245, 184, 46, 0.3); white-space: nowrap; }
        .cal-btn-gold:hover { background-color: #eab308 !important; transform: translateY(-1px); }

        /* GRILLA SEMANA / DÍA */
        .cal-grid-scroll { overflow-x: auto; position: relative; }
        .cal-week-hdr { display: grid; grid-template-columns: 60px repeat(7, minmax(0, 1fr)); gap: 8px; padding: 10px 10px 10px 0; border-bottom: 1px solid #E2E8F0; background: #FFFFFF; align-items: stretch; }
        .cal-day-hdr { display: grid; grid-template-columns: 60px 1fr; gap: 8px; padding: 10px 10px 10px 0; border-bottom: 1px solid #E2E8F0; background: #FFFFFF; }
        .cal-col-hdr { min-width: 0; overflow: hidden; border-radius: 16px; padding: 8px 10px; text-align: center; border: 1px solid transparent; font-size: 12px; font-weight: 700; color: #475569; cursor: pointer; transition: all .14s; }
        .cal-col-hdr:hover { background: #f8fafc; }
        .cal-col-hdr.sel { background: #f1f5f9; border: 1px solid #e2e8f0; color: #0f172a; }
        .cal-col-hdr.today:not(.sel) { background: #EFF6FF; border: 1px solid #BFDBFE; color: #0f4c81; }
        .cal-col-hdr .dnum { display: block; font-size: 16px; font-weight: 800; color: #0f172a; margin-top: 2px; }
        .cal-col-hdr.today .dnum { color: #0f4c81; }
        .cal-fer-badge { display: inline-flex; align-items: center; gap: 4px; margin-top: 3px; background: #ffe4e6; color: #be123c; border: 1px solid #fecdd3; border-radius: 9999px; font-size: 9.5px; font-weight: 800; padding: 2px 7px; max-width: 100%; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; box-sizing: border-box; }

        .cal-hour-row { display: grid; grid-template-columns: 60px repeat(7, minmax(0, 1fr)); min-height: 58px; border-bottom: 1px solid #F1F5F9; position: relative; }
        .cal-hour-row.day-mode { grid-template-columns: 60px 1fr; }
        .cal-hour-lbl { font-size: 10.5px; font-weight: 700; color: #94A3B8; text-align: right; padding: 6px 8px 0 0; font-family: 'JetBrains Mono', monospace; }
        .cal-cell { min-width: 0; border-left: 1px solid #F1F5F9; padding: 4px 5px; position: relative; display: flex; flex-direction: column; gap: 4px; cursor: pointer; }
        .cal-cell:hover { background: #F8FAFC; }
        .cal-cell.holiday { background: #FFFBEB; }
        .cal-now-line { position: absolute; left: 56px; right: 0; border-top: 2px solid #fb7185; z-index: 20; pointer-events: none; }
        .cal-now-dot { position: absolute; left: -5px; top: -5px; width: 8px; height: 8px; border-radius: 9999px; background: #f43f5e; }

        /* TARJETAS DE EVENTO */
        .cal-ev { border-radius: 16px; padding: 10px 12px; font-size: 11px; line-height: 1.3; cursor: pointer; background-color: #f8fafc; border: 1px solid #cbd5e1; color: #0f172a; box-shadow: 0 2px 6px rgba(15, 23, 42, .05); transition: transform .12s, box-shadow .12s; }
        .cal-ev:hover { transform: translateY(-1px); box-shadow: 0 6px 14px rgba(15, 23, 42, .11); }
        .cal-ev.is-done { opacity: .66; border-style: dashed; }
        .cal-ev.is-done .cal-ev-tit { text-decoration: line-through; }
        .cal-ev.is-overdue { border-color: #FDA4AF !important; box-shadow: 0 2px 8px rgba(225, 29, 72, .12); }
        .cal-ev--PLAZO, .cal-ev--ADMINISTRATIVO { background-color: #fff1f2; border: 1px solid #fecdd3; color: #881337; }
        .cal-ev--PLAZO .cal-ev-tit, .cal-ev--ADMINISTRATIVO .cal-ev-tit { color: #881337; }
        .cal-ev--PLAZO .cal-ev-time, .cal-ev--PLAZO .cal-ev-pais,
        .cal-ev--ADMINISTRATIVO .cal-ev-time, .cal-ev--ADMINISTRATIVO .cal-ev-pais { color: #be123c; }
        .cal-ev--REUNION, .cal-ev--AUDIENCIA { background-color: #f0f9ff; border: 1px solid #bae6fd; color: #0c4a6e; }
        .cal-ev--REUNION .cal-ev-tit, .cal-ev--AUDIENCIA .cal-ev-tit { color: #0c4a6e; }
        .cal-ev--REUNION .cal-ev-time, .cal-ev--REUNION .cal-ev-pais,
        .cal-ev--AUDIENCIA .cal-ev-time, .cal-ev--AUDIENCIA .cal-ev-pais { color: #0369a1; }
        .cal-ev--PODER, .cal-ev--SOCIETARIO { background-color: #eef2ff; border: 1px solid #c7d2fe; color: #1e1b4b; }
        .cal-ev--PODER .cal-ev-tit, .cal-ev--SOCIETARIO .cal-ev-tit { color: #1e1b4b; }
        .cal-ev--PODER .cal-ev-time, .cal-ev--PODER .cal-ev-pais,
        .cal-ev--SOCIETARIO .cal-ev-time, .cal-ev--SOCIETARIO .cal-ev-pais { color: #4338ca; }
        .cal-ev--NOTARIAL, .cal-ev--CONTRATO, .cal-ev--DECLARACION, .cal-ev--RENOVACION { background-color: #fffbeb; border: 1px solid #fde68a; color: #78350f; }
        .cal-ev--NOTARIAL .cal-ev-tit, .cal-ev--CONTRATO .cal-ev-tit, .cal-ev--DECLARACION .cal-ev-tit, .cal-ev--RENOVACION .cal-ev-tit { color: #78350f; }
        .cal-ev--NOTARIAL .cal-ev-time, .cal-ev--NOTARIAL .cal-ev-pais,
        .cal-ev--CONTRATO .cal-ev-time, .cal-ev--CONTRATO .cal-ev-pais,
        .cal-ev--DECLARACION .cal-ev-time, .cal-ev--DECLARACION .cal-ev-pais,
        .cal-ev--RENOVACION .cal-ev-time, .cal-ev--RENOVACION .cal-ev-pais { color: #b45309; }

        .cal-ev-tit { font-size: 12px; font-weight: 800; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; margin-bottom: 4px; }
        .cal-ev-time { font-size: 11px; font-weight: 600; margin-bottom: 7px; white-space: nowrap; }
        .cal-ev-foot { display: flex; justify-content: space-between; align-items: center; gap: 6px; }
        .cal-ev-avs { display: inline-flex; align-items: center; }
        .cal-ev-av-tit { width: 22px; height: 22px; border-radius: 9999px; background: #1e293b; color: #ffffff; font-size: 9px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center; border: 1.5px solid #ffffff; z-index: 2; }
        .cal-ev-av-sup { width: 22px; height: 22px; border-radius: 9999px; background: #ffffff; color: #1e293b; border: 1.5px solid #cbd5e1; font-size: 9px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center; margin-left: -6px; z-index: 1; }
        .cal-ev-pais { font-size: 10.5px; font-weight: 700; white-space: nowrap; }

        /* VISTA MENSUAL */
        .cal-month-grid { display: grid; grid-template-columns: repeat(7, minmax(0, 1fr)); width: 100%; }
        .cal-month-dow { background: #F8FAFC; padding: 8px; text-align: center; font-size: 11px; font-weight: 800; color: #64748B; border-bottom: 1px solid #E2E8F0; border-right: 1px solid #F1F5F9; min-width: 0; }
        .cal-month-cell { min-width: 0; overflow: hidden; min-height: 98px; border-right: 1px solid #F1F5F9; border-bottom: 1px solid #F1F5F9; padding: 6px; display: flex; flex-direction: column; gap: 4px; cursor: pointer; }
        .cal-month-cell:hover { background: #F8FAFC; }
        .cal-month-cell.holiday { background: #FFF8F8; }
        .cal-month-cell.muted { background: #FAFAFA; color: #94A3B8; }

        /* HOVER POPOVER */
        #eventHoverPopover, .cal-popover { position: fixed; z-index: 9999 !important; width: 320px; background-color: #ffffff !important; opacity: 1 !important; border: 1px solid #e2e8f0; border-radius: 16px; box-shadow: 0 20px 25px -5px rgba(15, 23, 42, 0.15), 0 8px 10px -6px rgba(15, 23, 42, 0.1); padding: 14px; display: none; pointer-events: auto; box-sizing: border-box; }
        #eventHoverPopover.open, .cal-popover.open { display: block !important; }
        .cal-pop-tit { font-size: 13.5px; font-weight: 800; color: #0b2545; margin-bottom: 4px; }
        .cal-pop-row { font-size: 11.5px; color: #334155; margin-bottom: 4px; display: flex; justify-content: space-between; gap: 8px; }
        .cal-pop-actions { display: flex; gap: 6px; flex-wrap: wrap; margin-top: 9px; padding-top: 9px; border-top: 1px solid #F1F5F9; }

        /* MODALES Y DRAWER */
        .cal-modal-bg { position: fixed !important; inset: 0; width: 100vw !important; height: 100vh !important; background: rgba(11, 37, 69, .58) !important; backdrop-filter: blur(3px); z-index: 9990 !important; display: none; align-items: center; justify-content: center; padding: 14px; box-sizing: border-box; }
        .cal-modal-bg.open { display: flex !important; }
        .cal-modal { width: 100%; max-width: 680px; max-height: 94vh; background: #FFFFFF; border-radius: 16px; box-shadow: 0 24px 60px rgba(11, 37, 69, .28); display: flex; flex-direction: column; overflow: hidden; }
        .cal-modal-head { padding: 12px 18px; background-color: #0f4c81 !important; color: #FFFFFF !important; display: flex; justify-content: space-between; align-items: center; }
        .cal-modal-head h2, .cal-modal-head h3 { margin: 0; font-size: 15.5px; font-weight: 800; color: #ffffff !important; }
        .cal-modal-sub { font-size: 11.5px; font-weight: 600; color: #bae6fd !important; margin-top: 2px; }
        .cal-modal-close { width: 28px; height: 28px; border-radius: 9999px; background: rgba(255,255,255,.18); color: #FFFFFF !important; display: inline-flex; align-items: center; justify-content: center; cursor: pointer; font-weight: 800; border: 1px solid rgba(255,255,255,.25); }
        .cal-modal-tabs { display: flex; background: #F1F5F9; padding: 6px 14px; gap: 8px; border-bottom: 1px solid #E2E8F0; }
        .cal-mtab { flex: 1; text-align: center; padding: 7px 10px; border-radius: 9px; font-size: 12.5px; font-weight: 800; color: #475569; cursor: pointer; border: 1px solid transparent; }
        .cal-mtab.active { background: #FFFFFF; color: #0f4c81; border-color: #CBD5E1; box-shadow: 0 2px 6px rgba(15, 23, 42, .06); }
        .cal-modal-body { padding: 14px 18px; overflow-y: auto; flex: 1; display: flex; flex-direction: column; gap: 9px; }
        .cal-modal-foot { padding: 11px 18px; border-top: 1px solid #E2E8F0; background: #F8FAFC; display: flex; justify-content: flex-end; gap: 8px; flex-wrap: wrap; }
        .cal-lbl { font-size: 10.5px; font-weight: 800; text-transform: uppercase; color: #64748B; display: block; margin-bottom: 4px; letter-spacing: .03em; }
        .cal-g2 { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
        .cal-g3 { display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 10px; }
        @media (max-width: 640px) { .cal-g2, .cal-g3 { grid-template-columns: 1fr; } }

        /* EVIDENCIA DE CUMPLIMIENTO (DRAG & DROP) */
        .cal-evid-drop { border: 2px dashed #CBD5E1; border-radius: 12px; padding: 20px 14px; text-align: center; background: #F8FAFC; cursor: pointer; transition: border-color .15s, background .15s; display: flex; flex-direction: column; align-items: center; gap: 6px; }
        .cal-evid-drop:hover, .cal-evid-drop.dragover { border-color: #0f4c81; background: #EFF6FF; }
        .cal-evid-prev { display: none; align-items: center; justify-content: space-between; gap: 10px; padding: 10px 12px; border-radius: 10px; background: #ECFDF5; border: 1px solid #A7F3D0; }
        .cal-evid-prev.show { display: flex; }
        .cal-evid-thumb { width: 44px; height: 44px; border-radius: 8px; object-fit: cover; border: 1px solid #A7F3D0; flex-shrink: 0; }
        .cal-evid-card { background: #ECFDF5; border: 1px solid #A7F3D0; border-radius: 12px; padding: 12px; display: flex; flex-direction: column; gap: 8px; }
        .cal-evid-file { display: flex; align-items: center; justify-content: space-between; gap: 10px; background: #FFFFFF; border: 1px solid #A7F3D0; border-radius: 9px; padding: 8px 10px; }

        .cal-drawer-bg { position: fixed !important; inset: 0; background: rgba(11, 37, 69, .42) !important; z-index: 9985 !important; display: none; justify-content: flex-end; }
        .cal-drawer-bg.open { display: flex !important; }
        .cal-drawer { width: 100%; max-width: 440px; height: 100vh; background: #FFFFFF; box-shadow: -12px 0 36px rgba(11, 37, 69, .24); display: flex; flex-direction: column; }

        .cal-pill { display: inline-flex; align-items: center; gap: 4px; padding: 2px 8px; border-radius: 9999px; font-size: 10.5px; font-weight: 800; }
        .cal-pill--blue { background: #EFF6FF; color: #0f4c81; border: 1px solid #BFDBFE; }
        .cal-pill--amber { background: #FFFBEB; color: #B45309; border: 1px solid #FDE68A; }
        .cal-pill--green { background: #ECFDF5; color: #047857; border: 1px solid #A7F3D0; }
        .cal-pill--red { background: #FEF2F2; color: #DC2626; border: 1px solid #FECACA; }
        .cal-pais-dd { position: relative; width: 100%; }
        .cal-pais-btn { width: 100%; height: 36px; border-radius: 10px; border: 1px solid #cbd5e1; padding: 0 10px; font-size: 13px; background: #ffffff; color: #0f172a; display: flex; align-items: center; justify-content: space-between; cursor: pointer; box-sizing: border-box; }
        .cal-pais-btn:hover { border-color: #94a3b8; }
        .cal-pais-menu { display: none; position: absolute; left: 0; right: 0; top: 40px; background: #ffffff; border: 1px solid #cbd5e1; border-radius: 12px; box-shadow: 0 10px 25px rgba(15,23,42,.16); z-index: 200; padding: 4px; max-height: 240px; overflow-y: auto; }
        .cal-pais-menu.open { display: block; }
        .cal-pais-opt { display: flex; align-items: center; gap: 8px; padding: 7px 10px; border-radius: 8px; font-size: 12.5px; font-weight: 600; color: #0f172a; cursor: pointer; }
        .cal-pais-opt:hover, .cal-pais-opt.active { background: #f1f5f9; color: #0f4c81; }
        .cal-flag-img { width: 16px; height: 12px; border-radius: 2px; object-fit: cover; box-shadow: 0 0 0 1px rgba(15,23,42,.12); flex-shrink: 0; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cal-wrap">
        <div class="cal-layout">
            <!-- COLUMNA IZQUIERDA (275px) -->
            <div class="cal-side">
                <!-- Minicalendario mensual interactivo -->
                <div class="cal-card" style="overflow:visible;position:relative;z-index:40;">
                    <div class="cal-mini-head" style="gap:6px;">
                        <span id="lblMiniMes" style="display:none;">Noviembre 2026</span>
                        <div style="display:flex;align-items:center;gap:4px;flex:1;min-width:0;position:relative;">
                            <div id="miniMesWrap" style="position:relative;">
                                <div id="miniMesBtn" role="button" tabindex="0" onclick="toggleMiniMesMenu(event)" style="height:26px;border:1px solid #E2E8F0;border-radius:8px;padding:0 8px;font-size:12px;font-weight:800;color:#0b2545;background:#F8FAFC;cursor:pointer;display:inline-flex;align-items:center;gap:5px;white-space:nowrap;">
                                    <span id="miniMesLbl">Noviembre</span>
                                    <span style="font-size:9px;color:#64748b;">▼</span>
                                </div>
                                <div id="miniMesMenu" class="cal-pais-menu" style="width:130px;top:30px;padding:4px;" onclick="event.stopPropagation()">
                                    <div class="cal-pais-opt" onclick="selMiniMes(0)">Enero</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(1)">Febrero</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(2)">Marzo</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(3)">Abril</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(4)">Mayo</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(5)">Junio</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(6)">Julio</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(7)">Agosto</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(8)">Septiembre</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(9)">Octubre</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(10)">Noviembre</div>
                                    <div class="cal-pais-opt" onclick="selMiniMes(11)">Diciembre</div>
                                </div>
                            </div>
                            <input type="number" id="miniInpAnio" min="2000" max="2050" maxlength="4" oninput="this.value=this.value.replace(/\D/g,'').slice(0,4);" onchange="irAMesAnioMini()" onkeydown="if(event.key==='Enter'){event.preventDefault();irAMesAnioMini();}" style="width:60px;height:26px;border:1px solid #E2E8F0;border-radius:8px;padding:0 6px;font-size:12px;font-weight:800;color:#0b2545;background:#F8FAFC;box-sizing:border-box;" />
                        </div>
                        <div class="cal-mini-nav">
                            <button type="button" class="cal-mini-btn" onclick="moverMiniMes(-1)">‹</button>
                            <button type="button" class="cal-mini-btn" onclick="moverMiniMes(1)">›</button>
                        </div>
                    </div>
                    <div class="cal-mini-grid" id="miniCalGrid"></div>
                </div>

                <!-- Tarjeta destacada: Próxima Actuación Crítica -->
                <div class="cal-crit-card" id="cardProxCritica" onclick="abrirProximaCritica()">
                    <div class="cal-crit-eyebrow">
                        <span style="display:inline-flex;align-items:center;gap:5px;"><svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><line x1="12" y1="8" x2="12" y2="12"/><line x1="12" y1="16" x2="12.01" y2="16"/></svg> Próxima Actuación Crítica</span>
                        <span id="critConfBadge"></span>
                    </div>
                    <div class="cal-crit-tit" id="critTit">Sin actuaciones próximas</div>
                    <div class="cal-crit-meta" id="critMeta">Agenda al día</div>
                    <div style="display:flex;justify-content:space-between;align-items:center;">
                        <div class="cal-av-pair" id="critAvatars"></div>
                        <span style="font-size:11px;font-weight:700;color:#BAE6FD;">Ver ficha →</span>
                    </div>
                </div>

                <!-- Filtros por tipo y país -->
                <div class="cal-card" style="overflow:visible;position:relative;z-index:45;">
                    <div class="cal-flt-box">
                        <div class="cal-flt-title">Filtrar por actuación</div>
                        <input type="hidden" id="fltTipoCal" value="" />
                        <div class="cal-pais-dd" id="fltActCalWrap">
                            <div class="cal-pais-btn" role="button" tabindex="0" onclick="toggleActDropdown(event)">
                                <span id="fltActCalLbl" style="display:flex;align-items:center;gap:6px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">
                                    <span style="display:inline-flex;gap:3px;flex-shrink:0;"><span class="cal-dot" style="background:#f43f5e;"></span><span class="cal-dot" style="background:#0ea5e9;"></span><span class="cal-dot" style="background:#6366f1;"></span><span class="cal-dot" style="background:#f59e0b;"></span></span>
                                    Todas las actuaciones
                                </span>
                                <span style="font-size:10px;color:#64748b;">▼</span>
                            </div>
                            <div class="cal-pais-menu" id="fltActCalMenu" style="padding:6px;max-height:260px;" onclick="event.stopPropagation()">
                                <input type="text" id="txtBuscaActFlt" class="cal-inp" style="width:100%;height:30px;font-size:12px;margin-bottom:5px;" placeholder="Buscar actuación..." oninput="filtrarListaActuacion()" />
                                <div id="fltActItemsWrap">
                                    <div class="cal-pais-opt cal-act-item active" onclick="seleccionarActFiltro('','Todas las actuaciones','')"><span style="display:inline-flex;gap:3px;flex-shrink:0;"><span class="cal-dot" style="background:#f43f5e;"></span><span class="cal-dot" style="background:#0ea5e9;"></span><span class="cal-dot" style="background:#6366f1;"></span><span class="cal-dot" style="background:#f59e0b;"></span></span> Todas las actuaciones</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('PLAZO','Plazos Procesales','#f43f5e')"><span class="cal-dot" style="background:#f43f5e;"></span> Plazos Procesales</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('ADMINISTRATIVO','Plazos Administrativos','#e11d48')"><span class="cal-dot" style="background:#e11d48;"></span> Plazos Administrativos</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('AUDIENCIA','Audiencias','#0284c7')"><span class="cal-dot" style="background:#0284c7;"></span> Audiencias</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('REUNION','Reuniones Zoom / Teams','#0ea5e9')"><span class="cal-dot" style="background:#0ea5e9;"></span> Reuniones Zoom / Teams</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('PODER','Poderes y Nombramientos','#6366f1')"><span class="cal-dot" style="background:#6366f1;"></span> Poderes y Nombramientos</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('SOCIETARIO','Vencimientos Societarios','#4f46e5')"><span class="cal-dot" style="background:#4f46e5;"></span> Vencimientos Societarios</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('NOTARIAL','Citas Notariales / Presenciales','#f59e0b')"><span class="cal-dot" style="background:#f59e0b;"></span> Citas Notariales / Presenciales</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('CONTRATO','Contratos y Renovaciones','#d97706')"><span class="cal-dot" style="background:#d97706;"></span> Contratos y Renovaciones</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('RENOVACION','Renovaciones / Licencias','#b45309')"><span class="cal-dot" style="background:#b45309;"></span> Renovaciones / Licencias</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('DECLARACION','Declaraciones','#f59e0b')"><span class="cal-dot" style="background:#f59e0b;"></span> Declaraciones</div>
                                    <div class="cal-pais-opt cal-act-item" onclick="seleccionarActFiltro('OTRO','Otros tipos','#64748b')"><span class="cal-dot" style="background:#64748b;"></span> Otros tipos</div>
                                </div>
                            </div>
                        </div>

                        <div class="cal-flt-title" style="margin-top:6px;">País / Jurisdicción</div>
                        <input type="hidden" id="fltPaisCal" value="" />
                        <div class="cal-pais-dd" id="fltPaisCalWrap">
                            <div class="cal-pais-btn" role="button" tabindex="0" onclick="togglePaisDropdown(event)">
                                <span id="fltPaisCalLbl" style="display:flex;align-items:center;gap:7px;"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#0f4c81" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/></svg> Todos los países</span>
                                <span style="font-size:10px;color:#64748b;">▼</span>
                            </div>
                            <div class="cal-pais-menu" id="fltPaisCalMenu" style="padding:6px;max-height:260px;" onclick="event.stopPropagation()">
                                <input type="text" id="txtBuscaPaisFlt" class="cal-inp" style="width:100%;height:30px;font-size:12px;margin-bottom:5px;" placeholder="Buscar país..." oninput="filtrarListaPais()" />
                                <div id="fltPaisItemsWrap">
                                    <div class="cal-pais-opt active" onclick="seleccionarPaisFiltro('','Todos los países')"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#0f4c81" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/></svg> Todos los países</div>
                                    <div class="cal-pais-opt" onclick="seleccionarPaisFiltro('EC','Ecuador')"><img class="cal-flag-img" src="https://flagcdn.com/w20/ec.png" alt="EC" /> Ecuador</div>
                                    <div class="cal-pais-opt" onclick="seleccionarPaisFiltro('BR','Brasil')"><img class="cal-flag-img" src="https://flagcdn.com/w20/br.png" alt="BR" /> Brasil</div>
                                    <div class="cal-pais-opt" onclick="seleccionarPaisFiltro('CO','Colombia')"><img class="cal-flag-img" src="https://flagcdn.com/w20/co.png" alt="CO" /> Colombia</div>
                                    <div class="cal-pais-opt" onclick="seleccionarPaisFiltro('PE','Perú')"><img class="cal-flag-img" src="https://flagcdn.com/w20/pe.png" alt="PE" /> Perú</div>
                                    <div class="cal-pais-opt" onclick="seleccionarPaisFiltro('MX','México')"><img class="cal-flag-img" src="https://flagcdn.com/w20/mx.png" alt="MX" /> México</div>
                                    <div class="cal-pais-opt" onclick="seleccionarPaisFiltro('ES','España')"><img class="cal-flag-img" src="https://flagcdn.com/w20/es.png" alt="ES" /> España</div>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Tarjeta inferior izquierda: Agendas y Feriados -->
                <div class="cal-card" style="overflow:visible;position:relative;z-index:20;">
                    <div class="cal-flt-box">
                        <div style="display:flex;justify-content:space-between;align-items:center;gap:6px;">
                            <span style="font-size:13px;font-weight:800;color:#0f172a;">Agendas y Feriados</span>
                            <span style="background:#ecfdf5;color:#047857;border:1px solid #a7f3d0;border-radius:9999px;padding:2px 8px;font-size:10px;font-weight:800;">● .ICS Activo</span>
                        </div>
                        <div style="font-size:11px;color:#64748B;">Sincronización de calendario y móvil</div>
                        <span id="btnQrSyncCal" role="button" tabindex="0" onclick="abrirModalQrSync()" style="display:flex;align-items:center;justify-content:center;gap:7px;background:#0f4c81;color:#ffffff;border-radius:12px;padding:9px 12px;font-size:12px;font-weight:700;cursor:pointer;text-align:center;"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="5" y="2" width="14" height="20" rx="2" ry="2"/><line x1="12" y1="18" x2="12.01" y2="18"/></svg> Sincronizar Celular (QR)</span>
                        <span id="lblCalSyncOk" style="display:none;align-items:center;justify-content:center;gap:6px;background:#ecfdf5;color:#047857;border:1px solid #a7f3d0;border-radius:12px;padding:8px 12px;font-size:12px;font-weight:700;text-align:center;">Calendario conectado y sincronizado</span>
                        <span role="button" tabindex="0" onclick="abrirModalResumenDiario()" style="display:flex;align-items:center;justify-content:center;gap:7px;background:#f8fafc;color:#0f4c81;border:1px solid #bfdbfe;border-radius:12px;padding:8px 12px;font-size:12px;font-weight:700;cursor:pointer;text-align:center;"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z"/><polyline points="22,6 12,13 2,6"/></svg> Resumen Diario de Alertas</span>
                    </div>
                </div>
            </div>

            <!-- COLUMNA DERECHA PRINCIPAL -->
            <div class="cal-main">
                <div class="cal-topbar">
                    <div class="cal-nav-grp">
                        <button type="button" class="cal-nav-circle" onclick="navegarFecha(-1)" title="Anterior">‹</button>
                        <span class="cal-title-range" id="lblRangoPrincipal"></span>
                        <button type="button" class="cal-nav-circle" onclick="navegarFecha(1)" title="Siguiente">›</button>
                        <button type="button" class="cal-hoy-pill" onclick="irAHoy()">Hoy</button>
                    </div>
                    <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;">
                        <div class="cal-view-switch">
                            <button type="button" class="cal-view-btn" data-v="DIA" onclick="cambiarVistaCal('DIA', this)">Día</button>
                            <button type="button" class="cal-view-btn active" data-v="SEMANA" onclick="cambiarVistaCal('SEMANA', this)">Semana</button>
                            <button type="button" class="cal-view-btn" data-v="MES" onclick="cambiarVistaCal('MES', this)">Mes</button>
                        </div>
                        <span role="button" tabindex="0" class="cal-btn-sec" onclick="LegalImport.abrir({ modulo: 'CALENDARIO', onSuccess: function(){ location.reload(); } })">Importar</span>
                        <span role="button" tabindex="0" class="cal-btn-sec" onclick="sincronizarCalendarioOAuth(this)" title="Sincronizar el calendario conectado">🔄 Sincronizar</span>
                        <span role="button" tabindex="0" class="cal-btn-gold" onclick="abrirModalAgendar('PLAZO', '')"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/><line x1="12" y1="14" x2="12" y2="18"/><line x1="10" y1="16" x2="14" y2="16"/></svg> Agendar</span>
                    </div>
                </div>
                <div class="cal-grid-scroll" id="calGridContainer"></div>
            </div>
        </div>
    </div>

    <!-- HOVER POPOVER FLOTANTE -->
    <div id="eventHoverPopover" class="cal-popover" onmouseenter="cancelarCierrePopover()" onmouseleave="programarCierrePopover()"></div>

    <!-- MODAL COMPACTO (+ AGENDAR) CON 2 PESTAÑAS -->
    <div id="modalAgendarBg" class="cal-modal-bg">
        <div class="cal-modal">
            <div class="cal-modal-head">
                <div>
                    <h2 id="lblModalAgTit" style="color:#ffffff !important;">Agendar Actuación o Reunión</h2>
                    <div class="cal-modal-sub" style="color:#bae6fd !important;">Control de plazos legales, feriados y reuniones virtuales</div>
                </div>
                <span role="button" tabindex="0" class="cal-modal-close" onclick="cerrarModalAgendar()">✕</span>
            </div>
            <div class="cal-modal-tabs">
                <div class="cal-mtab active" id="tabAgPlazo" onclick="cambiarTabModalAg('PLAZO')" style="display:inline-flex;align-items:center;justify-content:center;gap:6px;"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg> Plazo / Vencimiento</div>
                <div class="cal-mtab" id="tabAgReunion" onclick="cambiarTabModalAg('REUNION')" style="display:inline-flex;align-items:center;justify-content:center;gap:6px;"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polygon points="23 7 16 12 23 17 23 7"/><rect x="1" y="5" width="15" height="14" rx="2" ry="2"/></svg> Reunión o Cita</div>
            </div>
            <div class="cal-modal-body">
                <input type="hidden" id="hdEvId" value="0" />

                <!-- CAMPOS COMUNES SUPERIORES -->
                <div>
                    <label class="cal-lbl" id="lblAgTitulo">Título del Plazo / Actuación *</label>
                    <input type="text" id="agTitulo" class="cal-inp" maxlength="200" style="width:100%;" placeholder="Ej. Contestación de demanda o vencimiento de poder" />
                </div>
                <div class="cal-g2">
                    <div>
                        <label class="cal-lbl">Expediente / Asunto vinculado</label>
                        <select id="agExpediente" class="cal-inp" style="width:100%;" onchange="alCambiarExpedienteModal()"></select>
                    </div>
                    <div id="wrapAgTipoAct">
                        <label class="cal-lbl">Tipo de Actuación *</label>
                        <select id="agTipoAct" class="cal-inp" style="width:100%;" onchange="alCambiarTipoActuacion()">
                            <option value="PLAZO">Plazo Procesal (30/15/7/3/1d)</option>
                            <option value="ADMINISTRATIVO">Plazo / Término Administrativo (30/15/7/3/1d)</option>
                            <option value="AUDIENCIA">Audiencia / Comparecencia (30/15/7/3/1d)</option>
                            <option value="PODER">Poder / Nombramiento (90/60d)</option>
                            <option value="SOCIETARIO">Vencimiento Societario (90/60d)</option>
                            <option value="NOTARIAL">Cita Notarial / Trámite (30/15/7/3/1d)</option>
                            <option value="CONTRATO">Vencimiento Contrato (30/15/7/3/1d)</option>
                            <option value="RENOVACION">Renovación / Licencia (30/15/7/3/1d)</option>
                            <option value="DECLARACION">Declaración (30/15/7/3/1d)</option>
                            <option value="OTRO">Otro (especificar...)</option>
                        </select>
                        <input type="text" id="agTipoOtro" class="cal-inp" maxlength="30" style="width:100%;margin-top:6px;display:none;" placeholder="Ej. Registro Sanitario, Trámite IESS" />
                    </div>
                    <div id="wrapAgModalidad" style="display:none;">
                        <label class="cal-lbl">Modalidad *</label>
                        <select id="agModalidad" class="cal-inp" style="width:100%;" onchange="alCambiarModalidadReunion()">
                            <option value="ZOOM">Zoom</option>
                            <option value="TEAMS">Microsoft Teams</option>
                            <option value="PRESENCIAL">Presencial (Dirección física)</option>
                        </select>
                    </div>
                </div>

                <!-- BLOQUE PESTAÑA 1: CALCULADORA DE PLAZOS -->
                <div id="secAgPlazo" style="background:#F8FAFC;border:1px solid #CBD5E1;border-radius:12px;padding:12px;display:flex;flex-direction:column;gap:9px;">
                    <div style="font-size:11px;font-weight:800;color:#0b2545;text-transform:uppercase;">Calculadora Automática de Vencimiento (Feriados + Fines de Semana)</div>
                    <div class="cal-g3">
                        <div style="position:relative;">
                            <label class="cal-lbl">País / Feriados *</label>
                            <input type="hidden" id="agPaisPlazo" value="EC" />
                            <div style="position:relative;width:100%;">
                                <input id="agPaisPlazoGhost" type="text" class="cal-inp" readonly tabindex="-1" aria-hidden="true"
                                    style="position:absolute;inset:0;width:100%;color:#94a3b8;background:#ffffff;pointer-events:none;z-index:1;box-sizing:border-box;" />
                                <input id="agPaisPlazoTxt" type="text" class="cal-inp" autocomplete="off" placeholder="Buscar país (ej. Ecuador)..."
                                    style="position:relative;width:100%;background:transparent;z-index:2;box-sizing:border-box;" />
                            </div>
                            <div id="agPaisPlazoDrop" class="cal-pais-menu" style="z-index:350;top:100%;margin-top:4px;"></div>
                        </div>
                        <div>
                            <label class="cal-lbl">Fecha Notificación</label>
                            <input type="date" id="agFechaNotif" class="cal-inp" style="width:100%;" onchange="recalcularVencimientoPlazo()" />
                        </div>
                        <div>
                            <label class="cal-lbl">Días de Plazo / Término</label>
                            <input type="number" id="agDiasPlazo" class="cal-inp" style="width:100%;" min="1" max="730" placeholder="Ej. 10" oninput="if(this.value!==''){var n=parseInt(this.value,10);if(n>730)this.value=730;else if(n<1)this.value=1;}recalcularVencimientoPlazo()" />
                        </div>
                    </div>
                    <div class="cal-g2" style="align-items:center;">
                        <div>
                            <label class="cal-lbl">Cómputo Legal</label>
                            <select id="agTipoComputo" class="cal-inp" style="width:100%;" onchange="recalcularVencimientoPlazo()">
                                <option value="HABILES">Días Hábiles (excluye sáb/dom + feriados)</option>
                                <option value="CALENDARIO">Días Calendario (corridos)</option>
                            </select>
                        </div>
                        <div id="lblCalcDetalle" style="font-size:11.5px;color:#0f4c81;font-weight:700;padding-top:14px;"></div>
                    </div>
                    <div id="lblAlertasPreview" style="font-size:11px;color:#475569;background:#FFFFFF;border:1px solid #E2E8F0;border-radius:8px;padding:6px 9px;"></div>
                </div>

                <!-- BLOQUE PESTAÑA 2: REUNIÓN ZOOM / TEAMS / PRESENCIAL -->
                <div id="secAgReunion" style="display:none;background:#F8FAFC;border:1px solid #CBD5E1;border-radius:12px;padding:12px;flex-direction:column;gap:9px;">
                    <div style="display:flex;gap:8px;align-items:end;">
                        <div style="flex:1;min-width:0;">
                            <label class="cal-lbl" id="lblEnlaceDir">Enlace de Zoom</label>
                            <input type="text" id="agEnlace" class="cal-inp" maxlength="400" style="width:100%;" placeholder="https://zoom.us/j/..." />
                        </div>
                        <div id="wrapBotonesVideo" style="display:flex;flex:0 0 auto;">
                            <span role="button" class="cal-btn-sec" onclick="generarEnlaceVideoAutomatico()" style="background:#eff6ff;border-color:#93c5fd;color:#0f4c81;height:36px;padding:0 16px;justify-content:center;gap:6px;white-space:nowrap;"><svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"/></svg> Generar</span>
                        </div>
                    </div>
                    <input type="hidden" id="agMeetingId" />
                    <input type="hidden" id="agMeetingPasscode" />
                    <div>
                        <label class="cal-lbl">Correos de Invitados (envío automático de invitación)</label>
                        <div style="display:flex;gap:6px;align-items:center;">
                            <input type="email" id="agCorreoInput" class="cal-inp" style="flex:1;" placeholder="cliente@empresa.com" onkeydown="if(event.key==='Enter'){event.preventDefault();agregarCorreoInvitado();}" />
                            <button type="button" class="cal-btn-hero" style="height:36px;padding:0 14px;border-radius:10px;" onclick="agregarCorreoInvitado()" title="Agregar correo a la lista">＋</button>
                        </div>
                        <div id="agCorreosChips" style="display:flex;flex-wrap:wrap;gap:6px;margin-top:6px;"></div>
                    </div>
                </div>

                <!-- FECHA FINAL, HORA Y RESPONSABLES TITULAR + SUPLENTE -->
                <div class="cal-g3">
                    <div>
                        <label class="cal-lbl">Fecha Final *</label>
                        <input type="date" id="agFechaFinal" class="cal-inp" style="width:100%;" onchange="actualizarConversionHoraria()" />
                    </div>
                    <div>
                        <label class="cal-lbl">Hora Inicio (EC)</label>
                        <input type="time" id="agHoraIni" class="cal-inp" style="width:100%;" step="60" onchange="alCambiarHoraIni()" />
                    </div>
                    <div>
                        <label class="cal-lbl">Hora Fin (EC)</label>
                        <input type="time" id="agHoraFin" class="cal-inp" style="width:100%;" step="60" onchange="actualizarConversionHoraria()" />
                    </div>
                </div>

                <div class="cal-g2">
                    <div>
                        <label class="cal-lbl">Abogada Titular *</label>
                        <input type="hidden" id="agTitular" value="" />
                        <div class="cal-pais-dd" id="wrapAgTitular">
                            <div class="cal-pais-btn" role="button" tabindex="0" onclick="toggleRespDropdown('agTitular', event)">
                                <span id="lblAgTitular" style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">-- Seleccionar --</span>
                                <span style="font-size:10px;color:#64748b;">▼</span>
                            </div>
                            <div class="cal-pais-menu" id="menuAgTitular" style="padding:6px;max-height:190px;z-index:80;" onclick="event.stopPropagation()">
                                <input type="text" id="txtBuscaAgTitular" class="cal-inp" style="width:100%;height:30px;font-size:12px;margin-bottom:5px;" placeholder="Buscar abogada..." oninput="renderRespDropdown('agTitular')" />
                                <div id="listAgTitular" style="max-height:130px;overflow-y:auto;"></div>
                            </div>
                        </div>
                    </div>
                    <div>
                        <label class="cal-lbl">Responsable Suplente * (distinto)</label>
                        <input type="hidden" id="agSuplente" value="" />
                        <div class="cal-pais-dd" id="wrapAgSuplente">
                            <div class="cal-pais-btn" role="button" tabindex="0" onclick="toggleRespDropdown('agSuplente', event)">
                                <span id="lblAgSuplente" style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">-- Seleccionar --</span>
                                <span style="font-size:10px;color:#64748b;">▼</span>
                            </div>
                            <div class="cal-pais-menu" id="menuAgSuplente" style="padding:6px;max-height:190px;z-index:80;" onclick="event.stopPropagation()">
                                <input type="text" id="txtBuscaAgSuplente" class="cal-inp" style="width:100%;height:30px;font-size:12px;margin-bottom:5px;" placeholder="Buscar responsable..." oninput="renderRespDropdown('agSuplente')" />
                                <div id="listAgSuplente" style="max-height:130px;overflow-y:auto;"></div>
                            </div>
                        </div>
                    </div>
                </div>

                <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;padding-top:4px;">
                    <label class="cal-switch-lbl" id="wrapConfirmAbog">
                        <input type="checkbox" id="chkConfirmadoAbogada" class="cal-switch-inp" checked="checked" />
                        <span class="cal-switch-track"><span class="cal-switch-thumb"></span></span>
                        <span>Confirmado por abogada responsable (fecha validada)</span>
                    </label>
                    <label class="cal-switch-lbl">
                        <input type="checkbox" id="chkDescargarIcs" class="cal-switch-inp" />
                        <span class="cal-switch-track"><span class="cal-switch-thumb"></span></span>
                        <span>Descargar archivo .ICS al guardar</span>
                    </label>
                </div>
            </div>
            <div class="cal-modal-foot">
                <span role="button" tabindex="0" class="cal-btn-sec" onclick="cerrarModalAgendar()">Cancelar</span>
                <span role="button" tabindex="0" id="btnGuardarEventoCal" class="cal-btn-hero" onclick="guardarEventoCalendario()">Guardar en Agenda</span>
            </div>
        </div>
    </div>

    <!-- MODAL FICHA DE EVENTO Y MINUTA -> TAREAS -->
    <div id="modalFichaEvBg" class="cal-modal-bg" onclick="if(event.target===this)cerrarFichaEvento();">
        <div class="cal-modal">
            <div class="cal-modal-head">
                <div>
                    <div id="fichaEvTipo" style="font-size:10.5px;font-weight:800;color:#BAE6FD;text-transform:uppercase;"></div>
                    <h3 id="fichaEvTit" style="color:#ffffff !important;">Detalle de Actuación</h3>
                </div>
                <span role="button" tabindex="0" class="cal-modal-close" onclick="cerrarFichaEvento()">✕</span>
            </div>
            <div class="cal-modal-body" id="fichaEvBody"></div>
            <div class="cal-modal-foot" id="fichaEvFoot"></div>
        </div>
    </div>

    <!-- MODAL EVIDENCIA AL MARCAR CUMPLIDO -->
    <div id="modalEvidenciaBg" class="cal-modal-bg" style="z-index:10060 !important;" onclick="if(event.target===this)cerrarModalEvidencia();">
        <div class="cal-modal" style="max-width:500px;">
            <div class="cal-modal-head">
                <div>
                    <div style="font-size:10.5px;font-weight:800;color:#BAE6FD;text-transform:uppercase;">Completar evento</div>
                    <h3 style="color:#ffffff !important;">Respaldo de cumplimiento</h3>
                </div>
                <span role="button" tabindex="0" class="cal-modal-close" onclick="cerrarModalEvidencia()">✕</span>
            </div>
            <div class="cal-modal-tabs">
                <span id="tabEvidArchivo" role="button" tabindex="0" class="cal-mtab active" onclick="cambiarModoEvidencia('archivo')">📎 Subir archivo de respaldo</span>
                <span id="tabEvidSinArchivo" role="button" tabindex="0" class="cal-mtab" onclick="cambiarModoEvidencia('sin_archivo')">💬 Sin archivo (solo comentario)</span>
            </div>
            <div class="cal-modal-body">
                <div id="evidSecArchivo" style="display:flex;flex-direction:column;gap:8px;">
                    <div style="font-size:12px;color:#475569;">Puedes arrastrar aquí un documento, foto, captura de transferencia (o pegar con <strong>Ctrl + V</strong>), PDF o correo.</div>
                    <div id="evidDropZone" class="cal-evid-drop" onclick="document.getElementById('evidFileInput').click()">
                        <input id="evidFileInput" type="file" style="display:none;" onchange="seleccionarArchivoEvidencia(this.files[0])" />
                        <div style="font-size:22px;line-height:1;">📎</div>
                        <div style="font-size:12.5px;font-weight:800;color:#0f172a;">Arrastra y suelta tu archivo aquí</div>
                        <div style="font-size:11.5px;color:#64748b;">o <span style="color:#0f4c81;text-decoration:underline;font-weight:700;">haz clic para buscar</span> · también puedes usar <strong>Ctrl + V</strong></div>
                        <div style="font-size:10.5px;color:#94a3b8;">Máximo 25 MB</div>
                    </div>
                    <div id="evidPreviewBox" class="cal-evid-prev">
                        <div style="display:flex;align-items:center;gap:10px;min-width:0;">
                            <img id="evidThumbImg" class="cal-evid-thumb" style="display:none;" alt="Vista previa" />
                            <span id="evidThumbIcon" style="font-size:20px;flex-shrink:0;">📄</span>
                            <div style="min-width:0;">
                                <div id="evidPreviewNombre" style="font-size:12.5px;font-weight:700;color:#0f172a;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;"></div>
                                <div id="evidPreviewPeso" style="font-size:11px;color:#047857;"></div>
                            </div>
                        </div>
                        <span role="button" tabindex="0" onclick="quitarArchivoEvidencia()" style="font-size:11.5px;color:#DC2626;font-weight:700;cursor:pointer;flex-shrink:0;">Quitar</span>
                    </div>
                </div>
                <div id="evidSecSinArchivo" style="display:none;background:#F8FAFC;border:1px solid #E2E8F0;border-radius:10px;padding:10px 12px;font-size:12px;color:#475569;">
                    Útil para reuniones o gestiones que no requieren documento adjunto. Si deseas, deja una breve nota abajo.
                </div>
                <div>
                    <label class="cal-lbl" for="evidObsInput">Comentario de cumplimiento (opcional)</label>
                    <input type="text" id="evidObsInput" class="cal-inp" maxlength="500" placeholder="Ej. Comprobante de transferencia adjunto..." />
                </div>
            </div>
            <div class="cal-modal-foot">
                <span role="button" tabindex="0" class="cal-btn-sec" onclick="cerrarModalEvidencia()">Cancelar</span>
                <span id="btnConfirmarEvidencia" role="button" tabindex="0" class="cal-btn-hero" style="background:#047857 !important;border-color:#047857 !important;opacity:0.45;pointer-events:none;" onclick="confirmarMarcarCumplido()">Subir y marcar cumplido</span>
            </div>
        </div>
    </div>

    <!-- CAJÓN LATERAL: GESTIONAR FERIADOS POR PAÍS -->
    <div id="drawerFeriadosBg" class="cal-drawer-bg" onclick="if(event.target===this)cerrarDrawerFeriados();">
        <div class="cal-drawer">
            <div class="cal-modal-head">
                <h3>🗓️ Feriados Oficiales y Locales</h3>
                <span role="button" tabindex="0" class="cal-modal-close" onclick="cerrarDrawerFeriados()">✕</span>
            </div>
            <div class="cal-modal-body">
                <div style="background:#F8FAFC;border:1px solid #CBD5E1;border-radius:12px;padding:12px;display:flex;flex-direction:column;gap:8px;">
                    <div style="font-size:11px;font-weight:800;color:#0b2545;text-transform:uppercase;">＋ Agregar Feriado / Decreto</div>
                    <div class="cal-g2">
                        <select id="ferPais" class="cal-inp">
                            <option value="EC|Ecuador">Ecuador</option>
                            <option value="AR|Argentina">Argentina</option>
                            <option value="BR|Brasil">Brasil</option>
                            <option value="CL|Chile">Chile</option>
                            <option value="CO|Colombia">Colombia</option>
                            <option value="CR|Costa Rica">Costa Rica</option>
                            <option value="ES|España">España</option>
                            <option value="US|Estados Unidos">Estados Unidos</option>
                            <option value="MX|México">México</option>
                            <option value="PA|Panamá">Panamá</option>
                            <option value="PY|Paraguay">Paraguay</option>
                            <option value="PE|Perú">Perú</option>
                            <option value="UY|Uruguay">Uruguay</option>
                            <option value="BO|Bolivia">Bolivia</option>
                        </select>
                        <input type="date" id="ferFecha" class="cal-inp" />
                    </div>
                    <input type="text" id="ferNombre" class="cal-inp" placeholder="Nombre del feriado (ej. Fundación de Guayaquil)" />
                    <div style="display:flex;gap:8px;">
                        <select id="ferAmbito" class="cal-inp" style="flex:1;">
                            <option value="Nacional">Nacional</option>
                            <option value="Local / Cantonal">Local / Cantonal</option>
                            <option value="Decreto">Decreto</option>
                        </select>
                        <span role="button" tabindex="0" class="cal-btn-hero" onclick="guardarFeriado()">Agregar</span>
                    </div>
                </div>
                <div style="display:flex;justify-content:space-between;align-items:center;">
                    <span class="cal-lbl" style="margin:0;">Feriados activos (<span id="lblFerCnt">0</span>)</span>
                    <select id="filFerPais" class="cal-inp" style="padding:4px 8px;font-size:11.5px;" onchange="renderListaFeriados()">
                        <option value="">Todos</option>
                        <option value="EC">Ecuador</option>
                        <option value="AR">Argentina</option>
                        <option value="BO">Bolivia</option>
                        <option value="BR">Brasil</option>
                        <option value="CL">Chile</option>
                        <option value="CO">Colombia</option>
                        <option value="CR">Costa Rica</option>
                        <option value="ES">España</option>
                        <option value="US">Estados Unidos</option>
                        <option value="MX">México</option>
                        <option value="PA">Panamá</option>
                        <option value="PY">Paraguay</option>
                        <option value="PE">Perú</option>
                        <option value="UY">Uruguay</option>
                    </select>
                </div>
                <div id="listaFeriadosWrap" style="display:flex;flex-direction:column;gap:6px;"></div>
            </div>
        </div>
    </div>

    <script>
        var CAL_DATA = <%= JsonInicial %> || { eventos: [], feriados: [], asuntos: [], responsables: [] };
        var calFechaRef = new Date();
        var miniCalMes = new Date(calFechaRef.getFullYear(), calFechaRef.getMonth(), 1);
        var calVistaActual = 'SEMANA';
        var modalTabActual = 'PLAZO';
        var popoverTimer = null;
        var proxCriticaId = 0;

        var MESES_ES = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];
        var DIAS_CORTOS = ['Dom', 'Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb'];
        var PAIS_NOMBRE = { 'EC': 'Ecuador', 'BR': 'Brasil', 'CO': 'Colombia', 'PE': 'Perú', 'MX': 'México', 'ES': 'España' };
        var PAIS_ZONA = { 'EC': 'America/Guayaquil', 'BR': 'America/Sao_Paulo', 'CO': 'America/Bogota', 'PE': 'America/Lima', 'MX': 'America/Mexico_City', 'ES': 'Europe/Madrid' };

        function escC(v) {
            return String(v == null ? '' : v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&#39;');
        }

        function toIsoDate(d) {
            var m = String(d.getMonth() + 1);
            var day = String(d.getDate());
            return d.getFullYear() + '-' + (m.length < 2 ? '0' + m : m) + '-' + (day.length < 2 ? '0' + day : day);
        }

        function iniciales(nom) {
            var pts = String(nom || 'NA').replace(/^(dr\.?|dra\.?|abg\.?)\s+/i, '').trim().split(/\s+/);
            if (pts.length >= 2) return (pts[0][0] + pts[1][0]).toUpperCase();
            return (pts[0] || 'NA').substring(0, 2).toUpperCase();
        }

        function buscarEvento(id) {
            var evs = CAL_DATA.eventos || [];
            for (var i = 0; i < evs.length; i++) if (evs[i].idEvento === id) return evs[i];
            return null;
        }

        function feriadosSetPais(codPais) {
            var set = {};
            (CAL_DATA.feriados || []).forEach(function (f) {
                if (f.codigoPais === codPais) set[f.fecha] = f.nombreFeriado;
            });
            return set;
        }

        function eventosFiltrados() {
            var ft = document.getElementById('fltTipoCal') ? document.getElementById('fltTipoCal').value : '';
            var tiposConocidos = { PLAZO: 1, ADMINISTRATIVO: 1, AUDIENCIA: 1, REUNION: 1, PODER: 1, SOCIETARIO: 1, NOTARIAL: 1, CONTRATO: 1, RENOVACION: 1, DECLARACION: 1 };
            var fp = document.getElementById('fltPaisCal').value;
            return (CAL_DATA.eventos || []).filter(function (e) {
                if (ft) {
                    if (ft === 'OTRO') { if (tiposConocidos[e.tipoActuacion]) return false; }
                    else if (e.tipoActuacion !== ft) return false;
                }
                if (fp && e.codigoPais !== fp) return false;
                return true;
            });
        }

        var aniosFeriadosAsegurados = {};
        function asegurarFeriadosAnio(anio) {
            if (!anio || anio < 2000 || anio > 2050 || aniosFeriadosAsegurados[anio]) return;
            aniosFeriadosAsegurados[anio] = true;
            fetch('Calendario?op=asegurar_feriados&anio=' + anio, { cache: 'no-store' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (res && res.feriados && typeof CAL_DATA !== 'undefined') {
                        CAL_DATA.feriados = res.feriados;
                        renderMiniCalendario();
                        renderGrillaPrincipal();
                    }
                })
                .catch(function () { });
        }

        function renderCalendario() {
            if (typeof calFechaRef !== 'undefined' && calFechaRef) asegurarFeriadosAnio(calFechaRef.getFullYear());
            if (typeof miniCalMes !== 'undefined' && miniCalMes) asegurarFeriadosAnio(miniCalMes.getFullYear());
            renderMiniCalendario();
            renderProximaCritica();
            renderGrillaPrincipal();
        }

        function renderMiniCalendario() {
            var y = miniCalMes.getFullYear(), m = miniCalMes.getMonth();
            document.getElementById('lblMiniMes').textContent = MESES_ES[m] + ' ' + y;
            var lblM = document.getElementById('miniMesLbl');
            var inpA = document.getElementById('miniInpAnio');
            if (lblM) lblM.textContent = MESES_ES[m];
            if (inpA) inpA.value = String(y);
            document.querySelectorAll('#miniMesMenu .cal-pais-opt').forEach(function (el, idx) {
                el.classList.toggle('active', idx === m);
            });
            var grid = document.getElementById('miniCalGrid');
            var html = ['L', 'M', 'X', 'J', 'V', 'S', 'D'].map(function (d) { return '<div class="cal-mini-dow">' + d + '</div>'; }).join('');

            var primerDia = new Date(y, m, 1);
            var offset = (primerDia.getDay() + 6) % 7;
            var start = new Date(y, m, 1 - offset);
            var hoyIso = toIsoDate(new Date());
            var selIso = toIsoDate(calFechaRef);

            var evMap = {};
            (CAL_DATA.eventos || []).forEach(function (e) { evMap[e.fechaEvento] = true; });
            var fp = document.getElementById('fltPaisCal').value;
            var ferMap = {};
            (CAL_DATA.feriados || []).forEach(function (f) {
                if (!fp || f.codigoPais === fp) ferMap[f.fecha] = f.nombrePais + ': ' + f.nombreFeriado;
            });

            for (var i = 0; i < 42; i++) {
                var d = new Date(start.getFullYear(), start.getMonth(), start.getDate() + i);
                var iso = toIsoDate(d);
                var cls = 'cal-mini-day';
                if (d.getMonth() !== m) cls += ' muted';
                if (ferMap[iso]) cls += ' holiday';
                if (iso === hoyIso) cls += ' today';
                if (iso === selIso) cls += ' sel';
                if (evMap[iso]) cls += ' has-ev';
                var titAttr = ferMap[iso] ? (' title="' + escC(ferMap[iso]) + '"') : '';
                html += '<div class="' + cls + '"' + titAttr + ' onclick="saltarAFecha(\'' + iso + '\')">' + d.getDate() + '</div>';
            }
            grid.innerHTML = html;
        }

        function moverMiniMes(delta) {
            miniCalMes = new Date(miniCalMes.getFullYear(), miniCalMes.getMonth() + delta, 1);
            calFechaRef = new Date(miniCalMes.getFullYear(), miniCalMes.getMonth(), 1);
            renderCalendario();
        }

        function toggleMiniMesMenu(ev) {
            if (ev) ev.stopPropagation();
            var m = document.getElementById('miniMesMenu');
            if (m) m.classList.toggle('open');
        }
        function selMiniMes(m) {
            var y = parseInt((document.getElementById('miniInpAnio') || {}).value, 10) || miniCalMes.getFullYear();
            var menu = document.getElementById('miniMesMenu');
            if (menu) menu.classList.remove('open');
            calFechaRef = new Date(y, m, 1);
            miniCalMes = new Date(y, m, 1);
            renderCalendario();
        }
        document.addEventListener('click', function (ev) {
            var w = document.getElementById('miniMesWrap');
            var m = document.getElementById('miniMesMenu');
            if (m && w && !w.contains(ev.target)) m.classList.remove('open');
        });
        function irAMesAnioMini() {
            var m = miniCalMes.getMonth();
            var y = parseInt((document.getElementById('miniInpAnio') || {}).value, 10);
            if (isNaN(y) || y < 2000 || y > 2099) return;
            calFechaRef = new Date(y, m, 1);
            miniCalMes = new Date(y, m, 1);
            renderCalendario();
        }

        function irAMesAnio(ym) {
            if (!ym || ym.indexOf('-') < 0) return;
            var p = ym.split('-');
            var y = parseInt(p[0], 10), m = parseInt(p[1], 10) - 1;
            if (isNaN(y) || isNaN(m)) return;
            calFechaRef = new Date(y, m, 1);
            miniCalMes = new Date(y, m, 1);
            renderCalendario();
        }

        function saltarAFecha(iso) {
            var p = iso.split('-');
            calFechaRef = new Date(parseInt(p[0], 10), parseInt(p[1], 10) - 1, parseInt(p[2], 10));
            miniCalMes = new Date(calFechaRef.getFullYear(), calFechaRef.getMonth(), 1);
            renderCalendario();
        }

        function renderProximaCritica() {
            var hoyIso = toIsoDate(new Date());
            var prox = null;
            var pendientes = (CAL_DATA.eventos || []).filter(function (e) { return e.estadoEvento !== 'CUMPLIDO'; });
            var evs = pendientes.filter(function (e) { return e.fechaEvento >= hoyIso; });
            if (evs.length) prox = evs[0];
            else if (pendientes.length) prox = pendientes[0];

            if (!prox) {
                proxCriticaId = 0;
                document.getElementById('critTit').textContent = 'Sin actuaciones pendientes';
                document.getElementById('critMeta').textContent = 'Usa + Agendar para programar un plazo o reunión';
                document.getElementById('critAvatars').innerHTML = '';
                document.getElementById('critConfBadge').textContent = '';
                return;
            }
            proxCriticaId = prox.idEvento;
            document.getElementById('critTit').textContent = prox.titulo;
            document.getElementById('critMeta').textContent = prox.fechaEventoFmt + ' · ' + (prox.horaInicioTxt || (String(prox.horaInicio).padStart(2, '0') + ':00')) + ' · ' + (prox.codigoExpediente || prox.tipoActuacion);
            document.getElementById('critConfBadge').innerHTML = prox.confirmadoPorAbogada
                ? ('<span style="display:inline-flex;align-items:center;gap:4px;">' + SVG_CHECK + ' Confirmado</span>')
                : ('<span style="display:inline-flex;align-items:center;gap:4px;color:#FDE68A;">' + SVG_ALERT + ' Por confirmar</span>');
            document.getElementById('critAvatars').innerHTML =
                '<span class="cal-av" title="Titular: ' + escC(prox.nombreTitular) + '">' + iniciales(prox.nombreTitular) + '</span>' +
                '<span class="cal-av" title="Suplente: ' + escC(prox.nombreSuplente) + '">' + iniciales(prox.nombreSuplente) + '</span>' +
                '<span style="font-size:11px;color:#E0F2FE;margin-left:4px;">' + escC(prox.nombreTitular) + '</span>';
        }

        function abrirProximaCritica() {
            if (proxCriticaId > 0) abrirFichaEvento(proxCriticaId);
        }

        function navegarFecha(dir) {
            if (calVistaActual === 'DIA') calFechaRef.setDate(calFechaRef.getDate() + dir);
            else if (calVistaActual === 'SEMANA') calFechaRef.setDate(calFechaRef.getDate() + (dir * 7));
            else calFechaRef = new Date(calFechaRef.getFullYear(), calFechaRef.getMonth() + dir, 1);
            miniCalMes = new Date(calFechaRef.getFullYear(), calFechaRef.getMonth(), 1);
            renderCalendario();
        }

        function irAHoy() {
            calFechaRef = new Date();
            miniCalMes = new Date(calFechaRef.getFullYear(), calFechaRef.getMonth(), 1);
            renderCalendario();
        }

        function cambiarVistaCal(vista, btn) {
            calVistaActual = vista;
            var btns = document.querySelectorAll('.cal-view-btn');
            for (var i = 0; i < btns.length; i++) btns[i].classList.toggle('active', btns[i] === btn);
            renderGrillaPrincipal();
        }

        function renderGrillaPrincipal() {
            var cont = document.getElementById('calGridContainer');
            var evs = eventosFiltrados();
            var hoyIso = toIsoDate(new Date());
            var fp = document.getElementById('fltPaisCal').value;
            var fMapList = {};
            (CAL_DATA.feriados || []).forEach(function (f) {
                if (fp && f.codigoPais !== fp) return;
                if (!fMapList[f.fecha]) fMapList[f.fecha] = [];
                fMapList[f.fecha].push(f);
            });
            var renderFerBadges = function (iso) {
                var list = fMapList[iso] || [];
                if (!list.length) return '';
                return list.map(function (f) {
                    var tit = (f.nombrePais || f.codigoPais) + ': ' + f.nombreFeriado + (f.ambito ? ' (' + f.ambito + ')' : '');
                    return '<span class="cal-fer-badge" title="' + escC(tit) + '" onclick="event.stopPropagation();abrirDrawerFeriados();">' + flagImg(f.codigoPais) + ' ' + escC(f.codigoPais) + ' · ' + escC(f.nombreFeriado) + '</span>';
                }).join('');
            };

            if (calVistaActual === 'MES') {
                var y = calFechaRef.getFullYear(), m = calFechaRef.getMonth();
                document.getElementById('lblRangoPrincipal').textContent = MESES_ES[m] + ' ' + y;
                var pDia = new Date(y, m, 1);
                var off = (pDia.getDay() + 6) % 7;
                var ini = new Date(y, m, 1 - off);
                var htmlM = '<div class="cal-month-grid">' + ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'].map(function (d) {
                    return '<div class="cal-month-dow">' + d + '</div>';
                }).join('');

                for (var c = 0; c < 42; c++) {
                    var dc = new Date(ini.getFullYear(), ini.getMonth(), ini.getDate() + c);
                    var iso = toIsoDate(dc);
                    var fersDia = fMapList[iso] || [];
                    var evDia = evs.filter(function (e) { return e.fechaEvento === iso; });
                    var cards = evDia.map(function (e) {
                        var isDone = (e.estadoEvento === 'CUMPLIDO');
                        var isOver = esEventoVencido(e);
                        return '<div class="cal-ev cal-ev--' + escC(e.tipoActuacion) + (isDone ? ' is-done' : (isOver ? ' is-overdue' : '')) + '" onmouseenter="mostrarPopover(event,' + e.idEvento + ')" onmouseleave="programarCierrePopover()" onclick="event.stopPropagation();abrirFichaEvento(' + e.idEvento + ')">' +
                            '<div class="cal-ev-tit">' + String(e.horaInicio).padStart(2, '0') + ':00 · ' + escC(e.titulo) + '</div></div>';
                    }).join('');
                    htmlM += '<div class="cal-month-cell' + (dc.getMonth() !== m ? ' muted' : '') + (fersDia.length ? ' holiday' : '') + '" onclick="abrirModalAgendar(\'PLAZO\',\'\',\'' + iso + '\',9)">' +
                        '<div style="font-size:11.5px;font-weight:' + (iso === hoyIso ? '900;color:#0f4c81' : '700') + ';">' + dc.getDate() + '</div>' + renderFerBadges(iso) + cards + '</div>';
                }
                cont.innerHTML = htmlM + '</div>';
                return;
            }

            var DIAS_LARGOS = ['Domingo', 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado'];
            var selIso = toIsoDate(calFechaRef);
            document.getElementById('lblRangoPrincipal').textContent =
                DIAS_LARGOS[calFechaRef.getDay()] + ', ' + calFechaRef.getDate() + ' ' + MESES_ES[calFechaRef.getMonth()] + ' ' + calFechaRef.getFullYear();

            var dias = [];
            if (calVistaActual === 'DIA') {
                dias = [new Date(calFechaRef.getFullYear(), calFechaRef.getMonth(), calFechaRef.getDate())];
            } else {
                var dow = (calFechaRef.getDay() + 6) % 7;
                var lunes = new Date(calFechaRef.getFullYear(), calFechaRef.getMonth(), calFechaRef.getDate() - dow);
                for (var k = 0; k < 7; k++) dias.push(new Date(lunes.getFullYear(), lunes.getMonth(), lunes.getDate() + k));
            }

            var hdrCls = calVistaActual === 'DIA' ? 'cal-day-hdr' : 'cal-week-hdr';
            var htmlG = '<div class="' + hdrCls + '"><div></div>';
            dias.forEach(function (d) {
                var iso = toIsoDate(d);
                var colCls = 'cal-col-hdr' + (iso === selIso ? ' sel' : '') + (iso === hoyIso ? ' today' : '');
                htmlG += '<div class="' + colCls + '" onclick="saltarAFecha(\'' + iso + '\')">' +
                    '<span>' + DIAS_LARGOS[d.getDay()] + '</span>' +
                    '<span class="dnum">' + d.getDate() + '</span>' +
                    renderFerBadges(iso) +
                '</div>';
            });
            htmlG += '</div>';

            var ahora = new Date();
            var horaNow = Math.min(21, Math.max(7, ahora.getHours()));
            var pctMin = Math.round((ahora.getMinutes() / 60) * 100);
            var hoyVisible = dias.some(function (d) { return toIsoDate(d) === hoyIso; });

            for (var h = 7; h <= 21; h++) {
                var nowLineHtml = (hoyVisible && h === horaNow)
                    ? '<div class="cal-now-line" style="top:' + pctMin + '%;"><span class="cal-now-dot"></span></div>'
                    : '';
                htmlG += '<div class="cal-hour-row' + (calVistaActual === 'DIA' ? ' day-mode' : '') + '">' +
                    nowLineHtml +
                    '<div class="cal-hour-lbl">' + String(h).padStart(2, '0') + ':00</div>';
                dias.forEach(function (d) {
                    var iso = toIsoDate(d);
                    var fer = (fMapList[iso] || []).length > 0;
                    var evCel = evs.filter(function (e) { return e.fechaEvento === iso && e.horaInicio === h; });
                    var cards = evCel.map(function (e) {
                        return renderTarjetaEventoGrilla(e);
                    }).join('');
                    htmlG += '<div class="cal-cell' + (fer ? ' holiday' : '') + '" onclick="abrirModalAgendar(\'PLAZO\',\'\',\'' + iso + '\',' + h + ')">' + cards + '</div>';
                });
                htmlG += '</div>';
            }
            cont.innerHTML = htmlG;
        }

        function abrirModalResumenDiario() {
            var resps = CAL_DATA.responsables || [];
            var rows = resps.map(function (r) {
                return '<div style="display:flex;align-items:center;gap:8px;margin-bottom:8px;">' +
                    '<span style="flex:1;text-align:left;font-size:12px;font-weight:700;color:#0f172a;">' + escC(r.nombre) + '</span>' +
                    '<input type="email" id="corResp_' + r.id + '" value="' + escC(r.correo || '') + '" placeholder="correo@firma.com" style="flex:1.4;height:32px;border:1px solid #cbd5e1;border-radius:8px;padding:0 8px;font-size:12px;" />' +
                    '<button type="button" onclick="guardarCorreoResp(' + r.id + ')" style="height:32px;padding:0 10px;border-radius:8px;border:1px solid #cbd5e1;background:#f8fafc;font-size:11px;font-weight:700;cursor:pointer;">Guardar</button>' +
                '</div>';
            }).join('');

            Swal.fire({
                title: 'Resumen Diario de Alertas',
                width: 540,
                html: '<div style="text-align:left;font-size:12px;color:#475569;margin-bottom:10px;">Configura el correo de cada abogada/responsable para recibir el resumen diario de vencimientos y alertas escalonadas (Titular y Suplente):</div>' +
                      '<div style="max-height:200px;overflow-y:auto;padding-right:4px;">' + rows + '</div>',
                showCancelButton: true,
                confirmButtonText: 'Enviar Resumen de Hoy Ahora',
                cancelButtonText: 'Cerrar',
                confirmButtonColor: '#0f4c81'
            }).then(function (res) {
                if (!res.isConfirmed) return;
                Swal.fire({ title: 'Enviando resumen...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
                fetch('Calendario?op=enviar_resumen_diario', { method: 'POST' })
                    .then(function (r) { return r.json(); })
                    .then(function (d) {
                        if (d && d.success) {
                            var extra = (d.sinCorreo && d.sinCorreo.length)
                                ? (' Faltó correo en: ' + d.sinCorreo.join(', ') + '.')
                                : '';
                            Swal.fire({
                                icon: d.correosEnviados > 0 ? 'success' : 'info',
                                title: d.correosEnviados > 0 ? 'Resumen enviado' : 'Sin alertas pendientes hoy',
                                text: 'Correos enviados: ' + d.correosEnviados + ' · Alertas notificadas: ' + d.alertasMarcadas + '.' + extra
                            });
                        } else {
                            Swal.fire({ icon: 'error', title: 'No se pudo enviar', text: (d && d.error) ? d.error : 'Intenta nuevamente.' });
                        }
                    })
                    .catch(function () {
                        Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo enviar el resumen.' });
                    });
            });
        }

        function guardarCorreoResp(idResp) {
            var inp = document.getElementById('corResp_' + idResp);
            var cor = inp ? (inp.value || '').trim() : '';
            if (cor && !/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(cor)) {
                if (inp) { inp.style.borderColor = '#dc2626'; inp.focus(); }
                Swal.fire({ icon: 'warning', title: 'Correo inválido', text: 'Ingresa una dirección de correo válida (ej. nombre@dominio.com).' });
                return;
            }
            fetch('Calendario?op=guardar_correo_responsable', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({ responsableId: String(idResp), correo: cor }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    if (inp) { inp.style.borderColor = '#10b981'; setTimeout(function () { inp.style.borderColor = '#cbd5e1'; }, 1200); }
                } else {
                    Swal.fire({ icon: 'warning', title: 'Correo inválido', text: (res && res.error) ? res.error : 'Verifica el correo.' });
                }
            });
        }

        var _qrDataCache = null;

        function abrirModalQrSync() {
            _qrDataCache = null;
            Swal.fire({
                title: 'Sincronizar Celular',
                width: 450,
                confirmButtonText: 'Cancelar',
                confirmButtonColor: '#64748b',
                html:
                    '<div style="text-align:center;font-size:13px;color:#475569;margin-bottom:12px;">Elige tu dispositivo para generar el código QR:</div>' +
                    '<div style="display:flex;gap:8px;justify-content:center;margin-bottom:12px;">' +
                        '<button type="button" id="btnSelIos" onclick="selPlataformaQr(\'IOS\')" style="flex:1;padding:9px 12px;border-radius:9999px;border:1px solid #0d2744 !important;background:#0d2744 !important;background-image:none !important;color:#fff !important;font-weight:700;font-size:13px;cursor:pointer;"> Apple (iOS)</button>' +
                        '<button type="button" id="btnSelAndroid" onclick="selPlataformaQr(\'ANDROID\')" style="flex:1;padding:9px 12px;border-radius:9999px;border:1px solid #cbd5e1 !important;background:#fff !important;background-image:none !important;color:#1e293b !important;font-weight:700;font-size:13px;cursor:pointer;">Android (Google)</button>' +
                    '</div>' +
                    '<input type="hidden" id="hdQrPlat" value="IOS" />' +
                    '<button type="button" id="btnGenerarQrSync" onclick="generarQrSeleccionado(false)" style="width:100%;padding:10px 14px;border-radius:9999px;border:none !important;background:#0f7f8c !important;background-image:none !important;color:#fff !important;font-weight:700;font-size:13.5px;cursor:pointer;">Generar QR</button>' +
                    '<div id="boxQrResultado" style="margin-top:14px;"></div>'
            });
        }

        function selPlataformaQr(plat) {
            var hd = document.getElementById('hdQrPlat');
            if (hd) hd.value = plat;
            var bIos = document.getElementById('btnSelIos');
            var bAnd = document.getElementById('btnSelAndroid');
            if (bIos && bAnd) {
                var isIos = plat === 'IOS';
                bIos.style.setProperty('background', isIos ? '#0d2744' : '#ffffff', 'important');
                bIos.style.setProperty('color', isIos ? '#ffffff' : '#1e293b', 'important');
                bIos.style.setProperty('border-color', isIos ? '#0d2744' : '#cbd5e1', 'important');
                bAnd.style.setProperty('background', !isIos ? '#0d2744' : '#ffffff', 'important');
                bAnd.style.setProperty('color', !isIos ? '#ffffff' : '#1e293b', 'important');
                bAnd.style.setProperty('border-color', !isIos ? '#0d2744' : '#cbd5e1', 'important');
            }
            if (_qrDataCache) renderResultadoQr(_qrDataCache);
        }

        function verificarEstadoQrCal() {
            fetch('VincularCuentaOAuth.ashx?op=estado', { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    var con = res && res.success && ((res.google && res.google.conectado) || (res.microsoft && res.microsoft.conectado));
                    var b = document.getElementById('btnQrSyncCal');
                    var l = document.getElementById('lblCalSyncOk');
                    if (b) b.style.display = con ? 'none' : 'flex';
                    if (l) l.style.display = con ? 'flex' : 'none';
                }).catch(function () { });
        }
        document.addEventListener('DOMContentLoaded', verificarEstadoQrCal);

        function generarQrSeleccionado(regenerar) {
            var box = document.getElementById('boxQrResultado');
            if (box) box.innerHTML = '<div style="font-size:12.5px;color:#64748b;padding:12px;">Generando QR...</div>';
            var op = regenerar ? 'regenerar_link' : 'obtener_link';
            var opts = regenerar ? { method: 'POST', credentials: 'same-origin' } : { credentials: 'same-origin' };
            fetch('AgendaMovilIcs.ashx?op=' + op, opts)
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) {
                        if (box) box.innerHTML = '<div style="color:#b42318;font-size:12.5px;">' + escC((res && res.error) || 'No se pudo generar el código QR.') + '</div>';
                        return;
                    }
                    _qrDataCache = res;
                    renderResultadoQr(res);
                })
                .catch(function () {
                    if (box) box.innerHTML = '<div style="color:#b42318;font-size:12.5px;">Error de conexión.</div>';
                });
        }

        function renderResultadoQr(res) {
            var box = document.getElementById('boxQrResultado');
            if (!box) return;
            var plat = (document.getElementById('hdQrPlat') ? document.getElementById('hdQrPlat').value : 'IOS') || 'IOS';
            var feedUrl = res.feedUrl.replace(/^https?:\/\/[^\/]+/i, window.location.origin);
            var webcalUrl = 'webcal://' + feedUrl.replace(/^https?:\/\//i, '');
            var googleUrl = 'https://calendar.google.com/calendar/r?cid=' + encodeURIComponent(webcalUrl);
            var targetQr = (plat === 'IOS') ? webcalUrl : googleUrl;
            var qrImg = 'https://api.qrserver.com/v1/create-qr-code/?size=185x185&data=' + encodeURIComponent(targetQr);
            var tituloPlat = (plat === 'IOS') ? 'Escanea con la cámara de tu iPhone / iPad' : 'Escanea con tu Android para abrir Google Calendar';
            var btnDirecto = (plat === 'IOS')
                ? '<a href="' + escC(webcalUrl) + '" style="background:#0d2744;color:#fff;text-decoration:none;padding:7px 14px;border-radius:9999px;font-size:12px;font-weight:700;"> Abrir en Apple Calendar</a>'
                : '<a href="' + escC(googleUrl) + '" target="_blank" rel="noopener" style="background:#0f7f8c;color:#fff;text-decoration:none;padding:7px 14px;border-radius:9999px;font-size:12px;font-weight:700;">Abrir en Google Calendar</a>';

            box.innerHTML =
                '<div style="font-size:12px;color:#334155;font-weight:600;margin-bottom:8px;">' + tituloPlat + '</div>' +
                '<img src="' + escC(qrImg) + '" alt="QR Agenda Legal" style="width:185px;height:185px;border-radius:12px;border:1px solid #cbd5e1;padding:6px;background:#fff;margin:0 auto;display:block;" />' +
                '<div style="display:flex;justify-content:center;gap:8px;flex-wrap:wrap;margin-top:12px;">' +
                    btnDirecto +
                    '<a href="' + escC(feedUrl) + '" target="_blank" rel="noopener" style="background:#f8fafc;color:#0f172a;border:1px solid #cbd5e1;text-decoration:none;padding:7px 12px;border-radius:9999px;font-size:12px;font-weight:700;">⬇ Descargar .ICS</a>' +
                '</div>' +
                '<div style="display:flex;justify-content:center;gap:8px;flex-wrap:wrap;margin-top:8px;">' +
                    '<button type="button" id="btnRefrescarQr" style="background:#fff !important;background-image:none !important;color:#0d2744 !important;border:1px solid #cbd5e1 !important;border-radius:9999px;padding:6px 14px;font-size:12px;font-weight:600;cursor:pointer;">🔄 Refrescar</button>' +
                    '<button type="button" id="btnCopiarIcsLink" style="background:#fff !important;background-image:none !important;color:#0f4c81 !important;border:1px solid #cbd5e1 !important;border-radius:9999px;padding:6px 14px;font-size:12px;font-weight:600;cursor:pointer;">📋 Copiar enlace</button>' +
                    '<button type="button" id="btnRevocarQr" style="background:#fff !important;background-image:none !important;color:#b42318 !important;border:1px solid #fecaca !important;border-radius:9999px;padding:6px 14px;font-size:12px;font-weight:600;cursor:pointer;">Revocar enlace</button>' +
                '</div>';

            var btnCopy = document.getElementById('btnCopiarIcsLink');
            if (btnCopy) {
                btnCopy.onclick = function () {
                    if (navigator.clipboard && navigator.clipboard.writeText) {
                        navigator.clipboard.writeText(feedUrl).then(function () {
                            btnCopy.textContent = '✓ Copiado';
                            setTimeout(function () { btnCopy.textContent = '📋 Copiar enlace'; }, 1800);
                        });
                    }
                };
            }
            var btnRef = document.getElementById('btnRefrescarQr');
            if (btnRef) {
                btnRef.onclick = function () { generarQrSeleccionado(true); };
            }
            var btnRev = document.getElementById('btnRevocarQr');
            if (btnRev) {
                btnRev.onclick = function () { revocarQrSuscripcion(); };
            }
        }

        function revocarQrSuscripcion() {
            Swal.fire({
                title: '¿Revocar suscripción?',
                text: 'El enlace actual dejará de sincronizar eventos en tu teléfono y no se generará uno nuevo automáticamente.',
                icon: 'warning',
                showCancelButton: true,
                confirmButtonText: 'Sí, revocar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#b42318'
            }).then(function (ans) {
                if (!ans.isConfirmed) return;
                fetch('AgendaMovilIcs.ashx?op=revocar_link', { method: 'POST', credentials: 'same-origin' })
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        if (!res || !res.success) {
                            Swal.fire('No se pudo revocar', (res && res.error) || 'Intenta nuevamente.', 'error');
                            return;
                        }
                        _qrDataCache = null;
                        var box = document.getElementById('boxQrResultado');
                        if (box) {
                            box.innerHTML = '<div style="font-size:12.5px;color:#b42318;background:#fef2f2;border:1px solid #fecaca;border-radius:10px;padding:10px 12px;">Suscripción revocada. El enlace anterior quedó deshabilitado; puedes pulsar <strong>Generar QR</strong> cuando desees crear uno nuevo.</div>';
                        }
                    })
                    .catch(function () {
                        Swal.fire('Error de conexión', 'No se pudo revocar la suscripción.', 'error');
                    });
            });
        }

        var SVG_GLOBE = '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;flex-shrink:0;"><circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/></svg>';
        var SVG_CLOCK = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-1px;flex-shrink:0;"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>';
        var SVG_BELL = '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="#0f4c81" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;margin-right:4px;"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg>';
        var SVG_CHECK = '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;flex-shrink:0;"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/><polyline points="22 4 12 14.01 9 11.01"/></svg>';
        var SVG_REOPEN = '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;flex-shrink:0;"><polyline points="1 4 1 10 7 10"/><path d="M3.51 15a9 9 0 1 0 2.13-9.36L1 10"/></svg>';
        var SVG_ALERT = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;flex-shrink:0;"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg>';
        var SVG_CAL = '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;flex-shrink:0;"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>';
        var SVG_DL = '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;flex-shrink:0;"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>';

        var PAIS_FLAG = { 'EC': 'ec', 'BR': 'br', 'CO': 'co', 'PE': 'pe', 'MX': 'mx', 'ES': 'es', 'AR': 'ar', 'CL': 'cl', 'CR': 'cr', 'US': 'us', 'PA': 'pa', 'PY': 'py', 'UY': 'uy', 'BO': 'bo' };
        function flagImg(code) {
            var iso = PAIS_FLAG[String(code || '').toUpperCase()];
            return iso ? '<img class="cal-flag-img" src="https://flagcdn.com/w20/' + iso + '.png" alt="' + escC(code) + '" />' : SVG_GLOBE;
        }
        function toggleActDropdown(ev) {
            if (ev) ev.stopPropagation();
            var mp = document.getElementById('fltPaisCalMenu');
            if (mp) mp.classList.remove('open');
            var m = document.getElementById('fltActCalMenu');
            if (m) {
                m.classList.toggle('open');
                if (m.classList.contains('open')) {
                    var inp = document.getElementById('txtBuscaActFlt');
                    if (inp) { inp.value = ''; filtrarListaActuacion(); inp.focus(); }
                }
            }
        }
        function filtrarListaActuacion() {
            var q = (document.getElementById('txtBuscaActFlt').value || '').trim().toLowerCase();
            document.querySelectorAll('#fltActItemsWrap .cal-act-item').forEach(function (el) {
                var txt = (el.textContent || '').toLowerCase();
                el.style.display = (!q || txt.indexOf(q) >= 0) ? 'flex' : 'none';
            });
        }
        function seleccionarActFiltro(val, nom, color) {
            document.getElementById('fltTipoCal').value = val;
            var lbl = document.getElementById('fltActCalLbl');
            if (lbl) {
                lbl.innerHTML = val
                    ? ('<span class="cal-dot" style="background:' + color + ';"></span> ' + escC(nom))
                    : '<span style="display:inline-flex;gap:3px;flex-shrink:0;"><span class="cal-dot" style="background:#f43f5e;"></span><span class="cal-dot" style="background:#0ea5e9;"></span><span class="cal-dot" style="background:#6366f1;"></span><span class="cal-dot" style="background:#f59e0b;"></span></span> Todas las actuaciones';
            }
            document.querySelectorAll('#fltActItemsWrap .cal-act-item').forEach(function (el, idx) {
                el.classList.toggle('active', (!val && idx === 0) || (val && el.textContent.trim() === nom));
            });
            document.getElementById('fltActCalMenu').classList.remove('open');
            renderCalendario();
        }
        function togglePaisDropdown(ev) {
            if (ev) ev.stopPropagation();
            var ma = document.getElementById('fltActCalMenu');
            if (ma) ma.classList.remove('open');
            var m = document.getElementById('fltPaisCalMenu');
            if (m) {
                m.classList.toggle('open');
                if (m.classList.contains('open')) {
                    renderOpcionesPaisFiltro();
                    var inp = document.getElementById('txtBuscaPaisFlt');
                    if (inp) { inp.value = ''; filtrarListaPais(); inp.focus(); }
                }
            }
        }
        function renderOpcionesPaisFiltro() {
            var wrap = document.getElementById('fltPaisItemsWrap');
            if (!wrap || typeof obtenerCatalogoPaisesPlazo !== 'function') return;
            var sel = (document.getElementById('fltPaisCal') ? document.getElementById('fltPaisCal').value : '').toUpperCase();
            var cat = obtenerCatalogoPaisesPlazo();
            var html = '<div class="cal-pais-opt' + (!sel ? ' active' : '') + '" onclick="seleccionarPaisFiltro(\'\',\'Todos los países\')">' + SVG_GLOBE + ' Todos los países</div>';
            cat.forEach(function (p) {
                var act = (sel === p.c) ? ' active' : '';
                html += '<div class="cal-pais-opt' + act + '" onclick="seleccionarPaisFiltro(\'' + escC(p.c) + '\',\'' + escC(p.n) + '\')">' + flagImg(p.c) + ' ' + escC(p.n) + '</div>';
            });
            wrap.innerHTML = html;
        }
        function filtrarListaPais() {
            var q = (typeof normPaisTxt === 'function')
                ? normPaisTxt(document.getElementById('txtBuscaPaisFlt').value)
                : (document.getElementById('txtBuscaPaisFlt').value || '').trim().toLowerCase();
            document.querySelectorAll('#fltPaisItemsWrap .cal-pais-opt').forEach(function (el) {
                var txt = (typeof normPaisTxt === 'function') ? normPaisTxt(el.textContent) : (el.textContent || '').toLowerCase();
                el.style.display = (!q || txt.indexOf(q) >= 0) ? 'flex' : 'none';
            });
        }
        function seleccionarPaisFiltro(code, nom) {
            document.getElementById('fltPaisCal').value = code;
            document.getElementById('fltPaisCalLbl').innerHTML = (code ? flagImg(code) : SVG_GLOBE) + ' ' + escC(nom);
            document.querySelectorAll('#fltPaisCalMenu .cal-pais-opt').forEach(function (el, idx) {
                el.classList.toggle('active', (!code && idx === 0) || (code && el.textContent.trim().indexOf(nom) >= 0));
            });
            document.getElementById('fltPaisCalMenu').classList.remove('open');
            renderCalendario();
        }
        document.addEventListener('click', function (ev) {
            var w = document.getElementById('fltPaisCalWrap');
            var m = document.getElementById('fltPaisCalMenu');
            if (m && w && !w.contains(ev.target)) m.classList.remove('open');
            var wa = document.getElementById('fltActCalWrap');
            var ma = document.getElementById('fltActCalMenu');
            if (ma && wa && !wa.contains(ev.target)) ma.classList.remove('open');
        });

        function fmtHora12(h) {
            var s = String(h == null ? '' : h);
            var n = 0, m = 0;
            if (s.indexOf(':') >= 0) {
                var p = s.split(':');
                n = parseInt(p[0], 10) || 0;
                m = parseInt(p[1], 10) || 0;
            } else {
                n = parseInt(s, 10) || 0;
            }
            var suf = n >= 12 ? 'PM' : 'AM';
            var hr = n % 12;
            if (hr === 0) hr = 12;
            return String(hr).padStart(2, '0') + ':' + String(m).padStart(2, '0') + ' ' + suf;
        }

        function esEventoVencido(e) {
            return e && e.estadoEvento !== 'CUMPLIDO' && e.fechaEvento && e.fechaEvento < toIsoDate(new Date());
        }

        function renderTarjetaEventoGrilla(e) {
            var flag = flagImg(e.codigoPais);
            var hIniLbl = fmtHora12(e.horaInicioTxt || e.horaInicio);
            var hFinLbl = fmtHora12(e.horaFinTxt || e.horaFin);
            var isDone = (e.estadoEvento === 'CUMPLIDO');
            var isOver = esEventoVencido(e);
            var badgeEst = isDone
                ? ('<span style="display:inline-flex;align-items:center;gap:3px;color:#047857;font-size:10px;font-weight:800;margin-bottom:3px;">' + SVG_CHECK + ' Cumplido</span>')
                : (isOver ? ('<span style="display:inline-flex;align-items:center;gap:3px;background:#FFE4E6;color:#BE123C;border:1px solid #FECDD3;border-radius:9999px;padding:1px 6px;font-size:9.5px;font-weight:800;margin-bottom:4px;width:fit-content;">' + SVG_ALERT + ' Vencido</span>') : '');
            return '<div class="cal-ev cal-ev--' + escC(e.tipoActuacion) + (isDone ? ' is-done' : (isOver ? ' is-overdue' : '')) + '" onmouseenter="mostrarPopover(event,' + e.idEvento + ')" onmouseleave="programarCierrePopover()" onclick="event.stopPropagation();abrirFichaEvento(' + e.idEvento + ')">' +
                badgeEst +
                '<div class="cal-ev-tit">' + escC(e.titulo) + '</div>' +
                '<div class="cal-ev-time" style="display:flex;align-items:center;gap:4px;">' + SVG_CLOCK + ' ' + hIniLbl + ' - ' + hFinLbl + '</div>' +
                '<div class="cal-ev-foot">' +
                    '<div class="cal-ev-avs">' +
                        '<span class="cal-ev-av-tit" title="Titular: ' + escC(e.nombreTitular) + '">' + iniciales(e.nombreTitular) + '</span>' +
                        '<span class="cal-ev-av-sup" title="Suplente: ' + escC(e.nombreSuplente) + '">' + iniciales(e.nombreSuplente) + '</span>' +
                    '</div>' +
                    '<span class="cal-ev-pais" style="display:inline-flex;align-items:center;gap:4px;">' + flag + ' ' + escC(e.codigoPais) + '</span>' +
                '</div>' +
            '</div>';
        }

        /* ===== HOVER POPOVER ===== */
        function mostrarPopover(ev, idEv) {
            cancelarCierrePopover();
            var e = buscarEvento(idEv);
            if (!e) return;
            var pop = document.getElementById('eventHoverPopover');
            var alertsTxt = (e.alertas || []).map(function (a) { return a.diasAnticipacion + 'd'; }).join(' / ') || 'Sin alertas';
            var joinBtn = (e.modalidad === 'ZOOM' || e.modalidad === 'TEAMS') && e.enlaceODireccion
                ? '<a href="' + escC(e.enlaceODireccion) + '" target="_blank" class="cal-btn-hero" style="padding:4px 10px;font-size:11px;text-decoration:none;">Unirse ↗</a>'
                : '';

            var isDone = (e.estadoEvento === 'CUMPLIDO');
            var isOver = esEventoVencido(e);
            var nextEst = isDone ? 'PENDIENTE' : 'CUMPLIDO';
            var estPill = isDone
                ? ('<span class="cal-pill cal-pill--green">' + SVG_CHECK + ' Cumplido</span>')
                : (isOver
                    ? ('<span class="cal-pill cal-pill--red">' + SVG_ALERT + ' Vencido</span>')
                    : (e.tipoComputo ? '<span class="cal-pill cal-pill--amber">' + escC(e.tipoComputo) + '</span>' : ''));
            pop.innerHTML =
                '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:4px;gap:4px;flex-wrap:wrap;">' +
                    '<span class="cal-pill cal-pill--blue">' + escC(e.tipoActuacion) + '</span>' +
                    estPill +
                '</div>' +
                '<div class="cal-pop-tit">' + escC(e.titulo) + '</div>' +
                '<div class="cal-pop-row"><span>Expediente:</span><strong>' + escC(e.codigoExpediente || 'General') + '</strong></div>' +
                '<div class="cal-pop-row"><span>Horario:</span><strong>' + escC(e.fechaEventoFmt) + ' · ' + fmtHora12(e.horaInicioTxt || e.horaInicio) + ' – ' + fmtHora12(e.horaFinTxt || e.horaFin) + '</strong></div>' +
                (e.resumenHorasLocales ? '<div style="font-size:10.5px;color:#0f4c81;background:#EFF6FF;padding:4px 7px;border-radius:6px;margin:4px 0;display:flex;align-items:center;gap:5px;">' + SVG_GLOBE + ' ' + escC(e.resumenHorasLocales) + '</div>' : '') +
                '<div class="cal-pop-row"><span>Titular + Suplente:</span><strong>' + escC(e.nombreTitular) + ' / ' + escC(e.nombreSuplente) + '</strong></div>' +
                '<div class="cal-pop-row"><span>Alertas escalonadas:</span><strong>' + escC(alertsTxt) + '</strong></div>' +
                '<div class="cal-pop-actions">' +
                    joinBtn +
                    '<a href="' + urlGoogleCal(e) + '" target="_blank" class="cal-btn-sec" style="padding:4px 8px;font-size:11px;">G-Cal</a>' +
                    '<a href="Calendario?op=descargar_ics&id=' + e.idEvento + '" class="cal-btn-sec" style="padding:4px 8px;font-size:11px;">.ICS</a>' +
                    '<span role="button" class="cal-btn-sec" style="padding:4px 8px;font-size:11px;" onclick="cambiarEstadoEvento(' + e.idEvento + ',\'' + nextEst + '\',false)">' + (isDone ? (SVG_REOPEN + ' Reabrir') : (SVG_CHECK + ' Cumplido')) + '</span>' +
                    '<span role="button" class="cal-btn-sec" style="padding:4px 8px;font-size:11px;" onclick="editarEvento(' + e.idEvento + ')">Editar</span>' +
                    '<span role="button" class="cal-btn-sec" style="padding:4px 8px;font-size:11px;" onclick="abrirFichaEvento(' + e.idEvento + ')">Ficha / Acuerdos</span>' +
                '</div>';

            var rect = ev.currentTarget.getBoundingClientRect();
            var left = rect.right + 12;
            if (left + 320 > window.innerWidth - 16) left = rect.left - 332;
            if (left < 16) left = Math.max(16, rect.left);
            var top = Math.min(window.innerHeight - 250, Math.max(70, rect.top));
            pop.style.left = left + 'px';
            pop.style.top = top + 'px';
            pop.classList.add('open');
        }

        function programarCierrePopover() {
            popoverTimer = setTimeout(function () {
                document.getElementById('eventHoverPopover').classList.remove('open');
            }, 220);
        }

        function cancelarCierrePopover() {
            if (popoverTimer) { clearTimeout(popoverTimer); popoverTimer = null; }
        }

        /* ===== MODAL + AGENDAR ===== */
        function poblarSelectsModalAg() {
            var expOpts = '<option value="">-- Sin expediente específico --</option>' +
                (CAL_DATA.asuntos || []).map(function (a) {
                    return '<option value="' + escC(a.codigo) + '">' + escC(a.codigo + ' · ' + a.titulo) + '</option>';
                }).join('');
            document.getElementById('agExpediente').innerHTML = expOpts;

            var resps = CAL_DATA.responsables || [];
            var rOpts = '<option value="">-- Seleccionar --</option>' +
                resps.map(function (r) { return '<option value="' + r.id + '">' + escC(r.nombre) + '</option>'; }).join('');
            document.getElementById('agTitular').value = '';
            document.getElementById('agSuplente').value = '';
            sincronizarLabelResp('agTitular');
            sincronizarLabelResp('agSuplente');
            renderRespDropdown('agTitular');
            renderRespDropdown('agSuplente');
        }

        function toggleRespDropdown(campo, ev) {
            if (ev) ev.stopPropagation();
            var otro = (campo === 'agTitular') ? 'agSuplente' : 'agTitular';
            var mOtro = document.getElementById('menu' + (otro === 'agTitular' ? 'AgTitular' : 'AgSuplente'));
            if (mOtro) mOtro.classList.remove('open');
            var suf = (campo === 'agTitular' ? 'AgTitular' : 'AgSuplente');
            var menu = document.getElementById('menu' + suf);
            if (!menu) return;
            var open = !menu.classList.contains('open');
            menu.classList.toggle('open', open);
            if (open) {
                var inp = document.getElementById('txtBusca' + suf);
                if (inp) { inp.value = ''; renderRespDropdown(campo); setTimeout(function () { inp.focus(); }, 25); }
            }
        }

        function renderRespDropdown(campo) {
            var suf = (campo === 'agTitular' ? 'AgTitular' : 'AgSuplente');
            var q = (document.getElementById('txtBusca' + suf).value || '').toLowerCase().trim();
            var actual = document.getElementById(campo).value || '';
            var resps = (CAL_DATA.responsables || []).filter(function (r) {
                return !q || (r.nombre || '').toLowerCase().indexOf(q) !== -1;
            });
            var html = resps.map(function (r) {
                var act = String(r.id) === String(actual) ? ' active' : '';
                return '<div class="cal-pais-opt' + act + '" onclick="seleccionarRespDropdown(\'' + campo + '\', \'' + r.id + '\')">' + escC(r.nombre) + '</div>';
            }).join('');
            if (!resps.length) html = '<div style="padding:8px;text-align:center;font-size:12px;color:#64748b;">Sin coincidencias</div>';
            document.getElementById('list' + suf).innerHTML = html;
        }

        function seleccionarRespDropdown(campo, val) {
            document.getElementById(campo).value = val;
            sincronizarLabelResp(campo);
            var suf = (campo === 'agTitular' ? 'AgTitular' : 'AgSuplente');
            document.getElementById('menu' + suf).classList.remove('open');
        }

        function sincronizarLabelResp(campo) {
            var suf = (campo === 'agTitular' ? 'AgTitular' : 'AgSuplente');
            var val = document.getElementById(campo).value || '';
            var r = (CAL_DATA.responsables || []).find(function (x) { return String(x.id) === String(val); });
            document.getElementById('lbl' + suf).textContent = r ? r.nombre : '-- Seleccionar --';
        }

        document.addEventListener('click', function () {
            ['menuAgTitular', 'menuAgSuplente'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) el.classList.remove('open');
            });
        });

        function cambiarTabModalAg(tab) {
            modalTabActual = tab;
            document.getElementById('tabAgPlazo').classList.toggle('active', tab === 'PLAZO');
            document.getElementById('tabAgReunion').classList.toggle('active', tab === 'REUNION');
            document.getElementById('secAgPlazo').style.display = tab === 'PLAZO' ? 'flex' : 'none';
            document.getElementById('secAgReunion').style.display = tab === 'REUNION' ? 'flex' : 'none';
            document.getElementById('wrapAgTipoAct').style.display = tab === 'PLAZO' ? '' : 'none';
            document.getElementById('wrapAgModalidad').style.display = tab === 'REUNION' ? '' : 'none';
            document.getElementById('lblAgTitulo').textContent = tab === 'PLAZO' ? 'Título del Plazo / Actuación *' : 'Tema de la Reunión o Cita *';
            if (tab === 'REUNION') alCambiarModalidadReunion();
            actualizarConversionHoraria();
            actualizarPreviewAlertas();
        }

        function generarEnlaceVideoAutomatico() {
            var mod = document.getElementById('agModalidad').value;
            if (mod !== 'ZOOM' && mod !== 'TEAMS') {
                Swal.fire({ icon: 'info', title: 'Selecciona Zoom o Teams', text: 'El enlace automático aplica para modalidad Zoom o Microsoft Teams.' });
                return;
            }
            var body = new URLSearchParams({
                modalidad: mod,
                titulo: (document.getElementById('agTitulo').value || 'Reunión Legal').trim(),
                fechaEvento: document.getElementById('agFechaFinal').value || toIsoDate(new Date()),
                horaInicioTexto: document.getElementById('agHoraIni').value || '09:00',
                horaFinTexto: document.getElementById('agHoraFin').value || '10:00'
            });
            Swal.fire({ title: 'Generando sala...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
            fetch('Calendario?op=generar_enlace_reunion', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: body.toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success && res.url) {
                    document.getElementById('agEnlace').value = res.url;
                    if (res.meetingId) document.getElementById('agMeetingId').value = res.meetingId;
                    if (res.passcode) document.getElementById('agMeetingPasscode').value = res.passcode;
                    Swal.fire({ icon: 'success', title: 'Enlace generado', text: 'La sala quedó vinculada a esta reunión.', timer: 1400, showConfirmButton: false });
                } else if (res && res.needsConfig) {
                    Swal.fire({ icon: 'info', title: 'Integración pendiente', text: res.error + ' Mientras tanto puedes pegar el enlace manualmente.' });
                } else {
                    Swal.fire({ icon: 'error', title: 'No se pudo generar', text: (res && res.error) ? res.error : 'Intenta nuevamente o pega el enlace manualmente.' });
                }
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo conectar para generar el enlace.' });
            });
        }

        function alCambiarModalidadReunion() {
            var m = document.getElementById('agModalidad').value;
            var lbl = document.getElementById('lblEnlaceDir');
            var inp = document.getElementById('agEnlace');
            var wrap = document.getElementById('wrapBotonesVideo');
            if (m === 'ZOOM') {
                lbl.textContent = 'Enlace de Zoom';
                inp.placeholder = 'https://zoom.us/j/...';
                wrap.style.display = 'flex';
            } else if (m === 'TEAMS') {
                lbl.textContent = 'Enlace de Microsoft Teams';
                inp.placeholder = 'https://teams.microsoft.com/l/meetup-join/...';
                wrap.style.display = 'none';
            } else {
                lbl.textContent = 'Dirección Física / Notaría';
                inp.placeholder = 'Ej. Av. Amazonas y Naciones Unidas, Piso 4';
                wrap.style.display = 'none';
            }
        }

        var PAISES_PLAZO_CAT = [
            { c: 'EC', n: 'Ecuador' }, { c: 'AR', n: 'Argentina' }, { c: 'BO', n: 'Bolivia' }, { c: 'BR', n: 'Brasil' },
            { c: 'CL', n: 'Chile' }, { c: 'CO', n: 'Colombia' }, { c: 'CR', n: 'Costa Rica' }, { c: 'CU', n: 'Cuba' },
            { c: 'DO', n: 'República Dominicana' }, { c: 'SV', n: 'El Salvador' }, { c: 'GT', n: 'Guatemala' },
            { c: 'HN', n: 'Honduras' }, { c: 'MX', n: 'México' }, { c: 'NI', n: 'Nicaragua' }, { c: 'PA', n: 'Panamá' },
            { c: 'PY', n: 'Paraguay' }, { c: 'PE', n: 'Perú' }, { c: 'PR', n: 'Puerto Rico' }, { c: 'UY', n: 'Uruguay' },
            { c: 'VE', n: 'Venezuela' }, { c: 'US', n: 'Estados Unidos' }, { c: 'CA', n: 'Canadá' }, { c: 'ES', n: 'España' },
            { c: 'PT', n: 'Portugal' }, { c: 'FR', n: 'Francia' }, { c: 'DE', n: 'Alemania' }, { c: 'IT', n: 'Italia' },
            { c: 'GB', n: 'Reino Unido' }, { c: 'CH', n: 'Suiza' }, { c: 'CN', n: 'China' }, { c: 'JP', n: 'Japón' }
        ];

        function normPaisTxt(s) {
            return (s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim();
        }

        function obtenerCatalogoPaisesPlazo() {
            var map = {};
            var lista = [];
            PAISES_PLAZO_CAT.forEach(function (p) { map[p.c] = p.n; lista.push(p); });
            (CAL_DATA.feriados || []).forEach(function (f) {
                var c = (f.codigoPais || '').toUpperCase().trim();
                var n = (f.nombrePais || '').trim();
                if (c && n && !map[c]) { map[c] = n; lista.push({ c: c, n: n }); }
            });
            (CAL_DATA.eventos || []).forEach(function (ev) {
                var c = (ev.codigoPais || '').toUpperCase().trim();
                if (c && !map[c]) { map[c] = c; lista.push({ c: c, n: c }); }
            });
            return lista;
        }

        function setPaisPlazoModal(cod, nombre, sinRecalcular) {
            var hd = document.getElementById('agPaisPlazo');
            var txt = document.getElementById('agPaisPlazoTxt');
            var ghost = document.getElementById('agPaisPlazoGhost');
            var drop = document.getElementById('agPaisPlazoDrop');
            var c = (cod || 'EC').toUpperCase().trim();
            var cat = obtenerCatalogoPaisesPlazo();
            var nom = nombre || '';
            if (!nom) {
                var found = cat.find(function (p) { return p.c === c; });
                nom = found ? found.n : c;
            }
            if (hd) hd.value = c;
            if (txt) txt.value = nom;
            if (ghost) ghost.value = '';
            if (drop) drop.classList.remove('open');
            if (!sinRecalcular) recalcularVencimientoPlazo();
        }

        (function initPredictorPaisPlazo() {
            var txt = document.getElementById('agPaisPlazoTxt');
            var ghost = document.getElementById('agPaisPlazoGhost');
            var drop = document.getElementById('agPaisPlazoDrop');
            var hd = document.getElementById('agPaisPlazo');
            if (!txt || !drop || !hd) return;
            var topMatch = null;

            function renderDrop() {
                var q = normPaisTxt(txt.value);
                var cat = obtenerCatalogoPaisesPlazo();
                var matches = q
                    ? cat.filter(function (p) { return normPaisTxt(p.n).indexOf(q) >= 0 || p.c.toLowerCase().indexOf(q) === 0; })
                    : cat;
                var prefixMatch = q
                    ? cat.find(function (p) { return normPaisTxt(p.n).indexOf(q) === 0; })
                    : null;
                topMatch = prefixMatch || (matches.length ? matches[0] : null);
                if (ghost) {
                    ghost.value = (prefixMatch && txt.value && txt.value.length < prefixMatch.n.length)
                        ? (txt.value + prefixMatch.n.substring(txt.value.length))
                        : '';
                }
                if (!matches.length) {
                    drop.innerHTML = '<div class="cal-pais-opt" style="color:#64748b;cursor:default;">Sin coincidencias (se usará "' + escC(txt.value.trim()) + '")</div>';
                } else {
                    drop.innerHTML = matches.slice(0, 12).map(function (p) {
                        var act = p.c === hd.value ? ' active' : '';
                        return '<div class="cal-pais-opt' + act + '" data-cod="' + escC(p.c) + '" data-nom="' + escC(p.n) + '">' +
                            '<span style="font-size:10.5px;font-weight:800;color:#0f4c81;min-width:22px;">' + escC(p.c) + '</span>' +
                            '<span>' + escC(p.n) + '</span></div>';
                    }).join('');
                }
                drop.classList.add('open');
            }

            txt.addEventListener('focus', renderDrop);
            txt.addEventListener('input', function () {
                var q = normPaisTxt(txt.value);
                var cat = obtenerCatalogoPaisesPlazo();
                var exact = cat.find(function (p) { return normPaisTxt(p.n) === q || p.c.toLowerCase() === q; });
                if (exact) {
                    hd.value = exact.c;
                    recalcularVencimientoPlazo();
                } else if (q.length >= 2) {
                    hd.value = q.replace(/[^a-z]/g, '').substring(0, 2).toUpperCase() || 'OT';
                }
                renderDrop();
            });
            txt.addEventListener('keydown', function (e) {
                if (e.key === 'Tab' && ghost && ghost.value && topMatch) {
                    e.preventDefault();
                    setPaisPlazoModal(topMatch.c, topMatch.n);
                } else if (e.key === 'Enter' && drop.classList.contains('open') && topMatch) {
                    e.preventDefault();
                    setPaisPlazoModal(topMatch.c, topMatch.n);
                } else if (e.key === 'Escape') {
                    drop.classList.remove('open');
                    if (ghost) ghost.value = '';
                }
            });
            drop.addEventListener('mousedown', function (e) {
                var opt = e.target.closest('.cal-pais-opt[data-cod]');
                if (!opt) return;
                e.preventDefault();
                setPaisPlazoModal(opt.getAttribute('data-cod'), opt.getAttribute('data-nom'));
            });
            document.addEventListener('click', function (e) {
                if (!txt.contains(e.target) && !drop.contains(e.target)) {
                    drop.classList.remove('open');
                    if (ghost) ghost.value = '';
                }
            });
        })();

        function recalcularVencimientoPlazo() {
            var fStr = document.getElementById('agFechaNotif').value;
            var dias = parseInt(document.getElementById('agDiasPlazo').value, 10) || 0;
            var comp = document.getElementById('agTipoComputo').value;
            var pais = document.getElementById('agPaisPlazo').value;
            if (!fStr || dias <= 0) return;

            var p = fStr.split('-');
            var cur = new Date(parseInt(p[0], 10), parseInt(p[1], 10) - 1, parseInt(p[2], 10));
            var ferSet = feriadosSetPais(pais);
            var saltadosFer = 0, saltadosFds = 0;

            if (comp === 'CALENDARIO') {
                cur.setDate(cur.getDate() + dias);
            } else {
                var cont = 0;
                while (cont < dias) {
                    cur.setDate(cur.getDate() + 1);
                    var dw = cur.getDay();
                    var iso = toIsoDate(cur);
                    if (dw === 0 || dw === 6) { saltadosFds++; continue; }
                    if (ferSet[iso]) { saltadosFer++; continue; }
                    cont++;
                }
            }
            document.getElementById('agFechaFinal').value = toIsoDate(cur);
            document.getElementById('lblCalcDetalle').textContent = comp === 'HABILES'
                ? ('Calculado: ' + toIsoDate(cur) + ' (omitidos ' + saltadosFds + ' días fds + ' + saltadosFer + ' feriados ' + pais + ')')
                : ('Calculado: ' + toIsoDate(cur) + ' (' + dias + ' días calendario)');
            actualizarConversionHoraria();
        }

        function alCambiarTipoActuacion() {
            var sel = document.getElementById('agTipoAct');
            var inp = document.getElementById('agTipoOtro');
            if (inp) inp.style.display = (sel && sel.value === 'OTRO') ? '' : 'none';
            actualizarPreviewAlertas();
        }

        function actualizarPreviewAlertas() {
            var tipo = modalTabActual === 'REUNION' ? 'REUNION' : document.getElementById('agTipoAct').value;
            var txt = (tipo === 'PODER' || tipo === 'SOCIETARIO')
                ? 'Alertas automáticas para Titular y Suplente: 90 días y 60 días antes del vencimiento.'
                : 'Alertas escalonadas para Titular y Suplente: 30, 15, 7, 3 y 1 día antes.';
            document.getElementById('lblAlertasPreview').innerHTML = SVG_BELL + escC(txt);
        }

        function parseTimeParts(val, defH) {
            var p = String(val || '').split(':');
            var h = parseInt(p[0], 10);
            var m = parseInt(p[1], 10);
            if (isNaN(h)) h = defH || 9;
            if (isNaN(m)) m = 0;
            return { h: Math.max(0, Math.min(23, h)), m: Math.max(0, Math.min(59, m)) };
        }

        function alCambiarHoraIni() {
            var valIni = document.getElementById('agHoraIni').value;
            if (valIni && !document.getElementById('agHoraFin').value) {
                var tp = parseTimeParts(valIni, 9);
                var hf = Math.min(23, tp.h + 1);
                document.getElementById('agHoraFin').value = String(hf).padStart(2, '0') + ':' + String(tp.m).padStart(2, '0');
            }
            actualizarConversionHoraria();
        }

        function actualizarConversionHoraria() {
            var lz = document.getElementById('lblZonasConv');
            if (!lz) return;
            var valIni = document.getElementById('agHoraIni').value;
            if (!valIni) {
                lz.innerHTML = SVG_GLOBE + ' Selecciona una hora de inicio para ver la conversión por país.';
                return;
            }
            var tp = parseTimeParts(valIni, 9);
            var mm = String(tp.m).padStart(2, '0');
            var f = function (off) {
                var x = (tp.h + off + 24) % 24;
                return String(x).padStart(2, '0') + ':' + mm;
            };
            var resumen = 'EC/CO/PE ' + f(0) + ' · BR ' + f(2) + ' · MX ' + f(-1) + ' · ES ' + f(6);
            lz.innerHTML = SVG_GLOBE + ' Hora local automática: ' + escC(resumen);
        }

        function abrirModalAgendar(tab, codigoAsunto, fechaIso, hora) {
            poblarSelectsModalAg();
            document.getElementById('hdEvId').value = '0';
            document.getElementById('lblModalAgTit').textContent = 'Agendar Actuación o Reunión';
            document.getElementById('agTitulo').value = '';
            document.getElementById('agTipoAct').value = 'PLAZO';
            document.getElementById('agTipoOtro').value = '';
            document.getElementById('agTipoOtro').style.display = 'none';
            document.getElementById('agExpediente').value = codigoAsunto || '';
            document.getElementById('agFechaNotif').value = '';
            document.getElementById('agDiasPlazo').value = '';
            setPaisPlazoModal('EC', 'Ecuador', true);
            document.getElementById('lblCalcDetalle').textContent = '';
            document.getElementById('agFechaFinal').value = fechaIso || '';
            if (hora != null && hora !== '') {
                var hBase = parseInt(hora, 10) || 9;
                document.getElementById('agHoraIni').value = String(hBase).padStart(2, '0') + ':00';
                document.getElementById('agHoraFin').value = String(Math.min(23, hBase + 1)).padStart(2, '0') + ':00';
            } else {
                document.getElementById('agHoraIni').value = '';
                document.getElementById('agHoraFin').value = '';
            }
            document.getElementById('agEnlace').value = '';
            document.getElementById('agMeetingId').value = '';
            document.getElementById('agMeetingPasscode').value = '';
            listaCorreosInv = [];
            document.getElementById('agCorreoInput').value = '';
            alCambiarExpedienteModal();
            renderChipsCorreosInv();
            document.getElementById('chkConfirmadoAbogada').checked = true;
            document.getElementById('chkDescargarIcs').checked = false;

            cambiarTabModalAg(tab === 'REUNION' || tab === 'MEETING' ? 'REUNION' : 'PLAZO');
            if (!fechaIso && tab !== 'REUNION' && tab !== 'MEETING') recalcularVencimientoPlazo();
            alCambiarModalidadReunion();
            actualizarConversionHoraria();
            document.getElementById('modalAgendarBg').classList.add('open');
        }

        function editarEvento(idEv) {
            var e = buscarEvento(idEv);
            if (!e) return;
            document.getElementById('eventHoverPopover').classList.remove('open');
            cerrarFichaEvento();
            poblarSelectsModalAg();

            var tab = (e.tipoActuacion === 'REUNION') ? 'REUNION' : 'PLAZO';
            document.getElementById('hdEvId').value = String(e.idEvento);
            document.getElementById('lblModalAgTit').textContent = 'Editar Actuación o Reunión';
            document.getElementById('agTitulo').value = e.titulo || '';

            var selExp = document.getElementById('agExpediente');
            var codExp = e.codigoExpediente || '';
            if (codExp && !Array.prototype.some.call(selExp.options, function (o) { return o.value === codExp; })) {
                var opt = document.createElement('option');
                opt.value = codExp;
                opt.textContent = codExp;
                selExp.appendChild(opt);
            }
            selExp.value = codExp;

            if (tab === 'PLAZO') {
                var selTipo = document.getElementById('agTipoAct');
                var tipoVal = e.tipoActuacion || 'PLAZO';
                var esConocido = Array.prototype.some.call(selTipo.options, function (o) { return o.value === tipoVal && o.value !== 'OTRO'; });
                if (esConocido) {
                    selTipo.value = tipoVal;
                    document.getElementById('agTipoOtro').value = '';
                    document.getElementById('agTipoOtro').style.display = 'none';
                } else {
                    selTipo.value = 'OTRO';
                    document.getElementById('agTipoOtro').value = tipoVal;
                    document.getElementById('agTipoOtro').style.display = '';
                }
                setPaisPlazoModal(e.codigoPais || 'EC', '', true);
                document.getElementById('agFechaNotif').value = e.fechaNotificacion || '';
                document.getElementById('agDiasPlazo').value = (e.diasPlazo != null) ? String(e.diasPlazo) : '';
                document.getElementById('agTipoComputo').value = e.tipoComputo || 'HABILES';
                document.getElementById('lblCalcDetalle').textContent = '';
            } else {
                document.getElementById('agModalidad').value = (e.modalidad && e.modalidad !== 'NINGUNA') ? e.modalidad : 'ZOOM';
                document.getElementById('agEnlace').value = e.enlaceODireccion || '';
                document.getElementById('agMeetingId').value = e.meetingId || '';
                document.getElementById('agMeetingPasscode').value = e.meetingPasscode || '';
                listaCorreosInv = (e.correosInvitados || '').split(/[;,\n]/).map(function (x) { return x.trim(); }).filter(Boolean);
                document.getElementById('agCorreoInput').value = '';
                renderChipsCorreosInv();
            }

            document.getElementById('agFechaFinal').value = e.fechaEvento || '';
            document.getElementById('agHoraIni').value = e.horaInicioTxt || (String(e.horaInicio || 9).padStart(2, '0') + ':00');
            document.getElementById('agHoraFin').value = e.horaFinTxt || (String(e.horaFin || 10).padStart(2, '0') + ':00');
            document.getElementById('agTitular').value = String(e.idResponsableTitular || '');
            document.getElementById('agSuplente').value = String(e.idResponsableSuplente || '');
            sincronizarLabelResp('agTitular');
            sincronizarLabelResp('agSuplente');
            document.getElementById('chkConfirmadoAbogada').checked = !!e.confirmadoPorAbogada;
            document.getElementById('chkDescargarIcs').checked = false;

            cambiarTabModalAg(tab);
            alCambiarModalidadReunion();
            actualizarConversionHoraria();
            document.getElementById('modalAgendarBg').classList.add('open');
        }

        function cerrarModalAgendar() {
            document.getElementById('modalAgendarBg').classList.remove('open');
        }

        var listaCorreosInv = [];

        function alCambiarExpedienteModal() {
            // No precargar correos por defecto; el usuario los agrega manualmente.
        }

        function esCorreoValidoCal(em) {
            return /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(em || '');
        }

        function esUrlValidaCal(url) {
            if (!/^https?:\/\/[^\s/$.?#].[^\s]*$/i.test(url || '')) return false;
            try {
                var u = new URL(url);
                return u.protocol === 'http:' || u.protocol === 'https:';
            } catch (e) {
                return false;
            }
        }

        function agregarCorreoInvitado() {
            var inp = document.getElementById('agCorreoInput');
            var raw = (inp.value || '').trim();
            if (!raw) return;
            var partes = raw.split(/[;,\s]+/).map(function (x) { return x.trim(); }).filter(Boolean);
            var invalidos = partes.filter(function (em) { return !esCorreoValidoCal(em); });
            if (invalidos.length > 0) {
                inp.style.borderColor = '#dc2626';
                inp.focus();
                Swal.fire({ icon: 'warning', title: 'Correo inválido', text: 'El correo "' + invalidos[0] + '" no es válido. Usa el formato nombre@dominio.com.' });
                return;
            }
            inp.style.borderColor = '';
            partes.forEach(function (em) {
                if (!listaCorreosInv.some(function (x) { return x.toLowerCase() === em.toLowerCase(); })) {
                    listaCorreosInv.push(em);
                }
            });
            inp.value = '';
            renderChipsCorreosInv();
            inp.focus();
        }

        function quitarCorreoInvitado(idx) {
            listaCorreosInv.splice(idx, 1);
            renderChipsCorreosInv();
        }

        function editarCorreoInvitado(idx) {
            var em = listaCorreosInv[idx];
            if (!em) return;
            listaCorreosInv.splice(idx, 1);
            renderChipsCorreosInv();
            var inp = document.getElementById('agCorreoInput');
            if (inp) {
                inp.value = em;
                inp.focus();
                inp.select();
            }
        }

        function renderChipsCorreosInv() {
            var wrap = document.getElementById('agCorreosChips');
            if (!wrap) return;
            wrap.innerHTML = listaCorreosInv.map(function (em, i) {
                return '<span class="cal-pill cal-pill--blue" style="padding:3px 9px;font-size:11.5px;gap:6px;">' +
                    '<span role="button" style="cursor:pointer;" title="Clic para editar este correo" onclick="editarCorreoInvitado(' + i + ')">' + escC(em) + '</span>' +
                    '<span role="button" style="cursor:pointer;font-weight:900;color:#be123c;" title="Quitar correo" onclick="quitarCorreoInvitado(' + i + ')">✕</span>' +
                '</span>';
            }).join('');
        }

        var _guardandoEv = false;
        function guardarEventoCalendario() {
            if (_guardandoEv) return;
            var inpPend = document.getElementById('agCorreoInput');
            if (modalTabActual === 'REUNION' && inpPend && (inpPend.value || '').trim()) {
                var partesPend = inpPend.value.trim().split(/[;,\s]+/).map(function (x) { return x.trim(); }).filter(Boolean);
                var invPend = partesPend.filter(function (em) { return !esCorreoValidoCal(em); });
                if (invPend.length > 0) {
                    inpPend.style.borderColor = '#dc2626';
                    inpPend.focus();
                    Swal.fire({ icon: 'warning', title: 'Correo de invitado inválido', text: 'El correo "' + invPend[0] + '" no es válido. Corrígelo o bórralo antes de guardar.' });
                    return;
                }
                inpPend.style.borderColor = '';
                partesPend.forEach(function (pend) {
                    if (!listaCorreosInv.some(function (x) { return x.toLowerCase() === pend.toLowerCase(); })) {
                        listaCorreosInv.push(pend);
                    }
                });
                inpPend.value = '';
                renderChipsCorreosInv();
            }
            if (modalTabActual === 'REUNION') {
                var modSel = document.getElementById('agModalidad').value;
                var inpEnl = document.getElementById('agEnlace');
                var enlVal = inpEnl ? (inpEnl.value || '').trim() : '';
                if ((modSel === 'ZOOM' || modSel === 'TEAMS') && enlVal && !esUrlValidaCal(enlVal)) {
                    inpEnl.style.borderColor = '#dc2626';
                    inpEnl.focus();
                    Swal.fire({
                        icon: 'warning',
                        title: 'Enlace inválido',
                        text: 'Ingresa una URL válida que inicie con https:// o http:// para ' + (modSel === 'ZOOM' ? 'Zoom' : 'Microsoft Teams') + '.'
                    });
                    return;
                }
                if (inpEnl) inpEnl.style.borderColor = '';
            }
            var tit = (document.getElementById('agTitulo').value || '').trim();
            var idTit = parseInt(document.getElementById('agTitular').value, 10) || 0;
            var idSup = parseInt(document.getElementById('agSuplente').value, 10) || 0;
            var conf = document.getElementById('chkConfirmadoAbogada').checked;

            var fechaSel = (document.getElementById('agFechaFinal').value || '').trim();
            var hIniVal = (document.getElementById('agHoraIni').value || '').trim();
            var hFinVal = (document.getElementById('agHoraFin').value || '').trim();

            if (!tit) { Swal.fire({ icon: 'warning', title: 'Título obligatorio', text: 'Ingresa el título o tema del evento.' }); return; }
            if (!fechaSel) { Swal.fire({ icon: 'warning', title: 'Fecha requerida', text: 'Selecciona la fecha del evento.' }); return; }
            if (!hIniVal || !hFinVal) { Swal.fire({ icon: 'warning', title: 'Horario requerido', text: 'Ingresa la hora de inicio y la hora de fin.' }); return; }
            if (idTit <= 0 || idSup <= 0 || idTit === idSup) {
                Swal.fire({ icon: 'warning', title: 'Responsables requeridos', text: 'La Abogada Titular y el Suplente deben ser personas distintas.' });
                return;
            }
            if (modalTabActual === 'PLAZO' && !conf) {
                Swal.fire({ icon: 'warning', title: 'Confirmación requerida', text: 'Marca la casilla de confirmación de la abogada responsable.' });
                return;
            }

            var pais = modalTabActual === 'PLAZO' ? document.getElementById('agPaisPlazo').value : 'EC';
            var tipoAct = modalTabActual === 'REUNION' ? 'REUNION' : document.getElementById('agTipoAct').value;
            if (modalTabActual !== 'REUNION' && tipoAct === 'OTRO') {
                var customTipo = (document.getElementById('agTipoOtro').value || '').trim().toUpperCase();
                if (!customTipo) {
                    Swal.fire({ icon: 'warning', title: 'Tipo requerido', text: 'Especifica el tipo de actuación.' });
                    return;
                }
                tipoAct = customTipo.substring(0, 30);
            }
            var tpIni = parseTimeParts(document.getElementById('agHoraIni').value, 9);
            var tpFin = parseTimeParts(document.getElementById('agHoraFin').value, Math.min(23, tpIni.h + 1));
            var hIniTxt = String(tpIni.h).padStart(2, '0') + ':' + String(tpIni.m).padStart(2, '0');
            var hFinTxt = String(tpFin.h).padStart(2, '0') + ':' + String(tpFin.m).padStart(2, '0');
            var mmIni = String(tpIni.m).padStart(2, '0');
            var f = function (off) { return String((tpIni.h + off + 24) % 24).padStart(2, '0') + ':' + mmIni; };
            var resumenZonas = modalTabActual === 'REUNION'
                ? ('EC/CO/PE ' + f(0) + ' · BR ' + f(2) + ' · MX ' + f(-1) + ' · ES ' + f(6))
                : ((PAIS_NOMBRE[pais] || pais) + ' ' + f(0));

            var body = new URLSearchParams({
                idEvento: document.getElementById('hdEvId').value,
                codigoExpediente: document.getElementById('agExpediente').value,
                titulo: tit,
                tipoActuacion: tipoAct,
                codigoPais: pais,
                zonaHoraria: PAIS_ZONA[pais] || 'America/Guayaquil',
                fechaEvento: document.getElementById('agFechaFinal').value,
                horaInicio: String(tpIni.h),
                horaFin: String(tpFin.h),
                horaInicioTexto: hIniTxt,
                horaFinTexto: hFinTxt,
                tipoComputo: modalTabActual === 'PLAZO' ? document.getElementById('agTipoComputo').value : '',
                fechaNotificacion: modalTabActual === 'PLAZO' ? document.getElementById('agFechaNotif').value : '',
                diasPlazo: modalTabActual === 'PLAZO' ? document.getElementById('agDiasPlazo').value : '',
                confirmadoPorAbogada: conf ? 'true' : 'false',
                idResponsableTitular: String(idTit),
                idResponsableSuplente: String(idSup),
                modalidad: modalTabActual === 'REUNION' ? document.getElementById('agModalidad').value : 'NINGUNA',
                enlaceODireccion: modalTabActual === 'REUNION' ? document.getElementById('agEnlace').value : '',
                meetingId: modalTabActual === 'REUNION' ? document.getElementById('agMeetingId').value.trim() : '',
                meetingPasscode: modalTabActual === 'REUNION' ? document.getElementById('agMeetingPasscode').value.trim() : '',
                correosInvitados: modalTabActual === 'REUNION' ? listaCorreosInv.join(';') : '',
                resumenHorasLocales: resumenZonas
            });

            var fechaGuardada = document.getElementById('agFechaFinal').value;
            var btnG = document.getElementById('btnGuardarEventoCal');
            _guardandoEv = true;
            if (btnG) { btnG.style.opacity = '0.65'; btnG.style.pointerEvents = 'none'; btnG.textContent = 'Guardando...'; }
            fetch('Calendario?op=guardar_evento', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: body.toString()
            }).then(function (r) {
                if (!r.ok) throw new Error('Error de servidor');
                return r.json();
            }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    cerrarModalAgendar();
                    if (fechaGuardada) saltarAFecha(fechaGuardada);
                    else renderCalendario();
                    if (res.idEvento) {
                        fetch('CalendarioSyncOAuth.ashx?op=push_uno&idEvento=' + encodeURIComponent(res.idEvento), { credentials: 'same-origin' }).catch(function () { });
                    }
                    if (document.getElementById('chkDescargarIcs').checked && res.idEvento) {
                        window.location.href = 'Calendario?op=descargar_ics&id=' + res.idEvento;
                    }
                    var msgTxt = res.correosEnviados > 0
                        ? ('Invitación enviada a ' + res.correosEnviados + ' invitado(s).')
                        : (res.avisoSmtp ? 'Se guardó en la agenda, pero no se pudo enviar la invitación por correo.' : '');
                    if (res.avisoSmtp) {
                        Swal.fire({ icon: 'warning', title: 'Evento guardado con aviso de correo',
                            text: msgTxt + ' ' + res.avisoSmtp, confirmButtonText: 'Entendido' });
                    } else {
                        Swal.fire({ icon: 'success', title: 'Agendado correctamente', text: msgTxt, timer: 1600, showConfirmButton: false });
                    }
                } else {
                    Swal.fire({ icon: 'error', title: 'No se pudo guardar', text: (res && res.error) ? res.error : 'Verifica los datos e intenta nuevamente.' });
                }
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo guardar en este momento. Intenta nuevamente.' });
            }).finally(function () {
                _guardandoEv = false;
                if (btnG) { btnG.style.opacity = '1'; btnG.style.pointerEvents = ''; btnG.textContent = 'Guardar en Agenda'; }
            });
        }

        function sincronizarCalendarioOAuth(btn) {
            if (btn) { btn.style.opacity = '0.6'; btn.style.pointerEvents = 'none'; }
            fetch('CalendarioSyncOAuth.ashx?op=sync', { credentials: 'same-origin' })
                .then(function (r) {
                    return r.text().then(function (t) {
                        try { return JSON.parse(t); }
                        catch (e) { throw new Error('HTTP ' + r.status + ': ' + t.replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim().slice(0, 160)); }
                    });
                })
                .then(function (res) {
                    if (!res || !res.success) {
                        Swal.fire({ icon: (res && res.sinCuenta) ? 'info' : 'error', title: 'Sincronización', text: (res && res.error) || 'No se pudo sincronizar el calendario.' });
                        return;
                    }
                    Swal.fire({ icon: 'success', title: 'Calendario sincronizado', text: res.mensaje || 'Eventos actualizados.', timer: 2200, showConfirmButton: false });
                    if (res.importados > 0) setTimeout(function () { window.location.reload(); }, 1400);
                })
                .catch(function (err) {
                    Swal.fire({ icon: 'error', title: 'Sin conexión', text: (err && err.message) || 'No se pudo conectar al calendario vinculado.' });
                })
                .finally(function () {
                    if (btn) { btn.style.opacity = '1'; btn.style.pointerEvents = ''; }
                });
        }

        /* ===== FICHA DE EVENTO Y MINUTA -> TAREAS ===== */
        function urlGoogleCal(e) {
            var d = String(e.fechaEvento || '').replace(/-/g, '');
            var hi = (e.horaInicioTxt || (String(e.horaInicio).padStart(2, '0') + ':00')).replace(':', '') + '00';
            var hf = (e.horaFinTxt || (String(e.horaFin).padStart(2, '0') + ':00')).replace(':', '') + '00';
            return 'https://calendar.google.com/calendar/render?action=TEMPLATE&text=' + encodeURIComponent(e.titulo) +
                '&dates=' + d + 'T' + hi + '/' + d + 'T' + hf +
                '&details=' + encodeURIComponent('Expediente: ' + (e.codigoExpediente || '-') + ' | Responsables: ' + e.nombreTitular + ' / ' + e.nombreSuplente) +
                '&location=' + encodeURIComponent(e.enlaceODireccion || e.modalidad || '');
        }

        function abrirFichaEvento(idEv) {
            document.getElementById('eventHoverPopover').classList.remove('open');
            var e = buscarEvento(idEv);
            if (!e) return;

            document.getElementById('fichaEvTipo').textContent = e.tipoActuacion + (e.codigoExpediente ? ' · ' + e.codigoExpediente : '');
            document.getElementById('fichaEvTit').textContent = e.titulo;

            var acuerdosHtml = (e.acuerdos || []).length
                ? (e.acuerdos || []).map(function (a) {
                    var btn = a.convertidoATarea
                        ? '<a href="Tareas.aspx" class="cal-pill cal-pill--green" style="text-decoration:none;">✓ Tarea #' + a.idTareaGenerada + '</a>'
                        : '<span role="button" class="cal-btn-sec" style="padding:3px 9px;font-size:11px;" onclick="convertirAcuerdoATarea(' + a.idAcuerdo + ',' + e.idEvento + ')">Convertir a Tarea</span>';
                    return '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;padding:7px 10px;background:#FFFFFF;border:1px solid #E2E8F0;border-radius:8px;">' +
                        '<span style="font-size:12px;color:#0F172A;">• ' + escC(a.descripcionAcuerdo) + '</span>' + btn + '</div>';
                }).join('')
                : '<div style="font-size:12px;color:#94A3B8;">Sin acuerdos registrados aún.</div>';

            var isDone = (e.estadoEvento === 'CUMPLIDO');
            var isOver = esEventoVencido(e);
            var nextEst = isDone ? 'PENDIENTE' : 'CUMPLIDO';
            var estFicha = isDone
                ? ('<span class="cal-pill cal-pill--green">' + SVG_CHECK + ' Cumplido' + (e.fechaCumplimientoFmt ? ' (' + escC(e.fechaCumplimientoFmt) + ')' : '') + '</span>')
                : (isOver
                    ? ('<span class="cal-pill cal-pill--red">' + SVG_ALERT + ' Vencido (fecha pasada)</span>')
                    : '<span class="cal-pill cal-pill--amber">Pendiente</span>');
            var cumplimientoHtml = '';
            if (isDone) {
                var evd = e.evidencia || null;
                var obsTxt = (e.observacionCierre || '').trim();
                if (evd || e.cerradoSinArchivo || obsTxt) {
                    cumplimientoHtml = '<div class="cal-evid-card">' +
                        '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;">' +
                            '<span style="font-size:11.5px;font-weight:800;color:#065F46;text-transform:uppercase;">Detalle de cumplimiento</span>' +
                            (evd && evd.fechaSubidaFmt ? '<span style="font-size:11px;color:#047857;">' + escC(evd.fechaSubidaFmt) + '</span>' : '') +
                        '</div>';
                    if (evd) {
                        var urlDl = 'Calendario?op=descargar_evidencia&id=' + e.idEvento;
                        var urlInline = urlDl + '&inline=1';
                        cumplimientoHtml += '<div class="cal-evid-file">' +
                            '<div style="display:flex;align-items:center;gap:10px;min-width:0;">' +
                                (evd.esImagen
                                    ? '<a href="' + urlInline + '" target="_blank" title="Ver imagen completa"><img src="' + urlInline + '" class="cal-evid-thumb" alt="Evidencia" /></a>'
                                    : '<span style="font-size:20px;flex-shrink:0;">📄</span>') +
                                '<div style="min-width:0;">' +
                                    '<div style="font-size:12.5px;font-weight:700;color:#0F172A;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">' + escC(evd.nombreArchivo) + '</div>' +
                                    '<div style="font-size:11px;color:#64748B;">' + formatBytesEvid(evd.tamanoBytes) + (evd.subidoPor ? ' · ' + escC(evd.subidoPor) : '') + '</div>' +
                                '</div>' +
                            '</div>' +
                            '<div style="display:flex;gap:6px;flex-shrink:0;">' +
                                (evd.esImagen ? '<a href="' + urlInline + '" target="_blank" class="cal-btn-sec" style="padding:5px 10px;font-size:11.5px;text-decoration:none;">Ver</a>' : '') +
                                '<a href="' + urlDl + '" class="cal-btn-hero" style="padding:5px 10px;font-size:11.5px;text-decoration:none;background:#047857 !important;">⬇ Descargar</a>' +
                            '</div>' +
                        '</div>';
                    } else if (e.cerradoSinArchivo) {
                        cumplimientoHtml += '<div style="font-size:12px;color:#065F46;background:#FFFFFF;border:1px solid #A7F3D0;border-radius:8px;padding:7px 10px;">Completado sin archivo adjunto.</div>';
                    }
                    if (obsTxt) {
                        cumplimientoHtml += '<div style="font-size:12px;color:#065F46;background:rgba(255,255,255,.7);border:1px solid #A7F3D0;border-radius:8px;padding:6px 10px;"><strong>Comentario:</strong> ' + escC(obsTxt) + '</div>';
                    }
                    cumplimientoHtml += '</div>';
                }
            }

            document.getElementById('fichaEvBody').innerHTML =
                '<div class="cal-g2" style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px;font-size:12.5px;">' +
                    '<div><span class="cal-lbl">Fecha y Hora</span><strong>' + escC(e.fechaEventoFmt) + ' · ' + escC(e.horaInicioTxt || (String(e.horaInicio).padStart(2, '0') + ':00')) + '–' + escC(e.horaFinTxt || (String(e.horaFin).padStart(2, '0') + ':00')) + '</strong></div>' +
                    '<div><span class="cal-lbl">País / Cómputo</span><strong>' + escC(PAIS_NOMBRE[e.codigoPais] || e.codigoPais) + (e.tipoComputo ? ' · ' + escC(e.tipoComputo) : '') + '</strong></div>' +
                    '<div><span class="cal-lbl">Abogada Titular</span><strong>' + escC(e.nombreTitular) + '</strong></div>' +
                    '<div><span class="cal-lbl">Responsable Suplente</span><strong>' + escC(e.nombreSuplente) + '</strong></div>' +
                    '<div style="grid-column:1/-1;"><span class="cal-lbl">Estado</span>' + estFicha + '</div>' +
                    (e.enlaceODireccion ? '<div style="grid-column:1/-1;"><span class="cal-lbl">Enlace / Ubicación</span><strong>' + escC(e.enlaceODireccion) + '</strong></div>' : '') +
                    (e.meetingId ? '<div><span class="cal-lbl">Meeting ID</span><strong style="font-family:Consolas,monospace;color:#0f4c81;">' + escC(e.meetingId) + '</strong></div>' : '') +
                    (e.meetingPasscode ? '<div><span class="cal-lbl">Passcode</span><strong style="font-family:Consolas,monospace;color:#0f4c81;">' + escC(e.meetingPasscode) + '</strong></div>' : '') +
                    (e.resumenHorasLocales ? '<div style="grid-column:1/-1;"><span class="cal-lbl">Zonas Horarias</span><strong style="color:#0f4c81;display:inline-flex;align-items:center;gap:5px;">' + SVG_GLOBE + ' ' + escC(e.resumenHorasLocales) + '</strong></div>' : '') +
                '</div>' +
                cumplimientoHtml +
                '<div style="display:flex;gap:8px;flex-wrap:wrap;">' +
                    ((e.modalidad === 'ZOOM' || e.modalidad === 'TEAMS') && e.enlaceODireccion ? '<a href="' + escC(e.enlaceODireccion) + '" target="_blank" class="cal-btn-hero" style="text-decoration:none;">Unirse a ' + escC(e.modalidad) + ' ↗</a>' : '') +
                    '<a href="' + urlGoogleCal(e) + '" target="_blank" class="cal-btn-sec">' + SVG_CAL + ' Agregar a Google Calendar</a>' +
                    '<a href="Calendario?op=descargar_ics&id=' + e.idEvento + '" class="cal-btn-sec">' + SVG_DL + ' Descargar .ICS (Outlook / Apple)</a>' +
                '</div>' +
                '<div style="background:#F8FAFC;border:1px solid #CBD5E1;border-radius:12px;padding:12px;display:flex;flex-direction:column;gap:8px;">' +
                    '<div style="font-size:11.5px;font-weight:800;color:#0b2545;text-transform:uppercase;">Minuta de Acuerdos → Tareas</div>' +
                    acuerdosHtml +
                    '<div style="display:flex;gap:8px;margin-top:4px;">' +
                        '<input type="text" id="txtNuevoAcuerdo" class="cal-inp" style="flex:1;" placeholder="Registrar acuerdo o compromiso de la reunión..." />' +
                        '<span role="button" class="cal-btn-hero" onclick="agregarAcuerdoEvento(' + e.idEvento + ')">＋ Agregar</span>' +
                    '</div>' +
                '</div>';

            document.getElementById('fichaEvFoot').innerHTML =
                '<span role="button" class="cal-btn-sec" style="' + (isDone ? '' : 'color:#047857;border-color:#A7F3D0;background:#ECFDF5;') + '" onclick="cambiarEstadoEvento(' + e.idEvento + ',\'' + nextEst + '\',true)">' + (isDone ? (SVG_REOPEN + ' Reabrir') : (SVG_CHECK + ' Marcar Cumplido')) + '</span>' +
                '<span role="button" class="cal-btn-hero" onclick="editarEvento(' + e.idEvento + ')">Editar</span>' +
                '<span role="button" class="cal-btn-sec" style="color:#DC2626;border-color:#FECACA;" onclick="eliminarEvento(' + e.idEvento + ')">Eliminar evento</span>' +
                '<span role="button" class="cal-btn-sec" onclick="cerrarFichaEvento()">Cerrar</span>';

            document.getElementById('modalFichaEvBg').classList.add('open');
        }

        function cerrarFichaEvento() {
            document.getElementById('modalFichaEvBg').classList.remove('open');
        }

        var EVID_CTX = { idEv: 0, desdeFicha: false, modo: 'archivo', archivo: null, thumbUrl: null };

        function formatBytesEvid(bytes) {
            if (!bytes || bytes <= 0) return '0 B';
            if (bytes < 1024) return bytes + ' B';
            if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
            return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
        }

        function cambiarEstadoEvento(idEv, nuevoEstado, desdeFicha) {
            if (nuevoEstado === 'CUMPLIDO') {
                abrirModalEvidencia(idEv, desdeFicha);
                return;
            }
            fetch('Calendario?op=cambiar_estado_evento', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({ idEvento: String(idEv), estado: nuevoEstado }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    renderCalendario();
                    if (desdeFicha) abrirFichaEvento(idEv);
                    else document.getElementById('eventHoverPopover').classList.remove('open');
                    Swal.fire({
                        icon: 'success',
                        title: 'Evento reabierto',
                        timer: 1300,
                        showConfirmButton: false
                    });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo actualizar el estado.' });
                }
            });
        }

        function abrirModalEvidencia(idEv, desdeFicha) {
            EVID_CTX.idEv = idEv;
            EVID_CTX.desdeFicha = !!desdeFicha;
            document.getElementById('evidObsInput').value = '';
            quitarArchivoEvidencia();
            cambiarModoEvidencia('archivo');
            document.getElementById('modalEvidenciaBg').classList.add('open');
        }

        function cerrarModalEvidencia() {
            document.getElementById('modalEvidenciaBg').classList.remove('open');
            quitarArchivoEvidencia();
        }

        function cambiarModoEvidencia(modo) {
            EVID_CTX.modo = modo;
            var esArch = (modo === 'archivo');
            document.getElementById('tabEvidArchivo').className = esArch ? 'cal-mtab active' : 'cal-mtab';
            document.getElementById('tabEvidSinArchivo').className = !esArch ? 'cal-mtab active' : 'cal-mtab';
            document.getElementById('evidSecArchivo').style.display = esArch ? 'flex' : 'none';
            document.getElementById('evidSecSinArchivo').style.display = !esArch ? 'block' : 'none';
            document.getElementById('evidObsInput').placeholder = esArch
                ? 'Ej. Comprobante de transferencia adjunto...'
                : 'Ej. Reunión realizada sin documentos pendientes...';
            actualizarBotonEvidencia();
        }

        function actualizarBotonEvidencia() {
            var btn = document.getElementById('btnConfirmarEvidencia');
            var esArch = (EVID_CTX.modo === 'archivo');
            btn.textContent = esArch ? 'Subir y marcar cumplido' : 'Marcar cumplido';
            var habilitado = !esArch || !!EVID_CTX.archivo;
            btn.style.opacity = habilitado ? '1' : '0.45';
            btn.style.pointerEvents = habilitado ? '' : 'none';
        }

        function seleccionarArchivoEvidencia(file) {
            if (!file) return;
            if (file.size > 25 * 1024 * 1024) {
                Swal.fire({ icon: 'warning', title: 'Archivo demasiado grande', text: 'El tamaño máximo permitido es 25 MB.' });
                return;
            }
            if (EVID_CTX.thumbUrl) {
                URL.revokeObjectURL(EVID_CTX.thumbUrl);
                EVID_CTX.thumbUrl = null;
            }
            EVID_CTX.archivo = file;
            document.getElementById('evidPreviewNombre').textContent = file.name || 'captura.png';
            document.getElementById('evidPreviewPeso').textContent = formatBytesEvid(file.size) + ' · Listo para subir';

            var imgEl = document.getElementById('evidThumbImg');
            var icoEl = document.getElementById('evidThumbIcon');
            if (file.type && file.type.indexOf('image/') === 0) {
                EVID_CTX.thumbUrl = URL.createObjectURL(file);
                imgEl.src = EVID_CTX.thumbUrl;
                imgEl.style.display = 'block';
                icoEl.style.display = 'none';
            } else {
                imgEl.style.display = 'none';
                icoEl.style.display = 'inline';
            }

            document.getElementById('evidPreviewBox').classList.add('show');
            actualizarBotonEvidencia();
        }

        function quitarArchivoEvidencia() {
            if (EVID_CTX.thumbUrl) {
                URL.revokeObjectURL(EVID_CTX.thumbUrl);
                EVID_CTX.thumbUrl = null;
            }
            EVID_CTX.archivo = null;
            var inp = document.getElementById('evidFileInput');
            if (inp) inp.value = '';
            var box = document.getElementById('evidPreviewBox');
            if (box) box.classList.remove('show');
            actualizarBotonEvidencia();
        }

        function confirmarMarcarCumplido() {
            if (EVID_CTX.modo === 'archivo' && !EVID_CTX.archivo) return;
            var btn = document.getElementById('btnConfirmarEvidencia');
            btn.style.opacity = '0.5';
            btn.style.pointerEvents = 'none';

            var fd = new FormData();
            fd.append('idEvento', String(EVID_CTX.idEv));
            fd.append('estado', 'CUMPLIDO');
            fd.append('sinArchivo', EVID_CTX.modo === 'sin_archivo' ? '1' : '0');
            fd.append('observacion', (document.getElementById('evidObsInput').value || '').trim());
            if (EVID_CTX.modo === 'archivo' && EVID_CTX.archivo) {
                fd.append('archivo', EVID_CTX.archivo, EVID_CTX.archivo.name || 'evidencia.png');
            }

            fetch('Calendario?op=cambiar_estado_evento', {
                method: 'POST',
                body: fd
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    var idEv = EVID_CTX.idEv;
                    var desdeFicha = EVID_CTX.desdeFicha;
                    cerrarModalEvidencia();
                    CAL_DATA = res.payload || CAL_DATA;
                    renderCalendario();
                    if (desdeFicha) abrirFichaEvento(idEv);
                    else document.getElementById('eventHoverPopover').classList.remove('open');
                    Swal.fire({
                        icon: 'success',
                        title: 'Marcado como cumplido',
                        timer: 1300,
                        showConfirmButton: false
                    });
                } else {
                    actualizarBotonEvidencia();
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo marcar como cumplido.' });
                }
            }).catch(function () {
                actualizarBotonEvidencia();
                Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo completar la operación.' });
            });
        }

        (function initEvidenciaDropAndPaste() {
            var dz = document.getElementById('evidDropZone');
            if (dz) {
                ['dragenter', 'dragover'].forEach(function (ev) {
                    dz.addEventListener(ev, function (e) { e.preventDefault(); e.stopPropagation(); dz.classList.add('dragover'); });
                });
                ['dragleave', 'drop'].forEach(function (ev) {
                    dz.addEventListener(ev, function (e) { e.preventDefault(); e.stopPropagation(); dz.classList.remove('dragover'); });
                });
                dz.addEventListener('drop', function (e) {
                    var f = e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0];
                    if (f) {
                        if (EVID_CTX.modo !== 'archivo') cambiarModoEvidencia('archivo');
                        seleccionarArchivoEvidencia(f);
                    }
                });
            }
            document.addEventListener('paste', function (e) {
                var bg = document.getElementById('modalEvidenciaBg');
                if (!bg || !bg.classList.contains('open')) return;
                var items = e.clipboardData && e.clipboardData.items;
                if (!items) return;
                for (var i = 0; i < items.length; i++) {
                    if (items[i].kind === 'file') {
                        var f = items[i].getAsFile();
                        if (f) {
                            e.preventDefault();
                            if (EVID_CTX.modo !== 'archivo') cambiarModoEvidencia('archivo');
                            seleccionarArchivoEvidencia(f);
                            break;
                        }
                    }
                }
            });
        })();

        function agregarAcuerdoEvento(idEv) {
            var txt = (document.getElementById('txtNuevoAcuerdo').value || '').trim();
            if (!txt) return;
            fetch('Calendario?op=agregar_acuerdo', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({ idEvento: String(idEv), descripcionAcuerdo: txt }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    abrirFichaEvento(idEv);
                }
            });
        }

        function convertirAcuerdoATarea(idAcu, idEv) {
            fetch('Calendario?op=convertir_acuerdo_tarea', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({ idAcuerdo: String(idAcu) }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    abrirFichaEvento(idEv);
                    Swal.fire({ icon: 'success', title: 'Tarea #' + res.idTarea + ' creada', text: 'Vinculada al expediente en el módulo de Tareas.', timer: 1600, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo convertir.' });
                }
            });
        }

        function eliminarEvento(idEv) {
            Swal.fire({
                icon: 'warning', title: '¿Eliminar evento?', showCancelButton: true,
                confirmButtonColor: '#DC2626', confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('Calendario?op=eliminar_evento', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                    body: new URLSearchParams({ idEvento: String(idEv) }).toString()
                }).then(function (res) { return res.json(); }).then(function (d) {
                    if (d && d.success) {
                        CAL_DATA = d.payload || CAL_DATA;
                        cerrarFichaEvento();
                        renderCalendario();
                    }
                });
            });
        }

        /* ===== DRAWER FERIADOS ===== */
        function abrirDrawerFeriados() {
            document.getElementById('ferFecha').value = toIsoDate(new Date());
            renderListaFeriados();
            document.getElementById('drawerFeriadosBg').classList.add('open');
            if (!window._nagerCountriesLoaded) {
                window._nagerCountriesLoaded = true;
                fetch('https://date.nager.at/api/v3/AvailableCountries')
                    .then(function (r) { return r.json(); })
                    .then(function (arr) {
                        if (!Array.isArray(arr) || !arr.length) return;
                        var sel = document.getElementById('impFerPais');
                        if (!sel) return;
                        var cur = sel.value;
                        arr.sort(function (a, b) { return String(a.name).localeCompare(String(b.name)); });
                        sel.innerHTML = arr.map(function (c) {
                            return '<option value="' + escC(c.countryCode + '|' + c.name) + '">' + escC(c.name + ' (' + c.countryCode + ')') + '</option>';
                        }).join('');
                        if (cur) sel.value = cur;
                    })
                    .catch(function () { window._nagerCountriesLoaded = false; });
            }
        }

        function cerrarDrawerFeriados() {
            document.getElementById('drawerFeriadosBg').classList.remove('open');
        }

        function renderListaFeriados() {
            var fp = document.getElementById('filFerPais').value;
            var list = (CAL_DATA.feriados || []).filter(function (f) { return !fp || f.codigoPais === fp; });
            document.getElementById('lblFerCnt').textContent = list.length;
            document.getElementById('listaFeriadosWrap').innerHTML = list.map(function (f) {
                return '<div style="display:flex;justify-content:space-between;align-items:center;padding:8px 10px;background:#F8FAFC;border:1px solid #E2E8F0;border-radius:9px;font-size:12px;">' +
                    '<div><strong>' + escC(f.codigoPais) + ' · ' + escC(f.fechaFmt) + '</strong> — ' + escC(f.nombreFeriado) + '<div style="font-size:10.5px;color:#64748B;">' + escC(f.ambito) + '</div></div>' +
                    '<span role="button" style="color:#DC2626;font-weight:800;cursor:pointer;" onclick="eliminarFeriado(' + f.idFeriado + ')">✕</span>' +
                '</div>';
            }).join('');
        }

        function guardarFeriado() {
            var pVal = document.getElementById('ferPais').value.split('|');
            var fec = document.getElementById('ferFecha').value;
            var nom = (document.getElementById('ferNombre').value || '').trim();
            if (!fec || !nom) { Swal.fire({ icon: 'warning', title: 'Datos incompletos', text: 'Ingresa fecha y nombre del feriado.' }); return; }
            fetch('Calendario?op=guardar_feriado', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({
                    codigoPais: pVal[0], nombrePais: pVal[1], fechaFeriado: fec,
                    nombreFeriado: nom, ambito: document.getElementById('ferAmbito').value
                }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    document.getElementById('ferNombre').value = '';
                    renderListaFeriados();
                    renderCalendario();
                }
            });
        }

        function importarFeriadosPais() {
            var pVal = (document.getElementById('impFerPais').value || 'EC|Ecuador').split('|');
            var anio = parseInt(document.getElementById('impFerAnio').value, 10) || new Date().getFullYear();
            if (anio < 2020 || anio > 2035) {
                Swal.fire({ icon: 'warning', title: 'Año inválido', text: 'Ingresa un año entre 2020 y 2035.' });
                return;
            }
            Swal.fire({ title: 'Importando feriados de ' + pVal[1] + '...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
            fetch('Calendario?op=importar_feriados_pais', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({ codigoPais: pVal[0], nombrePais: pVal[1], anio: String(anio) }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    var fil = document.getElementById('filFerPais');
                    if (fil && !Array.prototype.some.call(fil.options, function (o) { return o.value === pVal[0]; })) {
                        var op = document.createElement('option');
                        op.value = pVal[0]; op.textContent = pVal[1];
                        fil.appendChild(op);
                    }
                    renderListaFeriados();
                    renderCalendario();
                    Swal.fire({
                        icon: 'success',
                        title: 'Feriados importados',
                        text: 'Nuevos: ' + res.insertados + ' · Ya existentes: ' + res.omitidos
                    });
                } else {
                    Swal.fire({ icon: 'error', title: 'No se pudo importar', text: (res && res.error) ? res.error : 'Intenta nuevamente.' });
                }
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo consultar la API de feriados.' });
            });
        }

        function eliminarFeriado(idFer) {
            fetch('Calendario?op=eliminar_feriado', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({ idFeriado: String(idFer) }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    CAL_DATA = res.payload || CAL_DATA;
                    renderListaFeriados();
                    renderCalendario();
                }
            });
        }

        var _calSyncBusy = false;
        function refrescarCalendarioTiempoReal() {
            if (_calSyncBusy || document.hidden) return;
            if (document.querySelector('#modalAgendarBg.open, #modalFichaEvBg.open, #modalEvidenciaBg.open, #drawerFeriadosBg.open')) return;
            _calSyncBusy = true;
            fetch('Calendario?op=listar', { cache: 'no-store' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        CAL_DATA = res;
                        renderCalendario();
                    }
                })
                .catch(function () { })
                .finally(function () { _calSyncBusy = false; });
        }

        document.addEventListener('DOMContentLoaded', function () {
            renderCalendario();
            var qs = new URLSearchParams(window.location.search);
            var asunto = qs.get('asunto') || '';
            var abrir = (qs.get('abrir') || '').toUpperCase();
            var evento = qs.get('evento') || '';
            if (/^\d+$/.test(evento)) {
                if (buscarEvento(Number(evento))) abrirFichaEvento(Number(evento));
                else Swal.fire('Calendario', 'El evento ya no está disponible.', 'info');
            } else if (asunto || abrir) {
                abrirModalAgendar(abrir === 'MEETING' ? 'REUNION' : 'PLAZO', asunto);
                if (window.history && window.history.replaceState) {
                    window.history.replaceState(null, '', window.location.pathname);
                }
            }
            setInterval(refrescarCalendarioTiempoReal, 30000);
            setInterval(function () {
                if (!document.hidden && !document.querySelector('#modalAgendarBg.open, #modalFichaEvBg.open, #modalEvidenciaBg.open')) {
                    if (calVistaActual !== 'MES') renderGrillaPrincipal();
                }
            }, 60000);
            window.addEventListener('focus', refrescarCalendarioTiempoReal);
            document.addEventListener('visibilitychange', function () {
                if (!document.hidden) refrescarCalendarioTiempoReal();
            });
        });
    </script>
</asp:Content>
