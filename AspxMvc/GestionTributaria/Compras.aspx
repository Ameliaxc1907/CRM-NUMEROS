<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Compras.aspx.cs" Inherits="AspxMvc.GestionTributaria.Compras" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="utf-8" />
    <title>Información de compras | Declaración de IVA</title>
    <meta name="description" content="" />
    <meta name="viewport" content="width=device-width" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }
        .cimp-backdrop { display: none; position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); z-index: 10050; align-items: center; justify-content: center; padding: 18px; }
        .cimp-backdrop.open { display: flex; }
        .cimp-modal { background: #ffffff; border-radius: 12px; width: 100%; max-width: 1120px; max-height: 90vh; display: flex; flex-direction: column; box-shadow: 0 24px 48px rgba(15, 23, 42, 0.25); overflow: hidden; font-family: 'Inter', 'Segoe UI', sans-serif; color: #0f172a; }
        .cimp-head { display: flex; align-items: center; justify-content: space-between; padding: 16px 22px; border-bottom: 1px solid #e2e8f0; background: #f8fafc; }
        .cimp-head h4 { margin: 0; font-size: 1.05rem; font-weight: 700; color: #0f172a; }
        .cimp-head p { margin: 3px 0 0; font-size: 0.8rem; color: #64748b; }
        .cimp-close { background: none; border: 1px solid #cbd5e1; border-radius: 6px; width: 32px; height: 32px; font-size: 18px; color: #475569; cursor: pointer; line-height: 1; }
        .cimp-body { padding: 18px 22px; overflow-y: auto; flex: 1; }
        .cimp-drop { border: 2px dashed #cbd5e1; border-radius: 10px; padding: 18px; text-align: center; background: #f8fafc; margin-bottom: 14px; }
        .cimp-drop.drag { border-color: #2563eb; background: #eff6ff; }
        .cimp-drop-actions { display: flex; flex-wrap: wrap; gap: 10px; align-items: center; justify-content: center; margin-top: 10px; }
        .cimp-btn { border: none; border-radius: 6px; padding: 8px 16px; font-weight: 600; font-size: 0.85rem; cursor: pointer; }
        .cimp-btn:disabled { opacity: 0.55; cursor: not-allowed; }
        .cimp-btn-primary { background: #2563eb; color: #fff; }
        .cimp-btn-success { background: #059669; color: #fff; }
        .cimp-btn-secondary { background: #e2e8f0; color: #1e293b; }
        .cimp-summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(125px, 1fr)); gap: 10px; margin-bottom: 14px; }
        .cimp-kpi { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 10px 12px; }
        .cimp-kpi-label { font-size: 0.72rem; color: #64748b; text-transform: uppercase; font-weight: 600; }
        .cimp-kpi-val { font-size: 1.25rem; font-weight: 800; color: #0f172a; margin-top: 2px; }
        .cimp-table-wrap { border: 1px solid #e2e8f0; border-radius: 8px; overflow: auto; max-height: 360px; }
        .cimp-table { width: 100%; border-collapse: collapse; font-size: 0.78rem; min-width: 920px; }
        .cimp-table th { position: sticky; top: 0; background: #f1f5f9; color: #334155; font-weight: 700; text-align: left; padding: 8px 10px; border-bottom: 1px solid #cbd5e1; white-space: nowrap; }
        .cimp-table td { padding: 7px 10px; border-bottom: 1px solid #f1f5f9; vertical-align: top; }
        .cimp-badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-weight: 700; font-size: 0.68rem; white-space: nowrap; }
        .cimp-b-ok { background: #dcfce7; color: #166534; }
        .cimp-b-pend { background: #dbeafe; color: #1e40af; }
        .cimp-b-dup { background: #fef3c7; color: #92400e; }
        .cimp-b-err { background: #fee2e2; color: #991b1b; }
        .cimp-foot { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 14px 22px; border-top: 1px solid #e2e8f0; background: #f8fafc; }
    </style>
  <%--  <link href="../Content/tailwind.generated.css?v=20260601" rel="stylesheet" />--%>

    <style>
        .header-minimalist {
            background-color: #ffffff;
            padding: 20px 10px;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            width: 100%;
            max-width: 1200px;
            display: flex;
            justify-content: center;
            align-items: center;
            box-sizing: border-box;
            margin-bottom: 30px;
            margin: 0 auto;
        }

        .header-content {
            text-align: center;
        }

        .header-subtitle {
            display: block;
            color: #64748b;
            font-size: 0.85rem;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: 0.1em;
            margin-bottom: 4px;
        }

        .main-title {
            color: #0f172a;
            font-family: 'Inter', 'Segoe UI', sans-serif;
            font-weight: 800;
            font-size: 2.2rem;
            margin: 0;
            letter-spacing: -0.02em;
        }

        .status-badge {
            display: inline-block;
            padding: 4px 12px;
            border-radius: 9999px;
            background-color: #f1f5f9;
            color: #475569;
            font-size: 0.75rem;
            font-weight: 500;
            border: 1px solid #e2e8f0;
        }
    </style>
    <style>
        .main-container-modern {
            width: 100%;
            max-width: 1200px;
            margin: 0 auto;
            padding: 20px;
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 5px 15px rgba(0,0,0,0.05);
        }

        .row-grid {
            display: grid;
            grid-template-columns: 1fr 350px;
        }

        .row-flex {
            display: flex;
            gap: 15px;
            margin-bottom: 15px;
        }

        .form-group {
            flex: 1;
            min-width: 200px;
        }

        .label-modern {
            display: block;
            font-weight: 600;
            color: #475569;
            font-size: 0.85rem;
            margin-bottom: 6px;
        }

        .input-modern {
            width: 100%;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 8px;
            color: #1e293b;
        }

        .section-divider {
            border-bottom: 1px solid #e2e8f0;
            margin: 25px 0;
        }

            .section-divider span {
                background: #fff;
                color: #64748b;
                font-weight: 700;
                font-size: 0.8rem;
            }

        .btn-modern-action {
            background: #f1f5f9;
            padding: 10px 20px;
            border-radius: 8px;
            color: #475569;
            font-weight: 600;
            display: inline-block;
        }

            .btn-modern-action:hover {
                background: #e2e8f0;
            }

        .text-help {
            font-size: 0.75rem;
            color: #94a3b8;
        }

        @media (max-width: 992px) {
            .row-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .main-card-service {
            background: #ffffff;
            border-radius: 15px;
            box-shadow: 0 10px 25px rgba(0,0,0,0.05);
            overflow: hidden;
        }

        .section-header-modern {
            background: #1e293b;
            color: #ffffff;
            padding: 15px 20px;
        }

            .section-header-modern h3 {
                margin: 0;
                font-size: 1.15rem;
                font-weight: 700;
                color: #ffffff;
                text-transform: uppercase;
            }

        .service-grid-layout {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 20px;
        }

        .input-modern-full {
            width: 100%;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 8px 12px;
        }

        .price-summary-card {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 15px;
        }

        .price-row {
            display: flex;
            justify-content: space-between;
            margin-bottom: 8px;
        }

        .total-row {
            border-top: 2px solid #e2e8f0;
            padding-top: 10px;
            margin-top: 10px;
        }

        .total-amount {
            font-size: 1.4rem;
            font-weight: 800;
            color: #2563eb;
        }

        .requirements-panel {
            background: #fff;
            border-radius: 8px;
            padding: 15px;
        }

        .req-title {
            font-weight: 700;
            font-size: 0.9rem;
            color: #334155;
        }

        .flex-row-wrap {
            display: flex;
            flex-wrap: wrap;
            gap: 15px;
        }

        .input-modern-small {
            width: 80px;
            border-radius: 4px;
        }

        .input-modern-mid {
            width: 140px;
            border-radius: 4px;
        }

        .input-price {
            font-family: monospace;
            text-align: right;
            border-radius: 6px;
        }

        .textarea-style {
            width: 100%;
            border-radius: 8px;
        }

        @media (max-width: 768px) {
            .service-grid-layout {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .summary-container-modern {
            background: #ffffff;
            border-radius: 15px;
            padding: 25px;
        }

        .section-divider-center {
            border-bottom: 1px solid #e2e8f0;
            margin: 25px 0;
        }

            .section-divider-center span {
                background: #fff;
                color: #64748b;
                font-weight: 700;
                font-size: 0.8rem;
            }

        .grids-layout {
            display: grid;
            grid-template-columns: 1fr;
            gap: 20px;
        }

        .grid-box {
            width: 100%;
            margin-bottom: 20px;
            overflow-x: auto;
        }

        .modern-radgrid {
            border: none !important;
            box-shadow: 0 4px 12px rgba(0,0,0,0.05);
            border-radius: 8px;
        }

        .tw-erp-grid-wrap,
        .modern-grid-wrapper {
            width: 100%;
            max-width: 100%;
            overflow-x: auto;
        }

        .actions-footer {
            display: flex;
            justify-content: flex-end;
            gap: 12px;
            margin-top: 25px;
        }

        .btn-modern {
            padding: 10px 24px;
            border-radius: 6px;
            font-weight: 600;
            cursor: pointer;
        }

        .btn-primary {
            background: #2563eb;
            color: #fff;
        }

        .btn-wait {
            background: #f59e0b;
            color: #fff;
        }

        .btn-flow {
            background: #e8f2ff;
            color: #1e527a;
        }

        .btn-update {
            background: #6366f1;
            color: #fff;
        }

        .btn-cancel {
            background: #94a3b8;
            color: #fff;
        }

        .btn-modern:hover {
            box-shadow: 0 4px 8px rgba(0,0,0,0.15);
        }

        .grid-select {
            border: 1px solid #cbd5e1;
            border-radius: 4px;
            padding: 4px 8px;
        }

        /* Estilos globales para inputs en modo edicion de Telerik (GridBoundColumn/GridTemplateColumn) */
        .modern-radgrid .rgEditRow > td > input[type="text"],
        .modern-radgrid .rgEditRow > td > span > input[type="text"],
        .modern-radgrid .rgEditRow > td > div > input[type="text"] {
            border: 1px solid #e2e8f0 !important;
            border-radius: 4px !important;
            padding: 4px 6px !important;
            font-size: 12px !important;
            color: #1e293b !important;
            width: calc(100% - 8px);
            box-sizing: border-box;
            background-color: #fff;
            box-shadow: inset 0 1px 2px rgba(0,0,0,0.05);
            transition: border-color 0.15s ease-in-out;
        }

            .modern-radgrid .rgEditRow > td > input[type="text"]:focus {
                border-color: #3b82f6 !important;
                outline: none !important;
            }
    </style>
    <style>
        .window-content-wrapper {
            padding: 15px;
        }

        .modal-footer-actions {
            display: flex;
            justify-content: flex-end;
            gap: 10px;
            margin-top: 15px;
        }

        .grid-textarea-light {
            width: 100%;
            border: 1px solid #e2e8f0;
            border-radius: 4px;
        }

        .checkbox-wrapper {
            display: flex;
            align-items: center;
            gap: 8px;
        }

        .select-link {
            color: #2563eb;
            text-decoration: underline;
            cursor: pointer;
        }

        .id-label-hidden {
            display: none;
        }
    </style>
    <script type="text/javascript">
        function onRequestStart(sender, args) {
            var target = args.get_eventTarget();
            var arg = args.get_eventArgument();
            if ((target != null && target.indexOf("Export") >= 0) || (arg != null && arg.indexOf("Export") >= 0)) {
                args.set_enableAjax(false);
            }
        }
    </script>
    <link rel="stylesheet" href="../Content/flujo-analisis.css?v=20260820-3" />
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>


<body class="flow-embedded-page flow-purchases-page">
    <div style="font-family: Calibri">
        <form id="form1" runat="server">
        <div class="flow-stage-header">
            <span class="flow-stage-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M6 7h12l1 13H5L6 7Z"/><path d="M9 9V5a3 3 0 0 1 6 0v4"/></svg></span>
            <div class="flow-stage-copy">
                <h1>Información de compras</h1>
                <p>Centralice compras, notas de crédito y documentos recibidos desde el SRI.</p>
            </div>
            <span class="flow-stage-badge">Declaración de IVA</span>
        </div>
            <telerik:RadScriptManager ID="RadScriptManager1" runat="server" AsyncPostBackTimeout="3600">
                <Scripts>
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
                </Scripts>
            </telerik:RadScriptManager>
            <div style="width: 100%">
                <div class="header-minimalist" style="display: none">
                    <div class="header-content">
                        <span class="header-subtitle">Cliente:
                        <asp:Label ID="lblNombre" runat="server"></asp:Label>
                            <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblIdMovimiento" runat="server" Style="display:none;" Text="0"></asp:Label>
                        </span>

                        <h2 class="main-title">Registro de Compras</h2>

                        <div style="margin-top: 15px; display: flex; justify-content: center; gap: 10px;">
                            <asp:ImageButton ID="ImageButton8" runat="server" ImageUrl="~/imagenes/retroceder.png"
                                OnClick="ImageButton8_Click" Width="32px" Visible="false" ToolTip="Anterior"
                                Style="transition: transform 0.2s;" onmouseover="this.style.transform='scale(1.1)'" onmouseout="this.style.transform='scale(1)'" />
                            <asp:ImageButton ID="ImageButton7" runat="server" ImageUrl="~/imagenes/avanzar.png"
                                OnClick="ImageButton1_Click" Width="32px" Visible="false" ToolTip="Siguiente"
                                Style="transition: transform 0.2s;" onmouseover="this.style.transform='scale(1.1)'" onmouseout="this.style.transform='scale(1)'" />
                        </div>

                        <div class="status-badge">Informacin General</div>
                    </div>
                </div>
                <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
                <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
                    <ClientEvents OnRequestStart="onRequestStart" />
                    <div class="col-md-12" style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 10px;">
                        <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="RadMultiPage2" SelectedIndex="0" CausesValidation="False" Skin="Windows7" Style="margin-bottom: 0;">
                            <Tabs>
                                <telerik:RadTab Text="COMPRAS" Width="200px" Selected="True"></telerik:RadTab>
                                <telerik:RadTab Text="NOTAS DE CREDITO" Width="200px"></telerik:RadTab>
                            </Tabs>
                        </telerik:RadTabStrip>
                    </div>
                    <telerik:RadMultiPage runat="server" ID="RadMultiPage2" CssClass="innerMultiPage" SelectedIndex="0">
                        <telerik:RadPageView runat="server" ID="AnulaciónReimpresión" Selected="true">
                            <div class="main-card-service" style="margin-bottom: 20px;">
                                <div class="section-header-modern" style="display: flex; justify-content: space-between; align-items: center; padding: 15px 20px;">
                                    <div style="display: flex; align-items: center; gap: 12px;">
                                        <span class="card-icon-modern" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M6 7h12l1 13H5L6 7Z"/><path d="M9 9V5a3 3 0 0 1 6 0v4"/></svg></span>
                                        <h3 style="margin: 0; color: white; font-weight: 600; font-size: 1.1rem; text-transform: uppercase; letter-spacing: 0.5px;">Compras registradas</h3>
                                    </div>
                                    <div style="display: flex; gap: 10px; align-items: center;">
                                                                        <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="exportarExcel(); return false;" class="flow-action-link" style="color: #1e527a; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/ms-excel.png" style="vertical-align: middle; margin-right: 5px;"/> Exportar a Excel</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="document.getElementById('fileUpload_Compras').click(); return false;" class="flow-action-link" style="color: #2563eb; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/import.png" style="vertical-align: middle; margin-right: 5px;"/> Importar Excel</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="abrirModalCompras('pdf'); return false;" class="flow-action-link" style="color: #0369a1; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer; white-space: nowrap;">&#128196; Importar PDF</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="abrirModalCompras('xml'); return false;" class="flow-action-link" style="color: #0f766e; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer; white-space: nowrap;">&#128230; Importar XML / ZIP</a>
                                </div>
                                <asp:Button ID="btnConsultarSRI" runat="server" Text="Consultar SRI" OnClick="btnConsultarSRI_Click" CssClass="btn-modern btn-primary" />
                                        <asp:Button ID="btnNuevo" runat="server" Text="Registrar compra" OnClick="btnNuevo_Click" CssClass="btn-modern btn-flow" />
                                    </div>
                                </div>
                                <asp:Panel ID="pnlFormularioNuevo" runat="server" Visible="false" Style="background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 20px;">
                                    <div style="background: #fff; border: 1px solid #cbd5e1; border-radius: 8px; padding: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                                        <div style="font-weight: 700; font-size: 0.95rem; color: #1e293b; margin-bottom: 15px; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">Datos de la Compra</div>

                                        <%-- Row 1: Tipo Fac, Serie/Nro, Fecha, RUC, Razon Social, Concepto --%>
                                        <div style="display: flex; flex-wrap: wrap; gap: 15px; margin-bottom: 15px;">
                                            <div class="form-group" style="margin-bottom: 0; width: 180px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tipo de Facturación</label>
                                                <asp:DropDownList ID="ddlTipoFac" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoFac_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                                <asp:Label ID="lblMensajeTipoAct" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 170px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Serie / No. Fac</label>
                                                <div style="display: flex; gap: 4px;">
                                                    <asp:TextBox ID="txtSerie" runat="server" CssClass="input-modern" Width="50px" MaxLength="6" placeholder="Serie"></asp:TextBox>
                                                    <asp:TextBox ID="txtNumFac" runat="server" CssClass="input-modern" Width="80px" MaxLength="9" placeholder="Número"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 140px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Fecha Emisión</label>
                                                <telerik:RadDatePicker ID="txtFechaEmi0" runat="server" RenderMode="Lightweight" Width="100%" AutoPostBack="True" OnSelectedDateChanged="txtFechaEmi0_SelectedDateChanged">
                                                    <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput></telerik:RadDatePicker>
                                                <asp:Label ID="lblValidaFecha" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 150px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Nº Identificación</label>
                                                <asp:TextBox ID="txtRuc" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnTextChanged="txtRuc_TextChanged" Width="90%"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Razón Social</label>
                                                <asp:TextBox ID="txtRazonSocial" runat="server" CssClass="input-modern-full" Width="90%"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Concepto</label>
                                                <asp:TextBox ID="txtConcepto" runat="server" CssClass="input-modern-full" Width="90%"></asp:TextBox>
                                                <asp:ListBox ID="lstConcepto" runat="server" Visible="False"></asp:ListBox>
                                            </div>
                                        </div>

                                        <%-- Row 2: Casilla, Tarifa, Base, IVA --%>
                                        <div style="display: flex; flex-wrap: wrap; gap: 15px; align-items: flex-end; margin-bottom: 15px;">
                                            <div class="form-group" style="margin-bottom: 0; width: 100px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Casilla</label>
                                                <asp:DropDownList ID="ddlCasilla" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlCasilla_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 90px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tarifa (%)</label>
                                                <asp:DropDownList ID="ddlTarifa" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTarifa_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 110px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Base ($)</label>
                                                <asp:TextBox ID="txtBase" runat="server" CssClass="input-price" AutoPostBack="True" OnTextChanged="txtBase_TextChanged" placeholder="0.00"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 110px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">IVA ($)</label>
                                                <asp:TextBox ID="txtIva" runat="server" CssClass="input-price" placeholder="0.00"></asp:TextBox>
                                            </div>
                                            <div style="margin-bottom: 0; margin-left: auto;">
                                                <asp:Label ID="lblCasilla" runat="server" CssClass="text-help" Style="display: block; font-style: italic; font-size: .75rem;"></asp:Label>
                                            </div>
                                        </div>

                                        <div style="display: flex; justify-content: flex-end; gap: 10px; border-top: 1px solid #f1f5f9; padding-top: 12px;">
                                            <asp:Button ID="btnOcultarFormulario" runat="server" Text="Cancelar" OnClick="btnOcultarFormulario_Click" Style="background: #64748b; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: .85rem; cursor: pointer;" />
                                            <asp:ImageButton ID="btnGrabarFac" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabarFac_Click" Width="30px" ToolTip="Grabar Factura" />
                                            <asp:ImageButton ID="ImageButton5" runat="server" ImageUrl="~/imagenes/subir.png" Width="40px" OnClick="ImageButton5_Click" ToolTip="Subir Archivos" />
                                            <telerik:RadButton ID="RadButton1" runat="server" Text="Verificar Facturas Faltantes" RenderMode="Lightweight" Skin="Silk" OnClick="RadButton1_Click">
                                                <ConfirmSettings ConfirmText="¿Está seguro de registrar facturas faltantes?" />
                                            </telerik:RadButton>
                                            <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                                            <asp:Label ID="lblIdIngreso" runat="server" Visible="False"></asp:Label>
                                        </div>
                                    </div>
                                </asp:Panel>
                                <div >
                                    <div class="flow-grid-heading">
                                        <div class="flow-grid-heading-main">
                                            <span class="flow-grid-heading-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M5 8h14l-1 11H6L5 8Z"/><path d="M9 8V6a3 3 0 0 1 6 0v2"/></svg></span>
                                            <div>
                                                <strong>Documentos recibidos</strong>
                                                <small>Revise comprador, concepto, casilla y valores tributarios.</small>
                                            </div>
                                        </div>
                                        <span class="flow-grid-hint">Seleccione una fila para editarla</span>
                                    </div>
                                    <div class="flow-grid-toolbar">
                                        <asp:CheckBox ID="chkSeleccionar" runat="server" AutoPostBack="true" OnCheckedChanged="chkSeleccionar_CheckedChanged" Text=" Seleccionar todos los registros" CssClass="label-modern" Style="margin-right: auto;" />
                                        <span class="label-modern" style="font-weight: bold; color: #475569;">Ordenar por:</span>
                                        <div style="display: flex; align-items: center; gap: 5px;">
                                            <asp:CheckBox ID="chkOrdenarRuc" runat="server" AutoPostBack="true" OnCheckedChanged="chkOrdenar_CheckedChanged" Text=" Id. Comprador" Checked="true" CssClass="label-modern" />
                                            <asp:DropDownList ID="ddlDirRuc" runat="server" AutoPostBack="true" OnSelectedIndexChanged="chkOrdenar_CheckedChanged" CssClass="grid-select" Style="padding: 2px 5px; font-size: 13px; height: auto;">
                                                <asp:ListItem Value="ASC">Ascendente</asp:ListItem>
                                                <asp:ListItem Value="DESC" Selected="True">Descendente</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>
                                        <div style="display: flex; align-items: center; gap: 5px;">
                                            <asp:CheckBox ID="chkOrdenarFecha" runat="server" AutoPostBack="true" OnCheckedChanged="chkOrdenar_CheckedChanged" Text=" Fecha" Checked="true" CssClass="label-modern" />
                                            <asp:DropDownList ID="ddlDirFecha" runat="server" AutoPostBack="true" OnSelectedIndexChanged="chkOrdenar_CheckedChanged" CssClass="grid-select" Style="padding: 2px 5px; font-size: 13px; height: auto;">
                                                <asp:ListItem Value="ASC" Selected="True">Ascendente</asp:ListItem>
                                                <asp:ListItem Value="DESC">Descendente</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <%--<asp:Panel ID="PanelScrollFactura" runat="server" ScrollBars="Auto" Height="450px" Width="100%">--%>
                                    <div style="padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; margin-bottom: 10px; display: flex; gap: 15px; align-items: flex-end;" data-filtros-auto="1">
    <div style="margin: 0; width: 180px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">No. Factura/Doc</label>
        <asp:TextBox ID="txtFiltroNum_Fac" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Razón Social</label>
        <asp:TextBox ID="txtFiltroRazon_Fac" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Concepto</label>
        <asp:TextBox ID="txtFiltroConcepto_Fac" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div>
        <asp:Button ID="btnBuscarFac" runat="server" Text="Buscar" style="background: #4B6D80; color: white; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnBuscarFac_Click"  data-consultar-auto="1" CausesValidation="false"/>
        <asp:Button ID="btnLimpiarFac" runat="server" Text="Limpiar" style="background: #cbd5e0; color: #2d3748; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnLimpiarFac_Click" />
    </div>
</div>
<telerik:RadGrid ID="rdgFactura" runat="server" OnUpdateCommand="rdgFactura_UpdateCommand" OnDeleteCommand="rdgFactura_DeleteCommand" OnItemDataBound="rdgFactura_ItemDataBound" Culture="es-ES" OnItemCommand="rdgFactura_ItemCommand" OnNeedDataSource="rdgFactura_NeedDataSource" AllowSorting="False" RenderMode="Lightweight" Skin="Silk" CssClass="modern-radgrid" Font-Size="Small">
                                        <GroupingSettings CollapseAllTooltip="Colapsar todos" />
                                        <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="false"><Excel Format="Biff" /></ExportSettings>
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" EditMode="InPlace" CommandItemDisplay="Top">
                                                    <NoRecordsTemplate>
                                                        <div class="flow-empty-state">
                                                            <span class="flow-empty-state-icon" aria-hidden="true">
                                                                <svg viewBox="0 0 24 24"><path d="M4 7h16v12H4z"/><path d="M8 7V5h8v2M8 12h8m-8 4h5"/></svg>
                                                            </span>
                                                            <strong>No hay compras registradas en esta sección</strong>
                                                            <span>Consulte el SRI o use Registrar compra para comenzar.</span>
                                                        </div>
                                                    </NoRecordsTemplate>
                                            <CommandItemSettings ShowExportToExcelButton="false" ShowAddNewRecordButton="false" ShowRefreshButton="false" />
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idMovimiento" Display="false" UniqueName="idMovimiento" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idServicio" Display="false" UniqueName="idServicio" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idCliente" Display="false" UniqueName="idCliente" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="numDocumento" Display="false" UniqueName="numDocumento" AllowFiltering="false"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="#" UniqueName="numeroDocumento" HeaderStyle-Width="42px" ItemStyle-HorizontalAlign="Center">
                                                    <ItemTemplate>
                                                        <asp:Label ID="lblNumeroDocumento" runat="server" Text='<%# Container.ItemIndex + 1 %>' Font-Bold="true"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Tipo Fac." UniqueName="colTipoFacGrid" HeaderStyle-Width="120px">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" Width="100%" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoFacturacionGrid_SelectedIndexChanged" Style="font-size: 12px;min-width:120px" AppendDataBoundItems="true">
                                                            <asp:ListItem Value="" Text="Seleccione tipo"></asp:ListItem>
                                                        </asp:DropDownList>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" UniqueName="tipoFacturacion" AllowFiltering="false"></telerik:GridBoundColumn>

                                                <telerik:GridBoundColumn DataField="identificacionComprador" HeaderText="Id. Comprador" UniqueName="identificacionComprador" ReadOnly="true"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="Serie">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtSerieGrid" runat="server" Text='<%# Eval("serie") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtSerieGridEdit" runat="server" Text='<%# Eval("serie") %>' Width="45px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="N Factura">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtnumFacturaGrid" runat="server" Text='<%# Eval("numFactura") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtnumFacturaGridEdit" runat="server" Text='<%# Eval("numFactura") %>' Width="75px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="fechaEmision" HeaderText="Fecha Emisin" UniqueName="fechaEmision" ReadOnly="true"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="RUC" HeaderStyle-Width="110px">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtRucGrid" runat="server" Text='<%# Eval("ruc") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtRucGridEdit" runat="server" Text='<%# Eval("ruc") %>' Width="100px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Razon Social" HeaderStyle-Width="200px">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtRazonSocialGrid" runat="server" Text='<%# Eval("razonSocial") %>' Width="150px" Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtRazonSocialGridEdit" runat="server" Text='<%# Eval("razonSocial") %>' Width="130px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Concepto" HeaderStyle-Width="150px">
                                                    <ItemTemplate>
                                                        <asp:LinkButton ID="txtconceptoGrid" runat="server" Text='<%# Eval("concepto") %>' CssClass="link-modern" Style="font-size: 12px;" CommandName="concepto"></asp:LinkButton>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtconceptoGridEdit" runat="server" Text='<%# Eval("concepto") %>' Width="120px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Casilla" HeaderStyle-Width="65px">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlcasillaGrid" runat="server" DataSourceID="SqlCasilla" DataTextField="idCasilla" DataValueField="idCasilla" Width="100px" AutoPostBack="True" OnSelectedIndexChanged="ddlcasillaGrid_SelectedIndexChanged" Style="font-size: 12px;" AppendDataBoundItems="true">
                                                            <asp:ListItem Value="" Text="-"></asp:ListItem>
                                                        </asp:DropDownList>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:DropDownList ID="ddlcasillaGridEdit" runat="server" DataSourceID="SqlCasilla" DataTextField="idCasilla" DataValueField="idCasilla" Width="100px" AutoPostBack="True" OnSelectedIndexChanged="ddlcasillaGrid_SelectedIndexChanged" Style="font-size: 12px;" AppendDataBoundItems="true">
                                                            <asp:ListItem Value="" Text="-"></asp:ListItem>
                                                        </asp:DropDownList>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Detalle Casilla" Display="false" AllowFiltering="false">
                                                    <ItemTemplate>
                                                        <asp:Label ID="lblCasillaGrid" runat="server" Width="130px" Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="casilla" Display="false" UniqueName="casilla" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="tarifa" HeaderText="Tarifa" UniqueName="tarifa" HeaderStyle-Width="60px"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="Base" HeaderStyle-Width="70px">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtBaseGrid" runat="server" Text='<%# Eval("base", "{0:N2}") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtBaseGridEdit" runat="server" Text='<%# Eval("base") %>' Width="60px" CssClass="input-price input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="IVA" HeaderStyle-Width="70px">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtValorAlIvaGrid" runat="server" Text='<%# Eval("valorAlIva", "{0:N2}") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtValorAlIvaGridEdit" runat="server" Text='<%# Eval("valorAlIva") %>' Width="60px" CssClass="input-price input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Borrar">
                                                    <ItemTemplate>
                                                        <asp:CheckBox ID="chkEliminar" runat="server" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridEditCommandColumn ButtonType="ImageButton" UniqueName="EditCommandColumn" EditImageUrl="~/imagenes/editar.png" UpdateImageUrl="~/imagenes/guardar.png" CancelImageUrl="~/imagenes/cancelar.png"></telerik:GridEditCommandColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Delete" ConfirmText="Está seguro de eliminar el registro?" ImageUrl="~/imagenes/delete.png" UniqueName="Delete"></telerik:GridButtonColumn>
                                            </Columns>

                                        </MasterTableView>
                                    </telerik:RadGrid>
                                   <%-- </asp:Panel>--%>
                                </div>

                                <div style="padding: 15px; text-align: center; border-top: 1px solid #e2e8f0;">
                                    <asp:Button ID="btnEliminarCompras" runat="server" OnClick="btnEliminarCompras_Click" Text="Eliminar Seleccionados" CssClass="btn-modern-danger" Style="background-color: #ef4444; color: white; border: none; padding: 8px 15px; border-radius: 5px; cursor: pointer;" />
                                    <div style="margin-top: 10px;">
                                        <asp:Label ID="lblErrores" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
                                    </div>
                                </div>

                                <asp:SqlDataSource ID="SqlTipoFac" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idActividad], [descripcion] FROM [GTACTIVIDADESPARAM] where estado = 'true' and tipo in ('C','T','I') order by descripcion"></asp:SqlDataSource>
                                <asp:SqlDataSource ID="sqlTarifa" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [valor], [descripcion] FROM [PORCENTAJEIVA] where estadoTributario = 'A' ORDER BY valor"></asp:SqlDataSource>
                                <asp:SqlDataSource ID="SqlCasilla" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT idCasilla FROM (SELECT [idCasilla] FROM [GTCASILLAS] where compras = 'true' UNION SELECT '530') casillas ORDER BY idCasilla"></asp:SqlDataSource>
                            </div>
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView1">
                            <div class="main-card-service" style="margin-bottom: 20px;">
                                <div class="section-header-modern" style="display: flex; justify-content: space-between; align-items: center; padding: 15px 20px;">
                                    <div style="display: flex; align-items: center; gap: 12px;">
                                        <span class="card-icon-modern" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M6 3h9l3 3v15H6Z"/><path d="M14 3v4h4M14 13H9m0 0 2-2m-2 2 2 2"/></svg></span>
                                        <h3 style="margin: 0; color: white; font-weight: 600; font-size: 1.1rem; text-transform: uppercase; letter-spacing: 0.5px;">Notas de crédito recibidas</h3>
                                    </div>
                                    <div style="display: flex; gap: 10px; align-items: center;">
                                                                        <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="exportarExcel(); return false;" class="flow-action-link" style="color: #1e527a; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/ms-excel.png" style="vertical-align: middle; margin-right: 5px;"/> Exportar a Excel</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="document.getElementById('fileUpload_Compras').click(); return false;" class="flow-action-link" style="color: #2563eb; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/import.png" style="vertical-align: middle; margin-right: 5px;"/> Importar Excel</a>
                                </div>
                                <asp:Button ID="btnConsultarSRINC" runat="server" Text="Consultar notas en SRI" OnClick="btnConsultarSRINC_Click" CssClass="btn-modern btn-primary" />
                                        <asp:Button ID="btnNuevoNC" runat="server" Text="Registrar nota de crédito" OnClick="btnNuevoNC_Click" CssClass="btn-modern btn-flow" />
                                    </div>
                                </div>

                                <asp:Panel ID="pnlFormularioNuevoNC" runat="server" Visible="false" Style="background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 20px;">
                                    <div style="background: #fff; border: 1px solid #cbd5e1; border-radius: 8px; padding: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                                        <div style="font-weight: 700; font-size: 0.95rem; color: #1e293b; margin-bottom: 15px; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">Datos de la Nota de Crédito</div>

                                        <%-- Row 1: Tipo Fac, Serie/NC, Fecha, Fac Afectada, RUC, Razon Social, Concepto --%>
                                        <div style="display: flex; flex-wrap: wrap; gap: 15px; margin-bottom: 15px;">
                                            <div class="form-group" style="margin-bottom: 0; width: 180px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tipo de Facturación</label>
                                                <asp:DropDownList ID="ddlTipoFac0" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 170px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Serie / No. NC</label>
                                                <div style="display: flex; gap: 4px;">
                                                    <asp:TextBox ID="txtSerieNC" runat="server" CssClass="input-modern" Width="50px" placeholder="Serie"></asp:TextBox>
                                                    <asp:TextBox ID="txtNumNC" runat="server" CssClass="input-modern" Width="80px" placeholder="Número"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 140px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Fecha de Emisión</label>
                                                <telerik:RadDatePicker ID="txtFechaNC" runat="server" RenderMode="Lightweight" Width="100%">
                                                    <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput></telerik:RadDatePicker>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 180px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Nº FACT (Serie/NºFac)</label>
                                                <div style="display: flex; gap: 4px; align-items: center;">
                                                    <asp:TextBox ID="txtSerieFacNC" runat="server" AutoPostBack="True" CssClass="input-modern" MaxLength="6" OnTextChanged="txtSerieFacNC_TextChanged" Width="50px"></asp:TextBox>
                                                    <span>/</span>
                                                    <asp:TextBox ID="txtNumFacNC" runat="server" AutoPostBack="True" CssClass="input-modern" MaxLength="9" OnTextChanged="txtNumFacNC_TextChanged" Width="80px"></asp:TextBox>
                                                </div>
                                                <asp:Label ID="lblVerificaFac" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 150px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Nº Identificación</label>
                                                <asp:TextBox ID="txtNumIdenNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnTextChanged="txtNumIdenNC_TextChanged" Width="90%"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Razón Social</label>
                                                <asp:TextBox ID="txtRazonNC" runat="server" CssClass="input-modern-full" Width="90%"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Concepto</label>
                                                <asp:TextBox ID="txtConceptoNC" runat="server" CssClass="input-modern-full" Width="90%"></asp:TextBox>
                                                <asp:ListBox ID="lstConceptoNC" runat="server" Visible="False"></asp:ListBox>
                                            </div>
                                        </div>

                                        <%-- Row 2: Casilla, Tarifa, Base, IVA --%>
                                        <div style="display: flex; flex-wrap: wrap; gap: 15px; align-items: flex-end; margin-bottom: 15px;">
                                            <div class="form-group" style="margin-bottom: 0; width: 100px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Casilla</label>
                                                <asp:DropDownList ID="ddlCasillaNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlCasillaNC_SelectedIndexChanged"></asp:DropDownList>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 90px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tarifa (%)</label>
                                                <asp:DropDownList ID="ddlTarifaNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlTarifaNC_SelectedIndexChanged"></asp:DropDownList>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 110px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Base ($)</label>
                                                <asp:TextBox ID="txtBaseNC" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtBaseNC_TextChanged" placeholder="0.00"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin-bottom: 0; width: 110px;">
                                                <label class="label-modern" style="font-size: .8rem; font-weight: 600;">IVA ($)</label>
                                                <asp:TextBox ID="txtIvaNC" runat="server" CssClass="input-price" placeholder="0.00"></asp:TextBox>
                                            </div>
                                            <div style="margin-bottom: 0; margin-left: auto;">
                                                <asp:Label ID="lblCasillaNC" runat="server" CssClass="text-help" Style="display: block; font-style: italic; font-size: .75rem;"></asp:Label>
                                                <asp:Label ID="lblErroresNC" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
                                            </div>
                                        </div>

                                        <div style="display: flex; justify-content: flex-end; gap: 10px; border-top: 1px solid #f1f5f9; padding-top: 12px;">
                                            <asp:Button ID="btnOcultarFormularioNC" runat="server" Text="Cancelar" OnClick="btnOcultarFormularioNC_Click" Style="background: #64748b; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: .85rem; cursor: pointer;" />
                                            <asp:ImageButton ID="btnGranaNC" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGranaNC_Click" Width="25px" ToolTip="Grabar NC" />
                                            <asp:ImageButton ID="ImageButton2" runat="server" ImageUrl="~/imagenes/subir.png" OnClick="ImageButton2_Click" Width="35px" ToolTip="Subir Archivos" />
                                            <telerik:RadButton ID="RadButton2" runat="server" RenderMode="Lightweight" Skin="Silk" Text="Verificar Facturas Faltantes" OnClick="RadButton2_Click">
                                                <ConfirmSettings ConfirmText="Está seguro de registrar facturas faltantes?" />
                                            </telerik:RadButton>
                                        </div>
                                    </div>
                                </asp:Panel>

                                <div class="modern-grid-wrapper" style="padding: 15px;">
                                    <asp:Panel ID="PanelScrollNC" runat="server" ScrollBars="Auto" Height="450px" Width="100%">
                                    <div style="padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; margin-bottom: 10px; display: flex; gap: 15px; align-items: flex-end;" data-filtros-auto="1">
    <div style="margin: 0; width: 180px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">No. Factura/Doc</label>
        <asp:TextBox ID="txtFiltroNum_NC" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Razón Social</label>
        <asp:TextBox ID="txtFiltroRazon_NC" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Concepto</label>
        <asp:TextBox ID="txtFiltroConcepto_NC" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div>
        <asp:Button ID="btnBuscarNC" runat="server" Text="Buscar" style="background: #4B6D80; color: white; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnBuscarNC_Click"  data-consultar-auto="1" CausesValidation="false"/>
        <asp:Button ID="btnLimpiarNC" runat="server" Text="Limpiar" style="background: #cbd5e0; color: #2d3748; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnLimpiarNC_Click" />
    </div>
</div>
<telerik:RadGrid ID="rdgNC" runat="server" OnUpdateCommand="rdgNC_UpdateCommand" OnDeleteCommand="rdgNC_DeleteCommand" OnItemDataBound="rdgNC_ItemDataBound" AllowPaging="True" Culture="es-ES" OnItemCommand="rdgNC_ItemCommand" OnNeedDataSource="rdgNC_NeedDataSource" RenderMode="Lightweight" Skin="Silk" CssClass="modern-radgrid" Font-Size="Small">
                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="false"><Excel Format="Biff" /></ExportSettings>
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" EditMode="InPlace" CommandItemDisplay="Top">
                                                    <NoRecordsTemplate>
                                                        <div class="flow-empty-state">
                                                            <span class="flow-empty-state-icon" aria-hidden="true">
                                                                <svg viewBox="0 0 24 24"><path d="M4 7h16v12H4z"/><path d="M8 7V5h8v2M8 12h8m-8 4h5"/></svg>
                                                            </span>
                                                            <strong>No hay compras registradas en esta sección</strong>
                                                            <span>Consulte el SRI o use Registrar compra para comenzar.</span>
                                                        </div>
                                                    </NoRecordsTemplate>
                                            <CommandItemSettings ShowExportToExcelButton="false" ShowAddNewRecordButton="false" ShowRefreshButton="false" />
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idMovimiento" DataType="System.Int32" Display="false" UniqueName="idMovimiento" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idServicio" DataType="System.Int32" Display="false" UniqueName="idServicio" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idCliente" DataType="System.Int32" Display="false" UniqueName="idCliente" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="numDocumento" DataType="System.Int32" Display="false" UniqueName="numDocumento" AllowFiltering="false"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="Tipo Fac." UniqueName="tipoFacturacionTemplate" HeaderStyle-Width="120px">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" AutoPostBack="True" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddlTipoFacturacionGrid0_SelectedIndexChanged" Width="100%" Style="font-size: 12px;"></asp:DropDownList>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" UniqueName="tipoFacturacion" AllowFiltering="false"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="Serie">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtSerieGridNC" runat="server" Text='<%# Eval("serie") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtSerieGridEditNC" runat="server" Text='<%# Eval("serie") %>' Width="45px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="N NC">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtnumCredGridNC" runat="server" Text='<%# Eval("numNotaCred") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtnumCredGridEditNC" runat="server" Text='<%# Eval("numNotaCred") %>' Width="75px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="fechaEmision" HeaderText="Fecha Emisin" UniqueName="fechaEmision" ReadOnly="true"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="RUC" HeaderStyle-Width="110px">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtRucGridNC" runat="server" Text='<%# Eval("ruc") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtRucGridEditNC" runat="server" Text='<%# Eval("ruc") %>' Width="100px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Razn Social">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtRazonSocialGridNC" runat="server" Text='<%# Eval("razonSocial") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtRazonSocialGridEditNC" runat="server" Text='<%# Eval("razonSocial") %>' Width="130px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Concepto" HeaderStyle-Width="150px">
                                                    <ItemTemplate>
                                                        <asp:LinkButton ID="txtconceptoGridNC" runat="server" Text='<%# Eval("concepto") %>' CssClass="link-modern" Style="font-size: 12px;" CommandName="concepto"></asp:LinkButton>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtconceptoGridEditNC" runat="server" Text='<%# Eval("concepto") %>' Width="120px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="serieFac" HeaderText="N serie Fac" UniqueName="serieFac" ReadOnly="true"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="numFactura" HeaderText="N Factura" UniqueName="numFactura" ReadOnly="true"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="Cas." HeaderStyle-Width="65px">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlcasillaGridNC" runat="server" AutoPostBack="True" DataSourceID="SqlDataSource3" DataTextField="idCasilla" DataValueField="idCasilla" OnSelectedIndexChanged="ddlcasillaGridNC_SelectedIndexChanged" Width="50px" Style="font-size: 12px;" AppendDataBoundItems="true">
                                                            <asp:ListItem Value="" Text="-"></asp:ListItem>
                                                        </asp:DropDownList>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:DropDownList ID="ddlcasillaGridEditNC" runat="server" AutoPostBack="True" DataSourceID="SqlDataSource3" DataTextField="idCasilla" DataValueField="idCasilla" OnSelectedIndexChanged="ddlcasillaGridNC_SelectedIndexChanged" Width="50px" Style="font-size: 12px;" AppendDataBoundItems="true">
                                                            <asp:ListItem Value="" Text="-"></asp:ListItem>
                                                        </asp:DropDownList>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="Casilla Detalle" HeaderStyle-Width="150px" Display="false" AllowFiltering="false">
                                                    <ItemTemplate>
                                                        <asp:Label ID="lblCasillaGridNC" runat="server" Width="150px" Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="casilla" Display="false" UniqueName="casilla" AllowFiltering="false"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="tarifa" HeaderText="Tarifa" UniqueName="tarifa" HeaderStyle-Width="60px"></telerik:GridBoundColumn>

                                                <telerik:GridTemplateColumn HeaderText="Base" HeaderStyle-Width="70px">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtBaseGridNC" runat="server" Text='<%# Eval("base", "{0:N2}") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtBaseGridEditNC" runat="server" Text='<%# Eval("base") %>' Width="60px" CssClass="input-price input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridTemplateColumn HeaderText="IVA" HeaderStyle-Width="70px">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtValorAlIvaGridNC" runat="server" Text='<%# Eval("valorIva", "{0:N2}") %>' Style="font-size: 12px;"></asp:Label>
                                                    </ItemTemplate>
                                                    <EditItemTemplate>
                                                        <asp:TextBox ID="txtValorAlIvaGridEditNC" runat="server" Text='<%# Eval("valorIva") %>' Width="60px" CssClass="input-price input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </EditItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridEditCommandColumn ButtonType="ImageButton" UniqueName="EditCommandColumn" EditImageUrl="~/imagenes/editar.png" UpdateImageUrl="~/imagenes/guardar.png" CancelImageUrl="~/imagenes/cancelar.png"></telerik:GridEditCommandColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Delete" ConfirmText="¿Está seguro de eliminar el registro?" ImageUrl="~/imagenes/delete.png" UniqueName="Delete"></telerik:GridButtonColumn>
                                            </Columns>

                                        </MasterTableView>
                                    </telerik:RadGrid>
                                    </asp:Panel>
                                </div>

                                <asp:SqlDataSource ID="SqlDataSource3" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                    SelectCommand="SELECT [idCasilla] FROM [GTCASILLAS] where notasCredCompras = 'true' ORDER BY idCasilla"></asp:SqlDataSource>
                            </div>
                        </telerik:RadPageView>
                    </telerik:RadMultiPage>
                    <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow1" runat="server" OpenerElementID="imprime"
                        Width="1000px" Height="500px" Modal="true">
                        <ContentTemplate>
                            <table style="margin: 0 auto; width: 95%; height: 48px;">
                                <tr>
                                    <td>Buscar documentos en PC:</td>
                                    <td colspan="3">
                                        <div class="demo-container size-wide">
                                            <telerik:RadFileExplorer RenderMode="Lightweight" runat="server" ID="RadFileExplorer1" Height="400px" EnableCreateNewFolder="false"
                                                EnableOpenFile="true" Configuration-MaxUploadFileSize="40000000">
                                            </telerik:RadFileExplorer>
                                            <%--OnExplorerPopulated="RadFileExplorer1_ExplorerPopulated" --%>
                                        </div>
                                    </td>
                                </tr>
                                <tr>
                                    <td colspan="4">
                                        <asp:Button ID="btnEjecutar" runat="server" Text="Ejecutar" OnClick="btnEjecutar_Click" /></td>
                                </tr>
                            </table>
                        </ContentTemplate>
                    </telerik:RadWindow>
                    <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow2" runat="server" OpenerElementID="imprime"
                        Width="1000px" Height="500px" Modal="true">
                        <ContentTemplate>
                            <table style="width: 50%; margin: 0 auto">
                                <tr>
                                    <td style="width: 25%">Nuevo concepto:</td>
                                    <td style="width: 75%">
                                        <asp:TextBox ID="txtConceptoAct" runat="server" Width="100%"></asp:TextBox></td>
                                </tr>
                                <tr>
                                    <td>Listado:</td>
                                    <td>
                                        <asp:ListBox ID="lstConceptoAct" runat="server" AutoPostBack="True" OnSelectedIndexChanged="lstConceptoAct_SelectedIndexChanged"></asp:ListBox></td>
                                </tr>
                                <tr>
                                    <td colspan="2" style="text-align: center">
                                        <asp:Button ID="btnActualizar" runat="server" Text="Actualizar Concepto" OnClick="btnActualizar_Click2" /></td>
                                </tr>
                            </table>

                        </ContentTemplate>
                    </telerik:RadWindow>
                    <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow3" runat="server"
                        Width="1000px" Height="500px" Modal="true">
                        <ContentTemplate>
                            <table style="margin: 0 auto; width: 95%; height: 48px;">
                                <tr>
                                    <td>Buscar documentos en PC:</td>
                                    <td>
                                        <div class="demo-container size-wide">
                                            <telerik:RadFileExplorer RenderMode="Lightweight" runat="server" ID="RadFileExplorer2" Height="400px" EnableCreateNewFolder="false"
                                                EnableOpenFile="true" Configuration-MaxUploadFileSize="40000000">
                                            </telerik:RadFileExplorer>

                                        </div>
                                    </td>
                                </tr>
                                <tr>
                                    <td colspan="2">
                                        <asp:Button ID="btnEjecutarNC" runat="server" Text="Ejecutar" OnClick="btnEjecutarNC_Click" /></td>
                                </tr>
                            </table>
                        </ContentTemplate>
                    </telerik:RadWindow>
                    <input type="file" id="fileUpload_Compras" accept=".xlsx" style="display:none" onchange="importarExcelArchivo(this)" />
        <script type="text/javascript">
            function exportarExcel() {
    try {
        var lbl = document.querySelector('[id$=lblIdMovimiento]');
        if (!lbl) { alert('Error: No se encontro ID de movimiento'); return; }
        var idMov = (lbl.innerText || lbl.textContent).trim();
        if (!idMov) return;
        
        var url = window.location.pathname.toLowerCase().indexOf('compras') >= 0 
                  ? '/GestionTributaria/ExportComprasExcel.ashx?idMov=' 
                  : '/GestionTributaria/ExportIngresosExcel.ashx?idMov=';
        url += encodeURIComponent(idMov);
        
        // Usar FETCH API para descargar el blob silenciosamente (cero recargas, cero pensador)
        fetch(url)
        .then(function(response) {
            if (!response.ok) throw new Error('Error de red');
            var filename = "Exportacion.xlsx";
            var disposition = response.headers.get('content-disposition');
            if (disposition && disposition.indexOf('filename=') !== -1) {
                var matches = /filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/.exec(disposition);
                if (matches != null && matches[1]) filename = matches[1].replace(/['"]/g, '');
            }
            return response.blob().then(function(blob) { return { blob: blob, filename: filename }; });
        })
        .then(function(data) {
            var a = document.createElement('a');
            var objUrl = window.URL.createObjectURL(data.blob);
            a.href = objUrl;
            a.download = data.filename;
            document.body.appendChild(a);
            a.click();
            setTimeout(function() {
                window.URL.revokeObjectURL(objUrl);
                document.body.removeChild(a);
            }, 100);
        })
        .catch(function(err) { alert('Error exportando: ' + err.message); });
    } catch(ex) {
        alert('Error: ' + ex.message);
    }
}
            function importarExcelArchivo(input) {
                if (!input.files || input.files.length === 0) return;
                var lbl = document.querySelector('[id$=lblIdMovimiento]');
                var idMov = (lbl ? (lbl.innerText || lbl.textContent).trim() : '');
                if (!idMov || idMov === '') { alert('No hay movimiento seleccionado'); return; }
                
                var file = input.files[0];
                var formData = new FormData();
                formData.append("file", file);
                
                var url = '/GestionTributaria/ImportComprasExcel.ashx?idMov=' + encodeURIComponent(idMov);
                
                fetch(url, { method: 'POST', body: formData })
                .then(response => response.text().then(text => ({ status: response.status, text: text })))
                .then(res => {
                    if (res.status === 200) {
                        alert('Importacin completada correctamente');
                        window.location.reload();
                    } else {
                        alert('Error al importar: ' + res.text);
                    }
                })
                .catch(err => {
                    alert('Error de red: ' + err);
                }).finally(() => {
                    input.value = ''; // Reset
                });
            }
        </script>
        <input type="file" id="cimpFileInput" multiple style="display:none" onchange="cimpSeleccionados(this.files)" />
        <div id="cimpBackdrop" class="cimp-backdrop" role="dialog" aria-modal="true" aria-labelledby="cimpTitle">
            <div class="cimp-modal">
                <div class="cimp-head">
                    <div>
                        <h4 id="cimpTitle">Importar Compras</h4>
                        <p id="cimpSubtitle">Seleccione documentos recibidos de proveedores.</p>
                    </div>
                    <button type="button" class="cimp-close" onclick="cerrarModalCompras()" aria-label="Cerrar">&times;</button>
                </div>
                <div class="cimp-body">
                    <div id="cimpDrop" class="cimp-drop" ondragover="cimpDragOver(event)" ondragleave="cimpDragLeave(event)" ondrop="cimpDrop(event)">
                        <div id="cimpDropText" style="font-weight: 600; font-size: 0.9rem; color: #1e293b;">Arrastre sus archivos aquí</div>
                        <div id="cimpFilesLabel" style="font-size: 0.8rem; color: #64748b; margin-top: 4px;">Ningún archivo seleccionado</div>
                        <div class="cimp-drop-actions">
                            <button type="button" id="cimpBtnPick" class="cimp-btn cimp-btn-secondary" onclick="document.getElementById('cimpFileInput').click()">Seleccionar archivos</button>
                            <button type="button" id="cimpBtnPreview" class="cimp-btn cimp-btn-primary" onclick="cimpProcesar('preview')" disabled>Analizar / Vista previa</button>
                        </div>
                    </div>
                    <div id="cimpSummary" class="cimp-summary" style="display:none;"></div>
                    <div id="cimpTableWrap" class="cimp-table-wrap" style="display:none;">
                        <table class="cimp-table">
                            <thead>
                                <tr>
                                    <th>Archivo origen</th>
                                    <th>Tipo</th>
                                    <th>RUC Proveedor</th>
                                    <th>ID Comprador</th>
                                    <th>Razón Social Proveedor</th>
                                    <th>Fecha</th>
                                    <th>N° Factura</th>
                                    <th style="text-align:right;">Base</th>
                                    <th style="text-align:right;">IVA</th>
                                    <th style="text-align:right;">Total</th>
                                    <th>Estado</th>
                                    <th>Detalle</th>
                                </tr>
                            </thead>
                            <tbody id="cimpTbody"></tbody>
                        </table>
                    </div>
                </div>
                <div class="cimp-foot">
                    <div id="cimpStatusMsg" style="font-size: 0.82rem; color: #475569;"></div>
                    <div style="display: flex; gap: 10px;">
                        <button type="button" class="cimp-btn cimp-btn-secondary" onclick="cerrarModalCompras()">Cerrar</button>
                        <button type="button" id="cimpBtnConfirm" class="cimp-btn cimp-btn-success" onclick="cimpProcesar('confirm')" disabled>Confirmar e Importar</button>
                    </div>
                </div>
            </div>
        </div>
        <script type="text/javascript">
            var cimpModo = 'xml';
            var cimpFiles = [];
            var cimpDebeRecargar = false;

            function abrirModalCompras(modo) {
                cimpModo = modo === 'pdf' ? 'pdf' : 'xml';
                cimpFiles = [];
                cimpDebeRecargar = false;
                var inp = document.getElementById('cimpFileInput');
                inp.value = '';
                inp.setAttribute('accept', cimpModo === 'pdf' ? '.pdf' : '.xml,.zip');
                document.getElementById('cimpTitle').textContent = cimpModo === 'pdf'
                    ? 'Importar Facturas de Compra (PDF)'
                    : 'Importar Facturas de Compra (XML / ZIP)';
                document.getElementById('cimpSubtitle').textContent = cimpModo === 'pdf'
                    ? 'Seleccione uno o varios archivos PDF digitales de proveedores.'
                    : 'Seleccione XML individuales o un ZIP con múltiples XML recibidos del SRI.';
                document.getElementById('cimpDropText').textContent = cimpModo === 'pdf'
                    ? 'Arrastre sus archivos .pdf aquí, o selecciónelos desde su equipo'
                    : 'Arrastre sus archivos .xml o .zip aquí, o selecciónelos desde su equipo';
                document.getElementById('cimpFilesLabel').textContent = 'Ningún archivo seleccionado';
                document.getElementById('cimpBtnPreview').disabled = true;
                document.getElementById('cimpBtnConfirm').disabled = true;
                document.getElementById('cimpSummary').style.display = 'none';
                document.getElementById('cimpTableWrap').style.display = 'none';
                document.getElementById('cimpTbody').innerHTML = '';
                document.getElementById('cimpStatusMsg').textContent = '';
                document.getElementById('cimpBackdrop').classList.add('open');
            }

            function cerrarModalCompras() {
                document.getElementById('cimpBackdrop').classList.remove('open');
                if (cimpDebeRecargar) window.location.reload();
            }

            function cimpDragOver(e) { e.preventDefault(); document.getElementById('cimpDrop').classList.add('drag'); }
            function cimpDragLeave(e) { e.preventDefault(); document.getElementById('cimpDrop').classList.remove('drag'); }
            function cimpDrop(e) {
                e.preventDefault();
                document.getElementById('cimpDrop').classList.remove('drag');
                if (e.dataTransfer && e.dataTransfer.files) cimpSeleccionados(e.dataTransfer.files);
            }

            function cimpSeleccionados(fileList) {
                var all = Array.prototype.slice.call(fileList || []);
                var rx = cimpModo === 'pdf' ? /\.pdf$/i : /\.(xml|zip)$/i;
                var valid = all.filter(function (f) { return rx.test(f.name || ''); });
                if (valid.length < all.length) {
                    Swal.fire({ icon: 'warning', title: 'Tipo no admitido', text: cimpModo === 'pdf' ? 'Solo se admiten archivos .pdf.' : 'Solo se admiten archivos .xml y .zip.' });
                }
                cimpFiles = valid;
                document.getElementById('cimpFilesLabel').textContent = valid.length === 0 ? 'Ningún archivo seleccionado' : valid.length + ' archivo(s) seleccionado(s)';
                document.getElementById('cimpBtnPreview').disabled = valid.length === 0;
                document.getElementById('cimpBtnConfirm').disabled = true;
            }

            function cimpEsc(s) { return s == null ? '' : String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }
            function cimpBadge(e) {
                if (e === 'PROCESADO') return 'cimp-b-ok';
                if (e === 'PENDIENTE DE VALIDACIÓN' || e === 'VALIDO') return 'cimp-b-pend';
                if (e === 'DUPLICADO') return 'cimp-b-dup';
                return 'cimp-b-err';
            }

            function cimpRender(data) {
                var r = data.Resumen || {};
                document.getElementById('cimpSummary').innerHTML =
                    '<div class="cimp-kpi"><div class="cimp-kpi-label">Archivos</div><div class="cimp-kpi-val">' + (r.ArchivosSeleccionados || 0) + '</div></div>' +
                    '<div class="cimp-kpi"><div class="cimp-kpi-label">XML</div><div class="cimp-kpi-val">' + (r.XmlIdentificados || 0) + '</div></div>' +
                    '<div class="cimp-kpi"><div class="cimp-kpi-label">Válidas</div><div class="cimp-kpi-val" style="color:#2563eb;">' + (r.FacturasValidas || 0) + '</div></div>' +
                    '<div class="cimp-kpi"><div class="cimp-kpi-label">Incorporadas</div><div class="cimp-kpi-val" style="color:#059669;">' + (r.FacturasIncorporadas || 0) + '</div></div>' +
                    '<div class="cimp-kpi"><div class="cimp-kpi-label">Duplicados</div><div class="cimp-kpi-val" style="color:#b45309;">' + (r.Duplicados || 0) + '</div></div>' +
                    '<div class="cimp-kpi"><div class="cimp-kpi-label">Rechazados / Err.</div><div class="cimp-kpi-val" style="color:#b91c1c;">' + ((r.Rechazados || 0) + (r.ErroresLectura || 0) + (r.NoAutorizados || 0) + (r.TiposNoAdmitidos || 0)) + '</div></div>';
                document.getElementById('cimpSummary').style.display = 'grid';

                var items = data.Items || [];
                var html = '';
                for (var i = 0; i < items.length; i++) {
                    var it = items[i];
                    html += '<tr>' +
                        '<td>' + cimpEsc(it.ArchivoOrigen) + '</td>' +
                        '<td>' + cimpEsc(it.TipoDocumento || '-') + (it.VersionXml ? ' v' + cimpEsc(it.VersionXml) : '') + '</td>' +
                        '<td>' + cimpEsc(it.RucEmisor || '-') + '</td>' +
                        '<td>' + cimpEsc(it.IdentificacionComprador || '-') + '</td>' +
                        '<td>' + cimpEsc(it.RazonSocialEmisor || it.RazonSocial || '-') + '</td>' +
                        '<td style="white-space:nowrap;">' + cimpEsc(it.FechaEmision || '-') + '</td>' +
                        '<td style="white-space:nowrap;">' + cimpEsc(it.NumeroFactura || '-') + '</td>' +
                        '<td style="text-align:right;">' + Number(it.BaseImponible || 0).toFixed(2) + '</td>' +
                        '<td style="text-align:right;">' + Number(it.Iva || 0).toFixed(2) + '</td>' +
                        '<td style="text-align:right;">' + Number(it.Total || 0).toFixed(2) + '</td>' +
                        '<td><span class="cimp-badge ' + cimpBadge(it.Estado) + '">' + cimpEsc(it.Estado) + '</span></td>' +
                        '<td>' + cimpEsc(it.Detalle || '') + '</td></tr>';
                }
                document.getElementById('cimpTbody').innerHTML = html;
                document.getElementById('cimpTableWrap').style.display = items.length > 0 ? 'block' : 'none';
                document.getElementById('cimpStatusMsg').textContent = data.Mensaje || '';
            }

            function cimpProcesar(action) {
                if (!cimpFiles.length) return;
                var lbl = document.querySelector('[id$=lblIdMovimiento]');
                var idMov = lbl ? (lbl.innerText || lbl.textContent).trim() : '';
                if (!idMov || idMov === '0') {
                    Swal.fire({ icon: 'warning', title: 'Período no válido', text: 'No hay movimiento seleccionado.' });
                    return;
                }
                document.getElementById('cimpBtnPreview').disabled = true;
                document.getElementById('cimpBtnConfirm').disabled = true;
                var fd = new FormData();
                for (var i = 0; i < cimpFiles.length; i++) fd.append('files', cimpFiles[i]);
                var endpoint = cimpModo === 'pdf' ? '/GestionTributaria/ImportComprasPdf.ashx' : '/GestionTributaria/ImportComprasXml.ashx';
                fetch(endpoint + '?action=' + encodeURIComponent(action) + '&idMov=' + encodeURIComponent(idMov), { method: 'POST', body: fd })
                    .then(function (r) { return r.json().then(function (j) { return { ok: r.ok, data: j }; }); })
                    .then(function (res) {
                        if (!res.ok || !res.data || res.data.Exitoso === false) {
                            Swal.fire({ icon: 'error', title: 'Error', text: (res.data && res.data.Mensaje) || 'Error al procesar.' });
                            document.getElementById('cimpBtnPreview').disabled = false;
                            return;
                        }
                        cimpRender(res.data);
                        document.getElementById('cimpBtnPreview').disabled = false;
                        if (action === 'preview') {
                            document.getElementById('cimpBtnConfirm').disabled = ((res.data.Resumen && res.data.Resumen.FacturasValidas) || 0) <= 0;
                        } else {
                            var inc = (res.data.Resumen && res.data.Resumen.FacturasIncorporadas) || 0;
                            if (inc > 0) cimpDebeRecargar = true;
                            Swal.fire({ icon: inc > 0 ? 'success' : 'info', title: inc > 0 ? 'Importación completada' : 'Sin nuevos registros', text: res.data.Mensaje });
                        }
                    })
                    .catch(function (err) {
                        Swal.fire({ icon: 'error', title: 'Error de red', text: String(err) });
                        document.getElementById('cimpBtnPreview').disabled = false;
                    });
            }
        </script>
    </telerik:RadAjaxPanel>
            </div>
        </form>
    </div>
</body>
</html>



