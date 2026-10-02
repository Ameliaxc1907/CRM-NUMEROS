with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

# Remove style="display:none;" and add Visible="false" for all panels
panels = ['pnlDetalleNuevo', 'pnlDetalleEnAtencion', 'pnlDetalleReunion', 'pnlDetalleResuelto', 'pnlDetalleResueltoOculto']
for p in panels:
    text = re.sub(f'<asp:Panel ID="{p}" runat="server" CssClass="op-stage-detail" style="display:none;">', 
                  f'<asp:Panel ID="{p}" runat="server" CssClass="op-stage-detail" Visible="false">', text)

# Fix the closing tags at the bottom. We have:
#                    <div class="crm-timeline-container">
#                        ...
#                        <asp:Literal ID="litCrmTimeline" runat="server" />
#                    </div>
#                </asp:Panel></asp:Panel>
# </div>
# </asp:Panel><asp:Panel ID="pnlTablero"
# We want it to be:
#                    </div>
#                </asp:Panel>
#            </div>
#        </div>
# </asp:Panel><asp:Panel ID="pnlTablero"

bad_ending = r'''                        <asp:Literal ID="litCrmTimeline" runat="server" />
                    </div>
                </asp:Panel></asp:Panel>
</div>
</asp:Panel><asp:Panel ID="pnlTablero" runat="server">'''

good_ending = r'''                        <asp:Literal ID="litCrmTimeline" runat="server" />
                    </div>
                </asp:Panel>
            </div>
        </div>
</asp:Panel><asp:Panel ID="pnlTablero" runat="server">'''

text = text.replace(bad_ending, good_ending)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)