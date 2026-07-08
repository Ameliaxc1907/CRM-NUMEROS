<%@ Page Title="Estado de cuenta" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="EstadoCuenta.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.EstadoCuenta" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-form-grid { display: grid; grid-template-columns: minmax(0, 1fr) auto auto; gap: 12px; align-items: end; }
        .cob-label { display: block; margin-bottom: 4px; color: #4e6473; font-size: 12px; font-weight: 700; text-transform: uppercase; }
        .cob-input { width: 100%; min-height: 34px; border: 1px solid #cfdce5; border-radius: 6px; padding: 7px 9px; box-sizing: border-box; }
        .cob-btn { min-height: 36px; padding: 8px 14px; border: 0; border-radius: 8px; background: #176087; color: #fff; font-weight: 700; cursor: pointer; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-summary { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 12px; margin-bottom: 16px; }
        .cob-summary-box { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 14px; }
        .cob-summary-box strong { display: block; color: #607180; font-size: 11px; text-transform: uppercase; margin-bottom: 8px; }
        .cob-summary-box span { display: block; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; vertical-align: top; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        .cob-help { margin-top: 4px; color: #607180; font-size: 11px; }
        @media (max-width: 900px) { .cob-form-grid, .cob-summary { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <h1 class="no-print">Estado de cuenta</h1>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-simple-card no-print">
            <div class="cob-form-grid">
                <div>
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Escriba una parte del nombre y seleccione una sugerencia.</div>
                </div>
                <div>
                    <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-btn" OnClick="btnConsultar_Click" />
                </div>
                <div>
                    <asp:Button ID="btnImprimir" runat="server" Text="Imprimir" CssClass="cob-btn" OnClientClick="return imprimirCobranzaElemento('estadoCuentaPrintArea', 'Estado de cuenta');" />
                </div>
            </div>
        </div>

        <div class="print-area" id="estadoCuentaPrintArea">
            <h1>Estado de cuenta</h1>
            <div class="cob-summary">
                <div class="cob-summary-box"><strong>Cliente</strong><span><asp:Label ID="lblCliente" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-summary-box"><strong>Total pendiente</strong><span><asp:Label ID="lblTotalPendiente" runat="server" Text="0.00"></asp:Label></span></div>
                <div class="cob-summary-box"><strong>Documentos vencidos</strong><span><asp:Label ID="lblVencidos" runat="server" Text="0"></asp:Label></span></div>
            </div>

            <div class="cob-simple-card">
                <asp:GridView ID="gvEstadoCuenta" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
            </div>
        </div>
    </div>
</asp:Content>
