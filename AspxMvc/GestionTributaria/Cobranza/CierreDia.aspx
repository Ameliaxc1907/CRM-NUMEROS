<%@ Page Title="Cierre del dia" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="CierreDia.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.CierreDia" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { max-width:1420px;margin:0 auto;padding:28px;background:radial-gradient(circle at 92% 0,#dff3fb 0,transparent 25%),linear-gradient(145deg,#f8fcfe,#edf5f8);color:#163447; }
        .cob-page-header { position:relative;display:flex;align-items:center;gap:16px;margin:0 0 20px;padding:22px 24px;overflow:hidden;border:1px solid #d7e8ef;border-radius:18px;background:linear-gradient(110deg,#fff 0%,#f5fbfd 65%,#e7f4f9 100%);box-shadow:0 13px 28px rgba(26,73,98,.09); }.cob-page-header:after { content:'';position:absolute;right:-38px;top:-52px;width:170px;height:170px;border:28px solid rgba(23,96,135,.07);border-radius:50%; }
        .cob-page-icon { position:relative;z-index:1;width:52px;height:52px;display:flex;align-items:center;justify-content:center;border-radius:15px;background:linear-gradient(145deg,#176087,#2784ae);color:#fff;font-size:23px;box-shadow:0 9px 18px rgba(23,96,135,.24); }
        .cob-simple-page h1 { position:relative;z-index:1;margin:0;color:#14394f;font-size:28px;font-weight:900;letter-spacing:-.5px; }.cob-page-header p { position:relative;z-index:1;margin:5px 0 0;color:#5f7b8d;font-size:13px; }
        .cob-simple-card { border:1px solid #d7e5ec;border-radius:15px;background:#fff;padding:20px;margin-bottom:18px;box-shadow:0 9px 21px rgba(28,74,99,.06); }
        .cob-filter-card { position:relative;overflow:hidden;border-top:3px solid #176087;background:linear-gradient(115deg,#fff,#f9fcfd); }.cob-filter-card:before { content:'';position:absolute;right:-30px;bottom:-42px;width:170px;height:110px;border-radius:50%;background:rgba(31,133,174,.06); }.cob-filter-heading { position:relative;z-index:1;display:flex;align-items:center;gap:10px;margin:0 0 17px;color:#163447;font-weight:850;font-size:16px; }.cob-filter-heading i { width:32px;height:32px;display:inline-flex;align-items:center;justify-content:center;border-radius:9px;background:#e1f2f8;color:#176087; }
        .cob-note { display:block;padding:11px 13px;border-radius:9px;margin-bottom:14px;font-size:13px;background:#fff8db;color:#6b5a09;border:1px solid #ecd46b; }.cob-success { background:#ebfff2;color:#0f5c31;border-color:#b8e8c8; }
        .cob-form-grid { position:relative;z-index:1;display:grid;grid-template-columns:minmax(190px,.85fr) minmax(220px,.85fr) auto auto;gap:14px;align-items:end; }.cob-field { padding:11px 12px 12px;border:1px solid #e0ebf0;border-radius:11px;background:#fff;box-shadow:0 3px 9px rgba(28,74,99,.025); }.cob-form-action { padding-top:0;align-self:stretch;display:flex;align-items:end; }.cob-form-full { grid-column:1 / -1;padding:12px;border:1px solid #e0ebf0;border-radius:11px;background:rgba(255,255,255,.8); }
        .cob-label { display:block;margin-bottom:6px;color:#476375;font-size:11px;font-weight:800;text-transform:uppercase;letter-spacing:.04em; }.cob-input { width:100%;min-height:42px;border:1px solid #c8d9e3;border-radius:9px;padding:8px 11px;box-sizing:border-box;background:#fbfdfe;color:#163447;transition:border-color .18s,box-shadow .18s; }.cob-input:focus { outline:0;border-color:#4d97bb;box-shadow:0 0 0 3px rgba(23,96,135,.10); }.cob-textarea { min-height:88px;resize:vertical; }
        .cob-btn { width:100%;min-height:43px;padding:9px 18px;border:1px solid #176087;border-radius:10px;background:linear-gradient(135deg,#176087,#267fa6);color:#fff;font-weight:800;cursor:pointer;box-shadow:0 6px 13px rgba(23,96,135,.20);transition:transform .18s,box-shadow .18s; }.cob-btn:hover { transform:translateY(-2px);box-shadow:0 10px 18px rgba(23,96,135,.25); }.cob-btn-secondary { background:#f4fafc;color:#176087;border-color:#b9d3e2;box-shadow:none; }
        .cob-kpi-grid { display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:15px;margin:20px 0; }.cob-kpi-card { position:relative;overflow:hidden;min-height:96px;border:1px solid #d7e5ec;border-radius:15px;background:linear-gradient(145deg,#fff,#f8fcfd);padding:18px 68px 16px 18px;box-shadow:0 9px 18px rgba(28,74,99,.06);transition:transform .18s,box-shadow .18s; }.cob-kpi-card:hover { transform:translateY(-3px);box-shadow:0 14px 23px rgba(28,74,99,.11); }.cob-kpi-card:before { content:'';position:absolute;left:0;top:0;bottom:0;width:5px;background:#176087; }.cob-kpi-card:after { position:absolute;right:17px;top:17px;width:37px;height:37px;display:flex;align-items:center;justify-content:center;border-radius:12px;background:#e1f2f8;color:#176087;font-size:19px;font-weight:900;box-shadow:inset 0 0 0 1px rgba(23,96,135,.08);content:'$'; }.cob-kpi-card:nth-child(2) { background:linear-gradient(145deg,#fff,#f4fcf8); }.cob-kpi-card:nth-child(2):before { background:#1b9c75; }.cob-kpi-card:nth-child(2):after { content:'↗';color:#1b9c75;background:#e2f7ee; }.cob-kpi-card:nth-child(3) { background:linear-gradient(145deg,#fff,#f6f7ff); }.cob-kpi-card:nth-child(3):before { background:#5b65d8; }.cob-kpi-card:nth-child(3):after { content:'◷';color:#5b65d8;background:#eaedff; }.cob-kpi-card:nth-child(4) { background:linear-gradient(145deg,#fff,#fff9ef); }.cob-kpi-card:nth-child(4):before { background:#d98716; }.cob-kpi-card:nth-child(4):after { content:'!';color:#d98716;background:#fff1d5; }.cob-kpi-card:nth-child(5):after { content:'✓'; }.cob-kpi-card:nth-child(6):after { content:'◉'; }.cob-kpi-card:nth-child(7):after { content:'→'; }.cob-kpi-card strong { display:block;color:#607180;font-size:10px;text-transform:uppercase;letter-spacing:.05em;margin-bottom:10px;line-height:1.35; }.cob-kpi-card span { display:block;color:#14394f;font-size:27px;font-weight:900;letter-spacing:-.4px; }
        .cob-detail-card { position:relative;padding:0;overflow:hidden;border-left:4px solid #176087; }.cob-detail-card:before { content:'';position:absolute;right:-35px;top:-70px;width:140px;height:140px;border-radius:50%;background:rgba(23,96,135,.045); }.cob-detail-card.cob-detail-gestiones { border-left-color:#5b65d8; }.cob-detail-card.cob-detail-pendientes { border-left-color:#d98716; }.cob-detail-card.cob-detail-historial { border-left-color:#1b9c75; }.cob-detail-card .cob-card-title { position:relative;z-index:1;display:flex;align-items:center;gap:8px;margin:0;padding:18px 20px 5px;color:#163447;font-size:16px;font-weight:850; }.cob-detail-card .cob-card-title:before { content:'▤';color:#176087;font-size:20px; }.cob-detail-card.cob-detail-gestiones .cob-card-title:before { content:'✓';color:#5b65d8; }.cob-detail-card.cob-detail-pendientes .cob-card-title:before { content:'◷';color:#d98716; }.cob-detail-card.cob-detail-historial .cob-card-title:before { content:'↺';color:#1b9c75; }.cob-card-subtitle { position:relative;z-index:1;margin:0;padding:0 20px 15px;color:#607180;font-size:12px;border-bottom:1px solid #e5eef3; }.cob-grid { position:relative;z-index:1;width:100%;border-collapse:collapse; }.cob-grid th,.cob-grid td { padding:11px 20px;border-bottom:1px solid #e8eff4;font-size:12px;vertical-align:top; }.cob-grid th { background:#f3f8fa;color:#365062;text-align:left;font-size:10px;font-weight:800;text-transform:uppercase;letter-spacing:.05em; }.cob-grid tr:last-child td { border-bottom:0; }.cob-grid tr:hover td { background:#f7fbfd; }
        @media (max-width:1100px) { .cob-kpi-grid { grid-template-columns:repeat(2,minmax(0,1fr)); }.cob-form-grid { grid-template-columns:repeat(2,minmax(0,1fr)); }.cob-form-action { padding-top:0; } }
        @media (max-width:700px) { .cob-simple-page { padding:14px; }.cob-page-header { padding:15px; }.cob-page-icon { width:40px;height:40px; }.cob-simple-page h1 { font-size:22px; }.cob-form-grid,.cob-kpi-grid { grid-template-columns:1fr; }.cob-form-full { grid-column:auto; }.cob-btn { width:100%; }.cob-detail-card { overflow-x:auto; }.cob-grid { min-width:620px; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-header"><div class="cob-page-icon"><i class="fa fa-check-square-o"></i></div><div><h1>Cierre del dia</h1><p>Consulta los resultados de la jornada y guarda el cierre con una observación.</p></div></div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblCierreWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-note cob-success" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-filter-card">
            <div class="cob-filter-heading"><i class="fa fa-calendar-check-o"></i>Consulta y cierre de jornada</div>
            <div class="cob-form-grid" data-filtros-auto="1">
                <div class="cob-field">
                    <label class="cob-label" for="<%= txtFecha.ClientID %>">Fecha</label>
                    <asp:TextBox ID="txtFecha" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-field">
                    <label class="cob-label" for="<%= ddlResponsable.ClientID %>">Responsable</label>
                    <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cob-input"></asp:DropDownList>
                </div>
                <div class="cob-form-action">
                    <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-btn cob-btn-secondary" OnClick="btnConsultar_Click"  data-consultar-auto="1" CausesValidation="false"/>
                </div>
                <div class="cob-form-action">
                    <asp:Button ID="btnGuardar" runat="server" Text="Guardar cierre" CssClass="cob-btn" OnClick="btnGuardar_Click" />
                </div>
                <div class="cob-form-full">
                    <label class="cob-label" for="<%= txtObservacion.ClientID %>">Observacion del cierre</label>
                    <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="cob-input cob-textarea"></asp:TextBox>
                </div>
            </div>
        </div>

        <div class="cob-kpi-grid">
            <asp:Repeater ID="rptResumen" runat="server">
                <ItemTemplate>
                    <div class="cob-kpi-card">
                        <strong><%# Eval("Indicador") %></strong>
                        <span><%# FormatearValor(Eval("Valor"), Eval("TipoValor")) %></span>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

        <div class="cob-simple-card cob-detail-card cob-detail-pagos">
            <h3 class="cob-card-title">Pagos registrados</h3>
            <p class="cob-card-subtitle">Pagos confirmados para la fecha consultada.</p>
            <asp:GridView ID="gvPagos" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-simple-card cob-detail-card cob-detail-gestiones">
            <h3 class="cob-card-title">Gestiones realizadas</h3>
            <p class="cob-card-subtitle">Acciones de cobranza registradas durante el dia.</p>
            <asp:GridView ID="gvGestiones" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-simple-card cob-detail-card cob-detail-pendientes">
            <h3 class="cob-card-title">Pendientes para ma&ntilde;ana</h3>
            <p class="cob-card-subtitle">Compromisos y seguimientos programados para el siguiente dia.</p>
            <asp:GridView ID="gvPendientes" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-simple-card cob-detail-card cob-detail-historial">
            <h3 class="cob-card-title">Historial de cierres guardados</h3>
            <p class="cob-card-subtitle">Resumenes almacenados para control interno.</p>
            <asp:GridView ID="gvHistorial" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>
    </div>
</asp:Content>
