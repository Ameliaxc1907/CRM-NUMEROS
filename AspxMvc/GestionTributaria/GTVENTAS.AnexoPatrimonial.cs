using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        protected Panel pnlAnexoPatrimonial;
        protected HiddenField hfPatrimonialData;
        protected HiddenField hfPatrimonialLoadedFor;
        protected Button btnPatrimonialRecalcular;
        protected Label lblPatrimonialEstado;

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
            bool activo = EsAnexoPatrimonialActivo();
            pnlAnexoPatrimonial.Visible = activo;
            if (!activo)
                return;

            pnlCotizacionParametros.Visible = false;
            lblPeriodo.Text = "Configuración fiscal";
            lblAnioInicio.Text = "Año fiscal:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            int idVenta = v.validaNumInt(lblIdVenta.Text);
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

        private void GuardarDetallesAnexoPatrimonial(int idClienteServicio)
        {
            if (!EsAnexoPatrimonialActivo())
                return;

            int idUsuario = Session["userId"] == null ? 0 : Convert.ToInt32(Session["userId"], CultureInfo.InvariantCulture);
            string error;
            if (!GestionTributaria.AnexoPatrimonialStore.Guardar(
                idClienteServicio, idUsuario, hfPatrimonialData.Value, out error))
            {
                MostrarEstadoPatrimonial(error);
            }
            else
            {
                hfPatrimonialLoadedFor.Value = idClienteServicio.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void MostrarEstadoPatrimonial(string mensaje)
        {
            lblPatrimonialEstado.Text = mensaje ?? string.Empty;
            lblPatrimonialEstado.Visible = !string.IsNullOrWhiteSpace(mensaje);
        }
    }
}
