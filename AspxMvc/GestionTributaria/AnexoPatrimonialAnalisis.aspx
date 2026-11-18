<%@ Page Title="Análisis - Anexo Patrimonial" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AnexoPatrimonialAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.AnexoPatrimonialAnalisis" MaintainScrollPositionOnPostBack="true" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        /* Contenedor principal alineado al CRM con paleta Celeste / Azul Claro */
        .main-container-modern {
            width: 100%;
            max-width: 1200px;
            margin: 15px auto 40px auto;
            padding: 0 15px;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            color: #0f172a;
        }

        /* Encabezado minimalista corporativo luminoso con borde celeste */
        .header-minimalist {
            background-color: #ffffff;
            padding: 20px 24px;
            border-radius: 10px;
            border: 1px solid #cce4f5;
            border-top: 4px solid #0284c7;
            box-shadow: 0 4px 14px rgba(2, 132, 199, 0.05);
            margin-bottom: 20px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            flex-wrap: wrap;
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
            font-weight: 800;
            font-size: 1.65rem;
            margin: 0;
            letter-spacing: -0.01em;
        }
        .status-badge {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            padding: 4px 11px;
            background-color: #f0f9ff;
            color: #0369a1;
            border-radius: 9999px;
            font-size: 0.76rem;
            font-weight: 600;
            border: 1px solid #bae6fd;
        }

        /* Barra de etapas / Workflow Tracker */
        .patrimonial-workflow-tracker {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            background: #ffffff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            padding: 10px 14px;
            margin-bottom: 22px;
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
            margin-bottom: 22px;
        }
        .patrimonial-card-header {
            background: linear-gradient(135deg, #e8f4fc 0%, #f4faff 100%);
            color: #075985;
            padding: 13px 18px;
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
        .patrimonial-card-header--success {
            background: linear-gradient(135deg, #eef9f3 0%, #f7fdfa 100%);
            border-bottom: 1px solid #c7ebd8;
            border-left: 4px solid #16a34a;
        }
        .patrimonial-card-header--slate {
            background: linear-gradient(135deg, #f1f5f9 0%, #f8fafc 100%);
            border-bottom: 1px solid #cbd5e1;
            border-left: 4px solid #475569;
        }
        .patrimonial-card-title {
            font-size: 0.98rem;
            font-weight: 700;
            color: #075985;
            margin: 0;
            display: flex;
            align-items: center;
            gap: 10px;
            letter-spacing: 0.1px;
        }
        .patrimonial-card-header--success .patrimonial-card-title {
            color: #14532d;
        }
        .patrimonial-card-header--slate .patrimonial-card-title {
            color: #334155;
        }
        .patrimonial-icon-badge {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 28px;
            height: 28px;
            border-radius: 6px;
            background: #dbeafe;
            color: #0284c7;
            border: 1px solid #bfdbfe;
            flex-shrink: 0;
        }
        .patrimonial-card-header--success .patrimonial-icon-badge {
            background: #dcfce7;
            color: #16a34a;
            border-color: #bbf7d0;
        }
        .patrimonial-card-header--slate .patrimonial-icon-badge {
            background: #e2e8f0;
            color: #475569;
            border-color: #cbd5e1;
        }
        .patrimonial-icon-badge svg {
            width: 16px;
            height: 16px;
            stroke: currentColor;
            fill: none;
            stroke-width: 2;
            stroke-linecap: round;
            stroke-linejoin: round;
        }
        .patrimonial-card-body {
            padding: 18px 20px;
        }

        /* Banner de contexto año anterior */
        .patrimonial-reference-box {
            border-radius: 6px;
            padding: 12px 16px;
            margin-bottom: 20px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            font-size: 0.88rem;
            flex-wrap: wrap;
        }
        .patrimonial-reference-box.has-prior {
            background: #f0fdf4;
            border: 1px solid #bbf7d0;
            border-left: 4px solid #16a34a;
            color: #14532d;
        }
        .patrimonial-reference-box.no-prior {
            background: #fffbeb;
            border: 1px solid #fde68a;
            border-left: 4px solid #d97706;
            color: #78350f;
        }

        /* Tablas */
        .patrimonial-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 0.86rem;
            margin-bottom: 12px;
        }
        .patrimonial-table th {
            background: #f0f7fc;
            color: #0369a1;
            font-weight: 700;
            font-size: 0.8rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            padding: 10px 12px;
            text-align: left;
            border-bottom: 2px solid #bae6fd;
        }
        .patrimonial-table td {
            padding: 10px 12px;
            border-bottom: 1px solid #eef2f6;
            vertical-align: middle;
            color: #1e293b;
        }
        .patrimonial-table tr:hover {
            background: #f8fafc;
        }
        .patrimonial-table tfoot td {
            background: #f8fafc;
            font-weight: 750;
            border-top: 2px solid #cbd5e1;
            padding: 11px 12px;
            color: #0f172a;
        }

        /* Badges de Estado */
        .badge-status {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            padding: 3px 9px;
            border-radius: 999px;
            font-size: 0.74rem;
            font-weight: 700;
        }
        .badge-continuacion {
            background: #dcfce7;
            color: #15803d;
            border: 1px solid #86efac;
        }
        .badge-nuevo {
            background: #e0f2fe;
            color: #0369a1;
            border: 1px solid #bae6fd;
        }
        .badge-baja {
            background: #fee2e2;
            color: #dc2626;
            border: 1px solid #fca5a5;
        }
        .badge-confirmado {
            background: #10b981;
            color: #ffffff;
            padding: 4px 11px;
            border-radius: 999px;
            font-size: 0.78rem;
            font-weight: 700;
        }
        .badge-pendiente {
            background: #f59e0b;
            color: #ffffff;
            padding: 4px 11px;
            border-radius: 999px;
            font-size: 0.78rem;
            font-weight: 700;
        }

        /* Botones Corporativos Celeste / Azul */
        .btn-action-primary {
            background: #0284c7;
            color: #ffffff !important;
            border: 1px solid #0369a1;
            border-radius: 6px;
            padding: 7px 16px;
            font-weight: 600;
            font-size: 0.86rem;
            cursor: pointer;
            transition: all 0.16s ease;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            text-decoration: none !important;
        }
        .btn-action-primary:hover:not(:disabled) {
            background: #0369a1;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.25);
        }
        .btn-action-primary:disabled {
            background: #94a3b8 !important;
            border-color: #94a3b8 !important;
            cursor: not-allowed !important;
            opacity: 0.65;
        }
        .btn-action-secondary {
            background: #ffffff;
            color: #0369a1 !important;
            border: 1px solid #bae6fd;
            border-radius: 6px;
            padding: 7px 14px;
            font-weight: 600;
            font-size: 0.86rem;
            cursor: pointer;
            transition: all 0.16s ease;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            text-decoration: none !important;
        }
        .btn-action-secondary:hover {
            background: #f0f9ff;
            color: #0284c7 !important;
            border-color: #7dd3fc;
        }
        .btn-action-success {
            background: #e8f2ff;
            color: #1e527a !important;
            border: 1px solid #b7d3f2;
            border-radius: 6px;
            padding: 8px 18px;
            font-weight: 650;
            font-size: 0.9rem;
            cursor: pointer;
            transition: all 0.16s ease;
            display: inline-flex;
            align-items: center;
            gap: 7px;
            text-decoration: none !important;
        }
        .btn-action-success:hover:not(:disabled) {
            background: #e8f2ff;
            box-shadow: 0 2px 8px rgba(55, 108, 170, 0.25);
         color: #1e527a;}
        .btn-action-success:disabled {
            background: #94a3b8 !important;
            border-color: #94a3b8 !important;
            cursor: not-allowed !important;
            opacity: 0.65;
        }
        .summary-box {
            background: #f8fafc;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            padding: 16px 20px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            flex-wrap: wrap;
        }

        /* Variaciones: Verde para positivo, ROJO para negativo */
        .patrimonial-table td.diff-pos,
        .patrimonial-table .diff-pos,
        .diff-pos {
            color: #16a34a !important;
            font-weight: 700 !important;
        }
        .patrimonial-table td.diff-neg,
        .patrimonial-table .diff-neg,
        .diff-neg {
            color: #dc2626 !important; /* Rojo claro para valores negativos */
            font-weight: 700 !important;
        }
        .patrimonial-table td.diff-zero,
        .patrimonial-table .diff-zero,
        .diff-zero {
            color: #64748b !important;
            font-weight: 600 !important;
        }

        /* Tarjetas de Variación Patrimonial */
        .pat-metric-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
            gap: 14px;
            margin-bottom: 18px;
        }
        .pat-metric-card {
            background: #ffffff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            padding: 14px 16px;
            box-shadow: 0 2px 4px rgba(2, 132, 199, 0.02);
            transition: all 0.15s ease;
        }
        .pat-metric-card:hover {
            box-shadow: 0 4px 10px rgba(2, 132, 199, 0.06);
        }
        .pat-metric-card--actual {
            border-left: 4px solid #0284c7;
            background: #f0f9ff;
        }
        .pat-metric-card--anterior {
            border-left: 4px solid #64748b;
            background: #f8fafc;
        }
        .pat-metric-card--crecimiento {
            border-left: 4px solid #16a34a;
            background: #f0fdf4;
        }
        .pat-metric-card--decrecimiento {
            border-left: 4px solid #dc2626;
            background: #fef2f2;
        }
        .pat-metric-label {
            display: block;
            font-size: 0.74rem;
            font-weight: 700;
            color: #64748b;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .pat-metric-val {
            display: block;
            font-size: 1.3rem;
            font-weight: 800;
            color: #0f172a;
            margin-top: 3px;
        }
        .pat-metric-hint {
            display: block;
            font-size: 0.72rem;
            color: #94a3b8;
            margin-top: 2px;
        }

        /* Inputs editables para Valor Año Actual */
        .pat-edit-val-wrap {
            display: inline-flex;
            align-items: center;
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            padding: 3px 8px;
            box-shadow: inset 0 1px 2px rgba(0, 0, 0, 0.04);
            transition: border-color 0.15s ease, box-shadow 0.15s ease;
        }
        .pat-edit-val-wrap:focus-within {
            border-color: #0284c7;
            box-shadow: 0 0 0 3px rgba(2, 132, 199, 0.15);
        }
        .pat-currency-prefix {
            font-size: 0.88rem;
            font-weight: 700;
            color: #64748b;
            margin-right: 4px;
            user-select: none;
        }
        .pat-input-valor-act {
            border: none;
            outline: none;
            background: transparent;
            font-size: 0.92rem;
            font-weight: 700;
            color: #0f172a;
            text-align: right;
            width: 110px;
            font-family: inherit;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <section class="panel panel-default" style="margin:16px;padding:16px">
        <h3>Archivos del servicio</h3>
        <p>Consulte los documentos y sus versiones, descargue PDF individuales o todos los archivos en ZIP. Disponible también después de finalizar.</p>
        <a class="btn btn-primary" target="_blank" rel="noopener" href='<%= ResolveUrl("~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + SecServicio) %>'>Ver archivos PDF y ZIP</a>
    </section>

    <div class="main-container-modern">
        
        <!-- ENCABEZADO MINIMALISTA CORPORATIVO -->
        <div class="header-minimalist">
            <div class="header-content">
                <span class="header-subtitle">GESTIÓN TRIBUTARIA &bull; MÓDULO DE ANÁLISIS PATRIMONIAL</span>
                <h1 class="main-title">
                    <asp:Label ID="lblNombreCliente" runat="server" Text="Cliente" />
                </h1>
                <div style="display: flex; gap: 8px; align-items: center; margin-top: 10px; flex-wrap: wrap;">
                    <span class="status-badge">RUC / CÉDULA: <strong><asp:Label ID="lblRucCliente" runat="server" Text="-" /></strong></span>
                    <span class="status-badge">AÑO FISCAL: <strong><asp:Label ID="lblAnioFiscal" runat="server" Text="-" /></strong></span>
                    <span class="status-badge">SERVICIO #<strong><asp:Label ID="lblSecServicio" runat="server" Text="-" /></strong></span>
                    <span class="status-badge" style="background-color: #e0f2fe; color: #0284c7; border-color: #bae6fd;">ESTADO: <strong>EN ANÁLISIS</strong></span>
                </div>
            </div>
            <div>
                <asp:HyperLink ID="lnkVolverFlujo" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" CssClass="btn-action-secondary">
                    &larr; Volver a Bandeja de Análisis
                </asp:HyperLink>
            </div>
        </div>

        <!-- WORKFLOW TRACKER -->
        <div class="patrimonial-workflow-tracker">
            <span class="patrimonial-workflow-pill is-completed">&#10003; 1. Registro</span>
            <span class="patrimonial-workflow-pill is-active">&#9654; 2. Análisis y Comparación</span>
            <span id="pillValidacion" runat="server" class="patrimonial-workflow-pill">3. Validación de Categorías</span>
            <span id="pillConfirmacion" runat="server" class="patrimonial-workflow-pill">4. Confirmación del Análisis</span>
            <span id="pillArchivo" runat="server" class="patrimonial-workflow-pill">5. Archivo ZIP</span>
            <span id="pillFinalizado" runat="server" class="patrimonial-workflow-pill">6. Finalizado</span>
        </div>

        <!-- ALERTA / ESTADO GENERAL -->
        <asp:Panel ID="pnlMensajeGeneral" runat="server" Visible="false" style="padding: 12px 18px; border-radius: 8px; margin-bottom: 20px; font-weight: 600;">
            <asp:Label ID="lblMensajeGeneral" runat="server" />
        </asp:Panel>

        <!-- AVISO SIN SERVICIO ANTERIOR -->
        <asp:Panel ID="pnlSinServicioAnterior" runat="server" Visible="false" style="margin-bottom: 20px; padding: 14px 18px; border-radius: 8px; background-color: #fefce8; border: 1px solid #fef08a; display: flex; align-items: flex-start; gap: 12px; box-shadow: 0 1px 3px rgba(0,0,0,0.04);">
            <div style="flex-shrink: 0; margin-top: 2px;">
                <svg style="width: 22px; height: 22px; stroke: #ca8a04; fill: none; stroke-width: 2;" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z"/></svg>
            </div>
            <div>
                <strong style="color: #854d0e; font-size: 0.95rem; display: block; margin-bottom: 2px;">
                    Aviso: No se registra servicio de Anexo Patrimonial de años pasados
                </strong>
                <span style="color: #713f12; font-size: 0.85rem; line-height: 1.4;">
                    <asp:Label ID="lblAvisoSinServicioAnterior" runat="server" Text="No se encontró un servicio de Anexo Patrimonial registrado para años anteriores de este cliente. Los activos, pasivos y patrimonios declarados se gestionan como incorporaciones nuevas para el presente periodo." />
                </span>
            </div>
        </asp:Panel>

        <!-- BANNER DE CONTEXTO DEL AÑO ANTERIOR -->
        <div id="divReferencia" runat="server" class="patrimonial-reference-box" style="display: none;">
            <div>
                <strong>Año Anterior de Referencia:</strong> <asp:Label ID="lblAnioAnteriorTexto" runat="server" Text="2024" />
                <div style="font-size: 0.82rem; margin-top: 2px;">
                    <asp:Label ID="lblDetalleReferencia" runat="server" Text="Contrastando bienes registrados contra el periodo fiscal previo." />
                </div>
            </div>
            <div>
                <asp:Label ID="lblBadgeReferencia" runat="server" CssClass="badge-status badge-continuacion" Text="Declaración encontrada" />
            </div>
        </div>

        <!-- 1. DINERO EN EFECTIVO E INVERSIONES FINANCIERAS (CATEGORÍA A) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M2 7h20M2 17h20M5 12h14"/><rect x="2" y="4" width="20" height="16" rx="2"/></svg>
                    </span>
                    1. Dinero en Efectivo e Inversiones Financieras (Categoría A)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoDinero" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarDinero" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarDinero_Click" />
                    <asp:Button ID="btnConfirmarDinero" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarDinero_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptDinero" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Institución / Depositario</th>
                                    <th>Descripción / Tipo</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderDinAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderDinAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Dinero e Inversiones:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotDinAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotDinAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotDinVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinDinero" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registra dinero en efectivo ni inversiones financieras en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 2. DERECHOS REPRESENTATIVOS DE CAPITAL (CATEGORÍA B) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><rect x="2" y="7" width="20" height="14" rx="2"/><path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16"/></svg>
                    </span>
                    2. Derechos Representativos de Capital (Categoría B)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoCapital" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarCapital" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarCapital_Click" />
                    <asp:Button ID="btnConfirmarCapital" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarCapital_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptCapital" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Sociedad / Entidad</th>
                                    <th>Tipo Inversión / Participación</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderCapAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderCapAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Capital y Participaciones:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotCapAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotCapAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotCapVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinCapital" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran derechos representativos de capital en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 3. CUENTAS Y DOCUMENTOS POR COBRAR (CATEGORÍA C) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="12" y1="18" x2="12" y2="12"/><line x1="9" y1="15" x2="15" y2="15"/></svg>
                    </span>
                    3. Cuentas y Documentos por Cobrar (Categoría C)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoCobrar" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarCobrar" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarCobrar_Click" />
                    <asp:Button ID="btnConfirmarCobrar" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarCobrar_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptCobrar" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Deudor / Identificación</th>
                                    <th>Tipo Deudor / Descripción</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderCobAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderCobAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Cuentas por Cobrar:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotCobAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotCobAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotCobVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinCobrar" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran cuentas ni documentos por cobrar en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 4. BIENES MUEBLES (CATEGORÍA D) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z"/><polyline points="3.27 6.96 12 12.01 20.73 6.96"/><line x1="12" y1="22.08" x2="12" y2="12"/></svg>
                    </span>
                    4. Bienes Muebles y Construcciones en Curso (Categoría D)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoMuebles" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarMuebles" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarMuebles_Click" />
                    <asp:Button ID="btnConfirmarMuebles" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarMuebles_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptMuebles" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Tipo de Bien</th>
                                    <th>Descripción</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderMueAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderMueAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Bienes Muebles:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotMueAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotMueAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotMueVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinMuebles" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran bienes muebles en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 5. VEHÍCULOS (CATEGORÍA E) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M5 17h14M5 17a2 2 0 0 1-2-2V9a2 2 0 0 1 2-2h1.5L8 4h8l1.5 3H19a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2M5 17a2 2 0 1 0 4 0 2 2 0 0 0-4 0zm10 0a2 2 0 1 0 4 0 2 2 0 0 0-4 0z"/></svg>
                    </span>
                    5. Vehículos Motorizados, Naves y Aeronaves (Categoría E)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoVehiculos" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarVehiculos" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarVehiculos_Click" />
                    <asp:Button ID="btnConfirmarVehiculos" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarVehiculos_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptVehiculos" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Registro / Placa</th>
                                    <th>Descripción / Tipo</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderVehAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderVehAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Vehículos:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotVehAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotVehAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotVehVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinVehiculos" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran vehículos en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 6. DERECHOS (CATEGORÍA F) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><circle cx="12" cy="8" r="7"/><polyline points="8.21 13.89 7 23 12 20 17 23 15.79 13.88"/></svg>
                    </span>
                    6. Derechos (Categoría F)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoDerechos" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarDerechos" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarDerechos_Click" />
                    <asp:Button ID="btnConfirmarDerechos" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarDerechos_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptDerechos" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Tipo de Derecho</th>
                                    <th>Descripción / Detalle</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderDerAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderDerAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Derechos:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotDerAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotDerAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotDerVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinDerechos" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran derechos en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 7. BIENES INMUEBLES (CATEGORÍA G) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M3 21h18M3 9l9-7 9 7v12H3V9z"/><path d="M9 21V12h6v9"/></svg>
                    </span>
                    7. Bienes Inmuebles (Categoría G)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoInmuebles" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarInmuebles" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarInmuebles_Click" />
                    <asp:Button ID="btnConfirmarInmuebles" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarInmuebles_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptInmuebles" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Clave Catastral / ID</th>
                                    <th>Descripción / Tipo</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderInmAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderInmAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Inmuebles:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotInmAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotInmAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotInmVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinInmuebles" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran bienes inmuebles en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 8. OTROS ACTIVOS (CATEGORÍA H) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><polygon points="12 2 2 7 12 12 22 7 12 2"/><polyline points="2 17 12 22 22 17"/><polyline points="2 12 12 17 22 12"/></svg>
                    </span>
                    8. Otros Activos (Categoría H)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoOtrosActivos" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarOtrosActivos" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarOtrosActivos_Click" />
                    <asp:Button ID="btnConfirmarOtrosActivos" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarOtrosActivos_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptOtrosActivos" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Descripción del Activo</th>
                                    <th>Detalle / Especificación</th>
                                    <th>Ubicación</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderOtrAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderOtrAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Otros Activos:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotOtrAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotOtrAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotOtrVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinOtrosActivos" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran otros activos en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 9. DEUDAS Y PASIVOS (CATEGORÍA I) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><rect x="1" y="4" width="22" height="16" rx="2" ry="2"/><line x1="1" y1="10" x2="23" y2="10"/></svg>
                    </span>
                    9. Deudas y Pasivos (Categoría I)
                </h2>
                <div style="display: flex; align-items: center; gap: 10px;">
                    <asp:Label ID="lblEstadoPasivos" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
                    <asp:Button ID="btnGuardarPasivos" runat="server" Text="Guardar Valores" CssClass="btn-action-secondary" OnClick="btnGuardarPasivos_Click" />
                    <asp:Button ID="btnConfirmarPasivos" runat="server" Text="Confirmar Valoración" CssClass="btn-action-primary" OnClick="btnConfirmarPasivos_Click" />
                </div>
            </div>
            <div class="patrimonial-card-body">
                <asp:Repeater ID="rptPasivos" runat="server">
                    <HeaderTemplate>
                        <table class="patrimonial-table">
                            <thead>
                                <tr>
                                    <th>Acreedor / Identificación</th>
                                    <th>Tipo Acreedor / Obligación</th>
                                    <th>Domicilio / País</th>
                                    <th>Novedades</th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderPasAnt" runat="server" Text="Valor Año Ant." /></th>
                                    <th style="text-align: right;"><asp:Literal ID="litHeaderPasAct" runat="server" Text="Valor Año Act." /></th>
                                    <th style="text-align: right;">Variación ($ / %)</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td><strong><%# Eval("Identificador") %></strong></td>
                            <td><%# Eval("Descripcion") %></td>
                            <td><%# Eval("Ubicacion") %></td>
                            <td>
                                <span class='badge-status <%# ObtenerClaseBadge(Eval("EstadoComparativo").ToString()) %>'>
                                    <%# Eval("EstadoComparativo") %>
                                </span>
                            </td>
                            <td style="text-align: right;"><%# FormatoMoneda(Eval("ValorAnterior")) %></td>
                            <td style="text-align: right;" class="cell-editable-val">
                                <asp:HiddenField ID="hfUid" runat="server" Value='<%# Eval("Uid") %>' />
                                <asp:HiddenField ID="hfValAnt" runat="server" Value='<%# Eval("ValorAnterior") %>' />
                                <div class="pat-edit-val-wrap">
                                    <span class="pat-currency-prefix">$</span>
                                    <asp:TextBox ID="txtValorAct" runat="server"
                                        Text='<%# FormatearValorParaEdicion(Eval("ValorActual")) %>'
                                        CssClass="pat-input-valor-act"
                                        oninput="recalcularFilaPatrimonial(this)"
                                        onfocus="this.select();"
                                        autocomplete="off" />
                                </div>
                            </td>
                            <td style="text-align: right;" class='cell-variacion <%# ObtenerClaseVariacion((decimal)Eval("VariacionMonto")) %>'>
                                <%# FormatoVariacion(Eval("VariacionMonto"), Eval("VariacionPorcentaje")) %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                            <tfoot>
                                <tr>
                                    <td colspan="4" style="text-align: right;">Totales Deudas y Pasivos:</td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotPasAnt" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotPasAct" runat="server" /></td>
                                    <td style="text-align: right;"><asp:Label ID="lblTotPasVar" runat="server" /></td>
                                </tr>
                            </tfoot>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:Panel ID="pnlSinPasivos" runat="server" Visible="false" style="padding: 16px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px;">
                    No se registran deudas ni pasivos en la declaración patrimonial actual ni anterior.
                </asp:Panel>
            </div>
        </div>

        <!-- 10. VARIACIÓN PATRIMONIAL (AÑO ACTUAL VS. AÑO ANTERIOR) -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M3 3v18h18"/><path d="m19 9-5 5-4-4-3 3"/></svg>
                    </span>
                    10. Variación Patrimonial (Año Actual vs. Año Anterior)
                </h2>
                <asp:Label ID="lblEstadoVariacion" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
            </div>
            <div class="patrimonial-card-body">
                <p style="font-size: 0.88rem; color: #607285; margin-bottom: 16px;">
                    Comparación automática de la masa patrimonial declarada para determinar variaciones y requerimientos de justificación conforme al DPT/DIMM del SRI.
                </p>

                <!-- GRID DE MÉTRICAS -->
                <div class="pat-metric-grid">
                    <div class="pat-metric-card pat-metric-card--actual">
                        <span class="pat-metric-label">Patrimonio Actual</span>
                        <strong class="pat-metric-val">
                            <asp:Label ID="lblVarPatActual" runat="server" Text="$ 0.00" />
                        </strong>
                        <span class="pat-metric-hint">Activos menos pasivos del periodo</span>
                    </div>

                    <div class="pat-metric-card pat-metric-card--anterior">
                        <span class="pat-metric-label">Patrimonio Año Anterior</span>
                        <strong class="pat-metric-val">
                            <asp:Label ID="lblVarPatAnterior" runat="server" Text="$ 0.00" />
                        </strong>
                        <span class="pat-metric-hint">Declaración del periodo anterior</span>
                    </div>

                    <div class="pat-metric-card pat-metric-card--crecimiento">
                        <span class="pat-metric-label" style="color: #16a34a;">Crecimiento Patrimonial</span>
                        <strong class="pat-metric-val" style="color: #16a34a;">
                            <asp:Label ID="lblVarPatCrecimiento" runat="server" Text="$ 0.00" />
                        </strong>
                        <span class="pat-metric-hint" style="color: #16a34a;">Incremento patrimonial neto</span>
                    </div>

                    <div class="pat-metric-card pat-metric-card--decrecimiento">
                        <span class="pat-metric-label" style="color: #dc2626;">Decrecimiento Patrimonial</span>
                        <strong class="pat-metric-val" style="color: #dc2626;">
                            <asp:Label ID="lblVarPatDecrecimiento" runat="server" Text="$ 0.00" />
                        </strong>
                        <span class="pat-metric-hint" style="color: #dc2626;">Disminución patrimonial neta</span>
                    </div>
                </div>

                <!-- PANEL JUSTIFICACIÓN SI EXISTE CRECIMIENTO -->
                <asp:Panel ID="pnlJustificacionCrecimiento" runat="server" Visible="false" style="background-color: #fff9ed; border: 1px solid #fbd38d; border-left: 4px solid #b46f14; border-radius: 6px; padding: 16px; margin-top: 14px;">
                    <div style="font-weight: 700; color: #8a4805; font-size: 0.95rem; margin-bottom: 4px; display: flex; align-items: center; gap: 7px;">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#b46f14" stroke-width="2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg>
                        Justificación Requerida por Crecimiento Patrimonial (SRI DIMM)
                    </div>
                    <p style="font-size: 0.84rem; color: #6a3604; margin-bottom: 12px; line-height: 1.45;">
                        Se ha detectado un incremento patrimonial respecto al ejercicio anterior. Conforme a las normativas del DPT / DIMM del SRI, seleccione el motivo que sustenta la variación para habilitar la confirmación del análisis.
                    </p>
                    <div class="row g-2 align-items-center">
                        <div class="col-lg-8 col-md-7 col-12">
                            <label class="form-label fw-semibold text-dark mb-1" style="font-size: 0.82rem;">
                                Motivo de justificación oficial: <span class="text-danger">*</span>
                            </label>
                            <asp:DropDownList ID="ddlJustificacionVariacion" runat="server" CssClass="form-select form-select-sm" style="font-size: 0.88rem; height: 38px; border: 1px solid #cbd5e1; background-color: #ffffff; color: #111c2c; width: 100%;">
                                <asp:ListItem Value="" Text="-- Seleccione motivo de justificación (SRI) --" />
                                <asp:ListItem Value="1" Text="1. Herencia, legado o donación" />
                                <asp:ListItem Value="2" Text="2. Rifa, lotería o similares" />
                                <asp:ListItem Value="3" Text="3. Ingresos exentos / no gravados" />
                                <asp:ListItem Value="4" Text="4. Variación por avalúo / ajuste contable" />
                                <asp:ListItem Value="5" Text="5. Otros motivos justificados" />
                            </asp:DropDownList>
                        </div>
                        <div class="col-lg-4 col-md-5 col-12">
                            <label class="form-label d-none d-md-block mb-1" style="font-size: 0.82rem; visibility: hidden;">Acción</label>
                            <asp:Button ID="btnGuardarJustificacion" runat="server" Text="Guardar Justificación" CssClass="btn-action-primary w-100" style="height: 38px; justify-content: center;" OnClick="btnGuardarJustificacion_Click" />
                        </div>
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlSinJustificacionRequerida" runat="server" Visible="false" style="background: #f8fafc; border: 1px solid #d8e2eb; border-left: 4px solid #1f7a4d; border-radius: 6px; padding: 12px 16px; margin-top: 14px; color: #475569; font-size: 0.86rem; display: flex; align-items: center; gap: 10px;">
                    <div style="color: #1f7a4d; flex-shrink: 0;">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/><polyline points="22 4 12 14.01 9 11.01"/></svg>
                    </div>
                    <div>
                        <strong>Sin requerimiento de justificación:</strong> El patrimonio actual no experimenta incremento patrimonial no justificado frente al periodo previo.
                    </div>
                </asp:Panel>
            </div>
        </div>

        <!-- 11. RESUMEN Y CONFIRMACIÓN DEL ANÁLISIS -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header patrimonial-card-header--primary">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M9 5H7a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V7a2 2 0 0 0-2-2h-2"/><rect x="9" y="3" width="6" height="4" rx="2"/><path d="m9 14 2 2 4-4"/></svg>
                    </span>
                    11. Resumen y Confirmación del Análisis
                </h2>
                <asp:Label ID="lblResumenBadge" runat="server" CssClass="badge-pendiente" Text="Validación Incompleta" />
            </div>
            <div class="patrimonial-card-body">
                <table class="patrimonial-table" style="margin-bottom: 20px;">
                    <thead>
                        <tr>
                            <th>Categoría / Validación</th>
                            <th style="text-align: center;">Cantidad / Detalle</th>
                            <th style="text-align: right;">Total Valuación / Monto</th>
                            <th style="text-align: center;">Estado</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td><strong>1. Dinero e Inversiones (Cat. A)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantDin" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValDin" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstDin" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>2. Capital y Participaciones (Cat. B)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantCap" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValCap" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstCap" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>3. Cuentas por Cobrar (Cat. C)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantCob" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValCob" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstCob" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>4. Bienes Muebles (Cat. D)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantMue" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValMue" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstMue" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>5. Vehículos Motorizados (Cat. E)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantVeh" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValVeh" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstVeh" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>6. Derechos (Cat. F)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantDer" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValDer" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstDer" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>7. Bienes Inmuebles (Cat. G)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantInm" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValInm" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstInm" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>8. Otros Activos (Cat. H)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantOtr" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValOtr" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstOtr" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>9. Deudas y Pasivos (Cat. I)</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenCantPas" runat="server" Text="0" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValPas" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstPas" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                        <tr>
                            <td><strong>10. Variación Patrimonial</strong></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenDetVar" runat="server" Text="-" /></td>
                            <td style="text-align: right;"><asp:Label ID="lblResumenValVar" runat="server" Text="$ 0.00" /></td>
                            <td style="text-align: center;"><asp:Label ID="lblResumenEstVar" runat="server" CssClass="badge-pendiente" Text="Pendiente" /></td>
                        </tr>
                    </tbody>
                </table>

                <div class="summary-box">
                    <div>
                        <div style="font-weight: 700; font-size: 0.94rem; color: #0b3247;">
                            <asp:Label ID="lblAnalisisEstadoTitulo" runat="server" Text="Estado del Análisis: Pendiente de Confirmación" />
                        </div>
                        <div style="font-size: 0.84rem; color: #607285; margin-top: 3px;">
                            <asp:Label ID="lblAnalisisEstadoDetalle" runat="server" Text="El botón de confirmación se habilitará automáticamente al validar las categorías requeridas y la justificación si aplica." />
                        </div>
                    </div>
                    <div style="display: flex; gap: 10px; align-items: center;">
                        <asp:Button ID="btnConfirmarTodoVacio" runat="server" Text="Confirmar Categorías Vacías" CssClass="btn-action-secondary" style="padding: 9px 16px; font-size: 0.88rem;" OnClick="btnConfirmarTodoVacio_Click" />
                        <asp:Button ID="btnConfirmarAnalisis" runat="server" Text="Confirmar Análisis" CssClass="btn-action-primary" style="padding: 9px 22px; font-size: 0.92rem;" Enabled="false" OnClick="btnConfirmarAnalisis_Click" />
                    </div>
                </div>
            </div>
        </div>

        <!-- 12. GENERACIÓN DEL ARCHIVO ZIP -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header patrimonial-card-header--success">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>
                    </span>
                    12. Generación del Archivo Oficial para Entrega (.zip)
                </h2>
                <asp:Label ID="lblArchivoBadge" runat="server" CssClass="badge-pendiente" Text="Pendiente" />
            </div>
            <div class="patrimonial-card-body">
                <div class="summary-box" style="background: #f0fdf4; border-color: #bbf7d0;">
                    <div>
                        <div style="font-weight: 700; color: #14532d; font-size: 0.93rem;">
                            Paquete comprimido oficial: <asp:Label ID="lblNombreArchivoZip" runat="server" Text="[CLIENTE].zip" />
                        </div>
                        <div style="font-size: 0.84rem; color: #166534; margin-top: 3px;">
                            Contiene el archivo <strong><asp:Label ID="lblNombreArchivoXml" runat="server" Text="[CLIENTE].xml" /></strong> estructurado bajo el estándar oficial &lt;decPat&gt; del SRI.
                        </div>
                    </div>
                    <div>
                        <asp:Button ID="btnDescargarZip" runat="server" Text="Descargar Archivo ZIP" CssClass="btn-action-success" Enabled="false" OnClick="btnDescargarZip_Click" OnClientClick="setTimeout(function () { if (window.AppGlobalLoader) { window.AppGlobalLoader.hide(); } }, 2500);" />
                    </div>
                </div>
            </div>
        </div>

        <!-- 13. FINALIZACIÓN DEL SERVICIO -->
        <div class="patrimonial-card">
            <div class="patrimonial-card-header patrimonial-card-header--slate">
                <h2 class="patrimonial-card-title">
                    <span class="patrimonial-icon-badge">
                        <svg viewBox="0 0 24 24"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/><path d="m9 12 2 2 4-4"/></svg>
                    </span>
                    13. Finalización del Servicio
                </h2>
                <asp:Label ID="lblFinalizadoBadge" runat="server" CssClass="badge-pendiente" Text="No Finalizado" />
            </div>
            <div class="patrimonial-card-body">
                <div style="display: flex; align-items: center; justify-content: space-between; gap: 16px; flex-wrap: wrap;">
                    <div>
                        <div style="font-weight: 700; color: #1e293b;">
                            Cierre y marcado como Finalizado
                        </div>
                        <div style="font-size: 0.84rem; color: #64748b; margin-top: 2px;">
                            Solo se permite finalizar una vez confirmado el análisis y generado el archivo ZIP.
                        </div>
                    </div>
                    <div>
                        <asp:Button ID="btnFinalizarServicio" runat="server" Text="Finalizar Servicio de Anexo Patrimonial" CssClass="btn-action-success" Enabled="false" OnClick="btnFinalizarServicio_Click" OnClientClick="return confirm('¿Está seguro de finalizar este Anexo Patrimonial? Esta acción registrará el cierre en el flujo de gestión.');" />
                    </div>
                </div>
            </div>
        </div>

    </div>

    <script type="text/javascript">
        function recalcularFilaPatrimonial(inputElem) {
            if (!inputElem) return;
            var row = inputElem.closest('tr');
            if (!row) return;

            var hfAnt = row.querySelector("input[id*='hfValAnt']");
            var valAnt = hfAnt ? parseFloat(hfAnt.value.replace(/,/g, '')) || 0 : 0;

            var rawAct = inputElem.value.replace(/[^0-9.-]/g, '');
            var valAct = parseFloat(rawAct) || 0;
            if (valAct < 0) valAct = 0;

            var varMonto = valAct - valAnt;
            var varPct = valAnt > 0 ? ((varMonto / valAnt) * 100) : (valAct > 0 ? 100 : 0);

            var cellVar = row.querySelector('.cell-variacion');
            if (cellVar) {
                cellVar.classList.remove('variacion-positiva', 'variacion-negativa', 'variacion-neutra');
                if (varMonto > 0) {
                    cellVar.classList.add('variacion-positiva');
                } else if (varMonto < 0) {
                    cellVar.classList.add('variacion-negativa');
                } else {
                    cellVar.classList.add('variacion-neutra');
                }

                var signo = varMonto > 0 ? '+' : (varMonto < 0 ? '-' : '');
                var absMonto = Math.abs(varMonto).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
                var pctSigno = varPct > 0 ? '+' : (varPct < 0 ? '' : '');
                var pctStr = pctSigno + varPct.toFixed(2) + '%';
                cellVar.innerText = signo + '$ ' + absMonto + ' (' + pctStr + ')';
            }

            var table = row.closest('table');
            if (table) {
                var rows = table.querySelectorAll('tbody tr');
                var totAct = 0;
                rows.forEach(function (r) {
                    var input = r.querySelector('.pat-input-valor-act');
                    if (input) {
                        var v = parseFloat(input.value.replace(/[^0-9.-]/g, '')) || 0;
                        totAct += v;
                    }
                });

                var tfoot = table.querySelector('tfoot');
                if (tfoot) {
                    var spans = tfoot.querySelectorAll('span');
                    if (spans.length >= 2) {
                        spans[1].innerText = '$ ' + totAct.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
                    }
                }
            }
        }

        // Descarga de archivos por iframe sin congelar la pantalla ni bloquear el loader
        function descargarArchivoEnIframe(url) {
            if (window.AppGlobalLoader) {
                window.AppGlobalLoader.hide();
            }
            var iframe = document.getElementById('iframeDescargaPatrimonial');
            if (!iframe) {
                iframe = document.createElement('iframe');
                iframe.id = 'iframeDescargaPatrimonial';
                iframe.style.display = 'none';
                document.body.appendChild(iframe);
            }
            iframe.src = url;
            setTimeout(function () {
                if (window.AppGlobalLoader) {
                    window.AppGlobalLoader.hide();
                }
            }, 500);
            setTimeout(function () {
                if (window.AppGlobalLoader) {
                    window.AppGlobalLoader.hide();
                }
            }, 1500);
        }

        // Persistencia de posición de scroll en postbacks (evita subir al tope al confirmar o guardar)
        (function () {
            var scrollKey = 'crm_patrimonial_scroll_' + (window.location.search || '');

            function guardarPosicionScroll() {
                var scrollY = window.pageYOffset || document.documentElement.scrollTop || document.body.scrollTop || 0;
                var mainEl = document.querySelector('.app-content') || document.querySelector('.app-main-panel');
                var containerY = mainEl ? mainEl.scrollTop : 0;
                sessionStorage.setItem(scrollKey, JSON.stringify({ y: scrollY, cy: containerY }));
            }

            window.addEventListener('beforeunload', guardarPosicionScroll);
            document.addEventListener('submit', guardarPosicionScroll, true);

            function restaurarPosicionScroll() {
                var raw = sessionStorage.getItem(scrollKey);
                if (!raw) return;
                sessionStorage.removeItem(scrollKey);
                try {
                    var data = JSON.parse(raw);
                    var y = data.y || 0;
                    var cy = data.cy || 0;
                    if (y > 0 || cy > 0) {
                        var aplicar = function () {
                            if (y > 0) {
                                window.scrollTo(0, y);
                                document.documentElement.scrollTop = y;
                                document.body.scrollTop = y;
                            }
                            if (cy > 0) {
                                var mainEl = document.querySelector('.app-content') || document.querySelector('.app-main-panel');
                                if (mainEl) mainEl.scrollTop = cy;
                            }
                        };
                        aplicar();
                        setTimeout(aplicar, 25);
                        setTimeout(aplicar, 100);
                        setTimeout(aplicar, 250);
                    }
                } catch (e) { }
            }

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', restaurarPosicionScroll);
            } else {
                restaurarPosicionScroll();
            }
        })();
    </script>
</asp:Content>
