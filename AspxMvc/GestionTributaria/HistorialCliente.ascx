<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="HistorialCliente.ascx.cs" Inherits="AspxMvc.GestionTributaria.HistorialCliente" %>
<style>
    .hc-section{border:1px solid #dbe7f3;border-radius:10px;margin:12px 0;overflow:hidden}.hc-section>summary{padding:15px 18px;background:#eff6ff;color:#17477f;font-weight:700;cursor:pointer}.hc-section .hc-scroll{border:0;border-radius:0}
    .hc-overlay{position:fixed;inset:0;background:#0f172a88;z-index:999999;display:flex;align-items:center;justify-content:center;padding:20px}
    .hc-dialog{display:flex;flex-direction:column;background:#fff;border:1px solid #dbe7f3;border-radius:16px;width:min(1240px,100%);max-height:90vh;overflow:hidden;box-shadow:0 24px 70px #0f172a40;color:#17324d}
    .hc-heading,.hc-actions{display:flex;flex-shrink:0;align-items:center;justify-content:space-between;gap:12px;padding:18px 22px;background:#f1f7fd}
    .hc-heading{border-bottom:1px solid #dbe7f3}.hc-actions{border-top:1px solid #dbe7f3;flex-wrap:wrap}
    .hc-dialog .hc-heading h2{font-size:20px!important;margin:0!important;padding:0;border:0;line-height:1.4}
    .hc-body{padding:20px 22px;min-height:0;overflow:auto}.hc-scroll{overflow:auto;border:1px solid #dbe7f3;border-radius:10px}
    .hc-context{display:flex;align-items:center;gap:12px;margin-bottom:12px}.hc-caption{font-size:10px;letter-spacing:.08em;text-transform:uppercase;font-weight:800;color:#64748b}
    .hc-client{font-size:13px;font-weight:700;overflow-wrap:anywhere}.hc-message{display:block;margin-bottom:16px;font-size:12px;color:#52677d;white-space:pre-wrap;overflow-wrap:anywhere}.hc-message:empty{display:none}
    .hc-table{width:100%;border-collapse:collapse;font-size:12px}.hc-dialog .hc-table th,.hc-dialog .hc-table td{box-sizing:border-box;padding:14px 12px;text-align:left;border-bottom:1px solid #e4edf5;vertical-align:top;line-height:1.5;white-space:normal;overflow-wrap:anywhere}
    .hc-dialog .hc-table th{background:#edf6fd;color:#075985;font-size:10px;font-weight:800;letter-spacing:.04em;text-transform:uppercase;padding:12px}
    .hc-table>tbody>tr:last-child>td{border-bottom:0}.hc-table>tbody>tr:nth-child(odd)>td{background:#fafcff}
    .hc-mail-table{table-layout:fixed;min-width:1040px}.hc-date-column{width:110px}.hc-status-column{width:140px}.hc-address-column{width:200px}.hc-download-column{width:155px}
    .hc-date strong,.hc-date span{display:block}.hc-date strong{font-size:12px;font-weight:700}.hc-date span{color:#64748b;font-size:11px;margin-top:3px}
    .hc-kind{display:inline-flex;align-items:center;padding:4px 9px;border-radius:6px;font-size:11px;font-weight:750;white-space:nowrap}.hc-kind-in{background:#dcfce7;color:#166534}.hc-kind-out{background:#e0f2fe;color:#075985}
    .hc-state,.hc-mailbox{display:block;font-size:11px;color:#64748b;margin-top:6px}.hc-subject{font-weight:700;color:#17324d;line-height:1.5}
    .hc-preview{margin-top:9px}.hc-preview summary{display:list-item;width:fit-content;color:#0284c7;font-size:12px;font-weight:600;cursor:pointer;padding:3px 0}.hc-preview summary:hover{color:#075985}.hc-preview summary:focus-visible{outline:2px solid #0284c7;outline-offset:3px;border-radius:3px}
    .hc-message-content{margin-top:9px;padding:12px;background:#f4f8fc;border:1px solid #dbe7f3;border-radius:8px}.hc-text{margin:0;white-space:pre-wrap;overflow-wrap:anywhere;max-height:260px;overflow:auto;font-size:12px;line-height:1.6}
    .hc-attachments{margin:10px 0 0;padding-top:9px;border-top:1px solid #dbe7f3;font-size:11px;color:#52677d;overflow-wrap:anywhere}
    .hc-dialog .hc-btn{display:inline-flex;align-items:center;justify-content:center;box-sizing:border-box;min-height:36px;flex-shrink:0;border:1px solid #b8d3eb!important;border-radius:8px!important;background:#fff!important;color:#075985!important;padding:9px 13px;cursor:pointer;text-decoration:none!important;white-space:nowrap;font-size:12px!important;font-weight:650;line-height:1.2;box-shadow:none!important}
    .hc-dialog .hc-btn:hover{background:#edf6fd!important;border-color:#7db4d8!important}.hc-dialog .hc-btn:focus-visible{outline:2px solid #0284c7;outline-offset:3px}.hc-dialog .hc-actions .hc-btn.hc-btn-primary{background:#0284c7!important;border-color:#0284c7!important;color:#fff!important}.hc-dialog .hc-actions .hc-btn.hc-btn-primary:hover{background:#0369a1!important}
    .hc-dialog .hc-download{padding:9px 10px;font-size:11px!important;margin:0}.hc-pager a,.hc-pager span{display:inline-flex;align-items:center;justify-content:center;min-width:30px;min-height:30px;margin:0 3px;border-radius:6px}.hc-pager a{border:1px solid #dbe7f3;color:#075985}.hc-pager span{background:#0284c7;color:#fff}
    @media(max-width:640px){.hc-overlay{padding:10px}.hc-dialog{max-height:94vh;border-radius:12px}.hc-heading,.hc-actions,.hc-body{padding:14px}.hc-dialog .hc-heading h2{font-size:17px!important}.hc-context{align-items:flex-start;flex-direction:column;gap:4px}.hc-actions .hc-btn-primary{width:100%;white-space:normal}}
</style>
<asp:Panel ID="pnlHistorial" runat="server" Visible="false" CssClass="hc-overlay" role="dialog" aria-modal="true" aria-label="Historial del cliente">
    <section class="hc-dialog">
        <div class="hc-heading"><h2><asp:Label ID="lblTitulo" runat="server" /></h2><asp:Button runat="server" Text="×" CssClass="hc-btn radPreventDecorate app-dialog-close" CausesValidation="false" OnClick="Cerrar" aria-label="Cerrar" ToolTip="Cerrar" /></div>
        <div class="hc-body">
            <div class="hc-context"><span class="hc-caption">Cliente</span><asp:Label ID="lblCliente" runat="server" CssClass="hc-client" /></div>
            <asp:Label ID="lblMensaje" runat="server" CssClass="hc-message" role="status" />
            <details id="ordenes" runat="server" class="hc-section"><summary>Historial de órdenes</summary><div class="hc-scroll">
                <asp:GridView ID="gvCompras" runat="server" CssClass="hc-table" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No hay compras de paquetes registradas.">
                    <Columns>
                        <asp:BoundField DataField="Proceso" HeaderText="Proceso" /><asp:BoundField DataField="Fecha" HeaderText="Registro" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" /><asp:BoundField DataField="Detalle" HeaderText="Paquete" />
                        <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:N2}" /><asp:BoundField DataField="Estado" HeaderText="Estado" />
                    </Columns>
                </asp:GridView></div></details>
            <details class="hc-section" <%= gvCompras.Visible ? "" : "open" %>><summary style='<%= gvCompras.Visible ? "" : "display:none" %>'>Historial de correos</summary><div class="hc-scroll">
                <asp:GridView ID="gvCorreos" runat="server" CssClass="hc-table hc-mail-table" AutoGenerateColumns="false" GridLines="None" DataKeyNames="Id" AllowPaging="true" AllowCustomPaging="true" PageSize="10" OnPageIndexChanging="Paginar" OnRowCommand="Descargar" EmptyDataText="No hay correos registrados para este cliente.">
                    <PagerStyle CssClass="hc-pager" />
                    <Columns>
                        <asp:TemplateField HeaderText="Fecha" HeaderStyle-CssClass="hc-date-column" ItemStyle-CssClass="hc-date-column"><ItemTemplate>
                            <div class="hc-date"><strong><%# Eval("Fecha", "{0:dd/MM/yyyy}") %></strong><span><%# Eval("Fecha", "{0:HH:mm}") %></span></div>
                        </ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Estado" HeaderStyle-CssClass="hc-status-column" ItemStyle-CssClass="hc-status-column"><ItemTemplate>
                            <span class='<%# Convert.ToString(Eval("Tipo")) == "Recibido" ? "hc-kind hc-kind-in" : "hc-kind hc-kind-out" %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Tipo"))) %></span>
                            <asp:Label runat="server" CssClass="hc-state" Text='<%# Server.HtmlEncode(Convert.ToString(Eval("Estado"))) %>' Visible='<%# Convert.ToString(Eval("Estado")) != "ENVIADO" && Convert.ToString(Eval("Estado")) != "RECIBIDO" %>' />
                            <span class="hc-mailbox"><%# Convert.ToString(Eval("Tipo")) == "Recibido" ? "Bandeja de entrada" : Convert.ToBoolean(Eval("CopiadoEnEnviados")) ? "Copiado en Enviados" : "Copia pendiente" %></span>
                        </ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="Remitente" HeaderText="De" HeaderStyle-CssClass="hc-address-column" ItemStyle-CssClass="hc-address-column" />
                        <asp:BoundField DataField="Destinatarios" HeaderText="Para" HeaderStyle-CssClass="hc-address-column" ItemStyle-CssClass="hc-address-column" />
                        <asp:TemplateField HeaderText="Asunto y mensaje"><ItemTemplate>
                            <div class="hc-subject"><%# Server.HtmlEncode(Convert.ToString(Eval("Asunto"))) %></div>
                            <details class="hc-preview"><summary>Ver mensaje</summary><div class="hc-message-content"><p class="hc-text"><%# Server.HtmlEncode(Convert.ToString(Eval("Mensaje"))) %></p>
                                <asp:PlaceHolder runat="server" Visible='<%# !string.IsNullOrWhiteSpace(Convert.ToString(Eval("Adjuntos"))) %>'><p class="hc-attachments"><strong>Adjuntos:</strong> <%# Server.HtmlEncode(Convert.ToString(Eval("Adjuntos"))) %></p></asp:PlaceHolder></div></details>
                        </ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Descarga" HeaderStyle-CssClass="hc-download-column" ItemStyle-CssClass="hc-download-column"><ItemTemplate>
                            <asp:LinkButton runat="server" Text="Descargar correo" CommandName="Correo" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" CssClass="hc-btn hc-download radPreventDecorate" />
                        </ItemTemplate></asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div></details>
        </div>
        <div class="hc-actions"><asp:Button ID="btnSincronizar" runat="server" Text="Actualizar respuestas y Enviados" CssClass="hc-btn hc-btn-primary radPreventDecorate" CausesValidation="false" OnClick="Sincronizar" /><asp:Button runat="server" Text="×" CssClass="hc-btn radPreventDecorate app-dialog-close" CausesValidation="false" OnClick="Cerrar" aria-label="Cerrar" ToolTip="Cerrar" /></div>
    </section>
</asp:Panel>
