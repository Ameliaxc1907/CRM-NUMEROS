using AspxMvc.Clases;
using System;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class PromesasPago : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        // Nuevos controles de interfaz unificada (declarados aquí para no modificar el designer)
        protected Label lblKpiPromesasVigentes;
        protected Panel pnlKpiPorVencer;
        protected LinkButton lnkKpiPorVencer;
        protected Label lblKpiPromesasPorVencer;
        protected Label lblKpiPromesasVencidas;
        protected Label lblKpiAcuerdosActivos;
        protected Label lblKpiCompromisosCumplidos;
        protected HiddenField hfFiltroPorVencer;
        protected Label lblTituloFormulario;
        protected HiddenField hfTipoFormulario;
        protected LinkButton lnkTipoPromesa;
        protected LinkButton lnkTipoAcuerdo;
        protected Panel pnlCamposPromesa;
        protected Panel pnlCamposAcuerdo;
        protected TextBox txtMontoTotalAcuerdo;
        protected TextBox txtMontoInicialAcuerdo;
        protected TextBox txtNumeroCuotas;
        protected TextBox txtFechaInicioAcuerdo;
        protected Button btnGuardarAcuerdo;
        protected HiddenField hfVistaCompromisos;
        protected LinkButton lnkVistaTodas;
        protected LinkButton lnkVistaPromesas;
        protected LinkButton lnkVistaAcuerdos;
        protected Label lblConteoRegistros;
        protected DropDownList ddlFiltroEstado;
        protected TextBox txtFiltroDesde;
        protected TextBox txtFiltroHasta;
        protected Button btnFiltrarCompromisos;
        protected Button btnLimpiarFiltros;
        protected Panel pnlVistaTodas;
        protected GridView gvCompromisosTodos;
        protected Panel pnlVistaPromesas;
        protected Panel pnlVistaAcuerdos;
        protected GridView gvAcuerdos;
        protected Panel pnlDetalleAcuerdo;
        protected Label lblCuotasTitulo;
        protected Button btnCerrarDetalleAcuerdo;
        protected Label lblDetAcuerdoCliente;
        protected Label lblDetAcuerdoMonto;
        protected Label lblDetAcuerdoCondicion;
        protected Label lblDetAcuerdoEstado;
        protected GridView gvCuotas;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                lblSchemaWarning.Visible = !_dataAccess.EsquemaCobranzaDisponible();
                lblSchemaWarning.Text = _dataAccess.ObtenerMensajeEsquema();

                int idCli = LeerEntero(Request.QueryString["idCli"]);
                if (idCli > 0)
                {
                    hfClienteId.Value = idCli.ToString(CultureInfo.InvariantCulture);
                    txtCliente.Text = _dataAccess.ObtenerNombreClienteCobranza(idCli);
                }

                string fechaHoy = DateTime.Today.ToString("yyyy-MM-dd");
                txtFechaPromesa.Text = fechaHoy;
                txtFechaInicioAcuerdo.Text = fechaHoy;

                string vistaInicial = (Request.QueryString["vista"] ?? string.Empty).Trim().ToUpperInvariant();
                if (vistaInicial == "ACUERDOS")
                {
                    EstablecerTipoFormulario("ACUERDO");
                    EstablecerVista("ACUERDOS");
                }
                else if (vistaInicial == "PROMESAS")
                {
                    EstablecerTipoFormulario("PROMESA");
                    EstablecerVista("PROMESAS");
                }
                else
                {
                    EstablecerTipoFormulario("PROMESA");
                    EstablecerVista("TODAS");
                }

                CargarDocumentos();
                CargarCompromisos();
            }

            ConfigurarAutocompleteClientes();
        }

        protected void lnkTipoCompromiso_Click(object sender, EventArgs e)
        {
            LinkButton boton = sender as LinkButton;
            string tipo = boton != null ? (boton.CommandArgument ?? string.Empty).Trim().ToUpperInvariant() : "PROMESA";
            EstablecerTipoFormulario(tipo == "ACUERDO" ? "ACUERDO" : "PROMESA");
        }

        protected void lnkVistaCompromisos_Click(object sender, EventArgs e)
        {
            hfFiltroPorVencer.Value = string.Empty;
            LinkButton boton = sender as LinkButton;
            string vista = boton != null ? (boton.CommandArgument ?? string.Empty).Trim().ToUpperInvariant() : "TODAS";
            EstablecerVista(vista);
            CargarCompromisos();
        }

        protected void lnkKpiPorVencer_Click(object sender, EventArgs e)
        {
            bool activar = hfFiltroPorVencer.Value != "1";
            hfFiltroPorVencer.Value = activar ? "1" : string.Empty;
            if (activar && string.Equals(hfVistaCompromisos.Value, "ACUERDOS", StringComparison.OrdinalIgnoreCase))
                EstablecerVista("PROMESAS");
            CargarCompromisos();
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            pnlDetalleAcuerdo.Visible = false;
            CargarDocumentos();
            CargarCompromisos();
        }

        protected void btnFiltrarCompromisos_Click(object sender, EventArgs e)
        {
            CargarCompromisos();
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            hfFiltroPorVencer.Value = string.Empty;
            ddlFiltroEstado.SelectedIndex = 0;
            txtFiltroDesde.Text = string.Empty;
            txtFiltroHasta.Text = string.Empty;
            CargarCompromisos();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar promesas de pago.");
                return;
            }

            try
            {
                DateTime fechaPromesa;
                if (!DateTime.TryParse(txtFechaPromesa.Text, out fechaPromesa))
                {
                    MostrarMensaje("Ingrese una fecha valida para la promesa.");
                    return;
                }

                decimal monto;
                decimal.TryParse(txtMonto.Text, out monto);

                _dataAccess.GuardarPromesa(new CobranzaPromesaInput
                {
                    IdPromesaAnterior = LeerEntero(hfPromesaAnteriorId.Value),
                    IdDocumentoCartera = LeerEntero(ddlDocumento.SelectedValue),
                    IdCliente = ResolverClienteSeleccionado(),
                    FechaPromesa = fechaPromesa,
                    MontoPrometido = monto,
                    Estado = ddlEstado.SelectedValue,
                    Observacion = txtObservacion.Text.Trim(),
                    UsuarioRegistro = LeerEntero(Session["userId"])
                });

                txtMonto.Text = string.Empty;
                txtObservacion.Text = string.Empty;
                ddlEstado.SelectedValue = "VIGENTE";
                hfPromesaAnteriorId.Value = string.Empty;
                btnCancelarReprogramacion.Visible = false;
                btnGuardar.Text = "Guardar promesa";
                CargarCompromisos();
                MostrarMensaje("La promesa se guardo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void btnGuardarAcuerdo_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar acuerdos de pago.");
                return;
            }

            try
            {
                DateTime fechaInicio;
                if (!DateTime.TryParse(txtFechaInicioAcuerdo.Text, out fechaInicio))
                {
                    MostrarMensaje("Ingrese una fecha de inicio valida.");
                    return;
                }

                decimal montoTotal;
                decimal montoInicial;
                int numeroCuotas;
                decimal.TryParse(txtMontoTotalAcuerdo.Text, out montoTotal);
                decimal.TryParse(txtMontoInicialAcuerdo.Text, out montoInicial);
                int.TryParse(txtNumeroCuotas.Text, out numeroCuotas);

                _dataAccess.GuardarAcuerdo(new CobranzaAcuerdoInput
                {
                    IdDocumentoCartera = LeerEntero(ddlDocumento.SelectedValue),
                    IdCliente = ResolverClienteSeleccionado(),
                    MontoTotal = montoTotal,
                    MontoInicial = montoInicial,
                    NumeroCuotas = numeroCuotas,
                    FechaInicio = fechaInicio,
                    Estado = "ACTIVO",
                    Observacion = txtObservacion.Text.Trim(),
                    UsuarioRegistro = LeerEntero(Session["userId"])
                });

                txtMontoTotalAcuerdo.Text = string.Empty;
                txtMontoInicialAcuerdo.Text = string.Empty;
                txtNumeroCuotas.Text = "3";
                txtObservacion.Text = string.Empty;
                CargarCompromisos();
                MostrarMensaje("El acuerdo de pago se guardo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void gvCompromisosTodos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int idOrigen = LeerEntero(e.CommandArgument);
            if (idOrigen <= 0)
                return;

            switch (e.CommandName)
            {
                case "PromesaCumplida":
                    ActualizarPromesaDesdeLista(idOrigen, "CUMPLIDA");
                    break;
                case "PromesaIncumplida":
                    ActualizarPromesaDesdeLista(idOrigen, "INCUMPLIDA");
                    break;
                case "PromesaReprogramar":
                    IniciarReprogramacionPromesa(idOrigen);
                    break;
                case "AcuerdoVerCuotas":
                    MostrarDetalleAcuerdo(idOrigen);
                    break;
            }
        }

        protected void gvPromesas_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Cumplida" && e.CommandName != "Incumplida" && e.CommandName != "Reprogramar")
                return;

            int index;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out index) || index < 0 || index >= gvPromesas.DataKeys.Count)
                return;

            int idPromesa = LeerEntero(gvPromesas.DataKeys[index].Value);
            if (idPromesa <= 0)
                return;

            if (e.CommandName == "Reprogramar")
            {
                IniciarReprogramacionPromesa(idPromesa);
                return;
            }

            string estado = e.CommandName == "Cumplida" ? "CUMPLIDA" : "INCUMPLIDA";
            ActualizarPromesaDesdeLista(idPromesa, estado);
        }

        protected void gvAcuerdos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "VerCuotas")
                return;

            int index;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out index) || index < 0 || index >= gvAcuerdos.DataKeys.Count)
                return;

            int idAcuerdo = LeerEntero(gvAcuerdos.DataKeys[index].Value);
            if (idAcuerdo > 0)
                MostrarDetalleAcuerdo(idAcuerdo);
        }

        protected void btnCerrarDetalleAcuerdo_Click(object sender, EventArgs e)
        {
            pnlDetalleAcuerdo.Visible = false;
        }

        protected void btnCancelarReprogramacion_Click(object sender, EventArgs e)
        {
            hfPromesaAnteriorId.Value = string.Empty;
            btnCancelarReprogramacion.Visible = false;
            btnGuardar.Text = "Guardar promesa";
            txtMonto.Text = string.Empty;
            txtObservacion.Text = string.Empty;
        }

        private void ActualizarPromesaDesdeLista(int idPromesa, string estado)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para actualizar promesas.");
                return;
            }

            DataTable data = _dataAccess.ObtenerPromesas(ResolverClienteSeleccionado(), 0, string.Empty, idPromesa);
            if (data.Rows.Count == 0)
            {
                CargarCompromisos();
                MostrarMensaje("La promesa seleccionada ya no está disponible.");
                return;
            }

            _dataAccess.ActualizarEstadoPromesa(idPromesa, estado, estado == "INCUMPLIDA" ? "Marcada desde bandeja de promesas." : null, LeerEntero(Session["userId"]));
            CargarCompromisos();
            MostrarMensaje("La promesa se actualizo a " + estado + ".");
        }

        private void IniciarReprogramacionPromesa(int idPromesa)
        {
            DataTable data = _dataAccess.ObtenerPromesas(ResolverClienteSeleccionado(), 0, string.Empty, idPromesa);
            if (data.Rows.Count == 0)
            {
                CargarCompromisos();
                MostrarMensaje("La promesa seleccionada ya no está disponible.");
                return;
            }

            DataRow promesa = data.Rows[0];
            EstablecerTipoFormulario("PROMESA");

            int idCliPromesa = LeerEntero(promesa["IdCliente"]);
            if (idCliPromesa > 0 && ResolverClienteSeleccionado() <= 0)
            {
                hfClienteId.Value = idCliPromesa.ToString(CultureInfo.InvariantCulture);
                txtCliente.Text = Convert.ToString(promesa["Cliente"]);
                CargarDocumentos();
            }

            hfPromesaAnteriorId.Value = idPromesa.ToString(CultureInfo.InvariantCulture);
            if (promesa["IdDocumentoCartera"] != DBNull.Value && ddlDocumento.Items.FindByValue(Convert.ToString(promesa["IdDocumentoCartera"])) != null)
                ddlDocumento.SelectedValue = Convert.ToString(promesa["IdDocumentoCartera"]);

            txtFechaPromesa.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
            txtMonto.Text = Convert.ToDecimal(promesa["MontoPrometido"]).ToString("0.00", CultureInfo.InvariantCulture);
            txtObservacion.Text = "Reprogramacion de promesa #" + idPromesa + ". ";
            ddlEstado.SelectedValue = "VIGENTE";
            btnGuardar.Text = "Guardar reprogramacion";
            btnCancelarReprogramacion.Visible = true;
            MostrarMensaje("Edite la fecha, monto u observacion y guarde la reprogramacion.");
        }

        private void MostrarDetalleAcuerdo(int idAcuerdo)
        {
            DataTable acuerdos = _dataAccess.ObtenerAcuerdos(ResolverClienteSeleccionado(), 0, string.Empty);
            DataRow acuerdo = null;
            foreach (DataRow row in acuerdos.Rows)
            {
                if (LeerEntero(row["IdAcuerdo"]) == idAcuerdo)
                {
                    acuerdo = row;
                    break;
                }
            }

            if (acuerdo == null)
            {
                MostrarMensaje("No se encontró el acuerdo seleccionado.");
                return;
            }

            lblCuotasTitulo.Text = "Cuotas del acuerdo #" + idAcuerdo;
            lblDetAcuerdoCliente.Text = Convert.ToString(acuerdo["Cliente"]);
            string doc = Convert.ToString(acuerdo["NumeroDocumento"]);
            lblDetAcuerdoMonto.Text = (string.IsNullOrWhiteSpace(doc) ? "Sin documento" : doc)
                + " · $ " + Convert.ToDecimal(acuerdo["MontoTotal"]).ToString("N2");
            lblDetAcuerdoCondicion.Text = "Inicial: $ " + Convert.ToDecimal(acuerdo["MontoInicial"]).ToString("N2")
                + " · " + Convert.ToString(acuerdo["NumeroCuotas"]) + " cuota(s)";
            string obs = Convert.ToString(acuerdo["Observacion"]);
            lblDetAcuerdoEstado.Text = Convert.ToString(acuerdo["Estado"])
                + (string.IsNullOrWhiteSpace(obs) ? string.Empty : " · " + obs);

            gvCuotas.DataSource = _dataAccess.ObtenerCuotasAcuerdo(idAcuerdo);
            gvCuotas.DataBind();
            pnlDetalleAcuerdo.Visible = true;
        }

        private void EstablecerTipoFormulario(string tipo)
        {
            bool esAcuerdo = string.Equals(tipo, "ACUERDO", StringComparison.OrdinalIgnoreCase);
            hfTipoFormulario.Value = esAcuerdo ? "ACUERDO" : "PROMESA";
            pnlCamposPromesa.Visible = !esAcuerdo;
            pnlCamposAcuerdo.Visible = esAcuerdo;
            btnGuardar.Visible = !esAcuerdo;
            btnGuardarAcuerdo.Visible = esAcuerdo;
            if (esAcuerdo)
                btnCancelarReprogramacion.Visible = false;

            lnkTipoPromesa.CssClass = esAcuerdo ? "comp-type-btn" : "comp-type-btn is-active";
            lnkTipoAcuerdo.CssClass = esAcuerdo ? "comp-type-btn is-active" : "comp-type-btn";
            lblTituloFormulario.Text = esAcuerdo ? "Nuevo acuerdo de pago" : "Nueva promesa de pago";
        }

        private void EstablecerVista(string vista)
        {
            string vistaNormalizada = string.IsNullOrWhiteSpace(vista) ? "TODAS" : vista.Trim().ToUpperInvariant();
            if (vistaNormalizada != "PROMESAS" && vistaNormalizada != "ACUERDOS")
                vistaNormalizada = "TODAS";

            hfVistaCompromisos.Value = vistaNormalizada;
            pnlVistaTodas.Visible = vistaNormalizada == "TODAS";
            pnlVistaPromesas.Visible = vistaNormalizada == "PROMESAS";
            pnlVistaAcuerdos.Visible = vistaNormalizada == "ACUERDOS";

            lnkVistaTodas.CssClass = vistaNormalizada == "TODAS" ? "comp-tab is-active" : "comp-tab";
            lnkVistaPromesas.CssClass = vistaNormalizada == "PROMESAS" ? "comp-tab is-active" : "comp-tab";
            lnkVistaAcuerdos.CssClass = vistaNormalizada == "ACUERDOS" ? "comp-tab is-active" : "comp-tab";
        }

        private void CargarDocumentos()
        {
            int idCliente = ResolverClienteSeleccionado();
            ddlDocumento.Items.Clear();
            if (idCliente <= 0)
            {
                ddlDocumento.Items.Add(new ListItem("Seleccione primero un cliente", "0"));
                ddlDocumento.Enabled = false;
                return;
            }

            ddlDocumento.DataSource = _dataAccess.ObtenerDocumentosSelector(idCliente);
            ddlDocumento.DataTextField = "Descripcion";
            ddlDocumento.DataValueField = "IdDocumentoCartera";
            ddlDocumento.DataBind();
            ddlDocumento.Enabled = true;
            ddlDocumento.Items.Insert(0, new ListItem("Sin documento especifico", "0"));

            int idDoc = LeerEntero(Request.QueryString["idDoc"]);
            if (idDoc > 0 && ddlDocumento.Items.FindByValue(idDoc.ToString(CultureInfo.InvariantCulture)) != null)
                ddlDocumento.SelectedValue = idDoc.ToString(CultureInfo.InvariantCulture);
        }

        private void CargarCompromisos()
        {
            int idCliente = ResolverClienteSeleccionado();
            DataTable promesasBase = _dataAccess.ObtenerPromesas(idCliente, 0, string.Empty);
            DataTable acuerdosBase = _dataAccess.ObtenerAcuerdos(idCliente, 0, string.Empty);

            ActualizarIndicadores(promesasBase, acuerdosBase);

            string estadoFiltro = (ddlFiltroEstado.SelectedValue ?? string.Empty).Trim().ToUpperInvariant();
            DateTime fechaDesde;
            bool tieneDesde = DateTime.TryParse(txtFiltroDesde.Text, out fechaDesde);
            DateTime fechaHasta;
            bool tieneHasta = DateTime.TryParse(txtFiltroHasta.Text, out fechaHasta);

            DataTable promesasFiltradas = FiltrarTablaCompromisos(promesasBase, "FechaPromesa", estadoFiltro, tieneDesde ? (DateTime?)fechaDesde : null, tieneHasta ? (DateTime?)fechaHasta : null);
            DataTable acuerdosFiltrados = FiltrarTablaCompromisos(acuerdosBase, "FechaInicio", estadoFiltro, tieneDesde ? (DateTime?)fechaDesde : null, tieneHasta ? (DateTime?)fechaHasta : null);

            bool soloPorVencer = hfFiltroPorVencer != null && hfFiltroPorVencer.Value == "1";
            if (pnlKpiPorVencer != null)
                pnlKpiPorVencer.CssClass = soloPorVencer ? "comp-kpi kpi-soon comp-kpi-btn is-active" : "comp-kpi kpi-soon comp-kpi-btn";

            if (soloPorVencer)
            {
                DateTime hoyEcuador = ObtenerFechaLocalEcuador().Date;
                DataTable porVencer = promesasFiltradas.Clone();
                foreach (DataRow row in promesasFiltradas.Rows)
                {
                    if (EsPromesaPorVencer(row, hoyEcuador))
                        porVencer.ImportRow(row);
                }
                promesasFiltradas = porVencer;
                acuerdosFiltrados = acuerdosBase.Clone();
            }

            gvPromesas.DataSource = promesasFiltradas;
            gvPromesas.DataBind();

            gvAcuerdos.DataSource = acuerdosFiltrados;
            gvAcuerdos.DataBind();

            DataTable todos = ConstruirTablaUnificada(promesasFiltradas, acuerdosFiltrados);
            gvCompromisosTodos.DataSource = todos;
            gvCompromisosTodos.DataBind();

            string vista = hfVistaCompromisos.Value;
            int total = vista == "PROMESAS"
                ? promesasFiltradas.Rows.Count
                : (vista == "ACUERDOS" ? acuerdosFiltrados.Rows.Count : todos.Rows.Count);
            lblConteoRegistros.Text = total == 1 ? "1 registro" : total + " registros";
        }

        private void ActualizarIndicadores(DataTable promesas, DataTable acuerdos)
        {
            int promVigentes = 0;
            int promPorVencer = 0;
            int promVencidas = 0;
            int acuerdosActivos = 0;
            int cumplidos = 0;
            DateTime hoy = ObtenerFechaLocalEcuador().Date;

            foreach (DataRow row in promesas.Rows)
            {
                string estado = Convert.ToString(row["Estado"]).Trim().ToUpperInvariant();
                if (estado == "CUMPLIDA")
                {
                    cumplidos++;
                }
                else if (estado == "INCUMPLIDA")
                {
                    promVencidas++;
                }
                else if (estado == "VIGENTE" || estado == "PENDIENTE")
                {
                    DateTime fp;
                    if (DateTime.TryParse(Convert.ToString(row["FechaPromesa"]), out fp) && fp.Date < hoy)
                    {
                        promVencidas++;
                    }
                    else
                    {
                        promVigentes++;
                        if (EsPromesaPorVencer(row, hoy))
                            promPorVencer++;
                    }
                }
            }

            foreach (DataRow row in acuerdos.Rows)
            {
                string estado = Convert.ToString(row["Estado"]).Trim().ToUpperInvariant();
                if (estado == "CUMPLIDO")
                    cumplidos++;
                else if (estado == "ACTIVO" || estado == "INCUMPLIDO")
                    acuerdosActivos++;
            }

            lblKpiPromesasVigentes.Text = promVigentes.ToString(CultureInfo.InvariantCulture);
            if (lblKpiPromesasPorVencer != null)
                lblKpiPromesasPorVencer.Text = promPorVencer.ToString(CultureInfo.InvariantCulture);
            lblKpiPromesasVencidas.Text = promVencidas.ToString(CultureInfo.InvariantCulture);
            lblKpiAcuerdosActivos.Text = acuerdosActivos.ToString(CultureInfo.InvariantCulture);
            lblKpiCompromisosCumplidos.Text = cumplidos.ToString(CultureInfo.InvariantCulture);
        }

        private static bool EsPromesaPorVencer(DataRow row, DateTime hoyEcuador)
        {
            if (row == null)
                return false;

            string estado = Convert.ToString(row["Estado"]).Trim().ToUpperInvariant();
            if (estado != "VIGENTE" && estado != "PENDIENTE")
                return false;

            DateTime fechaPromesa;
            if (!DateTime.TryParse(Convert.ToString(row["FechaPromesa"]), out fechaPromesa))
                return false;

            DateTime fechaLimite = hoyEcuador.Date.AddDays(3);
            return fechaPromesa.Date >= hoyEcuador.Date && fechaPromesa.Date <= fechaLimite;
        }

        private static DateTime ObtenerFechaLocalEcuador()
        {
            try
            {
                TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            }
            catch
            {
                return DateTime.Now;
            }
        }

        private static DataTable FiltrarTablaCompromisos(DataTable origen, string columnaFecha, string estadoFiltro, DateTime? desde, DateTime? hasta)
        {
            DataTable filtrada = origen.Clone();
            foreach (DataRow row in origen.Rows)
            {
                if (!string.IsNullOrEmpty(estadoFiltro))
                {
                    string estadoFila = Convert.ToString(row["Estado"]).Trim().ToUpperInvariant();
                    if (estadoFila != estadoFiltro)
                        continue;
                }

                if (desde.HasValue || hasta.HasValue)
                {
                    DateTime fecha;
                    if (!DateTime.TryParse(Convert.ToString(row[columnaFecha]), out fecha))
                        continue;
                    if (desde.HasValue && fecha.Date < desde.Value.Date)
                        continue;
                    if (hasta.HasValue && fecha.Date > hasta.Value.Date)
                        continue;
                }

                filtrada.ImportRow(row);
            }
            return filtrada;
        }

        private static DataTable ConstruirTablaUnificada(DataTable promesas, DataTable acuerdos)
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("TipoCompromiso", typeof(string));
            tabla.Columns.Add("IdOrigen", typeof(int));
            tabla.Columns.Add("Cliente", typeof(string));
            tabla.Columns.Add("NumeroDocumento", typeof(string));
            tabla.Columns.Add("Monto", typeof(decimal));
            tabla.Columns.Add("DetalleMonto", typeof(string));
            tabla.Columns.Add("FechaCompromiso", typeof(DateTime));
            tabla.Columns.Add("Estado", typeof(string));
            tabla.Columns.Add("Observacion", typeof(string));

            foreach (DataRow row in promesas.Rows)
            {
                DataRow nueva = tabla.NewRow();
                nueva["TipoCompromiso"] = "PROMESA";
                nueva["IdOrigen"] = LeerEntero(row["IdPromesa"]);
                nueva["Cliente"] = Convert.ToString(row["Cliente"]);
                nueva["NumeroDocumento"] = Convert.ToString(row["NumeroDocumento"]);
                nueva["Monto"] = row["MontoPrometido"] == DBNull.Value ? 0m : Convert.ToDecimal(row["MontoPrometido"]);
                nueva["DetalleMonto"] = "Pago único";
                nueva["FechaCompromiso"] = row["FechaPromesa"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(row["FechaPromesa"]);
                nueva["Estado"] = Convert.ToString(row["Estado"]);
                nueva["Observacion"] = Convert.ToString(row["Observacion"]);
                tabla.Rows.Add(nueva);
            }

            foreach (DataRow row in acuerdos.Rows)
            {
                decimal inicial = row["MontoInicial"] == DBNull.Value ? 0m : Convert.ToDecimal(row["MontoInicial"]);
                int cuotas = row["NumeroCuotas"] == DBNull.Value ? 0 : Convert.ToInt32(row["NumeroCuotas"]);
                DataRow nueva = tabla.NewRow();
                nueva["TipoCompromiso"] = "ACUERDO";
                nueva["IdOrigen"] = LeerEntero(row["IdAcuerdo"]);
                nueva["Cliente"] = Convert.ToString(row["Cliente"]);
                nueva["NumeroDocumento"] = Convert.ToString(row["NumeroDocumento"]);
                nueva["Monto"] = row["MontoTotal"] == DBNull.Value ? 0m : Convert.ToDecimal(row["MontoTotal"]);
                nueva["DetalleMonto"] = cuotas + " cuota(s)" + (inicial > 0m ? " · Inicial $ " + inicial.ToString("N2") : string.Empty);
                nueva["FechaCompromiso"] = row["FechaInicio"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(row["FechaInicio"]);
                nueva["Estado"] = Convert.ToString(row["Estado"]);
                nueva["Observacion"] = Convert.ToString(row["Observacion"]);
                tabla.Rows.Add(nueva);
            }

            DataView view = tabla.DefaultView;
            view.Sort = "FechaCompromiso DESC, IdOrigen DESC";
            return view.ToTable();
        }

        protected static string ClaseEstadoCompromiso(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj).Trim().ToUpperInvariant();
            switch (estado)
            {
                case "CUMPLIDA":
                case "CUMPLIDO":
                case "PAGADA":
                    return "comp-state ok";
                case "INCUMPLIDA":
                case "INCUMPLIDO":
                    return "comp-state bad";
                case "VIGENTE":
                case "ACTIVO":
                case "PENDIENTE":
                    return "comp-state active";
                default:
                    return "comp-state muted";
            }
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesPromesas";
            txtCliente.Attributes["autocomplete"] = "off";
            txtCliente.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtCliente.ClientID + "','" + hfClienteId.ClientID + "','dlClientesPromesas')";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesPromesas");
        }

        private int ResolverClienteSeleccionado()
        {
            int idCliente = LeerEntero(hfClienteId.Value);
            if (idCliente > 0)
            {
                string nombreCliente = _dataAccess.ObtenerNombreClienteCobranza(idCliente);
                if (string.Equals(nombreCliente, txtCliente.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                    return idCliente;

                hfClienteId.Value = string.Empty;
            }

            idCliente = _dataAccess.ObtenerIdClienteCobranza(txtCliente.Text.Trim());
            hfClienteId.Value = idCliente > 0 ? idCliente.ToString(CultureInfo.InvariantCulture) : string.Empty;
            if (idCliente > 0)
                txtCliente.Text = _dataAccess.ObtenerNombreClienteCobranza(idCliente);

            return idCliente;
        }

        private string ConstruirDatalistClientes(string listId)
        {
            DataTable clientes = _dataAccess.ObtenerClientesCobranza();
            StringBuilder builder = new StringBuilder();
            builder.Append("<datalist id=\"").Append(listId).Append("\">");

            foreach (DataRow row in clientes.Rows)
            {
                builder.Append("<option value=\"")
                    .Append(HttpUtility.HtmlEncode(Convert.ToString(row["Cliente"])))
                    .Append("\" data-id=\"")
                    .Append(HttpUtility.HtmlAttributeEncode(Convert.ToString(row["IdCliente"])))
                    .Append("\"></option>");
            }

            builder.Append("</datalist>");
            return builder.ToString();
        }

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }
    }
}
