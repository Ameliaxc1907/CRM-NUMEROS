<%@ Page Title="Bitacora de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="BitacoraCobranza.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.BitacoraCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-form-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
        .cob-label { display: block; margin-bottom: 4px; color: #4e6473; font-size: 12px; font-weight: 700; text-transform: uppercase; }
        .cob-input { width: 100%; min-height: 34px; border: 1px solid #cfdce5; border-radius: 6px; padding: 7px 9px; box-sizing: border-box; }
        .cob-btn { min-height: 36px; padding: 8px 14px; border: 0; border-radius: 8px; background: #176087; color: #fff; font-weight: 700; cursor: pointer; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; vertical-align: top; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        @media (max-width: 900px) { .cob-form-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <h1>Bitacora de cobranza</h1>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-simple-card">
            <div class="cob-form-grid" data-filtros-auto="1">
                <div>
                    <label class="cob-label" for="<%= ddlEntidad.ClientID %>">Entidad</label>
                    <asp:DropDownList ID="ddlEntidad" runat="server" CssClass="cob-input">
                        <asp:ListItem Value="">Todas</asp:ListItem>
                        <asp:ListItem>CobranzaDocumento</asp:ListItem>
                        <asp:ListItem>CobranzaGestion</asp:ListItem>
                        <asp:ListItem>CobranzaPromesaPago</asp:ListItem>
                        <asp:ListItem>CobranzaAcuerdoPago</asp:ListItem>
                        <asp:ListItem>CobranzaRecordatorio</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtIdEntidad.ClientID %>">Id entidad</label>
                    <asp:TextBox ID="txtIdEntidad" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div style="padding-top: 18px;">
                    <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-btn" OnClick="btnConsultar_Click"  data-consultar-auto="1" CausesValidation="false"/>
                </div>
            </div>
        </div>

        <div class="cob-simple-card">
            <asp:GridView ID="gvBitacora" runat="server" AutoGenerateColumns="True" CssClass="cob-grid" AllowPaging="True" PageSize="10" OnPageIndexChanging="gvBitacora_PageIndexChanging"></asp:GridView>
        </div>
    </div>
</asp:Content>
