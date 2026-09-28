import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('} catch (Exception) { }', '} catch (Exception ex) { System.IO.File.WriteAllText(System.Web.HttpContext.Current.Server.MapPath("~/error_interaccion.txt"), ex.ToString()); }')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(text)