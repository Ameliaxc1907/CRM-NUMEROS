with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

def replace_return(method_name, condition, replacement):
    global text
    # Finding the method and replacing the specific condition inside it
    start_idx = text.find(method_name)
    if start_idx != -1:
        end_idx = text.find('}', start_idx)
        method_body = text[start_idx:end_idx]
        new_body = method_body.replace(condition, replacement)
        text = text[:start_idx] + new_body + text[end_idx:]

alert_msg = "ScriptManager.RegisterStartupScript(this, GetType(), \"avisoNuevo\", \"alert('Debe crear el caso primero haciendo clic en el botn [Guardar Cambios] arriba a la derecha, antes de registrar interacciones.');\", true); return;"

replace_return('btnCrmGuardarNota_Click', 
               'if (SeguimientoActual <= 0 || string.IsNullOrWhiteSpace(txtCrmNota.Text)) return;', 
               f'if (SeguimientoActual <= 0) {{ {alert_msg} }} if (string.IsNullOrWhiteSpace(txtCrmNota.Text)) return;')

replace_return('btnRegistrarWAEnviado_Click',
               'if (SeguimientoActual <= 0) return;',
               f'if (SeguimientoActual <= 0) {{ {alert_msg} }}')

replace_return('btnCrmGuardarRespuestaWA_Click',
               'if (SeguimientoActual <= 0) return;',
               f'if (SeguimientoActual <= 0) {{ {alert_msg} }}')

replace_return('btnCrmGuardarLlamada_Click',
               'if (SeguimientoActual <= 0) return;',
               f'if (SeguimientoActual <= 0) {{ {alert_msg} }}')

replace_return('btnCrmEnviarMensaje_Click',
               'if (SeguimientoActual <= 0) return;',
               f'if (SeguimientoActual <= 0) {{ {alert_msg} }}')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)