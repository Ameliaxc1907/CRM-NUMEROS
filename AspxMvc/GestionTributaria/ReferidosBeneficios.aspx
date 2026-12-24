<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReferidosBeneficios.aspx.cs" Inherits="AspxMvc.GestionTributaria.ReferidosBeneficios" %>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Referidos y Beneficios (5% sin IVA) - CRM Números</title>
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/4.7.0/css/font-awesome.min.css" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style type="text/css">
        .ref-scope { font-family: "Segoe UI", system-ui, -apple-system, sans-serif; background: #f1f5f9; color: #0f172a; margin: 0; padding: 20px; min-height: 100vh; box-sizing: border-box; }
        .ref-scope *, .ref-scope *::before, .ref-scope *::after { box-sizing: border-box; }
        .ref-wrap { max-width: 1280px; margin: 0 auto; }
        .ref-header { background: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 18px 22px; display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; margin-bottom: 16px; }
        .ref-header h1 { margin: 0; font-size: 20px; color: #075985; }
        .ref-header p { margin: 4px 0 0; font-size: 13px; color: #475569; }
        .ref-btn { display: inline-flex; align-items: center; gap: 6px; border: 1px solid #cbd5e1; background: #ffffff; color: #0f172a; border-radius: 8px; padding: 8px 14px; font-size: 13px; font-weight: 600; cursor: pointer; text-decoration: none; background-image: none !important; box-shadow: none !important; }
        .ref-btn-primary { background: #0369a1; border-color: #0369a1; color: #ffffff; }
        .ref-btn-success { background: #0f766e; border-color: #0f766e; color: #ffffff; }
        .ref-btn-sm { padding: 5px 10px; font-size: 12px; }
        .ref-kpis { display: grid; grid-template-columns: repeat(auto-fit, minmax(190px, 1fr)); gap: 12px; margin-bottom: 16px; }
        .ref-kpi { background: #ffffff; border: 1px solid #e2e8f0; border-radius: 10px; padding: 14px 16px; }
        .ref-kpi small { display: block; font-size: 12px; color: #64748b; margin-bottom: 4px; }
        .ref-kpi strong { font-size: 22px; color: #0f172a; }
        .ref-card { background: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 18px 20px; margin-bottom: 16px; position: relative; }
        .ref-card h2 { margin: 0 0 12px; font-size: 16px; color: #0f172a; }
        .ref-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 12px; align-items: end; }
        .ref-field label { display: block; font-size: 12px; font-weight: 600; color: #334155; margin-bottom: 4px; }
        .ref-input, .ref-select { width: 100%; height: 36px; border: 1px solid #cbd5e1; border-radius: 8px; padding: 6px 10px; font-size: 13px; background: #ffffff; color: #0f172a; }
        .ref-tabs { display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 12px; }
        .ref-table-wrap { overflow-x: auto; }
        .ref-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .ref-table th { text-align: left; padding: 9px 10px; background: #f8fafc; color: #334155; border-bottom: 1px solid #e2e8f0; white-space: nowrap; }
        .ref-table td { padding: 9px 10px; border-bottom: 1px solid #f1f5f9; vertical-align: middle; }
        .ref-badge { display: inline-block; padding: 3px 8px; border-radius: 999px; font-size: 11px; font-weight: 700; }
        .ref-b-vigente { background: #dcfce7; color: #166534; }
        .ref-b-pendiente { background: #fef3c7; color: #92400e; }
        .ref-b-consumido { background: #e0f2fe; color: #075985; }
        .ref-b-caducado, .ref-b-anulado { background: #fee2e2; color: #991b1b; }
        .ref-alert-warn { background: #fffbeb; border: 1px solid #fde68a; color: #92400e; padding: 12px 16px; border-radius: 10px; margin-bottom: 16px; font-size: 13px; }
        .swal2-container { z-index: 20000 !important; }
    </style>
</head>
<body class="ref-scope">
    <form id="form1" runat="server">
        <div class="ref-wrap">
            <div class="ref-header">
                <div>
                    <h1><i class="fa fa-gift"></i> Programa de Referidos (Beneficio 5% antes de IVA)</h1>
                    <p><asp:Label ID="lblContextoCliente" runat="server" Text="Consulta general de beneficios por referidos, vigencia anual y consumos." /></p>
                </div>
                <div style="display:flex;gap:8px;flex-wrap:wrap;">
                    <asp:HyperLink ID="lnkVolverConsultas" runat="server" CssClass="ref-btn" NavigateUrl="~/GestionTributaria/ClientesReporte.aspx" Visible="false"><i class="fa fa-arrow-left"></i> Volver a Consulta de Clientes</asp:HyperLink>
                    <asp:HyperLink ID="lnkVolverX360" runat="server" CssClass="ref-btn" Visible="false"><i class="fa fa-arrow-left"></i> Volver a Cliente 360</asp:HyperLink>
                </div>
            </div>

            <asp:Panel ID="pnlAlertaEstructura" runat="server" CssClass="ref-alert-warn" Visible="false">
                <i class="fa fa-exclamation-triangle"></i> Las tablas <code>GTReferidoBeneficio</code> y <code>GTReferidoBeneficioConsumo</code> aún no existen en la base de datos. Ejecute manualmente el script <code>db/20261224_002_referidos_beneficios.sql</code> para habilitar el registro y consulta.
            </asp:Panel>

            <asp:Panel ID="pnlAlertaRelaciones" runat="server" CssClass="ref-alert-warn" Visible="false">
                <i class="fa fa-info-circle"></i> Las tablas normalizadas de relaciones (<code>GTReferidoExterno</code> y <code>GTReferidoRelacion</code>) aún no existen. Ejecute manualmente el script <code>db/20261224_004_referidos_relaciones.sql</code> para habilitar los 3 tipos de referido (Cliente / Asesor / Externo).
            </asp:Panel>

            <div class="ref-card" style="z-index:45;">
                <h2><i class="fa fa-users"></i> Relaciones de referidos registradas</h2>
                <p style="margin:-6px 0 12px; font-size:12.5px; color:#475569;">Las relaciones se registran y actualizan exclusivamente desde <strong>Crear cliente</strong> o <strong>Editar cliente</strong> (cuando el canal es <code>REFERIDO</code>). Aquí puede consultarlas, revisar sus fechas automáticas y vincular personas externas cuando se conviertan en clientes.</p>

                <div class="ref-table-wrap">
                    <table class="ref-table">
                        <thead>
                            <tr>
                                <th>ID</th>
                                <th>Referente</th>
                                <th>Tipo refe.</th>
                                <th>Referido</th>
                                <th>Tipo refd.</th>
                                <th>Identificación</th>
                                <th>Parentesco</th>
                                <th>Ingreso</th>
                                <th>Caducidad</th>
                                <th>Vigencia</th>
                                <th>Estado</th>
                                <th>Vinculación</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptRelaciones" runat="server" OnItemCommand="rptRelaciones_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td>#<%# Eval("Id") %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ReferenteNombre"))) %></td>
                                        <td><span class="ref-badge ref-b-consumido"><%# Server.HtmlEncode(Convert.ToString(Eval("TipoReferente"))) %></span></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ReferidoNombre"))) %></td>
                                        <td><span class="ref-badge ref-b-pendiente"><%# Server.HtmlEncode(Convert.ToString(Eval("TipoReferido"))) %></span></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ReferidoIdentificacion"))) %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("Parentesco"))) %></td>
                                        <td><%# Eval("FechaIngresoRelacion") == DBNull.Value ? "—" : Convert.ToDateTime(Eval("FechaIngresoRelacion")).ToString("dd/MM/yyyy") %></td>
                                        <td><%# Eval("FechaCaducidadRelacion") == DBNull.Value ? "—" : Convert.ToDateTime(Eval("FechaCaducidadRelacion")).ToString("dd/MM/yyyy") %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("EstadoVigencia"))) %></td>
                                        <td><span class="ref-badge ref-b-vigente"><%# Server.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span></td>
                                        <td>
                                            <asp:LinkButton ID="lnkVincularExterno" runat="server" CssClass="ref-btn ref-btn-sm" CommandName="PrepararVinculo" CommandArgument='<%# Eval("ReferidoExternoId") %>' Visible='<%# Convert.ToString(Eval("TipoReferido")) == "EXTERNO" && Eval("ClienteVinculadoId") == DBNull.Value %>'>Vincular a cliente</asp:LinkButton>
                                            <asp:Label ID="lblVinculado" runat="server" Visible='<%# Eval("ClienteVinculadoId") != DBNull.Value %>' Text='<%# "Cliente #" + Eval("ClienteVinculadoId") %>' />
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>

                <asp:Panel ID="pnlVincularExterno" runat="server" Visible="false" style="margin-top:12px;padding:12px;border:1px solid #cbd5e1;border-radius:8px;background:#f8fafc;">
                    <strong>Vincular referido externo #<asp:Label ID="lblExternoAVincular" runat="server" /> a un cliente existente en CRM</strong>
                    <div class="ref-grid" style="margin-top:8px;">
                        <div class="ref-field">
                            <label>Cliente registrado</label>
                            <asp:DropDownList ID="ddlClienteDestinoVinculo" runat="server" CssClass="ref-select" />
                        </div>
                        <div style="display:flex;gap:8px;">
                            <asp:Button ID="btnConfirmarVinculo" runat="server" Text="Confirmar vínculo" CssClass="ref-btn ref-btn-success" OnClick="btnConfirmarVinculo_Click" />
                            <asp:Button ID="btnCancelarVinculo" runat="server" Text="Cancelar" CssClass="ref-btn" OnClick="btnCancelarVinculo_Click" />
                        </div>
                    </div>
                </asp:Panel>
            </div>

            <asp:Panel ID="pnlAlertasAnulacion" runat="server" CssClass="ref-alert-warn" Visible="false">
                <strong><i class="fa fa-exclamation-circle"></i> Alertas de regularización por ventas origen anuladas o dadas de baja:</strong>
                <asp:Label ID="lblAlertasAnulacion" runat="server" />
            </asp:Panel>

            <div class="ref-kpis">
                <div class="ref-kpi"><small>Total generado</small><strong><asp:Label ID="lblKpiGenerado" runat="server" Text="$0.00" /></strong></div>
                <div class="ref-kpi"><small>Saldo disponible vigente</small><strong style="color:#0f766e;"><asp:Label ID="lblKpiDisponible" runat="server" Text="$0.00" /></strong></div>
                <div class="ref-kpi"><small>Total consumido</small><strong style="color:#0369a1;"><asp:Label ID="lblKpiConsumido" runat="server" Text="$0.00" /></strong></div>
                <div class="ref-kpi"><small>Beneficios vencidos</small><strong style="color:#b91c1c;"><asp:Label ID="lblKpiVencido" runat="server" Text="$0.00" /></strong></div>
            </div>

            <div class="ref-card" style="z-index:40;">
                <h2>1. Generar beneficio por venta pagada de cliente referido (5% sin IVA)</h2>
                <div class="ref-grid">
                    <div class="ref-field">
                        <label>Cliente que refiere (Referente)</label>
                        <asp:DropDownList ID="ddlReferente" runat="server" CssClass="ref-select" />
                    </div>
                    <div class="ref-field">
                        <label>Cliente referido</label>
                        <asp:DropDownList ID="ddlReferido" runat="server" CssClass="ref-select" AutoPostBack="true" OnSelectedIndexChanged="ddlReferido_SelectedIndexChanged" />
                    </div>
                    <div class="ref-field">
                        <label>Venta elegible (PROCESADO y PAGADA)</label>
                        <asp:DropDownList ID="ddlVentaOrigen" runat="server" CssClass="ref-select" />
                    </div>
                    <div class="ref-field">
                        <label>Observación</label>
                        <asp:TextBox ID="txtObservacionGen" runat="server" CssClass="ref-input" MaxLength="300" placeholder="Opcional" />
                    </div>
                    <div>
                        <asp:Button ID="btnGenerarBeneficio" runat="server" Text="Generar 5% sin IVA" CssClass="ref-btn ref-btn-primary" OnClick="btnGenerarBeneficio_Click" />
                    </div>
                </div>
            </div>

            <div class="ref-card" style="z-index:30;">
                <h2>2. Beneficios por referidos</h2>
                <div class="ref-tabs">
                    <asp:Button ID="btnFiltroTodos" runat="server" Text="Todos" CssClass="ref-btn ref-btn-sm" CommandArgument="" OnClick="btnFiltro_Click" />
                    <asp:Button ID="btnFiltroPendiente" runat="server" Text="Pendiente elección" CssClass="ref-btn ref-btn-sm" CommandArgument="PENDIENTE_ELECCION" OnClick="btnFiltro_Click" />
                    <asp:Button ID="btnFiltroVigente" runat="server" Text="Disponibles (Vigentes)" CssClass="ref-btn ref-btn-sm" CommandArgument="VIGENTE" OnClick="btnFiltro_Click" />
                    <asp:Button ID="btnFiltroConsumido" runat="server" Text="Utilizados" CssClass="ref-btn ref-btn-sm" CommandArgument="CONSUMIDO" OnClick="btnFiltro_Click" />
                    <asp:Button ID="btnFiltroCaducado" runat="server" Text="Vencidos" CssClass="ref-btn ref-btn-sm" CommandArgument="CADUCADO" OnClick="btnFiltro_Click" />
                </div>
                <div class="ref-table-wrap">
                    <table class="ref-table">
                        <thead>
                            <tr>
                                <th>ID</th>
                                <th>Referente</th>
                                <th>Referido</th>
                                <th>Venta / Servicio</th>
                                <th>Base sin IVA</th>
                                <th>5% Gen.</th>
                                <th>Consumido</th>
                                <th>Disponible</th>
                                <th>Modalidad</th>
                                <th>Vence</th>
                                <th>Estado</th>
                                <th>Acciones</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptBeneficios" runat="server" OnItemCommand="rptBeneficios_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td>#<%# Eval("Id") %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ClienteReferente"))) %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ClienteReferido"))) %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ProcesoOrigen"))) %> · <%# Server.HtmlEncode(Convert.ToString(Eval("ServicioOrigen"))) %></td>
                                        <td>$<%# string.Format("{0:0.00}", Eval("BaseSinIva")) %></td>
                                        <td><strong>$<%# string.Format("{0:0.00}", Eval("MontoGenerado")) %></strong></td>
                                        <td>$<%# string.Format("{0:0.00}", Eval("MontoConsumido")) %></td>
                                        <td><strong>$<%# string.Format("{0:0.00}", Eval("SaldoDisponible")) %></strong></td>
                                        <td><%# string.IsNullOrEmpty(Convert.ToString(Eval("ModalidadElegida"))) ? "Sin elegir" : Server.HtmlEncode(Convert.ToString(Eval("ModalidadElegida"))) %></td>
                                        <td><%# Convert.ToDateTime(Eval("FechaVencimiento")).ToString("dd/MM/yyyy") %></td>
                                        <td><span class='ref-badge <%# ClaseBadge(Eval("Estado")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span></td>
                                        <td style="white-space:nowrap;">
                                            <asp:LinkButton ID="lnkElegirDesc" runat="server" CssClass="ref-btn ref-btn-sm" CommandName="ElegirDescuento" CommandArgument='<%# Eval("Id") %>' Visible='<%# PuedeElegir(Eval("Estado"), Eval("MontoConsumido")) %>'>Elegir Descuento</asp:LinkButton>
                                            <asp:LinkButton ID="lnkElegirCred" runat="server" CssClass="ref-btn ref-btn-sm" CommandName="ElegirCredito" CommandArgument='<%# Eval("Id") %>' Visible='<%# PuedeElegir(Eval("Estado"), Eval("MontoConsumido")) %>'>Elegir Crédito</asp:LinkButton>
                                            <asp:LinkButton ID="lnkSeleccionarConsumo" runat="server" CssClass="ref-btn ref-btn-sm ref-btn-success" CommandName="SeleccionarConsumo" CommandArgument='<%# Eval("Id") %>' Visible='<%# PuedeConsumir(Eval("Estado"), Eval("SaldoDisponible"), Eval("ModalidadElegida")) %>'>Aplicar</asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>

            <asp:Panel ID="pnlRegistrarConsumo" runat="server" CssClass="ref-card" Visible="false" style="z-index:25;">
                <h2>3. Aplicar consumo de beneficio #<asp:Label ID="lblBeneficioConsumoId" runat="server" /></h2>
                <asp:HiddenField ID="hfConsumoToken" runat="server" />
                <div class="ref-grid">
                    <div class="ref-field">
                        <label>Servicio destino</label>
                        <asp:DropDownList ID="ddlServicioDestino" runat="server" CssClass="ref-select" />
                    </div>
                    <div class="ref-field">
                        <label>Monto a aplicar (USD)</label>
                        <asp:TextBox ID="txtMontoAplicar" runat="server" CssClass="ref-input" placeholder="0.00" />
                    </div>
                    <div class="ref-field">
                        <label>Observación de aplicación</label>
                        <asp:TextBox ID="txtObsConsumo" runat="server" CssClass="ref-input" MaxLength="300" />
                    </div>
                    <div style="display:flex;gap:8px;">
                        <asp:Button ID="btnConfirmarConsumo" runat="server" Text="Confirmar aplicación" CssClass="ref-btn ref-btn-success" OnClick="btnConfirmarConsumo_Click" />
                        <asp:Button ID="btnCancelarConsumo" runat="server" Text="Cancelar" CssClass="ref-btn" OnClick="btnCancelarConsumo_Click" />
                    </div>
                </div>
            </asp:Panel>

            <div class="ref-card" style="z-index:20;">
                <h2>4. Historial de aplicación de beneficios</h2>
                <div class="ref-table-wrap">
                    <table class="ref-table">
                        <thead>
                            <tr>
                                <th>Beneficio</th>
                                <th>Referente</th>
                                <th>Servicio aplicado</th>
                                <th>Modalidad</th>
                                <th>Monto aplicado</th>
                                <th>Fecha</th>
                                <th>Usuario</th>
                                <th>Observación</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptConsumos" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td>#<%# Eval("BeneficioId") %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ClienteReferente"))) %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ServicioAplicado"))) %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("ModalidadAplicada"))) %></td>
                                        <td><strong>$<%# string.Format("{0:0.00}", Eval("MontoAplicado")) %></strong></td>
                                        <td><%# Convert.ToDateTime(Eval("FechaAplicacion")).ToString("dd/MM/yyyy HH:mm") %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("UsuarioNombre"))) %></td>
                                        <td><%# Server.HtmlEncode(Convert.ToString(Eval("Observacion"))) %></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>
        </div>
    </form>
</body>
</html>
