using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class GTVENTASEDICION
    {
        private static readonly decimal[] TarifasAnexoGastosPersonales = { 35m, 38m, 43m, 60m };
        private static readonly string[] RequisitosAnexoRelacionDependencia =
        {
            "Información de los ingresos de los empleados",
            "Información de IESS",
            "Información de Décimos, Utilidades",
            "Información de discapacidad"
        };

        protected Panel pnlDeclaracionIva;
        protected RadioButtonList rblDeclaracionIvaPeriodicidad;
        protected TextBox txtDeclaracionIvaMovimientos;

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            CargarAniosServicio();
        }

        protected override void OnPreLoad(EventArgs e)
        {
            AsegurarRequisitosAnexoRelacionDependencia();

            string destinoPostback = Request.Form["__EVENTTARGET"] ?? string.Empty;
            if (IsPostBack
                && string.Equals(destinoPostback, ddlServicios.UniqueID, StringComparison.Ordinal))
            {
                if (EsAnexoRelacionDependenciaSeleccionado())
                    PrepararEdicionAnexoRelacionDependencia(true);
                else if (EsDeclaracionIvaSeleccionada())
                    PrepararEdicionDeclaracionIva(true);
            }

            base.OnPreLoad(e);
        }

        protected override void OnPreRender(EventArgs e)
        {
            bool requisitosAgregados = AsegurarRequisitosAnexoRelacionDependencia();
            if (requisitosAgregados && txtNombreC.Entries.Count > 0)
                cargaCamposRequisitos();

            PrepararEdicionAnexoGastosPersonales();
            PrepararEdicionAnexoRelacionDependencia(false);
            PrepararEdicionDeclaracionIva(false);
            PrepararAnexoPatrimonialEnPreRender();
            base.OnPreRender(e);
        }

        private bool EsAnexoGastosPersonalesSeleccionado()
        {
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio == 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTSERVICIOS servicio = contexto.GTSERVICIOS.SingleOrDefault(item => item.idServicio == idServicio);
                if (servicio == null)
                    return false;

                string nombre = (servicio.descripcion ?? string.Empty).ToUpperInvariant();
                return nombre.Contains("ANEXO")
                    && nombre.Contains("GASTOS")
                    && nombre.Contains("PERSONALES");
            }
        }

        private bool EsAnexoRelacionDependenciaSeleccionado()
        {
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio == 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTSERVICIOS servicio = contexto.GTSERVICIOS.SingleOrDefault(item => item.idServicio == idServicio);
                if (servicio == null)
                    return false;

                string nombre = (servicio.descripcion ?? string.Empty).ToUpperInvariant()
                    .Replace("Á", "A")
                    .Replace("É", "E")
                    .Replace("Í", "I")
                    .Replace("Ó", "O")
                    .Replace("Ú", "U");
                return nombre.Contains("ANEXO")
                    && nombre.Contains("RELACION")
                    && nombre.Contains("DEPENDENCIA");
            }
        }

        private void PrepararEdicionAnexoGastosPersonales()
        {
            bool esAnexo = EsAnexoGastosPersonalesSeleccionado();
            pnlAnexoGastos.Visible = esAnexo;
            if (!esAnexo)
            {
                ddlAnexoGastosPlan.Items.Clear();
                return;
            }

            lblPeriodo.Text = "Año fiscal";
            lblAnioInicio.Text = "Seleccione el año:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            if (ddlAnexoGastosPlan.Items.Count > 0)
                return;

            decimal valorActual = v.validaNum(txtValorSolicitar.Text);
            ddlAnexoGastosPlan.Items.Add(new ListItem("Básica · 0 cargas", "35"));
            ddlAnexoGastosPlan.Items.Add(new ListItem("Intermedia · 1 a 3 cargas", "38"));
            ddlAnexoGastosPlan.Items.Add(new ListItem("Completa · 4 a 5 cargas", "43"));
            ddlAnexoGastosPlan.Items.Add(new ListItem("Especial · enfermedad", "60"));

            decimal tarifaCoincidente = TarifasAnexoGastosPersonales.FirstOrDefault(tarifa => tarifa == valorActual);
            if (tarifaCoincidente > 0m)
            {
                ddlAnexoGastosPlan.SelectedValue = tarifaCoincidente.ToString("0.##", CultureInfo.InvariantCulture);
                return;
            }

            if (valorActual > 0m)
            {
                string valorAnterior = valorActual.ToString("0.##", CultureInfo.InvariantCulture);
                ddlAnexoGastosPlan.Items.Insert(0,
                    new ListItem("Valor anterior · $" + valorActual.ToString("0.00") + " (seleccione un plan para actualizar)", valorAnterior));
                ddlAnexoGastosPlan.SelectedIndex = 0;
                return;
            }

            ddlAnexoGastosPlan.SelectedValue = "35";
            txtValorSolicitar.Text = "35";
            calculoTotal();
        }

        private void PrepararEdicionAnexoRelacionDependencia(bool reiniciar)
        {
            bool esRelacionDependencia = EsAnexoRelacionDependenciaSeleccionado();
            pnlRelacionDependencia.Visible = esRelacionDependencia;
            pnlRelacionDependenciaAyuda.Visible = esRelacionDependencia;
            if (!esRelacionDependencia)
                return;

            pnlAnexoGastos.Visible = false;

            int empleados = reiniciar ? 1 : v.validaNumInt(txtRelacionDependenciaEmpleados.Text);
            if (empleados < 1)
            {
                decimal valorActual = v.validaNum(txtValorSolicitar.Text);
                empleados = valorActual > 20m
                    ? Math.Max(1, (int)Math.Ceiling(valorActual / 10m))
                    : 1;
            }

            txtRelacionDependenciaEmpleados.Text = empleados.ToString();

            lblPeriodo.Text = "Año fiscal";
            lblAnioInicio.Text = "Seleccione el año:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            if (reiniciar)
                AplicarTarifaRelacionDependenciaEdicion();
        }

        protected void relacionDependenciaEmpleados_Changed(object sender, EventArgs e)
        {
            AplicarTarifaRelacionDependenciaEdicion();
        }

        private void AplicarTarifaRelacionDependenciaEdicion()
        {
            int empleados = Math.Max(1, v.validaNumInt(txtRelacionDependenciaEmpleados.Text));
            txtRelacionDependenciaEmpleados.Text = empleados.ToString();
            decimal precio = Math.Max(20m, empleados * 10m);
            txtValorSolicitar.Text = precio.ToString("0.##");
            calculoTotal();
        }

        private bool EsDeclaracionIvaSeleccionada()
        {
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio == 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTSERVICIOS servicio = contexto.GTSERVICIOS.SingleOrDefault(item => item.idServicio == idServicio);
                if (servicio == null)
                    return false;

                string nombre = NormalizarTextoServicioEdicion(servicio.descripcion);
                return nombre.Contains("DECLARACION") && nombre.Contains("IVA");
            }
        }

        private string NormalizarTextoServicioEdicion(string texto)
        {
            return (texto ?? string.Empty).ToUpperInvariant()
                .Replace("Á", "A")
                .Replace("É", "E")
                .Replace("Í", "I")
                .Replace("Ó", "O")
                .Replace("Ú", "U");
        }

        private void PrepararEdicionDeclaracionIva(bool reiniciar)
        {
            bool esDeclaracionIva = EsDeclaracionIvaSeleccionada();
            pnlDeclaracionIva.Visible = esDeclaracionIva;
            pnlPeriodosContenedor.CssClass = esDeclaracionIva
                ? "period-box service-period-panel declaration-iva-period-panel"
                : "period-box service-period-panel";

            if (!esDeclaracionIva)
                return;

            pnlAnexoGastos.Visible = false;
            pnlRelacionDependencia.Visible = false;

            int idVenta = v.validaNumInt(lblIdVenta.Text);
            string ventaCargada = Convert.ToString(ViewState["DeclaracionIvaVentaCargada"]);
            if (reiniciar)
            {
                txtDeclaracionIvaMovimientos.Text = "30";
                ViewState["DeclaracionIvaVentaCargada"] = idVenta.ToString();
            }
            else if (idVenta > 0 && ventaCargada != idVenta.ToString())
            {
                txtDeclaracionIvaMovimientos.Text = ObtenerMovimientosDeclaracionIvaGuardados(idVenta).ToString();
                ViewState["DeclaracionIvaVentaCargada"] = idVenta.ToString();
            }

            string periodicidad = ObtenerPeriodicidadDeclaracionIvaEdicion();
            if (rblDeclaracionIvaPeriodicidad.Items.FindByValue(periodicidad) != null)
                rblDeclaracionIvaPeriodicidad.SelectedValue = periodicidad;

            int movimientos = Math.Max(0, v.validaNumInt(txtDeclaracionIvaMovimientos.Text));
            txtDeclaracionIvaMovimientos.Text = movimientos.ToString();
            SeleccionarPeriodicidadPersistidaEdicion(periodicidad);

            lblPeriodo.Text = "Período de declaración";
            lblMesInicio.Text = "Mes";
            lblAnioInicio.Text = "Año";
            lblPeriodo.Visible = true;
            lblMesInicio.Visible = true;
            lblAnioInicio.Visible = true;
            ddlMesInicio.Visible = true;
            txtAnioInicio.Visible = true;

            lblHasta.Visible = false;
            lblMesHasta.Visible = false;
            lblAnioHasta.Visible = false;
            ddlMesFinal.Visible = false;
            txtAnioFinal.Visible = false;

            if (reiniciar)
                AplicarTarifaDeclaracionIvaEdicion();
        }

        private string ObtenerPeriodicidadDeclaracionIvaEdicion()
        {
            if (!string.IsNullOrWhiteSpace(rblDeclaracionIvaPeriodicidad.SelectedValue))
                return rblDeclaracionIvaPeriodicidad.SelectedValue;

            if (ddlPeriodicidad.SelectedItem != null)
            {
                string periodicidad = NormalizarTextoServicioEdicion(ddlPeriodicidad.SelectedItem.Text);
                if (periodicidad.Contains("SEMESTRAL"))
                    return "SEMESTRAL";
                if (periodicidad.Contains("OCASIONAL") || periodicidad.Contains("ANUAL"))
                    return "OCASIONAL";
            }

            return "MENSUAL";
        }

        private void SeleccionarPeriodicidadPersistidaEdicion(string periodicidad)
        {
            ListItem coincidencia = ddlPeriodicidad.Items.Cast<ListItem>()
                .FirstOrDefault(item => NormalizarTextoServicioEdicion(item.Text).Contains(periodicidad));

            if (coincidencia == null && periodicidad == "OCASIONAL")
            {
                coincidencia = ddlPeriodicidad.Items.Cast<ListItem>()
                    .FirstOrDefault(item => NormalizarTextoServicioEdicion(item.Text).Contains("ANUAL"));
            }

            if (coincidencia != null)
                ddlPeriodicidad.SelectedValue = coincidencia.Value;
        }

        private int ObtenerMovimientosDeclaracionIvaGuardados(int idVenta)
        {
            if (idVenta <= 0)
                return 30;

            try
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                DataTable tabla = sql.EjecutarConsulta(
                    "select isnull(cantidad,30) cantidad from GTCLIENTESSERVICIOS where sec = " + idVenta,
                    null).Tables[0];
                if (tabla.Rows.Count == 0)
                    return 30;

                int movimientos = v.validaNumInt(tabla.Rows[0]["cantidad"].ToString());
                return movimientos >= 0 ? movimientos : 30;
            }
            catch
            {
                return 30;
            }
        }

        private void AplicarTarifaDeclaracionIvaEdicion()
        {
            string periodicidad = string.IsNullOrWhiteSpace(rblDeclaracionIvaPeriodicidad.SelectedValue)
                ? "MENSUAL"
                : rblDeclaracionIvaPeriodicidad.SelectedValue;
            int movimientos = Math.Max(0, v.validaNumInt(txtDeclaracionIvaMovimientos.Text));
            decimal precio;

            if (periodicidad == "MENSUAL")
            {
                if (movimientos == 0)
                    precio = 5m;
                else if (movimientos < 30)
                    precio = 15m;
                else
                    precio = movimientos * 0.5m;
            }
            else
            {
                if (movimientos == 0)
                    precio = 10m;
                else if (movimientos <= 30)
                    precio = 30m;
                else if (movimientos <= 100)
                    precio = Math.Max(30m, movimientos * 0.8m);
                else
                    precio = Math.Max(30m, movimientos * 0.3m);
            }

            txtDeclaracionIvaMovimientos.Text = movimientos.ToString();
            SeleccionarPeriodicidadPersistidaEdicion(periodicidad);
            txtValorSolicitar.Text = precio.ToString("0.##");
            calculoTotal();
        }

        protected void declaracionIva_Changed(object sender, EventArgs e)
        {
            if (!EsDeclaracionIvaSeleccionada())
                return;

            AplicarTarifaDeclaracionIvaEdicion();
        }

        protected void RadGrid_ItemDataBoundDeclaracionIva(object sender, GridItemEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            if (item == null || item.DataItem == null)
                return;

            string servicio = Convert.ToString(DataBinder.Eval(item.DataItem, "SERVICIO"));
            string periodicidad = Convert.ToString(DataBinder.Eval(item.DataItem, "periodicidad"));
            string nombreNormalizado = NormalizarTextoServicioEdicion(servicio);
            string periodicidadNormalizada = NormalizarTextoServicioEdicion(periodicidad);

            if (nombreNormalizado.Contains("DECLARACION")
                && nombreNormalizado.Contains("IVA")
                && (periodicidadNormalizada.Contains("ANUAL") || periodicidadNormalizada.Contains("OCASIONAL")))
            {
                item["periodicidad"].Text = "Ocasional";
            }
        }

        private void CargarAniosServicio()
        {
            if (txtAnioInicio.Items.Count > 0)
                return;

            txtAnioInicio.Items.Add(new ListItem("Seleccione el año", string.Empty));
            txtAnioFinal.Items.Add(new ListItem("Seleccione el año", string.Empty));
            for (int anio = DateTime.Today.Year + 10; anio >= 1990; anio--)
            {
                string valor = anio.ToString();
                txtAnioInicio.Items.Add(new ListItem(valor, valor));
                txtAnioFinal.Items.Add(new ListItem(valor, valor));
            }
        }

        private bool AsegurarRequisitosAnexoRelacionDependencia()
        {
            if (!EsAnexoRelacionDependenciaSeleccionado())
                return false;

            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTSERVICIOS servicio = contexto.GTSERVICIOS.SingleOrDefault(item => item.idServicio == idServicio);
                if (servicio == null)
                    return false;

                bool cambios = false;
                if (servicio.anioDesde != true)
                {
                    servicio.anioDesde = true;
                    cambios = true;
                }

                foreach (string descripcion in RequisitosAnexoRelacionDependencia)
                {
                    Datos.GTSERVICIOREQUISITOS requisito = contexto.GTSERVICIOREQUISITOS
                        .FirstOrDefault(item => item.tipo == "NATURAL" && item.requisito == descripcion);
                    if (requisito == null)
                    {
                        requisito = new Datos.GTSERVICIOREQUISITOS
                        {
                            requisito = descripcion,
                            tipo = "NATURAL"
                        };
                        contexto.GTSERVICIOREQUISITOS.Add(requisito);
                        contexto.SaveChanges();
                        cambios = true;
                    }

                    string idRequisito = requisito.sec.ToString();
                    bool enlazado = contexto.GTSERVICIOSAREAS.Any(item =>
                        item.idServicio == idServicio
                        && item.tipo == "requisito"
                        && item.area == idRequisito);
                    if (!enlazado)
                    {
                        contexto.GTSERVICIOSAREAS.Add(new Datos.GTSERVICIOSAREAS
                        {
                            idServicio = idServicio,
                            area = idRequisito,
                            tipo = "requisito"
                        });
                        cambios = true;
                    }
                }

                contexto.SaveChanges();
                return cambios;
            }
        }

        protected void anexoGastosPlan_Changed(object sender, EventArgs e)
        {
            if (!EsAnexoGastosPersonalesSeleccionado())
                return;

            txtValorSolicitar.Text = ddlAnexoGastosPlan.SelectedValue;
            calculoTotal();
        }
    }
}
