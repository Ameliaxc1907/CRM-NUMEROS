<%@ Page Title="Reportes de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ReportesCobranza.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.ReportesCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-report-page { padding: 18px; }
        .cob-report-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-report-filters { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; padding: 16px; margin-bottom: 16px; background: #fff; border: 1px solid #d6e2ea; border-radius: 12px; }
        .cob-report-label { display: block; margin-bottom: 5px; color: #435d70; font-size: 11px; font-weight: 800; text-transform: uppercase; }
        .cob-report-input { width: 100%; min-height: 42px; padding: 8px 11px; border: 1px solid #b9cede; border-radius: 9px; background: #fafdff; }
        .cob-report-actions { grid-column: 1 / -1; display: flex; flex-wrap: wrap; gap: 10px; }
        .cob-report-btn { padding: 10px 15px; border: 1px solid #8fb2c9; border-radius: 9px; background: #fff; color: #163447; font-weight: 700; }
        .cob-report-btn.primary { background: #1558d6; border-color: #1558d6; color: #fff; }
        .cob-report-card { padding: 14px; background: #fff; border: 1px solid #d6e2ea; border-radius: 12px; overflow: auto; }
        .cob-report-summary { margin-bottom: 10px; color: #536b7d; font-size: 13px; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        @media (max-width: 900px) { .cob-report-filters { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
        @media (max-width: 600px) { .cob-report-filters { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-report-page">
        <h1>Reportes de cobranza</h1>
        <asp:Label ID="lblMensaje" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-report-filters">
            <div>
                <label class="cob-report-label" for="<%= ddlTipoReporte.ClientID %>">Reporte</label>
                <asp:DropDownList ID="ddlTipoReporte" runat="server" CssClass="cob-report-input">
                    <asp:ListItem Value="PENDIENTES">Documentos pendientes</asp:ListItem>
                    <asp:ListItem Value="ANTIGUEDAD">Deuda por antiguedad</asp:ListItem>
                    <asp:ListItem Value="PAGOS">Pagos registrados</asp:ListItem>
                    <asp:ListItem Value="RECUPERACION">Recuperacion mensual vs. periodo anterior</asp:ListItem>
                    <asp:ListItem Value="PROMESAS">Promesas de pago</asp:ListItem>
                    <asp:ListItem Value="GESTIONES">Gestiones por cobrador</asp:ListItem>
                    <asp:ListItem Value="TOP_CLIENTES">Top clientes</asp:ListItem>
                    <asp:ListItem Value="ESTADOS_ESPECIALES">Disputa, suspension e incobrable</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div>
                <label class="cob-report-label" for="<%= ddlCliente.ClientID %>">Cliente</label>
                <asp:DropDownList ID="ddlCliente" runat="server" CssClass="cob-report-input"></asp:DropDownList>
            </div>
            <div>
                <label class="cob-report-label" for="<%= ddlResponsable.ClientID %>">Responsable</label>
                <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cob-report-input"></asp:DropDownList>
            </div>
            <div>
                <label class="cob-report-label" for="<%= txtEstado.ClientID %>">Estado / resultado</label>
                <asp:TextBox ID="txtEstado" runat="server" CssClass="cob-report-input" placeholder="Opcional"></asp:TextBox>
            </div>
            <div>
                <label class="cob-report-label" for="<%= txtFechaDesde.ClientID %>">Fecha desde</label>
                <asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="cob-report-input"></asp:TextBox>
            </div>
            <div>
                <label class="cob-report-label" for="<%= txtFechaHasta.ClientID %>">Fecha hasta</label>
                <asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="cob-report-input"></asp:TextBox>
            </div>
            <div class="cob-report-actions">
                <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-report-btn primary" OnClick="btnConsultar_Click" />
                <asp:Button ID="btnExcel" runat="server" Text="Exportar Excel" CssClass="cob-report-btn" OnClick="btnExcel_Click" OnClientClick="window.setTimeout(function () { if (window.AppGlobalLoader) { window.AppGlobalLoader.hide(); } }, 1500);" />
                <asp:Button ID="btnPdf" runat="server" Text="Exportar PDF" CssClass="cob-report-btn" OnClick="btnPdf_Click" OnClientClick="window.setTimeout(function () { if (window.AppGlobalLoader) { window.AppGlobalLoader.hide(); } }, 1500);" />
            </div>
        </div>

        <div class="cob-report-card">
            <asp:Label ID="lblResumen" runat="server" CssClass="cob-report-summary"></asp:Label>
            <telerik:RadGrid ID="rgReporte" runat="server" RenderMode="Lightweight" AllowPaging="true" AllowSorting="true" PageSize="30" OnPageIndexChanged="rgReporte_PageIndexChanged" OnPageSizeChanged="rgReporte_PageSizeChanged" OnSortCommand="rgReporte_SortCommand">
                <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="true" FileName="ReporteCobranza">
                    <Pdf PageHeight="297mm" PageWidth="420mm" PageTopMargin="8mm" PageBottomMargin="8mm" PageLeftMargin="8mm" PageRightMargin="8mm" DefaultFontFamily="Arial" ForceTextWrap="true" />
                </ExportSettings>
                <MasterTableView AutoGenerateColumns="true" />
            </telerik:RadGrid>
        </div>
    </div>
</asp:Content>
