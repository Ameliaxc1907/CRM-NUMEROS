<%@ Page Title="Contratos y Flujo Real - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        /* ===== ESTILOS BASE Y CONTENEDOR ===== */
        .legal-page-wrap {
            padding: 24px 28px 40px;
            max-width: 1360px;
            margin: 0 auto;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
            color: #1e293b;
        }

        .legal-page-wrap select {
            width: auto !important;
            display: inline-flex !important;
        }

        /* ===== BARRA DE FILTROS SUPERIOR ===== */
        .ctr-filter-strip {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 16px;
            flex-wrap: wrap;
            gap: 12px;
        }
        .ctr-filter-group {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }
        .ctr-select {
            background: #ffffff;
            border: 1px solid #d1d5db;
            border-radius: 8px;
            padding: 6px 12px;
            font-size: 0.83rem;
            color: #374151;
            font-weight: 500;
            outline: none;
            transition: border-color 0.15s;
        }
        .ctr-select:focus {
            border-color: #2563eb;
            box-shadow: 0 0 0 2px rgba(37, 99, 235, 0.1);
        }
        .btn-filter-action {
            background: #ffffff;
            border: 1px solid #d1d5db;
            border-radius: 8px;
            padding: 6px 14px;
            font-size: 0.82rem;
            color: #374151;
            font-weight: 600;
            cursor: pointer;
            transition: all 0.15s;
            display: inline-flex;
            align-items: center;
            gap: 6px;
        }
        .btn-filter-action:hover {
            background: #f9fafb;
            border-color: #9ca3af;
        }
        .btn-primary-action {
            background: #0284c7;
            border: 1px solid #0284c7;
            color: #ffffff !important;
            border-radius: 8px;
            padding: 6px 14px;
            font-size: 0.82rem;
            font-weight: 600;
            cursor: pointer;
            text-decoration: none;
            transition: all 0.15s;
            display: inline-flex;
            align-items: center;
            gap: 6px;
        }
        .btn-primary-action:hover {
            background: #0369a1;
            text-decoration: none;
        }

        /* ===== TARJETA PRINCIPAL DEL CONTRATO (IDÉNTICA A CAPTURA) ===== */
        .ctr-card-main {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 14px;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.04);
            padding: 24px 28px;
            margin-bottom: 22px;
        }

        /* Cabecera del contrato */
        .ctr-header-row {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 24px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .ctr-title-box h1 {
            font-size: 1.35rem;
            font-weight: 800;
            color: #0b2341;
            margin: 0 0 4px 0;
            letter-spacing: -0.015em;
        }
        .ctr-meta-line {
            font-size: 0.85rem;
            color: #4b5563;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .ctr-meta-dot {
            width: 4px;
            height: 4px;
            border-radius: 50%;
            background: #9ca3af;
            display: inline-block;
        }

        .ctr-status-badge-red {
            background: #fff1f2;
            border: 1px solid #fecdd3;
            color: #be123c;
            font-size: 0.84rem;
            font-weight: 600;
            padding: 6px 16px;
            border-radius: 8px;
            white-space: nowrap;
        }
        .ctr-btn-dots {
            width: 34px;
            height: 34px;
            border-radius: 8px;
            border: 1px solid #e5e7eb;
            background: #ffffff;
            color: #6b7280;
            display: flex;
            align-items: center;
            justify-content: center;
            cursor: pointer;
            font-size: 1.15rem;
            line-height: 1;
            transition: all 0.15s;
        }
        .ctr-btn-dots:hover {
            background: #f9fafb;
            color: #111827;
        }

        /* ===== STEPPER DE 9 PASOS (PUNTO 2.4 - EXACTO A CAPTURA) ===== */
        .ctr-stepper-wrap {
            margin: 10px 0 28px 0;
            padding: 10px 0 16px 0;
            border-bottom: 1px solid #f3f4f6;
            overflow-x: auto;
        }
        .ctr-stepper-track {
            display: flex;
            align-items: flex-start;
            min-width: 860px;
            position: relative;
        }
        .ctr-step {
            flex: 1;
            display: flex;
            flex-direction: column;
            align-items: center;
            position: relative;
            text-align: center;
            cursor: pointer;
            padding: 0 4px;
        }

        /* Línea conectora entre nodos */
        .ctr-step:not(:last-child)::after {
            content: '';
            position: absolute;
            top: 20px;
            left: 50%;
            width: 100%;
            height: 2px;
            background: #cbd5e1;
            z-index: 1;
        }

        /* Barra activa sobre el nodo 5 (idéntica a captura) */
        .step-indicator-bar {
            width: 32px;
            height: 3px;
            background: transparent;
            border-radius: 2px;
            margin-bottom: 6px;
        }
        .ctr-step.is-active .step-indicator-bar {
            background: #0284c7;
        }

        /* Círculo numerado */
        .step-circle {
            width: 28px;
            height: 28px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.76rem;
            font-weight: 700;
            color: #ffffff;
            background: #64748b;
            position: relative;
            z-index: 2;
            transition: all 0.2s;
        }
        .ctr-step.is-passed .step-circle {
            background: #64748b;
        }
        .ctr-step.is-active .step-circle {
            background: #0284c7;
            box-shadow: 0 0 0 3px rgba(2, 132, 199, 0.25);
        }
        .ctr-step.is-future .step-circle {
            background: #94a3b8;
        }

        /* Textos del paso */
        .step-title {
            font-size: 0.78rem;
            font-weight: 700;
            color: #1e293b;
            margin-top: 10px;
            line-height: 1.25;
            white-space: nowrap;
        }
        .ctr-step.is-active .step-title {
            color: #0284c7;
        }
        .step-desc {
            font-size: 0.71rem;
            color: #64748b;
            margin-top: 3px;
            line-height: 1.25;
            white-space: nowrap;
        }

        /* ===== BLOQUES INFERIORES: ÚLTIMA VERSIÓN + HISTORIAL ===== */
        .ctr-grid-two {
            display: grid;
            grid-template-columns: 1fr 1.32fr;
            gap: 22px;
        }

        .ctr-card-sub {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            padding: 20px 22px;
        }
        .ctr-card-sub-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 16px;
        }
        .ctr-card-sub-title {
            font-size: 0.96rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0;
        }
        .btn-link-action {
            background: transparent;
            border: 1px solid #bfdbfe;
            border-radius: 7px;
            padding: 5px 11px;
            font-size: 0.77rem;
            color: #0284c7;
            font-weight: 700;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 5px;
            transition: all 0.15s;
        }
        .btn-link-action:hover {
            background: #eff6ff;
            border-color: #93c5fd;
        }

        /* Tarjeta de última versión */
        .latest-version-box {
            display: flex;
            align-items: center;
            gap: 14px;
            padding: 14px 16px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            margin-bottom: 20px;
        }
        .doc-icon-svg {
            width: 36px;
            height: 36px;
            flex-shrink: 0;
        }
        .doc-meta h4 {
            margin: 0 0 3px 0;
            font-size: 0.87rem;
            font-weight: 700;
            color: #0f172a;
        }
        .doc-meta p {
            margin: 0;
            font-size: 0.78rem;
            color: #64748b;
        }

        .latest-btn-row {
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
        }
        .btn-outline-doc {
            border: 1px solid #bfdbfe;
            background: #ffffff;
            color: #0284c7;
            font-size: 0.82rem;
            font-weight: 700;
            padding: 8px 18px;
            border-radius: 8px;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 7px;
            transition: all 0.15s;
        }
        .btn-outline-doc:hover {
            background: #eff6ff;
            border-color: #93c5fd;
        }

        /* Tabla de historial de versiones */
        .history-list {
            display: flex;
            flex-direction: column;
        }
        .history-item {
            display: flex;
            align-items: center;
            padding: 11px 0;
            border-bottom: 1px solid #f1f5f9;
            font-size: 0.82rem;
        }
        .history-item:last-child {
            border-bottom: none;
        }
        .history-badge {
            background: #e0f2fe;
            color: #0284c7;
            font-weight: 800;
            font-size: 0.76rem;
            padding: 3px 8px;
            border-radius: 6px;
            width: 30px;
            text-align: center;
            margin-right: 14px;
            flex-shrink: 0;
        }
        .history-date {
            color: #64748b;
            width: 88px;
            flex-shrink: 0;
        }
        .history-desc {
            color: #334155;
            flex: 1;
            padding-right: 12px;
        }
        .history-author {
            color: #64748b;
            width: 105px;
            text-align: right;
            padding-right: 14px;
            flex-shrink: 0;
        }
        .history-actions {
            color: #94a3b8;
            cursor: pointer;
            font-size: 1.1rem;
            line-height: 1;
            padding: 2px 6px;
            border-radius: 4px;
        }
        .history-actions:hover {
            color: #1e293b;
            background: #f1f5f9;
        }

        /* ===== SECCIONES COMPLEMENTARIAS (FICHA INTERNACIONAL, VIGENCIA, FIRMA) ===== */
        .ctr-extra-section {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            margin-top: 20px;
            overflow: hidden;
        }
        .ctr-extra-header {
            padding: 14px 20px;
            background: #f9fafb;
            border-bottom: 1px solid #e5e7eb;
            display: flex;
            justify-content: space-between;
            align-items: center;
            cursor: pointer;
        }
        .ctr-extra-header h3 {
            margin: 0;
            font-size: 0.88rem;
            font-weight: 700;
            color: #1f2937;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .ctr-extra-body {
            padding: 18px 22px;
        }
        .spec-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
            gap: 12px 20px;
            font-size: 0.83rem;
        }
        .spec-item {
            display: flex;
            flex-direction: column;
            gap: 2px;
        }
        .spec-label {
            font-size: 0.74rem;
            color: #6b7280;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: 0.03em;
        }
        .spec-value {
            color: #111827;
            font-weight: 600;
        }

        /* ===== MODAL DE COMPARACIÓN DE VERSIONES (DIFF) ===== */
        .modal-overlay {
            position: fixed;
            top: 0; left: 0; right: 0; bottom: 0;
            background: rgba(15, 23, 42, 0.6);
            backdrop-filter: blur(3px);
            z-index: 99999;
            display: none;
            align-items: center;
            justify-content: center;
            padding: 20px;
        }
        .modal-overlay.active { display: flex; }
        .modal-box {
            background: #ffffff;
            border-radius: 14px;
            max-width: 960px;
            width: 100%;
            max-height: 88vh;
            display: flex;
            flex-direction: column;
            box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
            overflow: hidden;
        }
        .modal-head {
            padding: 16px 22px;
            border-bottom: 1px solid #e5e7eb;
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #f9fafb;
        }
        .modal-head h3 { margin: 0; font-size: 1rem; font-weight: 800; color: #111827; }
        .modal-body { padding: 20px 22px; overflow-y: auto; flex: 1; }
        .modal-foot {
            padding: 12px 22px;
            border-top: 1px solid #e5e7eb;
            display: flex;
            justify-content: flex-end;
            gap: 10px;
            background: #f9fafb;
        }

        .diff-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 16px;
            margin-top: 14px;
        }
        .diff-pane {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 12px 14px;
            font-size: 0.81rem;
            line-height: 1.5;
        }
        .diff-pane-title {
            font-weight: 700;
            color: #0f172a;
            padding-bottom: 8px;
            margin-bottom: 8px;
            border-bottom: 1px solid #cbd5e1;
        }
        .diff-added {
            background: #dcfce7;
            color: #166534;
            font-weight: 700;
            padding: 1px 3px;
            border-radius: 3px;
        }
        .diff-removed {
            background: #fee2e2;
            color: #991b1b;
            text-decoration: line-through;
            padding: 1px 3px;
            border-radius: 3px;
        }

        @media (max-width: 900px) {
            .ctr-grid-two, .diff-grid { grid-template-columns: 1fr; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-page-wrap">

    <!-- ================= FILTROS Y SELECTOR RÁPIDO ================= -->
    <div class="ctr-filter-strip">
        <div class="ctr-filter-group">
            <span style="font-size:0.83rem; font-weight:700; color:#374151;">Contrato:</span>
            <select id="selContratoActivo" class="ctr-select" style="font-weight:600;" onchange="cambiarContrato(this.value)">
                <option value="CTR-001" selected>Arrendamiento Oficina Lima (Nipponflex - Perú)</option>
                <option value="CTR-002">Distribución Regional (Proveedor Global - Colombia)</option>
                <option value="CTR-003">Prestación de Servicios S.A.S. (Grupo Andino - Ecuador)</option>
                <option value="CTR-004">Acuerdo de Confidencialidad NDA (Pérez &amp; Asociados - Ecuador)</option>
            </select>

            <select id="fltTipoAmbito" class="ctr-select" onchange="filtrarPorAmbito(this.value)">
                <option value="">Ámbito: Todos</option>
                <option value="Internacional">Internacionales</option>
                <option value="Local">Locales (Ecuador)</option>
            </select>
        </div>

        <div class="ctr-filter-group">
            <button type="button" class="btn-filter-action" onclick="abrirModalDiff()">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M16 3h5v5M4 20L21 3M21 16v5h-5M15 15l6 6M4 4l5 5"/></svg>
                Comparar versiones
            </button>
            <button type="button" class="btn-primary-action" onclick="crearNuevaVersion()">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="12" y1="5" x2="12" y2="19"></line><line x1="5" y1="12" x2="19" y2="12"></line></svg>
                Nueva versión
            </button>
        </div>
    </div>

    <!-- ================= TARJETA PRINCIPAL (ESTRUCTURA IDÉNTICA A CAPTURA) ================= -->
    <div class="ctr-card-main">

        <!-- CABECERA DE CONTRATO Y ALERTA DE SITUACIÓN ACTUAL -->
        <div class="ctr-header-row">
            <div class="ctr-title-box">
                <h1 id="lblNombreContrato">Contrato: Arrendamiento Oficina Lima</h1>
                <div class="ctr-meta-line">
                    <span id="lblCliente">Cliente: Nipponflex</span>
                    <span class="ctr-meta-dot"></span>
                    <span id="lblPais">País: Perú</span>
                    <span class="ctr-meta-dot"></span>
                    <span id="lblAmbitoTag" style="color:#0284c7; font-weight:600;">Internacional</span>
                </div>
            </div>

            <div style="display:flex; align-items:center; gap:10px;">
                <div class="ctr-status-badge-red" id="lblAlertaSituacion">
                    Está con la contraparte desde hace 9 días
                </div>
                <button type="button" class="ctr-btn-dots" onclick="abrirMenuOpciones()" title="Más opciones">⋮</button>
            </div>
        </div>

        <!-- STEPPER DE 9 MOMENTOS (PUNTO 2.4 - COPIA FIEL DE LA CAPTURA) -->
        <div class="ctr-stepper-wrap">
            <div class="ctr-stepper-track" id="stepperContainer">

                <!-- 1. Elaboración -->
                <div class="ctr-step is-passed" onclick="seleccionarPaso(1)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">1</div>
                    <div class="step-title">Elaboración</div>
                    <div class="step-desc">Modelo de la firma</div>
                </div>

                <!-- 2. Revisión interna -->
                <div class="ctr-step is-passed" onclick="seleccionarPaso(2)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">2</div>
                    <div class="step-title">Revisión interna</div>
                    <div class="step-desc">Observaciones</div>
                </div>

                <!-- 3. Revisión país -->
                <div class="ctr-step is-passed" onclick="seleccionarPaso(3)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">3</div>
                    <div class="step-title">Revisión país</div>
                    <div class="step-desc">Profesional local</div>
                </div>

                <!-- 4. Aprobación -->
                <div class="ctr-step is-passed" onclick="seleccionarPaso(4)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">4</div>
                    <div class="step-title">Aprobación</div>
                    <div class="step-desc">Abogada principal</div>
                </div>

                <!-- 5. Envío (ACTIVO SEGÚN CAPTURA) -->
                <div class="ctr-step is-active" onclick="seleccionarPaso(5)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">5</div>
                    <div class="step-title">Envío</div>
                    <div class="step-desc">Cliente / contraparte</div>
                </div>

                <!-- 6. Respuesta -->
                <div class="ctr-step is-future" onclick="seleccionarPaso(6)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">6</div>
                    <div class="step-title">Respuesta</div>
                    <div class="step-desc">Observaciones</div>
                </div>

                <!-- 7. Nuevas versiones -->
                <div class="ctr-step is-future" onclick="seleccionarPaso(7)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">7</div>
                    <div class="step-title">Nuevas versiones</div>
                    <div class="step-desc">Hasta acuerdo</div>
                </div>

                <!-- 8. Firma -->
                <div class="ctr-step is-future" onclick="seleccionarPaso(8)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">8</div>
                    <div class="step-title">Firma</div>
                    <div class="step-desc">Física o electrónica</div>
                </div>

                <!-- 9. Archivo -->
                <div class="ctr-step is-future" onclick="seleccionarPaso(9)">
                    <div class="step-indicator-bar"></div>
                    <div class="step-circle">9</div>
                    <div class="step-title">Archivo</div>
                    <div class="step-desc">Seguimiento</div>
                </div>

            </div>
        </div>

        <!-- BLOQUE INFERIOR: ÚLTIMA VERSIÓN Y HISTORIAL DE VERSIONES -->
        <div class="ctr-grid-two">

            <!-- IZQUIERDA: ÚLTIMA VERSIÓN -->
            <div class="ctr-card-sub">
                <div class="ctr-card-sub-header">
                    <h2 class="ctr-card-sub-title">Última versión</h2>
                </div>

                <div class="latest-version-box">
                    <!-- Icono azul de documento estilo Google Docs / Word -->
                    <svg class="doc-icon-svg" viewBox="0 0 40 40" fill="none">
                        <rect width="40" height="40" rx="8" fill="#e0f2fe"/>
                        <path d="M12 10C12 8.89543 12.8954 8 14 8H22L28 14V30C28 31.1046 27.1046 32 26 32H14C12.8954 32 12 31.1046 12 30V10Z" fill="#0284c7"/>
                        <path d="M22 8V14H28L22 8Z" fill="#bae6fd"/>
                        <rect x="15" y="18" width="10" height="1.6" rx="0.8" fill="#ffffff"/>
                        <rect x="15" y="22" width="10" height="1.6" rx="0.8" fill="#ffffff"/>
                        <rect x="15" y="26" width="6" height="1.6" rx="0.8" fill="#ffffff"/>
                    </svg>

                    <div class="doc-meta">
                        <h4 id="lblDocNombre">Contrato_Oficina_Lima_v4.docx</h4>
                        <p id="lblDocSubinfo">Enviado el 20/10/2026 a Inmobiliaria Andina S.A.</p>
                    </div>
                </div>

                <div class="latest-btn-row">
                    <button type="button" class="btn-outline-doc" onclick="verDocumento()">
                        <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"></path><polyline points="15 3 21 3 21 9"></polyline><line x1="10" y1="14" x2="21" y2="3"></line></svg>
                        Ver documento
                    </button>
                    <button type="button" class="btn-outline-doc" onclick="abrirModalDiff('v4')">
                        <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M16 3h5v5M4 20L21 3M21 16v5h-5M15 15l6 6M4 4l5 5"/></svg>
                        Comparar versiones
                    </button>
                </div>
            </div>

            <!-- DERECHA: HISTORIAL DE VERSIONES -->
            <div class="ctr-card-sub">
                <div class="ctr-card-sub-header">
                    <h2 class="ctr-card-sub-title">Historial de versiones</h2>
                    <button type="button" class="btn-link-action" onclick="abrirModalDiff()">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M16 3h5v5M4 20L21 3M21 16v5h-5M15 15l6 6M4 4l5 5"/></svg>
                        Comparar versiones
                    </button>
                </div>

                <div class="history-list" id="listaHistorialVersiones">
                    <!-- Filas dinámicas -->
                </div>
            </div>

        </div>

    </div>

    <!-- ================= DETALLES CONTRACTUALES Y OBLIGACIONES ================= -->
    <div class="ctr-extra-section">
        <div class="ctr-extra-header" onclick="toggleDetalles()">
            <h3>
                <span>Ficha Internacional, Ley Aplicable y Matriz de Obligaciones</span>
            </h3>
            <span id="lblToggleDetalles" style="font-size:0.8rem; color:#6b7280; font-weight:700;">▼ Mostrar detalles</span>
        </div>
        <div class="ctr-extra-body" id="bodyDetalles" style="display:none;">
            <div class="spec-grid">
                <div class="spec-item">
                    <span class="spec-label">Grupo Contratante:</span>
                    <span class="spec-value" id="detGrupo">Nipponflex Do Brasil Ltda. / Filial Perú</span>
                </div>
                <div class="spec-item">
                    <span class="spec-label">Ley Aplicable:</span>
                    <span class="spec-value" id="detLey">Leyes de la República del Perú (Código Civil)</span>
                </div>
                <div class="spec-item">
                    <span class="spec-label">Jurisdicción / Arbitraje:</span>
                    <span class="spec-value" id="detArbitraje">Centro de Arbitraje de la Cámara de Comercio de Lima</span>
                </div>
                <div class="spec-item">
                    <span class="spec-label">Idioma que Prevalece:</span>
                    <span class="spec-value" id="detIdioma">Español</span>
                </div>
                <div class="spec-item">
                    <span class="spec-label">Moneda:</span>
                    <span class="spec-value" id="detMoneda">USD ($ Dólares Americanos)</span>
                </div>
                <div class="spec-item">
                    <span class="spec-label">Régimen Tributario / WHT:</span>
                    <span class="spec-value" id="detImpuestos">WHT 30% asistencia técnica no domiciliada · IGV 18%</span>
                </div>
                <div class="spec-item">
                    <span class="spec-label">Requisitos de Firma:</span>
                    <span class="spec-value" id="detRequisitos">Protocolización notarial Lima · Firma electrónica admitida (FirmaEC / PKI)</span>
                </div>
                <div class="spec-item">
                    <span class="spec-label">Vigencia y Preaviso:</span>
                    <span class="spec-value" id="detVigencia">01/11/2026 al 31/10/2028 · Preaviso de no renovación: 60 días</span>
                </div>
            </div>

            <!-- Botones de acción rápida -->
            <div style="display:flex; gap:10px; margin-top:20px; padding-top:14px; border-top:1px solid #f3f4f6; flex-wrap:wrap;">
                <button type="button" class="btn-filter-action" onclick="alert('✅ Fechas de vencimiento y renovación agendadas en Calendario con alertas a 60, 30 y 15 días.');">
                    📅 Sincronizar recordatorios en Calendario
                </button>
                <button type="button" class="btn-filter-action" onclick="alert('✅ Certificado de firma electrónica validado conforme a la Ley de Comercio Electrónico y FirmaEC.');">
                    🛡️ Validar Firma Electrónica (FirmaEC)
                </button>
                <button type="button" class="btn-filter-action" onclick="crearAdenda()">
                    📎 Redactar adenda vinculada
                </button>
            </div>
        </div>
    </div>

</div>

<!-- ================= MODAL COMPARADOR DE VERSIONES (DIFF) ================= -->
<div id="modalDiff" class="modal-overlay">
    <div class="modal-box">
        <div class="modal-head">
            <h3>Comparador de Versiones (Detección Cláusula por Cláusula)</h3>
            <button type="button" style="background:none; border:none; font-size:1.3rem; cursor:pointer;" onclick="cerrarModalDiff()">&times;</button>
        </div>
        <div class="modal-body">
            <div style="display:flex; gap:14px; align-items:center; background:#f8fafc; padding:12px; border-radius:8px; margin-bottom:14px;">
                <div style="flex:1;">
                    <label style="font-size:0.75rem; font-weight:700; color:#475569;">Versión Anterior (Base):</label>
                    <select id="selDiffA" class="ctr-select" style="width:100% !important; margin-top:4px;" onchange="renderizarDiff()">
                        <option value="v1">v1 · 10/10/2026 (Elaboración inicial)</option>
                        <option value="v2">v2 · 12/10/2026 (Revisión interna)</option>
                        <option value="v3" selected>v3 · 15/10/2026 (Revisión profesional Perú)</option>
                    </select>
                </div>
                <div style="font-size:1.2rem; color:#94a3b8; padding-top:14px;">➔</div>
                <div style="flex:1;">
                    <label style="font-size:0.75rem; font-weight:700; color:#475569;">Versión a Contrastar:</label>
                    <select id="selDiffB" class="ctr-select" style="width:100% !important; margin-top:4px;" onchange="renderizarDiff()">
                        <option value="v3">v3 · 15/10/2026 (Revisión profesional Perú)</option>
                        <option value="v4" selected>v4 · 20/10/2026 (Enviada a contraparte)</option>
                    </select>
                </div>
            </div>

            <div class="diff-grid">
                <div class="diff-pane">
                    <div class="diff-pane-title" id="lblDiffColA">Versión v3 (Estudio Torres - Perú)</div>
                    <p><strong>Cláusula Quinta (Plazo):</strong> El plazo del arrendamiento será de 24 meses forzosos.</p>
                    <p><strong>Cláusula Octava (Penalidad):</strong> En caso de mora, se aplicará una penalidad de <span class="diff-removed">US$ 150 diarios</span> hasta la regularización.</p>
                    <p><strong>Cláusula Doce (Jurisdicción):</strong> Sometimiento arbitral ante la Cámara de Comercio de Lima.</p>
                </div>
                <div class="diff-pane">
                    <div class="diff-pane-title" id="lblDiffColB">Versión v4 (Aprobada y enviada a contraparte)</div>
                    <p><strong>Cláusula Quinta (Plazo):</strong> El plazo del arrendamiento será de <span class="diff-added">36 meses con opción a renovación</span>.</p>
                    <p><strong>Cláusula Octava (Penalidad):</strong> En caso de mora, se aplicará una penalidad de <span class="diff-added">0.5% del canon mensual insoluto (tope legal Art. 1341 C.C.)</span>.</p>
                    <p><strong>Cláusula Doce (Jurisdicción):</strong> Sometimiento arbitral ante la Cámara de Comercio de Lima <span class="diff-added">mediante árbitro único</span>.</p>
                </div>
            </div>
        </div>
        <div class="modal-foot">
            <button type="button" class="btn-filter-action" onclick="cerrarModalDiff()">Cerrar</button>
            <button type="button" class="btn-primary-action" onclick="alert('Exportando resumen de diferencias a PDF.');">Descargar informe de cambios</button>
        </div>
    </div>
</div>

<!-- ================= JAVASCRIPT DINÁMICO ================= -->
<script>
    var DATA_CONTRATOS = {
        "CTR-001": {
            id: "CTR-001",
            titulo: "Contrato: Arrendamiento Oficina Lima",
            cliente: "Cliente: Nipponflex",
            pais: "País: Perú",
            ambito: "Internacional",
            pasoActual: 5,
            alerta: "Está con la contraparte desde hace 9 días",
            ultimaVersionDoc: "Contrato_Oficina_Lima_v4.docx",
            ultimaVersionMeta: "Enviado el 20/10/2026 a Inmobiliaria Andina S.A.",
            versiones: [
                { v: "v4", fecha: "20/10/2026", desc: "Enviada a contraparte", autor: "Abogada 1" },
                { v: "v3", fecha: "15/10/2026", desc: "Revisión profesional Perú", autor: "Estudio Torres" },
                { v: "v2", fecha: "12/10/2026", desc: "Revisión interna", autor: "Abogada 2" },
                { v: "v1", fecha: "10/10/2026", desc: "Elaboración inicial", autor: "Abogada 1" }
            ],
            detalles: {
                grupo: "Nipponflex Do Brasil Ltda. / Filial Perú",
                ley: "Leyes de la República del Perú (Código Civil)",
                arbitraje: "Centro de Arbitraje de la Cámara de Comercio de Lima",
                idioma: "Español",
                moneda: "USD ($ Dólares Americanos)",
                impuestos: "WHT 30% asistencia técnica no domiciliada · IGV 18%",
                requisitos: "Protocolización notarial Lima · Firma electrónica admitida (FirmaEC / PKI)",
                vigencia: "01/11/2026 al 31/10/2028 · Preaviso: 60 días"
            }
        },
        "CTR-002": {
            id: "CTR-002",
            titulo: "Contrato: Distribución Regional Mayorista",
            cliente: "Cliente: Proveedor Global",
            pais: "País: Colombia",
            ambito: "Internacional",
            pasoActual: 3,
            alerta: "Lo está revisando el profesional de Colombia desde hace 4 días",
            ultimaVersionDoc: "Distribucion_Regional_v2.docx",
            ultimaVersionMeta: "Remitido el 26/10/2026 a Dr. Felipe Restrepo (Bogotá)",
            versiones: [
                { v: "v2", fecha: "26/10/2026", desc: "Revisión profesional Colombia", autor: "Dr. Restrepo" },
                { v: "v1", fecha: "18/10/2026", desc: "Elaboración inicial", autor: "Abogada 2" }
            ],
            detalles: {
                grupo: "Proveedor Global Holding S.A.",
                ley: "Código de Comercio de Colombia",
                arbitraje: "Cámara de Comercio de Bogotá",
                idioma: "Español",
                moneda: "USD",
                impuestos: "Retención en la fuente 2.5% · IVA 19%",
                requisitos: "Firma electrónica certificada",
                vigencia: "01/12/2026 al 30/11/2027 · Preaviso: 90 días"
            }
        },
        "CTR-003": {
            id: "CTR-003",
            titulo: "Contrato: Prestación de Servicios Societarios S.A.S.",
            cliente: "Cliente: Grupo Andino",
            pais: "País: Ecuador",
            ambito: "Local",
            pasoActual: 8,
            alerta: "En proceso de firma electrónica FirmaEC con Banco Central",
            ultimaVersionDoc: "Servicios_Societarios_vFinal.pdf",
            ultimaVersionMeta: "Protegida para firma electrónica",
            versiones: [
                { v: "vFinal", fecha: "02/11/2026", desc: "Versión final para firma", autor: "Abogada 1" },
                { v: "v2", fecha: "25/10/2026", desc: "Aprobación de directorio", autor: "Grupo Andino" },
                { v: "v1", fecha: "15/10/2026", desc: "Elaboración inicial", autor: "Abogada 1" }
            ],
            detalles: {
                grupo: "Grupo Andino S.A.",
                ley: "Ley de Compañías del Ecuador",
                arbitraje: "Cámara de Comercio de Guayaquil",
                idioma: "Español",
                moneda: "USD",
                impuestos: "Retención en la fuente 10% · IVA 15%",
                requisitos: "FirmaEC Banco Central del Ecuador",
                vigencia: "01/11/2026 al 31/10/2027 · Preaviso: 30 días"
            }
        },
        "CTR-004": {
            id: "CTR-004",
            titulo: "Contrato: Acuerdo de Confidencialidad NDA",
            cliente: "Cliente: Pérez & Asociados",
            pais: "País: Ecuador",
            ambito: "Local",
            pasoActual: 9,
            alerta: "Firmado y archivado · Vigencia activa por 5 años",
            ultimaVersionDoc: "NDA_Perez_Firmado.pdf",
            ultimaVersionMeta: "Archivado el 25/10/2026 en repositorio",
            versiones: [
                { v: "vFinal", fecha: "25/10/2026", desc: "Firmado por ambas partes", autor: "Partes" },
                { v: "v1", fecha: "18/10/2026", desc: "Elaboración inicial", autor: "Abogada 1" }
            ],
            detalles: {
                grupo: "Pérez & Asociados",
                ley: "Leyes de la República del Ecuador",
                arbitraje: "Cámara de Comercio de Quito",
                idioma: "Español",
                moneda: "USD",
                impuestos: "No aplica",
                requisitos: "Firma electrónica de ambas partes",
                vigencia: "25/10/2026 al 25/10/2031 (5 años)"
            }
        }
    };

    function renderizarContrato(key) {
        var c = DATA_CONTRATOS[key] || DATA_CONTRATOS["CTR-001"];

        document.getElementById('lblNombreContrato').textContent = c.titulo;
        document.getElementById('lblCliente').textContent = c.cliente;
        document.getElementById('lblPais').textContent = c.pais;
        document.getElementById('lblAmbitoTag').textContent = c.ambito;
        document.getElementById('lblAlertaSituacion').textContent = c.alerta;

        if (c.pasoActual === 9) {
            document.getElementById('lblAlertaSituacion').style.background = "#f0fdf4";
            document.getElementById('lblAlertaSituacion').style.borderColor = "#bbf7d0";
            document.getElementById('lblAlertaSituacion').style.color = "#15803d";
        } else if (c.pasoActual === 8) {
            document.getElementById('lblAlertaSituacion').style.background = "#eff6ff";
            document.getElementById('lblAlertaSituacion').style.borderColor = "#bfdbfe";
            document.getElementById('lblAlertaSituacion').style.color = "#1d4ed8";
        } else {
            document.getElementById('lblAlertaSituacion').style.background = "#fff1f2";
            document.getElementById('lblAlertaSituacion').style.borderColor = "#fecdd3";
            document.getElementById('lblAlertaSituacion').style.color = "#be123c";
        }

        // Stepper
        actualizarStepper(c.pasoActual);

        // Última versión
        document.getElementById('lblDocNombre').textContent = c.ultimaVersionDoc;
        document.getElementById('lblDocSubinfo').textContent = c.ultimaVersionMeta;

        // Historial
        var histContainer = document.getElementById('listaHistorialVersiones');
        histContainer.innerHTML = '';
        for (var i = 0; i < c.versiones.length; i++) {
            var row = c.versiones[i];
            histContainer.innerHTML +=
                '<div class="history-item">' +
                '  <span class="history-badge">' + row.v + '</span>' +
                '  <span class="history-date">' + row.fecha + '</span>' +
                '  <span class="history-desc">' + row.desc + '</span>' +
                '  <span class="history-author">' + row.autor + '</span>' +
                '  <span class="history-actions" onclick="abrirOpcionesFila(\'' + row.v + '\')">⋮</span>' +
                '</div>';
        }

        // Detalles
        document.getElementById('detGrupo').textContent = c.detalles.grupo;
        document.getElementById('detLey').textContent = c.detalles.ley;
        document.getElementById('detArbitraje').textContent = c.detalles.arbitraje;
        document.getElementById('detIdioma').textContent = c.detalles.idioma;
        document.getElementById('detMoneda').textContent = c.detalles.moneda;
        document.getElementById('detImpuestos').textContent = c.detalles.impuestos;
        document.getElementById('detRequisitos').textContent = c.detalles.requisitos;
        document.getElementById('detVigencia').textContent = c.detalles.vigencia;
    }

    function actualizarStepper(pasoActivo) {
        var steps = document.querySelectorAll('#stepperContainer .ctr-step');
        for (var i = 0; i < steps.length; i++) {
            var idx = i + 1;
            steps[i].className = 'ctr-step';
            if (idx < pasoActivo) {
                steps[i].classList.add('is-passed');
            } else if (idx === pasoActivo) {
                steps[i].classList.add('is-active');
            } else {
                steps[i].classList.add('is-future');
            }
        }
    }

    function seleccionarPaso(paso) {
        var sel = document.getElementById('selContratoActivo').value;
        var c = DATA_CONTRATOS[sel];
        if (c) {
            c.pasoActual = paso;
            var nombresPasos = [
                "En etapa de elaboración desde modelo oficial de la firma",
                "En revisión interna y validación de observaciones",
                "En revisión por el profesional del país extranjero",
                "Aprobado por abogada principal · Listo para despacho",
                "Está con la contraparte desde hace 9 días",
                "Recibida respuesta y contrapropuesta de la contraparte",
                "Negociando nuevas versiones de cláusulas",
                "En proceso de firma física o electrónica (FirmaEC)",
                "Firmado, archivado y en seguimiento de obligaciones"
            ];
            c.alerta = nombresPasos[paso - 1];
            renderizarContrato(sel);
        }
    }

    function cambiarContrato(val) {
        renderizarContrato(val);
    }

    function filtrarPorAmbito(ambito) {
        var sel = document.getElementById('selContratoActivo');
        for (var i = 0; i < sel.options.length; i++) {
            var key = sel.options[i].value;
            var c = DATA_CONTRATOS[key];
            if (!ambito || c.ambito === ambito) {
                sel.options[i].style.display = "";
            } else {
                sel.options[i].style.display = "none";
            }
        }
        // Seleccionar el primer visible si el actual quedó oculto
        if (sel.selectedOptions.length > 0 && sel.selectedOptions[0].style.display === "none") {
            for (var j = 0; j < sel.options.length; j++) {
                if (sel.options[j].style.display !== "none") {
                    sel.selectedIndex = j;
                    renderizarContrato(sel.options[j].value);
                    break;
                }
            }
        }
    }

    function toggleDetalles() {
        var body = document.getElementById('bodyDetalles');
        var lbl = document.getElementById('lblToggleDetalles');
        if (body.style.display === 'none') {
            body.style.display = 'block';
            lbl.textContent = '▲ Ocultar detalles';
        } else {
            body.style.display = 'none';
            lbl.textContent = '▼ Mostrar detalles';
        }
    }

    function verDocumento() {
        alert("Abriendo visor protegido del documento: Contrato_Oficina_Lima_v4.docx");
    }

    function abrirModalDiff(vTarget) {
        document.getElementById('modalDiff').classList.add('active');
    }

    function cerrarModalDiff() {
        document.getElementById('modalDiff').classList.remove('active');
    }

    function renderizarDiff() {
        var vA = document.getElementById('selDiffA').value;
        var vB = document.getElementById('selDiffB').value;
        document.getElementById('lblDiffColA').textContent = "Versión " + vA;
        document.getElementById('lblDiffColB').textContent = "Versión " + vB;
    }

    function crearNuevaVersion() {
        var nota = prompt("Ingrese descripción de la nueva versión (ninguna versión previa será borrada ni sobrescrita):", "Ajuste de cláusula de arbitraje según sugerencia del cliente");
        if (nota) {
            var sel = document.getElementById('selContratoActivo').value;
            var c = DATA_CONTRATOS[sel];
            var num = "v" + (c.versiones.length + 1);
            c.versiones.unshift({
                v: num,
                fecha: new Date().toLocaleDateString('es-EC'),
                desc: nota,
                autor: "Abogada 1"
            });
            c.ultimaVersionDoc = "Contrato_Oficina_Lima_" + num + ".docx";
            c.ultimaVersionMeta = "Generada hoy por Abogada 1";
            renderizarContrato(sel);
            alert("Versión " + num + " generada exitosamente. El historial completo se mantiene inalterado.");
        }
    }

    function crearAdenda() {
        var desc = prompt("Describa el objeto de la adenda a vincular con el contrato principal:", "Adenda N° 1: Prórroga de plazo de adecuación de oficinas (60 días adicionales)");
        if (desc) {
            alert("Adenda vinculada con éxito al expediente del contrato principal.");
        }
    }

    function abrirMenuOpciones() {
        alert("Opciones de contrato:\n1. Descargar expediente completo en ZIP\n2. Reasignar abogada responsable\n3. Exportar bitácora de versiones para cliente");
    }

    function abrirOpcionesFila(ver) {
        alert("Opciones para " + ver + ":\n- Ver documento\n- Comparar con última versión\n- Descargar copia inalterable\n- Crear nueva rama basada en esta");
    }

    // Inicialización al cargar la página
    (function () {
        renderizarContrato("CTR-001");
    })();
</script>
</asp:Content>
