<%@ Page Title="Países y Sociedades - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .paises-wrap, .paises-wrap * {
            box-sizing: border-box;
        }

        .paises-wrap {
            padding: 24px 28px 40px;
            max-width: 1360px;
            margin: 0 auto;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
            color: #1e293b;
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
<div class="paises-wrap">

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

    <!-- VISTA 3: DIRECTORIO DE PROFESIONALES Y HONORARIOS POR PAÍS                -->}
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

<script>
    (function () {
        var modales = ['modalAvance', 'modalSociedad', 'modalDirectorio'];
        for (var i = 0; i < modales.length; i++) {
            var el = document.getElementById(modales[i]);
            if (el && el.parentElement !== document.body) {
                document.body.appendChild(el);
            }
        }
    })();

    var activeMainView = 'asuntos';

    function switchView(view) {
        activeMainView = view;
        document.getElementById('viewAsuntos').style.display = (view === 'asuntos') ? 'block' : 'none';
        document.getElementById('viewSociedades').style.display = (view === 'sociedades') ? 'block' : 'none';
        document.getElementById('viewDirectorio').style.display = (view === 'directorio') ? 'block' : 'none';

        document.getElementById('tabBtnAsuntos').classList.toggle('active', view === 'asuntos');
        document.getElementById('tabBtnSociedades').classList.toggle('active', view === 'sociedades');
        document.getElementById('tabBtnDirectorio').classList.toggle('active', view === 'directorio');

        var filtersBar = document.getElementById('toolbarFiltersAsuntos');
        filtersBar.style.display = (view === 'asuntos') ? 'flex' : 'none';

        var btnTop = document.getElementById('btnTopAction');
        if (view === 'asuntos') btnTop.innerText = '+ Registrar avance';
        else if (view === 'sociedades') btnTop.innerText = '+ Nueva sociedad / poder';
        else btnTop.innerText = '+ Nuevo profesional';
    }

    function handleTopAction() {
        if (activeMainView === 'asuntos') openModalRegistroAvance();
        else if (activeMainView === 'sociedades') openModalSociedad();
        else openModalRegistroDirectorio();
    }

    (function () {
        var params = new URLSearchParams(window.location.search);
        if (params.get('tab') === 'sociedades') {
            switchView('sociedades');
        }
    })();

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
            alert('Por favor complete el asunto y el detalle del avance.');
            return;
        }
        alert('Avance registrado exitosamente para: ' + asunto);
        closeModalRegistroAvance();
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
            alert('Complete el nombre del representante o titular.');
            return;
        }
        alert('Registro societario guardado para ' + entidad + ' (' + titular + ').');
        closeModalSociedad();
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
            alert('Por favor ingrese el nombre del profesional.');
            return;
        }
        alert('Profesional ' + nombre + ' registrado correctamente.');
        closeModalRegistroDirectorio();
    }
</script>
</asp:Content>
