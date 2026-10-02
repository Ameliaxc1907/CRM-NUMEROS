with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re
# Just append it before the final '}' of the class
class_end = text.rfind('}')
if class_end != -1:
    # We need to find the second to last '}' because of the namespace.
    # Actually, just search for 'public partial class ServicioClienteCRM' and insert after it
    match = re.search(r'public partial class ServicioClienteCRM\s*\{', text)
    if match:
        insert = '''
        /// <summary>
        /// Control pnlInteracciones.
        /// </summary>
        /// <remarks>
        /// Campo generado automáticamente.
        /// Para modificarlo, mueva la declaración del campo del archivo del diseñador al archivo de código subyacente.
        /// </remarks>
        protected global::System.Web.UI.WebControls.Panel pnlInteracciones;
        
        /// <summary>
        /// Control ddlEstadoTimeline.
        /// </summary>
        /// <remarks>
        /// Campo generado automáticamente.
        /// Para modificarlo, mueva la declaración del campo del archivo del diseñador al archivo de código subyacente.
        /// </remarks>
        protected global::System.Web.UI.WebControls.DropDownList ddlEstadoTimeline;
'''
        text = text[:match.end()] + insert + text[match.end():]

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'w', encoding='utf-8') as f:
    f.write(text)