using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Web.UI.WebControls;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        private static readonly Dictionary<string, string> DescripcionesServiciosLegales =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "DEMANDA", "Elaboración, presentación y patrocinio de procesos judiciales o administrativos." },
                { "ASESORIA LEGAL", "Análisis jurídico y acompañamiento especializado para casos concretos." },
                { "CONSULTA LEGAL", "Absolución de consultas verbales o escritas sin patrocinio." },
                { "TRAMITE LEGAL", "Gestión documental y trámites ante instituciones públicas o privadas." },
                { "CONTRATOS", "Elaboración, revisión o negociación de contratos civiles, comerciales o laborales." }
            };

        private bool EsLineaLegalSeleccionada()
        {
            string valor = ddlServicioLinea == null ? "" : ddlServicioLinea.SelectedValue;
            string texto = ddlServicioLinea == null || ddlServicioLinea.SelectedItem == null
                ? ""
                : ddlServicioLinea.SelectedItem.Text;
            string linea = NormalizarTextoLegal(valor + " " + texto);
            return linea.Contains("LEGAL");
        }

        private static string NormalizarTextoLegal(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return "";

            string normalizado = valor.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder resultado = new StringBuilder();
            foreach (char caracter in normalizado)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                    resultado.Append(caracter);
            }
            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }

        private decimal ObtenerPorcentajeRecargoLegal()
        {
            if (!EsLineaLegalSeleccionada() || ddlLegalPrioridad == null)
                return 0m;

            switch (ddlLegalPrioridad.SelectedValue)
            {
                case "ALTA":
                    return 25m;
                case "URGENTE":
                    return 50m;
                default:
                    return 0m;
            }
        }

        private decimal AplicarRecargoPrioridadLegal(decimal totalBase)
        {
            decimal porcentaje = ObtenerPorcentajeRecargoLegal();
            decimal recargo = decimal.Round(totalBase * porcentaje / 100m, 2);

            if (lblLegalRecargo != null)
            {
                lblLegalRecargo.Text = EsLineaLegalSeleccionada()
                    ? "Recargo por prioridad: " + porcentaje.ToString("0", CultureInfo.InvariantCulture) + "% ($" + recargo.ToString("0.00") + ")"
                    : "";
            }

            return decimal.Round(totalBase + recargo, 2);
        }

        private void ConfigurarPanelLegal()
        {
            if (pnlLegal == null)
                return;

            bool visible = EsLineaLegalSeleccionada();
            pnlLegal.Visible = visible;
            if (!visible)
            {
                if (lblLegalRecargo != null)
                    lblLegalRecargo.Text = "";
                return;
            }

            if (dtpLegalFecha.SelectedDate == null)
                dtpLegalFecha.SelectedDate = DateTime.Today;

            pnlLegalOtroAbogado.Visible = ddlLegalResponsable.SelectedValue == "OTRO";
            pnlLegalOtroSubservicio.Visible = ddlLegalSubservicio.SelectedValue == "OTRO";

            string servicio = ddlServicios.SelectedItem == null ? "" : NormalizarTextoLegal(ddlServicios.SelectedItem.Text);
            string descripcion;
            lblLegalDescripcionServicio.Text = DescripcionesServiciosLegales.TryGetValue(servicio, out descripcion)
                ? descripcion
                : "Seleccione un servicio legal para consultar su alcance.";
        }

        private void LimpiarCamposLegales()
        {
            if (ddlLegalArea != null && ddlLegalArea.Items.Count > 0)
                ddlLegalArea.SelectedIndex = 0;
            if (ddlLegalSubservicio != null && ddlLegalSubservicio.Items.Count > 0)
                ddlLegalSubservicio.SelectedIndex = 0;
            if (txtLegalOtroSubservicio != null)
                txtLegalOtroSubservicio.Text = "";
            if (ddlLegalPrioridad != null && ddlLegalPrioridad.Items.Count > 0)
                ddlLegalPrioridad.SelectedIndex = 0;
            if (ddlLegalResponsable != null && ddlLegalResponsable.Items.Count > 0)
                ddlLegalResponsable.SelectedIndex = 0;
            if (txtLegalOtroAbogado != null)
                txtLegalOtroAbogado.Text = "";
            if (dtpLegalFecha != null)
                dtpLegalFecha.SelectedDate = DateTime.Today;
            if (ddlLegalTipoCosto != null && ddlLegalTipoCosto.Items.Count > 0)
                ddlLegalTipoCosto.SelectedIndex = 0;
            if (pnlLegalOtroAbogado != null)
                pnlLegalOtroAbogado.Visible = false;
            if (pnlLegalOtroSubservicio != null)
                pnlLegalOtroSubservicio.Visible = false;
            if (lblLegalRecargo != null)
                lblLegalRecargo.Text = "";
            if (lblLegalDescripcionServicio != null)
                lblLegalDescripcionServicio.Text = "Seleccione un servicio legal para consultar su alcance.";
            if (pnlLegal != null)
                pnlLegal.Visible = EsLineaLegalSeleccionada();
        }

        private string ObtenerSubservicioLegal()
        {
            if (ddlLegalSubservicio.SelectedValue != "OTRO")
                return "";
            return (txtLegalOtroSubservicio.Text ?? "").Trim();
        }

        private bool ValidarDatosLegales()
        {
            if (!EsLineaLegalSeleccionada())
                return true;

            if (ddlLegalArea.SelectedIndex <= 0)
            {
                mostrarMensaje("SELECCIONE EL ÁREA DEL SERVICIO LEGAL");
                return false;
            }
            if (ddlLegalSubservicio.SelectedValue == "OTRO" && string.IsNullOrWhiteSpace(txtLegalOtroSubservicio.Text))
            {
                mostrarMensaje("INGRESE EL NOMBRE DEL SUBSERVICIO LEGAL");
                return false;
            }
            if (ddlLegalPrioridad.SelectedIndex <= 0)
            {
                mostrarMensaje("SELECCIONE LA PRIORIDAD DEL SERVICIO LEGAL");
                return false;
            }
            if (ddlLegalResponsable.SelectedIndex <= 0)
            {
                mostrarMensaje("SELECCIONE EL RESPONSABLE LEGAL");
                return false;
            }
            if (ddlLegalResponsable.SelectedValue == "OTRO" && string.IsNullOrWhiteSpace(txtLegalOtroAbogado.Text))
            {
                mostrarMensaje("INGRESE EL NOMBRE DEL ABOGADO RESPONSABLE");
                return false;
            }
            if (dtpLegalFecha.SelectedDate == null)
            {
                mostrarMensaje("SELECCIONE LA FECHA DEL SERVICIO LEGAL");
                return false;
            }
            if (ddlLegalTipoCosto.SelectedIndex <= 0)
            {
                mostrarMensaje("SELECCIONE EL TIPO DE COSTO DEL SERVICIO LEGAL");
                return false;
            }
            if (v.validaNum(txtValorSolicitar.Text) <= 0m)
            {
                mostrarMensaje("INGRESE EL PRECIO BASE DEL SERVICIO LEGAL");
                return false;
            }
            return true;
        }

        protected void ddlLegalPrioridad_SelectedIndexChanged(object sender, EventArgs e)
        {
            ConfigurarPanelLegal();
            calculoTotal();
        }

        protected void ddlLegalResponsable_SelectedIndexChanged(object sender, EventArgs e)
        {
            ConfigurarPanelLegal();
        }

        protected void ddlLegalSubservicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            ConfigurarPanelLegal();
        }

        private void CompletarDetalleLegal(VentaServicioPendiente pendiente)
        {
            pendiente.EsLegal = EsLineaLegalSeleccionada();
            if (!pendiente.EsLegal)
                return;

            pendiente.AreaLegal = ddlLegalArea.SelectedValue;
            pendiente.SubservicioLegal = ObtenerSubservicioLegal();
            pendiente.PrioridadLegal = ddlLegalPrioridad.SelectedValue;
            pendiente.RecargoLegal = ObtenerPorcentajeRecargoLegal();
            pendiente.ResponsableLegal = ddlLegalResponsable.SelectedValue;
            pendiente.OtroAbogadoLegal = ddlLegalResponsable.SelectedValue == "OTRO"
                ? (txtLegalOtroAbogado.Text ?? "").Trim()
                : "";
            pendiente.FechaLegal = dtpLegalFecha.SelectedDate;
            pendiente.TipoCostoLegal = ddlLegalTipoCosto.SelectedValue;
        }

        private static void AgregarParametro(DbCommand comando, string nombre, object valor)
        {
            DbParameter parametro = comando.CreateParameter();
            parametro.ParameterName = nombre;
            parametro.Value = valor ?? DBNull.Value;
            comando.Parameters.Add(parametro);
        }

        private static void GuardarDetalleLegal(DbConnection conexion, DbTransaction transaccion, int idClienteServicio, VentaServicioPendiente detalle)
        {
            using (DbCommand comando = conexion.CreateCommand())
            {
                comando.Transaction = transaccion;
                comando.CommandText = @"
MERGE dbo.GTCLIENTESSERVICIOSLEGAL WITH (HOLDLOCK) AS destino
USING (SELECT @IdClienteServicio AS IdClienteServicio) AS origen
ON destino.IdClienteServicio = origen.IdClienteServicio
WHEN MATCHED THEN UPDATE SET
    AreaServicio = @AreaServicio,
    Subservicio = @Subservicio,
    Prioridad = @Prioridad,
    RecargoPorcentaje = @RecargoPorcentaje,
    ResponsableLegal = @ResponsableLegal,
    OtroAbogado = @OtroAbogado,
    FechaLegal = @FechaLegal,
    TipoCosto = @TipoCosto,
    FechaActualizacion = GETDATE()
WHEN NOT MATCHED THEN INSERT
    (IdClienteServicio, AreaServicio, Subservicio, Prioridad, RecargoPorcentaje, ResponsableLegal, OtroAbogado, FechaLegal, TipoCosto, FechaRegistro, FechaActualizacion)
VALUES
    (@IdClienteServicio, @AreaServicio, @Subservicio, @Prioridad, @RecargoPorcentaje, @ResponsableLegal, @OtroAbogado, @FechaLegal, @TipoCosto, GETDATE(), GETDATE());";
                AgregarParametro(comando, "@IdClienteServicio", idClienteServicio);
                AgregarParametro(comando, "@AreaServicio", detalle.AreaLegal);
                AgregarParametro(comando, "@Subservicio", string.IsNullOrWhiteSpace(detalle.SubservicioLegal) ? (object)DBNull.Value : detalle.SubservicioLegal);
                AgregarParametro(comando, "@Prioridad", detalle.PrioridadLegal);
                AgregarParametro(comando, "@RecargoPorcentaje", detalle.RecargoLegal);
                AgregarParametro(comando, "@ResponsableLegal", detalle.ResponsableLegal);
                AgregarParametro(comando, "@OtroAbogado", string.IsNullOrWhiteSpace(detalle.OtroAbogadoLegal) ? (object)DBNull.Value : detalle.OtroAbogadoLegal);
                AgregarParametro(comando, "@FechaLegal", detalle.FechaLegal.Value.Date);
                AgregarParametro(comando, "@TipoCosto", detalle.TipoCostoLegal);
                comando.ExecuteNonQuery();
            }
        }

        private void GuardarDetalleLegalFueraDeLote(int idClienteServicio)
        {
            VentaServicioPendiente detalle = new VentaServicioPendiente();
            CompletarDetalleLegal(detalle);

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = contexto.Database.BeginTransaction())
            {
                if (detalle.EsLegal)
                {
                    GuardarDetalleLegal(contexto.Database.Connection, transaccion.UnderlyingTransaction, idClienteServicio, detalle);
                }
                else
                {
                    using (DbCommand comando = contexto.Database.Connection.CreateCommand())
                    {
                        comando.Transaction = transaccion.UnderlyingTransaction;
                        comando.CommandText = "DELETE FROM dbo.GTCLIENTESSERVICIOSLEGAL WHERE IdClienteServicio = @IdClienteServicio";
                        AgregarParametro(comando, "@IdClienteServicio", idClienteServicio);
                        comando.ExecuteNonQuery();
                    }
                }
                transaccion.Commit();
            }
        }

        private void CargarDetalleLegal(int idClienteServicio)
        {
            ConfigurarPanelLegal();
            if (!EsLineaLegalSeleccionada())
                return;

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                contexto.Database.Connection.Open();
                using (DbCommand comando = contexto.Database.Connection.CreateCommand())
                {
                    comando.CommandText = @"SELECT AreaServicio, Subservicio, Prioridad, ResponsableLegal, OtroAbogado, FechaLegal, TipoCosto
FROM dbo.GTCLIENTESSERVICIOSLEGAL WHERE IdClienteServicio = @IdClienteServicio";
                    AgregarParametro(comando, "@IdClienteServicio", idClienteServicio);
                    using (DbDataReader lector = comando.ExecuteReader())
                    {
                        if (!lector.Read())
                            return;

                        SeleccionarValor(ddlLegalArea, Convert.ToString(lector["AreaServicio"]));
                        string subservicio = lector["Subservicio"] == DBNull.Value ? "" : Convert.ToString(lector["Subservicio"]);
                        ddlLegalSubservicio.SelectedValue = string.IsNullOrWhiteSpace(subservicio) ? "" : "OTRO";
                        txtLegalOtroSubservicio.Text = subservicio;
                        SeleccionarValor(ddlLegalPrioridad, Convert.ToString(lector["Prioridad"]));
                        SeleccionarValor(ddlLegalResponsable, Convert.ToString(lector["ResponsableLegal"]));
                        txtLegalOtroAbogado.Text = lector["OtroAbogado"] == DBNull.Value ? "" : Convert.ToString(lector["OtroAbogado"]);
                        dtpLegalFecha.SelectedDate = Convert.ToDateTime(lector["FechaLegal"]);
                        SeleccionarValor(ddlLegalTipoCosto, Convert.ToString(lector["TipoCosto"]));
                    }
                }
            }
            ConfigurarPanelLegal();
            calculoTotal();
        }

        private static void SeleccionarValor(DropDownList lista, string valor)
        {
            ListItem item = lista.Items.FindByValue(valor);
            if (item != null)
                lista.SelectedValue = valor;
        }
    }
}
