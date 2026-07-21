<%@ Page Title="Gestión de cartera" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GestionCartera.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.GestionCartera" %>
<%@ Register Src="~/Controls/AccionesCobranza.ascx" TagPrefix="uc" TagName="AccionesCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        :root { --cartera-blue:#075ccf; --cartera-navy:#0b2c5f; --cartera-border:#dce6f2; --cartera-muted:#667892; --cartera-bg:#f5f8fc; }
        .cartera-page { padding:16px; color:#13233b; background:var(--cartera-bg); min-height:calc(100vh - 130px); }
        .cartera-head { display:flex; align-items:flex-start; justify-content:space-between; gap:16px; margin-bottom:14px; }
        .cartera-breadcrumb { color:#5d7190; font-size:12px; font-weight:700; margin-bottom:4px; }
        .cartera-head h1 { margin:0; color:#102b58; font-size:25px; line-height:1.15; font-weight:900; }
        .cartera-head p { margin:5px 0 0; color:#73839a; font-size:12px; }
        .cartera-note,.cartera-message { display:block; padding:10px 12px; border-radius:8px; margin-bottom:12px; font-size:12px; }
        .cartera-note { background:#fff8db; color:#6b5a09; border:1px solid #ecd46b; }
        .cartera-message { background:#ecfdf3; color:#17633c; border:1px solid #a7e1bd; }

        .kpi-grid { display:grid; grid-template-columns:repeat(6,minmax(0,1fr)); gap:9px; margin-bottom:12px; }
        .kpi-card { min-height:92px; padding:13px; border:1px solid var(--cartera-border); border-radius:10px; background:#fff; box-shadow:0 3px 12px rgba(15,43,84,.04); position:relative; overflow:hidden; }
        .kpi-card:after { content:""; position:absolute; width:54px; height:54px; border-radius:50%; right:-17px; bottom:-20px; background:currentColor; opacity:.07; }
        .kpi-title { font-size:10px; font-weight:800; color:#5e708a; min-height:25px; }
        .kpi-value { margin-top:3px; font-size:18px; line-height:1.1; font-weight:900; color:#102b58; }
        .kpi-count { margin-top:7px; font-size:10px; color:#7888a0; font-weight:700; }
        .kpi-total { color:#3977db; } .kpi-green { color:#2e9d5b; } .kpi-orange { color:#f2942f; }
        .kpi-red { color:#eb5757; } .kpi-purple { color:#8556dc; } .kpi-blue { color:#4c79e8; }

        .cartera-card { border:1px solid var(--cartera-border); border-radius:10px; background:#fff; box-shadow:0 4px 16px rgba(16,43,88,.045); }
        .filter-card { padding:12px; margin-bottom:12px; }
        .filter-grid { display:grid; grid-template-columns:2fr repeat(5,minmax(105px,1fr)); gap:9px; align-items:end; }
        .filter-secondary { display:grid; grid-template-columns:repeat(4,minmax(0,1fr)) 2fr auto; gap:9px; align-items:end; margin-top:9px; }
        .cartera-label { display:block; margin-bottom:4px; color:#5f718a; font-size:9px; font-weight:800; text-transform:uppercase; letter-spacing:.02em; }
        .cartera-input { width:100%; min-height:34px; border:1px solid #cfdaea; border-radius:7px; padding:7px 9px; background:#fff; color:#21324a; box-sizing:border-box; font-size:12px; }
        .cartera-input:focus { outline:0; border-color:#6ca4ed; box-shadow:0 0 0 3px rgba(7,92,207,.09); }
        .filter-checks { display:flex; gap:10px; align-items:center; min-height:34px; color:#4c607c; font-size:10px; white-space:nowrap; }
        .filter-actions { display:flex; gap:7px; }
        .cartera-btn { min-height:34px; padding:7px 13px; border:1px solid transparent; border-radius:7px; background:var(--cartera-blue); color:#fff; font-size:11px; font-weight:800; cursor:pointer; }
        .cartera-btn:hover { background:#064eae; }
        .cartera-btn.secondary { border-color:#cbd9ea; background:#fff; color:#49617f; }
        .cartera-btn.full { width:100%; min-height:39px; }

        .work-layout { display:grid; grid-template-columns:minmax(0,1fr) 292px; gap:12px; align-items:start; }
        .list-card { min-width:0; overflow:hidden; }
        .list-toolbar { display:flex; align-items:center; justify-content:space-between; gap:12px; min-height:42px; padding:0 12px; border-bottom:1px solid #e6edf6; }
        .list-tabs { display:flex; align-self:stretch; gap:18px; }
        .list-tab { display:flex; align-items:center; border-bottom:2px solid var(--cartera-blue); color:#164c96; font-size:11px; font-weight:800; }
        .list-count { color:#75869c; font-size:10px; font-weight:700; }
        .grid-wrap { overflow-x:auto; }
        .cartera-grid { width:100%; min-width:850px; border-collapse:collapse; }
        .cartera-grid th,.cartera-grid td { padding:9px 8px; border-bottom:1px solid #e8eef6; vertical-align:middle; font-size:10px; }
        .cartera-grid th { background:#f8fafd; color:#6c7d94; text-align:left; font-size:8px; font-weight:900; text-transform:uppercase; }
        .cartera-grid tr:hover td { background:#f8fbff; }
        .client-name { display:block; max-width:210px; color:#17365f; font-weight:900; }
        .client-id { display:block; margin-top:2px; color:#8290a4; font-size:9px; }
        .money { color:#153963; font-weight:900; white-space:nowrap; }
        .days { color:#e04d55; font-weight:900; }
        .priority { display:inline-flex; align-items:center; padding:3px 7px; border-radius:999px; font-size:8px; font-weight:900; }
        .priority.CRITICO { background:#ffe6e9; color:#bd2532; } .priority.ALTO { background:#fff0dc; color:#c46a0b; }
        .priority.MEDIO { background:#e9f1ff; color:#2766bf; } .priority.BAJO { background:#e8f8ee; color:#278349; }
        .bucket { display:inline-flex; padding:4px 7px; border-radius:5px; font-size:8px; font-weight:900; white-space:nowrap; }
        .bucket.bucket-current { background:#e9f8ee; color:#278349; } .bucket.bucket-30 { background:#eef8e8; color:#4c8c32; }
        .bucket.bucket-60 { background:#fff1df; color:#d47712; } .bucket.bucket-90 { background:#ffe9e7; color:#d24b43; }
        .bucket.bucket-older { background:#efe8ff; color:#7650bd; }
        .type-pill { display:inline-block; padding:3px 6px; border-radius:4px; background:#f0ecff; color:#6b4eae; font-size:8px; font-weight:800; }
        .dots-btn { width:29px; height:27px; padding:0; border:1px solid #d6e1ef; border-radius:6px; background:#fff; color:#45617f; font-size:17px; line-height:20px; cursor:pointer; }
        .dots-btn:hover { color:#075ccf; border-color:#83ace1; background:#f3f8ff; }
        .cartera-pager { padding:10px; text-align:center; }
        .cartera-pager a,.cartera-pager span { display:inline-block; min-width:25px; margin:0 2px; padding:5px; border:1px solid #d4dfed; border-radius:5px; color:#2560ac; font-size:10px; text-decoration:none; }
        .cartera-pager span { background:var(--cartera-blue); color:#fff; border-color:var(--cartera-blue); }

        .detail-card { position:sticky; top:12px; overflow:hidden; }
        .detail-head { display:flex; align-items:flex-start; justify-content:space-between; gap:10px; padding:13px 13px 10px; }
        .detail-avatar { width:34px; height:34px; border-radius:8px; background:#eaf2ff; color:#155fbf; display:flex; align-items:center; justify-content:center; font-size:17px; }
        .detail-client { flex:1; min-width:0; }
        .detail-client strong { display:block; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; color:#17365f; font-size:12px; }
        .detail-client small { display:block; margin-top:3px; color:#7c8ca2; font-size:9px; }
        .detail-tabs { display:grid; grid-template-columns:repeat(4,1fr); padding:0 9px; border-bottom:1px solid #e2eaf4; }
        .detail-tab { padding:8px 2px; border:0; border-bottom:2px solid transparent; background:transparent; color:#73839a; font-size:8px; font-weight:800; cursor:pointer; }
        .detail-tab.active { color:#075ccf; border-color:#075ccf; }
        .detail-panel { display:none; padding:12px; max-height:525px; overflow:auto; }
        .detail-panel.active { display:block; }
        .summary-grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:8px; }
        .summary-item { padding:9px; border:1px solid #e4ebf4; border-radius:7px; background:#fbfcfe; }
        .summary-item span { display:block; color:#7b899d; font-size:8px; font-weight:800; text-transform:uppercase; }
        .summary-item strong { display:block; margin-top:4px; color:#193a63; font-size:11px; word-break:break-word; }
        .detail-section-title { margin:13px 0 7px; color:#3b5270; font-size:9px; font-weight:900; text-transform:uppercase; }
        .detail-links { display:grid; grid-template-columns:repeat(2,1fr); gap:6px; }
        .detail-links a { padding:7px; border:1px solid #d7e2ef; border-radius:6px; background:#fff; color:#185fae; font-size:9px; font-weight:800; text-decoration:none; text-align:center; }
        .detail-links .cob-link-disabled { color:#9aa6b5; background:#f4f6f8; pointer-events:none; }
        .mini-grid { width:100%; border-collapse:collapse; }
        .mini-grid th,.mini-grid td { padding:7px 5px; border-bottom:1px solid #e6edf5; text-align:left; font-size:9px; }
        .mini-grid th { color:#78879b; font-size:8px; text-transform:uppercase; }
        .history-item { position:relative; padding:0 0 12px 17px; border-left:1px solid #dce6f3; }
        .history-item:before { content:""; position:absolute; left:-4px; top:2px; width:7px; height:7px; border-radius:50%; background:#075ccf; }
        .history-item strong { color:#183c68; font-size:10px; } .history-item time { float:right; color:#8390a2; font-size:8px; }
        .history-item p { margin:4px 0; color:#5f7086; font-size:9px; } .history-next { color:#167044; font-size:8px; font-weight:800; }
        .empty-detail { color:#7a8ba1; font-size:10px; text-align:center; padding:18px 5px; }

        .modal-mask { position:fixed; inset:0; z-index:10050; display:flex; align-items:center; justify-content:center; padding:18px; background:rgba(10,25,48,.48); }
        .action-modal { width:min(760px,96vw); max-height:92vh; overflow:auto; border-radius:13px; background:#fff; box-shadow:0 24px 70px rgba(5,22,50,.28); }
        .modal-head { display:flex; justify-content:space-between; gap:15px; padding:18px 20px 12px; border-bottom:1px solid #e5ebf4; }
        .modal-head h2 { margin:0; color:#172e52; font-size:18px; } .modal-head p { margin:5px 0 0; color:#6e7f96; font-size:11px; }
        .modal-close { width:32px; height:32px; border:0; background:#f2f5f9; border-radius:7px; color:#4e617c; font-size:18px; cursor:pointer; }
        .modal-body { padding:18px 20px 20px; }
        .action-options { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:8px; }
        .action-option { width:100%; padding:11px 12px; border:1px solid #dce5f1; border-radius:8px; background:#fff; color:#294563; text-align:left; font-size:11px; font-weight:800; cursor:pointer; }
        .action-option:hover { border-color:#77a7e7; background:#f4f8ff; color:#075ccf; }
        .action-icon { display:inline-flex; width:24px; height:24px; margin-right:8px; align-items:center; justify-content:center; border-radius:6px; background:#edf4ff; color:#075ccf; }
        .selected-action { display:flex; align-items:center; justify-content:space-between; gap:10px; padding:10px 12px; margin-bottom:12px; border-radius:8px; background:#eef5ff; color:#154f9a; font-size:11px; font-weight:800; }
        .modal-document { margin-bottom:12px; }
        .channel-link { display:inline-block; padding:8px 11px; margin-bottom:12px; border-radius:7px; background:#eaf3ff; color:#075ccf; font-size:10px; font-weight:900; text-decoration:none; }
        .modal-actions { display:flex; justify-content:flex-end; gap:8px; margin-top:12px; }

        @media(max-width:1280px){ .kpi-grid{grid-template-columns:repeat(3,1fr)} .filter-grid{grid-template-columns:repeat(3,1fr)} .filter-secondary{grid-template-columns:repeat(3,1fr)} }
        @media(max-width:980px){ .work-layout{grid-template-columns:1fr} .detail-card{position:static} .filter-secondary{grid-template-columns:repeat(2,1fr)} }
        @media(max-width:680px){ .cartera-page{padding:10px} .kpi-grid{grid-template-columns:repeat(2,1fr)} .filter-grid,.filter-secondary{grid-template-columns:1fr} .filter-checks{white-space:normal;flex-wrap:wrap} .action-options{grid-template-columns:1fr} }
    </style>
    <script type="text/javascript">
        function carteraTab(button, panelId) {
            var root = button.closest('.detail-card');
            var tabs = root.querySelectorAll('.detail-tab');
            var panels = root.querySelectorAll('.detail-panel');
            for (var i=0;i<tabs.length;i++) tabs[i].classList.remove('active');
            for (var j=0;j<panels.length;j++) panels[j].classList.remove('active');
            button.classList.add('active');
            document.getElementById(panelId).classList.add('active');
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cartera-page">
        <div class="cartera-head">
            <div>
                <div class="cartera-breadcrumb">Cobranzas&nbsp;&nbsp;/&nbsp;&nbsp;Gestión de cartera</div>
                <h1>Gestión de cartera</h1>
                <p>Prioriza clientes, consulta su deuda consolidada y registra cada acción de cobranza.</p>
            </div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cartera-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cartera-message" Visible="false"></asp:Label>

        <section class="kpi-grid" aria-label="Indicadores de cartera">
            <div class="kpi-card kpi-total"><div class="kpi-title">Total por cobrar</div><div class="kpi-value"><asp:Label ID="lblKpiTotal" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpiTotalClientes" runat="server" Text="0 clientes" /></div></div>
            <div class="kpi-card kpi-green"><div class="kpi-title">Vencido 0 - 30 días</div><div class="kpi-value"><asp:Label ID="lblKpi30" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpi30Clientes" runat="server" Text="0 clientes" /></div></div>
            <div class="kpi-card kpi-orange"><div class="kpi-title">Vencido 31 - 60 días</div><div class="kpi-value"><asp:Label ID="lblKpi60" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpi60Clientes" runat="server" Text="0 clientes" /></div></div>
            <div class="kpi-card kpi-red"><div class="kpi-title">Vencido 61 - 90 días</div><div class="kpi-value"><asp:Label ID="lblKpi90" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpi90Clientes" runat="server" Text="0 clientes" /></div></div>
            <div class="kpi-card kpi-purple"><div class="kpi-title">Más de 90 días</div><div class="kpi-value"><asp:Label ID="lblKpiOlder" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpiOlderClientes" runat="server" Text="0 clientes" /></div></div>
            <div class="kpi-card kpi-blue"><div class="kpi-title">Cobrado pendiente de facturar</div><div class="kpi-value"><asp:Label ID="lblKpiCollected" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpiCollectedClientes" runat="server" Text="0 clientes" /></div></div>
        </section>

        <section class="cartera-card filter-card" aria-label="Filtros de cartera">
            <div class="filter-grid">
                <div><label class="cartera-label" for="<%= txtCliente.ClientID %>">Buscar cliente</label><asp:TextBox ID="txtCliente" runat="server" CssClass="cartera-input" placeholder="Cliente, RUC o cédula" /><asp:Literal ID="litClientesDatalist" runat="server" /></div>
                <div><label class="cartera-label" for="<%= txtIdentificacion.ClientID %>">Identificación</label><asp:TextBox ID="txtIdentificacion" runat="server" CssClass="cartera-input" /></div>
                <div><label class="cartera-label" for="<%= ddlAntiguedad.ClientID %>">Antigüedad</label><asp:DropDownList ID="ddlAntiguedad" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todas</asp:ListItem><asp:ListItem Value="VIGENTE">Vigente</asp:ListItem><asp:ListItem Value="1-30">0 - 30 días</asp:ListItem><asp:ListItem Value="31-60">31 - 60 días</asp:ListItem><asp:ListItem Value="61-90">61 - 90 días</asp:ListItem><asp:ListItem Value="90+">Más de 90 días</asp:ListItem></asp:DropDownList></div>
                <div><label class="cartera-label" for="<%= ddlEstado.ClientID %>">Estado</label><asp:DropDownList ID="ddlEstado" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem>PENDIENTE</asp:ListItem><asp:ListItem>EN_GESTION</asp:ListItem><asp:ListItem>PROMESA_ACTIVA</asp:ListItem><asp:ListItem>PROMESA_INCUMPLIDA</asp:ListItem><asp:ListItem>ACUERDO_ACTIVO</asp:ListItem><asp:ListItem>ACUERDO_INCUMPLIDO</asp:ListItem><asp:ListItem>SUSPENDIDO</asp:ListItem><asp:ListItem>COBRADO_PARCIAL</asp:ListItem><asp:ListItem>DISPUTA</asp:ListItem></asp:DropDownList></div>
                <div><label class="cartera-label" for="<%= ddlTipoCliente.ClientID %>">Tipo de cliente</label><asp:DropDownList ID="ddlTipoCliente" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="NATURAL">Natural</asp:ListItem><asp:ListItem Value="JURIDICA">Jurídica</asp:ListItem></asp:DropDownList></div>
                <div><label class="cartera-label" for="<%= ddlResponsable.ClientID %>">Asesor comercial</label><asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cartera-input" /></div>
            </div>
            <div class="filter-secondary">
                <div><label class="cartera-label" for="<%= ddlMorosidad.ClientID %>">Morosidad</label><asp:DropDownList ID="ddlMorosidad" runat="server" CssClass="cartera-input" /></div>
                <div><label class="cartera-label" for="<%= txtFechaDesde.ClientID %>">Vence desde</label><asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="cartera-input" /></div>
                <div><label class="cartera-label" for="<%= txtFechaHasta.ClientID %>">Vence hasta</label><asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="cartera-input" /></div>
                <div class="filter-checks"><asp:CheckBox ID="chkConPromesa" runat="server" Text="Con promesa" /><asp:CheckBox ID="chkConAcuerdo" runat="server" Text="Con acuerdo" /><asp:CheckBox ID="chkSinGestion" runat="server" Text="Sin gestión reciente" /></div>
                <div></div>
                <div class="filter-actions"><asp:Button ID="btnLimpiarFiltros" runat="server" Text="Limpiar" CssClass="cartera-btn secondary" OnClick="btnLimpiarFiltros_Click" /><asp:Button ID="btnFiltrar" runat="server" Text="Aplicar filtros" CssClass="cartera-btn" OnClick="btnFiltrar_Click" /></div>
            </div>
        </section>

        <div class="work-layout">
            <section class="cartera-card list-card">
                <div class="list-toolbar"><div class="list-tabs"><span class="list-tab">Clientes que requieren gestión</span></div><asp:Label ID="lblResultados" runat="server" CssClass="list-count" /></div>
                <div class="grid-wrap">
                    <asp:GridView ID="gvCartera" runat="server" AutoGenerateColumns="False" DataKeyNames="IdCliente" CssClass="cartera-grid" AllowPaging="true" PageSize="12" EmptyDataText="No se encontraron clientes con los filtros seleccionados." OnRowCommand="gvCartera_RowCommand" OnPageIndexChanging="gvCartera_PageIndexChanging">
                        <PagerSettings Mode="NumericFirstLast" FirstPageText="‹" LastPageText="›" PageButtonCount="4" /><PagerStyle CssClass="cartera-pager" HorizontalAlign="Center" />
                        <Columns>
                            <asp:TemplateField HeaderText="Prioridad"><ItemTemplate><span class='priority <%# Eval("NivelPrioridad") %>'><%# Eval("NivelPrioridad") %></span></ItemTemplate></asp:TemplateField>
                            <asp:TemplateField HeaderText="Cliente"><ItemTemplate><span class="client-name"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></span><span class="client-id"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Identificacion"))) %></span></ItemTemplate></asp:TemplateField>
                            <asp:TemplateField HeaderText="Tipo"><ItemTemplate><span class="type-pill"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("TipoCliente"))) %></span></ItemTemplate></asp:TemplateField>
                            <asp:BoundField DataField="SaldoActual" HeaderText="Saldo actual" DataFormatString="{0:C2}" ItemStyle-CssClass="money" />
                            <asp:BoundField DataField="FechaVencimiento" HeaderText="Vencimiento" DataFormatString="{0:dd/MM/yyyy}" NullDisplayText="-" />
                            <asp:BoundField DataField="DiasMora" HeaderText="Días mora" ItemStyle-CssClass="days" />
                            <asp:TemplateField HeaderText="Estado"><ItemTemplate><span class='bucket <%# CssRango(Eval("RangoAntiguedad")) %>'><%# TextoRango(Eval("RangoAntiguedad")) %></span></ItemTemplate></asp:TemplateField>
                            <asp:BoundField DataField="ResponsableCobranza" HeaderText="Asesor" />
                            <asp:BoundField DataField="ServiciosPendientes" HeaderText="Servicios" />
                            <asp:TemplateField HeaderText="Detalle"><ItemTemplate><asp:LinkButton ID="btnDetalle" runat="server" Text="⋯" ToolTip="Ver detalle del cliente" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("IdCliente") + "|" + Eval("IdDocumentoCartera") %>' CssClass="dots-btn" /></ItemTemplate></asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <aside class="cartera-card detail-card">
                <asp:HiddenField ID="hfDocumentoSeleccionado" runat="server" /><asp:HiddenField ID="hfClienteSeleccionado" runat="server" /><asp:HiddenField ID="hfAccionSeleccionada" runat="server" />
                <div class="detail-head"><div class="detail-avatar">▦</div><div class="detail-client"><strong><asp:Label ID="lblCliente" runat="server" Text="Seleccione un cliente" /></strong><small>RUC / Cédula: <asp:Label ID="lblIdentificacion" runat="server" Text="-" /></small></div></div>
                <div class="detail-tabs">
                    <button type="button" class="detail-tab active" onclick="carteraTab(this,'carteraResumen')">Resumen</button>
                    <button type="button" class="detail-tab" onclick="carteraTab(this,'carteraServicios')">Servicios</button>
                    <button type="button" class="detail-tab" onclick="carteraTab(this,'carteraHistorial')">Historial</button>
                    <button type="button" class="detail-tab" onclick="carteraTab(this,'carteraAcciones')">Acciones</button>
                </div>
                <div id="carteraResumen" class="detail-panel active">
                    <div class="summary-grid">
                        <div class="summary-item"><span>Saldo actual</span><strong><asp:Label ID="lblSaldo" runat="server" Text="$ 0,00" /></strong></div>
                        <div class="summary-item"><span>Días de mora</span><strong><asp:Label ID="lblDiasMora" runat="server" Text="0" /></strong></div>
                        <div class="summary-item"><span>Vencimiento más antiguo</span><strong><asp:Label ID="lblVencimiento" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Estado</span><strong><asp:Label ID="lblMorosidad" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Tipo de cliente</span><strong><asp:Label ID="lblTipoClienteDetalle" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Servicios a cobrar</span><strong><asp:Label ID="lblTotalServicios" runat="server" Text="0" /></strong></div>
                        <div class="summary-item"><span>Asesor comercial</span><strong><asp:Label ID="lblResponsableDetalle" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Última gestión</span><strong><asp:Label ID="lblUltimaGestion" runat="server" Text="-" /></strong></div>
                    </div>
                    <div class="detail-section-title">Contacto y documentos</div>
                    <div class="detail-links"><asp:HyperLink ID="hlTelefono" runat="server" Text="Llamar" Target="_blank" /><asp:HyperLink ID="hlWhatsapp" runat="server" Text="WhatsApp" Target="_blank" /><asp:HyperLink ID="hlCorreo" runat="server" Text="Correo" Target="_blank" /><asp:HyperLink ID="hlEstadoCuenta" runat="server" Text="Estado de cuenta" /><asp:HyperLink ID="hlRegistrarPago" runat="server" Text="Registrar pago" /></div>
                </div>
                <div id="carteraServicios" class="detail-panel">
                    <div class="detail-section-title">Servicios a cobrar</div>
                    <asp:GridView ID="gvDocumentosCliente" runat="server" AutoGenerateColumns="False" CssClass="mini-grid" EmptyDataText="No hay servicios pendientes."><Columns><asp:BoundField DataField="NumeroDocumento" HeaderText="Servicio" /><asp:BoundField DataField="SaldoPendiente" HeaderText="Valor" DataFormatString="{0:C2}" /><asp:BoundField DataField="FechaVencimiento" HeaderText="Vence" DataFormatString="{0:dd/MM/yyyy}" /></Columns></asp:GridView>
                </div>
                <div id="carteraHistorial" class="detail-panel">
                    <div class="detail-section-title">Historial de gestiones</div>
                    <asp:Repeater ID="rpHistorial" runat="server"><ItemTemplate><article class="history-item"><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("TipoGestion"))) %> · <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Resultado"))) %></strong><time><%# Eval("FechaGestion", "{0:dd/MM/yy HH:mm}") %></time><p><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Observacion"))) %></p><span class="history-next"><%# FormatearProximaGestion(Eval("ProximaFechaGestion")) %></span></article></ItemTemplate></asp:Repeater>
                    <asp:Label ID="lblHistorialVacio" runat="server" CssClass="empty-detail" Text="Aún no existen gestiones registradas para este cliente." />
                </div>
                <div id="carteraAcciones" class="detail-panel"><p class="empty-detail">Registra una llamada, mensaje, correo, acuerdo, recordatorio u otra gestión para el cliente seleccionado.</p><asp:Button ID="btnAbrirAcciones" runat="server" Text="Ir a acciones  →" CssClass="cartera-btn full" OnClick="btnAbrirAcciones_Click" /></div>
            </aside>
        </div>

        <asp:Panel ID="pnlActionModal" runat="server" Visible="false" CssClass="modal-mask">
            <div class="action-modal" role="dialog" aria-modal="true" aria-labelledby="modalActionTitle">
                <div class="modal-head"><div><h2 id="modalActionTitle">Acciones para: <asp:Label ID="lblClienteAccion" runat="server" /></h2><p>Selecciona una acción y registra el resultado de la gestión.</p></div><asp:Button ID="btnCerrarAcciones" runat="server" Text="×" CssClass="modal-close" OnClick="btnCerrarAcciones_Click" CausesValidation="false" /></div>
                <div class="modal-body">
                    <asp:Panel ID="pnlSeleccionAccion" runat="server">
                        <div class="detail-section-title">Seleccionar acción</div>
                        <div class="action-options">
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="LLAMADA" OnCommand="Accion_Command"><span class="action-icon">☎</span>Llamar</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="WHATSAPP" OnCommand="Accion_Command"><span class="action-icon">◉</span>Mensaje WhatsApp</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="CORREO" OnCommand="Accion_Command"><span class="action-icon">✉</span>Enviar correo</asp:LinkButton>
                            <asp:LinkButton ID="btnAccionSuspension" runat="server" CssClass="action-option" CommandArgument="SUSPENSION" OnCommand="Accion_Command"><span class="action-icon">Ⅱ</span>Suspender servicio</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="ACUERDO" OnCommand="Accion_Command"><span class="action-icon">◇</span>Acuerdo de pago</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="RECORDATORIO" OnCommand="Accion_Command"><span class="action-icon">♧</span>Generar recordatorio</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="ESTADO_CUENTA" OnCommand="Accion_Command"><span class="action-icon">▤</span>Enviar estado de cuenta</asp:LinkButton>
                            <asp:LinkButton ID="btnAccionFacturar" runat="server" CssClass="action-option" CommandArgument="REGISTRAR_PAGO" OnCommand="Accion_Command"><span class="action-icon">▣</span>Facturar cobro / registrar pago</asp:LinkButton>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="pnlRegistroAccion" runat="server" Visible="false">
                        <div class="selected-action"><span>Acción seleccionada: <asp:Label ID="lblAccionSeleccionada" runat="server" /></span><asp:LinkButton ID="btnCambiarAccion" runat="server" Text="Cambiar" OnClick="btnCambiarAccion_Click" /></div>
                        <div class="modal-document"><label class="cartera-label" for="<%= ddlDocumentoAccion.ClientID %>">Servicio relacionado</label><asp:DropDownList ID="ddlDocumentoAccion" runat="server" CssClass="cartera-input" /></div>
                        <asp:HyperLink ID="hlEjecutarCanal" runat="server" CssClass="channel-link" Visible="false" Target="_blank" />
                        <uc:AccionesCobranza ID="accionesCobranza" runat="server" />
                        <div class="modal-actions"><asp:Button ID="btnCancelarAccion" runat="server" Text="Cancelar" CssClass="cartera-btn secondary" OnClick="btnCerrarAcciones_Click" CausesValidation="false" /><asp:Button ID="btnGuardarAccion" runat="server" Text="Guardar gestión" CssClass="cartera-btn" OnClick="btnGuardarAccion_Click" /></div>
                    </asp:Panel>
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
