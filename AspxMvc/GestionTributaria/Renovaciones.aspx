<%@ Page Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Renovaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.Renovaciones" Title="Renovaciones" MaintainScrollPositionOnPostback="true" %>
<asp:Content ID="Head" ContentPlaceHolderID="head" runat="server">
    <style>
        .sc-renovaciones { color:#0f172a; padding:18px; font-family:'Segoe UI',-apple-system,BlinkMacSystemFont,sans-serif; }
        .sc-renovaciones .ren-card { background:#fff; border:1px solid #e2e8f0; border-radius:12px; padding:18px 20px; margin-bottom:16px; box-shadow:0 4px 14px rgba(15,23,42,.04); }
        .sc-renovaciones .ren-heading { background:#fff; border-top:4px solid #1e40af; display:flex; flex-direction:column; gap:4px; }
        .sc-renovaciones .ren-title-row { display:flex; align-items:center; gap:10px; }
        .sc-renovaciones .ren-title-icon { width:36px; height:36px; border-radius:10px; background:#eff6ff; color:#1e40af; display:inline-flex; align-items:center; justify-content:center; flex-shrink:0; }
        .sc-renovaciones h1 { margin:0; font-size:24px; font-weight:700; color:#0f172a; }
        .sc-renovaciones a { color:#1d4ed8; }
        .sc-renovaciones .ren-filters { display:grid; grid-template-columns:repeat(4,minmax(0,1fr)); gap:12px; align-items:end; }
        .sc-renovaciones label { display:block; margin-bottom:6px; font-size:11.5px; font-weight:700; color:#475569; text-transform:uppercase; letter-spacing:.03em; }
        .sc-renovaciones input[type=text],.sc-renovaciones input[type=month],.sc-renovaciones select { width:100%; min-height:38px; border:1px solid #cbd5e1; border-radius:8px; padding:7px 10px; box-sizing:border-box; font-size:13px; color:#0f172a; background:#fff; transition:border-color .15s, box-shadow .15s; }
        .sc-renovaciones input[type=text]:focus,.sc-renovaciones input[type=month]:focus,.sc-renovaciones select:focus { outline:none; border-color:#1d4ed8; box-shadow:0 0 0 3px rgba(29,78,216,.12); }
        .sc-renovaciones .RadAutoCompleteBox { width:100%!important; }
        .sc-renovaciones .RadAutoCompleteBox .racTokenList { min-height:38px!important; border:1px solid #cbd5e1!important; border-radius:8px!important; padding:4px 8px!important; background:#fff!important; box-shadow:none!important; }
        .sc-renovaciones .RadAutoCompleteBox .racInput { font-size:13px!important; color:#0f172a!important; }
        .sc-renovaciones .ren-button { display:inline-flex; align-items:center; justify-content:center; gap:6px; padding:8px 14px; min-height:38px; border:1px solid #cbd5e1; border-radius:8px; background:#fff; color:#1e293b; font-weight:600; font-size:13px; cursor:pointer; text-decoration:none; transition:all .15s; }
        .sc-renovaciones .ren-button:hover { background:#f8fafc; border-color:#94a3b8; }
        .sc-renovaciones .ren-primary { background:#1e40af; color:#fff; border-color:#1e40af; }
        .sc-renovaciones .ren-primary:hover { background:#1d4ed8; border-color:#1d4ed8; }
        .sc-renovaciones .RadGrid { border:none!important; background:transparent!important; font-family:inherit!important; }
        .sc-renovaciones .RadGrid .rgHeaderWrapper { background:#f8fafc!important; border-bottom:1px solid #e2e8f0!important; }
        .sc-renovaciones .RadGrid .rgHeader { background:#f8fafc!important; color:#475569!important; font-size:11px!important; font-weight:700!important; text-transform:uppercase!important; letter-spacing:.03em!important; padding:10px 12px!important; border:none!important; border-bottom:1px solid #e2e8f0!important; }
        .sc-renovaciones .RadGrid .rgRow td,.sc-renovaciones .RadGrid .rgAltRow td { padding:10px 12px!important; border:none!important; border-bottom:1px solid #f1f5f9!important; font-size:12.5px!important; color:#1e293b!important; background:#fff!important; }
        .sc-renovaciones .RadGrid .rgAltRow td { background:#fafcff!important; }
        .sc-renovaciones .RadGrid .rgRow:hover td,.sc-renovaciones .RadGrid .rgAltRow:hover td { background:#f1f5f9!important; }
        .sc-renovaciones .ren-pager-bar { display:flex; flex-wrap:wrap; align-items:center; justify-content:space-between; gap:12px; margin-top:14px; padding:10px 14px; background:#f8fafc; border:1px solid #e2e8f0; border-radius:10px; }
        .sc-renovaciones .ren-pager-nav { display:flex; flex-wrap:wrap; align-items:center; gap:4px; }
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn { display:inline-flex!important; align-items:center!important; justify-content:center!important; min-width:30px!important; height:30px!important; min-height:30px!important; padding:0 8px!important; margin:0!important; border:1px solid #dbe3ee!important; border-radius:6px!important; background:#ffffff!important; background-image:none!important; box-shadow:none!important; text-shadow:none!important; transform:none!important; color:#0f172a!important; font-family:inherit!important; font-size:12.5px!important; font-weight:600!important; line-height:1!important; cursor:pointer!important; transition:background-color .15s ease, border-color .15s ease, color .15s ease!important; }
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn:hover:not(:disabled):not(.is-active) { background:#eff6ff!important; background-image:none!important; border-color:#93c5fd!important; color:#1e40af!important; box-shadow:none!important; transform:none!important; }
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn:active:not(:disabled):not(.is-active) { background:#dbeafe!important; border-color:#60a5fa!important; color:#1e3a8a!important; transform:none!important; }
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn:focus-visible { outline:2px solid #1d4ed8!important; outline-offset:2px!important; }
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn.is-active,
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn.is-active:hover { background:#1e40af!important; background-image:none!important; border-color:#1e40af!important; color:#ffffff!important; box-shadow:none!important; cursor:default!important; }
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn:disabled { background:#f8fafc!important; background-image:none!important; border-color:#e2e8f0!important; color:#cbd5e1!important; box-shadow:none!important; opacity:1!important; cursor:not-allowed!important; }
        .sc-renovaciones .ren-pager-bar .ren-pager-nav button.ren-pager-btn svg { width:14px; height:14px; display:block; pointer-events:none; stroke:currentColor; }
        .sc-renovaciones .ren-pager-ellipsis { display:inline-flex; align-items:center; justify-content:center; min-width:22px; height:30px; color:#64748b; font-size:12.5px; font-weight:600; user-select:none; }
        .sc-renovaciones .ren-pager-meta { display:flex; flex-wrap:wrap; align-items:center; gap:14px; margin-left:auto; }
        .sc-renovaciones .ren-pager-size { display:inline-flex; align-items:center; gap:7px; font-size:12.5px; font-weight:600; color:#475569; }
        .sc-renovaciones select.ren-pager-select { width:auto; min-width:68px; min-height:32px; height:32px; padding:3px 26px 3px 10px; border:1px solid #cbd5e1; border-radius:7px; background:#fff; color:#0f172a; font-size:12.5px; font-weight:600; }
        .sc-renovaciones .ren-pager-summary { font-size:12.5px; font-weight:600; color:#475569; white-space:nowrap; }
        @media(max-width:768px) { .sc-renovaciones .ren-pager-bar { flex-direction:column; align-items:flex-start; } .sc-renovaciones .ren-pager-meta { margin-left:0; width:100%; justify-content:space-between; } }
        .sc-renovaciones .ren-actions { display:flex; gap:8px; flex-wrap:wrap; margin-top:18px; align-items:center; }
        .sc-renovaciones .ren-muted { color:#637b90; font-size:13px; }
        .sc-renovaciones .ren-message { display:block; padding:14px; margin-bottom:15px; background:#fff5dc; border-radius:9px; color:#704e08; }
        .sc-renovaciones .ren-scroll { overflow-x:auto; }
        .sc-renovaciones .RadGrid th.ren-centered,
        .sc-renovaciones .RadGrid td.ren-centered { text-align:center!important; vertical-align:middle!important; }
        .sc-renovaciones .ren-cell-actions { display:flex; flex-wrap:nowrap; align-items:center; justify-content:center; gap:6px; min-width:96px; }
        .sc-renovaciones .ren-cell-actions .ren-button { display:inline-flex; align-items:center; justify-content:center; flex:0 0 28px; width:28px; height:28px; padding:0; box-sizing:border-box; line-height:1; }
        .sc-renovaciones .ren-cell-actions svg { display:block; width:15px; height:15px; pointer-events:none; }
        .sc-renovaciones .ren-cell-actions .ren-inactivate { background:#fff6f5; border-color:#ebc3bf; color:#a7372c; }
        .sc-renovaciones .ren-cell-actions .ren-button:hover { filter:brightness(.96); }
        .sc-renovaciones .ren-cell-actions .ren-button:focus-visible { outline:2px solid #175eb8; outline-offset:2px; }
        .sc-renovaciones .ren-inactive td { background:#f1f1f3!important; color:#777; }
        .sc-renovaciones .ren-state { font-size:11px; font-weight:700; padding:5px 8px; background:#e7f2ff; border-radius:15px; white-space:nowrap; }
        .sc-renovaciones .ren-inactive .ren-state { background:#f8e8e8; color:#79595b; }
        .sc-renovaciones .ren-select label { display:none!important; }
        .sc-renovaciones .ren-select-header { display:inline-flex; align-items:center; justify-content:center; gap:6px; }
        .sc-renovaciones .ren-select input[type=checkbox] { position:static!important; display:inline-block!important; visibility:visible!important; opacity:1!important; width:18px!important; height:18px!important; clip:auto!important; clip-path:none!important; appearance:auto!important; accent-color:#075bbb; cursor:pointer; }
        .sc-renovaciones .ren-history-dialog { width:min(1100px,calc(100% - 40px)); max-height:85vh; padding:0; border:1px solid #cfe0ee; border-radius:16px; color:#15314f; box-shadow:0 24px 65px #0f2a4640; }
        .sc-renovaciones .ren-history-dialog::backdrop { background:#142f4c70; }
        .sc-renovaciones .ren-history-dialog[open] { display:flex; flex-direction:column; }
        .sc-renovaciones .ren-history-header { display:flex; align-items:center; justify-content:space-between; padding:16px 20px; background:#f0f7ff; border-bottom:1px solid #d8e6f2; }
        .sc-renovaciones .ren-history-body { overflow:auto; min-height:0; padding:20px; }
        .sc-renovaciones .ren-history-body table { border-collapse:collapse; width:100%; margin:12px 0 22px; font-size:12px; }
        .sc-renovaciones .ren-history-body td,.sc-renovaciones .ren-history-body th { border:1px solid #d8e6f2; padding:9px; text-align:left; }
        .sc-renovaciones .ren-history-body th { background:#edf5fc; }
        .RadWindow.ren-editor-window { padding:0!important; overflow:hidden; border:1px solid #cfe0ee!important; border-radius:18px!important; background:#fff!important; color:#15314f!important; font-family:'Segoe UI',sans-serif!important; box-shadow:0 24px 65px rgba(15,42,70,.25)!important; }
        .RadWindow.ren-editor-window .rwTitleBar { margin:0!important; border:0!important; border-bottom:1px solid #d8e6f2!important; border-radius:18px 18px 0 0!important; background:#f0f7ff!important; background-image:none!important; color:#153b5c!important; }
        .RadWindow.ren-editor-window .rwTitleWrapper { height:56px!important; padding:0 18px!important; box-sizing:border-box!important; display:flex; align-items:center; }
        .RadWindow.ren-editor-window .rwIcon { display:none!important; }
        .RadWindow.ren-editor-window .rwTitle { width:100%!important; padding:0 80px!important; box-sizing:border-box!important; color:#153b5c!important; font-family:'Segoe UI',sans-serif!important; font-size:16px!important; font-weight:700!important; line-height:1.4!important; text-align:center; }
        .RadWindow.ren-editor-window .rwCommands { display:flex; align-items:center; gap:8px; top:50%!important; right:16px!important; margin:0!important; transform:translateY(-50%); }
        .RadWindow.ren-editor-window .rwListItem { display:inline-flex; margin:0!important; }
        .RadWindow.ren-editor-window .rwCommandButton { display:inline-flex!important; align-items:center; justify-content:center; width:32px!important; height:32px!important; padding:0!important; box-sizing:border-box!important; border:1px solid #d3e2ef!important; border-radius:9px!important; color:#214a6c!important; background:#fff!important; background-image:none!important; cursor:pointer; }
        .RadWindow.ren-editor-window .rwCommandButton:hover { border-color:#a8c9e8!important; background:#e6f1fc!important; }
        .RadWindow.ren-editor-window .rwCommandButton:focus-visible { outline:2px solid #175eb8; outline-offset:2px; }
        .RadWindow.ren-editor-window .rwCloseButton:before { content:"\00d7"!important; font:26px/1 'Segoe UI',sans-serif!important; }
        .RadWindow.ren-editor-window .rwCloseButton:hover { color:#b33434!important; border-color:#f2cccc!important; background:#fff0f0!important; }
        .RadWindow.ren-editor-window .rwMaximizeButton:before { content:""!important; width:12px; height:11px; box-sizing:border-box; border:1.5px solid currentColor; border-radius:1px; }
        .RadWindow.ren-editor-window.rwMaximizedWindow .rwMaximizeButton:before { box-shadow:2px -2px 0 -1px #fff,2px -2px 0 0 currentColor; }
        .RadWindow.ren-editor-window .rwContent { padding:0!important; border:0!important; background:#fff!important; }
        @media(max-width:1100px) { .sc-renovaciones .ren-filters { grid-template-columns:1fr 1fr; } }
        @media(max-width:640px) { .sc-renovaciones .ren-filters { grid-template-columns:1fr; } }
    </style>
</asp:Content>
<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <div class="sc-renovaciones" data-editor-id="<%= ventanaEditarRenovacion.ClientID %>" data-refresh-id="<%= btnActualizarRenovaciones.ClientID %>" data-page-input-id="<%= hdnPaginaDestino.ClientID %>" data-page-btn-id="<%= btnCambiarPagina.ClientID %>">
        <div class="ren-card ren-heading">
            <span class="ren-muted" style="font-size:11px;font-weight:700;letter-spacing:.06em;">SERVICIO AL CLIENTE / SERVICIOS RECURRENTES</span>
            <div class="ren-title-row">
                <span class="ren-title-icon" aria-hidden="true">
                    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="23 4 23 10 17 10"></polyline><polyline points="1 20 1 14 7 14"></polyline><path d="M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15"></path></svg>
                </span>
                <h1><asp:Literal ID="litTitulo" runat="server" Mode="Encode" /></h1>
            </div>
            <p style="margin:4px 0 0;color:#64748b;font-size:13.5px;"><asp:Literal ID="litDescripcion" runat="server" Mode="Encode" /></p>
        </div>
        <asp:Label ID="lblMensaje" runat="server" CssClass="ren-message" Visible="false" />
        <asp:Panel ID="pnlBandeja" runat="server">
            <asp:Panel runat="server" CssClass="ren-card ren-filters" DefaultButton="btnConsultar">
                <div><asp:Label runat="server" AssociatedControlID="acbCliente" Text="Cliente o identificación" /><telerik:RadAutoCompleteBox ID="acbCliente" runat="server" InputType="Text" AllowCustomEntry="True" Width="100%" DropDownWidth="300" DataSourceID="SqlClientesRenovacion" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Escriba nombre o cédula/RUC..." OnDataSourceSelect="acbCliente_DataSourceSelect" /><asp:SqlDataSource ID="SqlClientesRenovacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT TOP 20 codCliente,nombreRazonSocial FROM CLIENTES WHERE estado='A' AND (nombreRazonSocial COLLATE Latin1_General_CI_AI LIKE @filtro OR numeroIdentificacion COLLATE Latin1_General_CI_AI LIKE @filtro)"><SelectParameters><asp:Parameter Name="filtro" DefaultValue="%" /></SelectParameters></asp:SqlDataSource><asp:HiddenField ID="hdnClienteId" runat="server" /></div>
                <div><asp:Label runat="server" AssociatedControlID="txtProceso" Text="Proceso original" /><asp:TextBox ID="txtProceso" runat="server" MaxLength="60" /></div>
                <div><asp:Label runat="server" AssociatedControlID="ddlServicio" Text="Servicio" /><asp:DropDownList ID="ddlServicio" runat="server" /></div>
                <div><asp:Label runat="server" AssociatedControlID="txtMes" Text="Mes de renovación" /><asp:TextBox ID="txtMes" runat="server" TextMode="Month" /></div>
                <div><asp:Label runat="server" AssociatedControlID="ddlPeriodicidad" Text="Periodicidad" /><asp:DropDownList ID="ddlPeriodicidad" runat="server">
                    <asp:ListItem Value="0">Todas</asp:ListItem><asp:ListItem Value="1">Mensual</asp:ListItem><asp:ListItem Value="2">Trimestral</asp:ListItem><asp:ListItem Value="6">Semestral</asp:ListItem><asp:ListItem Value="7">Anual</asp:ListItem>
                </asp:DropDownList></div>
                <div><asp:Label runat="server" AssociatedControlID="ddlEstado" Text="Estado" /><asp:DropDownList ID="ddlEstado" runat="server">
                    <asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="PENDIENTE">Pendiente</asp:ListItem><asp:ListItem Value="BORRADOR">Borrador</asp:ListItem><asp:ListItem Value="CONFIRMADA">Gestionado</asp:ListItem><asp:ListItem Value="INACTIVA">Inactivo</asp:ListItem><asp:ListItem Value="RENOVADA">Renovada</asp:ListItem>
                </asp:DropDownList></div>
                <div><asp:Label runat="server" AssociatedControlID="ddlResponsable" Text="Responsable" /><asp:DropDownList ID="ddlResponsable" runat="server" /></div>
                <asp:Button ID="btnConsultar" runat="server" Text="Consultar" OnClick="Consultar_Click" CssClass="ren-button ren-primary" />
            </asp:Panel>
            <div class="ren-card">
                <div class="ren-scroll">
                    <telerik:RadGrid ID="gridRenovaciones" runat="server" RenderMode="Lightweight" AutoGenerateColumns="false" AllowPaging="true" PageSize="15" OnNeedDataSource="Grid_NeedDataSource" OnItemCommand="Grid_ItemCommand" OnItemDataBound="Grid_ItemDataBound" Skin="Bootstrap">
                        <PagerStyle Visible="false" />
                        <MasterTableView DataKeyNames="Id,Elegible" NoMasterRecordsText="No hay renovaciones para estos filtros." PagerStyle-Visible="false"><Columns>
                            <telerik:GridTemplateColumn UniqueName="Seleccion" HeaderText="SELECCIÓN" HeaderStyle-CssClass="ren-centered" ItemStyle-CssClass="ren-centered">
                                <HeaderTemplate>
                                    <div class="ren-select-header" title="Seleccionar o desmarcar todos los registros visibles">
                                        <asp:CheckBox ID="chkSeleccionTodos" runat="server" CssClass="ren-select" AutoPostBack="true" OnCheckedChanged="SeleccionTodos_Changed" ToolTip="Seleccionar o desmarcar todos" />
                                        <span>SELECCIÓN</span>
                                    </div>
                                </HeaderTemplate>
                                <ItemTemplate>
                                    <asp:CheckBox ID="chkSeleccion" runat="server" CssClass="ren-select" AutoPostBack="true" OnCheckedChanged="Seleccion_Changed" ToolTip="Seleccionar renovación" />
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                            <telerik:GridBoundColumn DataField="Cliente" HeaderText="CLIENTE / RAZÓN SOCIAL" HtmlEncode="true" />
                            <telerik:GridBoundColumn DataField="Proceso" HeaderText="PROCESO ORIGINAL" HtmlEncode="true" />
                            <telerik:GridBoundColumn DataField="Servicio" HeaderText="SERVICIO" HtmlEncode="true" />
                            <telerik:GridBoundColumn DataField="Periodicidad" HeaderText="PERIODICIDAD" HtmlEncode="true" />
                            <telerik:GridBoundColumn UniqueName="InicioServicio" DataField="FechaInicio" HeaderText="INICIO DEL SERVICIO" DataFormatString="{0:dd/MM/yyyy}" />
                            <telerik:GridBoundColumn DataField="Periodo" HeaderText="MES DE RENOVACIÓN" DataFormatString="{0:MM/yyyy}" />
                            <telerik:GridBoundColumn DataField="ProximaRenovacion" HeaderText="PRÓXIMA RENOVACIÓN" DataFormatString="{0:dd/MM/yyyy}" />
                            <telerik:GridBoundColumn DataField="Responsable" HeaderText="RESPONSABLE" HtmlEncode="true" />
                            <telerik:GridTemplateColumn HeaderText="ESTADO" HeaderStyle-CssClass="ren-centered" ItemStyle-CssClass="ren-centered"><ItemTemplate><span class="ren-state"><%#: Eval("EstadoVisible") %></span></ItemTemplate></telerik:GridTemplateColumn>
                            <telerik:GridTemplateColumn UniqueName="Gestion" HeaderText="GESTIÓN" HeaderStyle-CssClass="ren-centered" ItemStyle-CssClass="ren-centered" HeaderStyle-Width="120px"><ItemTemplate>
                                <div class="ren-cell-actions">
                                    <asp:HyperLink ID="lnkEditar" runat="server" NavigateUrl='<%# Eval("RutaEditar") %>' ToolTip="Editar renovación" aria-label="Editar renovación" CssClass="ren-button ren-primary" onclick="return crmRenovacionesAbrir(this);" Visible='<%# Gestion && (Convert.ToString(Eval("Estado")) == "PENDIENTE" || Convert.ToString(Eval("Estado")) == "CONFIRMADA") && Convert.ToBoolean(Eval("Activa")) %>'><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m16 3 5 5-13 13H3v-5L16 3ZM13 6l5 5" /></svg></asp:HyperLink>
                                    <asp:LinkButton ID="btnActividad" runat="server" Visible='<%# Gestion %>' CommandName="Actividad" CssClass="ren-button ren-inactivate" ToolTip='<%# Convert.ToString(Eval("Estado")) == "INACTIVA" || !Convert.ToBoolean(Eval("Activa")) ? "Reactivar renovación" : "Inactivar renovación" %>' aria-label='<%# Convert.ToString(Eval("Estado")) == "INACTIVA" || !Convert.ToBoolean(Eval("Activa")) ? "Reactivar renovación" : "Inactivar renovación" %>'><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true"><path d="M12 3v9M6.3 5.7a9 9 0 1 0 11.4 0" /></svg></asp:LinkButton>
                                    <asp:LinkButton runat="server" CommandName="Historial" ToolTip="Historial de la renovación" aria-label="Historial de la renovación" CssClass="ren-button"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3 11a9 9 0 1 1 2.6 7M3 4v7h7M12 7v5l3 2" /></svg></asp:LinkButton>
                                </div>
                            </ItemTemplate></telerik:GridTemplateColumn>
                        </Columns></MasterTableView>
                    </telerik:RadGrid>
                </div>
                <asp:Panel ID="pnlPaginacion" runat="server" CssClass="ren-pager-bar" aria-label="Paginación de renovaciones">
                    <div class="ren-pager-nav">
                        <asp:Literal ID="litPaginacionBotones" runat="server" Mode="PassThrough" />
                    </div>
                    <div class="ren-pager-meta">
                        <div class="ren-pager-size">
                            <span>Mostrar</span>
                            <asp:DropDownList ID="ddlTamanoPagina" runat="server" AutoPostBack="true" OnSelectedIndexChanged="TamanoPagina_SelectedIndexChanged" CssClass="ren-pager-select" aria-label="Cantidad de registros por página">
                                <asp:ListItem Value="10">10</asp:ListItem>
                                <asp:ListItem Value="15" Selected="True">15</asp:ListItem>
                                <asp:ListItem Value="25">25</asp:ListItem>
                                <asp:ListItem Value="50">50</asp:ListItem>
                                <asp:ListItem Value="100">100</asp:ListItem>
                            </asp:DropDownList>
                            <span>registros</span>
                        </div>
                        <span class="ren-pager-summary"><asp:Literal ID="litPaginacionResumen" runat="server" Mode="Encode" /></span>
                    </div>
                    <asp:HiddenField ID="hdnPaginaDestino" runat="server" />
                    <asp:Button ID="btnCambiarPagina" runat="server" Text="" Style="display:none" CausesValidation="false" UseSubmitBehavior="false" OnClick="CambiarPagina_Click" />
                </asp:Panel>
                <script type="text/javascript">
                    window.crmRenovacionesIrPagina = function (paginaBaseCero) {
                        var input = document.getElementById('<%= hdnPaginaDestino.ClientID %>');
                        if (!input) return false;
                        var indice = parseInt(paginaBaseCero, 10);
                        if (isNaN(indice) || indice < 0) return false;
                        input.value = String(indice);
                        if (typeof window.__doPostBack === "function") {
                            window.__doPostBack('<%= btnCambiarPagina.UniqueID %>', '');
                        } else {
                            var boton = document.getElementById('<%= btnCambiarPagina.ClientID %>');
                            if (boton) boton.click();
                        }
                        return false;
                    };
                </script>
                <asp:Panel ID="pnlAccionesGestion" runat="server" CssClass="ren-actions">
                    <asp:Button ID="btnGuardarGestion" runat="server" Text="GUARDAR" OnClick="GuardarGestion_Click" CssClass="ren-button" />
                    <asp:Button ID="btnGestionar" runat="server" Text="GESTIONAR" OnClick="Gestionar_Click" CssClass="ren-button ren-primary" />
                    <span class="ren-muted">Solo puede seleccionar renovaciones en estado Gestionado. La selección se conserva por usuario.</span>
                </asp:Panel>
            </div>
        </asp:Panel>
        <asp:Panel ID="pnlActividad" runat="server" Visible="false" CssClass="ren-card">
            <h2><asp:Literal ID="litActividad" runat="server" Mode="Encode" /></h2>
            <asp:RadioButtonList ID="rblAlcance" runat="server"><asp:ListItem Value="PERIODO" Selected="true">Solo este período</asp:ListItem><asp:ListItem Value="SERIE">Esta recurrencia y todas sus renovaciones pendientes y futuras</asp:ListItem></asp:RadioButtonList>
            <asp:Button runat="server" Text="Aplicar" OnClick="Actividad_Click" CssClass="ren-button ren-primary" />
            <asp:Button runat="server" Text="Cancelar" OnClick="Cerrar_Click" CssClass="ren-button" />
        </asp:Panel>
        <dialog id="renHistorialDialog" class="ren-history-dialog" aria-labelledby="renHistorialTitulo">
            <div class="ren-history-header"><strong id="renHistorialTitulo">Historial de renovaciones</strong><button type="button" class="ren-button" onclick="document.getElementById('renHistorialDialog').close()" aria-label="Cerrar historial">Cerrar</button></div>
            <div class="ren-history-body">
                <asp:Literal ID="litHistorialContexto" runat="server" Mode="Encode" />
                <h3>Renovaciones del servicio</h3><asp:GridView ID="gridSerieHistorial" runat="server" AutoGenerateColumns="true" EmptyDataText="Sin renovaciones." />
                <h3>Acciones realizadas</h3><asp:GridView ID="gridHistorial" runat="server" AutoGenerateColumns="true" EmptyDataText="Sin movimientos." />
                <h3>Observaciones del borrador</h3><asp:Literal ID="litObservacionesHistorial" runat="server" Mode="Encode" />
            </div>
        </dialog>
        <asp:Button ID="btnActualizarRenovaciones" runat="server" Text="Actualizar bandeja" style="display:none" CausesValidation="false" UseSubmitBehavior="false" OnClick="ActualizarBandeja_Click" />
        <telerik:RadWindow ID="ventanaEditarRenovacion" runat="server" CssClass="ren-editor-window" RenderMode="Lightweight" Width="1400px" Height="850px" Modal="true" Title="Editar renovación" Behaviors="Close,Move,Resize,Maximize" VisibleStatusbar="false" ShowContentDuringLoad="false" ReloadOnShow="true" KeepInScreenBounds="true" OnClientClose="crmRenovacionesCerrar" />
    </div>
</asp:Content>
