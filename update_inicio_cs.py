with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx.cs', 'r', encoding='latin-1') as f:
    text = f.read()

# 1. Update cargaCliente(idCli)
search_cargacliente = '''                lblNombre.Text = c.nombreRazonSocial;
                lblRuc.Text = c.numeroIdentificacion;'''

replace_cargacliente = '''                lblNombre.Text = c.nombreRazonSocial;
                try {
                    if (!lblServicio_Header.Text.Contains(c.nombreRazonSocial)) {
                        lblServicio_Header.Text = lblServicio.Text + " - " + c.nombreRazonSocial;
                    }
                } catch {}
                lblRuc.Text = c.numeroIdentificacion;'''

text = text.replace(search_cargacliente, replace_cargacliente)

# 2. Update RadTabStrip1_TabClick1
search_tabclick = '''            try {
                lblServicio_Header.Text = lblServicio.Text;
            } catch {}'''

replace_tabclick = '''            try {
                lblServicio_Header.Text = lblServicio.Text + " - " + lblNombre.Text;
            } catch {}'''

text = text.replace(search_tabclick, replace_tabclick)

# 3. Add btnFinalizarInicio_Click
add_method = '''
        protected void btnFinalizarInicio_Click(object sender, EventArgs e)
        {
            try
            {
                int cod = Clases.v.validaNumInt(lblIdMovimiento.Text);
                if (cod <= 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorSinMovimiento",
                        "alert('No se pudo identificar el servicio activo para finalizar.');", true);
                    return;
                }

                using (Datos.DB_9AE444_facturacionAvEntities dbVenta = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var vta = dbVenta.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == cod);
                    if (vta != null)
                    {
                        int idServicioVta = vta.idServicio ?? 0;
                        var srvVta = dbVenta.GTSERVICIOS.FirstOrDefault(s => s.idServicio == idServicioVta);
                        string descVta = srvVta != null ? (srvVta.descripcion ?? "") : "";

                        if (AspxMvc.GestionTributaria.HerenciaStore.EsHerencia(idServicioVta, descVta))
                        {
                            string errorHerencia;
                            if (!AspxMvc.GestionTributaria.HerenciaStore.PuedeFinalizar(cod, out errorHerencia))
                            {
                                ScriptManager.RegisterClientScriptBlock(this, GetType(), "bloqueoFinalizarHerencia",
                                    "alert(" + AspxMvc.GestionTributaria.HerenciaStore.Serializador().Serialize(errorHerencia).Replace("<", "\\\\u003c") + ");", true);
                                return;
                            }
                        }

                        if (AspxMvc.GestionTributaria.AnexoPatrimonialStore.EsAnexoPatrimonial(idServicioVta, descVta))
                        {
                            var estadoAnalisis = AspxMvc.GestionTributaria.AnexoPatrimonialStore.ObtenerEstadoAnalisis(cod);
                            if (!estadoAnalisis.PuedeFinalizar)
                            {
                                ScriptManager.RegisterClientScriptBlock(this, GetType(), "bloqueoFinalizarPatrimonial",
                                    "alert('El Anexo Patrimonial requiere validación de las 3 categorías (Inmuebles, Vehículos, Bienes Muebles), confirmación del análisis y generación del archivo ZIP antes de finalizar. Ingrese a la gestión para completar el flujo.');", true);
                                return;
                            }
                        }
                    }
                }

                int usuarioId = 0;
                if (Session["userId"] != null)
                    usuarioId = Convert.ToInt32(Session["userId"]);

                if (!AspxMvc.VentasFlujoService.FinalizarVenta(cod, usuarioId))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorFinalizar",
                        "alert('No fue posible finalizar el servicio.');", true);
                }
                else
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "okFinalizar",
                        "alert('El servicio ha sido finalizado con éxito.'); window.location.href = window.location.href;", true);
                }
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorExcFinalizar",
                    "alert('Error al finalizar el servicio: " + ex.Message.Replace("'", "") + "');", true);
            }
        }
'''

# insert before the last closing brace.
last_brace = text.rfind('}')
if last_brace != -1:
    second_last = text.rfind('}', 0, last_brace)
    if second_last != -1:
        text = text[:second_last] + add_method + text[second_last:]

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx.cs', 'w', encoding='latin-1') as f:
    f.write(text)