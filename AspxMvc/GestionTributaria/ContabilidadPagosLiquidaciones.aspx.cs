using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class ContabilidadPagosLiquidaciones : Page
    {
        private int UsuarioId
        {
            get
            {
                int id;
                return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0;
            }
        }

        private int TipoUsuario
        {
            get
            {
                int rol;
                if (int.TryParse(Convert.ToString(Session["userRole"]), out rol)) return rol;
                if (int.TryParse(Convert.ToString(Session["tipouser"]), out rol)) return rol;
                return OrdenesDevolucionesGestionService.Perfil(UsuarioId);
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null || UsuarioId <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", true);
                return;
            }

            if (!PostLiquidacionIvaService.EsRolContabilidad(TipoUsuario))
            {
                Response.Redirect("~/Principal.aspx", true);
                return;
            }

            if (!IsPostBack)
            {
                txtFechaTransferencia.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                CargarBancos();
                CargarInstrucciones();
            }
        }

        private void CargarBancos()
        {
            ddlBancoPagador.DataSource = PostLiquidacionIvaService.ListarBancosPagadores();
            ddlBancoPagador.DataTextField = "NombreBanco";
            ddlBancoPagador.DataValueField = "codigo";
            ddlBancoPagador.DataBind();
            ddlBancoPagador.Items.Insert(0, new ListItem("-- Seleccione banco pagador --", "0"));
        }

        private void CargarInstrucciones()
        {
            bool esquema = PostLiquidacionIvaService.EsquemaDisponible();
            pnlEsquemaFaltante.Visible = !esquema;

            string detalleConfig;
            bool configurado = AspxMvc.Clases.ConfiguracionContableService.PagoClienteConfigurado(out detalleConfig);
            pnlAlertaContableConfig.Visible = !configurado;
            if (!configurado && lblDetalleConfigContable != null)
            {
                lblDetalleConfigContable.Text = Server.HtmlEncode(detalleConfig ?? "Falta parametrización contable aprobada.");
            }

            if (!esquema)
            {
                gvInstrucciones.DataSource = null;
                gvInstrucciones.DataBind();
                return;
            }
            gvInstrucciones.DataSource = PostLiquidacionIvaService.ListarParaContabilidad(UsuarioId, ddlFiltroEstado.SelectedValue);
            gvInstrucciones.DataBind();
        }

        protected void ddlFiltroEstado_SelectedIndexChanged(object sender, EventArgs e) { CargarInstrucciones(); }
        protected void btnActualizar_Click(object sender, EventArgs e) { CargarInstrucciones(); }
        protected void btnCerrarDetalle_Click(object sender, EventArgs e) { pnlDetalleInstruccion.Visible = false; }

        protected void gvInstrucciones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "GestionarPago") return;
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id) || id <= 0) return;
            AbrirDetalle(id, null, true);
        }

        private void AbrirDetalle(int instruccionId, string mensaje, bool ok)
        {
            var dt = PostLiquidacionIvaService.ListarParaContabilidad(UsuarioId);
            DataRow row = dt.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["InstruccionId"]) == instruccionId);
            if (row == null)
            {
                pnlDetalleInstruccion.Visible = false;
                return;
            }

            hfInstruccionId.Value = instruccionId.ToString(CultureInfo.InvariantCulture);
            hfFlujoId.Value = Convert.ToString(row["FlujoId"]);

            string estado = Convert.ToString(row["EstadoContabilidad"]);
            decimal monto = Convert.ToDecimal(row["MontoNetoTransferir"]);
            int atPdf = Convert.ToInt32(row["AtencionPdfId"]);
            int tramiteId = Convert.ToInt32(row["TramiteId"]);

            lblDetalleTitulo.Text = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                "Instrucción #{0} — {1} ({2}) | USD {3:N2} [{4}]",
                instruccionId, row["BeneficiarioNombre"], row["BeneficiarioRucCedula"], monto, estado);
            lblDetalleCuenta.Text = string.Format(CultureInfo.InvariantCulture,
                "Cuenta destino: {0} | {1} | Nro: {2}",
                row["BancoDestino"], row["TipoCuentaDestino"], row["NumeroCuentaDestino"]);
            txtMontoConfirmado.Text = monto.ToString("0.00", CultureInfo.InvariantCulture);

            if (atPdf > 0)
            {
                hlVerPdfLiq.Visible = true;
                hlVerPdfLiq.NavigateUrl = ResolveUrl(LiquidacionIvaPdf.ConstruirUrlAlmacenada(atPdf, tramiteId, UsuarioId, false));
            }
            else
            {
                hlVerPdfLiq.Visible = false;
            }

            bool terminada = estado == PostLiquidacionIvaEstados.ContaTransferenciaRealizada;
            btnMarcarRevision.Visible = !terminada && (estado == PostLiquidacionIvaEstados.ContaPendiente || estado == PostLiquidacionIvaEstados.ContaObservado);
            btnObservarPago.Visible = !terminada;
            btnAutorizarPago.Visible = !terminada && estado != PostLiquidacionIvaEstados.ContaAutorizado;
            btnRegistrarFallo.Visible = !terminada && (estado == PostLiquidacionIvaEstados.ContaAutorizado || estado == PostLiquidacionIvaEstados.ContaTransferenciaEnProceso || estado == PostLiquidacionIvaEstados.ContaTransferenciaFallida);
            pnlConfirmarTransferencia.Visible = !terminada && (estado == PostLiquidacionIvaEstados.ContaAutorizado || estado == PostLiquidacionIvaEstados.ContaTransferenciaEnProceso || estado == PostLiquidacionIvaEstados.ContaTransferenciaFallida);

            gvIntentos.DataSource = PostLiquidacionIvaService.ListarIntentosTransferencia(instruccionId);
            gvIntentos.DataBind();

            pnlDetalleInstruccion.Visible = true;
            MostrarMensaje(mensaje, ok);
        }

        private void MostrarMensaje(string msg, bool ok)
        {
            lblMensaje.Visible = !string.IsNullOrWhiteSpace(msg);
            if (!lblMensaje.Visible) return;
            lblMensaje.Text = Server.HtmlEncode(msg);
            lblMensaje.CssClass = ok ? "cl-msg-ok" : "cl-msg-err";
        }

        protected void btnMarcarRevision_Click(object sender, EventArgs e)
        {
            CambiarEstado(PostLiquidacionIvaEstados.ContaEnRevision, "Instrucción marcada en revisión por Contabilidad.");
        }

        protected void btnObservarPago_Click(object sender, EventArgs e)
        {
            CambiarEstado(PostLiquidacionIvaEstados.ContaObservado, "Instrucción marcada como observada y notificada a Comercial/Cobranzas.");
        }

        protected void btnAutorizarPago_Click(object sender, EventArgs e)
        {
            CambiarEstado(PostLiquidacionIvaEstados.ContaAutorizado, "Pago autorizado para ejecución de transferencia bancaria.");
        }

        private void CambiarEstado(string nuevoEstado, string msgExito)
        {
            int id;
            if (!int.TryParse(hfInstruccionId.Value, out id) || id <= 0) return;
            try
            {
                PostLiquidacionIvaService.CambiarEstadoContabilidad(id, UsuarioId, nuevoEstado, txtObservacionContable.Text);
                AbrirDetalle(id, msgExito, true);
                CargarInstrucciones();
            }
            catch (Exception ex) { AbrirDetalle(id, ex.Message, false); }
        }

        protected void btnRegistrarFallo_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hfInstruccionId.Value, out id) || id <= 0) return;
            try
            {
                int banco;
                int.TryParse(ddlBancoPagador.SelectedValue, out banco);
                PostLiquidacionIvaService.RegistrarIntentoTransferenciaFallida(
                    id, UsuarioId, banco > 0 ? (int?)banco : null, txtObservacionContable.Text);
                AbrirDetalle(id, "Intento de transferencia marcado como fallido. La compensación en cartera se mantiene intacta y la instrucción permanece abierta.", true);
                CargarInstrucciones();
            }
            catch (Exception ex) { AbrirDetalle(id, ex.Message, false); }
        }

        protected void btnConfirmarTransferencia_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hfInstruccionId.Value, out id) || id <= 0) return;
            try
            {
                int banco;
                int.TryParse(ddlBancoPagador.SelectedValue, out banco);
                DateTime fecha;
                if (!DateTime.TryParseExact(txtFechaTransferencia.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                    throw new InvalidOperationException("Fecha de transferencia inválida.");
                decimal monto;
                if (!decimal.TryParse((txtMontoConfirmado.Text ?? "").Trim().Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out monto))
                    throw new InvalidOperationException("Monto confirmado inválido.");
                if (!fuComprobanteTransferencia.HasFile)
                    throw new InvalidOperationException("Adjunte el comprobante de transferencia.");

                int atId = PostLiquidacionIvaService.ConfirmarTransferenciaRealizada(
                    id, UsuarioId, banco, txtReferenciaTransferencia.Text, fecha, monto,
                    fuComprobanteTransferencia.FileName, fuComprobanteTransferencia.FileBytes, txtObservacionContable.Text);

                AbrirDetalle(id, "Transferencia confirmada (Comprobante Cliente 360 #" + atId + ") y proceso cerrado definitivamente como FINALIZADO.", true);
                CargarInstrucciones();
            }
            catch (Exception ex) { AbrirDetalle(id, ex.Message, false); }
        }
    }
}
