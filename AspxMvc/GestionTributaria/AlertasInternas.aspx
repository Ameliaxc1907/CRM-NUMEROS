<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="AlertasInternas.aspx.cs" Inherits="AspxMvc.GestionTributaria.AlertasInternas" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title></title>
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
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
       <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
    <Scripts>
        <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
        <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
        <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
    </Scripts>
</telerik:RadScriptManager>

<telerik:RadAjaxManager ID="RadAjaxManager1" runat="server"></telerik:RadAjaxManager>
<telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>

<telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
    <div style="width: 95%; margin: 20px auto; background-color: #fff; border-radius: 8px; box-shadow: 0 4px 12px rgba(0,0,0,0.1); overflow: hidden; border: 1px solid #e2e8f0;">
        
        <div style="background-color: #6495ED; color: white; padding: 15px; text-align: center;">
            <h2 style="margin: 0; font-size: 1.5rem; font-weight: 600; letter-spacing: 1px;">ALERTAS INTERNAS</h2>
        </div>

        <div style="padding: 20px;">
            <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand" CssClass="modern-radgrid">
                <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                    <Columns>
                        <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="idEmisor" Display="false" UniqueName="idEmisor"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="idReceptor" Display="false" UniqueName="idReceptor"></telerik:GridBoundColumn>
                        
                        <telerik:GridBoundColumn DataField="Cliente" HeaderText="Cliente" SortExpression="Cliente" UniqueName="Cliente"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="EnviadoPor" HeaderText="Generado por" SortExpression="EnviadoPor" UniqueName="EnviadoPor"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="RecibidoPor" HeaderText="Para" SortExpression="RecibidoPor" UniqueName="RecibidoPor"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Servicio" HeaderText="Servicio" SortExpression="Servicio" UniqueName="Servicio"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="fechaEmisor" HeaderText="FECHA ORIGEN" SortExpression="fechaEmisor" UniqueName="fechaEmisor"></telerik:GridBoundColumn>
                        <telerik:GridTemplateColumn DataField="mensajeEmisor" HeaderText="MENSAJE" SortExpression="mensajeEmisor" UniqueName="mensajeEmisor"><ItemTemplate><%# Server.HtmlEncode(AspxMvc.GestionTributaria.HistorialDevueltasService.MensajeVisible(Convert.ToString(Eval("mensajeEmisor")))) %></ItemTemplate></telerik:GridTemplateColumn>
                        
                        <telerik:GridTemplateColumn DataField="RESPUESTA" HeaderText="RESPUESTA" SortExpression="RESPUESTA">
                            <ItemTemplate>
                                <asp:Label ID="txtRespuesta" runat="server" style="display:block; min-width: 150px; color: #475569; font-style: italic;" 
                                    Text='<%# DataBinder.Eval(Container, "DataItem.mensajeReceptor") %>'>
                                </asp:Label>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="Acción">
                            <ItemTemplate>
                                <asp:Button ID="btnReceptor" runat="server" Text="Responder" CommandName="MensajeReceptor" 
                                    style="background-color: #3b82f6; color: white; border: none; padding: 5px 12px; border-radius: 4px; cursor: pointer;" />
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="R. Leído">
                            <ItemTemplate>
                                <asp:CheckBox ID="chkLeido" runat="server" AutoPostBack="true" 
                                    Checked='<%# DataBinder.Eval(Container, "DataItem.respuestaLeido") %>' 
                                    ToolTip='<%# DataBinder.Eval(Container, "DataItem.sec") %>' 
                                    OnCheckedChanged="chkLeido_CheckedChanged" />
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="E. Leído">
                            <ItemTemplate>
                                <asp:CheckBox ID="chkemisorLeido" runat="server" AutoPostBack="true" 
                                    Checked='<%# DataBinder.Eval(Container, "DataItem.emisorLeido") %>' 
                                    ToolTip='<%# DataBinder.Eval(Container, "DataItem.sec") %>' 
                                    OnCheckedChanged="chkemisorLeido_CheckedChanged" />
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
    </div>
</telerik:RadAjaxPanel>

<telerik:RadWindow ID="RadWindow1" runat="server" Width="600px" Height="500px" Modal="true" Title="Redactar Respuesta" Behaviors="Close, Move">
    <ContentTemplate>
        <div style="padding: 20px; font-family: sans-serif;">
            <div style="background-color: #6495ED; color: white; padding: 10px; text-align: center; border-radius: 4px 4px 0 0;">
                <h3 style="margin: 0;">MENSAJE</h3>
            </div>
            <div style="padding: 15px; border: 1px solid #e2e8f0; border-top: none; background: #fff;">
                <asp:TextBox ID="txtEnvio" runat="server" TextMode="MultiLine" Height="200px" Width="100%" 
                    style="border: 1px solid #cbd5e1; border-radius: 4px; padding: 10px; font-family: inherit;" 
                    placeholder="Escriba su respuesta aquí..."></asp:TextBox>
                
                <div style="margin-top: 20px; text-align: center;">
                    <asp:Button ID="Button1" runat="server" Text="Enviar mensaje" OnClick="Button1_Click" 
                        style="background-color: #e8f2ff; color: #1e527a; border: none; padding: 10px 30px; border-radius: 4px; cursor: pointer; font-weight: bold;" />
                    <asp:Label ID="lblIdMensaje" runat="server" Visible="False"></asp:Label>
                </div>
            </div>
        </div>
    </ContentTemplate>
</telerik:RadWindow>
    </form>
</body>
</html>
