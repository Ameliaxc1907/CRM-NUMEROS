using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class ConfiguracionContable : Page
    {
        private const string SessionKeyBitacora = "ConfigContable_BitacoraSesion";

        private int UsuarioId
        {
            get
            {
                int id;
                return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0;
            }
        }

        private string UsuarioNombre
        {
            get
            {
                string nombre = Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? "");
                return string.IsNullOrWhiteSpace(nombre) ? ("Usuario #" + UsuarioId) : nombre.Trim();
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

        private List<ResultadoGeneracionAsiento> BitacoraSesion
        {
            get
            {
                var list = Session[SessionKeyBitacora] as List<ResultadoGeneracionAsiento>;
                if (list == null)
                {
                    list = new List<ResultadoGeneracionAsiento>();
                    Session[SessionKeyBitacora] = list;
                }
                return list;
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
                ddlEstado.SelectedValue = "PENDIENTE";
                txtFechaDesde.Text = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                txtFechaHasta.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                CargarMovimientos();
                RefrescarBitacora();
            }
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            gvMovimientos.PageIndex = 0;
            OcultarMensaje();
            CargarMovimientos();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            ddlTipoMovimiento.SelectedIndex = 0;
            ddlEstado.SelectedValue = "PENDIENTE";
            txtFechaDesde.Text = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtFechaHasta.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtBusqueda.Text = string.Empty;
            gvMovimientos.PageIndex = 0;
            OcultarMensaje();
            CargarMovimientos();
        }

        protected void gvMovimientos_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvMovimientos.PageIndex = e.NewPageIndex;
            CargarMovimientos();
        }

        protected void gvMovimientos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "VerAsiento")
            {
                string numAsiento = Convert.ToString(e.CommandArgument);
                AbrirDetalleAsiento(numAsiento);
            }
        }

        protected void btnEjecutarGeneracion_Click(object sender, EventArgs e)
        {
            string tipoCodigo = (hfGenTipo.Value ?? string.Empty).Trim();
            int sec;
            if (string.IsNullOrWhiteSpace(tipoCodigo) || !int.TryParse(hfGenSec.Value, out sec) || sec <= 0)
            {
                MostrarMensaje("Parámetros de movimiento no válidos para generar el asiento.", "err");
                return;
            }

            // Limpiar campos ocultos para prevenir reenvío accidental
            hfGenTipo.Value = string.Empty;
            hfGenSec.Value = string.Empty;

            ResultadoGeneracionAsiento res = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(
                tipoCodigo,
                sec,
                UsuarioId,
                UsuarioNombre);

            BitacoraSesion.Insert(0, res);
            if (BitacoraSesion.Count > 30)
            {
                BitacoraSesion.RemoveRange(30, BitacoraSesion.Count - 30);
            }
            RefrescarBitacora();
            CargarMovimientos();

            if (res.Exito)
            {
                MostrarMensaje(res.Mensaje, "ok");
                MostrarSwal("Asiento generado", res.Mensaje, "success");
            }
            else if (res.BloqueadoPorDuplicado || res.BloqueadoPorReverso)
            {
                MostrarMensaje(res.Mensaje, "warn");
                MostrarSwal("Operación bloqueada", res.Mensaje, "warning");
            }
            else
            {
                MostrarMensaje(res.Mensaje, "err");
                MostrarSwal("No se generó el asiento", res.Mensaje, "error");
            }
        }

        protected void btnCerrarModal_Click(object sender, EventArgs e)
        {
            pnlModalDetalle.Visible = false;
        }

        private void CargarMovimientos()
        {
            try
            {
                var filtro = new FiltroMovimientosContables
                {
                    TipoMovimiento = ddlTipoMovimiento.SelectedValue,
                    Estado = ddlEstado.SelectedValue,
                    Busqueda = txtBusqueda.Text != null ? txtBusqueda.Text.Trim() : null
                };

                DateTime dVal;
                if (DateTime.TryParseExact(txtFechaDesde.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dVal))
                    filtro.FechaDesde = dVal;

                DateTime hVal;
                if (DateTime.TryParseExact(txtFechaHasta.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out hVal))
                    filtro.FechaHasta = hVal;

                ResumenConsultaMovimientos resumen = ConfiguracionContableService.ConsultarMovimientos(filtro);

                lblKpiContabilizados.Text = resumen.TotalContabilizados.ToString(CultureInfo.InvariantCulture);
                lblKpiPendientes.Text = resumen.TotalPendientes.ToString(CultureInfo.InvariantCulture);
                lblKpiReversados.Text = resumen.TotalReversados.ToString(CultureInfo.InvariantCulture);
                lblKpiAnulados.Text = resumen.TotalAnulados.ToString(CultureInfo.InvariantCulture);
                lblKpiErrores.Text = resumen.TotalErrores.ToString(CultureInfo.InvariantCulture);

                lblResumenTabla.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Mostrando {0} de {1} movimientos evaluados",
                    resumen.Movimientos.Count,
                    resumen.TotalEvaluados);

                gvMovimientos.DataSource = resumen.Movimientos;
                gvMovimientos.DataBind();
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al consultar movimientos contables: " + ex.Message, "err");
            }
        }

        private void AbrirDetalleAsiento(string numAsiento)
        {
            try
            {
                DetalleAsientoContable det = ConfiguracionContableService.ObtenerDetalleAsiento(numAsiento);
                if (det == null)
                {
                    MostrarMensaje("No se encontró detalle para el asiento #" + numAsiento + ".", "warn");
                    return;
                }

                lblDetNumAsiento.Text = det.NumAsiento;
                lblDetFecha.Text = det.Fecha.HasValue ? det.Fecha.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "-";
                lblDetOrigenTipo.Text = string.Format("{0} / {1}", det.Origen, det.Tipo);
                lblDetEstado.Text = !det.Activo ? "Eliminado (estado=0)" : (det.Cerrado ? "Reversado / Cerrado (cerrado=1)" : "Vigente");
                lblDetRuc.Text = string.IsNullOrWhiteSpace(det.Ruc) ? "-" : det.Ruc;
                lblDetDescripcion.Text = det.Descripcion;
                lblDetObservacion.Text = string.IsNullOrWhiteSpace(det.Observacion) ? "-" : det.Observacion;
                lblDetTotalDebe.Text = det.TotalDebe.ToString("N2", CultureInfo.GetCultureInfo("es-EC"));
                lblDetTotalHaber.Text = det.TotalHaber.ToString("N2", CultureInfo.GetCultureInfo("es-EC"));

                gvDetalleLineas.DataSource = det.Lineas;
                gvDetalleLineas.DataBind();
                pnlModalDetalle.Visible = true;
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al consultar el detalle del asiento: " + ex.Message, "err");
            }
        }

        private void RefrescarBitacora()
        {
            pnlBitacora.Visible = BitacoraSesion.Count > 0;
            if (pnlBitacora.Visible)
            {
                gvBitacora.DataSource = BitacoraSesion;
                gvBitacora.DataBind();
            }
        }

        private void MostrarMensaje(string texto, string tipo)
        {
            pnlMensaje.Visible = true;
            lblMensaje.Text = HttpUtility.HtmlEncode(texto);
            if (tipo == "ok") pnlMensaje.CssClass = "cc-alert cc-alert-ok";
            else if (tipo == "warn") pnlMensaje.CssClass = "cc-alert cc-alert-warn";
            else pnlMensaje.CssClass = "cc-alert cc-alert-err";
        }

        private void OcultarMensaje()
        {
            pnlMensaje.Visible = false;
            lblMensaje.Text = string.Empty;
        }

        private void MostrarSwal(string titulo, string mensaje, string icono)
        {
            string script = string.Format(
                "if (typeof Swal !== 'undefined') {{ Swal.fire({{ title: '{0}', text: '{1}', icon: '{2}', confirmButtonColor: '#1d4ed8' }}); }}",
                HttpUtility.JavaScriptStringEncode(titulo),
                HttpUtility.JavaScriptStringEncode(mensaje),
                HttpUtility.JavaScriptStringEncode(icono));
            ScriptManager.RegisterStartupScript(this, GetType(), "ccSwal_" + Guid.NewGuid().ToString("N"), script, true);
        }
    }
}
