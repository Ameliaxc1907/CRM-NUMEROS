<%@ Page Title="Registro de pagos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="RegistroPago.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.RegistroPago" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-form-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
        .cob-full { grid-column: 1 / -1; }
        .cob-half { grid-column: span 2; }
        .cob-label { display: block; margin-bottom: 4px; color: #4e6473; font-size: 12px; font-weight: 700; text-transform: uppercase; }
        .cob-input { width: 100%; min-height: 34px; border: 1px solid #cfdce5; border-radius: 6px; padding: 7px 9px; box-sizing: border-box; }
        .cob-btn { min-height: 36px; padding: 8px 14px; border: 0; border-radius: 8px; background: #176087; color: #fff; font-weight: 700; cursor: pointer; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-message { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #eaf8ef; color: #1d5d35; border: 1px solid #95d0a8; }
        .cob-help { margin-top: 4px; color: #607180; font-size: 11px; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; vertical-align: top; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        .cob-detail-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 10px 14px; }
        .cob-detail-item strong { display: block; margin-bottom: 3px; color: #607180; font-size: 11px; text-transform: uppercase; }
        .cob-detail-item span { color: #102a43; font-size: 13px; font-weight: 700; }
        @media (max-width: 980px) {
            .cob-form-grid,
            .cob-detail-grid { grid-template-columns: 1fr; }
            .cob-half { grid-column: span 1; }
        }
    </style>
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon">$</div>
            <div><div class="cob-breadcrumb">Cobranzas / Operaciones</div><h1>Registro de pagos</h1><p class="cob-page-subtitle">Registra abonos, adjunta comprobantes y consulta el historial del documento.</p></div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-accent-blue">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Nuevo pago</h2><p class="cob-card-subtitle">Completa los datos del abono para actualizar la cobranza.</p></div><span class="cob-card-tag">Registro</span></div>
            <div class="cob-form-grid">
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Escriba una parte del nombre y seleccione una sugerencia.</div>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= ddlDocumento.ClientID %>">Venta / número de proceso</label>
                    <asp:DropDownList ID="ddlDocumento" runat="server" CssClass="cob-input" AutoPostBack="true" OnSelectedIndexChanged="ddlDocumento_SelectedIndexChanged"></asp:DropDownList>
                </div>
                <div class="cob-half">
                    <label class="cob-label" for="<%= txtFechaPago.ClientID %>">Fecha de pago</label>
                    <asp:TextBox ID="txtFechaPago" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-half">
                    <label class="cob-label" for="<%= ddlMetodoPago.ClientID %>">Metodo de pago</label>
                    <asp:DropDownList ID="ddlMetodoPago" runat="server" CssClass="cob-input">
                        <asp:ListItem Value="">Seleccione</asp:ListItem>
                        <asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem>
                        <asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem>
                        <asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem>
                        <asp:ListItem Value="TARJETA">TARJETA</asp:ListItem>
                        <asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem>
                        <asp:ListItem Value="OTRO">OTRO</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtMonto.ClientID %>">Monto pagado</label>
                    <asp:TextBox ID="txtMonto" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtReferencia.ClientID %>">Referencia</label>
                    <asp:TextBox ID="txtReferencia" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-half">
                    <label class="cob-label" for="<%= fuComprobante.ClientID %>">Comprobante</label>
                    <asp:FileUpload ID="fuComprobante" runat="server" CssClass="cob-input" />
                    <div class="cob-help">Formatos permitidos: PDF, JPG, JPEG, PNG. Maximo 8 MB.</div>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtObservacion.ClientID %>">Observacion</label>
                    <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="cob-input" Rows="3"></asp:TextBox>
                </div>
                <div>
                    <asp:Button ID="btnGuardar" runat="server" Text="Registrar pago" CssClass="cob-btn" OnClick="btnGuardar_Click" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-green">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Resumen del documento</h2><p class="cob-card-subtitle">Consulta rápidamente el estado antes de registrar un pago.</p></div><span class="cob-card-tag">Cartera</span></div>
            <div class="cob-detail-grid">
                <div class="cob-detail-item"><strong>Cliente</strong><span><asp:Label ID="lblCliente" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>N.º proceso</strong><span><asp:Label ID="lblDocumento" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Saldo total</strong><span><asp:Label ID="lblMontoOriginal" runat="server" Text="0.00"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Saldo pendiente</strong><span><asp:Label ID="lblSaldoPendiente" runat="server" Text="0.00"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Estado</strong><span><asp:Label ID="lblEstadoDocumento" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Vencimiento</strong><span><asp:Label ID="lblFechaVencimiento" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Dias mora</strong><span><asp:Label ID="lblDiasMora" runat="server" Text="0"></asp:Label></span></div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-orange">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Pagos registrados</h2><p class="cob-card-subtitle">Historial de pagos y comprobantes del documento seleccionado.</p></div><span class="cob-card-tag">Historial</span></div>
            <div style="display:flex; gap:10px; align-items:end; margin-bottom:12px;">
                <div style="flex:1;">
                    <label class="cob-label" for="<%= txtMotivoAnulacion.ClientID %>">Motivo para anular un pago</label>
                    <asp:TextBox ID="txtMotivoAnulacion" runat="server" CssClass="cob-input" placeholder="Obligatorio al anular"></asp:TextBox>
                </div>
            </div>
            <div class="cob-table-wrap"><asp:GridView ID="gvPagos" runat="server" AutoGenerateColumns="False" DataKeyNames="IdPago" CssClass="cob-grid" OnRowCommand="gvPagos_RowCommand">
                <Columns>
                    <asp:BoundField DataField="FechaPago" HeaderText="Fecha pago" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="MontoPagado" HeaderText="Monto" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="MetodoPago" HeaderText="Metodo" />
                    <asp:BoundField DataField="Referencia" HeaderText="Referencia" />
                    <asp:BoundField DataField="UsuarioRegistroNombre" HeaderText="Registrado por" />
                    <asp:TemplateField HeaderText="Comprobante">
                        <ItemTemplate>
                            <asp:HyperLink ID="hlComprobante" runat="server" NavigateUrl='<%# Eval("RutaArchivo") %>' Target="_blank" Text='<%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("RutaArchivo"))) ? "-" : "Ver archivo" %>'></asp:HyperLink>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:ButtonField ButtonType="Button" CommandName="AnularPago" Text="Anular" />
                </Columns>
            </asp:GridView></div>
        </div>
    </div>
</asp:Content>
