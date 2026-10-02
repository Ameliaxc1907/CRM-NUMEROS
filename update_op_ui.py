import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

# 1. Replace txtClientePotencialTelefono and Correo with DropDownList
txt_tel = r'<asp:TextBox ID="txtClientePotencialTelefono" runat="server" CssClass="op-input" ReadOnly="true" />'
ddl_tel = r'<asp:DropDownList ID="ddlClienteTelefonos" runat="server" CssClass="op-select" />'
text = text.replace(txt_tel, ddl_tel)

txt_cor = r'<asp:TextBox ID="txtClientePotencialCorreo" runat="server" CssClass="op-input" TextMode="Email" ReadOnly="true" />'
ddl_cor = r'<asp:DropDownList ID="ddlClienteCorreos" runat="server" CssClass="op-select" />'
text = text.replace(txt_cor, ddl_cor)

# 2. Add CC field in tabCorreo
cc_html = r'<div class="op-field"><label>Destinatario (Selec. arriba)</label><asp:TextBox ID="txtCrmDestinatario" runat="server" CssClass="op-input" /></div><div class="op-field"><label>CC (Con copia a)</label><asp:TextBox ID="txtCrmCC" runat="server" CssClass="op-input" placeholder="ejemplo@correo.com" /></div><div class="op-field" id="divCrmAsunto" runat="server"><label>Asunto</label><asp:TextBox ID="txtCrmAsunto" runat="server" CssClass="op-input" /></div>'
dest_asunto = r'<div class="op-field"><label>Destinatario</label><asp:TextBox ID="txtCrmDestinatario" runat="server" CssClass="op-input" /></div>\s*<div class="op-field" id="divCrmAsunto" runat="server"><label>Asunto</label><asp:TextBox ID="txtCrmAsunto" runat="server" CssClass="op-input" /></div>'
text = re.sub(dest_asunto, cc_html, text)

# 3. Move btnGuardar to op-left and rename to Grabar
old_btn = r'<asp:Button ID="btnGuardar" runat="server" Text="Guardar Cambios" CssClass="op-btn op-btn-primary" OnClick="btnGuardar_Click" />'
if old_btn in text:
    text = text.replace(old_btn, '')

insert_btn = '''
                        <div style="text-align:right; margin-top:15px; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 8px;">
                            <asp:Button ID="btnGuardar" runat="server" Text="Grabar" CssClass="op-btn op-btn-primary" OnClick="btnGuardar_Click" style="width:100%; font-size:1.1em; padding:12px;" />
                        </div>
'''
if "btnGuardar" not in text:
    info_negocio_end = r'(<div class="op-field"><label>Descripci&oacute;n</label><asp:TextBox ID="txtDescripcion" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>\s*</div>\s*</details>)'
    text = re.sub(info_negocio_end, r'\1' + insert_btn, text)

# 4. Wrap op-center in pnlInteracciones
op_center_start = r'(<div class="op-center">)'
op_center_replacement = r'''<asp:Panel ID="pnlInteracciones" runat="server" CssClass="op-center" Visible="false">
                    <div style="padding: 10px 15px; border-bottom: 1px solid #e2e8f0; display:flex; gap:15px; align-items:center; background:#f1f5f9;">
                        <span style="font-weight:bold; color:#0f172a; font-size:12px;">Estado General:</span>
                        <asp:DropDownList ID="ddlEstadoTimeline" runat="server" CssClass="op-select" style="max-width:200px; padding: 4px;" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoTimeline_SelectedIndexChanged">
                            <asp:ListItem Value="NUEVO">Nuevo</asp:ListItem>
                            <asp:ListItem Value="EN_ATENCION">En Atenci&oacute;n</asp:ListItem>
                            <asp:ListItem Value="REUNION">Reuni&oacute;n / Gesti&oacute;n</asp:ListItem>
                            <asp:ListItem Value="COTIZACION">Cotizaci&oacute;n</asp:ListItem>
                            <asp:ListItem Value="NEGOCIACION">Negociaci&oacute;n</asp:ListItem>
                            <asp:ListItem Value="GANADA">Ganada / Cerrada</asp:ListItem>
                            <asp:ListItem Value="PERDIDA">Perdida</asp:ListItem>
                        </asp:DropDownList>
                    </div>'''

if "pnlInteracciones" not in text:
    text = re.sub(op_center_start, op_center_replacement, text)
    text = re.sub(r'(</div>\s*</div>\s*</asp:Panel><asp:Panel ID="pnlTablero")', r'</asp:Panel>\n</div>\n</asp:Panel><asp:Panel ID="pnlTablero"', text)

# 5. Hide Etapa Actual panels
panels_to_hide = ['pnlDetalleNuevo', 'pnlDetalleEnAtencion', 'pnlDetalleReunion', 'pnlDetalleCotizacion', 'pnlDetalleNegociacion', 'pnlDetalleGanada', 'pnlDetallePerdida']
for panel in panels_to_hide:
    text = re.sub(f'<asp:Panel ID="{panel}" runat="server" CssClass="op-stage-detail"( Visible="false")?>', 
                  f'<asp:Panel ID="{panel}" runat="server" CssClass="op-stage-detail" style="display:none;" Visible="false">', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)