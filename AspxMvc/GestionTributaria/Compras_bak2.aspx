<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Compras.aspx.cs" Inherits="AspxMvc.GestionTributaria.Compras" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="utf-8" />
    <title>Login Factura</title>
    <meta name="description" content="" />
    <meta name="viewport" content="width=device-width" />
    <link href="../Content/tailwind.generated.css?v=20260601" rel="stylesheet" />

       <style>
        .header-minimalist {
            background-color: #ffffff;
            padding: 20px 10px;
            border-radius: 12px;
            border: 1px solid #e2e8f0; /* Un borde gris muy suave */
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05); /* Sombra casi imperceptible */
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
            color: #64748b; /* Gris azulado suave */
            font-size: 0.85rem;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: 0.1em;
            margin-bottom: 4px;
        }

        .main-title {
            color: #0f172a; /* Azul muy oscuro, casi negro */
            font-family: 'Inter', 'Segoe UI', sans-serif;
            font-weight: 800;
            font-size: 2.2rem;
            margin: 0;
            letter-spacing: -0.02em;
        }

        .status-badge {
            display: inline-block;
            margin-top: 15px;
            padding: 4px 12px;
            background-color: #f1f5f9;
            color: #475569;
            border-radius: 9999px;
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
            overflow-x: hidden;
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
            overflow-x: hidden !important;
        }

        .tw-erp-grid-wrap .RadGrid,
        .tw-erp-grid-wrap .RadGrid .rgMasterTable,
        .modern-grid-wrapper .RadGrid,
        .modern-grid-wrapper .RadGrid .rgMasterTable {
            width: 100% !important;
            table-layout: fixed !important;
        }

        .tw-erp-grid-wrap .RadGrid th,
        .tw-erp-grid-wrap .RadGrid td,
        .modern-grid-wrapper .RadGrid th,
        .modern-grid-wrapper .RadGrid td {
            white-space: normal !important;
            overflow-wrap: anywhere;
            word-break: break-word;
            padding: 4px 3px !important;
            font-size: 10px;
            line-height: 1.25;
        }

        .tw-erp-grid-wrap .RadGrid select,
        .tw-erp-grid-wrap .RadGrid input,
        .modern-grid-wrapper .RadGrid select,
        .modern-grid-wrapper .RadGrid input {
            max-width: 100% !important;
            min-width: 0 !important;
            font-size: 10px;
        }

        .tw-erp-grid-wrap .RadGrid span,
        .tw-erp-grid-wrap .RadGrid a,
        .modern-grid-wrapper .RadGrid span,
        .modern-grid-wrapper .RadGrid a {
            max-width: 100% !important;
            white-space: normal !important;
            overflow-wrap: anywhere;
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
            background: #38a169;
            color: white;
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
</head>
<body>
    <div style="font-family: Calibri">
        <form id="form1" runat="server">
            <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
                <Scripts>
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
                </Scripts>
            </telerik:RadScriptManager>
            <div class="tw-erp-shell">
                <div class="tw-erp-header">
                    <div>
                        <span class="tw-erp-kicker">Compras e impuestos</span>
                        <h1 class="tw-erp-title">Registro de compras del cliente</h1>
                        <p class="tw-erp-subtitle">Administre facturas y notas de crédito desde una ficha tributaria más clara y alineada al flujo comercial.</p>
                        <div class="tw-erp-toolbar-actions">
                            <span class="tw-erp-btn-secondary" style="pointer-events:none;">
                                Cliente: <asp:Label ID="lblNombre" runat="server"></asp:Label>
                            </span>
                        </div>
                        <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                        <asp:Label ID="lblIdMovimiento" runat="server" Visible="False" Text="0"></asp:Label>
                    </div>
                    <div>
                        <div class="tw-erp-toolbar">
                            <div class="tw-erp-metric">
                                <span class="tw-erp-metric-label">Módulo</span>
                                <span class="tw-erp-metric-value">Compras</span>
                            </div>
                            <div class="tw-erp-metric">
                                <span class="tw-erp-metric-label">Flujo</span>
                                <span class="tw-erp-metric-value">Carga y revisión</span>
                            </div>
                            <div class="tw-erp-metric">
                                <span class="tw-erp-metric-label">Navegación</span>
                                <span class="tw-erp-metric-value">Cliente actual</span>
                            </div>
                        </div>
                        <div class="tw-erp-toolbar-actions">
                            <asp:ImageButton ID="ImageButton8" runat="server" ImageUrl="~/imagenes/retroceder.png" 
                                OnClick="ImageButton8_Click" Width="32px" Visible="false" ToolTip="Anterior" 
                                style="transition: transform 0.2s;" onmouseover="this.style.transform='scale(1.1)'" onmouseout="this.style.transform='scale(1)'" />
                            <asp:ImageButton ID="ImageButton7" runat="server" ImageUrl="~/imagenes/avanzar.png" 
                                OnClick="ImageButton1_Click" Width="32px" Visible="false" ToolTip="Siguiente"
                                style="transition: transform 0.2s;" onmouseover="this.style.transform='scale(1.1)'" onmouseout="this.style.transform='scale(1)'" />
                        </div>
                    </div>
                </div>
            <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
            <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
                <div class="col-md-12" style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 10px;">
                    <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="RadMultiPage2" SelectedIndex="1" CausesValidation="False" Skin="Windows7" style="margin-bottom: 0;">
                        <Tabs>
                            <telerik:RadTab Text="COMPRAS" Width="200px" Selected="True"></telerik:RadTab>
                            <telerik:RadTab Text="NOTAS DE CREDITO" Width="200px" ></telerik:RadTab>
                        </Tabs>
                    </telerik:RadTabStrip>
                    <asp:Button ID="btnConsultarSRI" runat="server" Text="Consultar SRI" OnClick="btnConsultarSRI_Click" CssClass="btn-modern btn-primary" style="margin: 0;" />
                </div>
                <telerik:RadMultiPage runat="server" ID="RadMultiPage2" CssClass="innerMultiPage" SelectedIndex="1">
                    <telerik:RadPageView runat="server" ID="AnulaciónReimpresión" Selected="true">
                        <div class="tw-erp-section" style="margin-top: 25px;">
    
    <div class="tw-erp-section-header">
        <div>
            <span class="tw-erp-section-step">Paso 1</span>
            <div class="tw-erp-section-title">Compras reportadas</div>
            <div class="tw-erp-section-copy">Capture los datos del comprobante y valide casilla, tarifa y valores antes de grabar.</div>
        </div>
    </div>

    <div style="display: grid; grid-template-columns: repeat(3, 1fr); gap: 15px;" class="tw-erp-section-body">
        
        <div class="form-group">
            <label class="label-modern">Tipo de Facturación</label>
            <asp:DropDownList ID="ddlTipoFac" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoFac_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
            <asp:Label ID="lblMensajeTipoAct" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
        </div>

        <div class="form-group">
            <label class="label-modern">Serie / No. Fac</label>
            <div class="flex-row-wrap" style="gap: 5px;">
                <asp:TextBox ID="txtSerie" runat="server" CssClass="input-modern" Width="60px" MaxLength="6" placeholder="Serie"></asp:TextBox>
                <asp:TextBox ID="txtNumFac" runat="server" CssClass="input-modern" Width="100px" MaxLength="9" placeholder="Número"></asp:TextBox>
            </div>
        </div>

        <div class="form-group">
            <label class="label-modern">Fecha Emisión</label>
            <telerik:RadDatePicker ID="txtFechaEmi0" runat="server" RenderMode="Lightweight" Width="100%" AutoPostBack="True" OnSelectedDateChanged="txtFechaEmi0_SelectedDateChanged">
                <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
            </telerik:RadDatePicker>
            <asp:Label ID="lblValidaFecha" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
        </div>

        <div class="form-group">
            <label class="label-modern">Nº Identificación</label>
            <asp:TextBox ID="txtRuc" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnTextChanged="txtRuc_TextChanged"></asp:TextBox>
        </div>

        <div class="form-group">
            <label class="label-modern">Razón Social</label>
            <asp:TextBox ID="txtRazonSocial" runat="server" CssClass="input-modern-full"></asp:TextBox>
        </div>

        <div class="form-group">
            <label class="label-modern">Concepto</label>
            <asp:TextBox ID="txtConcepto" runat="server" CssClass="input-modern-full"></asp:TextBox>
            <asp:ListBox ID="lstConcepto" runat="server" Visible="False"></asp:ListBox>
        </div>

        <div class="price-summary-card" style="grid-column: span 2; display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 15px; width: 100%;">
            <div class="form-group">
                <label class="label-modern">Casilla</label>
                <asp:DropDownList ID="ddlCasilla" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlCasilla_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                <asp:Label ID="lblCasilla" runat="server" CssClass="text-help" style="display:block; margin-top:5px; font-style: italic;"></asp:Label>
            </div>
            <div class="form-group">
                <label class="label-modern">Tarifa Aplicable</label>
                <asp:DropDownList ID="ddlTarifa" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTarifa_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
            </div>
            <div class="form-group">
                <label class="label-modern">Base</label>
                <asp:TextBox ID="txtBase" runat="server" CssClass="input-price" AutoPostBack="True" OnTextChanged="txtBase_TextChanged"></asp:TextBox>
            </div>
            <div class="form-group">
                <label class="label-modern">Valor al IVA</label>
                <asp:TextBox ID="txtIva" runat="server" CssClass="input-price"></asp:TextBox>
            </div>
        </div>
    </div>

    <div class="actions-footer" style="text-align: center; background-color: #f8fafc; border-top: 1px solid #e2e8f0;">
        <div class="flex-row-wrap" style="justify-content: center; gap: 20px; padding: 10px;">
            <asp:ImageButton ID="btnGrabarFac" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabarFac_Click" Width="30px" ToolTip="Grabar Factura" />
            <asp:ImageButton ID="ImageButton5" runat="server" ImageUrl="~/imagenes/subir.png" Width="40px" OnClick="ImageButton5_Click" ToolTip="Subir Archivos" />
            <telerik:RadButton ID="RadButton1" runat="server" Text="Verificar Facturas Faltantes" RenderMode="Lightweight" Skin="Silk" OnClick="RadButton1_Click">
                <ConfirmSettings ConfirmText="¿Está seguro de registrar facturas faltantes?" />
            </telerik:RadButton>
            
            <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
            <asp:Label ID="lblIdIngreso" runat="server" Visible="False"></asp:Label>
        </div>
    </div>

    <div class="tw-erp-grid-wrap">
        <div style="display: flex; gap: 20px; align-items: center; margin-bottom: 15px; padding: 10px; background-color: #f8fafc; border-radius: 8px; border: 1px solid #e2e8f0; flex-wrap: wrap;">
            <asp:CheckBox ID="chkSeleccionar" runat="server" AutoPostBack="true" OnCheckedChanged="chkSeleccionar_CheckedChanged" Text=" Seleccionar todos los registros" CssClass="label-modern" style="margin-right: auto;" />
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

        <telerik:RadGrid ID="rdgFactura" runat="server" OnItemDataBound="rdgFactura_ItemDataBound" OnNeedDataSource="rdgFactura_NeedDataSource" Culture="es-ES" OnItemCommand="rdgFactura_ItemCommand" AllowSorting="False" RenderMode="Lightweight" Skin="Silk" CssClass="modern-radgrid" Font-Size="Small">
            <GroupingSettings CollapseAllTooltip="Colapsar todos" />
            <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                <Columns>
                    <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idMovimiento" Display="false" UniqueName="idMovimiento"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idServicio" Display="false" UniqueName="idServicio"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idCliente" Display="false" UniqueName="idCliente"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="numDocumento" Display="false" UniqueName="numDocumento"></telerik:GridBoundColumn>
                    
                    <telerik:GridTemplateColumn HeaderText="Tipo Fac." UniqueName="colTipoFacGrid" HeaderStyle-Width="120px">
                        <ItemTemplate>
                            <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" Width="100%" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoFacturacionGrid_SelectedIndexChanged" style="font-size:12px;"></asp:DropDownList>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" UniqueName="tipoFacturacion"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="identificacionComprador" HeaderText="Id. Comprador" UniqueName="identificacionComprador"></telerik:GridBoundColumn>
                    
                    <telerik:GridTemplateColumn HeaderText="Serie">
                        <ItemTemplate>
                            <asp:Label ID="txtSerieGrid" runat="server" Text='<%# Eval("serie") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Nº Factura">
                        <ItemTemplate>
                            <asp:Label ID="txtnumFacturaGrid" runat="server" Text='<%# Eval("numFactura") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridBoundColumn DataField="fechaEmision" HeaderText="Fecha Emisión" UniqueName="fechaEmision"></telerik:GridBoundColumn>

                    <telerik:GridTemplateColumn HeaderText="RUC" HeaderStyle-Width="110px">
                        <ItemTemplate>
                            <asp:Label ID="txtRucGrid" runat="server" Text='<%# Eval("ruc") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Razon Social" HeaderStyle-Width="200px">
                        <ItemTemplate>
                            <asp:Label ID="txtRazonSocialGrid" runat="server" Text='<%# Eval("razonSocial") % style="font-size:12px;">' Width="150px"></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Concepto" HeaderStyle-Width="150px">
                        <ItemTemplate>
                            <asp:LinkButton ID="txtconceptoGrid" runat="server" CommandName="concepto" CssClass="link-modern" Text='<%# Eval("concepto") % style="font-size:12px;">'></asp:LinkButton>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Casilla" HeaderStyle-Width="65px">
                        <ItemTemplate>
                            <asp:DropDownList ID="ddlcasillaGrid" runat="server" DataSourceID="SqlCasilla" DataTextField="idCasilla" DataValueField="idCasilla" Width="55px" AutoPostBack="True" OnSelectedIndexChanged="ddlcasillaGrid_SelectedIndexChanged" style="font-size:12px;"></asp:DropDownList>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Detalle Casilla">
                        <ItemTemplate>
                            <asp:Label ID="lblCasillaGrid" runat="server" Width="130px" Font-Size="XX-Small" style="font-size:12px;"></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridBoundColumn DataField="casilla" Display="false" UniqueName="casilla"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="tarifa" HeaderText="Tarifa" UniqueName="tarifa" HeaderStyle-Width="60px"></telerik:GridBoundColumn>

                    <telerik:GridTemplateColumn HeaderText="Base" HeaderStyle-Width="70px">
                        <ItemTemplate>
                            <asp:Label ID="txtBaseGrid" runat="server" Text='<%# Eval("base", "{0:N2}") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="IVA" HeaderStyle-Width="70px">
                        <ItemTemplate>
                            <asp:Label ID="txtValorAlIvaGrid" runat="server" Text='<%# Eval("valorAlIva", "{0:N2}") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Borrar">
                        <ItemTemplate>
                            <asp:CheckBox ID="chkEliminar" runat="server" />
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" UniqueName="Editar"></telerik:GridButtonColumn>
                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="¿Está seguro de eliminar el registro?" ImageUrl="~/imagenes/delete.png" UniqueName="Eliminar"></telerik:GridButtonColumn>
                </Columns>
            </MasterTableView>
        </telerik:RadGrid>
    </div>

    <div style="padding: 15px; text-align: center; border-top: 1px solid #e2e8f0;">
        <asp:Button ID="btnEliminarCompras" runat="server" OnClick="btnEliminarCompras_Click" Text="Eliminar Seleccionados" CssClass="btn-modern-danger" style="background-color: #ef4444; color: white; border: none; padding: 8px 15px; border-radius: 5px; cursor: pointer;" />
        <div style="margin-top: 10px;">
            <asp:Label ID="lblErrores" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
        </div>
    </div>

    <asp:SqlDataSource ID="SqlTipoFac" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idActividad], [descripcion] FROM [GTACTIVIDADESPARAM] where estado = 'true' and tipo in ('C','T','I') order by descripcion"></asp:SqlDataSource>
    <asp:SqlDataSource ID="sqlTarifa" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [valor], [descripcion] FROM [PORCENTAJEIVA] where estadoTributario = 'A' ORDER BY valor"></asp:SqlDataSource>
    <asp:SqlDataSource ID="SqlCasilla" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT idCasilla FROM (SELECT [idCasilla] FROM [GTCASILLAS] where compras = 'true' UNION SELECT '530') casillas ORDER BY idCasilla"></asp:SqlDataSource>
</div>
                    </telerik:RadPageView>

                    <telerik:RadPageView runat="server" ID="RadPageView1">

                       <div class="main-card-service" style="margin-top: 25px;">
    <div class="section-header-modern">
        <h3>NOTAS DE CRÉDITO RECIBIDAS</h3>
    </div>

    <div style="display: grid; grid-template-columns: repeat(3, 1fr); gap: 15px;">
        
        <div class="form-group">
            <label class="label-modern">Tipo de Facturación</label>
            <asp:DropDownList ID="ddlTipoFac0" runat="server" CssClass="input-modern-full"></asp:DropDownList>
        </div>

        <div class="form-group">
            <label class="label-modern">Serie / No. NC</label>
            <div class="flex-row-wrap">
                <asp:TextBox ID="txtSerieNC" runat="server" CssClass="input-modern" Width="60px" placeholder="Serie"></asp:TextBox>
                <asp:TextBox ID="txtNumNC" runat="server" CssClass="input-modern" Width="100px" placeholder="Número"></asp:TextBox>
            </div>
        </div>

        <div class="form-group">
            <label class="label-modern">Fecha de Emisión</label>
            <telerik:RadDatePicker ID="txtFechaNC" runat="server" RenderMode="Lightweight" Width="100%">
                <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
            </telerik:RadDatePicker>
        </div>

        <div class="form-group">
            <label class="label-modern">Nº FACT (Serie/NºFac)</label>
            <div class="flex-row-wrap">
                <asp:TextBox ID="txtSerieFacNC" runat="server" AutoPostBack="True" CssClass="input-modern" MaxLength="6" OnTextChanged="txtSerieFacNC_TextChanged" Width="60px"></asp:TextBox>
                <span style="align-self:center;">/</span>
                <asp:TextBox ID="txtNumFacNC" runat="server" AutoPostBack="True" CssClass="input-modern" MaxLength="9" OnTextChanged="txtNumFacNC_TextChanged" Width="100px"></asp:TextBox>
            </div>
            <asp:Label ID="lblVerificaFac" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
        </div>

        <div class="form-group">
            <label class="label-modern">Nº Identificación</label>
            <asp:TextBox ID="txtNumIdenNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnTextChanged="txtNumIdenNC_TextChanged"></asp:TextBox>
        </div>

        <div class="form-group">
            <label class="label-modern">Razón Social</label>
            <asp:TextBox ID="txtRazonNC" runat="server" CssClass="input-modern-full"></asp:TextBox>
        </div>

        <div class="form-group" style="grid-column: span 2;">
            <label class="label-modern">Concepto</label>
            <asp:TextBox ID="txtConceptoNC" runat="server" CssClass="input-modern-full"></asp:TextBox>
            <asp:ListBox ID="lstConceptoNC" runat="server" Visible="False"></asp:ListBox>
        </div>

        <div class="price-summary-card" style="grid-column: span 2; display: grid; grid-template-columns: repeat(auto-fit, minmax(120px, 1fr)); gap: 15px;">
            <div class="form-group">
                <label class="label-modern">Casilla (Recomendada)</label>
                <asp:DropDownList ID="ddlCasillaNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlCasillaNC_SelectedIndexChanged"></asp:DropDownList>
            </div>
            <div class="form-group">
                <label class="label-modern">Tarifa Aplicable</label>
                <asp:DropDownList ID="ddlTarifaNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlTarifaNC_SelectedIndexChanged"></asp:DropDownList>
            </div>
            <div class="form-group">
                <label class="label-modern">Base</label>
                <asp:TextBox ID="txtBaseNC" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtBaseNC_TextChanged"></asp:TextBox>
            </div>
            <div class="form-group">
                <label class="label-modern">Valor al IVA</label>
                <asp:TextBox ID="txtIvaNC" runat="server" CssClass="input-price"></asp:TextBox>
            </div>
        </div>
    </div>

    <div style="padding: 10px 20px; text-align: center;">
        <asp:Label ID="lblCasillaNC" runat="server" CssClass="text-help" Font-Italic="true" style="display: block; margin-bottom: 5px;"></asp:Label>
        <asp:Label ID="lblErroresNC" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
    </div>

    <div class="actions-footer">
        <div class="flex-row-wrap" style="width: 100%; justify-content: center; gap: 15px;">
            <asp:ImageButton ID="btnGranaNC" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGranaNC_Click" Width="25px" ToolTip="Grabar NC" />
            <asp:ImageButton ID="ImageButton2" runat="server" ImageUrl="~/imagenes/subir.png" OnClick="ImageButton2_Click" Width="35px" ToolTip="Subir Archivos" />
            <telerik:RadButton ID="RadButton2" runat="server" RenderMode="Lightweight" Skin="Silk" Text="Verificar Facturas Faltantes" OnClick="RadButton2_Click">
                <ConfirmSettings ConfirmText="Está seguro de registrar facturas faltantes?" />
            </telerik:RadButton>
        </div>
    </div>

    <div class="modern-grid-wrapper" style="padding: 15px;">
        <telerik:RadGrid ID="rdgNC" runat="server" OnItemDataBound="rdgNC_ItemDataBound" OnNeedDataSource="rdgNC_NeedDataSource" AllowPaging="True" Culture="es-ES" OnItemCommand="rdgNC_ItemCommand" RenderMode="Lightweight" Skin="Silk" CssClass="modern-radgrid" Font-Size="Small">
            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
            <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                <Columns>
                    <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idMovimiento" DataType="System.Int32" Display="false" UniqueName="idMovimiento"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idServicio" DataType="System.Int32" Display="false" UniqueName="idServicio"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idCliente" DataType="System.Int32" Display="false" UniqueName="idCliente"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="numDocumento" DataType="System.Int32" Display="false" UniqueName="numDocumento"></telerik:GridBoundColumn>

                    <telerik:GridTemplateColumn HeaderText="Tipo Fac." UniqueName="tipoFacturacionTemplate" HeaderStyle-Width="120px">
                        <ItemTemplate>
                            <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" AutoPostBack="True" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddlTipoFacturacionGrid0_SelectedIndexChanged" Width="100%"  style="font-size:12px;"></asp:DropDownList>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" UniqueName="tipoFacturacion"></telerik:GridBoundColumn>

                    <telerik:GridTemplateColumn HeaderText="Serie">
                        <ItemTemplate>
                            <asp:Label ID="txtSerieGridNC" runat="server" Text='<%# Eval("serie") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Nº NC">
                        <ItemTemplate>
                            <asp:Label ID="txtnumCredGridNC" runat="server" Text='<%# Eval("numNotaCred") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridBoundColumn DataField="fechaEmision" HeaderText="Fecha Emisión" UniqueName="fechaEmision"></telerik:GridBoundColumn>

                    <telerik:GridTemplateColumn HeaderText="RUC" HeaderStyle-Width="110px">
                        <ItemTemplate>
                            <asp:Label ID="txtRucGridNC" runat="server" Text='<%# Eval("ruc") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Razón Social">
                        <ItemTemplate>
                            <asp:Label ID="txtRazonSocialGridNC" runat="server" Text='<%# Eval("razonSocial") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Concepto" HeaderStyle-Width="150px">
                        <ItemTemplate>
                            <asp:LinkButton ID="txtconceptoGridNC" runat="server" Text='<%# Eval("concepto") % style="font-size:12px;">' CssClass="link-modern"></asp:LinkButton>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridBoundColumn DataField="serieFac" HeaderText="Nº serie Fac" UniqueName="serieFac"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="numFactura" HeaderText="Nº Factura" UniqueName="numFactura"></telerik:GridBoundColumn>

                    <telerik:GridTemplateColumn HeaderText="Cas." HeaderStyle-Width="65px">
                        <ItemTemplate>
                            <asp:DropDownList ID="ddlcasillaGridNC" runat="server" AutoPostBack="True" DataSourceID="SqlDataSource3" DataTextField="idCasilla" DataValueField="idCasilla" OnSelectedIndexChanged="ddlcasillaGridNC_SelectedIndexChanged" Width="50px"  style="font-size:12px;"></asp:DropDownList>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="Casilla Detalle" HeaderStyle-Width="150px">
                        <ItemTemplate>
                            <asp:Label ID="lblCasillaGridNC" runat="server" Width="150px" style="font-size:12px;"></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridBoundColumn DataField="casilla" Display="false" UniqueName="casilla"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="tarifa" HeaderText="Tarifa" UniqueName="tarifa" HeaderStyle-Width="60px"></telerik:GridBoundColumn>

                    <telerik:GridTemplateColumn HeaderText="Base" HeaderStyle-Width="70px">
                        <ItemTemplate>
                            <asp:Label ID="txtBaseGridNC" runat="server" Text='<%# Eval("base", "{0:N2}") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridTemplateColumn HeaderText="IVA" HeaderStyle-Width="70px">
                        <ItemTemplate>
                            <asp:Label ID="txtValorAlIvaGridNC" runat="server" Text='<%# Eval("valorIva", "{0:N2}") % style="font-size:12px;">'></asp:Label>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>

                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" UniqueName="Editar"></telerik:GridButtonColumn>
                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Está seguro de eiminar el registro=?" ImageUrl="~/imagenes/delete.png" UniqueName="Eliminar"></telerik:GridButtonColumn>
                </Columns>
            </MasterTableView>
        </telerik:RadGrid>
    </div>

    <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" 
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
            </telerik:RadAjaxPanel>
            </div>
        </form>
    </div>
</body>
</html>
