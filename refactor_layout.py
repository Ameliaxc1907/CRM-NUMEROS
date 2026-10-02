import re
with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

# 1. Hide the old Guardar button from header, and rename/move it.
# Wait, let's just make the old one Visible="false" and add a new one. Or move the literal code.
old_btn = r'<asp:Button ID="btnGuardar" runat="server" Text="Guardar Cambios" CssClass="op-btn op-btn-primary" OnClick="btnGuardar_Click" />'
if old_btn in text:
    text = text.replace(old_btn, '')

# 2. Add the button at the bottom of op-left, inside the Informacion del Negocio details?
# The user said "2. Información del Negocio, pero en un solo contenedor y un botón guardar cambios ... que dejemole solo como grabar".
# Let's put the button right after the details of Informacion del Negocio.
insert_btn = '''
                        <div style="text-align:right; margin-top:15px; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 8px;">
                            <asp:Button ID="btnGuardar" runat="server" Text="Grabar" CssClass="op-btn op-btn-primary" OnClick="btnGuardar_Click" style="width:100%; font-size:1.1em; padding:12px;" />
                        </div>
'''

info_negocio_end = r'(<div class="op-field"><label>Descripci&oacute;n</label><asp:TextBox ID="txtDescripcion" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>\s*</div>\s*</details>)'
text = re.sub(info_negocio_end, r'\1' + insert_btn, text)

# 3. Hide the Etapa Actual panels safely
panels_to_hide = ['pnlDetalleNuevo', 'pnlDetalleEnAtencion', 'pnlDetalleReunion', 'pnlDetalleResuelto', 'pnlDetalleResueltoOculto']
for panel in panels_to_hide:
    text = re.sub(f'<asp:Panel ID="{panel}" runat="server" CssClass="op-stage-detail"( Visible="false")?>', 
                  f'<asp:Panel ID="{panel}" runat="server" CssClass="op-stage-detail" style="display:none;">', text)

# 4. Wrap op-right content in pnlInteracciones
op_right_start = r'(<div class="op-right">)'
op_right_replacement = r'\1\n<asp:Panel ID="pnlInteracciones" runat="server" Visible="false">'
text = re.sub(op_right_start, op_right_replacement, text)

op_right_end = r'(</div>\s*</div>\s*</asp:Panel><!-- end op-layout -->)'
# Wait, let's find the end of op-right properly.
# op-right closes before op-layout closes.
# op-layout closes with: </div>\n</asp:Panel><asp:Panel ID="pnlTablero"
text = re.sub(r'(</div>\s*</div>\s*</asp:Panel><asp:Panel ID="pnlTablero")', r'</asp:Panel>\1', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)