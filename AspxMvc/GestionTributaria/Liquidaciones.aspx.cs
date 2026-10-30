using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class Liquidaciones : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", true);
                return;
            }

            if (!AccesoAdministrador.Actual && !CobranzaAuthorization.PuedeGestionar(Session))
            {
                Response.Redirect("~/Principal.aspx", true);
                return;
            }

            txtBanco.Attributes["list"] = "dlBancosEcuador";

            if (!IsPostBack)
            {
                CargarGrillas();

                int idTramite;
                if (int.TryParse(Request.QueryString["idTramite"], out idTramite) && idTramite > 0)
                {
                    CargarDetalleLiquidacion(idTramite);
                }
            }

            ScriptManager.RegisterStartupScript(this, GetType(), "HideLoaderLoad", "if(typeof ocultarLoaderGlobal==='function') ocultarLoaderGlobal();", true);
        }

        private void MostrarMensaje(string mensaje, bool esExito)
        {
            pnlMensaje.Visible = true;
            divAlert.Attributes["class"] = esExito ? "nn-alert nn-alert-success" : "nn-alert nn-alert-error";
            litMensaje.Text = Server.HtmlEncode(mensaje);
        }

        private void LimpiarMensaje()
        {
            pnlMensaje.Visible = false;
            litMensaje.Text = string.Empty;
        }

        private void CargarGrillas()
        {
            try
            {
                string filtro = (txtFiltroTexto.Text ?? string.Empty).Trim();
                string servicio = ddlFiltroServicio.SelectedValue ?? string.Empty;
                string estado = ddlFiltroEstado.SelectedValue ?? "TODOS";

                DataTable dtPendientes = NotasNegociacionesService.ListarTramitesLiquidaciones(filtro, "PENDIENTES", servicio);
                gvLiquidaciones.DataSource = dtPendientes;
                gvLiquidaciones.DataBind();

                DataTable dtFinalizados = NotasNegociacionesService.ListarTramitesLiquidaciones(filtro, "FINALIZADOS", servicio);
                gvHistoricoFinalizados.DataSource = dtFinalizados;
                gvHistoricoFinalizados.DataBind();

                litCountFinalizados.Text = dtFinalizados.Rows.Count.ToString(CultureInfo.InvariantCulture);

                if (estado == "FINALIZADOS")
                {
                    gvLiquidaciones.Visible = false;
                }
                else
                {
                    gvLiquidaciones.Visible = true;
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al listar liquidaciones: " + ex.Message, false);
            }
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            LimpiarMensaje();
            CargarGrillas();
            upLiquidaciones.Update();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtFiltroTexto.Text = string.Empty;
            ddlFiltroEstado.SelectedIndex = 0;
            ddlFiltroServicio.SelectedIndex = 0;
            LimpiarMensaje();
            CargarGrillas();
            upLiquidaciones.Update();
        }

        protected void gvLiquidaciones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Seleccionar" || e.CommandName == "SeleccionarLiquidacion")
            {
                int tramiteId;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out tramiteId) && tramiteId > 0)
                {
                    CargarDetalleLiquidacion(tramiteId);
                }
            }
        }

        private void CargarDetalleLiquidacion(int tramiteId)
        {
            try
            {
                LimpiarMensaje();
                var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
                if (dto == null)
                {
                    MostrarMensaje("No se encontró el trámite seleccionado.", false);
                    pnlDetalleLiquidacion.Visible = false;
                    upLiquidaciones.Update();
                    return;
                }

                hfTramiteId.Value = dto.TramiteId.ToString(CultureInfo.InvariantCulture);
                lblDetalleTitulo.Text = string.Format("{0} - {1} (RUC: {2})", dto.TramiteSri, dto.Cliente, dto.Identificacion);

                // Únicamente los 7 campos de gestión solicitados, autocompletados y editables:
                txtBanco.Text = dto.Banco;
                ListItem itemTipo = ddlTipoCuenta.Items.FindByValue(dto.TipoCuenta ?? string.Empty);
                if (itemTipo != null) ddlTipoCuenta.SelectedValue = itemTipo.Value;
                else if (ddlTipoCuenta.Items.FindByText(dto.TipoCuenta ?? string.Empty) != null)
                    ddlTipoCuenta.Items.FindByText(dto.TipoCuenta).Selected = true;
                else ddlTipoCuenta.SelectedIndex = 0;

                txtNumeroCuenta.Text = dto.NumeroCuenta;
                txtNombreCliente.Text = dto.Cliente;
                txtIdentificacion.Text = dto.Identificacion;
                txtCorreo.Text = dto.Correo;
                txtCelular.Text = dto.Telefono;

                // Valores de liquidación
                txtFechaAcreditacionReferencia.Text = dto.FechaAcreditacionFinal.HasValue ? dto.FechaAcreditacionFinal.Value.ToString("yyyy-MM-dd") : string.Empty;
                txtSubtotalRef.Text = dto.Subtotal.ToString("N2", CultureInfo.InvariantCulture);
                txtValorPendienteNumeros.Text = dto.ValorPendienteNumeros.ToString("N2", CultureInfo.InvariantCulture);
                txtLiquidoTransferir.Text = dto.LiquidoATransferir.ToString("N2", CultureInfo.InvariantCulture);

                // Cargar catálogo de servicios para agregar deudas si no se ha cargado
                if (ddlServiciosDeuda.Items.Count == 0)
                {
                    ddlServiciosDeuda.DataSource = NotasNegociacionesService.ListarServiciosCatalogo();
                    ddlServiciosDeuda.DataTextField = "descripcion";
                    ddlServiciosDeuda.DataValueField = "descripcion";
                    ddlServiciosDeuda.DataBind();
                    ddlServiciosDeuda.Items.Insert(0, new ListItem("-- Seleccione un servicio adeudado --", ""));
                }

                // Cargar desglose de deudas del cliente
                hfIndiceDeudaEditar.Value = "-1";
                btnAgregarDeuda.Text = "+ Agregar Deuda";
                btnAgregarDeuda.CssClass = "nn-btn nn-btn-secondary nn-btn-sm";
                btnCancelarEdicionDeuda.Visible = false;
                lblTituloSeccionDeuda.Text = "Agregar Deuda Manualmente o Seleccionar Servicio Adeudado:";
                txtMontoNuevaDeuda.Text = string.Empty;
                txtDetalleNuevaDeuda.Text = string.Empty;

                ViewState["DeudasCartera"] = dto.DeudasCartera ?? new List<DeudaCarteraItem>();
                CargarGrillaDeudas();

                lblDetalleMensaje.Text = string.Empty;

                pnlDetalleLiquidacion.Visible = true;
                upLiquidaciones.Update();

                ScriptManager.RegisterStartupScript(upLiquidaciones, upLiquidaciones.GetType(), "ScrollToDetalle", "setTimeout(function(){ var el = document.getElementById('" + pnlDetalleLiquidacion.ClientID + "'); if(el) el.scrollIntoView({ behavior: 'smooth', block: 'start' }); if(typeof initLiquidacionesEvents==='function') initLiquidacionesEvents(); }, 100);", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al cargar detalle de liquidación: " + ex.Message, false);
                pnlDetalleLiquidacion.Visible = false;
                upLiquidaciones.Update();
            }
        }

        private void CargarGrillaDeudas()
        {
            var deudas = ObtenerListaDeudas();
            gvDeudasCliente.DataSource = deudas;
            gvDeudasCliente.DataBind();
        }

        private List<DeudaCarteraItem> ObtenerListaDeudas()
        {
            return ViewState["DeudasCartera"] as List<DeudaCarteraItem> ?? new List<DeudaCarteraItem>();
        }

        protected void btnAgregarDeuda_Click(object sender, EventArgs e)
        {
            string servicio = ddlServiciosDeuda.SelectedValue;
            if (string.IsNullOrWhiteSpace(servicio))
            {
                lblDetalleMensaje.Text = "⚠ Seleccione un servicio para la deuda.";
                lblDetalleMensaje.Style["color"] = "#dc2626";
                upLiquidaciones.Update();
                return;
            }

            decimal monto = ParseDecimal(txtMontoNuevaDeuda.Text);
            if (monto <= 0)
            {
                lblDetalleMensaje.Text = "⚠ Ingrese un monto válido para la deuda.";
                lblDetalleMensaje.Style["color"] = "#dc2626";
                upLiquidaciones.Update();
                return;
            }

            var deudas = ObtenerListaDeudas();
            int editIndex;
            if (int.TryParse(hfIndiceDeudaEditar.Value, out editIndex) && editIndex >= 0 && editIndex < deudas.Count)
            {
                var item = deudas[editIndex];
                item.Servicio = servicio;
                item.NumeroDocumento = (txtDetalleNuevaDeuda.Text ?? string.Empty).Trim();
                item.Monto = monto;

                hfIndiceDeudaEditar.Value = "-1";
                btnAgregarDeuda.Text = "+ Agregar Deuda";
                btnAgregarDeuda.CssClass = "nn-btn nn-btn-secondary nn-btn-sm";
                btnCancelarEdicionDeuda.Visible = false;
                lblTituloSeccionDeuda.Text = "Agregar Deuda Manualmente o Seleccionar Servicio Adeudado:";
                lblDetalleMensaje.Text = "✓ Deuda actualizada correctamente.";
                lblDetalleMensaje.Style["color"] = "#059669";
            }
            else
            {
                deudas.Add(new DeudaCarteraItem
                {
                    IdDocumentoCartera = 0,
                    Servicio = servicio,
                    NumeroDocumento = (txtDetalleNuevaDeuda.Text ?? string.Empty).Trim(),
                    Monto = monto
                });
                lblDetalleMensaje.Text = "✓ Deuda agregada correctamente.";
                lblDetalleMensaje.Style["color"] = "#059669";
            }

            ViewState["DeudasCartera"] = deudas;

            decimal totalDeuda = deudas.Sum(d => d.Monto);
            txtValorPendienteNumeros.Text = totalDeuda.ToString("N2", CultureInfo.InvariantCulture);

            decimal subtotal = ParseDecimal(txtSubtotalRef.Text);
            txtLiquidoTransferir.Text = Math.Max(0m, subtotal - totalDeuda).ToString("N2", CultureInfo.InvariantCulture);

            txtMontoNuevaDeuda.Text = string.Empty;
            txtDetalleNuevaDeuda.Text = string.Empty;

            CargarGrillaDeudas();
            upLiquidaciones.Update();
        }

        protected void btnCancelarEdicionDeuda_Click(object sender, EventArgs e)
        {
            hfIndiceDeudaEditar.Value = "-1";
            btnAgregarDeuda.Text = "+ Agregar Deuda";
            btnAgregarDeuda.CssClass = "nn-btn nn-btn-secondary nn-btn-sm";
            btnCancelarEdicionDeuda.Visible = false;
            lblTituloSeccionDeuda.Text = "Agregar Deuda Manualmente o Seleccionar Servicio Adeudado:";
            txtMontoNuevaDeuda.Text = string.Empty;
            txtDetalleNuevaDeuda.Text = string.Empty;
            if (ddlServiciosDeuda.Items.Count > 0) ddlServiciosDeuda.SelectedIndex = 0;
            lblDetalleMensaje.Text = string.Empty;
            upLiquidaciones.Update();
        }

        protected void gvDeudasCliente_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "EditarDeuda")
            {
                int index;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out index))
                {
                    var deudas = ObtenerListaDeudas();
                    if (index >= 0 && index < deudas.Count)
                    {
                        var item = deudas[index];
                        hfIndiceDeudaEditar.Value = index.ToString(CultureInfo.InvariantCulture);

                        ListItem itemServ = ddlServiciosDeuda.Items.FindByValue(item.Servicio);
                        if (itemServ != null)
                        {
                            ddlServiciosDeuda.ClearSelection();
                            itemServ.Selected = true;
                        }
                        else
                        {
                            ddlServiciosDeuda.Items.Add(new ListItem(item.Servicio, item.Servicio));
                            ddlServiciosDeuda.ClearSelection();
                            ddlServiciosDeuda.SelectedValue = item.Servicio;
                        }

                        txtDetalleNuevaDeuda.Text = item.NumeroDocumento;
                        txtMontoNuevaDeuda.Text = item.Monto.ToString("N2", CultureInfo.InvariantCulture);

                        btnAgregarDeuda.Text = "✓ Guardar Cambios";
                        btnAgregarDeuda.CssClass = "nn-btn nn-btn-primary nn-btn-sm";
                        btnCancelarEdicionDeuda.Visible = true;
                        lblTituloSeccionDeuda.Text = string.Format("Editar Servicio Endeudado (Fila {0}):", index + 1);
                        lblDetalleMensaje.Text = "Modifique los valores y haga clic en 'Guardar Cambios'.";
                        lblDetalleMensaje.Style["color"] = "#0284c7";

                        upLiquidaciones.Update();
                    }
                }
            }
            else if (e.CommandName == "EliminarDeuda")
            {
                int index;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out index))
                {
                    var deudas = ObtenerListaDeudas();
                    if (index >= 0 && index < deudas.Count)
                    {
                        deudas.RemoveAt(index);
                        ViewState["DeudasCartera"] = deudas;

                        int editIndex;
                        if (int.TryParse(hfIndiceDeudaEditar.Value, out editIndex) && editIndex == index)
                        {
                            btnCancelarEdicionDeuda_Click(this, EventArgs.Empty);
                        }

                        decimal totalDeuda = deudas.Sum(d => d.Monto);
                        txtValorPendienteNumeros.Text = totalDeuda.ToString("N2", CultureInfo.InvariantCulture);

                        decimal subtotal = ParseDecimal(txtSubtotalRef.Text);
                        txtLiquidoTransferir.Text = Math.Max(0m, subtotal - totalDeuda).ToString("N2", CultureInfo.InvariantCulture);

                        CargarGrillaDeudas();
                        upLiquidaciones.Update();
                    }
                }
            }
        }

        protected void btnGuardarBorrador_Click(object sender, EventArgs e)
        {
            GuardarLiquidacion(esCierre: false);
        }

        protected void btnGuardarLiquidacion_Click(object sender, EventArgs e)
        {
            GuardarLiquidacion(esCierre: true);
        }

        private void GuardarLiquidacion(bool esCierre)
        {
            int tramiteId;
            if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0)
            {
                MostrarMensaje("Seleccione una liquidación válida.", false);
                return;
            }

            try
            {
                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) && u > 0 ? u : 54;
                var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
                if (dto == null)
                {
                    MostrarMensaje("No se encontró el trámite.", false);
                    return;
                }

                // Guardar los campos editables
                dto.Banco = (txtBanco.Text ?? string.Empty).Trim().ToUpperInvariant();
                dto.TipoCuenta = (ddlTipoCuenta.SelectedValue ?? string.Empty).Trim();
                dto.NumeroCuenta = (txtNumeroCuenta.Text ?? string.Empty).Trim();
                dto.Cliente = (txtNombreCliente.Text ?? string.Empty).Trim();
                dto.Identificacion = (txtIdentificacion.Text ?? string.Empty).Trim();
                dto.Correo = (txtCorreo.Text ?? string.Empty).Trim();
                dto.Telefono = (txtCelular.Text ?? string.Empty).Trim();
                dto.ValorPendienteNumeros = ParseDecimal(txtValorPendienteNumeros.Text);
                dto.DeudasCartera = ObtenerListaDeudas();
                dto.LiquidoATransferir = Math.Max(0m, dto.Subtotal - dto.ValorPendienteNumeros);

                if (esCierre && !dto.FechaAcreditacionFinal.HasValue)
                {
                    dto.FechaAcreditacionFinal = DateTime.Today;
                }

                NotasNegociacionesService.GuardarLiquidacionYPagos(dto, usuario, esCierre);

                if (esCierre)
                {
                    pnlDetalleLiquidacion.Visible = false;
                    MostrarMensaje("✓ Liquidación guardada y cerrada exitosamente.", true);
                }
                else
                {
                    MostrarMensaje("✓ Borrador de liquidación guardado correctamente.", true);
                    CargarDetalleLiquidacion(tramiteId);
                }

                CargarGrillas();
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                lblDetalleMensaje.Text = "⚠ Error al guardar: " + ex.Message;
                lblDetalleMensaje.Style["color"] = "#dc2626";
                MostrarMensaje("Error al guardar liquidación: " + ex.Message, false);
                upLiquidaciones.Update();
            }
        }

        protected void btnCancelar_Click(object sender, EventArgs e)
        {
            pnlDetalleLiquidacion.Visible = false;
            LimpiarMensaje();
            upLiquidaciones.Update();
        }

        private static decimal ParseDecimal(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 0m;
            decimal valor;
            texto = texto.Trim().Replace("$", string.Empty).Replace(" ", string.Empty);
            if (decimal.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out valor))
                return valor;
            if (decimal.TryParse(texto, NumberStyles.Any, new CultureInfo("es-EC"), out valor))
                return valor;
            return 0m;
        }
    }
}
