<%@ Page Title="Bitacora de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="BitacoraCobranza.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.BitacoraCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
    <style>
        .cob-grid td:last-child { max-width: 340px; overflow-wrap: anywhere; word-break: break-word; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="8" height="4" x="8" y="2" rx="1" ry="1" fill="none"></rect><path d="M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2" fill="none"></path><path d="M12 11h4" fill="none"></path><path d="M12 16h4" fill="none"></path><path d="M8 11h.01" fill="none"></path><path d="M8 16h.01" fill="none"></path></svg></div>
            <div>
                <div class="cob-breadcrumb">Cobranzas / Auditoría</div>
                <h1>Bitácora de cobranza</h1>
                <p class="cob-page-subtitle">Trazabilidad histórica de eventos, cambios de estado y operaciones registradas en el módulo.</p>
            </div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-accent-blue">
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
                    <asp:TextBox ID="txtIdEntidad" runat="server" CssClass="cob-input" placeholder="Ej. 2978"></asp:TextBox>
                </div>
                <div>
                    <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-btn" OnClick="btnConsultar_Click" data-consultar-auto="1" CausesValidation="false" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-purple">
            <div class="cob-card-head">
                <div>
                    <h2 class="cob-card-title">Registro de auditoría</h2>
                    <p class="cob-card-subtitle">Últimos eventos ordenados del más reciente al más antiguo.</p>
                </div>
                <span class="cob-card-tag">Solo lectura</span>
            </div>
            <div class="cob-table-wrap">
                <asp:GridView ID="gvBitacora" runat="server" AutoGenerateColumns="True" CssClass="cob-grid" AllowPaging="True" PageSize="10" OnPageIndexChanging="gvBitacora_PageIndexChanging">
                    <PagerStyle CssClass="cob-pager" HorizontalAlign="Center" />
                </asp:GridView>
            </div>
        </div>
    </div>
</asp:Content>
