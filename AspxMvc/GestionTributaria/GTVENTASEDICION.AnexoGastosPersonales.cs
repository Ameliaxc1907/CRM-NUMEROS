using System;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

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
                && string.Equals(destinoPostback, ddlServicios.UniqueID, StringComparison.Ordinal)
                && EsAnexoRelacionDependenciaSeleccionado())
            {
                PrepararEdicionAnexoRelacionDependencia(true);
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
