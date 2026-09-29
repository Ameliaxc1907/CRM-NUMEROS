with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'r', encoding='utf-8') as f:
    text = f.read()

injection = '''
        /// <summary>
        /// Control txtCotizacionComentarios.
        /// </summary>
        /// <remarks>
        /// Campo generado autom\u00e1ticamente.
        /// Para modificarlo, mueva la declaraci\u00f3n del campo del archivo del dise\u00f1ador al archivo de c\u00f3digo subyacente.
        /// </remarks>
        protected global::System.Web.UI.WebControls.TextBox txtCotizacionComentarios;
'''

if 'txtCotizacionComentarios' not in text:
    text = text.replace('    public partial class ServicioClienteCRM\n    {', '    public partial class ServicioClienteCRM\n    {' + injection)
    with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'w', encoding='utf-8') as f:
        f.write(text)