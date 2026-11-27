<%@ Page Title="Pagos de Liquidaciones IVA (Servicios 66 y 67)" MasterPageFile="~/Site1.Master" Language="C#" AutoEventWireup="true" CodeBehind="ContabilidadPagosLiquidaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.ContabilidadPagosLiquidaciones" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .conta-liq-wrap { max-width: 1320px; margin: 0 auto; padding: 8px 10px 40px; font-family: 'Segoe UI', sans-serif; color: #0f172a; }
        .cl-card { background: #fff; border: 1px solid #cbd5e1; border-radius: 12px; padding: 18px 22px; margin-bottom: 18px; box-shadow: 0 2px 8px rgba(15,23,42,.04); }
        .cl-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
        .cl-header h1 { margin: 0; font-size: 20px; font-weight: 700; color: #1e3a8a; }
        .cl-grid { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .cl-grid th { background: #eff6ff; color: #1e3a8a; text-transform: uppercase; font-size: 11px; padding: 10px 8px; text-align: left; border-bottom: 2px solid #bfdbfe; }
        .cl-grid td { padding: 10px 8px; border-bottom: 1px solid #e2e8f0; vertical-align: middle; }
        .cl-badge { display: inline-block; padding: 3px 9px; border-radius: 999px; font-size: 11px; font-weight: 700; background: #e0f2fe; color: #0369a1; }
        .cl-btn { padding: 7px 13px; border-radius: 7px; border: 1px solid #cbd5e1; background: #fff; color: #0f172a; font-weight: 600; font-size: 12px; cursor: pointer; text-decoration: none; display: inline-block; }
        .cl-btn-primary { background: #1d4ed8; border-color: #1d4ed8; color: #fff; }
        .cl-btn-success { background: #0f766e; border-color: #0f766e; color: #fff; }
        .cl-btn-warn { background: #b45309; border-color: #b45309; color: #fff; }
        .cl-btn-danger { background: #dc2626; border-color: #dc2626; color: #fff; }
        .cl-input { width: 100%; padding: 8px 10px; border: 1px solid #cbd5e1; border-radius: 7px; font-size: 13px; box-sizing: border-box; }
        .cl-form-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 12px; }
        .cl-msg-ok { background: #ecfdf5; border: 1px solid #86efac; color: #166534; padding: 10px 14px; border-radius: 8px; font-weight: 600; margin-bottom: 14px; }
        .cl-msg-err { background: #fef2f2; border: 1px solid #fca5a5; color: #991b1b; padding: 10px 14px; border-radius: 8px; font-weight: 600; margin-bottom: 14px; }
        .cl-msg-warn { background: #fef3c7; border: 1px solid #f59e0b; color: #92400e; padding: 10px 14px; border-radius: 8px; font-weight: 600; margin-bottom: 14px; }
        @media (max-width: 820px) { .cl-form-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="conta-liq-wrap">
        <div class="cl-card">
            <div class="cl-header">
                <div>
                    <h1>Contabilidad — Pagos de Liquidaciones IVA (Servicios 66 y 67)</h1>
                    <p style="margin:4px 0 0;color:#64748b;font-size:13px;">Bandeja exclusiva de instrucciones de transferencia tras aceptación del cliente y compensación en cartera.</p>
                </div>
                <div style="display:flex;gap:8px;align-items:center;">
                    <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="cl-input" style="width:230px;" AutoPostBack="true" OnSelectedIndexChanged="ddlFiltroEstado_SelectedIndexChanged">
                        <asp:ListItem Text="Todos los estados" Value="" />
                        <asp:ListItem Text="Pago Pendiente" Value="PAGO_PENDIENTE" />
                        <asp:ListItem Text="En Revisión" Value="PAGO_EN_REVISION" />
                        <asp:ListItem Text="Pago Observado" Value="PAGO_OBSERVADO" />
                        <asp:ListItem Text="Pago Autorizado" Value="PAGO_AUTORIZADO" />
                        <asp:ListItem Text="Transferencia Fallida" Value="TRANSFERENCIA_FALLIDA" />
                        <asp:ListItem Text="Transferencia Realizada" Value="TRANSFERENCIA_REALIZADA" />
                    </asp:DropDownList>
                    <asp:Button ID="btnActualizar" runat="server" Text="Actualizar" CssClass="cl-btn" CausesValidation="false" OnClick="btnActualizar_Click" />
                </div>
            </div>
        </div>

        <asp:Panel ID="pnlAlertaContableConfig" runat="server" CssClass="cl-msg-warn">
            Nota contable: Al confirmar la transferencia se cierra el flujo como FINALIZADO y se almacena el comprobante en Cliente 360. La contabilización automática en <code>CONTASIENTOS</code> permanece pendiente hasta definir el código de cuenta contable de débito en <code>CONTCONFIGASIENTOS</code>.
        </asp:Panel>

        <asp:Panel ID="pnlEsquemaFaltante" runat="server" Visible="false" CssClass="cl-msg-warn">
            Las tablas del flujo post-liquidación aún no han sido creadas. Solicite al DBA ejecutar <code>db/20261126_004_flujo_post_liquidacion_iva.sql</code>.
        </asp:Panel>

        <asp:Label ID="lblMensaje" runat="server" Visible="false" />

        <div class="cl-card" style="overflow-x:auto;">
            <asp:GridView ID="gvInstrucciones" runat="server" CssClass="cl-grid" AutoGenerateColumns="false" GridLines="None"
                OnRowCommand="gvInstrucciones_RowCommand" EmptyDataText="No existen instrucciones de pago pendientes o registradas.">
                <Columns>
                    <asp:BoundField DataField="InstruccionId" HeaderText="# Inst." />
                    <asp:BoundField DataField="Proceso" HeaderText="Proceso" />
                    <asp:BoundField DataField="BeneficiarioNombre" HeaderText="Beneficiario" />
                    <asp:BoundField DataField="BeneficiarioRucCedula" HeaderText="RUC / Cédula" />
                    <asp:BoundField DataField="ServicioId" HeaderText="Srv." />
                    <asp:TemplateField HeaderText="Ver.">
                        <ItemTemplate>v<%# Eval("VersionAceptada") %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="MontoNetoTransferir" HeaderText="Monto a Transferir" DataFormatString="{0:N2}" />
                    <asp:TemplateField HeaderText="Cuenta Destino">
                        <ItemTemplate>
                            <div><strong><%# Eval("BancoDestino") %></strong></div>
                            <div style="font-size:11px;color:#475569;"><%# Eval("TipoCuentaDestino") %> — <%# Eval("NumeroCuentaDestino") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Estado Contabilidad">
                        <ItemTemplate>
                            <span class="cl-badge"><%# Eval("EstadoContabilidad") %></span>
                            <div style="font-size:11px;color:#64748b;margin-top:2px;">Flujo: <%# Eval("EstadoLiquidacion") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Acciones">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" Text="Gestionar Pago" CssClass="cl-btn cl-btn-primary" CausesValidation="false"
                                CommandName="GestionarPago" CommandArgument='<%# Eval("InstruccionId") %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>

        <asp:Panel ID="pnlDetalleInstruccion" runat="server" Visible="false" CssClass="cl-card">
            <asp:HiddenField ID="hfInstruccionId" runat="server" />
            <asp:HiddenField ID="hfFlujoId" runat="server" />
            <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;border-bottom:1px solid #e2e8f0;padding-bottom:12px;margin-bottom:14px;">
                <div>
                    <h2 style="margin:0;font-size:17px;color:#1e3a8a;"><asp:Label ID="lblDetalleTitulo" runat="server" /></h2>
                    <div style="font-size:12px;color:#475569;margin-top:4px;"><asp:Label ID="lblDetalleCuenta" runat="server" /></div>
                </div>
                <div style="display:flex;gap:8px;flex-wrap:wrap;">
                    <asp:HyperLink ID="hlVerPdfLiq" runat="server" Target="_blank" CssClass="cl-btn" Text="Ver PDF Liquidación" />
                    <asp:Button ID="btnCerrarDetalle" runat="server" Text="Cerrar" CssClass="cl-btn" CausesValidation="false" OnClick="btnCerrarDetalle_Click" />
                </div>
            </div>

            <div class="cl-form-grid" style="margin-bottom:14px;">
                <div>
                    <label style="font-weight:600;font-size:12px;">Observación / Motivo (para Revisión, Observado o Fallo):</label>
                    <asp:TextBox ID="txtObservacionContable" runat="server" CssClass="cl-input" MaxLength="900" placeholder="Detalle validación, inconsistencia bancaria o motivo de fallo" />
                </div>
                <div style="display:flex;align-items:flex-end;gap:8px;flex-wrap:wrap;grid-column:span 2;">
                    <asp:Button ID="btnMarcarRevision" runat="server" Text="Poner en Revisión" CssClass="cl-btn" CausesValidation="false" OnClick="btnMarcarRevision_Click" />
                    <asp:Button ID="btnObservarPago" runat="server" Text="Observar Pago" CssClass="cl-btn cl-btn-warn" CausesValidation="false" OnClick="btnObservarPago_Click" />
                    <asp:Button ID="btnAutorizarPago" runat="server" Text="Autorizar Pago" CssClass="cl-btn cl-btn-primary" CausesValidation="false" OnClick="btnAutorizarPago_Click" />
                    <asp:Button ID="btnRegistrarFallo" runat="server" Text="Registrar Transferencia Fallida" CssClass="cl-btn cl-btn-danger" CausesValidation="false" OnClick="btnRegistrarFallo_Click" />
                </div>
            </div>

            <asp:Panel ID="pnlConfirmarTransferencia" runat="server" style="background:#f8fafc;border:1px solid #cbd5e1;border-radius:10px;padding:14px;">
                <h3 style="margin:0 0 10px;font-size:14px;color:#0f766e;">Confirmar Transferencia Realizada y Cerrar Proceso (FINALIZADO)</h3>
                <div class="cl-form-grid">
                    <div>
                        <label style="font-weight:600;font-size:12px;">Banco pagador (Números):</label>
                        <asp:DropDownList ID="ddlBancoPagador" runat="server" CssClass="cl-input" />
                    </div>
                    <div>
                        <label style="font-weight:600;font-size:12px;">Referencia / Comprobante:</label>
                        <asp:TextBox ID="txtReferenciaTransferencia" runat="server" CssClass="cl-input" MaxLength="100" />
                    </div>
                    <div>
                        <label style="font-weight:600;font-size:12px;">Fecha transferencia:</label>
                        <asp:TextBox ID="txtFechaTransferencia" runat="server" CssClass="cl-input" TextMode="Date" />
                    </div>
                    <div>
                        <label style="font-weight:600;font-size:12px;">Monto transferido (USD exacto):</label>
                        <asp:TextBox ID="txtMontoConfirmado" runat="server" CssClass="cl-input" />
                    </div>
                    <div style="grid-column:span 2;">
                        <label style="font-weight:600;font-size:12px;">Comprobante bancario obligatorio:</label>
                        <asp:FileUpload ID="fuComprobanteTransferencia" runat="server" CssClass="cl-input" />
                    </div>
                </div>
                <div style="margin-top:12px;">
                    <asp:Button ID="btnConfirmarTransferencia" runat="server" Text="Confirmar Transferencia Realizada y Finalizar" CssClass="cl-btn cl-btn-success" CausesValidation="false" OnClick="btnConfirmarTransferencia_Click" />
                </div>
            </asp:Panel>

            <div style="margin-top:16px;">
                <h4 style="margin:0 0 8px;font-size:13px;color:#334155;">Intentos de Transferencia</h4>
                <asp:GridView ID="gvIntentos" runat="server" CssClass="cl-grid" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No hay intentos registrados.">
                    <Columns>
                        <asp:BoundField DataField="NumeroIntento" HeaderText="Intento #" />
                        <asp:BoundField DataField="Resultado" HeaderText="Resultado" />
                        <asp:BoundField DataField="BancoPagador" HeaderText="Banco Pagador" />
                        <asp:BoundField DataField="Referencia" HeaderText="Referencia" />
                        <asp:BoundField DataField="MontoIntentado" HeaderText="Monto" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="FechaOperacion" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="MotivoFallo" HeaderText="Detalle / Motivo" />
                        <asp:BoundField DataField="UsuarioNombre" HeaderText="Usuario" />
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
