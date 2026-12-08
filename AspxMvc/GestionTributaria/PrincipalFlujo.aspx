<%@ Page Language="C#" Title="" AutoEventWireup="true" MasterPageFile="~/Site1.Master" CodeBehind="PrincipalFlujo.aspx.cs" Inherits="AspxMvc.GestionTributaria.PrincipalFlujo" %>
<%@ Register Src="~/GestionTributaria/VentasBaja.ascx" TagPrefix="uc" TagName="VentasBaja" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">

    <style>
        .gestion-popover-actions .quote-approval-action.flow-return-origin {
            order: -1;
            border: 2px solid #d97706 !important;
            background: #fffbeb !important;
            color: #92400e !important;
            font-weight: 800 !important;
        }
        /* Extensión dinámica del layout para Análisis / Flujo */
        body.page-principalflujo .app-shell {
            width: 100% !important;
            max-width: 100% !important;
        }

        body.page-principalflujo .app-workspace {
            display: grid !important;
            grid-template-columns: var(--sidebar-width, 286px) minmax(0, 1fr) !important;
            width: calc(100% - 20px) !important;
            max-width: 100% !important;
            margin: 0 10px !important;
            padding: 10px 0 30px !important;
            gap: 14px !important;
        }

        body.page-principalflujo .app-sidebar {
            width: var(--sidebar-width, 286px) !important;
            min-width: var(--sidebar-width, 286px) !important;
        }

        body.page-principalflujo .app-content,
        body.page-principalflujo .app-main-panel {
            width: 100% !important;
            max-width: 100% !important;
            min-width: 0 !important;
            margin: 0 !important;
            padding: 0 !important;
        }

        /* Contenedor principal alineado con paleta Celeste / Azul Anexo Patrimonial */
        .flujo-page-container {
            width: 100%;
            max-width: 100%;
            margin: 4px 0 25px 0;
            padding: 0;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            color: #0f172a;
            box-sizing: border-box;
        }

        /* Cuando el menú lateral se comprime / colapsa: extensión total de la pantalla */
        body.page-principalflujo.app-sidebar-collapsed .app-workspace,
        body.app-sidebar-collapsed.page-principalflujo .app-workspace {
            grid-template-columns: 72px minmax(0, 1fr) !important;
            width: calc(100% - 16px) !important;
            max-width: 100% !important;
            margin: 0 8px !important;
            gap: 10px !important;
        }

        body.page-principalflujo.app-sidebar-collapsed .app-sidebar,
        body.app-sidebar-collapsed.page-principalflujo .app-sidebar {
            width: 72px !important;
            min-width: 72px !important;
        }

        body.page-principalflujo.app-sidebar-collapsed .app-content,
        body.app-sidebar-collapsed.page-principalflujo .app-content,
        body.page-principalflujo.app-sidebar-collapsed .app-main-panel,
        body.app-sidebar-collapsed.page-principalflujo .app-main-panel {
            width: 100% !important;
            max-width: 100% !important;
            min-width: 0 !important;
            flex: 1 1 auto !important;
            margin: 0 !important;
        }

        /* Encabezado minimalista corporativo luminoso con borde celeste */
        .header-minimalist {
            background-color: #ffffff;
            padding: 18px 24px;
            border-radius: 10px;
            border: 1px solid #cce4f5;
            border-top: 4px solid #0284c7;
            box-shadow: 0 4px 14px rgba(2, 132, 199, 0.05);
            margin-bottom: 16px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            flex-wrap: wrap;
            box-sizing: border-box;
            width: 100%;
        }

        .header-content {
            text-align: left;
        }

        .header-subtitle {
            display: block;
            color: #0284c7;
            font-size: 0.78rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.08em;
            margin-bottom: 4px;
        }

        .main-title {
            color: #075985;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            font-weight: 800;
            font-size: 1.65rem;
            margin: 0;
            letter-spacing: -0.01em;
        }

        .status-badge {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            padding: 4px 12px;
            background-color: #f0f9ff;
            color: #0369a1;
            border-radius: 9999px;
            font-size: 0.76rem;
            font-weight: 600;
            border: 1px solid #bae6fd;
        }
    </style>
    <style>
        .main-container-modern {
            width: 100%;
            max-width: 90%;
            margin: 0 auto;
            padding: 20px;
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 5px 15px rgba(0,0,0,0.05);
        }

        .row-grid {
            display: grid;
            grid-template-columns: 1fr 350px; /* Columna principal y lateral fija */
            gap: 30px;
            margin-bottom: 20px;
        }

        .row-flex {
            display: flex;
            margin-bottom: 20px;
        }

        .form-group {
            margin-bottom: 15px;
        }

        .label-modern {
            display: block;
            font-weight: 600;
            color: #475569;
            font-size: 0.85rem;
            margin-bottom: 5px;
        }

        .input-modern {
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 8px;
            color: #1e293b;
        }

        .section-divider {
            border-bottom: 1px solid #f1f5f9;
            margin: 25px 0;
            position: relative;
        }

            .section-divider span {
                background: #fff;
                padding-right: 15px;
                color: #64748b;
                font-weight: 700;
                text-transform: uppercase;
                font-size: 0.8rem;
            }

        .btn-modern-action {
            background: #f1f5f9;
            padding: 10px 20px;
            border-radius: 8px;
            text-decoration: none;
            color: #475569;
            font-weight: 600;
            display: inline-block;
            transition: 0.3s;
        }

            .btn-modern-action:hover {
                background: #e2e8f0;
            }

        .text-help {
            font-size: 0.75rem;
            color: #94a3b8;
            font-style: italic;
        }

        /* Ajuste para pantallas pequeñas */
        @media (max-width: 900px) {
            .row-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .main-card-service {
            background: #fff;
            border-radius: 15px;
            box-shadow: 0 10px 25px rgba(0,0,0,0.05);
            border: 1px solid #edf2f7;
            overflow: hidden;
            margin-top: 25px;
        }

        .section-header-modern {
            background-color: #4B6D80;
            padding: 12px;
            text-align: center;
        }

            .section-header-modern h3 {
                color: white !important;
                margin: 0;
                font-size: 1.1rem;
                letter-spacing: 1px;
            }

        .service-grid-layout {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 25px;
            padding: 25px;
        }

        .label-modern {
            display: block;
            font-size: 0.8rem;
            font-weight: 700;
            color: #4a5568;
            margin-bottom: 6px;
            text-transform: uppercase;
        }

        .input-modern-full {
            width: 100%;
            padding: 8px 12px;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            outline: none;
        }

        .price-summary-card {
            background: #f8fafc;
            padding: 15px;
            border-radius: 10px;
            margin-top: 20px;
            border-left: 4px solid #4B6D80;
        }

        .price-row {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 8px;
        }

        .total-row {
            border-top: 2px solid #e2e8f0;
            margin-top: 10px;
            padding-top: 10px;
        }

        .total-amount {
            font-size: 1.4rem;
            font-weight: 800;
            color: #1a202c;
        }

        .requirements-panel {
            background: antiquewhite;
            border-radius: 8px;
            margin-top: 15px;
            padding: 10px;
        }

        .req-title {
            text-align: center;
            font-weight: bold;
            background: #17a2b8;
            color: white;
            border-radius: 4px;
            margin-bottom: 10px;
            padding: 5px;
        }

        .flex-row-wrap {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: center;
        }

        .input-modern-small {
            width: 60px;
            border-radius: 4px;
            border: 1px solid #ccc;
            padding: 4px;
        }

        .input-modern-mid {
            border-radius: 4px;
            border: 1px solid #ccc;
            padding: 4px;
        }

        .input-price {
            width: 100px;
            text-align: right;
            border-radius: 6px;
            border: 1px solid #cbd5e0;
            padding: 5px;
        }

        .textarea-style {
            font-family: sans-serif;
            resize: vertical;
        }

        @media (max-width: 850px) {
            .service-grid-layout {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .summary-container-modern {
            margin-top: 30px;
            padding: 20px;
            background: #fdfdfd;
            border-radius: 15px;
        }

        .section-divider-center {
            text-align: center;
            border-bottom: 2px solid #eef2f7;
            line-height: 0.1em;
            margin: 20px 0 30px;
        }

            .section-divider-center span {
                background: #fdfdfd;
                padding: 0 20px;
                color: #4B6D80;
                font-weight: bold;
                text-transform: uppercase;
                letter-spacing: 1.5px;
            }

        .grids-layout {
            display: flex;
            flex-direction: column;
            gap: 20px;
            align-items: center;
        }

        .grid-box {
            width: 100%;
            max-width: 1000px;
            overflow-x: auto;
        }

        .modern-radgrid {
            border: none !important;
            box-shadow: 0 4px 12px rgba(0,0,0,0.05);
            border-radius: 8px;
        }

        /* Estilos de Botones */
        .actions-footer {
            display: flex;
            justify-content: center;
            gap: 15px;
            margin-top: 40px;
            padding: 20px;
            border-top: 1px solid #eee;
        }

        .btn-modern {
            padding: 10px 25px;
            border: none;
            border-radius: 6px;
            font-weight: 600;
            cursor: pointer;
            transition: all 0.3s ease;
        }

        .btn-primary {
            background: #4B6D80;
            color: white;
        }

        .btn-wait {
            background: #cbd5e0;
            color: #2d3748;
        }

        .btn-flow {
            background: #e8f2ff;
            color: #1e527a;
        }

        .btn-update {
            background: #3182ce;
            color: white;
        }

        .btn-cancel {
            background: #e53e3e;
            color: white;
        }

        .btn-modern:hover {
            transform: translateY(-2px);
            box-shadow: 0 4px 8px rgba(0,0,0,0.15);
            filter: brightness(1.1);
        }

        .grid-select {
            padding: 4px;
            border-radius: 4px;
            font-size: 11px;
        }
    </style>
    <style>
        .window-content-wrapper {
            padding: 20px;
            background-color: #ffffff;
        }

        .modal-footer-actions {
            margin-top: 20px;
            text-align: center;
            padding: 15px;
            border-top: 1px solid #eee;
        }

        .grid-textarea-light {
            width: 100%;
            min-width: 200px;
            border: 1px solid #dcdfe6;
            border-radius: 4px;
            padding: 5px;
            font-family: inherit;
            font-size: 12px;
            resize: vertical;
        }

        .checkbox-wrapper {
            text-align: center;
            transform: scale(1.2);
        }

        .select-link {
            color: #3182ce !important;
            font-weight: bold;
            text-decoration: none;
        }

            .select-link:hover {
                text-decoration: underline;
            }

        .id-label-hidden {
            display: none;
        }

    </style>
    <style>
        .password-mask {
            /* Esto pone los puntos pero permite copiar el valor real */
            -webkit-text-security: disc;
            -moz-text-security: disc; /* Soporte limitado, pero útil */
            font-family: monospace;
            user-select: all; /* Facilita que el usuario seleccione todo al hacer clic */
        }

        .password-visible {
            -webkit-text-security: none !important;
        }
    </style>
    <style>
        /* Ocultamos el checkbox */
        .toggle-checkbox {
            display: none;
        }

        /* El Label que actúa como botón */
        .label-trigger {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            margin-top: 5px;
            font-size: 0.85rem;
            color: #2563eb; /* Azul moderno */
            cursor: pointer;
            transition: all 0.2s ease;
            user-select: none;
        }

            .label-trigger:hover {
                color: #1d4ed8;
                text-decoration: underline;
            }

        /* Icono de flecha minimalista con CSS puro */
        .arrow-icon {
            width: 8px;
            height: 8px;
            border-right: 2px solid currentColor;
            border-bottom: 2px solid currentColor;
            transform: rotate(45deg);
            transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1);
            display: inline-block;
            margin-bottom: 3px;
        }

        /* Panel de contenido */
        .content-panel {
            max-height: 0;
            overflow: hidden;
            transition: max-height 0.4s ease-out, opacity 0.3s ease;
            opacity: 0;
            background: #fdfdfd;
            border-left: 3px solid #2563eb;
            margin-top: 5px;
        }

        .inner-content {
            padding: 10px 15px;
            font-size: 0.9rem;
            color: #4b5563;
            line-height: 1.5;
        }

        /* Lógica de apertura */
        .toggle-checkbox:checked ~ .content-panel {
            max-height: 500px; /* Suficiente para el texto */
            opacity: 1;
        }

        .toggle-checkbox:checked ~ .label-trigger .arrow-icon {
            transform: rotate(-135deg); /* Gira la flecha hacia arriba */
            margin-bottom: -2px;
        }

        /* BADGES DE ESTADO MODERNOS */
        .quote-approval-box { display: flex; min-width: 118px; flex-direction: column; gap: 5px; align-items: stretch; }
        .quote-approval-label { color: #9a6505; font-size: 10px; font-weight: 800; letter-spacing: .04em; text-transform: uppercase; }
        .quote-approval-actions { display: flex; gap: 6px; margin-top: 6px; }
        .quote-approval-action { display: inline-flex; align-items: center; justify-content: center; min-height: 28px; border-radius: 6px; padding: 0 10px; color: #fff !important; font-size: 11px; font-weight: 700; text-decoration: none !important; transition: background 0.15s; }
        .quote-approval-action.approve { background: #059669; }
        .quote-approval-action.approve:hover { background: #047857; }
        .quote-approval-action.reject { background: #dc2626; }
        .quote-approval-action.reject:hover { background: #b91c1c; }

        .quote-process-badge,
        .quote-decision-badge {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            min-height: 24px;
            border-radius: 50px;
            padding: 3px 10px;
            font-size: 10px;
            font-weight: 700;
            line-height: 1.2;
            text-align: center;
            letter-spacing: 0.02em;
            text-transform: uppercase;
        }
        .quote-process-badge { border: 1px solid #bfdbfe; background: #eff6ff; color: #1e40af; }
        .quote-decision-badge { border: 1px solid #e2e8f0; background: #f8fafc; color: #475569; }
        .quote-decision-badge.pending { border-color: #fde68a; background: #fffbeb; color: #92400e; }
        .quote-decision-badge.pending::before { content: ''; width: 6px; height: 6px; border-radius: 50%; background: #d97706; display: inline-block; }
        .quote-decision-badge.approved { border-color: #a7f3d0; background: #f0fdf4; color: #065f46; }
        .quote-decision-badge.approved::before { content: ''; width: 6px; height: 6px; border-radius: 50%; background: #059669; display: inline-block; }
        .quote-decision-badge.rejected { border-color: #fecdd3; background: #fff1f2; color: #9f1239; }
        .quote-decision-badge.rejected::before { content: ''; width: 6px; height: 6px; border-radius: 50%; background: #e11d48; display: inline-block; }
        .quote-decision-badge.converted { border-color: #bfdbfe; background: #eff6ff; color: #1e40af; }
        .quote-decision-badge.converted::before { content: ''; width: 6px; height: 6px; border-radius: 50%; background: #2563eb; display: inline-block; }

        /* ==========================================================================
           SISTEMA DE DISEÑO BANDEJA DE ANÁLISIS - ESTÉTICA ANEXO PATRIMONIAL
           ========================================================================== */

        /* Barra de etapas / Workflow Tracker - Idéntica a Anexo Patrimonial */
        .patrimonial-workflow-tracker {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            background: #ffffff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            padding: 10px 14px;
            margin-bottom: 18px;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.03);
            overflow-x: auto;
        }
        .patrimonial-workflow-pill {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 6px 12px;
            border-radius: 6px;
            font-size: 0.81rem;
            font-weight: 600;
            color: #64748b;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            white-space: nowrap;
        }
        .patrimonial-workflow-pill.is-active {
            background: #e0f2fe;
            color: #0284c7;
            border-color: #38bdf8;
            font-weight: 750;
        }
        .patrimonial-workflow-pill.is-completed {
            background: #dcfce7;
            color: #15803d;
            border-color: #86efac;
            font-weight: 700;
        }

        /* Tarjetas de Secciones estilo Luminoso / Celeste */
        .patrimonial-card {
            background: #ffffff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            box-shadow: 0 3px 10px rgba(2, 132, 199, 0.04);
            margin-bottom: 20px;
        }
        .patrimonial-card-header {
            background: linear-gradient(135deg, #e8f4fc 0%, #f4faff 100%);
            color: #075985;
            padding: 12px 18px;
            border-radius: 7px 7px 0 0;
            border-bottom: 1px solid #cce4f5;
            border-left: 4px solid #0284c7;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            flex-wrap: wrap;
        }
        .patrimonial-card-header--primary {
            background: linear-gradient(135deg, #e0f2fe 0%, #f0f9ff 100%);
            border-bottom: 1px solid #bae6fd;
            border-left: 4px solid #0284c7;
        }
        .patrimonial-card-title {
            font-size: 0.95rem;
            font-weight: 700;
            color: #075985;
            margin: 0;
            display: flex;
            align-items: center;
            gap: 8px;
            letter-spacing: 0.1px;
        }
        .patrimonial-icon-badge {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 26px;
            height: 26px;
            border-radius: 6px;
            background: #dbeafe;
            color: #0284c7;
            border: 1px solid #bfdbfe;
            flex-shrink: 0;
        }
        .patrimonial-icon-badge svg {
            width: 15px;
            height: 15px;
            stroke: currentColor;
            fill: none;
            stroke-width: 2;
            stroke-linecap: round;
            stroke-linejoin: round;
        }

        /* Botones Corporativos Celeste / Azul idénticos a Anexo Patrimonial */
        #RadAjaxPanel1 .btn-action-primary,
        .btn-action-primary,
        input[type="submit"].btn-action-primary,
        input[type="button"].btn-action-primary {
            background: #0284c7 !important;
            color: #ffffff !important;
            border: 1px solid #0369a1 !important;
            border-radius: 6px !important;
            padding: 6px 16px !important;
            font-weight: 600 !important;
            font-size: 0.85rem !important;
            cursor: pointer !important;
            transition: all 0.16s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            text-decoration: none !important;
            min-height: 32px !important;
            height: 32px !important;
            box-shadow: 0 1px 3px rgba(2, 132, 199, 0.2) !important;
            line-height: normal !important;
        }
        #RadAjaxPanel1 .btn-action-primary:hover:not(:disabled),
        .btn-action-primary:hover:not(:disabled),
        input[type="submit"].btn-action-primary:hover:not(:disabled) {
            background: #0369a1 !important;
            border-color: #075985 !important;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.28) !important;
            color: #ffffff !important;
        }

        #RadAjaxPanel1 .btn-action-secondary,
        .btn-action-secondary,
        input[type="submit"].btn-action-secondary,
        input[type="button"].btn-action-secondary,
        a.btn-action-secondary {
            background: #ffffff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            padding: 6px 14px !important;
            font-weight: 600 !important;
            font-size: 0.84rem !important;
            cursor: pointer !important;
            transition: all 0.16s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            text-decoration: none !important;
            min-height: 32px !important;
            height: 32px !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            white-space: nowrap !important;
            line-height: normal !important;
        }
        #RadAjaxPanel1 .btn-action-secondary:hover,
        .btn-action-secondary:hover,
        input[type="button"].btn-action-secondary:hover,
        a.btn-action-secondary:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.12) !important;
        }

        /* Botones de acción dentro de la tabla (Ver especificaciones, Devolver) */
        #RadAjaxPanel1 .btn-specs-trigger,
        a.btn-specs-trigger,
        .btn-specs-trigger {
            background: #ffffff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            padding: 5px 12px !important;
            font-weight: 600 !important;
            font-size: 11.5px !important;
            cursor: pointer !important;
            transition: all 0.15s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            text-decoration: none !important;
            min-height: 28px !important;
            height: 28px !important;
            line-height: 1 !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            white-space: nowrap !important;
            width: auto !important;
        }
        #RadAjaxPanel1 .btn-specs-trigger:hover,
        a.btn-specs-trigger:hover,
        .btn-specs-trigger:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.12) !important;
        }
        .btn-specs-trigger svg {
            width: 12px !important;
            height: 12px !important;
            fill: #0284c7 !important;
            flex-shrink: 0 !important;
        }

        #RadAjaxPanel1 .btn-popover-trigger,
        a.btn-popover-trigger,
        .btn-popover-trigger {
            background: #ffffff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            padding: 5px 12px !important;
            font-weight: 600 !important;
            font-size: 11.5px !important;
            cursor: pointer !important;
            transition: all 0.15s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            text-decoration: none !important;
            min-height: 28px !important;
            height: 28px !important;
            line-height: 1 !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            white-space: nowrap !important;
            width: auto !important;
        }
        #RadAjaxPanel1 .btn-popover-trigger:hover,
        a.btn-popover-trigger:hover,
        .btn-popover-trigger:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.12) !important;
        }
        .btn-popover-trigger svg {
            width: 12px !important;
            height: 12px !important;
            fill: #0284c7 !important;
            flex-shrink: 0 !important;
        }

        #RadAjaxPanel1 a.btn-claves-trigger,
        a.btn-claves-trigger,
        .btn-claves-trigger {
            display: inline-flex !important;
            align-items: center !important;
            gap: 5px !important;
            padding: 3px 9px !important;
            font-size: 11px !important;
            font-weight: 600 !important;
            color: #0369a1 !important;
            background: #ffffff !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            text-decoration: none !important;
            white-space: nowrap !important;
            min-height: 24px !important;
            height: 24px !important;
            line-height: 1 !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            transition: all 0.15s ease !important;
            margin-top: 3px !important;
        }
        #RadAjaxPanel1 a.btn-claves-trigger:hover,
        a.btn-claves-trigger:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
            box-shadow: 0 2px 5px rgba(2, 132, 199, 0.12) !important;
        }
        .btn-claves-trigger svg,
        .btn-claves-trigger span {
            pointer-events: none !important;
        }

        /* Selects estilizados dentro de la tabla */
        #RadAjaxPanel1 select.flow-control-select,
        select.flow-control-select {
            height: 28px !important;
            min-height: 28px !important;
            max-height: 28px !important;
            padding: 2px 4px !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            background-color: #ffffff !important;
            font-size: 11px !important;
            font-weight: 600 !important;
            color: #0369a1 !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.04) !important;
            outline: none !important;
            transition: border-color 0.15s ease !important;
            min-width: 0 !important;
            width: 100% !important;
            max-width: 100% !important;
            cursor: pointer !important;
            line-height: normal !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 select.flow-control-select:focus,
        #RadAjaxPanel1 select.flow-control-select:hover,
        select.flow-control-select:focus,
        select.flow-control-select:hover {
            border-color: #0284c7 !important;
            background-color: #f0f9ff !important;
        }
        #RadAjaxPanel1 select.flow-assignment-select,
        select.flow-assignment-select {
            min-width: 0 !important;
            width: 100% !important;
            max-width: 100% !important;
            box-sizing: border-box !important;
        }

        /* Tabla estilizada idéntica a Anexo Patrimonial */
        #RadAjaxPanel1 .flow-grid-shell,
        .flow-grid-shell {
            width: 100% !important;
            overflow-x: auto !important;
            overflow-y: visible !important;
            -webkit-overflow-scrolling: touch !important;
            display: block !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid,
        .flow-grid-shell .modern-radgrid,
        .modern-radgrid {
            overflow: visible !important;
            width: 100% !important;
            min-width: 100% !important;
            border-collapse: separate !important;
            border-spacing: 0 !important;
            border: none !important;
            background: #ffffff !important;
            table-layout: fixed !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 .modern-radgrid .rgMasterTable,
        .flow-grid-shell table.rgMasterTable,
        .modern-radgrid table.rgMasterTable,
        table.rgMasterTable {
            width: 100% !important;
            min-width: 100% !important;
            table-layout: fixed !important;
            box-sizing: border-box !important;
        }
        .modern-radgrid td a[id*="tramiteCol"],
        .modern-radgrid td:last-child a {
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            background: #ffffff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            padding: 3px 6px !important;
            font-size: 10.5px !important;
            font-weight: 600 !important;
            text-decoration: none !important;
            transition: all 0.15s ease !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            white-space: nowrap !important;
            min-height: 25px !important;
            height: 25px !important;
            box-sizing: border-box !important;
        }
        .modern-radgrid td a[id*="tramiteCol"]:hover,
        .modern-radgrid td:last-child a:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.12) !important;
        }
        #RadAjaxPanel1 .modern-radgrid .rgHeader {
            background-color: #f0f7fc !important;
            color: #0369a1 !important;
            font-size: 10px !important;
            font-weight: 700 !important;
            text-transform: uppercase !important;
            letter-spacing: 0.02em !important;
            padding: 7px 5px !important;
            border-bottom: 2px solid #bae6fd !important;
            border-top: none !important;
            border-left: none !important;
            border-right: none !important;
            white-space: nowrap !important;
            text-align: left !important;
            overflow: hidden !important;
            text-overflow: ellipsis !important;
        }
        #RadAjaxPanel1 .modern-radgrid .rgRow td,
        #RadAjaxPanel1 .modern-radgrid .rgAltRow td {
            padding: 5px 6px !important;
            vertical-align: middle !important;
            border-bottom: 1px solid #eef2f6 !important;
            border-top: none !important;
            border-left: none !important;
            border-right: none !important;
            font-size: 11px !important;
            color: #1e293b !important;
            word-break: break-word !important;
            overflow-wrap: break-word !important;
        }
        #RadAjaxPanel1 .modern-radgrid .rgRow:hover td,
        #RadAjaxPanel1 .modern-radgrid .rgAltRow:hover td {
            background-color: #f8fafc !important;
        }

        .value-priority-badge {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            min-width: 58px;
            padding: 4px 8px;
            border-radius: 999px;
            font-size: 10px;
            font-weight: 800;
            line-height: 1;
        }

        .value-priority-bajo { background: #dcfce7; color: #15803d; }
        .value-priority-medio { background: #fef3c7; color: #a16207; }
        .value-priority-alto { background: #fee2e2; color: #b91c1c; }
        .value-priority-critico { background: #f3e8ff; color: #7e22ce; }
        .value-priority-amount { display: block; margin-top: 3px; color: #64748b; font-size: 9px; font-weight: 700; white-space: nowrap; }
        #RadAjaxPanel1 .modern-radgrid .value-priority-row td:first-child { border-left: 4px solid transparent !important; }
        #RadAjaxPanel1 .modern-radgrid .value-priority-row-bajo td:first-child { border-left-color: #22c55e !important; }
        #RadAjaxPanel1 .modern-radgrid .value-priority-row-medio td:first-child { border-left-color: #eab308 !important; }
        #RadAjaxPanel1 .modern-radgrid .value-priority-row-alto td:first-child { border-left-color: #ef4444 !important; }
        #RadAjaxPanel1 .modern-radgrid .value-priority-row-critico td:first-child { border-left-color: #8b5cf6 !important; }

        /* Enlaces dentro de celdas */
        .flujo-cliente-cell {
            display: flex;
            flex-direction: column;
            gap: 4px;
            align-items: flex-start;
        }
        .flujo-cliente-name {
            font-size: 12px;
            font-weight: 600;
            color: #0f172a;
            line-height: 1.3;
        }
        .flujo-servicio-cell {
            display: flex;
            flex-direction: column;
            gap: 3px;
            align-items: flex-start;
        }
        .flujo-servicio-link {
            font-size: 12px;
            font-weight: 700;
            color: #0284c7 !important;
            text-decoration: none !important;
        }
        .flujo-servicio-link:hover {
            text-decoration: underline !important;
            color: #0369a1 !important;
        }
        .analysis-lock-status {
            display: inline-block;
            font-size: 10.5px;
            font-weight: 600;
            color: #d97706;
            margin-top: 1px;
        }
        .analysis-lock-release {
            display: inline-block;
            margin-left: 6px;
            font-size: 10.5px;
            font-weight: 600;
            color: #0284c7 !important;
            text-decoration: none !important;
        }
        .analysis-lock-release:hover {
            text-decoration: underline !important;
        }
        .specs-action-wrap {
            margin-top: 2px;
        }

        /* Guía de estados estilo Anexo */
        .analysis-state-guide {
            margin: 0 0 16px;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            background: #ffffff;
            color: #334155;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.02);
            overflow: hidden;
        }
        .analysis-state-guide summary {
            cursor: pointer;
            list-style: none;
            padding: 10px 16px;
            font-size: 12px;
            font-weight: 700;
            color: #0369a1;
            background: #f0f7fc;
            display: flex;
            align-items: center;
            gap: 8px;
            border-bottom: 1px solid transparent;
        }
        .analysis-state-guide summary::-webkit-details-marker { display: none; }
        .analysis-state-guide summary::before {
            content: "";
            display: inline-block;
            width: 15px;
            height: 15px;
            background: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' fill='none' viewBox='0 0 24 24' stroke='%230284c7'%3E%3Cpath stroke-linecap='round' stroke-linejoin='round' stroke-width='2' d='M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z'%3E%3C/path%3E%3C/svg%3E") no-repeat center;
            background-size: contain;
        }
        .analysis-state-guide[open] summary {
            border-bottom: 1px solid #bae6fd;
        }
        .analysis-state-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
            gap: 8px 12px;
            padding: 12px 16px 8px;
            font-size: 11px;
            line-height: 1.4;
        }
        .analysis-state-grid span {
            background: #f8fafc;
            padding: 6px 10px;
            border-radius: 6px;
            border: 1px solid #e2e8f0;
        }
        .analysis-state-grid strong {
            color: #0369a1;
        }
        .analysis-state-note {
            margin: 0;
            padding: 4px 16px 10px;
            color: #64748b;
            font-size: 11px;
        }

        /* Popover Devolución / Observación flotante */
        .gestion-popover-container {
            position: relative;
            display: inline-block;
        }
        .gestion-popover-card {
            position: fixed;
            z-index: 999999;
            width: 320px;
            background: #ffffff;
            border: 1.5px solid #bae6fd;
            border-radius: 10px;
            box-shadow: 0 16px 36px -4px rgba(2, 132, 199, 0.22), 0 8px 16px -4px rgba(0, 0, 0, 0.08);
            padding: 14px;
            text-align: left;
            box-sizing: border-box;
        }
        .gestion-popover-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 10px;
            padding-bottom: 8px;
            border-bottom: 1px solid #e0f2fe;
            font-size: 12px;
            font-weight: 700;
            color: #0369a1;
        }
        .popover-header-title {
            display: flex;
            align-items: center;
            gap: 6px;
        }
        .popover-input-label {
            display: block;
            font-size: 10.5px;
            font-weight: 700;
            color: #475569;
            margin-bottom: 5px;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .management-response-input {
            display: block;
            box-sizing: border-box;
            width: 100%;
            padding: 8px 10px;
            border: 1px solid #bae6fd;
            border-radius: 6px;
            background: #ffffff;
            font-size: 12px;
            color: #1e293b;
            font-family: inherit;
            resize: vertical;
            min-height: 64px;
            margin-bottom: 10px;
            transition: all 0.15s ease;
        }
        .management-response-input:focus {
            outline: none;
            border-color: #0284c7;
            box-shadow: 0 0 0 3px rgba(2, 132, 199, 0.15);
            background: #fdfdfd;
        }
        .flow-commercial-target { margin: 0 0 10px; padding: 9px; border: 1px solid #dbeafe; border-radius: 7px; background: #f8fbff; }
        .flow-commercial-target .flow-control-select { width: 100%; min-height: 34px; }
        .quote-approval-actions {
            display: flex;
            gap: 8px;
            margin-bottom: 6px;
        }
        .quote-approval-action.reject {
            flex: 1;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 6px 10px;
            font-size: 11px;
            font-weight: 600;
            color: #c2410c !important;
            background: #fff7ed !important;
            border: 1px solid #fed7aa !important;
            border-radius: 6px;
            text-decoration: none !important;
            transition: all 0.15s ease;
        }
        .quote-approval-action.reject:hover {
            background: #ffedd5 !important;
            border-color: #fdba74 !important;
            color: #9a3412 !important;
        }
        .management-return-action {
            display: flex;
            width: 100%;
            justify-content: center;
            align-items: center;
            padding: 7px 12px;
            font-size: 11.5px;
            font-weight: 700;
            background: #f0fdf4 !important;
            color: #15803d !important;
            border: 1px solid #bbf7d0 !important;
            border-radius: 6px;
            text-decoration: none !important;
            transition: all 0.15s ease;
            box-sizing: border-box;
        }
        .management-return-action:hover {
            background: #dcfce7 !important;
            border-color: #86efac !important;
            color: #166534 !important;
        }
        a.gestion-popover-close {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 22px;
            height: 22px;
            border-radius: 4px;
            background: transparent !important;
            border: none !important;
            color: #94a3b8 !important;
            font-size: 16px !important;
            line-height: 1 !important;
            cursor: pointer !important;
            text-decoration: none !important;
            padding: 0 !important;
            transition: all 0.15s ease;
        }
        a.gestion-popover-close:hover {
            color: #ef4444 !important;
            background: #fee2e2 !important;
        }
        .management-return-note {
            max-width: 100%;
            margin: 10px auto 16px;
            border: 1px solid #bae6fd;
            border-left: 4px solid #0284c7;
            border-radius: 8px;
            padding: 10px 14px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: 12px;
            line-height: 1.45;
        }
        .management-request {
            min-width: 0;
            width: 100%;
            white-space: normal;
            color: #334e68;
            font-size: 11px;
            line-height: 1.35;
            box-sizing: border-box;
        }
        .management-request-date {
            display: block;
            margin-top: 3px;
            color: #7a8da3;
            font-size: 10px;
            font-weight: 700;
        }

        /* Modal Especificaciones */
        .flujo-modal-overlay {
            position: fixed;
            top: 0;
            left: 0;
            right: 0;
            bottom: 0;
            background: rgba(15, 23, 42, 0.45);
            backdrop-filter: blur(2px);
            z-index: 99999;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 20px;
            box-sizing: border-box;
        }
        .flujo-modal-dialog {
            background: #ffffff;
            border-radius: 10px;
            max-width: 650px;
            width: 100%;
            box-shadow: 0 20px 25px -5px rgba(2, 132, 199, 0.15), 0 10px 10px -5px rgba(0, 0, 0, 0.04);
            border: 1px solid #cce4f5;
            overflow: hidden;
            display: flex;
            flex-direction: column;
            max-height: 85vh;
        }
        .flujo-modal-header {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            padding: 14px 20px;
            background: linear-gradient(135deg, #e0f2fe 0%, #f0f9ff 100%);
            border-bottom: 1px solid #bae6fd;
            border-left: 4px solid #0284c7;
        }
        .flujo-modal-badge {
            display: inline-block;
            font-size: 10px;
            font-weight: 800;
            color: #0284c7;
            background: #dbeafe;
            padding: 2px 8px;
            border-radius: 4px;
            margin-bottom: 4px;
            letter-spacing: 0.03em;
            border: 1px solid #bfdbfe;
        }
        .flujo-modal-title {
            margin: 0;
            font-size: 1.15rem;
            font-weight: 800;
            color: #075985;
        }
        .flujo-modal-subtitle {
            font-size: 12px;
            color: #0369a1;
            margin-top: 3px;
            font-weight: 600;
        }
        button.flujo-modal-close,
        button.gestion-popover-close {
            background: none !important;
            border: none !important;
            font-size: 20px !important;
            line-height: 1 !important;
            color: #64748b !important;
            cursor: pointer !important;
            padding: 0 4px !important;
            min-height: auto !important;
            height: auto !important;
            box-shadow: none !important;
            width: auto !important;
        }
        button.flujo-modal-close:hover,
        button.gestion-popover-close:hover {
            color: #0284c7 !important;
        }
        .flujo-modal-body {
            padding: 18px 20px;
            overflow-y: auto;
            flex: 1;
        }
        .flujo-specs-content {
            background: #f8fafc;
            border: 1px solid #cce4f5;
            border-radius: 6px;
            padding: 14px;
            font-size: 12.5px;
            line-height: 1.55;
            color: #334155;
            white-space: pre-wrap;
            word-break: break-word;
        }
        .spec-detail-block { margin-bottom: 12px; padding: 11px 12px; border-left: 3px solid #0284c7; border-radius: 6px; background: #eef7fd; }
        .spec-detail-block strong { display: block; margin-bottom: 5px; color: #075985; font-size: 10.5px; text-transform: uppercase; }
        .spec-detail-block p { margin: 0; white-space: pre-wrap; }
        .flujo-modal-footer {
            padding: 12px 20px;
            background: #f8fafc;
            border-top: 1px solid #cce4f5;
            display: flex;
            align-items: center;
            justify-content: flex-end;
            gap: 8px;
            text-align: right;
        }

        /* Modal Credenciales (RadWindow3) */
        .claves-modal-wrapper {
            background: #ffffff;
            font-family: inherit;
        }
        .inst-badge {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 50px;
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 0.03em;
            text-transform: uppercase;
        }
        .inst-sri { background: #dbeafe; color: #1e40af; border: 1px solid #bfdbfe; }
        .inst-municipio { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        .inst-iess { background: #d1fae5; color: #065f46; border: 1px solid #a7f3d0; }
        .inst-supercias { background: #f3e8ff; color: #6b21a8; border: 1px solid #e9d5ff; }
        .inst-default { background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; }

        .cred-user-box {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            font-family: ui-monospace, monospace;
            font-size: 12px;
            font-weight: 600;
            color: #1e293b;
        }
        .cred-pass-box {
            display: inline-flex;
            align-items: center;
            gap: 8px;
        }
        .cred-pass-box .password-text {
            font-family: ui-monospace, monospace;
            font-size: 13px;
            font-weight: 600;
            color: #0f172a;
            min-width: 70px;
        }

        /* Resets para botones de Credenciales Modal (RadWindow3) */
        .btn-action-icon,
        .btn-copy-mini,
        .btn-pass-toggle,
        .btn-copy-cred,
        button.btn-copy-mini,
        button.btn-pass-toggle,
        button.btn-copy-cred {
            min-height: 26px !important;
            height: 26px !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            padding: 2px 8px !important;
            font-size: 11px !important;
            line-height: 1 !important;
            border-radius: 6px !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            text-decoration: none !important;
            transition: all 0.15s ease !important;
        }
        .btn-action-icon,
        .btn-copy-mini {
            background: #ffffff !important;
            border: 1px solid #bae6fd !important;
            color: #0369a1 !important;
            width: 26px !important;
            min-width: 26px !important;
            padding: 0 !important;
        }
        .btn-action-icon:hover,
        .btn-copy-mini:hover {
            color: #0284c7 !important;
            background: #f0f9ff !important;
            border-color: #7dd3fc !important;
        }
        .btn-pass-toggle {
            background: #ffffff !important;
            border: 1px solid #bae6fd !important;
            color: #0369a1 !important;
            width: 26px !important;
            min-width: 26px !important;
            padding: 0 !important;
        }
        .btn-copy-cred {
            background: #ffffff !important;
            border: 1px solid #bae6fd !important;
            color: #0369a1 !important;
            gap: 4px !important;
            padding: 3px 10px !important;
            font-weight: 600 !important;
            width: auto !important;
        }
        .btn-copy-cred:hover,
        .btn-pass-toggle:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
        }
        .btn-copy-cred.copied {
            background: #e8f2ff !important;
            border-color: #b7d3f2 !important;
            color: #1e527a !important;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <style type="text/css">
        /* Reglas prioritarias para garantizar la estética de Anexo Patrimonial */
        .patrimonial-card {
            overflow: visible !important;
        }
        #RadAjaxPanel1 .flow-grid-shell,
        .flow-grid-shell {
            width: 100% !important;
            overflow-x: auto !important;
            overflow-y: visible !important;
            -webkit-overflow-scrolling: touch !important;
            display: block !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid,
        .flow-grid-shell .modern-radgrid,
        .modern-radgrid {
            overflow: visible !important;
            width: 100% !important;
            min-width: 100% !important;
            border-collapse: separate !important;
            border-spacing: 0 !important;
            border: none !important;
            background: #ffffff !important;
            table-layout: fixed !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 .modern-radgrid .rgMasterTable,
        .flow-grid-shell table.rgMasterTable,
        .modern-radgrid table.rgMasterTable,
        table.rgMasterTable {
            width: 100% !important;
            min-width: 100% !important;
            table-layout: fixed !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 a.btn-action-secondary,
        #RadAjaxPanel1 .btn-specs-trigger,
        #RadAjaxPanel1 .btn-popover-trigger,
        a.btn-action-secondary,
        .btn-specs-trigger,
        .btn-popover-trigger {
            background: #ffffff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            padding: 3px 6px !important;
            font-weight: 600 !important;
            font-size: 10.5px !important;
            cursor: pointer !important;
            transition: all 0.15s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 4px !important;
            text-decoration: none !important;
            min-height: 25px !important;
            height: 25px !important;
            line-height: 1 !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            white-space: nowrap !important;
            max-width: 100% !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 a.btn-action-secondary:hover,
        #RadAjaxPanel1 .btn-specs-trigger:hover,
        #RadAjaxPanel1 .btn-popover-trigger:hover,
        a.btn-action-secondary:hover,
        .btn-specs-trigger:hover,
        .btn-popover-trigger:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.12) !important;
        }
        .btn-specs-trigger svg,
        .btn-popover-trigger svg {
            width: 12px !important;
            height: 12px !important;
            fill: #0284c7 !important;
            flex-shrink: 0 !important;
        }
        #RadAjaxPanel1 a.btn-claves-trigger,
        a.btn-claves-trigger,
        .btn-claves-trigger {
            background: #ffffff !important;
            color: #0369a1 !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            padding: 2px 6px !important;
            font-size: 10.5px !important;
            font-weight: 600 !important;
            display: inline-flex !important;
            align-items: center !important;
            gap: 4px !important;
            text-decoration: none !important;
            min-height: 22px !important;
            height: 22px !important;
            line-height: 1 !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.05) !important;
            margin-top: 2px !important;
            transition: all 0.15s ease !important;
            cursor: pointer !important;
            white-space: nowrap !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 a.btn-claves-trigger:hover,
        a.btn-claves-trigger:hover {
            background: #f0f9ff !important;
            color: #0284c7 !important;
            border-color: #7dd3fc !important;
            box-shadow: 0 2px 5px rgba(2, 132, 199, 0.12) !important;
        }
        #RadAjaxPanel1 a.btn-claves-trigger *,
        a.btn-claves-trigger *,
        .btn-claves-trigger *,
        #RadAjaxPanel1 a.flujo-telefono-link *,
        a.flujo-telefono-link *,
        .flujo-telefono-link * {
            pointer-events: none !important;
        }
        #RadAjaxPanel1 select.flow-control-select,
        select.flow-control-select {
            height: 28px !important;
            min-height: 28px !important;
            max-height: 28px !important;
            padding: 2px 4px !important;
            border: 1px solid #bae6fd !important;
            border-radius: 6px !important;
            background-color: #ffffff !important;
            font-size: 11px !important;
            font-weight: 600 !important;
            color: #0369a1 !important;
            box-shadow: 0 1px 2px rgba(2, 132, 199, 0.04) !important;
            outline: none !important;
            transition: border-color 0.15s ease !important;
            min-width: 0 !important;
            width: 100% !important;
            max-width: 100% !important;
            cursor: pointer !important;
            line-height: normal !important;
            box-sizing: border-box !important;
        }
        #RadAjaxPanel1 select.flow-control-select:focus,
        #RadAjaxPanel1 select.flow-control-select:hover,
        select.flow-control-select:focus,
        select.flow-control-select:hover {
            border-color: #0284c7 !important;
            background-color: #f0f9ff !important;
        }
        #RadAjaxPanel1 select.flow-assignment-select,
        select.flow-assignment-select {
            min-width: 0 !important;
            width: 100% !important;
            max-width: 100% !important;
            box-sizing: border-box !important;
        }
        a.gestion-popover-close {
            background: transparent !important;
            border: none !important;
            color: #64748b !important;
            font-size: 18px !important;
            line-height: 1 !important;
            cursor: pointer !important;
            padding: 0 4px !important;
            min-height: auto !important;
            height: auto !important;
            box-shadow: none !important;
            text-decoration: none !important;
        }
        a.gestion-popover-close:hover {
            color: #ef4444 !important;
            background: transparent !important;
        }
        .RadWindow_Bootstrap,
        .RadWindow_Default {
            border-radius: 8px !important;
            box-shadow: 0 10px 25px -5px rgba(2, 132, 199, 0.15), 0 8px 10px -6px rgba(0, 0, 0, 0.05) !important;
            border: 1px solid #bae6fd !important;
        }
        .RadWindow_Bootstrap .rwTitleRow,
        .RadWindow_Default .rwTitleRow {
            background: #f0f7fc !important;
            border-bottom: 2px solid #bae6fd !important;
        }
        .RadWindow_Bootstrap .rwTitlebar,
        .RadWindow_Default .rwTitlebar {
            color: #0369a1 !important;
            font-weight: 700 !important;
        }
        .claves-table .rgHeader,
        .claves-table th {
            background-color: #f0f7fc !important;
            color: #0369a1 !important;
            font-size: 11px !important;
            font-weight: 700 !important;
            text-transform: uppercase !important;
            letter-spacing: 0.03em !important;
            padding: 9px 12px !important;
            border-bottom: 2px solid #bae6fd !important;
        }
        .claves-table .rgRow td,
        .claves-table .rgAltRow td {
            padding: 8px 12px !important;
            font-size: 12px !important;
            border-bottom: 1px solid #eef2f6 !important;
        }

        /* Ancho compacto compartido por las bandejas de Análisis y gestiones devueltas. */
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid,
        .flow-grid-shell .modern-radgrid {
            width: 100% !important;
            min-width: 1240px !important;
            max-width: none !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid .rgMasterTable,
        .flow-grid-shell .modern-radgrid .rgMasterTable {
            width: 100% !important;
            min-width: 1240px !important;
            max-width: none !important;
            table-layout: fixed !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid.analysis-grid,
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid.analysis-grid .rgMasterTable {
            min-width: 1160px !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid.management-grid,
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid.management-grid .rgMasterTable {
            min-width: 1040px !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid .rgHeader,
        .flow-grid-shell .modern-radgrid .rgHeader {
            height: auto !important;
            padding: 6px 4px !important;
            vertical-align: middle !important;
            white-space: normal !important;
            line-height: 1.15 !important;
            overflow: visible !important;
            overflow-wrap: anywhere !important;
            text-overflow: clip !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid .rgRow,
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid .rgAltRow,
        .flow-grid-shell .modern-radgrid .rgRow,
        .flow-grid-shell .modern-radgrid .rgAltRow {
            height: auto !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid .rgRow td,
        #RadAjaxPanel1 .flow-grid-shell .modern-radgrid .rgAltRow td,
        .flow-grid-shell .modern-radgrid .rgRow td,
        .flow-grid-shell .modern-radgrid .rgAltRow td {
            height: auto !important;
            padding: 5px 4px !important;
            vertical-align: middle !important;
            white-space: normal !important;
            line-height: 1.2 !important;
            overflow-wrap: anywhere !important;
            word-break: normal !important;
        }
        .flow-grid-shell .modern-radgrid .rgRow td > *,
        .flow-grid-shell .modern-radgrid .rgAltRow td > * {
            max-width: 100% !important;
            box-sizing: border-box !important;
        }
        .flow-detail-cell,
        .management-request,
        .flujo-cliente-name,
        .flujo-servicio-link {
            min-width: 0 !important;
            width: 100% !important;
            white-space: pre-wrap !important;
            overflow-wrap: anywhere !important;
            word-break: normal !important;
        }
        .management-request-date {
            position: static !important;
            clear: both !important;
            display: block !important;
            margin-top: 5px !important;
            white-space: nowrap !important;
            line-height: 1.25 !important;
        }
        .flow-grid-shell .quote-process-badge,
        .flow-grid-shell .quote-decision-badge {
            max-width: 100% !important;
            min-width: 0 !important;
            white-space: normal !important;
            overflow-wrap: anywhere !important;
        }
        .flow-grid-shell .gestion-popover-container,
        .flow-grid-shell .specs-action-wrap,
        .flow-grid-shell select.flow-control-select {
            min-width: 0 !important;
            width: 100% !important;
            max-width: 100% !important;
        }
        .flow-grid-shell .btn-specs-trigger,
        .flow-grid-shell .btn-popover-trigger,
        .flow-grid-shell .btn-claves-trigger,
        .flow-grid-shell .btn-solicitud-trigger {
            max-width: 100% !important;
        }
        #RadAjaxPanel1 .flow-grid-shell .btn-specs-trigger,
        #RadAjaxPanel1 .flow-grid-shell .btn-popover-trigger,
        #RadAjaxPanel1 .flow-grid-shell .btn-claves-trigger,
        #RadAjaxPanel1 .flow-grid-shell .btn-solicitud-trigger {
            gap: 4px !important;
            padding: 3px 6px !important;
            font-size: 10px !important;
            line-height: 1.15 !important;
            white-space: normal !important;
        }
        .flow-grid-shell .value-priority-badge { min-width: 50px; padding: 3px 5px; font-size: 9px; }
        .btn-solicitud-trigger { min-width: 0 !important; padding: 3px 6px !important; font-size: 10px !important; }
        .solicitud-modal-meta { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; margin-bottom: 14px; }
        .solicitud-modal-meta > div { padding: 10px 12px; border: 1px solid #dbeafe; border-radius: 8px; background: #f8fbff; }
        .solicitud-modal-meta span { display: block; margin-bottom: 3px; color: #64748b; font-size: 9px; font-weight: 800; text-transform: uppercase; letter-spacing: .04em; }
        .solicitud-modal-meta strong { color: #173f68; font-size: 12px; }
        .solicitud-modal-message { min-height: 110px; padding: 16px; border: 1px solid #bae6fd; border-left: 4px solid #0284c7; border-radius: 9px; background: #f0f9ff; color: #173f68; font-size: 13px; line-height: 1.55; white-space: pre-wrap; overflow-wrap: anywhere; }

        /* Presentación modal de la devolución; conserva controles y acciones existentes. */
        .gestion-popover-card {
            position: fixed !important;
            inset: 0 !important;
            z-index: 999999 !important;
            width: auto !important;
            max-width: none !important;
            height: auto !important;
            align-items: center !important;
            justify-content: center !important;
            padding: 20px !important;
            border: 0 !important;
            border-radius: 0 !important;
            background: rgba(15, 23, 42, .62) !important;
            box-shadow: none !important;
            backdrop-filter: blur(3px);
            box-sizing: border-box !important;
        }
        .gestion-popover-dialog {
            width: min(620px, 100%);
            max-height: calc(100vh - 40px);
            overflow: auto;
            border: 1px solid #bfdbfe;
            border-radius: 16px;
            background: #fff;
            box-shadow: 0 24px 70px rgba(15, 23, 42, .28);
        }
        .gestion-popover-header {
            min-height: 84px;
            margin: 0 !important;
            padding: 18px 20px !important;
            border-bottom: 1px solid #dbeafe !important;
            background: linear-gradient(135deg, #eff6ff, #e0f2fe) !important;
            color: #0c4a6e !important;
            box-sizing: border-box;
        }
        .popover-heading-copy { min-width: 0; }
        .popover-header-title {
            gap: 8px !important;
            color: #0c4a6e !important;
            font-size: 17px !important;
            font-weight: 800 !important;
        }
        .popover-header-title svg { width: 16px !important; height: 16px !important; flex: 0 0 16px; }
        .popover-header-subtitle {
            display: block;
            margin: 5px 0 0 24px;
            color: #475569;
            font-size: 12px;
            font-weight: 400;
            line-height: 1.4;
        }
        .gestion-popover-body {
            display: grid;
            gap: 14px;
            padding: 20px;
        }
        .gestion-popover-field { min-width: 0; }
        .gestion-popover-body .popover-input-label {
            margin: 0 0 6px !important;
            color: #52677e !important;
            font-size: 11px !important;
            font-weight: 800 !important;
        }
        .gestion-popover-body .management-response-input {
            min-height: 86px !important;
            margin: 0 !important;
            padding: 10px 12px !important;
            border: 1px solid #bfd5e5 !important;
            border-radius: 8px !important;
            color: #0f172a !important;
            font-size: 13px !important;
        }
        .gestion-popover-body .flow-commercial-target {
            margin: 0 !important;
            padding: 0 !important;
            border: 0 !important;
            background: transparent !important;
        }
        .gestion-popover-body .flow-commercial-target .flow-control-select {
            width: 100% !important;
            min-height: 40px !important;
            padding: 8px 11px !important;
            border: 1px solid #bfd5e5 !important;
            border-radius: 8px !important;
            background: #fff !important;
            color: #0f172a !important;
            font-size: 13px !important;
        }
        .gestion-popover-actions {
            display: grid;
            gap: 9px;
            padding: 15px 20px;
            border-top: 1px solid #e2e8f0;
            background: #f8fafc;
        }
        .gestion-popover-actions .quote-approval-actions {
            display: grid !important;
            grid-template-columns: repeat(auto-fit, minmax(130px, 1fr));
            gap: 8px !important;
            margin: 0 !important;
        }
        .gestion-popover-actions .quote-approval-action.reject,
        .gestion-popover-actions .management-return-action {
            min-height: 40px !important;
            padding: 8px 11px !important;
            border: 1px solid #bfd5e5 !important;
            border-radius: 8px !important;
            background: #fff !important;
            color: #0c4a6e !important;
            font-size: 11.5px !important;
            font-weight: 750 !important;
            text-align: center !important;
            box-shadow: none !important;
        }
        .gestion-popover-actions .quote-approval-action.reject:hover,
        .gestion-popover-actions .management-return-action:hover {
            border-color: #0284c7 !important;
            background: #eff6ff !important;
            color: #075985 !important;
        }
        .gestion-popover-header a.gestion-popover-close {
            width: 32px !important;
            height: 32px !important;
            flex: 0 0 32px;
            border-radius: 8px !important;
            color: #64748b !important;
            font-size: 22px !important;
        }
        .gestion-popover-header a.gestion-popover-close:hover {
            background: rgba(255,255,255,.7) !important;
            color: #0c4a6e !important;
        }
        @media (max-width: 680px) {
            .gestion-popover-card { padding: 12px !important; }
            .gestion-popover-dialog { max-height: calc(100vh - 24px); }
            .gestion-popover-header,
            .gestion-popover-body,
            .gestion-popover-actions { padding-left: 15px !important; padding-right: 15px !important; }
            .gestion-popover-actions .quote-approval-actions { grid-template-columns: repeat(2, minmax(0, 1fr)); }
        }
    </style>

    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div class="flujo-page-container">
            <div class="header-minimalist">
                <div class="header-content">
                    <asp:Label ID="lblFlujoSubtitulo" runat="server" CssClass="header-subtitle" Text="Gestión de Procesos; Análisis"></asp:Label>
                    <h1 class="main-title"><asp:Label ID="lblFlujoTitulo" runat="server" Text="Bandeja de Análisis; Flujo"></asp:Label></h1>
                </div>
                <div>
                    <asp:Label ID="lblFlujoEstado" runat="server" CssClass="status-badge" Text="Monitoreo Activo"></asp:Label>
                </div>
            </div>


            <asp:Panel ID="pnlAvisoGestiones" runat="server" Visible="False" CssClass="management-return-note" role="note">
                <asp:Label ID="lblAvisoGestiones" runat="server"></asp:Label>
            </asp:Panel>

            <!-- FILTRO CARD ESTILO ANEXO PATRIMONIAL -->
            <div class="patrimonial-card" style="padding: 16px 20px; margin-bottom: 18px;">
                <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 12px 16px; align-items: end;">
                    
                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern" style="color: #0369a1; font-weight: 700; font-size: 0.76rem; text-transform: uppercase;">Cliente / Razón Social</label>
                        <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Width="100%" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Buscar cliente..." OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" OnEntryRemoved="txtNombreC_EntryRemoved" RenderMode="Lightweight" AutoPostBack="true"></telerik:RadAutoCompleteBox>
                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                        <asp:DropDownList ID="cbx_opcion" runat="server" Visible="false">
                            <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                            <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern" style="color: #0369a1; font-weight: 700; font-size: 0.76rem; text-transform: uppercase;">Nº Proceso</label>
                        <asp:TextBox ID="txtFiltroProceso" runat="server" CssClass="input-modern-full" placeholder="Ej. 10243" AutoPostBack="true" OnTextChanged="txtFiltroProceso_TextChanged" style="border: 1px solid #bae6fd; border-radius: 6px; height: 32px; padding: 4px 10px; font-size: 12px;"></asp:TextBox>
                    </div>

                    <div id="filtroEstadoContainer" runat="server" class="form-group" style="margin: 0;">
                        <label class="label-modern" style="color: #0369a1; font-weight: 700; font-size: 0.76rem; text-transform: uppercase;">Estado de Proceso</label>
                        <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="input-modern-full" AutoPostBack="true" OnSelectedIndexChanged="Filtro_Changed" style="border: 1px solid #bae6fd; border-radius: 6px; height: 32px; padding: 4px 8px; font-size: 12px;">
                            <asp:ListItem Value="0">-- Todos --</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern" style="color: #0369a1; font-weight: 700; font-size: 0.76rem; text-transform: uppercase;">Gestión tomada por</label>
                        <asp:DropDownList ID="ddlFiltroResponsable" runat="server" CssClass="input-modern-full" AutoPostBack="true" OnSelectedIndexChanged="Filtro_Changed" style="border: 1px solid #bae6fd; border-radius: 6px; height: 32px; padding: 4px 8px; font-size: 12px;">
                            <asp:ListItem Value="0">-- Todos --</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern" style="color: #0369a1; font-weight: 700; font-size: 0.76rem; text-transform: uppercase;">Servicio</label>
                        <asp:DropDownList ID="ddlFiltroServicio" runat="server" CssClass="input-modern-full" AutoPostBack="true" OnSelectedIndexChanged="Filtro_Changed" style="border: 1px solid #bae6fd; border-radius: 6px; height: 32px; padding: 4px 8px; font-size: 12px;">
                            <asp:ListItem Value="0">-- Todos --</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern" style="color: #0369a1; font-weight: 700; font-size: 0.76rem; text-transform: uppercase;">Fecha Ingreso Desde</label>
                        <telerik:RadDatePicker ID="dtpFechaDesde" runat="server" Width="100%" RenderMode="Lightweight" AutoPostBack="true" OnSelectedDateChanged="dtpFecha_SelectedDateChanged">
                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                        </telerik:RadDatePicker>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern" style="color: #0369a1; font-weight: 700; font-size: 0.76rem; text-transform: uppercase;">Fecha Ingreso Hasta</label>
                        <telerik:RadDatePicker ID="dtpFechaHasta" runat="server" Width="100%" RenderMode="Lightweight" AutoPostBack="true" OnSelectedDateChanged="dtpFecha_SelectedDateChanged">
                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                        </telerik:RadDatePicker>
                    </div>

                    <div style="grid-column: 1 / -1; display: flex; gap: 10px; justify-content: flex-end; margin-top: 4px;">
                        <asp:Button ID="btnLimpiarFiltros" runat="server" Text="Limpiar" CssClass="btn-action-secondary" OnClick="btnLimpiarFiltros_Click" CausesValidation="False" />
                        <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="btn-action-primary" OnClick="btnConsultar_Click" CausesValidation="False" Visible="false" />
                    </div>

                </div>
            </div>


            <!-- BANDEJA DE ANÁLISIS EN CARD PATRIMONIAL -->
            <div class="patrimonial-card" style="padding: 0; overflow: visible; margin-bottom: 25px;">
                <div class="patrimonial-card-header patrimonial-card-header--primary">
                    <h3 class="patrimonial-card-title">
                        <span class="patrimonial-icon-badge">
                            <svg viewBox="0 0 24 24"><path d="M4 6h16M4 10h16M4 14h16M4 18h16"></path></svg>
                        </span>
                        Bandeja de Casos en Análisis
                    </h3>
                </div>
                <div class="flow-grid-shell" style="padding: 6px 8px; overflow-x: auto; width: 100%;">
                    <uc:VentasBaja ID="bandejaBajas" runat="server" Visible="false" />
                    <telerik:RadGrid ID="RadGrid1" runat="server" AllowPaging="True"
                        AllowSorting="True"
                        Culture="es-ES"
                        OnItemCommand="RadGrid1_ItemCommand" CssClass="modern-radgrid" Font-Size="Small" GridLines="None" RenderMode="Lightweight" 
                        OnPageIndexChanged="RadGrid1_PageIndexChanged" OnPageSizeChanged="RadGrid1_PageSizeChanged" OnSortCommand="RadGrid1_SortCommand"
                        OnNeedDataSource="RadGrid1_NeedDataSource" OnItemDataBound="RadGrid1_ItemDataBound">
                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                    <MasterTableView DataKeyNames="COD,Id,IDCLIENTE" AutoGenerateColumns="False" HeaderStyle-Font-Bold="true" HeaderStyle-ForeColor="#0369a1" TableLayout="Fixed">
                        <PagerStyle Mode="NextPrevAndNumeric" PageButtonCount="5"
                             AlwaysVisible="true"
                             PagerTextFormat="{4} página {0} de {1}, registros {2} al {3} de {5}" />
                        <NoRecordsTemplate>
                            <div class="management-return-note">No hay ventas pendientes para gestionar en esta bandeja.</div>
                        </NoRecordsTemplate>
                        <Columns>
                            <telerik:GridTemplateColumn DataField="PRIORIDADVALOR" HeaderText="PRIORIDAD" SortExpression="VALORCLIENTE" UniqueName="PRIORIDADVALOR" HeaderStyle-Width="5.5%" ItemStyle-Width="5.5%">
                                <ItemTemplate>
                                    <span class='<%# CssPrioridadValor(Eval("PRIORIDADVALOR")) %>'><%# TextoPrioridadValor(Eval("PRIORIDADVALOR")) %></span>
                                    <span class="value-priority-amount"><%# FormatearValorCliente(Eval("VALORCLIENTE")) %></span>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                            <telerik:GridBoundColumn DataField="PROCESO" HeaderText="Nº PROCESO" SortExpression="PROCESO" UniqueName="PROCESO" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#075985" ItemStyle-Font-Names="ui-monospace, monospace" HeaderStyle-Width="5%" ItemStyle-Width="5%" ItemStyle-Wrap="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="VENDEDOR" HeaderText="VENDEDOR" SortExpression="VENDEDOR" UniqueName="VENDEDOR" HeaderStyle-Width="5.5%" ItemStyle-Width="5.5%"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ejecutivoCuenta" HeaderText="EJECUTIVO" SortExpression="ejecutivoCuenta" UniqueName="ejecutivoCuenta" HeaderStyle-Width="5.5%" ItemStyle-Width="5.5%"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaVenta" HeaderText="INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta" ItemStyle-ForeColor="#64748b" HeaderStyle-Width="5%" ItemStyle-Width="5%" ItemStyle-Wrap="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="ENTREGA MAX." SortExpression="fechaEntrega" UniqueName="fechaEntrega" ItemStyle-ForeColor="#64748b" HeaderStyle-Width="5.5%" ItemStyle-Width="5.5%" ItemStyle-Wrap="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" HeaderText="D. TRANS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="FECHAANALISIS" HeaderText="FECHA ANALISIS" Display="false" UniqueName="FECHAANALISIS">
                                <ItemTemplate>
                                    <telerik:RadDatePicker ID="txtFechaAnalisis" runat="server" AutoPostBack="True" ToolTip='<%# DataBinder.Eval(Container, "DataItem.COD") %>' OnSelectedDateChanged="txtFechaAnalisis_SelectedDateChanged">
                                        <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                                    </telerik:RadDatePicker>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="COD" Display="false" UniqueName="COD"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="IDCLIENTE" HeaderText="CÓDIGO" SortExpression="IDCLIENTE" UniqueName="IDCLIENTE" HeaderStyle-Width="4.5%" ItemStyle-Width="4.5%" ItemStyle-Font-Bold="true"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="CLIENTE" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE" HeaderStyle-Width="11%" ItemStyle-Width="11%">
                                <ItemTemplate>
                                    <div class="flujo-cliente-cell">
                                        <asp:Label ID="lblCliente" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.CLIENTE") %>' CssClass="flujo-cliente-name"></asp:Label>
                                        <asp:LinkButton ID="lnkClaves" runat="server" Font-Underline="false" CommandName="Claves" CausesValidation="false" CssClass="btn-claves-trigger" ToolTip="Ver datos y credenciales del cliente">
                                            <svg class="key-icon-svg" viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                                &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; <path d="M21 2l-2 2m-1.5 1.5L14 9l-1.5-1.5-3 3 1.5 1.5-4 4H3v4h4l4-4 1.5 1.5 3-3-1.5-1.5 3.5-3.5"></path>
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
                                                &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; <circle cx="7.5" cy="7.5" r="2.5"></circle>
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
                                                &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; </svg>
                                            <span>Ver detalles</span>
                                        </asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="TELEFONO" HeaderText="TELÉFONO" SortExpression="TELEFONO" UniqueName="TELEFONO" Display="false">
                                <ItemTemplate>
                                    <div class="flujo-telefono-cell">
                                        <%# RenderTelefonoCliente(Eval("TELEFONO"), Eval("IDCLIENTE"), Eval("Id")) %>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="SERVICIO" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO" HeaderStyle-Width="10.5%" ItemStyle-Width="10.5%">
                                <ItemTemplate>
                                    <div class="flujo-servicio-cell">
                                        <asp:LinkButton ID="lnkServicio" runat="server" CommandName="Ingresar" CssClass="flujo-servicio-link" CausesValidation="false"><%# DataBinder.Eval(Container, "DataItem.SERVICIO") %></asp:LinkButton>
                                        <div>
                                            <asp:Label ID="lblBloqueoAnalista" runat="server" CssClass="analysis-lock-status"></asp:Label>
                                            <asp:LinkButton ID="btnLiberarGestion" runat="server" CommandName="LiberarGestion" CssClass="analysis-lock-release" Text="Liberar gestión" CausesValidation="False"></asp:LinkButton>
                                        </div>
                                        <div class="specs-action-wrap">
                                            <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-specs-trigger" onclick="abrirModalEspecificaciones(this); return false;"
                                                data-servicio='<%# Server.HtmlEncode(Convert.ToString(DataBinder.Eval(Container, "DataItem.SERVICIO"))) %>'
                                                data-proceso='<%# Server.HtmlEncode(Convert.ToString(DataBinder.Eval(Container, "DataItem.PROCESO"))) %>'
                                                data-cliente='<%# Server.HtmlEncode(Convert.ToString(DataBinder.Eval(Container, "DataItem.CLIENTE"))) %>'>
                                                <svg class="specs-icon" viewBox="0 0 20 20" width="12" height="12" fill="currentColor">
                                                    <path fill-rule="evenodd" d="M4 4a2 2 0 012-2h4.586A2 2 0 0112 2.586L15.414 6A2 2 0 0116 7.414V16a2 2 0 01-2 2H6a2 2 0 01-2-2V4zm2 6a1 1 0 011-1h6a1 1 0 110 2H7a1 1 0 01-1-1zm1 3a1 1 0 100 2h6a1 1 0 100-2H7z" clip-rule="evenodd" />
                                                </svg>
                                                <span>Ver especificaciones</span>
                                            </a>
                                            <div class="specs-raw-content" style="display:none;"><div class="spec-detail-block"><strong>Detalle del servicio</strong><p><%# Server.HtmlEncode(Convert.ToString(DataBinder.Eval(Container, "DataItem.DETALLE"))) %></p></div><div class="spec-config-block"><%# DataBinder.Eval(Container, "DataItem.ESPECIFICACIONES") %></div></div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="FECHADECLARACIONSRI" HeaderText="FECHA DECLARACIÓN" SortExpression="FECHADECLARACIONSRI" UniqueName="FECHADECLARACIONSRI" HeaderStyle-Width="6.5%" ItemStyle-Width="6.5%" HeaderStyle-Wrap="true" ItemStyle-Wrap="false" HeaderStyle-CssClass="flujo-sri-header">
                                <ItemTemplate>
                                    <%# RenderFechaDeclaracionSri(Eval("FECHADECLARACIONSRI")) %>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="PERIODO" HeaderText="PERIODO" UniqueName="PERIODO" HeaderStyle-Width="5%" ItemStyle-Width="5%">
                                <ItemTemplate>
                                    <div style="font-size: 11.5px; line-height: 1.2; color: #64748b;">
                                        <%# FormatearPeriodo(Eval("mes"), Eval("anio"), Eval("mesHasta"), Eval("anioHasta")) %>
                                        <asp:Label ID="lblAnio" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anio") %>' Visible="false"></asp:Label>
                                        <asp:Label ID="lblMes" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mes") %>' Visible="false"></asp:Label>
                                        <asp:Label ID="lblAnio2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anioHasta") %>' Visible="false"></asp:Label>
                                        <asp:Label ID="lblMes2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mesHasta") %>' Visible="false"></asp:Label>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="DETALLE" HeaderText="DETALLE" UniqueName="DETALLE" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="ASIGNACION" HeaderText="ASIGNACIÓN" UniqueName="ASIGNACION" HeaderStyle-Width="6.5%" ItemStyle-Width="6.5%">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlAsignacion_SelectedIndexChanged" AutoPostBack="true" CssClass="flow-control-select flow-assignment-select"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="ESTADOPROC" HeaderText="ESTADO" UniqueName="ESTADOPROC" HeaderStyle-Width="7.5%" ItemStyle-Width="7.5%">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoProc_SelectedIndexChanged" CssClass="flow-control-select" Visible='<%# !EsRegistroCotizacion(Eval("ESTADOREGISTRO")) %>'></asp:DropDownList>
                                    <asp:Label ID="lblEstadoRegistroCotizacion" runat="server" CssClass="quote-process-badge" Text="COTIZACIÓN" Visible='<%# EsRegistroCotizacion(Eval("ESTADOREGISTRO")) %>' ToolTip="La venta se crea desde el repositorio cuando el cliente acepta la cotización."></asp:Label>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="ESPECIFICACIONES" HeaderText="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="OBSERVACION" HeaderText="OBSERVACIONES" UniqueName="OBSERVACION" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="RESPONSABLE" Display="false" UniqueName="RESPONSABLE">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlNovedades" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlNovedades_SelectedIndexChanged" AutoPostBack="true"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" Display="false" ImageUrl="~/imagenes/GRABAR.png" UniqueName="Editar"></telerik:GridButtonColumn>

                            <telerik:GridBoundColumn DataField="Id" Display="false" UniqueName="Id"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="IdServicio" Display="false" UniqueName="IdServicio"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="asignacionUsuario" Display="false" UniqueName="asignacionUsuario"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="asignacionNovedades" Display="false" UniqueName="asignacionNovedades"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="estadoProceso" Display="false" UniqueName="estadoProceso"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaObsAnalisis" Display="false" UniqueName="fechaObsAnalisis"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ESTADOREGISTRO" Display="false" UniqueName="ESTADOREGISTRO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ESTADOAPROBACION" Display="false" UniqueName="ESTADOAPROBACION"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="APROBACIONREGISTRO" Display="false" UniqueName="APROBACIONREGISTRO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="VENDIDO" Display="false" UniqueName="VENDIDO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="NUMCOTIZACION" Display="false" UniqueName="NUMCOTIZACION"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn HeaderText="ESTADO VENTA" UniqueName="aprobacionCotizacion" Display="false">
                                <ItemTemplate>
                                    <asp:Label ID="lblEstadoAprobacionVenta" runat="server"
                                        Text='<%# TextoEstadoAprobacionVenta(Eval("ESTADOAPROBACION")) %>'
                                        CssClass='<%# CssDecisionCotizacion(Eval("ESTADOAPROBACION")) %>'></asp:Label>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="envio" HeaderText="MENSAJE" Display="false" UniqueName="envio">
                                <ItemTemplate>
                                    <asp:LinkButton ID="txtObsAnalisis" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.MENSAJE") %>' CommandName="mensajes" Style="color: #64748b;"></asp:LinkButton>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="fechaMensajeEnvio" HeaderText="F. ENVÍO" UniqueName="fechaMensajeEnvio" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MENSAJERECEPTOR" HeaderText="RESPUESTA" UniqueName="MENSAJERECEPTOR" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaMensajeReceptor" HeaderText="F. RECP." UniqueName="fechaMensajeReceptor" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn UniqueName="btnMensaje" HeaderText="COMENTARIOS" Display="false">
                                <ItemTemplate>
                                    <asp:Button ID="Button1" runat="server" Text="Enviar" CommandName="MensajeEmisor" CssClass="btn-action-primary" Style="padding: 4px 8px; min-height: 26px; height: 26px;" />
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="DESTINODEVOLUCION" HeaderText="ÁREA DESTINO" UniqueName="DESTINODEVOLUCION" Display="false" HeaderStyle-Width="8%" ItemStyle-Width="8%" />
                            <telerik:GridTemplateColumn DataField="SOLICITUDGESTION" HeaderText="SOLICITUD" UniqueName="SOLICITUDGESTION" HeaderStyle-Width="6%" ItemStyle-Width="6%">
                                <ItemTemplate>
                                    <div class="solicitud-cell">
                                        <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-solicitud-trigger" onclick="abrirModalSolicitud(this); return false;" title="Ver la solicitud recibida">
                                            <svg viewBox="0 0 20 20" width="12" height="12" fill="currentColor">
                                                <path d="M4 2a2 2 0 00-2 2v12a2 2 0 002 2h12a2 2 0 002-2V7.414A2 2 0 0017.414 6L14 2.586A2 2 0 0012.586 2H4zm3 5h6a1 1 0 110 2H7a1 1 0 010-2zm0 4h6a1 1 0 110 2H7a1 1 0 110-2z" />
                                            </svg>
                                            <span>Ver solicitud</span>
                                        </a>
                                        <div class="solicitud-payload" style="display:none;">
                                            <span data-solicitud="venta"><%# Eval("COD") %></span>
                                            <span data-solicitud="mensaje"><%# Server.HtmlEncode(MostrarSolicitud(Eval("SOLICITUDGESTION"), Eval("SOLICITUDREMITENTE"), Eval("SOLICITUDPERFIL"))) %></span>
                                            <span data-solicitud="remitente"><%# Server.HtmlEncode(Convert.ToString(Eval("SOLICITUDREMITENTE"))) %></span>
                                            <span data-solicitud="perfil"><%# Server.HtmlEncode(Convert.ToString(Eval("SOLICITUDPERFIL"))) %></span>
                                            <span data-solicitud="fecha"><%# Eval("SOLICITUDFECHA", "{0:dd/MM/yyyy HH:mm}") %></span>
                                            <span data-solicitud="proceso"><%# Server.HtmlEncode(Convert.ToString(Eval("PROCESO"))) %></span>
                                            <span data-solicitud="cliente"><%# Server.HtmlEncode(Convert.ToString(Eval("CLIENTE"))) %></span>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn HeaderText="DEVOLUCIÓN" UniqueName="devolucionGestion" HeaderStyle-Width="7%" ItemStyle-Width="7%">
                                <ItemTemplate>
                                    <div class="gestion-popover-container">
                                        <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-popover-trigger" title="Registrar devolución u observación" onclick="toggleGestionPopover(this, event); return false;">
                                            <svg viewBox="0 0 20 20" width="12" height="12" fill="currentColor">
                                                <path fill-rule="evenodd" d="M18 10c0 3.866-3.582 7-8 7a8.841 8.841 0 01-4.083-.98L2 17l1.338-3.123C2.493 12.767 2 11.434 2 10c0-3.866 3.582-7 8-7s8 3.134 8 7zM7 9H5v2h2V9zm8 0h-2v2h2V9zM9 9h2v2H9V9z" clip-rule="evenodd" />
                                            </svg>
                                            <span>Devolver</span>
                                        </a>
                                        <div class="gestion-popover-card" style="display: none;" onclick="if (event.target === this) { this.style.display = 'none'; }">
                                            <div class="gestion-popover-dialog" role="dialog" aria-modal="true" aria-label="Devolución u observación">
                                                <div class="gestion-popover-header">
                                                    <div class="popover-heading-copy">
                                                        <div class="popover-header-title">
                                                            <svg viewBox="0 0 20 20" width="13" height="13" fill="#0284c7">
                                                                <path fill-rule="evenodd" d="M18 10c0 3.866-3.582 7-8 7a8.841 8.841 0 01-4.083-.98L2 17l1.338-3.123C2.493 12.767 2 11.434 2 10c0-3.866 3.582-7 8-7s8 3.134 8 7zM7 9H5v2h2V9zm8 0h-2v2h2V9zM9 9h2v2H9V9z" clip-rule="evenodd" />
                                                            </svg>
                                                            <span>Devolución / Observación</span>
                                                        </div>
                                                        <span class="popover-header-subtitle">Seleccione el área que debe continuar la gestión.</span>
                                                    </div>
                                                    <a href="javascript:void(0);" role="button" class="gestion-popover-close" aria-label="Cerrar" onclick="cerrarGestionPopover(this, event); return false;">&times;</a>
                                                </div>
                                                <div class="gestion-popover-body">
                                                    <asp:Panel ID="pnlMotivoDevolucionRecibido" runat="server" Visible='<%# !string.IsNullOrWhiteSpace(Convert.ToString(Eval("SOLICITUDGESTION"))) && Convert.ToString(Eval("SOLICITUDGESTION")) != "Sin solicitud registrada" %>' style="margin-bottom:8px; padding:6px 10px; background:#f0f9ff; border:1px solid #bae6fd; border-left:3px solid #0284c7; border-radius:6px; font-size:11.5px; color:#0f172a; line-height:1.35;">
                                                        <div style="font-weight:700; color:#0369a1; margin-bottom:2px;">Devolución recibida:</div>
                                                        <div><%# Server.HtmlEncode(MostrarSolicitud(Eval("SOLICITUDGESTION"), Eval("SOLICITUDREMITENTE"), Eval("SOLICITUDPERFIL"))) %></div>
                                                    </asp:Panel>
                                                    <div class="gestion-popover-field">
                                                        <label class="popover-input-label">Motivo u Observación:</label>
                                                        <asp:TextBox ID="txtGestionRetorno" runat="server" TextMode="MultiLine" Rows="3" CssClass="management-response-input" placeholder="Observación o motivo de devolución..."></asp:TextBox>
                                                        <a href="#" class="crm-history-link" data-crm-historial='<%# Eval("COD") %>'>Historial</a>
                                                    </div>
                                                    <div class="flow-commercial-target" runat="server" visible='<%# PuedeEnviarGestionA(Eval("estadoProceso"), 7) %>'>
                                                        <label class="popover-input-label">Destinatario en Comercial:</label>
                                                        <asp:DropDownList ID="ddlDestinoComercial" runat="server" DataSourceID="SqlComercial" DataTextField="usu_nombre" DataValueField="usu_secuencial" AppendDataBoundItems="true" CssClass="flow-control-select">
                                                            <asp:ListItem Value="0">Todos</asp:ListItem>
                                                        </asp:DropDownList>
                                                    </div>
                                                </div>
                                                <div class="gestion-popover-actions">
                                                    <div class="quote-approval-actions">
                                                        <asp:LinkButton ID="btnDevolverComercial" runat="server" CommandName="DevolverComercial" CssClass="quote-approval-action reject" Visible='<%# PuedeEnviarGestionA(Eval("estadoProceso"), 7) %>'>Comercial</asp:LinkButton>
                                                        <asp:LinkButton ID="btnDevolverAnalisis" runat="server" CommandName="DevolverAnalisis" CssClass="quote-approval-action reject" Visible='<%# PuedeEnviarGestionA(Eval("estadoProceso"), 6) %>'>Análisis</asp:LinkButton>
                                                        <asp:LinkButton ID="btnDevolverServicio" runat="server" CommandName="DevolverServicioCliente" CssClass="quote-approval-action reject" Visible='<%# MostrarEnvioServicioCliente(Eval("estadoProceso"), Eval("SERVICIO")) %>'>Servicio al Cliente</asp:LinkButton>
                                                        <asp:LinkButton ID="btnDevolverCobranza" runat="server" CommandName="DevolverCobranza" CssClass="quote-approval-action reject" Visible='<%# PuedeEnviarGestionA(Eval("estadoProceso"), 11) %>'>Cobranza</asp:LinkButton>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>



                            <telerik:GridBoundColumn DataField="idEjecutivoCuenta" Display="false" UniqueName="idEjecutivoCuenta"></telerik:GridBoundColumn>
                            <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="tramite" Text="Trámite" Display="false" UniqueName="tramiteCol">
                                <HeaderStyle Width="5%" />
                            </telerik:GridButtonColumn>

                            <telerik:GridTemplateColumn UniqueName="opcionesCol" HeaderText="" Display="false">
                                <ItemTemplate>
                                    <div class="row-options-container">
                                        <a href="javascript:void(0);" role="button" class="btn-dots-trigger" title="Opciones del cliente" onclick='abrirModalOpcionesCliente("<%# Eval("IDCLIENTE") %>", "<%# Server.HtmlEncode(Convert.ToString(Eval("CLIENTE")).Replace("\"", "").Replace("'", "")) %>"); return false;'>
                                            <svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor">
                                                <circle cx="12" cy="5" r="2.2"></circle>
                                                <circle cx="12" cy="12" r="2.2"></circle>
                                                <circle cx="12" cy="19" r="2.2"></circle>
                                            </svg>
                                        </a>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                            <telerik:GridTemplateColumn UniqueName="SolicitarBajaCol" HeaderText="BAJA" AllowFiltering="false">
                                <HeaderStyle Width="95px" />
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnSolicitarBajaFlujo" runat="server"
                                        CommandName="SolicitarBaja" CommandArgument='<%# Eval("COD") %>'
                                        Visible='<%# PuedeSolicitarBajaFilaFlujo(Eval("COD")) %>'
                                        CssClass="btn-action-secondary" CausesValidation="false"
                                        style="padding:4px 8px; font-size:11px; white-space:nowrap;">Solicitar baja</asp:LinkButton>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                        </Columns>
                        <HeaderStyle Font-Bold="True" ForeColor="#0369a1" />
                    </MasterTableView>
                    <HeaderStyle BackColor="#f0f7fc" Height="36px" />
                    <ItemStyle Height="36px" />
                    <FilterMenu RenderMode="Lightweight">
                    </FilterMenu>
                    <HeaderContextMenu RenderMode="Lightweight">
                    </HeaderContextMenu>
                    </telerik:RadGrid>
                </div>

            </div>

        </div>

        <telerik:RadWindow ID="RadWindow1" runat="server" Width="800px" Height="700px" Modal="true" RenderMode="Lightweight" Skin="Bootstrap" Title="Redactar Mensaje">
            <ContentTemplate>
                <div class="window-content-wrapper" style="padding: 20px;">
                    <h3 style="color: #334155; border-left: 4px solid #4B6D80; padding-left: 10px; margin-bottom: 20px; font-size: 1.1rem; font-weight: bold;">REDACTAR NUEVO MENSAJE MULTI-ÁREA
                    </h3>

                    <div style="background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 4px rgba(0,0,0,0.02);">

                        <div style="padding: 15px; background-color: #f8fafc; border-bottom: 1px solid #e2e8f0;">
                            <span style="display: block; font-weight: 700; color: #64748b; font-size: 0.85rem; margin-bottom: 10px;">PARA (Seleccione una o varias áreas):</span>

                            <div style="max-height: 120px; overflow-y: auto; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 6px; padding: 10px;">
                                <div class="multiselect-container">
                                    <div class="select-box" onclick="toggleCheckboxArea()">
                                        <span id="selectedText">Seleccionar usuarios...</span>
                                        <div class="over-select"></div>
                                    </div>

                                    <div id="checkboxesArea" class="checkboxes-wrapper">
                                        <asp:CheckBoxList ID="chkAreasDestino" runat="server"
                                            RepeatColumns="1"
                                            RepeatDirection="Vertical"
                                            Width="100%"
                                            CssClass="text-help custom-cbl"
                                            Style="font-size: 11px; color: #334155;"
                                            DataSourceID="SqlDataAreas"
                                            DataTextField="usu_nombre"
                                            DataValueField="usu_secuencial">
                                        </asp:CheckBoxList>
                                    </div>
                                </div>
                                <asp:SqlDataSource ID="SqlDataAreas" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [USUARIO] WHERE ([usu_estado] = 'A') ORDER BY [usu_nombre]">
                                    <%-- <SelectParameters>
                                        <asp:Parameter DefaultValue="true" Name="estado" Type="Boolean" />
                                    </SelectParameters>--%>
                                </asp:SqlDataSource>
                            </div>
                        </div>

                        <div style="padding: 10px 15px; border-bottom: 1px solid #f1f5f9; display: flex; align-items: center;">
                            <span style="width: 65px; font-weight: 700; color: #64748b; font-size: 0.85rem;">ASUNTO:</span>
                            <asp:TextBox ID="txtAsunto" runat="server" CssClass="input-modern" Width="100%" placeholder="Indique el motivo del mensaje..." Style="border: none; background: transparent; font-weight: 600;"></asp:TextBox>
                        </div>

                        <div style="padding: 15px;">
                            <asp:Label ID="lblIndexGrid" runat="server" Visible="false"></asp:Label>
                            <asp:TextBox ID="txtEnvio" runat="server" TextMode="MultiLine" Height="180px" Width="100%"
                                CssClass="grid-textarea-light"
                                Style="border: none; outline: none; font-size: 14px; line-height: 1.5; resize: none;"
                                placeholder="Escriba aquí su mensaje detallado...">
                            </asp:TextBox>
                        </div>

                        <div class="modal-footer-actions" style="background-color: #f8fafc; margin-top: 0; border-top: 1px solid #e2e8f0; display: flex; justify-content: space-between; align-items: center;">
                            <div style="font-size: 11px; color: #94a3b8;">
                                <i class="fa fa-info-circle"></i>Se enviará una copia a cada área seleccionada.
                            </div>
                            <div>
                                <asp:Label ID="lblIdMensaje" runat="server" Visible="False"></asp:Label>
                                <asp:Button ID="Button1" runat="server" Text="Enviar Mensaje" OnClick="Button1_Click" CssClass="btn-modern btn-flow" Style="padding: 8px 30px;" />
                            </div>
                        </div>
                    </div>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>

        <telerik:RadWindow ID="RadWindow2" runat="server" Width="800px" Height="500px" Modal="true" RenderMode="Lightweight" Skin="Bootstrap" Title="Historial de Mensajes">
            <ContentTemplate>
                <div class="window-content-wrapper" style="padding: 20px;">
                    <h3 style="color: #334155; border-left: 4px solid #4B6D80; padding-left: 10px; margin-bottom: 15px; font-size: 1.1rem; font-weight: bold;">HISTORIAL DE MENSAJES</h3>

                    <telerik:RadGrid ID="rdgMensajes" runat="server" RenderMode="Lightweight" Skin="Bootstrap" CssClass="modern-radgrid" GridLines="None">
                        <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                            <Columns>
                                <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaEmisor" HeaderText="Fecha Envío" UniqueName="fechaEmisor"></telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="mensajeEmisor" HeaderText="Mensaje Enviado" UniqueName="mensajeEmisor"><ItemTemplate><%# Server.HtmlEncode(AspxMvc.GestionTributaria.HistorialDevueltasService.MensajeVisible(Convert.ToString(Eval("mensajeEmisor")))) %></ItemTemplate></telerik:GridTemplateColumn>
                                <telerik:GridBoundColumn DataField="fechareceptor" HeaderText="Fecha Respuesta" UniqueName="fechareceptor"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="mensajeReceptor" HeaderText="Respuesta" UniqueName="mensajeReceptor"></telerik:GridBoundColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>

                    <div class="modal-footer-actions" style="text-align: right; margin-top: 15px;">
                        <asp:Button ID="Button2" runat="server" Text="Nuevo Mensaje" OnClick="Button1_Click" CssClass="btn-modern btn-update" />
                    </div>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>

        <!-- Modal para Ver Detalles y Credenciales del Cliente -->
        <div id="modalClaves" class="flujo-modal-overlay" style="display: none;" onclick="cerrarClavesModal(event)">
            <div class="flujo-modal-dialog" style="max-width: 820px; width: 100%;" onclick="event.stopPropagation();">
                <div class="flujo-modal-header" style="background: linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%); border-bottom: 1px solid #bae6fd; border-left: 4px solid #0284c7; padding: 14px 20px;">
                    <div class="flujo-modal-title-wrap" style="display: flex; align-items: center; gap: 12px;">
                        <div class="claves-header-icon" style="width: 38px; height: 38px; border-radius: 8px; background: #ffffff; color: #0284c7; border: 1px solid #bae6fd; display: flex; align-items: center; justify-content: center; flex-shrink: 0; box-shadow: 0 1px 2px rgba(0,0,0,0.05);">
                            <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                <rect x="3" y="11" width="18" height="11" rx="2" ry="2"></rect>
                                <path d="M7 11V7a5 5 0 0 1 10 0v4"></path>
                            </svg>
                        </div>
                        <div>
                            <h3 class="flujo-modal-title" style="margin: 0; font-size: 1.15rem; font-weight: 800; color: #075985;">DETALLES DEL CLIENTE</h3>
                            <div class="flujo-modal-subtitle" style="font-size: 12px; color: #64748b; margin-top: 2px;"><asp:Label ID="lblDetallesCliente" runat="server" /></div>
                        </div>
                    </div>
                    <a href="javascript:void(0);" role="button" class="flujo-modal-close" onclick="cerrarClavesModal(); return false;" style="font-size: 24px; color: #64748b; text-decoration: none; line-height: 1;">&times;</a>
                </div>

                <div class="flujo-modal-body" style="padding: 20px 24px; max-height: 420px; overflow-y: auto;">
                    <div class="client-contact-summary" style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-bottom:16px;">
                        <div style="padding:12px 14px;border:1px solid #dbe7f1;border-radius:8px;background:#f8fbfe;"><span style="display:block;color:#64748b;font-size:10px;font-weight:800;text-transform:uppercase;margin-bottom:4px;">Teléfono</span><strong style="color:#173f68;"><asp:Label ID="lblDetallesTelefono" runat="server" /></strong></div>
                        <div style="padding:12px 14px;border:1px solid #dbe7f1;border-radius:8px;background:#f8fbfe;"><span style="display:block;color:#64748b;font-size:10px;font-weight:800;text-transform:uppercase;margin-bottom:4px;">Correo</span><strong style="color:#173f68;word-break:break-word;"><asp:Label ID="lblDetallesCorreo" runat="server" /></strong></div>
                    </div>
                    <div class="claves-security-notice" style="display: flex; align-items: center; gap: 10px; background: #f0f9ff; border: 1px solid #bae6fd; border-radius: 8px; padding: 10px 14px; margin-bottom: 18px; font-size: 11.5px; color: #0369a1;">
                        <svg viewBox="0 0 20 20" width="16" height="16" fill="currentColor" style="flex-shrink: 0; color: #0284c7;">
                            <path fill-rule="evenodd" d="M10 1.944A11.954 11.954 0 012.166 5C2.056 5.649 2 6.319 2 7c0 5.225 3.34 9.67 8 11.317C14.66 16.67 18 12.225 18 7c0-.682-.057-1.35-.166-2.001A11.954 11.954 0 0110 1.944zM11 14a1 1 0 11-2 0 1 1 0 012 0zm0-7a1 1 0 10-2 0v3a1 1 0 102 0V7z" clip-rule="evenodd" />
                        </svg>
                        <span><strong>Seguridad de Datos:</strong> Por política de confidencialidad, las claves están enmascaradas. Utilice <strong>Copiar</strong> para autenticarse en el portal (SRI). El portapapeles se limpia automáticamente tras 45 segundos.</span>
                    </div>

                    <telerik:RadGrid ID="rdgClaves" runat="server" RenderMode="Lightweight" Skin="Bootstrap" CssClass="modern-radgrid claves-table" GridLines="None">
                        <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                            <NoRecordsTemplate>
                                <div class="claves-empty-state" style="text-align: center; padding: 40px 20px; color: #64748b;">
                                    <svg viewBox="0 0 24 24" width="36" height="36" fill="none" stroke="#94a3b8" stroke-width="1.5" style="margin: 0 auto 10px; display: block;">
                                        <circle cx="12" cy="12" r="10"></circle>
                                        <line x1="12" y1="8" x2="12" y2="12"></line>
                                        <line x1="12" y1="16" x2="12.01" y2="16"></line>
                                    </svg>
                                    <span style="font-size: 13px; font-weight: 500;">No hay credenciales registradas para este cliente.</span>
                                </div>
                            </NoRecordsTemplate>
                            <Columns>
                                <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                
                                <telerik:GridTemplateColumn HeaderText="Institución" UniqueName="Institucion">
                                    <HeaderStyle Width="160px" />
                                    <ItemStyle Width="160px" />
                                    <ItemTemplate>
                                        <span class='<%# GetInstitucionBadgeClass(Eval("Institucion")) %>'>
                                            <%# Eval("Institucion") %>
                                        </span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Usuario" UniqueName="NombreUsuario">
                                    <ItemTemplate>
                                        <div class="cred-user-box" style="display: flex; align-items: center; justify-content: space-between; gap: 8px;">
                                            <span class="cred-user-text" style="font-weight: 600; color: #0f172a;"><%# Eval("NombreUsuario") %></span>
                                            <a href="javascript:void(0);" role="button" class="btn-action-icon btn-copy-mini" title="Copiar usuario" data-cred='<%# Server.HtmlEncode(Convert.ToString(Eval("NombreUsuario"))) %>' onclick="copiarDatoSeguro(this, 'Usuario'); return false;">
                                                <svg class="icon-copy-svg" viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                                    <rect x="9" y="9" width="13" height="13" rx="2" ry="2"></rect>
                                                    <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"></path>
                                                </svg>
                                            </a>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Contraseña" UniqueName="Password">
                                    <ItemTemplate>
                                        <div class="cred-pass-box" style="display: flex; align-items: center; justify-content: space-between; gap: 8px;">
                                            <span class="password-masked-dots" style="font-family: monospace; font-size: 15px; letter-spacing: 3px; font-weight: 700; color: #64748b; user-select: none; -webkit-user-select: none;">••••••••••••</span>

                                            <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-copy-cred" title="Copiar contraseña al portapapeles" data-cred='<%# Server.HtmlEncode(Convert.ToString(Eval("Password"))) %>' onclick="copiarDatoSeguro(this, 'Contraseña'); return false;">
                                                <svg class="icon-copy-svg" viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                                    <rect x="9" y="9" width="13" height="13" rx="2" ry="2"></rect>
                                                    <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"></path>
                                                </svg>
                                                <span class="copy-label">Copiar</span>
                                            </a>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                </div>
                <div class="flujo-modal-footer">
                    <asp:HyperLink ID="lnkEditarDetallesCliente" runat="server" Text="Editar datos del cliente" CssClass="btn-action-primary" Target="_blank" />
                    <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-modal-dismiss app-dialog-close" onclick="cerrarClavesModal(); return false;" aria-label="Cerrar" title="Cerrar">&times;</a>
                </div>
            </div>
        </div>

        <!-- Modal para Ver Especificaciones del Servicio -->
        <div id="modalEspecificaciones" class="flujo-modal-overlay" style="display: none;" onclick="cerrarModalEspecificaciones(event)">
            <div class="flujo-modal-dialog" onclick="event.stopPropagation();">
                <div class="flujo-modal-header">
                    <div class="flujo-modal-title-wrap">
                        <span class="flujo-modal-badge" id="modalSpecsProceso">PROCESO</span>
                        <h3 class="flujo-modal-title" id="modalSpecsServicio">Especificaciones del Servicio</h3>
                        <div class="flujo-modal-subtitle" id="modalSpecsCliente">Cliente</div>
                    </div>
                    <a href="javascript:void(0);" role="button" class="flujo-modal-close" onclick="cerrarModalEspecificaciones(); return false;">&times;</a>
                </div>
                <div class="flujo-modal-body">
                    <div class="flujo-specs-content" id="modalSpecsBody">
                    </div>
                </div>
                <div class="flujo-modal-footer">
                    <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-modal-dismiss app-dialog-close" onclick="cerrarModalEspecificaciones(); return false;" aria-label="Cerrar" title="Cerrar">&times;</a>
                </div>
            </div>
        </div>

        <!-- Modal para consultar la solicitud recibida -->
        <div id="modalSolicitud" class="flujo-modal-overlay" style="display: none;" onclick="cerrarModalSolicitud(event)">
            <div class="flujo-modal-dialog" style="max-width: 620px; width: 100%;" onclick="event.stopPropagation();">
                <div class="flujo-modal-header">
                    <div class="flujo-modal-title-wrap">
                        <span class="flujo-modal-badge" id="modalSolicitudProceso">PROCESO</span>
                        <h3 class="flujo-modal-title">Solicitud recibida</h3>
                        <div class="flujo-modal-subtitle" id="modalSolicitudCliente"></div>
                    </div>
                    <a href="javascript:void(0);" role="button" class="flujo-modal-close" onclick="cerrarModalSolicitud(); return false;">&times;</a>
                </div>
                <div class="flujo-modal-body">
                    <div class="solicitud-modal-meta">
                        <div><span>Enviado por</span><strong id="modalSolicitudRemitente">Sistema</strong></div>
                        <div><span>Perfil</span><strong id="modalSolicitudPerfil">Sin especificar</strong></div>
                        <div><span>Fecha de envío</span><strong id="modalSolicitudFecha">Sin registrar</strong></div>
                    </div>
                    <div class="solicitud-modal-message" id="modalSolicitudMensaje"></div>
                    <a href="#" id="modalSolicitudHistorial" class="crm-history-link">Historial</a>
                </div>
                <div class="flujo-modal-footer">
                    <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-modal-dismiss app-dialog-close" onclick="cerrarModalSolicitud(); return false;" aria-label="Cerrar" title="Cerrar">&times;</a>
                </div>
            </div>
        </div>

        <!-- Modal Popup para Opciones del Cliente -->
        <div id="modalOpcionesCliente" class="flujo-modal-overlay" style="display: none;" onclick="cerrarModalOpcionesCliente(event)">
            <div class="flujo-modal-dialog" style="max-width: 380px; width: 100%;" onclick="event.stopPropagation();">
                <div class="flujo-modal-header" style="background: linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%); border-bottom: 1px solid #bae6fd; border-left: 4px solid #0284c7; padding: 12px 18px;">
                    <div class="flujo-modal-title-wrap">
                        <span class="flujo-modal-badge">OPCIONES</span>
                        <h3 class="flujo-modal-title" style="margin: 0; font-size: 1.05rem; font-weight: 800; color: #075985;">Gestión del Cliente</h3>
                        <div class="flujo-modal-subtitle" id="modalOpcionesClienteNombre" style="font-size: 12px; color: #64748b; margin-top: 2px;"></div>
                    </div>
                    <a href="javascript:void(0);" role="button" class="flujo-modal-close" onclick="cerrarModalOpcionesCliente(); return false;" style="font-size: 22px; color: #64748b; text-decoration: none; line-height: 1;">&times;</a>
                </div>
                <div class="flujo-modal-body" style="padding: 18px 20px;">
                    <div style="display: flex; flex-direction: column; gap: 10px;">
                        <a id="btnModalEditarPass" href="javascript:void(0);" onclick="redirigirEditarPass();" class="btn-action-primary" style="display: flex; align-items: center; justify-content: center; gap: 9px; padding: 10px 16px; text-decoration: none; font-size: 0.88rem; font-weight: 700; border-radius: 6px;">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                <path d="M12 20h9"></path>
                                <path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"></path>
                            </svg>
                            <span>Editar contraseña</span>
                        </a>
                        <a id="btnModalVer360" href="javascript:void(0);" onclick="redirigirVer360();" class="btn-action-secondary" style="display: flex; align-items: center; justify-content: center; gap: 9px; padding: 10px 16px; text-decoration: none; font-size: 0.88rem; font-weight: 600; border-radius: 6px;">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                <circle cx="12" cy="12" r="10"></circle>
                                <polygon points="12 8 8 12 12 16 12 8"></polygon>
                                <polygon points="12 8 16 12 12 16 12 8"></polygon>
                            </svg>
                            <span>Ver en Cliente 360</span>
                        </a>
                    </div>
                </div>
                <div class="flujo-modal-footer" style="padding: 10px 18px; border-top: 1px solid #f1f5f9; text-align: right;">
                    <a href="javascript:void(0);" role="button" class="btn-action-secondary btn-modal-dismiss app-dialog-close" onclick="cerrarModalOpcionesCliente(); return false;" aria-label="Cerrar" title="Cerrar">&times;</a>
                </div>
            </div>
        </div>

        <%-- Script y DataSources se mantienen igual --%>
        <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A' and tipoUsuario IN (4, 10) ORDER BY usu_nombre"></asp:SqlDataSource>
        <asp:SqlDataSource ID="SqlComercial" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] WHERE usu_estado = 'A' AND tipoUsuario IN (2,3) ORDER BY [usu_nombre]"></asp:SqlDataSource>
        <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], CASE [idEstadoProc] WHEN 3 THEN 'SERVICIO AL CLIENTE' WHEN 7 THEN 'COMERCIAL' WHEN 11 THEN 'COBRANZA' ELSE [descripcion] END AS descripcion FROM [gtestadoproceso] WHERE estado = 'true' AND [idEstadoProc] IN (1,2,3,6,7,11) ORDER BY idEstadoProc"></asp:SqlDataSource>
        <asp:SqlDataSource ID="sqlEstadoProcFiltro" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], CASE [idEstadoProc] WHEN 3 THEN 'SERVICIO AL CLIENTE' WHEN 7 THEN 'COMERCIAL' WHEN 11 THEN 'COBRANZA' ELSE [descripcion] END AS descripcion FROM [gtestadoproceso] WHERE estado = 'true' AND [idEstadoProc] IN (1,2,3,6,7,11) ORDER BY idEstadoProc"></asp:SqlDataSource>
        <asp:SqlDataSource ID="sqlServicios" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idServicio], [descripcion] FROM [GTSERVICIOS] WHERE [idServicio] NOT IN (60,61,66,67,68,69) ORDER BY [descripcion]"></asp:SqlDataSource>

        <script>
            // Gestión del modal de Credenciales (modalClaves)
            function abrirClavesModal() {
                var modal = document.getElementById('modalClaves');
                if (modal) {
                    modal.style.display = 'flex';
                }
            }

            function cerrarClavesModal(event) {
                if (event && event.target && event.target.id !== 'modalClaves' && !event.target.classList.contains('flujo-modal-close') && !event.target.classList.contains('btn-modal-dismiss')) {
                    return;
                }
                var modal = document.getElementById('modalClaves');
                if (modal) {
                    modal.style.display = 'none';
                }
            }

            function copiarDatoSeguro(btn, tipo) {
                var val = btn.getAttribute('data-cred');
                if (!val) return;

                // Decodificar si estuviera entity-encoded
                var temp = document.createElement('textarea');
                temp.innerHTML = val;
                var textoReal = temp.value;

                navigator.clipboard.writeText(textoReal).then(function () {
                    var label = btn.querySelector('.copy-label');
                    var originalText = label ? label.innerText : '';
                    btn.classList.add('copied');
                    if (label) label.innerText = 'Copiado';

                    // Auto-purga de seguridad del portapapeles tras 45 segundos
                    if (tipo === 'Contraseña') {
                        if (window._credSecurityTimer) clearTimeout(window._credSecurityTimer);
                        window._credSecurityTimer = setTimeout(function () {
                            try {
                                navigator.clipboard.writeText('');
                            } catch (e) { }
                        }, 45000);
                    }

                    setTimeout(function () {
                        btn.classList.remove('copied');
                        if (label) label.innerText = originalText;
                    }, 2000);
                }).catch(function (err) {
                    console.error('Error al copiar: ', err);
                });
            }

            function toggleGestionPopover(btn, event) {
                if (event) {
                    event.stopPropagation();
                    event.preventDefault();
                }
                var container = btn.closest('.gestion-popover-container');
                if (!container) return;
                var card = container.querySelector('.gestion-popover-card');
                if (!card) return;
                var isVisible = card.style.display === 'flex';

                // Cerrar otros popovers abiertos
                document.querySelectorAll('.gestion-popover-card').forEach(function (c) {
                    c.style.display = 'none';
                });

                if (!isVisible) {
                    card.style.display = 'flex';

                    var textarea = card.querySelector('textarea');
                    if (textarea) textarea.focus();
                }
            }

            function cerrarGestionPopover(btn, event) {
                if (event) {
                    event.stopPropagation();
                    event.preventDefault();
                }
                var card = btn.closest('.gestion-popover-card');
                if (card) card.style.display = 'none';
            }

            var _opcionesClienteId = 0;

            function abrirModalOpcionesCliente(idCliente, clienteNombre) {
                _opcionesClienteId = idCliente;
                var modal = document.getElementById('modalOpcionesCliente');
                if (!modal) return;

                var lblNombre = document.getElementById('modalOpcionesClienteNombre');
                if (lblNombre) lblNombre.innerText = clienteNombre || '';

                modal.style.display = 'flex';
            }

            function cerrarModalOpcionesCliente(event) {
                if (event && event.target && event.target.id !== 'modalOpcionesCliente' && !event.target.classList.contains('flujo-modal-close') && !event.target.classList.contains('btn-modal-dismiss')) {
                    return;
                }
                var modal = document.getElementById('modalOpcionesCliente');
                if (modal) modal.style.display = 'none';
            }

            function redirigirEditarPass() {
                if (_opcionesClienteId) {
                    window.location.href = 'GTCLIENTESEDICION.aspx?nhcl=' + _opcionesClienteId + '#seccion-credenciales';
                }
            }

            function redirigirVer360() {
                if (_opcionesClienteId) {
                    window.location.href = 'Xperticia360.aspx?idCliente=' + _opcionesClienteId;
                }
            }

            function redirigirFichaCliente(idCliente) {
                if (idCliente && idCliente !== '0') {
                    window.location.href = 'GTCLIENTESEDICION.aspx?nhcl=' + encodeURIComponent(idCliente) + '#seccion-telefono-movil';
                }
            }
            window.redirigirFichaCliente = redirigirFichaCliente;

            // Cerrar popovers al hacer clic fuera o scroll
            document.addEventListener('click', function (e) {
                if (e.target.closest('#crmHistorialModal')) return;
                if (!e.target.closest('.gestion-popover-container') && !e.target.closest('.gestion-popover-card')) {
                    document.querySelectorAll('.gestion-popover-card').forEach(function (c) {
                        c.style.display = 'none';
                    });
                }
            });

            window.addEventListener('scroll', function (e) {
                if (e.target.closest && e.target.closest('#crmHistorialModal')) return;
                document.querySelectorAll('.gestion-popover-card').forEach(function (c) {
                    c.style.display = 'none';
                });
            }, true);

            function obtenerDatoSolicitud(payload, nombre) {
                var elemento = payload ? payload.querySelector('[data-solicitud="' + nombre + '"]') : null;
                return elemento ? elemento.textContent.trim() : '';
            }

            function abrirModalSolicitud(btn) {
                var celda = btn.closest('.solicitud-cell');
                var payload = celda ? celda.querySelector('.solicitud-payload') : null;
                if (!payload) return;

                var proceso = obtenerDatoSolicitud(payload, 'proceso');
                var cliente = obtenerDatoSolicitud(payload, 'cliente');
                var mensaje = obtenerDatoSolicitud(payload, 'mensaje');
                var remitente = obtenerDatoSolicitud(payload, 'remitente');
                var perfil = obtenerDatoSolicitud(payload, 'perfil');
                var fecha = obtenerDatoSolicitud(payload, 'fecha');

                document.getElementById('modalSolicitudProceso').textContent = proceso ? 'PROCESO #' + proceso : 'PROCESO';
                document.getElementById('modalSolicitudCliente').textContent = cliente ? 'Cliente: ' + cliente : '';
                document.getElementById('modalSolicitudMensaje').textContent = mensaje || 'Sin solicitud registrada.';
                document.getElementById('modalSolicitudHistorial').setAttribute('data-crm-historial', obtenerDatoSolicitud(payload, 'venta'));
                document.getElementById('modalSolicitudRemitente').textContent = remitente || 'Sistema';
                document.getElementById('modalSolicitudPerfil').textContent = perfil || 'Sin especificar';
                document.getElementById('modalSolicitudFecha').textContent = fecha || 'Sin registrar';

                var modal = document.getElementById('modalSolicitud');
                if (modal) modal.style.display = 'flex';
            }

            function cerrarModalSolicitud(event) {
                if (event && event.target && event.target.id !== 'modalSolicitud' && !event.target.classList.contains('flujo-modal-close') && !event.target.classList.contains('btn-modal-dismiss')) {
                    return;
                }
                var modal = document.getElementById('modalSolicitud');
                if (modal) modal.style.display = 'none';
            }

            // Modal de especificaciones
            function abrirModalEspecificaciones(btn) {
                var cell = btn.closest('.flujo-servicio-cell');
                var rawContainer = cell ? cell.querySelector('.specs-raw-content') : null;
                var rawHtml = rawContainer ? rawContainer.innerHTML : '';
                var servicio = btn.getAttribute('data-servicio') || 'Servicio';
                var proceso = btn.getAttribute('data-proceso') || '';
                var cliente = btn.getAttribute('data-cliente') || '';

                var elProceso = document.getElementById('modalSpecsProceso');
                var elServicio = document.getElementById('modalSpecsServicio');
                var elCliente = document.getElementById('modalSpecsCliente');
                var elBody = document.getElementById('modalSpecsBody');

                if (elProceso) elProceso.innerText = proceso ? 'PROCESO #' + proceso : 'ESPECIFICACIONES';
                if (elServicio) elServicio.innerText = servicio;
                if (elCliente) elCliente.innerText = cliente ? 'Cliente: ' + cliente : '';
                if (elBody) elBody.innerHTML = rawHtml && rawHtml.trim() !== '' ? rawHtml : '<p style="color:#94a3b8;margin:0;">No se registraron especificaciones adicionales para este servicio.</p>';

                var modal = document.getElementById('modalEspecificaciones');
                if (modal) modal.style.display = 'flex';
            }

            function cerrarModalEspecificaciones(event) {
                if (event && event.target && event.target.id !== 'modalEspecificaciones' && !event.target.classList.contains('flujo-modal-close') && !event.target.classList.contains('btn-modal-dismiss')) {
                    return;
                }
                var modal = document.getElementById('modalEspecificaciones');
                if (modal) modal.style.display = 'none';
            }

            // Cerrar modales con escape
            document.addEventListener('keydown', function (e) {
                if (e.key === 'Escape') {
                    var modal = document.getElementById('modalEspecificaciones');
                    if (modal && modal.style.display !== 'none') {
                        modal.style.display = 'none';
                    }
                    var modalClaves = document.getElementById('modalClaves');
                    if (modalClaves && modalClaves.style.display !== 'none') {
                        modalClaves.style.display = 'none';
                    }
                    var modalOpciones = document.getElementById('modalOpcionesCliente');
                    if (modalOpciones && modalOpciones.style.display !== 'none') {
                        modalOpciones.style.display = 'none';
                    }
                    var modalSolicitud = document.getElementById('modalSolicitud');
                    if (modalSolicitud && modalSolicitud.style.display !== 'none') {
                        modalSolicitud.style.display = 'none';
                    }
                    document.querySelectorAll('.gestion-popover-card').forEach(function (c) {
                        c.style.display = 'none';
                    });
                }
            });
        </script>
    <asp:Panel ID="pnlModalSolicitudBajaFlujo" runat="server" Visible="false" style="position:fixed;inset:0;background:rgba(15,23,42,.55);z-index:9999;display:flex;align-items:center;justify-content:center;padding:16px;">
        <div style="width:100%;max-width:500px;background:#fff;border-radius:12px;border:1px solid #d6e4f2;box-shadow:0 20px 45px rgba(15,23,42,.25);overflow:hidden;" role="dialog" aria-modal="true">
            <div style="padding:14px 18px;background:#f8fbff;border-bottom:1px solid #d6e4f2;">
                <h4 style="margin:0;font-size:16px;font-weight:700;color:#183653;">Autorización requerida</h4>
            </div>
            <div style="padding:18px;font-size:13px;color:#334155;">
                <asp:HiddenField ID="hfBajaVentaIdFlujo" runat="server" Value="" />
                <p style="margin:0 0 10px;">Para desactivar este servicio se necesita la confirmación de Gerencia General o Administración. ¿Deseas generar una solicitud de autorización?</p>
                <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;margin-bottom:12px;font-size:12px;line-height:1.6;">
                    <div><strong>Proceso / Venta:</strong> <asp:Label ID="lblBajaProcesoFlujo" runat="server" /></div>
                    <div><strong>Cliente:</strong> <asp:Label ID="lblBajaClienteFlujo" runat="server" /></div>
                    <div><strong>Servicio:</strong> <asp:Label ID="lblBajaServicioFlujo" runat="server" /></div>
                    <div><strong>Área detectada:</strong> <asp:Label ID="lblBajaAreaFlujo" runat="server" /></div>
                </div>
                <label style="display:block;font-weight:700;font-size:12px;color:#183653;margin-bottom:4px;">Motivo de la solicitud *</label>
                <asp:TextBox ID="txtMotivoBajaFlujo" runat="server" TextMode="MultiLine" Rows="3" MaxLength="500" style="width:100%;padding:8px 10px;border:1px solid #bfd2e5;border-radius:7px;box-sizing:border-box;" placeholder="Explique brevemente el motivo de la desactivación" />
            </div>
            <div style="display:flex;justify-content:flex-end;gap:8px;padding:12px 18px;background:#f8fbff;border-top:1px solid #d6e4f2;">
                <asp:LinkButton ID="btnCancelarBajaFlujo" runat="server" CssClass="btn-action-secondary" OnClick="btnCancelarBajaFlujo_Click" CausesValidation="false">Cancelar</asp:LinkButton>
                <asp:LinkButton ID="btnConfirmarBajaFlujo" runat="server" CssClass="btn-action-primary" OnClick="btnConfirmarBajaFlujo_Click" OnClientClick="if(this.dataset.submitted==='1'){return false;}this.dataset.submitted='1';this.style.opacity='0.6';this.style.pointerEvents='none';" CausesValidation="false">Generar solicitud</asp:LinkButton>
            </div>
        </div>
    </asp:Panel>
    </telerik:RadAjaxPanel>
    <script type="text/javascript">
        // Arreglar el cuadro feo del RadAutoCompleteBox después de que todo cargue
        function fixAutoCompleteStyle() {
            var isDark = document.documentElement.getAttribute('data-theme') === 'dark';
            var bg = isDark ? '#16202C' : '#fff';
            var fg = isDark ? '#F1F5F9' : '#0f172a';
            var border = isDark ? '#52657C' : '#cbd5e1';

            var containers = document.querySelectorAll('[id*=txtNombreC]');
            for (var i = 0; i < containers.length; i++) {
                var el = containers[i];
                if (!el || el.tagName === 'INPUT') continue;

                // El contenedor externo
                el.style.setProperty('border', '1px solid ' + border, 'important');
                el.style.setProperty('border-radius', '8px', 'important');
                el.style.setProperty('background', bg, 'important');
                el.style.setProperty('background-color', bg, 'important');
                el.style.setProperty('color', fg, 'important');
                el.style.setProperty('min-height', '36px', 'important');
                el.style.setProperty('box-shadow', 'none', 'important');

                if (!el.dataset.crmFocusBound) {
                    el.dataset.crmFocusBound = '1';
                    el.addEventListener('focusin', function () {
                        var darkNow = document.documentElement.getAttribute('data-theme') === 'dark';
                        this.style.setProperty('border-color', darkNow ? '#3B82F6' : '#0284c7', 'important');
                        this.style.setProperty('box-shadow', darkNow ? '0 0 0 3px rgba(59, 130, 246, 0.25)' : '0 0 0 3px rgba(2, 132, 199, 0.14)', 'important');
                    });
                    el.addEventListener('focusout', function () {
                        var darkNow = document.documentElement.getAttribute('data-theme') === 'dark';
                        this.style.setProperty('border-color', darkNow ? '#52657C' : '#cbd5e1', 'important');
                        this.style.setProperty('box-shadow', 'none', 'important');
                    });
                }

                // Todos los hijos: quitar bordes
                var children = el.querySelectorAll('*');
                for (var j = 0; j < children.length; j++) {
                    children[j].style.setProperty('border', 'none', 'important');
                    children[j].style.setProperty('box-shadow', 'none', 'important');
                    children[j].style.setProperty('outline', 'none', 'important');
                }
                // Contenedor interno de tokens
                var tokenLists = el.querySelectorAll('.racTokenList');
                for (var t = 0; t < tokenLists.length; t++) {
                    tokenLists[t].style.setProperty('background', 'transparent', 'important');
                    tokenLists[t].style.setProperty('background-color', 'transparent', 'important');
                    tokenLists[t].style.setProperty('color', fg, 'important');
                }
                // Específicamente los inputs
                var inputs = el.querySelectorAll('input');
                for (var k = 0; k < inputs.length; k++) {
                    inputs[k].style.setProperty('border', 'none', 'important');
                    inputs[k].style.setProperty('background', 'transparent', 'important');
                    inputs[k].style.setProperty('background-color', 'transparent', 'important');
                    inputs[k].style.setProperty('color', fg, 'important');
                    inputs[k].style.setProperty('box-shadow', 'none', 'important');
                    inputs[k].style.setProperty('outline', 'none', 'important');
                }
            }
        }
        if (!window._crmFixAutoCompleteObserver && window.MutationObserver) {
            window._crmFixAutoCompleteObserver = new MutationObserver(function () {
                fixAutoCompleteStyle();
            });
            window._crmFixAutoCompleteObserver.observe(document.documentElement, {
                attributes: true,
                attributeFilter: ['data-theme']
            });
        }
        // Ejecutar tras carga inicial y también tras cada AJAX postback
        Sys.Application.add_load(fixAutoCompleteStyle);
        if (window.addEventListener) {
            window.addEventListener('load', fixAutoCompleteStyle);
        }
        // Repetir con delay por si Telerik re-renderiza
        setTimeout(fixAutoCompleteStyle, 500);
        setTimeout(fixAutoCompleteStyle, 1500);
    </script>
    <script>
        function toggleAccordion() {
            const item = document.querySelector('.accordion-item');
            item.classList.toggle('active');
        }
    </script>
</asp:Content>
