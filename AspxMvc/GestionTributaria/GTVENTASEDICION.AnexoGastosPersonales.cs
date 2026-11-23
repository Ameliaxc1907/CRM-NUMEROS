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
                else if (EsDeclaracionRentaSeleccionada())
                    PrepararEdicionDeclaracionRenta(true);
            }

            base.OnPreLoad(e);
        }

        protected override void OnPreRender(EventArgs e)
        {
            bool requisitosAgregados = AsegurarRequisitosAnexoRelacionDependencia();
            if (requisitosAgregados && txtNombreC.Entries.Count > 0)
            {
                cargaCamposRequisitos();
                int ventaId = v.validaNumInt(lblIdVenta.Text);
                if (ventaId > 0) cargaRequisitos(ventaId);
            }

            PrepararEdicionAnexoGastosPersonales();
            PrepararEdicionAnexoRelacionDependencia(false);
            PrepararEdicionDeclaracionIva(false);
            PrepararEdicionDeclaracionRenta(false);
            AplicarFechaMaximaDeclaracionSeleccionada();
            PrepararAnexoPatrimonialEnPreRender();
            AplicarRestriccionesPagoServicio();
            ActualizarCamposRevision();
            PrepararPeriodicidadComercial();
            if (configuracionVentaPorRestaurar != null)
                FormularioVentaCampos.RestaurarConfiguracion(configuracionVentaPorRestaurar, PanelesConfiguracionServicio());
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
                    ? Math.Max(1, ((int)Math.Ceiling((valorActual - 20m) / 10m)) + 1)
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
            decimal precio = 20m + ((empleados - 1) * 10m);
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
            decimal precio = TarifaDeclaracionIvaEdicion(movimientos);

            txtDeclaracionIvaMovimientos.Text = movimientos.ToString();
            SeleccionarPeriodicidadPersistidaEdicion(periodicidad);
            txtValorSolicitar.Text = precio.ToString("0.##");
            calculoTotal();
        }

        private decimal TarifaDeclaracionIvaEdicion(int movimientos)
        {
            movimientos = Math.Max(0, movimientos);

            if (movimientos == 0)
                return 5m;
            if (movimientos <= 25)
                return 15m;
            if (movimientos <= 100)
                return 15m + (decimal)Math.Ceiling((movimientos - 25) / 25m) * 5m;

            return 30m + (decimal)Math.Ceiling((movimientos - 100) / 25m) * 10m;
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

        private bool EsDeclaracionRentaSeleccionada()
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
                return nombre.Contains("DECLARACION") && nombre.Contains("RENTA");
            }
        }

        private void PrepararEdicionDeclaracionRenta(bool reiniciar)
        {
            bool esDeclaracionRenta = EsDeclaracionRentaSeleccionada();
            pnlDeclaracionRenta.Visible = esDeclaracionRenta;
            if (!esDeclaracionRenta)
            {
                ViewState["DeclaracionRentaVentaCargada"] = null;
                return;
            }

            pnlAnexoGastos.Visible = false;
            pnlDeclaracionIva.Visible = false;
            pnlRelacionDependencia.Visible = false;
            pnlPeriodosContenedor.CssClass = "period-box service-period-panel declaration-income-tax-period-panel";

            string claveActual = v.validaNumInt(lblIdVenta.Text) + ":" + v.validaNumInt(ddlServicios.SelectedValue);
            bool inicializar = reiniciar
                || Convert.ToString(ViewState["DeclaracionRentaVentaCargada"]) != claveActual;
            if (inicializar)
            {
                txtDeclaracionRentaFuentes.Text = "1";
                SeleccionarOpcionRenta(ddlDeclaracionRentaExoneraciones, "NO");
                SeleccionarOpcionRenta(ddlDeclaracionRentaGastosPersonales, "NO");
                SeleccionarOpcionRenta(ddlDeclaracionRentaActaFiniquito, "NO");
                SeleccionarOpcionRenta(ddlDeclaracionRentaRdep, "NO");
                txtDeclaracionRentaDepreciaciones.Text = "0";
                txtDeclaracionRentaAvaluos.Text = "0";
                txtDeclaracionRentaHoras.Text = string.Empty;
                ViewState["DeclaracionRentaVentaCargada"] = claveActual;
            }

            NormalizarValoresDeclaracionRenta();

            lblPeriodo.Text = "Período fiscal";
            lblAnioInicio.Text = "Año fiscal";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            lblMesInicio.Visible = false;
            ddlMesInicio.Visible = false;
            lblHasta.Visible = false;
            lblMesHasta.Visible = false;
            lblAnioHasta.Visible = false;
            ddlMesFinal.Visible = false;
            txtAnioFinal.Visible = false;

            if (reiniciar)
                AplicarTarifaDeclaracionRentaEdicion();
        }

        private void SeleccionarOpcionRenta(DropDownList control, string valor)
        {
            if (control.Items.FindByValue(valor) != null)
                control.SelectedValue = valor;
        }

        private void NormalizarValoresDeclaracionRenta()
        {
            txtDeclaracionRentaFuentes.Text = Math.Max(1, v.validaNumInt(txtDeclaracionRentaFuentes.Text)).ToString();
            txtDeclaracionRentaDepreciaciones.Text = Math.Max(0, v.validaNumInt(txtDeclaracionRentaDepreciaciones.Text)).ToString();
            txtDeclaracionRentaAvaluos.Text = Math.Max(0, v.validaNumInt(txtDeclaracionRentaAvaluos.Text)).ToString();

            if (!string.IsNullOrWhiteSpace(txtDeclaracionRentaHoras.Text))
            {
                decimal horas = Math.Max(0m, v.validaNum(txtDeclaracionRentaHoras.Text));
                txtDeclaracionRentaHoras.Text = horas.ToString("0.##", CultureInfo.InvariantCulture);
            }

            if (string.IsNullOrWhiteSpace(ddlDeclaracionRentaExoneraciones.SelectedValue))
                SeleccionarOpcionRenta(ddlDeclaracionRentaExoneraciones, "NO");
            if (string.IsNullOrWhiteSpace(ddlDeclaracionRentaGastosPersonales.SelectedValue))
                SeleccionarOpcionRenta(ddlDeclaracionRentaGastosPersonales, "NO");
            if (string.IsNullOrWhiteSpace(ddlDeclaracionRentaActaFiniquito.SelectedValue))
                SeleccionarOpcionRenta(ddlDeclaracionRentaActaFiniquito, "NO");
            if (string.IsNullOrWhiteSpace(ddlDeclaracionRentaRdep.SelectedValue))
                SeleccionarOpcionRenta(ddlDeclaracionRentaRdep, "NO");
        }

        private decimal TarifaFuentesDeclaracionRenta(int fuentes)
        {
            return 20m + (Math.Max(1, fuentes) - 1) * 5m;
        }

        private decimal CargoOpcionRenta(DropDownList control, decimal cargo)
        {
            return string.Equals(control.SelectedValue, "SI", StringComparison.OrdinalIgnoreCase)
                ? cargo
                : 0m;
        }

        private void AplicarTarifaDeclaracionRentaEdicion()
        {
            NormalizarValoresDeclaracionRenta();

            int fuentes = v.validaNumInt(txtDeclaracionRentaFuentes.Text);
            int depreciaciones = v.validaNumInt(txtDeclaracionRentaDepreciaciones.Text);
            int avaluos = v.validaNumInt(txtDeclaracionRentaAvaluos.Text);
            decimal horas = v.validaNum(txtDeclaracionRentaHoras.Text);

            decimal precio = TarifaFuentesDeclaracionRenta(fuentes)
                + CargoOpcionRenta(ddlDeclaracionRentaExoneraciones, 3m)
                + CargoOpcionRenta(ddlDeclaracionRentaGastosPersonales, 5m)
                + CargoOpcionRenta(ddlDeclaracionRentaActaFiniquito, 5m)
                + CargoOpcionRenta(ddlDeclaracionRentaRdep, 5m)
                + depreciaciones * 5m
                + avaluos * 3m
                + horas * 10m;

            txtValorSolicitar.Text = precio.ToString("0.##", CultureInfo.InvariantCulture);
            calculoTotal();
        }

        protected void declaracionRenta_Changed(object sender, EventArgs e)
        {
            if (!EsDeclaracionRentaSeleccionada())
                return;

            AplicarTarifaDeclaracionRentaEdicion();
            AplicarFechaMaximaDeclaracionSeleccionada();
        }

        protected void declaracionPeriodo_Changed(object sender, EventArgs e)
        {
            if (!EsDeclaracionIvaSeleccionada() && !EsDeclaracionRentaSeleccionada())
                return;

            AplicarFechaMaximaDeclaracionSeleccionada();
        }

        private void AplicarFechaMaximaDeclaracionSeleccionada()
        {
            bool esIva = EsDeclaracionIvaSeleccionada();
            bool esRenta = EsDeclaracionRentaSeleccionada();
            bool esDeclaracion = esIva || esRenta;

            txtFechaEntrega.Enabled = true;
            txtFechaEntrega.DateInput.ReadOnly = false;
            txtFechaEntrega.DateInput.Attributes.Remove("readonly");
            txtFechaEntrega.ToolTip = esDeclaracion
                ? "Fecha calculada según el noveno dígito de la identificación del cliente; puede modificarla manualmente."
                : string.Empty;

            if (!esDeclaracion)
                return;

            int idCliente = v.validaNumInt(lblIdCliente.Text);
            if (idCliente <= 0 && txtNombreC.Entries.Count > 0)
                idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
            if (idCliente <= 0)
            {
                txtFechaEntrega.Enabled = true;
                return;
            }

            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.CLIENTES cliente = contexto.CLIENTES.SingleOrDefault(item => item.codCliente == idCliente);
                    if (cliente == null)
                    {
                        txtFechaEntrega.Enabled = true;
                        return;
                    }

                    string identificacion = new string((cliente.numeroIdentificacion ?? string.Empty)
                        .Where(char.IsDigit)
                        .ToArray());
                    if (identificacion.Length < 9)
                    {
                        txtFechaEntrega.Enabled = true;
                        return;
                    }

                    int dia = DiaDeclaracionPorNovenoDigito(identificacion[8]);
                    int anio;
                    int mes;

                    if (esIva)
                    {
                        anio = v.validaNumInt(txtAnioInicio.SelectedValue);
                        mes = ObtenerMesDeclaracionSeleccionado();
                        if (txtFechaVenta.SelectedDate != null)
                        {
                            if (anio <= 0)
                                anio = txtFechaVenta.SelectedDate.Value.Year;
                            if (mes <= 0)
                                mes = txtFechaVenta.SelectedDate.Value.Month;
                        }
                    }
                    else
                    {
                        int anioFiscal = v.validaNumInt(txtAnioInicio.SelectedValue);
                        if (anioFiscal <= 0 && txtFechaVenta.SelectedDate != null)
                            anioFiscal = txtFechaVenta.SelectedDate.Value.Year;

                        anio = anioFiscal > 0 ? anioFiscal + 1 : DateTime.Today.Year + 1;
                        mes = 3;

                        int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                        Datos.GTSERVICIOS servicio = contexto.GTSERVICIOS.SingleOrDefault(item => item.idServicio == idServicio);
                        if (servicio != null && servicio.mesEntrega.HasValue && servicio.mesEntrega.Value >= 1 && servicio.mesEntrega.Value <= 12)
                            mes = servicio.mesEntrega.Value;
                    }

                    if (anio > 0 && mes >= 1 && mes <= 12)
                        txtFechaEntrega.SelectedDate = new DateTime(anio, mes, dia);
                }
            }
            catch
            {
                txtFechaEntrega.Enabled = true;
            }
        }

        private int DiaDeclaracionPorNovenoDigito(char digito)
        {
            switch (digito)
            {
                case '1': return 10;
                case '2': return 12;
                case '3': return 14;
                case '4': return 16;
                case '5': return 18;
                case '6': return 20;
                case '7': return 22;
                case '8': return 24;
                case '9': return 26;
                case '0': return 28;
                default: return 28;
            }
        }

        private int ObtenerMesDeclaracionSeleccionado()
        {
            int mes = v.validaNumInt(ddlMesInicio.SelectedValue);
            if (mes >= 1 && mes <= 12)
                return mes;

            string nombreMes = NormalizarTextoServicioEdicion(
                ddlMesInicio.SelectedItem == null ? string.Empty : ddlMesInicio.SelectedItem.Text);
            switch (nombreMes)
            {
                case "ENERO": return 1;
                case "FEBRERO": return 2;
                case "MARZO": return 3;
                case "ABRIL": return 4;
                case "MAYO": return 5;
                case "JUNIO": return 6;
                case "JULIO": return 7;
                case "AGOSTO": return 8;
                case "SEPTIEMBRE":
                case "SETIEMBRE": return 9;
                case "OCTUBRE": return 10;
                case "NOVIEMBRE": return 11;
                case "DICIEMBRE": return 12;
                default:
                    return ddlMesInicio.SelectedIndex >= 1 && ddlMesInicio.SelectedIndex <= 12
                        ? ddlMesInicio.SelectedIndex
                        : 0;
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
