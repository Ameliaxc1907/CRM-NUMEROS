<%@ Page Title="Órdenes devoluciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ordenesdevoluciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.OrdenesDevoluciones" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
    <style>
        #odPage{width:100%;max-width:100%;margin:8px 0 34px;padding:0 12px;color:#0f172a;font-family:'Segoe UI',sans-serif;text-align:left}#odPage *{box-sizing:border-box}
        .od-card{background:#fff;border:1px solid #cce4f5;border-radius:10px;box-shadow:0 3px 14px rgba(2,132,199,.06)}.od-header{padding:18px 22px;margin-bottom:13px;border-top:4px solid #0284c7}
        .od-kicker{font-size:.7rem;font-weight:800;letter-spacing:.09em;color:#0284c7;text-transform:uppercase}.od-header h1{margin:3px 0;color:#0c4a6e;font-size:1.7rem}.od-header p{margin:0;color:#64748b;font-size:.84rem}
        .od-filters{display:grid;grid-template-columns:minmax(240px,1.6fr) minmax(110px,.75fr) minmax(125px,.8fr) minmax(155px,1fr) minmax(145px,.85fr) minmax(145px,.85fr) auto;gap:14px;padding:20px;margin-bottom:14px;align-items:end;border-radius:14px;background:linear-gradient(180deg,#fff,#f9fcff)}
        .od-field{min-width:0}.od-field label{display:block;margin-bottom:8px;color:#426079;font-size:.7rem;font-weight:700;letter-spacing:.025em;text-transform:uppercase}
        #odPage .od-filters .od-control{display:block;width:100%;max-width:none;min-width:0;height:44px!important;min-height:44px!important;margin:0!important;padding:0 12px!important;border:1px solid #cbdbe9!important;border-radius:10px!important;background:#fff!important;color:#263d53;font:400 13px 'Segoe UI',sans-serif;box-shadow:none!important;transition:border-color .15s,box-shadow .15s}
        #odPage .od-filters .od-control:focus{border-color:#3b82f6!important;outline:none!important;box-shadow:0 0 0 3px rgba(59,130,246,.12)!important}
        #odPage .od-filters .od-control::placeholder{color:#8193a8}
        .od-client-search{position:relative}.od-search-icon{position:absolute;left:13px;top:14px;width:16px;height:16px;color:#7290ad;pointer-events:none;z-index:1}
        #odPage .od-client-combo{display:block;width:100%!important;min-width:0;margin:0!important;padding:0!important;border:0!important;border-radius:10px!important;background:transparent!important;box-shadow:none!important}
        #odPage .od-client-combo .rcbInner{position:relative;height:44px!important;min-height:44px!important;padding:0 40px 0 38px!important;border:1px solid #cbdbe9!important;border-radius:10px!important;background:#fff!important;background-image:none!important;box-shadow:none!important}
        #odPage .od-client-combo .rcbInput{width:100%!important;height:42px!important;min-height:0!important;margin:0!important;padding:0!important;border:0!important;border-radius:0!important;background:transparent!important;box-shadow:none!important;outline:none!important;color:#263d53;font:400 13px 'Segoe UI',sans-serif!important}
        #odPage .od-client-combo .rcbEmptyMessage{color:#8193a8!important;font-style:normal!important}
        #odPage .od-client-combo .rcbActionButton{position:absolute!important;top:0!important;right:0!important;width:38px!important;height:42px!important;min-width:0!important;min-height:0!important;margin:0!important;padding:0!important;border:0!important;border-left:1px solid #e2eaf2!important;border-radius:0 9px 9px 0!important;background:#f1f6fc!important;background-image:none!important;color:#2563eb!important;box-shadow:none!important}
        #odPage .od-client-combo .rcbInner:focus-within{border-color:#3b82f6!important;box-shadow:0 0 0 3px rgba(59,130,246,.12)!important}
        #odPage .od-client-combo .rcbActionButton:hover{background:#e5effc!important}
        .od-filter-actions{display:flex;gap:7px}.od-btn{min-height:38px;border:1px solid #93c5dd;border-radius:6px;background:#fff;color:#0c4a6e;padding:8px 13px;font-weight:800;cursor:pointer}.od-btn.primary{background:#0565c7;color:#fff;border-color:#0565c7}
        #odPage .od-filter-actions{gap:9px}
        #odPage .od-filter-actions .od-btn{height:44px!important;min-height:44px!important;min-width:0!important;margin:0!important;padding:0 16px!important;border:1px solid #cbdbe9!important;border-radius:10px!important;background:#fff!important;color:#426079!important;font:600 13px 'Segoe UI',sans-serif!important;box-shadow:none!important}
        #odPage .od-filter-actions .od-btn.primary{border-color:#1769cf!important;background:#1769cf!important;color:#fff!important;box-shadow:0 3px 8px rgba(23,105,207,.16)!important}
        #odPage .od-filter-actions .od-btn:hover{filter:brightness(.96)}
        #odPage .od-filter-actions .od-btn:focus-visible{outline:3px solid #93c5fd;outline-offset:2px}
        .od-message{margin:0 0 12px;padding:10px 13px;border-radius:7px;font-size:.82rem;font-weight:700}.od-message.ok{background:#ecfdf5;border:1px solid #86efac;color:#166534}.od-message.error{background:#fef2f2;border:1px solid #fecaca;color:#991b1b}
        .od-table-card{overflow:hidden}.od-table-title{display:flex;justify-content:space-between;align-items:center;padding:13px 16px;background:#eaf6ff;border-bottom:1px solid #cce4f5;color:#075985;font-size:.86rem;font-weight:800}.od-table-scroll{overflow-x:auto;padding:0}
        .od-grid{width:100%;min-width:1725px;border-collapse:collapse;table-layout:fixed}.od-grid th{padding:9px 7px;background:#e6f3fa;color:#075985;border-bottom:1px solid #bddbed;font-size:.65rem;text-transform:uppercase;text-align:left;line-height:1.15}.od-grid td{padding:8px 7px;border-bottom:1px solid #e2e8f0;color:#334155;font-size:.72rem;vertical-align:top;line-height:1.25;overflow-wrap:anywhere}.od-grid tr:hover td{background:#f8fbfe}
        .od-grid .w-process{width:85px}.od-grid .w-person{width:110px}.od-grid .w-date{width:100px}.od-grid .w-code{width:65px}.od-grid .w-client{width:190px}.od-grid .w-service{width:155px}.od-grid .w-detail{width:190px}.od-grid .w-amount{width:115px}.od-grid .w-state{width:135px}.od-grid .w-return{width:105px}.od-grid .w-assign{width:145px}
        .od-select{width:100%;min-height:30px;border:1px solid #9dcce8;border-radius:5px;background:#fff;padding:4px 5px;color:#075985;font-size:.7rem;font-weight:700}.od-badge{display:inline-block;padding:3px 7px;border-radius:999px;background:#e0f2fe;color:#0369a1;font-weight:800;font-size:.65rem}
        .od-return summary{list-style:none;display:inline-block;padding:5px 8px;border:1px solid #7dd3fc;border-radius:5px;color:#0369a1;background:#fff;cursor:pointer;font-weight:800}.od-return summary::-webkit-details-marker{display:none}
        .od-return-backdrop{position:fixed;inset:0;z-index:999998;background:rgba(15,23,42,.62);backdrop-filter:blur(3px)}
        .od-return-card{position:fixed;top:50%;left:50%;z-index:999999;transform:translate(-50%,-50%);width:min(600px,calc(100vw - 32px));max-height:calc(100vh - 32px);overflow:auto;overflow-wrap:normal;background:#fff;border:1px solid #bfdbfe;border-radius:16px;box-shadow:0 24px 70px rgba(15,23,42,.28)}
        .od-return-header{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;padding:18px 20px;background:linear-gradient(135deg,#eff6ff,#e0f2fe);border-bottom:1px solid #dbeafe}.od-return-header strong{display:block;color:#0c4a6e;font-size:17px}.od-return-header span{display:block;margin-top:4px;color:#475569;font-size:12px}.od-return-close{border:0;background:transparent;color:#64748b;font-size:24px;line-height:1;cursor:pointer}
        .od-return-body{display:grid;gap:14px;padding:20px}.od-return-field label{display:block;margin-bottom:6px;color:#52677e;font-size:11px;font-weight:800;text-transform:uppercase}.od-return-card textarea{width:100%;min-height:86px;border:1px solid #bfd5e5;border-radius:8px;padding:10px 12px;resize:vertical;font-size:13px}.od-return-card .od-select{min-height:40px;border-color:#bfd5e5;border-radius:8px;padding:8px 11px;color:#0f172a;font-size:13px}.od-return-card .crm-history-link{display:inline-block;margin-top:6px}
        .od-return-footer{padding:15px 20px;border-top:1px solid #e2e8f0;background:#f8fafc}.od-return-footer .od-return-actions{grid-template-columns:repeat(3,minmax(0,1fr));margin:0}.od-return-footer .od-return-actions a{border-color:#93c5fd;background:#eff6ff;color:#075985}.od-return-cancel{display:block;margin:10px 0 0 auto;padding:7px 13px;border:1px solid #b8d3e6;border-radius:6px;background:#fff;color:#0c4a6e;font-weight:800;cursor:pointer}.od-return-actions{display:grid;gap:5px;margin-top:7px}.od-return-actions input,.od-return-actions a{display:block;width:100%;padding:6px;border:1px solid #fdba74;border-radius:5px;background:#fff7ed;color:#9a3412;text-align:center;font-size:.69rem;font-weight:800;text-decoration:none}
        @media(max-width:560px){.od-return-footer .od-return-actions{grid-template-columns:1fr}}
        .od-empty{padding:28px;text-align:center;color:#64748b}.od-pager{padding:10px}.od-pager table{margin:auto}.od-pager a,.od-pager span{display:inline-block;padding:5px 9px;margin:0 2px;border:1px solid #bae6fd;border-radius:5px;text-decoration:none}.od-pager span{background:#0565c7;color:#fff}
        @media(max-width:1450px){.od-filters{grid-template-columns:repeat(3,minmax(0,1fr))}.od-client-field{grid-column:span 2}.od-filter-actions{grid-column:span 2;justify-content:flex-end}}
        @media(max-width:900px){.od-filters{grid-template-columns:repeat(2,minmax(0,1fr));padding:16px}.od-filter-actions{grid-column:span 2}}
        @media(max-width:560px){.od-filters{grid-template-columns:minmax(0,1fr)}.od-client-field,.od-filter-actions{grid-column:span 1}.od-filter-actions .od-btn{flex:1}}
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <div id="odPage">
        <header class="od-card od-header">
            <div class="od-kicker">Gestión de procesos · Análisis</div>
            <h1>Órdenes devoluciones</h1>
            <p>Administre las solicitudes tributarias registradas desde Comercial sin mezclarlas con el flujo general.</p>
        </header>

        <asp:Panel ID="pnlMensaje" runat="server" Visible="false" CssClass="od-message"><asp:Label ID="lblMensaje" runat="server" /></asp:Panel>

        <section class="od-card od-filters" data-filtros-auto="1">
            <div class="od-field od-client-field"><label for="<%= txtCliente.ClientID %>_Input">Cliente / razón social</label><div class="od-client-search"><svg class="od-search-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5" /><path d="m16 16 4.5 4.5" /></svg><telerik:RadComboBox ID="txtCliente" runat="server" CssClass="od-client-combo" Width="100%" RenderMode="Lightweight" EnableLoadOnDemand="true" AllowCustomText="true" ShowMoreResultsBox="true" EmptyMessage="Buscar cliente o identificación..." OnItemsRequested="txtCliente_ItemsRequested" /></div></div>
            <div class="od-field"><label>N° proceso</label><asp:TextBox ID="txtProceso" runat="server" CssClass="od-control" placeholder="Ej. 10243" /></div>
            <div class="od-field"><label>Estado</label><asp:DropDownList ID="ddlEstado" runat="server" CssClass="od-control"><asp:ListItem Value="">Activas</asp:ListItem><asp:ListItem>PREANALISIS</asp:ListItem><asp:ListItem>PROCESAR</asp:ListItem><asp:ListItem>CANCELAR</asp:ListItem><asp:ListItem>FINALIZADO</asp:ListItem></asp:DropDownList></div>
            <div class="od-field"><label>Servicio</label><asp:DropDownList ID="ddlServicio" runat="server" CssClass="od-control" /></div>
            <div class="od-field"><label>Ingreso desde</label><asp:TextBox ID="txtDesde" runat="server" TextMode="Date" CssClass="od-control" /></div>
            <div class="od-field"><label>Ingreso hasta</label><asp:TextBox ID="txtHasta" runat="server" TextMode="Date" CssClass="od-control" /></div>
            <div class="od-filter-actions"><asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="od-btn" OnClick="btnLimpiar_Click" /><asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="od-btn primary" OnClick="btnConsultar_Click"  data-consultar-auto="1" CausesValidation="false"/></div>
        </section>

        <section class="od-card od-table-card">
            <div class="od-table-title"><span>Bandeja de órdenes en Análisis</span><asp:Label ID="lblCantidad" runat="server" CssClass="od-badge" /></div>
            <div class="od-table-scroll">
                <asp:GridView ID="gvOrdenes" runat="server" AutoGenerateColumns="false" CssClass="od-grid" GridLines="None" DataKeyNames="OrdenId,VentaId" AllowPaging="true" PageSize="20" OnPageIndexChanging="gvOrdenes_PageIndexChanging" OnRowDataBound="gvOrdenes_RowDataBound" OnRowCommand="gvOrdenes_RowCommand" EmptyDataText="No existen órdenes con los filtros seleccionados." PagerStyle-CssClass="od-pager">
                    <Columns>
                        <asp:BoundField DataField="Proceso" HeaderText="N° proceso" HeaderStyle-CssClass="w-process" ItemStyle-CssClass="w-process" />
                        <asp:BoundField DataField="Vendedor" HeaderText="Vendedor" HeaderStyle-CssClass="w-person" ItemStyle-CssClass="w-person" />
                        <asp:BoundField DataField="Ejecutivo" HeaderText="Ejecutivo" HeaderStyle-CssClass="w-person" ItemStyle-CssClass="w-person" />
                        <asp:BoundField DataField="Ingreso" HeaderText="Ingreso" DataFormatString="{0:dd/MM/yyyy}" HeaderStyle-CssClass="w-date" ItemStyle-CssClass="w-date" />
                        <asp:BoundField DataField="EntregaMax" HeaderText="Entrega máx." DataFormatString="{0:dd/MM/yyyy}" HeaderStyle-CssClass="w-date" ItemStyle-CssClass="w-date" />
                        <asp:BoundField DataField="Codigo" HeaderText="Cód." HeaderStyle-CssClass="w-code" ItemStyle-CssClass="w-code" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" HeaderStyle-CssClass="w-client" ItemStyle-CssClass="w-client" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" HeaderStyle-CssClass="w-service" ItemStyle-CssClass="w-service" />
                        <asp:TemplateField HeaderText="Detalle" HeaderStyle-CssClass="w-detail" ItemStyle-CssClass="w-detail"><ItemTemplate><%# FormatearDetalle(Eval("Detalle"), Eval("FechaDesde"), Eval("FechaHasta"), Eval("Especificaciones")) %></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="ValorSolicitado" HeaderText="Valor solicitado" DataFormatString="{0:N2}" HeaderStyle-CssClass="w-amount" ItemStyle-CssClass="w-amount" />
                        <asp:TemplateField HeaderText="Estado" HeaderStyle-CssClass="w-state" ItemStyle-CssClass="w-state"><ItemTemplate><asp:DropDownList ID="ddlEstadoFila" runat="server" CssClass="od-select" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoFila_SelectedIndexChanged"><asp:ListItem>PREANALISIS</asp:ListItem><asp:ListItem>PROCESAR</asp:ListItem><asp:ListItem>CANCELAR</asp:ListItem><asp:ListItem>FINALIZADO</asp:ListItem></asp:DropDownList></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Devolver para gestión" HeaderStyle-CssClass="w-return" ItemStyle-CssClass="w-return"><ItemTemplate>
                            <details class="od-return" onkeydown="if(event.key==='Escape')this.open=false"><summary>Devolver</summary>
                                <div class="od-return-backdrop" onclick="this.closest('details').open=false"></div>
                                <div class="od-return-card" role="dialog" aria-modal="true" aria-label="Devolución u observación">
                                    <div class="od-return-header"><div><strong>Devolución / Observación</strong><span>Seleccione el área que debe continuar la gestión.</span></div><button type="button" class="od-return-close" aria-label="Cerrar" onclick="this.closest('details').open=false">&times;</button></div>
                                    <div class="od-return-body">
                                        <div class="od-return-field"><label>Motivo u observación</label><asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" placeholder="Motivo de la devolución..." /><a href="#" class="crm-history-link" data-crm-historial='<%# Eval("VentaId") %>'>Historial</a></div>
                                        <div class="od-return-field"><label>Destinatario en Comercial</label><asp:DropDownList ID="ddlComercial" runat="server" CssClass="od-select" DataSourceID="dsComercial" DataTextField="usu_nombre" DataValueField="usu_secuencial" AppendDataBoundItems="true"><asp:ListItem Value="0">Todos</asp:ListItem></asp:DropDownList></div>
                                    </div>
                                    <div class="od-return-footer"><div class="od-return-actions"><asp:LinkButton ID="btnComercial" runat="server" CommandName="DevolverComercial" CommandArgument='<%# Eval("VentaId") %>'>Comercial</asp:LinkButton><asp:LinkButton ID="btnServicioCliente" runat="server" CommandName="DevolverServicio" CommandArgument='<%# Eval("VentaId") %>'>Servicio al Cliente</asp:LinkButton><asp:LinkButton ID="btnCobranza" runat="server" CommandName="DevolverCobranza" CommandArgument='<%# Eval("VentaId") %>'>Cobranza</asp:LinkButton></div><button type="button" class="od-return-cancel" onclick="this.closest('details').open=false">Cancelar</button></div>
                                </div>
                            </details>
                        </ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Asignación" HeaderStyle-CssClass="w-assign" ItemStyle-CssClass="w-assign"><ItemTemplate><asp:DropDownList ID="ddlAnalista" runat="server" CssClass="od-select" AutoPostBack="true" OnSelectedIndexChanged="ddlAnalista_SelectedIndexChanged" /></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Gestión" HeaderStyle-CssClass="w-return" ItemStyle-CssClass="w-return"><ItemTemplate>
                            <asp:LinkButton ID="btnGestionarOrden" runat="server" CssClass="od-btn" Text="Gestionar" CommandName="GestionarOrden" CommandArgument='<%# Eval("VentaId") %>' />
                            <asp:Panel ID="pnlGestionProcesar" runat="server"><details class="od-return"><summary>Gestionar</summary>
                                <div class="od-return-backdrop" onclick="this.closest('details').open=false"></div>
                                <section class="od-return-card" role="dialog" aria-modal="true" aria-label="Enviar a Cobranza">
                                    <div class="od-return-header"><strong>Enviar a Cobranza</strong><button type="button" class="od-return-close" aria-label="Cerrar" onclick="this.closest('details').open=false">&times;</button></div>
                                    <div class="od-return-body">Esta orden continuará directamente en Cobranza, conservando las reglas de pago de su servicio.</div>
                                    <div class="od-return-footer"><asp:LinkButton ID="btnEnviarProcesar" runat="server" CssClass="od-btn primary" Text="Enviar a Cobranza" CommandArgument='<%# Eval("VentaId") %>' OnClick="btnEnviarProcesar_Click" /><button type="button" class="od-return-cancel" onclick="this.closest('details').open=false">Cancelar</button></div>
                                </section>
                            </details></asp:Panel>
                        </ItemTemplate></asp:TemplateField>
                    </Columns>
                    <EmptyDataRowStyle CssClass="od-empty" />
                </asp:GridView>
            </div>
        </section>
        <asp:SqlDataSource ID="dsComercial" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT usu_secuencial,usu_nombre FROM Usuario WHERE usu_estado='A' AND tipoUsuario IN (2,3) ORDER BY usu_nombre" />
    </div>
</asp:Content>
