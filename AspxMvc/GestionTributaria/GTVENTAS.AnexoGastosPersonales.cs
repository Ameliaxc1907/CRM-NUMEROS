using System;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc
{
    public partial class GTVENTAS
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
            base.OnPreLoad(e);
        }

        protected override void OnPreRender(EventArgs e)
        {
            bool requisitosAgregados = AsegurarRequisitosAnexoRelacionDependencia();
            if (requisitosAgregados && txtNombreC.Entries.Count > 0)
                cargaCamposRequisitos();

            AplicarPresentacionAnexoGastosPersonales();
            PrepararAnexoRelacionDependencia();
            PrepararDeclaracionIva();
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

                string nombre = NormalizarTextoCotizacion(servicio.descripcion);
                return ServicioEs(nombre, "ANEXO", "RELACION", "DEPENDENCIA");
            }
        }

        private void AplicarPresentacionAnexoGastosPersonales()
        {
            if (!EsAnexoGastosPersonalesSeleccionado())
                return;

            decimal tarifaSeleccionada = v.validaNum(ddlCotParam1.SelectedValue);
            if (!TarifasAnexoGastosPersonales.Contains(tarifaSeleccionada))
                tarifaSeleccionada = v.validaNum(txtValorSolicitar.Text);
            if (!TarifasAnexoGastosPersonales.Contains(tarifaSeleccionada))
                tarifaSeleccionada = TarifasAnexoGastosPersonales[0];

            pnlCotizacionParametros.Visible = true;
            lblCotizacionParametrosTitulo.Text = "Configuración del servicio";
            lblCotParam1.Text = "Tipo de servicio / plan";
            lblCotParam1.Visible = true;

            ddlCotParam1.Items.Clear();
            ddlCotParam1.Items.Add(new ListItem("Básica · 0 cargas", FormatoCotizacion(35m)));
            ddlCotParam1.Items.Add(new ListItem("Intermedia · 1 a 3 cargas", FormatoCotizacion(38m)));
            ddlCotParam1.Items.Add(new ListItem("Completa · 4 a 5 cargas", FormatoCotizacion(43m)));
            ddlCotParam1.Items.Add(new ListItem("Especial · enfermedad", FormatoCotizacion(60m)));
            ddlCotParam1.SelectedValue = FormatoCotizacion(tarifaSeleccionada);
            ddlCotParam1.Visible = true;

            lblCotParam2.Visible = false;
            ddlCotParam2.Items.Clear();
            ddlCotParam2.Visible = false;

            lblPeriodo.Text = "Año fiscal";
            lblAnioInicio.Text = "Seleccione el año:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            txtValorSolicitar.Text = FormatoCotizacion(tarifaSeleccionada);
            calculoTotal();
        }

        private void PrepararAnexoRelacionDependencia()
        {
            bool esRelacionDependencia = EsAnexoRelacionDependenciaSeleccionado();
            pnlRelacionDependencia.Visible = esRelacionDependencia;
            pnlRelacionDependenciaAyuda.Visible = esRelacionDependencia;
            if (!esRelacionDependencia)
                return;

            pnlCotizacionParametros.Visible = false;

            int empleados = v.validaNumInt(txtRelacionDependenciaEmpleados.Text);
            if (empleados < 1)
                empleados = v.validaNumInt(txtCotParam1.Text);
            if (empleados < 1)
                empleados = 1;

            txtRelacionDependenciaEmpleados.Text = empleados.ToString();
            txtCotParam1.Text = empleados.ToString();

            lblPeriodo.Text = "Año fiscal";
            lblAnioInicio.Text = "Seleccione el año:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;
        }

        protected void relacionDependenciaEmpleados_Changed(object sender, EventArgs e)
        {
            int empleados = Math.Max(1, v.validaNumInt(txtRelacionDependenciaEmpleados.Text));
            txtRelacionDependenciaEmpleados.Text = empleados.ToString();
            txtCotParam1.Text = empleados.ToString();
            CalcularCotizacionVariableSeleccionada();
        }

        private bool EsDeclaracionIvaSeleccionada()
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            if (servicio == null)
                return false;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            return ServicioEs(nombre, "DECLARACION", "IVA");
        }

        private void PrepararDeclaracionIva()
        {
            bool esDeclaracionIva = EsDeclaracionIvaSeleccionada();
            pnlDeclaracionIva.Visible = esDeclaracionIva;
            pnlPeriodosContenedor.CssClass = esDeclaracionIva
                ? "period-box service-period-panel declaration-iva-period-panel"
                : "period-box service-period-panel";

            if (!esDeclaracionIva)
                return;

            pnlCotizacionParametros.Visible = false;
            pnlRelacionDependencia.Visible = false;

            string periodicidad = ObtenerPeriodicidadDeclaracionIva();
            if (rblDeclaracionIvaPeriodicidad.Items.FindByValue(periodicidad) != null)
                rblDeclaracionIvaPeriodicidad.SelectedValue = periodicidad;

            int movimientos = v.validaNumInt(txtDeclaracionIvaMovimientos.Text);
            int cantidadCompartida = v.validaNumInt(txtCantidad.Text);
            if (v.validaNumInt(lblIdVenta.Text) > 0 && cantidadCompartida > 0)
                movimientos = cantidadCompartida;
            if (movimientos < 0)
                movimientos = 0;
            if (movimientos == 0 && string.IsNullOrWhiteSpace(txtDeclaracionIvaMovimientos.Text))
                movimientos = 30;

            txtDeclaracionIvaMovimientos.Text = movimientos.ToString();
            SincronizarDeclaracionIva();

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
        }

        private string ObtenerPeriodicidadDeclaracionIva()
        {
            if (!string.IsNullOrWhiteSpace(rblDeclaracionIvaPeriodicidad.SelectedValue))
                return rblDeclaracionIvaPeriodicidad.SelectedValue;

            string periodicidadCotizacion = (ddlCotParam1.SelectedValue ?? string.Empty).ToUpperInvariant();
            if (periodicidadCotizacion == "MENSUAL" || periodicidadCotizacion == "SEMESTRAL" || periodicidadCotizacion == "OCASIONAL")
                return periodicidadCotizacion;
            if (periodicidadCotizacion == "ANUAL")
                return "OCASIONAL";

            if (ddlPeriodicidad.SelectedItem != null)
            {
                string periodicidadGuardada = NormalizarTextoCotizacion(ddlPeriodicidad.SelectedItem.Text);
                if (periodicidadGuardada.Contains("SEMESTRAL"))
                    return "SEMESTRAL";
                if (periodicidadGuardada.Contains("OCASIONAL") || periodicidadGuardada.Contains("ANUAL"))
                    return "OCASIONAL";
            }

            return "MENSUAL";
        }

        private void SincronizarDeclaracionIva()
        {
            string periodicidad = string.IsNullOrWhiteSpace(rblDeclaracionIvaPeriodicidad.SelectedValue)
                ? "MENSUAL"
                : rblDeclaracionIvaPeriodicidad.SelectedValue;
            int movimientos = Math.Max(0, v.validaNumInt(txtDeclaracionIvaMovimientos.Text));

            txtDeclaracionIvaMovimientos.Text = movimientos.ToString();
            txtCantidad.Text = movimientos.ToString();
            txtCotParam2.Text = movimientos.ToString();

            if (ddlCotParam1.Items.FindByValue("MENSUAL") == null
                || ddlCotParam1.Items.FindByValue("OCASIONAL") == null)
            {
                ddlCotParam1.Items.Clear();
                ddlCotParam1.Items.Add(new ListItem("Mensual", "MENSUAL"));
                ddlCotParam1.Items.Add(new ListItem("Semestral", "SEMESTRAL"));
                ddlCotParam1.Items.Add(new ListItem("Ocasional", "OCASIONAL"));
            }
            if (ddlCotParam1.Items.FindByValue(periodicidad) != null)
                ddlCotParam1.SelectedValue = periodicidad;

            SeleccionarPeriodicidadPersistida(periodicidad);
        }

        private void SeleccionarPeriodicidadPersistida(string periodicidad)
        {
            string objetivo = periodicidad == "OCASIONAL" ? "OCASIONAL" : periodicidad;
            ListItem coincidencia = ddlPeriodicidad.Items.Cast<ListItem>()
                .FirstOrDefault(item => NormalizarTextoCotizacion(item.Text).Contains(objetivo));

            if (coincidencia == null && periodicidad == "OCASIONAL")
            {
                coincidencia = ddlPeriodicidad.Items.Cast<ListItem>()
                    .FirstOrDefault(item => NormalizarTextoCotizacion(item.Text).Contains("ANUAL"));
            }

            if (coincidencia != null)
                ddlPeriodicidad.SelectedValue = coincidencia.Value;
        }

        protected void declaracionIva_Changed(object sender, EventArgs e)
        {
            if (!EsDeclaracionIvaSeleccionada())
                return;

            SincronizarDeclaracionIva();
            CalcularCotizacionVariableSeleccionada();
        }

        protected void RadGrid_ItemDataBoundDeclaracionIva(object sender, GridItemEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            if (item == null || item.DataItem == null)
                return;

            string servicio = Convert.ToString(DataBinder.Eval(item.DataItem, "SERVICIO"));
            string periodicidad = Convert.ToString(DataBinder.Eval(item.DataItem, "periodicidad"));
            string nombreNormalizado = NormalizarTextoCotizacion(servicio);
            string periodicidadNormalizada = NormalizarTextoCotizacion(periodicidad);

            if (ServicioEs(nombreNormalizado, "DECLARACION", "IVA")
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
    }
}
