<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="EfactIntegracionPanel.ascx.cs" Inherits="AspxMvc.Controls.EfactIntegracionPanel" %>
<section class="fe-panel" aria-label="Consulta de integración Efact" style="padding:16px;margin-bottom:16px">
    <h3>Efact · saldo, operaciones y seguimiento</h3>
    <p role="status" aria-live="polite"><asp:Literal ID="litEstadoEfact" runat="server" Mode="Encode" /></p>

    <%-- Sección de Historial de Recargas (Modo DOCUMENTOS) - Formato Efact Dashboard --%>
    <asp:Panel ID="pnlPaqueteHistorial" runat="server" Visible="false" CssClass="fe-field" style="margin-top:12px;">
        <h4 style="margin:0 0 8px 0;color:#0c4a6e;font-size:1.05rem;">Historial de recargas de documentos</h4>
        <asp:Label ID="lblHistorialMensaje" runat="server" CssClass="fe-help" style="display:block;margin-bottom:8px;" />
        <div class="fe-invoice-scroll" style="max-height:420px;overflow-y:auto;border:1px solid #e2e8f0;border-radius:8px;margin-top:8px;background:#ffffff;">
            <asp:GridView ID="gvHistorialRecargas" runat="server" AutoGenerateColumns="False" CssClass="efact-historial-table" GridLines="None" EmptyDataText="No se registraron recargas en Efact.">
                <HeaderStyle CssClass="efact-th" />
                <RowStyle CssClass="efact-row" />
                <Columns>
                    <asp:TemplateField HeaderText="CLIENTE" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <div style="font-weight:700;color:#111827;line-height:1.25;"><%# Eval("ClienteNombre") %></div>
                            <div style="font-size:0.83rem;color:#6b7280;margin-top:2px;"><%# Eval("ClienteEmail") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="SERVICIO" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <span style="display:inline-flex;align-items:center;gap:4px;padding:3px 9px;border-radius:6px;background-color:#ecfdf5;color:#059669;font-weight:700;font-size:0.8rem;border:1px solid #a7f3d0;white-space:nowrap;">
                                &#128196; E-FACT
                            </span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="PAQUETE / PLAN" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <div style="font-weight:700;color:#111827;max-width:180px;line-height:1.25;"><%# Eval("PaquetePlan") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="SUBTOTAL" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <span style="font-weight:700;color:#111827;"><%# Eval("Subtotal") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="IVA" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <span style="font-weight:700;color:#111827;"><%# Eval("Iva") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="TOTAL" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <span style="font-weight:700;color:#f59e0b;font-size:1.02rem;"><%# Eval("Total") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="FECHA VENTA" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <div style="color:#4b5563;font-size:0.88rem;"><%# Eval("FechaVentaFecha") %></div>
                            <div style="color:#4b5563;font-size:0.83rem;"><%# Eval("FechaVentaHora") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="CANAL" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <div style="color:#4b5563;font-size:0.88rem;"><%# Eval("Canal") %></div>
                            <div style="color:#4b5563;font-size:0.83rem;"><%# Eval("CanalDetalle") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="VENDEDOR" HeaderStyle-CssClass="efact-th" ItemStyle-CssClass="efact-td">
                        <ItemTemplate>
                            <div style="color:#4b5563;font-size:0.88rem;line-height:1.25;"><%# Eval("Vendedor") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
        <style>
            .efact-historial-table { width: 100%; border-collapse: collapse; min-width: 900px; }
            .efact-historial-table th.efact-th { padding: 12px 14px; background: #ffffff; color: #1e293b; font-size: 0.8rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.04em; border-bottom: 2px solid #e2e8f0; text-align: left; white-space: nowrap; }
            .efact-historial-table td.efact-td { padding: 14px 14px; border-bottom: 1px solid #f1f5f9; vertical-align: middle; background-color: #f8fafc; font-size: 0.92rem; }
            .efact-historial-table tr:hover td.efact-td { background-color: #f1f5f9; }
        </style>
    </asp:Panel>

    <%-- Panel de Gestión para Modo FIRMA / Acciones manuales --%>
    <asp:Panel ID="pnlFirmaGestion" runat="server" Visible="false">
        <div class="fe-actions" style="display:flex;flex-wrap:wrap;gap:8px;margin-bottom:12px;">
            <asp:Button ID="btnSaldoEfact" runat="server" Text="Consultar saldo documental" CssClass="fe-btn radPreventDecorate" CausesValidation="false" OnClick="ConsultarSaldo_Click" OnClientClick="this.value='Consultando…';" />
            <asp:Button ID="btnOperacionesEfact" runat="server" Text="Ver operaciones registradas" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="false" OnClick="ListarOperaciones_Click" />
            <asp:Button ID="btnAbrirRecarga" runat="server" Text="Solicitar recarga..." CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="false" OnClick="AbrirRecarga_Click" Visible="false" />
            <asp:Button ID="btnAbrirFirma" runat="server" Text="Preparar solicitud firma..." CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="false" OnClick="AbrirFirma_Click" Visible="false" />
        </div>

        <%-- Panel de Recarga Comercial (Flujo D) --%>
        <asp:Panel ID="pnlRecargaAccion" runat="server" Visible="false" CssClass="fe-field" style="background:#f8fafc;padding:12px;border:1px solid #e2e8f0;border-radius:6px;margin-bottom:12px;">
            <strong>Solicitud comercial de recarga de documentos</strong>
            <p style="margin:4px 0 8px 0;"><small>Seleccione el paquete comercial autorizado antes de confirmar el envío.</small></p>
            <div style="display:flex;gap:8px;align-items:center;margin-bottom:8px;">
                <asp:DropDownList ID="ddlPaqueteRecarga" runat="server" CssClass="fe-input" style="flex:1;">
                    <asp:ListItem Value="25|11.50">25 documentos — USD $11.50 (IVA incluido)</asp:ListItem>
                    <asp:ListItem Value="120|31.74">120 documentos — USD $31.74 (IVA incluido)</asp:ListItem>
                    <asp:ListItem Value="600|69.00">600 documentos — USD $69.00 (IVA incluido)</asp:ListItem>
                    <asp:ListItem Value="ILIMITADO|90.00">ILIMITADO — USD $90.00 (IVA incluido)</asp:ListItem>
                </asp:DropDownList>
                <asp:Button ID="btnConfirmarRecarga" runat="server" Text="Confirmar y enviar recarga" CssClass="fe-btn radPreventDecorate" CausesValidation="false" OnClick="ConfirmarRecarga_Click" OnClientClick="if(!confirm('¿Confirma el envío de la recarga comercial a Efact?')) return false; this.disabled=true; this.value='Enviando…';" UseSubmitBehavior="false" />
                <asp:Button ID="btnCancelarRecarga" runat="server" Text="Cancelar" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="false" OnClick="CancelarRecarga_Click" />
            </div>
        </asp:Panel>

        <%-- Panel de Solicitud de Firma (Flujo F) --%>
        <asp:Panel ID="pnlFirmaAccion" runat="server" Visible="false" CssClass="fe-field" style="background:#f8fafc;padding:12px;border:1px solid #e2e8f0;border-radius:6px;margin-bottom:12px;">
            <strong>Preparación de solicitud de firma electrónica</strong>
            <p style="margin:4px 0 8px 0;"><small>Revisa los datos del formulario y confirma la transferencia segura hacia Efact.</small></p>
            <asp:Label ID="lblResumenFirma" runat="server" CssClass="fe-help" style="display:block;margin-bottom:8px;" />
            <div style="display:flex;gap:8px;">
                <asp:Button ID="btnConfirmarFirma" runat="server" Text="Confirmar y transferir firma" CssClass="fe-btn radPreventDecorate" CausesValidation="false" OnClick="ConfirmarFirma_Click" OnClientClick="if(!confirm('¿Confirma el envío de la solicitud de firma a Efact?')) return false; this.disabled=true; this.value='Enviando…';" UseSubmitBehavior="false" />
                <asp:Button ID="btnCancelarFirma" runat="server" Text="Cancelar" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="false" OnClick="CancelarFirma_Click" />
            </div>
        </asp:Panel>

        <%-- Panel de Operaciones Registradas y Consulta Directa --%>
        <asp:Panel ID="pnlOperacionesEfact" runat="server" Visible="false" CssClass="fe-field">
            <label>Operación registrada en Efact</label>
            <div style="display:flex;gap:8px;margin-bottom:8px;">
                <asp:DropDownList ID="ddlOperacionEfact" runat="server" CssClass="fe-input" style="flex:1;" />
                <asp:Button ID="btnConsultarEstadoEfact" runat="server" Text="Consultar estado" CssClass="fe-btn radPreventDecorate" CausesValidation="false" OnClick="ConsultarEstado_Click" OnClientClick="this.value='Consultando…';" />
            </div>
        </asp:Panel>

        <div class="fe-field" style="margin-top:10px;">
            <label>Consulta directa de identificador externo (PurchaseId / SolicitudId)</label>
            <div style="display:flex;gap:8px;">
                <asp:TextBox ID="txtIdentificadorDirecto" runat="server" CssClass="fe-input" placeholder="Ej. purchaseId (GUID) o solicitudId (numérico)" style="flex:1;" />
                <asp:Button ID="btnConsultarDirecto" runat="server" Text="Consultar ID externo" CssClass="fe-btn fe-btn--secondary radPreventDecorate" CausesValidation="false" OnClick="ConsultarDirecto_Click" OnClientClick="this.value='Consultando…';" />
            </div>
        </div>

        <div style="margin-top:12px;">
            <p><asp:Literal ID="litDetalleEfact" runat="server" Mode="Encode" /></p>
            <asp:Image ID="imgEvidenciaEfact" runat="server" EnableViewState="false" Visible="false" AlternateText="Evidencia Efact validada" style="max-width:100%;max-height:280px;display:block;margin-top:8px;" />
            <div style="display:flex;gap:8px;margin-top:8px;">
                <asp:HyperLink ID="lnkEvidenciaEfact" runat="server" EnableViewState="false" Visible="false" Text="Descargar evidencia validada" CssClass="fe-btn fe-btn--secondary" />
                <asp:HyperLink ID="lnkPagoFirma" runat="server" EnableViewState="false" Visible="false" Target="_blank" Rel="noopener noreferrer" Text="Abrir enlace de pago seguro" CssClass="fe-btn fe-btn--success" />
            </div>
        </div>
        <p style="margin-top:8px;"><small>Los estados de pago, aprobación, saldo aplicado y autorización de factura se consultan por separado.</small></p>
    </asp:Panel>
</section>
