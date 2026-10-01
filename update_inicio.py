with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

# 1. Update Custom HTML Wizard Steps
wizard_step_4 = '''<div class="wizard-step" onclick="selectTab(4);" style="display: flex; align-items: center; gap: 12px; 
<%= RadTabStrip1.SelectedIndex == 4 ? "": "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 4 ? "#3182ce" : 
"#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 4 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; 
border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 
0.9rem;">5</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 4 ? 
"#3182ce" : "#4a5568" %>;">Reportes</span>
                      <span style="font-size: 0.75rem; color: #718096;">Resúmenes y reportes</span>
                  </div>
              </div>'''

if wizard_step_4 not in text:
    # If encoding was messed up for 'Resúmenes'
    wizard_step_4_alt = '''<div class="wizard-step" onclick="selectTab(4);" style="display: flex; align-items: center; gap: 12px; 
<%= RadTabStrip1.SelectedIndex == 4 ? "": "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 4 ? "#3182ce" : 
"#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 4 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; 
border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 
0.9rem;">5</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 4 ? 
"#3182ce" : "#4a5568" %>;">Reportes</span>
                      <span style="font-size: 0.75rem; color: #718096;">Resǧmenes y reportes</span>
                  </div>
              </div>'''
    if wizard_step_4_alt in text:
        wizard_step_4 = wizard_step_4_alt

new_wizard_steps = wizard_step_4 + '''
              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(5);" style="display: flex; align-items: center; gap: 12px; 
<%= RadTabStrip1.SelectedIndex == 5 ? "": "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 5 ? "#3182ce" : 
"#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 5 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; 
border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 
0.9rem;">6</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 5 ? 
"#3182ce" : "#4a5568" %>;">Resumen IVA</span>
                      <span style="font-size: 0.75rem; color: #718096;">Resumen de declaración</span>
                  </div>
              </div>
              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(6);" style="display: flex; align-items: center; gap: 12px; 
<%= RadTabStrip1.SelectedIndex == 6 ? "": "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 6 ? "#3182ce" : 
"#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 6 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; 
border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 
0.9rem;">7</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 6 ? 
"#3182ce" : "#4a5568" %>;">Reporte Ing./Ret./Gas.</span>
                      <span style="font-size: 0.75rem; color: #718096;">Reporte general</span>
                  </div>
              </div>'''

text = text.replace(wizard_step_4, new_wizard_steps)

# 2. Update RadTabStrip1 Tabs
rad_tabs = '''<telerik:RadTab Text="REPORTES" Width="150px" Height="40px"></telerik:RadTab>
                    </Tabs>'''
new_rad_tabs = '''<telerik:RadTab Text="REPORTES" Width="150px" Height="40px"></telerik:RadTab>
                        <telerik:RadTab Text="RESUMEN IVA" Width="150px" Height="40px"></telerik:RadTab>
                        <telerik:RadTab Text="REPORTE IRG" Width="150px" Height="40px"></telerik:RadTab>
                    </Tabs>'''
text = text.replace(rad_tabs, new_rad_tabs)

# 3. Add RadPageViews
reportes_view = '''<telerik:RadPageView runat="server" ID="REPORTES" CssClass="fixed-page-height" ContentUrl="ReportesCliente.aspx">
        </telerik:RadPageView>'''
new_reportes_view = reportes_view + '''

        <telerik:RadPageView runat="server" ID="RESUMEN_IVA" CssClass="fixed-page-height">
            <asp:Literal ID="ltrResumenIva" runat="server"></asp:Literal>
        </telerik:RadPageView>

        <telerik:RadPageView runat="server" ID="REPORTE_IRG" CssClass="fixed-page-height">
            <asp:Literal ID="ltrReporteIrg" runat="server"></asp:Literal>
        </telerik:RadPageView>'''
text = text.replace(reportes_view, new_reportes_view)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'w', encoding='utf-8') as f:
    f.write(text)