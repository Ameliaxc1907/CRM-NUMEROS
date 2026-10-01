import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

# 1. Update Custom HTML Wizard Steps
wizard_pattern = r'(<div class="wizard-step"[^>]*onclick="selectTab\(4\);".*?</div>\s*</div>)'
wizard_match = re.search(wizard_pattern, text, re.DOTALL)
if wizard_match:
    new_wizard_steps = wizard_match.group(1) + '''
              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(5);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 5 ? "" : "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 5 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 5 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">6</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 5 ? "#3182ce" : "#4a5568" %>;">Resumen IVA</span>
                      <span style="font-size: 0.75rem; color: #718096;">Resumen de declaración</span>
                  </div>
              </div>
              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(6);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 6 ? "" : "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 6 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 6 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">7</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 6 ? "#3182ce" : "#4a5568" %>;">Reporte Ing./Ret./Gas.</span>
                      <span style="font-size: 0.75rem; color: #718096;">Reporte general</span>
                  </div>
              </div>'''
    text = text[:wizard_match.start(1)] + new_wizard_steps + text[wizard_match.end(1):]
else:
    print("WARNING: wizard_step_4 not found!")

# 2. Update RadTabStrip1 Tabs
rad_pattern = r'(<telerik:RadTab Text="REPORTES" Width="150px" Height="40px"></telerik:RadTab>\s*)</Tabs>'
rad_match = re.search(rad_pattern, text)
if rad_match:
    new_rad_tabs = rad_match.group(1) + '''<telerik:RadTab Text="RESUMEN IVA" Width="150px" Height="40px"></telerik:RadTab>
                          <telerik:RadTab Text="REPORTE IRG" Width="150px" Height="40px"></telerik:RadTab>
                      </Tabs>'''
    text = text[:rad_match.start(0)] + new_rad_tabs + text[rad_match.end(0):]
else:
    print("WARNING: rad_tabs not found!")

# 3. Add RadPageViews
reportes_pattern = r'(<telerik:RadPageView runat="server" ID="REPORTES"[^>]*>\s*</telerik:RadPageView>)'
reportes_match = re.search(reportes_pattern, text)
if reportes_match:
    new_reportes_view = reportes_match.group(1) + '''

          <telerik:RadPageView runat="server" ID="RESUMEN_IVA" CssClass="fixed-page-height" ContentUrl="ResumenDeclaracionIva.aspx"></telerik:RadPageView>

          <telerik:RadPageView runat="server" ID="REPORTE_IRG" CssClass="fixed-page-height" ContentUrl="ReporteIngresosRetencionesGastos.aspx"></telerik:RadPageView>'''
    text = text[:reportes_match.start(1)] + new_reportes_view + text[reportes_match.end(1):]
else:
    print("WARNING: reportes_view not found!")

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)