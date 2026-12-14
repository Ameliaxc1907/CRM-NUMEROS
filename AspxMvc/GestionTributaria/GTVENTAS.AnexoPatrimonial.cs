using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        private bool _patrimonialGuardarSolicitado;
        private bool _patrimonialActualizarSolicitado;
        private bool _patrimonialActivoAntesDeGuardar;
        private bool _patrimonialPersistenciaEvaluada;
        private string _patrimonialPayloadAntesDeGuardar;
        private int _patrimonialIdVentaAntesDeGuardar;
        private int _patrimonialIdClienteAntesDeGuardar;
        private int _patrimonialIdServicioAntesDeGuardar;
        private int _patrimonialMaxSecAntesDeGuardar;

        protected override void OnLoad(EventArgs e)
        {
            CapturarContextoAnexoPatrimonial();
            base.OnLoad(e);
        }

        private void CapturarContextoAnexoPatrimonial()
        {
            _patrimonialActualizarSolicitado = FueInvocadoAnexoPatrimonial(Button3);
            // El alta de servicios nuevos se persiste desde el lote multservicio.
            // Este interceptor conserva únicamente el flujo de actualización.
            _patrimonialGuardarSolicitado = _patrimonialActualizarSolicitado;

            if (!_patrimonialGuardarSolicitado)
                return;

            _patrimonialActivoAntesDeGuardar = EsAnexoPatrimonialActivo();
            if (!_patrimonialActivoAntesDeGuardar)
                return;

            _patrimonialPayloadAntesDeGuardar = hfPatrimonialData.Value;
            _patrimonialIdVentaAntesDeGuardar = v.validaNumInt(lblIdVenta.Text);
            _patrimonialIdServicioAntesDeGuardar = v.validaNumInt(ddlServicios.SelectedValue);
            _patrimonialIdClienteAntesDeGuardar = ObtenerIdClienteAnexoPatrimonial();

            if (_patrimonialIdClienteAntesDeGuardar <= 0 || _patrimonialIdServicioAntesDeGuardar <= 0)
                return;

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                _patrimonialMaxSecAntesDeGuardar = contexto.GTCLIENTESSERVICIOS
                    .Where(item =>
                        item.idCliente == _patrimonialIdClienteAntesDeGuardar &&
                        item.idServicio == _patrimonialIdServicioAntesDeGuardar)
                    .Select(item => (int?)item.sec)
                    .Max() ?? 0;
            }
        }

        private bool FueInvocadoAnexoPatrimonial(Control control)
        {
            if (control == null || Request == null)
                return false;

            string uniqueId = control.UniqueID;
            return string.Equals(Request["__EVENTTARGET"], uniqueId, StringComparison.Ordinal) ||
                   Request.Form[uniqueId] != null ||
                   Request.Form[uniqueId + ".x"] != null;
        }

        private int ObtenerIdClienteAnexoPatrimonial()
        {
            if (txtNombreC.Entries.Count > 0)
                return v.validaNumInt(txtNombreC.Entries[0].Value);

            return v.validaNumInt(lblIdCliente.Text);
        }

        private bool EsAnexoPatrimonialActivo()
        {
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio <= 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTSERVICIOS servicio = contexto.GTSERVICIOS.SingleOrDefault(item => item.idServicio == idServicio);
                if (servicio == null)
                    return false;

                string nombre = (servicio.descripcion ?? string.Empty).ToUpperInvariant();
                return nombre.Contains("ANEXO") && nombre.Contains("PATRIMONIAL");
            }
        }

        private void PrepararAnexoPatrimonialEnPreRender()
        {
            PersistirAnexoPatrimonialDespuesDeGuardar();

            bool activo = EsAnexoPatrimonialActivo();
            pnlAnexoPatrimonial.Visible = activo;
            pnlPatrimonialTipoDecCol.Visible = activo;
            pnlPatrimonialConyugalCard.Visible = activo;

            if (!activo)
                return;

            pnlCotizacionParametros.Visible = false;
            pnlPeriodosContenedor.Visible = true;
            pnlPeriodosContenedor.CssClass = "period-box service-period-panel contabilidad-period-panel patrimonial-period-panel";
            lblPeriodo.Text = "Configuración fiscal";
            lblAnioInicio.Text = "Año fiscal:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            int idCliente = ObtenerIdClienteAnexoPatrimonial();
            if (idCliente > 0)
            {
                using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.CLIENTES cli = contexto.CLIENTES.SingleOrDefault(c => c.codCliente == idCliente);
                    if (cli != null)
                    {
                        pnlAnexoPatrimonial.Attributes["data-cliente-ruc"] = cli.numeroIdentificacion ?? "";
                        pnlAnexoPatrimonial.Attributes["data-cliente-nombre"] = cli.nombreRazonSocial ?? "";
                        pnlAnexoPatrimonial.Attributes["data-cliente-tipo"] = cli.tipoIdentificacion ?? "R";
                    }
                }
            }

            if (txtAnioInicio.SelectedItem != null && !string.IsNullOrWhiteSpace(txtAnioInicio.SelectedValue))
            {
                pnlAnexoPatrimonial.Attributes["data-anio-fiscal"] = txtAnioInicio.SelectedValue;
            }
            else if (!string.IsNullOrWhiteSpace(txtAnioInicio.Text))
            {
                pnlAnexoPatrimonial.Attributes["data-anio-fiscal"] = txtAnioInicio.Text;
            }

            int idVenta = IdLineaCotizada > 0 ? IdLineaCotizada : v.validaNumInt(lblIdVenta.Text);
            if (idVenta > 0 && hfPatrimonialLoadedFor.Value != idVenta.ToString(CultureInfo.InvariantCulture))
            {
                string errorCarga;
                hfPatrimonialData.Value =
                    GestionTributaria.AnexoPatrimonialStore.Cargar(idVenta, out errorCarga);
                hfPatrimonialLoadedFor.Value = idVenta.ToString(CultureInfo.InvariantCulture);
                MostrarEstadoPatrimonial(errorCarga);
            }

            SincronizarContadoresAnexoPatrimonial(false);

            string errorTabla;
            if (!GestionTributaria.AnexoPatrimonialStore.TablaDisponible(out errorTabla))
            {
                MostrarEstadoPatrimonial(
                    "La estructura de datos del Anexo Patrimonial todavía no está instalada. " +
                    "Ejecute db/20260723_001_anexo_patrimonial.sql.");
            }
        }

        private void PersistirAnexoPatrimonialDespuesDeGuardar()
        {
            if (_patrimonialPersistenciaEvaluada)
                return;

            _patrimonialPersistenciaEvaluada = true;
            if (!_patrimonialGuardarSolicitado ||
                !_patrimonialActivoAntesDeGuardar ||
                string.IsNullOrWhiteSpace(_patrimonialPayloadAntesDeGuardar) ||
                _patrimonialIdServicioAntesDeGuardar <= 0)
            {
                return;
            }

            int idClienteServicio = 0;
            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                if (_patrimonialActualizarSolicitado && _patrimonialIdVentaAntesDeGuardar > 0)
                {
                    bool existe = contexto.GTCLIENTESSERVICIOS.Any(item =>
                        item.sec == _patrimonialIdVentaAntesDeGuardar &&
                        item.idServicio == _patrimonialIdServicioAntesDeGuardar);

                    if (existe)
                        idClienteServicio = _patrimonialIdVentaAntesDeGuardar;
                }
                else if (_patrimonialIdClienteAntesDeGuardar > 0)
                {
                    idClienteServicio = contexto.GTCLIENTESSERVICIOS
                        .Where(item =>
                            item.idCliente == _patrimonialIdClienteAntesDeGuardar &&
                            item.idServicio == _patrimonialIdServicioAntesDeGuardar &&
                            item.sec > _patrimonialMaxSecAntesDeGuardar)
                        .OrderByDescending(item => item.sec)
                        .Select(item => item.sec)
                        .FirstOrDefault();
                }
            }

            if (idClienteServicio <= 0)
                return;

            int idUsuario = Session["userId"] == null
                ? 0
                : Convert.ToInt32(Session["userId"], CultureInfo.InvariantCulture);

            string error;
            if (!GestionTributaria.AnexoPatrimonialStore.Guardar(
                idClienteServicio,
                idUsuario,
                _patrimonialPayloadAntesDeGuardar,
                out error))
            {
                MostrarEstadoPatrimonial(error);
                return;
            }

            hfPatrimonialLoadedFor.Value = idClienteServicio.ToString(CultureInfo.InvariantCulture);
        }

        protected void btnPatrimonialRecalcular_Click(object sender, EventArgs e)
        {
            if (!EsAnexoPatrimonialActivo())
                return;

            SincronizarContadoresAnexoPatrimonial(true);
        }

        private void SincronizarContadoresAnexoPatrimonial(bool recalcular)
        {
            IDictionary<string, int> conteos =
                GestionTributaria.AnexoPatrimonialStore.ContarPorCategoria(hfPatrimonialData.Value);

            txtCotParam1.Text = conteos["A"].ToString(CultureInfo.InvariantCulture);
            txtCotParam2.Text = conteos["B"].ToString(CultureInfo.InvariantCulture);
            txtCotParam3.Text = conteos["C"].ToString(CultureInfo.InvariantCulture);
            txtCotParam4.Text = conteos["D"].ToString(CultureInfo.InvariantCulture);
            txtCotParam5.Text = conteos["E"].ToString(CultureInfo.InvariantCulture);
            txtCotParam6.Text = conteos["F"].ToString(CultureInfo.InvariantCulture);
            txtCotParam7.Text = conteos["G"].ToString(CultureInfo.InvariantCulture);
            txtCotParam8.Text = conteos["H"].ToString(CultureInfo.InvariantCulture);
            txtCotParam9.Text = conteos["I"].ToString(CultureInfo.InvariantCulture);
            txtCotParam10.Text = MovimientosAnexoPatrimonial().ToString("0.##", CultureInfo.InvariantCulture);

            if (recalcular)
                CalcularCotizacionVariableSeleccionada();
        }

        private void MostrarEstadoPatrimonial(string mensaje)
        {
            lblPatrimonialEstado.Text = mensaje ?? string.Empty;
            lblPatrimonialEstado.Visible = !string.IsNullOrWhiteSpace(mensaje);
        }
    }
}
