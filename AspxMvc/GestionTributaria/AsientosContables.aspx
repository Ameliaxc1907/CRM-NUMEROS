<%@ Page Title="Gestionador de Asientos Contables" MasterPageFile="~/Site1.Master" Language="C#" AutoEventWireup="true" CodeBehind="AsientosContables.aspx.cs" Inherits="AspxMvc.GestionTributaria.AsientosContables" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&display=swap" rel="stylesheet" />
    <style>
        .conta-wrapper {
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, sans-serif;
            color: #1e293b;
            padding: 4px 6px 40px;
        }

        
        
        .page-container { max-width: 1300px; margin: 0 auto; }
        
        .header-card {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            padding: 20px 26px;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            margin-bottom: 20px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 16px;
        }
        .header-title h1 { margin: 0 0 4px 0; font-size: 22px; font-weight: 700; color: #0f172a; }
        .header-title p { margin: 0; color: #64748b; font-size: 13px; }
        
        .nav-links { display: flex; gap: 8px; }
        .nav-link {
            text-decoration: none;
            padding: 8px 14px;
            border-radius: 8px;
            font-size: 13px;
            font-weight: 500;
            color: #475569;
            background: #f1f5f9;
            transition: all 0.2s;
            border: 1px solid #cbd5e1;
        }
        .nav-link:hover { background: #e2e8f0; color: #0f172a; }
        .nav-link.active { background: #2563eb; color: #ffffff; border-color: #2563eb; }

        .card {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            padding: 20px;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            margin-bottom: 20px;
        }
        .card-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 1px solid #f1f5f9;
            padding-bottom: 12px;
            margin-bottom: 16px;
        }
        .card-header h2 { margin: 0; font-size: 16px; font-weight: 600; color: #1e293b; }

        .filter-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));
            gap: 12px;
            align-items: end;
        }
        .form-group { display: flex; flex-direction: column; gap: 4px; }
        .form-label { font-size: 11px; font-weight: 600; color: #475569; text-transform: uppercase; letter-spacing: 0.05em; }
        .form-control {
            padding: 8px 10px;
            border-radius: 6px;
            border: 1px solid #cbd5e1;
            font-size: 13px;
            width: 100%;
        }
        .form-control:focus { border-color: #2563eb; outline: none; box-shadow: 0 0 0 2px rgba(37,99,235,0.1); }

        .btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 6px;
            padding: 8px 16px;
            border-radius: 6px;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            border: none;
            transition: all 0.2s;
            text-decoration: none;
            height: 36px;
        }
        .btn-primary { background: #2563eb; color: #ffffff; }
        .btn-primary:hover { background: #1d4ed8; }
        .btn-success { background: #16a34a; color: #ffffff; }
        .btn-success:hover { background: #15803d; }
        .btn-warning { background: #d97706; color: #ffffff; }
        .btn-warning:hover { background: #b45309; }
        .btn-danger { background: #dc2626; color: #ffffff; }
        .btn-danger:hover { background: #b91c1c; }
        .btn-secondary { background: #64748b; color: #ffffff; }
        .btn-secondary:hover { background: #475569; }
        .btn-outline { background: transparent; border: 1px solid #cbd5e1; color: #475569; }
        .btn-outline:hover { background: #f1f5f9; color: #0f172a; }

        .btn-sm { padding: 4px 10px; font-size: 11px; height: 26px; border-radius: 4px; }

        .table-custom {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
        }
        .table-custom th {
            background: #f8fafc;
            color: #475569;
            font-weight: 600;
            text-align: left;
            padding: 10px 12px;
            border-bottom: 2px solid #e2e8f0;
            white-space: nowrap;
        }
        .table-custom td {
            padding: 10px 12px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .table-custom tr:hover td { background: #f8fafc; }
        .text-right { text-align: right; }
        .text-center { text-align: center; }

        .badge {
            display: inline-block;
            padding: 3px 8px;
            border-radius: 9999px;
            font-size: 11px;
            font-weight: 600;
        }
        .badge-active { background: #f0fdf4; color: #166534; border: 1px solid #bbf7d0; }
        .badge-reversed { background: #fef2f2; color: #991b1b; border: 1px solid #fecaca; }
        .badge-origen { background: #eff6ff; color: #1e40af; border: 1px solid #bfdbfe; font-size: 10px; }

        .alert {
            padding: 12px 16px;
            border-radius: 8px;
            margin-bottom: 16px;
            font-size: 13px;
        }
        .alert-success { background: #f0fdf4; border: 1px solid #bbf7d0; color: #166534; }
        .alert-error { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; }

        /* Modal Overlay & Card */
        .modal-overlay {
            position: fixed;
            top: 0; left: 0; right: 0; bottom: 0;
            background: rgba(15, 23, 42, 0.6);
            backdrop-filter: blur(2px);
            display: flex;
            align-items: center;
            justify-content: center;
            z-index: 1000;
            padding: 20px;
        }
        .modal-card {
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.1);
            width: 100%;
            max-width: 900px;
            max-height: 90vh;
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }
        .modal-header {
            padding: 16px 20px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }
        .modal-header h3 { margin: 0; font-size: 16px; font-weight: 700; color: #0f172a; }
        .modal-
        .modal-footer {
            padding: 14px 20px;
            background: #f8fafc;
            border-top: 1px solid #e2e8f0;
            display: flex;
            justify-content: flex-end;
            gap: 10px;
            align-items: center;
        }
        .diff-box {
            margin-right: auto;
            font-weight: 600;
            font-size: 13px;
            display: flex;
            gap: 14px;
        }
        .diff-balanced { color: #16a34a; }
        .diff-unbalanced { color: #dc2626; }
    
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="conta-wrapper">
<div class="page-container">
            <!-- Header -->
            <div class="header-card">
                <div class="header-title">
                    <h1>Gestionador de Asientos Contables</h1>
                    <p>Cree, modifique, reverse y administre asientos contables con auditoría completa y cuadre de partida doble.</p>
                </div>
                <div class="nav-links">
                    <a href="AsientosContables.aspx" class="nav-link active">Libro y Asientos</a>
                    <a href="ConfiguracionAsientos.aspx" class="nav-link">Asientos Automáticos</a>
                    <a href="ReportesContables.aspx" class="nav-link">Estados Financieros</a>
                </div>
            </div>

            <!-- Feedback -->
            <asp:Panel ID="pnlMensaje" runat="server" Visible="false">
                <div class="alert <%= MensajeCssClass %>">
                    <asp:Label ID="lblMensaje" runat="server" />
                </div>
            </asp:Panel>

            <!-- Card Filtros y Acciones -->
            <div class="card">
                <div class="card-header">
                    <h2>Filtros de Búsqueda</h2>
                    <asp:Button ID="btnNuevoAsiento" runat="server" Text="+ Nuevo Asiento Manual" CssClass="btn btn-primary" OnClick="btnNuevoAsiento_Click" />
                </div>

                <div class="filter-grid">
                    <div class="form-group">
                        <label class="form-label">Fecha Desde</label>
                        <asp:TextBox ID="txtFiltroDesde" runat="server" TextMode="Date" CssClass="form-control" />
                    </div>

                    <div class="form-group">
                        <label class="form-label">Fecha Hasta</label>
                        <asp:TextBox ID="txtFiltroHasta" runat="server" TextMode="Date" CssClass="form-control" />
                    </div>

                    <div class="form-group">
                        <label class="form-label">N° Asiento</label>
                        <asp:TextBox ID="txtFiltroNum" runat="server" CssClass="form-control" placeholder="Ej: 4315" />
                    </div>

                    <div class="form-group">
                        <label class="form-label">Módulo / Origen</label>
                        <asp:DropDownList ID="ddlFiltroOrigen" runat="server" CssClass="form-control">
                            <asp:ListItem Text="Todos los orígenes" Value="" Selected="True" />
                            <asp:ListItem Text="Ventas" Value="Ventas" />
                            <asp:ListItem Text="Compras" Value="Compras" />
                            <asp:ListItem Text="Liquidaciones" Value="Liquidaciones" />
                            <asp:ListItem Text="Ajuste / Manual" Value="Ajuste" />
                        </asp:DropDownList>
                    </div>

                    <div class="form-group">
                        <label class="form-label">Tipo Transacción</label>
                        <asp:DropDownList ID="ddlFiltroTipo" runat="server" CssClass="form-control">
                            <asp:ListItem Text="Todos los tipos" Value="" Selected="True" />
                            <asp:ListItem Text="Factura" Value="Factura" />
                            <asp:ListItem Text="Nota de Crédito (NCRED)" Value="NCRED" />
                            <asp:ListItem Text="Retención" Value="RETENCION" />
                            <asp:ListItem Text="Manual / Ajuste" Value="Manual" />
                            <asp:ListItem Text="Reverso" Value="Reverso" />
                            <asp:ListItem Text="Endoso NC (LIQ_ENDOSO_NC)" Value="ENDOSO_NC" />
                            <asp:ListItem Text="Pago Fact. Negociación (LIQ_PAGO_FACT_NEGOCIACION)" Value="PAGO_FACT_NEGOCIACION" />
                            <asp:ListItem Text="Transferencia Bolsa (LIQ_TRANSF_BOLSA)" Value="TRANSF_BOLSA" />
                            <asp:ListItem Text="Factura Reembolso (LIQ_FACTURA_REEMBOLSO)" Value="FACT_REEMBOLSO" />
                            <asp:ListItem Text="Pago Factura con NC (LIQ_PAGO_FACT_NC)" Value="PAGO_FACT_NC" />
                            <asp:ListItem Text="Pago Devolución Cliente (PAGO_CLIENTE)" Value="PAGO_CLIENTE" />
                        </asp:DropDownList>
                    </div>

                    <div class="form-group">
                        <label class="form-label">RUC / Razón Social</label>
                        <asp:TextBox ID="txtFiltroRuc" runat="server" CssClass="form-control" placeholder="RUC o nombre..." />
                    </div>

                    <div class="form-group">
                        <label class="form-label">Estado</label>
                        <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="form-control">
                            <asp:ListItem Text="Solo Activos" Value="1" Selected="True" />
                            <asp:ListItem Text="Reversados / Inactivos" Value="0" />
                            <asp:ListItem Text="Todos" Value="" />
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="display:flex; flex-direction:row; gap:6px;">
                        <asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="btn btn-secondary" OnClick="btnBuscar_Click" style="flex:1;" />
                        <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="btn btn-outline" OnClick="btnLimpiar_Click" />
                    </div>
                </div>
            </div>

            <!-- Card Grilla de Asientos -->
            <div class="card">
                <div class="card-header">
                    <h2>Listado de Asientos Contables (<asp:Label ID="lblTotalRegistros" runat="server" Text="0" />)</h2>
                </div>

                <div style="overflow-x: auto;">
                    <asp:GridView ID="gvAsientos" runat="server" AutoGenerateColumns="false" CssClass="table-custom"
                        EmptyDataText="No se encontraron asientos contables para los criterios seleccionados."
                        OnRowCommand="gvAsientos_RowCommand" GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="numAsiento" HeaderText="N° Asiento" ItemStyle-Font-Bold="true" ItemStyle-Width="90px" />
                            <asp:BoundField DataField="fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" ItemStyle-Width="90px" />
                            <asp:TemplateField HeaderText="Origen / Tipo" ItemStyle-Width="130px">
                                <ItemTemplate>
                                    <span class="badge badge-origen"><%# Eval("origen") %></span>
                                    <span style="font-size:11px; color:#475569; display:block;"><%# Eval("tipo") %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="ruc" HeaderText="RUC / C.I." ItemStyle-Width="110px" />
                            <asp:BoundField DataField="descripcion" HeaderText="Glosa / Descripción Principal" />
                            <asp:BoundField DataField="totalDebe" HeaderText="Total Debe" DataFormatString="{0:N2}" ItemStyle-CssClass="text-right" HeaderStyle-CssClass="text-right" ItemStyle-Width="100px" />
                            <asp:BoundField DataField="totalHaber" HeaderText="Total Haber" DataFormatString="{0:N2}" ItemStyle-CssClass="text-right" HeaderStyle-CssClass="text-right" ItemStyle-Width="100px" />
                            <asp:TemplateField HeaderText="Estado" ItemStyle-Width="80px" ItemStyle-CssClass="text-center" HeaderStyle-CssClass="text-center">
                                <ItemTemplate>
                                    <span class='badge <%# Convert.ToBoolean(Eval("estado")) ? "badge-active" : "badge-reversed" %>'>
                                        <%# Convert.ToBoolean(Eval("estado")) ? (Eval("cerrado") != DBNull.Value && Convert.ToBoolean(Eval("cerrado")) ? "Reversado" : "Activo") : "Inactivo" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Acciones" ItemStyle-Width="210px" ItemStyle-CssClass="text-right" HeaderStyle-CssClass="text-right">
                                <ItemTemplate>
                                    <asp:Button ID="btnDetalle" runat="server" Text="Detalle" CommandName="VerDetalle" CommandArgument='<%# Eval("numAsiento") %>' CssClass="btn btn-outline btn-sm" />
                                    <asp:Button ID="btnModificar" runat="server" Text="Editar" CommandName="Modificar" CommandArgument='<%# Eval("numAsiento") %>' CssClass="btn btn-warning btn-sm" />
                                    <asp:Button ID="btnReversar" runat="server" Text="Reversar" CommandName="Reversar" CommandArgument='<%# Eval("numAsiento") %>' CssClass="btn btn-secondary btn-sm"
                                        OnClientClick="return confirm('¿Está seguro de reversar este asiento? Se creará automáticamente el contra-asiento correspondiente.');" />
                                    <asp:Button ID="btnEliminar" runat="server" Text="Eliminar" CommandName="Eliminar" CommandArgument='<%# Eval("numAsiento") %>' CssClass="btn btn-danger btn-sm"
                                        OnClientClick="return confirm('¿Está seguro de eliminar/anular este asiento contable?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

        <!-- MODAL: Crear / Modificar Asiento Manual -->
        <asp:Panel ID="pnlModalEdicion" runat="server" Visible="false" CssClass="modal-overlay">
            <div class="modal-card">
                <div class="modal-header">
                    <h3><asp:Label ID="lblTituloModal" runat="server" Text="Nuevo Asiento Contable Manual" /></h3>
                    <asp:Button ID="btnCerrarModal" runat="server" Text="✕" CssClass="btn btn-outline btn-sm" OnClick="btnCerrarModal_Click" />
                </div>
                <div class="modal-body">
                    <div style="display:grid; grid-template-columns: 140px 140px 180px 1fr; gap:12px; margin-bottom:16px;">
                        <div class="form-group">
                            <label class="form-label">N° Asiento</label>
                            <asp:TextBox ID="txtModalNumAsiento" runat="server" CssClass="form-control" ReadOnly="true" placeholder="(Automático)" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Fecha</label>
                            <asp:TextBox ID="txtModalFecha" runat="server" TextMode="Date" CssClass="form-control" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">RUC / C.I. (Opcional)</label>
                            <asp:TextBox ID="txtModalRuc" runat="server" CssClass="form-control" placeholder="RUC..." />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Concepto / Glosa General</label>
                            <asp:TextBox ID="txtModalConcepto" runat="server" CssClass="form-control" placeholder="Descripción del asiento..." />
                        </div>
                    </div>

                    <div style="margin-bottom:12px; display:flex; justify-content:space-between; align-items:center;">
                        <strong style="font-size:13px; color:#1e293b;">Detalle de Cuentas y Partida Doble</strong>
                        <asp:Button ID="btnAgregarFila" runat="server" Text="+ Agregar Línea" CssClass="btn btn-outline btn-sm" OnClick="btnAgregarFila_Click" />
                    </div>

                    <asp:GridView ID="gvLineasModal" runat="server" AutoGenerateColumns="false" CssClass="table-custom"
                        OnRowCommand="gvLineasModal_RowCommand" OnRowDataBound="gvLineasModal_RowDataBound" GridLines="None">
                        <Columns>
                            <asp:TemplateField HeaderText="Cuenta Contable" ItemStyle-Width="320px">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlCuentaFila" runat="server" CssClass="form-control" style="font-size:12px;" />
                                    <asp:HiddenField ID="hfCuentaFila" runat="server" Value='<%# Eval("Cuenta") %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Glosa de la Línea">
                                <ItemTemplate>
                                    <asp:TextBox ID="txtDescFila" runat="server" Text='<%# Eval("Descripcion") %>' CssClass="form-control" style="font-size:12px;" />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Debe" ItemStyle-Width="120px">
                                <ItemTemplate>
                                    <asp:TextBox ID="txtDebeFila" runat="server" Text='<%# Eval("Debe", "{0:0.00}") %>' CssClass="form-control text-right" style="font-size:12px;" />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Haber" ItemStyle-Width="120px">
                                <ItemTemplate>
                                    <asp:TextBox ID="txtHaberFila" runat="server" Text='<%# Eval("Haber", "{0:0.00}") %>' CssClass="form-control text-right" style="font-size:12px;" />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField ItemStyle-Width="40px" ItemStyle-CssClass="text-center">
                                <ItemTemplate>
                                    <asp:Button ID="btnQuitarFila" runat="server" Text="✕" CommandName="QuitarFila" CommandArgument='<%# Container.DataItemIndex %>' CssClass="btn btn-danger btn-sm" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
                <div class="modal-footer">
                    <div class="diff-box">
                        <span>Total Debe: <strong><asp:Label ID="lblModalTotalDebe" runat="server" Text="0.00" /></strong></span>
                        <span>Total Haber: <strong><asp:Label ID="lblModalTotalHaber" runat="server" Text="0.00" /></strong></span>
                        <span>Diferencia: <strong id="lblDiferencia" runat="server">0.00</strong></span>
                    </div>
                    <asp:Button ID="btnCalcularCuadre" runat="server" Text="Recalcular" CssClass="btn btn-outline" OnClick="btnCalcularCuadre_Click" />
                    <asp:Button ID="btnGuardarAsiento" runat="server" Text="Guardar Asiento" CssClass="btn btn-primary" OnClick="btnGuardarAsiento_Click" />
                </div>
            </div>
        </asp:Panel>

        <!-- MODAL: Ver Detalle de Asiento -->
        <asp:Panel ID="pnlModalDetalle" runat="server" Visible="false" CssClass="modal-overlay">
            <div class="modal-card" style="max-width: 800px;">
                <div class="modal-header">
                    <h3>Comprobante de Asiento Contable #<asp:Label ID="lblDetalleNumAsiento" runat="server" /></h3>
                    <asp:Button ID="btnCerrarDetalle" runat="server" Text="✕" CssClass="btn btn-outline btn-sm" OnClick="btnCerrarDetalle_Click" />
                </div>
                <div class="modal-body">
                    <div style="background:#f8fafc; padding:12px 16px; border-radius:8px; border:1px solid #e2e8f0; margin-bottom:16px;">
                        <div style="display:flex; justify-content:space-between; margin-bottom:6px;">
                            <span><strong>Fecha:</strong> <asp:Label ID="lblDetalleFecha" runat="server" /></span>
                            <span><strong>Origen:</strong> <asp:Label ID="lblDetalleOrigen" runat="server" /> / <asp:Label ID="lblDetalleTipo" runat="server" /></span>
                            <span><strong>RUC:</strong> <asp:Label ID="lblDetalleRuc" runat="server" /></span>
                        </div>
                        <div><strong>Glosa:</strong> <asp:Label ID="lblDetalleGlosa" runat="server" /></div>
                        <div style="margin-top:4px; font-size:11px; color:#64748b;"><asp:Label ID="lblDetalleObs" runat="server" /></div>
                    </div>

                    <asp:GridView ID="gvDetalleLineas" runat="server" AutoGenerateColumns="false" CssClass="table-custom" GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="cuenta" HeaderText="Código" ItemStyle-Width="110px" ItemStyle-Font-Bold="true" />
                            <asp:BoundField DataField="movimientoTexto" HeaderText="Nombre de Cuenta" />
                            <asp:BoundField DataField="descripcion" HeaderText="Glosa Línea" />
                            <asp:BoundField DataField="debe" HeaderText="Debe" DataFormatString="{0:N2}" ItemStyle-CssClass="text-right" HeaderStyle-CssClass="text-right" ItemStyle-Width="100px" />
                            <asp:BoundField DataField="haber" HeaderText="Haber" DataFormatString="{0:N2}" ItemStyle-CssClass="text-right" HeaderStyle-CssClass="text-right" ItemStyle-Width="100px" />
                        </Columns>
                    </asp:GridView>
                </div>
                <div class="modal-footer">
                    <div class="diff-box">
                        <span>Total Debe: <strong><asp:Label ID="lblVerTotalDebe" runat="server" /></strong></span>
                        <span>Total Haber: <strong><asp:Label ID="lblVerTotalHaber" runat="server" /></strong></span>
                    </div>
                    <button type="button" class="btn btn-secondary" onclick="window.print();">Imprimir Comprobante</button>
                    <asp:Button ID="btnCerrarDetalle2" runat="server" Text="Cerrar" CssClass="btn btn-outline" OnClick="btnCerrarDetalle_Click" />
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
