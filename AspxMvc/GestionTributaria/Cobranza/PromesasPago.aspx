<%@ Page Title="Promesas de pago" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="PromesasPago.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.PromesasPago" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-form-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
        .cob-full { grid-column: 1 / -1; }
        .cob-label { display: block; margin-bottom: 4px; color: #4e6473; font-size: 12px; font-weight: 700; text-transform: uppercase; }
        .cob-input { width: 100%; min-height: 34px; border: 1px solid #cfdce5; border-radius: 6px; padding: 7px 9px; box-sizing: border-box; }
        .cob-btn { min-height: 36px; padding: 8px 14px; border: 0; border-radius: 8px; background: #176087; color: #fff; font-weight: 700; cursor: pointer; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-message { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #eaf8ef; color: #1d5d35; border: 1px solid #95d0a8; }
        .cob-help { margin-top: 4px; color: #607180; font-size: 11px; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        @media (max-width: 900px) { .cob-form-grid { grid-template-columns: 1fr; } }
    </style>
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="18" height="18" x="3" y="4" rx="2" fill="none"></rect><line x1="16" x2="16" y1="2" y2="6"></line><line x1="8" x2="8" y1="2" y2="6"></line><line x1="3" x2="21" y1="10" y2="10"></line><path d="m9 16 2 2 4-4" fill="none"></path></svg></div>
            <div><div class="cob-breadcrumb">Cobranzas / Compromisos</div><h1>Promesas de pago</h1><p class="cob-page-subtitle">Registra compromisos de pago y mantén su cumplimiento bajo control.</p></div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-accent-green">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Nueva promesa</h2><p class="cob-card-subtitle">Define fecha, valor y estado del compromiso acordado.</p></div><span class="cob-card-tag">Seguimiento</span></div>
            <div class="cob-form-grid">
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Escriba una parte del nombre y seleccione una sugerencia.</div>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= ddlDocumento.ClientID %>">Documento</label>
                    <asp:DropDownList ID="ddlDocumento" runat="server" CssClass="cob-input"></asp:DropDownList>
                    <div class="cob-help">El documento muestra saldo pendiente, vencimiento y estado de cobranza.</div>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtFechaPromesa.ClientID %>">Fecha promesa</label>
                    <asp:TextBox ID="txtFechaPromesa" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtMonto.ClientID %>">Monto prometido</label>
                    <asp:TextBox ID="txtMonto" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= ddlEstado.ClientID %>">Estado</label>
                    <asp:DropDownList ID="ddlEstado" runat="server" CssClass="cob-input">
                        <asp:ListItem Value="VIGENTE">VIGENTE</asp:ListItem>
                        <asp:ListItem Value="PENDIENTE">PENDIENTE</asp:ListItem>
                        <asp:ListItem Value="CUMPLIDA">CUMPLIDA</asp:ListItem>
                        <asp:ListItem Value="INCUMPLIDA">INCUMPLIDA</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtObservacion.ClientID %>">Observacion</label>
                    <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="cob-input" Rows="3"></asp:TextBox>
                </div>
                <div>
                    <asp:Button ID="btnGuardar" runat="server" Text="Guardar promesa" CssClass="cob-btn" OnClick="btnGuardar_Click" />
                    <asp:Button ID="btnCancelarReprogramacion" runat="server" Text="Cancelar reprogramacion" CssClass="cob-btn cob-btn-secondary" Visible="false" OnClick="btnCancelarReprogramacion_Click" />
                    <asp:HiddenField ID="hfPromesaAnteriorId" runat="server" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-purple">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Promesas registradas</h2><p class="cob-card-subtitle">Actualiza el resultado o reprograma los compromisos pendientes.</p></div><span class="cob-card-tag">Historial</span></div>
            <div class="cob-table-wrap"><asp:GridView ID="gvPromesas" runat="server" AutoGenerateColumns="False" DataKeyNames="IdPromesa" CssClass="cob-grid" OnRowCommand="gvPromesas_RowCommand">
                <Columns>
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                    <asp:BoundField DataField="FechaPromesa" HeaderText="Fecha promesa" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="MontoPrometido" HeaderText="Monto" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:BoundField DataField="Observacion" HeaderText="Observacion" />
                    <asp:ButtonField ButtonType="Button" CommandName="Cumplida" Text="Marcar cumplida" />
                    <asp:ButtonField ButtonType="Button" CommandName="Incumplida" Text="Marcar incumplida" />
                    <asp:ButtonField ButtonType="Button" CommandName="Reprogramar" Text="Reprogramar" />
                </Columns>
            </asp:GridView></div>
        </div>
    </div>
</asp:Content>
