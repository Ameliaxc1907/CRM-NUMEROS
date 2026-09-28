import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('} catch (Exception) { }', '} catch (Exception ex) { throw new Exception("Error insertando interaccion: " + ex.Message + "\\nSQL: " + sql, ex); }')
text = text.replace('} catch (Exception ex) { System.IO.File.WriteAllText(System.Web.HttpContext.Current.Server.MapPath("~/error_interaccion.txt"), ex.ToString()); }', '} catch (Exception ex) { throw new Exception("Error insertando interaccion: " + ex.Message + "\\nSQL: " + sql, ex); }')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(text)