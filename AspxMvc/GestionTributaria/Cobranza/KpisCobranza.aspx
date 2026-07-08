<%@ Page Title="KPIs de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="KpisCobranza.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.KpisCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-kpi-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; margin-bottom: 16px; }
        .cob-kpi-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 14px; }
        .cob-kpi-card strong { display: block; color: #607180; font-size: 11px; text-transform: uppercase; margin-bottom: 8px; }
        .cob-kpi-card span { display: block; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-card h3 { margin: 0 0 10px; color: #163447; font-size: 15px; font-weight: 800; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; vertical-align: top; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        @media (max-width: 900px) { .cob-kpi-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
        @media (max-width: 600px) { .cob-kpi-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <h1>KPIs de cobranza</h1>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-kpi-grid">
            <asp:Repeater ID="rptResumen" runat="server">
                <ItemTemplate>
                    <div class="cob-kpi-card">
                        <strong><%# Eval("Indicador") %></strong>
                        <span><%# Eval("Valor", "{0:N2}") %></span>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

        <div class="cob-card">
            <h3>Cartera por antiguedad</h3>
            <asp:GridView ID="gvAntiguedad" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-card">
            <h3>Top clientes criticos</h3>
            <asp:GridView ID="gvTopClientes" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>

        <div class="cob-card">
            <h3>Gestiones por cobrador</h3>
            <asp:GridView ID="gvGestiones" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
        </div>
    </div>
</asp:Content>
