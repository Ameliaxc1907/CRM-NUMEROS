<%@ Page Title="Cierre del dia" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="CierreDia.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.CierreDia" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { min-height:calc(100vh - 130px);padding:20px;background:#f5f8fc;color:#13233b; }
        .cob-page-header { display:flex;align-items:center;gap:13px;margin:0 0 16px;padding:0;border:0;background:transparent;box-shadow:none; }
        .cob-page-icon { width:42px;height:42px;display:flex;align-items:center;justify-content:center;border-radius:10px;background:#eaf2ff;border:1px solid #c9dcf8;color:#075ccf;flex-shrink:0; }
        .cob-page-icon svg, .cob-filter-heading svg { width:20px;height:20px;stroke:currentColor !important;fill:none !important;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .cob-breadcrumb { margin-bottom:3px;color:#5d7190;font-size:11.5px;font-weight:800; }
        .cob-simple-page h1 { margin:0;color:#102b58 !important;font-size:24px;font-weight:900; }
        .cob-page-header p { margin:4px 0 0;color:#64748b;font-size:12.5px; }
        .cob-simple-card { border:1px solid #dce6f2;border-radius:10px;background:#fff;padding:16px 18px;margin-bottom:14px;box-shadow:0 2px 10px rgba(16,43,88,.04); }
        .cob-filter-heading { display:flex;align-items:center;gap:8px;margin:0 0 14px;padding-bottom:10px;border-bottom:1px solid #e6edf6;color:#17365f;font-weight:900;font-size:15px; }
        .cob-note { display:block;padding:11px 13px;border-radius:9px;margin-bottom:14px;font-size:12px;font-weight:700;background:#fff8db;color:#6b5a09;border:1px solid #ecd46b; }.cob-success { background:#ecfdf3;color:#17633c;border-color:#a7e1bd; }
        .cob-form-grid { display:grid;grid-template-columns:minmax(190px,.85fr) minmax(220px,.85fr) auto auto;gap:12px;align-items:end; }.cob-field { padding:0; }.cob-form-action { display:flex;align-items:end; }.cob-form-full { grid-column:1 / -1;padding-top:4px; }
        .cob-label { display:block;margin-bottom:5px;color:#516782;font-size:11px;font-weight:900;text-transform:uppercase;letter-spacing:.02em; }.cob-input { width:100%;min-height:38px;border:1px solid #c5d4e6;border-radius:8px;padding:7px 11px;box-sizing:border-box;background:#fff;color:#21324a;font-size:13px; }.cob-textarea { min-height:76px;resize:vertical; }
        .cob-btn { min-height:38px;padding:8px 16px;border:1px solid #075ccf;border-radius:8px;background:linear-gradient(180deg,#176be1,#0754c0);color:#fff;font-size:12.5px;font-weight:900;cursor:pointer; }.cob-btn-secondary { background:#fff;color:#355675;border-color:#cbd9ea;box-shadow:none; }
        .cob-kpi-grid { display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px;margin:14px 0; }.cob-kpi-card { position:relative;overflow:hidden;min-height:82px;border:1px solid #dce6f2;border-radius:10px;background:#fff;padding:14px 16px;box-shadow:0 2px 10px rgba(16,43,88,.04); }.cob-kpi-card:before { content:'';position:absolute;left:0;top:0;bottom:0;width:4px;background:#075ccf; }.cob-kpi-card:after { display:none; }.cob-kpi-card:nth-child(2):before { background:#159957; }.cob-kpi-card:nth-child(3):before { background:#5b65d8; }.cob-kpi-card:nth-child(4):before { background:#d98716; }.cob-kpi-card strong { display:block;color:#64748b;font-size:10.5px;text-transform:uppercase;letter-spacing:.03em;margin-bottom:6px; }.cob-kpi-card span { display:block;color:#102b58;font-size:22px;font-weight:900; }
        .cob-detail-card { padding:0;overflow:hidden;border-left:3px solid #075ccf; }.cob-detail-card.cob-detail-gestiones { border-left-color:#5b65d8; }.cob-detail-card.cob-detail-pendientes { border-left-color:#d98716; }.cob-detail-card.cob-detail-historial { border-left-color:#159957; }.cob-detail-card .cob-card-title { margin:0;padding:14px 18px 4px;color:#17365f;font-size:15px;font-weight:900; }.cob-card-subtitle { margin:0;padding:0 18px 12px;color:#64748b;font-size:12px;border-bottom:1px solid #e6edf6; }.cob-grid { width:100%;border-collapse:collapse; }.cob-grid th,.cob-grid td { padding:10px 16px;border-bottom:1px solid #e3ebf4;font-size:12px;vertical-align:top; }.cob-grid th { background:#f6f9fd;color:#5e718b;text-align:left;font-size:10px;font-weight:900;text-transform:uppercase;letter-spacing:.02em; }.cob-grid tr:last-child td { border-bottom:0; }.cob-grid tr:hover td { background:#f8fbff; }
        @media (max-width:1100px) { .cob-kpi-grid { grid-template-columns:repeat(2,minmax(0,1fr)); }.cob-form-grid { grid-template-columns:repeat(2,minmax(0,1fr)); } }
        @media (max-width:700px) { .cob-simple-page { padding:12px; }.cob-form-grid,.cob-kpi-grid { grid-template-columns:1fr; }.cob-form-full { grid-column:auto; }.cob-btn { width:100%; }.cob-detail-card { overflow-x:auto; }.cob-grid { min-width:620px; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-header">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="18" height="18" x="3" y="4" rx="2" fill="none"></rect><line x1="16" x2="16" y1="2" y2="6"></line><line x1="8" x2="8" y1="2" y2="6"></line><line x1="3" x2="21" y1="10" y2="10"></line><path d="m9 16 2 2 4-4" fill="none"></path></svg></div>
            <div><div class="cob-breadcrumb">Cobranzas / Operaciones</div><h1>Cierre del día</h1><p>Consulta los resultados de la jornada y guarda el cierre con una observación.</p></div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblCierreWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-note cob-success" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-filter-card">
            <div class="cob-filter-heading"><svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="color:#075ccf;"><rect width="18" height="18" x="3" y="4" rx="2" fill="none"></rect><line x1="16" x2="16" y1="2" y2="6"></line><line x1="8" x2="8" y1="2" y2="6"></line><line x1="3" x2="21" y1="10" y2="10"></line></svg>Consulta y cierre de jornada</div>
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
