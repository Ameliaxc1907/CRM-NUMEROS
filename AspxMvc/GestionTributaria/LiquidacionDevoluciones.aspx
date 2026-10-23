<%@ Page Language="C#" Title="Liquidación Comercial de Devolución" AutoEventWireup="true" MasterPageFile="~/Site1.Master" CodeBehind="LiquidacionDevoluciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.LiquidacionDevoluciones" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .liq-container { max-width: 1200px; margin: 20px auto; padding: 0 15px; font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif; }
        .liq-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px; border-bottom: 2px solid #e2e8f0; padding-bottom: 12px; }
        .liq-title { font-size: 20px; font-weight: 800; color: #0f172a; margin: 0; }
        .liq-subtitle { font-size: 13px; color: #64748b; margin-top: 2px; }
        .liq-card { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 10px; padding: 18px; margin-bottom: 18px; box-shadow: 0 1px 3px rgba(0,0,0,0.05); }
        .liq-card h3 { margin-top: 0; margin-bottom: 14px; font-size: 14px; color: #1e40af; font-weight: 800; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px; }
        .liq-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 14px; }
        .liq-field { display: flex; flex-direction: column; }
        .liq-field label { font-size: 11px; font-weight: 700; text-transform: uppercase; color: #475569; margin-bottom: 4px; letter-spacing: 0.3px; }
        .liq-field .val-readonly { font-size: 13px; font-weight: 600; color: #1e293b; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; padding: 6px 10px; min-height: 32px; display: flex; align-items: center; }
        .liq-field .input { font-size: 13px; border: 1px solid #cbd5e1; border-radius: 6px; padding: 6px 10px; outline: none; transition: border-color 0.2s; }
        .liq-field .input:focus { border-color: #2563eb; box-shadow: 0 0 0 2px rgba(37,99,235,0.15); }
        .liq-badge { display: inline-block; padding: 4px 10px; border-radius: 9999px; font-size: 11px; font-weight: 800; text-transform: uppercase; }
        .badge-pending { background: #fef3c7; color: #92400e; }
        .badge-accepted { background: #dcfce7; color: #166534; }
        .badge-rejected { background: #fee2e2; color: #991b1b; }
        .liq-actions { display: flex; gap: 10px; align-items: center; margin-top: 15px; flex-wrap: wrap; }
        .st-btn { display: inline-flex; align-items: center; justify-content: center; padding: 8px 16px; font-size: 12px; font-weight: 700; border-radius: 6px; border: 1px solid transparent; cursor: pointer; text-decoration: none; transition: background 0.2s; }
        .st-btn-primary { background: #2563eb; color: #ffffff; border-color: #1d4ed8; }
        .st-btn-primary:hover { background: #1d4ed8; }
        .st-btn-success { background: #16a34a; color: #ffffff; border-color: #15803d; }
        .st-btn-success:hover { background: #15803d; }
        .st-btn-secondary { background: #f1f5f9; color: #334155; border-color: #cbd5e1; }
        .st-btn-secondary:hover { background: #e2e8f0; }
        .alert-box { padding: 10px 14px; border-radius: 6px; margin-bottom: 15px; font-size: 13px; font-weight: 600; }
        .alert-success { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
        .alert-error { background: #fee2e2; color: #991b1b; border: 1px solid #fca5a5; }
        .table-cartera { width: 100%; border-collapse: collapse; font-size: 12px; margin-top: 10px; }
        .table-cartera th { background: #f1f5f9; color: #334155; font-weight: 700; text-align: left; padding: 8px 10px; border-bottom: 2px solid #cbd5e1; }
        .table-cartera td { padding: 8px 10px; border-bottom: 1px solid #e2e8f0; vertical-align: middle; }
        .table-cartera tr:hover { background: #f8fafc; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="liq-container">
        <asp:HiddenField ID="hfIdTramite" runat="server" />
        <asp:HiddenField ID="hfIdOrden" runat="server" />
        <asp:HiddenField ID="hfIdVenta" runat="server" />
        <asp:HiddenField ID="hfIdLiquidacion" runat="server" />

        <div class="liq-header">
            <div>
                <h1 class="liq-title">Liquidación Comercial de Trámite de Devolución</h1>
                <div class="liq-subtitle">Cálculo de honorarios, aplicación de retenciones y liquidación final al cliente</div>
            </div>
            <div>
                <asp:HyperLink ID="lnkVolver" runat="server" NavigateUrl="Seguimiento.aspx" CssClass="st-btn st-btn-secondary" Text="← Volver al Seguimiento" />
            </div>
        </div>

        <asp:Label ID="lblMensaje" runat="server" Visible="false" />

        <!-- 1. DATOS OFICIALES DE LA RESOLUCIÓN SRI -->
        <div class="liq-card">
            <h3>1. Datos de la Resolución Definitiva SRI (Validados)</h3>
            <div class="liq-grid">
                <div class="liq-field"><label>Trámite / Proceso</label><div class="val-readonly"><asp:Label ID="lblNroProceso" runat="server" /></div></div>
                <div class="liq-field"><label>Nro. Trámite SRI</label><div class="val-readonly"><asp:Label ID="lblTramiteNum" runat="server" /></div></div>
                <div class="liq-field"><label>Cliente</label><div class="val-readonly"><asp:Label ID="lblCliente" runat="server" /></div></div>
                <div class="liq-field"><label>RUC / Cédula</label><div class="val-readonly"><asp:Label ID="lblRuc" runat="server" /></div></div>
                <div class="liq-field"><label>Nro. Resolución SRI</label><div class="val-readonly"><asp:Label ID="lblNroResolucion" runat="server" /></div></div>
                <div class="liq-field"><label>Fecha Resolución</label><div class="val-readonly"><asp:Label ID="lblFechaResolucion" runat="server" /></div></div>
                <div class="liq-field"><label>Forma de Pago SRI</label><div class="val-readonly"><asp:Label ID="lblFormaPagoSRI" runat="server" /></div></div>
                <div class="liq-field"><label>Nro. Nota de Crédito SRI</label><div class="val-readonly"><asp:Label ID="lblNumeroNotaCreditoSRI" runat="server" /></div></div>
            </div>

            <div style="margin-top:14px;padding-top:12px;border-top:1px dashed #e2e8f0;">
                <div class="liq-grid">
                    <div class="liq-field"><label>Capital Aprobado ($)</label><div class="val-readonly"><asp:Label ID="lblCapitalAprobado" runat="server" /></div></div>
                    <div class="liq-field"><label>Total c/Intereses ($)</label><div class="val-readonly"><asp:Label ID="lblTotalConIntereses" runat="server" /></div></div>
                    <div class="liq-field"><label>Intereses Devengados ($)</label><div class="val-readonly"><asp:Label ID="lblInteresesAprobado" runat="server" /></div></div>
                    <div class="liq-field"><label>Compensación SRI ($)</label><div class="val-readonly"><asp:Label ID="lblCompensacion" runat="server" /></div></div>
                    <div class="liq-field"><label style="color:#1e40af;font-weight:800;">Neto Devuelto SRI ($)</label><div class="val-readonly" style="background:#eff6ff;color:#1e40af;font-weight:800;"><asp:Label ID="lblNetoDevueltoSRI" runat="server" /></div></div>
                </div>
            </div>
        </div>

        <!-- 2. CÁLCULO Y AJUSTE DE HONORARIOS COMERCIALES -->
        <div class="liq-card">
            <h3>2. Liquidación Comercial y Honorarios</h3>
            <div class="liq-grid">
                <div class="liq-field">
                    <label>Base de Cálculo de Honorarios</label>
                    <asp:DropDownList ID="ddlBaseCalculo" runat="server" CssClass="input" AutoPostBack="true" OnSelectedIndexChanged="ddlBaseCalculo_SelectedIndexChanged">
                        <asp:ListItem Value="CAPITAL_APROBADO" Text="Capital Aprobado SRI" Selected="True" />
                        <asp:ListItem Value="NETO_DEVUELTO" Text="Saldo Neto Devuelto SRI" />
                        <asp:ListItem Value="TOTAL_CON_INTERESES" Text="Total con Intereses SRI" />
                    </asp:DropDownList>
                </div>
                <div class="liq-field">
                    <label>Monto Base Aplicable ($)</label>
                    <div class="val-readonly"><asp:Label ID="lblMontoBase" runat="server" Text="0.00" /></div>
                </div>
                <div class="liq-field">
                    <label>Porcentaje Pactado (%)</label>
                    <asp:TextBox ID="txtPorcentajePactado" runat="server" CssClass="input" Text="0.00" />
                    <small>Confirme el porcentaje pactado. La sugerencia de la venta no establece una tarifa comercial definitiva.</small>
                </div>
                <div class="liq-field">
                    <label>Descuento Financiero ($)</label>
                    <asp:TextBox ID="txtDescuentoFinanciero" runat="server" CssClass="input" Text="0.00" />
                </div>
            </div>

            <div style="margin-top:12px;">
                <asp:Button ID="btnCalcularHonorarios" runat="server" Text="Calcular Honorarios" CssClass="st-btn st-btn-secondary" OnClick="btnCalcularHonorarios_Click" />
            </div>

            <div style="margin-top:14px;padding-top:12px;border-top:1px dashed #e2e8f0;" class="liq-grid">
                <div class="liq-field">
                    <label>Honorarios Calculados ($)</label>
                    <div class="val-readonly"><asp:Label ID="lblHonorariosCalculados" runat="server" Text="0.00" /></div>
                </div>
                <div class="liq-field">
                    <label>Base imponible final de honorarios ($)</label>
                    <asp:TextBox ID="txtHonorariosFinal" runat="server" CssClass="input" Text="0.00" AutoPostBack="true" OnTextChanged="txtHonorariosFinal_TextChanged" />
                </div>
                <div class="liq-field"><label>IVA configurado en la venta (%)</label><div class="val-readonly"><asp:Label ID="lblPorcentajeIva" runat="server" /></div></div>
                <div class="liq-field"><label>IVA de honorarios ($)</label><div class="val-readonly"><asp:Label ID="lblIvaHonorarios" runat="server" /></div></div>
                <div class="liq-field"><label>Total de honorarios a retener ($)</label><div class="val-readonly"><asp:Label ID="lblTotalHonorarios" runat="server" /></div></div>
                <div class="liq-field" style="grid-column: span 2;">
                    <label>Motivo de Ajuste (Obligatorio si se modifican los honorarios calculados)</label>
                    <asp:TextBox ID="txtMotivoAjuste" runat="server" CssClass="input" TextMode="MultiLine" Rows="2" placeholder="Describa la justificación comercial o contractual del ajuste..." />
                </div>
                <div class="liq-field" style="grid-column: span 2;">
                    <label style="color:#166534;font-weight:800;">Subtotal Líquido a Transferir al Cliente ($)</label>
                    <div class="val-readonly" style="background:#f0fdf4;color:#166534;font-weight:800;font-size:15px;"><asp:Label ID="lblSubtotalCliente" runat="server" Text="0.00" /></div>
                </div>
            </div>
        </div>

        <!-- 3. DETALLE DE ENDOSO (SI LA FORMA DE PAGO ES NOTA DE CRÉDITO) -->
        <asp:Panel ID="pnlEndoso" runat="server" CssClass="liq-card" Visible="false">
            <h3>3. Endoso de Nota de Crédito Desmaterializada (NCD)</h3>
            <div class="liq-grid">
                <div class="liq-field">
                    <label>Nro. de Nota de Crédito</label>
                    <asp:TextBox ID="txtNumeroNotaCredito" runat="server" CssClass="input" MaxLength="100" ReadOnly="true" />
                </div>
                <div class="liq-field">
                    <label>Código de Endoso / Depósito Centralizado</label>
                    <asp:TextBox ID="txtCodigoEndoso" runat="server" CssClass="input" MaxLength="100" placeholder="Ej. END-2026-NCD-00123" />
                </div>
            </div>
            <p>Guarde el borrador antes de verificar el endoso de esta nota de crédito.</p>
            <asp:FileUpload ID="fuEndoso" runat="server" />
            <asp:CheckBox ID="chkEndosoRevisado" runat="server" Text="Revisé la evidencia y verifiqué el código de endoso de esta nota de crédito." />
            <asp:Button ID="btnVerificarEndoso" runat="server" Text="Guardar evidencia y verificar endoso" CssClass="st-btn st-btn-secondary" Visible="false" OnClick="btnVerificarEndoso_Click" />
            <asp:HyperLink ID="lnkEndosoLiquidacion" runat="server" Text="Abrir evidencia de endoso" Target="_blank" Visible="false" />
        </asp:Panel>

        <!-- 4. ESTADO Y ACCIONES DE LIQUIDACIÓN -->
        <div class="liq-card">
            <h3>4. Estado y Formalización de la Liquidación</h3>
            <div>
                <span style="font-size:12px;font-weight:700;color:#475569;margin-right:8px;">Estado actual:</span>
                <asp:Label ID="lblEstadoBadge" runat="server" CssClass="liq-badge badge-pending" Text="SIN LIQUIDAR" />
                <span style="margin-left:14px;font-size:12px;color:#64748b;"><asp:Label ID="lblAuditoria" runat="server" /></span>
            </div>

            <div class="liq-actions">
                <asp:Button ID="btnEmitirLiquidacion" runat="server" Text="Guardar borrador de liquidación" CssClass="st-btn st-btn-primary" OnClick="btnEmitirLiquidacion_Click" />
                <asp:Button ID="btnRegistrarAceptacion" runat="server" Text="Registrar Aceptación del Cliente" CssClass="st-btn st-btn-success" Visible="false" OnClick="btnRegistrarAceptacion_Click" OnClientClick="return confirm('¿Confirmar la aceptación formal de la liquidación por parte del cliente?');" />
            </div>
            <asp:Panel ID="pnlDocumentosLiquidacion" runat="server" Visible="false">
                <p>Si cambia los valores del borrador, deberá emitir una hoja nueva y revisar nuevamente sus respaldos.</p>
                <asp:HiddenField ID="hfHojaLiquidacionId" runat="server" />
                <asp:Button ID="btnGenerarHoja" runat="server" Text="Emitir hoja de liquidación" CssClass="st-btn st-btn-primary" OnClick="btnGenerarHoja_Click" />
                <asp:HyperLink ID="lnkHojaLiquidacion" runat="server" Text="Abrir hoja imprimible" Target="_blank" Visible="false" />
                <p><asp:Label ID="lblReferenciaHoja" runat="server" /></p>
                <asp:FileUpload ID="fuFirma" runat="server" />
                <asp:CheckBox ID="chkFirmaRevisada" runat="server" Text="Revisé la firma del cliente y confirmé que este PDF corresponde a la hoja vigente de esta liquidación." />
                <asp:HyperLink ID="lnkFirmaLiquidacion" runat="server" Text="Abrir aceptación firmada" Target="_blank" Visible="false" />
            </asp:Panel>
        </div>

        <!-- 5. CRUCE DE CARTERA COMERCIAL (FASE 7) -->
        <asp:Panel ID="pnlCruceCartera" runat="server" CssClass="liq-card" Visible="false">
            <h3>5. Cruce y Compensación de Cartera (Fase 7)</h3>
            <p>Retención provisional de honorarios: $<asp:Label ID="lblRetencionProvisional" runat="server" />.
                Ya descontada del neto SRI. La venta se reserva y no se ofrece para cobrar nuevamente.
                Esta retención requiere conciliación contable; no representa un pago real ni un asiento.</p>
            <p style="font-size:12px;color:#64748b;margin-top:0;">Seleccione los documentos de cartera que desea amortizar con el saldo a favor disponible del cliente.</p>

            <div style="background:#f8fafc;padding:12px;border:1px solid #e2e8f0;border-radius:6px;margin-bottom:12px;display:flex;justify-content:space-between;align-items:center;">
                <div>
                    <span style="font-size:12px;font-weight:700;color:#334155;">Saldo a favor disponible para compensar:</span>
                    <strong style="font-size:15px;color:#16a34a;margin-left:6px;"><asp:Label ID="lblDisponibleCruce" runat="server" Text="$0.00" /></strong>
                </div>
            </div>

            <asp:GridView ID="gvCarteraCliente" runat="server" AutoGenerateColumns="False" CssClass="table-cartera" EmptyDataText="El cliente no posee documentos de cartera con saldo pendiente." DataKeyNames="IdDocumentoCartera">
                <Columns>
                    <asp:TemplateField HeaderText="Sel." ItemStyle-HorizontalAlign="Center" HeaderStyle-Width="40px">
                        <ItemTemplate>
                            <asp:CheckBox ID="chkSeleccionar" runat="server" />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="IdDocumentoCartera" HeaderText="ID Cartera" HeaderStyle-Width="60px" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento / Proceso" />
                    <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                    <asp:BoundField DataField="FechaVencimiento" HeaderText="Vencimiento" DataFormatString="{0:dd/MM/yyyy}" HeaderStyle-Width="85px" />
                    <asp:BoundField DataField="MontoOriginal" HeaderText="Monto Original" DataFormatString="{0:N2}" HeaderStyle-Width="90px" ItemStyle-HorizontalAlign="Right" />
                    <asp:BoundField DataField="SaldoPendiente" HeaderText="Saldo Pendiente" DataFormatString="{0:N2}" HeaderStyle-Width="90px" ItemStyle-HorizontalAlign="Right" />
                    <asp:TemplateField HeaderText="Monto a Aplicar ($)" HeaderStyle-Width="110px">
                        <ItemTemplate>
                            <asp:TextBox ID="txtMontoAplicar" runat="server" CssClass="input" Width="90px" Text="0.00" />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Condonar ($)" HeaderStyle-Width="95px">
                        <ItemTemplate>
                            <asp:TextBox ID="txtMontoCondonar" runat="server" CssClass="input" Width="75px" Text="0.00" />
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Motivo Condonación">
                        <ItemTemplate>
                            <asp:TextBox ID="txtMotivoCondonacion" runat="server" CssClass="input" Width="100%" placeholder="Justificación (si condona saldo)" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>

            <asp:Panel ID="pnlDeudasYaCompensadas" runat="server" Visible="false" style="margin-top:14px;">
                <h4 style="font-size:13px;color:#1e40af;margin-bottom:8px;">Compensaciones de Cartera Registradas para esta Liquidación:</h4>
                <asp:GridView ID="gvDeudasCompensadas" runat="server" AutoGenerateColumns="False" CssClass="table-cartera">
                    <Columns>
                        <asp:BoundField DataField="IdDocumentoCartera" HeaderText="ID Cartera" />
                        <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                        <asp:BoundField DataField="MontoOriginalDocumento" HeaderText="Monto Original" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="SaldoAnterior" HeaderText="Saldo Anterior" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="MontoAplicado" HeaderText="Monto Aplicado" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="MontoCondonado" HeaderText="Condonado" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="MotivoCondonacion" HeaderText="Motivo Condonación" />
                        <asp:BoundField DataField="SaldoRestante" HeaderText="Saldo Restante" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="FechaAplicacion" HeaderText="Fecha Compensación" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    </Columns>
                </asp:GridView>
            </asp:Panel>

            <div class="liq-actions" id="divAccionCartera" runat="server">
                <asp:Button ID="btnAplicarCartera" runat="server" Text="Aplicar Compensación de Cartera" CssClass="st-btn st-btn-primary" OnClick="btnAplicarCartera_Click" OnClientClick="return confirm('¿Está seguro de aplicar la compensación sobre las deudas seleccionadas? Esta acción amortizará la cartera del cliente.');" />
                <asp:Button ID="btnCerrarSinCartera" runat="server" Text="Cerrar Liquidación (Sin Cartera)" CssClass="st-btn st-btn-success" Visible="false" OnClick="btnCerrarSinCartera_Click" OnClientClick="return confirm('¿Está seguro de cerrar la liquidación comercial y marcarla como PAGADA sin compensación de cartera?');" />
            </div>
        </asp:Panel>

        <!-- 6. FACTURACIÓN DE HONORARIOS COMERCIALES (FASE 7 - DECISIÓN D-5) -->
        <asp:Panel ID="pnlFacturaHonorarios" runat="server" CssClass="liq-card" Visible="false">
            <h3>6. Facturación de Honorarios Comerciales (Manual / Externa)</h3>
            <p style="font-size:12px;color:#64748b;margin-top:0;">Registre el número de la factura comercial emitida para el cobro de honorarios.</p>

            <div class="liq-grid">
                <div class="liq-field">
                    <label>Número de Factura de Honorarios</label>
                    <asp:TextBox ID="txtNumeroFactura" runat="server" CssClass="input" MaxLength="100" placeholder="Ej. 001-002-000045210" />
                </div>
                <div class="liq-field">
                    <label>Fecha de Emisión de Factura</label>
                    <asp:TextBox ID="txtFechaFactura" runat="server" CssClass="input" TextMode="Date" />
                </div>
                <div class="liq-field">
                    <label>Monto Facturado ($)</label>
                    <asp:TextBox ID="txtMontoFacturadoHonorarios" runat="server" CssClass="input" placeholder="Ej. 200.00" />
                </div>
                <div class="liq-field" style="display:flex;align-items:flex-end;">
                    <asp:Button ID="btnRegistrarFactura" runat="server" Text="Registrar Factura de Honorarios" CssClass="st-btn st-btn-primary" OnClick="btnRegistrarFactura_Click" />
                </div>
            </div>

            <div style="margin-top:10px;">
                <asp:Label ID="lblFacturaRegistradaInfo" runat="server" Font-Size="12px" ForeColor="#166534" Font-Bold="true" />
            </div>
        </asp:Panel>
    </div>
</asp:Content>
