using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class GTVENTASEDICION
    {
        private bool _patrimonialGuardarSolicitado;
        private bool _patrimonialActivoAntesDeGuardar;
        private bool _patrimonialPersistenciaEvaluada;
        private string _patrimonialPayloadAntesDeGuardar;
        private int _patrimonialIdVentaAntesDeGuardar;
        private int _patrimonialIdServicioAntesDeGuardar;

        protected override void OnLoad(EventArgs e)
        {
            CapturarContextoAnexoPatrimonial();
            base.OnLoad(e);
        }

        private void CapturarContextoAnexoPatrimonial()
        {
            _patrimonialGuardarSolicitado =
                FueInvocadoAnexoPatrimonial(Button2) ||
                FueInvocadoAnexoPatrimonial(Button3) ||
                FueInvocadoAnexoPatrimonial(Button4);

            if (!_patrimonialGuardarSolicitado)
                return;

            _patrimonialActivoAntesDeGuardar = EsAnexoPatrimonialActivo();
            if (!_patrimonialActivoAntesDeGuardar)
                return;

            _patrimonialPayloadAntesDeGuardar = hfPatrimonialData.Value;
            _patrimonialIdVentaAntesDeGuardar = v.validaNumInt(lblIdVenta.Text);
            _patrimonialIdServicioAntesDeGuardar = v.validaNumInt(ddlServicios.SelectedValue);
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

        private int ObtenerIdClienteAnexoPatrimonial()
        {
            if (txtNombreC.Entries.Count > 0)
                return v.validaNumInt(txtNombreC.Entries[0].Value);

            return v.validaNumInt(lblIdCliente.Text);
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

            pnlAnexoGastos.Visible = false;
            pnlPeriodosContenedor.Visible = true;
            pnlPeriodosContenedor.CssClass = "period-box service-period-panel patrimonial-period-panel";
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

            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (idVenta > 0 && hfPatrimonialLoadedFor.Value != idVenta.ToString(CultureInfo.InvariantCulture))
            {
                string errorCarga;
                hfPatrimonialData.Value = AnexoPatrimonialStore.Cargar(idVenta, out errorCarga);
                hfPatrimonialLoadedFor.Value = idVenta.ToString(CultureInfo.InvariantCulture);
                MostrarEstadoPatrimonial(errorCarga);
            }

            string errorTabla;
            if (!AnexoPatrimonialStore.TablaDisponible(out errorTabla))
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
                _patrimonialIdVentaAntesDeGuardar <= 0 ||
                _patrimonialIdServicioAntesDeGuardar <= 0 ||
                string.IsNullOrWhiteSpace(_patrimonialPayloadAntesDeGuardar))
            {
                return;
            }

            bool existe;
            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                existe = contexto.GTCLIENTESSERVICIOS.Any(item =>
                    item.sec == _patrimonialIdVentaAntesDeGuardar &&
                    item.idServicio == _patrimonialIdServicioAntesDeGuardar);
            }

            if (!existe)
                return;

            int idUsuario = Session["userId"] == null
                ? 0
                : Convert.ToInt32(Session["userId"], CultureInfo.InvariantCulture);

            string error;
            if (!AnexoPatrimonialStore.Guardar(
                _patrimonialIdVentaAntesDeGuardar,
                idUsuario,
                _patrimonialPayloadAntesDeGuardar,
                out error))
            {
                MostrarEstadoPatrimonial(error);
                return;
            }

            hfPatrimonialLoadedFor.Value =
                _patrimonialIdVentaAntesDeGuardar.ToString(CultureInfo.InvariantCulture);
        }

        protected void btnPatrimonialRecalcular_Click(object sender, EventArgs e)
        {
            if (!EsAnexoPatrimonialActivo())
                return;

            RecalcularAnexoPatrimonial();
        }

        private void RecalcularAnexoPatrimonial()
        {
            IDictionary<string, int> conteos =
                AnexoPatrimonialStore.ContarPorCategoria(hfPatrimonialData.Value);

            decimal movimientos =
                (conteos["A"] * 4m) +
                (conteos["B"] * 6m) +
                (conteos["C"] * 6m) +
                (conteos["D"] * 3m) +
                (conteos["E"] * 4m) +
                (conteos["F"] * 4m) +
                (conteos["G"] * 8m) +
                (conteos["H"] * 4m) +
                (conteos["I"] * 10m);

            decimal precio = Math.Max(60m, movimientos * 0.8m);
            txtValorSolicitar.Text = precio.ToString("0.##", CultureInfo.InvariantCulture);
            calculoTotal();
        }

        private void MostrarEstadoPatrimonial(string mensaje)
        {
            lblPatrimonialEstado.Text = mensaje ?? string.Empty;
            lblPatrimonialEstado.Visible = !string.IsNullOrWhiteSpace(mensaje);
        }
    }
}
