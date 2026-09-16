using System;
using System.IO;
using System.Text.RegularExpressions;

class Program {
    static void Main() {
        string path = @"c:\sistemas\CRM\AspxMvc\GestionTributaria\Oportunidades.aspx";
        string c = File.ReadAllText(path, System.Text.Encoding.GetEncoding(1252));
        
        int start = c.IndexOf("<asp:Panel ID=\"pnlFormulario\"");
        int end = c.IndexOf("</asp:Panel>", c.IndexOf("op-form-actions")) + 12;
        
        string formContent = c.Substring(start, end - start);
        Console.WriteLine("Extracted form length: " + formContent.Length);
        
        // We will build a completely new formContent
        string newFormContent = @"<asp:Panel ID=""pnlFormulario"" runat=""server"" Visible=""false"" CssClass=""op-form"">
    <div class=""op-form-head"" style=""display:flex; justify-content:space-between; align-items:center;"">
        <h2><asp:Literal ID=""litTituloFormulario"" runat=""server"" Text=""Nueva oportunidad"" /></h2>
        <div>
            <asp:Button ID=""btnCerrarFormulario"" runat=""server"" Text=""&times;"" CssClass=""op-btn op-btn-light"" OnClick=""btnCerrarFormulario_Click"" CausesValidation=""false"" />
        </div>
    </div>
    
    <div class=""crm-layout"">
        <!-- LEFT COLUMN -->
        <div class=""crm-left"">
            <asp:Label ID=""lblMensaje"" runat=""server"" Visible=""false"" CssClass=""op-message"" />
            <div class=""op-section-title"">1. Cliente y origen</div>
            <div id=""opClientePotencial"" class=""op-form-grid"">
                <div class=""op-field""><label>Origen del contacto</label><asp:DropDownList ID=""ddlOrigen"" runat=""server"" CssClass=""op-select""><asp:ListItem>Referido</asp:ListItem><asp:ListItem>TikTok</asp:ListItem><asp:ListItem>Instagram</asp:ListItem><asp:ListItem>Facebook</asp:ListItem><asp:ListItem>Web</asp:ListItem><asp:ListItem>WhatsApp</asp:ListItem><asp:ListItem>Llamada</asp:ListItem><asp:ListItem>Otro</asp:ListItem></asp:DropDownList></div>
                <div class=""op-field""><label>Fecha de creacin</label><div class=""op-readonly""><asp:Label ID=""lblFechaCreacion"" runat=""server"" /></div></div>
                <div class=""op-field""><label>Vendedor responsable</label><div class=""op-readonly""><asp:Label ID=""lblResponsable"" runat=""server"" /></div></div>
                <div class=""op-field""><label>Nombre completo</label><asp:TextBox ID=""txtClientePotencialNombre"" runat=""server"" CssClass=""op-input"" placeholder=""Nombre completo del cliente potencial"" /></div>
                <div class=""op-field""><label>Correo electr&oacute;nico</label><asp:TextBox ID=""txtClientePotencialCorreo"" runat=""server"" CssClass=""op-input"" TextMode=""Email"" placeholder=""correo@ejemplo.com"" /></div>
                <div class=""op-field""><label>Tel&eacute;fono</label><asp:TextBox ID=""txtClientePotencialTelefono"" runat=""server"" CssClass=""op-input"" placeholder=""Tel&eacute;fono de contacto"" /></div>
                <div style=""display:none""><telerik:RadAutoCompleteBox ID=""acbCliente"" runat=""server"" DataSourceID=""SqlClientesOportunidad"" DataTextField=""nombreRazonSocial"" DataValueField=""codCliente"" OnDataSourceSelect=""acbCliente_DataSourceSelect"" OnEntryAdded=""acbCliente_EntryAdded"" /><asp:SqlDataSource ID=""SqlClientesOportunidad"" runat=""server"" ConnectionString=""<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"" SelectCommand=""SELECT TOP 1 codCliente,nombreRazonSocial FROM CLIENTES WHERE 1=0""><SelectParameters><asp:Parameter Name=""filtro"" DefaultValue=""%"" /></SelectParameters></asp:SqlDataSource><asp:HiddenField ID=""hdnClienteId"" runat=""server"" /><asp:Label ID=""lblClienteSeleccionado"" runat=""server"" /><asp:DropDownList ID=""ddlCliente"" runat=""server"" /></div>
            </div>
            <div class=""op-section-title"" style=""margin-top:22px"">2. Informacin de la oportunidad</div>
            <div class=""op-form-grid"">
                <div class=""op-field""><label>Servicio principal</label><asp:DropDownList ID=""ddlServicioPrincipal"" runat=""server"" CssClass=""op-select"" /></div>
                <div class=""op-field""><label>Adicionales</label><asp:ListBox ID=""lstServiciosAdicionales"" runat=""server"" SelectionMode=""Multiple"" CssClass=""op-select op-multi-select"" style=""height:110px"" /></div>
                <div class=""op-field""><label>Valor estimado</label><asp:TextBox ID=""txtValorEstimado"" runat=""server"" CssClass=""op-input"" TextMode=""Number"" /></div>
                <div class=""op-field""><label>Moneda</label><asp:DropDownList ID=""ddlMoneda"" runat=""server"" CssClass=""op-select""><asp:ListItem Value=""USD"">USD ($)</asp:ListItem><asp:ListItem Value=""EUR"">EUR (')</asp:ListItem></asp:DropDownList></div>
                <div class=""op-field""><label>Probabilidad (%)</label><asp:TextBox ID=""txtProbabilidad"" runat=""server"" CssClass=""op-input"" TextMode=""Number"" /></div>
                <div class=""op-field""><label>Etapa inicial</label><asp:DropDownList ID=""ddlEtapa"" runat=""server"" CssClass=""op-select""><asp:ListItem Value=""CITA_AGENDADA"">Cita agendada</asp:ListItem><asp:ListItem Value=""PRIMERA_REUNION"">Primera reunin</asp:ListItem><asp:ListItem Value=""PROPUESTA"">Propuesta</asp:ListItem><asp:ListItem Value=""COTIZACION"">Cotizacin</asp:ListItem><asp:ListItem Value=""GANADA"">Ganada</asp:ListItem></asp:DropDownList></div>
                <div class=""op-field""><label>Cierre est.</label><asp:TextBox ID=""txtFechaCierre"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                <div class=""op-field""><label>Prioridad</label><asp:DropDownList ID=""ddlPrioridad"" runat=""server"" CssClass=""op-select""><asp:ListItem Value=""ALTA"">Alta</asp:ListItem><asp:ListItem Value=""MEDIA"" Selected=""True"">Media</asp:ListItem><asp:ListItem Value=""BAJA"">Baja</asp:ListItem></asp:DropDownList></div>
                <div class=""op-field op-field-full""><label>Descripcin</label><asp:TextBox ID=""txtDescripcion"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""3"" /></div>
            </div>
            <!-- SECCIONES OCULTAS PARA CADA ETAPA -->
            <asp:Panel ID=""pnlDetalleCita"" runat=""server"" CssClass=""op-stage-detail op-stage-detail-cita"">
                <div class=""op-section-title"">3. Detalle  Cita</div>
                <div class=""op-form-grid"">
                    <div class=""op-field""><label>Fecha y hora *</label><asp:TextBox ID=""txtCitaFecha"" runat=""server"" CssClass=""op-input"" TextMode=""DateTimeLocal"" /></div>
                    <div class=""op-field""><label>Modalidad *</label><asp:DropDownList ID=""ddlCitaModalidad"" runat=""server"" CssClass=""op-select""><asp:ListItem Value="""">Seleccione</asp:ListItem><asp:ListItem>Presencial</asp:ListItem><asp:ListItem>Videollamada</asp:ListItem><asp:ListItem>Llamada</asp:ListItem><asp:ListItem>WhatsApp</asp:ListItem></asp:DropDownList></div>
                    <div class=""op-field""><label>Lugar o enlace</label><asp:TextBox ID=""txtCitaLugar"" runat=""server"" CssClass=""op-input"" /></div>
                    <div class=""op-field op-field-full""><label>Objetivo *</label><asp:TextBox ID=""txtCitaObjetivo"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""2"" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID=""pnlDetalleReunion"" runat=""server"" CssClass=""op-stage-detail op-stage-detail-reunion"" Visible=""false"">
                <div class=""op-section-title"">4. Detalle  Reunin</div>
                <div class=""op-form-grid"">
                    <div class=""op-field""><label>Fecha efectuada *</label><asp:TextBox ID=""txtReunionFecha"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                    <div class=""op-field""><label>Hora *</label><asp:TextBox ID=""txtReunionHora"" runat=""server"" CssClass=""op-input"" TextMode=""Time"" /></div>
                    <div class=""op-field op-field-full""><label>Acuerdos alcanzados *</label><asp:TextBox ID=""txtReunionAcuerdos"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""2"" /></div>
                    <div class=""op-field op-field-full""><label>Siguientes pasos</label><asp:TextBox ID=""txtReunionSiguientesPasos"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""2"" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID=""pnlDetallePropuesta"" runat=""server"" CssClass=""op-stage-detail op-stage-detail-propuesta"" Visible=""false"">
                <div class=""op-section-title"">5. Detalle  Propuesta</div>
                <div class=""op-form-grid"">
                    <div class=""op-field""><label>Fecha enviada</label><asp:TextBox ID=""txtPropuestaFecha"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                    <div class=""op-field""><label>Mtodo de envo</label><asp:DropDownList ID=""ddlPropuestaMetodo"" runat=""server"" CssClass=""op-select""><asp:ListItem Value="""">Seleccione</asp:ListItem><asp:ListItem>Correo</asp:ListItem><asp:ListItem>WhatsApp</asp:ListItem><asp:ListItem>Reunin</asp:ListItem></asp:DropDownList></div>
                    <div class=""op-field""><label>Fecha de respuesta esperada</label><asp:TextBox ID=""txtPropuestaRespuesta"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID=""pnlDetalleCotizacion"" runat=""server"" CssClass=""op-stage-detail op-stage-detail-cotizacion"" Visible=""false"">
                <div class=""op-section-title"">6. Detalle  Cotizacin</div>
                <div class=""op-form-grid"">
                    <div class=""op-field""><label>Fecha</label><asp:TextBox ID=""txtCotizacionFecha"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                    <div class=""op-field""><label>Valor cotizado</label><asp:TextBox ID=""txtCotizacionValor"" runat=""server"" CssClass=""op-input"" TextMode=""Number"" /></div>
                    <div class=""op-field op-field-full""><label>Comentarios</label><asp:TextBox ID=""txtCotizacionComentarios"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""3"" /></div>
                </div>
            </asp:Panel>
            <asp:Panel ID=""pnlDetalleGanada"" runat=""server"" CssClass=""op-stage-detail op-stage-detail-ganada"" Visible=""false"">
                <div class=""op-section-title"">7. Detalle  Ganada</div>
                <div class=""op-form-grid"">
                    <div class=""op-field""><label>Fecha cierre</label><asp:TextBox ID=""txtGanadaFecha"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                    <div class=""op-field""><label>Forma pago</label><asp:TextBox ID=""txtGanadaFormaPago"" runat=""server"" CssClass=""op-input"" /></div>
                    <div class=""op-field""><label>Inicio</label><asp:TextBox ID=""txtGanadaInicio"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                    <div class=""op-field op-field-wide""><label>Motivo</label><asp:TextBox ID=""txtGanadaMotivo"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""2"" /></div>
                    <div class=""op-field""><label>Observaciones</label><asp:TextBox ID=""txtGanadaObservaciones"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""2"" /></div>
                </div>
            </asp:Panel>
            <div class=""op-form-actions"" style=""margin-top:15px;text-align:center"">
                <asp:Button ID=""btnEliminar"" runat=""server"" Text=""Eliminar"" CssClass=""op-btn op-btn-danger"" OnClick=""btnEliminar_Click"" CausesValidation=""false"" Visible=""false"" OnClientClick=""return confirm('Eliminar esta oportunidad?');"" />
                <asp:Button ID=""btnGuardar"" runat=""server"" Text=""Guardar Cambios"" CssClass=""op-btn op-btn-primary"" OnClick=""btnGuardar_Click"" />
            </div>
        </div>

        <!-- CENTER COLUMN -->
        <div class=""crm-center"">
            <ul class=""hub-tabs"">
                <li class=""hub-tab active"" onclick=""openHubTab('tabNota', this)"">?? Nota</li>
                <li class=""hub-tab"" onclick=""openHubTab('tabCorreo', this)"">?? Correo</li>
                <li class=""hub-tab"" onclick=""openHubTab('tabWhatsapp', this)"">?? WhatsApp</li>
                <li class=""hub-tab"" onclick=""openHubTab('tabLlamada', this)"">?? Llamada</li>
                <li class=""hub-tab"" onclick=""openHubTab('tabActividad', this)"">?? Actividad</li>
            </ul>
            
            <!-- TABS CONTENT -->
            <div id=""tabNota"" class=""hub-content active"">
                <div class=""op-field op-field-full"">
                    <asp:TextBox ID=""txtCrmNota"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""3"" placeholder=""Escribe una nota rpida o comentario interno..."" />
                </div>
                <div style=""text-align:right; margin-top:10px"">
                    <asp:Button ID=""btnCrmGuardarNota"" runat=""server"" Text=""Guardar Nota"" CssClass=""op-btn op-btn-primary"" OnClick=""btnCrmGuardarNota_Click"" CausesValidation=""false"" />
                </div>
            </div>
            
            <div id=""tabCorreo"" class=""hub-content"">
                <asp:Panel ID=""pnlCrmComunicaciones"" runat=""server"">
                    <div class=""op-form-grid"">
                        <div class=""op-field""><label>Destinatario</label><asp:TextBox ID=""txtCrmDestinatario"" runat=""server"" CssClass=""op-input"" /></div>
                        <div class=""op-field"" id=""divCrmAsunto"" runat=""server""><label>Asunto</label><asp:TextBox ID=""txtCrmAsunto"" runat=""server"" CssClass=""op-input"" /></div>
                        <div class=""op-field op-field-full""><label>Mensaje</label><asp:TextBox ID=""txtCrmMensaje"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""5"" /></div>
                        <div class=""op-field op-field-full""><label>Adjunto</label><asp:FileUpload ID=""fuCrmAdjunto"" runat=""server"" CssClass=""op-input"" /></div>
                    </div>
                    <div style=""text-align:right; margin-top:10px;"">
                        <asp:Button ID=""btnCrmCancelar"" runat=""server"" Text=""Cancelar"" CssClass=""op-btn op-btn-light"" OnClick=""btnCrmCancelar_Click"" CausesValidation=""false"" />
                        <asp:Button ID=""btnCrmEnviarMensaje"" runat=""server"" Text=""Enviar Correo"" CssClass=""op-btn op-btn-primary"" OnClick=""btnCrmEnviarMensaje_Click"" CausesValidation=""false"" />
                    </div>
                </asp:Panel>
            </div>
            
            <div id=""tabWhatsapp"" class=""hub-content"">
                <div class=""op-form-grid"">
                    <div class=""op-field op-field-full""><label>Mensaje a enviar por WhatsApp Web</label><asp:TextBox ID=""txtCrmMensajeWA"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""3"" /></div>
                </div>
                <div style=""text-align:right; margin-top:10px;"">
                    <asp:Button ID=""btnRegistrarWAEnviado"" runat=""server"" Text=""Confirmo"" style=""display:none;"" OnClick=""btnRegistrarWAEnviado_Click"" CausesValidation=""false"" />
                    <button type=""button"" class=""op-btn op-btn-primary"" onclick=""sendWhatsApp()"">?? Abrir y Enviar por WhatsApp Web</button>
                </div>
                <hr style=""margin:15px 0""/>
                <div class=""crm-section-header"">Registrar Respuesta / Archivo Recibido de WA</div>
                <div class=""op-form-grid"">
                    <div class=""op-field op-field-full""><label>Respuesta del cliente</label><asp:TextBox ID=""txtCrmRespuestaWA"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""2"" /></div>
                    <div class=""op-field op-field-full""><label>Archivo adjunto recibido (opcional)</label><asp:FileUpload ID=""fuCrmRecibidoWA"" runat=""server"" CssClass=""op-input"" /></div>
                </div>
                <div style=""text-align:right; margin-top:10px;"">
                    <asp:Button ID=""btnCrmGuardarRespuestaWA"" runat=""server"" Text=""Guardar Respuesta WA"" CssClass=""op-btn op-btn-light"" OnClick=""btnCrmGuardarRespuestaWA_Click"" CausesValidation=""false"" />
                </div>
            </div>
            
            <div id=""tabLlamada"" class=""hub-content"">
                <div class=""op-form-grid"">
                    <div class=""op-field"">
                        <label>Resultado de la Llamada</label>
                        <asp:DropDownList ID=""ddlCrmIndicadorLlamada"" runat=""server"" CssClass=""op-select"">
                            <asp:ListItem Value="""">Seleccione...</asp:ListItem>
                            <asp:ListItem Value=""No Contesta"">No Contesta</asp:ListItem>
                            <asp:ListItem Value=""Volver a Llamar"">Volver a Llamar</asp:ListItem>
                            <asp:ListItem Value=""Equivocado / No Existe"">Equivocado / No Existe</asp:ListItem>
                            <asp:ListItem Value=""Interesado"">Interesado</asp:ListItem>
                            <asp:ListItem Value=""Rechazado / No Interesado"">Rechazado / No Interesado</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class=""op-field op-field-full""><label>Observaciones de la llamada</label><asp:TextBox ID=""txtCrmLlamadaObservacion"" runat=""server"" CssClass=""op-textarea"" TextMode=""MultiLine"" Rows=""3"" /></div>
                </div>
                <div style=""text-align:right; margin-top:10px"">
                    <asp:Button ID=""btnCrmGuardarLlamada"" runat=""server"" Text=""Registrar Llamada"" CssClass=""op-btn op-btn-primary"" OnClick=""btnCrmGuardarLlamada_Click"" CausesValidation=""false"" />
                </div>
            </div>

            <div id=""tabActividad"" class=""hub-content"">
                <div class=""op-form-grid"">
                    <div class=""op-field""><label>Fecha</label><asp:TextBox ID=""txtFechaActividad"" runat=""server"" CssClass=""op-input"" TextMode=""Date"" /></div>
                    <div class=""op-field""><label>Hora</label><asp:TextBox ID=""txtHoraActividad"" runat=""server"" CssClass=""op-input"" TextMode=""Time"" /></div>
                    <div class=""op-field""><label>Tipo de actividad</label><asp:DropDownList ID=""ddlTipoActividad"" runat=""server"" CssClass=""op-select""><asp:ListItem Value="""">Seleccione</asp:ListItem><asp:ListItem>Llamada</asp:ListItem><asp:ListItem>Reunin</asp:ListItem><asp:ListItem>Correo</asp:ListItem><asp:ListItem>Seguimiento</asp:ListItem><asp:ListItem>Cotizacin</asp:ListItem></asp:DropDownList></div>
                    <div class=""op-field""><label>Asignar a</label><asp:DropDownList ID=""ddlResponsableActividad"" runat=""server"" CssClass=""op-select"" /></div>
                    <div class=""op-field op-field-wide""><label>Nota u observacin</label><asp:TextBox ID=""txtNotaActividad"" runat=""server"" CssClass=""op-input"" /></div>
                </div>
                <div style=""text-align:right; margin-top:10px"">
                     <asp:Literal ID=""litActividades"" runat=""server"" />
                </div>
            </div>

            <div class=""crm-timeline-container"">
                <div style=""display:flex; justify-content:space-between; align-items:center; margin-bottom:15px;"">
                    <span class=""crm-section-header"" style=""border:none; margin:0;"">Línea de Tiempo (Historial)</span>
                    <asp:LinkButton ID=""btnSincronizarCorreos"" runat=""server"" CssClass=""op-btn op-btn-light"" style=""font-size:12px; padding:4px 10px;"" OnClick=""btnSincronizarCorreos_Click"" CausesValidation=""false"">?? Sincronizar Correos</asp:LinkButton>
                </div>
                <asp:Literal ID=""litCrmTimeline"" runat=""server"" />
            </div>
        </div>

        <!-- RIGHT COLUMN -->
        <div class=""crm-right"">
            <div class=""crm-section-header"">Opciones de Etapa</div>
            <div style=""display:flex; flex-direction:column; gap:10px; margin-bottom: 20px;"">
                <asp:Button ID=""btnAvanzar"" runat=""server"" Text=""Avanzar a siguiente etapa"" CssClass=""op-btn op-btn-light"" OnClick=""btnAvanzar_Click"" CausesValidation=""false"" Visible=""false"" style=""width:100%"" />
                <asp:Button ID=""btnGenerarCotizacion"" runat=""server"" Text=""Generar cotizacin"" CssClass=""op-btn op-btn-light"" OnClick=""btnGenerarCotizacion_Click"" CausesValidation=""false"" Visible=""false"" style=""width:100%"" />
                <asp:Button ID=""btnGenerarVenta"" runat=""server"" Text=""Generar venta"" CssClass=""op-btn op-btn-primary"" OnClick=""btnGenerarVenta_Click"" CausesValidation=""false"" Visible=""false"" style=""width:100%"" />
            </div>
            <div class=""op-flow-note"">Los campos marcados con * son obligatorios para avanzar desde su etapa.</div>
        </div>
    </div>
</asp:Panel>";

        string js = @"
<script>
    function openHubTab(tabName, elmnt) {
        var i, tabcontent, tablinks;
        tabcontent = document.getElementsByClassName('hub-content');
        for (i = 0; i < tabcontent.length; i++) {
            tabcontent[i].style.display = 'none';
        }
        tablinks = document.getElementsByClassName('hub-tab');
        for (i = 0; i < tablinks.length; i++) {
            tablinks[i].className = tablinks[i].className.replace(' active', '');
        }
        document.getElementById(tabName).style.display = 'block';
        elmnt.className += ' active';
    }
    
    function sendWhatsApp() {
        var phone = document.getElementById('MainContent_txtCrmDestinatarioWA') || document.querySelector('[id$=txtCrmDestinatarioWA]');
        var msg = document.getElementById('MainContent_txtCrmMensajeWA') || document.querySelector('[id$=txtCrmMensajeWA]');
        
        // El teléfono está en txtClientePotencialTelefono
        if(!phone || !phone.value) {
           phone = document.querySelector('[id$=txtClientePotencialTelefono]');
        }

        if(phone && phone.value && msg && msg.value) {
            var url = 'https://wa.me/' + phone.value.replace(/[^0-9]/g, '') + '?text=' + encodeURIComponent(msg.value);
            window.open(url, '_blank');
            if(confirm('¿El mensaje de WhatsApp fue enviado correctamente?')) {
                document.querySelector('[id$=btnRegistrarWAEnviado]').click();
            }
        } else {
            alert('Ingrese el teléfono del cliente y el mensaje a enviar.');
        }
    }
</script>
";

        string css = @"
<style>
    .crm-layout { display: flex; gap: 20px; min-height: 80vh; background: #f8fafc; padding: 15px; border-radius: 8px; border: 1px solid #e2e8f0; }
    .crm-left { flex: 0 0 350px; background: #fff; padding: 15px; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); overflow-y:auto; max-height:85vh; }
    .crm-center { flex: 1; background: #fff; display: flex; flex-direction: column; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); overflow:hidden; max-height:85vh; }
    .crm-right { flex: 0 0 240px; background: #fff; padding: 15px; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); }
    
    /* Tabs */
    .hub-tabs { display: flex; border-bottom: 1px solid #e2e8f0; margin: 0; padding: 0; list-style: none; background: #f1f5f9; }
    .hub-tab { padding: 12px 20px; cursor: pointer; border-bottom: 2px solid transparent; color: #64748b; font-weight: 600; font-size: 14px; transition: 0.2s; }
    .hub-tab:hover { color: #0f172a; background: #e2e8f0; }
    .hub-tab.active { border-bottom-color: #3b82f6; color: #3b82f6; background: #fff; }
    .hub-content { padding: 20px; background: #fff; border-bottom: 1px solid #e2e8f0; display: none; }
    .hub-content.active { display: block; }
    
    .crm-timeline-container { flex: 1; padding: 20px; background: #f8fafc; overflow-y: auto; }
    .crm-section-header { font-weight: 700; color: #1e293b; border-bottom: 2px solid #e2e8f0; padding-bottom: 5px; margin-bottom: 15px; font-size: 15px; }
    
    .op-form-grid { grid-template-columns: 1fr !important; gap: 10px !important; }
    .op-field-full, .op-field-wide { grid-column: span 1 !important; }
    .op-section-title { font-size: 14px !important; padding: 8px 10px !important; margin-top: 15px !important; background: #e2e8f0; border-radius: 4px; }
</style>
";
        c = c.Replace(formContent, newFormContent);
        c = c.Replace("</asp:Content>", css + js + "\n</asp:Content>");
        File.WriteAllText(path, c, System.Text.Encoding.UTF8);
    }
}
