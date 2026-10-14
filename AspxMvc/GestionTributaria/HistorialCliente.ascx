<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="HistorialCliente.ascx.cs" Inherits="AspxMvc.GestionTributaria.HistorialCliente" %>
<style>
    .hc-overlay{position:fixed;inset:0;background:#0f172a88;z-index:999999;display:flex;align-items:center;justify-content:center;padding:20px}
    .hc-dialog{background:#fff;border-radius:12px;width:min(1100px,100%);max-height:90vh;overflow:auto;box-shadow:0 20px 60px #0004;color:#17324d}
    .hc-heading,.hc-actions{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:16px 20px;background:#eff6ff}
    .hc-heading h2{font-size:18px;margin:0}.hc-body{padding:16px 20px}.hc-scroll{overflow-x:auto}
    .hc-table{width:100%;border-collapse:collapse;font-size:12px}.hc-table th,.hc-table td{padding:9px;text-align:left;border-bottom:1px solid #dbe7f3;vertical-align:top}
    .hc-table th{background:#f1f5f9}.hc-text{white-space:pre-wrap;overflow-wrap:anywhere;max-width:600px;max-height:280px;overflow:auto}
    .hc-btn{border:1px solid #b8d3eb;border-radius:7px;background:#fff;color:#075985;padding:9px 14px;cursor:pointer;text-decoration:none}
    .hc-message{display:block;margin-bottom:12px;white-space:pre-wrap;overflow-wrap:anywhere}
</style>
<asp:Panel ID="pnlHistorial" runat="server" Visible="false" CssClass="hc-overlay" role="dialog" aria-modal="true" aria-label="Historial del cliente">
    <section class="hc-dialog">
        <div class="hc-heading"><h2><asp:Label ID="lblTitulo" runat="server" /></h2><asp:Button runat="server" Text="Cerrar" CssClass="hc-btn" CausesValidation="false" OnClick="Cerrar" /></div>
        <div class="hc-body">
            <asp:Label ID="lblCliente" runat="server" /><asp:Label ID="lblMensaje" runat="server" CssClass="hc-message" role="status" />
            <div class="hc-scroll">
                <asp:GridView ID="gvCompras" runat="server" CssClass="hc-table" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No hay compras de paquetes registradas.">
                    <Columns>
                        <asp:BoundField DataField="Proceso" HeaderText="Proceso" /><asp:BoundField DataField="Fecha" HeaderText="Registro" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" /><asp:BoundField DataField="Detalle" HeaderText="Paquete" />
                        <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:N2}" /><asp:BoundField DataField="Estado" HeaderText="Estado" />
                    </Columns>
                </asp:GridView>
                <asp:GridView ID="gvCorreos" runat="server" CssClass="hc-table" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id" AllowPaging="true" AllowCustomPaging="true" PageSize="10" OnPageIndexChanging="Paginar" OnRowCommand="Descargar" EmptyDataText="No hay correos registrados para este cliente.">
                    <Columns>
                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" /><asp:BoundField DataField="Tipo" HeaderText="Tipo" />
                        <asp:BoundField DataField="Estado" HeaderText="Estado" /><asp:BoundField DataField="Remitente" HeaderText="De" />
                        <asp:BoundField DataField="Destinatarios" HeaderText="Para" /><asp:BoundField DataField="Asunto" HeaderText="Asunto" />
                        <asp:TemplateField HeaderText="Correo"><ItemTemplate>
                            <details><summary>Ver mensaje</summary><p class="hc-text"><%# Server.HtmlEncode(Convert.ToString(Eval("Mensaje"))) %></p>
                                <p><%# Server.HtmlEncode(Convert.ToString(Eval("Adjuntos"))) %></p></details>
                            <asp:LinkButton runat="server" Text="Descargar correo" CommandName="Correo" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" CssClass="hc-btn" />
                        </ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Enviados"><ItemTemplate><%# Convert.ToString(Eval("Tipo")) == "Recibido" ? "—" : Convert.ToBoolean(Eval("CopiadoEnEnviados")) ? "Copiado al buzón" : "Copia pendiente" %></ItemTemplate></asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>
        <div class="hc-actions"><asp:Button ID="btnSincronizar" runat="server" Text="Actualizar respuestas y Enviados" CssClass="hc-btn" CausesValidation="false" OnClick="Sincronizar" /><asp:Button runat="server" Text="Cerrar" CssClass="hc-btn" CausesValidation="false" OnClick="Cerrar" /></div>
    </section>
</asp:Panel>
