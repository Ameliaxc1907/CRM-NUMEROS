with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

# find where step-wizard-container ends
# it's followed by <div class="section-tabs-wrap">
target = '<div class="section-tabs-wrap">'
insert_text = '''
              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(5);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 5 ? "" : "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 5 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 5 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">6</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 5 ? "#3182ce" : "#4a5568" %>;">Resumen IVA</span>
                      <span style="font-size: 0.75rem; color: #718096;">Resumen declaración</span>
                  </div>
              </div>

              <div style="flex-grow: 1; height: 1px; background: #e2e8f0; margin: 0 15px;"></div>
  
              <div class="wizard-step" onclick="selectTab(6);" style="display: flex; align-items: center; gap: 12px; <%= RadTabStrip1.SelectedIndex == 6 ? "" : "opacity: 0.6;" %>">
                  <span class="step-number" style="background: <%= RadTabStrip1.SelectedIndex == 6 ? "#3182ce" : "#e2e8f0" %>; color: <%= RadTabStrip1.SelectedIndex == 6 ? "#ffffff" : "#4a5568" %>; width: 32px; height: 32px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 0.9rem;">7</span>
                  <div style="display: flex; flex-direction: column;">
                      <span style="font-weight: 700; font-size: 0.85rem; color: <%= RadTabStrip1.SelectedIndex == 6 ? "#3182ce" : "#4a5568" %>;">Reporte General</span>
                      <span style="font-size: 0.75rem; color: #718096;">Ingresos y retenciones</span>
                  </div>
              </div>
          </div>
          '''

# Replace the closing div of step-wizard-container with the new steps + closing div
text = text.replace('          </div>\n\n          <div class="section-tabs-wrap">', insert_text + '<div class="section-tabs-wrap">')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'w', encoding='utf-8') as f:
    f.write(text)