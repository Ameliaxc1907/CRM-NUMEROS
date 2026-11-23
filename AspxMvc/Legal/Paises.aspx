<%@ Page Title="Países y Sociedades - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js"></script>
    <style>
        .paises-wrap, .paises-wrap * {
            box-sizing: border-box;
        }

        .paises-wrap {
            padding: 20px 28px 40px;
            max-width: 100% !important;
            width: 100% !important;
            margin: 0;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
            color: #1e293b;
        }

        /* Ocultar cualquier checkbox deformado inyectado por Telerik RadFormDecorator */
        .paises-wrap .rfdCheckbox,
        .paises-wrap .rfdCheckboxChecked,
        .paises-wrap .rfdCheckboxUnchecked {
            display: none !important;
        }
        .paises-wrap .rfdSelect,
        .paises-wrap .rfdSelect_Silk,
        .paises-wrap span.rfdSelect,
        .paises-wrap select.clean-select {
            width: auto !important;
            min-width: 165px !important;
            max-width: 230px !important;
            display: inline-flex !important;
            flex: 0 0 auto !important;
            margin: 0 !important;
        }

        .paises-header {
            display: flex !important;
            flex-direction: row !important;
            justify-content: space-between !important;
            align-items: center !important;
            margin-bottom: 20px;
            gap: 16px;
            flex-wrap: wrap;
        }
        .paises-header-left h1 {
            font-size: 1.5rem;
            font-weight: 800;
            color: #0b2341;
            margin: 0 0 4px 0;
            letter-spacing: -0.015em;
        }
        .paises-header-left p {
            font-size: 0.84rem;
            color: #64748b;
            margin: 0;
        }

        .btn-main-blue {
            background: #2563eb !important;
            background-image: none !important;
            color: #ffffff !important;
            border: 1px solid #2563eb !important;
            border-radius: 8px !important;
            padding: 8px 18px !important;
            font-size: 0.83rem !important;
            font-weight: 600 !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            gap: 6px !important;
            text-decoration: none !important;
            box-shadow: 0 1px 2px rgba(37, 99, 235, 0.15) !important;
            transition: background 0.15s !important;
            height: auto !important;
            line-height: 1.4 !important;
        }
        .btn-main-blue:hover {
            background: #1d4ed8 !important;
            border-color: #1d4ed8 !important;
        }

        /* ===== BARRA UNIFICADA DE PESTAÑAS Y FILTROS ===== */
        .paises-toolbar {
            display: flex;
            flex-direction: column;
            gap: 12px;
            margin-bottom: 18px;
            width: 100%;
        }
        .toolbar-row {
            display: flex !important;
            flex-direction: row !important;
            align-items: center !important;
            justify-content: space-between !important;
            gap: 12px !important;
            flex-wrap: wrap !important;
            width: 100% !important;
        }
        .nav-pills-group {
            display: inline-flex;
            gap: 6px;
            background: #f1f5f9;
            padding: 4px;
            border-radius: 10px;
            border: 1px solid #e2e8f0;
        }
        .nav-pill-link {
            display: inline-flex !important;
            align-items: center !important;
            gap: 6px !important;
            padding: 7px 16px !important;
            border-radius: 7px !important;
            font-size: 0.82rem !important;
            font-weight: 600 !important;
            color: #475569 !important;
            text-decoration: none !important;
            cursor: pointer !important;
            transition: all 0.15s !important;
            background: transparent !important;
            border: none !important;
        }
        .nav-pill-link:hover {
            color: #0f172a !important;
        }
        .nav-pill-link.active {
            background: #2563eb !important;
            color: #ffffff !important;
            box-shadow: 0 1px 3px rgba(37, 99, 235, 0.25) !important;
        }

        .filters-inline {
            display: flex !important;
            align-items: center !important;
            gap: 10px !important;
            flex-wrap: wrap !important;
            flex: 1;
            justify-content: flex-end;
        }

        .clean-select {
            background: #ffffff !important;
            border: 1px solid #d1d5db !important;
            border-radius: 8px !important;
            padding: 7px 12px !important;
            font-size: 0.82rem !important;
            color: #374151 !important;
            font-weight: 500 !important;
            outline: none !important;
            cursor: pointer !important;
            height: 36px !important;
        }
        .clean-select:focus {
            border-color: #2563eb !important;
        }

        .search-field-wrap {
            position: relative;
            min-width: 260px;
            flex: 0 1 300px;
        }
        .search-field-wrap input {
            width: 100% !important;
            max-width: 100% !important;
            border: 1px solid #d1d5db !important;
            border-radius: 8px !important;
            padding: 7px 14px 7px 34px !important;
            font-size: 0.82rem !important;
            color: #1f2937 !important;
            background: #ffffff !important;
            outline: none !important;
            height: 36px !important;
            margin: 0 !important;
        }
        .search-field-wrap input:focus {
            border-color: #2563eb !important;
        }
        .search-field-wrap .s-icon {
            position: absolute;
            left: 11px;
            top: 50%;
            transform: translateY(-50%);
            color: #94a3b8;
            font-size: 0.8rem;
            pointer-events: none;
        }

       
        .clean-card {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            overflow: hidden;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.04);
        }
        .clean-table {
            width: 100%;
            border-collapse: collapse;
        }
        .clean-table th {
            background: #ffffff;
            font-size: 0.76rem;
            font-weight: 700;
            color: #475569;
            padding: 14px 18px;
            text-align: left;
            border-bottom: 1px solid #e5e7eb;
            white-space: nowrap;
        }
        .clean-table td {
            padding: 16px 18px;
            font-size: 0.84rem;
            color: #1f2937;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
            line-height: 1.45;
        }
        .clean-table tbody tr:hover td {
            background: #f8fafc;
        }
        .clean-table tbody tr:last-child td {
            border-bottom: none;
        }

      
        .status-dot {
            width: 9px;
            height: 9px;
            border-radius: 50%;
            display: inline-block;
            margin-right: 8px;
        }
        .dot-ok { background: #10b981; }
        .dot-warn { background: #f59e0b; }
        .dot-danger { background: #ef4444; }

        .row-title-link {
            font-weight: 600;
            color: #0f172a;
            text-decoration: none;
            display: block;
            margin-bottom: 2px;
        }
        .row-title-link:hover {
            color: #2563eb;
        }
        .row-sub {
            font-size: 0.76rem;
            color: #64748b;
        }
        .doc-chip {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            font-size: 0.74rem;
            color: #2563eb;
            background: #eff6ff;
            padding: 2px 8px;
            border-radius: 5px;
            margin-top: 4px;
            font-weight: 500;
        }

        .state-badge {
            display: inline-block;
            font-size: 0.74rem;
            font-weight: 600;
            padding: 4px 10px;
            border-radius: 6px;
            white-space: nowrap;
        }
        .badge-ok { background: #dcfce7; color: #15803d; }
        .badge-warn { background: #fef9c3; color: #a16207; }
        .badge-danger { background: #fee2e2; color: #b91c1c; }

        .link-btn-row {
            display: inline-flex !important;
            align-items: center !important;
            gap: 4px !important;
            padding: 6px 12px !important;
            border-radius: 7px !important;
            border: 1px solid #cbd5e1 !important;
            background: #ffffff !important;
            color: #334155 !important;
            font-size: 0.77rem !important;
            font-weight: 600 !important;
            text-decoration: none !important;
            cursor: pointer !important;
            transition: all 0.15s !important;
            white-space: nowrap !important;
        }
        .link-btn-row:hover {
            border-color: #2563eb !important;
            color: #2563eb !important;
            background: #eff6ff !important;
        }

        .table-footer-bar {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 13px 18px;
            background: #ffffff;
            border-top: 1px solid #e5e7eb;
            font-size: 0.8rem;
            color: #64748b;
        }

        .holding-banner {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            padding: 18px 22px;
            margin-bottom: 18px;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.03);
        }
        .holding-banner-top {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 14px;
            flex-wrap: wrap;
            gap: 10px;
        }
        .holding-banner-top h3 {
            margin: 0;
            font-size: 0.92rem;
            font-weight: 700;
            color: #0f172a;
        }
        .holding-cards-row {
            display: grid;
            grid-template-columns: repeat(6, 1fr);
            gap: 10px;
        }
        .holding-soc-card {
            border: 1px solid #e2e8f0;
            background: #f8fafc;
            border-radius: 9px;
            padding: 11px 13px;
            cursor: pointer;
            transition: all 0.15s;
        }
        .holding-soc-card:hover {
            border-color: #93c5fd;
            background: #ffffff;
        }
        .holding-soc-card.active {
            border: 2px solid #2563eb;
            background: #eff6ff;
        }
        .holding-soc-card .h-pct {
            font-size: 0.69rem;
            font-weight: 700;
            color: #2563eb;
            margin-bottom: 3px;
        }
        .holding-soc-card .h-name {
            font-size: 0.81rem;
            font-weight: 700;
            color: #0f172a;
            margin-bottom: 2px;
        }
        .holding-soc-card .h-country {
            font-size: 0.72rem;
            color: #64748b;
        }

        .soc-ficha-card {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            padding: 22px 24px;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.04);
        }
        .soc-ficha-header {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            padding-bottom: 16px;
            border-bottom: 1px solid #f1f5f9;
            margin-bottom: 16px;
            flex-wrap: wrap;
            gap: 12px;
        }
        .soc-ficha-header h2 {
            margin: 4px 0;
            font-size: 1.2rem;
            font-weight: 800;
            color: #0f172a;
        }
        .soc-kpi-strip {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 14px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 13px 18px;
            margin-bottom: 18px;
        }
        .soc-kpi-item .lbl {
            font-size: 0.7rem;
            font-weight: 700;
            color: #64748b;
            text-transform: uppercase;
            margin-bottom: 3px;
        }
        .soc-kpi-item .val {
            font-size: 0.85rem;
            font-weight: 700;
            color: #0f172a;
        }

        .prof-grid {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 16px;
        }
        .prof-card {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            padding: 20px 22px;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.03);
            display: flex;
            flex-direction: column;
            justify-content: space-between;
        }
        .prof-card-top {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 14px;
            padding-bottom: 12px;
            border-bottom: 1px solid #f1f5f9;
        }
        .prof-card-top h4 {
            margin: 0 0 3px 0;
            font-size: 1rem;
            font-weight: 700;
            color: #0f172a;
        }
        .prof-card-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 10px 16px;
            font-size: 0.81rem;
            margin-bottom: 16px;
        }
        .prof-card-grid .lbl {
            font-size: 0.72rem;
            color: #64748b;
            margin-bottom: 2px;
        }
        .prof-card-grid .val {
            font-weight: 600;
            color: #1e293b;
        }
        
        .legal-modal-backdrop {
            display: none;
            position: fixed !important;
            top: 0 !important;
            left: 0 !important;
            right: 0 !important;
            bottom: 0 !important;
            width: 100vw !important;
            height: 100vh !important;
            background-color: rgba(15, 23, 42, 0.78) !important;
            backdrop-filter: blur(5px) !important;
            -webkit-backdrop-filter: blur(5px) !important;
            z-index: 2147483640 !important;
            align-items: center !important;
            justify-content: center !important;
            padding: 20px !important;
        }
        .legal-modal-backdrop.open {
            display: flex !important;
        }
        .legal-modal-dialog {
            background: #ffffff !important;
            background-color: #ffffff !important;
            opacity: 1 !important;
            border-radius: 14px !important;
            width: 100% !important;
            max-width: 560px !important;
            max-height: 90vh !important;
            display: flex !important;
            flex-direction: column !important;
            box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.45) !important;
            border: 1px solid #e2e8f0 !important;
            overflow: hidden !important;
            position: relative !important;
            z-index: 2147483641 !important;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif !important;
        }
        .legal-modal-head {
            padding: 18px 24px !important;
            background: #f8fafc !important;
            border-bottom: 1px solid #e2e8f0 !important;
            display: flex !important;
            justify-content: space-between !important;
            align-items: center !important;
            flex-shrink: 0 !important;
        }
        .legal-modal-head h3 {
            margin: 0 !important;
            font-size: 1.05rem !important;
            font-weight: 800 !important;
            color: #0f172a !important;
        }
        .legal-modal-close {
            width: 30px !important;
            height: 30px !important;
            border-radius: 7px !important;
            border: 1px solid #cbd5e1 !important;
            background: #ffffff !important;
            color: #475569 !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            cursor: pointer !important;
            text-decoration: none !important;
            font-size: 0.95rem !important;
            font-weight: 700 !important;
        }
        .legal-modal-close:hover {
            background: #f1f5f9 !important;
            color: #0f172a !important;
        }
        .legal-modal-body {
            padding: 22px 24px !important;
            background: #ffffff !important;
            display: flex !important;
            flex-direction: column !important;
            gap: 14px !important;
            overflow-y: auto !important;
            flex: 1 1 auto !important;
        }
        .legal-form-row {
            display: grid !important;
            grid-template-columns: 1fr 1fr !important;
            gap: 14px !important;
            width: 100% !important;
        }
        .legal-field {
            display: flex !important;
            flex-direction: column !important;
            gap: 5px !important;
            width: 100% !important;
        }
        .legal-field label {
            font-size: 0.76rem !important;
            font-weight: 700 !important;
            color: #334155 !important;
            text-transform: uppercase !important;
            letter-spacing: 0.02em !important;
            margin: 0 !important;
        }
        .legal-field input[type="text"],
        .legal-field input[type="email"],
        .legal-field input[type="date"],
        .legal-field input[type="file"],
        .legal-field select,
        .legal-field textarea {
            width: 100% !important;
            max-width: 100% !important;
            min-width: 0 !important;
            box-sizing: border-box !important;
            padding: 9px 12px !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 8px !important;
            font-size: 0.84rem !important;
            color: #0f172a !important;
            background: #ffffff !important;
            outline: none !important;
            margin: 0 !important;
            display: block !important;
        }
        .legal-field textarea {
            min-height: 82px !important;
            resize: vertical !important;
        }
        .legal-field input:focus,
        .legal-field select:focus,
        .legal-field textarea:focus {
            border-color: #2563eb !important;
            box-shadow: 0 0 0 2px rgba(37, 99, 235, 0.12) !important;
        }
        .legal-modal-foot {
            padding: 14px 24px !important;
            background: #f8fafc !important;
            border-top: 1px solid #e2e8f0 !important;
            display: flex !important;
            justify-content: flex-end !important;
            gap: 10px !important;
            flex-shrink: 0 !important;
        }

        /* ===== MATRIZ DE OBLIGACIONES POR PAÍS (2.7) ===== */
        .oblig-kpi-strip {
            display: grid;
            grid-template-columns: repeat(5, 1fr);
            gap: 12px;
            margin-bottom: 18px;
        }
        .oblig-kpi-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 13px 16px;
            box-shadow: 0 1px 2px rgba(0, 0, 0, 0.03);
            display: flex;
            flex-direction: column;
            justify-content: center;
        }
        .oblig-kpi-card .k-num {
            font-size: 1.35rem;
            font-weight: 800;
            color: #0f172a;
            line-height: 1.1;
            margin-bottom: 3px;
        }
        .oblig-kpi-card .k-lbl {
            font-size: 0.69rem;
            font-weight: 700;
            color: #64748b;
            text-transform: uppercase;
            letter-spacing: 0.02em;
        }
        .badge-materia {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            font-size: 0.72rem;
            font-weight: 700;
            padding: 3px 9px;
            border-radius: 6px;
            letter-spacing: 0.01em;
            margin-bottom: 3px;
            white-space: nowrap;
        }
        .badge-materia::before {
            content: '';
            width: 6px;
            height: 6px;
            border-radius: 50%;
            display: inline-block;
        }
        .badge-materia-tributaria { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        .badge-materia-tributaria::before { background: #d97706; }
        .badge-materia-societaria { background: #e0e7ff; color: #3730a3; border: 1px solid #c7d2fe; }
        .badge-materia-societaria::before { background: #4f46e5; }
        .badge-materia-laboral { background: #fce7f3; color: #9d174d; border: 1px solid #fbcfe8; }
        .badge-materia-laboral::before { background: #db2777; }
        .badge-materia-regulatoria { background: #e0f2fe; color: #075985; border: 1px solid #bae6fd; }
        .badge-materia-regulatoria::before { background: #0284c7; }
        .badge-materia-contractual { background: #ede9fe; color: #5b21b6; border: 1px solid #ddd6fe; }
        .badge-materia-contractual::before { background: #7c3aed; }

        /* Stepper / Timeline horizontal de avisos escalonados */
        .stepper-schedule {
            display: inline-flex;
            align-items: center;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 20px;
            padding: 3px 5px;
            gap: 2px;
        }
        .stepper-step {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 2px 7px;
            font-size: 0.69rem;
            font-weight: 700;
            border-radius: 12px;
            color: #94a3b8;
            transition: all 0.15s ease;
            white-space: nowrap;
        }
        .stepper-step.sent {
            background: #dcfce7;
            color: #15803d;
        }
        .stepper-step.active {
            background: #fef08a;
            color: #854d0e;
            box-shadow: 0 0 0 1px #eab308;
            animation: pulseAviso 2s infinite;
        }
        .stepper-step.pending {
            color: #94a3b8;
        }
        @keyframes pulseAviso {
            0%, 100% { opacity: 1; }
            50% { opacity: 0.75; }
        }

        /* Validación Profesional Local */
        .val-stamp-badge {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            padding: 6px 11px;
            border-radius: 8px;
            font-size: 0.76rem;
            line-height: 1.35;
        }
        .val-stamp-badge.certified {
            background: #f0fdf4;
            border: 1px solid #bbf7d0;
            color: #166534;
        }
        .val-stamp-badge.certified i {
            font-size: 0.95rem;
            color: #16a34a;
        }
        .val-stamp-badge.uncertified {
            background: #fffbeb;
            border: 1px solid #fde68a;
            color: #92400e;
        }
        .val-stamp-badge.uncertified i {
            font-size: 0.95rem;
            color: #d97706;
        }

        .country-box-cell {
            display: flex;
            flex-direction: column;
            gap: 3px;
        }
        .country-title-row {
            display: flex;
            align-items: center;
            gap: 6px;
            font-weight: 800;
            font-size: 0.85rem;
            color: #0f172a;
        }
        .country-soc-tag {
            font-size: 0.74rem;
            color: #64748b;
            font-weight: 500;
        }
        .norma-pill {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            font-size: 0.73rem;
            color: #475569;
            background: #f1f5f9;
            padding: 2px 7px;
            border-radius: 5px;
            margin-top: 4px;
            font-weight: 500;
        }

        .actions-group-cell {
            display: flex;
            align-items: center;
            justify-content: flex-end;
            gap: 6px;
        }
        .btn-action-primary {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            background: #eff6ff;
            color: #1d4ed8;
            border: 1px solid #bfdbfe;
            border-radius: 7px;
            padding: 5px 10px;
            font-size: 0.75rem;
            font-weight: 700;
            text-decoration: none;
            cursor: pointer;
            transition: all 0.15s;
        }
        .btn-action-primary:hover {
            background: #2563eb;
            color: #ffffff;
            border-color: #2563eb;
        }
        .btn-action-secondary {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            background: #ffffff;
            color: #475569;
            border: 1px solid #cbd5e1;
            border-radius: 7px;
            padding: 5px 9px;
            font-size: 0.75rem;
            font-weight: 600;
            text-decoration: none;
            cursor: pointer;
            transition: all 0.15s;
        }
        .btn-action-secondary:hover {
            background: #f8fafc;
            border-color: #94a3b8;
            color: #0f172a;
        }
        .btn-action-alert {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            background: #fef2f2;
            color: #b91c1c;
            border: 1px solid #fecaca;
            border-radius: 7px;
            padding: 5px 9px;
            font-size: 0.75rem;
            font-weight: 700;
            text-decoration: none;
            cursor: pointer;
            transition: all 0.15s;
        }
        .btn-action-alert:hover {
            background: #ef4444;
            color: #ffffff;
            border-color: #ef4444;
        }

        .oblig-info-banner-saas {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-left: 4px solid #2563eb;
            border-radius: 10px;
            padding: 12px 18px;
            margin-bottom: 16px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.03);
        }
        .oblig-info-text {
            font-size: 0.82rem;
            color: #334155;
            line-height: 1.45;
        }
        .oblig-info-text strong {
            color: #0f172a;
        }

        /* ===== CONTROLES MODERNOS MODAL (OVERRIDE TELERIK) ===== */
        .escalonados-chips-row {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
            margin-top: 5px;
        }
        .escalonado-chip {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 7px 14px;
            border-radius: 8px;
            border: 1.5px solid #cbd5e1;
            background: #ffffff;
            color: #64748b;
            font-size: 0.8rem;
            font-weight: 600;
            cursor: pointer;
            user-select: none;
            transition: all 0.15s ease;
        }
        .escalonado-chip:hover {
            border-color: #94a3b8;
            color: #334155;
            background: #f8fafc;
        }
        .escalonado-chip.active {
            border-color: #2563eb;
            background: #eff6ff;
            color: #1d4ed8;
            font-weight: 700;
            box-shadow: 0 1px 2px rgba(37, 99, 235, 0.1);
        }
        .escalonado-chip .chip-check {
            width: 14px;
            height: 14px;
            border-radius: 4px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            font-size: 0.65rem;
            border: 1.5px solid #94a3b8;
            background: #ffffff;
            transition: all 0.15s ease;
        }
        .escalonado-chip.active .chip-check {
            border-color: #2563eb;
            background: #2563eb;
            color: #ffffff;
        }

        /* Switch iOS para Validación del Profesional Local */
        .validation-switch-box {
            display: flex;
            align-items: center;
            justify-content: space-between;
            background: #f8fafc;
            border: 1.5px solid #e2e8f0;
            border-radius: 10px;
            padding: 12px 16px;
            cursor: pointer;
            transition: all 0.15s ease;
            user-select: none;
        }
        .validation-switch-box:hover {
            border-color: #cbd5e1;
            background: #f1f5f9;
        }
        .validation-switch-box.active {
            background: #f0fdf4;
            border-color: #86efac;
        }
        .val-switch-info {
            display: flex;
            flex-direction: column;
            gap: 2px;
        }
        .val-switch-title {
            font-size: 0.82rem;
            font-weight: 700;
            color: #0f172a;
            display: flex;
            align-items: center;
            gap: 7px;
        }
        .val-switch-sub {
            font-size: 0.74rem;
            color: #64748b;
        }
        .ios-switch-ui {
            width: 44px;
            height: 24px;
            border-radius: 12px;
            background: #cbd5e1;
            position: relative;
            transition: background 0.2s ease;
            flex-shrink: 0;
        }
        .ios-switch-ui.on {
            background: #10b981;
        }
        .ios-switch-knob {
            width: 20px;
            height: 20px;
            border-radius: 50%;
            background: #ffffff;
            position: absolute;
            top: 2px;
            left: 2px;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.2);
            transition: transform 0.2s ease;
        }
        .ios-switch-ui.on .ios-switch-knob {
            transform: translateX(20px);
        }

        @media (max-width: 1024px) {
            .holding-cards-row { grid-template-columns: repeat(3, 1fr); }
            .prof-grid { grid-template-columns: 1fr; }
            .soc-kpi-strip { grid-template-columns: repeat(2, 1fr); }
        }
        @media (max-width: 640px) {
            .holding-cards-row { grid-template-columns: repeat(2, 1fr); }
            .legal-form-row { grid-template-columns: 1fr !important; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="paises-wrap rfdPreventDecorate">

    <div class="paises-header">
        <div class="paises-header-left">
            <h1 id="pageMainTitle">Países y Gestión Internacional</h1>
            <p id="pageMainSub">Control de trámites en cada país, gobierno corporativo de sociedades y directorio de profesionales</p>
        </div>
        <div>
            <a href="javascript:void(0)" class="btn-main-blue" id="btnTopAction" onclick="handleTopAction()">
                + Registrar avance
            </a>
        </div>
    </div>

    <div class="paises-toolbar">
        <div class="toolbar-row">
            <div class="nav-pills-group">
                <a href="javascript:void(0)" class="nav-pill-link active" id="tabBtnAsuntos" onclick="switchView('asuntos')">
                    Seguimiento por País
                </a>
                <a href="javascript:void(0)" class="nav-pill-link" id="tabBtnSociedades" onclick="switchView('sociedades')">
                    Sociedades y Gobierno
                </a>
                <a href="javascript:void(0)" class="nav-pill-link" id="tabBtnObligaciones" onclick="switchView('obligaciones')">
                    Matriz de Obligaciones 
                </a>
                <a href="javascript:void(0)" class="nav-pill-link" id="tabBtnDirectorio" onclick="switchView('directorio')">
                    Directorio Profesionales
                </a>
            </div>

            <div class="filters-inline" id="toolbarFiltersAsuntos">
                <select id="selFiltroPais" class="clean-select" onchange="filtrarTabla()">
                    <option value="ALL">País: Todos</option>
                    <option value="Perú">Perú</option>
                    <option value="Chile">Chile</option>
                    <option value="México">México</option>
                    <option value="Colombia">Colombia</option>
                    <option value="Ecuador">Ecuador (Local)</option>
                </select>

                <select id="selFiltroEstado" class="clean-select" onchange="filtrarTabla()">
                    <option value="ALL">Estado: Todos</option>
                    <option value="ALERT">Con alerta / Sin novedad</option>
                    <option value="NORMAL">Al día</option>
                </select>

                <div class="search-field-wrap">
                    <i class="fas fa-search s-icon"></i>
                    <input type="text" id="inputBuscarAsunto" placeholder="Buscar por asunto, profesional o país..." onkeyup="filtrarTabla()" />
                </div>
            </div>

            <div class="filters-inline" id="toolbarFiltersObligaciones" style="display: none;">
                <select id="selFiltroPaisOblig" class="clean-select" onchange="filtrarObligaciones()">
                    <option value="ALL">País: Todos</option>
                    <option value="Perú">Perú</option>
                    <option value="Chile">Chile</option>
                    <option value="México">México</option>
                    <option value="Colombia">Colombia</option>
                    <option value="Ecuador">Ecuador</option>
                </select>

                <select id="selFiltroMateriaOblig" class="clean-select" onchange="filtrarObligaciones()">
                    <option value="ALL">Materia: Todas</option>
                    <option value="Tributaria">Tributaria</option>
                    <option value="Societaria">Societaria</option>
                    <option value="Laboral">Laboral</option>
                    <option value="Regulatoria">Regulatoria</option>
                    <option value="Contractual">Contractual (Contratos)</option>
                </select>

                <select id="selFiltroEstadoOblig" class="clean-select" onchange="filtrarObligaciones()">
                    <option value="ALL">Estado: Todos</option>
                    <option value="ALERT">Por vencer (Alerta)</option>
                    <option value="SIN_VALIDAR">⚠️ Sin validar</option>
                    <option value="CUMPLIDA">Cumplidas</option>
                </select>

                <div class="search-field-wrap">
                    <i class="fas fa-search s-icon"></i>
                    <input type="text" id="inputBuscarObligacion" placeholder="Buscar por obligación, norma, contrato o autoridad..." onkeyup="filtrarObligaciones()" />
                </div>
            </div>
        </div>
    </div>

    <div id="viewAsuntos">
        <div class="clean-card">
            <table class="clean-table" id="tablaSeguimiento">
                <thead>
                    <tr>
                        <th style="width: 115px;">País</th>
                        <th>Asunto y Cliente</th>
                        <th>Qué está haciendo y Profesional</th>
                        <th>Último avance</th>
                        <th>Siguiente paso y Compromiso</th>
                        <th style="width: 120px;">Estado</th>
                        <th style="text-align: right; width: 110px;">Acción</th>
                    </tr>
                </thead>
                <tbody>
                    <!-- PERÚ -->
                    <tr data-pais="Perú" data-alerta="NORMAL">
                        <td><span class="status-dot dot-ok"></span><strong>Perú</strong></td>
                        <td>
                            <a href="FichaAsunto.aspx?id=A-001" class="row-title-link">Contrato de arrendamiento</a>
                            <div class="row-sub">Nipponflex · Operación Perú</div>
                        </td>
                        <td>
                            <div>Revisión del profesional local</div>
                            <div class="row-sub">Estudio Torres · Abg. Carlos Torres</div>
                        </td>
                        <td>
                            <div><strong>20/10:</strong> envió observaciones a la cláusula de exclusividad</div>
                            <span class="doc-chip"><i class="fas fa-paperclip"></i> Borrador_v4_obs.docx</span>
                        </td>
                        <td>
                            <div>Respuesta nuestra antes del <strong>05/11/2026</strong></div>
                        </td>
                        <td><span class="state-badge badge-ok">Al día</span></td>
                        <td style="text-align: right;">
                            <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Contrato de arrendamiento', 'Perú', 'Estudio Torres')">+ Avance</a>
                        </td>
                    </tr>

                    <!-- CHILE -->
                    <tr data-pais="Chile" data-alerta="NORMAL">
                        <td><span class="status-dot dot-ok"></span><strong>Chile</strong></td>
                        <td>
                            <a href="FichaAsunto.aspx?id=A-002" class="row-title-link">Renovación de poderes</a>
                            <div class="row-sub">Nipponflex · Chile</div>
                        </td>
                        <td>
                            <div>Trámite notarial</div>
                            <div class="row-sub">Estudio Valdés · Abg. Valentina Valdés</div>
                        </td>
                        <td>
                            <div><strong>15/10:</strong> escritura en firma ante notario de Santiago</div>
                            <span class="doc-chip"><i class="fas fa-envelope"></i> Correo confirmación notarial</span>
                        </td>
                        <td>
                            <div>Confirmar inscripción · <strong>10/11/2026</strong></div>
                        </td>
                        <td><span class="state-badge badge-ok">Al día</span></td>
                        <td style="text-align: right;">
                            <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Renovación de poderes', 'Chile', 'Estudio Valdés')">+ Avance</a>
                        </td>
                    </tr>

                    <!-- MÉXICO -->
                    <tr data-pais="México" data-alerta="ALERT">
                        <td><span class="status-dot dot-danger"></span><strong>México</strong></td>
                        <td>
                            <a href="FichaAsunto.aspx?id=A-003" class="row-title-link">Obligación tributaria anual</a>
                            <div class="row-sub">Nipponflex · México</div>
                        </td>
                        <td>
                            <div>Preparación de la declaración</div>
                            <div class="row-sub">Despacho Morales · Lic. Roberto Morales</div>
                        </td>
                        <td>
                            <div style="color: #dc2626; font-weight: 600;">Sin novedades desde el 01/10</div>
                            <div class="row-sub">Lleva más de 10 días sin reporte</div>
                        </td>
                        <td>
                            <div style="color: #b91c1c; font-weight: 600;">Pedir estado al profesional</div>
                            <div class="row-sub">Compromiso vencido: 01/11/2026</div>
                        </td>
                        <td><span class="state-badge badge-danger">Sin novedad</span></td>
                        <td style="text-align: right;">
                            <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Obligación tributaria anual', 'México', 'Despacho Morales')">+ Avance</a>
                        </td>
                    </tr>

                    <!-- COLOMBIA -->
                    <tr data-pais="Colombia" data-alerta="NORMAL">
                        <td><span class="status-dot dot-warn"></span><strong>Colombia</strong></td>
                        <td>
                            <a href="FichaAsunto.aspx?id=A-007" class="row-title-link">Revisión de contrato distribución</a>
                            <div class="row-sub">Proveedor Global · Colombia</div>
                        </td>
                        <td>
                            <div>Ajuste a régimen cambiario y retenciones</div>
                            <div class="row-sub">Consultores Andinos · Dra. Carolina Restrepo</div>
                        </td>
                        <td>
                            <div><strong>28/10:</strong> versión con matriz impositiva remitida</div>
                            <span class="doc-chip"><i class="fas fa-paperclip"></i> Matriz_Tributaria_CO.xlsx</span>
                        </td>
                        <td>
                            <div>Aprobación de abogada principal · <strong>15/11/2026</strong></div>
                        </td>
                        <td><span class="state-badge badge-warn">En revisión</span></td>
                        <td style="text-align: right;">
                            <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Revisión de contrato distribución', 'Colombia', 'Consultores Andinos')">+ Avance</a>
                        </td>
                    </tr>

                    <!-- ECUADOR LOCAL -->
                    <tr data-pais="Ecuador" data-alerta="NORMAL">
                        <td><span class="status-dot dot-ok"></span><strong>Ecuador</strong></td>
                        <td>
                            <a href="FichaAsunto.aspx?id=A-006" class="row-title-link">Constitución de sociedad</a>
                            <div class="row-sub">Grupo Andino S.A.S. · Local</div>
                        </td>
                        <td>
                            <div>Trámite Superintendencia de Compañías</div>
                            <div class="row-sub">Equipo Interno · Abogada 1</div>
                        </td>
                        <td>
                            <div><strong>01/11:</strong> reserva de denominación aprobada</div>
                        </td>
                        <td>
                            <div>Otorgamiento de escritura · <strong>08/11/2026</strong></div>
                        </td>
                        <td><span class="state-badge badge-ok">En proceso</span></td>
                        <td style="text-align: right;">
                            <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Constitución de sociedad', 'Ecuador', 'Equipo Interno')">+ Avance</a>
                        </td>
                    </tr>
                </tbody>
            </table>
            <div class="table-footer-bar">
                <span>Mostrando 1 - 5 asuntos monitoreados por país</span>
                <span>Alertas automáticas a los 7 días sin reporte</span>
            </div>
        </div>
    </div>

  
    <div id="viewSociedades" style="display: none;">

        <!-- ESTRUCTURA DEL GRUPO (SELECTOR VISUAL DE FILIALES Y COMPAÑÍAS LOCALES) -->
        <div class="holding-banner">
            <div class="holding-banner-top">
                <div>
                    <h3>Estructura del Grupo y Sociedades por País (Matriz: Nipponflex Holding International Corp. + Clientes Locales)</h3>
                </div>
                <span style="font-size: 0.78rem; color: #64748b;">Selecciona una sociedad para ver su ficha, poderes y libros</span>
            </div>

            <div class="holding-cards-row" id="holdingCardsRow">
                <div class="holding-soc-card active" data-soc="SOC-PE" onclick="seleccionarSociedad('SOC-PE')">
                    <div class="h-pct">99.5% Matriz Holding</div>
                    <div class="h-name">Nipponflex Perú S.A.C.</div>
                    <div class="h-country">Perú · RUC 20608891234</div>
                </div>
                <div class="holding-soc-card" data-soc="SOC-CL" onclick="seleccionarSociedad('SOC-CL')">
                    <div class="h-pct">100% Matriz Holding</div>
                    <div class="h-name">Nipponflex Chile SpA</div>
                    <div class="h-country">Chile · RUT 77.412.900-K</div>
                </div>
                <div class="holding-soc-card" data-soc="SOC-MX" onclick="seleccionarSociedad('SOC-MX')">
                    <div class="h-pct">99% Matriz Holding</div>
                    <div class="h-name">Nipponflex México S.A.</div>
                    <div class="h-country">México · RFC NME210415</div>
                </div>
                <div class="holding-soc-card" data-soc="SOC-CO" onclick="seleccionarSociedad('SOC-CO')">
                    <div class="h-pct">100% Matriz Holding</div>
                    <div class="h-name">Nipponflex Colombia S.A.S.</div>
                    <div class="h-country">Colombia · NIT 901.452.331</div>
                </div>
                <div class="holding-soc-card" data-soc="SOC-EC" onclick="seleccionarSociedad('SOC-EC')">
                    <div class="h-pct">Cliente Local Ecuador</div>
                    <div class="h-name">Grupo Andino S.A.S.</div>
                    <div class="h-country">Ecuador · 1798765432001</div>
                </div>
                <div class="holding-soc-card" data-soc="SOC-EC2" onclick="seleccionarSociedad('SOC-EC2')">
                    <div class="h-pct">Cliente Local Ecuador</div>
                    <div class="h-name">Pérez & Asociados S.A.</div>
                    <div class="h-country">Ecuador · 0992345678001</div>
                </div>
            </div>
        </div>

        <!-- FICHA DETALLADA DE LA SOCIEDAD SELECCIONADA -->
        <div class="soc-ficha-card">
            <div class="soc-ficha-header">
                <div>
                    <span class="state-badge badge-ok" id="fichaSocPaisTag">Perú · Filial Internacional</span>
                    <h2 id="fichaSocNombre">Nipponflex Perú S.A.C.</h2>
                    <div class="row-sub" id="fichaSocConstitucion">
                        Constituida el 14/03/2021 · Notaría Pública de Lima · Partida Registral SUNARP N° 14689210
                    </div>
                </div>
                <div class="nav-pills-group">
                    <a href="javascript:void(0)" class="nav-pill-link active" id="subBtnPoderes" onclick="switchSocSubtab('poderes')">
                        Representantes y Poderes
                    </a>
                    <a href="javascript:void(0)" class="nav-pill-link" id="subBtnAccionistas" onclick="switchSocSubtab('accionistas')">
                        Accionistas y Reformas
                    </a>
                    <a href="javascript:void(0)" class="nav-pill-link" id="subBtnLibros" onclick="switchSocSubtab('libros')">
                        Juntas, Actas y Libros
                    </a>
                </div>
            </div>

            <div class="soc-kpi-strip">
                <div class="soc-kpi-item">
                    <div class="lbl">Identificación Fiscal</div>
                    <div class="val" id="fichaSocRuc">RUC 20608891234</div>
                </div>
                <div class="soc-kpi-item">
                    <div class="lbl">Tipo Societario</div>
                    <div class="val" id="fichaSocTipo">S.A.C. (Perú)</div>
                </div>
                <div class="soc-kpi-item">
                    <div class="lbl">Capital Suscrito</div>
                    <div class="val" id="fichaSocCapital">PEN S/ 450,000.00</div>
                </div>
                <div class="soc-kpi-item">
                    <div class="lbl">Última Reforma Estatutaria</div>
                    <div class="val" id="fichaSocReforma">12/08/2025 (Aumento Capital)</div>
                </div>
            </div>

            <!-- SUB-TAB 1: PODERES Y NOMBRAMIENTOS -->
            <div id="socSubPoderes">
                <table class="clean-table">
                    <thead>
                        <tr>
                            <th>Cargo / Tipo de Poder</th>
                            <th>A quién se otorgó (Titular)</th>
                            <th>Facultades Otorgadas</th>
                            <th>Desde</th>
                            <th>Vencimiento</th>
                            <th>Estado</th>
                        </tr>
                    </thead>
                    <tbody id="tbodyPoderesSociedad">
                        <tr>
                            <td><strong>Gerente General (Rep. Legal)</strong></td>
                            <td>Marcos Vinicius Silva</td>
                            <td>Representación legal, judicial y bancaria sola firma hasta USD $100,000</td>
                            <td>14/03/2024</td>
                            <td><strong>14/03/2027</strong></td>
                            <td><span class="state-badge badge-ok">Vigente</span></td>
                        </tr>
                        <tr>
                            <td><strong>Apoderado Especial</strong></td>
                            <td>Abg. Carlos Torres (Lima)</td>
                            <td>Representación administrativa ante SUNAT, Indecopi y municipalidades</td>
                            <td>10/01/2026</td>
                            <td><strong>15/12/2026</strong></td>
                            <td><span class="state-badge badge-warn">Por vencer (35d)</span></td>
                        </tr>
                        <tr>
                            <td><strong>Apoderado Bancario</strong></td>
                            <td>Lucía Fernández Gómez</td>
                            <td>Giros y transferencias locales con firma conjunta</td>
                            <td>01/06/2022</td>
                            <td>20/05/2025</td>
                            <td><span class="state-badge badge-danger">Revocado (Acta #14)</span></td>
                        </tr>
                    </tbody>
                </table>
            </div>

            <!-- SUB-TAB 2: ACCIONISTAS Y REFORMAS -->
            <div id="socSubAccionistas" style="display: none;">
                <table class="clean-table">
                    <thead>
                        <tr>
                            <th>Accionista / Socio</th>
                            <th>Origen</th>
                            <th>Tipo</th>
                            <th>Acciones / Participaciones</th>
                            <th>% Participación</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td><strong>Nipponflex Holding International Corp.</strong></td>
                            <td>Matriz Internacional</td>
                            <td>Persona Jurídica</td>
                            <td>447,750</td>
                            <td><strong>99.50%</strong></td>
                        </tr>
                        <tr>
                            <td><strong>Inversiones Latam Sur S.A.</strong></td>
                            <td>Socio Local</td>
                            <td>Persona Jurídica</td>
                            <td>2,250</td>
                            <td><strong>0.50%</strong></td>
                        </tr>
                    </tbody>
                </table>
            </div>

            <!-- SUB-TAB 3: JUNTAS, ACTAS Y LIBROS -->
            <div id="socSubLibros" style="display: none;">
                <table class="clean-table">
                    <thead>
                        <tr>
                            <th>Documento / Libro Societario</th>
                            <th>Fecha / Ejercicio</th>
                            <th>Detalle</th>
                            <th>Estado</th>
                            <th>Archivo</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td><strong>Acta Junta Obligatoria Anual (EE.FF.)</strong></td>
                            <td>31/03/2026 (Ej. 2025)</td>
                            <td>Aprobación de Estados Financieros y Gestión Social</td>
                            <td><span class="state-badge badge-ok">Aprobado</span></td>
                            <td><span class="doc-chip">Acta_Junta_2026.pdf</span></td>
                        </tr>
                        <tr>
                            <td><strong>Libro de Matrícula de Acciones / Socios</strong></td>
                            <td>Actualizado Ago 2025</td>
                            <td>Legalizado ante Notario · Asiento N° 04 vigente</td>
                            <td><span class="state-badge badge-ok">Al día</span></td>
                            <td><span class="doc-chip">Matricula_Acciones.pdf</span></td>
                        </tr>
                        <tr>
                            <td><strong>Certificado de Vigencia Societaria</strong></td>
                            <td>Emitido 15/10/2026</td>
                            <td>Vigencia de Persona Jurídica y Representantes</td>
                            <td><span class="state-badge badge-ok">Vigente</span></td>
                            <td><span class="doc-chip">Vigencia_SUNARP.pdf</span></td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>
    </div>

    <!-- VISTA 3: DIRECTORIO DE PROFESIONALES Y HONORARIOS POR PAÍS -->
    <div id="viewDirectorio" style="display: none;">
        <div class="prof-grid" id="gridDirectorio">
            <div class="prof-card">
                <div>
                    <div class="prof-card-top">
                        <div>
                            <h4>Abg. Carlos Torres</h4>
                            <div class="row-sub">Estudio Torres & Asociados · Lima, Perú</div>
                        </div>
                        <span class="state-badge badge-ok">Perú</span>
                    </div>
                    <div class="prof-card-grid">
                        <div>
                            <div class="lbl">Especialidad</div>
                            <div class="val">Inmobiliario, Contratos y Notarial</div>
                        </div>
                        <div>
                            <div class="lbl">Honorarios Aprobados</div>
                            <div class="val">USD $1,200 por contrato / gestión</div>
                        </div>
                        <div>
                            <div class="lbl">Contacto</div>
                            <div class="val">ctorres@estudiotorres.pe · +51 1 445-8900</div>
                        </div>
                        <div>
                            <div class="lbl">Trabajos Solicitados</div>
                            <div class="val" style="color: #2563eb;">2 activos (Arrendamiento, Marca)</div>
                        </div>
                    </div>
                </div>
                <div style="text-align: right;">
                    <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Nuevo asunto Perú', 'Perú', 'Estudio Torres')">Asignar trabajo / avance</a>
                </div>
            </div>

            <div class="prof-card">
                <div>
                    <div class="prof-card-top">
                        <div>
                            <h4>Abg. Valentina Valdés</h4>
                            <div class="row-sub">Estudio Jurídico Valdés & Cía. · Santiago, Chile</div>
                        </div>
                        <span class="state-badge badge-ok">Chile</span>
                    </div>
                    <div class="prof-card-grid">
                        <div>
                            <div class="lbl">Especialidad</div>
                            <div class="val">Poderes, Notarial y Societario</div>
                        </div>
                        <div>
                            <div class="lbl">Honorarios Aprobados</div>
                            <div class="val">UF 22 por tramitación de poder</div>
                        </div>
                        <div>
                            <div class="lbl">Contacto</div>
                            <div class="val">vvaldes@estudiovaldes.cl · +56 2 2341-7780</div>
                        </div>
                        <div>
                            <div class="lbl">Trabajos Solicitados</div>
                            <div class="val" style="color: #2563eb;">1 activo (Poderes Nipponflex)</div>
                        </div>
                    </div>
                </div>
                <div style="text-align: right;">
                    <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Nuevo asunto Chile', 'Chile', 'Estudio Valdés')">Asignar trabajo / avance</a>
                </div>
            </div>

            <div class="prof-card">
                <div>
                    <div class="prof-card-top">
                        <div>
                            <h4>Lic. Roberto Morales</h4>
                            <div class="row-sub">Despacho Morales & Asociados S.C. · CDMX, México</div>
                        </div>
                        <span class="state-badge badge-danger">México</span>
                    </div>
                    <div class="prof-card-grid">
                        <div>
                            <div class="lbl">Especialidad</div>
                            <div class="val">Fiscal, Tributario SAT y Corporativo</div>
                        </div>
                        <div>
                            <div class="lbl">Honorarios Aprobados</div>
                            <div class="val">$18,000 MXN / declaración anual</div>
                        </div>
                        <div>
                            <div class="lbl">Contacto</div>
                            <div class="val">rmorales@despachomorales.mx · +52 55 5280-4411</div>
                        </div>
                        <div>
                            <div class="lbl">Trabajos Solicitados</div>
                            <div class="val" style="color: #dc2626;">1 con alerta (Obligación SAT)</div>
                        </div>
                    </div>
                </div>
                <div style="text-align: right;">
                    <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Obligación tributaria anual', 'México', 'Despacho Morales')">Asignar trabajo / avance</a>
                </div>
            </div>

            <div class="prof-card">
                <div>
                    <div class="prof-card-top">
                        <div>
                            <h4>Dra. Carolina Restrepo</h4>
                            <div class="row-sub">Consultores Andinos Legales · Bogotá, Colombia</div>
                        </div>
                        <span class="state-badge badge-warn">Colombia</span>
                    </div>
                    <div class="prof-card-grid">
                        <div>
                            <div class="lbl">Especialidad</div>
                            <div class="val">Comercial, Cambiario e Impuestos</div>
                        </div>
                        <div>
                            <div class="lbl">Honorarios Aprobados</div>
                            <div class="val">USD $950 por dictamen de contrato</div>
                        </div>
                        <div>
                            <div class="lbl">Contacto</div>
                            <div class="val">crestrepo@consultoresandinos.co · +57 1 742-1200</div>
                        </div>
                        <div>
                            <div class="lbl">Trabajos Solicitados</div>
                            <div class="val" style="color: #2563eb;">1 activo (Distribución)</div>
                        </div>
                    </div>
                </div>
                <div style="text-align: right;">
                    <a href="javascript:void(0)" class="link-btn-row" onclick="registrarPara('Revisión de contrato distribución', 'Colombia', 'Consultores Andinos')">Asignar trabajo / avance</a>
                </div>
            </div>
        </div>
    </div>

    <!-- ===== VISTA MATRIZ DE OBLIGACIONES POR PAÍS (SECCIÓN 2.7) ===== -->
    <div id="viewObligaciones" style="display: none;">
        <!-- KPI Strip -->
        <div class="oblig-kpi-strip">
            <div class="oblig-kpi-card">
                <div class="k-num" id="kpiTotalOblig">6</div>
                <div class="k-lbl">Obligaciones Registradas</div>
            </div>
            <div class="oblig-kpi-card">
                <div class="k-num" style="color: #16a34a;">5 (83%)</div>
                <div class="k-lbl">Validadas por Abogado Local</div>
            </div>
            <div class="oblig-kpi-card">
                <div class="k-num" style="color: #ea580c;" id="kpiSinValidar">1</div>
                <div class="k-lbl">Sin Validar (Alerta)</div>
            </div>
            <div class="oblig-kpi-card">
                <div class="k-num" style="color: #dc2626;">2</div>
                <div class="k-lbl">Vencimientos Próximos</div>
            </div>
            <div class="oblig-kpi-card">
                <div class="k-num" style="color: #2563eb;">3</div>
                <div class="k-lbl">Evidencias Cumplidas</div>
            </div>
        </div>

        <div class="oblig-info-banner-saas">
            <div class="oblig-info-text">
                <i class="fas fa-shield-alt" style="color: #2563eb; font-size: 1.1rem; margin-right: 8px; vertical-align: middle;"></i>
                <strong>Matriz de Cumplimiento Regulatorio e Internacional (2.7):</strong>
                Supervisión obligatoria por país. <em>"El sistema no da por existente una obligación que nadie validó"</em>: 
                requiere certificación formal del abogado local y custodia digital de evidencias con avisos escalonados.
            </div>
            <a href="javascript:void(0)" class="btn-main-blue" style="white-space: nowrap !important; padding: 7px 16px !important;" onclick="openModalNuevaObligacion()">
                <i class="fas fa-plus"></i> Nueva Obligación
            </a>
        </div>

        <div class="clean-card">
            <table class="clean-table" id="tablaObligaciones">
                <thead>
                    <tr>
                        <th style="width: 160px;">País & Filial</th>
                        <th style="width: 140px;">Materia & Autoridad</th>
                        <th>Obligación & Fundamento</th>
                        <th style="width: 145px;">Periodicidad & Vencimiento</th>
                        <th style="width: 155px;">Avisos Escalonados</th>
                        <th style="width: 180px;">Validación Profesional Local</th>
                        <th style="width: 140px;">Evidencia & Estado</th>
                        <th style="text-align: right; width: 140px;">Acciones</th>
                    </tr>
                </thead>
                <tbody>
                    <!-- FILA 1: PERÚ TRIBUTARIA -->
                    <tr data-pais="Perú" data-materia="Tributaria" data-estado="CUMPLIDA" data-validado="SI">
                        <td>
                            <div class="country-box-cell">
                                <div class="country-title-row">
                                    <img src="https://flagcdn.com/24x18/pe.png" class="legal-flag-img" alt="Perú" />
                                    <span>Perú</span>
                                </div>
                                <div class="country-soc-tag">Nipponflex Perú S.A.C.</div>
                            </div>
                        </td>
                        <td>
                            <span class="badge-materia badge-materia-tributaria">Tributaria</span>
                            <div class="row-sub">SUNAT (Perú)</div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="row-title-link" onclick="openModalDetalleObligacion('Declaración mensual PDT 621 (IGV - Renta)', 'Perú', 'Nipponflex Perú S.A.C.', 'Tributaria', 'SUNAT (Perú)', 'TUO Código Tributario Art. 88 - D.S. N° 179-2004-EF', 'Mensual', '18/11/2026', 'Abg. Carlos Torres · Estudio Torres', 'Validada formalmente el 05/10/2026', 'Constancia_SUNAT_PDT621.pdf (OP-8891024)', 'Declaración mensual presentada sin observaciones.')">Declaración mensual PDT 621 (IGV - Renta)</a>
                            <span class="norma-pill"><i class="fas fa-balance-scale"></i> TUO Código Tributario Art. 88</span>
                        </td>
                        <td>
                            <div>Mensual · <strong>18/11/2026</strong></div>
                            <span class="state-badge badge-ok" style="margin-top: 3px;">Al día</span>
                        </td>
                        <td>
                            <div class="stepper-schedule" title="Línea de avisos: 30d, 15d enviados. 7d en curso">
                                <span class="stepper-step sent">30d ✓</span>
                                <span class="stepper-step sent">15d ✓</span>
                                <span class="stepper-step active">7d 🔔</span>
                                <span class="stepper-step pending">1d</span>
                            </div>
                        </td>
                        <td>
                            <div class="val-stamp-badge certified">
                                <i class="fas fa-check-circle"></i>
                                <div>
                                    <strong>Validada</strong>
                                    <div class="row-sub">Abg. Carlos Torres · 05/10/2026</div>
                                </div>
                            </div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="doc-chip" onclick="verEvidenciaModal('Constancia_SUNAT_PDT621.pdf', '18/10/2026', 'OP-8891024', 'Declaración mensual presentada sin observaciones.')">
                                <i class="fas fa-file-pdf"></i> Constancia_SUNAT.pdf
                            </a>
                            <div class="row-sub" style="margin-top: 3px;">Form: 8891024 · <span class="state-badge badge-ok" style="padding: 1px 6px; font-size: 0.68rem;">Cumplida</span></div>
                        </td>
                        <td style="text-align: right;">
                            <div class="actions-group-cell">
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalDetalleObligacion('Declaración mensual PDT 621 (IGV - Renta)', 'Perú', 'Nipponflex Perú S.A.C.', 'Tributaria', 'SUNAT (Perú)', 'TUO Código Tributario Art. 88 - D.S. N° 179-2004-EF', 'Mensual', '18/11/2026', 'Abg. Carlos Torres · Estudio Torres', 'Validada formalmente el 05/10/2026', 'Constancia_SUNAT_PDT621.pdf (OP-8891024)', 'Declaración mensual presentada sin observaciones.')" title="Ver ficha completa">
                                    <i class="fas fa-eye"></i> Detalle
                                </a>
                                <a href="javascript:void(0)" class="btn-action-primary" onclick="openModalSubirEvidencia('PDT 621 (IGV - Renta)', 'Perú', 'Nipponflex Perú S.A.C.')" title="Subir soporte digital">
                                    <i class="fas fa-upload"></i>
                                </a>
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalPedirEvidencia('Abg. Carlos Torres', 'torres@estudio.pe', 'Declaración PDT 621 (IGV - Renta)', 'Perú', '18/11/2026')" title="Recordatorio por correo">
                                    <i class="fas fa-paper-plane"></i>
                                </a>
                            </div>
                        </td>
                    </tr>

                    <!-- FILA 2: MÉXICO TRIBUTARIA (ALERTA) -->
                    <tr data-pais="México" data-materia="Tributaria" data-estado="ALERT" data-validado="SI">
                        <td>
                            <div class="country-box-cell">
                                <div class="country-title-row">
                                    <img src="https://flagcdn.com/24x18/mx.png" class="legal-flag-img" alt="México" />
                                    <span>México</span>
                                </div>
                                <div class="country-soc-tag">Nipponflex México S.A. de C.V.</div>
                            </div>
                        </td>
                        <td>
                            <span class="badge-materia badge-materia-tributaria">Tributaria</span>
                            <div class="row-sub">SAT (México)</div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="row-title-link" onclick="openModalDetalleObligacion('Declaración informativa partes relacionadas (DIM)', 'México', 'Nipponflex México S.A. de C.V.', 'Tributaria', 'SAT (México)', 'Ley del Impuesto sobre la Renta (LISR) Art. 76 frac. IX y X', 'Anual', '15/11/2026', 'Lic. Roberto Morales · Despacho Morales', 'Validada formalmente el 12/09/2026', 'Sin evidencia adjunta', 'Aviso de 7 días despachado. Pendiente entrega de acuse por parte del contador.')">Declaración informativa partes relacionadas (DIM)</a>
                            <span class="norma-pill"><i class="fas fa-balance-scale"></i> LISR Art. 76 frac. IX y X</span>
                        </td>
                        <td>
                            <div>Anual · <strong style="color: #dc2626;">15/11/2026</strong></div>
                            <span class="state-badge badge-danger" style="margin-top: 3px;">Vence en 4 días</span>
                        </td>
                        <td>
                            <div class="stepper-schedule" title="Línea de avisos: 30d, 15d, 7d enviados. 1d próximo">
                                <span class="stepper-step sent">30d ✓</span>
                                <span class="stepper-step sent">15d ✓</span>
                                <span class="stepper-step sent">7d ✓</span>
                                <span class="stepper-step active">1d 🔔</span>
                            </div>
                        </td>
                        <td>
                            <div class="val-stamp-badge certified">
                                <i class="fas fa-check-circle"></i>
                                <div>
                                    <strong>Validada</strong>
                                    <div class="row-sub">Lic. Roberto Morales · 12/09/2026</div>
                                </div>
                            </div>
                        </td>
                        <td>
                            <span class="state-badge badge-danger">Sin evidencia</span>
                            <div class="row-sub" style="color: #b91c1c; margin-top: 3px;">Aviso 7d despachado</div>
                        </td>
                        <td style="text-align: right;">
                            <div class="actions-group-cell">
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalDetalleObligacion('Declaración informativa partes relacionadas (DIM)', 'México', 'Nipponflex México S.A. de C.V.', 'Tributaria', 'SAT (México)', 'Ley del Impuesto sobre la Renta (LISR) Art. 76 frac. IX y X', 'Anual', '15/11/2026', 'Lic. Roberto Morales · Despacho Morales', 'Validada formalmente el 12/09/2026', 'Sin evidencia adjunta', 'Aviso de 7 días despachado. Pendiente entrega de acuse por parte del contador.')" title="Ver ficha completa">
                                    <i class="fas fa-eye"></i> Detalle
                                </a>
                                <a href="javascript:void(0)" class="btn-action-primary" onclick="openModalSubirEvidencia('Declaración informativa DIM', 'México', 'Nipponflex México S.A. de C.V.')">
                                    <i class="fas fa-upload"></i>
                                </a>
                                <a href="javascript:void(0)" class="btn-action-alert" onclick="openModalPedirEvidencia('Lic. Roberto Morales', 'morales@despachomorales.mx', 'Declaración Informativa Partes Relacionadas (DIM)', 'México', '15/11/2026')" title="Urgir comprobante">
                                    <i class="fas fa-bell"></i>
                                </a>
                            </div>
                        </td>
                    </tr>

                    <!-- FILA 3: PERÚ CONTRACTUAL (INTEGRACIÓN CONTRATOS) -->
                    <tr data-pais="Perú" data-materia="Contractual" data-estado="CUMPLIDA" data-validado="SI">
                        <td>
                            <div class="country-box-cell">
                                <div class="country-title-row">
                                    <img src="https://flagcdn.com/24x18/pe.png" class="legal-flag-img" alt="Perú" />
                                    <span>Perú</span>
                                </div>
                                <div class="country-soc-tag">Nipponflex Perú S.A.C.</div>
                            </div>
                        </td>
                        <td>
                            <span class="badge-materia badge-materia-contractual">Contractual</span>
                            <div class="row-sub">Notaría 14 / Inmobiliaria Andina</div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="row-title-link" onclick="openModalDetalleObligacion('Renovación póliza de seguro y garantía de local', 'Perú', 'Nipponflex Perú S.A.C.', 'Contractual', 'Notaría 14 / Inmobiliaria Andina', 'Contrato A-001 de Arrendamiento Comercial (Cláusulas 8.2 y 12)', 'Anual / Contractual', '25/11/2026', 'Abg. Carlos Torres · Estudio Torres', 'Validada formalmente el 20/10/2026', 'Poliza_Seguro_Rimac_2026.pdf (POL-RIMAC-77812)', 'Póliza renovada con cobertura multirriesgo y endoso a favor del arrendador.')">Renovación póliza de seguro y garantía de local comercial</a>
                            <span class="norma-pill"><i class="fas fa-link"></i> Contrato A-001 (Cláusula 8.2 y 12)</span>
                        </td>
                        <td>
                            <div>Anual / Contractual · <strong>25/11/2026</strong></div>
                            <span class="state-badge badge-ok" style="margin-top: 3px;">Al día</span>
                        </td>
                        <td>
                            <div class="stepper-schedule" title="Línea de avisos: 30d enviado. 15d activo">
                                <span class="stepper-step sent">30d ✓</span>
                                <span class="stepper-step active">15d 🔔</span>
                                <span class="stepper-step pending">7d</span>
                                <span class="stepper-step pending">1d</span>
                            </div>
                        </td>
                        <td>
                            <div class="val-stamp-badge certified">
                                <i class="fas fa-check-circle"></i>
                                <div>
                                    <strong>Validada</strong>
                                    <div class="row-sub">Abg. Carlos Torres · 20/10/2026</div>
                                </div>
                            </div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="doc-chip" onclick="verEvidenciaModal('Poliza_Seguro_Rimac_2026.pdf', '02/11/2026', 'POL-RIMAC-77812', 'Póliza renovada con cobertura total contra todo riesgo.')">
                                <i class="fas fa-file-pdf"></i> Poliza_Rimac.pdf
                            </a>
                            <div class="row-sub" style="margin-top: 3px;">Póliza: 77812 · <span class="state-badge badge-ok" style="padding: 1px 6px; font-size: 0.68rem;">Cumplida</span></div>
                        </td>
                        <td style="text-align: right;">
                            <div class="actions-group-cell">
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalDetalleObligacion('Renovación póliza de seguro y garantía de local', 'Perú', 'Nipponflex Perú S.A.C.', 'Contractual', 'Notaría 14 / Inmobiliaria Andina', 'Contrato A-001 de Arrendamiento Comercial (Cláusulas 8.2 y 12)', 'Anual / Contractual', '25/11/2026', 'Abg. Carlos Torres · Estudio Torres', 'Validada formalmente el 20/10/2026', 'Poliza_Seguro_Rimac_2026.pdf (POL-RIMAC-77812)', 'Póliza renovada con cobertura multirriesgo y endoso a favor del arrendador.')" title="Ver ficha completa">
                                    <i class="fas fa-eye"></i> Detalle
                                </a>
                                <a href="javascript:void(0)" class="btn-action-primary" onclick="openModalSubirEvidencia('Renovación póliza seguro (A-001)', 'Perú', 'Nipponflex Perú S.A.C.')">
                                    <i class="fas fa-upload"></i>
                                </a>
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalPedirEvidencia('Abg. Carlos Torres', 'torres@estudio.pe', 'Renovación de póliza y garantía local (A-001)', 'Perú', '25/11/2026')">
                                    <i class="fas fa-paper-plane"></i>
                                </a>
                            </div>
                        </td>
                    </tr>

                    <!-- FILA 4: CHILE SOCIETARIA -->
                    <tr data-pais="Chile" data-materia="Societaria" data-estado="CUMPLIDA" data-validado="SI">
                        <td>
                            <div class="country-box-cell">
                                <div class="country-title-row">
                                    <img src="https://flagcdn.com/24x18/cl.png" class="legal-flag-img" alt="Chile" />
                                    <span>Chile</span>
                                </div>
                                <div class="country-soc-tag">Nipponflex Chile SpA</div>
                            </div>
                        </td>
                        <td>
                            <span class="badge-materia badge-materia-societaria">Societaria</span>
                            <div class="row-sub">Conservador de Comercio Santiago</div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="row-title-link" onclick="openModalDetalleObligacion('Inscripción registral y publicación de poderes SpA', 'Chile', 'Nipponflex Chile SpA', 'Societaria', 'Conservador de Bienes Raíces de Santiago', 'Ley 20.190 de SpA · Código de Comercio Art. 426', 'Eventual / Trámite', '10/11/2026', 'Abg. Valentina Valdés · Estudio Valdés', 'Validada formalmente el 15/10/2026', 'Inscripcion_CBRS.pdf (Fs. 54120 N° 28114)', 'Poderes inscritos en el Registro de Comercio de Santiago y publicados en el Diario Oficial.')">Inscripción registral y publicación de poderes SpA</a>
                            <span class="norma-pill"><i class="fas fa-balance-scale"></i> Ley 20.190 · C. Com. Art. 426</span>
                        </td>
                        <td>
                            <div>Eventual / Trámite · <strong>10/11/2026</strong></div>
                            <span class="state-badge badge-ok" style="margin-top: 3px;">Al día</span>
                        </td>
                        <td>
                            <div class="stepper-schedule" title="Línea de avisos: todos despachados">
                                <span class="stepper-step sent">30d ✓</span>
                                <span class="stepper-step sent">15d ✓</span>
                                <span class="stepper-step sent">7d ✓</span>
                                <span class="stepper-step sent">1d ✓</span>
                            </div>
                        </td>
                        <td>
                            <div class="val-stamp-badge certified">
                                <i class="fas fa-check-circle"></i>
                                <div>
                                    <strong>Validada</strong>
                                    <div class="row-sub">Abg. Valentina Valdés · 15/10/2026</div>
                                </div>
                            </div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="doc-chip" onclick="verEvidenciaModal('Copia_Inscripcion_Fs54120.pdf', '08/11/2026', 'CBRS-54120', 'Inscripción a Fojas 54120 N° 28114 del Registro de Comercio.')">
                                <i class="fas fa-file-pdf"></i> Inscripcion_CBRS.pdf
                            </a>
                            <div class="row-sub" style="margin-top: 3px;">Fs. 54120 · <span class="state-badge badge-ok" style="padding: 1px 6px; font-size: 0.68rem;">Cumplida</span></div>
                        </td>
                        <td style="text-align: right;">
                            <div class="actions-group-cell">
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalDetalleObligacion('Inscripción registral y publicación de poderes SpA', 'Chile', 'Nipponflex Chile SpA', 'Societaria', 'Conservador de Bienes Raíces de Santiago', 'Ley 20.190 de SpA · Código de Comercio Art. 426', 'Eventual / Trámite', '10/11/2026', 'Abg. Valentina Valdés · Estudio Valdés', 'Validada formalmente el 15/10/2026', 'Inscripcion_CBRS.pdf (Fs. 54120 N° 28114)', 'Poderes inscritos en el Registro de Comercio de Santiago y publicados en el Diario Oficial.')" title="Ver ficha completa">
                                    <i class="fas fa-eye"></i> Detalle
                                </a>
                                <a href="javascript:void(0)" class="btn-action-primary" onclick="openModalSubirEvidencia('Inscripción poderes SpA', 'Chile', 'Nipponflex Chile SpA')">
                                    <i class="fas fa-upload"></i>
                                </a>
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalPedirEvidencia('Abg. Valentina Valdés', 'vvaldes@estudiovaldes.cl', 'Inscripción de poderes y reforma SpA', 'Chile', '10/11/2026')">
                                    <i class="fas fa-paper-plane"></i>
                                </a>
                            </div>
                        </td>
                    </tr>

                    <!-- FILA 5: COLOMBIA REGULATORIA (SIN VALIDAR - REGLA DE ORO) -->
                    <tr data-pais="Colombia" data-materia="Regulatoria" data-estado="SIN_VALIDAR" data-validado="NO">
                        <td>
                            <div class="country-box-cell">
                                <div class="country-title-row">
                                    <img src="https://flagcdn.com/24x18/co.png" class="legal-flag-img" alt="Colombia" />
                                    <span>Colombia</span>
                                </div>
                                <div class="country-soc-tag">Nipponflex Colombia S.A.S.</div>
                            </div>
                        </td>
                        <td>
                            <span class="badge-materia badge-materia-regulatoria">Regulatoria</span>
                            <div class="row-sub">DIAN / SuperSociedades</div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="row-title-link" onclick="openModalDetalleObligacion('Actualización Registro Único Beneficiarios Finales (RUB)', 'Colombia', 'Nipponflex Colombia S.A.S.', 'Regulatoria', 'DIAN / SuperSociedades', 'Estatuto Tributario Art. 631-5 · Resoluciones DIAN 000165 y 001240', 'Anual', '30/11/2026', 'Dra. Carolina Restrepo · Consultores Andinos', 'Pendiente de validación formal en Colombia', 'Sin evidencia adjunta', 'La obligación aún no cuenta con la certificación formal del profesional local.')">Actualización del Registro Único de Beneficiarios Finales (RUB)</a>
                            <span class="norma-pill"><i class="fas fa-balance-scale"></i> Estatuto Tributario Art. 631-5</span>
                        </td>
                        <td>
                            <div>Anual · <strong>30/11/2026</strong></div>
                            <span class="state-badge badge-warn" style="margin-top: 3px;">Vence en 18 días</span>
                        </td>
                        <td>
                            <div class="stepper-schedule" title="Línea de avisos: 30d enviado. 15d pendiente">
                                <span class="stepper-step sent">30d ✓</span>
                                <span class="stepper-step active">15d 🔔</span>
                                <span class="stepper-step pending">7d</span>
                                <span class="stepper-step pending">1d</span>
                            </div>
                        </td>
                        <td>
                            <div class="val-stamp-badge uncertified">
                                <i class="fas fa-exclamation-triangle"></i>
                                <div>
                                    <strong>Sin validar</strong>
                                    <div class="row-sub">
                                        <a href="javascript:void(0)" style="color: #2563eb; font-weight: 700; text-decoration: underline;" onclick="validarObligacion('Actualización RUB Colombia', 'Dra. Carolina Restrepo')">
                                            Validar ahora
                                        </a>
                                    </div>
                                </div>
                            </div>
                        </td>
                        <td>
                            <span class="state-badge badge-warn">Sin evidencia</span>
                            <div class="row-sub" style="color: #b45309; margin-top: 3px;">Requiere validación</div>
                        </td>
                        <td style="text-align: right;">
                            <div class="actions-group-cell">
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalDetalleObligacion('Actualización Registro Único Beneficiarios Finales (RUB)', 'Colombia', 'Nipponflex Colombia S.A.S.', 'Regulatoria', 'DIAN / SuperSociedades', 'Estatuto Tributario Art. 631-5 · Resoluciones DIAN 000165 y 001240', 'Anual', '30/11/2026', 'Dra. Carolina Restrepo · Consultores Andinos', 'Pendiente de validación formal en Colombia', 'Sin evidencia adjunta', 'La obligación aún no cuenta con la certificación formal del profesional local.')" title="Ver ficha completa">
                                    <i class="fas fa-eye"></i> Detalle
                                </a>
                                <a href="javascript:void(0)" class="btn-action-primary" style="background: #f0fdf4 !important; border-color: #86efac !important; color: #166534 !important;" onclick="validarObligacion('Actualización RUB Colombia', 'Dra. Carolina Restrepo')">
                                    <i class="fas fa-check"></i>
                                </a>
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalPedirEvidencia('Dra. Carolina Restrepo', 'crestrepo@consultoresandinos.co', 'Actualización de Beneficiarios Finales (RUB)', 'Colombia', '30/11/2026')">
                                    <i class="fas fa-paper-plane"></i>
                                </a>
                            </div>
                        </td>
                    </tr>

                    <!-- FILA 6: ECUADOR LABORAL -->
                    <tr data-pais="Ecuador" data-materia="Laboral" data-estado="ALERT" data-validado="SI">
                        <td>
                            <div class="country-box-cell">
                                <div class="country-title-row">
                                    <img src="https://flagcdn.com/24x18/ec.png" class="legal-flag-img" alt="Ecuador" />
                                    <span>Ecuador</span>
                                </div>
                                <div class="country-soc-tag">Grupo Andino S.A.S.</div>
                            </div>
                        </td>
                        <td>
                            <span class="badge-materia badge-materia-laboral">Laboral</span>
                            <div class="row-sub">MDT / IESS (Ecuador)</div>
                        </td>
                        <td>
                            <a href="javascript:void(0)" class="row-title-link" onclick="openModalDetalleObligacion('Registro y legalización décimo tercer sueldo SUT', 'Ecuador', 'Grupo Andino S.A.S.', 'Laboral', 'Ministerio del Trabajo (MDT) / IESS', 'Código del Trabajo Art. 111 · Acuerdos Ministeriales MDT', 'Anual', '24/12/2026', 'Abogada 1 (Nuestra Firma)', 'Validada formalmente el 01/11/2026', 'En preparación (Cálculo de nómina en curso)', 'Registro obligatorio en la plataforma SUT del Ministerio del Trabajo.')">Registro y legalización de décimo tercer sueldo en sistema SUT</a>
                            <span class="norma-pill"><i class="fas fa-balance-scale"></i> Código del Trabajo Art. 111</span>
                        </td>
                        <td>
                            <div>Anual · <strong>24/12/2026</strong></div>
                            <span class="state-badge badge-ok" style="margin-top: 3px;">Al día</span>
                        </td>
                        <td>
                            <div class="stepper-schedule" title="Línea de avisos: 30d próximo">
                                <span class="stepper-step active">30d 🔔</span>
                                <span class="stepper-step pending">15d</span>
                                <span class="stepper-step pending">7d</span>
                                <span class="stepper-step pending">1d</span>
                            </div>
                        </td>
                        <td>
                            <div class="val-stamp-badge certified">
                                <i class="fas fa-check-circle"></i>
                                <div>
                                    <strong>Validada</strong>
                                    <div class="row-sub">Abogada 1 (Nuestra Firma) · 01/11/2026</div>
                                </div>
                            </div>
                        </td>
                        <td>
                            <span class="state-badge badge-warn">En preparación</span>
                            <div class="row-sub" style="margin-top: 3px;">Nómina en cálculo</div>
                        </td>
                        <td style="text-align: right;">
                            <div class="actions-group-cell">
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalDetalleObligacion('Registro y legalización décimo tercer sueldo SUT', 'Ecuador', 'Grupo Andino S.A.S.', 'Laboral', 'Ministerio del Trabajo (MDT) / IESS', 'Código del Trabajo Art. 111 · Acuerdos Ministeriales MDT', 'Anual', '24/12/2026', 'Abogada 1 (Nuestra Firma)', 'Validada formalmente el 01/11/2026', 'En preparación (Cálculo de nómina en curso)', 'Registro obligatorio en la plataforma SUT del Ministerio del Trabajo.')" title="Ver ficha completa">
                                    <i class="fas fa-eye"></i> Detalle
                                </a>
                                <a href="javascript:void(0)" class="btn-action-primary" onclick="openModalSubirEvidencia('Décimo tercer sueldo SUT', 'Ecuador', 'Grupo Andino S.A.S.')">
                                    <i class="fas fa-upload"></i>
                                </a>
                                <a href="javascript:void(0)" class="btn-action-secondary" onclick="openModalPedirEvidencia('Abogada 1', 'abogada1@estudiojuridico.com', 'Legalización Décimo Tercer Sueldo SUT', 'Ecuador', '24/12/2026')">
                                    <i class="fas fa-paper-plane"></i>
                                </a>
                            </div>
                        </td>
                    </tr>
                </tbody>
            </table>
            <div class="table-footer-bar">
                <div>Mostrando <strong>6</strong> obligaciones regulatorias y contractuales validadas</div>
                <div style="font-size: 0.76rem; color: #64748b;">
                    <i class="fas fa-shield-alt" style="color: #2563eb;"></i> Sincronizado automáticamente con Contratos (2.4) y Sociedades (2.6)
                </div>
            </div>
        </div>
    </div>
</div>

<div class="legal-modal-backdrop" id="modalAvance">
    <div class="legal-modal-dialog">
        <div class="legal-modal-head">
            <h3>Registrar Avance o Correo del Profesional</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalRegistroAvance()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>País</label>
                    <select id="modalPais">
                        <option value="Perú">Perú</option>
                        <option value="Chile">Chile</option>
                        <option value="México">México</option>
                        <option value="Colombia">Colombia</option>
                        <option value="Ecuador">Ecuador</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Asunto Relacionado</label>
                    <input type="text" id="modalAsunto" placeholder="Ej: Contrato de arrendamiento" />
                </div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Profesional / Firma Externa</label>
                    <input type="text" id="modalProfesional" placeholder="Ej: Estudio Torres" />
                </div>
                <div class="legal-field">
                    <label>Fecha del Informe / Correo</label>
                    <input type="date" id="modalFecha" />
                </div>
            </div>

            <div class="legal-field">
                <label>Detalle del Avance o Texto del Correo Recibido</label>
                <textarea id="modalDetalle" rows="3" placeholder="Pega aquí el contenido del correo o las observaciones enviadas por el profesional..."></textarea>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Documento Recibido (Opcional)</label>
                    <input type="file" id="modalArchivo" />
                </div>
                <div class="legal-field">
                    <label>Fecha Comprometida</label>
                    <input type="date" id="modalFechaComprometida" />
                </div>
            </div>

            <div class="legal-field">
                <label>Siguiente Paso a Realizar</label>
                <input type="text" id="modalSiguientePaso" placeholder="Ej: Respuesta nuestra antes del 15/11" />
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalRegistroAvance()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-main-blue" onclick="guardarAvanceSimulado()">Guardar avance</a>
        </div>
    </div>
</div>

<!-- MODAL SOCIEDADES / PODERES -->
<div class="legal-modal-backdrop" id="modalSociedad">
    <div class="legal-modal-dialog">
        <div class="legal-modal-head">
            <h3>Registrar Sociedad o Poder / Nombramiento</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalSociedad()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Tipo de Registro</label>
                    <select id="socTipoRegistro">
                        <option value="PODER">Poder / Nombramiento</option>
                        <option value="SOCIEDAD">Nueva Sociedad / Filial</option>
                        <option value="ACTA">Junta / Acta / EE.FF.</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Sociedad y País</label>
                    <select id="socModalEntidad">
                        <option value="Nipponflex Perú S.A.C.">Nipponflex Perú S.A.C.</option>
                        <option value="Nipponflex Chile SpA">Nipponflex Chile SpA</option>
                        <option value="Nipponflex México S.A. de C.V.">Nipponflex México S.A. de C.V.</option>
                        <option value="Nipponflex Colombia S.A.S.">Nipponflex Colombia S.A.S.</option>
                        <option value="Grupo Andino S.A.S. (Ecuador)">Grupo Andino S.A.S. (Ecuador)</option>
                        <option value="Pérez & Asociados S.A. (Ecuador)">Pérez & Asociados S.A. (Ecuador)</option>
                    </select>
                </div>
            </div>
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>A quién se otorga / Titular</label>
                    <input type="text" id="socModalTitular" placeholder="Nombre del representante o apoderado" />
                </div>
                <div class="legal-field">
                    <label>Cargo / Clase de Poder</label>
                    <input type="text" id="socModalCargo" placeholder="Ej: Gerente General / Poder Especial" />
                </div>
            </div>
            <div class="legal-field">
                <label>Facultades Otorgadas</label>
                <textarea id="socModalFacultades" rows="3" placeholder="Ej: Representación legal y bancaria hasta USD $50,000..."></textarea>
            </div>
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Fecha Otorgamiento</label>
                    <input type="date" id="socModalDesde" />
                </div>
                <div class="legal-field">
                    <label>Fecha Vencimiento</label>
                    <input type="date" id="socModalHasta" />
                </div>
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalSociedad()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-main-blue" onclick="guardarSociedadSimulada()">Guardar registro</a>
        </div>
    </div>
</div>

<!-- MODAL NUEVO PROFESIONAL -->
<div class="legal-modal-backdrop" id="modalDirectorio">
    <div class="legal-modal-dialog">
        <div class="legal-modal-head">
            <h3>Nuevo Profesional en Directorio</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalRegistroDirectorio()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>País</label>
                    <select id="dirPais">
                        <option value="Perú">Perú</option>
                        <option value="Chile">Chile</option>
                        <option value="México">México</option>
                        <option value="Colombia">Colombia</option>
                        <option value="Argentina">Argentina</option>
                        <option value="Costa Rica">Costa Rica</option>
                        <option value="Portugal">Portugal</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Nombre del Profesional</label>
                    <input type="text" id="dirNombre" placeholder="Ej: Abg. Carlos Torres" />
                </div>
            </div>
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Firma / Despacho</label>
                    <input type="text" id="dirFirma" placeholder="Ej: Estudio Torres & Asociados" />
                </div>
                <div class="legal-field">
                    <label>Especialidad</label>
                    <input type="text" id="dirEspecialidad" placeholder="Ej: Inmobiliario, Societario" />
                </div>
            </div>
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Correo Electrónico</label>
                    <input type="email" id="dirEmail" placeholder="contacto@despacho.com" />
                </div>
                <div class="legal-field">
                    <label>Honorarios Aprobados</label>
                    <input type="text" id="dirHonorarios" placeholder="Ej: USD $1,200 por contrato" />
                </div>
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalRegistroDirectorio()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-main-blue" onclick="guardarDirectorioSimulado()">Guardar profesional</a>
        </div>
    </div>
</div>

<!-- ===== MODAL NUEVA OBLIGACIÓN (2.7) ===== -->
<div class="legal-modal-backdrop" id="modalNuevaObligacion">
    <div class="legal-modal-dialog" style="max-width: 650px !important;">
        <div class="legal-modal-head">
            <h3>+ Registrar Nueva Obligación por País </h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalNuevaObligacion()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>País</label>
                    <select id="obligModalPais" onchange="actualizarSociedadesModalOblig()">
                        <option value="Perú">Perú</option>
                        <option value="Chile">Chile</option>
                        <option value="México">México</option>
                        <option value="Colombia">Colombia</option>
                        <option value="Ecuador">Ecuador</option>
                        <option value="Argentina">Argentina</option>
                        <option value="Costa Rica">Costa Rica</option>
                        <option value="Portugal">Portugal</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Sociedad / Entidad</label>
                    <select id="obligModalSociedad">
                        <option value="Nipponflex Perú S.A.C.">Nipponflex Perú S.A.C.</option>
                        <option value="Nipponflex Chile SpA">Nipponflex Chile SpA</option>
                        <option value="Nipponflex México S.A. de C.V.">Nipponflex México S.A. de C.V.</option>
                        <option value="Nipponflex Colombia S.A.S.">Nipponflex Colombia S.A.S.</option>
                        <option value="Grupo Andino S.A.S.">Grupo Andino S.A.S. (Ecuador)</option>
                        <option value="Pérez & Asociados S.A.">Pérez & Asociados S.A. (Ecuador)</option>
                    </select>
                </div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Materia</label>
                    <select id="obligModalMateria">
                        <option value="Tributaria">Tributaria</option>
                        <option value="Societaria">Societaria</option>
                        <option value="Laboral">Laboral</option>
                        <option value="Regulatoria">Regulatoria</option>
                        <option value="Contractual">Contractual (Nacida de contrato)</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Autoridad / Contraparte</label>
                    <input type="text" id="obligModalAutoridad" placeholder="Ej: SUNAT, SAT, SRI, SII, Notaría..." />
                </div>
            </div>

            <div class="legal-field">
                <label>Título de la Obligación</label>
                <input type="text" id="obligModalTitulo" placeholder="Ej: Declaración Jurada Anual del Impuesto a la Renta" />
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Fundamento Normativo o Contractual</label>
                    <input type="text" id="obligModalFundamento" placeholder="Ej: Art. 54 LIR / Contrato A-001 Cláusula 8.2" />
                </div>
                <div class="legal-field">
                    <label>¿Origen en Contrato Firmado? (Opcional)</label>
                    <select id="obligModalContratoOrigen">
                        <option value="">Ninguno (Norma general)</option>
                        <option value="A-001 Contrato de Arrendamiento Oficinas Lima">A-001 Arrendamiento Oficinas Lima</option>
                        <option value="A-002 Suministro y Distribución Santiago">A-002 Suministro Santiago</option>
                        <option value="A-007 Contrato Distribución Bogotá">A-007 Distribución Bogotá</option>
                    </select>
                </div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Periodicidad</label>
                    <select id="obligModalPeriodicidad">
                        <option value="Mensual">Mensual</option>
                        <option value="Bimestral">Bimestral</option>
                        <option value="Trimestral">Trimestral</option>
                        <option value="Semestral">Semestral</option>
                        <option value="Anual">Anual</option>
                        <option value="Eventual / Trámite">Eventual / Trámite único</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Fecha Límite de Vencimiento</label>
                    <input type="date" id="obligModalFechaVence" />
                </div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Profesional Local Responsable</label>
                    <input type="text" id="obligModalProfesional" placeholder="Ej: Abg. Carlos Torres (Estudio Torres)" />
                </div>
                <div class="legal-field">
                    <label>Avisos Escalonados Previos (Días)</label>
                    <div class="escalonados-chips-row">
                        <div class="escalonado-chip active" id="chipAviso30" onclick="toggleEscalonadoChip('30')">
                            <span class="chip-check"><i class="fas fa-check"></i></span>
                            <span>30 días</span>
                        </div>
                        <div class="escalonado-chip active" id="chipAviso15" onclick="toggleEscalonadoChip('15')">
                            <span class="chip-check"><i class="fas fa-check"></i></span>
                            <span>15 días</span>
                        </div>
                        <div class="escalonado-chip active" id="chipAviso7" onclick="toggleEscalonadoChip('7')">
                            <span class="chip-check"><i class="fas fa-check"></i></span>
                            <span>7 días</span>
                        </div>
                        <div class="escalonado-chip active" id="chipAviso1" onclick="toggleEscalonadoChip('1')">
                            <span class="chip-check"><i class="fas fa-check"></i></span>
                            <span>1 día</span>
                        </div>
                    </div>
                    <!-- Inputs ocultos para compatibilidad (evitan que Telerik RadFormDecorator cree spans deformados) -->
                    <input type="hidden" id="chkAviso30" value="1" />
                    <input type="hidden" id="chkAviso15" value="1" />
                    <input type="hidden" id="chkAviso7" value="1" />
                    <input type="hidden" id="chkAviso1" value="1" />
                </div>
            </div>

            <!-- Regla estricta de validación con Switch iOS -->
            <div class="validation-switch-box" id="valSwitchContainer" onclick="toggleValidacionSwitch()">
                <div class="val-switch-info">
                    <div class="val-switch-title">
                        <i class="fas fa-shield-alt" style="color: #2563eb;"></i>
                        Certificación del Profesional Local
                    </div>
                    <div class="val-switch-sub">
                        ¿Obligación validada formalmente en el país? (Regla: no se da por existente si nadie la certificó)
                    </div>
                </div>
                <div class="ios-switch-ui" id="uiSwitchValidada">
                    <div class="ios-switch-knob"></div>
                </div>
                <input type="hidden" id="chkObligValidada" value="0" />
            </div>

            <div id="boxInputsValidacion" style="display: none; margin-top: 10px; background: #f8fafc; border: 1px dashed #cbd5e1; border-radius: 8px; padding: 12px 14px;">
                <div class="legal-form-row">
                    <div class="legal-field">
                        <label>Nombre del Profesional que Valida</label>
                        <input type="text" id="obligModalValidador" placeholder="Nombre completo del abogado local" />
                    </div>
                    <div class="legal-field">
                        <label>Fecha de Validación</label>
                        <input type="date" id="obligModalFechaValida" />
                    </div>
                </div>
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalNuevaObligacion()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-main-blue" onclick="guardarNuevaObligacion()">Guardar obligación</a>
        </div>
    </div>
</div>

<!-- ===== MODAL SUBIR EVIDENCIA (2.7) ===== -->
<div class="legal-modal-backdrop" id="modalSubirEvidencia">
    <div class="legal-modal-dialog">
        <div class="legal-modal-head">
            <h3>Subir Evidencia de Cumplimiento</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalSubirEvidencia()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-field">
                <label>Obligación Seleccionada</label>
                <input type="text" id="evidenciaObligacion" readonly style="background: #f1f5f9 !important; font-weight: 600;" />
            </div>
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>País</label>
                    <input type="text" id="evidenciaPais" readonly style="background: #f1f5f9 !important;" />
                </div>
                <div class="legal-field">
                    <label>Sociedad</label>
                    <input type="text" id="evidenciaSociedad" readonly style="background: #f1f5f9 !important;" />
                </div>
            </div>
            <div class="legal-field">
                <label>Archivo Comprobante / Formulario (PDF, JPG, PNG)</label>
                <input type="file" id="evidenciaArchivo" />
            </div>
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Fecha Efectiva de Presentación / Pago</label>
                    <input type="date" id="evidenciaFecha" />
                </div>
                <div class="legal-field">
                    <label>N° Constancia / Formulario / Radicado</label>
                    <input type="text" id="evidenciaNumero" placeholder="Ej: OP-9918234 o CBRS-54120" />
                </div>
            </div>
            <div class="legal-field">
                <label>Observaciones de Cumplimiento</label>
                <textarea id="evidenciaObs" rows="2" placeholder="Detalle si se presentó a tiempo, si hubo pago, o notas relevantes para el archivo corporativo..."></textarea>
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalSubirEvidencia()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-main-blue" onclick="guardarEvidencia()">Registrar evidencia</a>
        </div>
    </div>
</div>

<!-- ===== MODAL PEDIR EVIDENCIA AL PROFESIONAL (AVISOS ESCALONADOS) ===== -->
<div class="legal-modal-backdrop" id="modalPedirEvidencia">
    <div class="legal-modal-dialog" style="max-width: 600px !important;">
        <div class="legal-modal-head">
            <h3><i class="fas fa-paper-plane" style="color: #2563eb; margin-right: 6px;"></i> Notificar al Profesional Local (Aviso Escalonado)</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalPedirEvidencia()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Destinatario (Profesional Local)</label>
                    <input type="text" id="avisoDestinatario" readonly style="background: #f8fafc !important;" />
                </div>
                <div class="legal-field">
                    <label>Correo Electrónico</label>
                    <input type="text" id="avisoEmail" readonly style="background: #f8fafc !important;" />
                </div>
            </div>
            <div class="legal-field">
                <label>Asunto del Correo</label>
                <input type="text" id="avisoAsunto" />
            </div>
            <div class="legal-field">
                <label>Cuerpo del Mensaje (Plantilla Corporativa Editable)</label>
                <textarea id="avisoCuerpo" rows="6"></textarea>
            </div>
            <div style="font-size: 0.74rem; color: #64748b; background: #eff6ff; padding: 8px 12px; border-radius: 6px;">
                <i class="fas fa-clock"></i> Este recordatorio quedará registrado en la bitácora del país y reiniciará la alerta de inactividad de 7 días.
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalPedirEvidencia()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-main-blue" onclick="enviarAvisoEscalonado()"><i class="fas fa-envelope"></i> Enviar recordatorio</a>
        </div>
    </div>
</div>

<!-- ===== MODAL VER EVIDENCIA ===== -->
<div class="legal-modal-backdrop" id="modalVerEvidencia">
    <div class="legal-modal-dialog">
        <div class="legal-modal-head">
            <h3><i class="fas fa-file-pdf" style="color: #dc2626; margin-right: 6px;"></i> Comprobante de Cumplimiento</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalVerEvidencia()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div style="text-align: center; padding: 18px 0; background: #f8fafc; border-radius: 8px; border: 1px dashed #cbd5e1;">
                <i class="fas fa-file-pdf" style="font-size: 3rem; color: #ef4444; margin-bottom: 8px;"></i>
                <div id="verEvidenciaNombre" style="font-weight: 700; font-size: 0.95rem; color: #0f172a;">archivo.pdf</div>
                <div class="row-sub">Documento digitalizado y verificado</div>
            </div>
            <div class="legal-form-row" style="margin-top: 10px;">
                <div class="legal-field">
                    <label>Fecha de Presentación</label>
                    <div id="verEvidenciaFecha" style="font-weight: 600; font-size: 0.85rem; color: #1e293b;">-</div>
                </div>
                <div class="legal-field">
                    <label>N° Radicado / Formulario</label>
                    <div id="verEvidenciaNum" style="font-weight: 600; font-size: 0.85rem; color: #1e293b;">-</div>
                </div>
            </div>
            <div class="legal-field">
                <label>Notas / Observaciones</label>
                <div id="verEvidenciaObs" style="font-size: 0.82rem; color: #475569; background: #f1f5f9; padding: 8px 12px; border-radius: 6px;">-</div>
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalVerEvidencia()">Cerrar</a>
            <a href="javascript:void(0)" class="btn-main-blue" onclick="descargarEvidenciaSimulada()"><i class="fas fa-download"></i> Descargar copia</a>
        </div>
    </div>
</div>

<!-- ===== MODAL FICHA COMPLETA DE OBLIGACIÓN (DETALLES AMPLIOS) ===== -->
<div class="legal-modal-backdrop" id="modalDetalleObligacion">
    <div class="legal-modal-dialog" style="max-width: 680px !important;">
        <div class="legal-modal-head">
            <div>
                <h3 id="detModalTitulo">Ficha de la Obligación</h3>
                <div id="detModalSub" style="font-size: 0.76rem; color: #64748b; margin-top: 2px;">Detalle normativo, contractual y estado de cumplimiento</div>
            </div>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="closeModalDetalleObligacion()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-form-row">
                <div class="legal-field">
                    <label>País & Filial</label>
                    <div id="detModalPaisSoc" style="font-weight: 700; font-size: 0.88rem; color: #0f172a; background: #f8fafc; padding: 8px 12px; border-radius: 8px; border: 1px solid #e2e8f0;">-</div>
                </div>
                <div class="legal-field">
                    <label>Materia & Autoridad</label>
                    <div id="detModalMatAut" style="font-weight: 600; font-size: 0.85rem; color: #1e293b; background: #f8fafc; padding: 8px 12px; border-radius: 8px; border: 1px solid #e2e8f0;">-</div>
                </div>
            </div>

            <div class="legal-field">
                <label>Fundamento Legal o Contractual</label>
                <div id="detModalFundamento" style="font-size: 0.84rem; color: #334155; background: #f8fafc; padding: 10px 12px; border-radius: 8px; border: 1px solid #e2e8f0; line-height: 1.45;">-</div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Periodicidad y Vencimiento</label>
                    <div id="detModalVence" style="font-weight: 700; font-size: 0.85rem; color: #0f172a; background: #f8fafc; padding: 8px 12px; border-radius: 8px; border: 1px solid #e2e8f0;">-</div>
                </div>
                <div class="legal-field">
                    <label>Profesional Local Responsable</label>
                    <div id="detModalProf" style="font-weight: 600; font-size: 0.85rem; color: #1e293b; background: #f8fafc; padding: 8px 12px; border-radius: 8px; border: 1px solid #e2e8f0;">-</div>
                </div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Certificación Profesional Local</label>
                    <div id="detModalValidacion" style="font-size: 0.82rem; color: #166534; background: #f0fdf4; border: 1px solid #bbf7d0; padding: 8px 12px; border-radius: 8px; font-weight: 600;">-</div>
                </div>
                <div class="legal-field">
                    <label>Soporte / Evidencia Digital</label>
                    <div id="detModalEvidencia" style="font-size: 0.82rem; color: #1e293b; background: #f8fafc; border: 1px solid #e2e8f0; padding: 8px 12px; border-radius: 8px;">-</div>
                </div>
            </div>

            <div class="legal-field">
                <label>Bitácora de Observaciones y Estado</label>
                <div id="detModalObs" style="font-size: 0.82rem; color: #475569; background: #f1f5f9; padding: 10px 12px; border-radius: 8px; line-height: 1.45;">-</div>
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="link-btn-row" onclick="closeModalDetalleObligacion()">Cerrar</a>
        </div>
    </div>
</div>

<script>
    var activeMainView = 'asuntos';

    function switchView(view) {
        activeMainView = view;
        var elAsuntos = document.getElementById('viewAsuntos');
        var elSociedades = document.getElementById('viewSociedades');
        var elObligaciones = document.getElementById('viewObligaciones');
        var elDirectorio = document.getElementById('viewDirectorio');

        if (elAsuntos) elAsuntos.style.display = (view === 'asuntos') ? 'block' : 'none';
        if (elSociedades) elSociedades.style.display = (view === 'sociedades') ? 'block' : 'none';
        if (elObligaciones) elObligaciones.style.display = (view === 'obligaciones') ? 'block' : 'none';
        if (elDirectorio) elDirectorio.style.display = (view === 'directorio') ? 'block' : 'none';

        var btnAs = document.getElementById('tabBtnAsuntos');
        var btnSoc = document.getElementById('tabBtnSociedades');
        var btnOb = document.getElementById('tabBtnObligaciones');
        var btnDir = document.getElementById('tabBtnDirectorio');

        if (btnAs) btnAs.classList.toggle('active', view === 'asuntos');
        if (btnSoc) btnSoc.classList.toggle('active', view === 'sociedades');
        if (btnOb) btnOb.classList.toggle('active', view === 'obligaciones');
        if (btnDir) btnDir.classList.toggle('active', view === 'directorio');

        var filtersAsuntos = document.getElementById('toolbarFiltersAsuntos');
        var filtersOblig = document.getElementById('toolbarFiltersObligaciones');
        if (filtersAsuntos) filtersAsuntos.style.display = (view === 'asuntos') ? 'flex' : 'none';
        if (filtersOblig) filtersOblig.style.display = (view === 'obligaciones') ? 'flex' : 'none';

        var title = document.getElementById('pageMainTitle');
        var sub = document.getElementById('pageMainSub');
        var btnTop = document.getElementById('btnTopAction');

        if (title && sub && btnTop) {
            if (view === 'asuntos') {
                title.innerText = 'Países y Gestión Internacional';
                sub.innerText = 'Control de trámites en cada país, gobierno corporativo de sociedades y directorio de profesionales';
                btnTop.innerText = '+ Registrar avance';
            } else if (view === 'sociedades') {
                title.innerText = 'Sociedades y Gobierno Corporativo';
                sub.innerText = 'Estructura societaria, poderes vigentes, libros de actas y cumplimiento estatutario';
                btnTop.innerText = '+ Nueva sociedad / poder';
            } else if (view === 'obligaciones') {
                title.innerText = 'Matriz de Obligaciones por País (2.7)';
                sub.innerText = 'Calendario normativo y contractual validado por el abogado local con avisos escalonados y evidencias';
                btnTop.innerText = '+ Nueva obligación';
            } else {
                title.innerText = 'Directorio de Profesionales en el Exterior';
                sub.innerText = 'Abogados locales y firmas corresponsales con tarifas u honorarios aprobados';
                btnTop.innerText = '+ Nuevo profesional';
            }
        }

        if (typeof window.renderAllLegalFlags === 'function') {
            window.renderAllLegalFlags();
        }
    }

    function handleTopAction() {
        if (activeMainView === 'asuntos') openModalRegistroAvance();
        else if (activeMainView === 'sociedades') openModalSociedad();
        else if (activeMainView === 'obligaciones') openModalNuevaObligacion();
        else openModalRegistroDirectorio();
    }

    document.addEventListener("DOMContentLoaded", function () {
        var params = new URLSearchParams(window.location.search);
        var tabParam = params.get('tab');
        if (tabParam === 'sociedades') switchView('sociedades');
        else if (tabParam === 'obligaciones') switchView('obligaciones');
        else if (tabParam === 'directorio') switchView('directorio');
    });

    function filtrarTabla() {
        var paisSel = document.getElementById('selFiltroPais').value;
        var estadoSel = document.getElementById('selFiltroEstado').value;
        var q = document.getElementById('inputBuscarAsunto').value.toLowerCase().trim();
        var rows = document.querySelectorAll('#tablaSeguimiento tbody tr');

        for (var i = 0; i < rows.length; i++) {
            var r = rows[i];
            var pais = r.getAttribute('data-pais');
            var alerta = r.getAttribute('data-alerta');
            var text = r.innerText.toLowerCase();

            var okPais = (paisSel === 'ALL' || pais === paisSel);
            var okEstado = (estadoSel === 'ALL' || alerta === estadoSel);
            var okQuery = (q === '' || text.indexOf(q) !== -1);

            r.style.display = (okPais && okEstado && okQuery) ? '' : 'none';
        }
    }

    function filtrarObligaciones() {
        var paisSel = document.getElementById('selFiltroPaisOblig').value;
        var materiaSel = document.getElementById('selFiltroMateriaOblig').value;
        var estadoSel = document.getElementById('selFiltroEstadoOblig').value;
        var q = document.getElementById('inputBuscarObligacion').value.toLowerCase().trim();
        var rows = document.querySelectorAll('#tablaObligaciones tbody tr');

        for (var i = 0; i < rows.length; i++) {
            var r = rows[i];
            var pais = r.getAttribute('data-pais') || '';
            var mat = r.getAttribute('data-materia') || '';
            var est = r.getAttribute('data-estado') || '';
            var text = r.innerText.toLowerCase();

            var okPais = (paisSel === 'ALL' || pais.toLowerCase() === paisSel.toLowerCase());
            var okMateria = (materiaSel === 'ALL' || mat.toLowerCase() === materiaSel.toLowerCase());
            var okEstado = true;
            if (estadoSel === 'ALERT') okEstado = (est === 'ALERT');
            else if (estadoSel === 'SIN_VALIDAR') okEstado = (est === 'SIN_VALIDAR');
            else if (estadoSel === 'CUMPLIDA') okEstado = (est === 'CUMPLIDA');

            var okQuery = (q === '' || text.indexOf(q) !== -1);

            r.style.display = (okPais && okMateria && okEstado && okQuery) ? '' : 'none';
        }
    }

    var datosSociedades = {
        'SOC-PE': {
            tag: 'Perú · Filial Internacional',
            nombre: 'Nipponflex Perú S.A.C.',
            constitucion: 'Constituida el 14/03/2021 · Notaría Pública de Lima · Partida Registral SUNARP N° 14689210',
            ruc: 'RUC 20608891234',
            tipo: 'S.A.C. (Perú)',
            capital: 'PEN S/ 450,000.00',
            reforma: '12/08/2025 (Aumento Capital)',
            poderes: [
                ['Gerente General (Rep. Legal)', 'Marcos Vinicius Silva', 'Representación legal, judicial y bancaria sola firma hasta USD $100,000', '14/03/2024', '14/03/2027', '<span class="state-badge badge-ok">Vigente</span>'],
                ['Apoderado Especial', 'Abg. Carlos Torres (Lima)', 'Representación administrativa ante SUNAT, Indecopi y municipalidades', '10/01/2026', '15/12/2026', '<span class="state-badge badge-warn">Por vencer (35d)</span>'],
                ['Apoderado Bancario', 'Lucía Fernández Gómez', 'Giros y transferencias locales con firma conjunta', '01/06/2022', '20/05/2025', '<span class="state-badge badge-danger">Revocado (Acta #14)</span>']
            ]
        },
        'SOC-CL': {
            tag: 'Chile · Filial Internacional',
            nombre: 'Nipponflex Chile SpA',
            constitucion: 'Constituida el 22/07/2021 · 18° Notaría de Santiago · Conservador de Comercio Fs. 54120',
            ruc: 'RUT 77.412.900-K',
            tipo: 'Sociedad por Acciones (SpA)',
            capital: 'CLP $85,000,000',
            reforma: '04/05/2026 (Modificación Administración)',
            poderes: [
                ['Administrador Titular', 'Ricardo Andrés Lagos', 'Facultades amplias de administración y disposición de bienes', '22/07/2024', '22/07/2027', '<span class="state-badge badge-ok">Vigente</span>'],
                ['Apoderada Judicial y Notarial', 'Abg. Valentina Valdés', 'Trámites ante SII, Conservador y tribunales ordinarios', '15/11/2024', '25/11/2026', '<span class="state-badge badge-warn">Renovación en trámite</span>']
            ]
        },
        'SOC-MX': {
            tag: 'México · Filial Internacional',
            nombre: 'Nipponflex México S.A. de C.V.',
            constitucion: 'Constituida el 15/04/2021 · Notaría Pública N° 94 CDMX · Folio Mercantil N-20210489',
            ruc: 'RFC NME2104158A1',
            tipo: 'S.A. de C.V. (México)',
            capital: 'MXN $1,200,000.00',
            reforma: '19/11/2024 (Otorgamiento Poderes SAT)',
            poderes: [
                ['Presidente Consejo Administración', 'Marcos Vinicius Silva', 'Poder general para pleitos y cobranzas, actos de administración', '15/04/2021', 'Indefinido', '<span class="state-badge badge-ok">Vigente</span>'],
                ['Apoderado Fiscal SAT', 'Lic. Roberto Morales', 'Trámites e.firma y declaraciones ante el SAT', '19/11/2024', '19/11/2026', '<span class="state-badge badge-warn">Por vencer</span>']
            ]
        },
        'SOC-CO': {
            tag: 'Colombia · Filial Internacional',
            nombre: 'Nipponflex Colombia S.A.S.',
            constitucion: 'Constituida el 09/09/2020 · Cámara de Comercio de Bogotá Matrícula N° 02619822',
            ruc: 'NIT 901.452.331-8',
            tipo: 'S.A.S. (Colombia)',
            capital: 'COP $320,000,000',
            reforma: '10/02/2025 (Reforma Objeto Social)',
            poderes: [
                ['Representante Legal Principal', 'Camilo Restrepo Vélez', 'Celebración de contratos y operaciones cambiarias hasta USD $80,000', '09/09/2023', '09/09/2027', '<span class="state-badge badge-ok">Vigente</span>'],
                ['Representante Legal Suplente', 'Dra. Carolina Restrepo', 'Actuación en caso de ausencia temporal o absoluta del titular', '09/09/2023', '09/09/2027', '<span class="state-badge badge-ok">Vigente</span>']
            ]
        },
        'SOC-EC': {
            tag: 'Ecuador · Compañía Cliente Local',
            nombre: 'Grupo Andino S.A.S.',
            constitucion: 'Constituida el 18/01/2022 · Superintendencia de Compañías Expediente #741290',
            ruc: 'RUC 1798765432001',
            tipo: 'S.A.S. (Ecuador)',
            capital: 'USD $25,000.00',
            reforma: '01/11/2026 (Aumento de Capital en curso)',
            poderes: [
                ['Gerente General (Rep. Legal)', 'Ing. Fernando Andrade', 'Representación legal, judicial y extrajudicial individual', '18/01/2022', '18/01/2027', '<span class="state-badge badge-ok">Vigente</span>'],
                ['Presidente Ejecutivo (Subrogante)', 'Econ. María Augusta Vela', 'Subrogación del Gerente General y firma conjunta > USD $30,000', '18/01/2022', '18/01/2027', '<span class="state-badge badge-ok">Vigente</span>']
            ]
        },
        'SOC-EC2': {
            tag: 'Ecuador · Compañía Cliente Local',
            nombre: 'Pérez & Asociados S.A.',
            constitucion: 'Constituida el 05/06/2018 · Notaría Décima de Guayaquil · Registro Mercantil de Guayaquil',
            ruc: 'RUC 0992345678001',
            tipo: 'Sociedad Anónima (Ecuador)',
            capital: 'USD $80,000.00',
            reforma: '14/09/2023 (Reforma de Estatutos)',
            poderes: [
                ['Gerente General (Rep. Legal)', 'Dr. Alberto Pérez Roca', 'Representación legal, judicial y extrajudicial', '02/12/2021', '02/12/2026', '<span class="state-badge badge-danger">Vence en 22 días</span>'],
                ['Procuradora Judicial', 'Abogada 1 (Nuestra Firma)', 'Procuración judicial con cláusula especial para transigir', '10/03/2025', '10/03/2027', '<span class="state-badge badge-ok">Vigente</span>']
            ]
        }
    };

    function seleccionarSociedad(idSoc) {
        var d = datosSociedades[idSoc];
        if (!d) return;

        document.getElementById('fichaSocPaisTag').innerText = d.tag;
        document.getElementById('fichaSocNombre').innerText = d.nombre;
        document.getElementById('fichaSocConstitucion').innerText = d.constitucion;
        document.getElementById('fichaSocRuc').innerText = d.ruc;
        document.getElementById('fichaSocTipo').innerText = d.tipo;
        document.getElementById('fichaSocCapital').innerText = d.capital;
        document.getElementById('fichaSocReforma').innerText = d.reforma;

        var tbody = document.getElementById('tbodyPoderesSociedad');
        var html = '';
        for (var i = 0; i < d.poderes.length; i++) {
            var p = d.poderes[i];
            html += '<tr>' +
                '<td><strong>' + p[0] + '</strong></td>' +
                '<td>' + p[1] + '</td>' +
                '<td>' + p[2] + '</td>' +
                '<td>' + p[3] + '</td>' +
                '<td><strong>' + p[4] + '</strong></td>' +
                '<td>' + p[5] + '</td>' +
                '</tr>';
        }
        tbody.innerHTML = html;

        var cards = document.querySelectorAll('#holdingCardsRow .holding-soc-card');
        for (var j = 0; j < cards.length; j++) {
            cards[j].classList.toggle('active', cards[j].getAttribute('data-soc') === idSoc);
        }
    }

    function switchSocSubtab(sub) {
        document.getElementById('socSubPoderes').style.display = (sub === 'poderes') ? 'block' : 'none';
        document.getElementById('socSubAccionistas').style.display = (sub === 'accionistas') ? 'block' : 'none';
        document.getElementById('socSubLibros').style.display = (sub === 'libros') ? 'block' : 'none';

        document.getElementById('subBtnPoderes').classList.toggle('active', sub === 'poderes');
        document.getElementById('subBtnAccionistas').classList.toggle('active', sub === 'accionistas');
        document.getElementById('subBtnLibros').classList.toggle('active', sub === 'libros');
    }

    function openModalRegistroAvance() {
        document.getElementById('modalFecha').value = new Date().toISOString().split('T')[0];
        document.getElementById('modalAvance').classList.add('open');
    }
    function closeModalRegistroAvance() {
        document.getElementById('modalAvance').classList.remove('open');
    }
    function registrarPara(asunto, pais, prof) {
        document.getElementById('modalAsunto').value = asunto;
        document.getElementById('modalPais').value = pais;
        document.getElementById('modalProfesional').value = prof;
        openModalRegistroAvance();
    }
    function guardarAvanceSimulado() {
        var asunto = document.getElementById('modalAsunto').value;
        var detalle = document.getElementById('modalDetalle').value;
        if (!asunto || !detalle) {
            Swal.fire({
                icon: 'warning',
                title: 'Campos requeridos',
                text: 'Por favor complete el asunto y el detalle del avance.',
                confirmButtonColor: '#2563eb'
            });
            return;
        }
        closeModalRegistroAvance();
        Swal.fire({
            icon: 'success',
            title: 'Avance registrado',
            text: 'Avance registrado exitosamente para: ' + asunto,
            confirmButtonColor: '#2563eb'
        });
    }

    function openModalSociedad() {
        document.getElementById('modalSociedad').classList.add('open');
    }
    function closeModalSociedad() {
        document.getElementById('modalSociedad').classList.remove('open');
    }
    function guardarSociedadSimulada() {
        var titular = document.getElementById('socModalTitular').value;
        var entidad = document.getElementById('socModalEntidad').value;
        if (!titular) {
            Swal.fire({
                icon: 'warning',
                title: 'Falta titular',
                text: 'Complete el nombre del representante o titular.',
                confirmButtonColor: '#2563eb'
            });
            return;
        }
        closeModalSociedad();
        Swal.fire({
            icon: 'success',
            title: 'Sociedad / Poder guardado',
            text: 'Registro societario guardado para ' + entidad + ' (' + titular + ').',
            confirmButtonColor: '#2563eb'
        });
    }

    function openModalRegistroDirectorio() {
        document.getElementById('modalDirectorio').classList.add('open');
    }
    function closeModalRegistroDirectorio() {
        document.getElementById('modalDirectorio').classList.remove('open');
    }
    function guardarDirectorioSimulado() {
        var nombre = document.getElementById('dirNombre').value;
        if (!nombre) {
            Swal.fire({
                icon: 'warning',
                title: 'Nombre requerido',
                text: 'Por favor ingrese el nombre del profesional.',
                confirmButtonColor: '#2563eb'
            });
            return;
        }
        closeModalRegistroDirectorio();
        Swal.fire({
            icon: 'success',
            title: 'Profesional registrado',
            text: 'Profesional ' + nombre + ' registrado correctamente en el directorio.',
            confirmButtonColor: '#2563eb'
        });
    }

    /* ===== FUNCIONALIDAD MATRIZ DE OBLIGACIONES (2.7) ===== */
    function openModalNuevaObligacion() {
        document.getElementById('obligModalFechaVence').value = new Date(Date.now() + 30*24*60*60*1000).toISOString().split('T')[0];
        
        // Reset chips escalonados (por defecto 30, 15, 7, 1 días activos)
        var dias = ['30', '15', '7', '1'];
        for (var i = 0; i < dias.length; i++) {
            var chip = document.getElementById('chipAviso' + dias[i]);
            var chk = document.getElementById('chkAviso' + dias[i]);
            if (chip && chk) {
                chip.classList.add('active');
                chk.value = "1";
            }
        }

        // Reset switch de validación a OFF
        var chkVal = document.getElementById('chkObligValidada');
        var sw = document.getElementById('uiSwitchValidada');
        var boxSw = document.getElementById('valSwitchContainer');
        if (chkVal) chkVal.value = "0";
        if (sw) sw.classList.remove('on');
        if (boxSw) boxSw.classList.remove('active');
        document.getElementById('boxInputsValidacion').style.display = 'none';

        document.getElementById('modalNuevaObligacion').classList.add('open');
    }

    function closeModalNuevaObligacion() {
        document.getElementById('modalNuevaObligacion').classList.remove('open');
    }

    /* Toggle para Chips de Avisos Escalonados */
    function toggleEscalonadoChip(dias) {
        var chip = document.getElementById('chipAviso' + dias);
        var chk = document.getElementById('chkAviso' + dias);
        if (!chip || !chk) return;
        var isNowActive = (chk.value !== "1");
        chk.value = isNowActive ? "1" : "0";
        chip.classList.toggle('active', isNowActive);
    }

    /* Toggle para Switch iOS de Validación */
    function toggleValidacionSwitch() {
        var chk = document.getElementById('chkObligValidada');
        var sw = document.getElementById('uiSwitchValidada');
        var boxSw = document.getElementById('valSwitchContainer');
        if (!chk || !sw) return;

        var isNowActive = (chk.value !== "1");
        chk.value = isNowActive ? "1" : "0";
        sw.classList.toggle('on', isNowActive);
        if (boxSw) boxSw.classList.toggle('active', isNowActive);
        toggleValidacionInputs();
    }

    function toggleValidacionInputs() {
        var isVal = (document.getElementById('chkObligValidada').value === "1");
        document.getElementById('boxInputsValidacion').style.display = isVal ? 'block' : 'none';
        if (isVal) {
            document.getElementById('obligModalFechaValida').value = new Date().toISOString().split('T')[0];
            var prof = document.getElementById('obligModalProfesional').value;
            if (prof && !document.getElementById('obligModalValidador').value) {
                document.getElementById('obligModalValidador').value = prof;
            }
        }
    }
    function actualizarSociedadesModalOblig() {
        var p = document.getElementById('obligModalPais').value;
        var selSoc = document.getElementById('obligModalSociedad');
        var profInput = document.getElementById('obligModalProfesional');
        if (p === 'Perú') {
            selSoc.innerHTML = '<option value="Nipponflex Perú S.A.C.">Nipponflex Perú S.A.C.</option>';
            profInput.value = 'Abg. Carlos Torres (Estudio Torres)';
        } else if (p === 'Chile') {
            selSoc.innerHTML = '<option value="Nipponflex Chile SpA">Nipponflex Chile SpA</option>';
            profInput.value = 'Abg. Valentina Valdés (Estudio Valdés)';
        } else if (p === 'México') {
            selSoc.innerHTML = '<option value="Nipponflex México S.A. de C.V.">Nipponflex México S.A. de C.V.</option>';
            profInput.value = 'Lic. Roberto Morales (Despacho Morales)';
        } else if (p === 'Colombia') {
            selSoc.innerHTML = '<option value="Nipponflex Colombia S.A.S.">Nipponflex Colombia S.A.S.</option>';
            profInput.value = 'Dra. Carolina Restrepo (Consultores Andinos)';
        } else if (p === 'Ecuador') {
            selSoc.innerHTML = '<option value="Grupo Andino S.A.S.">Grupo Andino S.A.S.</option><option value="Pérez & Asociados S.A.">Pérez & Asociados S.A.</option>';
            profInput.value = 'Abogada 1 (Nuestra Firma)';
        }
    }

    function guardarNuevaObligacion() {
        var pais = document.getElementById('obligModalPais').value;
        var soc = document.getElementById('obligModalSociedad').value;
        var mat = document.getElementById('obligModalMateria').value;
        var aut = document.getElementById('obligModalAutoridad').value || 'Autoridad Local';
        var tit = document.getElementById('obligModalTitulo').value;
        var fund = document.getElementById('obligModalFundamento').value || 'Fundamento normativo aplicable';
        var per = document.getElementById('obligModalPeriodicidad').value;
        var vence = document.getElementById('obligModalFechaVence').value || '30/11/2026';
        var prof = document.getElementById('obligModalProfesional').value || 'Profesional Asignado';
        var isValidada = (document.getElementById('chkObligValidada').value === "1");
        var validador = document.getElementById('obligModalValidador').value || prof;
        var fechaValida = document.getElementById('obligModalFechaValida').value || new Date().toISOString().split('T')[0];

        if (!tit) {
            Swal.fire({
                icon: 'warning',
                title: 'Título requerido',
                text: 'Por favor ingrese el título de la obligación.',
                confirmButtonColor: '#2563eb'
            });
            return;
        }

        // Formatear fecha a DD/MM/YYYY
        var venceStr = vence;
        if (vence.indexOf('-') !== -1) {
            var parts = vence.split('-');
            venceStr = parts[2] + '/' + parts[1] + '/' + parts[0];
        }

        var validadoBoxHtml = '';
        var estadoBadge = '<span class="state-badge badge-ok">Al día</span>';
        var estadoData = 'ALERT';

        if (isValidada) {
            validadoBoxHtml = '<div class="validado-box"><i class="fas fa-check-circle" style="color: #10b981;"></i> <strong>Validada</strong><div class="row-sub">' + validador + ' · ' + fechaValida + '</div></div>';
        } else {
            validadoBoxHtml = '<div class="sin-validar-box"><i class="fas fa-exclamation-triangle" style="color: #ea580c;"></i> <strong>Sin validar por profesional</strong><div class="row-sub"><a href="javascript:void(0)" style="color: #2563eb; font-weight: 700;" onclick="validarObligacion(\'' + tit.replace(/'/g, "\\'") + '\', \'' + prof.replace(/'/g, "\\'") + '\')">Validar ahora</a></div></div>';
            estadoBadge = '<span class="state-badge badge-warn">Sin validar</span>';
            estadoData = 'SIN_VALIDAR';
        }

        var materiaClass = 'badge-materia-tributaria';
        if (mat === 'Societaria') materiaClass = 'badge-materia-societaria';
        else if (mat === 'Laboral') materiaClass = 'badge-materia-laboral';
        else if (mat === 'Regulatoria') materiaClass = 'badge-materia-regulatoria';
        else if (mat === 'Contractual') materiaClass = 'badge-materia-contractual';

        var tr = document.createElement('tr');
        tr.setAttribute('data-pais', pais);
        tr.setAttribute('data-materia', mat);
        tr.setAttribute('data-estado', estadoData);
        tr.setAttribute('data-validado', isValidada ? 'SI' : 'NO');

        tr.innerHTML = 
            '<td><div><strong class="country-cell">' + pais + '</strong></div><div class="row-sub">' + soc + '</div></td>' +
            '<td><span class="badge-materia ' + materiaClass + '">' + mat + '</span><div class="row-sub">' + aut + '</div></td>' +
            '<td><div class="row-title-link">' + tit + '</div><div class="row-sub">' + fund + '</div></td>' +
            '<td><div>' + per + ' · <strong>' + venceStr + '</strong></div>' + estadoBadge + '</td>' +
            '<td><div class="notice-schedule-box"><span class="notice-pill active">30d</span><span class="notice-pill">15d</span><span class="notice-pill">7d</span><span class="notice-pill">1d</span></div></td>' +
            '<td>' + validadoBoxHtml + '</td>' +
            '<td><span class="state-badge badge-warn">Pendiente</span><div class="row-sub">Sin comprobante</div></td>' +
            '<td style="text-align: right;"><div style="display: flex; flex-direction: column; gap: 4px; align-items: flex-end;">' +
            '<a href="javascript:void(0)" class="link-btn-row" onclick="openModalSubirEvidencia(\'' + tit.replace(/'/g, "\\'") + '\', \'' + pais + '\', \'' + soc.replace(/'/g, "\\'") + '\')">+ Subir evidencia</a>' +
            '<a href="javascript:void(0)" class="link-btn-row" onclick="openModalPedirEvidencia(\'' + prof.replace(/'/g, "\\'") + '\', \'contacto@despacho.com\', \'' + tit.replace(/'/g, "\\'") + '\', \'' + pais + '\', \'' + venceStr + '\')">Pedir evidencia</a>' +
            '</div></td>';

        var tbody = document.querySelector('#tablaObligaciones tbody');
        tbody.insertBefore(tr, tbody.firstChild);

        closeModalNuevaObligacion();

        if (typeof window.renderAllLegalFlags === 'function') {
            window.renderAllLegalFlags();
        }

        Swal.fire({
            icon: 'success',
            title: 'Obligación incorporada',
            html: 'Se registró la obligación <strong>' + tit + '</strong> para <strong>' + pais + '</strong> con su esquema de avisos escalonados.',
            confirmButtonColor: '#2563eb'
        });
    }

    /* Subir Evidencia */
    function openModalSubirEvidencia(oblig, pais, soc) {
        document.getElementById('evidenciaObligacion').value = oblig;
        document.getElementById('evidenciaPais').value = pais;
        document.getElementById('evidenciaSociedad').value = soc;
        document.getElementById('evidenciaFecha').value = new Date().toISOString().split('T')[0];
        document.getElementById('evidenciaNumero').value = 'FORM-' + Math.floor(100000 + Math.random() * 900000);
        document.getElementById('modalSubirEvidencia').classList.add('open');
    }
    function closeModalSubirEvidencia() {
        document.getElementById('modalSubirEvidencia').classList.remove('open');
    }
    function guardarEvidencia() {
        var oblig = document.getElementById('evidenciaObligacion').value;
        var num = document.getElementById('evidenciaNumero').value;
        var fecha = document.getElementById('evidenciaFecha').value;
        var file = document.getElementById('evidenciaArchivo').files[0];
        var fileName = file ? file.name : 'Comprobante_Pago_Presentado.pdf';

        closeModalSubirEvidencia();

        Swal.fire({
            icon: 'success',
            title: 'Evidencia registrada',
            html: 'Se archivó el comprobante <strong>' + fileName + '</strong> (N° ' + num + ') para <strong>' + oblig + '</strong>. Estado actualizado a: <strong>Cumplida</strong>.',
            confirmButtonColor: '#2563eb'
        });
    }

    /* Pedir Evidencia al Profesional (Avisos Escalonados) */
    function openModalPedirEvidencia(prof, email, oblig, pais, vence) {
        document.getElementById('avisoDestinatario').value = prof;
        document.getElementById('avisoEmail').value = email;
        document.getElementById('avisoAsunto').value = '[Aviso de Cumplimiento] Solicitud de comprobante: ' + oblig + ' (' + pais + ')';
        document.getElementById('avisoCuerpo').value = 
            'Estimado(a) ' + prof + ',\n\n' +
            'Nos ponemos en contacto para solicitar con la debida anticipación el soporte o comprobante de cumplimiento correspondiente a la siguiente obligación:\n\n' +
            '• Obligación: ' + oblig + '\n' +
            '• País y Jurisdicción: ' + pais + '\n' +
            '• Fecha Límite de Vencimiento: ' + vence + '\n\n' +
            'Agradecemos remitir a esta dirección el formulario oficial presentado o la constancia de pago debidamente timbrada/validada para su incorporación en el expediente corporativo.\n\n' +
            'Atentamente,\nÁrea Legal & Cumplimiento Corporativo';

        document.getElementById('modalPedirEvidencia').classList.add('open');
    }
    function closeModalPedirEvidencia() {
        document.getElementById('modalPedirEvidencia').classList.remove('open');
    }
    function enviarAvisoEscalonado() {
        var email = document.getElementById('avisoEmail').value;
        var asunto = document.getElementById('avisoAsunto').value;
        closeModalPedirEvidencia();

        Swal.fire({
            icon: 'success',
            title: 'Recordatorio enviado',
            html: 'El aviso escalonado se envió a <strong>' + email + '</strong> con asunto: <em>' + asunto + '</em>.',
            confirmButtonColor: '#2563eb'
        });
    }

    /* Ver Evidencia */
    function verEvidenciaModal(archivo, fecha, num, obs) {
        document.getElementById('verEvidenciaNombre').innerText = archivo;
        document.getElementById('verEvidenciaFecha').innerText = fecha;
        document.getElementById('verEvidenciaNum').innerText = num;
        document.getElementById('verEvidenciaObs').innerText = obs || 'Sin observaciones registradas.';
        document.getElementById('modalVerEvidencia').classList.add('open');
    }
    function closeModalVerEvidencia() {
        document.getElementById('modalVerEvidencia').classList.remove('open');
    }
    function descargarEvidenciaSimulada() {
        var nombre = document.getElementById('verEvidenciaNombre').innerText;
        Swal.fire({
            icon: 'info',
            title: 'Descarga de documento',
            text: 'Descargando comprobante legal: ' + nombre,
            timer: 2000,
            showConfirmButton: false
        });
    }

    /* Validar Obligación directamente */
    function validarObligacion(nombreOblig, profNombre) {
        Swal.fire({
            title: '¿Validar formalmente la obligación?',
            html: 'Usted registrará la certificación del profesional local: <strong>' + profNombre + '</strong> para <em>' + nombreOblig + '</em> con fecha y hora de hoy.<br><br><small style="color:#64748b;">(Regla: "El sistema no da por existente una obligación que nadie validó")</small>',
            icon: 'question',
            showCancelButton: true,
            confirmButtonColor: '#16a34a',
            cancelButtonColor: '#64748b',
            confirmButtonText: 'Sí, validar obligación',
            cancelButtonText: 'Cancelar'
        }).then(function (result) {
            if (result.isConfirmed) {
                // Actualizar fila visualmente
                var rows = document.querySelectorAll('#tablaObligaciones tbody tr');
                for (var i = 0; i < rows.length; i++) {
                    if (rows[i].innerText.indexOf(nombreOblig) !== -1) {
                        rows[i].setAttribute('data-validado', 'SI');
                        rows[i].setAttribute('data-estado', 'ALERT');
                        var celdaValidacion = rows[i].cells[5];
                        var hoyStr = new Date().toLocaleDateString('es-ES');
                        celdaValidacion.innerHTML = '<div class="validado-box"><i class="fas fa-check-circle" style="color: #10b981;"></i> <strong>Validada</strong><div class="row-sub">' + profNombre + ' · ' + hoyStr + '</div></div>';
                        break;
                    }
                }
                Swal.fire({
                    icon: 'success',
                    title: 'Obligación validada',
                    text: 'La obligación ha sido validada y certificada formalmente.',
                    confirmButtonColor: '#2563eb'
                });
            }
        });
    }

    /* Modal Detalle / Ficha Completa de Obligación */
    function openModalDetalleObligacion(titulo, pais, soc, mat, aut, fund, per, vence, prof, val, evid, obs) {
        document.getElementById('detModalTitulo').innerText = titulo || 'Detalle de la Obligación';
        document.getElementById('detModalPaisSoc').innerText = (pais || '') + ' · ' + (soc || '');
        document.getElementById('detModalMatAut').innerText = (mat || '') + ' — ' + (aut || '');
        document.getElementById('detModalFundamento').innerText = fund || 'No especificado.';
        document.getElementById('detModalVence').innerText = (per || 'Periódico') + ' · Vence: ' + (vence || '-');
        document.getElementById('detModalProf').innerText = prof || 'Sin asignar';
        document.getElementById('detModalValidacion').innerText = val || 'Pendiente de validación formal';
        document.getElementById('detModalEvidencia').innerText = evid || 'Sin soporte adjunto';
        document.getElementById('detModalObs').innerText = obs || 'Sin observaciones registradas.';

        document.getElementById('modalDetalleObligacion').classList.add('open');
    }

    function closeModalDetalleObligacion() {
        document.getElementById('modalDetalleObligacion').classList.remove('open');
    }
</script>
</asp:Content>
