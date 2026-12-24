using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class ReferidosBeneficios : Page
    {
        private int? ClienteFiltroId
        {
            get
            {
                int id;
                if (int.TryParse(Request.QueryString["clienteId"], out id) && id > 0) return id;
                return null;
            }
        }

        private string EstadoFiltroActual
        {
            get { return Convert.ToString(ViewState["EstadoFiltro"] ?? string.Empty); }
            set { ViewState["EstadoFiltro"] = value ?? string.Empty; }
        }

        private int UsuarioActualId
        {
            get
            {
                int id;
                int.TryParse(Convert.ToString(Session["userId"] ?? "0"), out id);
                return id;
            }
        }

        private static readonly object ConsumoTokenLock = new object();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioActualId <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (!IsPostBack)
            {
                if (string.Equals(Request.QueryString["origen"], "consultas", StringComparison.OrdinalIgnoreCase))
                {
                    lnkVolverConsultas.Visible = true;
                }
                if (ClienteFiltroId.HasValue)
                {
                    lnkVolverX360.Visible = true;
                    lnkVolverX360.NavigateUrl = "~/GestionTributaria/Xperticia360.aspx?clienteId=" + ClienteFiltroId.Value;
                    lblContextoCliente.Text = "Gestión de beneficios por referidos para el cliente #" + ClienteFiltroId.Value;
                }
                CargarCatalogos();
                RecargarTodo();
            }
        }

        private void CargarCatalogos()
        {
            string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            using (var cn = new SqlConnection(cs))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT codCliente, nombreRazonSocial + ' (' + ISNULL(numeroIdentificacion,'') + ')' AS Etiqueta FROM dbo.CLIENTES WHERE estado='A' ORDER BY nombreRazonSocial;", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dtCli = new DataTable();
                    da.Fill(dtCli);
                    ddlReferente.DataSource = dtCli;
                    ddlReferente.DataTextField = "Etiqueta";
                    ddlReferente.DataValueField = "codCliente";
                    ddlReferente.DataBind();
                    ddlReferente.Items.Insert(0, new ListItem("-- Seleccione referente --", "0"));

                    ddlReferido.DataSource = dtCli;
                    ddlReferido.DataTextField = "Etiqueta";
                    ddlReferido.DataValueField = "codCliente";
                    ddlReferido.DataBind();
                    ddlReferido.Items.Insert(0, new ListItem("-- Seleccione referido --", "0"));

                    if (ClienteFiltroId.HasValue && ddlReferente.Items.FindByValue(ClienteFiltroId.Value.ToString()) != null)
                        ddlReferente.SelectedValue = ClienteFiltroId.Value.ToString();

                    ddlClienteDestinoVinculo.DataSource = dtCli;
                    ddlClienteDestinoVinculo.DataTextField = "Etiqueta";
                    ddlClienteDestinoVinculo.DataValueField = "codCliente";
                    ddlClienteDestinoVinculo.DataBind();
                    ddlClienteDestinoVinculo.Items.Insert(0, new ListItem("-- Seleccione cliente --", "0"));
                }

                using (var cmdS = new SqlCommand("SELECT idServicio, descripcion FROM dbo.GTSERVICIOS ORDER BY descripcion;", cn))
                using (var daS = new SqlDataAdapter(cmdS))
                {
                    var dtServ = new DataTable();
                    daS.Fill(dtServ);
                    ddlServicioDestino.DataSource = dtServ;
                    ddlServicioDestino.DataTextField = "descripcion";
                    ddlServicioDestino.DataValueField = "idServicio";
                    ddlServicioDestino.DataBind();
                    ddlServicioDestino.Items.Insert(0, new ListItem("-- Opcional --", "0"));
                }
            }
            CargarVentasElegibles();
        }

        private void CargarVentasElegibles()
        {
            ddlVentaOrigen.Items.Clear();
            int referidoId;
            if (int.TryParse(ddlReferido.SelectedValue, out referidoId) && referidoId > 0)
            {
                DataTable dt = ReferidosBeneficiosService.ListarVentasElegibles(referidoId);
                foreach (DataRow row in dt.Rows)
                {
                    string texto = string.Format("Proc {0} · {1} · Base ${2:0.00} → 5% = ${3:0.00}",
                        row["proceso"], row["Servicio"], row["BaseSinIva"], row["BeneficioEstimado"]);
                    ddlVentaOrigen.Items.Add(new ListItem(texto, Convert.ToString(row["VentaId"])));
                }
            }
            ddlVentaOrigen.Items.Insert(0, new ListItem("-- Seleccione venta pagada --", "0"));
        }

        private void RecargarTodo()
        {
            bool relDisponible = ReferidosRelacionesService.EstructuraDisponible();
            pnlAlertaRelaciones.Visible = !relDisponible;
            if (relDisponible)
            {
                rptRelaciones.DataSource = ReferidosRelacionesService.ConsultarRelaciones(ClienteFiltroId, string.Empty);
                rptRelaciones.DataBind();
            }

            bool disponible = ReferidosBeneficiosService.EstructuraDisponible();
            pnlAlertaEstructura.Visible = !disponible;
            if (!disponible) return;

            DataTable todos = ReferidosBeneficiosService.ConsultarBeneficios(ClienteFiltroId, string.Empty);
            decimal gen = 0m, disp = 0m, cons = 0m, venc = 0m;
            foreach (DataRow r in todos.Rows)
            {
                string est = Convert.ToString(r["Estado"]);
                decimal mg = Convert.ToDecimal(r["MontoGenerado"]);
                decimal mc = Convert.ToDecimal(r["MontoConsumido"]);
                decimal sd = Convert.ToDecimal(r["SaldoDisponible"]);
                if (est != "ANULADO") gen += mg;
                cons += mc;
                if (est == "VIGENTE" || est == "PENDIENTE_ELECCION") disp += sd;
                if (est == "CADUCADO") venc += sd;
            }
            lblKpiGenerado.Text = "$" + gen.ToString("0.00", CultureInfo.InvariantCulture);
            lblKpiDisponible.Text = "$" + disp.ToString("0.00", CultureInfo.InvariantCulture);
            lblKpiConsumido.Text = "$" + cons.ToString("0.00", CultureInfo.InvariantCulture);
            lblKpiVencido.Text = "$" + venc.ToString("0.00", CultureInfo.InvariantCulture);

            rptBeneficios.DataSource = ReferidosBeneficiosService.ConsultarBeneficios(ClienteFiltroId, EstadoFiltroActual);
            rptBeneficios.DataBind();

            rptConsumos.DataSource = ReferidosBeneficiosService.ConsultarConsumos(ClienteFiltroId, null);
            rptConsumos.DataBind();

            DataTable alertasAnul = ReferidosBeneficiosService.ConsultarAlertasVentaAnulada(ClienteFiltroId);
            if (alertasAnul.Rows.Count > 0)
            {
                int conConsumo = 0, sinConsumo = 0;
                foreach (DataRow a in alertasAnul.Rows)
                {
                    if (Convert.ToString(a["TipoAlerta"]) == "INCONSISTENTE_CON_CONSUMO") conConsumo++;
                    else sinConsumo++;
                }
                pnlAlertasAnulacion.Visible = true;
                lblAlertasAnulacion.Text = string.Format(" {0} beneficio(s) afectados ({1} con consumos previos que requieren regularización manual de Finanzas/Gerencia; {2} sin consumos).",
                    alertasAnul.Rows.Count, conConsumo, sinConsumo);
            }
            else
            {
                pnlAlertasAnulacion.Visible = false;
                lblAlertasAnulacion.Text = string.Empty;
            }
        }

        protected void rptRelaciones_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "PrepararVinculo")
            {
                lblExternoAVincular.Text = Convert.ToString(e.CommandArgument);
                pnlVincularExterno.Visible = true;
            }
        }

        protected void btnConfirmarVinculo_Click(object sender, EventArgs e)
        {
            int extId, cliId;
            int.TryParse(lblExternoAVincular.Text, out extId);
            int.TryParse(ddlClienteDestinoVinculo.SelectedValue, out cliId);
            string msg;
            bool ok = ReferidosRelacionesService.VincularExternoACliente(extId, cliId, UsuarioActualId, out msg);
            MostrarSwal(ok ? "success" : "warning", ok ? "Vínculo guardado" : "Validación", msg);
            if (ok)
            {
                pnlVincularExterno.Visible = false;
                RecargarTodo();
            }
        }

        protected void btnCancelarVinculo_Click(object sender, EventArgs e)
        {
            pnlVincularExterno.Visible = false;
        }

        protected void ddlReferido_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarVentasElegibles();
        }

        protected void btnFiltro_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            EstadoFiltroActual = btn != null ? btn.CommandArgument : string.Empty;
            RecargarTodo();
        }

        protected void btnGenerarBeneficio_Click(object sender, EventArgs e)
        {
            int referenteId, referidoId, ventaId;
            int.TryParse(ddlReferente.SelectedValue, out referenteId);
            int.TryParse(ddlReferido.SelectedValue, out referidoId);
            int.TryParse(ddlVentaOrigen.SelectedValue, out ventaId);

            string msg;
            bool ok = ReferidosBeneficiosService.GenerarBeneficio(referenteId, referidoId, ventaId, UsuarioActualId, txtObservacionGen.Text, out msg);
            MostrarSwal(ok ? "success" : "warning", ok ? "Beneficio generado" : "Validación", msg);
            if (ok)
            {
                txtObservacionGen.Text = string.Empty;
                CargarVentasElegibles();
                RecargarTodo();
            }
        }

        protected void rptBeneficios_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int beneficioId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out beneficioId)) return;

            string msg;
            if (e.CommandName == "ElegirDescuento" || e.CommandName == "ElegirCredito")
            {
                string modalidad = e.CommandName == "ElegirDescuento"
                    ? ReferidosBeneficiosService.ModalidadDescuento
                    : ReferidosBeneficiosService.ModalidadCreditoSaldo;
                bool ok = ReferidosBeneficiosService.ElegirModalidad(beneficioId, modalidad, UsuarioActualId, out msg);
                MostrarSwal(ok ? "success" : "warning", ok ? "Modalidad guardada" : "Validación", msg);
                RecargarTodo();
            }
            else if (e.CommandName == "SeleccionarConsumo")
            {
                lblBeneficioConsumoId.Text = beneficioId.ToString(CultureInfo.InvariantCulture);
                hfConsumoToken.Value = Guid.NewGuid().ToString("N");
                pnlRegistrarConsumo.Visible = true;
                txtMontoAplicar.Text = string.Empty;
                txtObsConsumo.Text = string.Empty;
            }
        }

        protected void btnConfirmarConsumo_Click(object sender, EventArgs e)
        {
            string token = (hfConsumoToken.Value ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(token))
            {
                MostrarSwal("warning", "Solicitud inválida", "Vuelva a seleccionar el beneficio antes de aplicar el consumo.");
                return;
            }
            string claveSesion = "RefConsumoTokens_" + UsuarioActualId;
            lock (ConsumoTokenLock)
            {
                var usados = Session[claveSesion] as System.Collections.Generic.HashSet<string>;
                if (usados == null)
                {
                    usados = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    Session[claveSesion] = usados;
                }
                if (usados.Contains(token))
                {
                    MostrarSwal("info", "Solicitud ya procesada", "Se evitó un doble registro del mismo consumo.");
                    return;
                }
                usados.Add(token);
            }

            int beneficioId, servicioId;
            int.TryParse(lblBeneficioConsumoId.Text, out beneficioId);
            int.TryParse(ddlServicioDestino.SelectedValue, out servicioId);

            decimal monto;
            if (!decimal.TryParse((txtMontoAplicar.Text ?? string.Empty).Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out monto))
            {
                LiberarTokenConsumo(token);
                MostrarSwal("warning", "Monto inválido", "Ingrese un valor numérico válido.");
                return;
            }

            string msg;
            bool ok = ReferidosBeneficiosService.RegistrarConsumo(beneficioId, null, servicioId > 0 ? (int?)servicioId : null, monto, UsuarioActualId, txtObsConsumo.Text, out msg);
            MostrarSwal(ok ? "success" : "warning", ok ? "Consumo aplicado" : "Validación", msg);
            if (ok)
            {
                hfConsumoToken.Value = string.Empty;
                pnlRegistrarConsumo.Visible = false;
                RecargarTodo();
            }
            else
            {
                LiberarTokenConsumo(token);
            }
        }

        private void LiberarTokenConsumo(string token)
        {
            if (string.IsNullOrEmpty(token)) return;
            string claveSesion = "RefConsumoTokens_" + UsuarioActualId;
            lock (ConsumoTokenLock)
            {
                var usados = Session[claveSesion] as System.Collections.Generic.HashSet<string>;
                if (usados != null) usados.Remove(token);
            }
        }

        protected void btnCancelarConsumo_Click(object sender, EventArgs e)
        {
            pnlRegistrarConsumo.Visible = false;
        }

        private void MostrarSwal(string icono, string titulo, string texto)
        {
            string script = string.Format("Swal.fire({{icon:'{0}',title:'{1}',text:'{2}'}});",
                HttpUtility.JavaScriptStringEncode(icono),
                HttpUtility.JavaScriptStringEncode(titulo),
                HttpUtility.JavaScriptStringEncode(texto));
            ScriptManager.RegisterStartupScript(this, GetType(), "swalRef", script, true);
        }

        protected string ClaseBadge(object estado)
        {
            string e = Convert.ToString(estado ?? string.Empty).Trim().ToUpperInvariant();
            if (e == "VIGENTE") return "ref-b-vigente";
            if (e == "PENDIENTE_ELECCION") return "ref-b-pendiente";
            if (e == "CONSUMIDO") return "ref-b-consumido";
            return "ref-b-caducado";
        }

        protected bool PuedeElegir(object estado, object consumido)
        {
            string e = Convert.ToString(estado ?? string.Empty).Trim().ToUpperInvariant();
            decimal c = consumido == DBNull.Value ? 0m : Convert.ToDecimal(consumido);
            return (e == "PENDIENTE_ELECCION" || e == "VIGENTE") && c == 0m;
        }

        protected bool PuedeConsumir(object estado, object saldoDisp, object modalidad)
        {
            string e = Convert.ToString(estado ?? string.Empty).Trim().ToUpperInvariant();
            decimal s = saldoDisp == DBNull.Value ? 0m : Convert.ToDecimal(saldoDisp);
            return e == "VIGENTE" && s > 0m && !string.IsNullOrWhiteSpace(Convert.ToString(modalidad));
        }
    }
}
