<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="FirmaElectronicaVentaPanel.ascx.cs" Inherits="AspxMvc.Controls.FirmaElectronicaVentaPanel" %>
<link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/4.7.0/css/font-awesome.min.css" />

<style>
    /* Asegurar que el contenedor ocupe el 100% del ancho del grid padre */
    .app-content .main-card-service.sales-service-card .sales-service-config > .fe-venta-container,
    .app-content .main-card-service.sales-service-card .sales-service-config > [id$="pnlFirmaConfig"],
    .app-content .main-card-service.sales-service-card .sales-service-layout > .fe-venta-container,
    .app-content .main-card-service.sales-service-card .sales-service-layout > [id$="pnlFirmaConfig"],
    .sales-service-config > .fe-venta-container,
    .sales-service-layout > .fe-venta-container,
    .fe-venta-container {
        grid-column: 1 / -1 !important;
        width: 100% !important;
        max-width: 100% !important;
        min-width: 0 !important;
        display: block !important;
        box-sizing: border-box !important;
        background: #ffffff;
        border: 1px solid #cce4f5;
        border-radius: 12px;
        box-shadow: 0 4px 14px rgba(2, 132, 199, 0.08);
        padding: 24px;
        margin: 18px 0 25px 0 !important;
        font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
        color: #0f172a;
    }
    .fe-venta-container * { box-sizing: border-box; }

    /* Estilos e iconos SVG integrados con dimensiones estrictas */
    .fe-header-icon-box svg {
        width: 26px !important;
        height: 26px !important;
        min-width: 26px !important;
        max-width: 26px !important;
        display: block !important;
    }
    .fe-format-icon svg,
    .fe-sol-icon svg {
        width: 20px !important;
        height: 20px !important;
        min-width: 20px !important;
        max-width: 20px !important;
        display: block !important;
    }
    .fe-format-check svg,
    .fe-sol-check svg {
        width: 18px !important;
        height: 18px !important;
        min-width: 18px !important;
        max-width: 18px !important;
        display: block !important;
    }
    svg.fe-alert-icon,
    .fe-alert-icon,
    .fe-alert-icon svg {
        width: 20px !important;
        height: 20px !important;
        min-width: 20px !important;
        max-width: 20px !important;
        display: block !important;
        flex-shrink: 0 !important;
    }
    svg.fe-notice-icon,
    .fe-notice-icon,
    .fe-notice-icon svg {
        width: 22px !important;
        height: 22px !important;
        min-width: 22px !important;
        max-width: 22px !important;
        display: block !important;
        flex-shrink: 0 !important;
    }
    svg.fe-notice-icon-success,
    .fe-notice-icon-success,
    .fe-notice-icon-success svg {
        width: 22px !important;
        height: 22px !important;
        min-width: 22px !important;
        max-width: 22px !important;
        display: block !important;
        flex-shrink: 0 !important;
    }

    /* Header principal */
    .fe-header-card {
        display: flex;
        align-items: center;
        gap: 16px;
        margin-bottom: 22px;
        padding-bottom: 16px;
        border-bottom: 2px solid #f1f5f9;
    }
    .fe-header-icon-box {
        width: 48px;
        height: 48px;
        border-radius: 12px;
        background: #e0f2fe;
        color: #0284c7;
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 22px;
        flex-shrink: 0;
    }
    .fe-header-text { flex: 1; min-width: 0; }
    .fe-badge-sub {
        display: inline-block;
        font-size: 11px;
        font-weight: 700;
        color: #0284c7;
        letter-spacing: .05em;
        text-transform: uppercase;
        margin-bottom: 2px;
    }
    .fe-header-title {
        font-size: 20px;
        font-weight: 700;
        color: #0c4a6e;
        margin: 0 0 3px 0;
        line-height: 1.25;
    }
    .fe-header-desc {
        font-size: 13px;
        color: #64748b;
        margin: 0;
    }

    /* Fila superior: Tipo de Firma y Vigencia */
    .fe-top-config-grid {
        display: grid;
        grid-template-columns: 320px 1fr;
        gap: 18px;
        margin-bottom: 22px;
        align-items: stretch;
    }
    @media (max-width: 960px) {
        .fe-top-config-grid { grid-template-columns: 1fr; }
    }
    .fe-section-label-row {
        display: flex;
        align-items: center;
        justify-content: space-between;
        margin-bottom: 8px;
    }
    .fe-section-label {
        font-size: 11px;
        font-weight: 700;
        color: #334155;
        text-transform: uppercase;
        letter-spacing: .03em;
    }
    .fe-req { color: #dc2626; font-weight: bold; }
    .fe-section-tag {
        font-size: 10.5px;
        font-weight: 600;
        color: #0284c7;
        background: #e0f2fe;
        padding: 2px 8px;
        border-radius: 4px;
    }

    /* Card Tipo de Firma */
    .fe-tipo-firma-col {
        display: flex;
        flex-direction: column;
    }
    .fe-format-card {
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 14px 16px;
        border: 2px solid #0284c7;
        background: #f0f9ff;
        border-radius: 10px;
        flex: 1;
        box-sizing: border-box;
    }
    .fe-format-icon {
        width: 38px;
        height: 38px;
        border-radius: 8px;
        background: #0284c7;
        color: #ffffff;
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 18px;
        flex-shrink: 0;
    }
    .fe-format-info { flex: 1; min-width: 0; }
    .fe-format-title {
        font-size: 14px;
        font-weight: 700;
        color: #0c4a6e;
    }
    .fe-format-sub {
        font-size: 11.5px;
        color: #64748b;
        margin-top: 2px;
    }
    .fe-format-check {
        color: #0284c7;
        font-size: 20px;
        margin-left: auto;
    }

    /* Vigencia Grid */
    .fe-vigencia-col {
        display: flex;
        flex-direction: column;
    }
    .fe-vigencia-grid {
        display: grid;
        grid-template-columns: repeat(3, 1fr);
        gap: 8px 10px;
    }
    @media (max-width: 600px) {
        .fe-vigencia-grid { grid-template-columns: repeat(2, 1fr); }
    }
    .fe-vigencia-btn {
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        padding: 10px 8px;
        border-radius: 8px;
        border: 1px solid #cbd5e1;
        background: #ffffff;
        color: #1e293b !important;
        text-decoration: none !important;
        cursor: pointer;
        transition: all 0.15s ease-in-out;
        text-align: center;
    }
    .fe-vigencia-btn:hover {
        border-color: #0284c7;
        background: #f0f9ff;
        color: #0284c7 !important;
    }
    .fe-vigencia-btn.fe-active {
        background: #0284c7 !important;
        border-color: #0284c7 !important;
        color: #ffffff !important;
        box-shadow: 0 3px 8px rgba(2, 132, 199, 0.35);
    }
    .fe-vig-duracion {
        font-size: 13px;
        font-weight: 700;
        line-height: 1.2;
    }
    .fe-vig-precio {
        font-size: 11px;
        font-weight: 600;
        margin-top: 3px;
        color: #0284c7;
    }
    .fe-vigencia-btn.fe-active .fe-vig-precio {
        color: #ffffff !important;
    }
    .fe-vigencia-notice {
        display: flex;
        align-items: center;
        gap: 6px;
        font-size: 11.5px;
        color: #64748b;
        margin-top: 8px;
        background: #f8fafc;
        padding: 6px 12px;
        border-radius: 6px;
        border: 1px solid #e2e8f0;
    }

    /* Solicitante 3 Tabs */
    .fe-solicitante-row {
        margin-bottom: 18px;
    }
    .fe-solicitante-tabs-grid {
        display: grid;
        grid-template-columns: repeat(3, 1fr);
        gap: 12px;
    }
    @media (max-width: 900px) {
        .fe-solicitante-tabs-grid { grid-template-columns: 1fr; }
    }
    .fe-solicitante-card {
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 12px 14px;
        border: 1px solid #cbd5e1;
        background: #ffffff;
        border-radius: 10px;
        text-decoration: none !important;
        color: #1e293b !important;
        cursor: pointer;
        transition: all 0.15s ease-in-out;
        text-align: left;
    }
    .fe-solicitante-card:hover {
        border-color: #0284c7;
        background: #f8fafc;
    }
    .fe-solicitante-card.fe-active {
        border: 2px solid #0284c7 !important;
        background: #f0f9ff !important;
        box-shadow: 0 3px 8px rgba(2, 132, 199, 0.18);
    }
    .fe-sol-icon {
        width: 36px;
        height: 36px;
        border-radius: 8px;
        background: #e0f2fe;
        color: #0284c7;
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 16px;
        flex-shrink: 0;
    }
    .fe-solicitante-card.fe-active .fe-sol-icon {
        background: #0284c7;
        color: #ffffff;
    }
    .fe-sol-text { flex: 1; min-width: 0; }
    .fe-sol-title {
        font-size: 13px;
        font-weight: 700;
        color: #0f172a;
        display: block;
    }
    .fe-sol-sub {
        font-size: 11px;
        color: #64748b;
        display: block;
        margin-top: 2px;
    }
    .fe-sol-check {
        color: #e2e8f0;
        font-size: 18px;
        margin-left: auto;
    }
    .fe-solicitante-card.fe-active .fe-sol-check {
        color: #0284c7;
    }

    /* Alerta Sin RUC */
    .fe-alert {
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 12px 16px;
        border-radius: 8px;
        margin-bottom: 18px;
        font-size: 12.5px;
        line-height: 1.4;
    }
    .fe-alert-danger {
        background: #fef2f2;
        border: 1px solid #fecaca;
        border-left: 4px solid #ef4444;
        color: #991b1b;
    }
    .fe-alert-icon {
        font-size: 20px;
        color: #ef4444;
        flex-shrink: 0;
    }
    .fe-alert-text strong {
        display: block;
        font-weight: 700;
        color: #991b1b;
        font-size: 13px;
    }
    .fe-alert-text span {
        color: #b91c1c;
        font-size: 12px;
    }

    /* Notice Banners (Estado Datos) */
    .fe-notice-banner {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 14px;
        padding: 12px 16px;
        border-radius: 10px;
        margin-bottom: 20px;
        flex-wrap: wrap;
    }
    .fe-notice-warning {
        background: #fffbeb;
        border: 1px solid #fcd34d;
        border-left: 4px solid #f59e0b;
    }
    .fe-notice-success {
        background: #f0fdf4;
        border: 1px solid #86efac;
        border-left: 4px solid #22c55e;
    }
    .fe-notice-left {
        display: flex;
        align-items: center;
        gap: 12px;
        flex: 1;
        min-width: 240px;
    }
    .fe-notice-icon,
    svg.fe-notice-icon {
        width: 22px !important;
        height: 22px !important;
        min-width: 22px !important;
        max-width: 22px !important;
        color: #d97706;
        flex-shrink: 0 !important;
        display: block !important;
    }
    .fe-notice-icon-success,
    svg.fe-notice-icon-success {
        width: 22px !important;
        height: 22px !important;
        min-width: 22px !important;
        max-width: 22px !important;
        color: #16a34a;
        flex-shrink: 0 !important;
        display: block !important;
    }
    .fe-notice-title {
        color: #92400e;
        font-size: 13px;
        font-weight: 700;
        margin-bottom: 2px;
    }
    .fe-notice-title-success {
        color: #166534;
        font-size: 13px;
        font-weight: 700;
        margin-bottom: 2px;
    }
    .fe-notice-details { color: #b45309; font-size: 11.5px; }
    .fe-notice-desc { color: #15803d; font-size: 11.5px; }
    .fe-missing-badge {
        display: inline-block;
        background: #fef3c7;
        border: 1px solid #fde68a;
        color: #92400e;
        padding: 2px 8px;
        border-radius: 999px;
        font-size: 11px;
        font-weight: 600;
        margin: 2px 3px 0 0;
    }
    .fe-btn-completar {
        display: inline-flex;
        align-items: center;
        gap: 6px;
        padding: 8px 16px;
        background: #0284c7;
        color: #ffffff;
        border: none;
        border-radius: 7px;
        font-size: 12.5px;
        font-weight: 700;
        cursor: pointer;
        box-shadow: 0 2px 6px rgba(2, 132, 199, 0.35);
        transition: background 0.15s ease-in-out;
        white-space: nowrap;
    }
    .fe-btn-completar:hover { background: #0369a1; }
    .fe-btn-editar {
        display: inline-flex;
        align-items: center;
        gap: 6px;
        padding: 6px 14px;
        background: #ffffff;
        color: #166534;
        border: 1px solid #86efac;
        border-radius: 7px;
        font-size: 12px;
        font-weight: 600;
        cursor: pointer;
        transition: all 0.15s ease-in-out;
        white-space: nowrap;
    }
    .fe-btn-editar:hover { background: #dcfce7; }

    /* Formulario de Datos: Sección y Grid */
    .fe-form-section {
        margin-top: 10px;
    }
    .fe-form-section-header {
        margin-bottom: 14px;
        padding-bottom: 8px;
        border-bottom: 1px solid #e2e8f0;
    }
    .fe-section-pill {
        font-size: 10.5px;
        font-weight: 700;
        color: #0284c7;
        letter-spacing: .05em;
        text-transform: uppercase;
        display: block;
        margin-bottom: 2px;
    }
    .fe-form-section-title {
        font-size: 15px;
        font-weight: 700;
        color: #0c4a6e;
        margin: 0;
    }

    /* Grid de Campos */
    .fe-form-grid {
        display: grid;
        grid-template-columns: repeat(4, 1fr);
        gap: 12px 16px;
        width: 100%;
        box-sizing: border-box;
    }
    @media (max-width: 1080px) {
        .fe-form-grid { grid-template-columns: repeat(2, 1fr); }
    }
    @media (max-width: 600px) {
        .fe-form-grid { grid-template-columns: 1fr; }
    }
    .fe-span-2 { grid-column: span 2; }
    .fe-span-3 { grid-column: span 3; }
    .fe-span-all { grid-column: 1 / -1; }
    @media (max-width: 1080px) {
        .fe-span-3 { grid-column: span 2; }
    }
    @media (max-width: 600px) {
        .fe-span-2, .fe-span-3 { grid-column: 1 / -1; }
    }

    /* Cada campo individual */
    .fe-field-group {
        display: flex;
        flex-direction: column;
        width: 100%;
        box-sizing: border-box;
    }
    .fe-field-top {
        display: flex;
        align-items: center;
        justify-content: space-between;
        margin-bottom: 5px;
    }
    .fe-field-label {
        font-size: 11px;
        font-weight: 700;
        color: #475569;
        letter-spacing: .02em;
        text-transform: uppercase;
        margin: 0;
    }
    .fe-field-pill {
        font-size: 10px;
        font-weight: 600;
        color: #0284c7;
        background: #e0f2fe;
        padding: 2px 7px;
        border-radius: 4px;
        text-transform: capitalize;
    }
    .fe-field-pill.fe-pill-opt {
        color: #64748b;
        background: #f1f5f9;
    }

    /* Input con Icono en prefijo separado flex (garantiza cero sobreposición) */
    .fe-venta-container .fe-input-group,
    .fe-modal-card .fe-input-group,
    .fe-input-group {
        display: flex !important;
        align-items: center !important;
        width: 100% !important;
        height: 38px !important;
        min-height: 38px !important;
        max-height: 38px !important;
        background: #ffffff !important;
        border: 1px solid #cbd5e1 !important;
        border-radius: 6px !important;
        box-sizing: border-box !important;
        position: relative !important;
        overflow: hidden !important;
        padding: 0 !important;
        margin: 0 !important;
        transition: border-color 0.15s ease-in-out, box-shadow 0.15s ease-in-out !important;
    }
    .fe-venta-container .fe-input-group:focus-within,
    .fe-modal-card .fe-input-group:focus-within,
    .fe-input-group:focus-within {
        border-color: #0284c7 !important;
        box-shadow: 0 0 0 3px rgba(2, 132, 199, 0.15) !important;
    }
    .fe-venta-container .fe-input-prefix,
    .fe-modal-card .fe-input-prefix,
    .fe-input-prefix {
        display: flex !important;
        align-items: center !important;
        justify-content: center !important;
        width: 36px !important;
        min-width: 36px !important;
        max-width: 36px !important;
        height: 100% !important;
        color: #94a3b8 !important;
        font-size: 13.5px !important;
        flex-shrink: 0 !important;
        background: #ffffff !important;
        border: none !important;
        padding: 0 !important;
        margin: 0 !important;
        pointer-events: none !important;
        user-select: none !important;
    }
    .fe-input-prefix svg {
        width: 15px !important;
        height: 15px !important;
        min-width: 15px !important;
        max-width: 15px !important;
        display: block !important;
        stroke: #94a3b8 !important;
    }
    .fe-venta-container input.fe-control-inner,
    .fe-venta-container input[type="text"].fe-control-inner,
    .fe-venta-container input[type="email"].fe-control-inner,
    .fe-venta-container input[type="date"].fe-control-inner,
    .fe-venta-container input[type="number"].fe-control-inner,
    .fe-venta-container select.fe-control-inner,
    .fe-modal-card input.fe-control-inner,
    .fe-modal-card select.fe-control-inner,
    .fe-control-inner {
        flex: 1 1 auto !important;
        width: 100% !important;
        min-width: 0 !important;
        height: 100% !important;
        border: none !important;
        outline: none !important;
        background: transparent !important;
        background-color: transparent !important;
        padding: 0 10px 0 0 !important;
        margin: 0 !important;
        font-size: 12.5px !important;
        color: #0f172a !important;
        box-shadow: none !important;
        box-sizing: border-box !important;
        line-height: normal !important;
    }
    .fe-venta-container select.fe-control-inner,
    .fe-modal-card select.fe-control-inner,
    select.fe-control-inner {
        appearance: none !important;
        -webkit-appearance: none !important;
        background-image: url("data:image/svg+xml;charset=UTF-8,%3csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%2364748b' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3e%3cpolyline points='6 9 12 15 18 9'%3e%3c/polyline%3e%3c/svg%3e") !important;
        background-repeat: no-repeat !important;
        background-position: right 10px center !important;
        background-size: 12px !important;
        padding-right: 28px !important;
        cursor: pointer !important;
    }
    .fe-spacer-col {
        visibility: hidden !important;
    }
    @media (max-width: 600px) {
        .fe-spacer-col { display: none !important; }
    }

    /* Toggle switch moderno (LinkButton para 100% confiabilidad en ASP.NET AJAX) */
    .fe-toggle-btn,
    a.fe-toggle-btn {
        display: inline-flex !important;
        align-items: center !important;
        justify-content: flex-start !important;
        width: 38px !important;
        height: 20px !important;
        min-width: 38px !important;
        max-width: 38px !important;
        border-radius: 20px !important;
        background-color: #0284c7 !important;
        padding: 3px !important;
        box-sizing: border-box !important;
        cursor: pointer !important;
        text-decoration: none !important;
        border: none !important;
        outline: none !important;
        position: relative !important;
        transition: background-color 0.2s ease-in-out !important;
        vertical-align: middle !important;
    }
    .fe-toggle-btn:hover,
    a.fe-toggle-btn:hover {
        background-color: #0369a1 !important;
        text-decoration: none !important;
    }
    .fe-toggle-track {
        display: block !important;
        width: 100% !important;
        height: 100% !important;
        position: relative !important;
        pointer-events: none !important;
    }
    .fe-toggle-thumb {
        position: absolute !important;
        top: 0 !important;
        left: 0 !important;
        width: 14px !important;
        height: 14px !important;
        border-radius: 50% !important;
        background-color: #ffffff !important;
        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.3) !important;
        transform: translateX(18px) !important; /* Marcado por defecto */
        transition: transform 0.2s ease-in-out !important;
        pointer-events: none !important;
    }
    .fe-toggle-btn.fe-toggle-off,
    a.fe-toggle-btn.fe-toggle-off {
        background-color: #cbd5e1 !important;
    }
    .fe-toggle-btn.fe-toggle-off .fe-toggle-thumb {
        transform: translateX(0) !important;
    }

    /* Resaltado de campos pendientes (al pulsar completar información) */
    .fe-venta-container .fe-field-group.fe-field-pending .fe-input-group,
    .fe-venta-container .fe-field-pending .fe-input-group,
    .fe-modal-card .fe-field-group.fe-field-pending .fe-input-group,
    .fe-field-group.fe-field-pending .fe-input-group,
    .fe-field-pending .fe-input-group {
        border: 2px solid #f59e0b !important;
        background-color: #fffbeb !important;
        box-shadow: 0 0 0 3px rgba(245, 158, 11, 0.3) !important;
    }
    .fe-venta-container .fe-field-group.fe-field-pending .fe-field-label,
    .fe-field-pending .fe-field-label {
        color: #b45309 !important;
        font-weight: 700 !important;
    }
    .fe-venta-container .fe-field-group.fe-field-pending .fe-input-prefix,
    .fe-field-pending .fe-input-prefix {
        background-color: #fffbeb !important;
        color: #d97706 !important;
        border-right: 1px solid #fde68a !important;
    }
    .fe-venta-container .fe-field-group.fe-field-pending .fe-input-prefix svg,
    .fe-field-pending .fe-input-prefix svg {
        stroke: #d97706 !important;
        color: #d97706 !important;
    }
    .fe-venta-container .fe-field-group.fe-field-pending input.fe-control-inner,
    .fe-venta-container .fe-field-group.fe-field-pending select.fe-control-inner,
    .fe-field-pending .fe-control-inner {
        background-color: #fffbeb !important;
        color: #92400e !important;
    }

    /* Sub-bloque Empresa */
    .fe-sub-section {
        background: #f8fafc;
        border: 1px solid #e2e8f0;
        border-radius: 10px;
        padding: 16px;
        margin-bottom: 18px;
    }

    /* MODAL POPUP */
    .fe-modal-overlay {
        position: fixed;
        inset: 0;
        background: rgba(15, 23, 42, 0.55);
        z-index: 10500;
        display: flex;
        align-items: center;
        justify-content: center;
        padding: 16px;
        backdrop-filter: blur(2px);
    }
    .fe-modal-card {
        background: #ffffff;
        border-radius: 12px;
        width: 100%;
        max-width: 650px;
        max-height: 90vh;
        overflow-y: auto;
        box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2), 0 10px 10px -5px rgba(0, 0, 0, 0.1);
        border: 1px solid #cbd5e1;
        animation: feModalFadeIn 0.2s ease-out;
    }
    @keyframes feModalFadeIn {
        from { opacity: 0; transform: translateY(-12px); }
        to { opacity: 1; transform: translateY(0); }
    }
    .fe-modal-header {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        padding: 18px 20px 14px;
        border-bottom: 1px solid #e2e8f0;
        background: #f8fafc;
        border-top-left-radius: 12px;
        border-top-right-radius: 12px;
    }
    .fe-modal-title {
        margin: 0 0 4px 0;
        font-size: 16px;
        font-weight: 700;
        color: #0c4a6e;
        display: flex;
        align-items: center;
        gap: 8px;
    }
    .fe-modal-subtitle {
        margin: 0;
        font-size: 12px;
        color: #64748b;
    }
    .fe-modal-close {
        background: none;
        border: none;
        font-size: 24px;
        line-height: 1;
        color: #94a3b8;
        cursor: pointer;
        padding: 0 4px;
        transition: color 0.15s;
    }
    .fe-modal-close:hover { color: #0f172a; }
    .fe-modal-body { padding: 20px; }
    .fe-modal-grid {
        grid-template-columns: repeat(2, 1fr) !important;
        gap: 14px !important;
    }
    @media (max-width: 500px) {
        .fe-modal-grid { grid-template-columns: 1fr !important; }
    }
    .fe-modal-footer {
        display: flex;
        align-items: center;
        justify-content: flex-end;
        gap: 10px;
        padding: 14px 20px;
        border-top: 1px solid #e2e8f0;
        background: #f8fafc;
        border-bottom-left-radius: 12px;
        border-bottom-right-radius: 12px;
    }
    .fe-btn-cancelar {
        padding: 8px 16px;
        background: #ffffff;
        color: #475569;
        border: 1px solid #cbd5e1;
        border-radius: 6px;
        font-size: 13px;
        font-weight: 600;
        cursor: pointer;
    }
    .fe-btn-cancelar:hover { background: #f1f5f9; }
    .fe-btn-guardar {
        padding: 8px 18px;
        background: #0284c7;
        color: #ffffff;
        border: none;
        border-radius: 6px;
        font-size: 13px;
        font-weight: 700;
        cursor: pointer;
        box-shadow: 0 2px 6px rgba(2, 132, 199, 0.35);
    }
    .fe-btn-guardar:hover { background: #0369a1; }
    .fe-modal-error {
        display: block;
        color: #dc2626;
        font-size: 12px;
        margin-top: 10px;
        padding: 8px;
        background: #fef2f2;
        border: 1px solid #fecaca;
        border-radius: 6px;
    }

    /* Navegación por pasos (Step Bar) */
    .fe-steps-nav-bar {
        display: flex;
        align-items: center;
        gap: 12px;
        margin-bottom: 22px;
        padding: 6px;
        background: #f8fafc;
        border: 1px solid #e2e8f0;
        border-radius: 10px;
    }
    .fe-step-nav-btn {
        flex: 1;
        display: flex;
        align-items: center;
        gap: 12px;
        padding: 10px 14px;
        background: transparent;
        border: 2px solid transparent;
        border-radius: 8px;
        cursor: pointer;
        text-align: left;
        transition: all 0.2s ease-in-out;
    }
    .fe-step-nav-btn:hover {
        background: #ffffff;
        border-color: #bae6fd;
    }
    .fe-step-nav-btn.fe-step-nav-active {
        background: #ffffff;
        border-color: #0284c7;
        box-shadow: 0 2px 8px rgba(2, 132, 199, 0.12);
    }
    .fe-step-nav-num {
        display: flex;
        align-items: center;
        justify-content: center;
        width: 28px;
        height: 28px;
        border-radius: 50%;
        background: #e2e8f0;
        color: #475569;
        font-size: 13px;
        font-weight: 700;
        flex-shrink: 0;
    }
    .fe-step-nav-btn.fe-step-nav-active .fe-step-nav-num {
        background: #0284c7;
        color: #ffffff;
    }
    .fe-step-nav-text {
        display: flex;
        flex-direction: column;
    }
    .fe-step-nav-title {
        font-size: 13px;
        font-weight: 700;
        color: #0c4a6e;
        line-height: 1.2;
    }
    .fe-step-nav-subtitle {
        font-size: 11px;
        color: #64748b;
    }
    .fe-step-nav-divider {
        color: #cbd5e1;
        font-size: 14px;
        padding: 0 4px;
    }

    /* Barra de navegación de acciones */
    .fe-step-actions-bar {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 14px;
        margin-top: 24px;
        padding-top: 18px;
        border-top: 1px solid #e2e8f0;
        flex-wrap: wrap;
    }
    .fe-step-actions-hint {
        display: flex;
        align-items: center;
        gap: 8px;
        color: #64748b;
        font-size: 12.5px;
    }
    .fe-step-actions-right {
        display: flex;
        align-items: center;
        gap: 10px;
    }
    .fe-btn-nav-step {
        display: inline-flex;
        align-items: center;
        gap: 8px;
        padding: 9px 18px;
        font-size: 13px;
        font-weight: 700;
        border-radius: 6px;
        cursor: pointer;
        transition: all 0.15s ease-in-out;
    }
    .fe-btn-nav-primary {
        background: #0284c7;
        color: #ffffff;
        border: none;
        box-shadow: 0 2px 6px rgba(2, 132, 199, 0.3);
    }
    .fe-btn-nav-primary:hover {
        background: #0369a1;
    }
    .fe-btn-nav-secondary {
        background: #ffffff;
        color: #334155;
        border: 1px solid #cbd5e1;
    }
    .fe-btn-nav-secondary:hover {
        background: #f1f5f9;
    }
    .fe-btn-nav-check {
        background: #f0fdf4;
        color: #15803d;
        border: 1px solid #bbf7d0;
    }
    .fe-btn-nav-check:hover {
        background: #dcfce7;
    }

    /* Sección Documentos Efact */
    .fe-step2-header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        flex-wrap: wrap;
        gap: 12px;
        margin-bottom: 16px;
    }
    .fe-step2-subtitle {
        margin: 3px 0 0 0;
        font-size: 12.5px;
        color: #64748b;
    }
    .fe-solicitante-indicator {
        display: flex;
        align-items: center;
        gap: 6px;
        background: #e0f2fe;
        border: 1px solid #bae6fd;
        padding: 6px 14px;
        border-radius: 20px;
    }
    .fe-indicator-label {
        font-size: 11px;
        font-weight: 700;
        color: #0369a1;
        text-transform: uppercase;
    }
    .fe-indicator-badge {
        font-size: 12px;
        font-weight: 700;
        color: #0c4a6e;
    }
    .fe-docs-grid {
        display: grid;
        grid-template-columns: repeat(2, 1fr);
        gap: 16px;
        margin-top: 16px;
        margin-bottom: 20px;
    }
    @media (max-width: 860px) {
        .fe-docs-grid { grid-template-columns: 1fr; }
    }
    .fe-doc-card {
        background: #ffffff;
        border: 1px solid #cbd5e1;
        border-radius: 10px;
        padding: 16px;
        display: flex;
        flex-direction: column;
        justify-content: space-between;
        transition: all 0.2s ease;
    }
    .fe-doc-card:hover {
        border-color: #93c5fd;
        box-shadow: 0 4px 12px rgba(2, 132, 199, 0.08);
    }
    .fe-doc-card.fe-doc-card-pending {
        border: 2px solid #f59e0b !important;
        background-color: #fffbeb !important;
    }
    .fe-doc-header {
        display: flex;
        align-items: flex-start;
        gap: 12px;
        margin-bottom: 12px;
    }
    .fe-doc-icon {
        width: 36px;
        height: 36px;
        border-radius: 8px;
        background: #e0f2fe;
        color: #0284c7;
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 18px;
        flex-shrink: 0;
    }
    .fe-doc-title-wrap {
        flex: 1;
        min-width: 0;
    }
    .fe-doc-title {
        display: block;
        font-size: 13px;
        font-weight: 700;
        color: #0f172a;
        line-height: 1.25;
    }
    .fe-doc-desc {
        display: block;
        font-size: 11px;
        color: #64748b;
        margin-top: 2px;
    }
    .fe-doc-badge {
        font-size: 10px;
        font-weight: 700;
        padding: 2px 7px;
        border-radius: 4px;
        text-transform: uppercase;
        white-space: nowrap;
    }
    .fe-doc-badge-req {
        background: #fee2e2;
        color: #dc2626;
    }
    .fe-doc-badge-opt {
        background: #f1f5f9;
        color: #64748b;
    }

    /* Dropzone de carga */
    .fe-doc-dropzone {
        border: 2px dashed #93c5fd;
        background: #f8fbff;
        border-radius: 8px;
        padding: 18px 12px;
        text-align: center;
        cursor: pointer;
        transition: all 0.15s ease-in-out;
    }
    .fe-doc-dropzone:hover,
    .fe-doc-dropzone.fe-drop-hover {
        border-color: #0284c7;
        background: #eff6ff;
    }
    .fe-dz-prompt {
        display: flex;
        flex-direction: column;
        align-items: center;
        gap: 6px;
    }
    .fe-dz-icon {
        font-size: 26px;
        color: #0284c7;
    }
    .fe-dz-main-text {
        font-size: 12px;
        font-weight: 600;
        color: #334155;
    }
    .fe-dz-sub-text {
        font-size: 10.5px;
        color: #94a3b8;
    }
    .fe-dz-btn {
        margin-top: 6px;
        padding: 5px 12px;
        font-size: 11.5px;
        font-weight: 600;
        color: #0284c7;
        background: #ffffff;
        border: 1px solid #bae6fd;
        border-radius: 4px;
        cursor: pointer;
        pointer-events: none;
    }
    .fe-dz-preview {
        display: flex;
        align-items: center;
        gap: 10px;
        padding: 8px 12px;
        background: #f0fdf4;
        border: 1px solid #bbf7d0;
        border-radius: 6px;
        text-align: left;
    }
    .fe-prev-icon-success {
        font-size: 22px;
        color: #16a34a;
        flex-shrink: 0;
    }
    .fe-prev-info {
        flex: 1;
        min-width: 0;
        overflow: hidden;
    }
    .fe-prev-filename {
        display: block;
        font-size: 12px;
        font-weight: 600;
        color: #166534;
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
    }
    .fe-prev-filesize {
        display: block;
        font-size: 10.5px;
        color: #15803d;
    }
    .fe-btn-quitar-doc {
        background: transparent;
        border: none;
        color: #ef4444;
        font-size: 15px;
        cursor: pointer;
        padding: 4px 6px;
        border-radius: 4px;
    }
    .fe-btn-quitar-doc:hover {
        background: #fee2e2;
    }
</style>

<div id="pnlFirmaConfig" class="fe-venta-container">
    <asp:HiddenField ID="hfClienteId" runat="server" Value="0" />
    <asp:HiddenField ID="hfVigencia" runat="server" Value="10" />
    <asp:HiddenField ID="hfSolicitanteTipo" runat="server" Value="NATURAL_CEDULA" />
    <asp:HiddenField ID="hfPasoActivo" runat="server" Value="1" />
    <asp:HiddenField ID="hfCedulaFrontalBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfCedulaFrontalNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfCedulaPosteriorBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfCedulaPosteriorNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfSelfieCedulaBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfSelfieCedulaNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfRucFileBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfRucFileNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfArchivoAdicionalBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfArchivoAdicionalNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfVideoAceptacionBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfVideoAceptacionNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfNombramientoBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfNombramientoNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfConstitucionBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfConstitucionNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfCedulaRepresentanteBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfCedulaRepresentanteNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfAutorizacionBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfAutorizacionNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfAceptacionNombramientoBase64" runat="server" Value="" />
    <asp:HiddenField ID="hfAceptacionNombramientoNombre" runat="server" Value="" />
    <asp:HiddenField ID="hfEfactPayloadJson" runat="server" Value="" />

    <!-- 1. Header Principal -->
    <div class="fe-header-card">
        <div class="fe-header-icon-box">
            <svg width="26" height="26" style="width:26px;height:26px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"></path>
                <path d="M9 12l2 2 4-4"></path>
            </svg>
        </div>
        <div class="fe-header-text">
            <span class="fe-badge-sub">SERVICIO DE FIRMA ELECTRÓNICA</span>
            <h3 class="fe-header-title">Configura tu firma electrónica</h3>
            <p class="fe-header-desc">Selecciona el formato y la vigencia antes de completar los datos del titular.</p>
        </div>
    </div>

    <!-- Navegación por pasos (Step Bar) -->
    <div class="fe-steps-nav-bar">
        <button type="button" id="feStepTab1" class="fe-step-nav-btn fe-step-nav-active" onclick="feCambiarPaso(1); return false;">
            <span class="fe-step-nav-num">1</span>
            <div class="fe-step-nav-text">
                <span class="fe-step-nav-title">Configuración y Datos</span>
                <span class="fe-step-nav-subtitle">Vigencia y datos del titular</span>
            </div>
        </button>
        <div class="fe-step-nav-divider">
            <i class="fa fa-chevron-right"></i>
        </div>
        <button type="button" id="feStepTab2" class="fe-step-nav-btn" onclick="feNavegarAPaso(2); return false;">
            <span class="fe-step-nav-num">2</span>
            <div class="fe-step-nav-text">
                <span class="fe-step-nav-title">Solicitud del Servicio Efact</span>
                <span class="fe-step-nav-subtitle">Documentos y biometría</span>
            </div>
        </button>
    </div>

    <!-- Contenedor Paso 1: Configuración y Datos -->
    <div id="fePaso1Container" class="fe-paso-container">

    <!-- 2. Formato y Vigencia Grid -->
    <div class="fe-top-config-grid">
        <!-- Tipo de Firma -->
        <div class="fe-tipo-firma-col">
            <div class="fe-section-label-row">
                <span class="fe-section-label">TIPO DE FIRMA REQUERIDA <span class="fe-req">*</span></span>
                <span class="fe-section-tag">Servicio</span>
            </div>
            <div class="fe-format-card">
                <div class="fe-format-icon">
                    <svg width="20" height="20" style="width:20px;height:20px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path>
                        <polyline points="14 2 14 8 20 8"></polyline>
                        <line x1="16" y1="13" x2="8" y2="13"></line>
                        <line x1="16" y1="17" x2="8" y2="17"></line>
                    </svg>
                </div>
                <div class="fe-format-info">
                    <div class="fe-format-title">Archivo .P12</div>
                    <div class="fe-format-sub">Descargable para usarlo desde tu equipo.</div>
                </div>
                <div class="fe-format-check">
                    <svg width="18" height="18" style="width:18px;height:18px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="12" cy="12" r="10"></circle>
                        <polyline points="9 12 11.5 14.5 15.5 9.5"></polyline>
                    </svg>
                </div>
            </div>
        </div>

        <!-- Vigencia Requerida -->
        <div class="fe-vigencia-col">
            <div class="fe-section-label-row">
                <span class="fe-section-label">VIGENCIA REQUERIDA <span class="fe-req">*</span></span>
                <span class="fe-section-tag">Tiempo</span>
            </div>
            <div class="fe-vigencia-grid">
                <asp:LinkButton ID="btnVig7Dias" runat="server" CssClass="fe-vigencia-btn" OnClick="Vigencia_Click" CommandArgument="9">
                    <span class="fe-vig-duracion">7 días</span>
                    <span class="fe-vig-precio">$9.00</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnVig30Dias" runat="server" CssClass="fe-vigencia-btn" OnClick="Vigencia_Click" CommandArgument="12">
                    <span class="fe-vig-duracion">30 días</span>
                    <span class="fe-vig-precio">$12.00</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnVig1Anio" runat="server" CssClass="fe-vigencia-btn" OnClick="Vigencia_Click" CommandArgument="21">
                    <span class="fe-vig-duracion">1 año</span>
                    <span class="fe-vig-precio">$21.00</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnVig2Anios" runat="server" CssClass="fe-vigencia-btn" OnClick="Vigencia_Click" CommandArgument="31">
                    <span class="fe-vig-duracion">2 años</span>
                    <span class="fe-vig-precio">$31.00</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnVig3Anios" runat="server" CssClass="fe-vigencia-btn" OnClick="Vigencia_Click" CommandArgument="40">
                    <span class="fe-vig-duracion">3 años</span>
                    <span class="fe-vig-precio">$40.00</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnVig4Anios" runat="server" CssClass="fe-vigencia-btn" OnClick="Vigencia_Click" CommandArgument="49">
                    <span class="fe-vig-duracion">4 años</span>
                    <span class="fe-vig-precio">$49.00</span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnVig5Anios" runat="server" CssClass="fe-vigencia-btn" OnClick="Vigencia_Click" CommandArgument="57">
                    <span class="fe-vig-duracion">5 años</span>
                    <span class="fe-vig-precio">$57.00</span>
                </asp:LinkButton>
            </div>
            <div class="fe-vigencia-notice">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width:14px;height:14px;min-width:14px;display:block;flex-shrink:0;">
                    <circle cx="12" cy="12" r="10"></circle>
                    <line x1="12" y1="16" x2="12" y2="12"></line>
                    <line x1="12" y1="8" x2="12.01" y2="8"></line>
                </svg>
                <span>Precios sin IVA. El total final se mostrará en el pago con el IVA correspondiente.</span>
            </div>
        </div>
    </div>

    <!-- 3. Tipo de Solicitante Tabs -->
    <div class="fe-solicitante-row">
        <div class="fe-solicitante-tabs-grid">
            <asp:LinkButton ID="btnTabNaturalCedula" runat="server" CssClass="fe-solicitante-card" OnClick="TipoSolicitante_Click" CommandArgument="NATURAL_CEDULA">
                <div class="fe-sol-icon">
                    <svg width="20" height="20" style="width:20px;height:20px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <rect x="3" y="4" width="18" height="16" rx="2"></rect>
                        <circle cx="9" cy="10" r="2"></circle>
                        <line x1="15" y1="8" x2="17" y2="8"></line>
                        <line x1="15" y1="12" x2="17" y2="12"></line>
                        <line x1="7" y1="16" x2="17" y2="16"></line>
                    </svg>
                </div>
                <div class="fe-sol-text">
                    <span class="fe-sol-title">Persona natural con cédula</span>
                    <span class="fe-sol-sub">Certificado para una persona natural sin RUC.</span>
                </div>
                <div class="fe-sol-check">
                    <svg width="18" height="18" style="width:18px;height:18px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="12" cy="12" r="10"></circle>
                        <polyline points="9 12 11.5 14.5 15.5 9.5"></polyline>
                    </svg>
                </div>
            </asp:LinkButton>

            <asp:LinkButton ID="btnTabNaturalRuc" runat="server" CssClass="fe-solicitante-card" OnClick="TipoSolicitante_Click" CommandArgument="NATURAL_RUC">
                <div class="fe-sol-icon">
                    <svg width="20" height="20" style="width:20px;height:20px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <rect x="2" y="7" width="20" height="14" rx="2" ry="2"></rect>
                        <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16"></path>
                    </svg>
                </div>
                <div class="fe-sol-text">
                    <span class="fe-sol-title">Persona natural con RUC</span>
                    <span class="fe-sol-sub">Incluye RUC y su archivo de respaldo.</span>
                </div>
                <div class="fe-sol-check">
                    <svg width="18" height="18" style="width:18px;height:18px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="12" cy="12" r="10"></circle>
                        <polyline points="9 12 11.5 14.5 15.5 9.5"></polyline>
                    </svg>
                </div>
            </asp:LinkButton>

            <asp:LinkButton ID="btnTabRepresentanteLegal" runat="server" CssClass="fe-solicitante-card" OnClick="TipoSolicitante_Click" CommandArgument="REPRESENTANTE_LEGAL">
                <div class="fe-sol-icon">
                    <svg width="20" height="20" style="width:20px;height:20px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <rect x="4" y="2" width="16" height="20" rx="2" ry="2"></rect>
                        <line x1="9" y1="22" x2="9" y2="2"></line>
                        <line x1="8" y1="6" x2="8.01" y2="6"></line>
                        <line x1="16" y1="6" x2="16.01" y2="6"></line>
                        <line x1="8" y1="10" x2="8.01" y2="10"></line>
                        <line x1="16" y1="10" x2="16.01" y2="10"></line>
                        <line x1="8" y1="14" x2="8.01" y2="14"></line>
                        <line x1="16" y1="14" x2="16.01" y2="14"></line>
                        <line x1="8" y1="18" x2="8.01" y2="18"></line>
                        <line x1="16" y1="18" x2="16.01" y2="18"></line>
                    </svg>
                </div>
                <div class="fe-sol-text">
                    <span class="fe-sol-title">Representante legal</span>
                    <span class="fe-sol-sub">Incluye datos de empresa, RUC y documentos legales.</span>
                </div>
                <div class="fe-sol-check">
                    <svg width="18" height="18" style="width:18px;height:18px;display:block;" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="12" cy="12" r="10"></circle>
                        <polyline points="9 12 11.5 14.5 15.5 9.5"></polyline>
                    </svg>
                </div>
            </asp:LinkButton>
        </div>
    </div>

    <!-- 4. Alerta Sin RUC -->
    <asp:Panel ID="pnlAvisoSinRuc" runat="server" CssClass="fe-alert fe-alert-danger" Visible="false">
        <svg width="20" height="20" style="width:20px;height:20px;min-width:20px;max-width:20px;display:block;flex-shrink:0;" viewBox="0 0 24 24" fill="none" stroke="#ef4444" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="fe-alert-icon">
            <circle cx="12" cy="12" r="10"></circle>
            <line x1="12" y1="8" x2="12" y2="12"></line>
            <line x1="12" y1="16" x2="12.01" y2="16"></line>
        </svg>
        <div class="fe-alert-text">
            <strong>¡Importante! Esta firma no permite facturar electrónicamente.</strong>
            <span>Para facturar electrónicamente debes utilizar una firma con RUC.</span>
        </div>
    </asp:Panel>

    <!-- 5. Aviso de Información Precargada / Pendiente -->
    <asp:Panel ID="pnlAvisoIncompleto" runat="server" CssClass="fe-notice-banner fe-notice-warning" style="display:none;">
        <div class="fe-notice-left">
            <svg width="22" height="22" style="width:22px;height:22px;min-width:22px;max-width:22px;display:block;flex-shrink:0;" viewBox="0 0 24 24" fill="none" stroke="#f59e0b" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="fe-notice-icon">
                <circle cx="12" cy="12" r="10"></circle>
                <line x1="12" y1="8" x2="12" y2="12"></line>
                <line x1="12" y1="16" x2="12.01" y2="16"></line>
            </svg>
            <div>
                <div class="fe-notice-title">Falta completar información para solicitar la firma electrónica.</div>
                <div id="feAvisoIncompletoDetails" class="fe-notice-details">
                    <asp:Literal ID="litCamposFaltantesResumen" runat="server"></asp:Literal>
                </div>
            </div>
        </div>
        <button type="button" class="fe-btn-completar" onclick="if(window.feResaltarCamposPendientes) { window.feResaltarCamposPendientes(true); } else if(typeof feResaltarCamposPendientes === 'function') { feResaltarCamposPendientes(true); } return false;">
            <i class="fa fa-pencil"></i> Completar información pendiente
        </button>
    </asp:Panel>

    <asp:Panel ID="pnlAvisoCompleto" runat="server" CssClass="fe-notice-banner fe-notice-success" style="display:none;">
        <div class="fe-notice-left">
            <svg width="22" height="22" style="width:22px;height:22px;min-width:22px;max-width:22px;display:block;flex-shrink:0;" viewBox="0 0 24 24" fill="none" stroke="#22c55e" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="fe-notice-icon-success">
                <circle cx="12" cy="12" r="10"></circle>
                <polyline points="9 12 11.5 14.5 15.5 9.5"></polyline>
            </svg>
            <div>
                <div class="fe-notice-title fe-notice-title-success">Información completa para la solicitud de firma electrónica.</div>
                <div class="fe-notice-desc">Todos los datos obligatorios del solicitante se encuentran registrados en el sistema.</div>
            </div>
        </div>
        <button type="button" class="fe-btn-editar" onclick="feAbrirModalCompletar(); return false;">
            <i class="fa fa-edit"></i> Ver / Modificar datos
        </button>
    </asp:Panel>

    <!-- 6. Formulario de Datos -->
    <div class="fe-form-section">
        <!-- Bloque Empresa (solo Representante Legal) -->
        <asp:Panel ID="pnlDatosEmpresa" runat="server" Visible="false" CssClass="fe-sub-section">
            <div class="fe-form-section-header">
                <span class="fe-section-pill">DATOS DE LA EMPRESA</span>
                <h4 class="fe-form-section-title">Información corporativa</h4>
            </div>
            <div class="fe-form-grid">
                <div class="fe-field-group">
                    <div class="fe-field-top">
                        <label class="fe-field-label">RUC de la empresa <span class="fe-req">*</span></label>
                        <span class="fe-field-pill">Empresa</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-building"></i></span>
                        <asp:TextBox ID="txtEmpresaRuc" runat="server" CssClass="fe-control-inner" MaxLength="13" placeholder="1790000000001"></asp:TextBox>
                    </div>
                </div>

                <div class="fe-field-group fe-span-2">
                    <div class="fe-field-top">
                        <label class="fe-field-label">Razón social de la empresa <span class="fe-req">*</span></label>
                        <span class="fe-field-pill">Empresa</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-briefcase"></i></span>
                        <asp:TextBox ID="txtEmpresaRazonSocial" runat="server" CssClass="fe-control-inner" MaxLength="200" placeholder="NOMBRE DE LA EMPRESA S.A."></asp:TextBox>
                    </div>
                </div>

                <div class="fe-field-group">
                    <div class="fe-field-top">
                        <label class="fe-field-label">Departamento / Área</label>
                        <span class="fe-field-pill fe-pill-opt">Opcional</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-sitemap"></i></span>
                        <asp:TextBox ID="txtEmpresaDepartamento" runat="server" CssClass="fe-control-inner" MaxLength="50" placeholder="Ej: Gerencia"></asp:TextBox>
                    </div>
                </div>

                <div class="fe-field-group">
                    <div class="fe-field-top">
                        <label class="fe-field-label">Cargo <span class="fe-req">*</span></label>
                        <span class="fe-field-pill">Empresa</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-id-badge"></i></span>
                        <asp:TextBox ID="txtEmpresaCargo" runat="server" CssClass="fe-control-inner" MaxLength="50" placeholder="Gerente General"></asp:TextBox>
                    </div>
                </div>

                <div class="fe-field-group fe-span-3">
                    <div class="fe-field-top">
                        <label class="fe-field-label">Motivo de firma</label>
                        <span class="fe-field-pill fe-pill-opt">Opcional</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-info-circle"></i></span>
                        <asp:TextBox ID="txtEmpresaMotivo" runat="server" CssClass="fe-control-inner" MaxLength="100" placeholder="Trámites tributarios y legales"></asp:TextBox>
                    </div>
                </div>
            </div>
        </asp:Panel>

        <!-- Bloque Datos Personales / Solicitante -->
        <div class="fe-form-section-header">
            <span class="fe-section-pill">DATOS PERSONALES</span>
            <h4 class="fe-form-section-title" id="lblTituloStep3" runat="server">Completa la información del solicitante</h4>
        </div>

        <div class="fe-form-grid">
            <!-- Bloque Exclusivo Representante Legal (Campos del Representante) -->
            <asp:Panel ID="pnlInfoRepresentanteLegal" runat="server" Visible="false" CssClass="fe-span-all" style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px 16px; margin-bottom: 6px;">
                <div class="fe-field-group">
                    <div class="fe-field-top">
                        <label class="fe-field-label">TIPO DE DOCUMENTO <span class="fe-req">*</span></label>
                        <span class="fe-field-pill">Representante</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-id-card-o"></i></span>
                        <asp:DropDownList ID="ddlTipoDocRepresentante" runat="server" CssClass="fe-control-inner">
                            <asp:ListItem Value="CEDULA">Cédula</asp:ListItem>
                            <asp:ListItem Value="PASAPORTE">Pasaporte</asp:ListItem>
                            <asp:ListItem Value="RUC">RUC</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                </div>

                <div class="fe-field-group">
                    <div class="fe-field-top">
                        <label class="fe-field-label">IDENTIFICACIÓN <span class="fe-req">*</span></label>
                        <span class="fe-field-pill">Representante</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-id-badge"></i></span>
                        <asp:TextBox ID="txtIdentificacionRepresentante" runat="server" CssClass="fe-control-inner" MaxLength="20" placeholder="Ej: AB1234567" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                    </div>
                </div>

                <div class="fe-field-group">
                    <div class="fe-field-top">
                        <label class="fe-field-label">NOMBRES DEL REPRESENTANTE <span class="fe-req">*</span></label>
                        <span class="fe-field-pill">Representante</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-user"></i></span>
                        <asp:TextBox ID="txtNombresRepresentante" runat="server" CssClass="fe-control-inner" MaxLength="100" placeholder="Nombres del representante" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                    </div>
                </div>

                <div class="fe-field-group">
                    <div class="fe-field-top">
                        <label class="fe-field-label">APELLIDOS DEL REPRESENTANTE <span class="fe-req">*</span></label>
                        <span class="fe-field-pill">Representante</span>
                    </div>
                    <div class="fe-input-group">
                        <span class="fe-input-prefix"><i class="fa fa-user"></i></span>
                        <asp:TextBox ID="txtApellidosRepresentante" runat="server" CssClass="fe-control-inner" MaxLength="100" placeholder="Apellidos del representante" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                    </div>
                </div>
            </asp:Panel>

            <!-- Row 1, Col 1: Tipo Documento -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">TIPO DE DOCUMENTO <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Identidad</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-id-card-o"></i></span>
                    <asp:DropDownList ID="ddlTipoDocumento" runat="server" CssClass="fe-control-inner" AutoPostBack="true" OnSelectedIndexChanged="TipoDocumento_Changed">
                        <asp:ListItem Value="CEDULA">Cédula</asp:ListItem>
                        <asp:ListItem Value="RUC">RUC</asp:ListItem>
                        <asp:ListItem Value="PASAPORTE">Pasaporte</asp:ListItem>
                    </asp:DropDownList>
                </div>
            </div>

            <!-- Row 1, Col 2: Identificación -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">IDENTIFICACIÓN <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Documento</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-id-badge"></i></span>
                    <asp:TextBox ID="txtNumeroIdentificacion" runat="server" CssClass="fe-control-inner" MaxLength="20" placeholder="Ej: 1752283042" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                </div>
            </div>

            <!-- Row 1, Col 3 & 4: POSEE RUC? (Visible solo en Persona natural con RUC) -->
            <div class="fe-field-group fe-span-2" id="divRucSolicitante" runat="server" visible="false">
                <div class="fe-field-top">
                    <label class="fe-field-label" style="cursor:pointer;" onclick="var b=document.getElementById('<%= btnTogglePoseeRuc.ClientID %>'); if(b) b.click();">POSEE RUC?</label>
                    <asp:LinkButton ID="btnTogglePoseeRuc" runat="server" CssClass="fe-toggle-btn fe-toggle-active rfdPreventDecorating" OnClick="TipoSolicitante_Click" CommandArgument="NATURAL_CEDULA" ToolTip="Desactivar para cambiar a Persona natural con cédula" OnClientClick="var th=this.querySelector('.fe-toggle-thumb'); if(th) th.style.transform='translateX(0)'; this.style.backgroundColor='#cbd5e1';">
                        <span class="fe-toggle-track">
                            <span class="fe-toggle-thumb"></span>
                        </span>
                    </asp:LinkButton>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-id-card-o"></i></span>
                    <asp:TextBox ID="txtRucSolicitante" runat="server" CssClass="fe-control-inner" MaxLength="13" placeholder="Ingrese los 13 digitos del RUC"></asp:TextBox>
                </div>
            </div>

            <!-- Código Dactilar -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">CÓDIGO DACTILAR <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Cédula</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix">
                        <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                            <path d="M12 2a10 10 0 0 0-10 10c0 4.42 2.87 8.17 6.84 9.5"></path>
                            <path d="M12 6a6 6 0 0 0-6 6c0 3.31 2.69 6 6 6s6-2.69 6-6"></path>
                            <path d="M12 10a2 2 0 0 0-2 2c0 2 1 3 2 4"></path>
                            <path d="M16 12a4 4 0 0 1-4 4"></path>
                        </svg>
                    </span>
                    <asp:TextBox ID="txtCodigoDactilar" runat="server" CssClass="fe-control-inner" MaxLength="10" placeholder="Ej: A1234B5678" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();" onkeyup="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();" onchange="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                </div>
            </div>

            <!-- Row 1, Col 4: Nombres -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">NOMBRES <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Personal</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-user-o"></i></span>
                    <asp:TextBox ID="txtNombres" runat="server" CssClass="fe-control-inner" MaxLength="120" placeholder="Nombres completos" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                </div>
            </div>

            <!-- Row 2, Col 1: Primer Apellido -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">PRIMER APELLIDO <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Personal</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-user-o"></i></span>
                    <asp:TextBox ID="txtApellidoP" runat="server" CssClass="fe-control-inner" MaxLength="60" placeholder="Primer apellido" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                </div>
            </div>

            <!-- Row 2, Col 2: Segundo Apellido -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">SEGUNDO APELLIDO</label>
                    <span class="fe-field-pill fe-pill-opt">Opcional</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-user-o"></i></span>
                    <asp:TextBox ID="txtApellidoM" runat="server" CssClass="fe-control-inner" MaxLength="60" placeholder="Segundo apellido"></asp:TextBox>
                </div>
            </div>

            <!-- Row 2, Col 3: Fecha de Nacimiento -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">FECHA DE NACIMIENTO <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Edad</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-calendar-o"></i></span>
                    <asp:TextBox ID="txtFechaNacimiento" runat="server" CssClass="fe-control-inner" TextMode="Date" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes(); if(window.feActualizarVisibilidadRucDoc) window.feActualizarVisibilidadRucDoc();" onchange="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes(); if(window.feActualizarVisibilidadRucDoc) window.feActualizarVisibilidadRucDoc();"></asp:TextBox>
                    <div id="feNoticeTerceraEdad" style="display:none; margin-top:4px; font-size:11px; color:#b45309; font-weight:600;">
                        <i class="fa fa-info-circle"></i> Titular de tercera edad (&ge; 65 años): Se requerirá Video de aceptación en el Paso 2.
                    </div>
                </div>
            </div>

            <!-- Row 2, Col 4: Sexo -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">SEXO <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Perfil</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-venus-mars"></i></span>
                    <asp:DropDownList ID="ddlSexo" runat="server" CssClass="fe-control-inner" onchange="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();">
                        <asp:ListItem Value="">-- Seleccione --</asp:ListItem>
                        <asp:ListItem Value="M">Masculino</asp:ListItem>
                        <asp:ListItem Value="F">Femenino</asp:ListItem>
                    </asp:DropDownList>
                </div>
            </div>

            <!-- Row 3, Col 1: Nacionalidad -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">NACIONALIDAD <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Catálogo</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-globe"></i></span>
                    <asp:DropDownList ID="ddlNacionalidad" runat="server" CssClass="fe-control-inner">
                        <asp:ListItem Value="ECUATORIANA" Selected="True">ECUATORIANA</asp:ListItem>
                        <asp:ListItem Value="EXTRANJERA">EXTRANJERA</asp:ListItem>
                    </asp:DropDownList>
                </div>
            </div>

            <!-- Row 3, Col 2: Celular -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">CELULAR <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Contacto</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-mobile" style="font-size:18px;"></i></span>
                    <asp:TextBox ID="txtCelular" runat="server" CssClass="fe-control-inner" MaxLength="10" placeholder="Ej: 0978879622" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                </div>
            </div>

            <!-- Row 3, Col 3: Correo Principal -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">CORREO PRINCIPAL <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Contacto</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-envelope-o"></i></span>
                    <asp:TextBox ID="txtCorreo" runat="server" CssClass="fe-control-inner" TextMode="Email" MaxLength="100" placeholder="correo@ejemplo.com" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                </div>
            </div>

            <!-- Row 3, Col 4: Teléfono Secundario -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">TELÉFONO SECUNDARIO</label>
                    <span class="fe-field-pill fe-pill-opt">Opcional</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-phone"></i></span>
                    <asp:TextBox ID="txtTelefonoSecundario" runat="server" CssClass="fe-control-inner" MaxLength="15" placeholder="Teléfono fijo"></asp:TextBox>
                </div>
            </div>

            <!-- Row 4, Col 1: Correo Secundario -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">CORREO SECUNDARIO</label>
                    <span class="fe-field-pill fe-pill-opt">Opcional</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-envelope-o"></i></span>
                    <asp:TextBox ID="txtCorreoSecundario" runat="server" CssClass="fe-control-inner" TextMode="Email" MaxLength="100" placeholder="correo@ejemplo.com"></asp:TextBox>
                </div>
            </div>

            <!-- Row 4, Col 2: Provincia -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">PROVINCIA <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Seleccione</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-map-marker"></i></span>
                    <asp:DropDownList ID="ddlProvincia" runat="server" CssClass="fe-control-inner" AutoPostBack="true" OnSelectedIndexChanged="Provincia_Changed">
                    </asp:DropDownList>
                </div>
            </div>

            <!-- Row 4, Col 3: Cantón -->
            <div class="fe-field-group">
                <div class="fe-field-top">
                    <label class="fe-field-label">CANTÓN <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Seleccione</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix"><i class="fa fa-building-o"></i></span>
                    <asp:DropDownList ID="ddlCanton" runat="server" CssClass="fe-control-inner" onchange="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();">
                    </asp:DropDownList>
                </div>
            </div>

            <!-- Spacer para alinear 4 columnas en Cédula -->
            <div class="fe-field-group fe-spacer-col" id="divSpacerRow4" runat="server"></div>

            <!-- Row 5: Dirección domiciliaria (spans 4 cols) -->
            <div class="fe-field-group fe-span-all">
                <div class="fe-field-top">
                    <label class="fe-field-label">DIRECCIÓN <span class="fe-req">*</span></label>
                    <span class="fe-field-pill">Domicilio</span>
                </div>
                <div class="fe-input-group">
                    <span class="fe-input-prefix">
                        <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                            <circle cx="12" cy="12" r="10"></circle>
                            <line x1="22" y1="12" x2="18" y2="12"></line>
                            <line x1="6" y1="12" x2="2" y2="12"></line>
                            <line x1="12" y1="6" x2="12" y2="2"></line>
                            <line x1="12" y1="22" x2="12" y2="18"></line>
                        </svg>
                    </span>
                    <asp:TextBox ID="txtDireccion" runat="server" CssClass="fe-control-inner" MaxLength="300" placeholder="Calle principal y secundaria" oninput="if(window.feActualizarBannerPendientes) window.feActualizarBannerPendientes();"></asp:TextBox>
                </div>
            </div>
        </div>
    </div>

        <!-- Barra de navegación inferior Paso 1 -->
        <div class="fe-step-actions-bar">
            <div class="fe-step-actions-hint">
                <i class="fa fa-info-circle" style="color:#0284c7;font-size:15px;"></i>
                <span><strong>Paso 1 de 2:</strong> Complete los datos del solicitante y avance a la carga de requisitos para Efact.</span>
            </div>
            <button type="button" id="feBtnSiguientePaso1" class="fe-btn-nav-step fe-btn-nav-primary" onclick="feAvanzarASolicitudEfact(); return false;">
                <span>Siguiente: Solicitud Efact</span>
                <i class="fa fa-arrow-right"></i>
            </button>
        </div>
    </div>
    <!-- Fin Contenedor Paso 1 -->

    <!-- Contenedor Paso 2: Solicitud del Servicio Efact -->
    <div id="fePaso2Container" class="fe-paso-container" style="display: none;">
        <div class="fe-form-section-header fe-step2-header">
            <div class="fe-step2-header-info">
                <span class="fe-section-pill">SOLICITUD EFACT</span>
                <h4 class="fe-form-section-title">Requisitos y Documentación para Efact</h4>
                <p class="fe-step2-subtitle">Adjunte los documentos y biometría necesarios para solicitar la emisión del certificado digital.</p>
            </div>
            <div class="fe-solicitante-indicator">
                <span class="fe-indicator-label">Modalidad:</span>
                <span id="feBadgeModoSolicitante" class="fe-indicator-badge">Persona Natural</span>
            </div>
        </div>

        <div id="feAlertaModoDocs" class="fe-alert fe-alert-info">
            <i class="fa fa-info-circle fe-alert-icon"></i>
            <div class="fe-alert-text">
                <strong>Modalidad de solicitud:</strong> Adjunte los documentos requeridos a continuación para preparar la solicitud.
            </div>
        </div>

        <!-- Grid de Tarjetas de Documentos Efact -->
        <div class="fe-docs-grid">
            <!-- 1. Documento de Identificación Frontal -->
            <div class="fe-doc-card" id="cardDocCedulaFrontal">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-id-card-o"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Documento de Identificación Frontal</span>
                        <span class="fe-doc-desc">Foto legible del anverso de la cédula o documento.</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzCedulaFrontal" onclick="feSeleccionarArchivo('CedulaFrontal');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'CedulaFrontal', this);">
                    <input type="file" id="feFileInp_CedulaFrontal" accept=".jpg,.jpeg,.png,.pdf,image/jpeg,image/png,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'CedulaFrontal');" />
                    <div class="fe-dz-prompt" id="promptCedulaFrontal">
                        <i class="fa fa-cloud-upload fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el archivo aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formatos: JPG, PNG, PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar archivo</button>
                    </div>
                    <div class="fe-dz-preview" id="prevCedulaFrontal" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameCedulaFrontal">-</span>
                            <span class="fe-prev-filesize" id="sizeCedulaFrontal">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('CedulaFrontal');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- 2. Documento de Identificación Posterior -->
            <div class="fe-doc-card" id="cardDocCedulaPosterior">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-id-card"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Documento de Identificación Posterior</span>
                        <span class="fe-doc-desc">Foto legible del reverso de la cédula o documento.</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzCedulaPosterior" onclick="feSeleccionarArchivo('CedulaPosterior');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'CedulaPosterior', this);">
                    <input type="file" id="feFileInp_CedulaPosterior" accept=".jpg,.jpeg,.png,.pdf,image/jpeg,image/png,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'CedulaPosterior');" />
                    <div class="fe-dz-prompt" id="promptCedulaPosterior">
                        <i class="fa fa-cloud-upload fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el archivo aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formatos: JPG, PNG, PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar archivo</button>
                    </div>
                    <div class="fe-dz-preview" id="prevCedulaPosterior" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameCedulaPosterior">-</span>
                            <span class="fe-prev-filesize" id="sizeCedulaPosterior">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('CedulaPosterior');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- 3. Selfie sosteniendo su documento -->
            <div class="fe-doc-card" id="cardDocSelfie">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-camera"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Selfie sosteniendo su documento</span>
                        <span class="fe-doc-desc">Foto nítida del rostro sosteniendo el documento de identidad.</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzSelfieCedula" onclick="feSeleccionarArchivo('SelfieCedula');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'SelfieCedula', this);">
                    <input type="file" id="feFileInp_SelfieCedula" accept=".jpg,.jpeg,.png,image/jpeg,image/png" style="display:none;" onchange="feHandleFileSelect(this, 'SelfieCedula');" />
                    <div class="fe-dz-prompt" id="promptSelfieCedula">
                        <i class="fa fa-camera fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra la foto aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formatos: JPG, PNG (Imagen) · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar foto</button>
                    </div>
                    <div class="fe-dz-preview" id="prevSelfieCedula" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameSelfieCedula">-</span>
                            <span class="fe-prev-filesize" id="sizeSelfieCedula">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('SelfieCedula');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- 4. Copia de RUC (Condicional: Visible y obligatorio SOLO en Persona Natural con RUC) -->
            <div class="fe-doc-card" id="cardDocRuc" style="display:none;" runat="server" ClientIDMode="Static">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-file-pdf-o"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Copia de RUC</span>
                        <span class="fe-doc-desc">Documento del RUC actualizado emitido por el SRI (formato PDF).</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio (con RUC)</span>
                </div>
                <div class="fe-doc-dropzone" id="dzRucFile" onclick="feSeleccionarArchivo('RucFile');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'RucFile', this);">
                    <input type="file" id="feFileInp_RucFile" accept=".pdf,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'RucFile');" />
                    <div class="fe-dz-prompt" id="promptRucFile">
                        <i class="fa fa-file-pdf-o fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el RUC en PDF aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formato: PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar PDF</button>
                    </div>
                    <div class="fe-dz-preview" id="prevRucFile" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameRucFile">-</span>
                            <span class="fe-prev-filesize" id="sizeRucFile">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('RucFile');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- Nombramiento del representante (Sociedad) -->
            <div class="fe-doc-card" id="cardDocNombramiento" runat="server" ClientIDMode="Static" style="display:none;">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-file-text-o"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Nombramiento del Representante</span>
                        <span class="fe-doc-desc">Nombramiento vigente inscrito en el registro correspondiente (PDF).</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzNombramiento" onclick="feSeleccionarArchivo('Nombramiento');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'Nombramiento', this);">
                    <input type="file" id="feFileInp_Nombramiento" accept=".pdf,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'Nombramiento');" />
                    <div class="fe-dz-prompt" id="promptNombramiento">
                        <i class="fa fa-file-text-o fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el archivo aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formato: PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar archivo</button>
                    </div>
                    <div class="fe-dz-preview" id="prevNombramiento" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameNombramiento">-</span>
                            <span class="fe-prev-filesize" id="sizeNombramiento">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('Nombramiento');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- Constitución de la compañía (Sociedad) -->
            <div class="fe-doc-card" id="cardDocConstitucion" runat="server" ClientIDMode="Static" style="display:none;">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-building-o"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Constitución de la Compañía</span>
                        <span class="fe-doc-desc">Escritura de constitución o documento equivalente (PDF).</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzConstitucion" onclick="feSeleccionarArchivo('Constitucion');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'Constitucion', this);">
                    <input type="file" id="feFileInp_Constitucion" accept=".pdf,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'Constitucion');" />
                    <div class="fe-dz-prompt" id="promptConstitucion">
                        <i class="fa fa-building-o fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el archivo aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formato: PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar archivo</button>
                    </div>
                    <div class="fe-dz-preview" id="prevConstitucion" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameConstitucion">-</span>
                            <span class="fe-prev-filesize" id="sizeConstitucion">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('Constitucion');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- Documento de Identificación del Representante Legal (Sociedad) -->
            <div class="fe-doc-card" id="cardDocCedulaRepresentante" runat="server" ClientIDMode="Static" style="display:none;">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-id-card"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">ID del Representante Legal</span>
                        <span class="fe-doc-desc">Documento de identificación (frontal y posterior) en un solo archivo PDF o imagen.</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzCedulaRepresentante" onclick="feSeleccionarArchivo('CedulaRepresentante');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'CedulaRepresentante', this);">
                    <input type="file" id="feFileInp_CedulaRepresentante" accept=".jpg,.jpeg,.png,.pdf,image/jpeg,image/png,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'CedulaRepresentante');" />
                    <div class="fe-dz-prompt" id="promptCedulaRepresentante">
                        <i class="fa fa-id-card fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el archivo aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formatos: JPG, PNG, PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar archivo</button>
                    </div>
                    <div class="fe-dz-preview" id="prevCedulaRepresentante" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameCedulaRepresentante">-</span>
                            <span class="fe-prev-filesize" id="sizeCedulaRepresentante">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('CedulaRepresentante');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- Autorización del Representante (Sociedad) -->
            <div class="fe-doc-card" id="cardDocAutorizacion" runat="server" ClientIDMode="Static" style="display:none;">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-check-square-o"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Autorización del Representante</span>
                        <span class="fe-doc-desc">Autorización firmada por el representante legal (PDF).</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzAutorizacion" onclick="feSeleccionarArchivo('Autorizacion');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'Autorizacion', this);">
                    <input type="file" id="feFileInp_Autorizacion" accept=".pdf,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'Autorizacion');" />
                    <div class="fe-dz-prompt" id="promptAutorizacion">
                        <i class="fa fa-check-square-o fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra la autorización en PDF aquí</span>
                        <span class="fe-dz-sub-text">Formato: PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar PDF</button>
                    </div>
                    <div class="fe-dz-preview" id="prevAutorizacion" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameAutorizacion">-</span>
                            <span class="fe-prev-filesize" id="sizeAutorizacion">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('Autorizacion');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- Aceptación de Nombramiento (Sociedad) -->
            <div class="fe-doc-card" id="cardDocAceptacionNombramiento" runat="server" ClientIDMode="Static" style="display:none;">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-certificate"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Aceptación de Nombramiento</span>
                        <span class="fe-doc-desc">Documento de aceptación de nombramiento debidamente inscrito (PDF).</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req">Obligatorio</span>
                </div>
                <div class="fe-doc-dropzone" id="dzAceptacionNombramiento" onclick="feSeleccionarArchivo('AceptacionNombramiento');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'AceptacionNombramiento', this);">
                    <input type="file" id="feFileInp_AceptacionNombramiento" accept=".pdf,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'AceptacionNombramiento');" />
                    <div class="fe-dz-prompt" id="promptAceptacionNombramiento">
                        <i class="fa fa-certificate fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el archivo aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formato: PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar archivo</button>
                    </div>
                    <div class="fe-dz-preview" id="prevAceptacionNombramiento" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameAceptacionNombramiento">-</span>
                            <span class="fe-prev-filesize" id="sizeAceptacionNombramiento">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('AceptacionNombramiento');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- Video de Aceptación (Tercera Edad >= 65 años) -->
            <div class="fe-doc-card" id="cardDocVideoAceptacion" runat="server" ClientIDMode="Static" style="display:none;">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-video-camera"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Video de Aceptación</span>
                        <span class="fe-doc-desc">Video de aceptación requerido para personas de tercera edad (>= 65 años).</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-req" id="badgeVideoAceptacion">Obligatorio (>= 65)</span>
                </div>
                <div class="fe-doc-dropzone" id="dzVideoAceptacion" onclick="feSeleccionarArchivo('VideoAceptacion');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'VideoAceptacion', this);">
                    <input type="file" id="feFileInp_VideoAceptacion" accept=".mp4,.webm,.mov,.avi,video/mp4,video/webm,video/quicktime,video/x-msvideo" style="display:none;" onchange="feHandleFileSelect(this, 'VideoAceptacion');" />
                    <div class="fe-dz-prompt" id="promptVideoAceptacion">
                        <i class="fa fa-video-camera fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra el video aquí o haz clic para examinar</span>
                        <span class="fe-dz-sub-text">Formatos: MP4, WEBM, MOV, AVI · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar video</button>
                    </div>
                    <div class="fe-dz-preview" id="prevVideoAceptacion" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameVideoAceptacion">-</span>
                            <span class="fe-prev-filesize" id="sizeVideoAceptacion">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('VideoAceptacion');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>

            <!-- 5. Documentos Adicionales (Opcional) -->
            <div class="fe-doc-card" id="cardDocAdicional">
                <div class="fe-doc-header">
                    <div class="fe-doc-icon"><i class="fa fa-paperclip"></i></div>
                    <div class="fe-doc-title-wrap">
                        <span class="fe-doc-title">Documentos Adicionales</span>
                        <span class="fe-doc-desc">Documentación de respaldo adicional si aplica.</span>
                    </div>
                    <span class="fe-doc-badge fe-doc-badge-opt">Opcional</span>
                </div>
                <div class="fe-doc-dropzone" id="dzArchivoAdicional" onclick="feSeleccionarArchivo('ArchivoAdicional');" ondragover="feOnDragOver(event, this);" ondragleave="feOnDragLeave(event, this);" ondrop="feOnDrop(event, 'ArchivoAdicional', this);">
                    <input type="file" id="feFileInp_ArchivoAdicional" accept=".jpg,.jpeg,.png,.pdf,image/jpeg,image/png,application/pdf" style="display:none;" onchange="feHandleFileSelect(this, 'ArchivoAdicional');" />
                    <div class="fe-dz-prompt" id="promptArchivoAdicional">
                        <i class="fa fa-cloud-upload fe-dz-icon"></i>
                        <span class="fe-dz-main-text">Arrastra documentos de respaldo aquí</span>
                        <span class="fe-dz-sub-text">Formatos: JPG, PNG, PDF · Máx. 10 MB</span>
                        <button type="button" class="fe-dz-btn">Examinar archivo</button>
                    </div>
                    <div class="fe-dz-preview" id="prevArchivoAdicional" style="display:none;">
                        <i class="fa fa-check-circle fe-prev-icon-success"></i>
                        <div class="fe-prev-info">
                            <span class="fe-prev-filename" id="nameArchivoAdicional">-</span>
                            <span class="fe-prev-filesize" id="sizeArchivoAdicional">-</span>
                        </div>
                        <button type="button" class="fe-btn-quitar-doc" onclick="event.stopPropagation(); feQuitarArchivo('ArchivoAdicional');" title="Quitar archivo">
                            <i class="fa fa-times"></i>
                        </button>
                    </div>
                </div>
            </div>
        </div>

        <!-- Avisos de Validación y Estado de Preparación Efact -->
        <asp:Panel ID="pnlEfactDocsError" runat="server" CssClass="fe-alert fe-alert-danger" Visible="false">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#ef4444" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="fe-alert-icon">
                <circle cx="12" cy="12" r="10"></circle>
                <line x1="12" y1="8" x2="12" y2="12"></line>
                <line x1="12" y1="16" x2="12.01" y2="16"></line>
            </svg>
            <div class="fe-alert-text">
                <strong>Documentos pendientes para la solicitud Efact:</strong>
                <asp:Literal ID="litEfactDocsError" runat="server"></asp:Literal>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlEfactDocsExito" runat="server" CssClass="fe-notice-banner fe-notice-success" Visible="false">
            <div class="fe-notice-left">
                <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="#22c55e" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="fe-notice-icon-success">
                    <circle cx="12" cy="12" r="10"></circle>
                    <polyline points="9 12 11.5 14.5 15.5 9.5"></polyline>
                </svg>
                <div>
                    <div class="fe-notice-title fe-notice-title-success">Estructura de solicitud Efact preparada.</div>
                    <div class="fe-notice-desc">
                        <asp:Literal ID="litEfactDocsExito" runat="server">Los datos y documentos Base64 se encuentran listos para el servicio de Efact.</asp:Literal>
                    </div>
                </div>
            </div>
        </asp:Panel>

        <!-- Barra de acciones inferior Paso 2 -->
        <div class="fe-step-actions-bar">
            <button type="button" class="fe-btn-nav-step fe-btn-nav-secondary" onclick="feCambiarPaso(1); return false;">
                <i class="fa fa-arrow-left"></i>
                <span>Anterior: Datos del Titular</span>
            </button>
            <div class="fe-step-actions-right">
                <button type="button" class="fe-btn-nav-step fe-btn-nav-check" onclick="feVerificarEstadoDocsEfact(true); return false;">
                    <i class="fa fa-check"></i>
                    <span>Verificar Documentos</span>
                </button>
                <asp:Button ID="btnValidarPrepararEfact" runat="server" Text="Preparar Solicitud Efact" CssClass="fe-btn-nav-step fe-btn-nav-primary" OnClick="ValidarPrepararEfact_Click" CausesValidation="false" />
            </div>
        </div>
    </div>
    <!-- Fin Contenedor Paso 2 -->
    <div id="feModalOverlay" class="fe-modal-overlay" style="display: none;">
        <div class="fe-modal-card">
            <div class="fe-modal-header">
                <div>
                    <h3 class="fe-modal-title">
                        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#0284c7" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width:20px;height:20px;min-width:20px;display:block;flex-shrink:0;">
                            <path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"></path>
                            <line x1="12" y1="9" x2="12" y2="13"></line>
                            <line x1="12" y1="17" x2="12.01" y2="17"></line>
                        </svg>
                        Completar información para firma electrónica
                    </h3>
                    <p class="fe-modal-subtitle">Complete únicamente los datos obligatorios pendientes para continuar con la solicitud.</p>
                </div>
                <button type="button" class="fe-modal-close" onclick="feCerrarModalCompletar(); return false;">&times;</button>
            </div>
            <div class="fe-modal-body">
                <div id="feModalCamposContainer" class="fe-form-grid fe-modal-grid">
                    <div class="fe-field-group" id="feModItemIdentificacion" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Identificación <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Documento</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-id-badge"></i></span>
                            <asp:TextBox ID="txtModIdentificacion" runat="server" CssClass="fe-control-inner" MaxLength="20"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemCodigoDactilar" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Código dactilar <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Cédula</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix">
                                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                    <path d="M12 2a10 10 0 0 0-10 10c0 4.42 2.87 8.17 6.84 9.5"></path>
                                    <path d="M12 6a6 6 0 0 0-6 6c0 3.31 2.69 6 6 6s6-2.69 6-6"></path>
                                    <path d="M12 10a2 2 0 0 0-2 2c0 2 1 3 2 4"></path>
                                    <path d="M16 12a4 4 0 0 1-4 4"></path>
                                </svg>
                            </span>
                            <asp:TextBox ID="txtModCodigoDactilar" runat="server" CssClass="fe-control-inner" MaxLength="10" placeholder="Ej: A1234B5678"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemRucSol" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">RUC solicitante (13 dígitos) <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Obligatorio</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-file-text-o"></i></span>
                            <asp:TextBox ID="txtModRucSol" runat="server" CssClass="fe-control-inner" MaxLength="13"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemNombres" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Nombres <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Personal</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-user-o"></i></span>
                            <asp:TextBox ID="txtModNombres" runat="server" CssClass="fe-control-inner" MaxLength="120"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemApellidoP" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Primer apellido <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Personal</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-user-o"></i></span>
                            <asp:TextBox ID="txtModApellidoP" runat="server" CssClass="fe-control-inner" MaxLength="60"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemFechaNac" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Fecha de nacimiento <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Edad</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-calendar-o"></i></span>
                            <asp:TextBox ID="txtModFechaNac" runat="server" CssClass="fe-control-inner" TextMode="Date"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemSexo" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Sexo <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Perfil</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-venus-mars"></i></span>
                            <asp:DropDownList ID="ddlModSexo" runat="server" CssClass="fe-control-inner">
                                <asp:ListItem Value="">-- Seleccione --</asp:ListItem>
                                <asp:ListItem Value="M">Masculino</asp:ListItem>
                                <asp:ListItem Value="F">Femenino</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemCelular" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Celular <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Contacto</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-mobile" style="font-size:18px;"></i></span>
                            <asp:TextBox ID="txtModCelular" runat="server" CssClass="fe-control-inner" MaxLength="10"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemCorreo" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Correo principal <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Contacto</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-envelope-o"></i></span>
                            <asp:TextBox ID="txtModCorreo" runat="server" CssClass="fe-control-inner" TextMode="Email" MaxLength="100"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemProvincia" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Provincia <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Seleccione</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-map-marker"></i></span>
                            <asp:DropDownList ID="ddlModProvincia" runat="server" CssClass="fe-control-inner" onchange="feSyncModalProvincia(this.value);">
                            </asp:DropDownList>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemCanton" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Cantón <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Seleccione</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-building-o"></i></span>
                            <asp:DropDownList ID="ddlModCanton" runat="server" CssClass="fe-control-inner">
                            </asp:DropDownList>
                        </div>
                    </div>

                    <div class="fe-field-group fe-span-2" id="feModItemDireccion" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Dirección <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Domicilio</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix">
                                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                    <circle cx="12" cy="12" r="10"></circle>
                                    <line x1="22" y1="12" x2="18" y2="12"></line>
                                    <line x1="6" y1="12" x2="2" y2="12"></line>
                                    <line x1="12" y1="6" x2="12" y2="2"></line>
                                    <line x1="12" y1="22" x2="12" y2="18"></line>
                                </svg>
                            </span>
                            <asp:TextBox ID="txtModDireccion" runat="server" CssClass="fe-control-inner" MaxLength="300"></asp:TextBox>
                        </div>
                    </div>

                    <!-- Campos Empresa si es Representante Legal -->
                    <div class="fe-field-group" id="feModItemEmpRuc" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">RUC de la empresa <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Empresa</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-building"></i></span>
                            <asp:TextBox ID="txtModEmpRuc" runat="server" CssClass="fe-control-inner" MaxLength="13"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group fe-span-2" id="feModItemEmpRazon" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Razón social de la empresa <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Empresa</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-briefcase"></i></span>
                            <asp:TextBox ID="txtModEmpRazon" runat="server" CssClass="fe-control-inner" MaxLength="200"></asp:TextBox>
                        </div>
                    </div>

                    <div class="fe-field-group" id="feModItemEmpCargo" style="display:none;">
                        <div class="fe-field-top">
                            <label class="fe-field-label">Cargo del representante <span class="fe-req">*</span></label>
                            <span class="fe-field-pill">Empresa</span>
                        </div>
                        <div class="fe-input-group">
                            <span class="fe-input-prefix"><i class="fa fa-id-badge"></i></span>
                            <asp:TextBox ID="txtModEmpCargo" runat="server" CssClass="fe-control-inner" MaxLength="50"></asp:TextBox>
                        </div>
                    </div>
                </div>
                <asp:Label ID="lblModalError" runat="server" CssClass="fe-modal-error" Visible="false"></asp:Label>
            </div>
            <div class="fe-modal-footer">
                <button type="button" class="fe-btn-cancelar" onclick="feCerrarModalCompletar(); return false;">Cancelar</button>
                <asp:Button ID="btnGuardarModal" runat="server" Text="Guardar información" CssClass="fe-btn-guardar" OnClick="GuardarModal_Click" CausesValidation="false" />
            </div>
        </div>
    </div>
</div>

<script src="<%= ResolveUrl("~/Scripts/firma-electronica-venta.js?v=20261020-1") %>"></script>
<script type="text/javascript">
    if (typeof window.feSetupAutoResaltado === "function") {
        window.feSetupAutoResaltado();
    }
</script>
