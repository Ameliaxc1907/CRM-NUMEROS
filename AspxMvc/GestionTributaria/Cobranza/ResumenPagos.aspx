<%@ Page Title="Resumen de pagos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ResumenPagos.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.ResumenPagos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
    <style>
        .pagos-form { display:grid; grid-template-columns:minmax(260px,1fr) minmax(320px,2fr) auto; gap:12px; align-items:end; }
        .pagos-message { display:block; padding:10px 12px; border-radius:9px; margin-bottom:14px; background:#ecfdf3; color:#17633c; border:1px solid #a7e1bd; font-size:12px; font-weight:700; }
        .pagos-error { background:#fff0f0; color:#9b1c1c; border-color:#efaaaa; }
        @media(max-width:900px){.pagos-form{grid-template-columns:1fr;}}
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 12c.552 0 1.005-.449.95-.998a10 10 0 0 0-8.953-8.951c-.55-.055-.998.398-.998.95v8a1 1 0 0 0 1 1z" fill="none"></path><path d="M21.21 15.89A10 10 0 1 1 8 2.83" fill="none"></path></svg></div>
            <div>
                <div class="cob-breadcrumb">Cobranzas / Operaciones</div>
                <h1>Resumen de pagos</h1>
                <p class="cob-page-subtitle">Pagos aprobados desde Stand By. Al anularlos, la cartera se recalcula y el registro vuelve a Asignación de pagos.</p>
            </div>
        </div>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" CssClass="pagos-message" />
        <div class="cob-simple-card cob-accent-blue">
            <div class="pagos-form" data-filtros-auto="1">
                <div><label class="cob-label" for="<%= txtBuscarCliente.ClientID %>">Buscar cliente</label><asp:TextBox ID="txtBuscarCliente" runat="server" CssClass="cob-input" placeholder="Nombre o razón social" /></div>
                <div><label class="cob-label" for="<%= txtMotivo.ClientID %>">Motivo de anulación</label><asp:TextBox ID="txtMotivo" runat="server" CssClass="cob-input" MaxLength="500" placeholder="Obligatorio antes de anular" /></div>
                <asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="cob-btn" OnClick="btnBuscar_Click" data-consultar-auto="1" CausesValidation="false" />
            </div>
        </div>
        <div class="cob-simple-card cob-accent-green">
            <div class="cob-card-head">
                <div>
                    <h2 class="cob-card-title">Pagos aprobados activos</h2>
                    <p class="cob-card-subtitle">Los pagos anulados permanecen en el historial y no se eliminan físicamente.</p>
                </div>
                <span class="cob-card-tag">Stand By aprobado</span>
            </div>
            <div class="cob-table-wrap">
                <asp:GridView ID="gvResumenPagos" runat="server" AutoGenerateColumns="False" DataKeyNames="IdValidacion" CssClass="cob-grid" OnRowCommand="gvResumenPagos_RowCommand">
                    <EmptyDataTemplate><div style="padding:24px;text-align:center;color:#64748b;">No hay pagos aprobados con el filtro seleccionado.</div></EmptyDataTemplate>
                    <Columns>
                        <asp:BoundField DataField="IdValidacion" HeaderText="ID Stand By" />
                        <asp:BoundField DataField="FechaValidacion" HeaderText="Aprobado" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="FechaPago" HeaderText="Fecha pago" DataFormatString="{0:dd/MM/yyyy}" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:CheckBoxField DataField="EsGlobal" HeaderText="Global" />
                        <asp:BoundField DataField="MontoPagado" HeaderText="Monto registrado" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="TotalAplicado" HeaderText="Total aplicado" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="CreditoNoDistribuido" HeaderText="Crédito no distribuido" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="PagosAplicados" HeaderText="Aplicaciones" />
                        <asp:BoundField DataField="MetodoPago" HeaderText="Método" />
                        <asp:BoundField DataField="Referencia" HeaderText="Referencia" />
                        <asp:BoundField DataField="RegistradoPor" HeaderText="Registrado por" />
                        <asp:BoundField DataField="AprobadoPor" HeaderText="Aprobado por" />
                        <asp:TemplateField HeaderText="Acción"><ItemTemplate><asp:Button ID="btnAnular" runat="server" CommandName="AnularYReabrir" CommandArgument='<%# Eval("IdValidacion") %>' Text="Anular y devolver" CssClass="cob-btn-danger" OnClientClick="return confirm('¿Confirma que desea anular este pago y devolverlo a Stand By?');" /></ItemTemplate></asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </div>
</asp:Content>
