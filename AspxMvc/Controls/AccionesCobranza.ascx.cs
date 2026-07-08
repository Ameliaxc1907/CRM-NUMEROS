using System;

namespace AspxMvc.Controls
{
    public partial class AccionesCobranza : System.Web.UI.UserControl
    {
        protected void Page_Load(object sender, EventArgs e)
        {
        }

        public string TipoGestion
        {
            get { return ddlTipoGestion.SelectedValue; }
            set { ddlTipoGestion.SelectedValue = value; }
        }

        public string Resultado
        {
            get { return ddlResultado.SelectedValue; }
            set { ddlResultado.SelectedValue = value; }
        }

        public string Observacion
        {
            get { return txtObservacion.Text.Trim(); }
        }

        public DateTime? ProximaFechaGestion
        {
            get
            {
                DateTime value;
                if (DateTime.TryParse(txtProximaFecha.Text, out value))
                    return value;
                return null;
            }
        }

        public string EvidenciaUrl
        {
            get { return txtEvidenciaUrl.Text.Trim(); }
        }

        public DateTime? FechaPromesa
        {
            get
            {
                DateTime value;
                if (DateTime.TryParse(txtFechaPromesa.Text, out value))
                    return value;
                return null;
            }
        }

        public decimal MontoPrometido
        {
            get
            {
                decimal value;
                decimal.TryParse(txtMontoPrometido.Text, out value);
                return value;
            }
        }

        public decimal MontoAcuerdo
        {
            get
            {
                decimal value;
                decimal.TryParse(txtMontoAcuerdo.Text, out value);
                return value;
            }
        }

        public decimal MontoInicial
        {
            get
            {
                decimal value;
                decimal.TryParse(txtMontoInicial.Text, out value);
                return value;
            }
        }

        public int NumeroCuotas
        {
            get
            {
                int value;
                int.TryParse(txtNumeroCuotas.Text, out value);
                return value;
            }
        }

        public DateTime? FechaRecordatorio
        {
            get
            {
                DateTime value;
                if (DateTime.TryParse(txtFechaRecordatorio.Text, out value))
                    return value;
                return null;
            }
        }

        public string AsuntoRecordatorio
        {
            get { return txtAsuntoRecordatorio.Text.Trim(); }
        }

        public void Limpiar()
        {
            ddlTipoGestion.SelectedIndex = 0;
            ddlResultado.SelectedIndex = 0;
            txtProximaFecha.Text = string.Empty;
            txtEvidenciaUrl.Text = string.Empty;
            txtObservacion.Text = string.Empty;
            txtFechaPromesa.Text = string.Empty;
            txtMontoPrometido.Text = string.Empty;
            txtMontoAcuerdo.Text = string.Empty;
            txtMontoInicial.Text = string.Empty;
            txtNumeroCuotas.Text = "1";
            txtFechaRecordatorio.Text = string.Empty;
            txtAsuntoRecordatorio.Text = string.Empty;
        }
    }
}
