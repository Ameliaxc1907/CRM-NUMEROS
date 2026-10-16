<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="EfactIntegracionPanel.ascx.cs" Inherits="AspxMvc.Controls.EfactIntegracionPanel" %>
<section class="fe-panel" aria-label="Consulta de integración Efact" style="padding:16px;margin-bottom:16px">
    <h3>Efact · saldo, operaciones y seguimiento</h3>
    <p role="status" aria-live="polite"><asp:Literal ID="litEstadoEfact" runat="server" Mode="Encode" /></p>

    <%-- Sección de Historial de Recargas (Modo DOCUMENTOS) --%>
    <asp:Panel ID="pnlPaqueteHistorial" runat="server" Visible="false" CssClass="fe-field" style="margin-top:12px;">
        <h4 style="margin:0 0 8px 0;color:#0c4a6e;font-size:1.05rem;">Historial de recargas de documentos</h4>
        <asp:Label ID="lblHistorialMensaje" runat="server" CssClass="fe-help" style="display:block;margin-bottom:8px;" />
        <div class="fe-invoice-scroll" style="max-height:360px;overflow-y:auto;border:1px solid #dbe4ef;border-radius:6px;margin-top:8px;">
            <asp:GridView ID="gvHistorialRecargas" runat="server" AutoGenerateColumns="False" CssClass="fe-invoice-grid" GridLines="None" EmptyDataText="No se registraron recargas en Efact.">
                <Columns>
                    <asp:BoundField DataField="FechaSolicitud" HeaderText="Fecha de solicitud" ItemStyle-CssClass="fe-invoice-text" />
                    <asp:BoundField DataField="CantidadDocumentos" HeaderText="Cantidad de documentos" ItemStyle-CssClass="fe-invoice-number" />
                    <asp:BoundField DataField="MontoTotal" HeaderText="Monto total" ItemStyle-CssClass="fe-invoice-number" />
                    <asp:BoundField DataField="EstadoRecarga" HeaderText="Estado de la recarga" ItemStyle-CssClass="fe-invoice-text" />
                    <asp:BoundField DataField="FormaPago" HeaderText="Forma de pago" ItemStyle-CssClass="fe-invoice-text" />
                    <asp:BoundField DataField="Referencia" HeaderText="Referencia" ItemStyle-CssClass="fe-invoice-text" />
                    <asp:BoundField DataField="NumeroFactura" HeaderText="Número de factura" ItemStyle-CssClass="fe-invoice-text" />
                    <asp:BoundField DataField="EstadoFactura" HeaderText="Estado de la factura" ItemStyle-CssClass="fe-invoice-text" />
                    <asp:BoundField DataField="SaldoAplicado" HeaderText="Saldo aplicado" ItemStyle-CssClass="fe-invoice-text" />
                </Columns>
            </asp:GridView>
        </div>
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
