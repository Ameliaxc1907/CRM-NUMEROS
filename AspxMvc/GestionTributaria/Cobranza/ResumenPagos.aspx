<%@ Page Title="Resumen de pagos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ResumenPagos.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.ResumenPagos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .pagos-page { padding:18px; }
        .pagos-head,.pagos-card { background:#fff; border:1px solid #d6e2ea; border-radius:10px; padding:18px; margin-bottom:16px; }
        .pagos-head h1 { margin:0 0 5px; color:#163447; font-size:25px; font-weight:900; }
        .pagos-head p,.pagos-help { margin:0; color:#607180; font-size:13px; }
        .pagos-grid { width:100%; border-collapse:collapse; }
        .pagos-grid th,.pagos-grid td { padding:9px 8px; border-bottom:1px solid #e5edf3; text-align:left; vertical-align:top; font-size:12px; }
        .pagos-grid th { background:#e8f3fb; color:#24465d; text-transform:uppercase; font-size:11px; }
        .pagos-form { display:grid; grid-template-columns:minmax(260px,1fr) minmax(320px,2fr) auto; gap:12px; align-items:end; }
        .pagos-label { display:block; margin-bottom:4px; color:#4e6473; font-size:11px; font-weight:800; text-transform:uppercase; }
        .pagos-input { width:100%; min-height:36px; border:1px solid #cfdce5; border-radius:7px; padding:7px 9px; box-sizing:border-box; }
        .pagos-btn { min-height:36px; border:0; border-radius:7px; padding:8px 14px; background:#0056b3; color:#fff; font-weight:700; cursor:pointer; }
        .pagos-btn-danger { background:#c62828; }
        .pagos-message { display:block; padding:10px 12px; border-radius:8px; margin-bottom:14px; background:#eaf8ef; color:#1d5d35; border:1px solid #95d0a8; }
        .pagos-error { background:#fff0f0; color:#9b1c1c; border-color:#efaaaa; }
        @media(max-width:900px){.pagos-form{grid-template-columns:1fr;}.pagos-card{overflow-x:auto;}}
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="pagos-page">
        <div class="pagos-head">
            <h1>Resumen de pagos</h1>
            <p>Pagos aprobados desde Stand By. Al anularlos, la cartera se recalcula y el registro vuelve a Asignación de pagos.</p>
        </div>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" CssClass="pagos-message" />
        <div class="pagos-card">
            <div class="pagos-form" data-filtros-auto="1">
                <div><label class="pagos-label" for="<%= txtBuscarCliente.ClientID %>">Buscar cliente</label><asp:TextBox ID="txtBuscarCliente" runat="server" CssClass="pagos-input" placeholder="Nombre o razón social" /></div>
                <div><label class="pagos-label" for="<%= txtMotivo.ClientID %>">Motivo de anulación</label><asp:TextBox ID="txtMotivo" runat="server" CssClass="pagos-input" MaxLength="500" placeholder="Obligatorio antes de anular" /></div>
                <asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="pagos-btn" OnClick="btnBuscar_Click"  data-consultar-auto="1" CausesValidation="false"/>
            </div>
        </div>
        <div class="pagos-card">
            <div class="pagos-help" style="margin-bottom:12px;">Solo se muestran aprobaciones activas. Los pagos anulados permanecen en el historial y no se eliminan físicamente.</div>
            <asp:GridView ID="gvResumenPagos" runat="server" AutoGenerateColumns="False" DataKeyNames="IdValidacion" CssClass="pagos-grid" OnRowCommand="gvResumenPagos_RowCommand">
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
                    <asp:TemplateField HeaderText="Acción"><ItemTemplate><asp:Button ID="btnAnular" runat="server" CommandName="AnularYReabrir" CommandArgument='<%# Eval("IdValidacion") %>' Text="Anular y devolver" CssClass="pagos-btn pagos-btn-danger" OnClientClick="return confirm('¿Confirma que desea anular este pago y devolverlo a Stand By?');" /></ItemTemplate></asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
