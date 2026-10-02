import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

# 1. Hide the old Guardar button from header, and move it to op-left
# (I already removed it in the previous script! Let's check if it's there.)
old_btn = r'<asp:Button ID="btnGuardar" runat="server" Text="Guardar Cambios" CssClass="op-btn op-btn-primary" OnClick="btnGuardar_Click" />'
if old_btn in text:
    text = text.replace(old_btn, '')

# Add the new button if not already added
insert_btn = '''
                        <div style="text-align:right; margin-top:15px; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 8px;">
                            <asp:Button ID="btnGuardar" runat="server" Text="Grabar" CssClass="op-btn op-btn-primary" OnClick="btnGuardar_Click" style="width:100%; font-size:1.1em; padding:12px;" />
                        </div>
'''
if "btnGuardar" not in text:
    # Append it to op-left end
    info_negocio_end = r'(<div class="op-field"><label>Descripci&oacute;n</label><asp:TextBox ID="txtDescripcion" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>\s*</div>\s*</details>)'
    text = re.sub(info_negocio_end, r'\1' + insert_btn, text)

# 2. Wrap op-center in pnlInteracciones and add the Estado dropdown
op_center_start = r'(<div class="op-center">)'
op_center_replacement = r'''<asp:Panel ID="pnlInteracciones" runat="server" CssClass="op-center" Visible="false">
                    <div style="padding: 10px 15px; border-bottom: 1px solid #e2e8f0; display:flex; gap:15px; align-items:center; background:#f1f5f9;">
                        <span style="font-weight:bold; color:#0f172a; font-size:12px;">Estado General:</span>
                        <asp:DropDownList ID="ddlEstadoTimeline" runat="server" CssClass="op-select" style="max-width:200px; padding: 4px;" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoTimeline_SelectedIndexChanged">
                            <asp:ListItem Value="NUEVO">Nuevo</asp:ListItem>
                            <asp:ListItem Value="EN_ATENCION">En Atenci&oacute;n</asp:ListItem>
                            <asp:ListItem Value="REUNION">Reuni&oacute;n / Gesti&oacute;n</asp:ListItem>
                            <asp:ListItem Value="RESUELTO">Resuelto / Cerrado</asp:ListItem>
                        </asp:DropDownList>
                    </div>'''

if "pnlInteracciones" not in text:
    text = re.sub(op_center_start, op_center_replacement, text)
    # Replace the matching </div> for op-center
    # Since op-center is the last div before </div><!-- end op-layout -->
    # op-layout ends with </div>\n</asp:Panel><asp:Panel ID="pnlTablero"
    text = re.sub(r'(</div>\s*</div>\s*</asp:Panel><asp:Panel ID="pnlTablero")', r'</asp:Panel>\n</div>\n</asp:Panel><asp:Panel ID="pnlTablero"', text)

# 3. Hide Etapa Actual panels
panels_to_hide = ['pnlDetalleNuevo', 'pnlDetalleEnAtencion', 'pnlDetalleReunion', 'pnlDetalleResuelto', 'pnlDetalleResueltoOculto']
for panel in panels_to_hide:
    text = re.sub(f'<asp:Panel ID="{panel}" runat="server" CssClass="op-stage-detail"( Visible="false")?>', 
                  f'<asp:Panel ID="{panel}" runat="server" CssClass="op-stage-detail" style="display:none;" Visible="false">', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)