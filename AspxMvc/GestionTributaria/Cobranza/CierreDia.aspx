<%@ Page Title="Cierre del dia" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="CierreDia.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.CierreDia" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-success { background: #ebfff2; color: #0f5c31; border-color: #b8e8c8; }
        .cob-form-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; align-items: end; }
        .cob-form-full { grid-column: 1 / -1; }
        .cob-label { display: block; margin-bottom: 4px; color: #4e6473; font-size: 12px; font-weight: 700; text-transform: uppercase; }
        .cob-input { width: 100%; min-height: 34px; border: 1px solid #cfdce5; border-radius: 6px; padding: 7px 9px; box-sizing: border-box; }
        .cob-textarea { min-height: 76px; resize: vertical; }
        .cob-btn { min-height: 36px; padding: 8px 14px; border: 0; border-radius: 8px; background: #176087; color: #fff; font-weight: 700; cursor: pointer; }
        .cob-btn-secondary { background: #edf5fb; color: #176087; border: 1px solid #b9d3e2; }
        .cob-kpi-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; margin-bottom: 16px; }
        .cob-kpi-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 14px; }
        .cob-kpi-card strong { display: block; color: #607180; font-size: 11px; text-transform: uppercase; margin-bottom: 8px; }
        .cob-kpi-card span { display: block; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-card-title { margin: 0 0 10px; color: #163447; font-size: 15px; font-weight: 800; }
        .cob-card-subtitle { margin: -4px 0 12px; color: #607180; font-size: 12px; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; vertical-align: top; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        @media (max-width: 1100px) { .cob-kpi-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
        @media (max-width: 900px) { .cob-form-grid { grid-template-columns: 1fr; } }
        @media (max-width: 600px) { .cob-kpi-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <h1>Cierre del dia</h1>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblCierreWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-note cob-success" Visible="false"></asp:Label>

        <div class="cob-simple-card">
            <div class="cob-form-grid">
                <div>
                    <label class="cob-label" for="<%= txtFecha.ClientID %>">Fecha</label>
                    <asp:TextBox ID="txtFecha" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= ddlResponsable.ClientID %>">Responsable</label>
                    <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cob-input"></asp:DropDownList>
                </div>
                <div style="padding-top:18px;">
                    <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-btn cob-btn-secondary" OnClick="btnConsultar_Click" />
                </div>
                <div style="padding-top:18px;">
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

        <div class="cob-simple-card">
            <h3 class="cob-card-title">Pagos registrados</h3>
            <p class="cob-card-subtitle">Pagos confirmados para la fecha consultada.</p>
            <asp:GridView ID="gvPagos" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-simple-card">
            <h3 class="cob-card-title">Gestiones realizadas</h3>
            <p class="cob-card-subtitle">Acciones de cobranza registradas durante el dia.</p>
            <asp:GridView ID="gvGestiones" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-simple-card">
            <h3 class="cob-card-title">Pendientes para ma&ntilde;ana</h3>
            <p class="cob-card-subtitle">Compromisos y seguimientos programados para el siguiente dia.</p>
            <asp:GridView ID="gvPendientes" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-simple-card">
            <h3 class="cob-card-title">Historial de cierres guardados</h3>
            <p class="cob-card-subtitle">Resumenes almacenados para control interno.</p>
            <asp:GridView ID="gvHistorial" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>
    </div>
</asp:Content>
