<%@ Page Title="Análisis de Arrastre de IVA" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AnalisisArrastre.aspx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisArrastre" MaintainScrollPositionOnPostback="true" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        #arrastrePage {
            max-width: 1420px;
            margin: 0 auto;
            padding: 16px 12px 40px;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
            color: #1e293b;
        }
        .aa-card {
            background: #ffffff;
            border: 1px solid #cbdbe9;
            border-radius: 10px;
            box-shadow: 0 2px 10px rgba(15, 23, 42, 0.05);
            overflow: hidden;
            margin-bottom: 20px;
        }
        
        /* Ficha Compacta de Referencia del Trámite */
        .aa-ficha-bar {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 12px 16px;
            padding: 14px 20px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            font-size: 0.84rem;
        }
        .aa-ficha-col {
            display: flex;
            flex-direction: column;
        }
        .aa-ficha-lbl {
            font-size: 0.70rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.05em;
            color: #64748b;
            margin-bottom: 2px;
        }
        .aa-ficha-val {
            font-size: 0.88rem;
            font-weight: 600;
            color: #0f172a;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }

        /* Pestañas Estilo Libro de Trabajo Excel */
        .aa-excel-tabs {
            display: flex;
            background: #e2e8f0;
            padding: 6px 8px 0;
            border-bottom: 2px solid #0284c7;
            overflow-x: auto;
            gap: 4px;
        }
        .aa-tab-btn {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 9px 16px;
            font-size: 0.82rem;
            font-weight: 700;
            color: #475569;
            text-decoration: none;
            border: 1px solid #cbd5e1;
            border-bottom: none;
            border-radius: 6px 6px 0 0;
            background: #f1f5f9;
            cursor: pointer;
            transition: all 0.12s ease;
            white-space: nowrap;
        }
        .aa-tab-btn:hover {
            background: #ffffff;
            color: #0369a1;
        }
        .aa-tab-btn.active {
            background: #0284c7;
            color: #ffffff;
            border-color: #0284c7;
            box-shadow: 0 -2px 6px rgba(2, 132, 199, 0.2);
        }

        /* Secciones y Contenedores */
        .aa-sheet-body {
            padding: 18px 22px 28px;
        }
        .aa-sheet-header {
            margin-bottom: 14px;
        }
        .aa-sheet-title {
            margin: 0 0 4px 0;
            font-size: 1.15rem;
            font-weight: 800;
            color: #0c4a6e;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .aa-sheet-desc {
            margin: 0;
            font-size: 0.84rem;
            color: #64748b;
        }

        /* Barras de Herramientas y Filtros */
        .aa-toolbar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 10px 14px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            margin-bottom: 14px;
        }
        .aa-toolbar-group {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }

        /* Tablas Estilo Planilla Excel */
        .aa-table-wrap {
            width: 100%;
            overflow-x: auto;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            background: #ffffff;
            margin-bottom: 14px;
        }
        .aa-excel-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 0.80rem;
            text-align: left;
        }
        .aa-excel-table th {
            background: #f1f5f9;
            color: #334155;
            font-weight: 700;
            padding: 8px 10px;
            border: 1px solid #cbd5e1;
            white-space: nowrap;
        }
        .aa-excel-table th.grp {
            background: #e2e8f0;
            text-align: center;
            font-size: 0.76rem;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .aa-excel-table td {
            padding: 7px 10px;
            border: 1px solid #e2e8f0;
            color: #1e293b;
            white-space: nowrap;
        }
        .aa-excel-table tr:hover td {
            background: #f8fafc;
        }
        .aa-excel-table tfoot td {
            background: #f1f5f9;
            font-weight: 800;
            border-top: 2px solid #94a3b8;
            border-bottom: 3px double #94a3b8;
        }
        .aa-excel-table .num {
            text-align: right;
            font-variant-numeric: tabular-nums;
            font-family: Consolas, "Liberation Mono", Menlo, Courier, monospace;
        }
        .aa-excel-table .center {
            text-align: center;
        }

        /* Badges de Diferencias y Estados */
        .diff-zero {
            color: #166534;
            font-weight: 600;
        }
        .diff-warn {
            color: #b45309;
            font-weight: 700;
            background: #fef3c7;
            padding: 2px 6px;
            border-radius: 4px;
        }
        .diff-danger {
            color: #b91c1c;
            font-weight: 700;
            background: #fee2e2;
            padding: 2px 6px;
            border-radius: 4px;
        }
        .aa-badge {
            display: inline-flex;
            align-items: center;
            padding: 2px 8px;
            border-radius: 9999px;
            font-size: 0.74rem;
            font-weight: 700;
            width: fit-content;
        }
        .aa-badge-state { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        .aa-badge-success { background: #dcfce7; color: #166534; border: 1px solid #bbf7d0; }
        .aa-badge-warn { background: #fef9c3; color: #854d0e; border: 1px solid #fef08a; }
        .aa-badge-danger { background: #fee2e2; color: #991b1b; border: 1px solid #fecaca; }
        .aa-badge-info { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }

        /* Botones y Formularios */
        .aa-btn {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            height: 34px;
            padding: 0 14px;
            border-radius: 6px;
            font-size: 0.82rem;
            font-weight: 700;
            cursor: pointer;
            text-decoration: none;
            border: 1px solid transparent;
            transition: all 0.12s ease;
        }
        .aa-btn-primary { background: #0284c7; color: #ffffff; border-color: #0284c7; }
        .aa-btn-primary:hover { background: #0369a1; color: #ffffff; }
        .aa-btn-secondary { background: #ffffff; border-color: #cbd5e1; color: #334155; }
        .aa-btn-secondary:hover { background: #f8fafc; color: #0f172a; }
        .aa-input {
            height: 34px;
            padding: 4px 10px;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            font-size: 0.82rem;
            color: #1e293b;
        }

        /* Alertas */
        .aa-alert {
            padding: 12px 16px;
            border-radius: 8px;
            margin-bottom: 14px;
            font-size: 0.84rem;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
        }
        .aa-alert-error { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; }
        .aa-alert-success { background: #f0fdf4; border: 1px solid #bbf7d0; color: #166534; }
        .aa-alert-info { background: #f0f9ff; border: 1px solid #bae6fd; color: #0369a1; }
        .aa-alert-warn { background: #fffbeb; border: 1px solid #fde68a; color: #92400e; }

        /* Cuadros de Liquidación Resumen */
        .aa-kpi-summary-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
            gap: 12px;
            margin-bottom: 18px;
        }
        .aa-kpi-box {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 12px 14px;
        }
        .aa-kpi-box.highlight {
            background: #f0fdf4;
            border-color: #86efac;
        }
        .aa-kpi-box-lbl {
            font-size: 0.72rem;
            font-weight: 700;
            text-transform: uppercase;
            color: #64748b;
            margin-bottom: 4px;
        }
        .aa-kpi-box-val {
            font-size: 1.15rem;
            font-weight: 800;
            color: #0f172a;
        }

        /* Guía Metodológica de Secuencia de Trabajo */
        .aa-workflow-guide {
            padding: 10px 18px 12px;
            background: #ffffff;
            border-bottom: 1px solid #e2e8f0;
        }
        .aa-guide-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 8px;
            flex-wrap: wrap;
            gap: 8px;
        }
        .aa-guide-title {
            font-size: 0.78rem;
            font-weight: 700;
            color: #0369a1;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .aa-guide-hint {
            font-size: 0.74rem;
            color: #64748b;
        }
        .aa-guide-steps {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            overflow-x: auto;
            padding-bottom: 2px;
        }
        .aa-step-item {
            display: flex;
            align-items: center;
            gap: 8px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 6px 10px;
            min-width: 170px;
            flex: 1;
        }
        .aa-step-badge {
            width: 24px;
            height: 24px;
            border-radius: 50%;
            background: #0284c7;
            color: #fff;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.75rem;
            font-weight: 800;
            flex-shrink: 0;
        }
        .aa-step-info {
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }
        .aa-step-title {
            font-size: 0.76rem;
            font-weight: 700;
            color: #1e293b;
            white-space: nowrap;
        }
        .aa-step-sub {
            font-size: 0.68rem;
            color: #64748b;
            white-space: nowrap;
        }
        .aa-step-arrow {
            color: #94a3b8;
            font-size: 0.90rem;
            flex-shrink: 0;
        }
        .step-status-badge {
            display: inline-block;
            font-size: 0.66rem;
            font-weight: 700;
            padding: 1px 6px;
            border-radius: 4px;
            margin-top: 2px;
            width: fit-content;
        }
        .step-status-badge.ok {
            background: #dcfce7;
            color: #166534;
        }
        .step-status-badge.warn {
            background: #fef3c7;
            color: #92400e;
        }
        .step-status-badge.pending {
            background: #f1f5f9;
            color: #64748b;
        }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div id="arrastrePage">
        
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="aa-alert aa-alert-error">
            <div><i class="fa fa-exclamation-triangle" style="margin-right:6px;"></i><asp:Label ID="lblError" runat="server" /></div>
            <div><asp:HyperLink ID="lnkVolverError" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" Text="&larr; Volver a Bandeja" /></div>
        </asp:Panel>

        <asp:Panel ID="pnlExito" runat="server" Visible="false" CssClass="aa-alert aa-alert-success">
            <div><i class="fa fa-check-circle" style="margin-right:8px; font-size:1.15rem; vertical-align:middle;"></i><asp:Label ID="lblExito" runat="server" /></div>
            <div>
                <asp:HyperLink ID="lnkIrAnalisis" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" Text="Ir a Bandeja de Análisis &rarr;" CssClass="aa-btn aa-btn-primary" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlContenido" runat="server" CssClass="aa-card">
            
            <!-- FICHA COMPACTA DEL TRÁMITE (Referencia Secundaria Permanente) -->
            <div class="aa-ficha-bar">
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Contribuyente</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblClienteNombre" runat="server" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">RUC / Cédula &middot; Tipo</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblClienteIdentificacion" runat="server" /> &middot; <asp:Label ID="lblClienteTipo" runat="server" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Venta &middot; Orden &middot; Proceso</span>
                    <span class="aa-ficha-val">Venta #<asp:Label ID="lblVentaId" runat="server" /> &middot; Orden #<asp:Label ID="lblOrdenId" runat="server" /> &middot; Proc: <asp:Label ID="lblProceso" runat="server" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Período Solicitado</span>
                    <span class="aa-ficha-val" style="color:#0284c7; font-weight:700;">
                        <asp:Label ID="lblPeriodoDesde" runat="server" /> &mdash; <asp:Label ID="lblPeriodoHasta" runat="server" />
                    </span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Obligación Contabilidad</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblObligacionContable" runat="server" CssClass="aa-badge aa-badge-info" /></span>
                </div>
                <div class="aa-ficha-col">
                    <span class="aa-ficha-lbl">Estado &middot; Servicio</span>
                    <span class="aa-ficha-val"><asp:Label ID="lblOrdenEstado" runat="server" CssClass="aa-badge aa-badge-state" /> &middot; <asp:Label ID="lblServicio" runat="server" /></span>
                </div>
            </div>

            <!-- CONTROLES COMERCIALES COMPATIBILIDAD OCULTOS -->
            <div style="display:none;">
                <asp:Label ID="lblCotizacion" runat="server" />
                <asp:Label ID="lblFechaVenta" runat="server" />
                <asp:Label ID="lblValorReclamo" runat="server" />
                <asp:Label ID="lblPrecio" runat="server" />
                <asp:Label ID="lblTasa" runat="server" />
                <asp:Label ID="lblIva" runat="server" />
                <asp:Label ID="lblTotal" runat="server" />
                <asp:Label ID="lblAnticipo" runat="server" />
                <asp:Label ID="lblCondicionPago" runat="server" />
                <asp:Label ID="lblOrdenFecha" runat="server" />
                <asp:Label ID="lblEtapaSriEstado" runat="server" />
                <asp:Label ID="lblEtapaMayoresEstado" runat="server" />
                <asp:Label ID="lblEtapaConcilEstado" runat="server" />
                <asp:Label ID="lblEtapaResumenEstado" runat="server" />
            </div>

            <!-- GUÍA VISUAL DE SECUENCIA Y ESTADO DEL EXPEDIENTE (NO BLOQUEANTE) -->
            <div class="aa-workflow-guide">
                <div class="aa-guide-header">
                    <span class="aa-guide-title"><i class="fa fa-compass"></i> Secuencia Metodológica del Análisis &middot; Modelo Cadena de IVA</span>
                    <span class="aa-guide-hint">Navegue libremente por las 8 hojas &middot; El cálculo se actualiza conforme se incorporan insumos</span>
                </div>
                <div class="aa-guide-steps">
                    <div class="aa-step-item">
                        <div class="aa-step-badge">1</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">1. INGRESO</span>
                            <span class="aa-step-sub">Declaraciones 104</span>
                            <asp:Label ID="lblStatusPasoIngreso" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">2</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">4. LEVANTAMIENTO</span>
                            <span class="aa-step-sub">Comprobantes y Mayores</span>
                            <asp:Label ID="lblStatusPasoLevantamiento" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">3</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">2 &middot; 3. COTEJO</span>
                            <span class="aa-step-sub">Diferencias y Auditoría</span>
                            <asp:Label ID="lblStatusPasoCotejo" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">4</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">6 &middot; 7. CADENA</span>
                            <span class="aa-step-sub">Arrastre y Saldo Real</span>
                            <asp:Label ID="lblStatusPasoCadena" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                    <div class="aa-step-arrow"><i class="fa fa-angle-right"></i></div>
                    <div class="aa-step-item">
                        <div class="aa-step-badge">5</div>
                        <div class="aa-step-info">
                            <span class="aa-step-title">8 &middot; 5. LIQUIDACIÓN</span>
                            <span class="aa-step-sub">Sustitutiva y Resumen</span>
                            <asp:Label ID="lblStatusPasoResumen" runat="server" CssClass="step-status-badge pending" Text="Pendiente" />
                        </div>
                    </div>
                </div>
            </div>

            <!-- BARRA DE PESTAÑAS: LAS 8 HOJAS DEL EXCEL CADENA DE IVA -->
            <div class="aa-excel-tabs">
                <asp:LinkButton ID="lnkTabIngreso" runat="server" CssClass="aa-tab-btn active" OnClick="CambiarPestana_Click" CommandArgument="INGRESO">
                    <i class="fa fa-table"></i> 1. INGRESO
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabDiferencias" runat="server" CssClass="aa-tab-btn" OnClick="CambiarPestana_Click" CommandArgument="DIFERENCIAS">
                    <i class="fa fa-exchange"></i> 2. DIFERENCIAS
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabAnalisisAut" runat="server" CssClass="aa-tab-btn" OnClick="CambiarPestana_Click" CommandArgument="ANALISIS_AUT">
                    <i class="fa fa-cogs"></i> 3. ANÁLISIS AUT.
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabLevantamiento" runat="server" CssClass="aa-tab-btn" OnClick="CambiarPestana_Click" CommandArgument="LEVANTAMIENTO">
                    <i class="fa fa-folder-open"></i> 4. LEVANTAMIENTO
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabResumen" runat="server" CssClass="aa-tab-btn" OnClick="CambiarPestana_Click" CommandArgument="RESUMEN">
                    <i class="fa fa-bar-chart"></i> 5. RESUMEN
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabTablas" runat="server" CssClass="aa-tab-btn" OnClick="CambiarPestana_Click" CommandArgument="TABLAS">
                    <i class="fa fa-th-list"></i> 6. TABLAS
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabCalculoReal" runat="server" CssClass="aa-tab-btn" OnClick="CambiarPestana_Click" CommandArgument="CALCULO_REAL">
                    <i class="fa fa-calculator"></i> 7. CÁLCULO REAL
                </asp:LinkButton>
                <asp:LinkButton ID="lnkTabDecRecalculada" runat="server" CssClass="aa-tab-btn" OnClick="CambiarPestana_Click" CommandArgument="DEC_RECALCULADA">
                    <i class="fa fa-refresh"></i> 8. DEC. RECALCULADA
                </asp:LinkButton>
            </div>

            <!-- CONTROLES LEGADOS INVISIBLES DE COMPATIBILIDAD -->
            <asp:Panel ID="pnlTabTramite" runat="server" Visible="false" />
            <asp:Panel ID="pnlTabDocumentos" runat="server" Visible="false" />
            <asp:Panel ID="pnlTabMayores" runat="server" Visible="false" />
            <asp:Panel ID="pnlTabCadena" runat="server" Visible="false" />
            <asp:LinkButton ID="lnkTabTramite" runat="server" Visible="false" />
            <asp:LinkButton ID="lnkTabDocumentos" runat="server" Visible="false" />
            <asp:LinkButton ID="lnkTabCadena" runat="server" Visible="false" />

            <!-- ========================================================================================= -->
            <!-- HOJA 1: INGRESO (Matriz Mensual de Declaraciones Formulario 104)                           -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabIngreso" runat="server" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-table"></i> Hoja 1: INGRESO &middot; Matriz Mensual Formulario 104 Declarado</h2>
                    <p class="aa-sheet-desc">Reflejo exacto de las casillas declaradas por el contribuyente ante el SRI mes a mes. Base oficial declarativa del trámite.</p>
                </div>

                <div class="aa-toolbar">
                    <div class="aa-toolbar-group">
                        <label style="font-weight:700; font-size:0.80rem; color:#475569;">Cargar Declaración 104 (PDF Oficial SRI, XML o Excel Cadena de IVA):</label>
                        <asp:FileUpload ID="fuFormulario104" runat="server" CssClass="aa-input" style="padding-top:4px;" />
                        <asp:Button ID="btnCargarForm104" runat="server" Text="Incorporar al Análisis" CssClass="aa-btn aa-btn-primary" OnClick="btnCargarForm104_Click" ToolTip="Analiza la declaración (PDF oficial, XML o Excel), valida el contribuyente y muestra la vista previa para su incorporación." />
                    </div>
                    <div>
                        <asp:Label ID="lblMensajeForm104" runat="server" style="font-size:0.82rem; font-weight:600;" />
                    </div>
                </div>
                <div style="font-size:0.75rem; color:#64748b; margin:-8px 0 14px 4px;">
                    <i class="fa fa-info-circle" style="color:#0284c7;"></i> Suba el archivo PDF oficial descargado del SRI (Formulario 104), XML oficial o libro Excel (plantilla <em>Cadena de IVA Contabilidad</em>) para poblar y persistir automáticamente la matriz mensual de casillas del período solicitado.
                </div>

                <!-- PANEL VISTA PREVIA Y VALIDACIÓN DE DECLARACIÓN FORMULARIO 104 -->
                <asp:Panel ID="pnlVistaPreviaDeclaracion" runat="server" Visible="false" style="background:#ffffff; border:1px solid #bfdbfe; border-radius:8px; padding:16px 20px; margin-bottom:18px; box-shadow:0 4px 6px -1px rgba(0,0,0,0.05);">
                    <div style="display:flex; justify-content:space-between; align-items:center; border-bottom:1px solid #e2e8f0; padding-bottom:10px; margin-bottom:12px;">
                        <div>
                            <h3 style="font-size:1.05rem; font-weight:700; color:#0369a1; margin:0;">
                                <i class="fa fa-file-pdf-o" style="color:#ef4444; margin-right:6px;"></i>
                                <asp:Label ID="lblPrevTitulo" runat="server" Text="Vista Previa y Validación de Declaración Formulario 104" />
                            </h3>
                            <span style="font-size:0.75rem; color:#64748b;">Verifique la información leída del documento oficial antes de confirmar su incorporación a la matriz tributaria.</span>
                        </div>
                        <div>
                            <asp:Label ID="lblPrevBadgeEstado" runat="server" CssClass="aa-badge aa-badge-info" />
                        </div>
                    </div>

                    <!-- Cuadro de Alertas de Validación (Bloqueo por RUC o Período) -->
                    <asp:Panel ID="pnlAlertaValidacion" runat="server" Visible="false" style="margin-bottom:14px; padding:12px 16px; border-radius:6px;">
                        <asp:Label ID="lblMensajeValidacionPrev" runat="server" style="font-size:0.85rem; font-weight:600;" />
                    </asp:Panel>

                    <!-- Ficha Resumen de Identificación -->
                    <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(200px, 1fr)); gap:12px; background:#f8fafc; padding:12px 16px; border-radius:6px; margin-bottom:14px; border:1px solid #e2e8f0;">
                        <div>
                            <span style="font-size:0.70rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">RUC / Identificación</span>
                            <asp:Label ID="lblPrevRuc" runat="server" style="font-size:0.88rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.70rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Razón Social Contribuyente</span>
                            <asp:Label ID="lblPrevRazon" runat="server" style="font-size:0.88rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.70rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Período Fiscal Extraído</span>
                            <asp:Label ID="lblPrevPeriodo" runat="server" style="font-size:0.88rem; font-weight:700; color:#0369a1;" />
                        </div>
                        <div>
                            <span style="font-size:0.70rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Tipo / Estado Declaración</span>
                            <asp:Label ID="lblPrevTipoEstado" runat="server" style="font-size:0.88rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.70rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">N° Serial / Formulario</span>
                            <asp:Label ID="lblPrevSerial" runat="server" style="font-size:0.88rem; font-weight:700; color:#1e293b;" />
                        </div>
                        <div>
                            <span style="font-size:0.70rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;">Fecha Recaudación / Páginas</span>
                            <asp:Label ID="lblPrevFechaPaginas" runat="server" style="font-size:0.88rem; font-weight:700; color:#1e293b;" />
                        </div>
                    </div>

                    <!-- Matriz de Casillas Extraídas -->
                    <div style="margin-bottom:14px;">
                        <h4 style="font-size:0.82rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Valores Tributarios Extraídos (Casillas Oficiales):</h4>
                        <div class="aa-table-wrap" style="max-height:220px; overflow-y:auto;">
                            <table class="aa-excel-table" style="font-size:0.76rem;">
                                <thead>
                                    <tr>
                                        <th>411 Vtas Grav</th>
                                        <th>419 Tot Vtas</th>
                                        <th>482 Imp Gen</th>
                                        <th>499 Tot Liq</th>
                                        <th>510 Adq Grav</th>
                                        <th>519 Tot Adq</th>
                                        <th>563 Factor</th>
                                        <th>564 Crédito</th>
                                        <th>601 Imp Caus</th>
                                        <th>602 Créd Mes</th>
                                        <th>605 Ant Adq</th>
                                        <th>606 Ant Ret</th>
                                        <th>609 Ret Mes</th>
                                        <th>613 IVA Dev</th>
                                        <th>615 Prox Adq</th>
                                        <th>617 Prox Ret</th>
                                        <th>620 Pagar</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr>
                                        <td><asp:Label ID="lblCas411" runat="server" /></td>
                                        <td><asp:Label ID="lblCas419" runat="server" /></td>
                                        <td><asp:Label ID="lblCas482" runat="server" /></td>
                                        <td style="font-weight:700; background:#eff6ff;"><asp:Label ID="lblCas499" runat="server" /></td>
                                        <td><asp:Label ID="lblCas510" runat="server" /></td>
                                        <td><asp:Label ID="lblCas519" runat="server" /></td>
                                        <td><asp:Label ID="lblCas563" runat="server" /></td>
                                        <td style="font-weight:700; background:#fef3c7;"><asp:Label ID="lblCas564" runat="server" /></td>
                                        <td style="font-weight:700; background:#f0fdf4;"><asp:Label ID="lblCas601" runat="server" /></td>
                                        <td><asp:Label ID="lblCas602" runat="server" /></td>
                                        <td><asp:Label ID="lblCas605" runat="server" /></td>
                                        <td><asp:Label ID="lblCas606" runat="server" /></td>
                                        <td style="font-weight:700; color:#0369a1;"><asp:Label ID="lblCas609" runat="server" /></td>
                                        <td><asp:Label ID="lblCas613" runat="server" /></td>
                                        <td><asp:Label ID="lblCas615" runat="server" /></td>
                                        <td style="font-weight:700; color:#15803d; background:#dcfce7;"><asp:Label ID="lblCas617" runat="server" /></td>
                                        <td><asp:Label ID="lblCas620" runat="server" /></td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                        <div style="font-size:0.75rem; color:#475569; margin-top:6px;">
                            <asp:Label ID="lblComprobacionFormula" runat="server" />
                        </div>
                    </div>

                    <!-- Botones de Acción de la Vista Previa -->
                    <div style="display:flex; justify-content:flex-end; gap:8px;">
                        <asp:Button ID="btnCancelarVistaPrevia" runat="server" Text="Descartar / Cancelar" CssClass="aa-btn aa-btn-secondary" OnClick="btnCancelarVistaPrevia_Click" />
                        <asp:Button ID="btnConfirmarIncorporar" runat="server" Text="Confirmar e Incorporar a la Matriz" CssClass="aa-btn aa-btn-primary" OnClick="btnConfirmarIncorporar_Click" />
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlSinDeclaraciones104" runat="server" Visible="false">
                    <div style="padding:40px 24px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:10px;">
                        <i class="fa fa-folder-open-o" style="font-size:2.8rem; color:#94a3b8; display:block; margin-bottom:12px;"></i>
                        <h4 style="font-size:1.1rem; font-weight:700; color:#334155; margin:0 0 6px 0;">No se registran declaraciones de Formulario 104 para este trámite</h4>
                        <p style="font-size:0.875rem; color:#64748b; max-width:680px; margin:0 auto 16px auto; line-height:1.5;">
                            El período solicitado para esta orden es <strong style="color:#0284c7;"><asp:Label ID="lblPeriodoRangoGuia" runat="server" /></strong>.
                            Para poblar la matriz tributaria e iniciar el análisis de arrastre:
                        </p>
                        <div style="display:inline-block; text-align:left; font-size:0.85rem; color:#475569; background:#ffffff; padding:16px 24px; border-radius:8px; border:1px solid #e2e8f0; box-shadow:0 1px 3px rgba(0,0,0,0.05);">
                            <div style="margin-bottom:8px;"><i class="fa fa-check-circle" style="color:#0284c7; margin-right:6px;"></i><strong>Paso 1:</strong> Seleccione arriba el archivo XML oficial emitido por el SRI o el archivo Excel de la matriz 104 (plantilla <em>Cadena de IVA Contabilidad</em>).</div>
                            <div style="margin-bottom:8px;"><i class="fa fa-check-circle" style="color:#0284c7; margin-right:6px;"></i><strong>Paso 2:</strong> Haga clic en <strong>Incorporar al Análisis</strong> para leer y persistir automáticamente las casillas declaradas mes a mes.</div>
                            <div><i class="fa fa-check-circle" style="color:#0284c7; margin-right:6px;"></i><strong>Paso 3:</strong> La matriz se poblará automáticamente y habilitará el cotejo en <em>Diferencias</em>, <em>Análisis Aut.</em> y <em>Tablas</em>.</div>
                        </div>
                    </div>
                </asp:Panel>

                <div id="tblIngresoDeclaraciones" runat="server" class="aa-table-wrap">
                    <table class="aa-excel-table">
                        <thead>
                            <tr>
                                <th colspan="3" class="grp">Período Declarado</th>
                                <th colspan="4" class="grp" style="background:#e0f2fe;">Ventas y Débito Fiscal</th>
                                <th colspan="4" class="grp" style="background:#fef3c7;">Adquisiciones y Crédito</th>
                                <th colspan="8" class="grp" style="background:#dcfce7;">Liquidación del Impuesto y Saldos</th>
                            </tr>
                            <tr>
                                <th>Período</th>
                                <th>N° Formulario</th>
                                <th>Tipo</th>
                                <th>411 Vtas Grav</th>
                                <th>419 Tot Vtas</th>
                                <th>482 Imp Gen</th>
                                <th>499 Tot Liq</th>
                                <th>510 Adq Grav</th>
                                <th>519 Tot Adq</th>
                                <th>563 Factor</th>
                                <th>564 Crédito</th>
                                <th>601 Imp Caus</th>
                                <th>602 Créd Mes</th>
                                <th>605 Ant Adq</th>
                                <th>606 Ant Ret</th>
                                <th>609 Ret Mes</th>
                                <th>613 IVA Dev</th>
                                <th>615 Prox Adq</th>
                                <th>617 Prox Ret</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptIngresoDeclaraciones" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td style="font-weight:700;"><%# Eval("NombrePeriodo") %></td>
                                        <td class="center"><%# string.IsNullOrEmpty(Convert.ToString(Eval("NumeroFormularioSRI"))) ? "Declarado" : Eval("NumeroFormularioSRI") %></td>
                                        <td class="center"><span class="aa-badge aa-badge-info"><%# Eval("TipoDeclaracion") %></span></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec411")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec419")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec482")) %></td>
                                        <td class="num" style="font-weight:700; color:#0369a1;"><%# string.Format("{0:N2}", Eval("Dec499")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec510")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec519")) %></td>
                                        <td class="num"><%# string.Format("{0:N4}", Eval("Dec563")) %></td>
                                        <td class="num" style="font-weight:700; color:#92400e;"><%# string.Format("{0:N2}", Eval("Dec564")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec601")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec602")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec605")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec606")) %></td>
                                        <td class="num" style="font-weight:700; color:#166534;"><%# string.Format("{0:N2}", Eval("Dec609")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec613")) %></td>
                                        <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("Dec615")) %></td>
                                        <td class="num" style="font-weight:800; color:#0c4a6e; background:#f0fdf4;"><%# string.Format("{0:N2}", Eval("Dec617")) %></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 2: DIFERENCIAS (Comparativo Declarado vs. Recalculado Auditado)                        -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabDiferencias" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-exchange"></i> Hoja 2: DIFERENCIAS &middot; Comparativo Declarado vs. Recalculado</h2>
                    <p class="aa-sheet-desc">Identificación de variaciones por casilla y período. Los valores originales declarados se mantienen intactos sin sobreescritura.</p>
                </div>

                <asp:Panel ID="pnlSinDiferencias" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-exchange" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 2 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            Para cotejar las diferencias entre las casillas declaradas ante el SRI y los valores recalculados, incorpore primero las declaraciones de Formulario 104 en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblDiferencias" runat="server" class="aa-table-wrap">
                    <table class="aa-excel-table">
                        <thead>
                            <tr>
                                <th rowspan="2">Período</th>
                                <th colspan="3" class="grp">Casilla 499 &middot; Débito Fiscal</th>
                                <th colspan="3" class="grp">Casilla 564 &middot; Crédito Compras</th>
                                <th colspan="3" class="grp">Casilla 609 &middot; Retenciones</th>
                                <th colspan="3" class="grp">Casilla 615 &middot; Saldo Adquisiciones</th>
                                <th colspan="3" class="grp">Casilla 617 &middot; Saldo Retenciones</th>
                                <th colspan="3" class="grp">Casilla 620 &middot; Subtotal a Pagar</th>
                            </tr>
                            <tr>
                                <th>Dec</th><th>Rec</th><th>Dif</th>
                                <th>Dec</th><th>Rec</th><th>Dif</th>
                                <th>Dec</th><th>Rec</th><th>Dif</th>
                                <th>Dec</th><th>Rec</th><th>Dif</th>
                                <th>Dec</th><th>Rec</th><th>Dif</th>
                                <th>Dec</th><th>Rec</th><th>Dif</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptDiferencias" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td style="font-weight:700;"><%# Eval("NombrePeriodo") %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec499")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Rec499")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("Dif499")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("Dif499")) %></span></td>

                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec564")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Rec564")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("Dif564")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("Dif564")) %></span></td>

                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec609")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Rec609")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("Dif609")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("Dif609")) %></span></td>

                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec615")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Rec615")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("Dif615")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("Dif615")) %></span></td>

                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec617")) %></td>
                                        <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("Rec617")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("Dif617")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("Dif617")) %></span></td>

                                        <td class="num"><%# string.Format("{0:N2}", Eval("Dec620")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("Rec620")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("Dif620")) == 0 ? "diff-zero" : "diff-danger" %>'><%# string.Format("{0:N2}", Eval("Dif620")) %></span></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 3: ANÁLISIS AUT. (Criterios Prudenciales y Conciliación Tripartita)                  -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabAnalisisAut" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-cogs"></i> Hoja 3: ANÁLISIS AUT. &middot; Criterios Prudenciales y Conciliación</h2>
                    <p class="aa-sheet-desc">Comparativa tripartita (Declarado vs Mayor vs Físico). Reglas prudenciales: Débito = MAX, Compras = MIN, Retenciones = MIN.</p>
                </div>

                <asp:Panel ID="pnlSinAnalisisAut" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-cogs" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 3 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            Para ejecutar el análisis automático de reglas prudenciales y conciliación tripartita, incorpore primero las declaraciones en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblAnalisisAut" runat="server" class="aa-table-wrap">
                    <table class="aa-excel-table">
                        <thead>
                            <tr>
                                <th rowspan="2">Período</th>
                                <th colspan="4" class="grp" style="background:#e0f2fe;">Débito Ventas &middot; MAX(Dec, Mayor)</th>
                                <th colspan="4" class="grp" style="background:#fef3c7;">Crédito Compras &middot; MIN(Dec, Mayor)</th>
                                <th colspan="5" class="grp" style="background:#dcfce7;">Retenciones &middot; MIN(Dec, Mayor, Físico)</th>
                                <th rowspan="2">Estado Período</th>
                            </tr>
                            <tr>
                                <th>Dec (499)</th><th>Mayor</th><th>Auditado</th><th>Criterio</th>
                                <th>Dec (564)</th><th>Mayor</th><th>Auditado</th><th>Criterio</th>
                                <th>Dec (609)</th><th>Mayor</th><th>Físico</th><th>Auditado</th><th>Criterio</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptAnalisisAut" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td style="font-weight:700;"><%# Eval("NombrePeriodo") %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("VentaDeclarada")) %></td>
                                        <td class="num"><%# Eval("VentaMayor") == null ? "<span class='aa-badge aa-badge-warn'>PENDIENTE</span>" : string.Format("{0:N2}", Eval("VentaMayor")) %></td>
                                        <td class="num" style="font-weight:700; color:#0369a1;"><%# string.Format("{0:N2}", Eval("VentaAuditada")) %></td>
                                        <td class="center" style="font-size:0.74rem; color:#64748b;"><%# Eval("VentaCriterio") %></td>

                                        <td class="num"><%# string.Format("{0:N2}", Eval("CompraDeclarada")) %></td>
                                        <td class="num"><%# Eval("CompraMayor") == null ? "<span class='aa-badge aa-badge-warn'>PENDIENTE</span>" : string.Format("{0:N2}", Eval("CompraMayor")) %></td>
                                        <td class="num" style="font-weight:700; color:#92400e;"><%# string.Format("{0:N2}", Eval("CompraAuditada")) %></td>
                                        <td class="center" style="font-size:0.74rem; color:#64748b;"><%# Eval("CompraCriterio") %></td>

                                        <td class="num"><%# string.Format("{0:N2}", Eval("RetDeclarada")) %></td>
                                        <td class="num"><%# Eval("RetMayor") == null ? "<span class='aa-badge aa-badge-warn'>PENDIENTE</span>" : string.Format("{0:N2}", Eval("RetMayor")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("RetFisico")) %></td>
                                        <td class="num" style="font-weight:700; color:#166534;"><%# string.Format("{0:N2}", Eval("RetAuditada")) %></td>
                                        <td class="center" style="font-size:0.74rem; color:#64748b;"><%# Eval("RetCriterio") %></td>

                                        <td class="center">
                                            <span class='<%# Convert.ToString(Eval("EstadoPeriodo")) == "CONCILIADO" ? "aa-badge aa-badge-success" : "aa-badge aa-badge-warn" %>'>
                                                <%# Eval("EstadoPeriodo") %>
                                            </span>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>

                <!-- Tarjeta de Validación Técnica del Asesor -->
                <div class="aa-toolbar" style="margin-top:10px;">
                    <div class="aa-toolbar-group">
                        <label style="font-weight:700; font-size:0.80rem;">Validar Período con Justificación Técnica:</label>
                        <asp:DropDownList ID="ddlPeriodoValidar" runat="server" CssClass="aa-input" />
                        <asp:TextBox ID="txtJustificacionAsesor" runat="server" CssClass="aa-input" placeholder="Criterio técnico / justificativo..." style="width:280px;" />
                        <asp:Button ID="btnValidarPeriodo" runat="server" Text="Registrar Validación" CssClass="aa-btn aa-btn-secondary" OnClick="btnValidarPeriodo_Click" />
                    </div>
                    <div>
                        <asp:Label ID="lblMensajeValidacion" runat="server" style="font-size:0.82rem; font-weight:600;" />
                    </div>
                </div>

                <div style="display:none;">
                    <asp:Repeater ID="rptConciliacionDetalle" runat="server" />
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 4: LEVANTAMIENTO (Centralización Documental SRI y Mayores Contables)                  -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabLevantamiento" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-folder-open"></i> Hoja 4: LEVANTAMIENTO &middot; Centralización Documental</h2>
                    <p class="aa-sheet-desc">Carga, revisión y auditoría de comprobantes electrónicos/físicos del SRI y los 5 mayores contables.</p>
                </div>

                <!-- SECCIÓN 4.1: COMPROBANTES DE RETENCIÓN SRI -->
                <div style="margin-bottom:20px;">
                    <h3 style="font-size:0.96rem; font-weight:700; color:#0c4a6e; margin-bottom:10px;">
                        <i class="fa fa-file-text-o"></i> 4.1 Comprobantes de Retención del SRI (XML / Listado Digital / Físico)
                    </h3>
                    <div class="aa-toolbar">
                        <div class="aa-toolbar-group">
                            <label style="font-weight:700; font-size:0.78rem;">Listado SRI (Excel/CSV):</label>
                            <asp:FileUpload ID="fuExcelSri" runat="server" CssClass="aa-input" style="padding-top:4px;" />
                            <asp:Button ID="btnCargarExcelSri" runat="server" Text="Importar SRI" CssClass="aa-btn aa-btn-primary" OnClick="btnCargarExcelSri_Click" />
                        </div>
                        <div class="aa-toolbar-group">
                            <label style="font-weight:700; font-size:0.78rem;">Archivos XML masivos:</label>
                            <asp:FileUpload ID="fuXmlRetenciones" runat="server" AllowMultiple="true" CssClass="aa-input" style="padding-top:4px;" />
                            <asp:Button ID="btnCargarXml" runat="server" Text="Cargar XMLs" CssClass="aa-btn aa-btn-secondary" OnClick="btnCargarXml_Click" />
                        </div>
                        <div class="aa-toolbar-group">
                            <label style="font-weight:700; font-size:0.78rem;">Comprobantes PDF (RIDE / Físicos):</label>
                            <asp:FileUpload ID="fuPdfRetenciones" runat="server" AllowMultiple="true" CssClass="aa-input" style="padding-top:4px;" />
                            <asp:Button ID="btnCargarPdf" runat="server" Text="Cargar PDFs" CssClass="aa-btn aa-btn-secondary" OnClick="btnCargarPdf_Click" ToolTip="Procesa comprobantes PDF digitales RIDE o físicos escaneados" />
                        </div>
                    </div>

                    <div>
                        <asp:Label ID="lblMensajeExcelSri" runat="server" style="font-size:0.82rem; font-weight:600; display:block; margin-bottom:4px;" />
                        <asp:Label ID="lblMensajeCargaXml" runat="server" style="font-size:0.82rem; font-weight:600; display:block; margin-bottom:4px;" />
                        <asp:Label ID="lblMensajeCargaPdf" runat="server" style="font-size:0.82rem; font-weight:600; display:block; margin-bottom:6px;" />
                    </div>

                    <!-- Ingreso Manual de Comprobante Físico -->
                    <details style="margin-bottom:12px; font-size:0.82rem; border:1px solid #e2e8f0; border-radius:6px; padding:8px 12px; background:#f8fafc;">
                        <summary style="font-weight:700; color:#0369a1; cursor:pointer;">+ Registrar Comprobante de Retención Físico (Preimpreso)</summary>
                        <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(130px, 1fr)); gap:8px; margin-top:8px;">
                            <div><label style="font-size:0.70rem; font-weight:700;">RUC Emisor:</label><asp:TextBox ID="txtManRuc" runat="server" CssClass="aa-input" MaxLength="13" /></div>
                            <div><label style="font-size:0.70rem; font-weight:700;">Razón Social:</label><asp:TextBox ID="txtManRazon" runat="server" CssClass="aa-input" /></div>
                            <div><label style="font-size:0.70rem; font-weight:700;">N° Retención (001-001-...):</label><asp:TextBox ID="txtManRetencion" runat="server" CssClass="aa-input" /></div>
                            <div><label style="font-size:0.70rem; font-weight:700;">N° Autorización:</label><asp:TextBox ID="txtManAutorizacion" runat="server" CssClass="aa-input" /></div>
                            <div><label style="font-size:0.70rem; font-weight:700;">Fecha Emisión:</label><asp:TextBox ID="txtManFecha" runat="server" CssClass="aa-input" placeholder="dd/MM/yyyy" /></div>
                            <div><label style="font-size:0.70rem; font-weight:700;">Base Imp.:</label><asp:TextBox ID="txtManBase" runat="server" CssClass="aa-input" /></div>
                            <div>
                                <label style="font-size:0.70rem; font-weight:700;">% Ret:</label>
                                <asp:DropDownList ID="ddlManPorc" runat="server" CssClass="aa-input">
                                    <asp:ListItem Value="30" Text="30 % (Bienes)" />
                                    <asp:ListItem Value="70" Text="70 % (Servicios)" />
                                    <asp:ListItem Value="100" Text="100 % (Honorarios/Liq)" />
                                    <asp:ListItem Value="20" Text="20 %" />
                                    <asp:ListItem Value="10" Text="10 %" />
                                </asp:DropDownList>
                            </div>
                            <div><label style="font-size:0.70rem; font-weight:700;">Valor Ret:</label><asp:TextBox ID="txtManValor" runat="server" CssClass="aa-input" /></div>
                            <div style="display:flex; align-items:flex-end;">
                                <asp:Button ID="btnAgregarManual" runat="server" Text="Guardar Físico" CssClass="aa-btn aa-btn-primary" OnClick="btnAgregarManual_Click" style="width:100%;" />
                            </div>
                        </div>
                    </details>

                    <div class="aa-table-wrap" style="max-height:300px; overflow-y:auto;">
                        <asp:Panel ID="pnlSinComprobantes" runat="server" Visible="false" style="padding:20px; text-align:center; color:#64748b;">
                            <i class="fa fa-info-circle"></i> No existen comprobantes de retención cargados para este trámite.
                        </asp:Panel>
                        <asp:Repeater ID="rptComprobantes" runat="server">
                            <HeaderTemplate>
                                <table class="aa-excel-table">
                                    <thead>
                                        <tr>
                                            <th>RUC Emisor</th>
                                            <th>Razón Social Emisor</th>
                                            <th>N° Comprobante</th>
                                            <th>Autorización / Clave</th>
                                            <th>Emisión</th>
                                            <th class="num">Base Imp.</th>
                                            <th class="center">%</th>
                                            <th class="num">Valor Retenido</th>
                                            <th class="center">Fuente</th>
                                            <th class="center">Estado</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                            </HeaderTemplate>
                            <ItemTemplate>
                                <tr>
                                    <td><%# Eval("RucEmisor") %></td>
                                    <td><%# Eval("RazonSocialEmisor") %></td>
                                    <td><%# Eval("NumeroComprobanteRetencionFormateado") %></td>
                                    <td style="font-size:0.72rem;"><%# Eval("NumeroAutorizacionSRI") %></td>
                                    <td><%# string.Format("{0:dd/MM/yyyy}", Eval("FechaEmisionRetencion")) %></td>
                                    <td class="num"><%# string.Format("{0:N2}", Eval("BaseImponible")) %></td>
                                    <td class="center"><%# string.Format("{0:N0}%", Eval("PorcentajeRetencion")) %></td>
                                    <td class="num" style="font-weight:700; color:#166534;"><%# string.Format("{0:N2}", Eval("ValorRetenidoTotal")) %></td>
                                    <td class="center"><span class="aa-badge aa-badge-info"><%# Eval("OrigenDato") %></span></td>
                                    <td class="center"><span class="aa-badge aa-badge-success"><%# Eval("EstadoAuditoria") %></span></td>
                                </tr>
                            </ItemTemplate>
                            <FooterTemplate>
                                    </tbody>
                                </table>
                            </FooterTemplate>
                        </asp:Repeater>
                    </div>
                </div>

                <!-- SECCIÓN 4.2: MAYORES CONTABLES (5 CUENTAS) -->
                <div>
                    <h3 style="font-size:0.96rem; font-weight:700; color:#0c4a6e; margin-bottom:6px;">
                        <i class="fa fa-book"></i> 4.2 Mayores Contables (Las 5 Cuentas de Auditoría)
                    </h3>
                    <p style="font-size:0.80rem; color:#64748b; margin-bottom:10px;">
                        Soporte contable para empresas y personas naturales obligadas a llevar contabilidad (Resolución NAC-DGERCGC18-00000070).
                    </p>

                    <div class="aa-toolbar">
                        <div class="aa-toolbar-group">
                            <label style="font-weight:700; font-size:0.78rem;">Rubro de Mayor:</label>
                            <asp:DropDownList ID="ddlTipoMayor" runat="server" CssClass="aa-input">
                                <asp:ListItem Value="" Text="-- Seleccione el Rubro del Mayor (Obligatorio) --" />
                                <asp:ListItem Value="AUTO" Text="-- Detección Automática por Cuenta / Nombre --" />
                                <asp:ListItem Value="RETENCIONES_IVA" Text="1. Retenciones en la Fuente de IVA (Activo)" />
                                <asp:ListItem Value="IVA_VENTAS" Text="2. IVA Ventas (Débito Fiscal)" />
                                <asp:ListItem Value="IVA_COMPRAS" Text="3. IVA Compras (Crédito Adquisiciones)" />
                                <asp:ListItem Value="CREDITO_ADQUISICIONES" Text="4. Crédito Tributario Adquisiciones" />
                                <asp:ListItem Value="CREDITO_RETENCIONES" Text="5. Crédito Tributario Retenciones" />
                            </asp:DropDownList>
                            <asp:TextBox ID="txtCodigoCuentaMapeo" runat="server" CssClass="aa-input" placeholder="Código Cuenta (ej. 1.01.05)" style="width:140px;" />
                            <asp:TextBox ID="txtNombreCuentaMapeo" runat="server" CssClass="aa-input" placeholder="Nombre Cuenta (ej. Retenciones IVA)" style="width:160px;" />
                            <asp:FileUpload ID="fuMayorContable" runat="server" CssClass="aa-input" style="padding-top:4px;" />
                            <asp:Button ID="btnCargarMayor" runat="server" Text="Cargar Mayor" CssClass="aa-btn aa-btn-primary" OnClick="btnCargarMayor_Click" />
                        </div>
                    </div>
                    <div>
                        <asp:Label ID="lblMensajeMayor" runat="server" style="font-size:0.82rem; font-weight:600; display:block; margin-bottom:6px;" />
                    </div>

                    <div class="aa-table-wrap">
                        <table class="aa-excel-table">
                            <thead>
                                <tr>
                                    <th>Rubro Contable</th>
                                    <th>Tipo de Requisito</th>
                                    <th>Cuenta Mapeada</th>
                                    <th>Períodos</th>
                                    <th class="num">Total Débitos</th>
                                    <th class="num">Total Créditos</th>
                                    <th class="num">Saldo Final</th>
                                    <th>Archivo Origen</th>
                                    <th class="center">Estado</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptResumen5Mayores" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td style="font-weight:700;"><%# Eval("RubroNombre") %></td>
                                            <td style="font-size:0.75rem; color:#64748b;"><%# Eval("TipoRequisito") %></td>
                                            <td><%# Eval("CuentaIdentificada") %></td>
                                            <td><%# Eval("PeriodosDetectados") %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("TotalDebitos")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("TotalCreditos")) %></td>
                                            <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("SaldoFinal")) %></td>
                                            <td style="font-size:0.72rem;"><%# Eval("ArchivoOrigen") %></td>
                                            <td class="center">
                                                <span class='<%# Convert.ToBoolean(Eval("EstaCargado")) ? "aa-badge aa-badge-success" : (Convert.ToBoolean(Eval("EsRequisitoObligatorio")) ? "aa-badge aa-badge-warn" : "aa-badge aa-badge-secondary") %>'>
                                                    <%# Convert.ToBoolean(Eval("EstaCargado")) ? "CARGADO" : (Convert.ToBoolean(Eval("EsRequisitoObligatorio")) ? "PENDIENTE" : "OPCIONAL") %>
                                                </span>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>

                    <div style="display:none;">
                        <asp:Panel ID="pnlSinMayores" runat="server" />
                        <asp:Repeater ID="rptMayoresCargados" runat="server" />
                        <asp:Repeater ID="rptPeriodos104Resumen" runat="server" />
                    </div>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 5: RESUMEN (Liquidación Global del Trámite)                                           -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabResumen" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-bar-chart"></i> Hoja 5: RESUMEN &middot; Liquidación Global del Trámite</h2>
                    <p class="aa-sheet-desc">Determinación del crédito respaldado, disponible, potencialmente elegible y remanente al cierre del análisis.</p>
                </div>

                <div class="aa-kpi-summary-grid">
                    <div class="aa-kpi-box highlight">
                        <div class="aa-kpi-box-lbl">Saldo Auditado Recuperable</div>
                        <div class="aa-kpi-box-val" style="color:#166534;"><asp:Label ID="lblKpiRecuperable" runat="server" Text="$0.00" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Crédito Elegible (Art. 69 LRTI)</div>
                        <div class="aa-kpi-box-val" style="color:#0284c7;"><asp:Label ID="lblKpiElegible" runat="server" Text="$0.00" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">En Proceso de Maduración</div>
                        <div class="aa-kpi-box-val" style="color:#b45309;"><asp:Label ID="lblKpiMaduracion" runat="server" Text="$0.00" /></div>
                    </div>
                    <div class="aa-kpi-box">
                        <div class="aa-kpi-box-lbl">Presunción de 6 Meses</div>
                        <div class="aa-kpi-box-val" style="font-size:0.95rem;"><asp:Label ID="lblKpiPresuncion" runat="server" Text="EN EVALUACIÓN" /></div>
                    </div>
                </div>

                <div style="display:grid; grid-template-columns:repeat(auto-fit, minmax(360px, 1fr)); gap:16px; margin-bottom:16px;">
                    <!-- Comparativa Declarado vs Auditado -->
                    <div class="aa-card" style="padding:16px;">
                        <h4 style="margin:0 0 10px 0; font-size:0.88rem; color:#0c4a6e; font-weight:700;">
                            Comparativa Fin de Cadena: Declarado vs. Auditado
                        </h4>
                        <table class="aa-excel-table">
                            <tr>
                                <td>Saldo Tributario Declarado al Cierre (Casilla 617):</td>
                                <td class="num" style="font-weight:700;"><asp:Label ID="lblSaldoDeclaradoFin" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>Saldo Tributario Auditado (Criterio Prudencial):</td>
                                <td class="num" style="font-weight:700; color:#166534;"><asp:Label ID="lblSaldoAuditadoFin" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>Ajuste / Desviación Prudencial Total:</td>
                                <td class="num" style="font-weight:700; color:#b91c1c;"><asp:Label ID="lblAjustePrudencialFin" runat="server" Text="$0.00" /></td>
                            </tr>
                        </table>
                    </div>

                    <!-- Cuadro de Liquidación Global -->
                    <div class="aa-card" style="padding:16px;">
                        <h4 style="margin:0 0 10px 0; font-size:0.88rem; color:#0c4a6e; font-weight:700;">
                            Determinación de la Liquidación
                        </h4>
                        <table class="aa-excel-table">
                            <tr>
                                <td>(+) Saldo Inicial Apertura de Retenciones (Casilla 606):</td>
                                <td class="num"><asp:Label ID="lblResumenSaldoInicial" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>(+) Retenciones Recibidas Válidas (Casilla 609):</td>
                                <td class="num"><asp:Label ID="lblResumenRetencionesValidas" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>(-) Débito Fiscal Consumido por Ventas:</td>
                                <td class="num"><asp:Label ID="lblResumenImpuestoResultante" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr style="background:#f0fdf4;">
                                <td style="font-weight:800; color:#166534;">(=) Total Recomendado a Solicitar:</td>
                                <td class="num" style="font-weight:800; color:#166534;"><asp:Label ID="lblResumenTotalSolicitar" runat="server" Text="$0.00" /></td>
                            </tr>
                            <tr>
                                <td>(=) Saldo Remanente para Próximo Ejercicio:</td>
                                <td class="num"><asp:Label ID="lblResumenRemanenteProximo" runat="server" Text="$0.00" /></td>
                            </tr>
                        </table>
                    </div>
                </div>

                <div class="aa-toolbar">
                    <div>
                        <asp:Label ID="lblAdvertenciaFinal" runat="server" CssClass="aa-badge aa-badge-info" style="font-size:0.82rem;" />
                    </div>
                    <div class="aa-toolbar-group">
                        <asp:Button ID="btnDescargarEstructura" runat="server" Text="Exportar Estructura (CSV)" CssClass="aa-btn aa-btn-secondary" OnClick="btnDescargarEstructura_Click" />
                        <asp:Button ID="btnContinuarFlujo" runat="server" Text="Avanzar Trámite a Análisis" CssClass="aa-btn aa-btn-primary" OnClick="btnContinuarFlujo_Click" />
                        <asp:HyperLink ID="lnkVolver" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" Text="Volver a Bandeja" CssClass="aa-btn aa-btn-secondary" />
                    </div>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 6: TABLAS (Matriz Cronológica Mensual de la Cadena de Arrastre)                       -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabTablas" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-th-list"></i> Hoja 6: TABLAS &middot; Matriz Mensual de Cadena de Arrastre</h2>
                    <p class="aa-sheet-desc">Evolución secuencial mensual del IVA separando estrictamente el fondo de adquisiciones (615) del fondo de retenciones (617).</p>
                </div>

                <!-- Alerta y depurador de períodos ajenos fuera de rango -->
                <asp:Panel ID="pnlPeriodosFueraRango" runat="server" Visible="false" CssClass="aa-alert aa-alert-warn">
                    <div><i class="fa fa-filter"></i> <asp:Label ID="lblPeriodosFueraRango" runat="server" /></div>
                    <asp:Button ID="btnDepurarPeriodosAjenos" runat="server" Text="Excluir Registros Ajenos" CssClass="aa-btn aa-btn-secondary" OnClick="btnDepurarPeriodosAjenos_Click" />
                </asp:Panel>

                <div class="aa-toolbar">
                    <div class="aa-toolbar-group">
                        <asp:CheckBox ID="chkObligadoContabilidad" runat="server" Text=" Aplicar Criterio Contable de Sociedades / PN Obligadas" AutoPostBack="true" OnCheckedChanged="chkObligadoContabilidad_CheckedChanged" />
                    </div>
                    <div>
                        <asp:Button ID="btnRecalcularCadena" runat="server" Text="Recalcular Cadena" CssClass="aa-btn aa-btn-primary" OnClick="btnRecalcularCadena_Click" />
                    </div>
                </div>

                <asp:Panel ID="pnlSinCadena" runat="server" Visible="false" CssClass="aa-alert aa-alert-info">
                    <asp:Label ID="lblSinCadenaMensaje" runat="server" />
                </asp:Panel>

                <asp:Panel ID="pnlCadenaConDatos" runat="server">
                    <div class="aa-table-wrap">
                        <table class="aa-excel-table">
                            <thead>
                                <tr>
                                    <th rowspan="2">Período</th>
                                    <th colspan="5" class="grp" style="background:#e0f2fe;">Fondo de Adquisiciones &middot; Casilla 615</th>
                                    <th colspan="6" class="grp" style="background:#dcfce7;">Fondo de Retenciones &middot; Casilla 617</th>
                                    <th rowspan="2">620 Pagar</th>
                                </tr>
                                <tr>
                                    <th>Saldo Ant (605)</th>
                                    <th>Débito Mes</th>
                                    <th>Crédito Adq</th>
                                    <th>Compensación</th>
                                    <th>Saldo Prox (615)</th>
                                    <th>Saldo Ant (606)</th>
                                    <th>Déb Remanente</th>
                                    <th>Ret Mes (609)</th>
                                    <th>Compensación</th>
                                    <th>Ret No Comp</th>
                                    <th>Saldo Prox (617)</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptCadenaPeriodos" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td style="font-weight:700;"><%# Eval("NombrePeriodo") %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("Dec605")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("BaseDebitoAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("BaseCreditoAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("ImpuestoCausadoAjustado")) %></td>
                                            <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("SaldoProxAdquisicionesAjustado")) %></td>

                                            <td class="num"><%# string.Format("{0:N2}", Eval("Dec606")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Math.Max(0, Convert.ToDecimal(Eval("ImpuestoCausadoAjustado")) - Convert.ToDecimal(Eval("Dec605")))) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("Dec609")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Math.Min(Convert.ToDecimal(Eval("Dec609")), Math.Max(0, Convert.ToDecimal(Eval("ImpuestoCausadoAjustado")) - Convert.ToDecimal(Eval("Dec605"))))) %></td>
                                            <td class="num" style="font-weight:700; color:#166534;"><%# string.Format("{0:N2}", Eval("RetencionesNoCompensadasMes")) %></td>
                                            <td class="num" style="font-weight:800; color:#0c4a6e; background:#f0fdf4;"><%# string.Format("{0:N2}", Eval("SaldoProxRetencionesAjustado")) %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("SubtotalPagarAjustado")) %></td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>
                </asp:Panel>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 7: CÁLCULO REAL (Escenario Tributario Puro sin Desviaciones de Mayores)               -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabCalculoReal" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-calculator"></i> Hoja 7: CÁLCULO REAL &middot; Escenario Tributario Puro</h2>
                    <p class="aa-sheet-desc">Cálculo alternativo basado exclusivamente en declaraciones Formulario 104 y retenciones válidas ante el SRI, sin penalización contable.</p>
                </div>

                <div class="aa-alert aa-alert-info">
                    <div>
                        <i class="fa fa-info-circle" style="margin-right:6px;"></i>
                        <strong>Criterio Legal para Personas Naturales:</strong> Para personas naturales no obligadas a llevar contabilidad (como este caso de prueba), 
                        la Resolución NAC-DGERCGC18-00000070 reformada por NAC-DGERCGC24-00000016 <strong>no exige mayores contables</strong> como requisito de devolución. 
                        Este escenario cuantifica el 100% del crédito generado ante el SRI sin castigo contable.
                    </div>
                </div>

                <asp:Panel ID="pnlSinCalculoReal" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-calculator" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 7 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            El cálculo del saldo real puro requiere declaraciones de Formulario 104 incorporadas en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblCalculoReal" runat="server" class="aa-table-wrap">
                    <table class="aa-excel-table">
                        <thead>
                            <tr>
                                <th>Período</th>
                                <th class="num">Retenciones Dec (609)</th>
                                <th class="num">Retenciones Validadas SRI</th>
                                <th class="num">Saldo Dec (617)</th>
                                <th class="num">Saldo Auditado Prudencial</th>
                                <th class="num" style="background:#f0fdf4; color:#166534;">Saldo Cálculo Real (Puro)</th>
                                <th class="num">Desviación / Impacto Contable</th>
                                <th class="center">Aplicabilidad Técnica</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptCalculoReal" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td style="font-weight:700;"><%# Eval("NombrePeriodo") %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("RetDeclaradas")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("RetValidadas")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("SaldoDeclarado617")) %></td>
                                        <td class="num"><%# string.Format("{0:N2}", Eval("SaldoAuditado617")) %></td>
                                        <td class="num" style="font-weight:800; color:#166534; background:#f0fdf4;"><%# string.Format("{0:N2}", Eval("SaldoReal617")) %></td>
                                        <td class="num"><span class='<%# Convert.ToDecimal(Eval("DesviacionContable")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("DesviacionContable")) %></span></td>
                                        <td class="center"><span class="aa-badge aa-badge-info"><%# Eval("Aplicabilidad") %></span></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </asp:Panel>

            <!-- ========================================================================================= -->
            <!-- HOJA 8: DEC. RECALCULADA (Reconstrucción del Formulario 104)                               -->
            <!-- ========================================================================================= -->
            <asp:Panel ID="pnlTabDecRecalculada" runat="server" Visible="false" CssClass="aa-sheet-body">
                <div class="aa-sheet-header">
                    <h2 class="aa-sheet-title"><i class="fa fa-refresh"></i> Hoja 8: DEC. RECALCULADA &middot; Reconstrucción del Formulario 104</h2>
                    <p class="aa-sheet-desc">Proyección de cada casilla del Formulario 104 con los valores resultantes de la auditoría y fórmulas oficiales aplicadas.</p>
                </div>

                <asp:Panel ID="pnlSinDecRecalculada" runat="server" Visible="false">
                    <div style="padding:36px 20px; text-align:center; background:#f8fafc; border:1px dashed #cbd5e1; border-radius:8px; margin-top:12px;">
                        <i class="fa fa-refresh" style="font-size:2.4rem; color:#94a3b8; display:block; margin-bottom:10px;"></i>
                        <h4 style="font-size:1.05rem; font-weight:700; color:#334155; margin:0 0 6px 0;">Hoja 8 pendiente de declaraciones base</h4>
                        <p style="font-size:0.85rem; color:#64748b; max-width:620px; margin:0 auto; line-height:1.45;">
                            La proyección del Formulario 104 sustitutivo requiere declaraciones cargadas en la <strong>Hoja 1 (INGRESO)</strong>.
                        </p>
                    </div>
                </asp:Panel>

                <div id="tblDecRecalculada" runat="server">
                    <div class="aa-toolbar">
                        <div class="aa-toolbar-group">
                            <label style="font-weight:700; font-size:0.80rem;">Seleccionar Período a Inspeccionar:</label>
                            <asp:DropDownList ID="ddlPeriodoDecRecalculada" runat="server" CssClass="aa-input" AutoPostBack="true" OnSelectedIndexChanged="ddlPeriodoDecRecalculada_SelectedIndexChanged" />
                        </div>
                        <div>
                            <span class="aa-badge aa-badge-warn">Reconstrucción interna para expediente &middot; No es declaración presentada al SRI</span>
                        </div>
                    </div>

                    <div class="aa-table-wrap">
                        <table class="aa-excel-table">
                            <thead>
                                <tr>
                                    <th>Casilla</th>
                                    <th>Descripción de la Casilla</th>
                                    <th class="num">Importe Original Declarado</th>
                                    <th class="num">Importe Recalculado Auditado</th>
                                    <th class="num">Diferencia / Ajuste</th>
                                    <th>Fórmula Aplicada / Criterio</th>
                                    <th>Fuente de Información</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptDecRecalculada" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td class="center" style="font-weight:800; color:#0c4a6e;"><%# Eval("Casilla") %></td>
                                            <td style="font-weight:600;"><%# Eval("Descripcion") %></td>
                                            <td class="num"><%# string.Format("{0:N2}", Eval("ValorOriginal")) %></td>
                                            <td class="num" style="font-weight:700;"><%# string.Format("{0:N2}", Eval("ValorRecalculado")) %></td>
                                            <td class="num"><span class='<%# Convert.ToDecimal(Eval("Diferencia")) == 0 ? "diff-zero" : "diff-warn" %>'><%# string.Format("{0:N2}", Eval("Diferencia")) %></span></td>
                                            <td style="font-size:0.75rem; color:#475569;"><%# Eval("FormulaAplicada") %></td>
                                            <td><span class="aa-badge aa-badge-info"><%# Eval("FuenteOrigen") %></span></td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                    </div>
                </div>
            </asp:Panel>

        </asp:Panel>
    </div>
</asp:Content>
