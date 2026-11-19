<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="OrdenesDevolucionesGestion.ascx.cs" Inherits="AspxMvc.GestionTributaria.OrdenesDevolucionesGestion" %>
<style>
.odg{margin:16px 0;font:13px 'Segoe UI',sans-serif;color:#264761;text-align:left}.odg *{box-sizing:border-box}.odg-card{border:1px solid #cce2f5;border-radius:14px;background:#fff;overflow:hidden}.odg h2{font-size:19px;margin:0;padding:20px;background:#ecf7ff;color:#075985}.odg-message{display:block;margin:12px 0;white-space:normal}.odg-msg-ok{background:#ecfdf5;border:1px solid #86efac;color:#166534;padding:12px 16px;border-radius:8px;font-weight:600;font-size:13px}.odg-msg-err{background:#fef2f2;border:1px solid #fca5a5;color:#991b1b;padding:12px 16px;border-radius:8px;font-weight:600;font-size:13px}.odg-toolbar{display:flex;gap:10px;padding:15px}.odg-scroll{overflow:auto}.odg table{border-collapse:collapse;width:100%;min-width:1100px}.odg th{font-size:10px;text-transform:uppercase;background:#edf6fc;padding:12px;text-align:left}.odg td{padding:12px;border-bottom:1px solid #e3edf5;vertical-align:middle;max-width:260px;overflow-wrap:anywhere}.odg .odg-btn{border:1px solid #b5d0e7;border-radius:8px;background:#fff;color:#075985;font-size:12px;font-weight:600;padding:10px 14px;cursor:pointer;display:inline-block;text-decoration:none;margin:0}.odg .odg-btn.primary{background:#1264bc;border-color:#1264bc;color:#fff}.odg .odg-input{width:100%;padding:10px 12px;border:1px solid #bfd4e7;border-radius:8px;background:#fff;min-height:40px;font:13px 'Segoe UI',sans-serif}.odg-toolbar .odg-input{max-width:420px}.odg label{display:block;font-weight:600;color:#456580;margin:0 0 7px}.odg-backdrop{position:fixed;inset:0;background:rgba(15,35,55,.55);backdrop-filter:blur(3px);z-index:999998}.odg-modal{position:fixed;top:50%;left:50%;transform:translate(-50%,-50%);z-index:999999;width:min(640px,calc(100vw - 32px));border:1px solid #bddbf1;border-radius:16px;background:#fff;box-shadow:0 24px 65px #132c5040}.odg-modal h3{padding:18px 22px;margin:0;background:#eaf6ff;font-size:18px;color:#075985}.odg-body{padding:16px;display:grid;gap:10px}.odg-body p{margin:0;font-size:12px;color:#577289}.odg-actions{display:flex;flex-wrap:wrap;gap:10px;padding:16px 20px;background:#f5faff;border-top:1px solid #deebf7}.odg-note{font-size:12px;color:#647c91}.odg-badge{display:inline-block;background:#eaf4ff;padding:5px 9px;border-radius:20px;color:#175d98;font-size:11px}.odg a{color:#075985}.odg textarea{resize:vertical}
.odg-body>*{min-width:0}.odg-body p{overflow-wrap:anywhere}.odg-modal .odg-scroll{max-width:100%}.odg .odg-payment-notice{display:block;padding:14px;border:1px solid #bfdcf4;border-radius:10px;background:#eef7ff;font-weight:600;text-decoration:none}
.odg-payment-summary{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:12px;padding:14px;border:1px solid #bfdcf4;border-radius:10px;background:#eef7ff}.odg-payment-summary label{font-size:12px}.odg-payment-summary strong{display:block;font-size:20px;color:#075985}
</style>
<section class="odg">
    <asp:Label ID="lblMensaje" runat="server" CssClass="odg-message" role="status" />
    <asp:Panel ID="pnlContenido" runat="server" CssClass="odg-card">
        <h2><asp:Label ID="lblTitulo" runat="server" /></h2>
        <div class="odg-toolbar" data-filtros-auto="1"><asp:TextBox ID="txtFiltro" runat="server" CssClass="odg-input" placeholder="Cliente o proceso" aria-label="Buscar cliente o proceso" /><asp:Button CausesValidation="false" UseSubmitBehavior="false" runat="server" Text="Consultar" CssClass="odg-btn" OnClick="Buscar"  data-consultar-auto="1"/></div>
        <div class="odg-scroll"><asp:GridView ID="gvOrdenes" runat="server" AutoGenerateColumns="false" GridLines="None" AllowPaging="true" PageSize="20" OnPageIndexChanging="Paginar" OnRowCommand="Gestionar" EmptyDataText="No hay órdenes en esta etapa.">
            <Columns>
                <asp:BoundField DataField="Proceso" HeaderText="Proceso" /><asp:BoundField DataField="Cliente" HeaderText="Cliente" /><asp:BoundField DataField="Servicio" HeaderText="Servicio" /><asp:BoundField DataField="Periodo" HeaderText="Período" />
                <asp:BoundField DataField="ValorSolicitado" HeaderText="Valor solicitado (USD)" DataFormatString="{0:N2}" /><asp:BoundField DataField="ValorRecuperable" HeaderText="Recuperable estimado (USD)" DataFormatString="{0:N2}" /><asp:BoundField DataField="ValorServicioPropuesto" HeaderText="Total propuesto (USD)" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="PagoRegistrado" HeaderText="Anticipo y pagos (USD)" DataFormatString="{0:N2}" /><asp:BoundField DataField="SaldoPendiente" HeaderText="Saldo pendiente (USD)" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="FechaActualizacion" HeaderText="Última gestión" DataFormatString="{0:dd/MM/yyyy HH:mm}" /><asp:BoundField DataField="Responsable" HeaderText="Responsable" />
                <asp:BoundField DataField="EstadoPago" HeaderText="Pago" />
                <asp:TemplateField HeaderText="Estado"><ItemTemplate><span class="odg-badge"><%#: EtapaVisible(Eval("Etapa")) %></span></ItemTemplate></asp:TemplateField>
                <asp:TemplateField HeaderText="Gestión"><ItemTemplate><asp:LinkButton runat="server" CausesValidation="false" Text="Gestionar" CssClass="odg-btn" CommandName="Gestionar" CommandArgument='<%# Eval("VentaId") %>' /></ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView></div>
    </asp:Panel>
    <asp:Panel ID="pnlModal" runat="server" Visible="false">
        <div class="odg-backdrop" onclick="var b=document.getElementById('<%= btnCerrarModal.ClientID %>');if(b)b.click();" style="cursor:pointer;"></div>
        <section class="odg-modal" role="dialog" aria-modal="true" aria-label="Gestionar orden">
            <h3 style="display:flex;justify-content:space-between;align-items:center;">Gestionar orden<asp:Button ID="btnCerrarModal" runat="server" Text="×" CssClass="odg-btn app-dialog-close" OnClick="Cerrar" style="margin:0;" aria-label="Cerrar" ToolTip="Cerrar" /></h3><asp:HiddenField ID="hfVenta" runat="server" />
            <div class="odg-body"><asp:Label ID="lblMensajeModal" runat="server" CssClass="odg-message" role="status" />
                <p><asp:Label ID="lblCaso" runat="server" /></p>
<p style="padding:10px 12px;border:1px solid #b5d0e7;background:#eef7ff;border-radius:8px;font-weight:600;color:#075985;margin:8px 0;"><asp:Label ID="lblContacto" runat="server" /></p>
<div style="padding:10px 12px;border:1px solid #f59f00;background:#fff8e1;border-radius:8px;font-weight:700;color:#7c5700;margin:8px 0;"><asp:Label ID="lblImporteVenta" runat="server" /></div>
                <asp:Panel ID="pnlPreanalisis" runat="server"><p>Registre la estimación obtenida fuera del sistema. Este importe todavía no ha sido aprobado ni acreditado por el SRI.</p></asp:Panel>
                <asp:Panel ID="pnlImporte" runat="server"><label><asp:Label ID="lblImporte" runat="server" /></label><asp:TextBox ID="txtImporte" runat="server" CssClass="odg-input" inputmode="decimal" MaxLength="19" /></asp:Panel>
                <asp:Panel ID="pnlResumenPago" runat="server" CssClass="odg-payment-summary"><div><label>Anticipo y pagos reconocidos (USD)</label><strong><asp:Label ID="lblPagoRegistrado" runat="server" /></strong></div><div><label>Saldo pendiente por cobrar (USD)</label><strong><asp:Label ID="lblSaldoPendiente" runat="server" /></strong></div></asp:Panel>
                <asp:Panel ID="pnlDecision" runat="server"><label>Respuesta del cliente a la propuesta de honorarios</label><asp:DropDownList ID="ddlDecision" runat="server" CssClass="odg-input"><asp:ListItem Value="">Seleccione una respuesta</asp:ListItem><asp:ListItem Value="ACEPTADA">ACEPTADA</asp:ListItem><asp:ListItem Value="RECHAZADA">RECHAZADA</asp:ListItem><asp:ListItem Value="PENDIENTE">PENDIENTE DE CONTACTO</asp:ListItem></asp:DropDownList></asp:Panel>
                <div><label>Observaciones</label><asp:TextBox ID="txtObservacion" runat="server" CssClass="odg-input" TextMode="MultiLine" Rows="3" MaxLength="2000" /></div>
                <div><label>Evidencia opcional (PDF, PNG o JPG, hasta 4 MB)</label><asp:FileUpload ID="archivo" runat="server" accept=".pdf,.png,.jpg,.jpeg" /><asp:HyperLink ID="lnkEvidencia" runat="server" Text="Ver evidencia guardada" Target="_blank" /></div>
                <asp:HyperLink ID="lnkHistorial" runat="server" Text="Ver movimientos entre departamentos" Target="_blank" />
                <details><summary>Historial de valores y decisiones</summary><div class="odg-scroll"><asp:GridView ID="gvHistorial" runat="server" AutoGenerateColumns="false" GridLines="None">
                    <Columns><asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" /><asp:BoundField DataField="Usuario" HeaderText="Usuario" /><asp:BoundField DataField="Etapa" HeaderText="Etapa" /><asp:BoundField DataField="Departamento" HeaderText="Departamento" /><asp:BoundField DataField="Aceptacion" HeaderText="Respuesta" /><asp:BoundField DataField="ValorRecuperable" HeaderText="Recuperable" DataFormatString="{0:N2}" /><asp:BoundField DataField="ValorServicioPropuesto" HeaderText="Total propuesto" DataFormatString="{0:N2}" /><asp:BoundField DataField="Observaciones" HeaderText="Observaciones" /><asp:TemplateField HeaderText="Evidencia"><ItemTemplate><asp:HyperLink runat="server" Text="Ver archivo" Target="_blank" NavigateUrl='<%# Eval("Evidencia") %>' Visible='<%# !string.IsNullOrWhiteSpace(Convert.ToString(Eval("Evidencia"))) %>' /></ItemTemplate></asp:TemplateField></Columns>
                </asp:GridView></div></details>
                <asp:Panel ID="pnlExpediente" runat="server" style="border:1px solid #bfdcf4;border-radius:10px;padding:12px;background:#f8fbfe;">
                    <label style="font-size:14px;color:#075985;font-weight:bold;margin-bottom:8px;">Expediente Documental de Devolución</label>
                    <asp:Label ID="lblAceptacionReclamo" runat="server" CssClass="odg-message" role="status" style="display:block;margin-bottom:8px;" />
                    <asp:Label ID="lblMensajeExpediente" runat="server" CssClass="odg-message" role="status" style="margin-bottom:8px;" />
                    <asp:Panel ID="pnlCargaDocumentoExpediente" runat="server">
                    <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;margin-bottom:10px;">
                        <asp:DropDownList ID="ddlTipoDocumento" runat="server" CssClass="odg-input" style="max-width:210px;">
                            <asp:ListItem Value="F701">Formulario 701</asp:ListItem>
                            <asp:ListItem Value="CARTA_AUTORIZACION">Carta de Autorización</asp:ListItem>
                            <asp:ListItem Value="CEDULA_PAPELETA">Cédula / Papeleta</asp:ListItem>
                            <asp:ListItem Value="CERT_BANCARIA">Certificación Bancaria</asp:ListItem>
                            <asp:ListItem Value="ANEXO_SUSTENTO">Anexo de Sustento</asp:ListItem>
                        </asp:DropDownList>
                        <asp:FileUpload ID="fuDocumentoExpediente" runat="server" accept=".pdf" style="font-size:12px;" />
                        <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnSubirDocumento" runat="server" Text="Subir Documento" CssClass="odg-btn" OnClick="SubirDocumento_Click" />
                    </div>
                    </asp:Panel>
                    <div class="odg-scroll">
                        <asp:GridView ID="gvExpediente" runat="server" AutoGenerateColumns="false" GridLines="None" OnRowCommand="gvExpediente_RowCommand" EmptyDataText="No se han cargado documentos en el expediente.">
                            <Columns>
                                <asp:BoundField DataField="TipoDocumento" HeaderText="Tipo" />
                                <asp:TemplateField HeaderText="Documento">
                                    <ItemTemplate>
                                        <asp:HyperLink runat="server" Text='<%# Eval("NombreArchivo") %>' NavigateUrl='<%# Eval("RutaArchivo") %>' Target="_blank" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Estado">
                                    <ItemTemplate>
                                        <span class="odg-badge"><%# Convert.ToString(Eval("EstadoDocumento")) == "PENDIENTE_FIRMA" ? "FIRMADO" : Eval("EstadoDocumento") %></span>
                                        <%# !string.IsNullOrEmpty(Eval("ObservacionesRechazo") as string) ? "<div style=\"color:#c92a2a;font-size:11px;margin-top:4px;\"><b>Motivo:</b> " + Server.HtmlEncode(Eval("ObservacionesRechazo").ToString()) + "</div>" : "" %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="FechaCarga" HeaderText="Cargado" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                <asp:BoundField DataField="UsuarioCargaNombre" HeaderText="Usuario" />
                                <asp:TemplateField HeaderText="Acciones">
                                    <ItemTemplate>
                                        <div style="display:flex;gap:4px;flex-wrap:wrap;">
                                            <asp:LinkButton runat="server" CausesValidation="false" Text="Ver" CssClass="odg-btn" CommandName="VerDoc" CommandArgument='<%# Eval("RutaArchivo") %>' />
                                            <a href='<%# ResolveUrl(Convert.ToString(Eval("RutaArchivo"))) %>' download='<%# Eval("NombreArchivo") %>' class="odg-btn" target="_blank">Descargar</a>
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                    <asp:Panel ID="pnlRechazoMotivo" runat="server" Visible="false" style="margin-top:10px;padding:12px;background:#fff5f5;border:1px solid #ffc9c9;border-radius:8px;">
                        <asp:HiddenField ID="hfDocRechazoId" runat="server" />
                        <label style="color:#c92a2a;font-size:12px;font-weight:600;">Motivo obligatorio de rechazo:</label>
                        <asp:TextBox ID="txtMotivoRechazo" runat="server" CssClass="odg-input" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="Ingrese el motivo detallado del rechazo" />
                        <div style="margin-top:8px;display:flex;gap:8px;">
                            <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnConfirmarRechazo" runat="server" Text="Confirmar Rechazo" CssClass="odg-btn" style="background:#e03131;color:#fff;border-color:#e03131;" OnClick="ConfirmarRechazo_Click" />
                            <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnCancelarRechazo" runat="server" Text="Cancelar" CssClass="odg-btn" OnClick="CancelarRechazo_Click" />
                        </div>
                    </asp:Panel>
                </asp:Panel>
                <asp:Panel ID="pnlDestino" runat="server" Visible="false"><label>Departamento que recibirá el preanálisis</label><asp:DropDownList ID="ddlDestino" runat="server" CssClass="odg-input"><asp:ListItem Value="">Seleccione un departamento</asp:ListItem><asp:ListItem Value="COMERCIAL">Comercial</asp:ListItem><asp:ListItem Value="SERVICIO_CLIENTE">Servicio al Cliente</asp:ListItem></asp:DropDownList><asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnEnviarDestino" runat="server" Visible="false" Text="Enviar preanálisis completado" CssClass="odg-btn primary" OnClick="Ejecutar" /></asp:Panel>
                <asp:Panel ID="pnlTramite" runat="server">
                    <label>Número de trámite SRI</label>
                    <asp:TextBox ID="txtNumero" runat="server" CssClass="odg-input" MaxLength="100" />
                    <asp:CheckBox ID="chkEnLinea" runat="server" Text="Trámite en línea" />
                    <label style="margin-top:8px;display:block;">Adjunte comprobante de presentación al SRI (PDF obligatorio, máx. 5MB)</label>
                    <asp:FileUpload ID="fuComprobanteSri" runat="server" CssClass="odg-input" accept=".pdf" />
                </asp:Panel>
                <asp:HyperLink ID="lnkCartera" runat="server" CssClass="odg-payment-notice" Text="Hay un pago pendiente. Ir a Registrar Pago con este cliente y proceso →" />
                <asp:Label ID="lblMensajeModalBottom" runat="server" CssClass="odg-message" role="status" Visible="false" />
                <asp:HyperLink ID="lnkLiquidacion" runat="server" CssClass="odg-payment-notice" Text="Gestionar liquidación, retención provisional y compensación de cartera →" Visible="false" />
            </div>

            <div class="odg-actions"><asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnGuardar" runat="server" Text="Guardar" CssClass="odg-btn primary" OnClick="Ejecutar" /><asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnDevolver" runat="server" Text="Devolver orden" CssClass="odg-btn" OnClick="Devolver" /><asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnCobranza" runat="server" Text="Enviar a Cobranza" CssClass="odg-btn" OnClick="Ejecutar" /><asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnAnalisis" runat="server" Text="Enviar a Análisis" CssClass="odg-btn" OnClick="Ejecutar" /><asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnSeguimiento" runat="server" Text="Enviar a Seguimiento" CssClass="odg-btn primary" OnClick="Ejecutar" /></div>
        </section>
    </asp:Panel>
    <asp:Panel ID="pnlVisorModal" runat="server" Visible="false">
        <div class="odg-backdrop" style="z-index:9999990;"></div>
        <div class="odg-modal" style="z-index:9999995;width:min(900px,calc(100vw - 32px));height:min(700px,calc(100vh - 40px));display:flex;flex-direction:column;">
            <div style="display:flex;justify-content:space-between;align-items:center;padding:14px 20px;background:#eaf6ff;border-bottom:1px solid #bddbf1;">
                <h3 style="margin:0;padding:0;background:transparent;font-size:16px;color:#075985;">Visor de Documento</h3>
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnCerrarVisor" runat="server" Text="×" CssClass="odg-btn app-dialog-close" OnClick="CerrarVisor_Click" aria-label="Cerrar visor" />
            </div>
            <div style="flex:1;overflow:hidden;padding:0;">
                <iframe id="ifrVisor" runat="server" style="width:100%;height:100%;border:none;" />
            </div>
        </div>
    </asp:Panel>
</section>
