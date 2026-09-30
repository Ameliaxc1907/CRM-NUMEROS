with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

search_buttons = '''            <div style="display: flex; gap: 10px;">
                <button type="button" class="btn-help-link">Centro de ayuda</button>
                <button type="button" class="btn-help-link">Historial de declaraciones</button>
            </div>'''

replace_buttons = '''            <div style="display: flex; gap: 10px;">
                <asp:LinkButton ID="btnFinalizarInicio" runat="server" CssClass="btn-help-link" OnClick="btnFinalizarInicio_Click" OnClientClick="return confirm('¿Está seguro de finalizar este servicio?');" style="background:#10b981; color:white; border-color:#059669;">Finalizar Servicio</asp:LinkButton>
                <a href="PrincipalFlujo.aspx" target="_blank" class="btn-help-link" style="text-decoration:none; display:flex; align-items:center;">Ir a Flujo Principal</a>
                <button type="button" class="btn-help-link">Centro de ayuda</button>
                <button type="button" class="btn-help-link">Historial de declaraciones</button>
            </div>'''

text = text.replace(search_buttons, replace_buttons)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'w', encoding='utf-8') as f:
    f.write(text)