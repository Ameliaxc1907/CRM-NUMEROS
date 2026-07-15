using AspxMvc.Clases;
using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class Recordatorios : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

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
                lblAutoWarning.Visible = !_dataAccess.EsquemaRecordatoriosAutomaticosDisponible();
                lblAutoWarning.Text = _dataAccess.ObtenerMensajeEsquemaRecordatoriosAutomaticos();
                int idCli = LeerEntero(Request.QueryString["idCli"]);
                if (idCli > 0)
                {
                    hfClienteId.Value = idCli.ToString();
                    txtCliente.Text = _dataAccess.ObtenerNombreClienteCobranza(idCli);
                }
                CargarResponsables();
                CargarDocumentos();
                CargarRecordatorios();
                CargarConfiguracionAutomatica();
                CargarPlantillas();
            }

            ConfigurarAutocompleteClientes();
        }

        private void CargarResponsables()
        {
            ddlResponsable.DataSource = _dataAccess.ObtenerResponsablesCobranza();
            ddlResponsable.DataTextField = "usu_nombre";
            ddlResponsable.DataValueField = "usu_secuencial";
            ddlResponsable.DataBind();
            ddlResponsable.Items.Insert(0, new ListItem("Usuario actual", "0"));
        }

        private void CargarDocumentos()
        {
            ddlDocumento.DataSource = _dataAccess.ObtenerDocumentosSelector(ResolverClienteSeleccionado());
            ddlDocumento.DataTextField = "NumeroDocumento";
            ddlDocumento.DataValueField = "IdDocumentoCartera";
            ddlDocumento.DataBind();
            ddlDocumento.Items.Insert(0, new ListItem("Sin documento especifico", "0"));
        }

        private void CargarRecordatorios()
        {
            DataTable data = _dataAccess.ObtenerRecordatorios(ResolverClienteSeleccionado(), 0, string.Empty);
            DataTable manuales = FiltrarPorTipo(data, false);
            DataTable automaticos = FiltrarPorTipo(data, true);
            gvRecordatorios.DataSource = manuales;
            gvRecordatorios.DataBind();
            gvRecordatoriosAutomaticos.DataSource = automaticos;
            gvRecordatoriosAutomaticos.DataBind();

            DataTable alertasCriticas = _dataAccess.ObtenerAlertasCriticas(0);
            lblResumenAutomatico.Text = "Alertas automaticas pendientes: " + automaticos.Rows.Count + " | Criticas/altas: " + alertasCriticas.Rows.Count;
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            ReiniciarPaginacion();
            CargarDocumentos();
            CargarRecordatorios();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar recordatorios.");
                return;
            }

            try
            {
                DateTime fecha;
                if (!DateTime.TryParse(txtFechaRecordatorio.Text, out fecha))
                {
                    MostrarMensaje("Ingrese una fecha valida para el recordatorio.");
                    return;
                }

                int idUsuario = LeerEntero(ddlResponsable.SelectedValue);
                if (idUsuario == 0)
                    idUsuario = LeerEntero(Session["userId"]);

                _dataAccess.GuardarRecordatorio(new CobranzaRecordatorioInput
                {
                    IdDocumentoCartera = LeerEntero(ddlDocumento.SelectedValue),
                    IdCliente = ResolverClienteSeleccionado(),
                    FechaRecordatorio = fecha,
                    Asunto = txtAsunto.Text.Trim(),
                    Descripcion = txtDescripcion.Text.Trim(),
                    Estado = "PENDIENTE",
                    UsuarioAsignado = idUsuario,
                    UsuarioRegistro = LeerEntero(Session["userId"])
                });

                txtFechaRecordatorio.Text = string.Empty;
                txtAsunto.Text = string.Empty;
                txtDescripcion.Text = string.Empty;
                ReiniciarPaginacion();
                CargarRecordatorios();
                MostrarMensaje("El recordatorio se guardo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void gvRecordatorios_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Completar")
                return;

            int index = Convert.ToInt32(e.CommandArgument);
            if (index < 0 || index >= gvRecordatorios.DataKeys.Count)
                return;

            int idRecordatorio = LeerEntero(gvRecordatorios.DataKeys[index].Value);
            _dataAccess.ActualizarEstadoRecordatorio(idRecordatorio, "COMPLETADO", LeerEntero(Session["userId"]));
            ReiniciarPaginacion();
            CargarRecordatorios();
            MostrarMensaje("El recordatorio se marco como completado.");
        }

        protected void gvRecordatoriosAutomaticos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "CompletarAutomatico")
                return;

            int index = Convert.ToInt32(e.CommandArgument);
            if (index < 0 || index >= gvRecordatoriosAutomaticos.DataKeys.Count)
                return;

            int idRecordatorio = LeerEntero(gvRecordatoriosAutomaticos.DataKeys[index].Value);
            _dataAccess.ActualizarEstadoRecordatorio(idRecordatorio, "COMPLETADO", LeerEntero(Session["userId"]));
            ReiniciarPaginacion();
            CargarRecordatorios();
            MostrarMensaje("La alerta automatica se marco como completada.");
        }

        protected void btnActualizarAlertas_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para actualizar alertas automaticas.");
                return;
            }

            if (!_dataAccess.EsquemaRecordatoriosAutomaticosDisponible())
            {
                MostrarMensaje(_dataAccess.ObtenerMensajeEsquemaRecordatoriosAutomaticos());
                return;
            }

            int generados = _dataAccess.GenerarRecordatoriosAutomaticos(LeerEntero(Session["userId"]));
            ReiniciarPaginacion();
            CargarRecordatorios();
            MostrarMensaje("Alertas automaticas actualizadas. Nuevas alertas generadas: " + generados + ".");
        }

        protected void gvRecordatorios_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvRecordatorios.PageIndex = e.NewPageIndex;
            CargarRecordatorios();
        }

        protected void gvRecordatoriosAutomaticos_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvRecordatoriosAutomaticos.PageIndex = e.NewPageIndex;
            CargarRecordatorios();
        }

        private void ReiniciarPaginacion()
        {
            gvRecordatorios.PageIndex = 0;
            gvRecordatoriosAutomaticos.PageIndex = 0;
        }

        protected void ddlReglaConfiguracion_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarReglaSeleccionada();
        }

        protected void ddlPlantilla_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarPlantillaSeleccionada();
        }

        protected void btnGuardarConfiguracion_Click(object sender, EventArgs e)
        {
            try
            {
                int diasReferencia;
                if (!int.TryParse(txtDiasReferencia.Text, out diasReferencia) || diasReferencia < 0)
                {
                    MostrarMensaje("Ingrese una cantidad valida de dias de referencia.");
                    return;
                }

                TimeSpan hora;
                TimeSpan? horaRecordatorio = TimeSpan.TryParse(txtHoraRecordatorioConfiguracion.Text, out hora) ? hora : (TimeSpan?)null;
                _dataAccess.GuardarConfiguracionRecordatorio(
                    ddlReglaConfiguracion.SelectedValue,
                    txtDescripcionRegla.Text,
                    diasReferencia,
                    horaRecordatorio,
                    ddlPrioridadRegla.SelectedValue,
                    chkReglaActiva.Checked,
                    LeerEntero(Session["userId"]));

                CargarConfiguracionAutomatica();
                MostrarMensaje("La regla automatica se actualizo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void btnGuardarPlantilla_Click(object sender, EventArgs e)
        {
            try
            {
                _dataAccess.GuardarPlantillaRecordatorio(
                    ddlPlantilla.SelectedValue,
                    txtAsuntoPlantilla.Text,
                    txtCuerpoPlantilla.Text,
                    true,
                    LeerEntero(Session["userId"]));

                CargarPlantillas();
                MostrarMensaje("La plantilla de recordatorio se actualizo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private void CargarConfiguracionAutomatica()
        {
            DataTable configuracion = _dataAccess.ObtenerConfiguracionRecordatorios();
            ddlReglaConfiguracion.DataSource = configuracion;
            ddlReglaConfiguracion.DataTextField = "Descripcion";
            ddlReglaConfiguracion.DataValueField = "CodigoRegla";
            ddlReglaConfiguracion.DataBind();
            CargarReglaSeleccionada(configuracion);
        }

        private void CargarReglaSeleccionada()
        {
            CargarReglaSeleccionada(_dataAccess.ObtenerConfiguracionRecordatorios());
        }

        private void CargarReglaSeleccionada(DataTable configuracion)
        {
            if (configuracion == null || ddlReglaConfiguracion.Items.Count == 0)
                return;

            DataRow regla = BuscarFila(configuracion, "CodigoRegla", ddlReglaConfiguracion.SelectedValue);
            if (regla == null)
                return;

            txtDescripcionRegla.Text = Convert.ToString(regla["Descripcion"]);
            txtDiasReferencia.Text = Convert.ToString(regla["DiasReferencia"]);
            txtHoraRecordatorioConfiguracion.Text = regla["HoraRecordatorio"] == DBNull.Value
                ? string.Empty
                : ((TimeSpan)regla["HoraRecordatorio"]).ToString(@"hh\:mm");
            SeleccionarValor(ddlPrioridadRegla, Convert.ToString(regla["Prioridad"]));
            chkReglaActiva.Checked = regla["Activo"] != DBNull.Value && Convert.ToBoolean(regla["Activo"]);
        }

        private void CargarPlantillas()
        {
            DataTable plantillas = _dataAccess.ObtenerPlantillasRecordatorio();
            ddlPlantilla.DataSource = plantillas;
            ddlPlantilla.DataTextField = "CodigoPlantilla";
            ddlPlantilla.DataValueField = "CodigoPlantilla";
            ddlPlantilla.DataBind();
            CargarPlantillaSeleccionada(plantillas);
        }

        private void CargarPlantillaSeleccionada()
        {
            CargarPlantillaSeleccionada(_dataAccess.ObtenerPlantillasRecordatorio());
        }

        private void CargarPlantillaSeleccionada(DataTable plantillas)
        {
            if (plantillas == null || ddlPlantilla.Items.Count == 0)
                return;

            DataRow plantilla = BuscarFila(plantillas, "CodigoPlantilla", ddlPlantilla.SelectedValue);
            if (plantilla == null)
                return;

            txtAsuntoPlantilla.Text = Convert.ToString(plantilla["Asunto"]);
            txtCuerpoPlantilla.Text = Convert.ToString(plantilla["Cuerpo"]);
        }

        private static DataRow BuscarFila(DataTable table, string columna, string valor)
        {
            foreach (DataRow row in table.Rows)
            {
                if (string.Equals(Convert.ToString(row[columna]), valor, StringComparison.OrdinalIgnoreCase))
                    return row;
            }

            return null;
        }

        private static void SeleccionarValor(DropDownList lista, string valor)
        {
            ListItem item = lista.Items.FindByValue(valor);
            if (item != null)
                lista.SelectedValue = item.Value;
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesRecordatorios";
            txtCliente.Attributes["autocomplete"] = "off";
            txtCliente.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtCliente.ClientID + "','" + hfClienteId.ClientID + "','dlClientesRecordatorios')";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesRecordatorios");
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
            hfClienteId.Value = idCliente > 0 ? idCliente.ToString() : string.Empty;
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

        private static DataTable FiltrarPorTipo(DataTable source, bool automatico)
        {
            if (source == null)
                return new DataTable();

            DataTable table = source.Clone();
            foreach (DataRow row in source.Rows)
            {
                bool esAutomatico = source.Columns.Contains("EsAutomatico")
                    && row["EsAutomatico"] != DBNull.Value
                    && Convert.ToBoolean(row["EsAutomatico"]);

                if (esAutomatico != automatico)
                    continue;

                table.ImportRow(row);
            }

            return table;
        }
    }
}
