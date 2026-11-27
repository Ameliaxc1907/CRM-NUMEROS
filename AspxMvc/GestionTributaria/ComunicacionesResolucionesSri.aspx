<%@ Page Title="Comunicaciones de resoluciones SRI" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="System.Data" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="AspxMvc.GestionTributaria" %>

<script runat="server">
    private int usuario;
    private bool gestionar;
    private int? venta;
    private string numero;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!int.TryParse(Convert.ToString(Session["userId"]), out usuario) || usuario <= 0 || Session["userName"] == null)
        {
            Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            return;
        }

        gestionar = ComunicacionResolucionSriService.PuedeGestionar(usuario);
        int id;
        if (int.TryParse(Request.QueryString["venta"], out id) && id > 0) venta = id;
        numero = Request.QueryString["numero"] ?? "";
        if (numero.Length > 150) numero = "";
        if (!IsPostBack) Mostrar();
    }

    private int Pagina
    {
        get { return (int)(ViewState["Pagina"] ?? 0); }
        set { ViewState["Pagina"] = value; }
    }

    private void Mostrar(bool cargarCampos = true)
    {
        pnlDetalle.Visible = false;
        pnlLista.Visible = false;
        try
        {
            if (venta.HasValue && numero.Length > 0)
            {
                MostrarDetalle(ComunicacionResolucionSriService.Cargar(usuario, gestionar, venta.Value, numero), cargarCampos);
                return;
            }

            var filas = ComunicacionResolucionSriService.Listar(usuario, gestionar, txtBuscar.Text.Trim(), venta, Pagina);
            btnAnterior.Enabled = Pagina > 0;
            btnSiguiente.Enabled = filas.Rows.Count > 25;
            if (btnSiguiente.Enabled) filas.Rows.RemoveAt(25);
            tabla.DataSource = filas;
            tabla.DataBind();
            lblPagina.Text = "Página " + (Pagina + 1);
            pnlLista.Visible = true;
        }
        catch (InvalidOperationException ex) { lblMensaje.Text = Server.HtmlEncode(ex.Message); }
        catch (SqlException) { lblMensaje.Text = "No se pudo consultar el seguimiento de resoluciones. Verifique la migración y la conexión."; }
    }

    private void MostrarDetalle(DataRow fila, bool cargarCampos)
    {
        pnlDetalle.Visible = true;
        lblResolucion.Text = Server.HtmlEncode(Convert.ToString(fila["Numero"]));
        lblEmpresa.Text = Server.HtmlEncode(Convert.ToString(fila["Cliente"]) + " · " + fila["Servicio"]);
        lblImportes.Text = Server.HtmlEncode("Solicitado " + Monto(fila["Solicitado"])
            + " · Capital " + Monto(fila["Capital"]) + " · Total con intereses " + Monto(fila["Total"])
            + " · Compensación " + Monto(fila["CompensacionConfirmada"]) + " · Neto " + Monto(fila["NetoConfirmado"]));
        lblPlazo.Text = Server.HtmlEncode(Fecha(fila["Vence"]) + " · " + fila["EstadoPlazo"]);
        lblVendedor.Text = Server.HtmlEncode(fila.IsNull("Vendedor") ? "Pendiente de asignación" : Convert.ToString(fila["Vendedor"]));
        lblAviso.Text = Fecha(fila["FechaAvisoResultado"]);
        lblInforme.Text = Server.HtmlEncode(fila["EstadoInforme"] + " · Emisión " + Fecha(fila["FechaInforme"])
            + " · Aviso " + Fecha(fila["FechaAvisoInforme"]));
        lblCliente.Text = Fecha(fila["FechaAvisoCliente"]);
        bool emitido = !fila.IsNull("Informe");
        bool confirmado = (bool)fila["Confirmada"];
        bool? requiere = ComunicacionResolucionSriService.RequiereInforme(fila.Field<decimal?>("Solicitado"),
            fila.Field<decimal?>("Capital"), fila.Field<decimal?>("NetoConfirmado"));
        lblConfirmacion.Visible = !confirmado;
        pnlDatos.Visible = gestionar && !emitido;
        pnlImportesAnterior.Visible = (bool)fila["FlujoAnterior"];
        pnlEmitir.Visible = gestionar && confirmado && !emitido && requiere == true &&
            !fila.IsNull("FechaEmision") && !fila.IsNull("Capital") && !fila.IsNull("NetoConfirmado");
        btnAvisar.Visible = gestionar && confirmado &&
            (fila.IsNull("FechaAvisoResultado") || (emitido && fila.IsNull("FechaAvisoInforme")));
        btnCliente.Visible = confirmado && fila.Field<int?>("VendedorId") == usuario && fila.IsNull("FechaAvisoCliente")
            && !fila.IsNull("FechaAvisoResultado") && (requiere == false || !fila.IsNull("FechaAvisoInforme"));
        pnlInforme.Visible = emitido;
        litInforme.Text = emitido ? Convert.ToString(fila["Informe"]) : "";
        if (cargarCampos)
        {
            txtEmision.Text = fila.IsNull("FechaEmision") ? "" : ((DateTime)fila["FechaEmision"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtCompensacion.Text = fila.IsNull("CompensacionConfirmada") ? "" : ((decimal)fila["CompensacionConfirmada"]).ToString("F2", CultureInfo.InvariantCulture);
            txtNeto.Text = fila.IsNull("NetoConfirmado") ? "" : ((decimal)fila["NetoConfirmado"]).ToString("F2", CultureInfo.InvariantCulture);
        }
    }

    protected void Buscar(object sender, EventArgs e) { Pagina = 0; Mostrar(); }
    protected void Anterior(object sender, EventArgs e) { Pagina = Math.Max(0, Pagina - 1); Mostrar(); }
    protected void Siguiente(object sender, EventArgs e) { Pagina++; Mostrar(); }

    protected void Registrar(object sender, CommandEventArgs e)
    {
        if (!venta.HasValue || numero.Length == 0) return;
        string accion = e.CommandName;
        try
        {
            var fila = ComunicacionResolucionSriService.Cargar(usuario, gestionar, venta.Value, numero, false);
            bool datos = accion == "datos";
            bool anterior = datos && (bool)fila["FlujoAnterior"];
            ComunicacionResolucionSriService.Gestionar(venta.Value, numero, usuario, accion,
                datos ? ComunicacionResolucionSriService.LeerFechaEmision(txtEmision.Text) : null,
                anterior ? LeerMonto(txtCompensacion.Text) : null, anterior ? LeerMonto(txtNeto.Text) : null,
                accion == "informe" ? txtMotivos.Text : null);
            lblMensaje.Text = "Seguimiento actualizado. Consulte el estado de los avisos.";
            Mostrar();
        }
        catch (InvalidOperationException ex) { lblMensaje.Text = Server.HtmlEncode(ex.Message); Mostrar(false); }
        catch (SqlException) { lblMensaje.Text = "No se pudo completar la operación. Consulte el estado y vuelva a intentar."; Mostrar(false); }
    }

    protected void Descargar(object sender, EventArgs e)
    {
        if (!venta.HasValue || numero.Length == 0) return;
        try
        {
            var fila = ComunicacionResolucionSriService.Cargar(usuario, gestionar, venta.Value, numero, false);
            if (fila.IsNull("Informe")) return;
            Response.Clear();
            Response.ContentType = "text/plain";
            Response.ContentEncoding = System.Text.Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment; filename=Informe-resolucion-SRI.txt");
            Response.Write(fila["Informe"]);
            Response.End();
        }
        catch (InvalidOperationException ex) { lblMensaje.Text = Server.HtmlEncode(ex.Message); }
    }

    private static decimal? LeerMonto(string texto)
    {
        return string.IsNullOrWhiteSpace(texto) ? (decimal?)null : ResolucionDefinitivaService.LeerMontoResolucion(texto);
    }

    protected string DetalleUrl(object id, object referencia)
    {
        return "ComunicacionesResolucionesSri.aspx?venta=" + id + "&numero=" + Server.UrlEncode(Convert.ToString(referencia));
    }

    protected static string Fecha(object valor)
    {
        return valor is DateTime ? ((DateTime)valor).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "—";
    }

    private static string Monto(object valor)
    {
        return valor is decimal ? "USD " + ((decimal)valor).ToString("N2", CultureInfo.GetCultureInfo("es-EC")) : "por confirmar";
    }
</script>

<asp:Content ID="Cabecera" ContentPlaceHolderID="head" runat="server">
    <style>
        .sri-comunicaciones { max-width: 1100px; margin: 30px auto; padding: 0 16px; }
        .sri-comunicaciones .acciones { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; margin: 12px 0; }
        .sri-comunicaciones .tabla { overflow-x: auto; }
        .sri-comunicaciones table { width: 100%; margin-bottom: 0; }
        .sri-comunicaciones dt { margin-top: 8px; }
        .sri-comunicaciones pre { white-space: pre-wrap; overflow-wrap: anywhere; }
        .sri-comunicaciones textarea { width: 100%; }
    </style>
</asp:Content>
<asp:Content ID="Cuerpo" ContentPlaceHolderID="MainContent" runat="server">
    <section class="sri-comunicaciones">
        <h1>Comunicaciones de resoluciones SRI</h1>
        <div role="status"><asp:Label ID="lblMensaje" runat="server" /></div>
        <asp:Panel ID="pnlLista" runat="server" Visible="false">
            <div class="acciones">
                <asp:Label runat="server" AssociatedControlID="txtBuscar" Text="Empresa, resolución o trámite" />
                <asp:TextBox ID="txtBuscar" runat="server" MaxLength="150" />
                <asp:Button ID="btnBuscar" runat="server" CssClass="btn btn-primary" Text="Buscar" OnClick="Buscar" />
                <a href="ComunicacionesResolucionesSri.aspx">Todas las ventas</a>
            </div>
            <div class="tabla">
                <asp:GridView ID="tabla" runat="server" CssClass="table table-striped" AutoGenerateColumns="false" EmptyDataText="No hay resoluciones para esta consulta.">
                    <Columns>
                        <asp:BoundField DataField="Cliente" HeaderText="Empresa" />
                        <asp:TemplateField HeaderText="Resolución"><ItemTemplate>
                            <asp:HyperLink runat="server" NavigateUrl='<%# DetalleUrl(Eval("VentaId"), Eval("Numero")) %>'><%#: Eval("Numero") %></asp:HyperLink>
                        </ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="Vendedor" HeaderText="Vendedor" NullDisplayText="Sin asignar" />
                        <asp:BoundField DataField="Vence" HeaderText="Vence" DataFormatString="{0:dd/MM/yyyy}" />
                        <asp:BoundField DataField="EstadoPlazo" HeaderText="Plazo" />
                        <asp:BoundField DataField="FechaAvisoResultado" HeaderText="Aviso de resultado" DataFormatString="{0:dd/MM/yyyy}" NullDisplayText="Pendiente" />
                        <asp:BoundField DataField="EstadoInforme" HeaderText="Informe" />
                    </Columns>
                </asp:GridView>
            </div>
            <div class="acciones">
                <asp:Button ID="btnAnterior" runat="server" CssClass="btn btn-default" Text="Anterior" OnClick="Anterior" />
                <asp:Label ID="lblPagina" runat="server" />
                <asp:Button ID="btnSiguiente" runat="server" CssClass="btn btn-default" Text="Siguiente" OnClick="Siguiente" />
            </div>
        </asp:Panel>
        <asp:Panel ID="pnlDetalle" runat="server" Visible="false">
            <a href="ComunicacionesResolucionesSri.aspx">Volver a resoluciones</a>
            <h2><asp:Label ID="lblResolucion" runat="server" /></h2>
            <p><asp:Label ID="lblEmpresa" runat="server" /></p>
            <p><asp:Label ID="lblImportes" runat="server" /></p>
            <p><asp:Label ID="lblConfirmacion" runat="server" Text="La resolución está pendiente de validación en el trámite de origen." /></p>
            <dl>
                <dt>Vendedor asignado</dt><dd><asp:Label ID="lblVendedor" runat="server" /></dd>
                <dt>Plazo</dt><dd><asp:Label ID="lblPlazo" runat="server" /></dd>
                <dt>Aviso de resultado</dt><dd><asp:Label ID="lblAviso" runat="server" /></dd>
                <dt>Informe de diferencias</dt><dd><asp:Label ID="lblInforme" runat="server" /></dd>
                <dt>Comunicación al cliente</dt><dd><asp:Label ID="lblCliente" runat="server" /></dd>
            </dl>
            <asp:Panel ID="pnlDatos" runat="server">
                <div class="acciones">
                    <asp:Label runat="server" AssociatedControlID="txtEmision" Text="Fecha de emisión según la resolución" />
                    <asp:TextBox ID="txtEmision" runat="server" TextMode="Date" />
                </div>
                <asp:Panel ID="pnlImportesAnterior" runat="server" CssClass="acciones">
                    <asp:Label runat="server" AssociatedControlID="txtCompensacion" Text="Compensación SRI" />
                    <asp:TextBox ID="txtCompensacion" runat="server" MaxLength="24" />
                    <asp:Label runat="server" AssociatedControlID="txtNeto" Text="Neto a devolver" />
                    <asp:TextBox ID="txtNeto" runat="server" MaxLength="24" />
                </asp:Panel>
                <asp:Button runat="server" CssClass="btn btn-default" Text="Guardar datos de la resolución" CommandName="datos" OnCommand="Registrar" />
            </asp:Panel>
            <asp:Panel ID="pnlEmitir" runat="server">
                <asp:Label runat="server" AssociatedControlID="txtMotivos" Text="Detalle de las diferencias y motivos según la resolución" />
                <asp:TextBox ID="txtMotivos" runat="server" TextMode="MultiLine" Rows="5" />
                <asp:Button runat="server" CssClass="btn btn-primary" Text="Emitir informe y avisar al vendedor" CommandName="informe" OnCommand="Registrar" />
            </asp:Panel>
            <div class="acciones">
                <asp:Button ID="btnAvisar" runat="server" CssClass="btn btn-default" Text="Enviar avisos pendientes" CommandName="aviso" OnCommand="Registrar" />
                <asp:Button ID="btnCliente" runat="server" CssClass="btn btn-primary" Text="Registrar comunicación al cliente" CommandName="cliente" OnCommand="Registrar" />
            </div>
            <asp:Panel ID="pnlInforme" runat="server">
                <pre><asp:Literal ID="litInforme" runat="server" Mode="Encode" /></pre>
                <asp:Button runat="server" CssClass="btn btn-default" Text="Descargar informe" OnClick="Descargar" />
            </asp:Panel>
        </asp:Panel>
    </section>
</asp:Content>
